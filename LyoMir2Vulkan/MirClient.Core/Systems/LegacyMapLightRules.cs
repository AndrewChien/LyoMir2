using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMapLightDraw(int X, int Y, int ShiftX, int ShiftY, int Light);

public static class LegacyMapLightRules
{
    public const int LightMapWidth = 30;
    public const int LightMapHeight = 26;
    public const int MaxLight = 5;
    public const int FogLightBaseXOffset = 14;

    private static readonly sbyte[][] LightMasks =
    [
        [
            0, 1, 0,
            1, 3, 1,
            0, 1, 0
        ],
        [
            0, 1, 1, 1, 0,
            1, 1, 3, 1, 1,
            1, 3, 4, 3, 1,
            1, 1, 3, 1, 1,
            0, 1, 2, 1, 0
        ],
        [
            0, 0, 0, 1, 1, 1, 0, 0, 0,
            0, 0, 1, 2, 3, 2, 1, 0, 0,
            0, 1, 2, 3, 4, 3, 2, 1, 0,
            1, 2, 3, 4, 4, 4, 3, 2, 1,
            1, 3, 4, 4, 4, 4, 4, 3, 1,
            1, 2, 3, 4, 4, 4, 3, 2, 1,
            0, 1, 2, 3, 4, 3, 2, 1, 0,
            0, 0, 1, 2, 3, 2, 1, 0, 0,
            0, 0, 0, 1, 1, 1, 0, 0, 0
        ],
        [
            0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0,
            0, 0, 0, 1, 2, 2, 2, 1, 0, 0, 0,
            0, 0, 1, 2, 3, 3, 3, 2, 1, 0, 0,
            0, 1, 2, 3, 4, 4, 4, 3, 2, 1, 0,
            1, 2, 3, 4, 4, 4, 4, 4, 3, 2, 1,
            2, 3, 4, 4, 4, 4, 4, 4, 4, 3, 2,
            1, 2, 3, 4, 4, 4, 4, 4, 3, 2, 1,
            0, 1, 2, 3, 4, 4, 4, 3, 2, 1, 0,
            0, 0, 1, 2, 3, 3, 3, 2, 1, 0, 0,
            0, 0, 0, 1, 2, 2, 2, 1, 0, 0, 0,
            0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0
        ],
        [
            0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 1, 1, 2, 2, 2, 1, 1, 0, 0, 0, 0,
            0, 0, 0, 1, 1, 2, 3, 3, 3, 2, 1, 1, 0, 0, 0,
            0, 0, 1, 1, 2, 3, 4, 4, 4, 3, 2, 1, 1, 0, 0,
            0, 1, 1, 2, 3, 4, 4, 4, 4, 4, 3, 2, 1, 1, 0,
            1, 1, 2, 3, 4, 4, 4, 4, 4, 4, 4, 3, 2, 1, 1,
            1, 2, 3, 4, 4, 4, 4, 4, 4, 4, 4, 4, 3, 2, 1,
            1, 1, 2, 3, 4, 4, 4, 4, 4, 4, 4, 3, 2, 1, 1,
            0, 1, 1, 2, 3, 4, 4, 4, 4, 4, 3, 2, 1, 1, 0,
            0, 0, 1, 1, 2, 3, 4, 4, 4, 3, 2, 1, 1, 0, 0,
            0, 0, 0, 1, 1, 2, 3, 3, 3, 2, 1, 1, 0, 0, 0,
            0, 0, 0, 0, 1, 1, 2, 2, 2, 1, 1, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0
        ],
        [
            0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 1, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 1, 2, 4, 4, 4, 2, 1, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 1, 2, 4, 4, 4, 4, 4, 2, 1, 0, 0, 0, 0,
            0, 0, 0, 1, 2, 4, 4, 4, 4, 4, 4, 4, 2, 1, 0, 0, 0,
            0, 0, 1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1, 0, 0,
            0, 1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1, 0,
            1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1,
            1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1,
            1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1,
            0, 1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1, 0,
            0, 0, 1, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 2, 1, 0, 0,
            0, 0, 0, 1, 2, 4, 4, 4, 4, 4, 4, 4, 2, 1, 0, 0, 0,
            0, 0, 0, 0, 1, 2, 4, 4, 4, 4, 4, 2, 1, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 1, 2, 4, 4, 4, 2, 1, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 1, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0
        ]
    ];

    private static readonly int[] CheckThresholds = [0, 4, 8, 18, 30, 40];

    public static bool ShouldRenderFog(bool viewFog, bool forceNotViewFog, int darkLevel, bool selfDead) =>
        viewFog && !forceNotViewFog && darkLevel != 0 && !selfDead;

    public static byte GetFogDarkColorByte(int darkLevel) => darkLevel == 1 ? (byte)15 : (byte)85;

    public static int NormalizeLightForDraw(int light) => Math.Clamp(light, 0, MaxLight);

    public static byte[] CreateFallbackLightBgra32(int light, out int width, out int height)
    {
        (width, height) = GetFallbackLightSize(light);

        byte[] bgra = new byte[checked(width * height * 4)];
        float cx = (width - 1) / 2f;
        float cy = (height - 1) / 2f;
        float rx = Math.Max(1f, width / 2f);
        float ry = Math.Max(1f, height / 2f);

        int dst = 0;
        for (int y = 0; y < height; y++)
        {
            float dy = (y - cy) / ry;
            for (int x = 0; x < width; x++)
            {
                float dx = (x - cx) / rx;
                float distance = MathF.Sqrt((dx * dx) + (dy * dy));
                float falloff = Math.Clamp(1f - distance, 0f, 1f);
                float smooth = falloff * falloff * (3f - (2f * falloff));
                byte intensity = (byte)Math.Clamp((int)MathF.Round(smooth * 255f), 0, 255);

                bgra[dst + 0] = intensity;
                bgra[dst + 1] = intensity;
                bgra[dst + 2] = intensity;
                bgra[dst + 3] = 255;
                dst += 4;
            }
        }

        return bgra;
    }

    public static bool IsActorDeadForFog(ActorMarker actor) =>
        actor.IsDead || actor.Action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;

    public static int GetEventLight(MapEventMarker ev) =>
        LegacyMapEventRules.TryResolveFrame(
            ev,
            hasEventArchive: true,
            hasMagic7Archive: true,
            out LegacyMapEventFrame frame)
            ? frame.Light
            : 0;

    public static bool IsValidLight(int light) => light is >= 0 and <= MaxLight;

    private static (int Width, int Height) GetFallbackLightSize(int light) =>
        NormalizeLightForDraw(light) switch
        {
            0 => (196, 176),
            1 => (448, 360),
            2 => (620, 528),
            3 => (688, 590),
            4 => (808, 672),
            _ => (928, 769)
        };

    internal static bool TryGetLightMask(int light, out sbyte[] mask, out int size, out int checkThreshold)
    {
        if (!IsValidLight(light))
        {
            mask = [];
            size = 0;
            checkThreshold = 0;
            return false;
        }

        mask = LightMasks[light];
        size = light switch
        {
            0 => 3,
            1 => 5,
            2 => 9,
            3 => 11,
            4 => 15,
            _ => 17
        };
        checkThreshold = CheckThresholds[light];
        return true;
    }
}

public sealed class LegacyMapLightAccumulator
{
    private readonly LegacyMapLightCell[,] _cells = new LegacyMapLightCell[LegacyMapLightRules.LightMapWidth + 1, LegacyMapLightRules.LightMapHeight + 1];
    private int _centerX;
    private int _centerY;

    public LegacyMapLightAccumulator()
    {
        Reset(0, 0);
    }

    public void Reset(int centerX, int centerY)
    {
        _centerX = centerX;
        _centerY = centerY;

        for (int x = 0; x <= LegacyMapLightRules.LightMapWidth; x++)
        {
            for (int y = 0; y <= LegacyMapLightRules.LightMapHeight; y++)
            {
                _cells[x, y] = new LegacyMapLightCell(Light: -1, Bright: 0, ShiftX: 0, ShiftY: 0);
            }
        }
    }

    public bool TryAddLight(int mapX, int mapY, int shiftX, int shiftY, int light, bool noCheck)
    {
        if (!LegacyMapLightRules.IsValidLight(light))
            return false;

        int lx = mapX - _centerX + (LegacyMapLightRules.LightMapWidth / 2);
        int ly = mapY - _centerY + (LegacyMapLightRules.LightMapHeight / 2);
        if (lx < 1 || lx >= LegacyMapLightRules.LightMapWidth || ly < 1 || ly >= LegacyMapLightRules.LightMapHeight)
            return false;

        if (_cells[lx, ly].Light >= light)
            return false;

        if (CheckOverLight(lx, ly, light) && !noCheck)
            return false;

        UpdateBright(lx, ly, light);
        _cells[lx, ly] = new LegacyMapLightCell(light, _cells[lx, ly].Bright, shiftX, shiftY);
        return true;
    }

    public void CopyDrawsTo(List<LegacyMapLightDraw> draws)
    {
        for (int x = 1; x < LegacyMapLightRules.LightMapWidth; x++)
        {
            for (int y = 1; y < LegacyMapLightRules.LightMapHeight; y++)
            {
                LegacyMapLightCell cell = _cells[x, y];
                if (cell.Light < 0)
                    continue;

                draws.Add(new LegacyMapLightDraw(
                    X: x + _centerX - (LegacyMapLightRules.LightMapWidth / 2),
                    Y: y + _centerY - (LegacyMapLightRules.LightMapHeight / 2),
                    ShiftX: cell.ShiftX,
                    ShiftY: cell.ShiftY,
                    Light: cell.Light));
            }
        }
    }

    private void UpdateBright(int x, int y, int light)
    {
        if (!LegacyMapLightRules.TryGetLightMask(light, out sbyte[] mask, out int size, out _))
            return;

        int radius = size / 2;
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                int lx = x - radius + i;
                int ly = y - radius + j;
                if (lx < 0 || lx > LegacyMapLightRules.LightMapWidth || ly < 0 || ly > LegacyMapLightRules.LightMapHeight)
                    continue;

                _cells[lx, ly] = _cells[lx, ly] with
                {
                    Bright = _cells[lx, ly].Bright + mask[(i * size) + j]
                };
            }
        }
    }

    private bool CheckOverLight(int x, int y, int light)
    {
        if (!LegacyMapLightRules.TryGetLightMask(light, out sbyte[] mask, out int size, out int checkThreshold))
            return true;

        int radius = size / 2;
        int count = 0;
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                int lx = x - radius + i;
                int ly = y - radius + j;
                if (lx < 0 || lx > LegacyMapLightRules.LightMapWidth || ly < 0 || ly > LegacyMapLightRules.LightMapHeight)
                    continue;

                int maskLight = mask[(i * size) + j];
                if (_cells[lx, ly].Bright >= maskLight)
                    continue;

                count += maskLight - _cells[lx, ly].Bright;
                if (count >= checkThreshold)
                    return false;
            }
        }

        return true;
    }

    private readonly record struct LegacyMapLightCell(int Light, int Bright, int ShiftX, int ShiftY);
}
