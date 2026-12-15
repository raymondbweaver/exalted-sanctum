using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static Dictionary<string, string> dungeonCredits;
        private static readonly Color32 CommunityBlue = new Color32(0x69, 0x91, 0xF5, 255), CommunityShade = new Color32(0x0E, 0x13, 0x20, 255),
            CommunityFigure = new Color32(0xCF, 0xCC, 0xCC, 255);
        internal const float CommunityPanelW = 150f, CommunityPanelTop = 89.2f, CommunityPanelRightIn = 332.4f;
        internal Rect CommunityButtonShown, CommunityPanelShown;

        internal static string DungeonCreditsFor(string mapName)
        {
            if (string.IsNullOrEmpty(mapName)) return null;
            if (dungeonCredits == null)
            {
                dungeonCredits = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                try
                {
                    foreach (var e in XDocument.Parse(AssetFiles.ReadText("Data/exalt_dungeon_credits.xml")).Root.Elements("Credits"))
                    {
                        string key = (string)e.Attribute("key") ?? "";
                        if (!key.StartsWith("Dungeon_") || key.Length == "Dungeon_".Length) continue;
                        dungeonCredits[key.Substring("Dungeon_".Length)] = (string)e.Attribute("text") ?? "";
                    }
                }
                catch (System.Exception ex) { Debug.LogWarning("Dungeon credits: " + ex.Message); }
            }
            string text;
            return dungeonCredits.TryGetValue(mapName.Replace(" ", "_"), out text) ? text : null;
        }

        private float DrawCommunityButton(float gameW, string mapName, bool input)
        {
            CommunityButtonShown = new Rect(); CommunityPanelShown = new Rect();
            string credits = DungeonCreditsFor(mapName);
            if (credits == null) return DungeonColumnTop;
            var box = new Rect(gameW - 20.9f - DungeonIconW / 2f, DungeonColumnTop, DungeonIconW, DungeonIconH);
            CommunityButtonShown = box;
            HudArt.Sliced(new Rect(box.xMax - 25f - 20f, box.center.y - 20f, 40f, 40f), "quests_checkbox");
            var fill = new Rect(0f, 0f, box.width - 18f, box.height - 12f);
            fill.center = box.center + new Vector2(-3f, 1.2f);
            HudArt.Sliced(fill, "quests_checkbox_done_mask", CommunityShade);
            fill.center = box.center + new Vector2(-3f, -0.88f);
            HudArt.Sliced(fill, "quests_checkbox_done_mask", CommunityBlue);
            HudArt.Draw(new Rect(box.xMax - 20.68f - 10f, box.center.y - 0.88f - 10f, 20f, 20f), "icon_social", CommunityFigure);
            HudArt.Draw(new Rect(box.x + 15f - 10f, box.center.y - 0.88f - 10f, 20f, 20f), "icon_social", Color.white);

            var mouse = new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / Scale;
            bool over = input && box.Contains(mouse);
            if (over) DrawCommunityPanel(new Vector2(gameW + Width - CommunityPanelRightIn, CommunityPanelTop), credits);
            return DungeonColumnTop + DungeonColumnStep;
        }

        private void DrawCommunityPanel(Vector2 topCentre, string credits)
        {
            const float titleH = 9.07f, bannerH = 8f + titleH + 8f, textTop = 20.3f + bannerH / 2f + 4f;
            float textH = HudArt.Height(credits, 16f, 138f);
            var r = new Rect(topCentre.x - CommunityPanelW / 2f, topCentre.y, CommunityPanelW, textTop + textH + 10f);
            CommunityPanelShown = r;
            Fill(r,new Color32(0x24, 0x24, 0x24, 194));
            ModAtlas(r, "requirement_container", new Color32(0x84, 0x84, 0x84, 194), true);
            HudArt.Text(new Rect(r.x + 10f, r.y + textTop, 138f, textH), credits, 16f, Color.white, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            HudArt.Sliced(new Rect(r.x + 12.7f - 10f, r.yMax - 12.5f - 10f, 20f, 20f), "popup_deco");
            HudArt.Sliced(new Rect(r.xMax - 12.7f - 10f, r.yMax - 12.5f - 10f, 20f, 20f), "popup_deco");
            HudArt.Sliced(new Rect(r.xMax - 12.72f - 10f, r.y + 12.72f - 10f, 20f, 20f), "popup_deco");
            HudArt.Sliced(new Rect(r.x + 12.7f - 10f, r.y + 12.72f - 10f, 20f, 20f), "popup_deco");
            var banner = new Rect(r.x + 75.1f - 62.5f, r.y + 20.3f - bannerH / 2f, 125f, bannerH);
            ModAtlas(banner, "bannerMain", CommunityBlue, true);
            ModAtlas(new Rect(banner.x, banner.y, 19.4f, bannerH), "bannerEnd", CommunityBlue, true, true);
            ModAtlas(new Rect(banner.xMax + 19.4f - 20.1f, banner.y, 20.1f, bannerH), "bannerEnd", CommunityBlue, true);
            HudArt.Text(new Rect(banner.x - 20f, banner.y, banner.width + 40f, bannerH), "COMMUNITY-MADE CONTENT", 13.6f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Shadows);
        }
    }
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
