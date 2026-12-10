namespace MirClient.Core.Systems;

public readonly record struct LegacyButchRequestDecision(
    bool ShouldSendNow,
    bool ShouldStartAutoSit);

public static class LegacyButchActionRules
{
    public static LegacyButchRequestDecision ResolveRequest(
        bool requested,
        bool mounted,
        bool actionInputLocked,
        bool actionGateAllowsSend,
        bool commandThrottleAllowsSend)
    {
        if (!requested || mounted)
            return default;

        bool sendNow = !actionInputLocked && actionGateAllowsSend && commandThrottleAllowsSend;
        return new LegacyButchRequestDecision(sendNow, ShouldStartAutoSit: sendNow);
    }

    public static bool ShouldSendAutoSitRepeat(
        bool actionGateAllowsSend,
        bool commandThrottleAllowsSend) =>
        actionGateAllowsSend && commandThrottleAllowsSend;
}
