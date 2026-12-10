using System.Text.Json;

namespace GameSvr.Scripting.Debug
{
    public sealed class ScriptDebugControlRequest
    {
        public string RequestId { get; set; } = string.Empty;
        public string Command { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public int Line { get; set; }
        public bool? Enabled { get; set; }
    }

    public sealed class ScriptDebugControlResponse
    {
        public string RequestId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public ScriptDebugSessionSnapshot Session { get; set; } = new ScriptDebugSessionSnapshot();
    }

    public sealed class ScriptDebugSessionSnapshot
    {
        public bool Enabled { get; set; }
        public bool IsPaused { get; set; }
        public string PauseReason { get; set; } = string.Empty;
        public string RunMode { get; set; } = string.Empty;
        public long PauseSequence { get; set; }
        public ScriptDebugLocationDto CurrentLocation { get; set; } = new ScriptDebugLocationDto();
        public List<ScriptDebugBreakpointDto> Breakpoints { get; set; } = new List<ScriptDebugBreakpointDto>();
    }

    public sealed class ScriptDebugLocationDto
    {
        public string FilePath { get; set; } = string.Empty;
        public int Line { get; set; }
        public int Column { get; set; }
    }

    public sealed class ScriptDebugBreakpointDto
    {
        public string FilePath { get; set; } = string.Empty;
        public int Line { get; set; }
    }

    public sealed class ScriptDebugControlProtocol
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

        public string HandleJson(string json, ScriptDebugSession session)
        {
            ScriptDebugControlResponse response;
            try
            {
                var request = JsonSerializer.Deserialize<ScriptDebugControlRequest>(json ?? string.Empty, JsonOptions);
                response = Handle(request, session);
            }
            catch (Exception ex)
            {
                response = new ScriptDebugControlResponse
                {
                    Success = false,
                    Message = "调试控制请求 JSON 解析失败: " + ex.Message,
                    Session = CreateSnapshot(session)
                };
            }

            return JsonSerializer.Serialize(response, JsonOptions);
        }

        public ScriptDebugControlResponse Handle(ScriptDebugControlRequest request, ScriptDebugSession session)
        {
            if (session == null)
            {
                return Failure(request, session, "调试会话为空。");
            }

            if (request == null)
            {
                return Failure(null, session, "调试控制请求为空。");
            }

            var command = NormalizeCommand(request.Command);
            if (string.IsNullOrWhiteSpace(command))
            {
                return Failure(request, session, "调试控制命令为空。");
            }

            try
            {
                switch (command)
                {
                    case "status":
                        return Success(request, session, "OK");
                    case "enable":
                        session.Enabled = request.Enabled ?? true;
                        return Success(request, session, "调试会话已启用。");
                    case "disable":
                        session.Enabled = false;
                        return Success(request, session, "调试会话已禁用。");
                    case "setbreakpoint":
                        return SetBreakpoint(request, session);
                    case "removebreakpoint":
                        return RemoveBreakpoint(request, session);
                    case "clearbreakpoints":
                        session.ClearBreakpoints();
                        return Success(request, session, "断点已清空。");
                    case "pause":
                        session.RequestPause();
                        return Success(request, session, "已请求下一步停靠。");
                    case "continue":
                        session.Continue();
                        return Success(request, session, "脚本调试已继续运行。");
                    case "step":
                        session.StepOnce();
                        return Success(request, session, "脚本调试已切换为单步。");
                    case "cancel":
                        session.Cancel();
                        return Success(request, session, "脚本调试已取消。");
                    default:
                        return Failure(request, session, "未知调试控制命令: " + request.Command);
                }
            }
            catch (Exception ex)
            {
                return Failure(request, session, "调试控制命令执行失败: " + ex.Message);
            }
        }

        private static ScriptDebugControlResponse SetBreakpoint(ScriptDebugControlRequest request, ScriptDebugSession session)
        {
            if (string.IsNullOrWhiteSpace(request.FilePath) || request.Line <= 0)
            {
                return Failure(request, session, "设置断点必须提供 filePath 和 line。");
            }

            var added = session.AddBreakpoint(request.FilePath, request.Line);
            return Success(request, session, added ? "断点已添加。" : "断点已存在。");
        }

        private static ScriptDebugControlResponse RemoveBreakpoint(ScriptDebugControlRequest request, ScriptDebugSession session)
        {
            if (string.IsNullOrWhiteSpace(request.FilePath) || request.Line <= 0)
            {
                return Failure(request, session, "移除断点必须提供 filePath 和 line。");
            }

            var removed = session.RemoveBreakpoint(request.FilePath, request.Line);
            return Success(request, session, removed ? "断点已移除。" : "断点不存在。");
        }

        private static ScriptDebugControlResponse Success(
            ScriptDebugControlRequest request,
            ScriptDebugSession session,
            string message)
        {
            return new ScriptDebugControlResponse
            {
                RequestId = request?.RequestId ?? string.Empty,
                Success = true,
                Message = message ?? string.Empty,
                Session = CreateSnapshot(session)
            };
        }

        private static ScriptDebugControlResponse Failure(
            ScriptDebugControlRequest request,
            ScriptDebugSession session,
            string message)
        {
            return new ScriptDebugControlResponse
            {
                RequestId = request?.RequestId ?? string.Empty,
                Success = false,
                Message = message ?? string.Empty,
                Session = CreateSnapshot(session)
            };
        }

        private static ScriptDebugSessionSnapshot CreateSnapshot(ScriptDebugSession session)
        {
            if (session == null)
            {
                return new ScriptDebugSessionSnapshot();
            }

            var location = session.CurrentLocation;
            return new ScriptDebugSessionSnapshot
            {
                Enabled = session.Enabled,
                IsPaused = session.IsPaused,
                PauseReason = session.PauseReason.ToString(),
                RunMode = session.RunMode.ToString(),
                PauseSequence = session.PauseSequence,
                CurrentLocation = new ScriptDebugLocationDto
                {
                    FilePath = location.FilePath,
                    Line = location.Line,
                    Column = location.Column
                },
                Breakpoints = session.GetBreakpointsSnapshot()
                    .Select(breakpoint => new ScriptDebugBreakpointDto
                    {
                        FilePath = breakpoint.FilePath,
                        Line = breakpoint.Line
                    })
                    .ToList()
            };
        }

        private static string NormalizeCommand(string command)
        {
            return (command ?? string.Empty)
                .Trim()
                .Replace("-", string.Empty)
                .Replace("_", string.Empty)
                .ToLowerInvariant();
        }
    }
}
