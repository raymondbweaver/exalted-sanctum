using System.Collections.Generic;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class HiddenInterregnum : World
    {
        public const string MAP = "wServer.realm.worlds.interregnum.jm";

        internal const float CentreX = 17.5f, CentreY = 17.5f;

        internal enum Stage { Waiting, Ozuchi, Izel, RammNefret, Finale, MercsDown, Wanderer, Done }

        internal Stage Fight = Stage.Waiting;

        internal bool IzelDown, NefretDown;
        internal readonly HashSet<string> FinaleDown = new HashSet<string>();

        public HiddenInterregnum()
        {
            Name = "Hidden Interregnum";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Add("INT Merc Spawner D", 0, 0);
            foreach (var a in Anchors) Add(a.Key, a.Value.X, a.Value.Y);
        }

        internal static readonly Dictionary<string, Position> Anchors = new Dictionary<string, Position>
        {
            { "INT A Anchor", new Position { X = 0, Y = -8 } }, { "INT B Anchor", new Position { X = -5, Y = 6 } },
            { "INT C Anchor", new Position { X = 5, Y = 6 } }, { "INT A Anchor 2", new Position { X = 0, Y = -2 } },
            { "INT B Anchor 2", new Position { X = -2, Y = 2 } }, { "INT C Anchor 2", new Position { X = 2, Y = 2 } }
        };

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new HiddenInterregnum());
        }

        internal Entity Add(string name, float dx, float dy)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(CentreX + dx, CentreY + dy);
            EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
