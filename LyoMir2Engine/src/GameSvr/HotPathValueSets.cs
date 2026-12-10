using SystemModule;

namespace GameSvr;

/// <summary>
/// 核心 Tick 与机器人决策路径使用的无分配值集合判断。
/// </summary>
internal static class HotPathValueSets
{
    public static bool IsProjectileMagic(int magicId) =>
        magicId == SpellsDef.SKILL_FIREBALL
        || magicId == SpellsDef.SKILL_FIREBALL2
        || magicId == SpellsDef.SKILL_FIRECHARM;

    public static bool IsFireballMagic(int magicId) =>
        magicId == SpellsDef.SKILL_FIREBALL
        || magicId == SpellsDef.SKILL_FIREBALL2;

    public static bool IsLongRangeRobotMagic(int magicId) => magicId is 60 or 61 or 62;

    public static bool IsEquipmentValueMode(int stdMode) =>
        stdMode is 15 or 19 or 20 or 21 or 22 or 23 or 24 or 26;

    public static bool IsAccessoryMode(int stdMode) =>
        stdMode is 19 or 20 or 21 or 22 or 23 or 24 or 26;

    public static bool IsPlayerRace(int raceServer) =>
        raceServer == Grobal2.RC_PLAYOBJECT || raceServer == Grobal2.RC_PLAYCLONE;

    public static bool IsSpecialWeaponVisual(int value) => value is 114 or 160 or 161 or 162;

    public static bool IsRobotObstacleRace(int raceServer) =>
        raceServer is 91 or 92 or 97 or 101 or 102 or 104;

    public static bool IsRobotExcludedTargetRace(int raceServer) =>
        raceServer is 55 or 79 or 109 or 110 or 111 or 128 or 143 or 145 or 147 or 151 or 153 or 156;
}
