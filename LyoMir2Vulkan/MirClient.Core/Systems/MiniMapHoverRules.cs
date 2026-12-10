namespace MirClient.Core.Systems;

public static class MiniMapHoverRules
{
    public static bool ShouldShowCoordinate(
        bool isOpen,
        bool imageVisible,
        int imageIndex,
        int viewLevel,
        float screenWidth,
        float localSourceHeight,
        float mouseX,
        float mouseY)
    {
        if (!isOpen || !imageVisible || imageIndex < 0)
            return false;

        if (viewLevel == MiniMapSystem.LocalViewLevel)
            return Contains(screenWidth - MiniMapSystem.LocalSize, 0, MiniMapSystem.LocalSize, localSourceHeight, mouseX, mouseY);

        return Contains(screenWidth - MiniMapSystem.FullSize, 0, MiniMapSystem.FullSize, MiniMapSystem.FullSize, mouseX, mouseY);
    }

    public static bool ShouldShowCoordinateInRect(
        bool isOpen,
        bool imageVisible,
        int imageIndex,
        float left,
        float top,
        float width,
        float height,
        float mouseX,
        float mouseY)
    {
        if (!isOpen || !imageVisible || imageIndex < 0)
            return false;

        return Contains(left, top, width, height, mouseX, mouseY);
    }

    public static bool TryResolveLocalCoordinate(
        float screenWidth,
        float sourceWidth,
        float sourceHeight,
        int selfX,
        int selfY,
        float mouseX,
        float mouseY,
        out int mapX,
        out int mapY,
        out float textY)
    {
        mapX = 0;
        mapY = 0;
        textY = 0;

        if (sourceWidth <= 0 || sourceHeight <= 0)
            return false;

        float rx = selfX + ((mouseX - (screenWidth - sourceWidth) - (sourceWidth * 0.5f)) * (2f / 3f));
        float ry = selfY + (mouseY - (sourceHeight * 0.5f));
        if (rx < 0 || ry < 0)
            return false;

        mapX = (int)MathF.Round(rx);
        mapY = (int)MathF.Round(ry);
        textY = sourceHeight - 14f;
        return true;
    }

    public static bool TryResolveFullCoordinate(
        float screenWidth,
        int mapWidth,
        int mapHeight,
        float mouseX,
        float mouseY,
        out int mapX,
        out int mapY,
        out float textY)
    {
        mapX = 0;
        mapY = 0;
        textY = 0;

        if (mapWidth <= 0 || mapHeight <= 0)
            return false;

        float rx = (mouseX - (screenWidth - MiniMapSystem.FullSize)) * (mapWidth / (float)MiniMapSystem.FullSize);
        float ry = mouseY * (mapHeight / (float)MiniMapSystem.FullSize);
        if (rx < 0 || ry < 0)
            return false;

        mapX = (int)MathF.Round(rx);
        mapY = (int)MathF.Round(ry);
        textY = MiniMapSystem.FullSize - 14f;
        return true;
    }

    public static bool TryResolveFullCoordinateInRect(
        float left,
        float top,
        float width,
        float height,
        int mapWidth,
        int mapHeight,
        float mouseX,
        float mouseY,
        out int mapX,
        out int mapY,
        out float textY)
    {
        mapX = 0;
        mapY = 0;
        textY = 0;

        if (width <= 0 || height <= 0 || mapWidth <= 0 || mapHeight <= 0)
            return false;

        if (!Contains(left, top, width, height, mouseX, mouseY))
            return false;

        float rx = (mouseX - left) * (mapWidth / width);
        float ry = (mouseY - top) * (mapHeight / height);
        if (rx < 0 || ry < 0)
            return false;

        mapX = (int)MathF.Round(rx);
        mapY = (int)MathF.Round(ry);
        textY = top + height - 14f;
        return true;
    }

    private static bool Contains(float left, float top, float width, float height, float x, float y) =>
        width > 0 &&
        height > 0 &&
        x >= left &&
        x < left + width &&
        y >= top &&
        y < top + height;
}
