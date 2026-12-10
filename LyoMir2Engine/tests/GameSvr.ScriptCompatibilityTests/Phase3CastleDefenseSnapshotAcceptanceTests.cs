using System.Reflection;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3CastleDefenseSnapshotAcceptanceTests
{
    [Fact]
    public void LayoutSnapshotsCopyInputsAndExposeReadOnlyFixedSizeCollections()
    {
        using var service = CreateRuntime();
        var castle = new TUserCastle("defense-layout-validation", service);
        var archers = Enumerable.Range(0, Castle.MAXCASTLEARCHER)
            .Select(index => new CastleDefenseUnitLayout(
                (short)(100 + index),
                (short)(200 + index),
                "archer-" + index,
                (ushort)(1_000 + index)))
            .ToArray();
        var guards = Enumerable.Range(0, Castle.MAXCALSTEGUARD)
            .Select(index => new CastleDefenseUnitLayout(
                (short)(300 + index),
                (short)(400 + index),
                "guard-" + index,
                (ushort)(2_000 + index)))
            .ToArray();
        var candidate = new CastleDefenseLayoutSnapshot(
            new CastleDefenseUnitLayout(10, 20, "main-door", 3_000, true),
            new CastleDefenseUnitLayout(11, 21, "left-wall", 3_001),
            new CastleDefenseUnitLayout(12, 22, "center-wall", 3_002),
            new CastleDefenseUnitLayout(13, 23, "right-wall", 3_003),
            archers,
            guards);

        castle.ApplyDefenseLayout(candidate);
        CastleDefenseLayoutSnapshot published = castle.GetDefenseLayoutSnapshot();
        archers[0] = CastleDefenseUnitLayout.Empty;
        guards[0] = CastleDefenseUnitLayout.Empty;

        Assert.Equal(Castle.MAXCASTLEARCHER, castle.ArcherSlotCount);
        Assert.Equal(Castle.MAXCALSTEGUARD, castle.GuardSlotCount);
        Assert.Equal(Castle.MAXCASTLEARCHER, published.Archers.Count);
        Assert.Equal(Castle.MAXCALSTEGUARD, published.Guards.Count);
        Assert.Equal("archer-0", published.Archers[0].Name);
        Assert.Equal("guard-0", published.Guards[0].Name);
        Assert.True(published.MainDoor.InitiallyOpen);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CastleDefenseUnitLayout>)published.Archers).Add(CastleDefenseUnitLayout.Empty));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CastleDefenseUnitLayout>)published.Guards).Add(CastleDefenseUnitLayout.Empty));
    }

    [Fact]
    public void RuntimeSnapshotsDetachFromWorldObjectsAndPublishAllDoorStates()
    {
        using var service = CreateRuntime();
        var castle = new TUserCastle("defense-runtime-validation", service);
        Assert.Equal(CastleDoorRuntimeState.Unavailable, castle.GetMainDoorRuntimeState());

        var door = new CastleDoor
        {
            m_boOpened = true,
            m_nCurrX = 501,
            m_nCurrY = 502
        };
        door.m_WAbil.HP = 1_234;
        door.m_WAbil.MaxHP = 4_321;
        castle.SetMainDoorForValidation(door);

        CastleDefenseRuntimeSnapshot opened = castle.GetDefenseRuntimeSnapshot();
        Assert.True(opened.MainDoor.Exists);
        Assert.True(opened.MainDoor.IsOpened);
        Assert.False(opened.MainDoor.IsDead);
        Assert.Equal(1_234, opened.MainDoor.CurrentHp);
        Assert.Equal(4_321, opened.MainDoor.MaxHp);
        Assert.Equal(501, opened.MainDoor.CurrentX);
        Assert.Equal(502, opened.MainDoor.CurrentY);
        Assert.Equal(CastleDoorRuntimeState.Opened, castle.GetMainDoorRuntimeState());

        door.m_boOpened = false;
        door.m_WAbil.HP = 321;
        door.m_boDeath = true;
        Assert.True(opened.MainDoor.IsOpened);
        Assert.False(opened.MainDoor.IsDead);
        Assert.Equal(1_234, opened.MainDoor.CurrentHp);
        Assert.Equal(CastleDoorRuntimeState.Opened, castle.GetMainDoorRuntimeState());

        castle.PublishDefenseRuntimeSnapshot();
        CastleDefenseRuntimeSnapshot destroyed = castle.GetDefenseRuntimeSnapshot();
        Assert.NotSame(opened, destroyed);
        Assert.True(destroyed.MainDoor.IsDead);
        Assert.Equal(321, destroyed.MainDoor.CurrentHp);
        Assert.Equal(CastleDoorRuntimeState.Destroyed, castle.GetMainDoorRuntimeState());

        door.m_boDeath = false;
        castle.PublishDefenseRuntimeSnapshot();
        Assert.Equal(CastleDoorRuntimeState.Closed, castle.GetMainDoorRuntimeState());
        door.m_boGhost = true;
        castle.PublishDefenseRuntimeSnapshot();
        Assert.Equal(CastleDoorRuntimeState.Unavailable, castle.GetMainDoorRuntimeState());
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CastleDefenseUnitRuntimeSnapshot>)destroyed.Archers).Add(
                CastleDefenseUnitRuntimeSnapshot.Empty));
    }

    [Fact]
    public void ProductionDefenseGraphUsesPrivateSlotsAndDetachedSaveSnapshots()
    {
        Type castleType = typeof(TUserCastle);
        foreach (string fieldName in new[]
                 {
                     "_mainDoor",
                     "_leftWall",
                     "_centerWall",
                     "_rightWall",
                     "_archers",
                     "_guards",
                     "_palaceDoorStatus"
                 })
        {
            FieldInfo? field = castleType.GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            Assert.True(field!.IsPrivate);
        }

        foreach (PropertyInfo property in typeof(CastleDefenseLayoutSnapshot)
                     .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                     .Concat(typeof(CastleDefenseRuntimeSnapshot)
                         .GetProperties(BindingFlags.Instance | BindingFlags.Public)))
        {
            Assert.False(typeof(TBaseObject).IsAssignableFrom(property.PropertyType));
        }

        string root = FindRepositoryRoot();
        string castleConf = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Castle", "CastleConfManager.cs"));
        string userEngine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        foreach (string forbidden in new[] { "BaseObject", "m_WAbil", "m_boDeath", "m_boGhost", "m_boOpened" })
        {
            Assert.DoesNotContain(forbidden, castleConf, StringComparison.Ordinal);
        }
        Assert.Contains("GetDefenseLayoutSnapshot()", castleConf, StringComparison.Ordinal);
        Assert.Contains("GetDefenseRuntimeSnapshot()", castleConf, StringComparison.Ordinal);
        Assert.Contains("PublishDefenseRuntimeSnapshots()", userEngine, StringComparison.Ordinal);

        string currentTest = Path.Combine(
            root,
            "tests", "GameSvr.ScriptCompatibilityTests",
            "Phase3CastleDefenseSnapshotAcceptanceTests.cs");
        string[] legacySymbols =
        {
            "m_MainDoor",
            "m_LeftWall",
            "m_CenterWall",
            "m_RightWall",
            "m_Archer",
            "m_Guard",
            "m_DoorStatus",
            "TObjUnit",
            "TDefenseUnit"
        };
        string[] externalReferences = Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(
                Path.Combine("ScriptSystem", "ReferenceOpenMir2"),
                StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.EnumerateFiles(
                Path.Combine(root, "tests", "GameSvr.ScriptCompatibilityTests"),
                "*.cs",
                SearchOption.AllDirectories).Where(path =>
                !path.Equals(currentTest, StringComparison.OrdinalIgnoreCase)))
            .Where(path =>
            {
                string source = File.ReadAllText(path);
                return legacySymbols.Any(symbol => source.Contains(symbol, StringComparison.Ordinal));
            })
            .ToArray();
        Assert.Empty(externalReferences);
    }

    private static GlobalDomainRuntimeService CreateRuntime()
    {
        return new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(32, TimeSpan.FromHours(1), 32),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
