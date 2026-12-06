using System;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class Nexus : World
    {
        public const string EXALTNEXUSMAP = "wServer.realm.worlds.exaltnexus.jm";

        public Nexus()
        {
            Id = NEXUS_ID;
            Name = "Nexus";
            Background = 2;
            Difficulty = 0;
            SetMusic("Nexus");
            AllowNexus = false;
            PvP = false;
            SightRadius = ExtendedSightRadius;
        }

        protected override void Init()
        {
            LoadMap(Program.Settings.GetValue<bool>("winterNexus", "false") ? WinterNexus.MAP : EXALTNEXUSMAP, MapType.Json);
            foreach (var pair in PillarFlames)
            {
                ushort pillar, flame;
                if (!Manager.GameData.IdToObjectType.TryGetValue(pair[0], out pillar) || !Manager.GameData.IdToObjectType.TryGetValue(pair[1], out flame)) continue;
                for (int y = 0; y < Map.Height; y++)
                    for (int x = 0; x < Map.Width; x++)
                    {
                        if (Map[x, y].ObjType != pillar) continue;
                        var e = Entity.Resolve(Manager, flame);
                        e.Move(x + 0.5f, y + 0.5f);
                        EnterWorld(e);
                    }
            }
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);

            CheckDupers();
            UpdatePortals();
            HealAtFountains(time);
        }

        public const int FountainHp = 50, FountainMp = 20, FountainPeriodMs = 1400;
        public const double FountainRadius = 8;
        private static readonly string[][] PillarFlames = { new[] { "HN Gt Plr HF", "HN Htd Fr" }, new[] { "Nexus Gt Plr HF Gold", "Nexus Htd Fr Magenta" } };
        private static readonly string[][] FountainKinds = { new[] { "Halloween Fountain", "91121c" }, new[] { "Nexus Fountain Purple", "b048f0" } };
        private System.Collections.Generic.Dictionary<ushort, uint> fountainColours;

        private void HealAtFountains(RealmTime time)
        {
            if (time.tickCount % Manager.Logic.TicksFor(FountainPeriodMs) != 0) return;
            if (fountainColours == null)
            {
                fountainColours = new System.Collections.Generic.Dictionary<ushort, uint>();
                foreach (var k in FountainKinds)
                {
                    ushort type;
                    if (Manager.GameData.IdToObjectType.TryGetValue(k[0], out type)) fountainColours[type] = 0xff000000 | Convert.ToUInt32(k[1], 16);
                }
            }
            foreach (var f in StaticObjects.Values.Where(o => fountainColours.ContainsKey(o.ObjectType)))
            {
                Player best = null; double bestD = FountainRadius * FountainRadius;
                foreach (var p in Players.Values)
                {
                    if ((p.HP >= p.Stats[0] + p.Boost[0] || !p.CanBeHealed) && (p.MP >= p.Stats[1] + p.Boost[1] || !p.CanGainMp)) continue;
                    double dx = p.X - f.X, dy = p.Y - f.Y, d = dx * dx + dy * dy;
                    if (d <= bestD) { best = p; bestD = d; }
                }
                if (best == null) continue;
                if (best.CanBeHealed) best.HP = Math.Min(best.Stats[0] + best.Boost[0], best.HP + FountainHp);
                if (best.CanGainMp) best.MP = Math.Min(best.Stats[1] + best.Boost[1], best.MP + FountainMp);
                best.UpdateCount++;
                var healer = f;
                best.BroadcastSync(new Packet[]
                {
                    new ShowEffectPacket { EffectType = EffectType.Trail, TargetId = best.Id, PosA = new Position { X = healer.X, Y = healer.Y }, Color = new ARGB(fountainColours[healer.ObjectType]) },
                    new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = best.Id, Color = new ARGB(0xffffffff) },
                }, p => p.Dist(healer) < 25);
            }
        }

        private void CheckDupers()
        {
            foreach (var w in Manager.Worlds)
                foreach (var x in Manager.Worlds)
                    foreach (var y in w.Value.Players)
                        foreach (var z in x.Value.Players)
                            if (y.Value.AccountId == z.Value.AccountId && y.Value != z.Value
                                && !y.Value.Client.IsReconnecting && !z.Value.Client.IsReconnecting)
                            {
                                y.Value.Client.Disconnect("dupe check: same character as conn " + z.Value.Client.ConnId);
                                z.Value.Client.Disconnect("dupe check: same character as conn " + y.Value.Client.ConnId);
                            }
        }

        private void UpdatePortals()
        {
            foreach (var i in Manager.Monitor.portals)
            {
                if (i.Key is GameWorld)
                {
                    string label = i.Key.Name + " (" + i.Key.Players.Count + "/" + RealmManager.MaxInRealm + ")";
                    if (i.Value.Name != label) { i.Value.Name = label; i.Value.UpdateCount++; }
                }
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
