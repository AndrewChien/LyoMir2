using SystemModule;

namespace GameSvr
{
    public class TPlayCloneObject : TPlayObject
    {
        private readonly int m_dwRunTime = 0;
        private const int DefaultDurationSeconds = 60;

        public bool AddToMapSucceeded { get; private set; }

        public TPlayCloneObject(TPlayObject PlayObject)
            : this(
                PlayObject,
                PlayObject?.m_nCurrX ?? 0,
                PlayObject?.m_nCurrY ?? 0,
                DefaultDurationSeconds,
                100,
                0,
                0,
                0)
        {
        }

        public TPlayCloneObject(
            TPlayObject PlayObject,
            short x,
            short y,
            int durationSeconds,
            int abilityPercent,
            int color,
            int dressShape,
            int weaponShape) : base()
        {
            m_dwRunTime = HUtil32.GetTickCount();
            if (PlayObject == null)
            {
                return;
            }

            m_sCharName = "Clone";
            m_btRaceServer = Grobal2.RC_PLAYCLONE;
            m_Master = PlayObject;
            m_dwMasterRoyaltyTick = GetRoyaltyTick(durationSeconds);
            m_nCurrX = x;
            m_nCurrY = y;
            m_sMapName = PlayObject.m_sMapName;
            m_sMapFileName = PlayObject.m_sMapFileName;
            m_btDirection = GetBackDir(PlayObject.m_btDirection);
            m_PEnvir = PlayObject.m_PEnvir;
            m_btGender = PlayObject.m_btGender;
            m_btJob = PlayObject.m_btJob;
            m_btHair = PlayObject.m_btHair;
            if (PlayObject.m_boHairRgbColorActive)
            {
                SetHairRgbColor(
                    PlayObject.m_btHairColorRed,
                    PlayObject.m_btHairColorGreen,
                    PlayObject.m_btHairColorBlue);
            }
            else
            {
                SetHairPaletteColor(PlayObject.m_btHairColor);
            }
            m_btWearColor = PlayObject.m_btWearColor;
            if (color > 0)
            {
                var appearanceColor = (byte)System.Math.Clamp(color, 0, byte.MaxValue);
                SetHairPaletteColor(appearanceColor);
                m_btWearColor = appearanceColor;
            }

            m_Abil = ScaleCloneAbility(PlayObject.m_Abil, abilityPercent);
            m_WAbil = ScaleCloneAbility(PlayObject.m_WAbil ?? PlayObject.m_Abil, abilityPercent);
            m_Abil.HP = m_Abil.MaxHP;
            m_Abil.MP = m_Abil.MaxMP;
            m_WAbil.HP = m_WAbil.MaxHP;
            m_WAbil.MP = m_WAbil.MaxMP;
            m_boScriptHumanFeatureOverrideActive = true;
            m_btScriptHumanDressShape = GetCloneShape(PlayObject, Grobal2.U_DRESS, dressShape);
            m_btScriptHumanWeaponShape = GetCloneShape(PlayObject, Grobal2.U_WEAPON, weaponShape);

            if (m_PEnvir != null)
            {
                m_boAddToMaped = false;
                AddToMapSucceeded = m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this) != null;
                if (AddToMapSucceeded)
                {
                    SendRefMsg(Grobal2.RM_TURN, m_btDirection, m_nCurrX, m_nCurrY, GetFeatureToLong(), m_sCharName);
                    FeatureChanged();
                }
            }

            if (AddToMapSucceeded)
            {
                PlayObject.m_SlaveList ??= new System.Collections.Generic.List<TBaseObject>();
                if (!PlayObject.m_SlaveList.Contains(this))
                {
                    PlayObject.m_SlaveList.Add(this);
                }
            }
        }

        public override bool Operate(TProcessMessage ProcessMsg)
        {
            return base.Operate(ProcessMsg);
        }

        private static int GetRoyaltyTick(int durationSeconds)
        {
            var durationMilliseconds = System.Math.Clamp((long)System.Math.Max(1, durationSeconds) * 1000L, 1000L, int.MaxValue - 1000L);
            return HUtil32.GetTickCount() + (int)durationMilliseconds;
        }

        private static byte GetCloneShape(TPlayObject owner, int slot, int scriptShape)
        {
            if (scriptShape > 0)
            {
                return (byte)System.Math.Clamp(scriptShape, 0, byte.MaxValue);
            }

            if (owner?.m_UseItems == null
                || slot < owner.m_UseItems.GetLowerBound(0)
                || slot > owner.m_UseItems.GetUpperBound(0)
                || owner.m_UseItems[slot] == null
                || owner.m_UseItems[slot].wIndex <= 0
                || M2Share.UserEngine == null)
            {
                return 0;
            }

            var userItem = owner.m_UseItems[slot];
            var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
            return stdItem?.GetItemShape(userItem) ?? 0;
        }

        private static TAbility ScaleCloneAbility(TAbility source, int percent)
        {
            percent = System.Math.Max(0, percent);
            source ??= new TAbility();
            return new TAbility
            {
                Level = source.Level,
                AC = ScalePackedAbility(source.AC, percent),
                MAC = ScalePackedAbility(source.MAC, percent),
                DC = ScalePackedAbility(source.DC, percent),
                MC = ScalePackedAbility(source.MC, percent),
                SC = ScalePackedAbility(source.SC, percent),
                HP = ScaleWord(source.HP, percent),
                MP = ScaleWord(source.MP, percent),
                MaxHP = ScaleWord(source.MaxHP, percent),
                MaxMP = ScaleWord(source.MaxMP, percent),
                Exp = source.Exp,
                MaxExp = source.MaxExp,
                Weight = source.Weight,
                MaxWeight = ScaleWord(source.MaxWeight, percent),
                WearWeight = source.WearWeight,
                MaxWearWeight = ScaleWord(source.MaxWearWeight, percent),
                HandWeight = source.HandWeight,
                MaxHandWeight = ScaleWord(source.MaxHandWeight, percent)
            };
        }

        private static int ScalePackedAbility(int value, int percent)
        {
            return HUtil32.MakeLong(ScaleWord(HUtil32.LoWord(value), percent), ScaleWord(HUtil32.HiWord(value), percent));
        }

        private static ushort ScaleWord(int value, int percent)
        {
            return (ushort)System.Math.Clamp((long)System.Math.Max(0, value) * percent / 100L, 0L, ushort.MaxValue);
        }
    }
}
