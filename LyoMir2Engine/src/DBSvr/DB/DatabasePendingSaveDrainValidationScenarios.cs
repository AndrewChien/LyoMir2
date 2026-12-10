using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    internal static class DatabasePendingSaveDrainValidationScenarios
    {
        public static int Validate(Action<string> log)
        {
            log ??= _ => { };

            try
            {
                log("[DBSaveDrain] 开始验证 DBSvr pending DB 写入 drain。");
                ValidatePendingHumDataSave();
                ValidateHumDataSaveCorePath();
                ValidateHumDataSaveTcpPacketPath();
                ValidateHumDataSaveFailureDuringDrain();
                ValidateRejectNewHumDataSaveAfterStop();
                ValidateGateMessageQueueDrain();
                ValidateGateNewCharacterCorePath();
                ValidateGateNewCharacterLimitIgnoresSelGateId();
                ValidateDrainReportSummary();
                log("[DBSaveDrain] 通过: DBSvr 角色保存 pending、保存核心路径、TCP 保存封包、保存失败、停服后拒绝新写入、网关建角核心路径、网关消息队列 drain 和统一汇总均已验证。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[DBSaveDrain] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
        }

        private static void ValidatePendingHumDataSave()
        {
            var service = CreateHumDataService();

            Require(service.TryBeginSaveForValidation("codex_pending_char", out var saveOperationId), "角色保存 pending 登记失败。");
            Require(service.PendingSaveCountForValidation == 1, "角色保存 pending 计数不正确。");

            var drained = service.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None);
            Require(!drained, "存在未完成角色保存时，停服 drain 应明确失败。");
            Require(service.PendingSaveCountForValidation == 1, "超时 drain 不应丢失未完成角色保存 pending。");

            service.EndSaveForValidation(saveOperationId);
            Require(service.PendingSaveCountForValidation == 0, "角色保存完成后 pending 应归零。");
        }

        private static void ValidateHumDataSaveCorePath()
        {
            var playDataService = new ValidationPlayDataService();
            var service = CreateHumDataService(playDataService);
            var humanRcd = CreateHumData("codex_account", "codex_socket_char");

            Require(service.SaveHumanRcdForValidation("codex_account", "codex_socket_char", humanRcd), "角色保存核心路径应成功。");
            Require(service.PendingSaveCountForValidation == 0, "角色保存核心路径执行后 pending 应归零。");
            Require(service.FailedSaveCountForValidation == 0, "角色保存核心路径成功时不应产生失败计数。");
            Require(playDataService.AddCount == 1, "角色保存核心路径应在角色不存在时新增角色数据。");
            Require(playDataService.UpdateCount == 1, "角色保存核心路径应在新增后更新角色聚合数据。");

            var failedPlayDataService = new ValidationPlayDataService
            {
                UpdateResult = false
            };
            var failedService = CreateHumDataService(failedPlayDataService);
            Require(!failedService.SaveHumanRcdForValidation("codex_account", "codex_failed_socket_char", CreateHumData("codex_account", "codex_failed_socket_char")), "角色保存核心路径更新失败时应返回失败。");
            Require(failedService.PendingSaveCountForValidation == 0, "角色保存核心路径失败后 pending 也应归零。");
            Require(failedService.FailedSaveCountForValidation == 1, "角色保存核心路径失败应进入失败计数。");
        }

        private static void ValidateHumDataSaveTcpPacketPath()
        {
            var playDataService = new ValidationPlayDataService();
            var oldServerAddr = DBShare.sServerAddr;
            var oldServerPort = DBShare.nServerPort;
            var port = GetFreeTcpPort();

            EnsureDbShareValidationState();
            DBShare.sServerAddr = "127.0.0.1";
            DBShare.nServerPort = port;
            DBShare.AddServerIPForValidation("127.0.0.1");

            var service = CreateHumDataService(playDataService);
            try
            {
                service.Start();
                using var client = ConnectTcpClient("127.0.0.1", port, TimeSpan.FromSeconds(2));
                var queryId = 7101;
                var request = BuildSaveHumanRequest(queryId, "codex_account", "codex_tcp_char", CreateHumData("codex_account", "codex_tcp_char"));
                var stream = client.GetStream();
                stream.Write(request, 0, request.Length);
                stream.Flush();

                var responseBytes = ReadRequestServerPacket(stream, TimeSpan.FromSeconds(2));
                Require(
                    RequestServerPacket.TryRead(responseBytes, out RequestServerPacket responsePacket),
                    "TCP 保存封包响应无法解析为 RequestServerPacket。");
                Require(responsePacket.QueryId == queryId, "TCP 保存封包响应 QueryId 不一致。");

                var serverPacket = ProtoBufDecoder.DeSerialize<ServerMessagePacket>(EDcode.DecodeBuff(responsePacket.Message));
                Require(serverPacket != null, "TCP 保存封包响应消息头无法解析。");
                Require(serverPacket.Ident == Grobal2.DBR_SAVEHUMANRCD && serverPacket.Recog == 1, "TCP 保存封包响应不是保存成功。");
                Require(playDataService.AddCount == 1, "TCP 保存封包应新增角色聚合数据。");
                Require(playDataService.UpdateCount == 1, "TCP 保存封包应更新角色聚合数据。");
            }
            finally
            {
                service.StopAndWaitForPendingSaves(TimeSpan.FromSeconds(1), CancellationToken.None);
                DBShare.sServerAddr = oldServerAddr;
                DBShare.nServerPort = oldServerPort;
            }
        }

        private static void ValidateHumDataSaveFailureDuringDrain()
        {
            var service = CreateHumDataService();

            Require(service.TryBeginSaveForValidation("codex_failed_char", out var saveOperationId), "角色保存 pending 登记失败。");
            var completeSaveTask = Task.Run(() =>
            {
                Thread.Sleep(20);
                service.RecordSaveFailureForValidation("codex_failed_char");
                service.EndSaveForValidation(saveOperationId);
            });

            var drained = service.StopAndWaitForPendingSaves(TimeSpan.FromSeconds(1), CancellationToken.None);
            Require(completeSaveTask.Wait(TimeSpan.FromSeconds(1)), "角色保存失败模拟任务未按时结束。");
            Require(!drained, "停服 drain 期间出现明确保存失败时应返回失败。");
            Require(service.PendingSaveCountForValidation == 0, "明确失败并结束后 pending 应归零。");
            Require(service.FailedSaveCountForValidation == 1, "明确失败的角色保存应进入失败计数。");
        }

        private static void ValidateRejectNewHumDataSaveAfterStop()
        {
            var service = CreateHumDataService();

            Require(service.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "空角色保存队列停服 drain 应成功。");
            Require(!service.TryBeginSaveForValidation("codex_rejected_char", out _), "停服后不应允许新的角色保存 pending。");
            Require(service.PendingSaveCountForValidation == 0, "停服后被拒绝的角色保存不应进入 pending 队列。");
            Require(service.FailedSaveCountForValidation == 1, "停服后被拒绝的角色保存应记录明确失败。");
        }

        private static void ValidateGateMessageQueueDrain()
        {
            var service = CreateUserSocService();

            Require(service.EnqueueRawGateMessageForValidation("validation-noop-message"), "网关消息队列 pending 入队失败。");
            Require(service.PendingGateMessageCountForValidation == 1, "网关消息队列 pending 计数不正确。");

            var consumerTask = service.StartConsumer();
            Require(service.StopAndDrain(TimeSpan.FromSeconds(1), CancellationToken.None), "网关消息队列停服 drain 应成功。");
            Require(consumerTask.Wait(TimeSpan.FromSeconds(1)), "网关消息队列消费者未按时退出。");
            Require(service.PendingGateMessageCountForValidation == 0, "网关消息队列 drain 后 pending 应归零。");
            Require(!service.EnqueueRawGateMessageForValidation("validation-rejected-message"), "停服后不应允许新的网关消息进入队列。");
        }

        private static void ValidateGateNewCharacterCorePath()
        {
            var playDataService = new ValidationPlayDataService();
            var playRecordService = new ValidationPlayRecordService();
            var service = CreateUserSocService(playDataService, playRecordService);

            service.CreateCharacterForValidation("codex_account", "codex_gate_char", sex: 0, job: 1, hair: 2);

            Require(playDataService.AddCount == 1, "网关建角核心路径应新增角色聚合数据。");
            Require(playRecordService.AddCount == 1, "网关建角核心路径应新增角色记录。");
            Require(playDataService.Index("codex_gate_char") >= 0, "网关建角核心路径新增后应可按角色名索引。");
            Require(playRecordService.Index("codex_gate_char") >= 0, "网关建角核心路径新增后应可按角色名索引角色记录。");
        }

        private static void ValidateGateNewCharacterLimitIgnoresSelGateId()
        {
            var playDataService = new ValidationPlayDataService();
            var playRecordService = new ValidationPlayRecordService();
            var service = CreateUserSocService(playDataService, playRecordService);

            service.CreateCharacterForValidation("codex_gate_limit_account", "codex_gate_limit_one", sex: 0, job: 0, hair: 0, selGateId: 0);
            service.CreateCharacterForValidation("codex_gate_limit_account", "codex_gate_limit_two", sex: 0, job: 1, hair: 1, selGateId: 0);

            Require(service.CountQueryCharactersForValidation("codex_gate_limit_account") == 2, "Gate character query must list existing account characters regardless of SelGateID.");

            var playDataAddCount = playDataService.AddCount;
            var playRecordAddCount = playRecordService.AddCount;
            service.CreateCharacterForValidation("codex_gate_limit_account", "codex_gate_limit_three", sex: 1, job: 2, hair: 2, selGateId: 1);

            Require(playDataService.AddCount == playDataAddCount, "Gate character limit must count existing account characters regardless of SelGateID.");
            Require(playRecordService.AddCount == playRecordAddCount, "Gate character limit must not add a third humrecord for the account.");
            Require(playDataService.Index("codex_gate_limit_three") < 0, "Gate character limit must reject a third character created through another SelGateID.");
            Require(playRecordService.Index("codex_gate_limit_three") < 0, "Gate character limit must not index a rejected third character.");
        }

        private static void ValidateDrainReportSummary()
        {
            var report = new PendingSaveDrainReport("DBSvrValidation");
            report.Add("网关消息队列", true);
            report.Add("角色数据保存", false, "timeout");

            Require(!report.Success, "存在失败步骤时 DBSvr drain 汇总应失败。");
            Require(report.FailedCount == 1, "DBSvr drain 汇总失败数量不正确。");

            var lines = report.FormatLines();
            Require(lines.Count == 2, "DBSvr drain 汇总应输出摘要和失败明细。");
            Require(lines[0].Contains("success=False", StringComparison.Ordinal), "DBSvr drain 汇总摘要缺少失败状态。");
            Require(lines[1].Contains("角色数据保存", StringComparison.Ordinal), "DBSvr drain 汇总失败明细缺少失败步骤。");
            Require(lines[1].Contains("timeout", StringComparison.Ordinal), "DBSvr drain 汇总失败明细缺少失败原因。");
        }

        private static HumDataService CreateHumDataService()
        {
            return CreateHumDataService(new ValidationPlayDataService());
        }

        private static HumDataService CreateHumDataService(IPlayDataService playDataService)
        {
            var configManager = CreateConfigManager();
            return new HumDataService(new LoginSvrService(configManager), playDataService);
        }

        private static UserSocService CreateUserSocService()
        {
            return CreateUserSocService(new ValidationPlayDataService(), new ValidationPlayRecordService());
        }

        private static UserSocService CreateUserSocService(IPlayDataService playDataService, IPlayRecordService playRecordService)
        {
            EnsureDbShareValidationState();
            var configManager = CreateConfigManager();
            var loginService = new LoginSvrService(configManager);
            return new UserSocService(
                loginService,
                playRecordService,
                playDataService,
                configManager);
        }

        private static void EnsureDbShareValidationState()
        {
            DBShare.Initialization();
            DBShare.g_ClearMakeIndex ??= new StringList();
        }

        private static byte[] BuildSaveHumanRequest(int queryId, string account, string charName, THumDataInfo humanRcd)
        {
            var requestPacket = new RequestServerPacket
            {
                QueryId = queryId,
                Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(new ServerMessagePacket(Grobal2.DB_SAVEHUMANRCD, 1, 0, 0, 0))),
                Packet = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(new SaveHumDataPacket
                {
                    sAccount = account,
                    sCharName = charName,
                    HumDataInfo = humanRcd
                }))
            };

            var check = HUtil32.MakeLong(queryId ^ 170, requestPacket.Message.Length + requestPacket.Packet.Length + 6);
            requestPacket.CheckKey = EDcode.EncodeBuffer(BitConverter.GetBytes(check));
            return requestPacket.GetBuffer();
        }

        private static TcpClient ConnectTcpClient(string host, int port, TimeSpan timeout)
        {
            var client = new TcpClient();
            var connectTask = client.ConnectAsync(host, port);
            if (!connectTask.Wait(timeout))
            {
                client.Dispose();
                throw new InvalidOperationException("连接 DBSvr 角色数据 socket 超时。");
            }

            return client;
        }

        private static byte[] ReadRequestServerPacket(NetworkStream stream, TimeSpan timeout)
        {
            stream.ReadTimeout = (int)Math.Max(1, timeout.TotalMilliseconds);
            var header = ReadExact(stream, 5);
            var packetLength = BitConverter.ToInt32(header, 1);
            Require(packetLength >= 5, "TCP 响应包长度无效。");

            var result = new byte[packetLength];
            Buffer.BlockCopy(header, 0, result, 0, header.Length);
            var body = ReadExact(stream, packetLength - header.Length);
            Buffer.BlockCopy(body, 0, result, header.Length, body.Length);
            return result;
        }

        private static byte[] ReadExact(NetworkStream stream, int count)
        {
            var buffer = new byte[count];
            var offset = 0;
            while (offset < count)
            {
                var read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                {
                    throw new IOException("读取 DBSvr TCP 响应时连接已关闭。");
                }

                offset += read;
            }

            return buffer;
        }

        private static int GetFreeTcpPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            finally
            {
                listener.Stop();
            }
        }

        private static THumDataInfo CreateHumData(string account, string charName)
        {
            var result = new THumDataInfo();
            result.Header.sName = charName;
            result.Header.sAccount = account;
            result.Data.Initialization();
            result.Data.sAccount = account;
            result.Data.sCharName = charName;
            FillArray(result.Data.HumItems);
            FillArray(result.Data.BagItems);
            FillArray(result.Data.StorageItems);
            FillArray(result.Data.Magic);
            return result;
        }

        private static void FillArray<T>(T[] values) where T : class, new()
        {
            if (values == null)
            {
                return;
            }

            for (var i = 0; i < values.Length; i++)
            {
                values[i] ??= new T();
            }
        }

        private static ConfigManager CreateConfigManager()
        {
            var configPath = Path.Combine(Path.GetTempPath(), "lyomir2-dbsvr-pending-drain-" + Guid.NewGuid().ToString("N") + ".conf");
            File.WriteAllText(
                configPath,
                "[Server]" + Environment.NewLine
                + "IDSAddr=127.0.0.1" + Environment.NewLine
                + "IDSPort=5600" + Environment.NewLine
                + "[Setup]" + Environment.NewLine
                + "ServerAddr=127.0.0.1" + Environment.NewLine
                + "ServerPort=6000" + Environment.NewLine,
                Encoding.UTF8);

            try
            {
                return new ConfigManager(configPath);
            }
            finally
            {
                try
                {
                    File.Delete(configPath);
                }
                catch
                {
                    // Best effort cleanup for temporary validation config.
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private sealed class ValidationPlayDataService : IPlayDataService
        {
            private readonly Dictionary<string, int> _indexByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<int, THumDataInfo> _records = new Dictionary<int, THumDataInfo>();
            private int _nextId = 1;

            public int AddCount { get; private set; }

            public int UpdateCount { get; private set; }

            public bool AddResult { get; set; } = true;

            public bool UpdateResult { get; set; } = true;

            public void LoadQuickList()
            {
            }

            public int Index(string sName)
            {
                return !string.IsNullOrWhiteSpace(sName) && _indexByName.TryGetValue(sName, out var index) ? index : -1;
            }

            public int Get(int nIndex, ref THumDataInfo HumanRCD)
            {
                if (!_records.TryGetValue(nIndex, out var record))
                {
                    return -1;
                }

                HumanRCD = record;
                return nIndex;
            }

            public int GetQryChar(int nIndex, ref TQueryChr QueryChrRcd)
            {
                return -1;
            }

            public bool Update(int nIndex, ref THumDataInfo HumanRCD)
            {
                UpdateCount++;
                if (!UpdateResult)
                {
                    return false;
                }

                if (HumanRCD == null || string.IsNullOrWhiteSpace(HumanRCD.Header?.sName))
                {
                    return false;
                }

                _records[nIndex] = HumanRCD;
                _indexByName[HumanRCD.Header.sName] = nIndex;
                return true;
            }

            public bool UpdateQryChar(int nIndex, TQueryChr QueryChrRcd)
            {
                return true;
            }

            public bool Add(ref THumDataInfo HumanRCD)
            {
                AddCount++;
                if (!AddResult)
                {
                    return false;
                }

                if (HumanRCD == null || string.IsNullOrWhiteSpace(HumanRCD.Header?.sName))
                {
                    return false;
                }

                if (_indexByName.ContainsKey(HumanRCD.Header.sName))
                {
                    return false;
                }

                var id = _nextId++;
                _indexByName[HumanRCD.Header.sName] = id;
                _records[id] = HumanRCD;
                return true;
            }

            public int Find(string sChrName, StringDictionary List)
            {
                foreach (var pair in _indexByName)
                {
                    if (string.IsNullOrEmpty(sChrName) || pair.Key.StartsWith(sChrName, StringComparison.OrdinalIgnoreCase))
                    {
                        List[pair.Key] = pair.Value.ToString();
                    }
                }

                return List.Count;
            }

            public bool Delete(int nIndex)
            {
                if (!_records.TryGetValue(nIndex, out var record))
                {
                    return false;
                }

                _records.Remove(nIndex);
                if (!string.IsNullOrWhiteSpace(record.Header?.sName))
                {
                    _indexByName.Remove(record.Header.sName);
                }

                return true;
            }

            public bool Delete(string sChrName)
            {
                var index = Index(sChrName);
                return index >= 0 && Delete(index);
            }

            public bool Rename(string oldName, string newName, out int playerId, out string message)
            {
                playerId = 0;
                message = string.Empty;
                if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
                {
                    message = "name empty";
                    return false;
                }

                if (!_indexByName.TryGetValue(oldName, out playerId) || !_records.TryGetValue(playerId, out var record))
                {
                    message = "old name not found";
                    playerId = 0;
                    return false;
                }

                if (_indexByName.TryGetValue(newName, out var existingId) && existingId != playerId)
                {
                    message = "new name exists";
                    return false;
                }

                _indexByName.Remove(oldName);
                _indexByName[newName] = playerId;
                record.Header.sName = newName;
                if (record.Data != null)
                {
                    record.Data.sCharName = newName;
                }

                return true;
            }

            public int Count()
            {
                return _records.Count;
            }
        }

        private sealed class ValidationPlayRecordService : IPlayRecordService
        {
            private readonly Dictionary<string, int> _indexByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<int, HumRecordData> _records = new Dictionary<int, HumRecordData>();
            private int _nextId = 1;

            public int AddCount { get; private set; }

            public void LoadQuickList()
            {
            }

            public int Index(string sName)
            {
                return !string.IsNullOrWhiteSpace(sName) && _indexByName.TryGetValue(sName, out var index) ? index : -1;
            }

            public HumRecordData Get(int nIndex, ref bool success)
            {
                success = _records.TryGetValue(nIndex, out var record);
                return success ? record : default;
            }

            public HumRecordData GetBy(int nIndex, ref bool success)
            {
                return Get(nIndex, ref success);
            }

            public int FindByAccount(string sAccount, ref IList<TQuickID> ChrList)
            {
                ChrList = new List<TQuickID>();
                foreach (var pair in _records)
                {
                    var record = pair.Value;
                    if (string.Equals(record.sAccount, sAccount, StringComparison.OrdinalIgnoreCase))
                    {
                        ChrList.Add(new TQuickID
                        {
                            sAccount = record.sAccount,
                            sChrName = record.sChrName,
                            nIndex = pair.Key,
                            nSelectID = record.Header?.nSelectID ?? 0
                        });
                    }
                }

                return ChrList.Count;
            }

            public int ChrCountOfAccount(string sAccount)
            {
                var count = 0;
                foreach (var record in _records.Values)
                {
                    if (string.Equals(record.sAccount, sAccount, StringComparison.OrdinalIgnoreCase))
                    {
                        count++;
                    }
                }

                return count;
            }

            public bool Add(HumRecordData HumRecord)
            {
                AddCount++;
                if (string.IsNullOrWhiteSpace(HumRecord.sChrName))
                {
                    return false;
                }

                if (HumRecord.Header == null)
                {
                    HumRecord.Header = new TRecordHeader();
                }

                var id = _nextId++;
                HumRecord.Id = id;
                HumRecord.Header.sName = HumRecord.sChrName;
                _records[id] = HumRecord;
                _indexByName[HumRecord.sChrName] = id;
                return true;
            }

            public bool Delete(string sName)
            {
                var index = Index(sName);
                if (index < 0)
                {
                    return false;
                }

                _records.Remove(index);
                _indexByName.Remove(sName);
                return true;
            }

            public bool Update(int nIndex, ref HumRecordData HumDBRecord)
            {
                if (!_records.ContainsKey(nIndex))
                {
                    return false;
                }

                _records[nIndex] = HumDBRecord;
                return true;
            }

            public void UpdateBy(int nIndex, ref HumRecordData HumDBRecord)
            {
                if (_records.ContainsKey(nIndex))
                {
                    _records[nIndex] = HumDBRecord;
                }
            }

            public int FindByName(string sChrName, ArrayList ChrList)
            {
                foreach (var pair in _indexByName)
                {
                    if (string.IsNullOrEmpty(sChrName) || pair.Key.StartsWith(sChrName, StringComparison.OrdinalIgnoreCase))
                    {
                        ChrList.Add(pair.Key);
                    }
                }

                return ChrList.Count;
            }
        }
    }
}
