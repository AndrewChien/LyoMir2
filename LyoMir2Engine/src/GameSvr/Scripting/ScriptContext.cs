namespace GameSvr.Scripting
{
    public sealed class ScriptContext
    {
        private readonly PlayerScriptStateFacade _playerState;

        public ScriptContext()
            : this(null)
        {
        }

        public ScriptContext(TPlayObject player)
        {
            Api = new ScriptApi();
            EcsCommands = ScriptEcsCommandFacade.Shared;
            _playerState = player == null ? null : new PlayerScriptStateFacade(player, Api);
        }

        public GameSvrConfig Config => M2Share.g_Config;
        public UserEngine UserEngine => M2Share.UserEngine;
        public MapManager MapManager => M2Share.MapManager;
        public ScriptApi Api { get; }
        public ScriptEcsCommandFacade EcsCommands { get; }

        /// <summary>
        /// 当前玩家 Hook 的权威状态门面；无绑定玩家的调试/系统上下文返回 null。
        /// </summary>
        public PlayerScriptStateFacade PlayerState => _playerState;

        /// <summary>
        /// 为同一脚本调用中的其他玩家创建受控权威状态门面，不返回领域对象或 ECS 内部引用。
        /// </summary>
        public PlayerScriptStateFacade ForPlayer(TPlayObject player)
        {
            if (player == null)
            {
                return null;
            }

            return _playerState != null && _playerState.Matches(player)
                ? _playerState
                : new PlayerScriptStateFacade(player, Api);
        }

        public void Log(string message)
        {
            Api.Log(message);
        }

        public void Log(Exception exception)
        {
            if (exception == null)
            {
                return;
            }

            Api.LogException(exception);
        }
    }
}
