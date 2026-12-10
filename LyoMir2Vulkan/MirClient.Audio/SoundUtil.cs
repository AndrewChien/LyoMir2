namespace MirClient.Audio;

public enum LegacyUiClickSound
{
    None,
    Stone,
    Glass,
    Normal
}

public static class SoundUtil
{
    public const int SndNormButtonClick = 103;
    public const int SndRockButtonClick = 104;
    public const int SndGlassButtonClick = 105;
    public const int SndMoney = 106;
    public const int SndEatDrug = 107;
    public const int SndClickDrug = 108;
    public const int SndClickWeapon = 111;
    public const int SndClickArmor = 112;
    public const int SndClickRing = 113;
    public const int SndClickArmring = 114;
    public const int SndClickNecklace = 115;
    public const int SndClickHelmet = 116;
    public const int SndClickGrobes = 117;
    public const int SndItemClick = 118;

    private const string LegacyBraceletText = "\u624B\u956F";
    private const string LegacyGloveText = "\u624B\u5957";

    public static int ResolveLegacyClickSoundId(LegacyUiClickSound sound)
    {
        return sound switch
        {
            LegacyUiClickSound.Normal => SndNormButtonClick,
            LegacyUiClickSound.Stone => SndRockButtonClick,
            LegacyUiClickSound.Glass => SndGlassButtonClick,
            _ => 0
        };
    }

    public static int ResolveLegacyItemClickSoundId(int stdMode, int aniCount, string? itemName)
    {
        return stdMode switch
        {
            0 => SndClickDrug,
            31 when aniCount is >= 1 and <= 3 => SndClickDrug,
            5 or 6 => SndClickWeapon,
            >= 10 and <= 13 => SndClickArmor,
            22 or 23 => SndClickRing,
            24 or 26 when IsLegacyGloveOrArmring(itemName) => SndClickGrobes,
            24 or 26 => SndClickArmring,
            19 or 20 or 21 => SndClickNecklace,
            15 or 16 => SndClickHelmet,
            _ => SndItemClick
        };
    }

    public static int ResolveLegacyItemUseSoundId(int stdMode)
    {
        return stdMode switch
        {
            0 => SndClickDrug,
            1 or 2 => SndEatDrug,
            _ => SndItemClick
        };
    }

    private static bool IsLegacyGloveOrArmring(string? itemName)
    {
        if (string.IsNullOrEmpty(itemName))
            return false;

        return itemName.Contains(LegacyBraceletText, StringComparison.Ordinal) ||
               itemName.Contains(LegacyGloveText, StringComparison.Ordinal);
    }

    /// <summary>
    /// Mirrors Delphi <c>TSoundMgr.GainPanVolume</c>: rounded tile distance, left/right pan by X direction,
    /// pan clamped to [-100,100], and no explicit volume clamp before the caller maps BASS volume to OpenAL gain.
    /// </summary>
    public static void GainPanVolume(int srcX, int srcY, int listenerX, int listenerY, out float volume, out float pan)
    {
        if (srcX == -1)
        {
            volume = 1.0f;
            pan = 0.0f;
            return;
        }

        CalculateGainPan(srcX, srcY, listenerX, listenerY, out volume, out pan);
    }

    public static LegacyPlaySoundExSpatial ResolvePlaySoundExSpatial(
        int srcX,
        int srcY,
        int targetX,
        int targetY,
        int listenerX,
        int listenerY)
    {
        float initialVolume;
        float initialPan;
        if (srcX == -1)
        {
            initialVolume = 1.0f;
            initialPan = 0.0f;
        }
        else
        {
            CalculateGainPan(srcX, srcY, targetX, targetY, out initialVolume, out initialPan);
        }

        GainPanVolume(srcX, srcY, listenerX, listenerY, out float finalVolume, out float finalPan);
        return new LegacyPlaySoundExSpatial(initialVolume, initialPan, finalVolume, finalPan);
    }

    private static void CalculateGainPan(int srcX, int srcY, int listenerX, int listenerY, out float volume, out float pan)
    {
        int dx = srcX - listenerX;
        int dy = srcY - listenerY;
        int distance = (int)MathF.Round(MathF.Sqrt((dx * dx) + (dy * dy)));

        int direction = dx > 0 ? 1 : dx < 0 ? -1 : 0;
        int bassPan = direction * (int)MathF.Round(100f * MathF.Sin(MathF.PI * (distance / 28f)));
        bassPan = Math.Clamp(bassPan, -100, 100);

        int bassVolume = distance == 0
            ? 100
            : (int)MathF.Round(MathF.Cos(MathF.PI * (distance / 32f)) * 100f);

        volume = bassVolume / 100f;
        pan = bassPan / 100f;
    }
}

public readonly record struct LegacyPlaySoundExSpatial(
    float InitialVolume,
    float InitialPan,
    float FinalVolume,
    float FinalPan);
