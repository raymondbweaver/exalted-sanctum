using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private void DrawHudUnderDeath()
        {
            if (me == null || Event.current.type != EventType.Repaint) return;
            DrawHud(true);
            float tint = Mathf.Clamp01((Time.time - dead.Started - 0.5f) / 0.7f);
            DeathUi.Fill(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), new Color(0.42f, 0.42f, 0.42f, 0.55f * tint));
        }

        private Material screenTintMat;

        private void DrawHud(bool frozen = false)
        {
            var lbl = GUI.skin.label;
            if (starTexture == null) MakeStarTextures();

            if (!frozen && !menu.Open) goldShop.TakeInput();
            FrameLog.Site("hud:goldinput");
            if (Time.time < Particles.ScreenTintEnd && Event.current.type == EventType.Repaint) DrawScreenTint();
            FrameLog.Begin(FrameLog.GuiOverlays); combat.DrawOverlays(cam); FrameLog.End(FrameLog.GuiOverlays);
            FrameLog.Site("combat:overlays");

            DrawScreenEffects();
            FrameLog.Site("gui:screenfx");

            FrameLog.Begin(FrameLog.GuiHud);
            var oldMatrix = GUI.matrix;
            float k = Sidebar.Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var questObj = hud.QuestObjectId > 0 ? world.Find(hud.QuestObjectId) : null;
            hud.CharactersArea = InCharactersArea;
            var sw = CharactersPanel.PanelRect; float swk = MenuUi.K / k;
            hud.NoticeCover = CanUseCharacters && !frozen && charsPanel.Open ? new Rect(sw.x * swk, sw.y * swk, sw.width * swk, sw.height * swk) : new Rect();
            FrameLog.Site("hud:setup");
            hud.Draw(me, mapName, (UnityEngine.Screen.width - Sidebar.PixelWidth) / k, Stat(StatsType.Level));
            FrameLog.Site("hud:draw");
            var eventClicked = hud.DrawEvents(me, mapName, !frozen && !menu.Open);
            if (eventClicked == Hud.EventButton.Shop) sidebar.OpenShop();
            else if (eventClicked == Hud.EventButton.Customize) sidebar.ShowDyes();
            else if (eventClicked == Hud.EventButton.AccountLevel) sidebar.OpenAccountLevels();
            FrameLog.Site("hud:giftshop");
            if (findObject == null) findObject = world.Find;
            if (Options.Bool(OptionRows.BossBarsOption, true)) hud.DrawBossBars(findObject, me, (UnityEngine.Screen.width - Sidebar.PixelWidth) / k);
            sidebar.DrawDungeonModsView((UnityEngine.Screen.width - Sidebar.PixelWidth) / k, mapName, !frozen && !menu.Open);
            GUI.matrix = oldMatrix;
            FrameLog.Site("hud:bossbars");
            DrawPerfReadout();
            FrameLog.Site("hud:stats");
            hud.DrawQuestMarker(cam, questObj, me);
            FrameLog.Site("hud:quest");
            hud.DrawStrangerArrows(cam, world.Players, me);
            hud.DrawPartyArrows(cam, sidebar.PartyMembers());
            FrameLog.Site("hud:party");
            FrameLog.End(FrameLog.GuiHud);

            FrameLog.Begin(FrameLog.GuiChat);
            if (Options.Bool("showChat", true)) DrawChat();
            FrameLog.End(FrameLog.GuiChat);
            FrameLog.Site("gui:chat");
            DrawSigns();
            FrameLog.Site("gui:signs");

            FrameLog.Begin(FrameLog.GuiNames);
            if (Options.Bool("playerNames", true) && !Options.Bool("hidePlayers", false)) DrawPlayerNames();
            FrameLog.Site("names:players");
            DrawPortalNames();
            DrawHoverLabels();
            FrameLog.Site("names:portals");
            if (Options.Bool("bubbles", true)) DrawBubbles();
            DrawEmoteWheel();
            DrawShopBalloons();
            FrameLog.Site("names:bubbles");
            DrawHelperDialog();
            FrameLog.End(FrameLog.GuiNames);
            FrameLog.Site("names:helper");
            FrameLog.Begin(FrameLog.GuiSidebar);
            WireSidebar();
            bool menuOpen = menu.Open;
            FrameLog.Site("sidebar:wiring");
            if (menuOpen && menu.Paused && Event.current.type == EventType.Repaint)
            {
                Sidebar.Inert = true;
                try { sidebar.Draw(me, myPos); }
                finally { Sidebar.Inert = false; }
            }
            if (!menuOpen)
            {
                sidebar.Draw(me, myPos);
                FrameLog.Site("sidebar:draw");
                if (CanUseCharacters && !frozen) charsPanel.Draw();
                FrameLog.Site("sidebar:chars");
                sidebar.DrawSwitchPopup(me);
                DrawPopups();
                FrameLog.Site("sidebar:popups");
                if (sidebar.WantsKeyboard) { chatOpen = false; KeyboardMouseInput.Typing = true; }
                else if (!frozen) HandleChatBox();
                if (!frozen) goldShop.Draw();
                FrameLog.Site("gui:chatbox");
            }
            else KeyboardMouseInput.Typing = true;
            FrameLog.End(FrameLog.GuiSidebar);
            if (!menuOpen) HelperDialogClick();
            if (frozen) return;
            menu.Draw();
            FrameLog.Site("gui:menu");
            if (!menuOpen && !menu.Open && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { if (!sidebar.CloseWindows()) menu.OpenMenu(); Event.current.Use(); }
            DrawCursor(menu.Open);
            FrameLog.Site("gui:cursor");
        }

        private void DrawPopups()
        {
            sidebar.DrawRitualPopup(me);
            sidebar.DrawForgePopup(me);
            sidebar.DrawEnchantPopup(me);
            sidebar.DrawHatchPopup();
            sidebar.DrawPetScreens(me);
            sidebar.DrawSkinRecyclePopup();
            sidebar.DrawKeyRefinePopup(me);
            sidebar.DrawChestChoicePopup();
            sidebar.DrawInfoPopup();
            sidebar.DrawAccountUnlockPopup(me);
            sidebar.DrawPlayerWardrobe(me);
            sidebar.DrawDailyQuests(me);
            sidebar.DrawLoginCalendar(me);
            sidebar.DrawAccountLevels(me);
            sidebar.DrawMissionScreens(me);
            sidebar.DrawBattlePassScreens(me);
            sidebar.DrawShop(me);
            DrawGameNews();
            sidebar.DrawDyes(me);
        }

        private void WireSidebar()
        {
            sidebar.AreaName = mapName;
            sidebar.IsAdmin = account != null && account.Admin;
            sidebar.IsStaff = account != null && account.Staff;
            if (account != null) sidebar.Account = account;
            WireWardrobeEmotes();
            if (sidebar.OpenNews == null) sidebar.OpenNews = OpenGameNews;
            if (sidebar.OpenGold == null) sidebar.OpenGold = goldShop.Show;
            sidebar.NewsShown = InGameNewsUp;
            sidebar.TutorialPromptsForCheck.DoneStage = account != null ? account.TutorialStage : 0;
            if (sidebar.PrefillChat == null) sidebar.PrefillChat = text => { chatOpen = true; chatFocus = true; chatText = text; };
        }

        private void DrawScreenTint()
        {
            var view = new Rect(0, 0, UnityEngine.Screen.width - Sidebar.PixelWidth, UnityEngine.Screen.height);
            if (screenTintMat == null) { var sh = Shader.Find("ExaltedSanctum/GUI Multiply"); if (sh != null) screenTintMat = new Material(sh); }
            if (screenTintMat != null)
            {
                GuiBatch.Flush();
                screenTintMat.SetColor("_Color", Particles.ScreenMultiplier);
                Graphics.DrawTexture(view, Texture2D.whiteTexture, screenTintMat);
            }
            else
            {
                var old = GUI.color;
                GUI.color = Particles.ScreenTint;
                GuiBatch.DrawTexture(view, Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        private void SteerSummons()
        {
            if (Options.Down(Act.SummonAutoControl)) Options.SetBool("alwaysControlSummons", !Options.Bool("alwaysControlSummons", false));
            bool held = Options.Held(Act.ControlSummons) || Options.Bool("alwaysControlSummons", false);
            if (!held || con == null || mySummons.Count == 0 || Time.time < nextSteer) return;
            nextSteer = Time.time + 0.1f;
            var cursor = myPos + KeyboardMouseInput.MouseOffset();
            mySummons.RemoveWhere(id => world.Find(id) == null);
            foreach (int id in mySummons)
            {
                var o = world.Find(id);
                if (o.Info != null && o.Info.FollowMouse)
                    con.Send(new CreepMovePacket { ObjectId = id, Time = NowMs, Position = new Position(cursor.x, cursor.y) });
            }
        }

        private void DrawCursor(bool everywhere)
        {
            bool overGame = Input.mousePosition.x < UnityEngine.Screen.width - Sidebar.PixelWidth && Input.mousePosition.x >= 0 && Input.mousePosition.y >= 0
                && Input.mousePosition.y <= UnityEngine.Screen.height && screen == Screen.Playing;
            overGame |= everywhere;
            if (Cursor.visible == overGame) Cursor.visible = !overGame;
            if (!overGame) return;
            float size = 22f * Options.Float("cursorSize", 8f) / 8f;
            var m = Event.current.mousePosition;
            GuiBatch.DrawTexture(new Rect(m.x - size / 2f, m.y - size / 2f, size, size), GameMenu.CursorTexture(Options.Int("cursor", 0)));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
