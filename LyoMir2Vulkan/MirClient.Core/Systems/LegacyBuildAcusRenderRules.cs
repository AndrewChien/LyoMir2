using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public readonly record struct LegacyBuildAcusDigit(int ImageIndex, int XOffset, int YOffset);

public static class LegacyBuildAcusRenderRules
{
    public const long StartPageFrameIntervalMs = 100;
    public const int StartPageFrameCount = 30;
    public const long ResultFrameIntervalMs = 120;
    public const int ResultFrameMax = 7;
    public const int SuccessEffectFrameCount = 13;
    public const long SuccessEffectFrameIntervalMs = 100;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;

    public const int ContentX = 94;
    public const int StartPageContentX = 95;
    public const int ContentY = 18;
    public const int ProgressX = 94;
    public const int ProgressY = 177;
    public const int RateLabelX = 124;
    public const int RateLabelY = 130;
    public const int PercentX = 294;
    public const int PercentY = 132;
    public const int DigitY = 132;
    public const int NeedlePreviewX = 34;
    public const int NeedlePreviewY = -33;
    public const int NeedlePreviewStepX = 50;
    public const int CloseButtonImageIndex = 148;
    public const int HelpButtonImageIndex = 776;
    public const int MaterialButtonImageIndex = 774;
    public const int StartButtonImageIndex = 770;
    public const int BuildingEmptySlotOverlayImageIndex = 758;
    public const string NeedleSlotHintText = "金针";
    public const string CharmSlotHintText = "幸运符";

    public static int GetPageImageIndex(int pageTag, int pageFrame) => pageTag switch
    {
        LegacyBuildAcusRules.WindowHelpTag => 754,
        LegacyBuildAcusRules.WindowMaterialTag => 755,
        LegacyBuildAcusRules.WindowStartTag => 1000 + PositiveMod(pageFrame, StartPageFrameCount),
        _ => 754
    };

    public static int GetPageContentX(int pageTag) =>
        pageTag == LegacyBuildAcusRules.WindowStartTag ? StartPageContentX : ContentX;

    public static int GetButtonImageIndex(int faceIndex, bool downed) =>
        UsesDirectPaintDownImage(faceIndex) && downed ? faceIndex + 1 : faceIndex;

    public static bool UsesDirectPaintDownImage(int faceIndex) =>
        faceIndex is HelpButtonImageIndex or MaterialButtonImageIndex or StartButtonImageIndex;

    public static int GetSlotFrameImageIndex(int slotIndex, int firstShape)
    {
        if (slotIndex is < 0 or >= LegacyBuildAcusRules.SlotCount)
            return -1;

        if (firstShape is >= 11 and <= 14)
        {
            int offset = slotIndex >= LegacyBuildAcusRules.CharmSlotStart ? 785 : 790;
            return offset + firstShape - 11;
        }

        return slotIndex >= LegacyBuildAcusRules.CharmSlotStart ? 791 : 790;
    }

    public static string GetSlotHintText(int slotIndex) => slotIndex switch
    {
        >= 0 and < LegacyBuildAcusRules.CharmSlotStart => NeedleSlotHintText,
        >= LegacyBuildAcusRules.CharmSlotStart and < LegacyBuildAcusRules.SlotCount => CharmSlotHintText,
        _ => string.Empty
    };

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldDrawBuildingEmptySlotOverlay(LegacyBuildAcusStep step, bool slotHasItem) =>
        step == LegacyBuildAcusStep.Building && !slotHasItem;

    public static bool UsesBlendForRateGlyph(int imageIndex) =>
        imageIndex is 990 or 991 or >= 970 and <= 979;

    public static int GetRateBarImageIndex(LegacyBuildAcusStep step) =>
        step == LegacyBuildAcusStep.Ready ? 759 : 757;

    public static int GetRateBarClipPercent(LegacyBuildAcusStep step, int successRate, int progress) => step switch
    {
        LegacyBuildAcusStep.Ready => ClampPercent(successRate),
        LegacyBuildAcusStep.Building => ClampPercent(progress),
        LegacyBuildAcusStep.Success or LegacyBuildAcusStep.Failed => 100,
        _ => 0
    };

    public static int GetNeedlePreviewImageIndex(int firstShape) =>
        firstShape is >= 10 and <= 14 ? 760 + firstShape - 10 : -1;

    public static int GetSuccessNeedleImageIndex(int successShapeIndex) =>
        successShapeIndex is >= 0 and <= 4 ? 761 + successShapeIndex : -1;

    public static int GetBuildingNeedleOverlayImageIndex(int progress) =>
        1030 + (Math.Max(0, progress) / 3 % 8);

    public static bool UsesBlendForBuildingNeedleOverlay(int imageIndex) =>
        imageIndex is >= 1030 and <= 1037;

    public static int GetResultMainEffectImageIndex(LegacyBuildAcusStep step, int resultFrame)
    {
        int frame = Math.Clamp(resultFrame, 0, ResultFrameMax);
        return step switch
        {
            LegacyBuildAcusStep.Success when frame <= 3 => 1040 + frame,
            LegacyBuildAcusStep.Success => 1070 + frame - 4,
            LegacyBuildAcusStep.Failed when frame <= 3 => 1080 + frame,
            LegacyBuildAcusStep.Failed => 1100 + frame - 4,
            _ => -1
        };
    }

    public static bool UsesBlendForResultMainEffect(int imageIndex) =>
        imageIndex is >= 1040 and <= 1043 or >= 1070 and <= 1073 or >= 1080 and <= 1083 or >= 1100 and <= 1103;

    public static bool ShouldDrawSuccessNeedle(int resultFrame) =>
        resultFrame >= 4;

    public static int GetSuccessEffectImageIndex(int successEffectFrame) =>
        1050 + PositiveMod(successEffectFrame, SuccessEffectFrameCount);

    public static bool UsesBlendForSuccessEffect(int imageIndex) =>
        imageIndex is >= 1050 and < 1050 + SuccessEffectFrameCount;

    public static IReadOnlyList<LegacyBuildAcusDigit> GetRateDigits(int rate)
    {
        int clamped = ClampPercent(rate);
        var digits = new List<LegacyBuildAcusDigit>(3);

        if (clamped >= 100)
        {
            digits.Add(new LegacyBuildAcusDigit(971, 234, DigitY));
            digits.Add(new LegacyBuildAcusDigit(970, 254, DigitY));
            digits.Add(new LegacyBuildAcusDigit(970, 274, DigitY));
            return digits;
        }

        if (clamped >= 10)
        {
            digits.Add(new LegacyBuildAcusDigit(970 + clamped / 10, 254, DigitY));
            digits.Add(new LegacyBuildAcusDigit(970 + clamped % 10, 274, DigitY));
            return digits;
        }

        digits.Add(new LegacyBuildAcusDigit(970 + clamped, 274, DigitY));
        return digits;
    }

    public static int ClampPercent(int value) =>
        Math.Clamp(value, 0, 100);

    private static int PositiveMod(int value, int divisor)
    {
        int mod = value % divisor;
        return mod < 0 ? mod + divisor : mod;
    }
}
