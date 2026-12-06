namespace wServer.logic.behaviors
{

    internal static class TundraShapes
    {
        private static readonly PatternShot[][] Golem =
        {
            new[] { new PatternShot(0, 0, 0, 1), new PatternShot(0, 0, 0.95, 0.31), new PatternShot(0, 0, 0.59, -0.81),
                new PatternShot(0, 0, -0.59, -0.81), new PatternShot(0, 0, -0.95, 0.31) },
            new[] { new PatternShot(0, 0, 1, 0), new PatternShot(0, 0, 0.5, 0.5), new PatternShot(0, 0, 0.5, -0.5),
                new PatternShot(0, 0, 0, 1), new PatternShot(0, 0, 0, -1), new PatternShot(0, 0, 0, 0) },
            new[] { new PatternShot(0, 0, 1, 0), new PatternShot(0, 0, 1, 1), new PatternShot(0, 0, 1, -1), new PatternShot(0, 0, 0, 1),
                new PatternShot(0, 0, 0, -1), new PatternShot(0, 0, -1, 1), new PatternShot(0, 0, -1, -1), new PatternShot(0, 0, -1, 0) }
        };

        public static IStateChildren[] DragonBarrage()
        {
            return new IStateChildren[]
            {
                new Shoot(9, 2, 16, 0, coolDownOffset: 1, coolDown: 400),
                new Shoot(9, 1, projectileIndex: 1, coolDownOffset: 1, coolDown: 200)
            };
        }

        public static State GuardRing(System.Func<IStateChildren[]> shots)
        {
            var ways = new string[12];
            for (int i = 0; i < 11; i++) ways[i] = "Anticlockwise";
            ways[11] = "Clockwise";
            var anti = new System.Collections.Generic.List<IStateChildren>
                { new Orbit(0.73, 3.9, 15, "Tundra Archer", radiusVariance: 1.6, reverse: true) };
            anti.AddRange(shots());
            var clock = new System.Collections.Generic.List<IStateChildren>
                { new Orbit(0.73, 3.9, 15, "Tundra Archer", radiusVariance: 1.6) };
            clock.AddRange(shots());
            return new State("Guard",
                new transitions.EntityNotExistsTransition("Tundra Archer", 20, "Charge"),
                new State("Way", new transitions.RandomTransition(0, ways)),
                new State("Anticlockwise", anti.ToArray()),
                new State("Clockwise", clock.ToArray()));
        }

        public static PatternShoot GolemBlocks(int first, double range)
        {
            var order = new[] { Golem[first % 3], Golem[(first + 1) % 3], Golem[(first + 2) % 3] };
            return new PatternShoot(5460, order, new[] { 0, 1820, 3640 }, range: range);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
