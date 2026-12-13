using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int wardEntrance;
        private bool entrancesAsked;
        private readonly HashSet<int> ownedEntrances = new HashSet<int>();
        private int chosenEntrance;
        private float entranceShownAt;
        private readonly List<EntranceFx.Piece> previewPieces = new List<EntranceFx.Piece>();
        private List<EntranceDef> entranceRows;
        private float previewLastT = -1f;
        private int previewSounds;
        private static readonly Color EntranceTag = new Color32(0xD8, 0x94, 0x05, 255), EntranceTagFoot = new Color32(0x8A, 0x5A, 0x00, 255);

        public void OnEntranceResult(EntranceResultPacket p)
        {
            if (p.Owned != null && (p.Owned.Length > 0 || p.Mode == EntranceRules.List)) { ownedEntrances.Clear(); ownedEntrances.UnionWith(p.Owned); }
            chosenEntrance = p.Chosen;
            if (p.Success && p.Mode == EntranceRules.Buy) ownedEntrances.Add(p.Type);
            if (p.Mode == EntranceRules.List) { SelectEntranceRow(chosenEntrance); return; }
            bool boxed = p.Mode == EntranceRules.Buy && PurchaseAnswered(p.Success);
            wardMessage = boxed && p.Success ? "" : p.Message ?? "";
            wardMessageOk = p.Success;
            wardMessageAt = Time.unscaledTime;
            AudioManager.Play(p.Success ? "button_click" : "error");
        }

        private List<EntranceDef> EntranceRows
        {
            get
            {
                if (entranceRows == null) { entranceRows = new List<EntranceDef>(); foreach (var d in data.Entrances.All) if (d.InWardrobe) entranceRows.Add(d); }
                return entranceRows;
            }
        }

        private void SelectEntranceRow(int type)
        {
            var all = EntranceRows;
            wardEntrance = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].Type == type) wardEntrance = i + 1;
            entranceShownAt = Time.unscaledTime;
        }

        private bool OwnsEntrance(int type) { return type == EntranceRules.Default || ownedEntrances.Contains(type); }

        private EntranceDef EntranceRow(int i) { return i <= 0 || i > EntranceRows.Count ? null : EntranceRows[i - 1]; }

        private Rect EntranceList(Rect c) { return new Rect(c.x + 0.04f * c.width, c.y + 52.8f, 0.39f * c.width + 98.52f, c.height - 52.8f - 26.4f); }

        private Rect EntranceRowRect(Rect list, int i) { return new Rect(list.x + 5f, list.y + 5f + i * (WardRow + WardGap) - wardScroll, list.width - 20f, WardRow); }

        private void DrawWardEntrances(WorldObject me, Rect c, Event e)
        {
            if (!entrancesAsked) { entrancesAsked = true; host.Send(new EntranceRequestPacket { Mode = EntranceRules.List }); }
            int rows = EntranceRows.Count + 1;
            var list = EntranceList(c);
            MenuUi.Sliced(list, "options_volume_slider", WardListBack);
            float most = Mathf.Max(0f, rows * (WardRow + WardGap) + 15f - list.height);
            if (e.type == EventType.ScrollWheel && list.Contains(MenuUi.Mouse)) wardScroll += e.delta.y * 20f;
            wardScroll = Mathf.Clamp(wardScroll, 0f, most);
            int gold = Stat(me, StatsType.Credits);
            EntranceDef hovered = null;
            for (int i = 0; i < rows; i++)
            {
                var row = EntranceRowRect(list, i);
                if (row.yMax < list.y || row.y > list.yMax) continue;
                var def = EntranceRow(i);
                if (def != null && MenuUi.Over(Rect.MinMaxRect(row.x, Mathf.Max(row.y, list.y), row.xMax, Mathf.Min(row.yMax, list.yMax)))) hovered = def;
                int type = def == null ? EntranceRules.Default : def.Type;
                bool owned = OwnsEntrance(type);
                bool worn = type == chosenEntrance;
                string name = def == null ? "None" : def.Name;
                int price = def == null ? 0 : def.Price;
                GUI.BeginGroup(MenuUi.Px(list));
                var local = new Rect(row.x - list.x, row.y - list.y, row.width, row.height);
                if (i == wardEntrance) MenuUi.Sliced(local, "characters_list_active");
                else MenuUi.Sliced(local, "characters_list_normal", i == 0 ? new Color(0.68f, 0.68f, 0.68f) : new Color(0.48f, 0.48f, 0.48f));
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.04f);
                GuiBatch.DrawTexture(MenuUi.Px(new Rect(local.x, local.y, 44f, local.height)), Texture2D.whiteTexture);
                GUI.color = old;
                var icon = def != null && def.Icon != null ? EntranceFx.Picture(sheets, def.Icon.Sheet, def.Icon.Cells[0], def.Icon.Width, def.Icon.Height, false) : null;
                if (icon != null) WardPicture(new Rect(local.x + 22f - 16f, local.yMax - 6f - 32f, 32f, 32f), icon, 4f);
                float nameW = Mathf.Min(MenuUi.TextWidth(name, 18f), local.width - 56f - (owned ? 0f : 76f));
                float nameY = worn ? local.center.y - 3.5f : local.center.y;
                MenuUi.Text(new Rect(local.x + 48f, nameY - 10f, nameW + 4f, 20f), name, 18f, Color.white);
                if (worn)
                {
                    var tag = new Rect(local.x + 48.2f, local.center.y + 9.7f - 6.8f, 57.6f, 13.6f);
                    GUI.color = EntranceTagFoot;
                    GuiBatch.DrawTexture(MenuUi.Px(tag), Texture2D.whiteTexture);
                    GUI.color = EntranceTag;
                    GuiBatch.DrawTexture(MenuUi.Px(new Rect(tag.x, tag.y, tag.width, tag.height - 1.5f)), Texture2D.whiteTexture);
                    GUI.color = old;
                    MenuUi.Text(new Rect(tag.x, tag.y - 0.5f, tag.width, tag.height), "SELECTED", 12f, Color.white, TextAnchor.MiddleCenter);
                    ForgeImage(new Rect(local.xMax - 84.8f - 9f, local.center.y - 9f, 18f, 18f), "character_classRank_star", Color.white, true);
                }
                var buy = new Rect(row.xMax - 40f - 30f, row.center.y - 13f, 60f, 26f);
                if (!owned) EntrancePriceButton(new Rect(buy.x - list.x, buy.y - list.y, buy.width, buy.height), buy, price, gold >= price);
                GUI.EndGroup();
                if (!owned && buy.y >= list.y && buy.yMax <= list.yMax && MenuUi.Clicked(buy))
                {
                    AskEntrancePurchase(def);
                    if (wardEntrance != i) { wardEntrance = i; entranceShownAt = Time.unscaledTime; }
                    continue;
                }
                if (MenuUi.Clicked(Rect.MinMaxRect(row.x, Mathf.Max(row.y, list.y), row.xMax, Mathf.Min(row.yMax, list.yMax))) && wardEntrance != i)
                {
                    wardEntrance = i; entranceShownAt = Time.unscaledTime;
                }
            }
            if (most > 0f) wardScroll = DrawPetScrollbar("wardrobeentrances.wardScroll.140", new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f), wardScroll, most, list.height);
            MenuUi.Image(new Rect(list.x, list.yMax - 16f, list.width, 16f), "scrollView_gradient_bottom");

            wardEntrance = Mathf.Clamp(wardEntrance, 0, rows - 1);
            var sel = EntranceRow(wardEntrance);
            int selType = sel == null ? EntranceRules.Default : sel.Type;
            var d = new Rect(c.x + 0.65f * c.width - 31f, c.y + 52.8f, 0.33f * c.width, c.height - 52.8f);
            var view = EntranceView(c);
            MenuUi.Sliced(view, "options_volume_slider", WardListBack);
            DrawEntrancePreview(view, me, sel);
            var box = new Rect(d.center.x + 86.44f - 50f, d.y + 154.1f - 50f, 100f, 100f);
            MenuUi.Sliced(box, "character_characterBack");
            var big = sel != null && sel.Icon != null ? EntranceFx.Picture(sheets, sel.Icon.Sheet, sel.Icon.Cells[0], sel.Icon.Width, sel.Icon.Height, false) : SkinThumb(me, CurrentSkin(me));
            if (big != null) WardPicture(new Rect(box.center.x - 43f, box.yMax - 7f - 86f, 86f, 86f), big, 8f);
            MenuUi.Text(new Rect(d.x + 20f, d.y + 208f, d.width - 40f, 44f), sel == null ? "None" : sel.Name, 18f, Color.white, TextAnchor.MiddleCenter, true);
            string text = sel == null ? "Arrive as you are, with no entrance animation." : sel.Description.Length > 0 ? sel.Description : "An entrance animation.";
            if (!OwnsEntrance(selType)) text += "\n" + sel.Price.ToString(System.Globalization.CultureInfo.InvariantCulture) + " Gold";
            MenuUi.Text(new Rect(d.x + 15f, d.y + 258.6f, d.width - 30f, 68.34f), text, 14f, MenuUi.Grey, TextAnchor.UpperCenter, true);
            if (MenuUi.Button(EntranceSelect(c), "Select", "button_primary", 18f, OwnsEntrance(selType)))
                WardSend(new EntranceRequestPacket { Mode = EntranceRules.Choose, Type = selType }, "entrance-choose", selType);
            if (hovered != null) EntranceRowTip(hovered, MenuUi.Mouse);
        }

        private static readonly Color EntranceTipHead = new Color32(0x20, 0x20, 0x22, 255), EntranceTipBody = new Color32(0x2C, 0x2C, 0x2C, 255),
            EntranceTipEdge = new Color32(0x85, 0x85, 0x85, 255);

        private static void EntranceRowTip(EntranceDef def, Vector2 m)
        {
            const float w = 252f, headH = 31f, pad = 16.6f;
            string body = def.Description;
            float bodyH = body.Length > 0 ? MenuUi.TextHeight(body, 14f, w - 2f * pad) + 18f : 0f;
            float h = headH + bodyH;
            float x = m.x < MenuUi.W / 2f ? m.x + 12.5f : m.x - 12.5f - w;
            float y = m.y > MenuUi.H / 2f ? m.y - 10f - h : m.y + 10f;
            var r = new Rect(Mathf.Clamp(x, 2f, Mathf.Max(2f, MenuUi.W - w - 2f)), Mathf.Clamp(y, 2f, Mathf.Max(2f, MenuUi.H - h - 2f)), w, h);
            MenuUi.Fill(new Rect(r.x - 1f, r.y - 1f, w + 2f, h + 2f), EntranceTipEdge);
            MenuUi.Fill(new Rect(r.x, r.y, w, headH), EntranceTipHead);
            if (bodyH > 0f) MenuUi.Fill(new Rect(r.x, r.y + headH, w, bodyH), EntranceTipBody);
            MenuUi.Text(new Rect(r.x + pad, r.y, w - 2f * pad, headH), def.Name, 16f, Color.white);
            if (bodyH > 0f) MenuUi.Text(new Rect(r.x + pad, r.y + headH + 9f, w - 2f * pad, bodyH - 18f), body, 14f, new Color32(0x80, 0x80, 0x80, 255), TextAnchor.UpperLeft, true);
        }

        private void AskEntrancePurchase(EntranceDef def)
        {
            EntranceDef worn = null;
            foreach (var d in EntranceRows) if (d.Type == chosenEntrance) worn = d;
            AskPurchase(new PurchaseAsk
            {
                Old = r => EntranceIcon(r, worn), New = r => EntranceIcon(r, def), Name = def.Name, Gold = def.Price, BoughtTitle = def.Name,
                What = "entrance 0x" + def.Type.ToString("x"),
                Send = () => WardSend(new EntranceRequestPacket { Mode = EntranceRules.Buy, Type = def.Type }, "entrance-buy", def.Type)
            });
        }

        private void EntranceIcon(Rect r, EntranceDef def)
        {
            var icon = def != null && def.Icon != null ? EntranceFx.Picture(sheets, def.Icon.Sheet, def.Icon.Cells[0], def.Icon.Width, def.Icon.Height, false) : null;
            if (icon != null) WardPicture(r, icon, 5f);
        }

        private static void EntrancePriceButton(Rect r, Rect at, int price, bool enough)
        {
            MenuUi.Sliced(r, "button_buy");
            if (MenuUi.Over(at)) MenuUi.Sliced(r, "button_hover");
            string s = price.ToString(System.Globalization.CultureInfo.InvariantCulture);
            float tw = MenuUi.TextWidth(s, 18f);
            float x = r.center.x - (tw + 24f) / 2f;
            MenuUi.Text(new Rect(x, r.y - 1f, tw + 2f, r.height), s, 18f, enough ? Color.white : new Color(1f, 0.45f, 0.45f));
            ForgeImage(new Rect(x + tw + 2f, r.center.y - 11f, 22f, 22f), "gold_icon");
        }

        private static Rect EntranceView(Rect c)
        {
            var d = new Rect(c.x + 0.65f * c.width - 31f, c.y + 52.8f, 0.33f * c.width, c.height - 52.8f);
            return new Rect(d.center.x - 29.18f - 97.83f, d.y + 105.4f - 97.83f, 159f, 195.66f);
        }

        private static Rect EntranceSelect(Rect c)
        {
            var d = new Rect(c.x + 0.65f * c.width - 31f, c.y + 52.8f, 0.33f * c.width, c.height - 52.8f);
            return new Rect(d.center.x - 85f, d.yMax - 42.1f - 16f, 170f, 32f);
        }

        private void DrawEntrancePreview(Rect view, WorldObject me, EntranceDef def)
        {
            float ppt = view.height / EntranceViewfinder.TilesHigh;
            var feet = view.center;
            float t = def == null ? 0f : Mathf.Repeat(Time.unscaledTime - entranceShownAt, def.Length + 0.45f);
            bool held = false;
            if (Event.current.type == EventType.Repaint && def != null && !held)
            {
                float at = EntranceFx.SoundAt(def);
                if (previewLastT >= 0f && (t < previewLastT ? t >= at : previewLastT < at && t >= at)) { AudioManager.Play("other_warp_done"); previewSounds++; }
                previewLastT = t;
            }
            var clip = MenuUi.Px(view);
            var world = EntranceViewfinder.Show(me, Mathf.RoundToInt(clip.width), Mathf.RoundToInt(clip.height), view.width / ppt);
            GUI.BeginGroup(clip);
            if (world != null) GuiBatch.DrawTexture(new Rect(0f, 0f, clip.width, clip.height), world);
            var hero = SkinThumb(me, CurrentSkin(me));
            bool white;
            float show = EntranceFx.Arrival(def, t, out white);
            var whiteHero = white ? EntranceFx.White(hero) : null;
            if (hero != null && show > 0f && whiteHero == null) PreviewSprite(clip, feet, Vector2.zero, 0f, hero, ppt / 10f * show);
            if (whiteHero != null && show > 0f)
            {
                float w = whiteHero.width * ppt / 10f * show, h = whiteHero.height * ppt / 10f * show;
                GuiBatch.DrawTexture(HudArt.Snap(Local(clip, new Rect(feet.x - w / 2f, feet.y - h, w, h))), whiteHero);
            }
            previewPieces.Clear();
            if (def != null && t <= def.Length) EntranceFx.Sample(def, t, previewPieces);
            var turn = Quaternion.Inverse(WorldView.CamRotation);
            foreach (var pc in previewPieces)
            {
                if (pc.Bar)
                {
                    var old = GUI.color;
                    GUI.color = pc.Color;
                    GuiBatch.DrawTexture(Local(clip, new Rect(feet.x + (pc.Across - pc.BarWidth / 2f) * ppt, feet.y - (pc.Z + pc.BarHeight) * ppt, pc.BarWidth * ppt, pc.BarHeight * ppt)), Texture2D.whiteTexture);
                    GUI.color = old;
                    continue;
                }
                var s = turn * new Vector3(pc.Ground.x, -pc.Ground.y, 0f);
                var ground = new Vector2(s.x, -s.y);
                if (pc.Square)
                {
                    var at = feet + (ground - new Vector2(0f, pc.Z)) * ppt;
                    float h = pc.Size / 2000f * ppt, o = h + Mathf.Max(0.02f * ppt, 1f / MenuUi.K);
                    var old = GUI.color;
                    GUI.color = new Color(0f, 0f, 0f, 0.8f * pc.Color.a);
                    GuiBatch.DrawTexture(Local(clip, new Rect(at.x - o, at.y - o, 2f * o, 2f * o)), Texture2D.whiteTexture);
                    GUI.color = pc.Color;
                    GuiBatch.DrawTexture(Local(clip, new Rect(at.x - h, at.y - h, 2f * h, 2f * h)), Texture2D.whiteTexture);
                    GUI.color = old;
                    continue;
                }
                var sp = EntranceFx.Picture(sheets, pc.Sheet, pc.Cell, pc.Width, pc.Height);
                if (sp != null) PreviewSprite(clip, feet, ground, pc.Z, sp, ppt / 10f * pc.Size / 100f);
            }
            GUI.EndGroup();
        }

        private static Rect Local(Rect clip, Rect ui) { var r = MenuUi.Px(ui); r.x -= clip.x; r.y -= clip.y; return r; }

        private static void PreviewSprite(Rect clip, Vector2 feet, Vector2 ground, float z, Sprite sp, float perTexel)
        {
            float ppt = perTexel * 10f;
            var tr = sp.textureRect;
            var tex = sp.texture;
            float w = tr.width * perTexel, h = tr.height * perTexel;
            float x = feet.x + ground.x * ppt - w / 2f, y = feet.y + ground.y * ppt - z * ppt - h;
            GuiBatch.DrawTextureWithTexCoords(HudArt.Snap(Local(clip, new Rect(x, y, w, h))), tex,
                new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
