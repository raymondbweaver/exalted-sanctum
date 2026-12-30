using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private string ItemName(int type)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(type, out info)) return "0x" + type.ToString("x");
            return string.IsNullOrEmpty(info.DisplayId) ? info.Id : info.DisplayId;
        }

        private string[] LabelsOf(int type) { ObjectInfo info; return data.Objects.TryGetValue(type, out info) ? info.Labels : new string[0]; }

        private static readonly System.TimeSpan PatternTime = System.TimeSpan.FromSeconds(1);

        private static string ForgeDescription(ForgeRecipe r) { return Regex.Replace(r.Description ?? "", @"(\s+or)?\s*\[sprite=[^\]]*\]", "", RegexOptions.None, PatternTime).Trim(); }

        private static string LabelText(string label)
        {
            return string.Join(" ", label.Split('_').Where(w => w.Length > 0)
                .Select(w => Regex.IsMatch(w, @"^T\d+$", RegexOptions.None, PatternTime) ? w : w.Substring(0, 1) + w.Substring(1).ToLowerInvariant()).ToArray());
        }

        private string LabelSprite(string label, out string tier)
        {
            tier = null;
            var m = Regex.Match(label, @"^(T\d+|ST)_(WEAPON|ABILITY|ARMOR|RING)$", RegexOptions.None, PatternTime);
            if (m.Success)
            {
                tier = m.Groups[1].Value;
                return ForgeKindIcons[Array.IndexOf(new[] { "WEAPON", "ABILITY", "ARMOR", "RING" }, m.Groups[2].Value)];
            }
            if (forgeLabelIcons == null)
            {
                var counts = new Dictionary<string, Dictionary<int, int>>();
                foreach (var x in data.ItemExtras)
                {
                    ObjectInfo o;
                    if (x.Value.CollectionIcon < 0 || !data.Objects.TryGetValue(x.Key, out o)) continue;
                    foreach (var l in o.Labels)
                    {
                        if (!l.StartsWith("ORG_") && l != "REALMWHITE") continue;
                        Dictionary<int, int> c;
                        if (!counts.TryGetValue(l, out c)) counts[l] = c = new Dictionary<int, int>();
                        int n; c.TryGetValue(x.Value.CollectionIcon, out n); c[x.Value.CollectionIcon] = n + 1;
                    }
                }
                forgeLabelIcons = counts.ToDictionary(c => c.Key, c => c.Value.OrderByDescending(kv => kv.Value).First().Key);
            }
            int icon;
            return forgeLabelIcons.TryGetValue(label, out icon) && HudArt.Texture("CollectionIcon_" + icon) != null ? "CollectionIcon_" + icon : null;
        }

        private float DrawLabelIcons(ForgeLabelNeed need, float x, float cy, float size, bool draw = true)
        {
            var sprites = new List<KeyValuePair<string, string>>();
            foreach (var l in need.AnyOf)
            {
                string tier, sprite = LabelSprite(l, out tier);
                if (sprite == null) return -1f;
                sprites.Add(new KeyValuePair<string, string>(sprite, tier));
            }
            if (draw)
                for (int i = 0; i < sprites.Count; i++)
                {
                    var r = new Rect(x + i * (size + 2f), cy - size / 2f, size, size);
                    ForgeImage(r, sprites[i].Key);
                    if (sprites[i].Value != null) MenuUi.Text(new Rect(r.xMax - 24f, r.yMax - 9f, 24f, 12f), sprites[i].Value, 12f, Color.white, TextAnchor.MiddleRight);
                }
            return sprites.Count * (size + 2f) - 2f;
        }

        private List<ForgeRecipe> ForgeList(WorldObject me)
        {
            int kind = ForgeTabKinds[forgeTab];
            string find = forgeSearch.Trim();
            var list = data.Forge.Values.Where(r => r.CanCraft && (!r.Blueprint || forgeBlueprints.Contains(r.Type)) && (kind < 0 || r.Tab == kind) && data.Objects.ContainsKey(r.Type)
                && r.Items.All(i => data.Objects.ContainsKey(i.Key))
                && (find.Length == 0 || ItemName(r.Type).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0) && ForgeFiltersTake(r, me));
            var sorted = forgeSortDesc ? list.OrderByDescending(r => r.Forgefire) : list.OrderBy(r => r.Forgefire);
            return sorted.ThenBy(r => ItemName(r.Type), StringComparer.OrdinalIgnoreCase).ToList();
        }

        private bool ForgeFiltersTake(ForgeRecipe r, WorldObject me)
        {
            var info = data.Objects[r.Type];
            if (forgeClass >= 0)
            {
                ObjectInfo c;
                if (!data.Objects.TryGetValue(forgeClass, out c) || Array.IndexOf(c.SlotTypes, info.SlotType) < 0) return false;
            }
            if (forgeKinds.Any(k => k))
            {
                int k = VaultKind(info);
                if (k > 4 || !forgeKinds[k]) return false;
            }
            if (forgeEquippable && (me == null || me.Info == null || info.Consumable || Array.IndexOf(me.Info.SlotTypes, info.SlotType) < 0)) return false;
            if (forgeAvailable && r.RequiredCount > 0 && !HasIngredient(r, me)) return false;
            return true;
        }

        private bool HasIngredient(ForgeRecipe r, WorldObject me)
        {
            if (me == null) return false;
            var keys = Enumerable.Range(0, 12 + BackpackSize(me)).Concat(Enumerable.Range(ForgeVaultKey, VaultSlotCount));
            foreach (int k in keys)
            {
                int item = ForgeKeyItem(me, k);
                if (Empty(item)) continue;
                if (r.Items.Any(i => i.Key == item)) return true;
                var labels = LabelsOf(item);
                if (r.Labels.Any(l => l.Matches(labels))) return true;
            }
            return false;
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
