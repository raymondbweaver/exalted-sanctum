using System;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int forgeConfirm;
        private int forgeSuccessItem = -1;
        private float forgeSuccessAt;
        private int forgeTutorial = -1;
        private const string ForgeTutorialKey = "forgeTutorialDone";
        private static readonly Color ForgeWarning = new Color32(0xDE, 0x2D, 0x41, 255);
        private static readonly string[] ForgeTutorialText = {
            "Welcome to <color=#ff8800>Forge</color>!\nHere you will be able to dismantle old equipment in order to obtain materials to craft new ones.",
            "Select the equipment from the list to start, try <color=#ff8800>forging</color> it.\n\nMaterials and forge fire will be consumed!",
            "Some recipes require you to include items you own as ingredients.\n\nTo do this, select the <color=#ff8800>equipment</color> on the <color=#ff8800>dismantle page</color> before forging a new item.\n\nThe item will be consumed!",
            "You can also <color=#ff8800>Dismantle</color> the selected equipment using the related <color=#ff8800>button</color> and get materials.\n\nItems and forge fire will be consumed!",
            "You can find new <color=#ff8800>blueprints</color> that unlock additional crafting options!\n\nBut be careful, some of them have unique requirements that you'll need to obtain!" };

        private bool ForgeTakesInput { get { return forgeConfirm == 0 && forgeSuccessItem < 0 && forgeTutorial != 0 && forgeTutorial != 4; } }

        private void DrawForgeOverlays(WorldObject me, ForgeRecipe recipe, float W, float H, bool repaint)
        {
            if (repaint)
            {
                if (forgeTutorial >= 0) DrawForgeTutorial(me, recipe, W, H);
                if (forgeConfirm != 0) DrawForgeConfirm(recipe, W, H);
                if (forgeSuccessItem >= 0) DrawForgeSuccess(W, H);
                return;
            }
            if (forgeSuccessItem >= 0) DrawForgeSuccess(W, H);
            else if (forgeConfirm != 0) DrawForgeConfirm(recipe, W, H);
            else if (forgeTutorial >= 0) DrawForgeTutorial(me, recipe, W, H);
        }

        private void AskForge(bool craft)
        {
            forgeConfirm = craft ? 2 : 1;
            AudioManager.Play("button_click");
            if (!craft && forgeTutorial == 3) forgeTutorial = 4;
        }

        private void ProceedForge(ForgeRecipe recipe)
        {
            if (forgeConfirm == 2 && recipe != null) host.Send(new ForgeRequestPacket { Mode = ForgeRequestPacket.Craft, Target = recipe.Type, Offers = forgeOffers });
            else if (forgeConfirm == 1) host.Send(new ForgeRequestPacket { Mode = ForgeRequestPacket.Dismantle, Offers = forgeOffers });
            forgeConfirm = 0;
        }

        private void DrawForgeConfirm(ForgeRecipe recipe, float W, float H)
        {
            var e = Event.current;
            bool craft = forgeConfirm == 2;
            if (craft && recipe == null) { forgeConfirm = 0; return; }
            var r = new Rect(W / 2f - 200f, H / 2f - 110f, 400f, 220f);
            MenuUi.Popup(r, "Are you sure?");
            var outcome = craft ? CraftOutcome(recipe) : ForgeRules.Dismantle(forgeOffered, forgeHave, forgeCaps, forgeFire, data.ForgeSettings.DismantleFirePercent);
            string text = craft ? "Forge " + ItemName(recipe.Type) + "? Materials and forge fire will be consumed!" : "Items will be broken down for materials without forging anything.";
            if (outcome.Lost.Any(l => l > 0))
                text += "\nDue to materials cap you will lose: " + string.Join(", ", Enumerable.Range(0, ForgeRules.Materials).Where(m => outcome.Lost[m] > 0)
                    .Select(m => outcome.Lost[m] + " " + ForgeRules.Names[m]).ToArray());
            var tc = new Rect(r.x + 32f, r.center.y - 8f - 56f, 336f, 112f);
            float y = tc.y;
            if (forgeOffers.Length > 0)
            {
                const string warn = "Selected Items Will Be Lost!";
                float w = MenuUi.TextWidth(warn, 23f), left = tc.center.x - (w + 20f) / 2f;
                ForgeImage(new Rect(left, y + 8f, 16f, 16f), "symbols_0", ForgeWarning);
                MenuUi.Text(new Rect(left + 20f, y, w + 2f, 32f), warn, 23f, ForgeWarning);
                y += 32f;
            }
            float size = 23f;
            while (size > 13f && MenuUi.TextHeight(text, size, tc.width) > tc.yMax - y) size -= 2f;
            MenuUi.Text(new Rect(tc.x, y, tc.width, tc.yMax - y), text, size, Color.white, TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 100f - 44f, r.yMax - 32f - 16f, 88f, 32f), "Cancel", "button_secondary")) forgeConfirm = 0;
            else if (MenuUi.Button(new Rect(r.center.x + 50f - 92f, r.yMax - 32f - 16f, 184f, 32f), "Proceed", "button_primary", 18f, outcome.Ok)) ProceedForge(recipe);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        private void ShowForgeSuccess(int type) { forgeSuccessItem = type; forgeSuccessAt = Time.realtimeSinceStartup; forgeConfirm = 0; }

        private void DrawForgeSuccess(float W, float H)
        {
            var e = Event.current;
            float t = Time.realtimeSinceStartup - forgeSuccessAt;
            if (t > 4f || (e.type == EventType.MouseDown && t > 0.4f)) { forgeSuccessItem = -1; if (e.type == EventType.MouseDown) e.Use(); return; }
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) { e.Use(); return; }
            if (e.type != EventType.Repaint) return;
            var c = new Vector2(W / 2f, H / 2f);
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.75f * Mathf.Clamp01(t / 0.2f)));
            float s = Mathf.Max(W, H) + 720f;
            var spiral = new Rect(c.x - s / 2f, c.y - s / 2f, s, s);
            ForgeTurned(spiral, t * 40f, () => ForgeImage(spiral, "animation_spiral", new Color(1f, 1f, 1f, 0.35f * Mathf.Clamp01((t - 0.1f) / 0.4f))));
            float k = t < 0.35f ? Mathf.SmoothStep(0f, 1.3f, t / 0.35f) : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.35f) / 0.25f)), size = 48f * k;
            Icon(MenuUi.Px(new Rect(c.x - size / 2f, c.y - size / 2f, size, size)), forgeSuccessItem, null, -1, false);
            float a = Mathf.Clamp01((t - 0.3f) / 0.3f);
            MenuUi.Text(new Rect(c.x - 150f, c.y - 40f - 12f, 300f, 24f), "Forged", 24f, new Color(0x2D / 255f, 0xEA / 255f, 1f, a), TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(c.x - 300f, c.y + 48f - 21f, 600f, 42f), ItemName(forgeSuccessItem), 42f, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter);
            if (t < 0.3f) MenuUi.Fill(new Rect(0, 0, W, H), new Color(1f, 1f, 1f, 1f - t / 0.3f));
        }

        private void StartForgeTutorial()
        {
            int done = 0;
            try { done = PlayerPrefs.GetInt(ForgeTutorialKey, 0); } catch (Exception) { }
            forgeTutorial = done != 0 ? -1 : 0;
        }

        private void EndForgeTutorial()
        {
            forgeTutorial = -1;
            try { PlayerPrefs.SetInt(ForgeTutorialKey, 1); PlayerPrefs.Save(); } catch (Exception) { }
        }

        private void DrawForgeTutorial(WorldObject me, ForgeRecipe recipe, float W, float H)
        {
            var e = Event.current;
            int step = forgeTutorial;
            float cx = W / 2f, cy = H / 2f;
            Rect r;
            switch (step)
            {
                case 1: r = new Rect(cx + 255.8f - 160f, cy - 73.6f - 100f, 320f, 200f); break;
                case 2: r = new Rect(cx - 96f - 155.7f, cy - 103f - 131.72f, 311.4f, 263.44f); break;
                case 3: r = new Rect(cx - 89.3f - 155.7f, cy + 152.05f - 104.6f, 311.4f, 209.19f); break;
                default: r = new Rect(cx - 200f, cy - 110f, 400f, 220f); break;
            }
            bool blocking = step == 0 || step == 4;
            var body = MenuUi.Popup(r, "Blacksmith", blocking);
            string text = ForgeTutorialText[step];
            if (blocking)
            {
                MenuUi.Text(new Rect(r.x + 20f, body.y - 14.1f, r.width - 40f, 125f), text, 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true, true);
                if (step == 0)
                {
                    var icons = new Rect(body.center.x - 88.46f, body.center.y + 8.2f - 17.81f, 176.91f, 35.62f);
                    for (int m = 0; m < ForgeRules.Materials; m++)
                        ForgeImage(new Rect(icons.x + m * icons.width / 4f + (icons.width / 4f - 32f) / 2f, icons.center.y - 16f, 32f, 32f), MaterialSprites[m]);
                }
                if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 35f - 16f, 180f, 32f), "OK", "button_secondary"))
                {
                    if (step == 0) forgeTutorial = 1; else EndForgeTutorial();
                }
                if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
                return;
            }
            float textTop = body.y + 8f;
            if (step != 3)
            {
                var slot = new Rect(body.center.x - 20f, body.center.y - (step == 2 ? 71.8f : 44.7f) - 20f, 40f, 40f);
                ForgeImage(slot, "gui_inventory");
                int item = -1;
                if (step == 1) item = recipe != null ? recipe.Type : ForgeList(me).Select(f => f.Type).DefaultIfEmpty(-1).First();
                else { var slots = DismantleSlots(me, recipe); if (slots.Count > 0) item = SlotItem(me, slots[0]); }
                if (item >= 0) Icon(MenuUi.Px(slot), item, null, -1, false);
                textTop = slot.yMax + 6f;
            }
            MenuUi.Text(new Rect(r.x + 20f, textTop, r.width - 40f, body.yMax - 10f - textTop), text, 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true, true);
            if (MenuUi.Clicked(r)) { AudioManager.Click(); forgeTutorial = step + 1; }
        }

        private static void DrawForgeTip(string tip, Vector2 mouse, float W, float H)
        {
            float w = Mathf.Min(220f, MenuUi.TextWidth(tip, 14f) + 18f), h = MenuUi.TextHeight(tip, 14f, w - 16f) + 12f;
            var r = new Rect(Mathf.Min(mouse.x + 14f, W - w - 4f), Mathf.Min(mouse.y + 14f, H - h - 4f), w, h);
            MenuUi.Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), new Color32(0x1E, 0x1E, 0x1E, 0xF0));
            ForgeSliced(r, "tooltip_normal");
            MenuUi.Text(new Rect(r.x + 8f, r.y + 6f, r.width - 16f, r.height - 12f), tip, 14f, Color.white, TextAnchor.UpperLeft, true);
        }

    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
