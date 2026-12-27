using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class TutorialPrompts
    {
        public enum Target { None, Health, Nexus, SpecialPower, Equipment, LootBag, LootBag2, EnterPortal, Minimap, Potions, ArmorBag, ArmorBag2, LootChest, LootChest2, Journal, JournalClick }

        public sealed class Step
        {
            public string Key;
            public string Text;
            public string[] Objects;
            public float Radius;
            public Target First, Second;
            public int Part;
        }

        public static readonly Step[] Steps =
        {
            new Step { Part = 1, Key = "Main_Health", Text = "The green bar|shows your|health.", Radius = 4f, First = Target.Health },
            new Step { Part = 1, Key = "Main_NexusButton", Text = "By pressing R|or the Nexus icon.", Radius = 4f, First = Target.Nexus },
            new Step { Part = 1, Key = "Main_Ability", Text = "Space|activates your|special power.", Radius = 4f, First = Target.SpecialPower },
            new Step { Part = 1, Key = "Main_Equipment", Text = "This is your|equipment.", Radius = 4f, First = Target.Equipment },
            new Step { Part = 1, Objects = new[] { "Tutorial Loot Bag" }, Radius = 1f, First = Target.LootBag, Second = Target.LootBag2 },
            new Step { Part = 1, Objects = new[] { "Exalted Kitchen Portal", "Kitchen Portal" }, Radius = 1f, First = Target.EnterPortal },
            new Step { Part = 2, Key = "Kitchen_Minimap", Text = "Use the minimap|to navigate.", Radius = 4f, First = Target.Minimap },
            new Step { Part = 2, Key = "Kitchen_Potions", Text = "Never hesitate to|use health and magic potions|when you're in danger!", Radius = 4f, First = Target.Potions },
            new Step { Part = 2, Objects = new[] { "Kitchen Captain Loot", "Kitchen Captain Loot " }, Radius = 1f, First = Target.ArmorBag, Second = Target.ArmorBag2 },
            new Step { Part = 2, Objects = new[] { "Kitchen Loot Chest " }, Radius = 1f, First = Target.LootChest, Second = Target.LootChest2 },
            new Step { Part = 2, Key = "Kitchen_Journal", Text = "These features |and many more are explained|in the Journal.", Radius = 4f, First = Target.Journal, Second = Target.JournalClick },
        };

        public const float MaxRadius = 4f;

        public const float HeadIn = 0.2f, TailFrom = 0.2f, TailIn = 0.7f, HighlightAt = 0.7f, PlayEnd = 3.5f;
        public const float SecondAfter = 1.0f;

        public static int StepOfSign(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            for (int i = 0; i < Steps.Length; i++) if (Steps[i].Text != null && Steps[i].Text == text) return i;
            if (text[0] != '{' || text[text.Length - 1] != '}') return -1;
            int dot = text.LastIndexOf('.');
            string key = text.Substring(dot + 1, text.Length - dot - 2);
            for (int i = 0; i < Steps.Length; i++) if (Steps[i].Key == key) return i;
            return -1;
        }

        public static int StepOfObject(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < Steps.Length; i++)
            {
                var names = Steps[i].Objects;
                if (names == null) continue;
                foreach (var n in names)
                    if (n[n.Length - 1] == ' ' ? id.StartsWith(n, System.StringComparison.Ordinal) : id == n) return i;
            }
            return -1;
        }

        private readonly bool[] inside = new bool[Steps.Length], insideNow = new bool[Steps.Length];
        public int Playing = -1, Phase;
        public float PhaseStart;

        public void BeginFrame() { System.Array.Clear(insideNow, 0, insideNow.Length); }
        public void Inside(int step) { if (step >= 0 && Steps[step].Part > DoneStage) insideNow[step] = true; }

        public int DoneStage;
        public bool AllDone { get { return DoneStage >= 2; } }

        public void EndFrame(float now)
        {
            for (int i = 0; i < Steps.Length; i++)
            {
                if (insideNow[i] && !inside[i]) { Playing = i; Phase = 0; PhaseStart = now; }
                inside[i] = insideNow[i];
            }
            if (Playing < 0) return;
            float t = now - PhaseStart;
            var step = Steps[Playing];
            if (Phase == 0 && step.Second != Target.None && step.Second != Target.JournalClick && t >= SecondAfter) { Phase = 1; PhaseStart = now; }
            else if (t >= PlayEnd) Playing = -1;
        }

        public void MenuOpened(float now)
        {
            for (int i = Steps.Length - 1; i >= 0; i--)
                if (inside[i] && Steps[i].Second == Target.JournalClick) { Playing = i; Phase = 1; PhaseStart = now; return; }
        }

        public Target Current { get { return Playing < 0 ? Target.None : Phase == 0 ? Steps[Playing].First : Steps[Playing].Second; } }
        public void Stop() { Playing = -1; }
        public void Reset() { Playing = -1; System.Array.Clear(inside, 0, inside.Length); }

        public static bool Arrow(float t, out float head, out float tail)
        {
            head = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / HeadIn));
            tail = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - TailFrom) / (TailIn - TailFrom)));
            return t >= 0f && t < HighlightAt;
        }

        public static float Highlight(float t)
        {
            if (t < HighlightAt || t >= PlayEnd) return 0f;
            float u = (t - HighlightAt) / (PlayEnd - HighlightAt);
            return Mathf.Sqrt(1f - u) * (0.65f + 0.35f * Mathf.Cos(4f * Mathf.PI * u));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
