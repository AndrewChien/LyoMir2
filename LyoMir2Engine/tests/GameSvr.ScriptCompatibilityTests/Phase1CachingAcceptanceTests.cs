using System.Text;
using System.Text.RegularExpressions;
using GameSvr.Scripting;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class Phase1CachingAcceptanceTests
{
    [Fact]
    public void LegacyEncodingsAreProcessWideSingletonsAndPreserveWireBytes()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        const string payload = "Mir2-\u4f20\u5947-\u6d4b\u8bd5";
        byte[] expected = Encoding.GetEncoding("gb2312").GetBytes(payload);
        var observed = new Encoding[128];

        Parallel.For(0, observed.Length, index =>
        {
            observed[index] = LegacyProtocolEncoding.Gb2312;
        });

        Assert.All(observed, encoding => Assert.Same(LegacyProtocolEncoding.Gb2312, encoding));
        Assert.Equal(expected, LegacyProtocolEncoding.Gb2312.GetBytes(payload));
        Assert.Same(LegacyProtocolEncoding.Gb18030, LegacyProtocolEncoding.Gb18030);
    }

    [Fact]
    public void ActiveProductionSourcesUseSharedLegacyEncodingCache()
    {
        string root = FindRepositoryRoot();
        var directLegacyEncoding = new Regex(
            "Encoding\\s*\\.\\s*GetEncoding\\s*\\(\\s*(?:\\\"(?:gb2312|gbk|gb18030)\\\"|936)\\s*[,)]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var offenders = new List<string>();

        foreach (string sourceRoot in new[] { "SystemModule", "GameSvr", "RobotSvr", "DBMigrator", "AdminCore" })
        {
            string absoluteRoot = Path.Combine(root, sourceRoot);
            foreach (string file in Directory.EnumerateFiles(absoluteRoot, "*.cs", SearchOption.AllDirectories))
            {
                string normalized = file.Replace('\\', '/');
                if (normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase) ||
                    normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase) ||
                    normalized.Contains("/ScriptSystem/ReferenceOpenMir2/", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith("LegacyProtocolEncoding.cs", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (directLegacyEncoding.IsMatch(File.ReadAllText(file)))
                {
                    offenders.Add(Path.GetRelativePath(root, file));
                }
            }
        }

        Assert.True(offenders.Count == 0, string.Join(Environment.NewLine, offenders));
    }

    [Fact]
    public void MagicCatalogPreservesLegacyFirstMatchAndAmbiguityRules()
    {
        TMagic idFirst = Magic(1, "Alpha");
        TMagic idDuplicate = Magic(1, "Beta");
        TMagic nameFirst = Magic(2, "\u6cbb\u6108\u672f");
        TMagic nameDuplicate = Magic(3, "\u6cbb\u6108\u672f");
        TMagic normalized = Magic(4, "\u96f7\u7535\u672f");
        TMagic ambiguousFirst = Magic(5, "\u300a\u51b0\u5486\u54ee\u300b");
        TMagic ambiguousSecond = Magic(6, "\u51b0 \u5486\u54ee\u4e66");
        TMagic unnamed = Magic(7, string.Empty);
        MagicMetadataCatalog catalog = MagicMetadataCatalog.Build(new[]
        {
            idFirst,
            idDuplicate,
            nameFirst,
            nameDuplicate,
            normalized,
            ambiguousFirst,
            ambiguousSecond,
            unnamed
        });

        Assert.Equal(7, catalog.Count);
        Assert.True(catalog.TryGetById(1, out TMagic byId));
        Assert.Same(idFirst, byId);
        Assert.True(catalog.TryGetByName("\u6cbb\u6108\u672f", out TMagic byName));
        Assert.Same(nameFirst, byName);
        Assert.True(catalog.TryGetByNormalizedName("\u6280\u80fd\u4e66\uff1a\u96f7\u7535\u672f", out TMagic byBookName));
        Assert.Same(normalized, byBookName);
        Assert.False(catalog.TryGetByNormalizedName("\u51b0\u5486\u54ee\u4e66", out _));
        Assert.False(catalog.TryGetById(-1, out _));
        Assert.False(catalog.TryGetById(ushort.MaxValue + 1, out _));
    }

    [Fact]
    public void PublishedMagicCatalogMembershipDoesNotTrackMutableSourceList()
    {
        TMagic oldMagic = Magic(10, "Old");
        TMagic newMagic = Magic(11, "New");
        var source = new List<TMagic> { oldMagic };
        MagicMetadataCatalog oldCatalog = MagicMetadataCatalog.Build(source);

        source.Clear();
        source.Add(newMagic);
        MagicMetadataCatalog newCatalog = MagicMetadataCatalog.Build(source);

        Assert.True(oldCatalog.TryGetById(10, out TMagic oldResult));
        Assert.Same(oldMagic, oldResult);
        Assert.False(oldCatalog.TryGetById(11, out _));
        Assert.True(newCatalog.TryGetById(11, out TMagic newResult));
        Assert.Same(newMagic, newResult);
        Assert.False(newCatalog.TryGetById(10, out _));
    }

    [Fact]
    public void MagicIdAndOriginalNameHotQueriesAllocateZeroBytesAfterWarmup()
    {
        TMagic magic = Magic(42, "\u96f7\u7535\u672f");
        MagicMetadataCatalog catalog = MagicMetadataCatalog.Build(new[] { magic });
        Assert.True(catalog.TryGetById(42, out _));
        Assert.True(catalog.TryGetByName("\u96f7\u7535\u672f", out _));
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        long before = GC.GetAllocatedBytesForCurrentThread();
        int checksum = 0;
        for (var index = 0; index < 100_000; index++)
        {
            catalog.TryGetById(42, out TMagic byId);
            catalog.TryGetByName("\u96f7\u7535\u672f", out TMagic byName);
            checksum += byId.wMagicID + byName.wMagicID;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(8_400_000, checksum);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void UserEngineMagicCatalogRefreshesAfterCompatibleListMutations()
    {
        var engine = new UserEngine();
        TMagic oldMagic = Magic(50, "OldMagic");
        TMagic newMagic = Magic(51, "NewMagic");

        engine.m_MagicList.Add(oldMagic);
        Assert.Same(oldMagic, engine.FindMagic(50));
        Assert.Same(oldMagic, engine.FindMagic("OldMagic"));

        engine.m_MagicList.Clear();
        engine.m_MagicList.Add(newMagic);
        Assert.Null(engine.FindMagic(50));
        Assert.Null(engine.FindMagic("OldMagic"));
        Assert.Same(newMagic, engine.FindMagic(51));
        Assert.Same(newMagic, engine.FindMagic("NewMagic"));
        Assert.Equal(1, engine.MagicMetadataCacheCount);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        long before = GC.GetAllocatedBytesForCurrentThread();
        int checksum = 0;
        for (var index = 0; index < 100_000; index++)
        {
            checksum += engine.FindMagic(51).wMagicID;
            checksum += engine.FindMagic("NewMagic").wMagicID;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(10_200_000, checksum);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void TickSnapshotFreezesTimeAndHotConfigAtBoundary()
    {
        var config = CreateHotConfig();
        DateTime utcNow = new(2026, 7, 14, 1, 2, 3, DateTimeKind.Utc);
        WorldTickSnapshot snapshot = WorldTickSnapshot.Create(100, 123_456, utcNow, config);

        config.TxtScriptsReloadMaxApplyPerTick = 999;
        config.dwShowLineNoticeTime = 999;
        config.nLineNoticeColor = 999;
        config.dwClearDropOnFloorItemTime = 999;

        Assert.Equal(100, snapshot.WorldTick);
        Assert.Equal(123_456, snapshot.TickCount);
        Assert.Equal(utcNow, snapshot.UtcNow);
        Assert.Equal(7, snapshot.TxtScriptsReloadMaxApplyPerTick);
        Assert.Equal(8, snapshot.ScriptsDeferredEventsMaxPerWorldTick);
        Assert.Equal(9, snapshot.ShowLineNoticeTime);
        Assert.Equal(10, snapshot.LineNoticeColor);
        Assert.Equal(11, snapshot.SaveHumanRecordTime);
        Assert.Equal(12, snapshot.HumanFreeDelayTime);
        Assert.Equal(13, snapshot.RegenMonstersTime);
        Assert.Equal(14, snapshot.ProcessMonsterInterval);
        Assert.True(snapshot.VentureServer);
        Assert.Equal(15, snapshot.MonsterGenerationRate);
        Assert.Equal(16, snapshot.ConsoleShowUserCountTime);
        Assert.Equal(17, snapshot.ClearDropOnFloorItemTime);
    }

    [Fact]
    public void TickSnapshotScopeIsNestedStableAndAllocationFree()
    {
        WorldTickSnapshot outer = WorldTickSnapshot.Create(
            1,
            111,
            new DateTime(2026, 7, 14, 0, 0, 1, DateTimeKind.Utc),
            CreateHotConfig());
        WorldTickSnapshot inner = WorldTickSnapshot.Create(
            2,
            222,
            new DateTime(2026, 7, 14, 0, 0, 2, DateTimeKind.Utc),
            CreateHotConfig());

        Assert.False(WorldTickSnapshotContext.IsActive);
        Assert.Throws<InvalidOperationException>(() => _ = WorldTickSnapshotContext.Current);
        using (WorldTickSnapshotContext.Enter(outer))
        {
            Assert.Equal(111, WorldTickSnapshotContext.Current.TickCount);
            Assert.Equal(outer.UtcNow, WorldTickSnapshotContext.BusinessUtcNow);
            using (WorldTickSnapshotContext.Enter(inner))
            {
                Assert.Equal(222, WorldTickSnapshotContext.Current.TickCount);
                Assert.Equal(inner.UtcNow, WorldTickSnapshotContext.BusinessUtcNow);
            }
            Assert.Equal(111, WorldTickSnapshotContext.Current.TickCount);
        }
        Assert.False(WorldTickSnapshotContext.IsActive);

        using (WorldTickSnapshotContext.Enter(outer))
        {
            _ = WorldTickSnapshotContext.Current.TickCount;
        }
        long before = GC.GetAllocatedBytesForCurrentThread();
        int checksum = 0;
        for (var index = 0; index < 100_000; index++)
        {
            using WorldTickSnapshotContext.Scope scope = WorldTickSnapshotContext.Enter(outer);
            checksum += WorldTickSnapshotContext.Current.TickCount;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(11_100_000, checksum);
        Assert.Equal(0, allocated);
        Assert.False(WorldTickSnapshotContext.IsActive);
    }

    [Fact]
    public void TickSnapshotContextDefinesLiveClockFallbackOutsideWorldTick()
    {
        Assert.False(WorldTickSnapshotContext.IsActive);
        int before = HUtil32.GetTickCount();
        int fallback = WorldTickSnapshotContext.BusinessTickCount;
        int after = HUtil32.GetTickCount();
        DateTime utcBefore = DateTime.UtcNow.AddSeconds(-1);
        DateTime utcFallback = WorldTickSnapshotContext.BusinessUtcNow;
        DateTime utcAfter = DateTime.UtcNow.AddSeconds(1);

        Assert.InRange(unchecked(fallback - before), 0, Math.Max(0, unchecked(after - before)));
        Assert.InRange(utcFallback, utcBefore, utcAfter);
    }

    [Fact]
    public void ExistingTemplateAndReadOnlyCatalogsEnforceTheirOwnershipContracts()
    {
        GameSvrConfig previous = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateHotConfig();
            M2Share.g_Config.TxtScriptsTemplateCacheMaxEntries = 2;
            LegacyScriptTemplateCache.ResetForTests();
            ScriptMainTickIsolationMetrics.ResetForTests();

            LegacyScriptTemplateCache.Publish(new NormNpc(), "Npc_Def", "One", false);
            LegacyScriptTemplateCache.Publish(new NormNpc(), "Npc_Def", "Two", false);
            LegacyScriptTemplateCache.Publish(new NormNpc(), "Npc_Def", "Three", false);

            Assert.Equal(2, LegacyScriptTemplateCache.Count);
            Assert.False(LegacyScriptTemplateCache.Contains("Npc_Def", "One", false));
            Assert.True(LegacyScriptTemplateCache.TryApply(new NormNpc(), "Npc_Def", "Three", false));
            Assert.False(LegacyScriptTemplateCache.TryApply(new NormNpc(), "Npc_Def", "Missing", false));
            ScriptMainTickIsolationSnapshot metrics = ScriptMainTickIsolationMetrics.Snapshot();
            Assert.Equal(3, metrics.TemplatesPublished);
            Assert.True(metrics.TemplateEvictions >= 1);
            Assert.Equal(1, metrics.TemplateHits);
            Assert.Equal(1, metrics.TemplateMisses);

            IReadOnlyList<RuntimeRootConfigEntry> entries = RuntimeRootConfigCatalog.Entries;
            var mutableEntries = Assert.IsAssignableFrom<IList<RuntimeRootConfigEntry>>(entries);
            Assert.Throws<NotSupportedException>(() => mutableEntries.Add(entries[0]));
            var mutableAliases = Assert.IsAssignableFrom<IList<string>>(entries[0].RelativePathAliases);
            Assert.Throws<NotSupportedException>(() => mutableAliases.Add("mutated.txt"));
            Assert.True(RuntimeRootConfigCatalog.TryGetByRelativePath("DisabledChars.txt", out RuntimeRootConfigEntry entry));
            Assert.Same(entries[0], entry);

            var template = new MonsterTemplate(7, "Orc", 10, 11, 12, 100, 200, 300, 8, 5);
            var catalog = new MonsterTemplateCatalog(new[] { template });
            Assert.Same(template, catalog.GetRequired(7));
        }
        finally
        {
            LegacyScriptTemplateCache.ResetForTests();
            ScriptMainTickIsolationMetrics.ResetForTests();
            M2Share.g_Config = previous;
        }
    }

    [Fact]
    public void WorldTickSourceUsesSnapshotButKeepsRealBudgetClocks()
    {
        string root = FindRepositoryRoot();
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string scheduler = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.MonsterAiScheduler.cs"));

        Assert.Contains("WorldTickSnapshot.Capture(worldTick, M2Share.g_Config)", engine, StringComparison.Ordinal);
        Assert.Contains("WorldTickSnapshotContext.Enter(worldTickSnapshot)", engine, StringComparison.Ordinal);
        Assert.Contains("worldTickSnapshot.TxtScriptsReloadMaxApplyPerTick", engine, StringComparison.Ordinal);
        Assert.Contains("worldTickSnapshot.ScriptsDeferredEventsMaxPerWorldTick", engine, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.g_Config?.TxtScriptsReloadMaxApplyPerTick", engine, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.g_Config?.ScriptsDeferredEventsMaxPerWorldTick", engine, StringComparison.Ordinal);
        Assert.Contains("HUtil32.GetTickCount() - dwCheckTime", engine, StringComparison.Ordinal);
        Assert.Contains("HUtil32.GetTickCount() - processStartTick", scheduler, StringComparison.Ordinal);
    }

    private static TMagic Magic(ushort id, string name)
    {
        return new TMagic { wMagicID = id, sMagicName = name };
    }

    private static GameSvrConfig CreateHotConfig()
    {
        return new GameSvrConfig
        {
            TxtScriptsReloadMaxApplyPerTick = 7,
            ScriptsDeferredEventsMaxPerWorldTick = 8,
            dwShowLineNoticeTime = 9,
            nLineNoticeColor = 10,
            dwSaveHumanRcdTime = 11,
            dwHumanFreeDelayTime = 12,
            dwRegenMonstersTime = 13,
            nProcessMonsterInterval = 14,
            boVentureServer = true,
            nMonGenRate = 15,
            dwConsoleShowUserCountTime = 16,
            dwClearDropOnFloorItemTime = 17
        };
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
