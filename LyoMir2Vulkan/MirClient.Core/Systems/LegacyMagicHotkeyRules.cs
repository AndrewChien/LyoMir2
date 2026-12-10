using System.Globalization;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyMagicHotkeyRules
{
    public const int SlotCount = 8;
    public const byte NormalFirstKey = (byte)'1';
    public const byte CtrlFirstKey = (byte)'E';
    public const int HotbarHintYOffset = -2;
    public const int HotbarHintColorTColor = LegacyTextRenderingRules.ClBlack;

    public readonly record struct HotbarSlotRect(
        int SlotIndex,
        int X,
        int Y,
        int Width,
        int Height)
    {
        public int RightExclusive => X + Width;
        public int BottomExclusive => Y + Height;

        public bool Contains(int x, int y) =>
            x >= X && x < RightExclusive && y >= Y && y < BottomExclusive;
    }

    public readonly record struct HotbarHint(
        int SlotIndex,
        byte MagicKey,
        string Text,
        int X,
        int Y,
        int ColorTColor,
        bool DrawUp,
        bool DrawLeft,
        bool ShowItem,
        bool ItemWearing,
        int CooldownRemainingMs,
        int NeedMp,
        int CurrentMp,
        bool MpInsufficient);

    public static bool TryGetMagicKey(int slot, bool ctrl, out byte key)
    {
        key = 0;
        if ((uint)slot >= SlotCount)
            return false;

        key = (byte)((ctrl ? CtrlFirstKey : NormalFirstKey) + slot);
        return true;
    }

    public static bool TryGetMagicByKey(IReadOnlyList<ClientMagic> magics, byte key, out ClientMagic magic)
    {
        magic = default;
        if (key == 0)
            return false;

        for (int i = 0; i < magics.Count; i++)
        {
            ClientMagic candidate = magics[i];
            if (candidate.Key == key && candidate.Def.MagicId != 0)
            {
                magic = candidate;
                return true;
            }
        }

        return false;
    }

    public static bool IsAllowedMagicKey(byte key) =>
        key == 0 ||
        key is >= (byte)'1' and <= (byte)'8' ||
        key is >= (byte)'E' and <= (byte)'L';

    public static bool TryGetHotbarSlot(
        int hotbarX,
        int hotbarY,
        int hotbarWidth,
        int hotbarHeight,
        int mouseX,
        int mouseY,
        out HotbarSlotRect slotRect)
    {
        slotRect = default;
        if (hotbarWidth <= 0 || hotbarHeight <= 0 ||
            mouseX < hotbarX || mouseX >= hotbarX + hotbarWidth ||
            mouseY < hotbarY || mouseY >= hotbarY + hotbarHeight)
        {
            return false;
        }

        int slotWidth = hotbarWidth / SlotCount;
        if (slotWidth <= 0)
            slotWidth = 1;

        int slot = (mouseX - hotbarX) / slotWidth;
        slot = Math.Clamp(slot, 0, SlotCount - 1);

        int x = hotbarX + slot * slotWidth;
        int width = slot == SlotCount - 1
            ? Math.Max(1, hotbarX + hotbarWidth - x)
            : slotWidth;

        slotRect = new HotbarSlotRect(slot, x, hotbarY, width, hotbarHeight);
        return true;
    }

    public static bool TryBuildHotbarHint(
        int hotbarX,
        int hotbarY,
        int hotbarWidth,
        int hotbarHeight,
        int mouseX,
        int mouseY,
        IReadOnlyList<ClientMagic> magics,
        bool ctrl,
        int currentMp,
        long nowMs,
        long lastSpellMs,
        int spellCooldownMs,
        int lastMagicDelayMs,
        out HotbarHint hint)
    {
        hint = default;
        if (!TryGetHotbarSlot(hotbarX, hotbarY, hotbarWidth, hotbarHeight, mouseX, mouseY, out HotbarSlotRect slot))
            return false;

        if (!TryGetMagicKey(slot.SlotIndex, ctrl, out byte key))
            return false;

        if (!TryGetMagicByKey(magics, key, out ClientMagic magic))
            return false;

        int cooldownRemainingMs = GetSpellCooldownRemainingMs(nowMs, lastSpellMs, spellCooldownMs, lastMagicDelayMs);
        int needMp = Math.Max(0, (int)magic.Def.Spell);
        int safeCurrentMp = Math.Max(0, currentMp);
        bool mpInsufficient = needMp > 0 && safeCurrentMp < needMp;
        string text = BuildHotbarHintText(slot.SlotIndex, ctrl, key, magic, cooldownRemainingMs, safeCurrentMp, needMp);

        hint = new HotbarHint(
            slot.SlotIndex,
            key,
            text,
            slot.X,
            slot.Y + HotbarHintYOffset,
            HotbarHintColorTColor,
            DrawUp: true,
            DrawLeft: false,
            ShowItem: false,
            ItemWearing: false,
            cooldownRemainingMs,
            needMp,
            safeCurrentMp,
            mpInsufficient);
        return true;
    }

    public static int GetSpellCooldownRemainingMs(
        long nowMs,
        long lastSpellMs,
        int spellCooldownMs,
        int lastMagicDelayMs)
    {
        if (lastSpellMs <= 0)
            return 0;

        long total = Math.Max(0, spellCooldownMs) + Math.Max(0, lastMagicDelayMs);
        long remaining = lastSpellMs + total - nowMs;
        if (remaining <= 0)
            return 0;

        return remaining >= int.MaxValue ? int.MaxValue : (int)remaining;
    }

    public static string BuildHotbarHintText(
        int slot,
        bool ctrl,
        byte magicKey,
        ClientMagic magic,
        int cooldownRemainingMs,
        int currentMp)
    {
        int needMp = Math.Max(0, (int)magic.Def.Spell);
        return BuildHotbarHintText(slot, ctrl, magicKey, magic, cooldownRemainingMs, currentMp, needMp);
    }

    private static string BuildHotbarHintText(
        int slot,
        bool ctrl,
        byte magicKey,
        ClientMagic magic,
        int cooldownRemainingMs,
        int currentMp,
        int needMp)
    {
        string name = magic.Def.MagicNameString;
        if (string.IsNullOrWhiteSpace(name))
            name = $"#{magic.Def.MagicId.ToString(CultureInfo.InvariantCulture)}";

        string label = ctrl ? $"Ctrl+F{(slot + 1).ToString(CultureInfo.InvariantCulture)}" : $"F{(slot + 1).ToString(CultureInfo.InvariantCulture)}";
        char keyChar = (char)magicKey;
        string keyText = keyChar is >= '!' and <= '~'
            ? keyChar.ToString()
            : ((ushort)keyChar).ToString(CultureInfo.InvariantCulture);

        var lines = new List<string>(5)
        {
            $"{label}: {name}",
            $"等级={magic.Level.ToString(CultureInfo.InvariantCulture)}  按键={keyText}",
            cooldownRemainingMs > 0
                ? $"冷却={FormatCooldown(cooldownRemainingMs)}"
                : "冷却=已就绪",
            $"消耗MP={needMp.ToString(CultureInfo.InvariantCulture)}"
        };

        int safeCurrentMp = Math.Max(0, currentMp);
        if (needMp > 0 && safeCurrentMp < needMp)
            lines.Add($"MP不足 {safeCurrentMp.ToString(CultureInfo.InvariantCulture)}/{needMp.ToString(CultureInfo.InvariantCulture)}");

        return string.Join('\n', lines);
    }

    private static string FormatCooldown(int cooldownRemainingMs)
    {
        int safe = Math.Max(0, cooldownRemainingMs);
        if (safe < 1000)
            return $"{safe.ToString(CultureInfo.InvariantCulture)}ms";

        double seconds = Math.Ceiling(safe / 100.0d) / 10.0d;
        return seconds.ToString("0.0", CultureInfo.InvariantCulture) + "秒";
    }
}
