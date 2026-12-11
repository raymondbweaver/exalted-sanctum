using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal const float UseAnswerWait = 3f;

        internal const string CantDoThatHere = "You can't do that here", KeyNearPortal = "Keys cannot be used near portals.",
            KeyNearInteractable = "Keys cannot be used this close to interactable objects.";

        private static readonly HashSet<string> NoKeyAreas = new HashSet<string> { "Daily Quest Room", "Pet Yard", "Pet Yard 2", "Pet Yard 3", "Pet Yard 4", "Pet Yard 5" };

        private static readonly HashSet<int> ConsumedNoticeTypes = BuildConsumedNoticeTypes();

        private static HashSet<int> BuildConsumedNoticeTypes()
        {
            var s = new HashSet<int> { 0xA1F, 0xA20, 0xA21, 0xA34, 0xA35, 0xA4C, 0xAE9, 0xAEA };
            for (int t = 0x1559; t <= 0x1560; t++) s.Add(t);
            for (int t = 0x2368; t <= 0x236F; t++) s.Add(t);
            for (int t = 0x25FC; t <= 0x2603; t++) s.Add(t);
            return s;
        }

        internal static string KeyRefusal(ObjectInfo item, WorldObject panel, string area)
        {
            if (item == null || !item.Activates.Exists(a => a.Kind == "CreatePortal")) return null;
            if (area != null && NoKeyAreas.Contains(area)) return CantDoThatHere;
            if (panel == null || panel.Info == null) return null;
            return panel.Info.IsPortal ? KeyNearPortal : KeyNearInteractable;
        }

        private bool RefusesKey(int type)
        {
            ObjectInfo item;
            string why = data.Objects.TryGetValue(type, out item) ? KeyRefusal(item, interactive, AreaName) : null;
            if (why == null) return false;
            if (why == CantDoThatHere) { Notices.Add(why, Notices.Kind.Error); AudioManager.Play("error"); }
            else Notices.Add(why, Notices.Kind.Plain);
            return true;
        }

        internal const string CannotHealSick = "Cannot heal while Sickened!";
        internal const int FxSick = 1 << 4;

        internal static bool SickRefuses(ObjectInfo item, int effects)
        {
            if (item == null || !item.Consumable || (effects & FxSick) == 0) return false;
            bool heals = false, purifies = false;
            foreach (var a in item.Activates)
            {
                if (a.Kind == "Heal" || a.Kind == "HealNova") heals = true;
                if (a.Kind == "RemoveNegativeConditions" || a.Kind == "RemoveNegativeConditionsSelf") purifies = true;
            }
            return heals && !purifies;
        }

        private bool RefusesSickHeal(int type)
        {
            ObjectInfo item;
            if (!data.Objects.TryGetValue(type, out item) || !SickRefuses(item, Stat(host.Me, StatsType.Effects))) return false;
            Notices.Add(CannotHealSick, Notices.Kind.Plain);
            return true;
        }

        internal static bool StatsAllMaxed(WorldObject me, ObjectInfo item)
        {
            if (me == null || item == null) return false;
            bool any = false;
            foreach (var a in item.Activates)
            {
                if (a.Kind != "IncrementStat" || a.Number("amount") <= 0f) continue;
                int s = System.Array.IndexOf(PotionStatTypes, (StatsType)GameData.StatId(a.Text("stat")));
                if (s < 0 || PotionStatLeft(me, s) != 0) return false;
                any = true;
            }
            return any;
        }

        private sealed class PendingUse { public int Slot, Type; public ObjectInfo Item; public float At; }
        private readonly List<PendingUse> pendingUses = new List<PendingUse>();

        private void AwaitUse(int slot, int type, ObjectInfo used)
        {
            if (used == null || !used.Consumable) return;
            pendingUses.RemoveAll(p => p.Slot == slot);
            pendingUses.Add(new PendingUse { Slot = slot, Type = type, Item = used, At = Time.time });
        }

        private void ForgetUse(int slotA, int slotB) { pendingUses.RemoveAll(p => p.Slot == slotA || p.Slot == slotB); }

        public void UpdateUseNotices()
        {
            if (pendingUses.Count == 0) return;
            if (host.Me == null) { pendingUses.Clear(); return; }
            for (int i = pendingUses.Count - 1; i >= 0; i--)
            {
                var p = pendingUses[i];
                if (ItemAt(p.Slot) != p.Type) { pendingUses.RemoveAt(i); ShowConsumed(p.Item); }
                else if (Time.time - p.At > UseAnswerWait) pendingUses.RemoveAt(i);
            }
        }

        private static string ConsumedText(ObjectInfo used) { return ConsumedNoticeTypes.Contains(used.Type) ? used.Id + " Consumed ++" : null; }

        private void ShowConsumed(ObjectInfo used)
        {
            SessionStats.PotionsDrunk++;
            string text = ConsumedText(used);
            if (text != null) Notices.Add(text, Notices.Kind.Default, Notices.ShowSeconds, sheets != null ? sheets.Picture(used) : null);
        }

    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
