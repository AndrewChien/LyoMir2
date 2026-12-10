using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class DatabaseTcpRoundtripValidationScenarios
    {
        private const int ValidationSessionId = 7026;
        private const string ValidationClientIp = "127.0.0.1";

        public static int Validate(string[] args, Action<string> log)
        {
            log ??= _ => { };

            try
            {
                var providerFilter = GetOptionValue(args, "--db-type", "--provider");
                var providers = ResolveProviders(providerFilter);
                log("[DBTcpRoundtrip] 开始验证 GameSvr DBService -> DBSvr 真实 TCP 角色保存/回读。providers=" + string.Join(",", providers));

                foreach (var provider in providers)
                {
                    ValidateProvider(provider, args, log);
                }

                log("[DBTcpRoundtrip] 通过: GameSvr DBService 已通过真实 TCP 对 DBSvr 完成 provider="
                    + string.Join(",", providers)
                    + " 临时库保存、回读和关键表落库校验。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[DBTcpRoundtrip] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
        }

        private static IReadOnlyList<DatabaseProviderKind> ResolveProviders(string providerFilter)
        {
            if (string.IsNullOrWhiteSpace(providerFilter))
            {
                return new[] { DatabaseProviderKind.Sqlite, DatabaseProviderKind.MySql };
            }

            return new[] { DatabaseConfig.ParseProvider(providerFilter) };
        }

        private static void ValidateProvider(DatabaseProviderKind provider, string[] args, Action<string> log)
        {
            var dbSvrDll = ResolveDbServerDllPath();
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 DBSvr TCP 读写验证: " + dbSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_DBSvr_TcpRoundtrip_" + provider + "_" + Guid.NewGuid().ToString("N"));
            var dbRoot = Path.Combine(tempRoot, "DBServer");
            Directory.CreateDirectory(dbRoot);

            var dbPort = GetFreeTcpPort();
            var gatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();
            var configPath = Path.Combine(dbRoot, "dbsvr.conf");
            var shutdownMarkerPath = Path.Combine(tempRoot, "stop-dbs.validation");
            var output = new StringBuilder();
            var target = CreateDatabaseTarget(provider, args, tempRoot);
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            Process process = null;
            ValidationIdServer idServer = null;

            try
            {
                log("[DBTcpRoundtrip] 启动真实 DBSvr: Provider=" + provider + " " + target.Describe());
                WriteDbServerValidationFiles(dbRoot, configPath, provider, dbPort, gatePort, idPort, target);
                idServer = new ValidationIdServer(idPort);
                idServer.Start();

                process = StartDbServerValidationProcess(
                    dbSvrDll,
                    dbRoot,
                    configPath,
                    shutdownMarkerPath,
                    output,
                    provider,
                    target);

                WaitForTcpPort("127.0.0.1", dbPort, TimeSpan.FromSeconds(20), process, output, "DBSvr 角色数据端口");
                idServer.WaitForClient(TimeSpan.FromSeconds(10));

                var account = "codex_tcp_roundtrip_" + provider.ToString().ToLowerInvariant();
                var charName = provider == DatabaseProviderKind.Sqlite
                    ? "服务读写甲"
                    : "服务读写乙";
                idServer.OpenSession(account, ValidationSessionId, ValidationClientIp);
                Thread.Sleep(200);

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = dbPort,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                HumDataService.ClearReceivedPacketsForValidation();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(8));

                var human = CreateHumData(account, charName, provider);
                Require(
                    HumDataService.SaveHumRcdToDB(account, charName, ValidationSessionId, human),
                    "GameSvr DBService 保存新建角色到真实 DBSvr 应返回成功。Provider=" + provider);

                var loaded = new THumDataInfo();
                idServer.OpenSession(account, ValidationSessionId, ValidationClientIp);
                Thread.Sleep(100);
                Require(
                    HumDataService.LoadHumRcdFromDB(account, charName, ValidationClientIp, ref loaded, ValidationSessionId),
                    "GameSvr DBService 从真实 DBSvr 回读进入游戏角色应返回成功。Provider=" + provider);

                AssertLoadedHumData(human, loaded, provider, "创建角色/进入游戏");
                AssertDatabaseRows(provider, target.ConnectionString, account, charName, human, "创建角色/进入游戏");

                ApplyGameplayProgression(human, provider);
                Require(
                    HumDataService.SaveHumRcdToDB(account, charName, ValidationSessionId, human),
                    "GameSvr DBService 保存获得物品和学习技能后的角色应返回成功。Provider=" + provider);

                var reloginLoaded = new THumDataInfo();
                idServer.OpenSession(account, ValidationSessionId, ValidationClientIp);
                Thread.Sleep(100);
                Require(
                    HumDataService.LoadHumRcdFromDB(account, charName, ValidationClientIp, ref reloginLoaded, ValidationSessionId),
                    "GameSvr DBService 重新登录回读角色应返回成功。Provider=" + provider);

                AssertLoadedHumData(human, reloginLoaded, provider, "获得物品/学习技能/下线保存/重新登录");
                AssertDatabaseRows(provider, target.ConnectionString, account, charName, human, "获得物品/学习技能/下线保存/重新登录");

                ValidateRobotDbSessionRoundtrip(provider, target.ConnectionString, log);

                M2Share.DataServer.Stop();
                File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                Require(WaitForProcessExit(process, TimeSpan.FromSeconds(30)), "真实 DBSvr 收到停机哨兵后未退出。Provider=" + provider + " 输出: " + output);
                Require(process.ExitCode == 0, "真实 DBSvr 进程退出码不为 0: " + process.ExitCode + " Provider=" + provider + " 输出: " + output);
                Require(output.ToString().Contains("DBSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "真实 DBSvr 停服未输出成功 drain 汇总。Provider=" + provider + " 输出: " + output);

                log("[DBTcpRoundtrip] Provider=" + provider + " 通过: Char=" + charName + " Account=" + account + " 覆盖创建角色、进入游戏、获得物品、学习技能、受限英雄快照、下线保存、重新登录一致性和假人内部 DB 会话读写。");
            }
            finally
            {
                M2Share.DataServer?.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;
                KillProcessIfRunning(process);
                process?.Dispose();
                idServer?.Dispose();
                target.Cleanup(log);
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static DatabaseTarget CreateDatabaseTarget(DatabaseProviderKind provider, string[] args, string tempRoot)
        {
            if (provider == DatabaseProviderKind.Sqlite)
            {
                var sqlitePath = Path.Combine(tempRoot, "Mir2TcpRoundtrip.db");
                var builder = new SqliteConnectionStringBuilder
                {
                    DataSource = sqlitePath,
                    Cache = SqliteCacheMode.Shared,
                    Mode = SqliteOpenMode.ReadWriteCreate
                };
                return DatabaseTarget.ForSqlite(builder.ConnectionString, sqlitePath);
            }

            var baseConnection = GetOptionValue(args, "--mysql-connection", "--mysql-connection-string")
                ?? DatabaseConfig.DefaultMySqlConnectionString;
            var mysqlBuilder = new MySqlConnectionStringBuilder(DatabaseConfig.NormalizeMySqlConnectionString(baseConnection))
            {
                Database = "LyoMir2_tcp_roundtrip_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                Pooling = false
            };
            return DatabaseTarget.ForMySql(mysqlBuilder.ConnectionString, mysqlBuilder.Database);
        }

        private static void WriteDbServerValidationFiles(
            string dbRoot,
            string configPath,
            DatabaseProviderKind provider,
            int dbPort,
            int gatePort,
            int idPort,
            DatabaseTarget target)
        {
            var sqliteConnection = provider == DatabaseProviderKind.Sqlite
                ? target.ConnectionString
                : "Data Source=" + Path.Combine(dbRoot, "unused-sqlite.db");
            var mysqlConnection = provider == DatabaseProviderKind.MySql
                ? target.ConnectionString
                : DatabaseConfig.DefaultMySqlConnectionString;

            var content =
                "[Setup]\r\n" +
                "ServerAddr=127.0.0.1\r\n" +
                "ServerPort=" + dbPort + "\r\n" +
                "GateAddr=127.0.0.1\r\n" +
                "GatePort=" + gatePort + "\r\n" +
                "ServerName=CodexTcpRoundtrip\r\n" +
                "DenyChrName=0\r\n" +
                "MapFile=\r\n" +
                "\r\n" +
                "[Server]\r\n" +
                "IDSAddr=127.0.0.1\r\n" +
                "IDSPort=" + idPort + "\r\n" +
                "\r\n" +
                "[DataBase]\r\n" +
                "DbType=" + DatabaseConfig.NormalizeProviderName(provider.ToString()) + "\r\n" +
                "ConnctionString=" + mysqlConnection + "\r\n" +
                "ConnectionString=" + mysqlConnection + "\r\n" +
                "SqliteConnctionString=" + sqliteConnection + "\r\n" +
                "SqliteConnectionString=" + sqliteConnection + "\r\n";

            File.WriteAllText(configPath, content, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "SelectID.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
        }

        private static Process StartDbServerValidationProcess(
            string dbSvrDll,
            string workingDirectory,
            string configPath,
            string shutdownMarkerPath,
            StringBuilder output,
            DatabaseProviderKind provider,
            DatabaseTarget target)
        {
            var arguments = QuoteArgument(dbSvrDll)
                + " --config " + QuoteArgument(configPath)
                + " --db-type " + DatabaseConfig.NormalizeProviderName(provider.ToString())
                + " --connection " + QuoteArgument(target.ConnectionString)
                + (provider == DatabaseProviderKind.Sqlite
                    ? " --sqlite-connection " + QuoteArgument(target.ConnectionString)
                    : " --mysql-connection " + QuoteArgument(target.ConnectionString))
                + " --stop-when-file-exists " + QuoteArgument(shutdownMarkerPath);

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var process = new Process
            {
                StartInfo = startInfo,
                EnableRaisingEvents = true
            };
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    output.AppendLine(e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    output.AppendLine(e.Data);
                }
            };

            if (!process.Start())
            {
                throw new InvalidOperationException("无法启动真实 DBSvr TCP 读写验证进程。");
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }

        private static void ValidateRobotDbSessionRoundtrip(DatabaseProviderKind provider, string connectionString, Action<string> log)
        {
            var charName = provider == DatabaseProviderKind.Sqlite
                ? "假人DB会话甲"
                : "假人DB会话乙";
            var account = RobotPlayerIdentity.ResolveAccountName(charName);
            var sessionId = RobotPlayerIdentity.ResolveSessionId(charName);
            var human = CreateHumData(account, charName, provider);
            human.Data.sCurMap = "3";
            human.Data.wCurX = provider == DatabaseProviderKind.Sqlite ? (short)141 : (short)151;
            human.Data.wCurY = provider == DatabaseProviderKind.Sqlite ? (short)241 : (short)251;
            human.Data.Abil.Level = provider == DatabaseProviderKind.Sqlite ? (ushort)51 : (ushort)52;
            human.Data.nGold = provider == DatabaseProviderKind.Sqlite ? 51001 : 52002;
            human.Data.nGameGold = provider == DatabaseProviderKind.Sqlite ? 61001 : 62002;

            Require(
                HumDataService.SaveHumRcdToDB(account, charName, sessionId, human),
                "假人 DB 会话验证保存角色到真实 DBSvr 应返回成功。Provider=" + provider);
            AssertDatabaseRows(provider, connectionString, account, charName, human, "假人 DB 会话保存");

            var normalLoaded = new THumDataInfo();
            Require(
                !HumDataService.LoadHumRcdFromDB(account, charName, ValidationClientIp, ref normalLoaded, sessionId),
                "未开 LoginSvr 玩家会话时，普通 DB_LOADHUMANRCD 不应读取假人角色。Provider=" + provider);

            var robotLoaded = new THumDataInfo();
            Require(
                HumDataService.LoadRobotHumRcdFromDB(account, charName, ValidationClientIp, ref robotLoaded, sessionId),
                "稳定假人身份的内部 DB 会话加载应能从真实 DBSvr 回读角色。Provider=" + provider);
            AssertLoadedHumData(human, robotLoaded, provider, "假人 DB 会话首次回读");

            ApplyGameplayProgression(human, provider);
            human.Data.nGold += provider == DatabaseProviderKind.Sqlite ? 700 : 800;
            Require(
                HumDataService.SaveHumRcdToDB(account, charName, sessionId, human),
                "假人 DB 会话验证保存进阶角色到真实 DBSvr 应返回成功。Provider=" + provider);

            var robotReloginLoaded = new THumDataInfo();
            Require(
                HumDataService.LoadRobotHumRcdFromDB(account, charName, ValidationClientIp, ref robotReloginLoaded, sessionId),
                "稳定假人身份的内部 DB 会话重新加载应能从真实 DBSvr 回读进阶角色。Provider=" + provider);
            AssertLoadedHumData(human, robotReloginLoaded, provider, "假人 DB 会话进阶回读");
            AssertDatabaseRows(provider, connectionString, account, charName, human, "假人 DB 会话进阶保存");

            var invalidLoaded = new THumDataInfo();
            Require(
                !HumDataService.LoadRobotHumRcdFromDB(account, charName, ValidationClientIp, ref invalidLoaded, sessionId + 1),
                "错误 SessionID 的假人内部 DB 会话加载不应被 DBSvr 放行。Provider=" + provider);

            log?.Invoke("[DBTcpRoundtrip] Provider=" + provider + " 假人内部 DB 会话通过: Char=" + charName + " Account=" + account + " Session=" + sessionId);
        }

        private static void AssertLoadedHumData(THumDataInfo expected, THumDataInfo actual, DatabaseProviderKind provider, string stage)
        {
            Require(actual?.Data != null, stage + " 回读角色数据为空。Provider=" + provider);
            var e = expected.Data;
            var a = actual.Data;
            RequireEqual(e.sAccount, a.sAccount, stage + " 回读账号");
            RequireEqual(e.sCharName, a.sCharName, stage + " 回读角色名");
            RequireEqual(e.sCurMap, a.sCurMap, stage + " 回读地图");
            RequireEqual(e.wCurX, a.wCurX, stage + " 回读坐标 X");
            RequireEqual(e.wCurY, a.wCurY, stage + " 回读坐标 Y");
            RequireEqual(e.btDir, a.btDir, stage + " 回读方向");
            RequireEqual(e.btHair, a.btHair, stage + " 回读发型");
            RequireEqual(e.btSex, a.btSex, stage + " 回读性别");
            RequireEqual(e.btJob, a.btJob, stage + " 回读职业");
            RequireEqual(e.nGold, a.nGold, stage + " 回读金币");
            RequireEqual(e.nGameGold, a.nGameGold, stage + " 回读元宝");
            RequireEqual(e.nGamePoint, a.nGamePoint, stage + " 回读游戏点");
            RequireEqual(e.nPayMentPoint, a.nPayMentPoint, stage + " 回读充值点");
            RequireEqual(e.nPKPoint, a.nPKPoint, stage + " 回读 PK 值");
            RequireEqual(e.Abil.Level, a.Abil.Level, stage + " 回读等级");
            RequireEqual(e.Abil.MaxHP, a.Abil.MaxHP, stage + " 回读最大 HP");
            RequireEqual(e.Abil.MaxMP, a.Abil.MaxMP, stage + " 回读最大 MP");
            RequireEqual(e.Abil.Exp, a.Abil.Exp, stage + " 回读经验");
            RequireEqual(e.BonusAbil.DC, a.BonusAbil.DC, stage + " 回读奖励 DC");
            RequireEqual(e.BonusAbil.Hit, a.BonusAbil.Hit, stage + " 回读奖励命中");
            RequireEqual(e.wStatusTimeArr[0], a.wStatusTimeArr[0], stage + " 回读状态数组");
            RequireEqual(e.QuestUnitOpen[0], a.QuestUnitOpen[0], stage + " 回读任务开启数组");
            RequireEqual(e.QuestUnit[1], a.QuestUnit[1], stage + " 回读任务完成数组");
            RequireEqual(e.QuestFlag[2], a.QuestFlag[2], stage + " 回读任务状态数组");
            RequireEqual(e.sDailyQuestState, a.sDailyQuestState, stage + " 回读每日任务状态");
            RequireEqual(e.sScriptCommandState, a.sScriptCommandState, stage + " 回读脚本命令状态");

            AssertItems(NonEmptyItems(e.HumItems), NonEmptyItems(a.HumItems), stage + " 回读装备");
            AssertItems(NonEmptyItems(e.BagItems), NonEmptyItems(a.BagItems), stage + " 回读背包");
            AssertItems(NonEmptyItems(e.StorageItems), NonEmptyItems(a.StorageItems), stage + " 回读仓库");
            AssertMagics(NonEmptyMagics(e.Magic), NonEmptyMagics(a.Magic), stage + " 回读技能");
            AssertLimitedHeroes(e.LimitedHeroes, a.LimitedHeroes, stage + " 回读受限英雄");
        }

        private static void AssertDatabaseRows(
            DatabaseProviderKind provider,
            string connectionString,
            string account,
            string charName,
            THumDataInfo expected,
            string stage)
        {
            using var connection = OpenConnection(provider, connectionString);
            var playerId = ReadScalarInt(connection, "SELECT Id FROM TBL_CHARACTER WHERE FLD_CharName=@charName AND FLD_LoginID=@account", ("@charName", charName), ("@account", account));
            Require(playerId > 0, stage + " 保存后未在 TBL_CHARACTER 查到角色。Provider=" + provider);
            RequireEqual(expected.Data.Abil.Level, ReadScalarInt(connection, "SELECT FLD_Level FROM TBL_CHARACTER WHERE Id=@playerId", ("@playerId", playerId)), stage + " 落库角色等级");
            RequireEqual(expected.Data.nGold, ReadScalarInt(connection, "SELECT FLD_Gold FROM TBL_CHARACTER WHERE Id=@playerId", ("@playerId", playerId)), stage + " 落库金币");
            RequireEqual(expected.Data.nGameGold, ReadScalarInt(connection, "SELECT FLD_GameGold FROM TBL_CHARACTER WHERE Id=@playerId", ("@playerId", playerId)), stage + " 落库元宝");
            RequireEqual(1, ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_CHARACTER_ABLITY WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)), stage + " 落库能力行数");
            RequireEqual(1, ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_BONUSABILITY WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)), stage + " 落库奖励属性行数");
            RequireEqual(
                CountNonEmptyItems(expected.Data.HumItems) + CountNonEmptyItems(expected.Data.BagItems),
                ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_ITEM WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)),
                stage + " 落库装备/背包行数");
            RequireEqual(
                CountNonEmptyItems(expected.Data.StorageItems),
                ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_Storages WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)),
                stage + " 落库仓库行数");
            RequireEqual(
                CountNonEmptyMagics(expected.Data.Magic),
                ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_CHARACTER_MAGIC WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)),
                stage + " 落库技能行数");
            RequireEqual(1, ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_CHARACTER_STATUS WHERE FLD_PlayerId=@playerId", ("@playerId", playerId)), stage + " 落库状态行数");
            RequireEqual(1, ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_QUEST WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)), stage + " 落库任务行数");
            RequireEqual(
                expected.Data.LimitedHeroes?.Length ?? 0,
                ReadScalarInt(connection, "SELECT COUNT(*) FROM TBL_LIMITED_HERO WHERE FLD_PLAYERID=@playerId", ("@playerId", playerId)),
                stage + " 落库受限英雄快照行数");
        }

        private static IDbConnection OpenConnection(DatabaseProviderKind provider, string connectionString)
        {
            IDbConnection connection = provider == DatabaseProviderKind.Sqlite
                ? new SqliteConnection(connectionString)
                : new MySqlConnection(DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
            connection.Open();
            return connection;
        }

        private static int ReadScalarInt(IDbConnection connection, string sql, params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var parameter in parameters)
            {
                GameDatabaseCommandUtil.AddParameter(command, parameter.Name, parameter.Value);
            }

            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static THumDataInfo CreateHumData(string account, string charName, DatabaseProviderKind provider)
        {
            var seed = provider == DatabaseProviderKind.Sqlite ? 1 : 2;
            var result = new THumDataInfo();
            result.Header.sAccount = account;
            result.Header.sName = charName;
            result.Header.boDeleted = false;
            result.Data.Initialization();
            FillArray(result.Data.HumItems);
            FillArray(result.Data.BagItems);
            FillArray(result.Data.StorageItems);
            FillArray(result.Data.Magic);

            var data = result.Data;
            data.sAccount = account;
            data.sCharName = charName;
            data.sCurMap = "3";
            data.wCurX = (short)(330 + seed);
            data.wCurY = (short)(280 + seed);
            data.btDir = (byte)(4 + seed);
            data.btHair = (byte)(5 + seed);
            data.btSex = (byte)(seed % 2);
            data.btJob = (byte)((seed + 1) % 3);
            data.nGold = 18888 + seed;
            data.sHomeMap = "0";
            data.wHomeX = 289;
            data.wHomeY = 611;
            data.nGameGold = 588 + seed;
            data.nGamePoint = 688 + seed;
            data.nPayMentPoint = 988 + seed;
            data.nPKPoint = 11 + seed;
            data.btReLevel = (byte)seed;
            data.nBonusPoint = 6 + seed;
            data.btCreditPoint = (byte)(7 + seed);
            data.nHungerStatus = 8 + seed;
            data.btAllowGroup = 1;
            data.boAllowGroupReCall = true;
            data.boAllowGuildReCall = seed == 1;
            data.wGroupRcallTime = 9;
            data.btAttatckMode = 10;
            data.btIncHealth = 11;
            data.btIncSpell = 12;
            data.btIncHealing = 13;
            data.btFightZoneDieCount = 14;
            data.sMasterName = "师父验证" + seed.ToString(CultureInfo.InvariantCulture);
            data.sDearName = "伴侣验证" + seed.ToString(CultureInfo.InvariantCulture);
            data.sStoragePwd = "pwd" + seed.ToString(CultureInfo.InvariantCulture);
            data.dBodyLuck = 2.5 + seed;
            data.MarryCount = (byte)(2 + seed);

            data.Abil.Level = (ushort)(44 + seed);
            data.Abil.AC = 20 + seed;
            data.Abil.MAC = 22 + seed;
            data.Abil.DC = 30 + seed;
            data.Abil.MC = 40 + seed;
            data.Abil.SC = 50 + seed;
            data.Abil.HP = (ushort)(500 + seed);
            data.Abil.MP = (ushort)(400 + seed);
            data.Abil.MaxHP = (ushort)(650 + seed);
            data.Abil.MaxMP = (ushort)(550 + seed);
            data.Abil.Exp = 123456 + seed;
            data.Abil.MaxExp = 223456 + seed;
            data.Abil.Weight = (ushort)(60 + seed);
            data.Abil.MaxWeight = (ushort)(90 + seed);
            data.Abil.WearWeight = (ushort)(30 + seed);
            data.Abil.MaxWearWeight = (ushort)(70 + seed);
            data.Abil.HandWeight = (ushort)(25 + seed);
            data.Abil.MaxHandWeight = (ushort)(45 + seed);

            data.BonusAbil.AC = (ushort)(1 + seed);
            data.BonusAbil.MAC = (ushort)(2 + seed);
            data.BonusAbil.DC = (ushort)(3 + seed);
            data.BonusAbil.MC = (ushort)(4 + seed);
            data.BonusAbil.SC = (ushort)(5 + seed);
            data.BonusAbil.HP = (ushort)(6 + seed);
            data.BonusAbil.MP = (ushort)(7 + seed);
            data.BonusAbil.Hit = (byte)(8 + seed);
            data.BonusAbil.Speed = 9 + seed;
            data.BonusAbil.X2 = (byte)(10 + seed);

            for (var i = 0; i < data.wStatusTimeArr.Length; i++)
            {
                data.wStatusTimeArr[i] = (ushort)(seed * 100 + i);
            }

            for (var i = 0; i < data.QuestUnitOpen.Length; i++)
            {
                data.QuestUnitOpen[i] = (byte)((i + seed) % 255);
                data.QuestUnit[i] = (byte)((i + seed * 2) % 255);
                data.QuestFlag[i] = (byte)((i + seed * 3) % 255);
            }

            data.sDailyQuestState = "{\"ResetDate\":\"2026070" + seed + "\",\"Records\":[{\"Slot\":0,\"QuestId\":" + (200 + seed) + ",\"Status\":2,\"Pool\":\"200,201\",\"AssignedAt\":1,\"StartedAt\":2,\"CompletedAt\":0}]}";
            data.sScriptCommandState = "{\"DisabledLabels\":[\"@CONFIRM" + seed + "\"]}";

            data.HumItems[0] = CreateItem(210000 + seed, (ushort)(10 + seed), 100, 200, seed);
            data.BagItems[0] = CreateItem(220000 + seed, (ushort)(30 + seed), 120, 220, seed + 2);
            data.StorageItems[0] = CreateItem(230000 + seed, (ushort)(50 + seed), 140, 240, seed + 4);
            data.Magic[0] = new TMagicRcd
            {
                wMagIdx = 3,
                btLevel = 2,
                btKey = 65,
                nTranPoint = 1000 + seed
            };
            data.Magic[1] = new TMagicRcd
            {
                wMagIdx = 12,
                btLevel = 3,
                btKey = 70,
                nTranPoint = 2000 + seed
            };
            data.LimitedHeroes = new[]
            {
                CreateLimitedHero("服务受限英雄" + seed.ToString(CultureInfo.InvariantCulture), seed)
            };

            return result;
        }

        private static void ApplyGameplayProgression(THumDataInfo human, DatabaseProviderKind provider)
        {
            var seed = provider == DatabaseProviderKind.Sqlite ? 1 : 2;
            var data = human.Data;
            data.sCurMap = "0";
            data.wCurX = (short)(290 + seed);
            data.wCurY = (short)(610 + seed);
            data.btDir = (byte)(2 + seed);
            data.nGold += 987 + seed;
            data.nGameGold += 66 + seed;
            data.nGamePoint += 77 + seed;
            data.Abil.Level += 1;
            data.Abil.Exp += 54321 + seed;
            data.Abil.HP = data.Abil.MaxHP;
            data.Abil.MP = data.Abil.MaxMP;
            data.BonusAbil.DC += 2;
            data.BonusAbil.Hit += 1;
            data.wStatusTimeArr[0] = (ushort)(900 + seed);
            data.QuestUnitOpen[0] = (byte)(120 + seed);
            data.QuestUnit[1] = (byte)(121 + seed);
            data.QuestFlag[2] = (byte)(122 + seed);
            data.BagItems[1] = CreateItem(240000 + seed, (ushort)(70 + seed), 160, 260, seed + 6);
            data.Magic[2] = new TMagicRcd
            {
                wMagIdx = (ushort)(30 + seed),
                btLevel = 1,
                btKey = (byte)(80 + seed),
                nTranPoint = 3000 + seed
            };
            data.LimitedHeroes = new[]
            {
                CreateLimitedHero("服务受限英雄进阶" + seed.ToString(CultureInfo.InvariantCulture), seed + 10)
            };
        }

        private static TLimitedHeroData CreateLimitedHero(string heroName, int seed)
        {
            var hero = new TLimitedHeroData
            {
                Slot = 0,
                sHeroName = heroName,
                boSealed = seed % 2 == 0,
                sMapName = seed % 2 == 0 ? "0" : "3",
                wCurrX = (short)(30 + seed),
                wCurrY = (short)(40 + seed),
                btDir = (byte)(seed % 8),
                btSex = (byte)(seed % 2),
                btJob = (byte)(seed % 3),
                nLoyalPoint = 120 + seed,
                nScriptSuckDamage = 1000 + seed,
                nScriptSuckDamageRate = 500 + seed % 500,
                nScriptSuckDamageSuccessRate = 50 + seed % 50,
                UpdatedUtcTicks = DateTime.UtcNow.Ticks
            };
            hero.Abil.Level = (ushort)(40 + seed);
            hero.Abil.HP = (ushort)(320 + seed);
            hero.Abil.MP = (ushort)(220 + seed);
            hero.Abil.MaxHP = (ushort)(360 + seed);
            hero.Abil.MaxMP = (ushort)(260 + seed);
            hero.WAbil = new TAbility
            {
                Level = hero.Abil.Level,
                HP = hero.Abil.HP,
                MP = hero.Abil.MP,
                MaxHP = hero.Abil.MaxHP,
                MaxMP = hero.Abil.MaxMP
            };
            hero.HumItems[0] = CreateItem(250000 + seed * 10 + 1, (ushort)(90 + seed), 150, 250, seed + 20);
            hero.BagItems[0] = CreateItem(250000 + seed * 10 + 2, (ushort)(100 + seed), 151, 251, seed + 21);
            hero.Magic[0] = new TMagicRcd
            {
                wMagIdx = (ushort)(40 + seed),
                btLevel = 2,
                btKey = (byte)(82 + seed),
                nTranPoint = 6000 + seed
            };
            return hero;
        }

        private static TUserItem CreateItem(int makeIndex, ushort stdIndex, ushort dura, ushort duraMax, int seed)
        {
            var item = new TUserItem
            {
                MakeIndex = makeIndex,
                wIndex = stdIndex,
                Dura = dura,
                DuraMax = duraMax,
                ColorR = (byte)((seed + 31) % 255),
                ColorG = (byte)((seed + 63) % 255),
                ColorB = (byte)((seed + 95) % 255),
                WeaponAtomType = (byte)((seed + 3) % 255),
                WeaponAtomPower = (byte)((seed + 5) % 255),
                WeaponMagicType = (byte)((seed + 7) % 255),
                ScriptLooks = 1000 + seed,
                ScriptShape = (seed + 13) % 255,
                ScriptEffect = 2000 + seed
            };
            for (var i = 0; i < item.btValue.Length; i++)
            {
                item.btValue[i] = (byte)((seed + i) % 255);
            }

            return item;
        }

        private static void FillArray<T>(T[] values) where T : class, new()
        {
            if (values == null)
            {
                return;
            }

            for (var i = 0; i < values.Length; i++)
            {
                values[i] ??= new T();
            }
        }

        private static int CountNonEmptyItems(TUserItem[] items)
        {
            return items?.Count(item => item != null && item.MakeIndex > 0 && item.wIndex > 0) ?? 0;
        }

        private static int CountNonEmptyMagics(TMagicRcd[] magics)
        {
            return magics?.Count(magic => magic != null && magic.wMagIdx > 0) ?? 0;
        }

        private static IReadOnlyList<TUserItem> NonEmptyItems(TUserItem[] items)
        {
            return items == null
                ? Array.Empty<TUserItem>()
                : items.Where(item => item != null && item.MakeIndex > 0 && item.wIndex > 0)
                    .OrderBy(item => item.MakeIndex)
                    .ToArray();
        }

        private static IReadOnlyList<TMagicRcd> NonEmptyMagics(TMagicRcd[] magics)
        {
            return magics == null
                ? Array.Empty<TMagicRcd>()
                : magics.Where(magic => magic != null && magic.wMagIdx > 0)
                    .OrderBy(magic => magic.wMagIdx)
                    .ToArray();
        }

        private static void AssertItems(IReadOnlyList<TUserItem> expected, IReadOnlyList<TUserItem> actual, string stage)
        {
            RequireEqual(expected.Count, actual.Count, stage + " 数量");
            for (var i = 0; i < expected.Count; i++)
            {
                RequireEqual(expected[i].MakeIndex, actual[i].MakeIndex, stage + "[" + i + "] MakeIndex");
                RequireEqual(expected[i].wIndex, actual[i].wIndex, stage + "[" + i + "] wIndex");
                RequireEqual(expected[i].Dura, actual[i].Dura, stage + "[" + i + "] Dura");
                RequireEqual(expected[i].DuraMax, actual[i].DuraMax, stage + "[" + i + "] DuraMax");
                RequireEqual(expected[i].ColorR, actual[i].ColorR, stage + "[" + i + "] ColorR");
                RequireEqual(expected[i].ColorG, actual[i].ColorG, stage + "[" + i + "] ColorG");
                RequireEqual(expected[i].ColorB, actual[i].ColorB, stage + "[" + i + "] ColorB");
                RequireEqual(expected[i].WeaponAtomType, actual[i].WeaponAtomType, stage + "[" + i + "] WeaponAtomType");
                RequireEqual(expected[i].WeaponAtomPower, actual[i].WeaponAtomPower, stage + "[" + i + "] WeaponAtomPower");
                RequireEqual(expected[i].WeaponMagicType, actual[i].WeaponMagicType, stage + "[" + i + "] WeaponMagicType");
                RequireEqual(expected[i].ScriptLooks, actual[i].ScriptLooks, stage + "[" + i + "] ScriptLooks");
                RequireEqual(expected[i].ScriptShape, actual[i].ScriptShape, stage + "[" + i + "] ScriptShape");
                RequireEqual(expected[i].ScriptEffect, actual[i].ScriptEffect, stage + "[" + i + "] ScriptEffect");
            }
        }

        private static void AssertMagics(IReadOnlyList<TMagicRcd> expected, IReadOnlyList<TMagicRcd> actual, string stage)
        {
            RequireEqual(expected.Count, actual.Count, stage + " 数量");
            for (var i = 0; i < expected.Count; i++)
            {
                RequireEqual(expected[i].wMagIdx, actual[i].wMagIdx, stage + "[" + i + "] wMagIdx");
                RequireEqual(expected[i].btLevel, actual[i].btLevel, stage + "[" + i + "] btLevel");
                RequireEqual(expected[i].btKey, actual[i].btKey, stage + "[" + i + "] btKey");
                RequireEqual(expected[i].nTranPoint, actual[i].nTranPoint, stage + "[" + i + "] nTranPoint");
            }
        }

        private static void AssertLimitedHeroes(TLimitedHeroData[] expected, TLimitedHeroData[] actual, string stage)
        {
            expected ??= Array.Empty<TLimitedHeroData>();
            actual ??= Array.Empty<TLimitedHeroData>();
            RequireEqual(expected.Length, actual.Length, stage + " 数量");
            for (var i = 0; i < expected.Length; i++)
            {
                RequireEqual(expected[i].Slot, actual[i].Slot, stage + "[" + i + "] Slot");
                RequireEqual(expected[i].sHeroName, actual[i].sHeroName, stage + "[" + i + "] HeroName");
                RequireEqual(expected[i].boSealed, actual[i].boSealed, stage + "[" + i + "] Sealed");
                RequireEqual(expected[i].btJob, actual[i].btJob, stage + "[" + i + "] Job");
                RequireEqual(expected[i].Abil.Level, actual[i].Abil.Level, stage + "[" + i + "] Level");
                RequireEqual(expected[i].nLoyalPoint, actual[i].nLoyalPoint, stage + "[" + i + "] LoyalPoint");
                RequireEqual(expected[i].nScriptSuckDamage, actual[i].nScriptSuckDamage, stage + "[" + i + "] ScriptSuckDamage");
                RequireEqual(expected[i].nScriptSuckDamageRate, actual[i].nScriptSuckDamageRate, stage + "[" + i + "] ScriptSuckDamageRate");
                RequireEqual(expected[i].nScriptSuckDamageSuccessRate, actual[i].nScriptSuckDamageSuccessRate, stage + "[" + i + "] ScriptSuckDamageSuccessRate");
                RequireEqual(expected[i].nLegacyHeroBagSize, actual[i].nLegacyHeroBagSize, stage + "[" + i + "] LegacyBagSize");
                RequireEqual(expected[i].nLegacyHeroBagCapacity, actual[i].nLegacyHeroBagCapacity, stage + "[" + i + "] LegacyBagCapacity");
                RequireEqual(expected[i].nLegacyHeroUseItemSlotCount, actual[i].nLegacyHeroUseItemSlotCount, stage + "[" + i + "] LegacyUseItemSlotCount");
                RequireEqual(expected[i].nLegacyHeroMagicCapacity, actual[i].nLegacyHeroMagicCapacity, stage + "[" + i + "] LegacyMagicCapacity");
                RequireEqual(expected[i].nLegacyHeroMakeIndexOffset, actual[i].nLegacyHeroMakeIndexOffset, stage + "[" + i + "] LegacyMakeIndexOffset");
                RequireEqual(expected[i].nLegacyHeroSaveMakeIndexOffset, actual[i].nLegacyHeroSaveMakeIndexOffset, stage + "[" + i + "] LegacySaveMakeIndexOffset");
                AssertItems(NonEmptyItems(expected[i].HumItems), NonEmptyItems(actual[i].HumItems), stage + "[" + i + "] 装备");
                AssertItems(NonEmptyItems(expected[i].BagItems), NonEmptyItems(actual[i].BagItems), stage + "[" + i + "] 背包");
                AssertMagics(NonEmptyMagics(expected[i].Magic), NonEmptyMagics(actual[i].Magic), stage + "[" + i + "] 技能");
            }
        }

        private static void WaitForDbServiceConnected(DBService dbService, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            while (DateTime.UtcNow < deadline)
            {
                if (dbService.IsConnectedForValidation)
                {
                    return;
                }

                Thread.Sleep(20);
            }

            throw new InvalidOperationException("GameSvr DBService 连接真实 DBSvr 超时。");
        }

        private static void WaitForTcpPort(string host, int port, TimeSpan timeout, Process process, StringBuilder output, string description)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            Exception lastException = null;
            while (DateTime.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    throw new InvalidOperationException(description + " 所属验证进程提前退出，ExitCode=" + process.ExitCode + " 输出: " + output);
                }

                try
                {
                    using var client = new TcpClient();
                    var connectTask = client.ConnectAsync(host, port);
                    if (connectTask.Wait(TimeSpan.FromMilliseconds(200)) && client.Connected)
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException("等待 " + description + " 就绪超时。LastError=" + lastException?.Message + " 输出: " + output);
        }

        private static bool WaitForProcessExit(Process process, TimeSpan timeout)
        {
            if (process == null)
            {
                return true;
            }

            return process.WaitForExit((int)Math.Max(1, timeout.TotalMilliseconds));
        }

        private static void KillProcessIfRunning(Process process)
        {
            if (process == null)
            {
                return;
            }

            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(5000);
                }
            }
            catch
            {
            }
        }

        private static int GetFreeTcpPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            finally
            {
                listener.Stop();
            }
        }

        private static string ResolveDbServerDllPath()
        {
            var baseDirectory = AppContext.BaseDirectory;
            var candidates = new[]
            {
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "DBServer", "DBSvr.dll")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Build", "DBServer", "DBSvr.dll")),
                Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? baseDirectory, "..", "DBServer", "DBSvr.dll"))
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return candidates[0];
        }

        private static string GetOptionValue(string[] args, params string[] names)
        {
            if (args == null || names == null || names.Length == 0)
            {
                return null;
            }

            for (var i = 0; i < args.Length; i++)
            {
                foreach (var name in names)
                {
                    if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        return i + 1 < args.Length ? args[i + 1] : null;
                    }

                    var prefix = name + "=";
                    if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return args[i].Substring(prefix.Length);
                    }
                }
            }

            return null;
        }

        private static string QuoteArgument(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }

        private static void DeleteDirectoryWithRetry(string directory, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return;
            }

            Exception lastException = null;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    SqliteConnection.ClearAllPools();
                    Directory.Delete(directory, recursive: true);
                    return;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Thread.Sleep(100);
                }
            }

            log?.Invoke("[DBTcpRoundtrip] 清理临时目录失败: " + lastException?.Message + " path=" + directory);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void RequireEqual<T>(T expected, T actual, string label)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException(label + " 不一致。Expected=" + expected + " Actual=" + actual);
            }
        }

        private sealed class DatabaseTarget
        {
            private DatabaseTarget(DatabaseProviderKind provider, string connectionString, string sqlitePath, string mySqlDatabaseName)
            {
                Provider = provider;
                ConnectionString = connectionString;
                SqlitePath = sqlitePath;
                MySqlDatabaseName = mySqlDatabaseName;
            }

            public DatabaseProviderKind Provider { get; }

            public string ConnectionString { get; }

            private string SqlitePath { get; }

            private string MySqlDatabaseName { get; }

            public static DatabaseTarget ForSqlite(string connectionString, string sqlitePath)
            {
                return new DatabaseTarget(DatabaseProviderKind.Sqlite, connectionString, sqlitePath, null);
            }

            public static DatabaseTarget ForMySql(string connectionString, string databaseName)
            {
                return new DatabaseTarget(DatabaseProviderKind.MySql, connectionString, null, databaseName);
            }

            public string Describe()
            {
                return DatabaseConfig.DescribeProvider(Provider.ToString(), ConnectionString);
            }

            public void Cleanup(Action<string> log)
            {
                log ??= _ => { };
                if (Provider == DatabaseProviderKind.Sqlite)
                {
                    DeleteSqliteFile(SqlitePath, log);
                    return;
                }

                DropMySqlDatabase(ConnectionString, MySqlDatabaseName, log);
            }

            private static void DeleteSqliteFile(string sqlitePath, Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(sqlitePath))
                {
                    return;
                }

                SqliteConnection.ClearAllPools();
                foreach (var path in new[] { sqlitePath, sqlitePath + "-wal", sqlitePath + "-shm" })
                {
                    for (var attempt = 0; attempt < 5; attempt++)
                    {
                        try
                        {
                            if (!File.Exists(path))
                            {
                                break;
                            }

                            File.Delete(path);
                            break;
                        }
                        catch (Exception ex)
                        {
                            if (attempt == 4)
                            {
                                log("[DBTcpRoundtrip] 临时 SQLite 文件清理失败: " + path + " Error=" + ex.Message);
                            }
                            else
                            {
                                SqliteConnection.ClearAllPools();
                                Thread.Sleep(100);
                            }
                        }
                    }
                }
            }

            private static void DropMySqlDatabase(string connectionString, string databaseName, Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(databaseName) ||
                    !databaseName.StartsWith("LyoMir2_", StringComparison.Ordinal))
                {
                    log("[DBTcpRoundtrip] 跳过 MySQL 临时库清理，库名不符合安全前缀: " + databaseName);
                    return;
                }

                try
                {
                    MySqlConnection.ClearAllPools();
                    var builder = new MySqlConnectionStringBuilder(connectionString)
                    {
                        Database = string.Empty,
                        Pooling = false
                    };
                    using var connection = new MySqlConnection(builder.ConnectionString);
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "DROP DATABASE IF EXISTS `" + databaseName.Replace("`", "``") + "`";
                    GameDatabaseCommandUtil.ExecuteNonQuery(command);
                    log("[DBTcpRoundtrip] 已清理临时 MySQL 数据库: " + databaseName);
                }
                catch (Exception ex)
                {
                    log("[DBTcpRoundtrip] 临时 MySQL 数据库清理失败: " + databaseName + " Error=" + ex.Message);
                }
            }
        }

        private sealed class ValidationIdServer : IDisposable
        {
            private readonly int _port;
            private readonly ManualResetEventSlim _clientConnected = new(false);
            private readonly BoundedSerialExecutor _clientExecutor = new(8);
            private TcpListener _listener;
            private TcpClient _client;
            private CancellationTokenSource _cancellation;
            private Task _acceptTask;
            private Task _readTask;

            public ValidationIdServer(int port)
            {
                _port = port;
            }

            public void Start()
            {
                _cancellation = new CancellationTokenSource();
                _listener = new TcpListener(IPAddress.Loopback, _port);
                _listener.Start();
                _acceptTask = Task.Run(AcceptLoop);
            }

            public void WaitForClient(TimeSpan timeout)
            {
                if (!_clientConnected.Wait(timeout))
                {
                    throw new InvalidOperationException("验证 ID 服务等待 DBSvr 连接超时。");
                }
            }

            public void OpenSession(string account, int sessionId, string ipAddress)
            {
                var text = "(" + Grobal2.SS_OPENSESSION + "/" + account + "/" + sessionId + "/0/0/" + ipAddress + ")";
                var data = HUtil32.GetBytes(text);
                _clientExecutor.Execute(() =>
                {
                    if (_client == null || !_client.Connected)
                    {
                        throw new InvalidOperationException("验证 ID 服务尚未连接 DBSvr，无法下发会话。");
                    }

                    var stream = _client.GetStream();
                    stream.Write(data, 0, data.Length);
                    stream.Flush();
                });
            }

            public void Dispose()
            {
                try
                {
                    _cancellation?.Cancel();
                }
                catch
                {
                }

                try
                {
                    _listener?.Stop();
                }
                catch
                {
                }

                _clientExecutor.Execute(() =>
                {
                    try
                    {
                        _client?.Close();
                    }
                    catch
                    {
                    }
                });

                try
                {
                    _acceptTask?.Wait(1000);
                    _readTask?.Wait(1000);
                }
                catch
                {
                }

                _clientConnected.Dispose();
                _cancellation?.Dispose();
            }

            private void AcceptLoop()
            {
                try
                {
                    while (_cancellation != null && !_cancellation.IsCancellationRequested)
                    {
                        var client = _listener.AcceptTcpClient();
                        _clientExecutor.Execute(() =>
                        {
                            _client?.Close();
                            _client = client;
                            _clientConnected.Set();
                        });

                        _readTask = Task.Run(() => ReadLoop(client));
                    }
                }
                catch (ObjectDisposedException)
                {
                }
                catch (SocketException)
                {
                }
            }

            private void ReadLoop(TcpClient client)
            {
                var buffer = new byte[512];
                try
                {
                    var stream = client.GetStream();
                    while (_cancellation != null && !_cancellation.IsCancellationRequested)
                    {
                        var read = stream.Read(buffer, 0, buffer.Length);
                        if (read <= 0)
                        {
                            return;
                        }
                    }
                }
                catch
                {
                }
            }
        }
    }
}
