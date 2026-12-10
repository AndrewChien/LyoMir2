using System.Collections.Concurrent;
using SystemModule;

namespace GameSvr
{
    internal enum RobotHumDataLoadStatus
    {
        Success = 1,
        InvalidIdentity = -1,
        ReadFailed = -2,
        CharacterNotFound = -3,
        TransportUnavailable = -4,
        TimedOut = -5,
        UnexpectedResponse = -6,
        InvalidPayload = -7
    }

    internal static class RobotHumDataLoadStatusExtensions
    {
        internal static bool IsTransient(this RobotHumDataLoadStatus status) => status is
            RobotHumDataLoadStatus.ReadFailed
            or RobotHumDataLoadStatus.TransportUnavailable
            or RobotHumDataLoadStatus.TimedOut
            or RobotHumDataLoadStatus.UnexpectedResponse;
    }

    public class HumDataService
    {
        private static readonly ConcurrentDictionary<int, RequestServerPacket> _receivedMap = new ConcurrentDictionary<int, RequestServerPacket>();

        public static bool DBSocketConnected()
        {
            return DbSocketConnectedOverrideForValidation?.Invoke()
                ?? M2Share.DataServer?.IsConnectedForValidation == true;
        }

        public static void AddToProcess(int queryId, RequestServerPacket data)
        {
            _receivedMap.TryAdd(queryId, data);
        }

        internal static void ClearReceivedPacketsForValidation()
        {
            _receivedMap.Clear();
        }

        internal static Func<string, string, string, int, THumDataInfo> RobotLoadOverrideForValidation { get; set; }

        internal static Func<string, string, string, int, RobotHumDataLoadStatus> RobotLoadStatusOverrideForValidation { get; set; }

        internal static Func<bool> DbSocketConnectedOverrideForValidation { get; set; }

        internal static Func<string, string, int, THumDataInfo, bool> SaveOverrideForValidation { get; set; }

        internal static Func<MarketAssetTransactionPacket, bool> MarketAssetTransactionOverrideForValidation { get; set; }

        internal static bool HasRobotLoadOverrideForValidation => RobotLoadOverrideForValidation != null;

        private static bool GetDBSockMsg(int nQueryID, ref int nIdent, ref int nRecog, ref byte[] data, int dwTimeOut, bool boLoadRcd)
        {
            bool result = false;
            bool boLoadDBOK = false;
            RequestServerPacket respPack = null;
            const string sLoadDBTimeOut = "[RunDB] 读取人物数据超时...";
            const string sSaveDBTimeOut = "[RunDB] 保存人物数据超时...";
            var dwTimeOutTick = HUtil32.GetTickCount();
            while (true)
            {
                if ((HUtil32.GetTickCount() - dwTimeOutTick) > dwTimeOut)
                {
                    Console.WriteLine("获取DBServer消息超时...");
                    break;
                }
                HUtil32.EnterCriticalSection(M2Share.UserDBSection);
                try
                {
                    if (_receivedMap.ContainsKey(nQueryID))
                    {
                        respPack = _receivedMap[nQueryID];
                        if (respPack == null)
                        {
                            Thread.Sleep(1);
                            continue;
                        }
                    }
                    else
                    {
                        Thread.Sleep(1);
                        continue;
                    }
                }
                finally
                {
                    HUtil32.LeaveCriticalSection(M2Share.UserDBSection);
                }
                if (respPack.PacketLen > 0)
                {
                    var serverPacket = ProtoBufDecoder.DeSerialize<ServerMessagePacket>(EDcode.DecodeBuff(respPack.Message));
                    if (serverPacket == null)
                    {
                        return false;
                    }
                    nIdent = serverPacket.Ident;
                    nRecog = serverPacket.Recog;
                    data = respPack.Packet;
                    boLoadDBOK = true;
                    result = true;
                    break;
                }
                Thread.Sleep(1);
            }
            if (!boLoadDBOK)
            {
                M2Share.ErrorMessage(boLoadRcd ? sLoadDBTimeOut : sSaveDBTimeOut);
            }
            if ((HUtil32.GetTickCount() - dwTimeOutTick) > M2Share.dwRunDBTimeMax)
            {
                M2Share.dwRunDBTimeMax = HUtil32.GetTickCount() - dwTimeOutTick;
            }
            return result;
        }

        public static bool LoadHumRcdFromDB(string sAccount, string sCharName, string sStr, ref THumDataInfo HumanRcd, int nCertCode)
        {
            return LoadHumRcdFromDB(sAccount, sCharName, sStr, ref HumanRcd, nCertCode, robotSessionLoad: false);
        }

        public static bool LoadRobotHumRcdFromDB(string sAccount, string sCharName, string sStr, ref THumDataInfo HumanRcd, int nCertCode)
        {
            return LoadRobotHumRcdFromDB(
                sAccount,
                sCharName,
                sStr,
                ref HumanRcd,
                nCertCode,
                out _);
        }

        internal static bool LoadRobotHumRcdFromDB(
            string sAccount,
            string sCharName,
            string sStr,
            ref THumDataInfo HumanRcd,
            int nCertCode,
            out RobotHumDataLoadStatus loadStatus)
        {
            var overrideLoader = RobotLoadOverrideForValidation;
            var overrideStatus = RobotLoadStatusOverrideForValidation;
            if (overrideLoader != null || overrideStatus != null)
            {
                HumanRcd = overrideLoader?.Invoke(sAccount, sCharName, sStr, nCertCode) ?? new THumDataInfo();
                loadStatus = overrideStatus?.Invoke(sAccount, sCharName, sStr, nCertCode)
                    ?? (HumanRcd?.Data != null
                        ? RobotHumDataLoadStatus.Success
                        : RobotHumDataLoadStatus.CharacterNotFound);
                if (loadStatus == RobotHumDataLoadStatus.Success && HumanRcd?.Data == null)
                {
                    loadStatus = RobotHumDataLoadStatus.InvalidPayload;
                }
                return loadStatus == RobotHumDataLoadStatus.Success;
            }

            return LoadHumRcdFromDB(
                sAccount,
                sCharName,
                sStr,
                ref HumanRcd,
                nCertCode,
                robotSessionLoad: true,
                out loadStatus);
        }

        private static bool LoadHumRcdFromDB(string sAccount, string sCharName, string sStr, ref THumDataInfo HumanRcd, int nCertCode, bool robotSessionLoad)
        {
            return LoadHumRcdFromDB(
                sAccount,
                sCharName,
                sStr,
                ref HumanRcd,
                nCertCode,
                robotSessionLoad,
                out _);
        }

        private static bool LoadHumRcdFromDB(
            string sAccount,
            string sCharName,
            string sStr,
            ref THumDataInfo HumanRcd,
            int nCertCode,
            bool robotSessionLoad,
            out RobotHumDataLoadStatus loadStatus)
        {
            bool result = false;
            loadStatus = RobotHumDataLoadStatus.UnexpectedResponse;
            HumanRcd = new THumDataInfo();
            var loadHum = new LoadHumDataPacket()
            {
                sAccount = sAccount,
                sChrName = sCharName,
                sUserAddr = sStr,
                nSessionID = nCertCode,
                boRobotSessionLoad = robotSessionLoad
            };
            if (LoadRcd(loadHum, ref HumanRcd, out loadStatus))
            {
                if (HumanRcd?.Data == null)
                {
                    loadStatus = RobotHumDataLoadStatus.InvalidPayload;
                    M2Share.ErrorMessage($"[RunDB] 读取人物({sCharName})数据失败，DBSvr 返回空角色数据。");
                    M2Share.g_Config.nLoadDBCount++;
                    return false;
                }

                HumanRcd.Data.sCharName = sCharName;
                HumanRcd.Data.sAccount = sAccount;
                if (HumanRcd.Data.sCharName == sCharName && (HumanRcd.Data.sAccount == "" || HumanRcd.Data.sAccount == sAccount))
                {
                    result = true;
                    loadStatus = RobotHumDataLoadStatus.Success;
                }
                else
                {
                    loadStatus = RobotHumDataLoadStatus.InvalidPayload;
                }
            }
            M2Share.g_Config.nLoadDBCount++;
            return result;
        }

        /// <summary>
        /// 保存玩家数据到DB
        /// </summary>
        /// <returns></returns>
        public static bool SaveHumRcdToDB(string sAccount, string sCharName, int nSessionID, THumDataInfo HumanRcd)
        {
            M2Share.g_Config.nSaveDBCount++;
            Func<string, string, int, THumDataInfo, bool> saveOverride = SaveOverrideForValidation;
            if (saveOverride != null)
            {
                return saveOverride(sAccount, sCharName, nSessionID, HumanRcd);
            }

            return SaveRcd(sAccount, sCharName, nSessionID, HumanRcd);
        }

        internal static bool ApplyMarketAssetTransaction(MarketAssetTransactionPacket transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            Func<MarketAssetTransactionPacket, bool> transactionOverride = MarketAssetTransactionOverrideForValidation;
            if (transactionOverride != null)
            {
                return transactionOverride(transaction);
            }

            int ident = 0;
            int recog = 0;
            byte[] data = null;
            int queryId = GetQueryID(M2Share.g_Config);
            var packet = new ServerMessagePacket(Grobal2.DB_APPLYMARKETASSETTRANSACTION, 0, 0, 0, 0);
            if (M2Share.DataServer == null || !M2Share.DataServer.SendRequest(queryId, packet, transaction))
            {
                return false;
            }

            return GetDBSockMsg(queryId, ref ident, ref recog, ref data, 5000, false)
                && ident == Grobal2.DBR_APPLYMARKETASSETTRANSACTION
                && recog == 1;
        }

        public static bool RenameHumRcdInDB(string oldName, string newName, out int playerId, out string message)
        {
            playerId = 0;
            message = string.Empty;
            int nIdent = 0;
            int nRecog = 0;
            byte[] data = null;
            int nQueryID = GetQueryID(M2Share.g_Config);
            var packet = new ServerMessagePacket(Grobal2.DB_RENAMEHUMANRCD, 0, 0, 0, 0);
            var renamePacket = new RenameHumDataPacket
            {
                sOldCharName = oldName,
                sNewCharName = newName
            };

            if (M2Share.DataServer != null && M2Share.DataServer.SendRequest(nQueryID, packet, renamePacket))
            {
                if (GetDBSockMsg(nQueryID, ref nIdent, ref nRecog, ref data, 5000, false))
                {
                    if (nIdent == Grobal2.DBR_RENAMEHUMANRCD)
                    {
                        var responsePacket = data == null || data.Length == 0
                            ? null
                            : ProtoBufDecoder.DeSerialize<RenameHumDataResponsePacket>(EDcode.DecodeBuff(data));
                        playerId = responsePacket?.nPlayerId ?? 0;
                        message = responsePacket?.sMessage ?? string.Empty;
                        return nRecog == 1;
                    }

                    message = "[RunDB] 改名响应类型错误";
                }
                else
                {
                    message = "[RunDB] 改名请求超时";
                }
            }
            else
            {
                message = "DBSvr链接丢失，请确认DBSvr服务状态是否正常。";
                Console.WriteLine(message);
            }

            return false;
        }

        private static bool SaveRcd(string sAccount, string sCharName, int nSessionID, THumDataInfo HumanRcd)
        {
            int nIdent = 0;
            int nRecog = 0;
            byte[] data = null;
            int nQueryID = GetQueryID(M2Share.g_Config);
            bool result = false;
            var packet = new ServerMessagePacket(Grobal2.DB_SAVEHUMANRCD, nSessionID, 0, 0, 0);
            var saveHumData = new SaveHumDataPacket();
            saveHumData.sAccount = sAccount;
            saveHumData.sCharName = sCharName;
            saveHumData.HumDataInfo = HumanRcd;
            if (M2Share.DataServer != null && M2Share.DataServer.SendRequest(nQueryID, packet, saveHumData))
            {
                if (GetDBSockMsg(nQueryID, ref nIdent, ref nRecog, ref data, 5000, false))
                {
                    if (nIdent == Grobal2.DBR_SAVEHUMANRCD && nRecog == 1)
                    {
                        result = true;
                    }
                    else
                    {
                        M2Share.ErrorMessage($"[RunDB] 保存人物({sCharName})数据失败");
                    }
                }
            }
            else
            {
                Console.WriteLine("DBSvr链接丢失，请确认DBSvr服务状态是否正常。");
            }
            return result;
        }

        private static bool LoadRcd(
            LoadHumDataPacket loadHuman,
            ref THumDataInfo HumanRcd,
            out RobotHumDataLoadStatus loadStatus)
        {
            bool result = false;
            loadStatus = RobotHumDataLoadStatus.TransportUnavailable;
            int nIdent = 0;
            int nRecog = 0;
            byte[] humRespData = null;
            int nQueryID = GetQueryID(M2Share.g_Config);
            var packet = new ServerMessagePacket(Grobal2.DB_LOADHUMANRCD, 0, 0, 0, 0);
            if (M2Share.DataServer != null && M2Share.DataServer.SendRequest(nQueryID, packet, loadHuman))
            {
                loadStatus = RobotHumDataLoadStatus.TimedOut;
                if (GetDBSockMsg(nQueryID, ref nIdent, ref nRecog, ref humRespData, 5000, true))
                {
                    loadStatus = RobotHumDataLoadStatus.UnexpectedResponse;
                    if (nIdent == Grobal2.DBR_LOADHUMANRCD)
                    {
                        if (nRecog == 1)
                        {
                            humRespData = EDcode.DecodeBuff(humRespData);
                            var responsePacket = ProtoBufDecoder.DeSerialize<LoadHumanRcdResponsePacket>(humRespData);
                            var sDBCharName = responsePacket == null
                                ? string.Empty
                                : EDcode.DeCodeString(responsePacket.sChrName);
                            if (sDBCharName == loadHuman.sChrName && responsePacket?.HumDataInfo != null)
                            {
                                HumanRcd = responsePacket.HumDataInfo;
                                result = true;
                                loadStatus = RobotHumDataLoadStatus.Success;
                            }
                            else
                            {
                                loadStatus = RobotHumDataLoadStatus.InvalidPayload;
                            }
                        }
                        else
                        {
                            loadStatus = nRecog switch
                            {
                                -1 => RobotHumDataLoadStatus.InvalidIdentity,
                                -2 => RobotHumDataLoadStatus.ReadFailed,
                                -3 => RobotHumDataLoadStatus.CharacterNotFound,
                                _ => RobotHumDataLoadStatus.UnexpectedResponse
                            };
                        }
                    }
                }
            }
            else
            {
                Console.WriteLine("DBSvr链接丢失，请确认DBSvr服务状态是否正常。");
            }
            return result;
        }

        private static int GetQueryID(GameSvrConfig Config)
        {
            Config.nDBQueryID++;
            if (Config.nDBQueryID > int.MaxValue - 1)
            {
                Config.nDBQueryID = 1;
            }
            return Config.nDBQueryID;
        }
    }
}

