using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfSnow(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveSnowArgs(PlayObject, QuestActionInfo, out var envir, out var enabled))
            {
                ScriptActionError(PlayObject, "SNOW 参数无效", QuestActionInfo, M2Share.sSC_SNOW);
                return false;
            }

            envir.Flag.boSnow = enabled;
            NotifyMapDayChanging(envir);
            M2Share.MainOutMessage($"[SNOW] map={envir.sMapName} enabled={enabled}");
            return true;
        }

        private bool ActionOfPlaySound(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolvePlaySoundArgs(PlayObject, QuestActionInfo, out var soundPath, out var scope, out var loop, out var repeat, out var targets))
            {
                ScriptActionError(PlayObject, "PLAYSOUND 参数无效", QuestActionInfo, M2Share.sSC_PLAYSOUND);
                return false;
            }

            foreach (var target in targets)
            {
                target.SendMsg(PlayObject ?? target, Grobal2.RM_PLAYSOUND, loop ? 1 : 0, repeat, 0, 0, soundPath);
            }

            M2Share.MainOutMessage($"[PLAYSOUND] sound={soundPath} scope={scope} loop={loop} repeat={repeat} targets={targets.Count}");
            return true;
        }

        private bool ActionOfPlayEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolvePlayEffectArgs(PlayObject, QuestActionInfo, out var args, out var argCount))
            {
                ScriptActionError(PlayObject, "PLAYEFFECT parameters are invalid", QuestActionInfo, M2Share.sSC_PLAYEFFECT);
                return false;
            }

            M2Share.MainOutMessage($"[{M2Share.sSC_PLAYEFFECT}] compatible no-op: no four-engine player-effect runtime/protocol. player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args.Take(argCount))}");
            return true;
        }

        private bool ActionOfSetShadowShow(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveSetShadowShowArgs(PlayObject, QuestActionInfo, out var enabled, out var durationSeconds))
            {
                ScriptActionError(PlayObject, "SETSHADOWSHOW parameters are invalid", QuestActionInfo, M2Share.sSC_SETSHADOWSHOW);
                return false;
            }

            M2Share.MainOutMessage($"[{M2Share.sSC_SETSHADOWSHOW}] compatible no-op: no running-shadow runtime/protocol. player={PlayObject?.m_sCharName ?? string.Empty} enabled={(enabled ? 1 : 0)} duration={durationSeconds}");
            return true;
        }

        private bool ActionOfClearPlayEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            M2Share.MainOutMessage($"[{M2Share.sSC_CLEARPLAYEFFECT}] 当前项目尚无四引擎人物特效播放状态与客户端清理协议，已作为可观测兼容 no-op 处理。player={PlayObject?.m_sCharName ?? string.Empty}");
            return true;
        }

        private bool ActionOfStopPlayEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveStopPlayEffectArgs(PlayObject, QuestActionInfo, out var args))
            {
                ScriptActionError(PlayObject, "STOPPLAYEFFECT 参数无效", QuestActionInfo, M2Share.sSC_STOPPLAYEFFECT);
                return false;
            }

            M2Share.MainOutMessage($"[{M2Share.sSC_STOPPLAYEFFECT}] 当前项目尚无四引擎人物特效播放状态与客户端停止协议，已作为可观测兼容 no-op 处理。player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args)}");
            return true;
        }

        private bool ActionOfScreenEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveStopScreenEffectArgs(PlayObject, QuestActionInfo, out var args))
            {
                ScriptActionError(PlayObject, "SCREENEFFECT parameters are invalid", QuestActionInfo, M2Share.sSC_SCREENEFFECT);
                return false;
            }

            var scope = args[8] == 1 ? "SCREEN" : "SELF";
            M2Share.MainOutMessage($"[{M2Share.sSC_SCREENEFFECT}] compatible no-op: no four-engine screen-effect runtime/protocol. scope={scope} player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args)}");
            return true;
        }

        private bool ActionOfClearScreenEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var mode = 0;
            var modeArg = GetActionArg(QuestActionInfo, 0);
            if (!string.IsNullOrWhiteSpace(modeArg)
                && (!TryResolveActionInt(PlayObject, modeArg, out mode) || mode is < 0 or > 1))
            {
                ScriptActionError(PlayObject, "CLEARSCREENEFFECT 模式参数无效", QuestActionInfo, M2Share.sSC_CLEARSCREENEFFECT);
                return false;
            }

            var scope = mode == 1 ? "SCREEN" : "SELF";
            M2Share.MainOutMessage($"[{M2Share.sSC_CLEARSCREENEFFECT}] 当前项目尚无四引擎屏幕魔法效果状态与客户端清理协议，已作为可观测兼容 no-op 处理。scope={scope} player={PlayObject?.m_sCharName ?? string.Empty}");
            return true;
        }

        private bool ActionOfStopScreenEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveStopScreenEffectArgs(PlayObject, QuestActionInfo, out var args))
            {
                ScriptActionError(PlayObject, "STOPSCREENEFFECT 参数无效", QuestActionInfo, M2Share.sSC_STOPSCREENEFFECT);
                return false;
            }

            var scope = args[8] == 1 ? "SCREEN" : "SELF";
            M2Share.MainOutMessage($"[{M2Share.sSC_STOPSCREENEFFECT}] 当前项目尚无四引擎屏幕魔法效果状态与客户端停止协议，已作为可观测兼容 no-op 处理。scope={scope} player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args)}");
            return true;
        }

        private bool ActionOfDelMapEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveDelMapEffectArgs(PlayObject, QuestActionInfo, out var args))
            {
                ScriptActionError(PlayObject, "DELMAPEFFECT parameters are invalid", QuestActionInfo, M2Share.sSC_DELMAPEFFECT);
                return false;
            }

            M2Share.MainOutMessage($"[{M2Share.sSC_DELMAPEFFECT}] compatible no-op: no removable map-effect runtime/protocol. player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args)}");
            return true;
        }

        private bool ActionOfMapEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveMapEffectArgs(PlayObject, QuestActionInfo, out var envir, out var args))
            {
                ScriptActionError(PlayObject, "MAPEFFECT parameters are invalid", QuestActionInfo, M2Share.sSC_MAPEFFECT);
                return false;
            }

            M2Share.MainOutMessage($"[{M2Share.sSC_MAPEFFECT}] compatible no-op: no four-engine map-effect runtime/protocol. map={envir.sMapName} player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args)}");
            return true;
        }

        private bool ActionOfSelfMapEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveMapEffectArgs(PlayObject, QuestActionInfo, out var envir, out var args, allowOrder: false))
            {
                ScriptActionError(PlayObject, "SELFMAPEFFECT parameters are invalid", QuestActionInfo, M2Share.sSC_SELFMAPEFFECT);
                return false;
            }

            M2Share.MainOutMessage($"[{M2Share.sSC_SELFMAPEFFECT}] compatible no-op: no self-only four-engine map-effect runtime/protocol. map={envir.sMapName} player={PlayObject?.m_sCharName ?? string.Empty} args={string.Join(",", args)}");
            return true;
        }

        private bool ActionOfPlaySoundExt(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolvePlaySoundExtArgs(PlayObject, QuestActionInfo, out var soundPath, out var mode, out var scope, out var loop, out var repeat, out var targets))
            {
                ScriptActionError(PlayObject, "PLAYSOUNDEXT 参数无效", QuestActionInfo, M2Share.sSC_PLAYSOUNDEXT);
                return false;
            }

            foreach (var target in targets)
            {
                target.SendMsg(PlayObject ?? target, Grobal2.RM_PLAYSOUND, loop ? 1 : 0, repeat, 0, 0, soundPath);
            }

            M2Share.MainOutMessage($"[PLAYSOUNDEXT] sound={soundPath} mode={mode} scope={scope} loop={loop} repeat={repeat} targets={targets.Count}");
            return true;
        }

        private bool ActionOfStopSound(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveStopSoundArgs(PlayObject, QuestActionInfo, out var soundPath, out var mode, out var scope, out var targets))
            {
                ScriptActionError(PlayObject, "STOPSOUND parameters are invalid", QuestActionInfo, M2Share.sSC_STOPSOUND);
                return false;
            }

            foreach (var target in targets)
            {
                target.SendMsg(PlayObject ?? target, Grobal2.RM_PLAYSOUND, 0, 0, 1, 0, soundPath);
            }

            M2Share.MainOutMessage($"[STOPSOUND] sound={soundPath} mode={mode} scope={scope} targets={targets.Count}");
            return true;
        }

        private bool ActionOfSceneShake(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveSceneShakeArgs(PlayObject, QuestActionInfo, out var mode, out var scope, out var repeat, out var respectClientOption, out var targets))
            {
                ScriptActionError(PlayObject, "SCENESHAKE 参数无效", QuestActionInfo, M2Share.sSC_SCENESHAKE);
                return false;
            }

            var payload = $"SCENESHAKE/{mode}/{repeat}/{(respectClientOption ? 1 : 0)}/{scope}";
            foreach (var target in targets)
            {
                target.SendMsg(PlayObject ?? target, Grobal2.RM_VIBRATION, 1, 500, repeat, 0, payload);
            }

            M2Share.MainOutMessage($"[SCENESHAKE] mode={mode} scope={scope} repeat={repeat} option={respectClientOption} targets={targets.Count}");
            return true;
        }

        private bool ActionOfVibration(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveVibrationArgs(PlayObject, QuestActionInfo, out var scope, out var strength, out var duration, out var repeat, out var targets))
            {
                ScriptActionError(PlayObject, "VIBRATION 参数无效", QuestActionInfo, M2Share.sSC_VIBRATION);
                return false;
            }

            var payload = $"VIBRATION/{strength}/{duration}/{repeat}";
            foreach (var target in targets)
            {
                target.SendMsg(PlayObject ?? target, Grobal2.RM_VIBRATION, strength, duration, repeat, 0, payload);
            }

            M2Share.MainOutMessage($"[VIBRATION] scope={scope} strength={strength} duration={duration} repeat={repeat} targets={targets.Count}");
            return true;
        }

        private bool TryResolveStopScreenEffectArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out int[] args)
        {
            args = new int[10];
            for (var i = 0; i < args.Length; i++)
            {
                var rawArg = GetActionArg(QuestActionInfo, i);
                if (string.IsNullOrWhiteSpace(rawArg))
                {
                    return i == args.Length - 1 && IsValidStopScreenEffectMode(args[8]) && IsValidStopScreenEffectPosition(args[9]);
                }

                if (!TryResolveActionInt(PlayObject, rawArg, out args[i]))
                {
                    return false;
                }
            }

            return IsValidStopScreenEffectMode(args[8]) && IsValidStopScreenEffectPosition(args[9]);
        }

        private static bool IsValidStopScreenEffectMode(int mode)
        {
            return mode is 0 or 1;
        }

        private static bool IsValidStopScreenEffectPosition(int position)
        {
            return position is 0 or 1;
        }

        private bool TryResolveSetShadowShowArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out bool enabled, out int durationSeconds)
        {
            enabled = false;
            durationSeconds = 0;

            var enabledArg = GetActionArg(QuestActionInfo, 0);
            var durationArg = GetActionArg(QuestActionInfo, 1);
            if (string.IsNullOrWhiteSpace(enabledArg)
                || string.IsNullOrWhiteSpace(durationArg)
                || !TryResolveActionInt(PlayObject, enabledArg, out var enabledValue)
                || !TryResolveActionInt(PlayObject, durationArg, out durationSeconds))
            {
                return false;
            }

            if (enabledValue is not (0 or 1) || durationSeconds < 0)
            {
                return false;
            }

            enabled = enabledValue == 1;
            return true;
        }

        private bool TryResolveSnowArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out Envirnoment envir, out bool enabled)
        {
            envir = null;
            enabled = true;
            var firstArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            var secondArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
            if (string.IsNullOrWhiteSpace(firstArg))
            {
                envir = PlayObject?.m_PEnvir ?? M2Share.MapManager.FindMap(PlayObject?.m_sMapName);
                return envir != null;
            }

            var explicitMap = M2Share.MapManager.FindMap(firstArg);
            if (explicitMap != null)
            {
                envir = explicitMap;
                return string.IsNullOrWhiteSpace(secondArg) || TryResolveActionBool(PlayObject, secondArg, out enabled);
            }

            envir = PlayObject?.m_PEnvir ?? M2Share.MapManager.FindMap(PlayObject?.m_sMapName);
            return envir != null && TryResolveActionBool(PlayObject, firstArg, out enabled);
        }

        private bool TryResolvePlayEffectArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out int[] args, out int argCount)
        {
            args = new int[9];
            argCount = 0;
            for (var i = 0; i < args.Length; i++)
            {
                var rawArg = GetActionArg(QuestActionInfo, i);
                if (string.IsNullOrWhiteSpace(rawArg))
                {
                    return argCount >= 5;
                }

                if (!TryResolveActionInt(PlayObject, rawArg, out args[i]))
                {
                    return false;
                }

                argCount++;
            }

            return true;
        }

        private bool TryResolveStopPlayEffectArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out int[] args)
        {
            args = new int[6];
            for (var i = 0; i < args.Length; i++)
            {
                var rawArg = GetActionArg(QuestActionInfo, i);
                if (string.IsNullOrWhiteSpace(rawArg))
                {
                    return i == args.Length - 1;
                }

                if (!TryResolveActionInt(PlayObject, rawArg, out args[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private bool TryResolvePlaySoundArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string soundPath,
            out string scope,
            out bool loop,
            out int repeat,
            out List<TPlayObject> targets)
        {
            soundPath = ResolveEffectResourceText(PlayObject, GetActionArg(QuestActionInfo, 0));
            scope = "SELF";
            loop = false;
            repeat = 1;
            targets = new List<TPlayObject>();
            if (string.IsNullOrWhiteSpace(soundPath))
            {
                return false;
            }

            var nextIndex = 1;
            var scopeArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, nextIndex)).Trim();
            var hasNamedScope = false;
            if (IsNamedEffectScope(scopeArg))
            {
                scope = NormalizeEffectScope(scopeArg);
                hasNamedScope = true;
                nextIndex++;
            }

            var repeatArg = GetActionArg(QuestActionInfo, nextIndex);
            if (!string.IsNullOrWhiteSpace(repeatArg))
            {
                var modeArg = GetActionArg(QuestActionInfo, nextIndex + 1);
                if (hasNamedScope
                    && !string.IsNullOrWhiteSpace(modeArg)
                    && IsExplicitActionBool(PlayObject, repeatArg, out var parsedLoop)
                    && TryResolveActionInt(PlayObject, modeArg, out var parsedRepeat))
                {
                    loop = parsedLoop;
                    repeat = parsedRepeat;
                }
                else
                {
                    if (!TryResolveActionInt(PlayObject, repeatArg, out repeat))
                    {
                        return false;
                    }

                    if (!string.IsNullOrWhiteSpace(modeArg)
                        && !TryResolvePlaySoundScope(PlayObject, modeArg, out scope))
                    {
                        return false;
                    }
                }
            }

            repeat = Math.Clamp(repeat, 0, ushort.MaxValue);
            loop = loop || repeat == 0;
            targets = ResolveEffectTargets(PlayObject, scope, 12);
            return targets.Count > 0;
        }

        private bool TryResolvePlaySoundExtArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string soundPath,
            out int mode,
            out string scope,
            out bool loop,
            out int repeat,
            out List<TPlayObject> targets)
        {
            soundPath = ResolveEffectResourceText(PlayObject, GetActionArg(QuestActionInfo, 0));
            mode = 0;
            scope = "SELF";
            loop = false;
            repeat = 1;
            targets = new List<TPlayObject>();
            if (string.IsNullOrWhiteSpace(soundPath))
            {
                return false;
            }

            var repeatArg = GetActionArg(QuestActionInfo, 1);
            if (!string.IsNullOrWhiteSpace(repeatArg) && !TryResolveActionInt(PlayObject, repeatArg, out repeat))
            {
                return false;
            }

            var modeArg = GetActionArg(QuestActionInfo, 2);
            if (!string.IsNullOrWhiteSpace(modeArg)
                && (!TryResolveActionInt(PlayObject, modeArg, out mode) || !TryResolvePlaySoundExtScope(mode, out scope)))
            {
                return false;
            }

            repeat = Math.Clamp(repeat, 0, ushort.MaxValue);
            loop = repeat == 0;
            targets = ResolveEffectTargets(PlayObject, scope, 12);
            return targets.Count > 0;
        }

        private bool TryResolveStopSoundArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string soundPath,
            out int mode,
            out string scope,
            out List<TPlayObject> targets)
        {
            soundPath = ResolveEffectResourceText(PlayObject, GetActionArg(QuestActionInfo, 0));
            mode = 0;
            scope = "SELF";
            targets = new List<TPlayObject>();
            if (string.IsNullOrWhiteSpace(soundPath))
            {
                return false;
            }

            var modeArg = GetActionArg(QuestActionInfo, 1);
            if (!string.IsNullOrWhiteSpace(modeArg)
                && (!TryResolveActionInt(PlayObject, modeArg, out mode) || !TryResolvePlaySoundExtScope(mode, out scope)))
            {
                return false;
            }

            targets = ResolveEffectTargets(PlayObject, scope, 12);
            return targets.Count > 0;
        }

        private bool TryResolveSceneShakeArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out int mode,
            out string scope,
            out int repeat,
            out bool respectClientOption,
            out List<TPlayObject> targets)
        {
            mode = 0;
            scope = "SELF";
            repeat = 1;
            respectClientOption = false;
            targets = new List<TPlayObject>();

            if (!TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), out mode) || mode is < 0 or > 4)
            {
                return false;
            }

            var nextIndex = 1;
            Envirnoment mapScope = null;
            switch (mode)
            {
                case 0:
                    scope = "SELF";
                    break;
                case 1:
                    scope = "ALL";
                    break;
                case 2:
                    scope = "RANGE";
                    break;
                case 3:
                    scope = "MAP";
                    break;
                case 4:
                    scope = "MAP";
                    var mapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, nextIndex)).Trim();
                    if (string.IsNullOrWhiteSpace(mapName))
                    {
                        return false;
                    }

                    mapScope = M2Share.MapManager.FindMap(mapName);
                    if (mapScope == null)
                    {
                        return false;
                    }

                    nextIndex++;
                    break;
            }

            var repeatArg = GetActionArg(QuestActionInfo, nextIndex);
            if (!string.IsNullOrWhiteSpace(repeatArg))
            {
                if (!TryResolveActionInt(PlayObject, repeatArg, out repeat) || repeat < 0)
                {
                    return false;
                }

                nextIndex++;
            }

            var optionArg = GetActionArg(QuestActionInfo, nextIndex);
            if (!string.IsNullOrWhiteSpace(optionArg)
                && !TryResolveActionBool(PlayObject, optionArg, out respectClientOption))
            {
                return false;
            }

            repeat = Math.Clamp(repeat, 0, ushort.MaxValue);
            targets = mapScope != null ? ResolveEffectTargets(mapScope) : ResolveEffectTargets(PlayObject, scope, 12);
            return targets.Count > 0;
        }

        private bool TryResolveVibrationArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string scope,
            out int strength,
            out int duration,
            out int repeat,
            out List<TPlayObject> targets)
        {
            scope = "SELF";
            strength = 1;
            duration = 500;
            repeat = 1;
            targets = new List<TPlayObject>();
            var index = 0;
            var firstArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, index)).Trim();
            if (IsEffectScope(firstArg))
            {
                scope = NormalizeEffectScope(firstArg);
                index++;
            }

            var strengthArg = GetActionArg(QuestActionInfo, index);
            if (!string.IsNullOrWhiteSpace(strengthArg) && !TryResolveActionInt(PlayObject, strengthArg, out strength))
            {
                return false;
            }

            var durationArg = GetActionArg(QuestActionInfo, index + 1);
            if (!string.IsNullOrWhiteSpace(durationArg) && !TryResolveActionInt(PlayObject, durationArg, out duration))
            {
                return false;
            }

            var repeatArg = GetActionArg(QuestActionInfo, index + 2);
            if (!string.IsNullOrWhiteSpace(repeatArg) && !TryResolveActionInt(PlayObject, repeatArg, out repeat))
            {
                return false;
            }

            strength = Math.Clamp(strength, 0, ushort.MaxValue);
            duration = Math.Clamp(duration, 0, ushort.MaxValue);
            repeat = Math.Clamp(repeat, 0, ushort.MaxValue);
            targets = ResolveEffectTargets(PlayObject, scope, 12);
            return targets.Count > 0;
        }

        private List<TPlayObject> ResolveEffectTargets(Envirnoment envir)
        {
            var targets = new List<TPlayObject>();
            foreach (var target in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
            {
                if (target != null && target.m_PEnvir == envir)
                {
                    AddEffectTarget(targets, target);
                }
            }

            return targets;
        }

        private bool TryResolveDelMapEffectArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out int[] args)
        {
            var rawArgs = GetRawActionArguments(QuestActionInfo);
            var argCount = rawArgs.Count;
            args = Array.Empty<int>();
            if (argCount is < 10 or > 11)
            {
                return false;
            }

            var values = new int[argCount];
            for (var i = 0; i < argCount; i++)
            {
                if (!TryResolveActionInt(PlayObject, rawArgs[i], out values[i]))
                {
                    return false;
                }
            }

            if (values[1] < 0 || values[1] > short.MaxValue || values[2] < 0 || values[2] > short.MaxValue)
            {
                return false;
            }

            if (values[5] <= 0 || values[6] < -1 || values[7] < 0)
            {
                return false;
            }

            args = values;
            return true;
        }

        private bool TryResolveMapEffectArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out Envirnoment envir, out int[] args, bool allowOrder = true)
        {
            envir = null;
            args = Array.Empty<int>();
            var rawArgs = GetRawActionArguments(QuestActionInfo);
            var maxArgs = allowOrder ? 11 : 10;
            if (rawArgs.Count < 10 || rawArgs.Count > maxArgs)
            {
                return false;
            }

            var mapArg = rawArgs[0];
            var mapName = ResolveActionText(PlayObject, mapArg).Trim();
            if (string.IsNullOrWhiteSpace(mapName) && mapArg.IndexOf('<') < 0)
            {
                mapName = mapArg.Trim();
            }

            envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            if (envir == null && mapArg.IndexOf('<') < 0 && !string.Equals(mapName, mapArg.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                mapName = mapArg.Trim();
                envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            }

            if (envir == null)
            {
                return false;
            }

            var values = new int[10];
            for (var i = 1; i < rawArgs.Count; i++)
            {
                if (!TryResolveActionInt(PlayObject, rawArgs[i], out values[i - 1]))
                {
                    return false;
                }
            }

            if (values[0] < 0
                || values[1] < 0
                || values[0] >= envir.wWidth
                || values[1] >= envir.wHeight
                || values[2] < 0
                || values[3] < 0
                || values[4] <= 0
                || values[5] < -1
                || values[6] < 0
                || values[7] is < 0 or > 5
                || values[8] < 0
                || values[9] is < 0 or > 2)
            {
                return false;
            }

            args = values;
            return true;
        }

        private List<TPlayObject> ResolveEffectTargets(TPlayObject PlayObject, string scope, int range)
        {
            var targets = new List<TPlayObject>();
            var normalizedScope = NormalizeEffectScope(scope);
            if (normalizedScope == "SELF")
            {
                AddEffectTarget(targets, PlayObject);
                return targets;
            }

            if (normalizedScope == "ALL")
            {
                foreach (var target in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
                {
                    AddEffectTarget(targets, target);
                }
                return targets;
            }

            var envir = PlayObject?.m_PEnvir;
            if (normalizedScope == "RANGE" && envir != null && M2Share.UserEngine != null)
            {
                var spatialTargets = new List<TBaseObject>();
                M2Share.UserEngine.GetMapRageHuman(
                    envir,
                    PlayObject.m_nCurrX,
                    PlayObject.m_nCurrY,
                    range,
                    spatialTargets);
                for (int index = 0; index < spatialTargets.Count; index++)
                {
                    if (spatialTargets[index] is TPlayObject target) AddEffectTarget(targets, target);
                }
                return targets;
            }

            foreach (var target in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
            {
                if (target == null || target.m_boDeath || target.m_boGhost)
                {
                    continue;
                }

                if (envir == null || target.m_PEnvir != envir)
                {
                    continue;
                }

                AddEffectTarget(targets, target);
            }

            return targets;
        }

        private static void AddEffectTarget(List<TPlayObject> targets, TPlayObject target)
        {
            if (target != null && !target.m_boDeath && !target.m_boGhost && !targets.Contains(target))
            {
                targets.Add(target);
            }
        }

        private static bool IsEffectScope(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var scope = NormalizeEffectScope(value);
            return scope == "SELF" || scope == "MAP" || scope == "ALL" || scope == "RANGE";
        }

        private static bool IsNamedEffectScope(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || int.TryParse(value.Trim(), out _))
            {
                return false;
            }

            return IsEffectScope(value);
        }

        private bool TryResolvePlaySoundScope(TPlayObject PlayObject, string value, out string scope)
        {
            if (TryResolveActionInt(PlayObject, value, out var mode))
            {
                return TryResolvePlaySoundExtScope(mode, out scope);
            }

            var resolved = ResolveActionText(PlayObject, value).Trim();
            if (IsEffectScope(resolved))
            {
                scope = NormalizeEffectScope(resolved);
                return true;
            }

            scope = string.Empty;
            return false;
        }

        private bool IsExplicitActionBool(TPlayObject PlayObject, string value, out bool enabled)
        {
            enabled = false;
            var resolved = ResolveActionText(PlayObject, value).Trim();
            if (string.Equals(resolved, "1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "TRUE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "ON", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "YES", StringComparison.OrdinalIgnoreCase))
            {
                enabled = true;
                return true;
            }

            if (string.Equals(resolved, "0", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "FALSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "OFF", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "NO", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private static string NormalizeEffectScope(string value)
        {
            var scope = (value ?? string.Empty).Trim().ToUpperInvariant();
            return scope switch
            {
                "" => "SELF",
                "0" => "SELF",
                "ME" => "SELF",
                "PLAYER" => "SELF",
                "1" => "MAP",
                "CURMAP" => "MAP",
                "2" => "ALL",
                "GLOBAL" => "ALL",
                "SERVER" => "ALL",
                "3" => "RANGE",
                "NEAR" => "RANGE",
                _ => scope
            };
        }

        private string ResolveEffectResourceText(TPlayObject PlayObject, string value)
        {
            var raw = (value ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            var normalized = NormalizeScriptVariableTargetName(raw);
            if (raw.IndexOf('<') >= 0
                || IsFixedScriptVariableToken(normalized)
                || normalized.StartsWith("L$", StringComparison.OrdinalIgnoreCase)
                || TryResolveNamedScriptVariable(normalized, out _, out _))
            {
                return ResolveActionText(PlayObject, raw).Trim();
            }

            return raw;
        }

        private static bool TryResolvePlaySoundExtScope(int mode, out string scope)
        {
            scope = mode switch
            {
                0 => "SELF",
                1 => "ALL",
                2 => "MAP",
                4 => "RANGE",
                _ => string.Empty
            };
            return scope.Length > 0;
        }
    }
}
