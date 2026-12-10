using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private sealed class ScriptRangeHarmRequest
        {
            public int X;
            public int Y;
            public int Range;
            public int Damage;
            public int EffectType;
            public int EffectValue;
            public bool CheckStatusAvoid;
            public int TargetType;
            public bool Extended;
            public int TriggerMode;
            public int TriggerRate;
            public int VisualWil;
            public int VisualStartImage;
            public int VisualFrameCount;
            public int VisualSpeed;
            public bool VisualTransparent;
            public bool PhysicalDamage;
            public int PercentDamageMode;
            public string TargetMapName;
        }

        private bool ActionOfRangeHarm(TPlayObject playObject, TQuestActionInfo questActionInfo, bool extended)
        {
            if (!TryResolveRangeHarmRequest(playObject, questActionInfo, extended, out var request))
            {
                ScriptActionError(playObject, "", questActionInfo, extended ? M2Share.sSC_RANGEHARMEX : M2Share.sSC_RANGEHARM);
                return false;
            }

            var caster = ResolveRangeHarmCaster(playObject, questActionInfo);
            var envir = ResolveRangeHarmEnvironment(caster, playObject, request);
            if (caster == null || envir == null || !IsRangeHarmMapPoint(envir, request.X, request.Y))
            {
                ScriptActionError(playObject, "", questActionInfo, extended ? M2Share.sSC_RANGEHARMEX : M2Share.sSC_RANGEHARM);
                return false;
            }

            var nearby = new List<TBaseObject>();
            caster.GetMapBaseObjects(envir, request.X, request.Y, request.Range, nearby);
            var targets = new List<TBaseObject>();
            for (var i = 0; i < nearby.Count; i++)
            {
                var target = nearby[i];
                if (CanRangeHarmTarget(caster, envir, target, request))
                {
                    targets.Add(target);
                }
            }

            var damageHookTriggered = false;
            for (var i = 0; i < targets.Count; i++)
            {
                var allowDamageHooks = ShouldRangeHarmTriggerDamageHook(request, ref damageHookTriggered);
                ApplyRangeHarmToTarget(caster, targets[i], request, allowDamageHooks);
            }

            if (request.VisualStartImage > 0 || request.VisualWil > 0)
            {
                BroadcastScriptMapMagicEffect(caster, envir, request.X, request.Y, GetRangeHarmVisualEffectId(request), 0, nearby);
            }

            return true;
        }

        private bool TryResolveRangeHarmRequest(
            TPlayObject playObject,
            TQuestActionInfo questActionInfo,
            bool extended,
            out ScriptRangeHarmRequest request)
        {
            request = null;
            var args = GetRawActionArguments(questActionInfo);
            var maxArgs = extended ? 18 : 16;
            if (args.Count < 8 || args.Count > maxArgs)
            {
                return false;
            }

            if (!TryResolveRangeHarmInt(playObject, args, 0, out var x)
                || !TryResolveRangeHarmInt(playObject, args, 1, out var y)
                || !TryResolveRangeHarmInt(playObject, args, 2, out var range)
                || !TryResolveRangeHarmInt(playObject, args, 3, out var damage)
                || !TryResolveRangeHarmInt(playObject, args, 4, out var effectType)
                || !TryResolveRangeHarmInt(playObject, args, 5, out var effectValue)
                || !TryResolveRangeHarmInt(playObject, args, 6, out var checkStatusAvoid)
                || !TryResolveRangeHarmInt(playObject, args, 7, out var targetType))
            {
                return false;
            }

            if (range < 0
                || damage < 0
                || effectType < 0
                || effectType > 14
                || targetType < 0
                || targetType > 2)
            {
                return false;
            }

            request = new ScriptRangeHarmRequest
            {
                X = x,
                Y = y,
                Range = Math.Min(range, M2Share.g_Config?.nSendRefMsgRange > 0 ? M2Share.g_Config.nSendRefMsgRange : 12),
                Damage = damage,
                EffectType = effectType,
                EffectValue = Math.Max(0, effectValue),
                CheckStatusAvoid = checkStatusAvoid != 0,
                TargetType = targetType,
                Extended = extended
            };

            var visualBase = 8;
            if (extended)
            {
                request.TriggerMode = GetOptionalRangeHarmInt(playObject, args, 8, 0);
                request.TriggerRate = Math.Max(0, GetOptionalRangeHarmInt(playObject, args, 9, 0));
                visualBase = 10;
            }

            request.VisualWil = Math.Max(0, GetOptionalRangeHarmInt(playObject, args, visualBase, 0));
            request.VisualStartImage = Math.Max(0, GetOptionalRangeHarmInt(playObject, args, visualBase + 1, 0));
            request.VisualFrameCount = Math.Max(0, GetOptionalRangeHarmInt(playObject, args, visualBase + 2, 0));
            request.VisualSpeed = Math.Max(0, GetOptionalRangeHarmInt(playObject, args, visualBase + 3, 0));
            request.VisualTransparent = GetOptionalRangeHarmInt(playObject, args, visualBase + 4, 0) != 0;
            request.PhysicalDamage = GetOptionalRangeHarmInt(playObject, args, visualBase + 5, 0) != 0;
            request.PercentDamageMode = GetOptionalRangeHarmInt(playObject, args, visualBase + 6, 0);
            if (request.PercentDamageMode < 0 || request.PercentDamageMode > 6)
            {
                return false;
            }

            if (args.Count > visualBase + 7)
            {
                request.TargetMapName = ResolveActionText(playObject, args[visualBase + 7]).Trim();
            }

            return true;
        }

        private bool TryResolveRangeHarmInt(TPlayObject playObject, IList<string> args, int index, out int value)
        {
            value = 0;
            if (index >= args.Count || string.IsNullOrWhiteSpace(args[index]))
            {
                return false;
            }

            var resolved = ResolveActionText(playObject, args[index]);
            return int.TryParse(resolved, out value);
        }

        private int GetOptionalRangeHarmInt(TPlayObject playObject, IList<string> args, int index, int defaultValue)
        {
            return TryResolveRangeHarmInt(playObject, args, index, out var value) ? value : defaultValue;
        }

        private Envirnoment ResolveRangeHarmEnvironment(TBaseObject caster, TPlayObject playObject, ScriptRangeHarmRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.TargetMapName)
                && !string.Equals(request.TargetMapName, "0", StringComparison.OrdinalIgnoreCase))
            {
                var map = M2Share.MapManager?.FindMap(request.TargetMapName);
                if (map != null)
                {
                    return map;
                }
            }

            return caster?.m_PEnvir ?? playObject?.m_PEnvir;
        }

        private TBaseObject ResolveRangeHarmCaster(TPlayObject playObject, TQuestActionInfo questActionInfo)
        {
            if (playObject == null)
            {
                return null;
            }

            var prefix = questActionInfo?.sOpName;
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return playObject;
            }

            var targetName = ResolveScriptPrefixedTargetName(playObject, prefix);
            if (string.Equals(targetName, "H", StringComparison.OrdinalIgnoreCase)
                && TryResolveScriptHeroTarget(playObject, questActionInfo.sOpHName, out var hero))
            {
                return hero;
            }

            if (string.Equals(targetName, "FS", StringComparison.OrdinalIgnoreCase))
            {
                return ResolveRangeHarmCloneCaster(playObject) ?? playObject;
            }

            return playObject;
        }

        private static TBaseObject ResolveRangeHarmCloneCaster(TPlayObject playObject)
        {
            if (playObject?.m_SlaveList == null)
            {
                return null;
            }

            for (var i = 0; i < playObject.m_SlaveList.Count; i++)
            {
                var slave = playObject.m_SlaveList[i];
                if (slave != null
                    && !slave.m_boDeath
                    && !slave.m_boGhost
                    && string.Equals(slave.m_sCharName, playObject.m_sCharName, StringComparison.OrdinalIgnoreCase))
                {
                    return slave;
                }
            }

            return null;
        }

        private static bool CanRangeHarmTarget(TBaseObject caster, Envirnoment envir, TBaseObject target, ScriptRangeHarmRequest request)
        {
            if (caster == null
                || envir == null
                || target == null
                || target == caster
                || target.m_boDeath
                || target.m_boGhost
                || target.m_boStoneMode
                || target.m_PEnvir != envir)
            {
                return false;
            }

            if (request.TargetType == 1 && target.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                return false;
            }

            if (request.TargetType == 2 && target.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                return false;
            }

            if (!caster.IsAttackTarget(target))
            {
                return false;
            }

            return Math.Abs(target.m_nCurrX - request.X) <= request.Range
                && Math.Abs(target.m_nCurrY - request.Y) <= request.Range;
        }

        private static bool ShouldRangeHarmTriggerDamageHook(ScriptRangeHarmRequest request, ref bool damageHookTriggered)
        {
            if (!request.Extended)
            {
                return true;
            }

            if (request.TriggerMode == 1)
            {
                if (damageHookTriggered)
                {
                    return false;
                }

                damageHookTriggered = true;
                return true;
            }

            if (request.TriggerRate <= 0)
            {
                return true;
            }

            return M2Share.RandomNumber.Random(request.TriggerRate) == 0;
        }

        private void ApplyRangeHarmToTarget(TBaseObject caster, TBaseObject target, ScriptRangeHarmRequest request, bool allowDamageHooks)
        {
            target.SetLastHiter(caster);
            var damage = CalculateRangeHarmDamage(caster, target, request, allowDamageHooks);

            if (damage > 0)
            {
                target.StruckDamage(damage);
                target.SendDelayMsg(Grobal2.RM_STRUCK, Grobal2.RM_10101, damage, target.m_WAbil.HP, target.m_WAbil.MaxHP, caster.ObjectId, "", 200);
                if (target.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
                {
                    target.SendMsg(target, Grobal2.RM_STRUCK, damage, target.m_WAbil.HP, target.m_WAbil.MaxHP, caster.ObjectId, "");
                }
            }

            ApplyRangeHarmEffect(caster, target, request, damage);
        }

        private int CalculateRangeHarmDamage(TBaseObject caster, TBaseObject target, ScriptRangeHarmRequest request, bool allowDamageHooks)
        {
            var rawDamage = CalculateRangeHarmRawDamage(target, request);
            if (rawDamage <= 0)
            {
                return 0;
            }

            if (request.EffectType == 6)
            {
                return Math.Clamp(request.EffectValue > 0 ? request.EffectValue : rawDamage, 0, ushort.MaxValue);
            }

            if (allowDamageHooks)
            {
                return request.PhysicalDamage
                    ? Math.Clamp((int)target.GetHitStruckDamage(caster, rawDamage), 0, ushort.MaxValue)
                    : Math.Clamp((int)target.GetMagStruckDamage(caster, rawDamage), 0, ushort.MaxValue);
            }

            var oldCasterSuppressDepth = caster.m_nScriptReleaseMagicDamageHookSuppressDepth;
            var oldTargetSuppressDepth = target.m_nScriptReleaseMagicDamageHookSuppressDepth;
            caster.m_nScriptReleaseMagicDamageHookSuppressDepth++;
            target.m_nScriptReleaseMagicDamageHookSuppressDepth++;
            try
            {
                return request.PhysicalDamage
                    ? Math.Clamp((int)target.GetHitStruckDamage(caster, rawDamage), 0, ushort.MaxValue)
                    : Math.Clamp((int)target.GetMagStruckDamage(caster, rawDamage), 0, ushort.MaxValue);
            }
            finally
            {
                caster.m_nScriptReleaseMagicDamageHookSuppressDepth = oldCasterSuppressDepth;
                target.m_nScriptReleaseMagicDamageHookSuppressDepth = oldTargetSuppressDepth;
            }
        }

        private static int CalculateRangeHarmRawDamage(TBaseObject target, ScriptRangeHarmRequest request)
        {
            return request.PercentDamageMode switch
            {
                1 => CalculateRangeHarmPercentDamage(target?.m_WAbil?.MaxHP ?? 0, request.Damage, 100),
                2 => CalculateRangeHarmPercentDamage(target?.m_WAbil?.MaxHP ?? 0, request.Damage, 1000),
                3 => CalculateRangeHarmPercentDamage(target?.m_WAbil?.MaxHP ?? 0, request.Damage, 10000),
                4 => CalculateRangeHarmPercentDamage(target?.m_WAbil?.HP ?? 0, request.Damage, 100),
                5 => CalculateRangeHarmPercentDamage(target?.m_WAbil?.HP ?? 0, request.Damage, 1000),
                6 => CalculateRangeHarmPercentDamage(target?.m_WAbil?.HP ?? 0, request.Damage, 10000),
                _ => request.Damage
            };
        }

        private static int CalculateRangeHarmPercentDamage(int baseValue, int value, int divisor)
        {
            if (baseValue <= 0 || value <= 0 || divisor <= 0)
            {
                return 0;
            }

            return (int)Math.Clamp((long)baseValue * value / divisor, 0, ushort.MaxValue);
        }

        private void ApplyRangeHarmEffect(TBaseObject caster, TBaseObject target, ScriptRangeHarmRequest request, int appliedDamage)
        {
            if (request.EffectType <= 0 || target.m_boDeath)
            {
                return;
            }

            switch (request.EffectType)
            {
                case 1:
                    RangeHarmPushTarget(caster, target, request.EffectValue);
                    break;
                case 2:
                case 8:
                    ApplyRangeHarmStatus(target, Grobal2.POISON_DONTMOVE, request.EffectValue, 0, request.CheckStatusAvoid);
                    break;
                case 3:
                case 13:
                    ApplyRangeHarmStatus(target, Grobal2.POISON_STONE, request.EffectValue, 0, request.CheckStatusAvoid);
                    break;
                case 4:
                    RangeHarmRecover(caster, hp: Math.Min(appliedDamage, request.EffectValue), mp: 0);
                    break;
                case 5:
                    RangeHarmDrainMp(caster, target, Math.Min(appliedDamage, request.EffectValue));
                    break;
                case 7:
                    ApplyRangeHarmStatus(target, 7, request.EffectValue, 0, request.CheckStatusAvoid);
                    break;
                case 9:
                    ApplyRangeHarmStatus(target, Grobal2.STATE_LOCKRUN, request.EffectValue, 0, request.CheckStatusAvoid);
                    break;
                case 10:
                    ApplyRangeHarmStatus(target, Grobal2.POISON_DAMAGEARMOR, request.EffectValue, 1, request.CheckStatusAvoid);
                    break;
                case 11:
                    ApplyRangeHarmStatus(target, Grobal2.POISON_DECHEALTH, request.EffectValue, 1, request.CheckStatusAvoid);
                    break;
                case 12:
                    ApplyRangeHarmStatus(target, Grobal2.POISON_DONTMOVE, request.EffectValue, 0, request.CheckStatusAvoid);
                    break;
                case 14:
                    ApplyRangeHarmStatus(target, Grobal2.POISON_LOCKSPELL, request.EffectValue, 0, request.CheckStatusAvoid);
                    break;
            }
        }

        private static void RangeHarmPushTarget(TBaseObject caster, TBaseObject target, int pushCount)
        {
            if (caster == null || target?.m_PEnvir == null || pushCount <= 0)
            {
                return;
            }

            var dir = M2Share.GetNextDirection(caster.m_nCurrX, caster.m_nCurrY, target.m_nCurrX, target.m_nCurrY);
            target.CharPushed(dir, pushCount);
        }

        private static void ApplyRangeHarmStatus(TBaseObject target, int statusIndex, int seconds, int point, bool checkStatusAvoid)
        {
            if (target == null || target.m_wStatusTimeArr == null || seconds <= 0)
            {
                return;
            }

            if (checkStatusAvoid && IsRangeHarmStatusAvoided(target))
            {
                return;
            }

            if (statusIndex < 0 || statusIndex >= target.m_wStatusTimeArr.Length)
            {
                return;
            }

            target.MakePosion(statusIndex, Math.Min(seconds, ushort.MaxValue), Math.Clamp(point, 0, byte.MaxValue));
        }

        private static bool IsRangeHarmStatusAvoided(TBaseObject target)
        {
            var anti = Math.Max(target.m_btAntiPoison, target.m_nAntiMagic);
            return anti > 0 && M2Share.RandomNumber.Random(Math.Max(10, anti + 1)) < anti;
        }

        private static void RangeHarmRecover(TBaseObject caster, int hp, int mp)
        {
            if (caster == null || caster.m_WAbil == null)
            {
                return;
            }

            if (hp > 0)
            {
                caster.m_WAbil.HP = (ushort)Math.Min(caster.m_WAbil.MaxHP, caster.m_WAbil.HP + hp);
            }

            if (mp > 0)
            {
                caster.m_WAbil.MP = (ushort)Math.Min(caster.m_WAbil.MaxMP, caster.m_WAbil.MP + mp);
            }

            caster.HealthSpellChanged();
        }

        private static void RangeHarmDrainMp(TBaseObject caster, TBaseObject target, int amount)
        {
            if (target?.m_WAbil == null || amount <= 0)
            {
                return;
            }

            var drained = Math.Min(target.m_WAbil.MP, amount);
            if (drained <= 0)
            {
                return;
            }

            target.m_WAbil.MP = (ushort)Math.Max(0, target.m_WAbil.MP - drained);
            target.HealthSpellChanged();
            RangeHarmRecover(caster, 0, drained);
        }

        private static int GetRangeHarmVisualEffectId(ScriptRangeHarmRequest request)
        {
            return request.VisualStartImage > 0 ? request.VisualStartImage : request.VisualWil;
        }

        private static bool IsRangeHarmMapPoint(Envirnoment envir, int x, int y)
        {
            return envir != null
                && x >= 0
                && y >= 0
                && x < envir.wWidth
                && y < envir.wHeight;
        }
    }
}
