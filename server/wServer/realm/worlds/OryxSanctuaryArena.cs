using System;
using System.Collections.Generic;
using System.Linq;

namespace wServer.realm.worlds
{
    public partial class OryxSanctuary
    {
        private const int RingX0 = 288, RingX1 = 334, RingY0 = 233, RingY1 = 279;
        private const int EntryX = 287, EntryEndX = 296, ExitX = 326, ExitEndX = 334, ExitWallX = 335, BridgeY0 = 253, BridgeY1 = 259;
        private bool arenaSealing, arenaOpening;

        private static readonly string[] BridgeVoid = { "Visible", "Stars", "Visible", "Faint", "Black", "Black", "Black" };

        private bool WestArena { get { return !South && !North && beisa != null; } }

        private void InitArena()
        {
            if (!WestArena) return;
            var g = Manager.GameData;
            for (int x = RingX0; x <= RingX1; x++)
                for (int y = RingY0; y <= RingY1; y++)
                {
                    string id;
                    if (Map[x, y].ObjType == 0 && g.TileTypeToId.TryGetValue(Map[x, y].TileId, out id) && id.StartsWith("O3B Cosmic"))
                        SetTile(x, y, null, PlayerBarrier);
                }
        }

        private void ArenaTick()
        {
            if (!WestArena) return;
            if (!arenaSealing && Enemies.ContainsKey(beisa.Id) && beisa.CurrentState != null && !new[] { "Asleep", "Rise", "Arms" }.Contains(beisa.CurrentState.Name)) SealArena();
            if (!arenaOpening && gateOpen) OpenArena();
        }

        private const int WakeToFall = 11260;

        private void SealArena()
        {
            arenaSealing = true;
            for (int x = EntryX + 1; x <= EntryEndX; x++)
            {
                Fall(WakeToFall, x, 254, 258);
                Fall(WakeToFall + 4000, x, 255, 257);
                Fall(WakeToFall + 7800, x, 256);
            }
            ushort space;
            if (Manager.GameData.IdToTileType.TryGetValue("Space", out space))
                Timers.Add(new WorldTimer(WakeToFall + 12600, (w, t) =>
                {
                    if (w.Players == null || gateOpen) return;
                    SealBeisa();
                    for (int y = BridgeY0; y <= BridgeY1; y++) SetTile(EntryX, y, space, Map[EntryX, y].ObjType);
                }));
        }

        private void Fall(int ms, int x, params int[] rows)
        {
            Action<World> fall = w =>
            {
                foreach (int y in rows)
                {
                    ushort to;
                    if (Manager.GameData.IdToTileType.TryGetValue("O3B Cosmic " + BridgeVoid[y - BridgeY0], out to)) SetTile(x, y, to, PlayerBarrier);
                }
            };
            if (ms <= 0) fall(this);
            else Timers.Add(new WorldTimer(ms, (w, t) => { if (w.Players != null && !gateOpen) fall(w); }));
        }

        private void OpenArena()
        {
            arenaOpening = true;
            var g = Manager.GameData;
            ushort wall;
            bool hasWall = g.IdToObjectType.TryGetValue("O3B High Wall 1", out wall);
            if (hasWall)
                for (int y = BridgeY0; y <= BridgeY1; y++)
                    if (Map[ExitWallX, y].ObjType == wall) SetTile(ExitWallX, y, null, 0);
            for (int x = ExitX; x <= ExitEndX; x++)
                for (int y = BridgeY0; y <= BridgeY1; y++)
                {
                    string id = y == 255 ? "O3 Sanctuary Rug B Edge U" : y == 256 ? "O3 Sanctuary Rug Base" : y == 257 ? "O3 Sanctuary Rug B Edge D" :
                        x - ExitX < 2 ? "O3B Perimeter Dark Base" : "O3B Perimeter Light Base";
                    ushort to;
                    if (g.IdToTileType.TryGetValue(id, out to)) SetTile(x, y, to, Map[x, y].ObjType == PlayerBarrier ? (ushort)0 : Map[x, y].ObjType);
                }
        }

        private void SetTile(int x, int y, ushort? ground, ushort obj)
        {
            var next = Map[x, y].Clone();
            if (ground.HasValue) next.TileId = ground.Value;
            if (obj != next.ObjType)
            {
                next.ObjType = obj;
                if (obj != 0) next.ObjId = GetNextEntityId();
                next.ObjectDesc = obj != 0 ? Manager.GameData.ObjectDescs[obj] : null;
            }
            Map[x, y] = next;
        }

        private void LightUp()
        {
            var steps = new[] { Tuple.Create(200, 8.9f), Tuple.Create(600, 11.4f), Tuple.Create(1000, 13.6f), Tuple.Create(1400, float.MaxValue) };
            foreach (var s in steps)
            {
                float r = s.Item2;
                Timers.Add(new WorldTimer(s.Item1, (w, t) => { if (w.Players != null) SwapRoom(LightTwin, true, r); }));
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
