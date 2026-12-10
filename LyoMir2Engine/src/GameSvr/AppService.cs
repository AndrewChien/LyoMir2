using Microsoft.Extensions.DependencyInjection;
using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class AppService : BackgroundService
    {
        private readonly GameApp _mirApp;
        private readonly GameDatabaseStartupOptions _databaseOptions;

        public AppService(GameApp serverApp, IServiceProvider serviceProvider)
        {
            _mirApp = serverApp;
            _databaseOptions = serviceProvider.GetService<GameDatabaseStartupOptions>();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Task receiveQueueTask = Task.CompletedTask;
            try
            {
                if (M2Share.boStartReady)
                {
                    M2Share.GateManager.Start();
                    receiveQueueTask = M2Share.GateManager.StartMessageQueue(stoppingToken);
                }
                while (!stoppingToken.IsCancellationRequested)
                {
                    _mirApp.Run();
                    await Task.Delay(TimeSpan.FromMilliseconds(10), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            finally
            {
                M2Share.GateManager.StopMessageQueue();
                await receiveQueueTask.ConfigureAwait(false);
            }
        }

        public override Task StartAsync(CancellationToken cancellationToken)
        {
            M2Share.MainOutMessage("正在读取配置信息...");
            _mirApp.InitializeServer(_databaseOptions);
            M2Share.MainOutMessage("读取配置信息完成...");
            _mirApp.StartScripts();
            _mirApp.Initialize();
            _mirApp.StartEngine();
            _mirApp.StartService();
            _mirApp.StartAutoLoginRobots();
            return base.StartAsync(cancellationToken);
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            var drainTimeout = PendingSaveDrainPolicy.ResolveTimeout(M2Share.MainOutMessage);
            M2Share.MainOutMessage(PendingSaveDrainPolicy.FormatPolicyLine("GameSvr", drainTimeout));

            PersistRobotRuntimeStateForShutdown();

            if (M2Share.UserEngine != null && M2Share.UserEngine.PlayObjectCount > 0)
            {
                Console.WriteLine("开始提交玩家数据保存请求");
                var submittedCount = SubmitOnlinePlayerSavesForShutdown();
                Console.WriteLine("玩家数据保存请求已提交: " + submittedCount);
            }

            var drainReport = new PendingSaveDrainReport("GameSvr");
            var frontEngineDrained = M2Share.FrontEngine == null ||
                M2Share.FrontEngine.StopAndWaitForPendingSaves(drainTimeout, cancellationToken);
            drainReport.Add(
                "角色保存与金币变更",
                frontEngineDrained,
                M2Share.FrontEngine == null ? "FrontEngine 未初始化" : M2Share.FrontEngine.DescribeDrainStateSnapshot());
            var sellOffDrained = M2Share.CommonDB == null ||
                M2Share.CommonDB.StopAndWaitForPendingSellOffSaves(drainTimeout, cancellationToken);
            drainReport.Add(
                "寄售保存",
                sellOffDrained,
                M2Share.CommonDB == null ? "CommonDB 未初始化" : M2Share.CommonDB.DescribeSellOffDrainStateSnapshot());
            drainReport.Log(M2Share.MainOutMessage);
            if (!drainReport.Success)
            {
                M2Share.ErrorMessage(PendingSaveDrainPolicy.FormatFailureGuidance("GameSvr", drainTimeout));
            }

            _mirApp.StopCSharpScripts();

            //如果有多机负载转移在线玩家到新服务器
            var sIPaddr = string.Empty;
            var nPort = 0;

            var isMultiServer = M2Share.GetMultiServerAddrPort(0, ref sIPaddr, ref nPort); //如果有可用服务器，那就切换过去
            if (isMultiServer)
            {
                var playerCount = M2Share.UserEngine.PlayObjects.Count();
                if (playerCount > 0)
                {
                    Task.Run(() =>
                    {
                        var shutdownSeconds = 120;
                        while (playerCount > 0)
                        {
                            foreach (var playObject in M2Share.UserEngine.PlayObjects)
                            {
                                var closeStr = $"服务器关闭倒计时 [{shutdownSeconds}].";
                                playObject.SysMsg(closeStr, MsgColor.Red, MsgType.Notice);
                                Console.WriteLine(closeStr);
                                shutdownSeconds--;
                            }
                            if (shutdownSeconds > 0)
                            {
                                Thread.Sleep(TimeSpan.FromSeconds(1));
                            }
                            else
                            {
                                foreach (var playObject in M2Share.UserEngine.PlayObjects)
                                {
                                    if (playObject.m_boGhost || playObject.m_boDeath) //死亡或者下线的玩家不进行转移
                                    {
                                        playerCount--;
                                        continue;
                                    }
                                    playObject.ChangeSnapsServer(sIPaddr, nPort);
                                    playerCount--;
                                }
                                break;
                            }
                        }
                        M2Share.boStartReady = false;
                        _mirApp.Stop();
                    }, cancellationToken);
                }
            }
            else
            {
                M2Share.boStartReady = false;
                _mirApp.Stop();
            }
            return base.StopAsync(cancellationToken);
        }

        internal static int SubmitOnlinePlayerSavesForShutdown()
        {
            if (M2Share.UserEngine == null)
            {
                return 0;
            }

            var playObjects = M2Share.UserEngine.PlayObjects
                .Where(playObject => playObject != null)
                .ToArray();
            foreach (var playObject in playObjects)
            {
                M2Share.UserEngine.SaveHumanRcd(playObject);
            }

            return playObjects.Length;
        }

        internal static RobotPlayerRuntimeStateResult PersistRobotRuntimeStateForShutdown()
        {
            var persistence = M2Share.UserEngine?.RobotLifecycle.SaveRuntimeAndCharacterState()
                ?? RobotLifecycleService.CreateUnavailablePersistenceResult();
            var result = persistence.RuntimeState;
            var characterResult = persistence.CharacterState;
            foreach (var warning in result.Warnings)
            {
                M2Share.MainOutMessage("[RobotState] WARN " + warning);
            }

            foreach (var warning in characterResult.Warnings)
            {
                result.AddWarning(warning);
                M2Share.MainOutMessage("[RobotCharacterState] WARN " + warning);
            }

            if (!result.Success)
            {
                foreach (var error in result.Errors)
                {
                    M2Share.MainOutMessage("[RobotState] ERROR " + error);
                }
            }

            if (!characterResult.Success)
            {
                foreach (var error in characterResult.Errors)
                {
                    result.AddError(error);
                    M2Share.MainOutMessage("[RobotCharacterState] ERROR " + error);
                }
            }

            if (result.Success)
            {
                M2Share.MainOutMessage("[RobotState] saved " + result.GetSummary());
                M2Share.MainOutMessage("[RobotCharacterState] saved " + characterResult.GetSummary());
            }

            var submittedDbSaves = M2Share.UserEngine?.SubmitActiveAIHumanRcdSavesForShutdown() ?? 0;
            if (submittedDbSaves > 0)
            {
                M2Share.MainOutMessage("[RobotDB] 已提交活动假人 DB 保存请求: " + submittedDbSaves);
            }

            return result;
        }
    }
}
