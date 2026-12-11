using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private readonly Dictionary<int, ChestContentsPacket> chestKnown = new Dictionary<int, ChestContentsPacket>();
        private readonly HashSet<int> chestAsked = new HashSet<int>();
        private readonly Queue<int> chestToAsk = new Queue<int>();
        private float chestAskedAt = -1f;
        private const int ChestPreviewRows = 5;
        private const float PreviewRowH = 20.5f, PreviewRowGap = 3f;
        private static readonly Color PreviewRow = new Color32(0x27, 0x25, 0x26, 255);

        private static bool OpensAsChest(ObjectInfo info)
        {
            foreach (var a in info.Activates) if (a.Kind == "OpenChest") return true;
            return false;
        }

        private ChestContentsPacket TipChest(int itemType, ObjectInfo info)
        {
            if (!OpensAsChest(info)) return null;
            ChestContentsPacket known;
            if (chestKnown.TryGetValue(itemType, out known)) return known;
            if (chestAsked.Add(itemType)) chestToAsk.Enqueue(itemType);
            return null;
        }

        private void PumpChestAsks()
        {
            if (chestToAsk.Count == 0 || (chestAskedAt >= 0f && Time.realtimeSinceStartup - chestAskedAt < 0.5f)) return;
            host.Send(new ChestContentsRequestPacket { ObjectType = chestToAsk.Dequeue() });
            chestAskedAt = Time.realtimeSinceStartup;
        }

        private static string PreviewFooter(ChestContentsPacket c)
        {
            int rest = c.Items.Length - ChestPreviewRows;
            if (rest <= 0) return null;
            if (c.Kind == ChestKind.Normal || c.Kind == ChestKind.NormalCls) return rest == 1 ? "and one other" : "and " + rest + " others";
            return rest == 1 ? "or one other" : "or one of " + rest + " others";
        }

        private float ChestPreviewHeight(ChestContentsPacket c, GUIStyle line, float inner)
        {
            if (c == null || c.Items.Length == 0) return 0f;
            var centred = new GUIStyle(line) { alignment = TextAnchor.UpperCenter };
            float h = 9f + TmpGui.CalcHeight(centred, "Bulk Chest\n" + ChestPrompt(c.Kind), inner) + 4f;
            int rows = Mathf.Min(ChestPreviewRows, c.Items.Length);
            h += rows * (PreviewRowH + PreviewRowGap);
            string foot = PreviewFooter(c);
            if (foot != null) h += TmpGui.CalcHeight(centred, foot, inner) + 1f;
            return h;
        }

        private GUIStyle chestCentred, chestName, chestStylesFor;

        private float DrawChestPreview(ChestContentsPacket c, string head, string foot, float x, float ly, float inner, GUIStyle line, GUIStyle small, Color divider)
        {
            if (chestStylesFor != line)
            {
                chestCentred = new GUIStyle(line) { alignment = TextAnchor.UpperCenter };
                chestName = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
                chestStylesFor = line;
            }
            var centred = chestCentred;
            Fill(new Rect(x, ly + 3f, inner, 2f), divider); ly += 9f;
            float headH = TmpGui.CalcHeight(centred, head, inner);
            RichLabel(new Rect(x, ly, inner, headH), head, centred, Color.white);
            ly += headH + 4f;
            var name = chestName;
            int rows = Mathf.Min(ChestPreviewRows, c.Items.Length);
            for (int i = 0; i < rows; i++)
            {
                var row = new Rect(x, ly, inner, PreviewRowH);
                Fill(row, PreviewRow);
                IconPlain(new Rect(row.x + 10.5f - 6.5f, row.center.y - 6.5f, 13f, 13f), c.Items[i]);
                UiText.Flat(new Rect(row.x + 22.4f, row.y, row.width - 26f, row.height), ItemName(c.Items[i]), name, new Color32(0xE9, 0xE9, 0xE9, 255));
                ly += PreviewRowH + PreviewRowGap;
            }
            if (foot != null)
            {
                float footH = TmpGui.CalcHeight(centred, foot, inner);
                UiText.Flat(new Rect(x, ly, inner, footH), foot, centred, Color.white);
                ly += footH + 1f;
            }
            return ly;
        }

    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
