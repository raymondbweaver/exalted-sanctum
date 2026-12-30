using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private sealed class ChatLine
        {
            public string Name, Text, Recipient, Title = ""; public int Stars = -1; public float Time;
            public readonly string[] Rich = new string[2], RichName = new string[2]; public readonly int[] RichKey = new int[2];
        }
        private readonly List<ChatLine> chat = new List<ChatLine>();
        private GUIStyle chatStyle, chatHint;
        private readonly List<ChatLine> chatShown = new List<ChatLine>();
        private readonly List<float> chatHeights = new List<float>();
        private string chatHintText; private KeyCode chatHintKey;
        private const float ChatShownSeconds = 20f;

        private bool ChatFromStranger(TextPacket tx)
        {
            if (tx.Stars < 0 || tx.ObjectId < 0 || tx.ObjectId == myObjectId || !string.IsNullOrEmpty(tx.Recipient)) return false;
            return string.IsNullOrEmpty(tx.Name) || "*#@!".IndexOf(tx.Name[0]) < 0;
        }

        private void AddChat(string name, string text, string recipient = "", int stars = -1, string title = "")
        {
            chat.Add(new ChatLine { Name = name ?? "", Text = text ?? "", Recipient = recipient ?? "", Title = title ?? "", Stars = stars, Time = Time.time });
            if (chat.Count > 150) chat.RemoveAt(0);
            chatScroll = 0;
            bool tell = !string.IsNullOrEmpty(recipient) && !recipient.StartsWith("*");
            if (tell)
            {
                string mine = me != null ? me.Name : "";
                string other = string.Equals(StripRankMark(name), mine, StringComparison.OrdinalIgnoreCase) ? recipient : StripRankMark(name);
                if (!string.IsNullOrEmpty(other)) { tellPartners.Remove(other); tellPartners.Add(other); tellCycle = -1; }
            }
        }

        private readonly List<string> tellPartners = new List<string>();
        private int tellCycle = -1;
        private int chatScroll;
        private readonly List<string> sentHistory = new List<string>();
        private int historyIndex = -1;

        private static string StripRankMark(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            name = name.TrimStart('@', '!', '#');
            int close = name.IndexOf("] ", StringComparison.Ordinal);
            return name.StartsWith("[") && close > 0 ? name.Substring(close + 2) : name;
        }

        private static bool ChatKey(Event e, Act a)
        {
            var k = Options.Key(a);
            if (e.type != EventType.KeyDown || k == KeyCode.None) return false;
            if (k > KeyCode.Space && (int)k < 127) return char.ToLowerInvariant(e.character) == (char)k;
            return e.keyCode == k;
        }

        private void AddChat(string text) { AddChat("", text); }

        internal static float TextK { get { return Mathf.Max(1f, UnityEngine.Screen.height / 1000f); } }

        private const float ChatBoxW = 420f, ChatBoxH = 360f, ChatInputH = 22f, ChatInset = 4f, ChatMaxCharacters = 128;

        private static float ChatUnit { get { return UnityEngine.Screen.height / 600f; } }

        private const float ChatPitch = 17.3f, ChatGap = 2.5f, ChatTextX = 8.5f, ChatStar = 12.6f, ChatStarX = 0.5f, ChatStarAdvance = 15.6f, ChatLinesOver = 10.5f;

        private static readonly Color32 ChatSystemInk = new Color32(0xD4, 0xDE, 0x09, 255);
        private static readonly Color32 ChatNameInk = new Color32(0xF0, 0xE8, 0x08, 255);
        private static readonly Color32 ChatNpcInk = new Color32(0xF0, 0x78, 0x00, 255);

        private static string Hex(Color32 c) { return "#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2"); }
        private static string Plain(string s) { return (s ?? "").Replace("<", "‹"); }

        private string ChatRich(ChatLine line, string myName, int indentSpaces, bool black)
        {
            int slot = black ? 1 : 0, key = indentSpaces * 4 + (Sidebar.ShowTitles ? 2 : 0) + (Options.Bool(HideChatEmotesOption, false) ? 1 : 0);
            if (line.Rich[slot] != null && line.RichKey[slot] == key && string.Equals(line.RichName[slot], myName, StringComparison.Ordinal)) return line.Rich[slot];
            string made = BuildChatRich(line, myName, indentSpaces, black);
            line.Rich[slot] = made; line.RichKey[slot] = key; line.RichName[slot] = myName;
            return made;
        }

        private string BuildChatRich(ChatLine line, string myName, int indentSpaces, bool black)
        {
            string name = line.Name, rec = line.Recipient;
            Color32 nameInk = ChatNameInk, textInk = new Color32(255, 255, 255, 255);
            string label = null;
            string text = Plain(WithEmoteGaps(line.Text)).Replace("{c}", "").Replace("{/c}", "");
            if (name == "*Client*" || name.Length == 0) textInk = ChatSystemInk;
            else if (name == "*Help*") textInk = new Color32(0xFF, 0x57, 0x05, 255);
            else if (name == "*Error*") textInk = new Color32(0xFF, 0x26, 0x26, 255);
            else
            {
                bool npc = name.StartsWith("#");
                string shown = Plain(npc ? name.Substring(1) : name.TrimStart('@', '!'));
                bool mine = !npc && string.Equals(StripRankMark(name), myName, StringComparison.OrdinalIgnoreCase);
                nameInk = npc ? ChatNpcInk : ChatNameInk;
                if (name.StartsWith("@")) nameInk = new Color32(255, 255, 255, 255);
                else if (name.StartsWith("!")) nameInk = new Color32(255, 0, 255, 255);
                if (rec == "*Guild*") textInk = new Color32(0xA6, 0xFF, 0x5C, 255);
                else if (rec == "*Party*") { nameInk = new Color32(0x73, 0x73, 0xF7, 255); textInk = new Color32(0xAB, 0xAB, 0xF5, 255); }
                else if (rec == "*All*") { nameInk = new Color32(0xFF, 0x9A, 0x3C, 255); textInk = new Color32(0xFF, 0xC8, 0x8A, 255); shown = "All] [" + shown; }
                else if (!string.IsNullOrEmpty(rec)) { textInk = new Color32(0x00, 0xF0, 0xFF, 255); if (mine) shown = "To: " + Plain(rec); }
                label = "[" + shown + (shown.StartsWith("To: ") ? "" : ChatTitle(line)) + "]: ";
            }
            string pad = indentSpaces > 0 ? new string(' ', indentSpaces) : "";
            Color32 black32 = new Color32(0, 0, 0, 255);
            string a = Hex(black ? black32 : nameInk), b = Hex(black ? black32 : textInk);
            return pad + (label != null ? "<color=" + a + ">" + label + "</color>" : "") + "<color=" + b + ">" + text + "</color>";
        }

        private void DrawChat()
        {
            var e = Event.current;
            float u = ChatUnit, H = UnityEngine.Screen.height;
            var box = new Rect(ChatInset * u, H - (ChatInset + ChatBoxH) * u, ChatBoxW * u, ChatBoxH * u);
            float inputTop = H - (ChatInset + ChatInputH) * u;
            float linesBottom = inputTop - ChatLinesOver * u;
            int chatPx = Mathf.RoundToInt(OptionRows.ChatFontSize * H / 600f);
            if (chatStyle == null || chatStyle.fontSize != chatPx || chatStyle.font == null)
            {
                chatStyle = new GUIStyle(GUI.skin.label) { font = UiText.GetFont(UiText.UbuntuFont), fontSize = chatPx, wordWrap = true, richText = true, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), alignment = TextAnchor.UpperLeft, margin = new RectOffset(0, 0, 0, 0) };
                chatHint = new GUIStyle(chatStyle) { wordWrap = false, alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(14f * H / 600f) };
            }
            var style = chatStyle;
            float wrapW = (ChatBoxW - ChatTextX - 1.5f) * u, pitch = ChatPitch * u;
            float areaH = linesBottom - box.y;
            string myName = me != null ? me.Name : "";
            float starW = ChatStarAdvance * u;
            int indent = Mathf.CeilToInt(starW / Mathf.Max(1f, TmpGui.CalcSize(style, " ").x));

            var shown = chatShown; var heights = chatHeights; float used = 0f;
            shown.Clear(); heights.Clear();
            chatScroll = Mathf.Clamp(chatScroll, 0, Mathf.Max(0, chat.Count - 1));
            for (int i = chat.Count - 1 - chatScroll; i >= 0; i--)
            {
                var line = chat[i];
                float age = Time.time - line.Time;
                if (!chatOpen && chatScroll == 0 && age > ChatShownSeconds) break;
                bool star = line.Stars >= 0 && line.Name.Length > 0 && !line.Name.StartsWith("#") && !line.Name.StartsWith("*");
                float h = Mathf.Max(pitch, TmpGui.CalcHeight(style, ChatRich(line, myName, star ? indent : 0, false), wrapW) + ChatGap * u);
                if (used + h > areaH && shown.Count > 0) break;
                shown.Add(line); heights.Add(h); used += h;
            }

            if (chatOpen)
            {
                var old0 = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f); GuiBatch.DrawTexture(new Rect(box.x, box.y, box.width, linesBottom - box.y + 2f * u), Texture2D.whiteTexture);
                GUI.color = new Color(0f, 0f, 0f, 0.85f); GuiBatch.DrawTexture(new Rect(box.x, inputTop, box.width + 22.7f * u, ChatInputH * u), Texture2D.whiteTexture);
                GUI.color = old0;
                if (e.type == EventType.ScrollWheel && new Rect(box.x, box.y, box.width, box.height).Contains(e.mousePosition))
                {
                    chatScroll = Mathf.Max(0, chatScroll - Mathf.RoundToInt(Mathf.Sign(e.delta.y) * 3f)); e.Use();
                }
                DrawChatBar(box, linesBottom, u, shown.Count);
            }
            else
            {
                var chatKey = Options.Key(Act.Chat);
                if (chatHintText == null || chatHintKey != chatKey) { chatHintKey = chatKey; chatHintText = "[" + Options.KeyName(chatKey) + "] To Chat"; }
                UiText.Flat(new Rect(box.x + 49.9f * u, H - (ChatInset + ChatInputH) * u, 300f * u, ChatInputH * u), chatHintText, chatHint, new Color(1f, 1f, 1f, 0.5f));
            }

            var old = GUI.color;
            float y = linesBottom;
            for (int n = 0; n < shown.Count; n++)
            {
                var line = shown[n]; float h = heights[n];
                y -= h;
                float age = Time.time - line.Time;
                float alpha = chatOpen || chatScroll > 0 || age <= ChatShownSeconds ? 1f : 0f;
                if (alpha <= 0f) continue;
                bool star = line.Stars >= 0 && line.Name.Length > 0 && !line.Name.StartsWith("#") && !line.Name.StartsWith("*");
                var r = new Rect(box.x + ChatTextX * u, y + 1f * u, wrapW, h);
                string rich = ChatRich(line, myName, star ? indent : 0, false);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                if (TmpGui.Enabled) TmpGui.Label(r, rich, style, UiText.UbuntuUnderlay);
                else { string shadow = ChatRich(line, myName, star ? indent : 0, true); foreach (var o in OutlineOffsets) TmpGui.Label(new Rect(r.x + o.x, r.y + o.y, r.width, r.height), shadow, style); TmpGui.Label(r, rich, style); }
                DrawChatEmotes(line, rich, r, style, u, alpha);
                if (star)
                {
                    if (starTexture == null) MakeStarTextures();
                    float s = ChatStar * u, sx = r.x + ChatStarX * u, sy = r.y + ((ChatPitch - ChatGap) * u - s) / 2f;
                    GUI.color = new Color(1f, 1f, 1f, alpha); GuiBatch.DrawTexture(new Rect(sx, sy, s, s), starBackground);
                    var sc = Sidebar.StarColor(line.Stars, data); sc.a = alpha;
                    GUI.color = sc; GuiBatch.DrawTexture(new Rect(sx + 1, sy + 1, s - 2, s - 2), starTexture);
                }
            }
            GUI.color = old;
            DrawChatButtons(box, u, H, style);
        }

        private void DrawChatBar(Rect box, float linesBottom, float u, int fits)
        {
            int most = chat.Count - 1;
            if (fits <= 0 || chat.Count <= fits) return;
            float k = MenuUi.K;
            var track = new Rect((box.x - 2f * u) / k, box.y / k, 4f * u / k, (linesBottom - box.y) / k);
            float len = Mathf.Max(10f, track.height * fits / chat.Count);
            float top = most - Mathf.Clamp(chatScroll, 0, most);
            var mouse = MenuUi.Mouse;
            top = ScrollDrag.Update("chat", track, ScrollDrag.Handle(track, len, top, most, true), top, most, fits, true, mouse);
            chatScroll = Mathf.Clamp(most - Mathf.RoundToInt(top), 0, most);
            var grip = ScrollDrag.Handle(track, len, most - chatScroll, most, true);
            MenuUi.Fill(grip, ScrollDrag.Tint("chat", grip, true, mouse));
        }

        private void DrawChatButtons(Rect box, float u, float H, GUIStyle style)
        {
            var e = Event.current;
            var oldM = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1f));
            float top = H / u - ChatInset - ChatInputH, left = ChatInset;
            var social = new Rect(left, top, 22f, 22f);
            var party = new Rect(left + 22.3f, top, 22f, 22f);
            var mouse = e.mousePosition;
            string tip = null;
            if (!chatOpen)
            {
                tip = ChatButton(social, "icon_socials_0", "Social", mouse) ?? tip;
                tip = ChatButton(party, "icon_socials_1", "Party", mouse) ?? tip;
            }
            if (sidebar.HasInvites && !chatOpen)
                HudArt.Draw(new Rect(social.center.x + 6f - 4f, social.center.y - 8f - 4f, 8f, 8f), "circle", new Color32(0x14, 0x8D, 0xFF, 255));
            if (tip != null)
            {
                if (chatTipStyle == null || chatTipStyle.font != style.font) chatTipStyle = new GUIStyle(style) { fontSize = 13, wordWrap = false, alignment = TextAnchor.LowerLeft };
                OutlinedLabel(new Rect(left, top - 20f, 120f, 18f), tip, chatTipStyle, Color.white);
            }
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (chatOpen) { }
                else if (social.Contains(mouse)) { sidebar.ToggleSocial(); e.Use(); }
                else if (party.Contains(mouse)) { sidebar.TogglePartyFinder(); e.Use(); }
            }
            GUI.matrix = oldM;
        }

        private static string ChatButton(Rect r, string icon, string name, Vector2 mouse)
        {
            bool over = r.Contains(mouse);
            if (over) { KeyboardMouseInput.Dragging = true; var oc = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.25f); GuiBatch.DrawTexture(r, Texture2D.whiteTexture); GUI.color = oc; }
            HudArt.Draw(new Rect(r.center.x - 10f, r.center.y - 10f, 20f, 20f), icon);
            return over ? name : null;
        }
        private GUIStyle chatTipStyle;

        private bool chatOpen, chatFocus;
        private int chatDeselect;
        private string chatText = "";

        private void HandleChatBox()
        {
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (!chatOpen)
            {
                if (ChatKey(e, Act.Chat) || (enter && Options.Key(Act.Chat) == KeyCode.Return)) { chatOpen = true; chatFocus = true; chatText = ""; e.Use(); }
                else if (ChatKey(e, Act.ChatCommand) && !menu.Open) { chatOpen = true; chatFocus = true; chatText = "/"; e.Use(); }
                else if (ChatKey(e, Act.GuildChat) && !menu.Open) { chatOpen = true; chatFocus = true; chatText = "/g "; historyIndex = -1; e.Use(); }
                else if (ChatKey(e, Act.PartyChat) && !menu.Open) { chatOpen = true; chatFocus = true; chatText = "/p "; historyIndex = -1; e.Use(); }
                else if (e.type == EventType.KeyDown && !menu.Open && (e.modifiers & ~(EventModifiers.Shift | EventModifiers.CapsLock | EventModifiers.Numeric | EventModifiers.FunctionKey)) == 0)
                {
                    if (ChatKey(e, Act.Tell))
                    {
                        if (tellPartners.Count > 0)
                        {
                            int dir = (e.modifiers & EventModifiers.Shift) != 0 ? 1 : -1;
                            tellCycle = tellCycle < 0 ? (dir < 0 ? tellPartners.Count - 1 : 0) : (tellCycle + dir + tellPartners.Count) % tellPartners.Count;
                            chatOpen = true; chatFocus = true; chatText = "/tell " + tellPartners[tellCycle] + " "; historyIndex = -1;
                        }
                        e.Use();
                    }
                    else if (ChatKey(e, Act.ScrollChatUp)) { chatScroll += 7; e.Use(); }
                    else if (ChatKey(e, Act.ScrollChatDown)) { chatScroll = Mathf.Max(0, chatScroll - 7); e.Use(); }
                }
            }
            else if (enter)
            {
                if (chatText.Trim() == "/idletest")
                {
                    IdleMinuteSeconds = IdleMinuteSeconds < 2f ? 60f : 1f;
                    AddChat("*Client*", IdleMinuteSeconds < 2f ? "Idle test on: stay still for 20 seconds." : "Idle test off.");
                }
                else if (chatText.StartsWith("/sound ", StringComparison.OrdinalIgnoreCase)) AddChat("*Client*", AudioManager.Play(chatText.Substring(7).Trim()) ? "Playing." : "No such sound (or it is still loading).");
                else if (chatText.StartsWith("/music ", StringComparison.OrdinalIgnoreCase)) AddChat("*Client*", AudioManager.PlayMusic(chatText.Substring(7).Trim()) ? "Changing the music." : "No such track.");
                else if (chatText.Trim() == "/audio") AddChat("*Client*", AudioManager.Status());
                else if (chatText.Trim().Equals("/market", StringComparison.OrdinalIgnoreCase)) sidebar.OpenMarket();
                else if (chatText.Trim().Equals("/dyes", StringComparison.OrdinalIgnoreCase)) sidebar.ShowDyes();
                else if (chatText.Trim() == "/giveitem")
                {
                    if (CanGiveItems) sidebar.OpenGive(); else AddChat("*Client*", "Give Item needs rank 7.");
                }
                else if (chatText.Trim() == "/editor") OpenMapEditor();
                else if (EmoteChatCommand(chatText.Trim())) { }
                else if (LogChatCommand(chatText.Trim())) { }
                else if (chatText.Trim().Length > 0 && con != null)
                {
                    con.Send(new PlayerTextPacket { Text = chatText });
                    if (chatText.StartsWith("/tell ", StringComparison.OrdinalIgnoreCase) || chatText.StartsWith("/t ", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = chatText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length > 2) { tellPartners.Remove(parts[1]); tellPartners.Add(parts[1]); tellCycle = -1; }
                    }
                    if (sentHistory.Count == 0 || sentHistory[sentHistory.Count - 1] != chatText) sentHistory.Add(chatText);
                    if (sentHistory.Count > 10) sentHistory.RemoveAt(0);
                }
                historyIndex = -1;
                chatOpen = false; chatText = ""; GUI.FocusControl(null); e.Use();
            }
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { chatOpen = false; GUI.FocusControl(null); e.Use(); }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow) && sentHistory.Count > 0)
            {
                historyIndex = e.keyCode == KeyCode.UpArrow ? (historyIndex < 0 ? sentHistory.Count - 1 : Mathf.Max(0, historyIndex - 1)) : (historyIndex < 0 ? -1 : historyIndex + 1);
                if (historyIndex >= sentHistory.Count) historyIndex = -1;
                chatText = historyIndex < 0 ? "" : sentHistory[historyIndex]; chatFocus = true; chatDeselect = 3; e.Use();
            }
            else if (ChatKey(e, Act.Tell) && tellPartners.Count > 0)
            {
                int dir = (e.modifiers & EventModifiers.Shift) != 0 ? 1 : -1;
                tellCycle = tellCycle < 0 ? (dir < 0 ? tellPartners.Count - 1 : 0) : (tellCycle + dir + tellPartners.Count) % tellPartners.Count;
                chatText = "/tell " + tellPartners[tellCycle] + " "; chatFocus = true; chatDeselect = 3; e.Use();
            }
            else if (ChatKey(e, Act.ScrollChatUp)) { chatScroll += 7; e.Use(); }
            else if (ChatKey(e, Act.ScrollChatDown)) { chatScroll = Mathf.Max(0, chatScroll - 7); e.Use(); }
            KeyboardMouseInput.Typing = chatOpen || menu.Open;
            if (!chatOpen) return;

            float cu = ChatUnit, fu = UnityEngine.Screen.height / 600f;
            var style = new GUIStyle(GUI.skin.textField) { font = UiText.GetFont(UiText.UbuntuFont), fontSize = Mathf.RoundToInt(14f * fu), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(Mathf.RoundToInt(4f * cu), Mathf.RoundToInt(34f * cu), 0, 0) };
            style.normal.background = null; style.focused.background = null; style.hover.background = null; style.active.background = null;
            style.normal.textColor = style.focused.textColor = style.hover.textColor = style.active.textColor = Color.white;
            var rect = new Rect(ChatInset * cu, UnityEngine.Screen.height - (ChatInset + ChatInputH) * cu, (ChatBoxW + 22.7f) * cu, ChatInputH * cu);
            GUI.SetNextControlName("chatinput");
            chatText = TmpGui.TextField(rect, chatText, (int)ChatMaxCharacters, style);
            TmpGui.Label(new Rect(rect.xMax - 40f * cu, rect.y, 32f * cu, rect.height), ((int)ChatMaxCharacters - chatText.Length).ToString(), new GUIStyle(style) { fontSize = Mathf.RoundToInt(10f * fu), alignment = TextAnchor.MiddleRight, padding = new RectOffset(0, 0, 0, 0), normal = { textColor = new Color(0.5f, 0.5f, 0.5f, 0.5f) } });
            if (chatFocus)
            {
                GUI.FocusControl("chatinput");
                if (GUI.GetNameOfFocusedControl() == "chatinput")
                {
                    chatFocus = false; chatDeselect = 3;
                }
            }
            if (chatDeselect > 0 && GUI.GetNameOfFocusedControl() == "chatinput")
            {
                var editor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
                if (editor != null) { editor.text = chatText; editor.cursorIndex = editor.selectIndex = chatText.Length; }
                if (e.type == EventType.Repaint) chatDeselect--;
            }
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
