using SystemModule;

namespace GameSvr.Scripting
{
    public enum EconomyRateType : byte
    {
        Experience = 1,
        Drop = 2
    }

    public sealed class EconomyRateRequest
    {
        public EconomyRateRequest(
            EconomyRateType type,
            TPlayObject player,
            string source,
            int amount,
            int targetLevel,
            int baseRatePercent,
            int ratePercent,
            int maxAmount = 0)
        {
            Type = type;
            Player = player;
            Source = source ?? string.Empty;
            Amount = Math.Max(0, amount);
            MaxAmount = Math.Max(0, maxAmount);
            TargetLevel = Math.Max(0, targetLevel);
            BaseRatePercent = EconomyRateHooks.ClampRatePercent(baseRatePercent);
            RatePercent = EconomyRateHooks.ClampRatePercent(ratePercent);
            FinalAmount = EconomyRateHooks.ApplyRate(Amount, RatePercent, MaxAmount);
        }

        public EconomyRateType Type { get; }
        public TPlayObject Player { get; }
        public string Source { get; }
        public int Amount { get; }
        public int MaxAmount { get; }
        public int TargetLevel { get; }
        public int BaseRatePercent { get; }
        public int RatePercent { get; set; }
        public int FinalAmount { get; internal set; }
        public string FailMessage { get; set; } = string.Empty;
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class EconomyRateResult
    {
        public EconomyRateResult(
            EconomyRateType type,
            TPlayObject player,
            string source,
            int amount,
            int targetLevel,
            int baseRatePercent,
            int ratePercent,
            int finalAmount,
            bool executedLegacy,
            ScriptHookResult decision,
            int maxAmount = 0)
        {
            Type = type;
            Player = player;
            Source = source ?? string.Empty;
            Amount = Math.Max(0, amount);
            MaxAmount = Math.Max(0, maxAmount);
            TargetLevel = Math.Max(0, targetLevel);
            BaseRatePercent = EconomyRateHooks.ClampRatePercent(baseRatePercent);
            RatePercent = EconomyRateHooks.ClampRatePercent(ratePercent);
            FinalAmount = Math.Max(0, finalAmount);
            ExecutedLegacy = executedLegacy;
            Decision = decision;
        }

        public EconomyRateType Type { get; }
        public TPlayObject Player { get; }
        public string Source { get; }
        public int Amount { get; }
        public int MaxAmount { get; }
        public int TargetLevel { get; }
        public int BaseRatePercent { get; }
        public int RatePercent { get; }
        public int FinalAmount { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
    }

    public static class EconomyRateHooks
    {
        private const int DefaultRatePercent = 100;
        private const int MaxRatePercent = 1000000;

        public static EconomyRateRequest ResolveExperienceRate(
            TPlayObject player,
            int amount,
            int targetLevel = 0,
            string source = "kill")
        {
            return Resolve(player, EconomyRateType.Experience, source, amount, targetLevel, DefaultRatePercent);
        }

        public static int ApplyExperienceRate(
            TPlayObject player,
            int amount,
            int targetLevel = 0,
            string source = "kill")
        {
            return ResolveExperienceRate(player, amount, targetLevel, source).FinalAmount;
        }

        public static EconomyRateRequest ResolveDropRate(TPlayObject player, string source = "monster")
        {
            return Resolve(player, EconomyRateType.Drop, source, amount: 0, targetLevel: 0, DefaultRatePercent);
        }

        public static EconomyRateRequest ResolveDropRate(
            TPlayObject player,
            int successPoint,
            int maxPoint,
            string source = "monster")
        {
            return Resolve(
                player,
                EconomyRateType.Drop,
                source,
                successPoint,
                targetLevel: 0,
                DefaultRatePercent,
                Math.Max(0, maxPoint));
        }

        public static int ApplyDropRate(
            TPlayObject player,
            int successPoint,
            int maxPoint,
            string source = "monster")
        {
            return ResolveDropRate(player, successPoint, maxPoint, source).FinalAmount;
        }

        internal static int ClampRatePercent(int percent)
        {
            return Math.Clamp(percent, 0, MaxRatePercent);
        }

        internal static int ApplyRate(int amount, int ratePercent, int maxAmount = 0)
        {
            if (amount <= 0 || ratePercent <= 0)
            {
                return 0;
            }

            var adjusted = amount * (ClampRatePercent(ratePercent) / 100.0);
            if (adjusted >= int.MaxValue)
            {
                return maxAmount > 0 ? maxAmount : int.MaxValue;
            }

            var result = Math.Max(0, HUtil32.Round(adjusted));
            return maxAmount > 0 ? Math.Min(result, maxAmount) : result;
        }

        private static EconomyRateRequest Resolve(
            TPlayObject player,
            EconomyRateType type,
            string source,
            int amount,
            int targetLevel,
            int baseRatePercent,
            int maxAmount = 0)
        {
            var request = new EconomyRateRequest(
                type,
                player,
                source,
                amount,
                targetLevel,
                baseRatePercent,
                baseRatePercent,
                maxAmount);

            var decision = M2Share.CSharpScriptManager?.TryHandleEconomyRateBefore(request) ?? ScriptHookResult.Continue;
            if (decision != ScriptHookResult.Continue)
            {
                request.Decision = decision;
            }

            request.RatePercent = ClampRatePercent(request.RatePercent);
            if (request.Decision == ScriptHookResult.Cancel)
            {
                request.RatePercent = 0;
                request.FinalAmount = 0;
            }
            else
            {
                request.FinalAmount = ApplyRate(request.Amount, request.RatePercent, request.MaxAmount);
            }

            var result = new EconomyRateResult(
                request.Type,
                request.Player,
                request.Source,
                request.Amount,
                request.TargetLevel,
                request.BaseRatePercent,
                request.RatePercent,
                request.FinalAmount,
                request.Decision == ScriptHookResult.Continue,
                request.Decision,
                request.MaxAmount);

            M2Share.CSharpScriptManager?.TryHandleEconomyRateAfter(result);
            return request;
        }
    }
}
