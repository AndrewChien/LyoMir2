using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyItemTooltipWearState
{
    None = 0,
    TakeOnCandidate = 1,
    Equipped = 2,
    EquippedLeft = 3,
    EquippedRight = 4
}

public static class LegacyItemTooltipTextRules
{
    public static IReadOnlyList<string> BuildBaseLines(
        ClientItem item,
        string? headerPrefix = null,
        bool noDisplayMaxDura = false,
        LegacyItemTooltipWearState wearState = LegacyItemTooltipWearState.None)
    {
        string name = item.NameString;
        if (string.IsNullOrWhiteSpace(name))
            return Array.Empty<string>();

        bool reservedStarWeapon = IsReservedStarWeapon(item.S);
        var lines = new List<string>(26);
        AddWearStateLine(lines, wearState);
        lines.Add(FormatHeader(name, headerPrefix, reservedStarWeapon, wearState));

        AddBindingLines(lines, item.S.Binded, reservedStarWeapon);

        byte stdMode = item.S.StdMode;
        switch (stdMode)
        {
            case 0:
                AddConsumableLines(lines, item);
                break;
            case 2:
                AddWeightLine(lines, item.S.Weight);
                AddStdMode2DuraLines(lines, item, noDisplayMaxDura);
                break;
            case 1:
            case 3:
            case 56:
                AddStackWeightLines(lines, item);
                if (stdMode == 56 && item.S.Shape == 0)
                {
                    lines.Add($"等级 {item.S.AC}");
                    lines.Add($"熟练度 {item.S.MAC}");
                }
                break;
            case 4:
                AddStackWeightLines(lines, item);
                AddSkillBookLines(lines, item.S);
                break;
            case 7:
                AddWeightLine(lines, item.S.Weight);
                AddStdMode7DuraLines(lines, item, noDisplayMaxDura);
                break;
            case 5:
            case 6:
                AddNeedLine(lines, item.S.Need, item.S.NeedLevel);
                AddWeightLine(lines, item.S.Weight);
                AddDuraLine(lines, item.Dura, item.DuraMax, noDisplayMaxDura);
                AddWeaponAttributeLines(lines, item.S);
                AddReserveHpMpLines(lines, item.S);
                AddWeaponExtraLines(lines, item.S);
                AddCommonEquipmentExtraLines(lines, item.S);
                break;
            default:
                if (IsEquipmentLike(stdMode))
                {
                    AddNeedLine(lines, item.S.Need, item.S.NeedLevel);
                    AddWeightLine(lines, item.S.Weight);
                    AddDuraLine(lines, item.Dura, item.DuraMax, noDisplayMaxDura);
                    AddEquipmentAttributeLines(lines, item.S);
                    AddReserveHpMpLines(lines, item.S);
                    AddCommonEquipmentExtraLines(lines, item.S);
                    AddEquipmentReservedSpecialLines(lines, item.S);
                }
                else
                {
                    AddStackWeightLines(lines, item);
                    AddFallbackAttributeLines(lines, item.S);
                }
                break;
        }

        return lines;
    }

    public static string? TranslateHeaderPrefix(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value switch
        {
            "Hero" => "英雄",
            "Storage" => "仓库",
            "Deal(Remote)" => "交易(对方)",
            "Deal(My)" => "交易(我方)",
            "UserStall" => "摆摊(他人)",
            "Stall" => "摆摊",
            "Market" => "寄售",
            _ => value
        };
    }

    public static string FormatNeedLine(int need, int needLevel) => need switch
    {
        0 => $"需要等级 {needLevel}",
        1 => $"需要攻击力 {needLevel}",
        2 => $"需要魔法值 {needLevel}",
        3 => $"需要精神力 {needLevel}",
        4 => $"需要转生等级 {needLevel}",
        40 => $"需要等级 {HiWord(needLevel)} 和转生等级 {LoWord(needLevel)}",
        41 => $"需要攻击力 {HiWord(needLevel)} 和转生等级 {LoWord(needLevel)}",
        42 => $"需要魔法力 {HiWord(needLevel)} 和转生等级 {LoWord(needLevel)}",
        43 => $"需要精神力 {HiWord(needLevel)} 和转生等级 {LoWord(needLevel)}",
        44 => $"需要声望 {HiWord(needLevel)} 和转生等级 {LoWord(needLevel)}",
        5 => $"需要声望点 {needLevel}",
        6 => "行会成员专用",
        60 => "行会掌门专用",
        7 => "沙城成员专用",
        70 => "沙城城主专用",
        8 => "会员专用",
        81 or 82 => $"会员类型 {LoWord(needLevel)} 和会员等级 {HiWord(needLevel)}",
        _ => $"需要条件 {need}:{needLevel}"
    };

    public static string FormatDuraLine(ushort dura, ushort maxDura, bool noDisplayMaxDura = false, string label = "持久")
    {
        string value = FormatDura1000(dura, maxDura, noDisplayMaxDura);
        return dura == 0
            ? $"{label} {value} (请修理)"
            : $"{label} {value}";
    }

    private static string FormatHeader(
        string name,
        string? headerPrefix,
        bool reservedStarWeapon,
        LegacyItemTooltipWearState wearState)
    {
        if (reservedStarWeapon)
            name = $"(*) {name}";

        string? prefix = TranslateHeaderPrefix(headerPrefix);
        string header = string.IsNullOrWhiteSpace(prefix) ? name : $"{prefix}：{name}";
        return wearState == LegacyItemTooltipWearState.TakeOnCandidate ? $" {header}" : header;
    }

    private static void AddWearStateLine(List<string> lines, LegacyItemTooltipWearState wearState)
    {
        switch (wearState)
        {
            case LegacyItemTooltipWearState.Equipped:
                lines.Add("(已装备)");
                break;
            case LegacyItemTooltipWearState.EquippedLeft:
                lines.Add("(已装备) (左)");
                break;
            case LegacyItemTooltipWearState.EquippedRight:
                lines.Add("(已装备) (右)");
                break;
        }
    }

    private static void AddBindingLines(List<string> lines, byte binded, bool reservedStarWeapon)
    {
        if (reservedStarWeapon)
        {
            switch (binded)
            {
                case 1:
                case 2:
                    lines.Add("已绑定");
                    break;
                case 3:
                    lines.Add("已绑定(!)");
                    break;
            }

            return;
        }

        switch (binded)
        {
            case 1:
            case 2:
                lines.Add("已绑定");
                break;
            case 3:
                lines.Add("绑定于其他帐号 (可以使用)");
                break;
            case 4:
                lines.Add("拾取后绑定");
                break;
            case 5:
                lines.Add("装备后绑定");
                break;
            case 6:
                lines.Add("拾取或装备后绑定");
                break;
        }
    }

    private static void AddConsumableLines(List<string> lines, ClientItem item)
    {
        if (item.S.Shape == 3)
        {
            if (item.S.AC > 0)
                lines.Add($"+ {item.S.AC}元气 ");
        }
        else
        {
            if (item.S.AC > 0)
                lines.Add($"+ {item.S.AC}HP");
            if (item.S.MAC > 0)
                lines.Add($"+ {item.S.MAC}MP");
        }

        AddStackWeightLines(lines, item);
    }

    private static void AddStdMode2DuraLines(List<string> lines, ClientItem item, bool noDisplayMaxDura)
    {
        if (item.S.DuraMax <= 0)
            return;

        switch (item.S.Shape)
        {
            case 3:
                lines.Add($"补充 {FormatDura100(item.Dura, item.DuraMax, noDisplayMaxDura)} 点灵气");
                lines.Add("此物为天地灵气之精华，双击可");
                lines.Add("打开");
                break;
            case 9:
                lines.Add($"修复 {FormatDura100(item.Dura, item.DuraMax, noDisplayMaxDura)} 点持久");
                break;
            case 10:
                lines.Add(item.Dura < item.DuraMax
                    ? $"累积经验 {FormatDura1(item.Dura, item.DuraMax, noDisplayMaxDura)} 万"
                    : $"累积经验 {FormatDura1(item.Dura, item.DuraMax, noDisplayMaxDura)} 万(双击释放)");
                AddReleaseCostLine(lines, item.S.Need, item.S.Price);
                break;
            case 11:
                lines.Add(item.Dura < item.DuraMax
                    ? $"累积内功经验 {FormatDura1(item.Dura, item.DuraMax, noDisplayMaxDura)} 万"
                    : $"累积内功经验 {FormatDura1(item.Dura, item.DuraMax, noDisplayMaxDura)} 万(双击释放)");
                AddReleaseCostLine(lines, item.S.Need, item.S.Price);
                break;
            case 13:
                lines.Add($"恢复 {item.S.DuraMax} 点内力值");
                break;
            default:
                lines.Add($"使用 {FormatDura1000(item.Dura, item.DuraMax, noDisplayMaxDura)} 次");
                break;
        }
    }

    private static void AddSkillBookLines(List<string> lines, ClientStdItem std)
    {
        switch (std.Shape)
        {
            case 0:
                lines.Add("武士秘技");
                lines.Add($"需要等级 {std.DuraMax}");
                break;
            case 1:
                lines.Add("法师秘技");
                lines.Add($"需要等级 {std.DuraMax}");
                break;
            case 2:
                lines.Add("道士秘技");
                lines.Add($"需要等级 {std.DuraMax}");
                break;
            case 3:
                lines.Add("合击秘技");
                lines.Add($"需要等级 {std.DuraMax}");
                break;
            case 4:
                lines.Add("战士、魔法师、道士均可学习");
                lines.Add($"需要内功等级 {std.DuraMax}");
                break;
            case 99:
                lines.Add("战士、魔法师、道士均可学习");
                if (std.AniCount == 0)
                    lines.Add($"需要等级 {std.DuraMax}");
                else if (std.AniCount == 1)
                    lines.Add($"需要内功等级 {std.DuraMax}");
                break;
        }
    }

    private static void AddStdMode7DuraLines(List<string> lines, ClientItem item, bool noDisplayMaxDura)
    {
        if (item.S.DuraMax <= 0)
            return;

        string? text = item.S.Shape switch
        {
            0 => $"使用 {FormatDura1000(item.Dura, item.DuraMax, noDisplayMaxDura)} 次",
            1 => $"HP {FormatDura1000(item.Dura, item.DuraMax, noDisplayMaxDura)} 万",
            2 => $"MP {FormatDura1000(item.Dura, item.DuraMax, noDisplayMaxDura)} 万",
            3 => $"HPMP {FormatDura1000(item.Dura, item.DuraMax, noDisplayMaxDura)} 万",
            4 => $"累积经验 {FormatDura1(item.Dura, item.DuraMax, noDisplayMaxDura)} 万",
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(text))
            lines.Add(text);
    }

    private static void AddReleaseCostLine(List<string> lines, int need, int price)
    {
        string? text = need switch
        {
            1 => $"释放需要金币:{price}",
            2 => $"释放需要元宝:{price}",
            3 => $"释放需要金刚石:{price}",
            4 => $"释放需要灵符:{price}",
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(text))
            lines.Add(text);
    }

    private static void AddNeedLine(List<string> lines, int need, int needLevel)
    {
        lines.Add(FormatNeedLine(need, needLevel));
    }

    private static void AddWeightLine(List<string> lines, int weight)
    {
        lines.Add($"重量 {weight}");
    }

    private static void AddStackWeightLines(List<string> lines, ClientItem item)
    {
        if (item.S.Overlap == 1)
        {
            lines.Add($"重量 {item.Dura / 10}");
            lines.Add($"数量 {item.Dura}");
        }
        else if (item.S.Overlap == 2)
        {
            lines.Add($"重量 {item.S.Weight * item.Dura}");
            lines.Add($"数量 {item.Dura}");
        }
        else
        {
            AddWeightLine(lines, item.S.Weight);
        }
    }

    private static void AddDuraLine(List<string> lines, ushort dura, ushort maxDura, bool noDisplayMaxDura)
    {
        lines.Add(FormatDuraLine(dura, maxDura, noDisplayMaxDura));
    }

    private static void AddWeaponAttributeLines(List<string> lines, ClientStdItem std)
    {
        AddPackedRangeLine(lines, "攻击", std.DC, std.AddOnAt(0));
        AddPackedRangeLine(lines, "魔法", std.MC, std.AddOnAt(1));
        AddPackedRangeLine(lines, "道术", std.SC, std.AddOnAt(2));
    }

    private static void AddEquipmentAttributeLines(List<string> lines, ClientStdItem std)
    {
        AddPackedRangeLine(lines, "防御", std.AC, std.AddOnAt(0));
        AddPackedRangeLine(lines, "魔防", std.MAC, std.AddOnAt(1));
        AddPackedRangeLine(lines, "攻击", std.DC, std.AddOnAt(2));
        AddPackedRangeLine(lines, "魔法", std.MC, std.AddOnAt(3));
        AddPackedRangeLine(lines, "道术", std.SC, std.AddOnAt(4));
    }

    private static void AddFallbackAttributeLines(List<string> lines, ClientStdItem std)
    {
        AddPackedRangeLine(lines, "防御", std.AC);
        AddPackedRangeLine(lines, "魔防", std.MAC);
        AddPackedRangeLine(lines, "攻击", std.DC);
        AddPackedRangeLine(lines, "魔法", std.MC);
        AddPackedRangeLine(lines, "道术", std.SC);
    }

    private static void AddReserveHpMpLines(List<string> lines, ClientStdItem std)
    {
        byte hp = std.ReserveAt(7);
        if (hp > 0)
            lines.Add($"体力值 +{hp * 100}");

        byte mp = std.ReserveAt(8);
        if (mp > 0)
            lines.Add($"魔法值 +{mp * 100}");
    }

    private static void AddWeaponExtraLines(List<string> lines, ClientStdItem std)
    {
        if (std.Source <= -1 && std.Source >= -50)
            lines.Add($"神圣 +{-std.Source}");
        else if (std.Source <= -51 && std.Source >= -100)
            lines.Add($"神圣 -{-std.Source - 50}");
        else if (std.Source > 0)
            lines.Add($"强度 {std.Source} (+{std.AddOnAt(7)})");

        int accuracy = HiWord(std.AC);
        if (accuracy > 0)
            lines.Add(AppendAddOn($"准确 +{accuracy}", std.AddOnAt(5)));

        int attackSpeed = HiWord(std.MAC);
        if (attackSpeed > 0)
            lines.Add(FormatAttackSpeedLine(attackSpeed, std.AddOnAt(6)));

        int luck = LoWord(std.AC);
        if (luck > 0)
            lines.Add(AppendAddOn($"幸运 +{luck}", std.AddOnAt(3)));

        int curse = LoWord(std.MAC);
        if (curse > 0)
            lines.Add(AppendAddOn($"诅咒 +{curse}", std.AddOnAt(4)));
    }

    private static void AddCommonEquipmentExtraLines(List<string> lines, ClientStdItem std)
    {
        if (std.UniqueItem > 0)
            lines.Add($"内功恢复速度 +{std.UniqueItem}%");

        int itemSetLow = std.ItemSet & 0xFF;
        if (itemSetLow > 0)
            lines.Add($"暴击 +{itemSetLow}");

        int itemSetHigh = (std.ItemSet >> 8) & 0xFF;
        if (itemSetHigh > 0)
            lines.Add($"击杀爆率 +{itemSetHigh}%");

        if (std.ItemType != 0)
            lines.Add($"防爆 +{std.ItemType}%");
    }

    private static void AddEquipmentReservedSpecialLines(List<string> lines, ClientStdItem std)
    {
        if (std.Reserved == 0)
            return;

        if (std.Shape == 190)
            lines.Add($"吸血 +{std.Reserved}");

        if (std.Shape == 191)
            lines.Add($"内伤 +{std.Reserved}");

        if (std.Source == 10)
            lines.Add($"麻痹抗性 +{std.Reserved}%");

        if (std.Source == 11)
            lines.Add($"特殊技能冷却 -{std.Reserved}秒");
    }

    private static void AddPackedRangeLine(List<string> lines, string label, int packed, int addOn = 0)
    {
        if (packed <= 0)
            return;

        int low = LoWord(packed);
        int high = HiWord(packed);
        if (high == 0)
            high = low;

        lines.Add(AppendAddOn($"{label} {low}-{high}", addOn));
    }

    private static string AppendAddOn(string text, int addOn) =>
        addOn > 0 ? $"{text} (+{addOn})" : text;

    private static string FormatAttackSpeedLine(int attackSpeed, int addOn)
    {
        if (attackSpeed > 10)
        {
            string text = $"攻击速度 +{attackSpeed - 10}";
            if (addOn <= 0)
                return text;

            int displayAddOn = addOn > 10 ? addOn - 10 : addOn;
            return $"{text} (+{displayAddOn})";
        }

        string negativeText = $"攻击速度 -{attackSpeed}";
        return addOn > 0 ? $"{negativeText} (-{addOn})" : negativeText;
    }

    private static bool IsEquipmentLike(byte stdMode) =>
        stdMode is >= 10 and <= 13 or >= 15 and <= 24 or >= 26 and <= 30;

    private static bool IsReservedStarWeapon(ClientStdItem std) =>
        std.StdMode is 5 or 6 && (std.Reserved & 0x01) != 0;

    private static string FormatDura1000(ushort dura, ushort maxDura, bool noDisplayMaxDura) =>
        noDisplayMaxDura
            ? RoundDiv(dura, 1000).ToString()
            : $"{RoundDiv(dura, 1000)}/{RoundDiv(maxDura, 1000)}";

    private static string FormatDura100(ushort dura, ushort maxDura, bool noDisplayMaxDura) =>
        noDisplayMaxDura
            ? RoundDiv(dura, 100).ToString()
            : $"{RoundDiv(dura, 100)}/{RoundDiv(maxDura, 100)}";

    private static string FormatDura1(ushort dura, ushort maxDura, bool noDisplayMaxDura) =>
        noDisplayMaxDura ? dura.ToString() : $"{dura}/{maxDura}";

    private static int RoundDiv(int value, int divisor) =>
        (int)Math.Round(value / (double)divisor, MidpointRounding.ToEven);

    private static int LoWord(int value) => value & 0xFFFF;

    private static int HiWord(int value) => (value >> 16) & 0xFFFF;
}
