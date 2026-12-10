using System.Globalization;
using System.Numerics;
using System.Text;
using MirClient.Core;
using MirClient.Core.Messages;
using MirClient.Protocol;
using MirClient.Protocol.Codec;
using MirClient.Rendering.Vulkan;

namespace MirClient;

internal partial class Main
{
    private enum ClientScriptUiOp
    {
        AddButton = 1,
        DelButton = 2,
        ShowButton = 3,
        AddArrButton = 4,
        SetClientBuff = 5,
        CloseClientBuff = 6,
        ShowClientBuff = 7,
        SetArrBuff = 8,
        CloseArrBuff = 9,
        ShowArrBuff = 10
    }

    private enum ClientScriptUiEvent
    {
        ButtonClick = 1,
        ArrButtonClick = 2,
        ClientBuffClick = 3,
        ArrBuffClick = 4,
        CloseClientBuff = 5,
        CloseArrBuff = 6
    }

    private sealed class ClientScriptUiButtonState
    {
        public int ButtonId;
        public int TriggerIndex;
        public int X;
        public int Y;
        public int AttachMode;
        public int ArrangeMode;
        public string Hint = string.Empty;
        public string Image = string.Empty;
        public string ImageDown = string.Empty;
        public bool IsArranged;
        public bool Visible = true;
    }

    private sealed class ClientScriptUiBuffState
    {
        public int GroupId;
        public int BuffId;
        public int WilFileIndex;
        public int ImageIndex;
        public int CountdownSeconds;
        public int X;
        public int Y;
        public int FlashBeforeSeconds;
        public int FlashImageStart;
        public int FlashImageCount;
        public string Remark = string.Empty;
        public bool IsArranged;
        public bool Visible = true;
        public long EndTickMs;
        public bool CloseSent;
    }

    private readonly record struct ClientScriptUiHitRect(
        float Left,
        float Top,
        float Right,
        float Bottom,
        ClientScriptUiEvent EventType,
        int Id,
        int TriggerIndex,
        int GroupId)
    {
        public bool Contains(Vector2 point) => point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
    }

    private readonly Dictionary<int, ClientScriptUiButtonState> _scriptUiButtons = new();
    private readonly Dictionary<int, ClientScriptUiBuffState> _scriptUiClientBuffs = new();
    private readonly Dictionary<int, ClientScriptUiBuffState> _scriptUiArrBuffs = new();
    private readonly List<ClientScriptUiHitRect> _scriptUiHitRects = new(64);

    private void ApplyScriptUiPacket(MirServerPacket packet)
    {
        string body = packet.BodyEncoded.Length > 0 ? EdCode.DecodeString(packet.BodyEncoded) : string.Empty;
        Dictionary<string, string> values = ParseScriptUiBody(body);
        var op = (ClientScriptUiOp)packet.Header.Recog;
        string kind = GetScriptUiValue(values, "kind");
        int id = GetScriptUiInt(values, "id", packet.Header.Param);

        switch (op)
        {
            case ClientScriptUiOp.AddButton:
            case ClientScriptUiOp.AddArrButton:
                if (id < 0)
                    return;

                _scriptUiButtons[id] = new ClientScriptUiButtonState
                {
                    ButtonId = id,
                    TriggerIndex = GetScriptUiInt(values, "trigger", packet.Header.Recog),
                    X = GetScriptUiInt(values, "x", 0),
                    Y = GetScriptUiInt(values, "y", 0),
                    AttachMode = GetScriptUiInt(values, "attach", 0),
                    ArrangeMode = GetScriptUiInt(values, "arrange", packet.Header.Series),
                    Hint = DecodeScriptUiText(GetScriptUiValue(values, "hint64")),
                    Image = DecodeScriptUiText(GetScriptUiValue(values, "image64")),
                    ImageDown = DecodeScriptUiText(GetScriptUiValue(values, "imageDown64")),
                    IsArranged = op == ClientScriptUiOp.AddArrButton || GetScriptUiInt(values, "arr", packet.Header.Tag) != 0,
                    Visible = GetScriptUiInt(values, "visible", 1) != 0
                };
                break;
            case ClientScriptUiOp.DelButton:
                _scriptUiButtons.Remove(id);
                break;
            case ClientScriptUiOp.ShowButton:
                if (_scriptUiButtons.TryGetValue(id, out ClientScriptUiButtonState? button))
                    button.Visible = GetScriptUiInt(values, "visible", packet.Header.Tag) != 0;
                break;
            case ClientScriptUiOp.SetClientBuff:
            case ClientScriptUiOp.SetArrBuff:
                if (id <= 0)
                    return;

                bool arranged = op == ClientScriptUiOp.SetArrBuff || string.Equals(kind, "arrbuff", StringComparison.OrdinalIgnoreCase);
                var buff = new ClientScriptUiBuffState
                {
                    GroupId = GetScriptUiInt(values, "group", arranged ? packet.Header.Tag : 0),
                    BuffId = id,
                    WilFileIndex = GetScriptUiInt(values, "wil", 0),
                    ImageIndex = GetScriptUiInt(values, "image", 0),
                    CountdownSeconds = GetScriptUiInt(values, "seconds", packet.Header.Series),
                    X = GetScriptUiInt(values, "x", 0),
                    Y = GetScriptUiInt(values, "y", 0),
                    FlashBeforeSeconds = GetScriptUiInt(values, "flashBefore", 0),
                    FlashImageStart = GetScriptUiInt(values, "flashStart", 0),
                    FlashImageCount = GetScriptUiInt(values, "flashCount", 0),
                    Remark = DecodeScriptUiText(GetScriptUiValue(values, "remark64")),
                    IsArranged = arranged,
                    Visible = GetScriptUiInt(values, "visible", 1) != 0
                };

                if (buff.CountdownSeconds > 0)
                    buff.EndTickMs = Environment.TickCount64 + (buff.CountdownSeconds * 1000L);

                if (arranged)
                    _scriptUiArrBuffs[id] = buff;
                else
                    _scriptUiClientBuffs[id] = buff;
                break;
            case ClientScriptUiOp.CloseClientBuff:
                _scriptUiClientBuffs.Remove(id);
                break;
            case ClientScriptUiOp.ShowClientBuff:
                if (_scriptUiClientBuffs.TryGetValue(id, out ClientScriptUiBuffState? clientBuff))
                    clientBuff.Visible = GetScriptUiInt(values, "visible", packet.Header.Tag) != 0;
                break;
            case ClientScriptUiOp.CloseArrBuff:
                _scriptUiArrBuffs.Remove(id);
                break;
            case ClientScriptUiOp.ShowArrBuff:
                if (_scriptUiArrBuffs.TryGetValue(id, out ClientScriptUiBuffState? arrBuff))
                    arrBuff.Visible = GetScriptUiInt(values, "visible", packet.Header.Tag) != 0;
                break;
        }
    }

    private void AppendScriptUiOverlay()
    {
        _scriptUiHitRects.Clear();
        long now = Environment.TickCount64;
        AppendScriptUiButtons();
        AppendScriptUiBuffs(now);
    }

    private void AppendScriptUiButtons()
    {
        int arrangedIndex = 0;
        foreach (ClientScriptUiButtonState button in _scriptUiButtons.Values.OrderBy(static b => b.IsArranged ? 1 : 0).ThenBy(static b => b.ButtonId))
        {
            if (!button.Visible)
                continue;

            float x = button.X;
            float y = button.Y;
            if (button.IsArranged)
            {
                x = button.X + (arrangedIndex % 8) * 112;
                y = button.Y + (arrangedIndex / 8) * 24;
                arrangedIndex++;
            }

            string text = string.IsNullOrWhiteSpace(button.Hint)
                ? $"[按钮 {button.ButtonId}]"
                : $"[按钮 {button.ButtonId}] {button.Hint}";
            AddScriptUiTextHit(text, x, y, new Color4(0.95f, 0.82f, 0.28f, 1f), button.IsArranged ? ClientScriptUiEvent.ArrButtonClick : ClientScriptUiEvent.ButtonClick, button.ButtonId, button.TriggerIndex, 0);
        }
    }

    private void AppendScriptUiBuffs(long now)
    {
        var expiredClientBuffs = new List<int>();
        foreach (ClientScriptUiBuffState buff in _scriptUiClientBuffs.Values.OrderBy(static b => b.BuffId))
        {
            if (TryCloseExpiredScriptUiBuff(buff, now, ClientScriptUiEvent.CloseClientBuff))
            {
                expiredClientBuffs.Add(buff.BuffId);
                continue;
            }

            if (!buff.Visible)
                continue;

            string suffix = FormatScriptUiCountdown(buff, now);
            string text = string.IsNullOrWhiteSpace(buff.Remark)
                ? $"[Buff {buff.BuffId}]{suffix}"
                : $"[Buff {buff.BuffId}] {buff.Remark}{suffix}";
            AddScriptUiTextHit(text, buff.X, buff.Y, new Color4(0.45f, 0.88f, 1.0f, 1f), ClientScriptUiEvent.ClientBuffClick, buff.BuffId, buff.BuffId, 0);
        }

        for (int i = 0; i < expiredClientBuffs.Count; i++)
            _scriptUiClientBuffs.Remove(expiredClientBuffs[i]);

        var expiredArrBuffs = new List<int>();
        int index = 0;
        foreach (ClientScriptUiBuffState buff in _scriptUiArrBuffs.Values.OrderBy(static b => b.GroupId).ThenBy(static b => b.BuffId))
        {
            if (TryCloseExpiredScriptUiBuff(buff, now, ClientScriptUiEvent.CloseArrBuff))
            {
                expiredArrBuffs.Add(buff.BuffId);
                continue;
            }

            if (!buff.Visible)
                continue;

            float x = Math.Max(8, _lastLogicalSize.Width - 260);
            float y = 80 + (index++ * 22);
            string suffix = FormatScriptUiCountdown(buff, now);
            string text = string.IsNullOrWhiteSpace(buff.Remark)
                ? $"[ArrBuff {buff.BuffId}]{suffix}"
                : $"[ArrBuff {buff.BuffId}] {buff.Remark}{suffix}";
            AddScriptUiTextHit(text, x, y, new Color4(0.70f, 1.0f, 0.55f, 1f), ClientScriptUiEvent.ArrBuffClick, buff.BuffId, buff.BuffId, buff.GroupId);
        }

        for (int i = 0; i < expiredArrBuffs.Count; i++)
            _scriptUiArrBuffs.Remove(expiredArrBuffs[i]);
    }

    private bool TryHandleScriptUiMouseDown(Vector2 logical, CancellationToken cancellationToken)
    {
        for (int i = _scriptUiHitRects.Count - 1; i >= 0; i--)
        {
            ClientScriptUiHitRect hit = _scriptUiHitRects[i];
            if (!hit.Contains(logical))
                continue;

            SendScriptUiEvent(hit.EventType, hit.Id, hit.TriggerIndex, hit.GroupId, cancellationToken);
            return true;
        }

        return false;
    }

    private void AddScriptUiTextHit(string text, float x, float y, Color4 color, ClientScriptUiEvent eventType, int id, int triggerIndex, int groupId)
    {
        _uiTextDrawList.Add(new NameDrawInfo(text, x, y, color));
        float width = Math.Clamp(text.Length * 8.0f, 48.0f, 360.0f);
        _scriptUiHitRects.Add(new ClientScriptUiHitRect(x - 3, y - 3, x + width + 6, y + 20, eventType, id, triggerIndex, groupId));
    }

    private bool TryCloseExpiredScriptUiBuff(ClientScriptUiBuffState buff, long now, ClientScriptUiEvent eventType)
    {
        if (buff.EndTickMs <= 0 || buff.CloseSent || now < buff.EndTickMs)
            return false;

        buff.CloseSent = true;
        SendScriptUiEvent(eventType, buff.BuffId, buff.BuffId, buff.GroupId, _loginCts?.Token ?? CancellationToken.None);
        return true;
    }

    private void SendScriptUiEvent(ClientScriptUiEvent eventType, int id, int triggerIndex, int groupId, CancellationToken cancellationToken)
    {
        if (_session.Stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
            return;

        _ = _session.SendClientMessageAsync(
            Grobal2.CM_SCRIPT_UI_EVENT,
            (int)eventType,
            unchecked((ushort)id),
            unchecked((ushort)triggerIndex),
            unchecked((ushort)groupId),
            cancellationToken);
    }

    private static Dictionary<string, string> ParseScriptUiBody(string body)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(body))
            return values;

        string[] parts = body.Split('\t');
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            int eq = part.IndexOf('=');
            if (eq <= 0)
                continue;

            values[part[..eq]] = part[(eq + 1)..];
        }

        return values;
    }

    private static string GetScriptUiValue(Dictionary<string, string> values, string key)
        => values.TryGetValue(key, out string? value) ? value : string.Empty;

    private static int GetScriptUiInt(Dictionary<string, string> values, string key, int fallback)
    {
        return values.TryGetValue(key, out string? value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : fallback;
    }

    private static string DecodeScriptUiText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }

    private static string FormatScriptUiCountdown(ClientScriptUiBuffState buff, long now)
    {
        if (buff.EndTickMs <= 0)
            return string.Empty;

        long remaining = Math.Max(0, (buff.EndTickMs - now + 999) / 1000);
        return $" {remaining.ToString(CultureInfo.InvariantCulture)}s";
    }
}
