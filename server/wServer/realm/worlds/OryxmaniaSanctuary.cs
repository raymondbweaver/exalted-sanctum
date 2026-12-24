using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxmaniaSanctuary : OryxRoomWorld
    {
        public const string MAP = "wServer.realm.worlds.oryxmaniasanctuary.jm";
        internal const float OryxX = 256.5f, OryxY = 88.5f;

        internal const double ShotDamage = 0.8;
        private static readonly HashSet<string> Reduced = new HashSet<string> { "Oryx the Mad God 3", "O3 Protector 1", "O3 Protector 2", "O3 Protector 3", "O3 Oryx Portal" };

        private static readonly Tuple<string, float, float>[] Banners =
        {
            Tuple.Create("O3 B Banner", 240.5f, 85.5f), Tuple.Create("O3 B Banner", 240.5f, 91.5f),
            Tuple.Create("O3 D Banner", 253.5f, 72.5f), Tuple.Create("O3 D Banner", 259.5f, 72.5f),
            Tuple.Create("O3 G Banner", 271.5f, 85.5f), Tuple.Create("O3 G Banner", 271.5f, 91.5f),
            Tuple.Create("O3 L Banner", 253.5f, 104.5f), Tuple.Create("O3 L Banner", 259.5f, 104.5f),
            Tuple.Create("O3 O Banner", 250.5f, 82.5f), Tuple.Create("O3 O Banner", 262.5f, 82.5f),
            Tuple.Create("O3 O Banner", 250.5f, 94.5f), Tuple.Create("O3 O Banner", 262.5f, 94.5f),
            Tuple.Create("O3 O Banner", 253.5f, 111.5f), Tuple.Create("O3 O Banner", 259.5f, 111.5f),
        };

        private const string EntryLine = "A sinful aura in my church? Surely this is what I have been tasked to purify!";
        private const int EntryLineMs = 2400;

        private float oryxX = OryxX, oryxY = OryxY;
        private bool oryxDead, entrySaid;

        public OryxmaniaSanctuary()
        {
            Name = "Oryx Mania Sanctuary";
            roomX = OryxX;
            roomY = OryxY;
            Background = 0;
            AllowTeleport = false;
            SetMusic("Apostasy");
            RescanOnMapChange = true;
            SetRemovalMS(60 * 1000);
        }

        protected Entity Oryx { get; private set; }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var b in Banners) OryxmaniaRumble.Place(this, b.Item1, b.Item2, b.Item3);
            Oryx = OryxmaniaRumble.Place(this, "Oryx the Mad God 3", OryxX, OryxY);
            OryxmaniaRumble.Place(this, "O3 Protector 1", 246.5f, 96.5f);
            OryxmaniaRumble.Place(this, "O3 Protector 2", 266.5f, 96.5f);
            OryxmaniaRumble.Place(this, "O3 Protector 3", 256.5f, 77.5f);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Enemies == null || Players == null || Players.Count == 0) return;
            if (!entrySaid)
            {
                entrySaid = true;
                Timers.Add(new WorldTimer(EntryLineMs, (w, t) =>
                {
                    if (w.Players != null)
                        w.BroadcastPacket(new TextPacket { Name = "#Archbishop Leucoryx", ObjectId = -1, Stars = -1, BubbleTime = 0, Recipient = "", Text = EntryLine, CleanText = "" }, null);
                }));
            }
            if (Oryx != null && !oryxDead)
            {
                if (Enemies.ContainsKey(Oryx.Id)) { oryxX = Oryx.X; oryxY = Oryx.Y; }
                else OryxDied();
            }
        }

        public override int EnterWorld(Entity entity)
        {
            var enemy = entity as Enemy;
            if (enemy != null)
            {
                var form = OryxmaniaForms.For(entity.ObjectType);
                if (form != null) entity.SwitchToTree(form);
                if (enemy.ObjectDesc != null && Reduced.Contains(enemy.ObjectDesc.ObjectId)) enemy.ShotDamageMult = ShotDamage;
            }
            return base.EnterWorld(entity);
        }

        public void OnFightEvent(string name, Entity by)
        {
            switch (name)
            {
                case "Exalt": LightUp(); break;
                case "DanceEnd":
                    foreach (var e in Enemies.Values.Where(e => e.ObjectDesc != null && (e.ObjectDesc.ObjectId == "O3 Bomb Artifact 1" || e.ObjectDesc.ObjectId == "O3 Bomb Artifact 2")).ToList())
                        LeaveWorld(e);
                    break;
                case "Void": Void(by); break;
            }
        }

        private void OryxDied()
        {
            oryxDead = true;
            var enemy = Oryx as Enemy;
            var top = enemy != null ? enemy.DamageCounter.GetPlayerData().OrderByDescending(d => d.Item2).FirstOrDefault() : null;
            var lines = new List<string>();
            if (top != null)
                lines.Add(string.Format("{0} has vanquished the Exalted Mad God with {1} ({2:0.00}%) damage!", top.Item1.Name, top.Item2,
                    100.0 * top.Item2 / enemy.MaxHP));
            lines.Add("THE REALMS ARE FOREVER MINE!");
            foreach (var line in lines)
                BroadcastPacket(new TextPacket { Name = "#Oryx the Mad God", ObjectId = -1, Stars = -1, BubbleTime = 0, Recipient = "", Text = line, CleanText = "" }, null);
            var portal = Entity.Resolve(Manager, "Portal to Nexus");
            portal.Move(oryxX, oryxY);
            EnterWorld(portal);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
