using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class MadLab : World
    {
        private readonly int mapSeed;

        public MadLab() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal MadLab(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Mad Lab";
            SetMusic("Lab Rats");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal MadLabMapGenerator.Summary Layout { get; private set; }

        private readonly List<Entity> secretWalls = new List<Entity>();
        private readonly List<Entity> coils = new List<Entity>();
        private readonly Dictionary<Entity, Entity> revealers = new Dictionary<Entity, Entity>();
        private Entity creation;
        private bool openPending;
        internal bool DrTerribleDead { get; private set; }
        internal bool DoorOpen { get; private set; }
        internal bool CreationDead { get; private set; }
        internal int CoilsLeft { get { return Coils().Count; } }
        internal int Revealers { get { int n = 0; foreach (var r in revealers.Values) if (r.Owner == this) n++; return n; } }
        internal bool SecretShut { get { return secretWalls.Exists(w => w.Owner == this); } }

        protected override void Init()
        {
            MadLabMapGenerator.Summary summary;
            var map = MadLabMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (int[] w in summary.SecretWalls)
                secretWalls.Add(Add(MadLabMapGenerator.SecretWall, w[0] + 0.5f, w[1] + 0.5f));
            foreach (var e in StaticObjects.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == MadLabMapGenerator.Coil) coils.Add(e);
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == MadLabMapGenerator.Coil) coils.Add(e);
        }

        private Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new MadLab());
        }

        public override void Tick(RealmTime time)
        {
            if (openPending)
            {
                openPending = false;
                foreach (var w in secretWalls)
                    if (w.Owner == this) LeaveWorld(w);
            }
            base.Tick(time);
            for (int i = coils.Count - 1; i >= 0; i--)
            {
                if (coils[i].Owner == this) continue;
                var coil = coils[i];
                coils.RemoveAt(i);
                Broke(coil);
            }
        }

        private void Broke(Entity coil)
        {
            var ender = Add("Coil Ender", coil.X, coil.Y);
            BroadcastPacket(new PlaySoundPacket { OwnerId = ender.Id, SoundId = 0 }, null);
            Timers.Add(new WorldTimer(1200, (w, t) => { if (ender.Owner == this) LeaveWorld(ender); }));
            CoilDied(coil);
        }

        internal List<Entity> Coils()
        {
            return coils.FindAll(c => c.Owner == this);
        }

        internal void DrTerribleDied()
        {
            if (DrTerribleDead) return;
            DrTerribleDead = true;
            Add("Realm Portal", Layout.BossX + 0.5f, Layout.BossY + 2.5f);
            creation = Add("Horrific Creation", Layout.CreationX + 0.5f, Layout.CreationY + 0.5f);
            Say(creation, "WHO KILL MASTER? RAHHHH!");
            foreach (var coil in Coils())
            {
                var r = Add("Coil Revealer", coil.X, coil.Y);
                revealers[coil] = r;
                SeenEverywhere.Add(r);
            }
            if (Coils().Count == 0) OpenDoor();
        }

        internal void CoilDied(Entity coil)
        {
            Entity r;
            if (revealers.TryGetValue(coil, out r))
            {
                if (r.Owner == this) LeaveWorld(r);
                revealers.Remove(coil);
            }
            if (!DrTerribleDead || DoorOpen) return;
            foreach (var c in Coils())
                if (c != coil) return;
            OpenDoor();
        }

        private void OpenDoor()
        {
            if (DoorOpen) return;
            DoorOpen = true;
            Say(creation, "Me door is open. Come let me crush you!");
            openPending = true;
        }

        internal void CreationDied()
        {
            if (CreationDead) return;
            CreationDead = true;
            Add("Realm Portal", Layout.CreationX + 0.5f, Layout.CreationY + 0.5f);
        }

        private void Say(Entity speaker, string text)
        {
            if (speaker == null) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (speaker.ObjectDesc.DisplayId ?? speaker.ObjectDesc.ObjectId), ObjectId = speaker.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
