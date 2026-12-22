using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class CnidarianReef : World, IUnderwater, logic.behaviors.IReefWorld
    {
        public const string MAP = "wServer.realm.worlds.cnidarianreef.jm";

        internal const float CentreX = 16.5f, CentreY = 16.5f;

        internal static readonly float[][] VentSpots =
        {
            new[] { 16.5f, 13.5f }, new[] { 18.5f, 14.5f }, new[] { 19.5f, 16.5f }, new[] { 18.5f, 18.5f },
            new[] { 16.5f, 19.5f }, new[] { 14.5f, 18.5f }, new[] { 13.5f, 16.5f }, new[] { 14.5f, 14.5f }
        };

        internal const float VentReach = 1.6f;
        internal const double DrainPerSecond = 10.5, FillPerSecond = 40;
        public double BreathDrainPerSecond { get { return DrainPerSecond; } }
        public double BreathFillPerSecond { get { return FillPerSecond; } }
        public bool NearAir(float x, float y) { return NearVent(x, y); }

        private readonly List<Entity> vents = new List<Entity>();

        public CnidarianReef()
        {
            Name = "Cnidarian Reef";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        internal string MinionState = "out";
        string logic.behaviors.IReefWorld.MinionState { get { return MinionState; } set { MinionState = value; } }
        float logic.behaviors.IReefWorld.ReefCentreX { get { return CentreX; } }
        float logic.behaviors.IReefWorld.ReefCentreY { get { return CentreY; } }
        void logic.behaviors.IReefWorld.BossDied(float x, float y) { BossDied(x, y); }

        internal bool BossDead { get; private set; }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var v in VentSpots) AddVent(v[0], v[1]);
            var boss = Entity.Resolve(Manager, logic.behaviors.Reef.Boss);
            boss.Move(CentreX, CentreY);
            EnterWorld(boss);
        }

        private void AddVent(float x, float y)
        {
            var vent = Entity.Resolve(Manager, "Ocean Vent");
            vent.Move(x, y);
            EnterWorld(vent);
            vents.Add(vent);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new CnidarianReef());
        }

        public override void SpawnEntity(Entity entity)
        {
            var v = VentSpots[wServer.logic.Behavior.Random.Next(VentSpots.Length)];
            entity.Move(v[0], v[1]);
        }

        internal bool NearVent(float x, float y)
        {
            foreach (var v in vents)
            {
                float dx = v.X - x, dy = v.Y - y;
                if (dx * dx + dy * dy <= VentReach * VentReach) return true;
            }
            return false;
        }

        internal int Vents { get { return vents.Count; } }

        internal void BossDied(float x, float y)
        {
            if (BossDead) return;
            BossDead = true;
            AddVent(x, y);
            Timers.Add(new WorldTimer(200, (w, t) =>
            {
                var portal = Entity.Resolve(Manager, "Realm Portal");
                portal.Move(CentreX, CentreY);
                w.EnterWorld(portal);
            }));
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
