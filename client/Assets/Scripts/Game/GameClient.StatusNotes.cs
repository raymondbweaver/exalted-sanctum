using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private static readonly string[] EffectNames =
        {
            null, "Quiet", "Weak", "Slowed", "Sick", "Dazed", "Stunned", "Blind", "Hallucinating", "Drunk", "Confused", null, "Invisible", "Paralyzed",
            "Speedy", "Bleeding", null, "Healing", "Damaging", "Berserk", null, "Stasis", null, null, "Invulnerable", "Armored", "Armor Broken",
            null, null, "Unstable", "Darkness"
        };
        private static readonly bool[] EffectGood = new bool[31];
        static GameClient() { foreach (var i in new[] { 12, 14, 17, 18, 19, 24, 25 }) EffectGood[i] = true; }
        private static readonly string[] EffectNames2 = BuildEffectNames2();
        private static string[] BuildEffectNames2()
        {
            var n = new string[32];
            n[3] = "Petrified"; n[6] = "Curse"; n[16] = "Silenced"; n[17] = "Exposed"; n[18] = "Energized"; n[27] = "Inspired"; n[29] = "Drought";
            return n;
        }
        private const int EffectGood2 = CombatSystem.Fx2Inspired | CombatSystem.Fx2Energized;

        private void ShowPetStasis(WorldObject pet, int fxBefore)
        {
            int fx, owner;
            if (me == null || !pet.Stats.TryGetValue(StatsType.Effects, out fx) || (fx & ~fxBefore & (1 << 21)) == 0) return;
            if (Time.time - petStasisHitAt < PetStasisHitHolds) return;
            if (pet.Stats.TryGetValue(StatsType.PetOwner, out owner) && owner == me.Id)
                combat.ShowText(me, "Pet Stasis", new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
        }

        private float petStasisHitAt = -10f;
        private const float PetStasisHitHolds = 1f;

        private void OnPetStasisHit()
        {
            if (me == null) return;
            int owner;
            foreach (var o in world.Objects)
            {
                if (o.Info == null || o.Info.Class != "Pet" || !o.Stats.TryGetValue(StatsType.PetOwner, out owner) || owner != me.Id) continue;
                combat.ShowText(me, "Pet Stasis", new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
                petStasisHitAt = Time.time;
                return;
            }
        }

        private void ShowNewEffects(WorldObject o, int before, int after, int before2, int after2)
        {
            int started = after & ~before;
            for (int i = 1; i < EffectNames.Length; i++)
            {
                if ((started & (1 << i)) == 0 || EffectNames[i] == null || EffectGood[i]) continue;
                combat.ShowText(o, EffectNames[i], EffectGood[i] ? new Color32(0xFF, 0xE0, 0x30, 255) : new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
            }
            int started2 = after2 & ~before2;
            for (int i = 0; i < EffectNames2.Length; i++)
            {
                if ((started2 & (1 << i)) == 0 || EffectNames2[i] == null || (EffectGood2 & (1 << i)) != 0) continue;
                bool good = (EffectGood2 & (1 << i)) != 0;
                combat.ShowText(o, EffectNames2[i], good ? new Color32(0xFF, 0xE0, 0x30, 255) : new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
