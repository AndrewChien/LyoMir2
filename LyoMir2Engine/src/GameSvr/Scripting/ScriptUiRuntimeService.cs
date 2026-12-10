using System.Globalization;
using System.Text;
using SystemModule;

namespace GameSvr
{
    internal enum ScriptUiPacketOp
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

    internal enum ScriptUiClientEvent
    {
        ButtonClick = 1,
        ArrButtonClick = 2,
        ClientBuffClick = 3,
        ArrBuffClick = 4,
        CloseClientBuff = 5,
        CloseArrBuff = 6
    }

    internal sealed class ScriptUiButtonState
    {
        public int ButtonId;
        public int TriggerIndex;
        public string Image = string.Empty;
        public string ImageDown = string.Empty;
        public int X;
        public int Y;
        public int AttachMode;
        public int ArrangeMode;
        public string Hint = string.Empty;
        public bool IsArranged;
        public bool Visible = true;
    }

    internal sealed class ScriptUiBuffState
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
    }

    internal sealed class ScriptUiPlayerState
    {
        public readonly Dictionary<int, ScriptUiButtonState> Buttons = new();
        public readonly Dictionary<int, ScriptUiBuffState> ClientBuffs = new();
        public readonly Dictionary<int, ScriptUiBuffState> ArrBuffs = new();
        public int CustomButtonId;
        public int EventDepth;
    }

    internal static class ScriptUiRuntimeService
    {
        private const int MaxEventDepth = 4;

        public static void AddButton(TPlayObject player, int buttonId, int triggerIndex, string image, string imageDown, int x, int y, int attachMode, string hint)
        {
            if (player == null)
            {
                return;
            }

            var state = EnsureState(player);
            state.Buttons[buttonId] = new ScriptUiButtonState
            {
                ButtonId = buttonId,
                TriggerIndex = triggerIndex,
                Image = image ?? string.Empty,
                ImageDown = imageDown ?? string.Empty,
                X = x,
                Y = y,
                AttachMode = attachMode,
                Hint = hint ?? string.Empty,
                Visible = true
            };

            SendButton(player, ScriptUiPacketOp.AddButton, state.Buttons[buttonId]);
        }

        public static void AddArrButton(TPlayObject player, int buttonId, int triggerIndex, string image, string imageDown, int x, int y, int attachMode, int arrangeMode, string hint)
        {
            if (player == null)
            {
                return;
            }

            var state = EnsureState(player);
            state.Buttons[buttonId] = new ScriptUiButtonState
            {
                ButtonId = buttonId,
                TriggerIndex = triggerIndex,
                Image = image ?? string.Empty,
                ImageDown = imageDown ?? string.Empty,
                X = x,
                Y = y,
                AttachMode = attachMode,
                ArrangeMode = arrangeMode,
                Hint = hint ?? string.Empty,
                IsArranged = true,
                Visible = true
            };

            SendButton(player, ScriptUiPacketOp.AddArrButton, state.Buttons[buttonId]);
        }

        public static void DelButton(TPlayObject player, int buttonId)
        {
            if (player == null)
            {
                return;
            }

            EnsureState(player).Buttons.Remove(buttonId);
            SendKeyValue(player, ScriptUiPacketOp.DelButton, 0, buttonId, 0, 0, new Dictionary<string, string>
            {
                ["kind"] = "button",
                ["id"] = buttonId.ToString(CultureInfo.InvariantCulture)
            });
        }

        public static void ShowButton(TPlayObject player, int buttonId, bool visible)
        {
            if (player == null)
            {
                return;
            }

            if (EnsureState(player).Buttons.TryGetValue(buttonId, out var button))
            {
                button.Visible = visible;
            }

            SendKeyValue(player, ScriptUiPacketOp.ShowButton, visible ? 1 : 0, buttonId, visible ? 1 : 0, 0, new Dictionary<string, string>
            {
                ["kind"] = "button",
                ["id"] = buttonId.ToString(CultureInfo.InvariantCulture),
                ["visible"] = visible ? "1" : "0"
            });
        }

        public static void SetClientBuff(TPlayObject player, int wilFileIndex, int buffId, int imageIndex, int countdownSeconds, int x, int y, string remark)
        {
            if (player == null)
            {
                return;
            }

            var state = EnsureState(player);
            state.ClientBuffs[buffId] = new ScriptUiBuffState
            {
                BuffId = buffId,
                WilFileIndex = wilFileIndex,
                ImageIndex = imageIndex,
                CountdownSeconds = countdownSeconds,
                X = x,
                Y = y,
                Remark = remark ?? string.Empty,
                Visible = true
            };

            SendBuff(player, ScriptUiPacketOp.SetClientBuff, state.ClientBuffs[buffId]);
        }

        public static void CloseClientBuff(TPlayObject player, int buffId)
        {
            if (player == null)
            {
                return;
            }

            EnsureState(player).ClientBuffs.Remove(buffId);
            SendKeyValue(player, ScriptUiPacketOp.CloseClientBuff, 0, buffId, 0, 0, new Dictionary<string, string>
            {
                ["kind"] = "clientbuff",
                ["id"] = buffId.ToString(CultureInfo.InvariantCulture)
            });
        }

        public static void ShowClientBuff(TPlayObject player, int buffId, bool visible)
        {
            if (player == null)
            {
                return;
            }

            if (EnsureState(player).ClientBuffs.TryGetValue(buffId, out var buff))
            {
                buff.Visible = visible;
            }

            SendKeyValue(player, ScriptUiPacketOp.ShowClientBuff, visible ? 1 : 0, buffId, visible ? 1 : 0, 0, new Dictionary<string, string>
            {
                ["kind"] = "clientbuff",
                ["id"] = buffId.ToString(CultureInfo.InvariantCulture),
                ["visible"] = visible ? "1" : "0"
            });
        }

        public static void SetArrBuff(TPlayObject player, int groupId, int buffId, int wilFileIndex, int imageIndex, int countdownSeconds, int flashBeforeSeconds, int flashImageStart, int flashImageCount, string remark)
        {
            if (player == null)
            {
                return;
            }

            var state = EnsureState(player);
            state.ArrBuffs[buffId] = new ScriptUiBuffState
            {
                GroupId = groupId,
                BuffId = buffId,
                WilFileIndex = wilFileIndex,
                ImageIndex = imageIndex,
                CountdownSeconds = countdownSeconds,
                FlashBeforeSeconds = flashBeforeSeconds,
                FlashImageStart = flashImageStart,
                FlashImageCount = flashImageCount,
                Remark = remark ?? string.Empty,
                IsArranged = true,
                Visible = true
            };

            SendBuff(player, ScriptUiPacketOp.SetArrBuff, state.ArrBuffs[buffId]);
        }

        public static void CloseArrBuff(TPlayObject player, int buffId)
        {
            if (player == null)
            {
                return;
            }

            EnsureState(player).ArrBuffs.Remove(buffId);
            SendKeyValue(player, ScriptUiPacketOp.CloseArrBuff, 0, buffId, 0, 0, new Dictionary<string, string>
            {
                ["kind"] = "arrbuff",
                ["id"] = buffId.ToString(CultureInfo.InvariantCulture)
            });
        }

        public static void ShowArrBuff(TPlayObject player, int buffId, bool visible)
        {
            if (player == null)
            {
                return;
            }

            if (EnsureState(player).ArrBuffs.TryGetValue(buffId, out var buff))
            {
                buff.Visible = visible;
            }

            SendKeyValue(player, ScriptUiPacketOp.ShowArrBuff, visible ? 1 : 0, buffId, visible ? 1 : 0, 0, new Dictionary<string, string>
            {
                ["kind"] = "arrbuff",
                ["id"] = buffId.ToString(CultureInfo.InvariantCulture),
                ["visible"] = visible ? "1" : "0"
            });
        }

        public static void HandleClientEvent(TPlayObject player, int eventType, int id, int triggerIndex, int groupId)
        {
            if (player == null || eventType <= 0 || id <= 0)
            {
                return;
            }

            var state = EnsureState(player);
            if (state.EventDepth >= MaxEventDepth)
            {
                M2Share.MainOutMessage($"[SCRIPT_UI] skip recursive event player={player.m_sCharName ?? string.Empty} eventType={eventType} id={id} triggerIndex={triggerIndex} groupId={groupId}");
                return;
            }

            string label;
            int customButtonId = id;
            switch ((ScriptUiClientEvent)eventType)
            {
                case ScriptUiClientEvent.ButtonClick:
                    if (state.Buttons.TryGetValue(id, out var button) && button.TriggerIndex > 0)
                    {
                        triggerIndex = button.TriggerIndex;
                    }

                    label = "@ButtonClick" + triggerIndex.ToString(CultureInfo.InvariantCulture);
                    break;
                case ScriptUiClientEvent.ArrButtonClick:
                    if (state.Buttons.TryGetValue(id, out var arrButton) && arrButton.TriggerIndex > 0)
                    {
                        triggerIndex = arrButton.TriggerIndex;
                    }

                    label = "@ArrButtonClick" + triggerIndex.ToString(CultureInfo.InvariantCulture);
                    break;
                case ScriptUiClientEvent.ClientBuffClick:
                    label = "@ClientBuffClick" + id.ToString(CultureInfo.InvariantCulture);
                    break;
                case ScriptUiClientEvent.ArrBuffClick:
                    label = "@ArrBuffClick" + id.ToString(CultureInfo.InvariantCulture);
                    break;
                case ScriptUiClientEvent.CloseClientBuff:
                    state.ClientBuffs.Remove(id);
                    label = "@CloseClientBuff" + id.ToString(CultureInfo.InvariantCulture);
                    break;
                case ScriptUiClientEvent.CloseArrBuff:
                    state.ArrBuffs.Remove(id);
                    label = "@CloseArrBuff" + id.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    return;
            }

            if (string.IsNullOrWhiteSpace(label) || M2Share.g_FunctionNPC == null)
            {
                return;
            }

            var oldCustomButtonId = state.CustomButtonId;
            state.CustomButtonId = customButtonId;
            state.EventDepth++;
            try
            {
                M2Share.g_FunctionNPC.GotoLableIfExists(player, label, false);
            }
            finally
            {
                state.EventDepth--;
                state.CustomButtonId = oldCustomButtonId;
            }
        }


        private static ScriptUiPlayerState EnsureState(TPlayObject player)
        {
            if (player.m_ScriptUiRuntime == null)
            {
                player.m_ScriptUiRuntime = new ScriptUiPlayerState();
            }

            return player.m_ScriptUiRuntime;
        }

        private static void SendButton(TPlayObject player, ScriptUiPacketOp op, ScriptUiButtonState button)
        {
            SendKeyValue(player, op, button.TriggerIndex, button.ButtonId, button.IsArranged ? 1 : 0, button.ArrangeMode, new Dictionary<string, string>
            {
                ["kind"] = "button",
                ["id"] = button.ButtonId.ToString(CultureInfo.InvariantCulture),
                ["trigger"] = button.TriggerIndex.ToString(CultureInfo.InvariantCulture),
                ["arr"] = button.IsArranged ? "1" : "0",
                ["x"] = button.X.ToString(CultureInfo.InvariantCulture),
                ["y"] = button.Y.ToString(CultureInfo.InvariantCulture),
                ["attach"] = button.AttachMode.ToString(CultureInfo.InvariantCulture),
                ["arrange"] = button.ArrangeMode.ToString(CultureInfo.InvariantCulture),
                ["visible"] = button.Visible ? "1" : "0",
                ["image64"] = EncodeText(button.Image),
                ["imageDown64"] = EncodeText(button.ImageDown),
                ["hint64"] = EncodeText(button.Hint)
            });
        }

        private static void SendBuff(TPlayObject player, ScriptUiPacketOp op, ScriptUiBuffState buff)
        {
            SendKeyValue(player, op, buff.BuffId, buff.BuffId, buff.IsArranged ? buff.GroupId : 0, buff.CountdownSeconds, new Dictionary<string, string>
            {
                ["kind"] = buff.IsArranged ? "arrbuff" : "clientbuff",
                ["group"] = buff.GroupId.ToString(CultureInfo.InvariantCulture),
                ["id"] = buff.BuffId.ToString(CultureInfo.InvariantCulture),
                ["wil"] = buff.WilFileIndex.ToString(CultureInfo.InvariantCulture),
                ["image"] = buff.ImageIndex.ToString(CultureInfo.InvariantCulture),
                ["seconds"] = buff.CountdownSeconds.ToString(CultureInfo.InvariantCulture),
                ["x"] = buff.X.ToString(CultureInfo.InvariantCulture),
                ["y"] = buff.Y.ToString(CultureInfo.InvariantCulture),
                ["flashBefore"] = buff.FlashBeforeSeconds.ToString(CultureInfo.InvariantCulture),
                ["flashStart"] = buff.FlashImageStart.ToString(CultureInfo.InvariantCulture),
                ["flashCount"] = buff.FlashImageCount.ToString(CultureInfo.InvariantCulture),
                ["visible"] = buff.Visible ? "1" : "0",
                ["remark64"] = EncodeText(buff.Remark)
            });
        }

        private static void SendKeyValue(TPlayObject player, ScriptUiPacketOp op, int recog, int param, int tag, int series, Dictionary<string, string> values)
        {
            var body = BuildBody(values);
            player.SendDefMessage((short)Grobal2.SM_SCRIPT_UI, (int)op, param, tag, series, body);
        }

        private static string BuildBody(Dictionary<string, string> values)
        {
            var builder = new StringBuilder();
            foreach (var pair in values)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\t');
                }

                builder.Append(pair.Key);
                builder.Append('=');
                builder.Append(pair.Value ?? string.Empty);
            }

            return builder.ToString();
        }

        private static string EncodeText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        }
    }
}
