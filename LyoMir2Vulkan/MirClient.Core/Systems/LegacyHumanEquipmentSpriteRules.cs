namespace MirClient.Core.Systems;

using MirClient.Protocol;

public enum LegacyHumanBodyArchive
{
    Hum,
    Hum2,
    Hum3,
    ExtraHum,
    CboHum,
    CboHum3
}

public enum LegacyHumanWeaponArchive
{
    Weapon,
    Weapon2,
    Weapon3,
    ExtraWeapon,
    CboWeapon,
    CboWeapon3
}

public enum LegacyHumanEquipmentLayer
{
    Body,
    Hair,
    Weapon
}

public readonly record struct LegacyHumanBodyImageRef(
    LegacyHumanBodyArchive Archive,
    int ImageIndex,
    int FileIndex,
    bool IsFallback);

public readonly record struct LegacyHumanWeaponImageRef(
    LegacyHumanWeaponArchive Archive,
    int ImageIndex,
    int FileIndex,
    bool IsFallback);

public static class LegacyHumanEquipmentSpriteRules
{
    public const int HumanFrame = 600;
    public const int CboFrame = 2000;
    public const int WarModeStartFrame = 192;
    public const int HitStartFrame = 200;
    public const int HitFrameCount = 6;
    public const int HitFrameStride = 8;
    public const int ThrowHideWeaponFrame = 3;
    public const int StateEffectGrayScale = 0x0400_0000;
    public const int StateEffectPurple = 0x0200_0000;
    public const int StateEffectTransparent = 0x0080_0000;
    public const byte TransparentSurfaceAlpha = 150;

    public static LegacyHumanEquipmentDrawFrame ResolveDrawFrame(
        ushort action,
        int dir,
        int currentFrame,
        bool actionUsesCboLib,
        bool drawUsesCboLib,
        bool smiteLongHitPhase2)
    {
        if (ShouldUseWarModeFrame(action, actionUsesCboLib, smiteLongHitPhase2))
            return new LegacyHumanEquipmentDrawFrame(WarModeStartFrame + (dir & 7), UseCboLib: false);

        return new LegacyHumanEquipmentDrawFrame(currentFrame, drawUsesCboLib);
    }

    public static int BuildBodyImageCandidates(int dress, int sex, int frame, bool useCboLib, Span<LegacyHumanBodyImageRef> candidates) =>
        BuildBodyImageCandidates(dress, sex, frame, useCboLib, false, candidates);

    public static int BuildBodyImageCandidates(int dress, int sex, int frame, bool useCboLib, bool simpleAppearance, Span<LegacyHumanBodyImageRef> candidates)
    {
        int count = 0;
        int normalizedSex = sex & 1;
        int normalizedDress = NormalizeDress(dress, normalizedSex, simpleAppearance);

        if (TryResolveBodyImage(normalizedDress, normalizedSex, frame, useCboLib, isFallback: false, out LegacyHumanBodyImageRef primary))
            count = AddCandidate(candidates, count, primary);

        if (TryResolveBodyImage(0, normalizedSex, frame, useCboLib, isFallback: true, out LegacyHumanBodyImageRef fallback) &&
            !ContainsSameImage(candidates, count, fallback))
        {
            count = AddCandidate(candidates, count, fallback);
        }

        return count;
    }

    public static int BuildWeaponImageCandidates(int weapon, int sex, int frame, bool useCboLib, Span<LegacyHumanWeaponImageRef> candidates) =>
        BuildWeaponImageCandidates(weapon, sex, frame, useCboLib, false, candidates);

    public static int BuildWeaponImageCandidates(int weapon, int sex, int frame, bool useCboLib, bool simpleAppearance, Span<LegacyHumanWeaponImageRef> candidates)
    {
        if (weapon < 2)
            return 0;

        int count = 0;
        int normalizedSex = sex & 1;
        int normalizedWeapon = NormalizeWeapon(weapon, simpleAppearance);

        if (TryResolveWeaponImage(normalizedWeapon, normalizedSex, frame, useCboLib, isFallback: false, out LegacyHumanWeaponImageRef primary))
            count = AddCandidate(candidates, count, primary);

        if (TryResolveWeaponImage(0, normalizedSex, frame, useCboLib, isFallback: true, out LegacyHumanWeaponImageRef fallback) &&
            !ContainsSameImage(candidates, count, fallback))
        {
            count = AddCandidate(candidates, count, fallback);
        }

        return count;
    }

    public static bool ResolveUseCboLibForDraw(bool actionUsesCboLib, int status) =>
        actionUsesCboLib && !SuppressesCboLibForDraw(status);

    public static bool SuppressesCboLibForDraw(int status) =>
        (status & (StateEffectGrayScale | StateEffectPurple)) != 0;

    public static bool ShouldDrawEquipmentSurfaceTransparent(int status) =>
        (status & StateEffectTransparent) != 0;

    public static byte ResolveEquipmentSurfaceAlpha(int status) =>
        ShouldDrawEquipmentSurfaceTransparent(status) ? TransparentSurfaceAlpha : byte.MaxValue;

    public static bool ShouldApplyActorColorEffect(LegacyHumanEquipmentLayer layer) =>
        layer is LegacyHumanEquipmentLayer.Body or LegacyHumanEquipmentLayer.Hair;

    public static bool ShouldDrawWeaponSurface(ushort action, int dir, int currentFrame)
    {
        if (action != Grobal2.SM_THROW)
            return true;

        int relativeFrame = currentFrame - HitStartFrame - ((dir & 7) * HitFrameStride);
        return relativeFrame < ThrowHideWeaponFrame || relativeFrame >= HitFrameCount;
    }

    public static bool ShouldDrawWeaponEffect(bool simpleAppearance, int effectId) =>
        !simpleAppearance && effectId > 0;

    public static bool ShouldUseBaseHairArchive(bool simpleAppearance, bool useCboLib, int hairEx) =>
        simpleAppearance && !useCboLib && hairEx > 0;

    public static byte ResolveWeaponOrder(int sex, int frame)
    {
        if ((uint)frame >= HumanFrame)
            return 0;

        string bits = (sex & 1) == 1 ? HumanWeaponOrder1 : HumanWeaponOrder0;
        return bits[frame] == '1' ? (byte)1 : (byte)0;
    }

    public static bool ShouldDrawWeaponBeforeBody(int sex, int frame) =>
        ResolveWeaponOrder(sex, frame) == 0;

    private static bool ShouldUseWarModeFrame(ushort action, bool useCboLib, bool smiteLongHitPhase2) =>
        action == Grobal2.SM_SMITELONGHIT && useCboLib && !smiteLongHitPhase2;

    private static int NormalizeDress(int dress, int sex, bool simpleAppearance)
    {
        if (simpleAppearance && dress > 1)
            return 2 + (sex & 1);

        return dress is >= 24 and <= 27 ? 18 + (sex & 1) : dress;
    }

    private static int NormalizeWeapon(int weapon, bool simpleAppearance) =>
        simpleAppearance && weapon > 0 ? 2 : weapon;

    private static bool HasSameImage(LegacyHumanBodyImageRef left, LegacyHumanBodyImageRef right) =>
        left.Archive == right.Archive &&
        left.ImageIndex == right.ImageIndex &&
        left.FileIndex == right.FileIndex;

    private static bool HasSameImage(LegacyHumanWeaponImageRef left, LegacyHumanWeaponImageRef right) =>
        left.Archive == right.Archive &&
        left.ImageIndex == right.ImageIndex &&
        left.FileIndex == right.FileIndex;

    private static int AddCandidate(Span<LegacyHumanBodyImageRef> candidates, int count, LegacyHumanBodyImageRef image)
    {
        if ((uint)count >= (uint)candidates.Length)
            return count;

        candidates[count] = image;
        return count + 1;
    }

    private static int AddCandidate(Span<LegacyHumanWeaponImageRef> candidates, int count, LegacyHumanWeaponImageRef image)
    {
        if ((uint)count >= (uint)candidates.Length)
            return count;

        candidates[count] = image;
        return count + 1;
    }

    private static bool ContainsSameImage(Span<LegacyHumanBodyImageRef> candidates, int count, LegacyHumanBodyImageRef image)
    {
        for (int i = 0; i < count; i++)
        {
            if (HasSameImage(candidates[i], image))
                return true;
        }

        return false;
    }

    private static bool ContainsSameImage(Span<LegacyHumanWeaponImageRef> candidates, int count, LegacyHumanWeaponImageRef image)
    {
        for (int i = 0; i < count; i++)
        {
            if (HasSameImage(candidates[i], image))
                return true;
        }

        return false;
    }

    private static bool TryResolveBodyImage(
        int dress,
        int sex,
        int frame,
        bool useCboLib,
        bool isFallback,
        out LegacyHumanBodyImageRef image)
    {
        image = default;

        int fileIdx = (dress - sex) >> 1;
        if (useCboLib)
        {
            if (fileIdx >= 75)
                return false;

            if (fileIdx is >= 25 and < 50)
            {
                int cboDress = dress - 26;
                if (cboDress < 0)
                    return false;

                image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.CboHum, (cboDress * CboFrame) + frame, 0, isFallback);
                return true;
            }

            if (fileIdx >= 50)
            {
                int cboDress = dress - 100;
                if (cboDress < 0)
                    return false;

                image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.CboHum3, (cboDress * CboFrame) + frame, 0, isFallback);
                return true;
            }

            image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.CboHum, (dress * CboFrame) + frame, 0, isFallback);
            return true;
        }

        if ((uint)frame >= HumanFrame)
            return false;

        if (fileIdx < 75)
        {
            if (fileIdx is >= 25 and < 50)
            {
                int hum2Dress = dress - 50;
                if (hum2Dress < 0)
                    return false;

                image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.Hum2, (hum2Dress * HumanFrame) + frame, 0, isFallback);
                return true;
            }

            if (fileIdx >= 50)
            {
                int hum3Dress = dress - 100;
                if (hum3Dress < 0)
                    return false;

                image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.Hum3, (hum3Dress * HumanFrame) + frame, 0, isFallback);
                return true;
            }

            image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.Hum, (dress * HumanFrame) + frame, 0, isFallback);
            return true;
        }

        image = new LegacyHumanBodyImageRef(LegacyHumanBodyArchive.ExtraHum, (sex * HumanFrame) + frame, fileIdx, isFallback);
        return true;
    }

    private static bool TryResolveWeaponImage(
        int weapon,
        int sex,
        int frame,
        bool useCboLib,
        bool isFallback,
        out LegacyHumanWeaponImageRef image)
    {
        image = default;

        int fileIdx = (weapon - sex) / 2;
        if (useCboLib)
        {
            if (fileIdx >= 100)
                return false;

            if (fileIdx is >= 50 and < 75)
            {
                int cboWeapon = weapon - 24;
                if (cboWeapon < 0)
                    return false;

                image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.CboWeapon, (cboWeapon * CboFrame) + frame, 0, isFallback);
                return true;
            }

            if (fileIdx >= 75)
            {
                int cboWeapon = weapon - 150;
                if (cboWeapon < 0)
                    return false;

                image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.CboWeapon3, (cboWeapon * CboFrame) + frame, 0, isFallback);
                return true;
            }

            image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.CboWeapon, (weapon * CboFrame) + frame, 0, isFallback);
            return true;
        }

        if ((uint)frame >= HumanFrame)
            return false;

        if (fileIdx < 100)
        {
            if (fileIdx is >= 50 and < 75)
            {
                int idx = weapon - 100;
                if (idx < 0)
                    return false;

                image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.Weapon2, (idx * HumanFrame) + frame, 0, isFallback);
                return true;
            }

            if (fileIdx >= 75)
            {
                int idx = weapon - 150;
                if (idx < 0)
                    return false;

                image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.Weapon3, (idx * HumanFrame) + frame, 0, isFallback);
                return true;
            }

            image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.Weapon, (weapon * HumanFrame) + frame, 0, isFallback);
            return true;
        }

        image = new LegacyHumanWeaponImageRef(LegacyHumanWeaponArchive.ExtraWeapon, (sex * HumanFrame) + frame, fileIdx, isFallback);
        return true;
    }

    private const string HumanWeaponOrder0 =
        "000000001111111111111111111111110000000000001111000011110000" +
        "111100000000111111111111111111111111000000000000000100000001" +
        "000000010000000011111111111111111111111100111111001110010000" +
        "000100000001011100001110001111100000111000001111111111111111" +
        "111000000000000011110011011000110110001111100000111001111111" +
        "111101111111000111000111101111010000110000001111100011001000" +
        "111000010110000000001110111110000000001100000011000000111000" +
        "011111111111011111110011001100010011001011111100010000011111" +
        "111111111111111111111111000111110001111100011111000111110011" +
        "111101111111111111111111111100011111000111110001111100011111";

    private const string HumanWeaponOrder1 =
        "000000001111111111111111111111110000000000001111000011110000" +
        "111100000000111111111111111111111111000000000000000100000001" +
        "000000010000000011111111111111111111111100111111001110010000" +
        "000100000001111100001110001111100000111000001111111111111111" +
        "111000000000000011110011011000110110001111100000111001111111" +
        "111101111111000111000111101111010000110000001111100011001000" +
        "111000010110000000001110111110000000001100000011000000111000" +
        "011111111111011111110011001100010011001011111100010000011111" +
        "111111111111111111111111000111110001111100011111000111110011" +
        "111101111111111111111111111100011111000111110001111100011111";
}

public readonly record struct LegacyHumanEquipmentDrawFrame(int Frame, bool UseCboLib);
