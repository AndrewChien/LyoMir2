using GameSvr.Scripting;
using System.Globalization;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        private const string NpcParcelPanelPayload = "Receiver|Gold|Stamped|MakeIndex1,MakeIndex2";

        public bool ClientOpenNpcParcelPanel()
        {
            if (m_boGhost)
            {
                return false;
            }

            SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_PANEL, ObjectId, 0, 0, 0, NpcParcelPanelPayload);
            return true;
        }

        public NpcParcelCostPreview ClientNpcParcelPreview(string payload)
        {
            if (!TryParseNpcParcelPayload(payload, requireReceiver: false, out var request, out var message))
            {
                SendNpcParcelFail("Preview", message);
                return NpcParcelCostPreview.Failed(message, MailCostOperation.Preview);
            }

            var preview = NpcParcelService.Preview(this, request.ItemMakeIndexes, request.Gold, request.Stamped, MailCostOperation.Preview);
            if (!preview.Success)
            {
                SendNpcParcelFail("Preview", preview.Message);
                return preview;
            }

            var response = string.Join("|",
                "OK",
                preview.Cost.ToString(CultureInfo.InvariantCulture),
                preview.BaseCost.ToString(CultureInfo.InvariantCulture),
                preview.Gold.ToString(CultureInfo.InvariantCulture),
                preview.EffectiveStamped ? "1" : "0",
                preview.ItemUniqueIds.Length.ToString(CultureInfo.InvariantCulture),
                preview.Decision.ToString());
            SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_PREVIEW, ObjectId, ToNpcParcelClientInt(preview.Cost), ToNpcParcelClientInt(preview.BaseCost), preview.ItemUniqueIds.Length, response);
            return preview;
        }

        public NpcParcelSendResult ClientNpcParcelSend(string payload)
        {
            if (!TryParseNpcParcelPayload(payload, requireReceiver: true, out var request, out var message))
            {
                SendNpcParcelFail("Send", message);
                return NpcParcelSendResult.Failed(message);
            }

            var send = NpcParcelService.Send(this, request.ReceiverName, request.ItemMakeIndexes, request.Gold, request.Stamped);
            if (!send.Success)
            {
                SendNpcParcelFail("Send", send.Message);
                return send;
            }

            if (send.Pending)
            {
                SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_SEND, ObjectId, 0, 0, 0, "PENDING");
                return send;
            }

            CompleteQueuedNpcParcelSend(send);
            return send;
        }

        internal void CompleteQueuedNpcParcelSend(NpcParcelSendResult send)
        {
            if (!send.Success)
            {
                SendNpcParcelFail("Send", send.Message);
                return;
            }

            SendUpdateMsg(this, Grobal2.RM_GOLDCHANGED, 0, 0, 0, 0, string.Empty);
            SendUpdateMsg(this, Grobal2.RM_WEIGHTCHANGED, 0, 0, 0, 0, string.Empty);
            ClientQueryBagItems();

            var response = string.Join("|",
                "OK",
                send.ParcelId.ToString(CultureInfo.InvariantCulture),
                SanitizeNpcParcelField(send.ReceiverName),
                send.Gold.ToString(CultureInfo.InvariantCulture),
                send.Cost.ToString(CultureInfo.InvariantCulture),
                send.ItemCount.ToString(CultureInfo.InvariantCulture),
                send.Decision.ToString());
            SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_SEND, send.ParcelId, ToNpcParcelClientInt(send.Cost), send.ItemCount, 0, response);
        }

        public NpcParcelCollectResult ClientNpcParcelCollect()
        {
            var collect = NpcParcelService.Collect(this);
            if (!collect.Success)
            {
                SendNpcParcelFail("Collect", collect.Message);
                return collect;
            }

            if (collect.Pending)
            {
                SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_COLLECT, ObjectId, 0, 0, 0, "PENDING");
                return collect;
            }

            CompleteQueuedNpcParcelCollect(collect);
            return collect;
        }

        internal void CompleteQueuedNpcParcelCollect(NpcParcelCollectResult collect)
        {
            if (!collect.Success)
            {
                SendNpcParcelFail("Collect", collect.Message);
                return;
            }

            SendUpdateMsg(this, Grobal2.RM_GOLDCHANGED, 0, 0, 0, 0, string.Empty);
            SendUpdateMsg(this, Grobal2.RM_WEIGHTCHANGED, 0, 0, 0, 0, string.Empty);
            ClientQueryBagItems();

            var response = string.Join("|",
                "OK",
                collect.ParcelCount.ToString(CultureInfo.InvariantCulture),
                collect.ItemCount.ToString(CultureInfo.InvariantCulture),
                collect.Gold.ToString(CultureInfo.InvariantCulture));
            SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_COLLECT, collect.ParcelCount, collect.ItemCount, ToNpcParcelClientInt(collect.Gold), 0, response);
        }

        private void SendNpcParcelFail(string operation, string message)
        {
            SendNpcParcelDefMessage(Grobal2.SM_NPCPARCEL_FAIL, ObjectId, 0, 0, 0, SanitizeNpcParcelField(operation) + "|" + SanitizeNpcParcelField(message));
        }

        private void SendNpcParcelDefMessage(short ident, int recog, int param, int tag, int series, string message)
        {
            try
            {
                SendDefMessage(ident, recog, param, tag, series, message);
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[NpcParcel] 发送客户端消息失败 ident=" + ident.ToString(CultureInfo.InvariantCulture)
                    + " player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
            }
        }

        private static bool TryParseNpcParcelPayload(string payload, bool requireReceiver, out NpcParcelClientRequest request, out string message)
        {
            request = new NpcParcelClientRequest();
            var parts = (payload ?? string.Empty).Split('|');
            if (parts.Length >= 4)
            {
                request.ReceiverName = parts[0].Trim();
                return TryParseNpcParcelPayloadCore(parts[1], parts[2], string.Join("|", parts.Skip(3)), requireReceiver, request, out message);
            }

            if (parts.Length == 3 && !requireReceiver)
            {
                return TryParseNpcParcelPayloadCore(parts[0], parts[1], parts[2], requireReceiver, request, out message);
            }

            if (parts.Length == 2 && !requireReceiver)
            {
                return TryParseNpcParcelPayloadCore(parts[0], "0", parts[1], requireReceiver, request, out message);
            }

            message = requireReceiver
                ? "NPC邮件发送参数格式应为 Receiver|Gold|Stamped|MakeIndex1,MakeIndex2。"
                : "NPC邮件预览参数格式应为 Gold|Stamped|MakeIndex1,MakeIndex2 或 Receiver|Gold|Stamped|MakeIndex1,MakeIndex2。";
            return false;
        }

        private static bool TryParseNpcParcelPayloadCore(
            string goldText,
            string stampedText,
            string itemText,
            bool requireReceiver,
            NpcParcelClientRequest request,
            out string message)
        {
            if (requireReceiver && string.IsNullOrWhiteSpace(request.ReceiverName))
            {
                message = "NPC邮件收件人不能为空。";
                return false;
            }

            if (!uint.TryParse((goldText ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var gold))
            {
                message = "NPC邮件金币数量无效。";
                return false;
            }

            if (!TryParseNpcParcelStamped(stampedText, out var stamped))
            {
                message = "NPC邮件邮票标记无效。";
                return false;
            }

            if (!TryParseNpcParcelItems(itemText, out var itemMakeIndexes, out message))
            {
                return false;
            }

            if (gold == 0 && itemMakeIndexes.Count == 0)
            {
                message = "NPC邮件必须包含金币或物品。";
                return false;
            }

            request.Gold = gold;
            request.Stamped = stamped;
            request.ItemMakeIndexes = itemMakeIndexes;
            message = string.Empty;
            return true;
        }

        private static bool TryParseNpcParcelStamped(string value, out bool stamped)
        {
            var normalized = (value ?? string.Empty).Trim();
            if (normalized.Length == 0
                || string.Equals(normalized, "0", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "false", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "no", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "n", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "none", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "否", StringComparison.OrdinalIgnoreCase))
            {
                stamped = false;
                return true;
            }

            if (string.Equals(normalized, "1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "yes", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "y", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "stamped", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "stamp", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "邮票", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "已付邮", StringComparison.OrdinalIgnoreCase))
            {
                stamped = true;
                return true;
            }

            stamped = false;
            return false;
        }

        private static bool TryParseNpcParcelItems(string value, out IReadOnlyList<int> itemMakeIndexes, out string message)
        {
            var result = new List<int>();
            var tokens = (value ?? string.Empty).Split(new[] { ',', '，', ';', '；', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < tokens.Length; i++)
            {
                var token = tokens[i].Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var makeIndex) || makeIndex <= 0)
                {
                    itemMakeIndexes = Array.Empty<int>();
                    message = "NPC邮件物品MakeIndex无效: " + token;
                    return false;
                }

                result.Add(makeIndex);
            }

            itemMakeIndexes = result;
            message = string.Empty;
            return true;
        }

        private static string SanitizeNpcParcelField(string value)
        {
            return (value ?? string.Empty).Replace("|", "/", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
        }

        private static int ToNpcParcelClientInt(uint value)
        {
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }

        private sealed class NpcParcelClientRequest
        {
            public string ReceiverName { get; set; } = string.Empty;
            public uint Gold { get; set; }
            public bool Stamped { get; set; }
            public IReadOnlyList<int> ItemMakeIndexes { get; set; } = Array.Empty<int>();
        }
    }
}
