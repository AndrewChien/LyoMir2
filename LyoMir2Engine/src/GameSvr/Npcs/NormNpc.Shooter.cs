using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfMakeShooter(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var request = BuildShooterCreateRequest(PlayObject, QuestActionInfo);
            if (!M2Share.RuntimeServices.Shooter.TryMakeShooter(PlayObject, request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_MAKESHOOTER);
                return false;
            }

            return true;
        }

        private bool ActionOfKillShooter(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var key = ResolveShooterActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            if (!M2Share.RuntimeServices.Shooter.TryKillShooter(PlayObject, key, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_KILLSHOOTER);
                return false;
            }

            return true;
        }

        private bool ActionOfLeaveShooter(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var key = ResolveShooterActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            var save = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, 0) != 0;
            if (!M2Share.RuntimeServices.Shooter.TryLeaveShooter(PlayObject, key, save, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_LEAVESHOOTER);
                return false;
            }

            return true;
        }

        private bool ActionOfChargeShooter(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var request = new ShooterChargeRequest
            {
                Key = ResolveShooterActionKey(PlayObject, GetActionArg(QuestActionInfo, 0)),
                Amount = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, 1),
                GoldCost = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), QuestActionInfo.nParam3, 0),
                MaxCharge = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), QuestActionInfo.nParam4, 0)
            };
            if (!M2Share.RuntimeServices.Shooter.TryChargeShooter(PlayObject, request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_CHARGESHOOTER);
                return false;
            }

            return true;
        }

        private bool ConditionOfCanHaveShooter(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = ResolveShooterKey(PlayObject, QuestConditionInfo.sParam1);
            return M2Share.RuntimeServices.Shooter.CanHaveShooter(PlayObject, key);
        }

        private bool ConditionOfCheckShooter(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = ResolveShooterKey(PlayObject, QuestConditionInfo.sParam1);
            var snapshot = M2Share.RuntimeServices.Shooter.GetSnapshot(PlayObject, key);
            if (snapshot == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2))
            {
                return true;
            }

            return CheckShooterSnapshot(PlayObject, QuestConditionInfo, snapshot, parameterOffset: 1, M2Share.sSC_CHECKSHOOTER);
        }

        private bool ConditionOfCheckSavedShooter(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = ResolveShooterKey(PlayObject, QuestConditionInfo.sParam1);
            return M2Share.RuntimeServices.Shooter.HasSavedShooter(PlayObject, key);
        }

        private bool ConditionOfCanChargeShooter(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = ResolveShooterKey(PlayObject, QuestConditionInfo.sParam1);
            var amount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, 1);
            var goldCost = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, 0);
            return M2Share.RuntimeServices.Shooter.CanChargeShooter(PlayObject, key, amount, goldCost);
        }

        private ShooterCreateRequest BuildShooterCreateRequest(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var argCount = GetActionArgCount(QuestActionInfo);
            var request = new ShooterCreateRequest
            {
                Direction = PlayObject?.m_btDirection ?? 0
            };

            if (argCount >= 4 && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), out var x)
                && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), out var y))
            {
                request.MonsterName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
                request.X = (short)x;
                request.Y = (short)y;
                request.MapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 3)).Trim();
                request.Key = ResolveShooterActionKey(PlayObject, GetActionArg(QuestActionInfo, 4));
                request.MaxCharge = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 5), QuestActionInfo.nParam6, 1);
                request.InitialCharge = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 6), QuestActionInfo.nParam7, 0);
                request.Saved = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 7), QuestActionInfo.nParam8, 0) != 0;
                return request;
            }

            request.Key = ResolveShooterActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            request.MonsterName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
            request.MapName = PlayObject?.m_PEnvir?.sMapName ?? PlayObject?.m_sMapName ?? string.Empty;
            request.X = PlayObject?.m_nCurrX ?? 0;
            request.Y = PlayObject?.m_nCurrY ?? 0;
            request.MaxCharge = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), QuestActionInfo.nParam3, 1);
            request.InitialCharge = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), QuestActionInfo.nParam4, 0);
            request.Saved = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 4), QuestActionInfo.nParam5, 0) != 0;
            return request;
        }

        private bool CheckShooterSnapshot(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            ShooterRuntimeSnapshot snapshot,
            int parameterOffset,
            string commandName)
        {
            var field = ResolveConditionText(PlayObject, GetShooterConditionArg(QuestConditionInfo, parameterOffset)).Trim();
            var method = ResolveConditionOperator(PlayObject, GetShooterConditionArg(QuestConditionInfo, parameterOffset + 1));
            var valueArg = GetShooterConditionArg(QuestConditionInfo, parameterOffset + 2);
            if (string.IsNullOrWhiteSpace(field) || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            if (!TryGetShooterSnapshotValue(snapshot, field, out var currentValue))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            var compareValue = ResolveConditionInt(PlayObject, valueArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            return CompareScriptValue(currentValue, method, compareValue);
        }

        private static bool TryGetShooterSnapshotValue(ShooterRuntimeSnapshot snapshot, string field, out int value)
        {
            value = 0;
            switch ((field ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "CHARGE":
                case "POWER":
                case "ENERGY":
                    value = snapshot.Charge;
                    return true;
                case "MAXCHARGE":
                case "MAXPOWER":
                case "MAXENERGY":
                    value = snapshot.MaxCharge;
                    return true;
                case "X":
                    value = snapshot.X;
                    return true;
                case "Y":
                    value = snapshot.Y;
                    return true;
                case "DIR":
                case "DIRECTION":
                    value = snapshot.Direction;
                    return true;
                case "SAVED":
                    value = snapshot.Saved ? 1 : 0;
                    return true;
                case "ALIVE":
                    value = snapshot.IsAlive ? 1 : 0;
                    return true;
                case "OBJECTID":
                    value = snapshot.ObjectId;
                    return true;
                default:
                    return false;
            }
        }

        private string ResolveShooterActionKey(TPlayObject PlayObject, string value)
        {
            return ShooterRuntimeService.NormalizeKey(ResolveActionText(PlayObject, value));
        }

        private string ResolveShooterKey(TPlayObject PlayObject, string value)
        {
            return ShooterRuntimeService.NormalizeKey(ResolveConditionText(PlayObject, value));
        }

        private static string GetShooterConditionArg(TQuestConditionInfo QuestConditionInfo, int index)
        {
            if (QuestConditionInfo == null)
            {
                return string.Empty;
            }

            return index switch
            {
                0 => QuestConditionInfo.sParam1,
                1 => QuestConditionInfo.sParam2,
                2 => QuestConditionInfo.sParam3,
                3 => QuestConditionInfo.sParam4,
                4 => QuestConditionInfo.sParam5,
                5 => QuestConditionInfo.sParam6,
                6 => QuestConditionInfo.sParam7,
                7 => QuestConditionInfo.sParam8,
                _ => string.Empty
            } ?? string.Empty;
        }
    }
}
