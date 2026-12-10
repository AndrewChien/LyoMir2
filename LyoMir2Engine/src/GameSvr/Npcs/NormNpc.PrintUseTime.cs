using System.Diagnostics;
using System.Globalization;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfPrintUseTime(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var mode = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
            if (!ExecutePrintUseTime(
                    PlayObject,
                    mode,
                    GetActionArg(QuestActionInfo, 1),
                    GetActionArg(QuestActionInfo, 2),
                    out var elapsedMicroseconds))
            {
                ScriptActionError(PlayObject, "PRINTUSETIME invalid parameters", QuestActionInfo, M2Share.sSC_PRINTUSETIME);
                return false;
            }

            if (mode == 2)
            {
                M2Share.MainOutMessage($"[PRINTUSETIME] elapsed={elapsedMicroseconds}us");
            }

            return true;
        }

        private bool ConditionOfPrintUseTime(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mode = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            return ExecutePrintUseTime(
                PlayObject,
                mode,
                QuestConditionInfo.sParam2,
                QuestConditionInfo.sParam3,
                out _);
        }

        private bool ExecutePrintUseTime(
            TPlayObject PlayObject,
            int mode,
            string numericVarArg,
            string textVarArg,
            out int elapsedMicroseconds)
        {
            elapsedMicroseconds = 0;
            if (PlayObject == null || (mode != 1 && mode != 2))
            {
                return false;
            }

            var nowTicks = Stopwatch.GetTimestamp();
            if (mode == 1)
            {
                PlayObject.m_boPrintUseTimeStarted = true;
                PlayObject.m_nPrintUseTimeStartTicks = nowTicks;
                return WritePrintUseTimeTargets(PlayObject, numericVarArg, textVarArg, elapsedMicroseconds);
            }

            if (PlayObject.m_boPrintUseTimeStarted)
            {
                elapsedMicroseconds = CalculatePrintUseTimeMicroseconds(PlayObject.m_nPrintUseTimeStartTicks, nowTicks);
            }

            return WritePrintUseTimeTargets(PlayObject, numericVarArg, textVarArg, elapsedMicroseconds);
        }

        private bool WritePrintUseTimeTargets(TPlayObject PlayObject, string numericVarArg, string textVarArg, int elapsedMicroseconds)
        {
            var numericVar = NormalizeScriptVariableTargetName(numericVarArg);
            if (!string.IsNullOrWhiteSpace(numericVar)
                && !SetMovDataValNameValue(PlayObject, numericVar, elapsedMicroseconds.ToString(), elapsedMicroseconds, 1))
            {
                return false;
            }

            var textVar = NormalizeScriptVariableTargetName(textVarArg);
            if (string.IsNullOrWhiteSpace(textVar))
            {
                return true;
            }

            var autoUnitText = FormatPrintUseTimeUnit(elapsedMicroseconds);
            return SetMovDataValNameValue(PlayObject, textVar, autoUnitText, elapsedMicroseconds, 0);
        }

        private static int CalculatePrintUseTimeMicroseconds(long startTicks, long endTicks)
        {
            var elapsedTicks = endTicks - startTicks;
            if (elapsedTicks <= 0)
            {
                return 0;
            }

            var frequency = Stopwatch.Frequency <= 0 ? 1 : Stopwatch.Frequency;
            var microseconds = elapsedTicks * 1000000.0 / frequency;
            return microseconds > int.MaxValue ? int.MaxValue : (int)microseconds;
        }

        private static string FormatPrintUseTimeUnit(int elapsedMicroseconds)
        {
            if (elapsedMicroseconds < 1000)
            {
                return elapsedMicroseconds.ToString(CultureInfo.InvariantCulture) + "\u5fae\u79d2";
            }

            if (elapsedMicroseconds < 1000000)
            {
                return FormatPrintUseTimeScaled(elapsedMicroseconds / 1000.0, "\u6beb\u79d2");
            }

            return FormatPrintUseTimeScaled(elapsedMicroseconds / 1000000.0, "\u79d2");
        }

        private static string FormatPrintUseTimeScaled(double value, string unit)
        {
            var format = value >= 100 ? "0" : value >= 10 ? "0.0" : "0.###";
            return value.ToString(format, CultureInfo.InvariantCulture) + unit;
        }
    }
}
