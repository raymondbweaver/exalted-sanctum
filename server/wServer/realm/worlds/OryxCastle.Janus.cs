using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxCastle
    {
        public const string JanusName = "md Janus the Doorwarden";
        internal const string SuitsDown = "You thrash His Lordship's castle, kill his brothers, and challenge us. Come, come if you dare.";
        internal const double JanusHalf = 9.5;
        private const int MawRow = 37, NormalRow = 23;
        private const string WarningFloor = "Red Closed";

        private ushort suitType;
        private bool suitsSeen, suitsDown, janusOpen;
        private readonly Dictionary<IntPoint, ushort> painted = new Dictionary<IntPoint, ushort>();

        internal float JanusX { get { return infested ? 128.5f : 127.5f; } }
        internal float JanusY { get { return infested ? 17.5f : 10.5f; } }

        private void TickJanus()
        {
            if (!suitsDown)
            {
                if (Enemies.Values.Any(e => e.ObjectType == suitType)) { suitsSeen = true; return; }
                if (!suitsSeen) return;
                suitsDown = true;
                var janus = Entity.Resolve(Manager, (infested ? "Infested " : "") + JanusName);
                janus.Move(JanusX, JanusY);
                EnterWorld(janus);
                logic.behaviors.ThessalFight.Say(janus, SuitsDown, 0);
            }
            if (janusOpen || !chamberOpened) return;
            janusOpen = true;
            int row = infested ? MawRow : NormalRow;
            for (int x = (int) JanusX - 5; x <= (int) JanusX + 5; x++)
            {
                var open = Map[x, row].Clone();
                open.ObjType = 0;
                open.ObjectDesc = null;
                Map[x, row] = open;
            }
        }

        internal void PaintHourglass(bool standing, double halfAngle)
        {
            ushort red = Manager.GameData.IdToTileType[WarningFloor];
            int reach = (int) JanusHalf;
            double slope = Math.Tan(halfAngle * Math.PI / 180);
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int along = Math.Abs(standing ? dy : dx), across = Math.Abs(standing ? dx : dy);
                    if (across > along * slope) continue;
                    var at = new IntPoint((int) JanusX + dx, (int) JanusY + dy);
                    if (painted.ContainsKey(at) || Map[at.X, at.Y].TileId == red) continue;
                    painted[at] = Map[at.X, at.Y].TileId;
                    SetFloor(at, red);
                }
        }

        internal void Unpaint()
        {
            foreach (var p in painted) SetFloor(p.Key, p.Value);
            painted.Clear();
        }

        private void SetFloor(IntPoint at, ushort ground)
        {
            var tile = Map[at.X, at.Y].Clone();
            tile.TileId = ground;
            Map[at.X, at.Y] = tile;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
