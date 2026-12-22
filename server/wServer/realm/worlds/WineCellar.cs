using System;
using System.Collections.Generic;
using System.Linq;
using db;
using log4net;
using wServer.logic.loot;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class WineCellar : World
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(WineCellar));
        public const string ORYXCHAMBER = "wServer.realm.worlds.oryxchamber.jm";
        public const string InfestedMap = "wServer.realm.worlds.cellar_infested.jm";

        private readonly bool infested;
        private Enemy oryx;
        private float centreX, centreY;
        private bool monumentsUp, sanctuaryOpen;
        private Entity nexusPortal;
        private long nowMs;

        public const int RuneWindowMs = 10000;
        private sealed class HeldRune { public Entity Monument; public ushort Unlit; public Item Rune; public int AccountId; public long LitMs; }
        private readonly List<HeldRune> heldRunes = new List<HeldRune>();

        private static readonly string[] MonumentKinds =
        {
            "Sanctuary Sword Monument", "Sanctuary Shield Monument", "Sanctuary Helmet Monument",
            "Sanctuary Sword Monument Active", "Sanctuary Shield Monument Active", "Sanctuary Helmet Monument Active"
        };

        public WineCellar() : this(OryxCastle.InfestedOn) { }

        public WineCellar(bool infested)
        {
            this.infested = infested;
            Name = "Wine Cellar";
            Background = 0;
            SetMusic("Blasphemy");
            AllowTeleport = false;
            FloorFillSight = true;
            LineSight = true;
            SetRemovalMS(2 * 60 * 1000);
        }

        public bool MonumentsUp { get { return monumentsUp; } }

        public bool SanctuaryOpen { get { return sanctuaryOpen; } }

        public void HoldRune(Entity monument, ushort unlit, Item rune, Player user)
        {
            heldRunes.Add(new HeldRune { Monument = monument, Unlit = unlit, Rune = rune, AccountId = user.AccountId, LitMs = nowMs });
            Timers.Add(new WorldTimer(100, (w, t) => { if (w.Players != null) Smoke(monument.X, monument.Y); }));
        }

        private void ReleaseRune(HeldRune h)
        {
            float x = h.Monument.X, y = h.Monument.Y;
            if (h.Monument.Owner == this)
            {
                LeaveWorld(h.Monument);
                var unlit = Entity.Resolve(Manager, h.Unlit);
                unlit.Move(x, y);
                EnterWorld(unlit);
            }
            int bagType = LootBagPolicy.Choose(new[] { h.Rune.BagType }, h.Rune.Soulbound);
            var bag = new Container(Manager, LootBagPolicy.ObjectFor(bagType), LootBagPolicy.LifetimeMs(bagType), true);
            bag.Inventory[0] = h.Rune;
            bag.BagOwners = new[] { h.AccountId };
            bag.Move(x, y);
            bag.Size = 80;
            EnterWorld(bag);
            log.InfoFormat("Wine Cellar {0}: {1} not lit in time with the others, {2} given back", Id, Manager.GameData.ObjectTypeToId[h.Unlit], h.Rune.ObjectId);
        }

        protected override void Init()
        {
            LoadMap(infested ? InfestedMap : ORYXCHAMBER, MapType.Json);
            var types = Manager.GameData.IdToObjectType;
            foreach (var m in StaticObjects.Values.Where(o => MonumentKinds.Any(n => types.ContainsKey(n) && types[n] == o.ObjectType)).ToList())
                LeaveWorld(m);
            ushort o2;
            if (Manager.GameData.IdToObjectType.TryGetValue(infested ? "Infested Oryx the Mad God 2" : "Oryx the Mad God 2", out o2))
                oryx = Enemies.Values.FirstOrDefault(e => e.ObjectType == o2);
            if (oryx != null) { centreX = oryx.X; centreY = oryx.Y; }
            if (infested) { centreX = 101.5f; centreY = 64.5f; }
            if (infested && oryx != null) oryx.Move(102.5f, 64.5f);
            log.InfoFormat("Wine Cellar {0}: Oryx 2 {1} at {2},{3}", Id, oryx == null ? "missing" : oryx.Id.ToString(), centreX, centreY);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new WineCellar(infested));
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            nowMs = time.tickTimes;
            if (Enemies == null || Players == null || Players.Count == 0 || oryx == null || sanctuaryOpen) return;
            if (!monumentsUp)
            {
                if (Enemies.ContainsKey(oryx.Id)) return;
                monumentsUp = true;
                if (infested) CrucialBlows();
                log.InfoFormat("Wine Cellar {0}: Oryx 2 died, monuments up at {1},{2}", Id, centreX, centreY);
                Timers.Add(new WorldTimer(200, (w, t) =>
                {
                    if (w.Players == null) return;
                    foreach (var m in new[] { Monument("Sword", 4, 0), Monument("Shield", -2, 3.464f), Monument("Helmet", -2, -3.464f) }) Smoke(m.X, m.Y);
                    nexusPortal = Place("Portal to Nexus", 0, 0);
                }));
                return;
            }
            var types = Manager.GameData.IdToObjectType;
            var active = new[] { "Sanctuary Sword Monument Active", "Sanctuary Shield Monument Active", "Sanctuary Helmet Monument Active" };
            if (!active.All(n => StaticObjects.Values.Any(o => o.ObjectType == types[n])))
            {
                foreach (var h in heldRunes.Where(h => nowMs - h.LitMs >= RuneWindowMs).ToList())
                {
                    heldRunes.Remove(h);
                    ReleaseRune(h);
                }
                return;
            }
            heldRunes.Clear();
            sanctuaryOpen = true;
            Entity appear = null;
            Timers.Add(new WorldTimer(820, (w, t) =>
            {
                if (w.Players == null) return;
                if (nexusPortal != null && nexusPortal.Owner == this) LeaveWorld(nexusPortal);
                if (Manager.GameData.IdToObjectType.ContainsKey("Oryx's Sanctuary Portal Appear")) appear = Place("Oryx's Sanctuary Portal Appear", 0, 0);
                OpeningLook(t);
            }));
            Timers.Add(new WorldTimer(2040, (w, t) =>
            {
                if (w.Players == null) return;
                if (appear != null && appear.Owner == this) LeaveWorld(appear);
                if (nexusPortal != null && nexusPortal.Owner == this) LeaveWorld(nexusPortal);
                Place("Oryx's Sanctuary Portal", 0, 0);
            }));
        }

        private void OpeningLook(RealmTime time)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue("Sanctuary Entry Controller", out type)) return;
            var controller = StaticObjects.Values.FirstOrDefault(o => o.ObjectType == type);
            if (controller == null) return;
            BroadcastPacket(new wServer.networking.svrPackets.ShowEffectPacket { EffectType = EffectType.Overlay, Color = new ARGB(50u << 24), Duration = 900 }, null);
            BroadcastPacket(new wServer.networking.svrPackets.PlaySoundPacket { OwnerId = controller.Id, SoundId = 0 }, null);
            controller.SetPresentationStyle("SetAlt1", time);
            Timers.Add(new WorldTimer(205, (w, t) => { if (w.Players != null && controller.Owner == this) LeaveWorld(controller); }));
        }

        private void Smoke(float x, float y)
        {
            if (!Manager.GameData.IdToObjectType.ContainsKey("Treasurer Anchor Effect Mini")) return;
            var puff = Place("Treasurer Anchor Effect Mini", x - centreX, y - centreY);
            Timers.Add(new WorldTimer(200, (w, t) =>
            {
                if (w.Players == null || puff.Owner != this) return;
                BroadcastPacket(new wServer.networking.svrPackets.ShowEffectPacket { EffectType = EffectType.Smoke, TargetId = puff.Id,
                    PosA = new Position { X = 0.4f, Y = 1 }, Color = new ARGB(0xFFFFFFFF) }, null);
            }));
            Timers.Add(new WorldTimer(600, (w, t) => { if (w.Players != null && puff.Owner == this) LeaveWorld(puff); }));
        }

        private void CrucialBlows()
        {
            var top = oryx.DamageCounter.GetPlayerData().OrderByDescending(d => d.Item2).FirstOrDefault();
            if (top == null) return;
            string text = string.Format("{0} dealt the crucial blows with {1} ({2:0.00}%) damage!", top.Item1.Name, top.Item2, 100.0 * top.Item2 / oryx.MaxHP);
            BroadcastPacket(new wServer.networking.svrPackets.TextPacket { Name = "#Oryx the Mad God", ObjectId = oryx.Id, Stars = -1, BubbleTime = 0,
                Recipient = "", Text = text, CleanText = "" }, null);
        }

        public static double SelfLitPercent = SelfLitDefault;
        private const double SelfLitDefault = 5;
        private static Random litRng => wServer.logic.Behavior.Random;

        private Entity Monument(string kind, float dx, float dy)
        {
            bool lit;
            lock (litRng) lit = litRng.NextDouble() * 100 < SelfLitPercent;
            if (lit) log.InfoFormat("Wine Cellar {0}: the {1} Monument is already lit", Id, kind);
            return Place("Sanctuary " + kind + " Monument" + (lit ? " Active" : ""), dx, dy);
        }

        private Entity Place(string id, float dx, float dy)
        {
            var e = Entity.Resolve(Manager, id);
            e.Move(centreX + dx, centreY + dy);
            EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
