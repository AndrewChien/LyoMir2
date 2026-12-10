using SystemModule;
using SystemModule.Common;
using GameSvr.Runtime;

namespace GameSvr
{
    public class AssociationManager
    {
        private readonly GlobalDomainRuntimeService _runtime;
        private readonly List<Association> _guilds = new();
        private readonly SemaphoreSlim _persistenceGate = new(1, 1);
        private Association[] _guildSnapshot = Array.Empty<Association>();

        public bool AddGuild(string sGuildName, string sChief)
        {
            TPlayObject chief = M2Share.UserEngine?.GetPlayObject(sChief);
            Association guild = ExecuteGuildStateWrite(
                "add-guild",
                () => AddGuildCore(sGuildName, sChief, chief));
            if (guild == null)
            {
                return false;
            }

            guild.SaveGuildInfoFile();
            SaveGuildListFile();
            return true;
        }

        private Association AddGuildCore(string guildName, string chiefName, TPlayObject chief)
        {
            if (!M2Share.CheckGuildName(guildName) || FindGuildCore(guildName) != null)
            {
                return null;
            }

            var guild = new Association(guildName);
            guild.SetGuildInfoWithResolvedChief(chiefName, chief);
            _guilds.Add(guild);
            PublishSnapshot();
            return guild;
        }

        public bool DelGuild(string sGuildName)
        {
            Association guild = Snapshot().FirstOrDefault(candidate =>
                string.Equals(candidate.sGuildName, sGuildName, StringComparison.OrdinalIgnoreCase));
            if (guild == null || guild.GetRosterSnapshot().Ranks.Count > 1)
            {
                return false;
            }

            guild.BackupGuildFile();
            bool removed = ExecuteGuildStateWrite("delete-guild", () => RemoveGuildCore(guild));
            if (removed)
            {
                SaveGuildListFile();
            }
            return removed;
        }

        public void ClearGuildInf()
        {
            ExecuteGuildStateWrite("clear-guilds", () =>
            {
                _guilds.Clear();
                PublishSnapshot();
            });
        }

        public AssociationManager()
            : this(M2Share.RuntimeServices.GlobalDomains)
        {
        }

        internal AssociationManager(GlobalDomainRuntimeService runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        public Association FindGuild(string sGuildName)
        {
            Association[] snapshot = Snapshot();
            for (var i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i].sGuildName == sGuildName)
                {
                    return snapshot[i];
                }
            }
            return null;
        }

        public IList<Association> GetGuildsSnapshot()
        {
            return new List<Association>(Snapshot());
        }

        public void LoadGuildInfo()
        {
            if (!File.Exists(M2Share.g_Config.sGuildFile))
            {
                M2Share.ErrorMessage("行会信息文件未找到!!!");
                return;
            }

            using var loadList = new StringList();
            loadList.LoadFromFile(M2Share.g_Config.sGuildFile);
            var candidates = new List<Association>(loadList.Count);
            for (var index = 0; index < loadList.Count; index++)
            {
                string guildName = loadList[index].Trim();
                if (guildName.Length > 0)
                {
                    candidates.Add(new Association(guildName));
                }
            }

            Association[] existing = Snapshot();
            Association ResolveGuild(string guildName)
            {
                for (var index = 0; index < candidates.Count; index++)
                {
                    if (candidates[index].sGuildName == guildName)
                    {
                        return candidates[index];
                    }
                }

                for (var index = 0; index < existing.Length; index++)
                {
                    if (existing[index].sGuildName == guildName)
                    {
                        return existing[index];
                    }
                }

                return null;
            }

            var prepared = new List<(Association Guild, PreparedGuildLoadCandidate Candidate)>(candidates.Count);
            var skippedInvalidGuild = false;
            for (var index = 0; index < candidates.Count; index++)
            {
                Association guild = candidates[index];
                PreparedGuildLoadCandidate candidate = guild.PrepareGuildLoadCandidate(ResolveGuild);
                if (candidate.FileLoaded)
                {
                    prepared.Add((guild, candidate));
                    continue;
                }

                M2Share.ErrorMessage(guild.sGuildName + " 读取出错!!!");
                skippedInvalidGuild = true;
            }

            ExecuteGuildStateWrite("load-guilds", () =>
            {
                for (var index = 0; index < prepared.Count; index++)
                {
                    (Association guild, PreparedGuildLoadCandidate candidate) = prepared[index];
                    guild.ApplyPreparedGuildLoadCore(candidate);
                    _guilds.Add(guild);
                }
                PublishSnapshot();
            });

            if (skippedInvalidGuild)
            {
                SaveGuildListFile();
            }

            M2Share.MainOutMessage(
                $"已读取 [{Snapshot().Length}] 个行会信息...",
                messageColor: ConsoleColor.Green);
        }

        public Association MemberOfGuild(string sName)
        {
            Association[] snapshot = Snapshot();
            for (var i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i].IsMember(sName))
                {
                    return snapshot[i];
                }
            }
            return null;
        }

        private void SaveGuildListFile()
        {
            if (M2Share.nServerIndex != 0)
            {
                return;
            }

            _persistenceGate.Wait();
            try
            {
                Association[] snapshot = Snapshot();
                using var saveList = new StringList();
                for (var index = 0; index < snapshot.Length; index++)
                {
                    saveList.Add(snapshot[index].sGuildName);
                }
                try
                {
                    saveList.SaveToFile(M2Share.g_Config.sGuildFile);
                }
                catch
                {
                    M2Share.MainOutMessage("行会信息保存失败!!!");
                }
            }
            finally
            {
                _persistenceGate.Release();
            }
        }

        public void Run()
        {
            int now = HUtil32.GetTickCount();
            for (var i = 0; i < _guilds.Count; i++)
            {
                Association guild = _guilds[i];
                GuildWarExpirationCommitResult commit = guild.ExpireWars(now);
                if (commit.HasExpiredWars)
                {
                    _runtime.EnqueuePostCommit(
                        "guild",
                        "expire-war-effects:" + guild.sGuildName,
                        () => guild.ApplyGuildWarExpirationSideEffects(commit));
                }
                guild.CheckSaveGuildFile();
            }
        }

        internal bool TryAddGuildForValidation(Association guild)
        {
            ArgumentNullException.ThrowIfNull(guild);
            return ExecuteGuildStateWrite("validation-add-guild", () =>
            {
                if (FindGuildCore(guild.sGuildName) != null)
                {
                    return false;
                }

                _guilds.Add(guild);
                PublishSnapshot();
                return true;
            });
        }

        internal bool TryRemoveGuildForValidation(Association guild)
        {
            ArgumentNullException.ThrowIfNull(guild);
            return ExecuteGuildStateWrite("validation-remove-guild", () => RemoveGuildCore(guild));
        }

        private bool RemoveGuildCore(Association guild)
        {
            int index = _guilds.IndexOf(guild);
            if (index < 0)
            {
                return false;
            }

            _guilds.RemoveAt(index);
            PublishSnapshot();
            return true;
        }

        private Association FindGuildCore(string guildName)
        {
            for (var index = 0; index < _guilds.Count; index++)
            {
                if (_guilds[index].sGuildName == guildName)
                {
                    return _guilds[index];
                }
            }

            return null;
        }

        private Association[] Snapshot() => Volatile.Read(ref _guildSnapshot);

        private void PublishSnapshot()
        {
            Volatile.Write(ref _guildSnapshot, _guilds.ToArray());
        }

        private TResult ExecuteGuildStateWrite<TResult>(string reason, Func<TResult> action)
        {
            return _runtime.ExecuteStateWrite("guild-registry", reason, action);
        }

        private void ExecuteGuildStateWrite(string reason, Action action)
        {
            _runtime.ExecuteStateWrite("guild-registry", reason, action);
        }
    }
}
