using System;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class XolotlArena : World, IXolotlRoom
    {
        public const string MAP = "wServer.realm.worlds.xolotlarena.jm";

        internal const float CentreX = 64.5f, CentreY = 64.5f, ArrivalX = 64.5f, ArrivalY = 77.5f;

        public Action<XolotlArena, Entity> OnCleared;

        public XolotlArena()
        {
            Name = "Arena";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        internal bool XolotlDead { get; private set; }

        public Position XolotlCentre
        {
            get { return new Position { X = CentreX, Y = CentreY }; }
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            XolotlRoom.Add(this, "Xolotl the Lightning God", CentreX, CentreY);
            XolotlRoom.Add(this, "Storm Generator", CentreX, CentreY);
            XolotlRoom.Add(this, "Dialogue Controller", CentreX, CentreY);
            foreach (var p in XolotlRoom.TotemSpots(XolotlCentre)) XolotlRoom.Add(this, "Lightning Totem", p.X, p.Y);
            OryxmaniaSpectators.Place(this, "Xolotl");
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new XolotlArena());
        }

        public void XolotlChant()
        {
        }

        public void XolotlDied(Entity xolotl)
        {
            if (XolotlDead) return;
            XolotlDead = true;
            XolotlRoom.ClearHelpers(this, xolotl);
            if (OnCleared != null) OnCleared(this, xolotl);
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
