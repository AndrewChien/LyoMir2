using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class CastleConfManager : IniFile
    {
        public CastleConfManager(string fileName) : base(fileName)
        {
            Load();
        }

        public void LoadConfig(TUserCastle userCastle)
        {
            var mapSplit = new[] { ',' };
            userCastle.m_sName = ReadString("Setup", "CastleName", userCastle.m_sName);
            string ownerGuildName = ReadString("Setup", "OwnGuild", "");
            DateTime changeDate = ReadDateTime("Setup", "ChangeDate", DateTime.Now);
            userCastle.ApplyOwnershipLoad(
                ownerGuildName,
                changeDate,
                M2Share.GuildManager.FindGuild(ownerGuildName));
            userCastle.ApplyWarMetadataLoad(ReadDateTime("Setup", "WarDate", DateTime.Now));
            userCastle.m_IncomeToday = ReadDateTime("Setup", "IncomeToday", DateTime.Now);
            userCastle.ApplyTreasuryLoad(
                ReadInteger("Setup", "TotalGold", 0),
                ReadInteger("Setup", "TodayIncome", 0));
            var sMapList = ReadString("Defense", "CastleMapList", "");
            var sMap = string.Empty;
            if (!string.IsNullOrEmpty(sMapList))
            {
                while (!string.IsNullOrEmpty(sMapList))
                {
                    sMapList = HUtil32.GetValidStr3(sMapList, ref sMap, mapSplit);
                    if (sMap == "") break;
                    userCastle.m_EnvirList.Add(sMap);
                }
            }
            for (var i = 0; i < userCastle.m_EnvirList.Count; i++)
            {
                userCastle.m_EnvirList[i] = M2Share.MapManager.FindMap(userCastle.m_EnvirList[i]).sMapName;
            }
            userCastle.m_sMapName = ReadString("Defense", "CastleMap", "3");
            userCastle.m_sHomeMap = ReadString("Defense", "CastleHomeMap", userCastle.m_sHomeMap);
            userCastle.m_nHomeX = ReadInteger("Defense", "CastleHomeX", userCastle.m_nHomeX);
            userCastle.m_nHomeY = ReadInteger("Defense", "CastleHomeY", userCastle.m_nHomeY);
            userCastle.m_nWarRangeX = ReadInteger("Defense", "CastleWarRangeX", userCastle.m_nWarRangeX);
            userCastle.m_nWarRangeY = ReadInteger("Defense", "CastleWarRangeY", userCastle.m_nWarRangeY);
            userCastle.m_sPalaceMap = ReadString("Defense", "CastlePlaceMap", userCastle.m_sPalaceMap);
            userCastle.m_sSecretMap = ReadString("Defense", "CastleSecretMap", userCastle.m_sSecretMap);
            userCastle.m_nPalaceDoorX = ReadInteger("Defense", "CastlePalaceDoorX", 631);
            userCastle.m_nPalaceDoorY = ReadInteger("Defense", "CastlePalaceDoorY", 274);
            var mainDoor = new CastleDefenseUnitLayout(
                Read<short>("Defense", "MainDoorX", (short)672),
                Read<short>("Defense", "MainDoorY", (short)330),
                ReadString("Defense", "MainDoorName", "沙巴克城门"),
                Read<ushort>("Defense", "MainDoorHP", (short)2000),
                ReadBool("Defense", "MainDoorOpen", true));
            var leftWall = new CastleDefenseUnitLayout(
                Read<short>("Defense", "LeftWallX", (short)624),
                Read<short>("Defense", "LeftWallY", (short)278),
                ReadString("Defense", "LeftWallName", "沙巴克左城墙"),
                Read<ushort>("Defense", "LeftWallHP", (short)2000));
            var centerWall = new CastleDefenseUnitLayout(
                Read<short>("Defense", "CenterWallX", (short)627),
                Read<short>("Defense", "CenterWallY", (short)278),
                ReadString("Defense", "CenterWallName", "沙巴克中城墙"),
                Read<ushort>("Defense", "CenterWallHP", (short)2000));
            var rightWall = new CastleDefenseUnitLayout(
                Read<short>("Defense", "RightWallX", (short)634),
                Read<short>("Defense", "RightWallY", (short)271),
                ReadString("Defense", "RightWallName", "沙巴克右城墙"),
                Read<ushort>("Defense", "RightWallHP", (short)2000));
            var archers = new CastleDefenseUnitLayout[Castle.MAXCASTLEARCHER];
            for (var i = 0; i < archers.Length; i++)
            {
                var archerIndex = i + 1;
                archers[i] = new CastleDefenseUnitLayout(
                    Read<short>("Defense", "Archer_" + archerIndex + "_X", (short)0),
                    Read<short>("Defense", "Archer_" + archerIndex + "_Y", (short)0),
                    ReadString("Defense", "Archer_" + archerIndex + "_Name", "弓箭手"),
                    Read<ushort>("Defense", "Archer_" + archerIndex + "_HP", (short)2000));
            }

            var guards = new CastleDefenseUnitLayout[Castle.MAXCALSTEGUARD];
            for (var i = 0; i < guards.Length; i++)
            {
                var guardIndex = i + 1;
                guards[i] = new CastleDefenseUnitLayout(
                    Read<short>("Defense", "Guard_" + guardIndex + "_X", (short)0),
                    Read<short>("Defense", "Guard_" + guardIndex + "_Y", (short)0),
                    ReadString("Defense", "Guard_" + guardIndex + "_Name", "守卫"),
                    Read<ushort>("Defense", "Guard_" + guardIndex + "_HP", (short)2000));
            }
            userCastle.ApplyDefenseLayout(new CastleDefenseLayoutSnapshot(
                mainDoor,
                leftWall,
                centerWall,
                rightWall,
                archers,
                guards));
        }

        public void SaveConfig(TUserCastle userCastle)
        {
            var filePath = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sCastleDir, userCastle.m_sConfigDir);
            var sMapList = string.Empty;
            if (!Directory.Exists(filePath))
                Directory.CreateDirectory(filePath);
            if (M2Share.MapManager.GetMapOfServerIndex(userCastle.m_sMapName) != M2Share.nServerIndex) return;
            if (!string.IsNullOrEmpty(userCastle.m_sName))
            {
                WriteString("Setup", "CastleName", userCastle.m_sName);
            }
            CastleOwnershipSnapshot ownership = userCastle.GetOwnershipSnapshot();
            WriteString("Setup", "OwnGuild", ownership.OwnerGuildName);
            WriteDateTime("Setup", "ChangeDate", ownership.ChangeDate);
            WriteDateTime("Setup", "WarDate", userCastle.GetWarSnapshot().WarDate);
            WriteDateTime("Setup", "IncomeToday", userCastle.m_IncomeToday);
            CastleTreasurySnapshot treasury = userCastle.GetTreasurySnapshot();
            WriteInteger("Setup", "TotalGold", treasury.TotalGold);
            WriteInteger("Setup", "TodayIncome", treasury.TodayIncome);
            for (var i = 0; i < userCastle.m_EnvirList.Count; i++) sMapList = sMapList + userCastle.m_EnvirList[i] + ',';
            if (!string.IsNullOrEmpty(sMapList)) WriteString("Defense", "CastleMapList", sMapList);
            if (userCastle.m_sMapName != "") WriteString("Defense", "CastleMap", userCastle.m_sMapName);
            if (userCastle.m_sHomeMap != "") WriteString("Defense", "CastleHomeMap", userCastle.m_sHomeMap);
            if (userCastle.m_nHomeX != 0) WriteInteger("Defense", "CastleHomeX", userCastle.m_nHomeX);
            if (userCastle.m_nHomeY != 0) WriteInteger("Defense", "CastleHomeY", userCastle.m_nHomeY);
            if (userCastle.m_nWarRangeX != 0) WriteInteger("Defense", "CastleWarRangeX", userCastle.m_nWarRangeX);
            if (userCastle.m_nWarRangeY != 0) WriteInteger("Defense", "CastleWarRangeY", userCastle.m_nWarRangeY);
            if (userCastle.m_sPalaceMap != "") WriteString("Defense", "CastlePlaceMap", userCastle.m_sPalaceMap);
            if (userCastle.m_sSecretMap != "") WriteString("Defense", "CastleSecretMap", userCastle.m_sSecretMap);
            if (userCastle.m_nPalaceDoorX != 0) WriteInteger("Defense", "CastlePalaceDoorX", userCastle.m_nPalaceDoorX);
            if (userCastle.m_nPalaceDoorY != 0) WriteInteger("Defense", "CastlePalaceDoorY", userCastle.m_nPalaceDoorY);
            CastleDefenseLayoutSnapshot layout = userCastle.GetDefenseLayoutSnapshot();
            CastleDefenseRuntimeSnapshot runtime = userCastle.GetDefenseRuntimeSnapshot();
            if (layout.MainDoor.X != 0) WriteInteger("Defense", "MainDoorX", layout.MainDoor.X);
            if (layout.MainDoor.Y != 0) WriteInteger("Defense", "MainDoorY", layout.MainDoor.Y);
            if (layout.MainDoor.Name != "") WriteString("Defense", "MainDoorName", layout.MainDoor.Name);
            if (runtime.MainDoor.Exists)
            {
                WriteBool("Defense", "MainDoorOpen", runtime.MainDoor.IsOpened);
                WriteInteger("Defense", "MainDoorHP", runtime.MainDoor.CurrentHp);
            }
            WriteWall("LeftWall", layout.LeftWall, runtime.LeftWall);
            WriteWall("CenterWall", layout.CenterWall, runtime.CenterWall);
            WriteWall("RightWall", layout.RightWall, runtime.RightWall);
            for (var i = 0; i < layout.Archers.Count; i++)
            {
                WriteDefenseUnit("Archer_" + (i + 1), layout.Archers[i], runtime.Archers[i]);
            }

            for (var i = 0; i < layout.Guards.Count; i++)
            {
                WriteDefenseUnit("Guard_" + (i + 1), layout.Guards[i], runtime.Guards[i]);
            }
        }

        private void WriteWall(
            string prefix,
            CastleDefenseUnitLayout layout,
            CastleDefenseUnitRuntimeSnapshot runtime)
        {
            if (layout.X != 0) WriteInteger("Defense", prefix + "X", layout.X);
            if (layout.Y != 0) WriteInteger("Defense", prefix + "Y", layout.Y);
            if (layout.Name != "") WriteString("Defense", prefix + "Name", layout.Name);
            if (runtime.Exists) WriteInteger("Defense", prefix + "HP", runtime.CurrentHp);
        }

        private void WriteDefenseUnit(
            string prefix,
            CastleDefenseUnitLayout layout,
            CastleDefenseUnitRuntimeSnapshot runtime)
        {
            if (layout.X != 0) WriteInteger("Defense", prefix + "_X", layout.X);
            if (layout.Y != 0) WriteInteger("Defense", prefix + "_Y", layout.Y);
            if (layout.Name != "") WriteString("Defense", prefix + "_Name", layout.Name);
            WriteInteger("Defense", prefix + "_HP", runtime.Exists ? runtime.CurrentHp : 0);
        }
    }
}
