using System;
using System.Linq;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class IceTomb : World
    {
        public const string MAP = "wServer.realm.worlds.icetomb.jm";

        internal const float ActivatorX = 32.5f, ActivatorY = 31.5f, AnchorX = 32.5f, AnchorY = 32.5f;
        internal static readonly string[] Order = { "Ice Tomb Support", "Ice Tomb Attacker", "Ice Tomb Defender" };
        internal static readonly float[,] StatueAt = { { 27.5f, 32.5f }, { 32.5f, 27.5f }, { 37.5f, 32.5f } };
        internal static readonly int[] WakeDelay = { 0, 2000, 4000 };

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(IceTomb));

        internal Entity Anchor, Activator;
        internal readonly Entity[] Bosses = new Entity[3], Souls = new Entity[3];
        private readonly bool[] woke = new bool[3];
        internal long AwokeAt = -1;
        internal bool Done { get; private set; }

        public IceTomb()
        {
            Name = "Ice Tomb";
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new IceTomb());
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Activator = Add("Activator", ActivatorX, ActivatorY);
            Anchor = Add("Ice Tomb Boss Anchor", AnchorX, AnchorY);
            for (int i = 0; i < 3; i++) Add(Order[i] + " Statue", StatueAt[i, 0], StatueAt[i, 1]);
        }

        internal Entity Add(string name, float x, float y)
        {
            var e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal Entity Statue(int i)
        {
            string name = Order[i] + " Statue";
            return Enemies.Values.FirstOrDefault(e => e.ObjectDesc.ObjectId == name);
        }

        internal void Wake(RealmTime time)
        {
            if (AwokeAt < 0) AwokeAt = time.tickTimes;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (AwokeAt < 0 && Activator != null && Activator.Owner != this)
            {
                AwokeAt = time.tickTimes;
                Log("the Activator is down");
            }
            if (AwokeAt >= 0)
                for (int i = 0; i < 3; i++)
                    if (!woke[i] && time.tickTimes - AwokeAt >= WakeDelay[i]) Rise(i);
            for (int i = 0; i < 3; i++)
                if (Bosses[i] != null && Bosses[i].Owner == this && Souls[i] != null && Souls[i].Owner == this
                    && Souls[i].Dist(Bosses[i]) > 0.01)
                {
                    Souls[i].Move(Bosses[i].X, Bosses[i].Y);
                    Souls[i].UpdateCount++;
                }
            if (!Done && woke.All(w => w) && Bosses.All(b => b == null || b.Owner != this)) Finish(time);
        }

        private void Rise(int i)
        {
            woke[i] = true;
            var statue = Statue(i);
            float x = statue?.X ?? StatueAt[i, 0], y = statue?.Y ?? StatueAt[i, 1];
            if (statue != null) LeaveWorld(statue);
            Souls[i] = Add(Order[i] + " Soul", x, y);
            Bosses[i] = Add(Order[i], x, y);
            Log(Order[i] + " wakes at " + x + "," + y);
        }

        private void Finish(RealmTime time)
        {
            Done = true;
            foreach (var soul in Souls)
                if (soul is Enemy en && soul.Owner == this) en.Death(time);
            Add("Realm Portal", AnchorX, AnchorY);
            Log("the three are down: souls dropped, Realm Portal at " + AnchorX + "," + AnchorY);
        }

        internal string Info()
        {
            Func<Entity, string> hp = e => e == null ? "-" : e.Owner != this ? "dead" : e is Enemy en ? en.HP + "/" + en.MaxHP : "?";
            Func<Entity, string> fight = e => e == null || e.Owner == null ? "-" : logic.behaviors.IceTombFight.Describe(e);
            Func<string, int> count = n => Enemies.Values.Count(e => e.ObjectDesc.ObjectId.StartsWith(n, StringComparison.Ordinal));
            return "ICETOMB activator=" + hp(Activator)
                + " awake=" + (AwokeAt >= 0 ? "yes" : "no")
                + " statues=" + Enumerable.Range(0, 3).Count(i => Statue(i) != null)
                + " polaris=" + hp(Bosses[0]) + ":" + fight(Bosses[0])
                + " glacius=" + hp(Bosses[1]) + ":" + fight(Bosses[1])
                + " frimar=" + hp(Bosses[2]) + ":" + fight(Bosses[2])
                + " souls=" + Souls.Count(s => s != null && s.Owner == this)
                + " iceart=" + count("Ice Artifact") + " aquaart=" + count("Aqua Artifact") + " shardart=" + count("Shard Artifact")
                + " golems=" + count("Ice Golem")
                + " realm=" + (Done ? "yes" : "no");
        }

        internal static void Log(string text)
        {
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
