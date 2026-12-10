using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public static class RobotPlayerIdentityService
    {
        public const string PlaceholderAccountName = RobotPlayerIdentity.PlaceholderAccountName;
        public const int GeneratedAccountLength = RobotPlayerIdentity.GeneratedAccountLength;

        public static string ResolveAccountName(string characterName, string preferredAccount = null)
        {
            return RobotPlayerIdentity.ResolveAccountName(characterName, preferredAccount);
        }

        public static int ResolveSessionId(string characterName, int preferredSessionId = 0)
        {
            return RobotPlayerIdentity.ResolveSessionId(characterName, preferredSessionId);
        }

        public static void ApplyTo(RobotPlayObject playObject, TAILogon ai = null, bool preserveExistingAccount = true)
        {
            if (playObject == null)
            {
                return;
            }

            var characterName = !string.IsNullOrWhiteSpace(playObject.m_sCharName)
                ? playObject.m_sCharName
                : ai?.sCharName;
            var preferredAccount = preserveExistingAccount ? playObject.m_sUserID : null;
            playObject.m_sUserID = ResolveAccountName(characterName, preferredAccount);
            playObject.m_nSessionID = ResolveSessionId(characterName, playObject.m_nSessionID);
        }
    }
}
