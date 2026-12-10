namespace MirClient.Core.Systems;

public readonly record struct ClassicDealGridHit(int Col, int Row, int Index, bool VisibleSlot);

public readonly record struct ClassicDealGridIconRect(int Left, int Top, int Width, int Height);

public static class ClassicDealGridHitTest
{
    public const int Left = 21;
    public const int Top = 56;
    public const int Cols = 5;
    public const int Rows = 2;
    public const int ColWidth = 36;
    public const int RowHeight = 32;
    public const int ControlWidth = ColWidth * Cols;
    public const int ControlHeight = 33 * Rows;
    public const int TooltipRowStride = 34;
    public const int VisibleSlotCount = Cols * Rows;

    public static bool TryHitLocal(float localX, float localY, out ClassicDealGridHit hit)
    {
        hit = default;

        if (localX < Left ||
            localX >= Left + ControlWidth ||
            localY < Top ||
            localY >= Top + ControlHeight)
        {
            return false;
        }

        int col = (int)MathF.Floor((localX - Left) / ColWidth);
        int row = (int)MathF.Floor((localY - Top) / RowHeight);
        int index = col + (row * Cols);
        bool visibleSlot = (uint)col < Cols && (uint)row < Rows;
        hit = new ClassicDealGridHit(col, row, index, visibleSlot);
        return true;
    }

    public static ClassicDealGridIconRect GetLegacyIconRect(int slotLeft, int slotTop, int textureWidth, int textureHeight)
    {
        int left = slotLeft + ((ColWidth - textureWidth) / 2) - 1;
        int top = slotTop + ((RowHeight - textureHeight) / 2) + 1;
        return new ClassicDealGridIconRect(left, top, textureWidth, textureHeight);
    }
}
