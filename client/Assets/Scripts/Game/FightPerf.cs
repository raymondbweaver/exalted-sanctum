using System.Diagnostics;

namespace ExaltedSanctum.Game
{
    public static class FightPerf
    {
        public const int Bullets = 0, Walls = 1, Hits = 2, Place = 3, Particles = 4, Squares = 5, Bars = 6, Texts = 7;
        public static readonly string[] Names = { "bullets", "bullets:walls", "bullets:hits", "bullets:place", "particles", "particles:squares", "bars", "texts" };

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Begin(int part)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void End(int part)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void BeginDetail(int part)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void EndDetail(int part)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Count(int particles, int meshes)
        {
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
