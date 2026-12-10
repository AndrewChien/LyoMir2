using System.Runtime;
using System.Text;
using AdminContracts;
using GameSvr.Configs;
using GameSvr.Runtime;
using GameSvr.Scripting;
using GameSvr.Scripting.Ai;
using SystemModule.Common;
using MySqlConnector;

namespace GameSvr
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            GCSettings.LatencyMode = GCSettings.IsServerGC ? GCLatencyMode.Batch : GCLatencyMode.Interactive;
            ApplyPendingSaveDrainPolicy(args, M2Share.MainOutMessage);
            ApplyPendingSaveJournalOverride(args);

            if (HasArgument(args, "--compile-csharp-scripts-and-exit"))
            {
                CompileCSharpScriptsAndExit(args);
                return;
            }

            if (HasArgument(args, "--generate-csharp-script-draft-and-exit"))
            {
                await GenerateCSharpScriptDraftAndExit(args);
                return;
            }

            if (HasArgument(args, "--rollback-ai-script-draft-and-exit"))
            {
                RollbackAiScriptDraftAndExit(args);
                return;
            }

            if (HasArgument(args, "--validate-basic-db-and-exit"))
            {
                ValidateBasicDatabaseAndExit(args);
                return;
            }

            if (HasArgument(args, "--validate-mysql-connection-options-and-exit"))
            {
                ValidateMySqlConnectionOptionsAndExit(args);
                return;
            }

            if (HasArgument(args, "--validate-db-resilience-and-exit"))
            {
                Environment.ExitCode = GameDatabaseResilienceValidationScenarios.Validate(
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    M2Share.MainOutMessage);
                return;
            }

            if (HasArgument(args, "--validate-db-pending-drain-and-exit"))
            {
                Environment.ExitCode = DatabasePendingSaveDrainValidationScenarios.Validate(M2Share.MainOutMessage);
                return;
            }

            if (HasArgument(args, "--validate-db-tcp-roundtrip-and-exit"))
            {
                Environment.ExitCode = DatabaseTcpRoundtripValidationScenarios.Validate(args, M2Share.MainOutMessage);
                return;
            }

            if (HasArgument(args, "--validate-three-service-pending-drain-and-exit"))
            {
                Environment.ExitCode = DatabasePendingSaveDrainValidationScenarios.ValidateThreeServiceConcurrentShutdown(M2Share.MainOutMessage);
                return;
            }

            if (HasArgument(args, "--validate-operational-recovery-and-exit"))
            {
                Environment.ExitCode = OperationalRecoveryValidationScenarios.Validate(args, Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--validate-global-domain-runtime-and-exit"))
            {
                Environment.ExitCode = GlobalDomainRuntimeValidationScenarios.Validate(Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--validate-phase3-stage-gate-and-exit"))
            {
                Environment.ExitCode = Simulation.Phase3StageGateValidationScenarios.Validate(Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--archive-legacy-txt-and-exit") ||
                HasArgument(args, "--archive-legacy-txt-scripts-and-exit"))
            {
                ArchiveLegacyTxtAndExit(args);
                return;
            }

            if (HasArgument(args, "--validate-startup-and-exit"))
            {
                Environment.ExitCode = await ValidateStartupAndExit(args);
                return;
            }

            var stopWhenFileExists = GetOptionValue(args, "--stop-when-file-exists", "--shutdown-when-file-exists");
            var databaseOptions = CreateDatabaseStartupOptions(args);
            var pendingSaveOptions = CreateValidationPendingSaveOptions(args);
            var adminServerOptions = CreateGameAdminServerOptions(args);
            var configRoot = GetOptionValue(args, "--config-root", "--config-directory");
            if (!string.IsNullOrWhiteSpace(configRoot))
            {
                M2Share.ResetConfigPathForValidation(configRoot);
            }

            CancellationTokenSource cancellationToken = new CancellationTokenSource();
            var builder = new HostBuilder()
                .ConfigureLogging(logging =>
                {
                    logging.AddConsole();
                    logging.AddDebug();
                    logging.ClearProviders();
                })
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddSingleton<GameRuntimeServices>(_ => M2Share.RuntimeServices);
                    services.AddSingleton<GameApp>();
                    services.AddSingleton<GameAdminLogBuffer>();
                    services.AddSingleton(GameAdminRobotEventBuffer.Shared);
                    services.AddSingleton<GameAdminCommandService>();
                    services.AddSingleton<GameAdminScriptService>();
                    services.AddSingleton<GameAdminRuntimeService>();
                    services.AddSingleton<GameAdminPlayerService>();
                    services.AddSingleton<GameAdminRobotService>();
                    services.AddSingleton<GameAdminRobotInventoryService>();
                    services.AddSingleton<GameAdminRobotTaskTracker>();
                    services.AddSingleton<GameAdminRobotControlService>();
                    services.AddSingleton<GameAdminAnnouncementService>();
                    services.AddSingleton<GameAdminModerationService>();
                    services.AddSingleton<GameAdminMailCompensationService>();
                    services.AddSingleton<GameAdminMailParcelService>();
                    services.AddSingleton<GameAdminShopService>();
                    services.AddSingleton<GameAdminMapService>();
                    services.AddSingleton<GameAdminNpcService>();
                    services.AddSingleton<GameAdminMonsterService>();
                    services.AddSingleton<GameAdminDynamicVarService>();
                    services.AddSingleton<GameAdminGlobalValueService>();
                    services.AddSingleton<MirLog>();
                    services.AddSingleton<GameAdminStatusService>();
                    services.AddSingleton(M2Share.OverloadAuditLedger);
                    services.AddSingleton(M2Share.OverloadProtection);
                    services.AddSingleton<GameAdminOverloadAuditService>();
                    services.AddSingleton<GameAdminMetricsService>();
                    services.AddSingleton<GameAdminRuntimeTuningService>();
                    services.AddSingleton(adminServerOptions);
                    if (databaseOptions != null)
                    {
                        services.AddSingleton(databaseOptions);
                    }
                    if (pendingSaveOptions != null)
                    {
                        services.AddSingleton(pendingSaveOptions);
                        services.AddHostedService<ValidationPendingSaveHostedService>();
                    }

                    services.AddHostedService(serviceProvider =>
                        serviceProvider.GetRequiredService<GameOverloadAuditLedger>());
                    services.AddHostedService(serviceProvider =>
                        serviceProvider.GetRequiredService<GameRuntimeServices>().ScriptDatabase);
                    services.AddHostedService<AppService>();
                    services.AddHostedService(serviceProvider =>
                        serviceProvider.GetRequiredService<GameRuntimeServices>().GlobalDomains);
                    services.AddHostedService<TimedService>();
                    services.AddHostedService<GameAdminMetricsMonitorService>();
                    if (adminServerOptions.Enabled)
                    {
                        services.AddHostedService<GameAdminHostedService>();
                    }
                    if (!string.IsNullOrWhiteSpace(stopWhenFileExists))
                    {
                        services.AddSingleton(new ValidationShutdownOptions
                        {
                            ServiceName = "GameSvr",
                            StopWhenFileExists = stopWhenFileExists,
                            Log = M2Share.MainOutMessage
                        });
                        services.AddHostedService<ValidationShutdownHostedService>();
                    }
                });

            System.Console.CancelKeyPress += (sender, e) =>
            {
                cancellationToken.CancelAfter(2000);
            };

            try
            {
                await builder.RunConsoleAsync(cancellationToken.Token);
            }
            finally
            {
                M2Share.LogSystem?.Dispose();
            }
        }

        private static async Task<int> ValidateStartupAndExit(string[] args)
        {
            var timeoutSeconds = GetOptionInt(args, "--timeout-seconds", 60);
            var databaseOptions = CreateDatabaseStartupOptions(args);
            var requiredProvider = databaseOptions?.Provider ?? "Sqlite";
            var state = new StartupValidationState(TimeSpan.FromSeconds(timeoutSeconds), requiredProvider);
            using var cancellationToken = new CancellationTokenSource();
            cancellationToken.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds + 10));

            try
            {
                var builder = new HostBuilder()
                    .ConfigureLogging(logging =>
                    {
                        logging.AddConsole();
                        logging.AddDebug();
                        logging.ClearProviders();
                    })
                    .ConfigureServices((hostContext, services) =>
                    {
                        services.AddSingleton(state);
                        if (databaseOptions != null)
                        {
                            services.AddSingleton(databaseOptions);
                        }

                        services.AddSingleton<GameRuntimeServices>(_ => M2Share.RuntimeServices);
                        services.AddSingleton<GameApp>();
                        services.AddSingleton<MirLog>();
                        services.AddHostedService(serviceProvider =>
                            serviceProvider.GetRequiredService<GameRuntimeServices>().ScriptDatabase);
                        services.AddHostedService<AppService>();
                        services.AddHostedService(serviceProvider =>
                            serviceProvider.GetRequiredService<GameRuntimeServices>().GlobalDomains);
                        services.AddHostedService<TimedService>();
                        services.AddHostedService<StartupValidationHostedService>();
                    });

                await builder.RunConsoleAsync(cancellationToken.Token);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                state.Fail("[StartupValidation] GameSvr Host 启动验收被总超时取消。");
            }
            catch (Exception ex)
            {
                state.Fail("[StartupValidation] GameSvr Host 启动验收异常: " + ex);
            }
            finally
            {
                M2Share.LogSystem?.Dispose();
            }

            if (!state.Completed)
            {
                state.Fail("[StartupValidation] GameSvr Host 已退出，但未记录启动验收结果。");
            }

            if (!state.Success)
            {
                Console.Error.WriteLine(state.Message);
            }

            return state.Success ? 0 : 1;
        }

        private static void ValidateBasicDatabaseAndExit(string[] args)
        {
            var app = new GameApp();
            Environment.ExitCode = app.ValidateBasicDatabase(CreateDatabaseStartupOptions(args));
        }

        private static void ValidateMySqlConnectionOptionsAndExit(string[] args)
        {
            var result = DatabaseConfigSelfTest.ValidateMySqlConnectionOptions();
            ValidateGameConfigMySqlConnectionOptions(args, result);

            foreach (var line in result.Lines)
            {
                Console.WriteLine("[MySqlConnectionOptions] " + line);
            }

            Console.WriteLine("[MySqlConnectionOptions] 检查完成: errors=" + result.ErrorCount);
            Environment.ExitCode = result.Success ? 0 : 1;
        }

        private static void ValidateGameConfigMySqlConnectionOptions(string[] args, DatabaseConfigValidationResult result)
        {
            var originalProvider = M2Share.g_Config.sDBType;
            var originalMySqlConnectionString = M2Share.g_Config.sConnctionString;
            var originalSqliteConnectionString = M2Share.g_Config.sSqliteConnctionString;
            var originalOptions = M2Share.g_Config.MySqlConnectionOptions;
            var tempRoot = GetOptionValue(args, "--temp-dir", "--temp-directory");
            var tempDirectory = Path.Combine(
                string.IsNullOrWhiteSpace(tempRoot) ? Path.GetTempPath() : tempRoot,
                "LyoMir2_GameSvr_MySqlOptions_" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempDirectory);
                var configPath = Path.Combine(tempDirectory, "Server.conf");
                File.WriteAllText(
                    configPath,
                    "[DataBase]\r\n" +
                    "DbType=MySql\r\n" +
                    "ConnctionString=server=127.0.0.1;uid=root;pwd=root;database=Mir2;\r\n" +
                    "SqliteConnctionString=Data Source=.\\unused.db;Cache=Shared;Mode=ReadWriteCreate;\r\n" +
                    DatabaseConfig.MySqlPoolingKey + "=1\r\n" +
                    DatabaseConfig.MySqlMinPoolSizeKey + "=4\r\n" +
                    DatabaseConfig.MySqlMaxPoolSizeKey + "=3\r\n" +
                    DatabaseConfig.MySqlConnectionTimeoutSecondsKey + "=8\r\n" +
                    DatabaseConfig.MySqlDefaultCommandTimeoutSecondsKey + "=18\r\n" +
                    DatabaseConfig.MySqlKeepAliveSecondsKey + "=28\r\n" +
                    DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "=38\r\n" +
                    DatabaseConfig.MySqlConnectionLifeTimeSecondsKey + "=48\r\n" +
                    DatabaseConfig.MySqlConnectionResetKey + "=1\r\n" +
                    DatabaseConfig.MySqlAllowUserVariablesKey + "=1\r\n" +
                    DatabaseConfig.MySqlAllowZeroDatetimeKey + "=1\r\n" +
                    DatabaseConfig.MySqlConvertZeroDatetimeKey + "=1\r\n" +
                    DatabaseConfig.MySqlCharacterSetKey + "=utf8mb4\r\n",
                    new UTF8Encoding(false));

                var serverConfig = new ServerConfig(configPath);
                serverConfig.LoadConfig();

                if (M2Share.g_Config.sDBType == "MySql")
                {
                    result.Ok("GameSvr 配置 DbType=MySql。");
                }
                else
                {
                    result.Error("GameSvr 配置 DbType 期望 MySql，实际 " + M2Share.g_Config.sDBType);
                }

                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Pooling", "True");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Minimum Pool Size", "4");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Maximum Pool Size", "4");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Connection Timeout", "8", "Connect Timeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Default Command Timeout", "18", "Command Timeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Keepalive", "28", "Keep Alive");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Connection Idle Timeout", "38", "ConnectionIdleTimeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "GameSvr配置", M2Share.g_Config.sConnctionString, "Connection LifeTime", "48", "Connection Lifetime");

                if (serverConfig.ReadString("DataBase", DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey, "") == "38")
                {
                    result.Ok("GameSvr 配置缓存写回 " + DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "=38。");
                }
                else
                {
                    result.Error("GameSvr 配置缓存未写回 " + DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "。");
                }

                var builder = new MySqlConnectionStringBuilder(M2Share.g_Config.sConnctionString);
                if (builder.ConnectionIdleTimeout == 38 && builder.ConnectionLifeTime == 48 && builder.Keepalive == 28)
                {
                    result.Ok("GameSvr MySqlConnector 可解析空闲超时、生命周期与 KeepAlive。");
                }
                else
                {
                    result.Error("GameSvr MySqlConnector 解析运行参数不符合预期。");
                }
            }
            catch (Exception ex)
            {
                result.Error("GameSvr MySQL 连接参数配置自检异常: " + ex);
            }
            finally
            {
                M2Share.g_Config.sDBType = originalProvider;
                M2Share.g_Config.sConnctionString = originalMySqlConnectionString;
                M2Share.g_Config.sSqliteConnctionString = originalSqliteConnectionString;
                M2Share.g_Config.MySqlConnectionOptions = originalOptions;

                try
                {
                    if (Directory.Exists(tempDirectory))
                    {
                        Directory.Delete(tempDirectory, true);
                    }
                }
                catch
                {
                }
            }
        }

        private static GameDatabaseStartupOptions CreateDatabaseStartupOptions(string[] args)
        {
            var provider = GetOptionValue(args, "--db-type", "--provider");
            var mySqlConnection = GetOptionValue(args, "--mysql-connection", "--mysql-connection-string");
            var sqliteConnection = GetOptionValue(args, "--sqlite-connection", "--sqlite-connection-string");
            var activeConnection = GetOptionValue(args, "--connection", "--connection-string");
            var expectedDbServerProvider = GetOptionValue(args, "--dbserver-db-type", "--dbserver-provider");
            var dbAddress = GetOptionValue(args, "--db-address", "--db-addr", "--db-host");
            var idServerAddress = GetOptionValue(args, "--ids-address", "--ids-addr", "--id-address", "--id-addr");
            var gateAddress = GetOptionValue(args, "--gate-address", "--gate-addr");
            var msgServerAddress = GetOptionValue(args, "--msgserver-address", "--msgserver-addr", "--msg-address", "--msg-addr");
            var dbPort = GetOptionNullableInt(args, "--db-port");
            var idServerPort = GetOptionNullableInt(args, "--ids-port", "--id-port");
            var gatePort = GetOptionNullableInt(args, "--gate-port");
            var msgServerPort = GetOptionNullableInt(args, "--msgserver-port", "--msg-port");

            if (string.IsNullOrWhiteSpace(expectedDbServerProvider) && !string.IsNullOrWhiteSpace(provider))
            {
                expectedDbServerProvider = provider;
            }

            if (string.IsNullOrWhiteSpace(provider) &&
                string.IsNullOrWhiteSpace(mySqlConnection) &&
                string.IsNullOrWhiteSpace(sqliteConnection) &&
                string.IsNullOrWhiteSpace(activeConnection) &&
                string.IsNullOrWhiteSpace(expectedDbServerProvider) &&
                string.IsNullOrWhiteSpace(dbAddress) &&
                string.IsNullOrWhiteSpace(idServerAddress) &&
                string.IsNullOrWhiteSpace(gateAddress) &&
                string.IsNullOrWhiteSpace(msgServerAddress) &&
                !dbPort.HasValue &&
                !idServerPort.HasValue &&
                !gatePort.HasValue &&
                !msgServerPort.HasValue)
            {
                return null;
            }

            return new GameDatabaseStartupOptions
            {
                Provider = provider,
                MySqlConnectionString = mySqlConnection,
                SqliteConnectionString = sqliteConnection,
                ActiveConnectionString = activeConnection,
                ExpectedDbServerProvider = string.IsNullOrWhiteSpace(expectedDbServerProvider)
                    ? null
                    : DatabaseConfig.NormalizeProviderName(expectedDbServerProvider),
                DbAddress = dbAddress,
                DbPort = dbPort,
                IdServerAddress = idServerAddress,
                IdServerPort = idServerPort,
                GateAddress = gateAddress,
                GatePort = gatePort,
                MsgServerAddress = msgServerAddress,
                MsgServerPort = msgServerPort
            };
        }

        private static ValidationPendingSaveOptions CreateValidationPendingSaveOptions(string[] args)
        {
            var account = GetOptionValue(args, "--validation-pending-save-account");
            var characterName = GetOptionValue(args, "--validation-pending-save-char", "--validation-pending-save-character");
            if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(characterName))
            {
                return null;
            }

            return new ValidationPendingSaveOptions
            {
                Account = account,
                CharacterName = characterName,
                SessionId = Math.Max(1, GetOptionInt(args, "--validation-pending-save-session-id", 1)),
                Level = Math.Max(1, GetOptionInt(args, "--validation-pending-save-level", 41)),
                Gold = Math.Max(0, GetOptionInt(args, "--validation-pending-save-gold", 67890)),
                TriggerFilePath = GetOptionValue(args, "--validation-pending-save-trigger-file"),
                ReadyFilePath = GetOptionValue(args, "--validation-pending-save-ready-file")
            };
        }

        private static void ApplyPendingSaveDrainPolicy(string[] args, Action<string> log)
        {
            var timeoutMs = GetOptionNullableInt(args, "--pending-save-drain-timeout-ms", "--shutdown-drain-timeout-ms");
            if (timeoutMs.HasValue)
            {
                PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromMilliseconds(Math.Max(1, timeoutMs.Value)), log);
                return;
            }

            var timeoutSeconds = GetOptionNullableInt(args, "--pending-save-drain-timeout-seconds", "--shutdown-drain-timeout-seconds");
            if (timeoutSeconds.HasValue)
            {
                PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds.Value)), log);
            }
        }

        private static void ApplyPendingSaveJournalOverride(string[] args)
        {
            var journalDirectory = GetOptionValue(args, "--validation-pending-save-journal-dir", "--validation-pending-save-journal-directory");
            if (!string.IsNullOrWhiteSpace(journalDirectory))
            {
                PendingSaveJournal.DirectoryOverrideForValidation = Path.GetFullPath(journalDirectory);
            }

            var sellOffJournalDirectory = GetOptionValue(args, "--validation-pending-selloff-journal-dir", "--validation-pending-selloff-journal-directory");
            if (!string.IsNullOrWhiteSpace(sellOffJournalDirectory))
            {
                PendingSellOffSnapshotJournal.DirectoryOverrideForValidation = Path.GetFullPath(sellOffJournalDirectory);
            }
        }

        private static void CompileCSharpScriptsAndExit(string[] args)
        {
            var scriptsRoot = GetOptionValue(args, "--scripts-root", "--csharp-scripts-path");
            if (string.IsNullOrWhiteSpace(scriptsRoot))
            {
                scriptsRoot = Path.Combine(AppContext.BaseDirectory, "Envir", "CSharpScripts");
            }

            scriptsRoot = Path.GetFullPath(scriptsRoot);
            var compiler = new ScriptCompiler();
            var instrumented = HasArgument(args, "--instrumented") || HasArgument(args, "--debug-instrumented");
            var result = instrumented
                ? compiler.CompileInstrumentedFromDirectory(scriptsRoot, "LyoMir2ScriptSmokeTest", debugBuild: true)
                : compiler.CompileFromDirectory(scriptsRoot, "LyoMir2ScriptSmokeTest", debugBuild: true);

            foreach (var diagnostic in result.Diagnostics)
            {
                Console.WriteLine("[CSharpScripts] " + diagnostic);
            }

            if (!result.Success)
            {
                Console.Error.WriteLine($"[CSharpScripts] 编译失败（{result.ElapsedMilliseconds}ms，files={result.ScriptFileCount}）");
                Environment.ExitCode = 1;
                return;
            }

            if (!result.HasScripts)
            {
                Console.WriteLine($"[CSharpScripts] 未发现 .cs 脚本（{result.ElapsedMilliseconds}ms，files=0，defs=0）");
                return;
            }

            var context = new ScriptLoadContext();
            try
            {
                using var peStream = new MemoryStream(result.AssemblyBytes);
                using var pdbStream = new MemoryStream(result.PdbBytes);
                var assembly = context.LoadFromStream(peStream, pdbStream);
                var registry = new ScriptRegistry();
                ScriptManager.RegisterModules(assembly, registry);
                var mode = instrumented ? "插桩编译并注册成功" : "编译并注册成功";
                Console.WriteLine($"[CSharpScripts] {mode}（{result.ElapsedMilliseconds}ms，files={result.ScriptFileCount}，{registry.FormatRegistrationSummary()}）");
            }
            finally
            {
                context.Unload();
            }
        }

        private static async Task GenerateCSharpScriptDraftAndExit(string[] args)
        {
            var request = new ScriptGenerationRequest
            {
                Kind = ParseScriptGenerationKind(GetOptionValue(args, "--kind", "--script-kind")),
                TargetKey = GetOptionValue(args, "--target-key", "--key") ?? "Generated/NewScript",
                NaturalLanguageDescription = GetOptionValue(args, "--description", "--prompt") ?? string.Empty,
                AdditionalRequirements = GetOptionValue(args, "--requirements", "--additional-requirements") ?? string.Empty,
                ExistingScriptContent = ReadOptionalTextFile(GetOptionValue(args, "--existing-script", "--existing-script-file"))
            };

            var enabled = HasArgument(args, "--ai-enabled");
            var provider = GetOptionValue(args, "--ai-provider", "--provider");
            if (string.IsNullOrWhiteSpace(provider))
            {
                provider = enabled ? "OpenAI" : "Disabled";
            }

            var options = new AiScriptOptions
            {
                Enabled = enabled,
                Provider = provider,
                ApiBaseUrl = GetOptionValue(args, "--ai-api-base-url", "--api-base-url") ?? string.Empty,
                Model = GetOptionValue(args, "--ai-model", "--model") ?? string.Empty,
                ApiKey = GetOptionValue(args, "--ai-api-key", "--api-key") ?? string.Empty,
                ApiKeyEnvironmentVariable = GetOptionValue(args, "--ai-api-key-env", "--api-key-env") ?? "OPENAI_API_KEY",
                TimeoutSeconds = GetOptionInt(args, "--ai-timeout-seconds", 60),
                MaxRetries = GetOptionInt(args, "--ai-max-retries", 1),
                RequestsPerMinute = GetOptionInt(args, "--ai-requests-per-minute", 10),
                DocumentationMaxCharacters = GetOptionInt(args, "--ai-doc-max-chars", 12000)
            };

            var service = new ScriptGenerationService(
                AiClientFactory.Create(options),
                new ScriptDocumentationContextBuilder(),
                new ScriptPromptTemplateBuilder(),
                options);

            var draft = await service.GenerateDraftAsync(request);
            foreach (var warning in draft.Warnings)
            {
                Console.WriteLine("[CSharpScriptsAI] Warning: " + warning);
            }

            if (!string.IsNullOrWhiteSpace(draft.ErrorMessage))
            {
                Console.WriteLine("[CSharpScriptsAI] " + draft.ErrorMessage);
            }

            if (!draft.Success)
            {
                Environment.ExitCode = 1;
                return;
            }

            Console.WriteLine("[CSharpScriptsAI] Provider=" + draft.ProviderName + ", Model=" + draft.ModelName);
            Console.WriteLine("[CSharpScriptsAI] SuggestedRelativePath=" + draft.SuggestedRelativePath);

            var outputPath = GetOptionValue(args, "--output-path");
            var scriptsRoot = GetOptionValue(args, "--scripts-root", "--csharp-scripts-path");
            if (!string.IsNullOrWhiteSpace(outputPath) || !string.IsNullOrWhiteSpace(scriptsRoot))
            {
                var reviewResult = ScriptDraftReviewService.ReviewAndMaybeApply(
                    draft,
                    request,
                    new ScriptDraftReviewOptions
                    {
                        ScriptsRoot = scriptsRoot,
                        OutputPath = outputPath,
                        AuditRoot = GetOptionValue(args, "--audit-root", "--ai-audit-root"),
                        Approve = HasArgument(args, "--approve-ai-draft"),
                        ApprovedBy = GetOptionValue(args, "--approved-by", "--approver"),
                        ApprovalReason = GetOptionValue(args, "--approval-reason", "--reason"),
                        CompileAfterWrite = !HasArgument(args, "--skip-post-apply-compile")
                    });

                foreach (var line in reviewResult.Lines)
                {
                    Console.WriteLine("[CSharpScriptsAI] " + line);
                }

                Environment.ExitCode = reviewResult.Success ? 0 : 1;
            }
            else
            {
                Console.WriteLine(draft.GeneratedCode);
            }
        }

        private static void RollbackAiScriptDraftAndExit(string[] args)
        {
            var result = ScriptDraftReviewService.Rollback(new ScriptDraftRollbackOptions
            {
                ManifestPath = GetOptionValue(args, "--manifest", "--manifest-path")
            });

            foreach (var line in result.Lines)
            {
                Console.WriteLine("[CSharpScriptsAI] " + line);
            }

            Environment.ExitCode = result.Success ? 0 : 1;
        }

        private static void ArchiveLegacyTxtAndExit(string[] args)
        {
            var result = LegacyTxtArchiveTool.Run(new LegacyTxtArchiveOptions
            {
                SourceRoot = GetOptionValue(args, "--source-root", "--base-dir", "--base-directory"),
                EnvirRoot = GetOptionValue(args, "--envir-root"),
                Apply = HasArgument(args, "--apply"),
                Restore = HasArgument(args, "--restore"),
                ManifestPath = GetOptionValue(args, "--manifest", "--manifest-path")
            });

            foreach (var line in result.Lines)
            {
                Console.WriteLine("[LegacyTxtArchive] " + line);
            }

            Console.WriteLine("[LegacyTxtArchive] 检查完成: errors="
                + result.ErrorCount
                + ", warnings="
                + result.WarningCount);
            Environment.ExitCode = result.Success ? 0 : 1;
        }

        private static bool HasArgument(string[] args, string name)
        {
            return args != null && args.Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));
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

        private static int GetOptionInt(string[] args, string name, int defaultValue)
        {
            var value = GetOptionValue(args, name);
            return int.TryParse(value, out var parsed) && parsed >= 0 ? parsed : defaultValue;
        }

        private static GameAdminServerOptions CreateGameAdminServerOptions(string[] args)
        {
            var enabled = HasArgument(args, "--enable-admin-api");
            var disabled = HasArgument(args, "--disable-admin-api");
            var token = GetOptionValue(args, "--admin-api-token");
            var tokenFilePath = GetOptionValue(args, "--admin-api-token-file");
            var url = GetOptionValue(args, "--admin-api-url");
            if (!disabled && string.IsNullOrWhiteSpace(token) && string.IsNullOrWhiteSpace(tokenFilePath))
            {
                tokenFilePath = GameServerAdminApiTokenFile.ResolveDirectoryTokenFilePath(AppContext.BaseDirectory);
            }

            var shouldEnable = !disabled;
            var resolvedToken = shouldEnable
                ? GameServerAdminApiTokenFile.ResolveToken(token, tokenFilePath)
                : string.Empty;
            return new GameAdminServerOptions
            {
                Enabled = shouldEnable,
                Url = string.IsNullOrWhiteSpace(url) ? "http://127.0.0.1:18081" : url,
                Token = resolvedToken,
                TokenFilePath = tokenFilePath ?? string.Empty
            };
        }

        private static int? GetOptionNullableInt(string[] args, params string[] names)
        {
            var value = GetOptionValue(args, names);
            return int.TryParse(value, out var parsed) && parsed >= 0 ? parsed : null;
        }

        private static ScriptGenerationKind ParseScriptGenerationKind(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return ScriptGenerationKind.GenericModule;
            }

            if (Enum.TryParse<ScriptGenerationKind>(value, ignoreCase: true, out var kind))
            {
                return kind;
            }

            return value.Trim().ToLowerInvariant() switch
            {
                "drop" or "drops" or "droptable" or "掉落" => ScriptGenerationKind.DropTable,
                "quest" or "任务" => ScriptGenerationKind.Quest,
                "dialog" or "npc" or "对话" => ScriptGenerationKind.Dialog,
                "route" or "路线" => ScriptGenerationKind.Route,
                "value" or "valuetable" or "值表" => ScriptGenerationKind.ValueTable,
                "namelist" or "list" or "名单" => ScriptGenerationKind.NameList,
                "text" or "textfile" or "txt" or "文本" => ScriptGenerationKind.TextFile,
                _ => ScriptGenerationKind.GenericModule
            };
        }

        private static string ReadOptionalTextFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            path = Path.GetFullPath(path);
            return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : string.Empty;
        }
    }
}
