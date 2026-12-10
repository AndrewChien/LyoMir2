namespace MirClient.Core.Systems;

public enum LegacyDamageTextKind
{
    StruckDamage = 0,
    StruckDamage2 = 1
}

public readonly record struct LegacyDamageTextPopup(
    string Text,
    LegacyDamageTextKind Kind,
    long StartMs);

public readonly record struct LegacyDamageDigitDraw(
    int Digit,
    int ImageIndex,
    int X,
    int Y,
    int Width);

public static class LegacyDamageTextRules
{
    public const string FontName = "Times New Roman Bold Italic";
    public const int FontSize = 18;
    public const int FontSizeDip = 24;
    public const int StruckDamage2ImageBase = 170;
    public const int StruckDamageImageBase = 190;
    public const int StruckDamage2MaxStep = 32;
    public const int StruckDamageMaxStep = 38;
    public const int StepDurationMs = 16;
    public const int BaseYOffset = -10;
    public const float RisePerStep = 1.4f;
    public const int HorizontalDriftPerStep = 1;
    public const int FallbackFontHeight = 24;

    public static LegacyDamageTextPopup[]? AppendPopup(
        LegacyDamageTextPopup[]? existing,
        int damage,
        LegacyDamageTextKind kind,
        long nowMs,
        bool allowZero = false)
    {
        LegacyDamageTextPopup[]? active = PruneExpired(existing, nowMs);
        if (damage < 0 || (!allowZero && damage == 0))
            return active;

        string text = damage.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int activeCount = active?.Length ?? 0;
        var result = new LegacyDamageTextPopup[activeCount + 1];
        if (activeCount > 0)
            Array.Copy(active!, result, activeCount);

        result[activeCount] = new LegacyDamageTextPopup(text, kind, nowMs);
        return result;
    }

    public static LegacyDamageTextPopup[]? PruneExpired(LegacyDamageTextPopup[]? existing, long nowMs)
    {
        if (existing is not { Length: > 0 })
            return null;

        int activeCount = 0;
        for (int i = 0; i < existing.Length; i++)
        {
            if (IsActive(existing[i], nowMs))
                activeCount++;
        }

        if (activeCount == existing.Length)
            return existing;

        if (activeCount == 0)
            return null;

        var result = new LegacyDamageTextPopup[activeCount];
        int write = 0;
        for (int i = 0; i < existing.Length; i++)
        {
            if (IsActive(existing[i], nowMs))
                result[write++] = existing[i];
        }

        return result;
    }

    public static bool IsActive(LegacyDamageTextPopup popup, long nowMs)
    {
        int step = GetStep(popup.StartMs, nowMs);
        return step <= GetMaxStep(popup.Kind);
    }

    public static int GetStep(long startMs, long nowMs)
    {
        if (nowMs <= startMs)
            return 0;

        long elapsed = nowMs - startMs;
        return (int)(elapsed / StepDurationMs);
    }

    public static int GetImageBase(LegacyDamageTextKind kind) =>
        kind == LegacyDamageTextKind.StruckDamage2 ? StruckDamage2ImageBase : StruckDamageImageBase;

    public static int GetMaxStep(LegacyDamageTextKind kind) =>
        kind == LegacyDamageTextKind.StruckDamage2 ? StruckDamage2MaxStep : StruckDamageMaxStep;

    public static bool TryGetDigitImageIndex(LegacyDamageTextKind kind, char value, out int imageIndex)
    {
        int digit = value - '0';
        if ((uint)digit >= 10u)
        {
            imageIndex = 0;
            return false;
        }

        imageIndex = GetImageBase(kind) + digit;
        return true;
    }

    public static IReadOnlyList<LegacyDamageDigitDraw> BuildDigitDraws(
        LegacyDamageTextPopup popup,
        int sayX,
        int sayY,
        long nowMs,
        int textWidth,
        int textHeight,
        IReadOnlyList<int> digitWidths)
    {
        string text = popup.Text ?? string.Empty;
        if (text.Length == 0 || digitWidths.Count != text.Length)
            return Array.Empty<LegacyDamageDigitDraw>();

        int step = GetStep(popup.StartMs, nowMs);
        if (step > GetMaxStep(popup.Kind))
            return Array.Empty<LegacyDamageDigitDraw>();

        int x = sayX + (step * HorizontalDriftPerStep) - (Math.Max(0, textWidth) / 2);
        int y = sayY + BaseYOffset - (int)MathF.Round(step * RisePerStep) - Math.Max(0, textHeight);
        var draws = new LegacyDamageDigitDraw[text.Length];

        for (int i = 0; i < text.Length; i++)
        {
            if (!TryGetDigitImageIndex(popup.Kind, text[i], out int imageIndex))
                return Array.Empty<LegacyDamageDigitDraw>();

            int width = Math.Max(0, digitWidths[i]);
            draws[i] = new LegacyDamageDigitDraw(text[i] - '0', imageIndex, x, y, width);
            x += width;
        }

        return draws;
    }
}
