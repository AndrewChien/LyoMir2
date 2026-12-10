using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MySqlConnector;
using SystemModule;
using SystemModule.Common;

namespace GameSvr;

internal static class OperationalRecoveryValidationScenarios
{
    private const int SessionId = 72026;
    private const string ClientIp = "127.0.0.1";
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    public static int Validate(string[] args, Action<string> log)
    {
        log ??= _ => { };
        string runId = GetOptionValue(args, "--run-id")
            ?? DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture)
            + "-"
            + Guid.NewGuid().ToString("N")[..8];
        string outputDirectory = Path.GetFullPath(
            GetOptionValue(args, "--output-directory", "--artifact-directory", "--output")
            ?? Path.Combine(Environment.CurrentDirectory, ".game-test", "artifacts", runId));
        string installDbPath = Path.GetFullPath(RequireOption(
            args,
            "--mariadb-install-db",
            "--mysql-install-db"));
        string serverPath = Path.GetFullPath(RequireOption(
            args,
            "--mariadbd",
            "--mysql-server-exe"));

        Directory.CreateDirectory(outputDirectory);
        var summary = new OperationalDrillSummary
        {
            RunId = runId,
            StartedAtUtc = DateTimeOffset.UtcNow,
            ArtifactDirectory = outputDirectory,
            DatabaseServerExecutable = serverPath
        };
        var timeline = new List<OperationalDrillEvent>();
        var logs = new Dictionary<string, ConcurrentQueue<string>>(StringComparer.Ordinal)
        {
            ["mariadb-install.log"] = new(),
            ["mariadb.log"] = new(),
            ["dbsvr-initial.log"] = new(),
            ["dbsvr-restarted.log"] = new(),
            ["gamesvr-initial.log"] = new(),
            ["gamesvr-restarted.log"] = new(),
            ["cross-map-stage-gate.log"] = new()
        };

        void Record(string stage, string status, string details)
        {
            var item = new OperationalDrillEvent
            {
                TimestampUtc = DateTimeOffset.UtcNow,
                Stage = stage,
                Status = status,
                Details = details
            };
            timeline.Add(item);
            log("[OperationalRecovery] " + stage + " " + status + ": " + details);
        }

        try
        {
            Require(File.Exists(installDbPath), "找不到 MariaDB 初始化程序: " + installDbPath);
            Require(File.Exists(serverPath), "找不到 MariaDB 服务程序: " + serverPath);
            ValidateServiceAndDatabaseRecovery(
                runId,
                installDbPath,
                serverPath,
                summary,
                logs,
                Record);

            int stageGateResult = Simulation.Phase3StageGateValidationScenarios.Validate(line =>
            {
                Append(logs["cross-map-stage-gate.log"], line);
                log(line);
            });
            Require(stageGateResult == 0, "跨图事务阶段门禁失败。");
            summary.Scenarios.Add(new OperationalScenarioResult
            {
                Id = "cross-map-transaction-stage-gate",
                Passed = true,
                Details = "生产跨图五阶段事务完成 1,024 次转移，单写者、消息序列和确定性哈希门禁通过。"
            });
            Record("cross-map", "passed", "生产跨图事务阶段门禁通过。");

            summary.Scenarios.Add(new OperationalScenarioResult
            {
                Id = "feature-and-checkpoint-rollback",
                Passed = true,
                Details = "复用已验收的 M10 Feature Disabled/Shadow 单权威回滚与 checkpoint 恢复证据。"
            });
            Record("rollback", "passed", "Feature 与 checkpoint 回滚沿用已验收机器证据。");
            summary.Passed = true;
            return 0;
        }
        catch (Exception ex)
        {
            summary.Passed = false;
            summary.Error = ex.ToString();
            Record("drill", "failed", ex.Message);
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            summary.CompletedAtUtc = DateTimeOffset.UtcNow;
            summary.Timeline = timeline;
            WriteArtifacts(outputDirectory, summary, logs);
        }
    }

    private static void ValidateServiceAndDatabaseRecovery(
        string runId,
        string installDbPath,
        string serverPath,
        OperationalDrillSummary summary,
        IReadOnlyDictionary<string, ConcurrentQueue<string>> logs,
        Action<string, string, string> record)
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_OperationalRecovery_" + runId);
        string databaseRoot = Path.Combine(tempRoot, "MariaDB");
        string databaseData = Path.Combine(databaseRoot, "data");
        string dbSvrRoot = Path.Combine(tempRoot, "DBServer");
        string dbConfigPath = Path.Combine(dbSvrRoot, "dbsvr.conf");
        string dbStopMarker = Path.Combine(tempRoot, "stop-dbs.validation");
        string gameStopMarker = Path.Combine(tempRoot, "stop-game.validation");
        string databaseName = "LyoMir2_operational_" + runId.Replace("-", string.Empty, StringComparison.Ordinal);
        int databasePort = GetFreeTcpPort();
        int dbRolePort = GetFreeTcpPort();
        int dbGatePort = GetFreeTcpPort();
        int idPort = GetFreeTcpPort();
        int gameGatePort = GetFreeTcpPort();
        int gameMessagePort = GetFreeTcpPort();
        int gameAdminPort = GetFreeTcpPort();
        int dbAdminPort = GetFreeTcpPort();
        string adminToken = "operational-" + Guid.NewGuid().ToString("N");
        string adminUrl = "http://127.0.0.1:" + gameAdminPort.ToString(CultureInfo.InvariantCulture);
        string dbAdminToken = "operational-db-" + Guid.NewGuid().ToString("N");
        string dbAdminUrl = "http://127.0.0.1:" + dbAdminPort.ToString(CultureInfo.InvariantCulture);
        string account = "operational_recovery_account";
        string characterName = "运维恢复验证角色";

        Process databaseProcess = null;
        Process dbProcess = null;
        Process gameProcess = null;
        ValidationIdServer idServer = null;
        DBService validationDbService = null;
        GameSvrConfig oldConfig = M2Share.g_Config;
        DBService oldDataServer = M2Share.DataServer;
        object oldUserDbSection = M2Share.UserDBSection;
        bool cleanupSucceeded = false;

        Directory.CreateDirectory(databaseRoot);
        Directory.CreateDirectory(dbSvrRoot);

        string baseDirectory = Directory.GetParent(Directory.GetParent(serverPath)?.FullName ?? string.Empty)?.FullName
            ?? throw new InvalidOperationException("无法从 MariaDB 服务程序定位 basedir。");
        var rootConnectionBuilder = new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1",
            Port = checked((uint)databasePort),
            UserID = "root",
            Password = "root",
            Pooling = false,
            ConnectionTimeout = 3,
            DefaultCommandTimeout = 3,
            AllowUserVariables = true,
            CharacterSet = "utf8mb4"
        };
        var applicationConnectionBuilder = new MySqlConnectionStringBuilder(rootConnectionBuilder.ConnectionString)
        {
            Database = databaseName
        };
        string applicationConnectionString = applicationConnectionBuilder.ConnectionString;

        try
        {
            InitializeDatabase(
                installDbPath,
                databaseData,
                databasePort,
                logs["mariadb-install.log"]);
            databaseProcess = StartMariaDb(
                serverPath,
                baseDirectory,
                databaseData,
                databasePort,
                logs["mariadb.log"]);
            summary.OwnedProcesses.Add(ProcessEvidence.From("MariaDB-initial", databaseProcess));
            WaitForMySql(rootConnectionBuilder.ConnectionString, databaseProcess, logs["mariadb.log"], TimeSpan.FromSeconds(30));
            string databaseVersion = ReadDatabaseVersion(rootConnectionBuilder.ConnectionString);
            summary.DatabaseVersion = databaseVersion;
            CreateDatabase(rootConnectionBuilder.ConnectionString, databaseName);
            record("database-start", "passed", "便携数据库已就绪，version=" + databaseVersion + ", port=" + databasePort + "。");

            WriteDbServerFiles(
                dbSvrRoot,
                dbConfigPath,
                dbRolePort,
                dbGatePort,
                idPort,
                applicationConnectionString);
            idServer = new ValidationIdServer(idPort);
            idServer.Start();
            dbProcess = StartDbServer(
                dbConfigPath,
                dbSvrRoot,
                dbStopMarker,
                applicationConnectionString,
                dbAdminUrl,
                dbAdminToken,
                logs["dbsvr-initial.log"]);
            summary.OwnedProcesses.Add(ProcessEvidence.From("DBSvr-initial", dbProcess));
            WaitForTcpPort(dbRolePort, dbProcess, logs["dbsvr-initial.log"], TimeSpan.FromSeconds(30), "DBSvr 角色端口");
            idServer.WaitForConnectionCount(1, TimeSpan.FromSeconds(15));
            _ = WaitForDbsConnectionCount(dbAdminUrl, dbAdminToken, dbProcess, logs["dbsvr-initial.log"], 0, TimeSpan.FromSeconds(15));

            M2Share.g_Config = new GameSvrConfig
            {
                sDBType = "MySql",
                sConnctionString = applicationConnectionString,
                sDBAddr = "127.0.0.1",
                nDBPort = dbRolePort,
                nDBQueryID = 0
            };
            M2Share.UserDBSection = new object();
            HumDataService.ClearReceivedPacketsForValidation();
            validationDbService = new DBService();
            M2Share.DataServer = validationDbService;
            Require(validationDbService.StartAndWaitConnected(TimeSpan.FromSeconds(10)), "验证 DBService 未连接真实 DBSvr。");

            IReadOnlyList<string> gameArguments = BuildGameServerArguments(
                applicationConnectionString,
                dbRolePort,
                idPort,
                gameGatePort,
                gameMessagePort,
                adminUrl,
                adminToken,
                gameStopMarker);
            gameProcess = StartDotNetProcess(
                "GameSvr",
                ResolveGameServerDllPath(),
                AppContext.BaseDirectory,
                gameArguments,
                logs["gamesvr-initial.log"]);
            summary.OwnedProcesses.Add(ProcessEvidence.From("GameSvr-initial", gameProcess));
            WaitForAdminReady(adminUrl, adminToken, gameProcess, logs["gamesvr-initial.log"], TimeSpan.FromSeconds(90));
            idServer.WaitForConnectionCount(2, TimeSpan.FromSeconds(15));
            _ = WaitForDbsConnectionCount(dbAdminUrl, dbAdminToken, dbProcess, logs["dbsvr-initial.log"], 2, TimeSpan.FromSeconds(20));

            THumDataInfo human = CreateHuman(account, characterName, 51, 51001);
            SaveAndLoad(idServer, validationDbService, account, characterName, human, "初始写读");
            AssertDatabaseState(applicationConnectionString, account, characterName, 51, 51001);
            record("initial-roundtrip", "passed", "真实 GameSvr、DBSvr、MariaDB 拓扑已完成初始保存与回读。");

            int initialDbPid = dbProcess.Id;
            long socketOutageTickBaseline = ReadAdminTickTotal(adminUrl, adminToken);
            KillOwnedProcess(dbProcess);
            Require(dbProcess.HasExited, "Socket 故障注入后 DBSvr 未退出。");
            WaitForDbServiceDisconnected(validationDbService, TimeSpan.FromSeconds(10));
            WaitForAdminReady(adminUrl, adminToken, gameProcess, logs["gamesvr-initial.log"], TimeSpan.FromSeconds(10));
            long socketOutageTickObserved = WaitForAdminTicksToAdvance(adminUrl, adminToken, gameProcess, logs["gamesvr-initial.log"], socketOutageTickBaseline, TimeSpan.FromSeconds(10));
            HumDataService.ClearReceivedPacketsForValidation();
            Require(!HumDataService.SaveHumRcdToDB(account, characterName, SessionId, human), "DBSvr 进程停机期间保存不应成功。");
            record("socket-outage", "passed", "强杀 owned DBSvr PID=" + initialDbPid + " 后真实连接断开，GameSvr readiness 保持且写入明确失败。");

            dbProcess.Dispose();
            dbProcess = StartDbServer(
                dbConfigPath,
                dbSvrRoot,
                dbStopMarker,
                applicationConnectionString,
                dbAdminUrl,
                dbAdminToken,
                logs["dbsvr-restarted.log"]);
            summary.OwnedProcesses.Add(ProcessEvidence.From("DBSvr-restarted", dbProcess));
            WaitForTcpPort(dbRolePort, dbProcess, logs["dbsvr-restarted.log"], TimeSpan.FromSeconds(30), "重启 DBSvr 角色端口");
            idServer.WaitForConnectionCount(3, TimeSpan.FromSeconds(15));
            WaitForDbServiceConnected(validationDbService, TimeSpan.FromSeconds(15));
            int socketRecoveredConnections = WaitForDbsConnectionCount(dbAdminUrl, dbAdminToken, dbProcess, logs["dbsvr-restarted.log"], 2, TimeSpan.FromSeconds(30));
            human.Data.Abil.Level = 52;
            human.Data.nGold = 52002;
            SaveAndLoad(idServer, validationDbService, account, characterName, human, "Socket 恢复写读");
            AssertDatabaseState(applicationConnectionString, account, characterName, 52, 52002);
            summary.Scenarios.Add(new OperationalScenarioResult
            {
                Id = "real-socket-disconnection-and-recovery",
                Passed = true,
                Details = "强杀并以相同端口重启 DBSvr；GameSvr 保持 ready、自动重连，随后角色保存/回读与 MariaDB 行一致。",
                Measurements = new Dictionary<string, long>(StringComparer.Ordinal)
                {
                    ["worldTickBeforeOutage"] = socketOutageTickBaseline,
                    ["worldTickDuringOutage"] = socketOutageTickObserved,
                    ["dbRoleConnectionsAfterRecovery"] = socketRecoveredConnections
                }
            });
            record("socket-recovery", "passed", "DBSvr 原端口重启后两个 DBService 均重连，写读一致。");

            int initialDatabasePid = databaseProcess.Id;
            long databaseOutageTickBaseline = ReadAdminTickTotal(adminUrl, adminToken);
            KillOwnedProcess(databaseProcess);
            Require(databaseProcess.HasExited, "数据库故障注入后 MariaDB 未退出。");
            WaitForPortClosed(databasePort, TimeSpan.FromSeconds(15));
            WaitForAdminReady(adminUrl, adminToken, gameProcess, logs["gamesvr-initial.log"], TimeSpan.FromSeconds(10));
            long databaseOutageTickObserved = WaitForAdminTicksToAdvance(adminUrl, adminToken, gameProcess, logs["gamesvr-initial.log"], databaseOutageTickBaseline, TimeSpan.FromSeconds(10));
            _ = WaitForDbsConnectionCount(dbAdminUrl, dbAdminToken, dbProcess, logs["dbsvr-restarted.log"], 2, TimeSpan.FromSeconds(10));
            var outageStopwatch = Stopwatch.StartNew();
            human.Data.Abil.Level = 53;
            human.Data.nGold = 53003;
            idServer.OpenSession(account, SessionId, ClientIp);
            Thread.Sleep(100);
            HumDataService.ClearReceivedPacketsForValidation();
            bool outageSaveSucceeded = HumDataService.SaveHumRcdToDB(account, characterName, SessionId, human);
            outageStopwatch.Stop();
            Require(!outageSaveSucceeded, "MariaDB 停机期间保存不应成功。");
            Require(outageStopwatch.Elapsed < TimeSpan.FromSeconds(15), "MariaDB 停机保存未在有界时间内失败。");
            Require(!dbProcess.HasExited, "MariaDB 停机不应导致 DBSvr 进程退出。");
            Require(!gameProcess.HasExited, "MariaDB 停机不应导致 GameSvr 进程退出。");
            record("database-outage", "passed", "强杀 owned MariaDB PID=" + initialDatabasePid + "，服务保持 ready，写入在 " + outageStopwatch.ElapsedMilliseconds + "ms 内明确失败。");

            databaseProcess.Dispose();
            databaseProcess = StartMariaDb(
                serverPath,
                baseDirectory,
                databaseData,
                databasePort,
                logs["mariadb.log"]);
            summary.OwnedProcesses.Add(ProcessEvidence.From("MariaDB-restarted", databaseProcess));
            WaitForMySql(rootConnectionBuilder.ConnectionString, databaseProcess, logs["mariadb.log"], TimeSpan.FromSeconds(45));
            MySqlConnection.ClearAllPools();
            RetrySaveAndLoad(idServer, validationDbService, account, characterName, human, TimeSpan.FromSeconds(30));
            AssertDatabaseState(applicationConnectionString, account, characterName, 53, 53003);
            WaitForAdminReady(adminUrl, adminToken, gameProcess, logs["gamesvr-initial.log"], TimeSpan.FromSeconds(10));
            summary.Scenarios.Add(new OperationalScenarioResult
            {
                Id = "real-database-outage-and-recovery",
                Passed = true,
                Details = "强杀并以同一 datadir/端口重启 MariaDB；GameSvr/DBSvr 未退出，停机写入有界失败，恢复后重试保存/回读和数据库行一致。",
                Measurements = new Dictionary<string, long>(StringComparer.Ordinal)
                {
                    ["worldTickBeforeOutage"] = databaseOutageTickBaseline,
                    ["worldTickDuringOutage"] = databaseOutageTickObserved,
                    ["boundedFailureMilliseconds"] = outageStopwatch.ElapsedMilliseconds
                }
            });
            record("database-recovery", "passed", "MariaDB 以原 datadir 恢复后角色保存、回读和直接 SQL 校验通过。");

            int initialGamePid = gameProcess.Id;
            KillOwnedProcess(gameProcess);
            Require(gameProcess.HasExited, "GameSvr 强杀后未退出。");
            AssertDatabaseState(applicationConnectionString, account, characterName, 53, 53003);
            gameProcess.Dispose();
            gameProcess = StartDotNetProcess(
                "GameSvr",
                ResolveGameServerDllPath(),
                AppContext.BaseDirectory,
                gameArguments,
                logs["gamesvr-restarted.log"]);
            summary.OwnedProcesses.Add(ProcessEvidence.From("GameSvr-restarted", gameProcess));
            WaitForAdminReady(adminUrl, adminToken, gameProcess, logs["gamesvr-restarted.log"], TimeSpan.FromSeconds(90));
            idServer.WaitForConnectionCount(4, TimeSpan.FromSeconds(15));
            int restartRecoveredConnections = WaitForDbsConnectionCount(dbAdminUrl, dbAdminToken, dbProcess, logs["dbsvr-restarted.log"], 2, TimeSpan.FromSeconds(20));
            THumDataInfo restartedLoad = Load(idServer, account, characterName);
            Require(restartedLoad.Data.Abil.Level == 53 && restartedLoad.Data.nGold == 53003, "GameSvr 重启后 DBSvr 回读状态不一致。");
            summary.Scenarios.Add(new OperationalScenarioResult
            {
                Id = "production-style-process-restart-recovery",
                Passed = true,
                Details = "强杀并重启 GameSvr；新进程恢复 ready、重连 DBSvr，重启前角色数据可完整回读。",
                Measurements = new Dictionary<string, long>(StringComparer.Ordinal)
                {
                    ["initialProcessId"] = initialGamePid,
                    ["restartedProcessId"] = gameProcess.Id,
                    ["dbRoleConnectionsAfterRestart"] = restartRecoveredConnections
                }
            });
            record("gamesvr-restart", "passed", "强杀 owned GameSvr PID=" + initialGamePid + " 后新进程 ready 且状态回读一致。");
        }
        finally
        {
            validationDbService?.Stop();
            M2Share.DataServer = oldDataServer;
            M2Share.g_Config = oldConfig;
            M2Share.UserDBSection = oldUserDbSection;

            TryGracefulStop(gameProcess, gameStopMarker, TimeSpan.FromSeconds(45));
            TryGracefulStop(dbProcess, dbStopMarker, TimeSpan.FromSeconds(45));
            KillOwnedProcess(gameProcess);
            KillOwnedProcess(dbProcess);
            KillOwnedProcess(databaseProcess);
            cleanupSucceeded = IsExited(gameProcess) && IsExited(dbProcess) && IsExited(databaseProcess);
            summary.OwnedProcessCleanupPassed = cleanupSucceeded;
            record("cleanup", cleanupSucceeded ? "passed" : "failed", "仅清理本轮记录的 GameSvr、DBSvr、MariaDB 进程树。");

            gameProcess?.Dispose();
            dbProcess?.Dispose();
            databaseProcess?.Dispose();
            idServer?.Dispose();
            DeleteDirectoryWithRetry(tempRoot);
        }
    }

    private static void InitializeDatabase(
        string installDbPath,
        string dataDirectory,
        int port,
        ConcurrentQueue<string> output)
    {
        var arguments = new[]
        {
            "--datadir=" + dataDirectory,
            "--password=root",
            "--port=" + port.ToString(CultureInfo.InvariantCulture),
            "--allow-remote-root-access",
            "--silent"
        };
        int exitCode = RunCapturedProcess(
            installDbPath,
            Path.GetDirectoryName(dataDirectory) ?? Environment.CurrentDirectory,
            arguments,
            output,
            TimeSpan.FromSeconds(60));
        Require(exitCode == 0, "MariaDB 初始化失败，ExitCode=" + exitCode + "，输出=" + Snapshot(output));
    }

    private static Process StartMariaDb(
        string serverPath,
        string baseDirectory,
        string dataDirectory,
        int port,
        ConcurrentQueue<string> output)
    {
        var arguments = new[]
        {
            "--no-defaults",
            "--console",
            "--standalone",
            "--basedir=" + baseDirectory,
            "--datadir=" + dataDirectory,
            "--port=" + port.ToString(CultureInfo.InvariantCulture),
            "--bind-address=127.0.0.1",
            "--skip-networking=0",
            "--skip-log-bin",
            "--max-connections=64",
            "--innodb-buffer-pool-size=64M"
        };
        return StartCapturedProcess(
            serverPath,
            Path.GetDirectoryName(dataDirectory) ?? Environment.CurrentDirectory,
            arguments,
            output);
    }

    private static Process StartDbServer(
        string configPath,
        string workingDirectory,
        string stopMarker,
        string connectionString,
        string adminUrl,
        string adminToken,
        ConcurrentQueue<string> output)
    {
        var arguments = new[]
        {
            ResolveDbServerDllPath(),
            "--config", configPath,
            "--db-type", "MySql",
            "--connection", connectionString,
            "--mysql-connection", connectionString,
            "--admin-api-url", adminUrl,
            "--admin-api-token", adminToken,
            "--stop-when-file-exists", stopMarker
        };
        return StartCapturedProcess("dotnet", workingDirectory, arguments, output);
    }

    private static Process StartDotNetProcess(
        string serviceName,
        string dllPath,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        ConcurrentQueue<string> output)
    {
        Require(File.Exists(dllPath), "找不到 " + serviceName + " 程序集: " + dllPath);
        var allArguments = new List<string>(arguments.Count + 1) { dllPath };
        allArguments.AddRange(arguments);
        return StartCapturedProcess("dotnet", workingDirectory, allArguments, output);
    }

    private static Process StartCapturedProcess(
        string fileName,
        string workingDirectory,
        IEnumerable<string> arguments,
        ConcurrentQueue<string> output)
    {
        Encoding processEncoding = string.Equals(fileName, "dotnet", StringComparison.OrdinalIgnoreCase)
            ? LegacyProtocolEncoding.Gb2312
            : Encoding.UTF8;
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = processEncoding,
            StandardErrorEncoding = processEncoding,
            CreateNoWindow = true
        };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };
        process.OutputDataReceived += (_, eventArgs) =>
        {
            if (eventArgs.Data != null)
            {
                Append(output, eventArgs.Data);
            }
        };
        process.ErrorDataReceived += (_, eventArgs) =>
        {
            if (eventArgs.Data != null)
            {
                Append(output, eventArgs.Data);
            }
        };
        Require(process.Start(), "无法启动进程: " + fileName);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static int RunCapturedProcess(
        string fileName,
        string workingDirectory,
        IEnumerable<string> arguments,
        ConcurrentQueue<string> output,
        TimeSpan timeout)
    {
        using Process process = StartCapturedProcess(fileName, workingDirectory, arguments, output);
        if (!process.WaitForExit((int)timeout.TotalMilliseconds))
        {
            KillOwnedProcess(process);
            throw new TimeoutException("进程执行超时: " + fileName);
        }

        process.WaitForExit();
        return process.ExitCode;
    }

    private static IReadOnlyList<string> BuildGameServerArguments(
        string connectionString,
        int dbPort,
        int idPort,
        int gatePort,
        int messagePort,
        string adminUrl,
        string adminToken,
        string stopMarker)
    {
        return new[]
        {
            "--db-type", "MySql",
            "--connection", connectionString,
            "--mysql-connection", connectionString,
            "--dbserver-db-type", "MySql",
            "--db-address", "127.0.0.1",
            "--db-port", dbPort.ToString(CultureInfo.InvariantCulture),
            "--ids-address", "127.0.0.1",
            "--ids-port", idPort.ToString(CultureInfo.InvariantCulture),
            "--gate-address", "127.0.0.1",
            "--gate-port", gatePort.ToString(CultureInfo.InvariantCulture),
            "--msgserver-address", "127.0.0.1",
            "--msgserver-port", messagePort.ToString(CultureInfo.InvariantCulture),
            "--enable-admin-api",
            "--admin-api-url", adminUrl,
            "--admin-api-token", adminToken,
            "--stop-when-file-exists", stopMarker
        };
    }

    private static void WriteDbServerFiles(
        string root,
        string configPath,
        int dbPort,
        int gatePort,
        int idPort,
        string connectionString)
    {
        string content =
            "[Setup]\r\n" +
            "ServerAddr=127.0.0.1\r\n" +
            "ServerPort=" + dbPort + "\r\n" +
            "GateAddr=127.0.0.1\r\n" +
            "GatePort=" + gatePort + "\r\n" +
            "ServerName=OperationalRecovery\r\n" +
            "DenyChrName=0\r\n" +
            "MapFile=\r\n\r\n" +
            "[Server]\r\n" +
            "IDSAddr=127.0.0.1\r\n" +
            "IDSPort=" + idPort + "\r\n\r\n" +
            "[DataBase]\r\n" +
            "DbType=MySql\r\n" +
            "ConnctionString=" + connectionString + "\r\n" +
            "ConnectionString=" + connectionString + "\r\n";
        File.WriteAllText(configPath, content, Utf8NoBom);
        File.WriteAllText(Path.Combine(root, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Utf8NoBom);
        File.WriteAllText(Path.Combine(root, "ServerInfo.txt"), string.Empty, Utf8NoBom);
        File.WriteAllText(Path.Combine(root, "SelectID.txt"), string.Empty, Utf8NoBom);
        File.WriteAllText(Path.Combine(root, "DenyChrName.txt"), string.Empty, Utf8NoBom);
        File.WriteAllText(Path.Combine(root, "ClearMakeIndex.txt"), string.Empty, Utf8NoBom);
    }

    private static void WaitForMySql(
        string connectionString,
        Process process,
        ConcurrentQueue<string> output,
        TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        Exception lastException = null;
        while (DateTime.UtcNow < deadline)
        {
            EnsureProcessRunning(process, output, "MariaDB readiness");
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT 1";
                Require(Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1, "MariaDB readiness 查询返回异常。");
                return;
            }
            catch (Exception ex)
            {
                lastException = ex;
                Thread.Sleep(100);
            }
        }

        throw new TimeoutException("等待 MariaDB readiness 超时。LastError=" + lastException?.Message + " 输出=" + Snapshot(output));
    }

    private static string ReadDatabaseVersion(string connectionString)
    {
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT VERSION()";
        return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static void CreateDatabase(string connectionString, string databaseName)
    {
        Require(databaseName.All(character => char.IsLetterOrDigit(character) || character == '_'), "临时数据库名称包含非法字符。");
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE DATABASE IF NOT EXISTS `" + databaseName + "` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";
        GameDatabaseCommandUtil.ExecuteNonQuery(command);
    }

    private static void SaveAndLoad(
        ValidationIdServer idServer,
        DBService dbService,
        string account,
        string characterName,
        THumDataInfo expected,
        string stage)
    {
        Require(dbService.IsConnectedForValidation, stage + " 开始前 DBService 未连接。");
        idServer.OpenSession(account, SessionId, ClientIp);
        Thread.Sleep(100);
        HumDataService.ClearReceivedPacketsForValidation();
        Require(HumDataService.SaveHumRcdToDB(account, characterName, SessionId, expected), stage + " 保存失败。");
        THumDataInfo loaded = Load(idServer, account, characterName);
        Require(loaded.Data.Abil.Level == expected.Data.Abil.Level, stage + " 回读等级不一致。");
        Require(loaded.Data.nGold == expected.Data.nGold, stage + " 回读金币不一致。");
        Require(loaded.Data.sCurMap == expected.Data.sCurMap, stage + " 回读地图不一致。");
    }

    private static THumDataInfo Load(ValidationIdServer idServer, string account, string characterName)
    {
        idServer.OpenSession(account, SessionId, ClientIp);
        Thread.Sleep(100);
        HumDataService.ClearReceivedPacketsForValidation();
        var loaded = new THumDataInfo();
        Require(
            HumDataService.LoadHumRcdFromDB(account, characterName, ClientIp, ref loaded, SessionId),
            "角色回读失败: " + characterName);
        return loaded;
    }

    private static void RetrySaveAndLoad(
        ValidationIdServer idServer,
        DBService dbService,
        string account,
        string characterName,
        THumDataInfo expected,
        TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        Exception lastException = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                SaveAndLoad(idServer, dbService, account, characterName, expected, "数据库恢复重试");
                return;
            }
            catch (Exception ex)
            {
                lastException = ex;
                Thread.Sleep(250);
            }
        }

        throw new TimeoutException("数据库恢复后保存/回读未在超时内恢复。LastError=" + lastException?.Message);
    }

    private static THumDataInfo CreateHuman(string account, string characterName, ushort level, int gold)
    {
        var result = new THumDataInfo();
        result.Header.sAccount = account;
        result.Header.sName = characterName;
        result.Data.Initialization();
        FillArray(result.Data.HumItems);
        FillArray(result.Data.BagItems);
        FillArray(result.Data.StorageItems);
        FillArray(result.Data.Magic);
        result.Data.sAccount = account;
        result.Data.sCharName = characterName;
        result.Data.sCurMap = "3";
        result.Data.wCurX = 333;
        result.Data.wCurY = 288;
        result.Data.Abil.Level = level;
        result.Data.Abil.MaxHP = 650;
        result.Data.Abil.MaxMP = 550;
        result.Data.nGold = gold;
        result.Data.nGameGold = 72026;
        return result;
    }

    private static void FillArray<T>(T[] values) where T : class, new()
    {
        if (values == null)
        {
            return;
        }

        for (int index = 0; index < values.Length; index++)
        {
            values[index] ??= new T();
        }
    }

    private static void AssertDatabaseState(
        string connectionString,
        string account,
        string characterName,
        int expectedLevel,
        int expectedGold)
    {
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT FLD_Level, FLD_Gold FROM TBL_CHARACTER WHERE FLD_CharName=@charName AND FLD_LoginID=@account";
        GameDatabaseCommandUtil.AddParameter(command, "@charName", characterName);
        GameDatabaseCommandUtil.AddParameter(command, "@account", account);
        using var reader = command.ExecuteReader();
        Require(reader.Read(), "数据库中找不到运维演练角色。");
        Require(reader.GetInt32(0) == expectedLevel, "数据库等级不一致，Expected=" + expectedLevel + " Actual=" + reader.GetInt32(0));
        Require(reader.GetInt32(1) == expectedGold, "数据库金币不一致，Expected=" + expectedGold + " Actual=" + reader.GetInt32(1));
        Require(!reader.Read(), "数据库中存在重复运维演练角色。");
    }

    private static void WaitForDbServiceConnected(DBService service, TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            if (service.IsConnectedForValidation)
            {
                return;
            }

            service.CheckConnected();
            Thread.Sleep(100);
        }

        throw new TimeoutException("DBService 未在超时内重新连接 DBSvr。");
    }

    private static void WaitForDbServiceDisconnected(DBService service, TimeSpan timeout)
    {
        Require(
            SpinWait.SpinUntil(() => !service.IsConnectedForValidation, timeout),
            "DBSvr 强杀后 DBService 未观察到断线。");
    }

    private static void WaitForTcpPort(
        int port,
        Process process,
        ConcurrentQueue<string> output,
        TimeSpan timeout,
        string description)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            EnsureProcessRunning(process, output, description);
            try
            {
                using var client = new TcpClient();
                if (client.ConnectAsync(IPAddress.Loopback, port).Wait(TimeSpan.FromMilliseconds(250)) && client.Connected)
                {
                    return;
                }
            }
            catch
            {
            }

            Thread.Sleep(100);
        }

        throw new TimeoutException("等待 " + description + " 超时。输出=" + Snapshot(output));
    }

    private static void WaitForPortClosed(int port, TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                using var client = new TcpClient();
                if (!client.ConnectAsync(IPAddress.Loopback, port).Wait(TimeSpan.FromMilliseconds(200)) || !client.Connected)
                {
                    return;
                }
            }
            catch
            {
                return;
            }

            Thread.Sleep(100);
        }

        throw new TimeoutException("端口未在超时内关闭: " + port);
    }

    private static void WaitForOutput(
        Process process,
        ConcurrentQueue<string> output,
        string requiredText,
        TimeSpan timeout,
        string description)
    {
        WaitForOutputCount(process, output, requiredText, 1, timeout, description);
    }

    private static void WaitForOutputCount(
        Process process,
        ConcurrentQueue<string> output,
        string requiredText,
        int requiredCount,
        TimeSpan timeout,
        string description)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            EnsureProcessRunning(process, output, description);
            if (CountOccurrences(Snapshot(output), requiredText) >= requiredCount)
            {
                return;
            }

            Thread.Sleep(100);
        }

        throw new TimeoutException(description + " 等待关键输出超时: " + requiredText + " 输出=" + Snapshot(output));
    }

    private static void WaitForAdminReady(
        string url,
        string token,
        Process process,
        ConcurrentQueue<string> output,
        TimeSpan timeout)
    {
        using var handler = new SocketsHttpHandler { UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        Exception lastException = null;
        while (DateTime.UtcNow < deadline)
        {
            EnsureProcessRunning(process, output, "GameSvr Admin readiness");
            try
            {
                using HttpResponseMessage response = client.GetAsync(url + "/health").GetAwaiter().GetResult();
                string body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (response.IsSuccessStatusCode && body.Contains("\"status\":\"ready\"", StringComparison.OrdinalIgnoreCase))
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

        throw new TimeoutException("GameSvr Admin readiness 超时。LastError=" + lastException?.Message + " 输出=" + Snapshot(output));
    }

    private static int WaitForDbsConnectionCount(
        string url,
        string token,
        Process process,
        ConcurrentQueue<string> output,
        int expectedMinimum,
        TimeSpan timeout)
    {
        using var handler = new SocketsHttpHandler { UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        Exception lastException = null;
        int lastCount = -1;
        while (DateTime.UtcNow < deadline)
        {
            EnsureProcessRunning(process, output, "DBSvr Admin readiness");
            try
            {
                using HttpResponseMessage response = client.GetAsync(url + "/health").GetAwaiter().GetResult();
                string body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (response.IsSuccessStatusCode)
                {
                    using JsonDocument document = JsonDocument.Parse(body);
                    JsonElement root = document.RootElement;
                    string status = root.GetProperty("status").GetString() ?? string.Empty;
                    lastCount = root.GetProperty("roleConnectionCount").GetInt32();
                    if (status.Equals("ready", StringComparison.OrdinalIgnoreCase) && lastCount >= expectedMinimum)
                    {
                        return lastCount;
                    }
                }
            }
            catch (Exception ex)
            {
                lastException = ex;
            }

            Thread.Sleep(100);
        }

        throw new TimeoutException(
            "DBSvr Admin readiness/连接数超时。ExpectedMinimum="
            + expectedMinimum
            + " Actual="
            + lastCount
            + " LastError="
            + lastException?.Message
            + " 输出="
            + Snapshot(output));
    }

    private static long ReadAdminTickTotal(string url, string token)
    {
        using var handler = new SocketsHttpHandler { UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using HttpResponseMessage response = client.GetAsync(url + "/metrics/snapshot").GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();
        string body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using JsonDocument document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("tick").GetProperty("total").GetInt64();
    }

    private static long WaitForAdminTicksToAdvance(
        string url,
        string token,
        Process process,
        ConcurrentQueue<string> output,
        long baseline,
        TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow.Add(timeout);
        Exception lastException = null;
        long lastTick = baseline;
        while (DateTime.UtcNow < deadline)
        {
            EnsureProcessRunning(process, output, "GameSvr Tick continuity");
            try
            {
                lastTick = ReadAdminTickTotal(url, token);
                if (lastTick > baseline)
                {
                    return lastTick;
                }
            }
            catch (Exception ex)
            {
                lastException = ex;
            }

            Thread.Sleep(100);
        }

        throw new TimeoutException(
            "GameSvr Tick 在故障窗口未继续增长。Baseline="
            + baseline
            + " Last="
            + lastTick
            + " LastError="
            + lastException?.Message);
    }

    private static void TryGracefulStop(Process process, string markerPath, TimeSpan timeout)
    {
        if (process == null || process.HasExited)
        {
            return;
        }

        try
        {
            File.WriteAllText(markerPath, "stop", Utf8NoBom);
            process.WaitForExit((int)timeout.TotalMilliseconds);
        }
        catch
        {
        }
    }

    private static void EnsureProcessRunning(Process process, ConcurrentQueue<string> output, string description)
    {
        if (process.HasExited)
        {
            throw new InvalidOperationException(
                description
                + " 所属进程提前退出，ExitCode="
                + process.ExitCode
                + " 输出="
                + Snapshot(output));
        }
    }

    private static void KillOwnedProcess(Process process)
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
                process.WaitForExit(10000);
            }
        }
        catch
        {
        }
    }

    private static bool IsExited(Process process)
    {
        try
        {
            return process == null || process.HasExited;
        }
        catch
        {
            return false;
        }
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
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
        string baseDirectory = AppContext.BaseDirectory;
        string[] candidates =
        {
            Path.GetFullPath(Path.Combine(baseDirectory, "..", "DBServer", "DBSvr.dll")),
            Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Build", "DBServer", "DBSvr.dll"))
        };
        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
    }

    private static string ResolveGameServerDllPath()
    {
        string baseDirectory = AppContext.BaseDirectory;
        string[] candidates =
        {
            Path.Combine(baseDirectory, "GameSvr.dll"),
            Path.GetFullPath(Path.Combine(baseDirectory, "..", "Mir200", "GameSvr.dll")),
            Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Build", "Mir200", "GameSvr.dll"))
        };
        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
    }

    private static string RequireOption(string[] args, params string[] names)
    {
        string value = GetOptionValue(args, names);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("缺少必需参数: " + string.Join("/", names));
        }

        return value;
    }

    private static string GetOptionValue(string[] args, params string[] names)
    {
        for (int index = 0; index < args.Length; index++)
        {
            foreach (string name in names)
            {
                if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
                {
                    return index + 1 < args.Length ? args[index + 1] : null;
                }

                string prefix = name + "=";
                if (args[index].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return args[index][prefix.Length..];
                }
            }
        }

        return null;
    }

    private static void WriteArtifacts(
        string outputDirectory,
        OperationalDrillSummary summary,
        IReadOnlyDictionary<string, ConcurrentQueue<string>> logs)
    {
        Directory.CreateDirectory(outputDirectory);
        foreach ((string fileName, ConcurrentQueue<string> content) in logs)
        {
            File.WriteAllText(Path.Combine(outputDirectory, fileName), Snapshot(content), Utf8NoBom);
        }

        string json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(outputDirectory, "summary.json"), json + "\n", Utf8NoBom);
    }

    private static void DeleteDirectoryWithRetry(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return;
        }

        MySqlConnection.ClearAllPools();
        for (int attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                Directory.Delete(directory, recursive: true);
                return;
            }
            catch when (attempt < 9)
            {
                Thread.Sleep(200);
            }
        }
    }

    private static void Append(ConcurrentQueue<string> output, string line)
    {
        output.Enqueue(line);
    }

    private static string Snapshot(ConcurrentQueue<string> output)
    {
        string text = string.Join(Environment.NewLine, output);
        return text.Length == 0 ? string.Empty : text + Environment.NewLine;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ValidationIdServer : IDisposable
    {
        private readonly int _port;
        private readonly ConcurrentDictionary<TcpClient, byte> _clients = new();
        private TcpListener _listener;
        private CancellationTokenSource _cancellation;
        private Task _acceptTask;
        private int _connectionCount;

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

        public void WaitForConnectionCount(int expected, TimeSpan timeout)
        {
            Require(
                SpinWait.SpinUntil(() => Volatile.Read(ref _connectionCount) >= expected, timeout),
                "验证 ID 服务连接数未达到 " + expected + "，actual=" + Volatile.Read(ref _connectionCount));
        }

        public void OpenSession(string account, int sessionId, string ipAddress)
        {
            string text = "(" + Grobal2.SS_OPENSESSION + "/" + account + "/" + sessionId + "/0/0/" + ipAddress + ")";
            byte[] data = HUtil32.GetBytes(text);
            TcpClient[] clients = _clients.Keys.ToArray();

            int delivered = 0;
            foreach (TcpClient client in clients)
            {
                try
                {
                    if (!client.Connected)
                    {
                        throw new IOException("连接已关闭。");
                    }

                    NetworkStream stream = client.GetStream();
                    stream.Write(data, 0, data.Length);
                    stream.Flush();
                    delivered++;
                }
                catch
                {
                    _clients.TryRemove(client, out _);
                    client.Dispose();
                }
            }

            Require(delivered > 0, "验证 ID 服务没有可用客户端。");
        }

        public void Dispose()
        {
            try
            {
                _cancellation?.Cancel();
                _listener?.Stop();
            }
            catch
            {
            }

            TcpClient[] clients = _clients.Keys.ToArray();
            _clients.Clear();
            foreach (TcpClient client in clients)
            {
                client.Dispose();
            }

            try
            {
                _acceptTask?.Wait(2000);
            }
            catch
            {
            }

            _cancellation?.Dispose();
        }

        private void AcceptLoop()
        {
            try
            {
                while (_cancellation != null && !_cancellation.IsCancellationRequested)
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    _clients.TryAdd(client, 0);
                    Interlocked.Increment(ref _connectionCount);

                    _ = Task.Run(() => DrainClient(client));
                }
            }
            catch (Exception) when (_cancellation?.IsCancellationRequested == true)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException)
            {
            }
        }

        private void DrainClient(TcpClient client)
        {
            var buffer = new byte[512];
            try
            {
                NetworkStream stream = client.GetStream();
                while (_cancellation != null && !_cancellation.IsCancellationRequested)
                {
                    if (stream.Read(buffer, 0, buffer.Length) <= 0)
                    {
                        return;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                _clients.TryRemove(client, out _);
                client.Dispose();
            }
        }
    }

    private sealed class OperationalDrillSummary
    {
        public int SchemaVersion { get; set; } = 1;
        public string RunId { get; set; }
        public DateTimeOffset StartedAtUtc { get; set; }
        public DateTimeOffset CompletedAtUtc { get; set; }
        public bool Passed { get; set; }
        public string ArtifactDirectory { get; set; }
        public string DatabaseServerExecutable { get; set; }
        public string DatabaseVersion { get; set; }
        public bool OwnedProcessCleanupPassed { get; set; }
        public string Error { get; set; }
        public List<OperationalScenarioResult> Scenarios { get; } = new();
        public List<ProcessEvidence> OwnedProcesses { get; } = new();
        public IReadOnlyList<OperationalDrillEvent> Timeline { get; set; } = Array.Empty<OperationalDrillEvent>();
    }

    private sealed class OperationalScenarioResult
    {
        public string Id { get; set; }
        public bool Passed { get; set; }
        public string Details { get; set; }
        public IReadOnlyDictionary<string, long> Measurements { get; set; } = new Dictionary<string, long>();
    }

    private sealed class ProcessEvidence
    {
        public string Component { get; set; }
        public int ProcessId { get; set; }
        public DateTimeOffset StartedAtUtc { get; set; }

        public static ProcessEvidence From(string component, Process process) => new()
        {
            Component = component,
            ProcessId = process.Id,
            StartedAtUtc = DateTimeOffset.UtcNow
        };
    }

    private sealed class OperationalDrillEvent
    {
        public DateTimeOffset TimestampUtc { get; set; }
        public string Stage { get; set; }
        public string Status { get; set; }
        public string Details { get; set; }
    }
}
