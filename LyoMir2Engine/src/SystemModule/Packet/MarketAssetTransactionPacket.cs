using ProtoBuf;
using System;
using System.IO;
using System.Security.Cryptography;

namespace SystemModule
{
    [ProtoContract]
    public sealed class MarketAssetTransactionPacket : CmdPacket
    {
        [ProtoMember(1)] public string TransactionId { get; set; }
        [ProtoMember(2)] public string PayloadHash { get; set; }
        [ProtoMember(3)] public long CreatedUtcTicks { get; set; }
        [ProtoMember(4)] public string Operation { get; set; }
        [ProtoMember(5)] public MarketCharacterSnapshotPacket[] Characters { get; set; }
        [ProtoMember(6)] public MarketListingSnapshotPacket[] Listings { get; set; }
    }

    [ProtoContract]
    public sealed class MarketCharacterSnapshotPacket
    {
        [ProtoMember(1)] public string Account { get; set; }
        [ProtoMember(2)] public string CharacterName { get; set; }
        [ProtoMember(3)] public THumDataInfo HumanData { get; set; }
    }

    [ProtoContract]
    public sealed class MarketListingSnapshotPacket
    {
        [ProtoMember(1)] public string SellerName { get; set; }
        [ProtoMember(2)] public string BuyerName { get; set; }
        [ProtoMember(3)] public long SellDateTimeTicks { get; set; }
        [ProtoMember(4)] public int State { get; set; }
        [ProtoMember(5)] public int SellGold { get; set; }
        [ProtoMember(6)] public int MoneyType { get; set; }
        [ProtoMember(7)] public string UseItemsJson { get; set; }
    }

    public static class MarketAssetTransactionHash
    {
        public static string Compute(MarketAssetTransactionPacket packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            string originalHash = packet.PayloadHash;
            try
            {
                packet.PayloadHash = string.Empty;
                using var stream = new MemoryStream();
                Serializer.Serialize(stream, packet);
                byte[] payload = stream.ToArray();
                using SHA256 sha256 = SHA256.Create();
                return BitConverter.ToString(sha256.ComputeHash(payload)).Replace("-", string.Empty);
            }
            finally
            {
                packet.PayloadHash = originalHash;
            }
        }

        public static void Stamp(MarketAssetTransactionPacket packet)
        {
            packet.PayloadHash = Compute(packet);
        }

        public static bool IsValid(MarketAssetTransactionPacket packet)
        {
            return packet != null
                && !string.IsNullOrWhiteSpace(packet.PayloadHash)
                && string.Equals(packet.PayloadHash, Compute(packet), StringComparison.OrdinalIgnoreCase);
        }
    }
}
