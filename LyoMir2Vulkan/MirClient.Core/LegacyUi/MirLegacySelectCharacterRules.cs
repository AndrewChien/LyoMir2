namespace MirClient.Core.LegacyUi;

public static class MirLegacySelectCharacterRules
{
    public const string StartNoCharacterMessage = "开始游戏前你应该先创建一个新角色！\\点击<创建角色>按钮创建一个游戏角色。";
    public const string CreateCharacterFullMessage = "一个帐号最多只能创建 2 个游戏角色！";
    public const string DeleteCharacterFailureMessage = "[错误信息] 删除游戏角色时出现错误！";
    public const string QueryCharactersFailureMessage = "服务器认证失败！";
    public const string QueryDeletedCharactersFailureMessage = "[失败] 没有找到被删除的角色";

    public const byte CreateCharacterDefaultJob = 0;
    public const byte CreateCharacterDefaultSex = 0;
    public const byte CreateCharacterPreviewHair = 0;
    public const int CreateCharacterRandomHairCount = 5;
    public const long RestoreDeletedQueryThrottleMs = 3000;

    public const int DeletedCharacterListLeft = 35;
    public const int DeletedCharacterListRight = 218;
    public const int DeletedCharacterListTop = 125;
    public const int DeletedCharacterListLineHeight = 13;
    public const int DeletedCharacterListMaxVisibleRows = 15;
    public const int DeletedCharacterSelectedMarkerLeft = 24;
    public const string DeletedCharacterSelectedMarker = "\u221A";
    public const int DeletedCharacterNameTextLeft = 35;
    public const int DeletedCharacterLevelTextLeft = 120;
    public const int DeletedCharacterJobTextLeft = 164;
    public const int DeletedCharacterSexTextLeft = 208;
    public const int DeletedCharacterNormalTextTColor = 0xFFFFFF;
    public const int DeletedCharacterSelectedTextTColor = 0x0000FF;

    public static int MoveSelection(int currentIndex, int count, int delta)
    {
        if (count <= 0)
            return -1;

        return Math.Clamp(currentIndex + delta, 0, count - 1);
    }

    public static bool CanSelectCharacter(bool selected, bool valid, bool freezeState)
    {
        return !selected && valid && freezeState;
    }

    public static int ResolveStartCharacterSlot(
        bool slot0Valid,
        bool slot0Selected,
        bool slot1Valid,
        bool slot1Selected,
        bool startButtonLocked)
    {
        if (startButtonLocked)
            return -1;

        int slotIndex = -1;
        if (slot0Valid && slot0Selected)
            slotIndex = 0;
        if (slot1Valid && slot1Selected)
            slotIndex = 1;

        return slotIndex;
    }

    public static bool CanStartSelectedCharacter(
        bool slot0Valid,
        bool slot0Selected,
        bool slot1Valid,
        bool slot1Selected,
        bool startButtonLocked)
    {
        return ResolveStartCharacterSlot(slot0Valid, slot0Selected, slot1Valid, slot1Selected, startButtonLocked) >= 0;
    }

    public static bool CanStartCharacterSlot(bool valid, bool selected, bool startButtonLocked)
    {
        return !startButtonLocked && valid && selected;
    }

    public static int ResolveCreateCharacterSlot(bool slot0Valid, bool slot1Valid)
    {
        if (!slot0Valid)
            return 0;
        if (!slot1Valid)
            return 1;
        return -1;
    }

    public static bool ShouldSubmitCreateCharacterName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name?.Trim());
    }

    public static bool TrySelectCreateCharacterJob(int job, byte currentJob, out byte selectedJob)
    {
        selectedJob = currentJob;
        if (job is < 0 or > 2 || currentJob == job)
            return false;

        selectedJob = (byte)job;
        return true;
    }

    public static bool TrySelectCreateCharacterSex(int sex, byte currentSex, out byte selectedSex)
    {
        selectedSex = currentSex;
        if (sex is < 0 or > 1 || currentSex == sex)
            return false;

        selectedSex = (byte)sex;
        return true;
    }

    public static byte GetCreateCharacterHairFromRandomValue(int randomValue)
    {
        if ((uint)randomValue >= CreateCharacterRandomHairCount)
            throw new ArgumentOutOfRangeException(nameof(randomValue));

        return (byte)(1 + randomValue);
    }

    public static byte RollCreateCharacterHair(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        return GetCreateCharacterHairFromRandomValue(random.Next(CreateCharacterRandomHairCount));
    }

    public static int ResolveDeleteCharacterSlot(
        bool slot0Valid,
        bool slot0Selected,
        bool slot0FreezeState,
        string? slot0Name,
        bool slot1Valid,
        bool slot1Selected,
        bool slot1FreezeState,
        string? slot1Name)
    {
        int slotIndex = 0;
        if (slot0Valid && slot0Selected)
            slotIndex = 0;
        if (slot1Valid && slot1Selected)
            slotIndex = 1;

        return slotIndex == 0
            ? CanDeleteCharacter(slot0Valid, slot0FreezeState, slot0Name) ? 0 : -1
            : CanDeleteCharacter(slot1Valid, slot1FreezeState, slot1Name) ? 1 : -1;
    }

    public static bool CanDeleteCharacter(bool valid, bool freezeState, string? name)
    {
        return valid && !freezeState && !string.IsNullOrWhiteSpace(name);
    }

    public static string FormatDeleteCharacterConfirmMessage(string characterName)
    {
        return $"\"{characterName.Trim()}\" 是否确认删除此游戏角色？";
    }

    public static bool CanSendRestoreDeletedQuery(long nowMs, long lastSendMs)
    {
        return nowMs - lastSendMs > RestoreDeletedQueryThrottleMs;
    }

    public static int GetDeletedCharacterTextTColor(bool selected) =>
        selected ? DeletedCharacterSelectedTextTColor : DeletedCharacterNormalTextTColor;

    public static string GetRestoreDeletedCharacterFailureMessage(int code) =>
        code switch
        {
            2 => "[失败] 角色并未被删除",
            3 => "[失败] 你最多只能为一个帐号设置2个角色",
            4 => QueryDeletedCharactersFailureMessage,
            5 => "[失败] 角色已被删除",
            _ => "[失败] 角色数据读取失败，请稍候再试"
        };

    public static int ResolveDeletedCharacterIndex(int localX, int localY, int topIndex, int count)
    {
        if (count <= 0)
            return -1;
        if (localX < DeletedCharacterListLeft || localX > DeletedCharacterListRight || localY < DeletedCharacterListTop)
            return -1;

        topIndex = Math.Max(0, topIndex);
        int row = (localY - DeletedCharacterListTop) / DeletedCharacterListLineHeight;
        if (row >= GetDeletedCharacterVisibleRowCount(count, topIndex))
            return -1;

        int index = row + topIndex;
        return index >= 0 && index < count ? index : -1;
    }

    public static int GetDeletedCharacterVisibleRowCount(int count)
    {
        return Math.Min(DeletedCharacterListMaxVisibleRows, Math.Max(0, count));
    }

    public static int GetDeletedCharacterVisibleRowCount(int count, int topIndex)
    {
        return Math.Min(DeletedCharacterListMaxVisibleRows, Math.Max(0, count - Math.Max(0, topIndex)));
    }
}
