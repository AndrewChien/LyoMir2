using System.Globalization;

namespace GameSvr.Scripting
{
    public static class TxtEngineCommandRegistry
    {
        private static readonly Dictionary<string, TxtEngineCommandMetadata> Commands =
            new Dictionary<string, TxtEngineCommandMetadata>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, TxtEngineCommandAlias> Aliases =
            new Dictionary<string, TxtEngineCommandAlias>(StringComparer.OrdinalIgnoreCase);

        static TxtEngineCommandRegistry()
        {
            RegisterBuiltIns();
        }

        public static IReadOnlyCollection<TxtEngineCommandMetadata> RegisteredCommands => Commands.Values;

        public static IReadOnlyCollection<TxtEngineCommandAlias> RegisteredAliases => Aliases.Values;

        public static string NormalizeCommandName(string commandName)
        {
            return string.IsNullOrWhiteSpace(commandName)
                ? string.Empty
                : commandName.Trim().ToUpperInvariant();
        }

        public static void Register(TxtEngineCommandMetadata metadata)
        {
            if (metadata == null || metadata.CommandName.Length == 0)
            {
                return;
            }

            Commands[BuildKey(metadata.Kind, metadata.CommandName)] = metadata;

            var aliases = metadata.Aliases;
            for (var i = 0; i < aliases.Count; i++)
            {
                RegisterAlias(new TxtEngineCommandAlias(
                    aliases[i],
                    metadata.CommandName,
                    metadata.Kind,
                    "metadata alias"));
            }
        }

        public static void RegisterAlias(TxtEngineCommandAlias alias)
        {
            if (alias == null || alias.AliasName.Length == 0 || alias.TargetCommandName.Length == 0)
            {
                return;
            }

            Aliases[BuildKey(alias.Kind, alias.AliasName)] = alias;
        }

        public static bool TryResolve(string commandName, TxtEngineCommandKind kind, out TxtEngineCommandResolution resolution)
        {
            var rawCommandName = commandName ?? string.Empty;
            var effectiveCommandName = ExtractPrefix(rawCommandName, out var prefix, out var heroPrefix);
            effectiveCommandName = NormalizeCommandName(effectiveCommandName);

            var metadata = TryGetMetadata(effectiveCommandName, kind);
            var alias = TryGetAlias(effectiveCommandName, kind);
            if (alias != null)
            {
                var targetMetadata = TryGetMetadata(alias.TargetCommandName, kind);
                resolution = new TxtEngineCommandResolution(
                    rawCommandName,
                    alias.TargetCommandName,
                    kind,
                    prefix,
                    heroPrefix,
                    targetMetadata,
                    alias);
                return true;
            }

            resolution = new TxtEngineCommandResolution(
                rawCommandName,
                effectiveCommandName,
                kind,
                prefix,
                heroPrefix,
                metadata,
                null);

            return resolution.HasPrefix || metadata != null;
        }

        public static bool TryNormalizeCommandToken(
            ref string commandName,
            TxtEngineCommandKind kind,
            out string prefix,
            out string heroPrefix,
            out TxtEngineCommandMetadata metadata)
        {
            if (!TryResolve(commandName, kind, out var resolution))
            {
                prefix = string.Empty;
                heroPrefix = string.Empty;
                metadata = null;
                return false;
            }

            commandName = resolution.EffectiveCommandName;
            prefix = resolution.Prefix;
            heroPrefix = resolution.HeroPrefix;
            metadata = resolution.Metadata;
            return resolution.HasPrefix || resolution.AliasApplied || resolution.HasMetadata;
        }

        private static TxtEngineCommandMetadata TryGetMetadata(string commandName, TxtEngineCommandKind kind)
        {
            Commands.TryGetValue(BuildKey(kind, commandName), out var metadata);
            return metadata;
        }

        private static TxtEngineCommandAlias TryGetAlias(string commandName, TxtEngineCommandKind kind)
        {
            Aliases.TryGetValue(BuildKey(kind, commandName), out var alias);
            return alias;
        }

        private static string ExtractPrefix(string rawCommandName, out string prefix, out string heroPrefix)
        {
            prefix = string.Empty;
            heroPrefix = string.Empty;

            if (string.IsNullOrEmpty(rawCommandName))
            {
                return string.Empty;
            }

            var dotIndex = rawCommandName.IndexOf(".", StringComparison.Ordinal);
            if (dotIndex <= 0 || dotIndex >= rawCommandName.Length - 1)
            {
                return rawCommandName;
            }

            prefix = rawCommandName.Substring(0, dotIndex);
            if (string.Equals(prefix, "H", StringComparison.OrdinalIgnoreCase))
            {
                heroPrefix = "H";
            }

            return rawCommandName.Substring(dotIndex + 1);
        }

        private static string BuildKey(TxtEngineCommandKind kind, string commandName)
        {
            return ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + NormalizeCommandName(commandName);
        }

        private static void RegisterBuiltIns()
        {
            Register(new TxtEngineCommandMetadata(
                M2Share.sBREAK,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nBREAK",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RETURN,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nBREAK",
                0,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sGOTO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nGOTO",
                1,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GOTOLABEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GOTOLABEL",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GOTOLABELEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GOTOLABELEX",
                6,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HCALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HCALL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSET,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSET",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sRESET,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nRESET",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sTAKE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nTAKE",
                2,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sTAKEW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nTAKEW",
                1,
                2,
                "TAKEWEX"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LOOPGOTO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LOOPGOTO",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ENDLOOP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ENDLOOP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WHILE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_WHILE",
                3,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ENDWHILE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ENDWHILE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GROUPMAPMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GROUPMAPMOVE",
                3,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETGROUPCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETGROUPCOUNT",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_EXITGROUP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_EXITGROUP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELETEGROUPMENBER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELETEGROUPMENBER",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATGROUP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATGROUP",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GROUPMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GROUPMOVE",
                1,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVE",
                2,
                3,
                M2Share.sSC_GIVEEX));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEONGROUND,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEONGROUND",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCLOSE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCLOSE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sTIMERECALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nTIMERECALL",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sBREAKTIMERECALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nBREAKTIMERECALL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sMAPMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nMAPMOVE",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sMONGEN,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nMONGEN",
                1,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sMONCLEAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nMONCLEAR",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MISSION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MISSION",
                3,
                3,
                M2Share.sSC_SETMISSION,
                M2Share.sSC_ACTMISSION));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOBPLACE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MOBPLACE",
                1,
                1,
                M2Share.sSC_APPLYMONMISSION));

            Register(new TxtEngineCommandMetadata(
                M2Share.sMOV,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nMOV",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sMOVR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nMOVR",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MONGENP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MONGENP",
                7,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MONGENEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MONGENEX",
                6,
                13));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_APPLYMONEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_APPLYMONEX",
                6,
                13));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALLMOB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALLMOB",
                1,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALLMOBEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALLMOBEX",
                3,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALLMOBEX2,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALLMOBEX2",
                3,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALLSELF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALLSELF",
                3,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALLHUMAN,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALLHUMAN",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALLHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALLHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATEHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATEHERO",
                0,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECTMAPEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECTMAPEFFECT",
                7,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOWEFFECT",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELMAPEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_DELMAPEFFECT",
                10,
                11));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MAPEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_MAPEFFECT",
                10,
                11));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SELFMAPEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SELFMAPEFFECT",
                10,
                10));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RELEASEMAGIC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RELEASEMAGIC",
                4,
                6,
                "RELASESEMAGIC"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RELEASEMAGICEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RELEASEMAGICEX",
                4,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RANGEHARM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RANGEHARM",
                8,
                16));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RANGEHARMEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RANGEHARMEX",
                8,
                18));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FILTERGLOBALMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FILTERGLOBALMSG",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEONITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEONITEM",
                2,
                2,
                "TAKEON",
                "AUTOTAKEONITEM"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPTAKEON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPTAKEON",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPTAKEOFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPTAKEOFF",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPDEALTRY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPDEALTRY",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPUSEBEAD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPUSEBEAD",
                0,
                0,
                "STOPUSEEXPSPIRITBEADS"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPDROPITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPDROPITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPSHOPITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPSHOPITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPBUYUSERITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPBUYUSERITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPAUCTIONBUY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPAUCTIONBUY",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETUSERITEMSETTLED,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETUSERITEMSETTLED",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPSTORAGEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPSTORAGEITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPTELEPORT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPTELEPORT",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FORBIDMYSHOP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FORBIDMYSHOP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPEXITGUILD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPEXITGUILD",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPHUMANJOINGUILD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPHUMANJOINGUILD",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEOFFITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEOFFITEM",
                1,
                2,
                "AUTOTAKEOFFITEM",
                "TAKEEX"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sTHROWITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nTHROWITEM",
                6,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETTHROWITEMFROM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETTHROWITEMFROM",
                6,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM1,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM1",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM2,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM2",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM3,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM3",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM4,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM4",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM5,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM5",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM6,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM6",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM7,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM7",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM8,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM8",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PARAM9,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PARAM9",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATEGROUPFAIL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATEGROUPFAIL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REPAIRALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REPAIRALL",
                0,
                0,
                "ACTREPAIRALL"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKREPAIRALLGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKREPAIRALLGOLD",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GAMEGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GAMEGOLD",
                2,
                2,
                "GAMEDIAMOND"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_AUTOADDGAMEGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_AUTOADDGAMEGOLD",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_AUTOSUBGAMEGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_AUTOSUBGAMEGOLD",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STARTTAKEGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STARTTAKEGOLD",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sOPENYBDEAL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nOPENYBDEAL",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sQUERYYBSELL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nQUERYYBSELL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sQUERYYBDEAL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nQUERYYBDEAL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETAUTOGETEXP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETAUTOGETEXP",
                2,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_AUTOUSEMAGIC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_AUTOUSEMAGIC",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPAUTOUSEMAGIC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPAUTOUSEMAGIC",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPM2MAKEMON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPM2MAKEMON",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_AUTOGOTOXY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_AUTOGOTOXY",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GOTONOW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_GOTONOW",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GOLDCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GOLDCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CALCPERCENT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CALCPERCENT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDCACHENAMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDCACHENAMELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELCACHENAMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELCACHENAMELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARCACHENAMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARCACHENAMELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sADDNAMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nADDNAMELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sADDUSERDATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nADDUSERDATE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELUSERDATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDELUSERDATE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sADDGUILDLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nADDGUILDLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sADDACCOUNTLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nADDACCOUNTLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sADDIPLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nADDIPLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELNAMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDELNAMELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELGUILDLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDELGUILDLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELACCOUNTLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDELACCOUNTLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELIPLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDELIPLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARNAMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARNAMELIST",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDMAXWEIGHT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDMAXWEIGHT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDHUMNEWVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDHUMNEWVALUE",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARHUMGROUPITEMRATES,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARHUMGROUPITEMRATES",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETHUMGROUPITEMRATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETHUMGROUPITEMRATE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETHUMVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETHUMVAR",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETHUMVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETHUMVAR",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETINSURANCECOUNTXX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETINSURANCECOUNTXX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETINSURANCECOUNTXX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETINSURANCECOUNTXX",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMADDBYTE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMADDBYTE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMADDINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMADDINT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMADDTEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMADDTEXT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMADDBYTE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMADDBYTE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMADDINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMADDINT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMADDTEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMADDTEXT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ITEMADDSTONE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ITEMADDSTONE",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ITEMDELSTONE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ITEMDELSTONE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ITEMOFFSTONE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ITEMOFFSTONE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMADDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMADDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMFIELDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDBITEMFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDBITEMFIELDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDBIDXITEMFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDBIDXITEMFIELDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETALLDBITEMFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETALLDBITEMFIELDVALUE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMREMAININGTIME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMREMAININGTIME",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMTRAININGCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMTRAININGCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMAGICINFO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMAGICINFO",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDBMAGICIDFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDBMAGICIDFIELDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDBMAGICFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDBMAGICFIELDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDBMONSTERFIELDVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDBMONSTERFIELDVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETNODROPITEMCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETNODROPITEMCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNODROPITEMCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNODROPITEMCOUNT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETPLAYINFO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETPLAYINFO",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSKILLCD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSKILLCD",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSKILLPOWER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSKILLPOWER",
                9,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSKILLDECCD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSKILLDECCD",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSKILLDECCD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSKILLDECCD",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSKILLPOWER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSKILLPOWER",
                9,
                10));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSKILL58ATTACKCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSKILL58ATTACKCOUNT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETMAGICEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETMAGICEFFECT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETUSERNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETUSERNAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETPOSENAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETPOSENAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETOPPOSITEHUMNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETPOSENAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETUSERITEMNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETUSERITEMNAME",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETBAGITEMCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETBAGITEMCOUNT",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELBOXITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELBOXITEM",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEBOXITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEBOXITEM",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RETURNBOXITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RETURNBOXITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETUPGRADEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETUPGRADEITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETUPGRADEFAIL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETUPGRADEFAIL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPWEAPONBROKEN,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPWEAPONBROKEN",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPWEAPONCURSE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPWEAPONCURSE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEBOXITEMEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEBOXITEMEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UNALLOWITEMINTOBOX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UNALLOWITEMINTOBOX",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEFULLBEAD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEFULLBEAD",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEFULLBEAD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEFULLBEAD",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEONITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEONITEM",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVESTATEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVESTATEITEM",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEFOUNDRYITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEFOUNDRYITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GMEXECUTE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GMEXECUTE",
                1,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MOB",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWFOUNDRYITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOWFOUNDRYITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLICKNPC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLICKNPC",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLICKNPCLOCAL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLICKNPCLOCAL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDTOLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDTOLIST",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETLISTVARCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETLISTVARCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETLISTVARINDEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETLISTVARINDEX",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDICTKEYCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDICTKEYCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDICTMAXVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDICTMAXVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDICTMINVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDICTMINVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETDICTITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETDICTITEMS",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FINDNPCPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FINDNPCPOINT",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETFENGHAOREMAININGTIME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETFENGHAOREMAININGTIME",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GIVEFENGHAO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GIVEFENGHAO",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECYCFENGHAO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECYCFENGHAO",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_EXTRACTLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_EXTRACTLIST",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKVARINLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKVARINLIST",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKLISTALLDIGIT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKLISTALLDIGIT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSHOPSTALLSTATUS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSHOPSTALLSTATUS",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMYSHOP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMYSHOP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSHOPNAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSHOPNAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISDUMMY,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISDUMMY",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSELFRANKNO,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSELFRANKNO",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETRANKLEVELBYNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETRANKLEVELBYNAME",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETRANKLEVELBYNO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETRANKLEVELBYNO",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETRANKNAMEBYNO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETRANKNAMEBYNO",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETRANKNOBYNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETRANKNOBYNAME",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKDICTALLDIGIT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKDICTALLDIGIT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKFENGHAO,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKFENGHAO",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSCRIPTPARAM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSCRIPTPARAM",
                1,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKFULLBEAD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKFULLBEAD",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKINDICT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKINDICT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKTRANPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKTRANPOINT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSKILL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSKILL",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_INSERTTOLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_INSERTTOLIST",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REMOVELISTBYINDEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REMOVELISTBYINDEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REMOVELISTBYCONTENT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REMOVELISTBYCONTENT",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REPLACELISTBYCONTENT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REPLACELISTBYCONTENT",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REPLACELISTBYINDEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REPLACELISTBYINDEX",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REVERSELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REVERSELIST",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SORTLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SORTLIST",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETLISTMAXVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETLISTMAXVAR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETLISTMINVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETLISTMINVAR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BAGITEMTOSTORAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_BAGITEMTOSTORAGE",
                1,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BAGITEMTOSTORAGEIDX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_BAGITEMTOSTORAGEIDX",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BAGITEMTOSTORAGEMAKEINDEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_BAGITEMTOSTORAGEMAKEINDEX",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BAGITEMTOSTORAGEMAKEINDX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_BAGITEMTOSTORAGEMAKEINDX",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARSTORAGEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARSTORAGEITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSTORAGEITEMCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSTORAGEITEMCOUNT",
                4,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETITEMCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETITEMCOUNT",
                3,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELSTORAGEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELSTORAGEITEM",
                3,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMAPMONCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMAPMONCOUNT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAPMONINFO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAPMONINFO",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARMAPMON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARMAPMON",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILLMAPMON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILLMAPMON",
                6,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RANDOMKILLMON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RANDOMKILLMON",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMAPHUMANCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMAPHUMANCOUNT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMAPHUMCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMAPHUMCOUNT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CANCELHEROFORCEPEACEMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CANCELHEROFORCEPEACEMODE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEAPPR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEAPPR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEDAMAGEVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEDAMAGEVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHEROLOYAL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHEROLOYAL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETANGRYVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETANGRYVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DECADDANGRYVALUETIME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DECADDANGRYVALUETIME",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGETRANPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGETRANPOINT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SKILLLEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SKILLLEVEL",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UPDATEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UPDATEITEM",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LOCKUPDATEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LOCKUPDATEITEM",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HUMANDROPUSEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HUMANDROPUSEITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HIDEMODEEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HIDEMODEEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BONUSPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_BONUSPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_USEBONUSPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_USEBONUSPOINT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RESTBONUSPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RESTBONUSPOINT",
                0,
                0,
                M2Share.sSC_TAKEBONUS));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RENEWLEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RENEWLEVEL",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RESTRENEWLEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RESTRENEWLEVEL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_AUTOTAKEONITEMEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_AUTOTAKEONITEMEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEBMZ,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEBMZ",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEDRESSEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEDRESSEFFECT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEGENDER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEGENDER",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEGUILDMASTER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEGUILDMASTER",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHEARMSGCOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHEARMSGCOLOR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHUMABILITY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHUMABILITY",
                3,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHUMABILITYEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHUMABILITYEX",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHUMABILITYPERCENTAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHUMABILITYPERCENTAGE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LOCKUPDATEABIL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LOCKUPDATEABIL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UPDATEABIL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UPDATEABIL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHUMGROUPITEMRATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHUMGROUPITEMRATE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEMONABILITY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEMONABILITY",
                6,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALCMONABILITY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALCMONABILITY",
                2,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEMAPMONAPPR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEMAPMONAPPR",
                7,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_EXITNATION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_EXITNATION",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_JOINNATION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_JOINNATION",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNATIONKING,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNATIONKING",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNATIONNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNATIONNAME",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNATIONVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNATIONVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_NATIONSWAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_NATIONSWAR",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEITEMDURA,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEITEMDURA",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEITEMINDEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEITEMINDEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WRITEWEAPONNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_WRITEWEAPONNAME",
                1,
                9,
                "CHANGEITEMNAME"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEJOB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEJOB",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGELEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGELEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETMEMBERLEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETMEMBERLEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETMEMBERTYPE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETMEMBERTYPE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEMODE",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEMODEEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Partial,
                "M2Share.nSC_CHANGEMODEEX",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGENAMECOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGENAMECOLOR",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEPERMISSION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEPERMISSION",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEPKPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEPKPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESLAVEABILITY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESLAVEABILITY",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESLAVEABILITYEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESLAVEABILITYEX",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECALCSLAVEABILITY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECALCSLAVEABILITY",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESLAVEAPPR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESLAVEAPPR",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESLAVELEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESLAVELEVEL",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESPEED,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESPEED",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESLAVENAMECOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESLAVENAMECOLOR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSLAVEPOSITION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSLAVEPOSITION",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETUPGRADECOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETUPGRADECOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PASTEMAP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PASTEMAP",
                1,
                2,
                "CHANGEMAPDESC"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHEROJOB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHEROJOB",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHEROLEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHEROLEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEHEROPKPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEHEROPKPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELETEHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELETEHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ASSESSMENTHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ASSESSMENTHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SAVEHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SAVEHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEHERO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEHERO",
                0,
                0,
                M2Share.sSC_HEROLOGINOUT));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENHEROAUTOPRACTICE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENHEROAUTOPRACTICE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPHEROAUTOPRACTICE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPHEROAUTOPRACTICE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEPOSW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEPOSW",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GAMEPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GAMEPOINT",
                2,
                2,
                "GAMEGIRD",
                "GAMEGOLDEX"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGERECOMMENDGAMEGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CHANGERECOMMENDGAMEGOLD",
                1,
                9,
                "CHANGEHUMCREDITEX",
                "GAMEGLORY",
                "CHANGENATIONCREDIT"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETMAPMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_SETMAPMODE",
                2,
                9,
                "SETMAPMODE"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GUILDMEMBERMAXLIMIT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_GUILDMEMBERMAXLIMIT",
                2,
                3,
                "CHANGEGUILDMEMBERMAXLIMITCOUNT",
                "ADDGUILDMEMBERCOUNT"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BUILDGUILD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_BUILDGUILD",
                2,
                2,
                "ADDGUILD"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GUILDWAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GUILDWAR",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                "ADDTOCASTLEWARLIST",
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PROPOSECASTLEWAR",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                "ADDATTACKSABUKALL",
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PROPOSECASTLEWAR",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKECASTLEGOLD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKECASTLEGOLD",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGERANGEMONPOS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CHANGERANGEMONPOS",
                6,
                6,
                "MOVEMONTOPOS"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BINDBAGITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_BINDBAGITEM",
                2,
                2,
                "SETITEMBIND"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CHANGEITEMS",
                2,
                2,
                "CHANGEITEMNAMECOLOR"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEITEMVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CHANGEITEMVALUE",
                4,
                4,
                "CHANGEITEMADDVALUE"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNEWITEMVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNEWITEMVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCUSTOMITEMVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCUSTOMITEMVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCUSTOMITEMABIL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCUSTOMITEMABIL",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCUSTOMITEMPROGRESSBAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCUSTOMITEMPROGRESSBAR",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCUSTOMITEMPROGRESSBARVALUE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCUSTOMITEMPROGRESSBARVALUE",
                5,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCUSTOMITEMTEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCUSTOMITEMTEXT",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCUSTOMITEMTEXTCOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCUSTOMITEMTEXTCOLOR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNEWITEMVALUEEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNEWITEMVALUEEX",
                5,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMSTATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMSTATE",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMEFFECT",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMWINDOWEFFECTINDEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMWINDOWEFFECTINDEX",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEITEMLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEITEMLIST",
                8,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEBAGITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEBAGITEM",
                8,
                11));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEBAGITEMCOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEBAGITEMCOLOR",
                8,
                10));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEBAGITEMEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEBAGITEMEX",
                8,
                11));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMLOOKS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMLOOKS",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMSHAPE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMSHAPE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETMINIMAPRANGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETMINIMAPRANGE",
                8,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNEXTDAMAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNEXTDAMAGE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETIGNORETARGETDEFENSE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETIGNORETARGETDEFENSE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSUCKDAMAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSUCKDAMAGE",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STRUCKDAMAGEABSORB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STRUCKDAMAGEABSORB",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSPACEMOTAEBO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSPACEMOTAEBO",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETHEROSUCKDAMAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETHEROSUCKDAMAGE",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEATTATCKMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEATTATCKMODE",
                1,
                1,
                "CHANGEATTACKMODE"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETHUMATTACKMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEATTATCKMODE",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_NOSWITCHATTACKMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_NOSWITCHATTACKMODE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETREBORN,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETREBORN",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMSLIGHT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMSLIGHT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETITEMSLIGHTEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETITEMSLIGHTEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEUSEITEMSTARSLEVEL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEUSEITEMSTARSLEVEL",
                3,
                3,
                M2Share.sSC_CHANGEITEMUPGRADECOUNT));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEITEMTRAININGCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEITEMTRAININGCOUNT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ACTVARLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_ACTVARLIST",
                3,
                5,
                "SORTVARTOLIST"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SORTHUMVARTOLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SORTHUMVARTOLIST",
                3,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SORTHUMVARTOLISTEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SORTHUMVARTOLISTEX",
                5,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sGETDUMMYNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nGETDUMMYNAME",
                1,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETDUMMYCONFIGFILENAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETDUMMYCONFIGFILENAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LOADDUMMYCONFIGFILE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LOADDUMMYCONFIGFILE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETDUMMYPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETDUMMYPICKITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETDUMMYPICKITEMFILE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETDUMMYPICKITEMFILE",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETDUMMYHERONAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETDUMMYHERONAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DUMMYSTART,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DUMMYSTART",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DUMMYSTOP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DUMMYSTOP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SENDCOLORMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_SENDCOLORMSG",
                3,
                9,
                "GUILDNOTICEMSG"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SENDNEWLINEMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SENDNEWLINEMSG",
                8,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SENDCLIENTTITLEMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SENDCLIENTTITLEMSG",
                1,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SENDTOPCHATBOARDMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SENDTOPCHATBOARDMSG",
                5,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SENDMOVEHINTMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SENDMOVEHINTMSG",
                5,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PREVIEWMONDROPITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_PREVIEWMONDROPITEM",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PREVIEWMONDROPITEMREFRESH,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_PREVIEWMONDROPITEMREFRESH",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWCUSTOMBUTTON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOWCUSTOMBUTTON",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDNUMBERBUTTON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_ADDNUMBERBUTTON",
                8,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELNUMBERBUTTON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_DELNUMBERBUTTON",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDBUTTON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDBUTTON",
                8,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELBUTTON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELBUTTON",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWPHANTOM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SHOWPHANTOM",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MAPTOGGLE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_MAPTOGGLE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDARRBUTTON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDARRBUTTON",
                9,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCLIENTBUFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCLIENTBUFF",
                7,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSECLIENTBUFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSECLIENTBUFF",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWCLIENTBUFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOWCLIENTBUFF",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETARRBUFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETARRBUFF",
                9,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSEARRBUFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSEARRBUFF",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWARRBUFF,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOWARRBUFF",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEBODYSIZE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_CHANGEBODYSIZE",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEGAMEPETBODYSIZE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_CHANGEGAMEPETBODYSIZE",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEMAPMONBODYSIZE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_CHANGEMAPMONBODYSIZE",
                6,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESLAVEBODYSIZE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_CHANGESLAVEBODYSIZE",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETTEMPDBMODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SETTEMPDBMODE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSHADOWSHOW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SETSHADOWSHOW",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SENDMOVEMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SENDMOVEMSG",
                6,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SUPERMOVEMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SUPERMOVEMSG",
                7,
                64));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETTARGET,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETTARGET",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETCURRTARGET,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETCURRTARGET",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DOTAUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DOTAUNT",
                2,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSENDMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSENDMSG",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HAIRSTYLE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HAIRSTYLE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HAIRCOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HAIRCOLOR",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETBODYCOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETBODYCOLOR",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETMONCOLOR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETMONCOLOR",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETNPCIMAGETIME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETNPCIMAGETIME",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HUMANHP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HUMANHP",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDHPPER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDHPPER",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDHPPEREX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDHPPEREX",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PROTECTHP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PROTECTHP",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HUMANMP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HUMANMP",
                2,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDMPPER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDMPPER",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDMPPEREX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDMPPEREX",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KICK,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KICK",
                0,
                1,
                M2Share.sSC_EXITGAME));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KICKALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KICKALL",
                0,
                0,
                M2Share.sSC_KICKALLPLAY));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KICKOFFLINE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KICKOFFLINE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETOFFLINEPLAY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETOFFLINEPLAY",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OFFLINEPLAY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OFFLINEPLAY",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OffLine,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OffLine",
                0,
                3,
                "OFFLINEPLAYEX"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILL",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILLSLAVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILLSLAVE",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILLCALLMOB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILLCALLMOB",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETCALLMOB,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETCALLMOB",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILLMONEXPRATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILLMONEXPRATE",
                1,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILLMONBURSTRATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILLMONBURSTRATE",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LOADMONITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LOADMONITEMS",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RESETMONITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RESETMONITEMS",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RESETALLMONITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RESETALLMONITEMS",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HIGHLEVELKILLMONFIXEXP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HIGHLEVELKILLMONFIXEXP",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_POWERRATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_POWERRATE",
                2,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETBLASTHITRATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETBLASTHITRATE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETGUILDMASTER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETGUILDMASTER",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENHOMEPAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENHOMEPAGE",
                1,
                9,
                M2Share.sSC_OPENURL,
                M2Share.sSC_OPENWEBSITE));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WEBBROWSER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_WEBBROWSER",
                1,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WEBBROWSERTEST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_WEBBROWSERTEST",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GUIDE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_GUIDE",
                4,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENLASTSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENLASTSKILL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_READSKILLNG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_READSKILLNG",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENGAMESHOP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENGAMESHOP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PLAYSOUND,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PLAYSOUND",
                1,
                4,
                M2Share.sSC_PLAYMP3,
                M2Share.sSC_PLAYMUSIC,
                M2Share.sSC_PLAYMUSICEX));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENUSERMARKET,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENUSERMARKET",
                0,
                1,
                "OPENSHOPDLG",
                "OPENSNDASHOPDLG",
                "OPENUSERSHOP",
                "OPENGAMESHOPDLG"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATEMYSHOP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATEMYSHOP",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOPSTALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOPSTALL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HEROM2ADDUSERITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HEROM2ADDUSERITEM",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HEROM2DELUSERITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HEROM2DELUSERITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HEROM2STARTSHOPSTALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HEROM2STARTSHOPSTALL",
                0,
                -1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HEROM2STOPSHOPSTALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HEROM2STOPSHOPSTALL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PLAYEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_PLAYEFFECT",
                5,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARPLAYEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_CLEARPLAYEFFECT",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPPLAYEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_STOPPLAYEFFECT",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SCREENEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_SCREENEFFECT",
                9,
                10));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARSCREENEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_CLEARSCREENEFFECT",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPSCREENEFFECT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_STOPSCREENEFFECT",
                9,
                10));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PLAYSOUNDEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PLAYSOUNDEXT",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPSOUND,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPSOUND",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SCENESHAKE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SCENESHAKE",
                1,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETCHALLENGEBAKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETCHALLENGEBAKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHALLENGMAPMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHALLENGMAPMOVE",
                3,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAGMAPINFO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAGMAPINFO",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAGMAPMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAGMAPMOVE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PRINTUSETIME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PRINTUSETIME",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LINKPICKUPITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LINKPICKUPITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FORCEPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FORCEPICKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENAUTOPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENAUTOPICKITEM",
                2,
                8));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSEAUTOPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSEAUTOPICKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENAUTOUSEPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENAUTOUSEPICKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSEAUTOUSEPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSEAUTOUSEPICKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ENABLEUSECLIENTPICKITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.NoOpCompatible,
                "M2Share.nSC_ENABLEUSECLIENTPICKITEMS",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_NOAUTORANGEPICKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_NOAUTORANGEPICKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LINKGIVEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LINKGIVEITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARLINKITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARLINKITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_VAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_VAR",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_LOADVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_LOADVAR",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SAVEVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SAVEVAR",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sMAP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nMAP",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sEXCHANGEMAP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nEXCHANGEMAP",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GOHOME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GOHOME",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MESSAGEBOX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MESSAGEBOX",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOBFIREBURN,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MOBFIREBURN",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_AURAEPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_AURAEPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_BUILDPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_BUILDPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREDITPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREDITPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STABILITYPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STABILITYPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FLOURISHPOINT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FLOURISHPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENBIGDIALOGBOX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENBIGDIALOGBOX",
                2,
                10,
                "OPENMERCHANTBIGDLG"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSEBIGDIALOGBOX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSEBIGDIALOGBOX",
                0,
                0,
                "CLOSEMERCHANTBIGDLG"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELMARRY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELMARRY",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELMASTER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELMASTER",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMASTERCOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMASTERCOUNT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMASTERLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMASTERLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MARRY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MARRY",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MASTER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MASTER",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UNMARRY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UNMARRY",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UNMASTER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UNMASTER",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENUPGRADEDLG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENUPGRADEDLG",
                0,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENUPGRADEDIALOG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENUPGRADEDLG",
                0,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENITEMBOXEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENITEMBOXEX",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENHUMDLG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENHUMDLG",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENHERODLG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENHERODLG",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENBOOKS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENBOOKS",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENDRAGONBOX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENDRAGONBOX",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENMISSIONDLG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENMISSIONDLG",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REFRESHMISSPAGE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REFRESHMISSPAGE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENDLG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENDLG",
                0,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENPLAYDRINK,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENPLAYDRINK",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PLAYDRINKMSG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PLAYDRINKMSG",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSEDRINK,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSEDRINK",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SHOWGODBLESS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SHOWGODBLESS",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_OPENGODBLESS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_OPENGODBLESS",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLOSEGODBLESS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLOSEGODBLESS",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSNDACASKET,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSNDACASKET",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CANMOVEECTYPE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CANMOVEECTYPE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATEECTYPE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATEECTYPE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOVEECTYPE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MOVEECTYPE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOVEGROUPECTYPE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MOVEGROUPECTYPE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOBECTYPEMON,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MOBECTYPEMON",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RECLAIMITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RECLAIMITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEDLGITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEDLGITEM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UPGRADEDLGITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UPGRADEDLGITEM",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_UPGRADEITEMSEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_UPGRADEITEMSEX",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARSTONEUPGRADE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARSTONEUPGRADE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MOVETOGMEMAP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_MOVETOGMEMAP",
                1,
                4,
                "MOVEMAPPLAY"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GUILDMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GUILDMOVE",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GUILDMAPMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GUILDMAPMOVE",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDMAPGATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDMAPGATE",
                8,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELMAPGATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELMAPGATE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMAPGATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMAPGATE",
                7,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDPATH,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_ADDPATH",
                4,
                4,
                "ADDMAPROUTE"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARPATH,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CLEARPATH",
                1,
                1,
                "DELMAPROUTE"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETMAPROUTEINFO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETMAPROUTEINFO",
                5,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_COPYFILE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_COPYFILE",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELTEXTLISTLINE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELTEXTLISTLINE",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDTEXTLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDTEXTLIST",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELTEXTLIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELTEXTLIST",
                2,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDTEXTLISTEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDTEXTLISTEX",
                3,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATEFILE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATEFILE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FORCEDIRECTORIES,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FORCEDIRECTORIES",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETTEXTLINECOUNT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETTEXTLINECOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_INSERTLINE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_INSERTLINE",
                3,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETCACHERANDOMTEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETCACHERANDOMTEXT",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETRANDOMTEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETRANDOMTEXT",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETLISTSTRING,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETLISTSTRING",
                3,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSTRINGPOS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSTRINGPOS",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WRITELINE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_WRITELINE",
                3,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTSPLIT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTSPLIT",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_EXTRACTSTRINGEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_EXTRACTSTRINGEX",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_EXTRACTSTRING,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_EXTRACTSTRING",
                3,
                10));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_RANDOMSPLIT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_RANDOMSPLIT",
                3,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTLENGTH,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTLENGTH",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTREPLACE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTREPLACE",
                4,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTLENGTHW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTLENGTHW",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTPOS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTPOS",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTPOSW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTPOSW",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTCOPY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTCOPY",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TEXTCOPYW,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TEXTCOPYW",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETINTERVAL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETINTERVAL",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSTRINGPOSEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSTRINGPOSEX",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CACHEGETSTRINGPOSEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CACHEGETSTRINGPOSEX",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_EXCHANGELINETEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_EXCHANGELINETEXT",
                5,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CACHEEXCHANGELINETEXT,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CACHEEXCHANGELINETEXT",
                5,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELCONFIGFILEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELCONFIGFILEITEM",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELCONFIGFILESECTION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELCONFIGFILESECTION",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_READCONFIGFILEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_READCONFIGFILEITEM",
                4,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WRITECONFIGFILEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_WRITECONFIGFILEITEM",
                4,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_READCACHECONFIGFILEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_READCACHECONFIGFILEITEM",
                4,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_WRITECACHECONFIGFILEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_WRITECACHECONFIGFILEITEM",
                4,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELCACHECONFIGFILEITEM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELCACHECONFIGFILEITEM",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELCACHECONFIGFILESECTION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELCACHECONFIGFILESECTION",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_REALIVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_REALIVE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETONTIMER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETONTIMER",
                2,
                3,
                "SETSCTIMER"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETOFFTIMER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETOFFTIMER",
                1,
                1,
                "KILLSCTIMER"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETONTIMEREX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETONTIMEREX",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETOFFTIMEREX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETOFFTIMEREX",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETRANDOMNO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETRANDOMNO",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_QUERYBAGITEMS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_QUERYBAGITEMS",
                0,
                0,
                M2Share.sSC_REFRESHBAG));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_QUERYUSERSTATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_QUERYUSERSTATE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_QUERYUSERSTATEEX,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_QUERYUSERSTATEEX",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_STOPQUERYUSERSTATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_STOPQUERYUSERSTATE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_THROUGHHUM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_THROUGHHUM",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_VERIFYCODE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_VERIFYCODE",
                1,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSTRINGBLANK,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSTRINGBLANK",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARVAR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARVARP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARVARP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sADDBATCH,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nADDBATCH",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sBATCHDELAY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nBATCHDELAY",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sBATCHMOVE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nBATCHMOVE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sPLAYDICE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nPLAYDICE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDFUNITEMDURA,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDFUNITEMDURA",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDGUILDMEMBER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDGUILDMEMBER",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELGUILDMEMBER,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELGUILDMEMBER",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELNPC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELNPC",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CREATENPC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CREATENPC",
                6,
                7));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDNAMEDATELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDNAMEDATELIST",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDNAMEDATETIMELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDNAMEDATETIMELIST",
                1,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELNAMEDATELIST,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELNAMEDATELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ADDSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ADDSKILL",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARSKILL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELNOJOBSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELNOJOBSKILL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DELSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELSKILL",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CONVERTSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CONVERTSKILL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSKILLKEY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSKILLKEY",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSKILLKEY,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSKILLKEY",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARHEROALLSKILL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARHEROALLSKILL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARSKILLCD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARSKILLCD",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELAYCALL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DELAYGOTO",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDELAYGOTO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDELAYGOTO",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCLEARDELAYGOTO,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCLEARDELAYGOTO",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARPASSWORD,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARPASSWORD",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CLEARITEMMAP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CLEARITEMMAP",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sINC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nINC",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDEC,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDEC",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSUM,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSUM",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DIV,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DIV",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MUL,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MUL",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CALCVAR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CALCVAR",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FORMULATION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FORMULATION",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKVAR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKVAR",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sDAYTIME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nDAYTIME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKBAGGAGE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKBAGGAGE",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKDURAEVA,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKDURAEVA",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKHUM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKHUM",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGEEXP,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGEEXP",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGENEWSTATUS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CHANGENEWSTATUS",
                3,
                5,
                "MAKEPOSION",
                "MAKEPOISON"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHANGESTATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHANGESTATE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TESTSTATUS,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TESTSTATUS",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DETOXIFCATION,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DETOXIFCATION",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_READRANDOMSTR,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_READRANDOMSTR",
                2,
                4,
                "READRANDOMLINE",
                "GETRANDOMLINETEXT"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSHOPITEMPRICERATE,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSHOPITEMPRICERATE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETRANKLEVELNAME,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETRANKLEVELNAME",
                1,
                9));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSCRIPTFLAG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSCRIPTFLAG",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_SETSENDMSGFLAG,
                TxtEngineCommandKind.Execution,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_SETSENDMSGFLAG",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGAMEGOLD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.AliasOnly,
                "M2Share.nSC_CHECKGAMEGOLD",
                1,
                7,
                "CHECKGAMEDIAMOND"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGAMEPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKGAMEPOINT",
                1,
                7,
                "CHECKGAMEGIRD",
                "CHECKGAMEGOLDEX"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGAMEGLORY,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKGAMEGLORY",
                1,
                7,
                M2Share.sSC_CHECKNATIONCREDIT,
                M2Share.sSC_CHECKHUMCREDITEX));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNATION,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNATION",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNATIONHUMCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNATIONHUMCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNATIONNAMEEXISTS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNATIONNAMEEXISTS",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISNATIONKING,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISNATIONKING",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGUILDLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKGUILDLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSTOPM2MAKEMON,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSTOPM2MAKEMON",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECK,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECK",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKGOLD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKGOLD",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKJOB,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKJOB",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sGENDER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nGENDER",
                1,
                1));
            RegisterAlias(new TxtEngineCommandAlias(
                "GENDERMAN",
                M2Share.sGENDER,
                TxtEngineCommandKind.Condition,
                "legacy gender man shorthand"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKITEM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKITEM",
                2,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMS",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBAGITEMS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBAGITEMS",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CACHECHECKBAGITEMS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CACHECHECKBAGITEMS",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBAGITEMCOUNTEX,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBAGITEMCOUNTEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBOXITEMCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBOXITEMCOUNT",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCLIENTHEIGHT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCLIENTHEIGHT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCLIENTWIDTH,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCLIENTWIDTH",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKDEARONLINE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKDEARONLINE",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKDEARONMAP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKDEARONMAP",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKITEMW,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKITEMW",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMWLOOKS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMWLOOKS",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMADDVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMADDVALUE",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMFLUTEINDEXHASSTONE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMFLUTEINDEXHASSTONE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMADDVALUEEX,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMADDVALUEEX",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNEWITEMVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNEWITEMVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCUSTOMITEMVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCUSTOMITEMVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETCUSTOMITEMVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETCUSTOMITEMVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCUSTOMITEMPROGRESSBARVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCUSTOMITEMPROGRESSBARVALUE",
                5,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETCUSTOMITEMPROGRESSBARVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETCUSTOMITEMPROGRESSBARVALUE",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETNEWITEMVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETNEWITEMVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKUSEITEM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKUSEITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMBIND,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMBIND",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMSTATE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMSTATE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMNAMECOLOR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMNAMECOLOR",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMTYPE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMTYPE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMDURA,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKITEMDURA",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSCHECKKILLMOBNAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSCHECKKILLMOBNAME",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKKILLSLAVENAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKKILLSLAVENAME",
                0,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSTATIONTIME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSTATIONTIME",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMINE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMINE",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_TAKEMINE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_TAKEMINE",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKDC,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKDC",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMC,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMC",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSC,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSC",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHP",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHPPER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHPPER",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMP",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMPPER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMPPER",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKEXP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKEXP",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCURRTARGETRACE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCURRTARGETRACE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHITMONNAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHITMONNAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNAMEIPLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNAMEIPLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKACCOUNTIPLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKACCOUNTIPLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNAMELISTPOSITION,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNAMELISTPOSITION",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNAMEDATETIMELIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNAMEDATETIMELIST",
                2,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKUSERDATE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKUSERDATE",
                3,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKOFGUILD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKOFGUILD",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKONLINE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKONLINE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ONLINELONGMIN,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ONLINELONGMIN",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKLEVEL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKLEVEL",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKLEVELEX,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKLEVELEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPAYMENT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPAYMENT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKPKPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKPKPOINT",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPKPOINTEX,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPKPOINTEX",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEDIR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEDIR",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEACTOR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEACTOR",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMARRY,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMARRY",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEMARRY,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEMARRY",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HAVEMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HAVEMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEISMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEISMASTER",
                0,
                0,
                M2Share.sSC_POSEHAVEPRENTICE));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_POSEHAVEMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_POSEHAVEMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_PRINTUSETIME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_PRINTUSETIME",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEISPRENTICE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEISPRENTICE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSELEVEL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSELEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMEMBERLEVEL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMEMBERLEVEL",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMEMBERTYPE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMEMBERTYPE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKAURAEPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKAURAEPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBUILDPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBUILDPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCREDITPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCREDITPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKFLOURISHPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKFLOURISHPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSTABILITYPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSTABILITYPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGUILDMEMBERCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKGUILDMEMBERCOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGUILDMEMBERMAXLIMIT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKGUILDMEMBERMAXLIMIT",
                2,
                3,
                M2Share.sSC_CHECKGUILDMEMBERMAXLIMITCOUNT));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKISMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKISMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKISPRENTICE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKISPRENTICE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMASTERONLINE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMASTERONLINE",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMASTERONMAP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMASTERONMAP",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKOPENLASTSKILL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKOPENLASTSKILL",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKREADSKILLNG,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKREADSKILLNG",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKNUMOFKICK,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKNUMOFKICK",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKGROUPCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKGROUPCOUNT",
                2,
                2,
                M2Share.sSC_CHECKGROUPMEMBERCOUNT));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKINMAPRANGE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKINMAPRANGE",
                4,
                4,
                M2Share.sSC_CHECKHUMINRANGE));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKINMINIMAP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKINMINIMAP",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKNAMELIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKNAMELIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKACCOUNTLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKACCOUNTLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKATTACKMODE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKATTACKMODE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBAGSIZE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBAGSIZE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKBBCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKBBCOUNT",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSLAVECOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSLAVECOUNT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSLAVENAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSLAVENAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKIPLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKIPLIST",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAPHUMANCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAPHUMANCOUNT",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKRANGEHUMCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKRANGEHUMCOUNT",
                6,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISSAMEGUILDONMAP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISSAMEGUILDONMAP",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MAPHUMISSAMEGUILD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MAPHUMISSAMEGUILD",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBATTLESTATUS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBATTLESTATUS",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSELFSTATUS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSELFSTATUS",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSHIELDSTATEOPEN,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSHIELDSTATEOPEN",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSLAVEINRANGE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSLAVEINRANGE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSTATEVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSTATEVALUE",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSUCKDAMAGE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSUCKDAMAGE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROSUCKDAMAGE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROSUCKDAMAGE",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKUPGRADEITEMNAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKUPGRADEITEMNAME",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_FINDMONPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_FINDMONPOINT",
                4,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETGUILDMEMBERCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETGUILDMEMBERCOUNT",
                1,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAPMONCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAPMONCOUNT",
                3,
                4));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAPSAMEMONCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAPSAMEMONCOUNT",
                4,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKRANGEMONCOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKRANGEMONCOUNT",
                6,
                8,
                "CHECKRANGEMONCOUNTEX"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKRECALL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKRECALL",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKRENEWLEVEL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKRENEWLEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSLAVELEVEL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSLAVELEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKTAKEONITEM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKTAKEONITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKTAKEOFFITEM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKTAKEOFFITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_COMPARETEXT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_COMPARETEXT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_MONTHOFYEAR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_MONTHOFYEAR",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_DAYOFMONTH,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_DAYOFMONTH",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sCHECKMONMAP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nCHECKMONMAP",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAPMOVE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAPMOVE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAPNAME,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAPNAME",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKISONMAP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKISONMAP",
                1,
                1,
                M2Share.sSC_ISONMAP));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKINSAFEZONE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKINSAFEZONE",
                0,
                0,
                M2Share.sSC_INSAFEZONE));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISOFFLINEMODE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISOFFLINEMODE",
                0,
                0,
                M2Share.sSC_CHECKOFFLINE));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISDUPMODE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISDUPMODE",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISADMIN,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISADMIN",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISGROUPMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISGROUPMASTER",
                0,
                0,
                M2Share.sSC_CHECKGROUPLEADER));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISHIGH,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISHIGH",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISNEWHUMAN,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISNEWHUMAN",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_HASGUILD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_HASGUILD",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISGUILDMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISGUILDMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCASTLEMASTER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCASTLEMASTER",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISCASTLEGUILD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISCASTLEGUILD",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CASTLECHANGEDAY,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CASTLECHANGEDAY",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CASTLEWARDAY,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CASTLEWARDAY",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCASTLEGOLD,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCASTLEGOLD",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCASTLEDOOR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCASTLEDOOR",
                0,
                1,
                M2Share.sSC_CHECKCASTLEDOOROPEN));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_INCASTLEWARAREA,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_INCASTLEWARAREA",
                0,
                1,
                M2Share.sSC_CHECKCASTLEWARAREA,
                M2Share.sSC_CHECKINWARAREA));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHUMBAG,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHUMBAG",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKMAGIC,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKMAGIC",
                1,
                1,
                M2Share.sSC_CHECKMAGICNAME));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKRIDING,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKRIDING",
                0,
                0,
                M2Share.sSC_CHECKONHORSE));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKLUCKPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKLUCKPOINT",
                1,
                2,
                M2Share.sSC_CHECKLUCKPOINTY));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKTEXTLENGTH,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKTEXTLENGTH",
                3,
                3,
                M2Share.sSC_CHECKSTRINGLENGTH));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKBONUSPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKBONUSPOINT",
                2,
                2,
                M2Share.sSC_CHECKBONUS));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROGROUP,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROGROUP",
                0,
                1,
                M2Share.sSC_CHECKHAVEHERO,
                M2Share.sSC_HAVEHERO,
                M2Share.sSC_HAVHERO));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROLOYAL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROLOYAL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKANGRYVALUE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKANGRYVALUE",
                3,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROONLINE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROONLINE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKSHOWGODBLESS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKSHOWGODBLESS",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKOPENGODBLESS,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKOPENGODBLESS",
                1,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROPKPOINT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROPKPOINT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROJOB,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROJOB",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROLEVEL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROLEVEL",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKASSESSHERO,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKASSESSHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKDEPUTYHERO,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKDEPUTYHERO",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKHEROAUTOPRACTICE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKHEROAUTOPRACTICE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCURRTARGETSLAVE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCURRTARGETSLAVE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKFOUNDRYITEM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKFOUNDRYITEM",
                1,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKRANDOMNO,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKRANDOMNO",
                0,
                1));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_KILLBYHUM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_KILLBYHUM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKKILLBYHUM,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKKILLBYHUM",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CANVERIFYCODE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CANVERIFYCODE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKVERIFYCODE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKVERIFYCODE",
                0,
                0));

            Register(new TxtEngineCommandMetadata(
                M2Share.sEQUAL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nEQUAL",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sLARGE,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nLARGE",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSMALL,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSMALL",
                2,
                3));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCONTAINSTEXT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCONTAINSTEXT",
                2,
                2));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKCONTAINSTEXTLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKCONTAINSTEXTLIST",
                2,
                2,
                "CHECKCACHECONTAINSTEXTLIST"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKTEXTLIST,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKTEXTLIST",
                2,
                5));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_GETSTRINGPOSEX,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_GETSTRINGPOSEX",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CACHEGETSTRINGPOSEX,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CACHEGETSTRINGPOSEX",
                5,
                6));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKPOSEGENDER,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKPOSEGENDER",
                1,
                1,
                M2Share.sMAN,
                "WOMAN"));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_ISUNDERWAR,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_ISUNDERWAR",
                0,
                1,
                M2Share.sSC_CHECKUNDERWAR));

            Register(new TxtEngineCommandMetadata(
                M2Share.sSC_CHECKITEMUPGRADECOUNT,
                TxtEngineCommandKind.Condition,
                TxtEngineCommandImplementationStatus.Implemented,
                "M2Share.nSC_CHECKUSEITEMSTARSLEVEL",
                3,
                4,
                M2Share.sSC_CHECKITEMTRAININGCOUNT,
                M2Share.sSC_CHECKUPGRADECOUNT,
                M2Share.sSC_CHECKUPGRADEITEMS));
        }
    }
}
