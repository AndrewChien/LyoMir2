using MirClient.Core.Systems;
using MirClient.Core.Util;
using MirClient.Protocol;
using MirClient.Protocol.Codec;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Messages;

public enum MirYbDealDialogMode
{
    Sell = 0,
    Deal = 1
}

public readonly record struct MirYbDealDialog(
    MirYbDealDialogMode Mode,
    int PostPrice,
    string CharName,
    string TargetName,
    string PostTime,
    ClientItem[] Items);

public static class MirYbDealMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        Action<string, MirColor4>? addChatLine = null,
        Action<string>? showLegacyMessage = null,
        Action<MirYbDealDialog>? showDealDialog = null,
        Action<int>? onPostSellResult = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        static MirColor4 SuccessColor() => new(0.55f, 0.95f, 0.55f, 1f);
        static MirColor4 FailureColor() => new(1.0f, 0.35f, 0.35f, 1f);
        const int maxDealItems = 10;

        void EmitLegacyMessage(string text, bool success)
        {
            if (showLegacyMessage != null)
            {
                showLegacyMessage(text);
                return;
            }

            addChatLine?.Invoke(text, success ? SuccessColor() : FailureColor());
        }

        dispatcher.Register(Grobal2.SM_AFFIRMYBDEA_FAIL, packet =>
        {
            int code = packet.Header.Recog;
            string text = LegacyYbDealServerMessageRules.ResolveAffirmDealResult(code);
            EmitLegacyMessage(text, LegacyYbDealServerMessageRules.IsAffirmDealSuccess(code));
            log?.Invoke($"[yb] SM_AFFIRMYBDEA_FAIL code={code}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_CANCELYBSELL_FAIL, packet =>
        {
            int code = packet.Header.Recog;
            string text = LegacyYbDealServerMessageRules.ResolveCancelSellResult(code);
            EmitLegacyMessage(text, LegacyYbDealServerMessageRules.IsCancelSellSuccess(code));
            log?.Invoke($"[yb] SM_CANCELYBSELL_FAIL code={code}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_QUERYYBSELL_SELL, packet =>
        {
            int postPriceOrCode = packet.Header.Recog;
            ushort count = packet.Header.Series;

            if (postPriceOrCode is -1 or -2)
            {
                EmitLegacyMessage(LegacyYbDealServerMessageRules.ResolveQueryFailure(), success: false);
            }
            else if (showDealDialog != null)
            {
                if (TryDecodeDealDialog(
                        MirYbDealDialogMode.Sell,
                        postPriceOrCode,
                        count,
                        packet.BodyEncoded,
                        maxDealItems,
                        out MirYbDealDialog dialog,
                        out string error))
                {
                    showDealDialog(dialog);
                    log?.Invoke($"[yb] SM_QUERYYBSELL_SELL price={postPriceOrCode} count={count} items={dialog.Items.Length}");
                    return ValueTask.CompletedTask;
                }

                log?.Invoke($"[yb] SM_QUERYYBSELL_SELL decode failed: {error} price={postPriceOrCode} count={count} bodyLen={packet.BodyEncoded.Length}");
            }

            log?.Invoke($"[yb] SM_QUERYYBSELL_SELL price={postPriceOrCode} count={count} bodyLen={packet.BodyEncoded.Length}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_QUERYYBSELL_DEAL, packet =>
        {
            int postPriceOrCode = packet.Header.Recog;
            ushort count = packet.Header.Series;

            if (postPriceOrCode is -1 or -2)
            {
                EmitLegacyMessage(LegacyYbDealServerMessageRules.ResolveQueryFailure(), success: false);
            }
            else if (showDealDialog != null)
            {
                if (TryDecodeDealDialog(
                        MirYbDealDialogMode.Deal,
                        postPriceOrCode,
                        count,
                        packet.BodyEncoded,
                        maxDealItems,
                        out MirYbDealDialog dialog,
                        out string error))
                {
                    showDealDialog(dialog);
                    log?.Invoke($"[yb] SM_QUERYYBSELL_DEAL price={postPriceOrCode} count={count} items={dialog.Items.Length}");
                    return ValueTask.CompletedTask;
                }

                log?.Invoke($"[yb] SM_QUERYYBSELL_DEAL decode failed: {error} price={postPriceOrCode} count={count} bodyLen={packet.BodyEncoded.Length}");
            }

            log?.Invoke($"[yb] SM_QUERYYBSELL_DEAL price={postPriceOrCode} count={count} bodyLen={packet.BodyEncoded.Length}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_POST_FAIL2, packet =>
        {
            int code = packet.Header.Recog;
            string? extra = null;
            if (code is -13 or -14)
                extra = packet.BodyEncoded.Length > 0 ? EdCode.DecodeString(packet.BodyEncoded).Trim() : string.Empty;

            string text = LegacyYbDealServerMessageRules.ResolvePostSellResult(code, extra);
            EmitLegacyMessage(text, LegacyYbDealServerMessageRules.IsPostSellSuccess(code));
            onPostSellResult?.Invoke(code);
            log?.Invoke($"[yb] SM_POST_FAIL2 code={code}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_OPENDEAL_FAIL, packet =>
        {
            int code = packet.Header.Recog;
            string text = LegacyYbDealServerMessageRules.ResolveOpenDealResult(code);
            EmitLegacyMessage(text, LegacyYbDealServerMessageRules.IsOpenDealSuccess(code));
            log?.Invoke($"[yb] SM_OPENDEAL_FAIL code={code}");
            return ValueTask.CompletedTask;
        });
    }

    private static bool TryDecodeDealDialog(
        MirYbDealDialogMode mode,
        int postPrice,
        ushort itemCount,
        string bodyEncoded,
        int maxItems,
        out MirYbDealDialog dialog,
        out string error)
    {
        dialog = default;
        error = string.Empty;

        if (itemCount == 0)
        {
            error = "count=0";
            return false;
        }

        if (string.IsNullOrEmpty(bodyEncoded))
        {
            error = "empty body";
            return false;
        }

        SplitOnce(bodyEncoded, '/', out string headerEncoded, out string itemsEncodedPart);
        if (string.IsNullOrWhiteSpace(headerEncoded))
        {
            error = "missing header";
            return false;
        }

        string headerDecoded;
        try
        {
            headerDecoded = EdCode.DecodeString(headerEncoded);
        }
        catch (Exception ex)
        {
            error = $"decode header failed: {ex.GetType().Name}";
            return false;
        }

        SplitOnce(headerDecoded, '/', out string charName, out string rest);
        SplitOnce(rest, '/', out string targetName, out string postTime);

        int max = Math.Clamp((int)itemCount, 1, 64);
        max = Math.Min(max, Math.Clamp(maxItems, 1, 64));

        var items = new List<ClientItem>(Math.Min(max, 12));
        if (!string.IsNullOrWhiteSpace(itemsEncodedPart))
        {
            string[] parts = itemsEncodedPart.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (string part in parts)
            {
                if (items.Count >= max)
                    break;
                if (ClientItemCodec.TryDecode(part, out ClientItem item))
                    items.Add(item);
            }
        }

        if (items.Count == 0)
        {
            error = "no items";
            return false;
        }

        dialog = new MirYbDealDialog(mode, postPrice, charName, targetName, postTime, items.ToArray());
        return true;
    }

    private static void SplitOnce(string input, char delimiter, out string head, out string tail)
    {
        if (string.IsNullOrEmpty(input))
        {
            head = string.Empty;
            tail = string.Empty;
            return;
        }

        int idx = input.IndexOf(delimiter);
        if (idx < 0)
        {
            head = input;
            tail = string.Empty;
            return;
        }

        head = idx == 0 ? string.Empty : input[..idx];
        tail = idx + 1 >= input.Length ? string.Empty : input[(idx + 1)..];
    }
}
