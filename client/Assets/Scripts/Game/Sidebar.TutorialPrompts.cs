using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private readonly TutorialPrompts tutorialPrompts = new TutorialPrompts();
        private int tutorialSlotItem = int.MinValue;
        private static readonly Vector2 TutorialStart = new Vector2(Width - 533f, 300f);
        private static readonly Color TutorialArrowColour = new Color32(0xD7, 0xDB, 0x6B, 255);
        internal TutorialPrompts TutorialPromptsForCheck { get { return tutorialPrompts; } }

        private void DrawTutorialPrompts(WorldObject me, Vector2 myPos)
        {
            if (Inert || me == null) return;
            var p = tutorialPrompts;
            if (Event.current.type != EventType.Repaint) return;
            p.BeginFrame();
            if (!p.AllDone) foreach (var o in world.Objects)
            {
                if (o == me || o.Info == null || (o.Position - myPos).sqrMagnitude > TutorialPrompts.MaxRadius * TutorialPrompts.MaxRadius) continue;
                int step = o.Info.Class == "Sign" ? TutorialPrompts.StepOfSign(o.Name) : TutorialPrompts.StepOfObject(o.Info.Id);
                if (step >= 0 && Vector2.Distance(o.Position, myPos) <= TutorialPrompts.Steps[step].Radius) p.Inside(step);
            }
            p.EndFrame(Time.time);
            TutorialEquipWatch();
            var target = p.Current;
            Rect frame;
            Vector2 head;
            if (target == TutorialPrompts.Target.None || !TutorialTarget(target, out frame, out head)) return;
            float t = Time.time - p.PhaseStart;
            Vector2 from = TutorialStart;
            Rect before; Vector2 beforeHead;
            if (p.Phase == 1 && TutorialTarget(TutorialPrompts.Steps[p.Playing].First, out before, out beforeHead)) from = beforeHead;
            float h, tl;
            if (TutorialPrompts.Arrow(t, out h, out tl)) DrawTutorialArrow(Vector2.Lerp(from, head, tl), Vector2.Lerp(from, head, h));
            float a = TutorialPrompts.Highlight(t);
            if (a > 0f) HudArt.Sliced(frame, "highlight", new Color(1f, 1f, 1f, a));
        }

        private void TutorialEquipWatch()
        {
            int slot = TutorialEquipSlot(tutorialPrompts.Current);
            if (slot < 0) { tutorialSlotItem = int.MinValue; return; }
            int item = ItemAt(slot);
            if (tutorialSlotItem == int.MinValue) tutorialSlotItem = item;
            else if (item != tutorialSlotItem) { tutorialPrompts.Stop(); tutorialSlotItem = int.MinValue; }
        }

        private static int TutorialEquipSlot(TutorialPrompts.Target t)
        {
            switch (t)
            {
                case TutorialPrompts.Target.LootBag2: return 3;
                case TutorialPrompts.Target.ArmorBag2: return 2;
                case TutorialPrompts.Target.LootChest2: return 0;
                default: return -1;
            }
        }

        internal bool TutorialTarget(TutorialPrompts.Target t, out Rect frame, out Vector2 head)
        {
            frame = new Rect(); head = Vector2.zero;
            Rect w;
            switch (t)
            {
                case TutorialPrompts.Target.Health: w = HpRect; break;
                case TutorialPrompts.Target.Nexus: w = new Rect(NexusX, NavY, 22f, 22f); break;
                case TutorialPrompts.Target.Journal: w = new Rect(MenuX, NavY, 22f, 22f); break;
                case TutorialPrompts.Target.SpecialPower: w = slotRects[1]; break;
                case TutorialPrompts.Target.Equipment: w = EquipArea; break;
                case TutorialPrompts.Target.LootBag2: w = slotRects[3]; break;
                case TutorialPrompts.Target.ArmorBag2: w = slotRects[2]; break;
                case TutorialPrompts.Target.LootChest2: w = slotRects[0]; break;
                case TutorialPrompts.Target.LootBag:
                case TutorialPrompts.Target.ArmorBag: w = slotRects[BagFirst]; break;
                case TutorialPrompts.Target.LootChest: w = slotRects[BagFirst + 3]; break;
                case TutorialPrompts.Target.Minimap: w = new Rect(0f, 0f, Width, Width); break;
                case TutorialPrompts.Target.Potions: w = QuickRect(0, 1); break;
                case TutorialPrompts.Target.EnterPortal:
                    if (interactive == null || interactive.Info == null || interactive.Info.Class != "Portal") return false;
                    w = new Rect(16f, Height - 21f - 32f, 168f, 32f); break;
                default: return false;
            }
            if (w.x < -500f || w.width <= 0f) return false;
            frame = new Rect(w.x - 3f, w.y - 3f, w.width + 6f, w.height + 6f);
            switch (t)
            {
                case TutorialPrompts.Target.LootBag2:
                case TutorialPrompts.Target.ArmorBag2:
                case TutorialPrompts.Target.LootChest2: head = new Vector2(frame.center.x, frame.yMax - 6f); break;
                case TutorialPrompts.Target.EnterPortal: head = new Vector2(w.x + 39f, frame.center.y); break;
                default: head = new Vector2(frame.xMin - 10f, frame.center.y); break;
            }
            return true;
        }

        internal static void DrawTutorialArrow(Vector2 tail, Vector2 head)
        {
            var d = head - tail;
            float len = d.magnitude;
            if (len < 0.5f) return;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            var old = GUI.color; GUI.color = old * TutorialArrowColour;
            float line = Mathf.Max(0f, len - 20f);
            if (line > 0f) GuiBatch.DrawTextureRotated(new Rect(tail.x, tail.y - 4f, line, 8f), Texture2D.whiteTexture, angle, OnScreen(m, tail));
            var arrow = HudArt.Texture("tutorial_arrow");
            if (arrow != null) GuiBatch.DrawTextureRotated(new Rect(head.x - 9f, head.y, 18f, 30f), arrow, angle + 90f, OnScreen(m, head));
            GUI.color = old;
        }

        private static Vector2 OnScreen(Matrix4x4 m, Vector2 v) { return new Vector2(m.m00 * v.x + m.m03, m.m11 * v.y + m.m13); }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
