namespace GameSvr.Scripting
{
    public sealed class PlayerMapTeleportRequest
    {
        public PlayerMapTeleportRequest(
            string sourceMapName,
            string sourceMapFileName,
            int sourceX,
            int sourceY,
            string targetMapName,
            int targetX,
            int targetY,
            int moveMode)
        {
            SourceMapName = sourceMapName ?? string.Empty;
            SourceMapFileName = sourceMapFileName ?? string.Empty;
            SourceX = sourceX;
            SourceY = sourceY;
            TargetMapName = targetMapName ?? string.Empty;
            TargetX = targetX;
            TargetY = targetY;
            MoveMode = moveMode;
        }

        public string SourceMapName { get; }
        public string SourceMapFileName { get; }
        public int SourceX { get; }
        public int SourceY { get; }
        public string TargetMapName { get; set; }
        public int TargetX { get; set; }
        public int TargetY { get; set; }
        public int MoveMode { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class PlayerMapTeleportResult
    {
        public PlayerMapTeleportResult(
            string sourceMapName,
            string sourceMapFileName,
            int sourceX,
            int sourceY,
            string targetMapName,
            string targetMapFileName,
            int targetX,
            int targetY,
            int moveMode,
            bool success)
        {
            SourceMapName = sourceMapName ?? string.Empty;
            SourceMapFileName = sourceMapFileName ?? string.Empty;
            SourceX = sourceX;
            SourceY = sourceY;
            TargetMapName = targetMapName ?? string.Empty;
            TargetMapFileName = targetMapFileName ?? string.Empty;
            TargetX = targetX;
            TargetY = targetY;
            MoveMode = moveMode;
            Success = success;
        }

        public string SourceMapName { get; }
        public string SourceMapFileName { get; }
        public int SourceX { get; }
        public int SourceY { get; }
        public string TargetMapName { get; }
        public string TargetMapFileName { get; }
        public int TargetX { get; }
        public int TargetY { get; }
        public int MoveMode { get; }
        public bool Success { get; }
    }
}
