using System.Text.Json;
using SystemModule;

namespace GameSvr
{
    internal static class SellOffSnapshotJson
    {
        private const int CurrentDealPayloadVersion = 1;

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            IncludeFields = true
        };

        internal static string SerializeUserItems(TUserItem[] useItems)
        {
            return JsonSerializer.Serialize(useItems, JsonOptions);
        }

        internal static TUserItem[] DeserializeUserItems(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Array.Empty<TUserItem>();
            }

            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                return JsonSerializer.Deserialize<SellOffDealPayload>(json, JsonOptions)?.Items
                       ?? Array.Empty<TUserItem>();
            }

            return JsonSerializer.Deserialize<TUserItem[]>(json, JsonOptions) ?? Array.Empty<TUserItem>();
        }

        internal static string SerializeDeal(TDealOffInfo deal)
        {
            ArgumentNullException.ThrowIfNull(deal);
            return JsonSerializer.Serialize(new SellOffDealPayload
            {
                Version = CurrentDealPayloadVersion,
                ListingId = deal.ListingId,
                Revision = deal.Revision,
                ReservationId = deal.sReservationId ?? string.Empty,
                ReservedBuyerName = deal.sReservedBuyerName ?? string.Empty,
                ReservedPreviousState = deal.nReservedPreviousState,
                ReservedSellGold = deal.nReservedSellGold,
                ReservedBuyCharName = deal.sReservedBuyCharName ?? string.Empty,
                Items = deal.UseItems ?? Array.Empty<TUserItem>()
            }, JsonOptions);
        }

        internal static void ApplyDealPayload(string json, TDealOffInfo deal)
        {
            ArgumentNullException.ThrowIfNull(deal);
            if (string.IsNullOrWhiteSpace(json))
            {
                deal.UseItems = Array.Empty<TUserItem>();
                return;
            }

            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                deal.UseItems = JsonSerializer.Deserialize<TUserItem[]>(json, JsonOptions)
                                ?? Array.Empty<TUserItem>();
                return;
            }

            SellOffDealPayload payload = JsonSerializer.Deserialize<SellOffDealPayload>(json, JsonOptions);
            deal.ListingId = Math.Max(0, payload?.ListingId ?? 0);
            deal.Revision = Math.Max(0, payload?.Revision ?? 0);
            deal.sReservationId = payload?.ReservationId ?? string.Empty;
            deal.sReservedBuyerName = payload?.ReservedBuyerName ?? string.Empty;
            deal.nReservedPreviousState = payload?.ReservedPreviousState ?? 0;
            deal.nReservedSellGold = Math.Max(0, payload?.ReservedSellGold ?? 0);
            deal.sReservedBuyCharName = payload?.ReservedBuyCharName ?? string.Empty;
            deal.UseItems = payload?.Items ?? Array.Empty<TUserItem>();
        }

        private sealed class SellOffDealPayload
        {
            public int Version;
            public long ListingId;
            public long Revision;
            public string ReservationId = string.Empty;
            public string ReservedBuyerName = string.Empty;
            public byte ReservedPreviousState;
            public int ReservedSellGold;
            public string ReservedBuyCharName = string.Empty;
            public TUserItem[] Items = Array.Empty<TUserItem>();
        }
    }
}
