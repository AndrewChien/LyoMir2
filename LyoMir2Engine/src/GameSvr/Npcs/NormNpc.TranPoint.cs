using System;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private void ActionOfChangeTranPoint(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var skillName = ResolveActionTextOrLiteral(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (string.IsNullOrWhiteSpace(skillName)
                || !TryResolveActionOperator(PlayObject, GetActionArg(QuestActionInfo, 1), out var method)
                || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), out var changeValue)
                || changeValue < 0)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_CHANGETRANPOINT);
                return;
            }

            var userMagic = FindUserMagic(PlayObject, skillName);
            if (userMagic?.MagicInfo == null)
            {
                ScriptActionError(PlayObject, "未找到已学习技能", QuestActionInfo, M2Share.sSC_CHANGETRANPOINT);
                return;
            }

            var nextValue = method switch
            {
                '=' => changeValue,
                '+' => (long)userMagic.nTranPoint + changeValue,
                '-' => (long)userMagic.nTranPoint - changeValue,
                _ => userMagic.nTranPoint
            };

            userMagic.nTranPoint = (int)Math.Clamp(nextValue, 0, int.MaxValue);
            PlayObject.SendDelayMsg(PlayObject, Grobal2.RM_MAGIC_LVEXP, 0, userMagic.MagicInfo.wMagicID, userMagic.btLevel, userMagic.nTranPoint, "", 100);
            SyncScriptAttachedHeroSnapshotIfNeeded(PlayObject);
        }
    }
}
