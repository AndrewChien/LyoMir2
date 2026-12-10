using MirClient.Protocol;

namespace MirClient.Core.Messages;

public static class MirPasswordMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        Func<bool>? togglePasswordMode = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        RegisterPasswordRequest(dispatcher, Grobal2.SM_PASSWORD, nameof(Grobal2.SM_PASSWORD), togglePasswordMode, log);
        RegisterPasswordRequest(dispatcher, checked((ushort)Grobal2.RM_PASSWORD), nameof(Grobal2.RM_PASSWORD), togglePasswordMode, log);
    }

    private static void RegisterPasswordRequest(
        MirMessageDispatcher dispatcher,
        ushort ident,
        string source,
        Func<bool>? togglePasswordMode,
        Action<string>? log)
    {
        dispatcher.Register(ident, _ =>
        {
            if (togglePasswordMode != null)
            {
                bool enabled = togglePasswordMode();
                log?.Invoke($"[pwd] {source} mode={(enabled ? "on" : "off")}");
            }
            else
            {
                log?.Invoke($"[pwd] {source}");
            }

            return ValueTask.CompletedTask;
        });
    }
}
