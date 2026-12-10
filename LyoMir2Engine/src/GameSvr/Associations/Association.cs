using SystemModule;
using SystemModule.Common;
using GameSvr.Runtime;

namespace GameSvr
{
    /// <summary>
    /// 公会系统
    /// </summary>
    public class Association
    {
        public int Count => GetMemberCount();

        public bool IsFull => GetMemgerIsFull();

        public int BuildPoint
        {
            get => Volatile.Read(ref _buildPoint);
            set => SetBuildPoint(value);
        }

        public int Aurae
        {
            get => Volatile.Read(ref _aurae);
            set => SetAuraePoint(value);
        }

        public int Stability
        {
            get => Volatile.Read(ref _stability);
            set => SetStabilityPoint(value);
        }

        public int Flourishing
        {
            get => Volatile.Read(ref _flourishing);
            set => SetFlourishPoint(value);
        }

        public int ChiefItemCount
        {
            get => Volatile.Read(ref _chiefItemCount);
            set => SetChiefItemCount(value);
        }

        public long Experience
        {
            get => Interlocked.Read(ref _experience);
            set => SetExperience(value);
        }

        /// <summary>
        /// 行会名称
        /// </summary>
        public string sGuildName;
        /// <summary>
        /// 职位列表
        /// </summary>
        private List<TGuildRank> m_RankList = null;
        public int nContestPoint => Volatile.Read(ref _contestPoint);
        public bool boTeamFight => Volatile.Read(ref _teamFight) != 0;
        public bool m_boEnableAuthAlly
        {
            get => Volatile.Read(ref _enableAuthAlly) != 0;
            set => ExecuteGuildStateWrite(
                "set-ally-authorization",
                () => Volatile.Write(ref _enableAuthAlly, value ? 1 : 0));
        }
        public int dwSaveTick = 0;
        public bool boChanged = false;
        /// <summary>
        /// 建筑度
        /// </summary>
        public int m_nBuildPoint
        {
            get => BuildPoint;
            set => SetBuildPoint(value);
        }
        /// <summary>
        /// 人气度
        /// </summary>        
        public int m_nAurae
        {
            get => Aurae;
            set => SetAuraePoint(value);
        }
        /// <summary>
        /// 安定度
        /// </summary>        
        public int m_nStability
        {
            get => Stability;
            set => SetStabilityPoint(value);
        }
        /// <summary>
        /// 繁荣度
        /// </summary>        
        public int m_nFlourishing
        {
            get => Flourishing;
            set => SetFlourishPoint(value);
        }
        public int m_nChiefItemCount
        {
            get => ChiefItemCount;
            set => SetChiefItemCount(value);
        }
        public long m_lExperience
        {
            get => Experience;
            set => SetExperience(value);
        }
        private readonly GuildConf _guildConf;
        private readonly GlobalDomainRuntimeService _runtime;
        private readonly List<string> _notices;
        private readonly List<TWarGuild> _guildWars;
        private readonly List<Association> _allies;
        private readonly List<string> _contestMembers;
        private readonly Dictionary<string, TDynamicVar> _dynamicVariables;
        private readonly SemaphoreSlim _persistenceGate = new(1, 1);
        private GuildRosterSnapshot _rosterSnapshot = GuildRosterSnapshot.Empty;
        private GuildRelationsSnapshot _relationsSnapshot = GuildRelationsSnapshot.Empty;
        private GuildDynamicVariablesSnapshot _dynamicVariablesSnapshot = GuildDynamicVariablesSnapshot.Empty;
        private int _contestPoint;
        private int _teamFight;
        private int _enableAuthAlly;
        private int _buildPoint;
        private int _aurae;
        private int _stability;
        private int _flourishing;
        private int _chiefItemCount;
        private long _experience;

        private void ClearRank()
        {
            for (var i = 0; i < m_RankList.Count; i++)
            {
                m_RankList[i] = null;
            }
            m_RankList.Clear();
        }

        public Association(string sName)
            : this(sName, M2Share.RuntimeServices.GlobalDomains, createGuildConfig: true)
        {
        }

        internal Association(string sName, GlobalDomainRuntimeService runtime)
            : this(sName, runtime, createGuildConfig: false)
        {
        }

        private Association(string sName, GlobalDomainRuntimeService runtime, bool createGuildConfig)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            sGuildName = sName;
            _notices = new List<string>();
            _guildWars = new List<TWarGuild>();
            _allies = new List<Association>();
            m_RankList = new List<TGuildRank>();
            _contestMembers = new List<string>();
            dwSaveTick = 0;
            boChanged = false;
            _contestPoint = 0;
            _teamFight = 0;
            _enableAuthAlly = 0;
            _buildPoint = 0;
            _aurae = 0;
            _stability = 0;
            _flourishing = 0;
            _chiefItemCount = 0;
            _experience = 0;
            _dynamicVariables = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            if (createGuildConfig)
            {
                var sFileName = M2Share.g_Config.sGuildDir + sName + ".ini";
                _guildConf = new GuildConf(sName, sFileName);
            }
            PublishRosterSnapshotCore();
            PublishRelationsSnapshotCore();
            PublishDynamicVariablesSnapshotCore();
        }

        public bool DelAllyGuild(Association Guild)
        {
            if (Guild == null)
            {
                return false;
            }

            bool removed = ExecuteGuildStateWrite("remove-ally", () => RemoveAllyCore(Guild));
            if (removed) SaveGuildInfoFile();
            return removed;
        }

        public bool IsAllyGuild(Association Guild)
        {
            if (Guild == null)
            {
                return false;
            }

            IReadOnlyList<Association> allies = GetRelationsSnapshot().Allies;
            for (var i = 0; i < allies.Count; i++)
            {
                if (allies[i] == Guild) return true;
            }
            return false;
        }

        public bool IsMember(string sName)
        {
            GuildRosterSnapshot snapshot = GetRosterSnapshot();
            for (var i = 0; i < snapshot.Ranks.Count; i++)
            {
                GuildRankSnapshot rank = snapshot.Ranks[i];
                for (var j = 0; j < rank.Members.Count; j++)
                {
                    if (string.Equals(rank.Members[j].MemberName, sName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool IsWarGuild(Association Guild)
        {
            if (Guild == null)
            {
                return false;
            }

            IReadOnlyList<GuildWarSnapshot> wars = GetRelationsSnapshot().Wars;
            for (var i = 0; i < wars.Count; i++)
            {
                if (wars[i].Guild == Guild) return true;
            }
            return false;
        }

        public bool LoadGuild()
        {
            PreparedGuildLoadCandidate candidate = PrepareGuildLoadCandidate(
                guildName => M2Share.GuildManager?.FindGuild(guildName));
            return ExecuteGuildStateWrite("load-guild", () => ApplyPreparedGuildLoadCore(candidate));
        }

        public bool LoadGuildFile(string sGuildFileName)
        {
            if (!TryReadGuildLoadCandidate(sGuildFileName, out GuildLoadCandidate candidate))
            {
                return false;
            }

            return ExecuteGuildStateWrite(
                "load-guild-file",
                () =>
                {
                    ApplyGuildLoadCore(candidate);
                    return true;
                });
        }

        private static bool TryReadGuildLoadCandidate(
            string guildFileName,
            out GuildLoadCandidate candidate)
        {
            return TryReadGuildLoadCandidate(
                guildFileName,
                guildName => M2Share.GuildManager?.FindGuild(guildName),
                memberName => M2Share.UserEngine?.GetPlayObject(memberName),
                out candidate);
        }

        private static bool TryReadGuildLoadCandidate(
            string guildFileName,
            Func<string, Association> findGuild,
            Func<string, TPlayObject> findPlayer,
            out GuildLoadCandidate candidate)
        {
            string fileName = Path.Combine(M2Share.g_Config.sGuildDir, guildFileName);
            if (!File.Exists(fileName))
            {
                candidate = null;
                return false;
            }

            using var loadList = new StringList();
            loadList.LoadFromFile(fileName);
            var lines = new string[loadList.Count];
            for (var index = 0; index < lines.Length; index++)
            {
                lines[index] = loadList[index];
            }

            candidate = ParseGuildLoadCandidate(
                lines,
                findGuild,
                findPlayer,
                HUtil32.GetTickCount());
            return true;
        }

        internal PreparedGuildLoadCandidate PrepareGuildLoadCandidate(
            Func<string, Association> findGuild)
        {
            ArgumentNullException.ThrowIfNull(findGuild);
            bool fileLoaded = TryReadGuildLoadCandidate(
                sGuildName + ".txt",
                findGuild,
                memberName => M2Share.UserEngine?.GetPlayObject(memberName),
                out GuildLoadCandidate guildCandidate);
            GuildConfigurationLoadCandidate? configuration = _guildConf?.ReadLoadCandidate(
                CaptureGuildConfigurationDefaults());
            return new PreparedGuildLoadCandidate(fileLoaded, guildCandidate, configuration);
        }

        internal bool ApplyPreparedGuildLoadCore(PreparedGuildLoadCandidate candidate)
        {
            if (candidate.FileLoaded)
            {
                ApplyGuildLoadCore(candidate.Guild);
            }

            if (candidate.Configuration.HasValue)
            {
                ApplyGuildConfigurationCore(candidate.Configuration.Value);
            }

            return candidate.FileLoaded;
        }

        internal static GuildLoadCandidate ParseGuildLoadCandidate(
            IReadOnlyList<string> lines,
            Func<string, Association> findGuild,
            Func<string, TPlayObject> findPlayer,
            int loadTick)
        {
            ArgumentNullException.ThrowIfNull(lines);
            ArgumentNullException.ThrowIfNull(findGuild);
            ArgumentNullException.ThrowIfNull(findPlayer);
            var notices = new List<string>();
            var wars = new List<GuildWarLoadCandidate>();
            var allies = new List<Association>();
            var ranks = new List<GuildLoadRankBuilder>();
            var line = string.Empty;
            var token = string.Empty;
            var value = string.Empty;
            var pendingRankName = string.Empty;
            var section = 0;
            var pendingRankNo = 0;
            GuildLoadRankBuilder currentRank = null;
            for (var lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                line = lines[lineIndex] ?? string.Empty;
                if (line.Length == 0 || line[0] == ';')
                {
                    continue;
                }

                if (line[0] != '+')
                {
                    if (line == M2Share.g_Config.sGuildNotice)
                    {
                        section = 1;
                    }
                    if (line == M2Share.g_Config.sGuildWar)
                    {
                        section = 2;
                    }
                    if (line == M2Share.g_Config.sGuildAll)
                    {
                        section = 3;
                    }
                    if (line == M2Share.g_Config.sGuildMember)
                    {
                        section = 4;
                    }
                    if (line[0] == '#')
                    {
                        line = line.Substring(1);
                        line = HUtil32.GetValidStr3(line, ref token, new[] { ' ', ',' });
                        pendingRankNo = HUtil32.Str_ToInt(token, 0);
                        pendingRankName = line.Trim();
                        currentRank = null;
                    }
                    continue;
                }

                line = line.Substring(1);
                switch (section)
                {
                    case 1:
                        notices.Add(line);
                        break;
                    case 2:
                        while (line.Length > 0)
                        {
                            line = HUtil32.GetValidStr3(line, ref token, new[] { ' ', ',' });
                            if (token.Length == 0)
                            {
                                break;
                            }

                            line = HUtil32.GetValidStr3(line, ref value, new[] { ' ', ',' });
                            Association warGuild = findGuild(token);
                            if (warGuild != null)
                            {
                                wars.Add(new GuildWarLoadCandidate(
                                    warGuild,
                                    loadTick,
                                    HUtil32.Str_ToInt(value.Trim(), 0)));
                            }
                        }
                        break;
                    case 3:
                        while (line.Length > 0)
                        {
                            line = HUtil32.GetValidStr3(line, ref token, new[] { ' ', ',' });
                            line = HUtil32.GetValidStr3(line, ref value, new[] { ' ', ',' });
                            if (token.Length == 0)
                            {
                                break;
                            }

                            Association ally = findGuild(token);
                            if (ally != null)
                            {
                                allies.Add(ally);
                            }
                        }
                        break;
                    case 4:
                        if (pendingRankNo > 0 && pendingRankName.Length > 0)
                        {
                            if (pendingRankName.Length > 30)
                            {
                                pendingRankName = pendingRankName.Substring(
                                    0,
                                    Math.Min(pendingRankName.Length, M2Share.g_Config.nGuildRankNameLen));
                            }

                            if (currentRank == null)
                            {
                                currentRank = new GuildLoadRankBuilder(pendingRankNo, pendingRankName);
                                ranks.Add(currentRank);
                            }

                            while (line.Length > 0)
                            {
                                line = HUtil32.GetValidStr3(line, ref token, new[] { ' ', ',' });
                                if (string.IsNullOrEmpty(token))
                                {
                                    break;
                                }

                                currentRank.Members.Add(new GuildMemberUpdateCandidate(
                                    token,
                                    findPlayer(token)));
                            }
                        }
                        break;
                }
            }

            return new GuildLoadCandidate(
                notices,
                wars,
                allies,
                ranks.Select(rank => new GuildRankUpdateCandidate(
                        rank.RankNo,
                        rank.RankName,
                        rank.Members))
                    .ToArray());
        }

        private void ApplyGuildLoadCore(GuildLoadCandidate candidate)
        {
            ClearRank();
            _notices.Clear();
            _guildWars.Clear();
            _allies.Clear();
            for (var rankIndex = 0; rankIndex < candidate.Ranks.Count; rankIndex++)
            {
                GuildRankUpdateCandidate rank = candidate.Ranks[rankIndex];
                m_RankList.Add(new TGuildRank
                {
                    nRankNo = rank.RankNo,
                    sRankName = rank.RankName,
                    MemberList = rank.Members.Select(member => new TGuildMember
                        {
                            sMemberName = member.MemberName,
                            PlayObject = member.PlayObject
                        })
                        .ToList()
                });
            }

            _notices.AddRange(candidate.Notices);
            for (var warIndex = 0; warIndex < candidate.Wars.Count; warIndex++)
            {
                GuildWarLoadCandidate war = candidate.Wars[warIndex];
                _guildWars.Add(new TWarGuild
                {
                    Guild = war.Guild,
                    dwWarTick = war.StartTick,
                    dwWarTime = war.Duration
                });
            }
            _allies.AddRange(candidate.Allies);
            PublishRosterSnapshotCore();
            PublishRelationsSnapshotCore();
        }

        private GuildConfigurationLoadCandidate CaptureGuildConfigurationDefaults()
        {
            return new GuildConfigurationLoadCandidate(
                BuildPoint,
                Aurae,
                Stability,
                Flourishing,
                ChiefItemCount,
                Experience);
        }

        private void ApplyGuildConfigurationCore(GuildConfigurationLoadCandidate candidate)
        {
            _buildPoint = candidate.BuildPoint;
            _aurae = candidate.Aurae;
            _stability = candidate.Stability;
            _flourishing = candidate.Flourishing;
            _chiefItemCount = candidate.ChiefItemCount;
            _experience = candidate.Experience;
        }

        public void RefMemberName()
        {
            RefMemberName(GetRosterSnapshot());
        }

        private static void RefMemberName(GuildRosterSnapshot snapshot)
        {
            for (var i = 0; i < snapshot.Ranks.Count; i++)
            {
                GuildRankSnapshot rank = snapshot.Ranks[i];
                for (var j = 0; j < rank.Members.Count; j++)
                {
                    rank.Members[j].PlayObject?.RefShowName();
                }
            }
        }

        public void SaveGuildInfoFile()
        {
            TrySaveGuildInfoFile();
        }

        public bool TrySaveGuildInfoFile()
        {
            _persistenceGate.Wait();
            try
            {
                if (M2Share.nServerIndex == 0)
                {
                    return SaveGuildFile(M2Share.g_Config.sGuildDir + sGuildName + ".txt")
                        && SaveGuildConfig();
                }

                return SaveGuildFile(M2Share.g_Config.sGuildDir + sGuildName + '.' + M2Share.nServerIndex);
            }
            finally
            {
                _persistenceGate.Release();
            }
        }

        private bool SaveGuildConfig()
        {
            try
            {
                _guildConf.SaveGuildConfig(this);
                return true;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("保存行会配置失败!!! " + sGuildName + " " + ex.Message);
                return false;
            }
        }

        private bool SaveGuildFile(string sFileName)
        {
            return SaveGuildFile(sFileName, GetRosterSnapshot(), GetRelationsSnapshot());
        }

        private static bool SaveGuildFile(
            string sFileName,
            GuildRosterSnapshot roster,
            GuildRelationsSnapshot relations)
        {
            StringList SaveList = new StringList();
            SaveList.Add(M2Share.g_Config.sGuildNotice);
            long n14 = 0;
            for (var i = 0; i < relations.Notices.Count; i++)
            {
                SaveList.Add("+" + relations.Notices[i]);
            }
            SaveList.Add(" ");
            SaveList.Add(M2Share.g_Config.sGuildWar);
            for (var i = 0; i < relations.Wars.Count; i++)
            {
                GuildWarSnapshot war = relations.Wars[i];
                n14 = war.Duration - (HUtil32.GetTickCount() - war.StartTick);
                if (n14 <= 0)
                {
                    continue;
                }
                SaveList.Add("+" + war.Guild.sGuildName + ' ' + n14);
            }
            SaveList.Add(" ");
            SaveList.Add(M2Share.g_Config.sGuildAll);
            for (var i = 0; i < relations.Allies.Count; i++)
            {
                SaveList.Add("+" + relations.Allies[i].sGuildName);
            }
            SaveList.Add(" ");
            SaveList.Add(M2Share.g_Config.sGuildMember);
            for (var i = 0; i < roster.Ranks.Count; i++)
            {
                GuildRankSnapshot rank = roster.Ranks[i];
                SaveList.Add("#" + rank.RankNo + ' ' + rank.RankName);
                for (var j = 0; j < rank.Members.Count; j++)
                {
                    SaveList.Add("+" + rank.Members[j].MemberName);
                }
            }
            try
            {
                SaveList.SaveToFile(sFileName);
                return true;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("保存行会信息失败!!! " + sFileName + " " + ex.Message);
                return false;
            }
        }

        public void SendGuildMsg(string sMsg)
        {
            SendGuildMsg(sMsg, GetRosterSnapshot());
        }

        private void SendGuildMsg(string sMsg, GuildRosterSnapshot snapshot)
        {
            try
            {
                if (M2Share.g_Config.boShowPreFixMsg)
                {
                    sMsg = M2Share.g_Config.sGuildMsgPreFix + sMsg;
                }
                for (var i = 0; i < snapshot.Ranks.Count; i++)
                {
                    GuildRankSnapshot rank = snapshot.Ranks[i];
                    for (var j = 0; j < rank.Members.Count; j++)
                    {
                        TPlayObject playObject = rank.Members[j].PlayObject;
                        if (playObject == null)
                        {
                            continue;
                        }
                        if (playObject.m_boBanGuildChat)
                        {
                            playObject.SendMsg(playObject, Grobal2.RM_GUILDMESSAGE, 0, M2Share.g_Config.btGuildMsgFColor, M2Share.g_Config.btGuildMsgBColor, 0, sMsg);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage("[Exceptiion] TGuild.SendGuildMsg GuildName = " + sGuildName + " Msg = " + sMsg);
                M2Share.ErrorMessage(e.Message);
            }
        }

        public bool SetGuildInfo(string sChief)
        {
            TPlayObject chief = M2Share.UserEngine?.GetPlayObject(sChief);
            bool initialized = ExecuteGuildStateWrite(
                "set-guild-info",
                () => SetGuildInfoWithResolvedChief(sChief, chief));
            if (initialized)
            {
                SaveGuildInfoFile();
            }

            return true;
        }

        internal bool SetGuildInfoWithResolvedChief(string chiefName, TPlayObject chief)
        {
            if (m_RankList.Count == 0)
            {
                var guildRank = new TGuildRank
                {
                    nRankNo = 1,
                    sRankName = M2Share.g_Config.sGuildChief,
                    MemberList = new List<TGuildMember>()
                };
                guildRank.MemberList.Add(new TGuildMember { sMemberName = chiefName, PlayObject = chief });
                m_RankList.Add(guildRank);
                PublishRosterSnapshotCore();
                return true;
            }
            return false;
        }

        public string GetRankName(TPlayObject PlayObject, ref int nRankNo)
        {
            if (PlayObject == null)
            {
                return string.Empty;
            }

            GuildRosterSnapshot snapshot = GetRosterSnapshot();
            for (var i = 0; i < snapshot.Ranks.Count; i++)
            {
                GuildRankSnapshot rank = snapshot.Ranks[i];
                for (var j = 0; j < rank.Members.Count; j++)
                {
                    if (string.Equals(
                        rank.Members[j].MemberName,
                        PlayObject.m_sCharName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        ExecuteGuildStateWrite(
                            "bind-online-member",
                            () => BindMemberCore(PlayObject.m_sCharName, PlayObject));
                        nRankNo = rank.RankNo;
                        PlayObject.SendMsg(PlayObject, Grobal2.RM_CHANGEGUILDNAME, 0, 0, 0, 0, "");
                        return rank.RankName;
                    }
                }
            }
            return string.Empty;
        }

        /// <summary>
        /// 获取会长名称
        /// </summary>
        /// <returns></returns>
        public string GetChiefName()
        {
            GuildRosterSnapshot snapshot = GetRosterSnapshot();
            if (snapshot.Ranks.Count <= 0)
            {
                return string.Empty;
            }
            GuildRankSnapshot rank = snapshot.Ranks[0];
            if (rank.Members.Count <= 0)
            {
                return string.Empty;
            }
            return rank.Members[0].MemberName;
        }

        public void CheckSaveGuildFile()
        {
            if (boChanged && (HUtil32.GetTickCount() - dwSaveTick) > 30 * 1000)
            {
                boChanged = false;
                SaveGuildInfoFile();
            }
        }

        public void DelHumanObj(TPlayObject PlayObject)
        {
            CheckSaveGuildFile();
            if (PlayObject == null) return;
            ExecuteGuildStateWrite(
                "unbind-online-member",
                () => BindMemberCore(PlayObject.m_sCharName, null));
        }

        public void TeamFightWhoDead(string sName)
        {
            if (Volatile.Read(ref _teamFight) == 0)
            {
                return;
            }
            //for (var I = 0; I < TeamFightDeadList.Count; I++)
            //{
            //    if (TeamFightDeadList[I] == sName)
            //    {
            //        n10 = ((int)TeamFightDeadList.Values[I]);
            //        TeamFightDeadList.Values[I] = ((MakeLong(LoWord(n10) + 1, HiWord(n10))) as Object);
            //    }
            //}
        }

        public void TeamFightWhoWinPoint(string sName, int nPoint)
        {
            ExecuteGuildStateWrite("contest-win-point", () =>
            {
                if (_teamFight == 0)
                {
                    return;
                }
                _contestPoint += nPoint;
            });
            //for (var i = 0; i < TeamFightDeadList.Count; i ++ )
            //{
            //    if (TeamFightDeadList[i] == sName)
            //    {
            //        n14 = TeamFightDeadList[i];
            //        TeamFightDeadList[i] = ((MakeLong(LoWord(n14), HiWord(n14) + nPoint)) as Object);
            //    }
            //}
        }

        public void UpdateGuildFile()
        {
            ExecuteGuildStateWrite("publish-legacy-roster-update", () =>
            {
                boChanged = true;
                dwSaveTick = HUtil32.GetTickCount();
                PublishRosterSnapshotCore();
            });
            SaveGuildInfoFile();
        }

        public void BackupGuildFile()
        {
            GuildBackupCommitResult commit = ExecuteGuildStateWrite(
                "backup-guild",
                BackupGuildCore);
            PersistGuildBackup(commit);
            ApplyGuildBackupSideEffects(commit.RosterBefore);
        }

        private GuildBackupCommitResult BackupGuildCore()
        {
            GuildRosterSnapshot rosterBefore = _rosterSnapshot;
            GuildRelationsSnapshot relationsBefore = _relationsSnapshot;
            GuildDynamicVariablesSnapshot dynamicVariablesBefore = _dynamicVariablesSnapshot;

            ClearRank();
            _notices.Clear();
            _guildWars.Clear();
            _allies.Clear();
            _contestMembers.Clear();
            _dynamicVariables.Clear();
            PublishRosterSnapshotCore();
            PublishRelationsSnapshotCore();
            PublishDynamicVariablesSnapshotCore();

            return new GuildBackupCommitResult(
                rosterBefore,
                relationsBefore,
                dynamicVariablesBefore,
                _rosterSnapshot,
                _relationsSnapshot,
                _dynamicVariablesSnapshot);
        }

        private void PersistGuildBackup(GuildBackupCommitResult commit)
        {
            _persistenceGate.Wait();
            try
            {
                if (M2Share.nServerIndex == 0)
                {
                    SaveGuildFile(
                        Path.Combine(
                            M2Share.g_Config.sGuildDir,
                            sGuildName,
                            '.' + HUtil32.GetTickCount() + ".bak"),
                        commit.RosterBefore,
                        commit.RelationsBefore);
                    if (SaveGuildFile(
                            M2Share.g_Config.sGuildDir + sGuildName + ".txt",
                            commit.RosterAfter,
                            commit.RelationsAfter))
                    {
                        SaveGuildConfig();
                    }
                    return;
                }

                SaveGuildFile(
                    M2Share.g_Config.sGuildDir + sGuildName + '.' + M2Share.nServerIndex,
                    commit.RosterAfter,
                    commit.RelationsAfter);
            }
            finally
            {
                _persistenceGate.Release();
            }
        }

        private void ApplyGuildBackupSideEffects(GuildRosterSnapshot roster)
        {
            for (var rankIndex = 0; rankIndex < roster.Ranks.Count; rankIndex++)
            {
                GuildRankSnapshot rank = roster.Ranks[rankIndex];
                for (var memberIndex = 0; memberIndex < rank.Members.Count; memberIndex++)
                {
                    TPlayObject playObject = rank.Members[memberIndex].PlayObject;
                    if (playObject == null || !ReferenceEquals(playObject.m_MyGuild, this))
                    {
                        continue;
                    }

                    playObject.m_MyGuild = null;
                    playObject.RefRankInfo(0, "");
                    playObject.RefShowName();
                }
            }
        }

        public void AddMember(TPlayObject PlayObject)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(PlayObject.m_sCharName))
            {
                return;
            }

            bool added = ExecuteGuildStateWrite(
                "add-member",
                () => AddMemberCore(PlayObject.m_sCharName, PlayObject, M2Share.g_Config.sGuildMemberRank));
            if (added) SaveGuildInfoFile();
        }

        public bool DelMember(string sHumName)
        {
            if (string.IsNullOrWhiteSpace(sHumName))
            {
                return false;
            }

            bool removed = ExecuteGuildStateWrite("remove-member", () => RemoveMemberCore(sHumName));
            if (removed) SaveGuildInfoFile();
            return removed;
        }

        public bool CancelGuld(string sHumName)
        {
            TGuildRank GuildRank;
            if (m_RankList.Count != 1)
            {
                return false;
            }
            GuildRank = m_RankList[0];
            if (GuildRank.MemberList.Count != 1)
            {
                return false;
            }
            if (GuildRank.MemberList[0].sMemberName == sHumName)
            {
                BackupGuildFile();
                return true;
            }
            return false;
        }

        public int UpdateRank(string sRankData)
        {
            int parseResult = ParseGuildRosterUpdateCandidate(
                sRankData ?? string.Empty,
                out GuildRosterUpdateCandidate parsedCandidate);
            if (parseResult != 0)
            {
                return parseResult;
            }

            GuildRosterUpdateCandidate resolvedCandidate = ResolveGuildRosterUpdateCandidate(parsedCandidate);
            GuildRosterUpdateCommitResult commit = ExecuteGuildStateWrite(
                "update-rank",
                () => UpdateRankCore(resolvedCandidate));
            if (commit.ResultCode == 0)
            {
                ApplyRosterUpdateSideEffects(commit.Roster);
                SaveGuildInfoFile();
            }

            return commit.ResultCode;
        }

        internal static int ParseGuildRosterUpdateCandidate(
            string rankData,
            out GuildRosterUpdateCandidate candidate)
        {
            var ranks = new List<GuildRankUpdateBuilder>();
            GuildRankUpdateBuilder currentRank = null;
            var rankInfo = string.Empty;
            var rankNoText = string.Empty;
            var rankName = string.Empty;
            var memberName = string.Empty;
            while (!string.IsNullOrEmpty(rankData))
            {
                rankData = HUtil32.GetValidStr3(rankData, ref rankInfo, new[] { '\r' });
                rankInfo = rankInfo.Trim();
                if (rankInfo.Length == 0)
                {
                    continue;
                }

                if (rankInfo[0] == '#')
                {
                    rankInfo = rankInfo.Substring(1);
                    rankInfo = HUtil32.GetValidStr3(rankInfo, ref rankNoText, new[] { ' ', '<' });
                    rankInfo = HUtil32.GetValidStr3(rankInfo, ref rankName, new[] { '<', '>' });
                    if (rankName.Length > 30)
                    {
                        rankName = rankName.Substring(0, 30);
                    }

                    rankName = rankName.Trim();
                    if (GameSvr.Scripting.EnvirRuntimeDataService.ContainsGuildRankNameFilter(rankName, out _))
                    {
                        candidate = null;
                        return -7;
                    }

                    currentRank = new GuildRankUpdateBuilder(
                        HUtil32.Str_ToInt(rankNoText, 99),
                        rankName);
                    ranks.Add(currentRank);
                    continue;
                }

                if (currentRank == null)
                {
                    continue;
                }

                var count = 0;
                while (!string.IsNullOrEmpty(rankInfo) && count < 10)
                {
                    rankInfo = HUtil32.GetValidStr3(rankInfo, ref memberName, new[] { ' ', ',' });
                    if (!string.IsNullOrEmpty(memberName))
                    {
                        currentRank.MemberNames.Add(memberName);
                    }
                    count++;
                }
            }

            candidate = new GuildRosterUpdateCandidate(
                ranks.Select(rank => new GuildRankUpdateCandidate(
                        rank.RankNo,
                        rank.RankName,
                        rank.MemberNames
                            .Select(name => new GuildMemberUpdateCandidate(name, null))
                            .ToArray()))
                    .ToArray());
            return 0;
        }

        private static GuildRosterUpdateCandidate ResolveGuildRosterUpdateCandidate(
            GuildRosterUpdateCandidate candidate)
        {
            var ranks = new GuildRankUpdateCandidate[candidate.Ranks.Count];
            for (var rankIndex = 0; rankIndex < ranks.Length; rankIndex++)
            {
                GuildRankUpdateCandidate rank = candidate.Ranks[rankIndex];
                var members = new GuildMemberUpdateCandidate[rank.Members.Count];
                for (var memberIndex = 0; memberIndex < members.Length; memberIndex++)
                {
                    string name = rank.Members[memberIndex].MemberName;
                    members[memberIndex] = new GuildMemberUpdateCandidate(
                        name,
                        M2Share.UserEngine?.GetPlayObject(name));
                }

                ranks[rankIndex] = new GuildRankUpdateCandidate(rank.RankNo, rank.RankName, members);
            }

            return new GuildRosterUpdateCandidate(ranks);
        }

        private GuildRosterUpdateCommitResult UpdateRankCore(GuildRosterUpdateCandidate candidate)
        {
            if (RosterMatchesCandidateCore(candidate))
            {
                return new GuildRosterUpdateCommitResult(-1, null);
            }

            if (candidate.Ranks.Count == 0 || candidate.Ranks[0].RankNo != 1)
            {
                return new GuildRosterUpdateCommitResult(-2, null);
            }

            GuildRankUpdateCandidate chiefRank = candidate.Ranks[0];
            if (string.IsNullOrEmpty(chiefRank.RankName))
            {
                return new GuildRosterUpdateCommitResult(-3, null);
            }

            if (chiefRank.Members.Count > 2)
            {
                return new GuildRosterUpdateCommitResult(-4, null);
            }

            if (!chiefRank.Members.Any(member => member.PlayObject != null))
            {
                return new GuildRosterUpdateCommitResult(-5, null);
            }

            if (!HasSameMembersCore(candidate))
            {
                return new GuildRosterUpdateCommitResult(-6, null);
            }

            var rankNumbers = new HashSet<int>();
            for (var rankIndex = 0; rankIndex < candidate.Ranks.Count; rankIndex++)
            {
                int rankNo = candidate.Ranks[rankIndex].RankNo;
                if (rankNo <= 0 || rankNo > 99 || !rankNumbers.Add(rankNo))
                {
                    return new GuildRosterUpdateCommitResult(-7, null);
                }
            }

            var replacement = new List<TGuildRank>(candidate.Ranks.Count);
            for (var rankIndex = 0; rankIndex < candidate.Ranks.Count; rankIndex++)
            {
                GuildRankUpdateCandidate rank = candidate.Ranks[rankIndex];
                var members = new List<TGuildMember>(rank.Members.Count);
                for (var memberIndex = 0; memberIndex < rank.Members.Count; memberIndex++)
                {
                    GuildMemberUpdateCandidate member = rank.Members[memberIndex];
                    members.Add(new TGuildMember
                    {
                        sMemberName = member.MemberName,
                        PlayObject = member.PlayObject
                    });
                }

                replacement.Add(new TGuildRank
                {
                    nRankNo = rank.RankNo,
                    sRankName = rank.RankName,
                    MemberList = members
                });
            }

            ClearRank();
            m_RankList = replacement;
            MarkRosterChangedCore();
            return new GuildRosterUpdateCommitResult(0, _rosterSnapshot);
        }

        private bool RosterMatchesCandidateCore(GuildRosterUpdateCandidate candidate)
        {
            if (m_RankList.Count != candidate.Ranks.Count)
            {
                return false;
            }

            for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
            {
                TGuildRank current = m_RankList[rankIndex];
                GuildRankUpdateCandidate candidateRank = candidate.Ranks[rankIndex];
                if (current == null
                    || current.nRankNo != candidateRank.RankNo
                    || !string.Equals(current.sRankName, candidateRank.RankName, StringComparison.Ordinal)
                    || current.MemberList == null
                    || current.MemberList.Count != candidateRank.Members.Count)
                {
                    return false;
                }

                for (var memberIndex = 0; memberIndex < current.MemberList.Count; memberIndex++)
                {
                    if (!string.Equals(
                            current.MemberList[memberIndex]?.sMemberName,
                            candidateRank.Members[memberIndex].MemberName,
                            StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool HasSameMembersCore(GuildRosterUpdateCandidate candidate)
        {
            var memberCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var currentCount = 0;
            for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
            {
                IList<TGuildMember> members = m_RankList[rankIndex]?.MemberList;
                if (members == null)
                {
                    continue;
                }

                for (var memberIndex = 0; memberIndex < members.Count; memberIndex++)
                {
                    string name = members[memberIndex]?.sMemberName ?? string.Empty;
                    memberCounts.TryGetValue(name, out int count);
                    memberCounts[name] = count + 1;
                    currentCount++;
                }
            }

            var candidateCount = 0;
            for (var rankIndex = 0; rankIndex < candidate.Ranks.Count; rankIndex++)
            {
                IReadOnlyList<GuildMemberUpdateCandidate> members = candidate.Ranks[rankIndex].Members;
                for (var memberIndex = 0; memberIndex < members.Count; memberIndex++)
                {
                    string name = members[memberIndex].MemberName;
                    if (!memberCounts.TryGetValue(name, out int count) || count == 0)
                    {
                        return false;
                    }

                    memberCounts[name] = count - 1;
                    candidateCount++;
                }
            }

            return currentCount == candidateCount && memberCounts.Values.All(count => count == 0);
        }

        private static void ApplyRosterUpdateSideEffects(GuildRosterSnapshot roster)
        {
            for (var rankIndex = 0; rankIndex < roster.Ranks.Count; rankIndex++)
            {
                GuildRankSnapshot rank = roster.Ranks[rankIndex];
                for (var memberIndex = 0; memberIndex < rank.Members.Count; memberIndex++)
                {
                    TPlayObject playObject = rank.Members[memberIndex].PlayObject;
                    if (playObject == null)
                    {
                        continue;
                    }

                    playObject.RefRankInfo(rank.RankNo, rank.RankName);
                    playObject.RefShowName();
                }
            }
        }

        internal int ApplyRosterUpdateCandidateForValidation(GuildRosterUpdateCandidate candidate)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            return ExecuteGuildStateWrite(
                "validation-update-rank",
                () => UpdateRankCore(candidate)).ResultCode;
        }

        private sealed class GuildRankUpdateBuilder
        {
            internal GuildRankUpdateBuilder(int rankNo, string rankName)
            {
                RankNo = rankNo;
                RankName = rankName;
                MemberNames = new List<string>();
            }

            internal int RankNo { get; }

            internal string RankName { get; }

            internal List<string> MemberNames { get; }
        }

        public bool IsNotWarGuild(Association Guild)
        {
            return !IsWarGuild(Guild);
        }

        public bool RemoveWarGuild(Association Guild)
        {
            if (Guild == null)
            {
                return false;
            }

            bool removed = ExecuteGuildStateWrite("remove-war", () => RemoveWarCore(Guild));
            if (removed)
            {
                RefMemberName();
                UpdateGuildFile();
            }

            return removed;
        }

        public void AllyGuild(Association Guild)
        {
            if (Guild == null)
            {
                return;
            }

            bool added = ExecuteGuildStateWrite("add-ally", () => AddAllyCore(Guild));
            if (added) SaveGuildInfoFile();
        }

        public TWarGuild AddWarGuild(Association Guild)
        {
            if (Guild == null)
            {
                return null;
            }

            int startTick = HUtil32.GetTickCount();
            int duration = M2Share.g_Config.dwGuildWarTime;
            GuildWarWriteResult writeResult = ExecuteGuildStateWrite(
                "upsert-war",
                () => UpsertWarCore(Guild, startTick, duration, rejectAlly: true));
            if (writeResult == GuildWarWriteResult.Rejected)
            {
                return null;
            }

            SendGuildMsg(writeResult == GuildWarWriteResult.Added
                ? "***" + Guild.sGuildName + "行会战争开始(三个小时)"
                : "***" + Guild.sGuildName + "行会战争将持续三个小时。");
            RefMemberName();
            UpdateGuildFile();
            return new TWarGuild
            {
                Guild = Guild,
                dwWarTick = startTick,
                dwWarTime = duration
            };
        }

        internal bool UpsertWarFromMirror(Association guild, int startTick, int duration)
        {
            if (guild == null || duration < 0)
            {
                return false;
            }

            GuildWarWriteResult result = ExecuteGuildStateWrite(
                "mirror-upsert-war",
                () => UpsertWarCore(guild, startTick, duration, rejectAlly: false));
            return result != GuildWarWriteResult.Unchanged;
        }

        internal GuildWarExpirationCommitResult ExpireWars(int now)
        {
            return ExecuteGuildStateWrite("expire-wars", () => ExpireWarsCore(now));
        }

        public void UpdateNotices(IReadOnlyList<string> notices)
        {
            string[] detached = notices?.Select(notice => notice ?? string.Empty).ToArray()
                ?? Array.Empty<string>();
            ExecuteGuildStateWrite("update-notices", () => UpdateNoticesCore(detached));
            SaveGuildInfoFile();
        }

        public void EndGuildWar(Association Guild)
        {
            SendGuildMsg("***" + Guild.sGuildName + "行会战争结束", GetRosterSnapshot());
        }

        internal void ApplyGuildWarExpirationSideEffects(GuildWarExpirationCommitResult commit)
        {
            ArgumentNullException.ThrowIfNull(commit);
            for (var index = 0; index < commit.ExpiredGuilds.Count; index++)
            {
                SendGuildMsg(
                    "***" + commit.ExpiredGuilds[index].sGuildName + "行会战争结束",
                    commit.Roster);
            }
            RefMemberName(commit.Roster);
            SaveGuildInfoFile();
        }

        private int GetMemberCount()
        {
            return GetRosterSnapshot().MemberCount;
        }

        private bool GetMemgerIsFull()
        {
            return Count >= M2Share.g_Config.nGuildMemberMaxLimit;
        }

        public void StartTeamFight()
        {
            ExecuteGuildStateWrite("start-contest", () =>
            {
                _contestPoint = 0;
                _teamFight = 1;
                _contestMembers.Clear();
                PublishRelationsSnapshotCore();
            });
        }

        public void EndTeamFight()
        {
            ExecuteGuildStateWrite("end-contest", () => _teamFight = 0);
        }

        public bool GainExp(uint amount)
        {
            return ExecuteGuildStateWrite("gain-experience", () => GainExpCore(amount));
        }

        private bool GainExpCore(uint amount)
        {
            if (amount == 0)
            {
                return true;
            }

            _experience = long.MaxValue - _experience < amount
                ? long.MaxValue
                : _experience + amount;
            boChanged = true;
            return true;
        }

        public void AddTeamFightMember(string sHumanName)
        {
            if (string.IsNullOrWhiteSpace(sHumanName))
            {
                return;
            }

            ExecuteGuildStateWrite("add-contest-member", () =>
            {
                _contestMembers.Add(sHumanName);
                PublishRelationsSnapshotCore();
            });
        }

        private void SetAuraePoint(int nPoint)
        {
            ExecuteGuildStateWrite("set-aurae", () =>
            {
                _aurae = nPoint;
                boChanged = true;
            });
        }

        private void SetBuildPoint(int nPoint)
        {
            ExecuteGuildStateWrite("set-build-point", () =>
            {
                _buildPoint = nPoint;
                boChanged = true;
            });
        }

        private void SetFlourishPoint(int nPoint)
        {
            ExecuteGuildStateWrite("set-flourishing", () =>
            {
                _flourishing = nPoint;
                boChanged = true;
            });
        }

        private void SetStabilityPoint(int nPoint)
        {
            ExecuteGuildStateWrite("set-stability", () =>
            {
                _stability = nPoint;
                boChanged = true;
            });
        }

        private void SetChiefItemCount(int nPoint)
        {
            ExecuteGuildStateWrite("set-chief-item-count", () =>
            {
                _chiefItemCount = nPoint;
                boChanged = true;
            });
        }

        private void SetExperience(long value)
        {
            ExecuteGuildStateWrite("set-experience", () =>
            {
                _experience = value < 0 ? 0 : value;
                boChanged = true;
            });
        }

        public GuildRosterSnapshot GetRosterSnapshot()
        {
            GuildRosterSnapshot snapshot = Volatile.Read(ref _rosterSnapshot);
            if (snapshot != null)
            {
                return snapshot;
            }

            snapshot = GuildRosterSnapshot.Create(m_RankList);
            Interlocked.CompareExchange(ref _rosterSnapshot, snapshot, null);
            return Volatile.Read(ref _rosterSnapshot) ?? snapshot;
        }

        public GuildRelationsSnapshot GetRelationsSnapshot()
        {
            GuildRelationsSnapshot snapshot = Volatile.Read(ref _relationsSnapshot);
            if (snapshot != null)
            {
                return snapshot;
            }

            snapshot = GuildRelationsSnapshot.Create(_notices, _allies, _guildWars, _contestMembers);
            Interlocked.CompareExchange(ref _relationsSnapshot, snapshot, null);
            return Volatile.Read(ref _relationsSnapshot) ?? snapshot;
        }

        public GuildDynamicVariablesSnapshot GetDynamicVariablesSnapshot()
        {
            GuildDynamicVariablesSnapshot snapshot = Volatile.Read(ref _dynamicVariablesSnapshot);
            if (snapshot != null)
            {
                return snapshot;
            }

            snapshot = GuildDynamicVariablesSnapshot.Create(_dynamicVariables);
            Interlocked.CompareExchange(ref _dynamicVariablesSnapshot, snapshot, null);
            return Volatile.Read(ref _dynamicVariablesSnapshot) ?? snapshot;
        }

        internal bool TryDeclareDynamicVariable(
            string name,
            VarType variableType,
            int integerValue,
            string stringValue)
        {
            if (string.IsNullOrWhiteSpace(name)
                || (variableType != VarType.Integer && variableType != VarType.String))
            {
                return false;
            }

            string detachedName = name;
            string detachedValue = stringValue ?? string.Empty;
            return ExecuteGuildStateWrite(
                "declare-dynamic-variable",
                () => DeclareDynamicVariableCore(
                    detachedName,
                    variableType,
                    integerValue,
                    detachedValue));
        }

        internal GuildDynamicVariableCalculationResult CalculateDynamicVariable(
            string name,
            char operation,
            int integerOperand,
            string stringOperand)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return GuildDynamicVariableCalculationResult.NotFound;
            }

            string detachedName = name;
            string detachedOperand = stringOperand ?? string.Empty;
            return ExecuteGuildStateWrite(
                "calculate-dynamic-variable",
                () => CalculateDynamicVariableCore(
                    detachedName,
                    operation,
                    integerOperand,
                    detachedOperand));
        }

        internal GuildDynamicVariableLoadResult LoadDynamicVariable(
            string name,
            VarType variableType,
            int integerValue,
            string stringValue)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (variableType != VarType.Integer && variableType != VarType.String)
            {
                throw new ArgumentOutOfRangeException(nameof(variableType));
            }

            string detachedName = name;
            string detachedValue = stringValue ?? string.Empty;
            return ExecuteGuildStateWrite(
                "load-dynamic-variable",
                () => LoadDynamicVariableCore(
                    detachedName,
                    variableType,
                    integerValue,
                    detachedValue));
        }

        internal bool TryAddMemberForValidation(string memberName)
        {
            return ExecuteGuildStateWrite(
                "validation-add-member",
                () => AddMemberCore(memberName, null, "Member"));
        }

        internal bool BindMemberForValidation(string memberName, TPlayObject playObject)
        {
            return ExecuteGuildStateWrite(
                "validation-bind-member",
                () => BindMemberCore(memberName, playObject));
        }

        internal void ApplyGuildLoadCandidateForValidation(GuildLoadCandidate candidate)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            ExecuteGuildStateWrite("validation-load-guild", () => ApplyGuildLoadCore(candidate));
        }

        internal void ApplyGuildConfigurationCandidateForValidation(
            GuildConfigurationLoadCandidate candidate)
        {
            ExecuteGuildStateWrite(
                "validation-load-guild-configuration",
                () => ApplyGuildConfigurationCore(candidate));
        }

        internal GuildBackupCommitResult CommitGuildBackupForValidation()
        {
            return ExecuteGuildStateWrite("validation-backup-guild", BackupGuildCore);
        }

        internal bool TryRemoveMemberForValidation(string memberName)
        {
            return ExecuteGuildStateWrite("validation-remove-member", () => RemoveMemberCore(memberName));
        }

        internal void UpdateNoticesForValidation(IReadOnlyList<string> notices)
        {
            string[] detached = notices?.Select(notice => notice ?? string.Empty).ToArray()
                ?? Array.Empty<string>();
            ExecuteGuildStateWrite("validation-update-notices", () => UpdateNoticesCore(detached));
        }

        internal bool TryAddAllyForValidation(Association guild)
        {
            ArgumentNullException.ThrowIfNull(guild);
            return ExecuteGuildStateWrite("validation-add-ally", () => AddAllyCore(guild));
        }

        internal bool TryRemoveAllyForValidation(Association guild)
        {
            ArgumentNullException.ThrowIfNull(guild);
            return ExecuteGuildStateWrite("validation-remove-ally", () => RemoveAllyCore(guild));
        }

        internal bool TryRemoveWarForValidation(Association guild)
        {
            ArgumentNullException.ThrowIfNull(guild);
            return ExecuteGuildStateWrite("validation-remove-war", () => RemoveWarCore(guild));
        }

        internal GuildMemberRenameResult TryRenameMember(
            string oldName,
            string newName,
            TPlayObject playObject)
        {
            return ExecuteGuildStateWrite(
                "rename-member",
                () => RenameMemberCore(oldName, newName, playObject));
        }

        internal GuildMemberTransferResult TransferMemberOutForMasterChange(
            string memberName,
            string chiefRankName)
        {
            return ExecuteGuildStateWrite(
                "transfer-member-out",
                () => TransferMemberOutCore(memberName, chiefRankName));
        }

        internal bool ChangeChief(
            string memberName,
            TPlayObject playObject,
            string chiefRankName,
            string memberRankName,
            bool retainSecondaryChief)
        {
            return ExecuteGuildStateWrite(
                "change-chief",
                () => ChangeChiefCore(
                    memberName,
                    playObject,
                    chiefRankName,
                    memberRankName,
                    retainSecondaryChief));
        }

        internal bool MoveMemberToRank(
            string memberName,
            TPlayObject playObject,
            int rankNo,
            string rankName)
        {
            return ExecuteGuildStateWrite(
                "move-member-rank",
                () => MoveMemberToRankCore(memberName, playObject, rankNo, rankName));
        }

        internal bool TryBindOnlineMember(string memberName, TPlayObject playObject)
        {
            return ExecuteGuildStateWrite(
                "bind-online-member",
                () => BindMemberCore(memberName, playObject));
        }

        private bool AddMemberCore(string memberName, TPlayObject playObject, string rankName)
        {
            if (string.IsNullOrWhiteSpace(memberName) || IsMemberCore(memberName))
            {
                return false;
            }

            TGuildRank memberRank = null;
            for (var index = 0; index < m_RankList.Count; index++)
            {
                if (m_RankList[index]?.nRankNo == 99)
                {
                    memberRank = m_RankList[index];
                    break;
                }
            }

            if (memberRank == null)
            {
                memberRank = new TGuildRank
                {
                    nRankNo = 99,
                    sRankName = rankName ?? string.Empty,
                    MemberList = new List<TGuildMember>()
                };
                m_RankList.Add(memberRank);
            }

            memberRank.MemberList ??= new List<TGuildMember>();
            memberRank.MemberList.Add(new TGuildMember
            {
                PlayObject = playObject,
                sMemberName = memberName
            });
            MarkRosterChangedCore();
            return true;
        }

        private bool RemoveMemberCore(string memberName)
        {
            bool removed = RemoveMembersWithoutPublishCore(memberName);
            if (removed) MarkRosterChangedCore();
            return removed;
        }

        private bool RemoveMembersWithoutPublishCore(string memberName)
        {
            var removed = false;
            for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
            {
                IList<TGuildMember> members = m_RankList[rankIndex]?.MemberList;
                if (members == null)
                {
                    continue;
                }

                for (var memberIndex = members.Count - 1; memberIndex >= 0; memberIndex--)
                {
                    TGuildMember member = members[memberIndex];
                    if (member != null && string.Equals(
                        member.sMemberName,
                        memberName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        members.RemoveAt(memberIndex);
                        removed = true;
                    }
                }
            }

            return removed;
        }

        private bool BindMemberCore(string memberName, TPlayObject playObject)
        {
            for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
            {
                IList<TGuildMember> members = m_RankList[rankIndex]?.MemberList;
                if (members == null)
                {
                    continue;
                }

                for (var memberIndex = 0; memberIndex < members.Count; memberIndex++)
                {
                    TGuildMember member = members[memberIndex];
                    if (member == null || !string.Equals(
                        member.sMemberName,
                        memberName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (ReferenceEquals(member.PlayObject, playObject))
                    {
                        return true;
                    }

                    member.PlayObject = playObject;
                    PublishRosterSnapshotCore();
                    return true;
                }
            }

            return false;
        }

        private GuildMemberRenameResult RenameMemberCore(
            string oldName,
            string newName,
            TPlayObject playObject)
        {
            if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
            {
                return GuildMemberRenameResult.NotFound;
            }

            if (!string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase)
                && IsMemberCore(newName))
            {
                return GuildMemberRenameResult.TargetExists;
            }

            var renamed = false;
            for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
            {
                IList<TGuildMember> members = m_RankList[rankIndex]?.MemberList;
                if (members == null)
                {
                    continue;
                }

                for (var memberIndex = 0; memberIndex < members.Count; memberIndex++)
                {
                    TGuildMember member = members[memberIndex];
                    if (member == null || !string.Equals(
                        member.sMemberName,
                        oldName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    member.sMemberName = newName;
                    member.PlayObject = playObject;
                    renamed = true;
                }
            }

            if (!renamed)
            {
                return GuildMemberRenameResult.NotFound;
            }

            MarkRosterChangedCore();
            return GuildMemberRenameResult.Renamed;
        }

        private GuildMemberTransferResult TransferMemberOutCore(
            string memberName,
            string chiefRankName)
        {
            if (!RemoveMembersWithoutPublishCore(memberName))
            {
                return GuildMemberTransferResult.NotFound;
            }

            if (GetMemberCountCore() == 0)
            {
                m_RankList.Clear();
                m_RankList.Add(CreateRank(1, chiefRankName));
                MarkRosterChangedCore();
                return GuildMemberTransferResult.GuildEmpty;
            }

            TGuildRank chiefRank = FindRankCore(1);
            if (chiefRank?.MemberList == null || chiefRank.MemberList.Count == 0)
            {
                chiefRank = EnsureRankCore(1, chiefRankName, insertAtStart: true);
                for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
                {
                    TGuildRank rank = m_RankList[rankIndex];
                    if (rank == null || rank.nRankNo == 1 || rank.MemberList == null || rank.MemberList.Count == 0)
                    {
                        continue;
                    }

                    TGuildMember promoted = rank.MemberList[0];
                    rank.MemberList.RemoveAt(0);
                    if (promoted != null)
                    {
                        chiefRank.MemberList.Add(promoted);
                        break;
                    }
                }
            }

            MarkRosterChangedCore();
            return GuildMemberTransferResult.Updated;
        }

        private bool ChangeChiefCore(
            string memberName,
            TPlayObject playObject,
            string chiefRankName,
            string memberRankName,
            bool retainSecondaryChief)
        {
            if (string.IsNullOrWhiteSpace(memberName))
            {
                return false;
            }

            TGuildRank currentChiefRank = FindRankCore(1);
            var oldChiefs = currentChiefRank?.MemberList == null
                ? new List<TGuildMember>()
                : currentChiefRank.MemberList
                    .Where(member => member != null)
                    .Select(CloneMember)
                    .ToList();

            RemoveMembersWithoutPublishCore(memberName);
            TGuildRank chiefRank = EnsureRankCore(1, chiefRankName, insertAtStart: true);
            chiefRank.MemberList.Clear();
            chiefRank.MemberList.Add(new TGuildMember
            {
                sMemberName = memberName,
                PlayObject = playObject
            });

            TGuildMember retainedSecondary = null;
            if (retainSecondaryChief && oldChiefs.Count > 1)
            {
                TGuildMember candidate = oldChiefs[1];
                if (!string.Equals(candidate.sMemberName, memberName, StringComparison.OrdinalIgnoreCase))
                {
                    RemoveMembersWithoutPublishCore(candidate.sMemberName);
                    retainedSecondary = candidate;
                    chiefRank.MemberList.Add(candidate);
                }
            }

            TGuildRank memberRank = null;
            for (var index = 0; index < oldChiefs.Count; index++)
            {
                TGuildMember oldChief = oldChiefs[index];
                if (string.IsNullOrWhiteSpace(oldChief.sMemberName)
                    || string.Equals(oldChief.sMemberName, memberName, StringComparison.OrdinalIgnoreCase)
                    || (retainedSecondary != null && string.Equals(
                        oldChief.sMemberName,
                        retainedSecondary.sMemberName,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                memberRank ??= EnsureRankCore(99, memberRankName, insertAtStart: false);
                RemoveMembersWithoutPublishCore(oldChief.sMemberName);
                memberRank.MemberList.Add(oldChief);
            }

            MarkRosterChangedCore();
            return true;
        }

        private bool MoveMemberToRankCore(
            string memberName,
            TPlayObject playObject,
            int rankNo,
            string rankName)
        {
            if (string.IsNullOrWhiteSpace(memberName))
            {
                return false;
            }

            RemoveMembersWithoutPublishCore(memberName);
            TGuildRank rank = EnsureRankCore(rankNo, rankName, insertAtStart: rankNo == 1);
            rank.MemberList.Add(new TGuildMember
            {
                sMemberName = memberName,
                PlayObject = playObject
            });
            MarkRosterChangedCore();
            return true;
        }

        private TGuildRank EnsureRankCore(int rankNo, string rankName, bool insertAtStart)
        {
            TGuildRank rank = FindRankCore(rankNo);
            if (rank == null)
            {
                rank = CreateRank(rankNo, rankName);
                if (insertAtStart)
                {
                    m_RankList.Insert(0, rank);
                }
                else
                {
                    m_RankList.Add(rank);
                }
            }
            else
            {
                rank.MemberList ??= new List<TGuildMember>();
                if (string.IsNullOrWhiteSpace(rank.sRankName) || rankNo == 1)
                {
                    rank.sRankName = rankName ?? string.Empty;
                }

                int currentIndex = m_RankList.IndexOf(rank);
                if (insertAtStart && currentIndex > 0)
                {
                    m_RankList.RemoveAt(currentIndex);
                    m_RankList.Insert(0, rank);
                }
            }

            return rank;
        }

        private TGuildRank FindRankCore(int rankNo)
        {
            for (var index = 0; index < m_RankList.Count; index++)
            {
                if (m_RankList[index]?.nRankNo == rankNo)
                {
                    return m_RankList[index];
                }
            }

            return null;
        }

        private int GetMemberCountCore()
        {
            var count = 0;
            for (var index = 0; index < m_RankList.Count; index++)
            {
                count += m_RankList[index]?.MemberList?.Count ?? 0;
            }
            return count;
        }

        private static TGuildRank CreateRank(int rankNo, string rankName)
        {
            return new TGuildRank
            {
                nRankNo = rankNo,
                sRankName = rankName ?? string.Empty,
                MemberList = new List<TGuildMember>()
            };
        }

        private static TGuildMember CloneMember(TGuildMember member)
        {
            return new TGuildMember
            {
                sMemberName = member.sMemberName,
                PlayObject = member.PlayObject
            };
        }

        private bool IsMemberCore(string memberName)
        {
            for (var rankIndex = 0; rankIndex < m_RankList.Count; rankIndex++)
            {
                IList<TGuildMember> members = m_RankList[rankIndex]?.MemberList;
                if (members == null)
                {
                    continue;
                }

                for (var memberIndex = 0; memberIndex < members.Count; memberIndex++)
                {
                    if (string.Equals(
                        members[memberIndex]?.sMemberName,
                        memberName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool AddAllyCore(Association guild)
        {
            for (var index = 0; index < _allies.Count; index++)
            {
                if (_allies[index] == guild)
                {
                    return false;
                }
            }

            _allies.Add(guild);
            MarkRelationsChangedCore();
            return true;
        }

        private bool RemoveAllyCore(Association guild)
        {
            var removed = false;
            for (var index = _allies.Count - 1; index >= 0; index--)
            {
                if (_allies[index] != guild)
                {
                    continue;
                }

                _allies.RemoveAt(index);
                removed = true;
            }

            if (removed) MarkRelationsChangedCore();
            return removed;
        }

        private GuildWarWriteResult UpsertWarCore(
            Association guild,
            int startTick,
            int duration,
            bool rejectAlly)
        {
            if (rejectAlly)
            {
                for (var index = 0; index < _allies.Count; index++)
                {
                    if (_allies[index] == guild)
                    {
                        return GuildWarWriteResult.Rejected;
                    }
                }
            }

            for (var index = 0; index < _guildWars.Count; index++)
            {
                TWarGuild existing = _guildWars[index];
                if (existing?.Guild != guild)
                {
                    continue;
                }

                if (existing.dwWarTick == startTick && existing.dwWarTime == duration)
                {
                    return GuildWarWriteResult.Unchanged;
                }

                _guildWars[index] = new TWarGuild
                {
                    Guild = guild,
                    dwWarTick = startTick,
                    dwWarTime = duration
                };
                MarkRelationsChangedCore();
                return GuildWarWriteResult.Updated;
            }

            _guildWars.Add(new TWarGuild
            {
                Guild = guild,
                dwWarTick = startTick,
                dwWarTime = duration
            });
            MarkRelationsChangedCore();
            return GuildWarWriteResult.Added;
        }

        private bool RemoveWarCore(Association guild)
        {
            var removed = false;
            for (var index = _guildWars.Count - 1; index >= 0; index--)
            {
                if (_guildWars[index]?.Guild != guild)
                {
                    continue;
                }

                _guildWars.RemoveAt(index);
                removed = true;
            }

            if (removed) MarkRelationsChangedCore();
            return removed;
        }

        private GuildWarExpirationCommitResult ExpireWarsCore(int now)
        {
            List<Association> expired = null;
            for (var index = _guildWars.Count - 1; index >= 0; index--)
            {
                TWarGuild war = _guildWars[index];
                if (war == null || (now - war.dwWarTick) <= war.dwWarTime)
                {
                    continue;
                }

                expired ??= new List<Association>();
                if (war.Guild != null) expired.Add(war.Guild);
                _guildWars.RemoveAt(index);
            }

            if (expired == null)
            {
                return new GuildWarExpirationCommitResult(
                    Array.Empty<Association>(),
                    _rosterSnapshot,
                    _relationsSnapshot);
            }

            MarkRelationsChangedCore();
            return new GuildWarExpirationCommitResult(
                expired,
                _rosterSnapshot,
                _relationsSnapshot);
        }

        private void UpdateNoticesCore(IReadOnlyList<string> notices)
        {
            _notices.Clear();
            for (var index = 0; index < notices.Count; index++)
            {
                _notices.Add(notices[index]);
            }
            MarkRelationsChangedCore();
        }

        private bool DeclareDynamicVariableCore(
            string name,
            VarType variableType,
            int integerValue,
            string stringValue)
        {
            if (_dynamicVariables.ContainsKey(name))
            {
                return false;
            }

            _dynamicVariables.Add(name, new TDynamicVar
            {
                sName = name,
                VarType = variableType,
                nInternet = integerValue,
                sString = stringValue
            });
            PublishDynamicVariablesSnapshotCore();
            return true;
        }

        private GuildDynamicVariableCalculationResult CalculateDynamicVariableCore(
            string name,
            char operation,
            int integerOperand,
            string stringOperand)
        {
            if (!_dynamicVariables.TryGetValue(name, out TDynamicVar current) || current == null)
            {
                return GuildDynamicVariableCalculationResult.NotFound;
            }

            var updated = new TDynamicVar
            {
                sName = current.sName ?? name,
                VarType = current.VarType,
                nInternet = current.nInternet,
                sString = current.sString ?? string.Empty
            };
            switch (updated.VarType)
            {
                case VarType.Integer:
                    switch (operation)
                    {
                        case '=':
                            updated.nInternet = integerOperand;
                            break;
                        case '+':
                            updated.nInternet += integerOperand;
                            break;
                        case '-':
                            updated.nInternet -= integerOperand;
                            break;
                        case '*':
                            updated.nInternet *= integerOperand;
                            break;
                        case '/':
                            if (integerOperand == 0)
                            {
                                return GuildDynamicVariableCalculationResult.DivisionByZero;
                            }
                            updated.nInternet /= integerOperand;
                            break;
                        default:
                            return GuildDynamicVariableCalculationResult.UnsupportedOperation;
                    }
                    updated.sString = updated.nInternet.ToString();
                    break;
                case VarType.String:
                    switch (operation)
                    {
                        case '=':
                            updated.sString = stringOperand;
                            break;
                        case '+':
                            updated.sString += stringOperand;
                            break;
                        case '-':
                            if (!string.IsNullOrEmpty(stringOperand))
                            {
                                int removeIndex = updated.sString.IndexOf(
                                    stringOperand,
                                    StringComparison.CurrentCultureIgnoreCase);
                                if (removeIndex >= 0)
                                {
                                    updated.sString = updated.sString.Remove(removeIndex, stringOperand.Length);
                                }
                            }
                            break;
                        default:
                            return GuildDynamicVariableCalculationResult.UnsupportedOperation;
                    }
                    updated.nInternet = int.TryParse(updated.sString, out int parsedValue) ? parsedValue : 0;
                    break;
                default:
                    return GuildDynamicVariableCalculationResult.UnsupportedOperation;
            }

            _dynamicVariables[name] = updated;
            PublishDynamicVariablesSnapshotCore();
            return GuildDynamicVariableCalculationResult.Updated;
        }

        private GuildDynamicVariableLoadResult LoadDynamicVariableCore(
            string name,
            VarType variableType,
            int integerValue,
            string stringValue)
        {
            if (_dynamicVariables.TryGetValue(name, out TDynamicVar current)
                && current != null
                && current.VarType != variableType)
            {
                return GuildDynamicVariableLoadResult.TypeMismatch;
            }

            bool added = current == null;
            _dynamicVariables[name] = new TDynamicVar
            {
                sName = current?.sName ?? name,
                VarType = variableType,
                nInternet = integerValue,
                sString = stringValue
            };
            PublishDynamicVariablesSnapshotCore();
            return added
                ? GuildDynamicVariableLoadResult.Added
                : GuildDynamicVariableLoadResult.Updated;
        }

        private void MarkRelationsChangedCore()
        {
            boChanged = true;
            dwSaveTick = HUtil32.GetTickCount();
            PublishRelationsSnapshotCore();
        }

        private void MarkRosterChangedCore()
        {
            boChanged = true;
            dwSaveTick = HUtil32.GetTickCount();
            PublishRosterSnapshotCore();
        }

        private void PublishRosterSnapshotCore()
        {
            Volatile.Write(ref _rosterSnapshot, GuildRosterSnapshot.Create(m_RankList));
        }

        private void PublishRelationsSnapshotCore()
        {
            Volatile.Write(
                ref _relationsSnapshot,
                GuildRelationsSnapshot.Create(_notices, _allies, _guildWars, _contestMembers));
        }

        private void PublishDynamicVariablesSnapshotCore()
        {
            Volatile.Write(
                ref _dynamicVariablesSnapshot,
                GuildDynamicVariablesSnapshot.Create(_dynamicVariables));
        }

        private void ExecuteGuildStateWrite(string reason, Action action)
        {
            (_runtime ?? M2Share.RuntimeServices.GlobalDomains).ExecuteStateWrite("guild", reason, action);
        }

        private TResult ExecuteGuildStateWrite<TResult>(string reason, Func<TResult> action)
        {
            return (_runtime ?? M2Share.RuntimeServices.GlobalDomains).ExecuteStateWrite("guild", reason, action);
        }

        private enum GuildWarWriteResult
        {
            Rejected,
            Unchanged,
            Added,
            Updated
        }
    }
}
