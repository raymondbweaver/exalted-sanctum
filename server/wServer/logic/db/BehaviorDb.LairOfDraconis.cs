using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ LairOfDraconis = () =>
        {
            var b = Behav()
                .Init("LOD Pyyr Statue", new State(new LodStatue()))
                .Init("LOD Nikao Statue", new State(new LodStatue()))
                .Init("LOD Limoz Statue", new State(new LodStatue()))
                .Init("LOD Feargus Statue", new State(new LodStatue()));
            foreach (var d in new[] { "Pyyr", "Nikao", "Limoz", "Feargus" })
                for (int n = 1; n <= 4; n++)
                    b.Init("LOD " + d + " Soul " + n, new State());
            return b;
        };
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
