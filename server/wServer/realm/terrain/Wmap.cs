using System;
using System.Collections.Generic;
using System.IO;
using Ionic.Zlib;
using wServer.realm.entities;

namespace wServer.realm.terrain
{
    public enum WmapTerrain : byte
    {
        None,
        Mountains,
        HighSand,
        HighPlains,
        HighForest,
        MidSand,
        MidPlains,
        MidForest,
        LowSand,
        LowPlains,
        LowForest,
        ShoreSand,
        ShorePlains,
        RealmBeach,
        RealmUndeadForest,
        RealmLowForest,
        RealmMidPlains,
        RealmNatureRuins,
        RealmDesert,
        RealmHighDesert,
        RealmHighForest,
        RealmHighPlains,
        RealmHauntedHallows,
        RealmDeadChurch,
        RealmAbandonedCity,
        RealmSpriteForest,
        RealmCoralReefs,
        RealmShipwreckCove,
        RealmRisenHell,
        RealmSanguineForest,
        RealmCarboniferous,
        RealmRunicTundra,
        RealmDeepSeaAbyss,
        RealmFloralEscape,
    }

    public struct WmapTile
    {
        public byte Elevation;
        public int ObjId;
        public ushort ObjType;
        public TileRegion Region;
        public WmapTerrain Terrain;
        public ushort TileId;
        public byte UpdateCount;

        private int nameIndex;
        private ushort descType;
        private static readonly ObjectDesc[] descs = new ObjectDesc[ushort.MaxValue + 1];
        private static string[] names = { null };
        private static readonly Dictionary<string, int> nameIndices = new Dictionary<string, int>();

        public string Name
        {
            get { return names[nameIndex]; }
            set { nameIndex = value == null ? 0 : NameIndex(value); }
        }

        public ObjectDesc ObjectDesc
        {
            get { return descType == 0 ? null : descs[descType]; }
            set
            {
                if (value == null) { descType = 0; return; }
                descs[value.ObjectType] = value;
                descType = value.ObjectType;
            }
        }

        private static int NameIndex(string name)
        {
            lock (nameIndices)
            {
                int i;
                if (nameIndices.TryGetValue(name, out i)) return i;
                i = names.Length;
                var grown = new string[i + 1];
                Array.Copy(names, grown, i);
                grown[i] = name;
                names = grown;
                nameIndices[name] = i;
                return i;
            }
        }

        public ObjectDef ToDef(int x, int y)
        {
            var stats = new List<KeyValuePair<StatsType, object>>();
            if (!string.IsNullOrEmpty(Name))
                foreach (string item in Name.Split(';'))
                {
                    string[] kv = item.Split(':');
                    switch (kv[0])
                    {
                        case "name":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.Name, kv[1]));
                            break;
                        case "size":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.Size, Utils.FromString(kv[1])));
                            break;
                        case "eff":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.Effects, Utils.FromString(kv[1])));
                            break;
                        case "conn":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.ObjectConnection,
                                Utils.FromString(kv[1])));
                            break;
                        case "mtype":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.MerchantMerchandiseType,
                                Utils.FromString(kv[1])));
                            break;
                        case "mcount":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.MerchantRemainingCount,
                                Utils.FromString(kv[1])));
                            break;
                        case "mtime":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.MerchantRemainingMinute,
                                Utils.FromString(kv[1])));
                            break;
                        case "stars":
                            stats.Add(new KeyValuePair<StatsType, object>(StatsType.SellableRankRequirement,
                                Utils.FromString(kv[1])));
                            break;
                    }
                }
            return new ObjectDef
            {
                ObjectType = ObjType,
                Stats = new ObjectStats
                {
                    Id = ObjId,
                    Position = new Position
                    {
                        X = x + 0.5f,
                        Y = y + 0.5f
                    },
                    Stats = stats.ToArray()
                }
            };
        }

        public static byte NextCount(byte count)
        {
            return (byte) (count == 255 ? 1 : count + 1);
        }

        public static bool NeedsSend(byte sent, byte now)
        {
            return sent != now;
        }

        public WmapTile Clone()
        {
            return new WmapTile
            {
                UpdateCount = NextCount(UpdateCount),
                TileId = TileId,
                Name = Name,
                ObjType = ObjType,
                Terrain = Terrain,
                Region = Region,
                ObjId = ObjId,
                ObjectDesc = ObjectDesc
            };
        }
    }

    public class Wmap
    {
        private readonly XmlData dat;
        public Dictionary<TileRegion, List<IntPoint>> Regions = new Dictionary<TileRegion, List<IntPoint>>();

        private Tuple<IntPoint, ushort, string>[] entities;
        private WmapTile[,] tiles;

        public Wmap(XmlData dat)
        {
            this.dat = dat;
        }

        public int Width { get; set; }
        public int Height { get; set; }

        public WmapTile this[int x, int y]
        {
            get { return tiles[x, y]; }
            set
            {
                ushort was = tiles[x, y].TileId;
                if (was != value.TileId) Changed(x, y, was);
                tiles[x, y] = value;
                Version++;
            }
        }

        public int Version { get; private set; }

        private readonly Dictionary<long, KeyValuePair<ushort, int>> changed = new Dictionary<long, KeyValuePair<ushort, int>>();
        public const int GroundChangeGraceMs = 1000;
        private int prunedAt = Environment.TickCount;

        private void Changed(int x, int y, ushort was)
        {
            int now = Environment.TickCount;
            lock (changed)
            {
                if (changed.Count > 4096 && now - prunedAt >= GroundChangeGraceMs)
                {
                    prunedAt = now;
                    var old = new List<long>();
                    foreach (var c in changed) if (now - c.Value.Value >= GroundChangeGraceMs) old.Add(c.Key);
                    foreach (var k in old) changed.Remove(k);
                }
                long key = ((long)x << 32) | (uint)y;
                KeyValuePair<ushort, int> c0;
                if (!changed.TryGetValue(key, out c0) || now - c0.Value >= GroundChangeGraceMs) changed[key] = new KeyValuePair<ushort, int>(was, now);
            }
        }

        public bool GroundBefore(int x, int y, out ushort tileId)
        {
            tileId = 0;
            lock (changed)
            {
                if (changed.Count == 0) return false;
                long key = ((long)x << 32) | (uint)y;
                KeyValuePair<ushort, int> c;
                if (!changed.TryGetValue(key, out c)) return false;
                if (Environment.TickCount - c.Value >= GroundChangeGraceMs) { changed.Remove(key); return false; }
                tileId = c.Key;
                return true;
            }
        }

        private ushort ObjTypeOf(string obj)
        {
            if (string.IsNullOrEmpty(obj)) return 0;
            ushort type;
            if (!dat.IdToObjectType.TryGetValue(obj, out type)) throw new KeyNotFoundException("object '" + obj + "' is not in the data");
            return type;
        }

        public int Load(Stream stream, int idBase)
        {
            int ver = stream.ReadByte();
            using (var rdr = new BinaryReader(new ZlibStream(stream, CompressionMode.Decompress)))
            {
                if (ver == 0) return LoadV0(rdr, idBase);
                if (ver == 1) return LoadV1(rdr, idBase);
                if (ver == 2) return LoadV2(rdr, idBase);
                throw new NotSupportedException("WMap version " + ver);
            }
        }

        private int LoadV0(BinaryReader reader, int idBase)
        {
            var dict = new List<WmapTile>();
            short c = reader.ReadInt16();
            for (short i = 0; i < c; i++)
            {
                var tile = new WmapTile();
                tile.TileId = reader.ReadUInt16();
                string obj = reader.ReadString();
                tile.ObjType = ObjTypeOf(obj);
                tile.Name = reader.ReadString();
                tile.Terrain = (WmapTerrain) reader.ReadByte();
                tile.Region = (TileRegion) reader.ReadByte();
                ObjectDesc od;
                dat.ObjectDescs.TryGetValue(tile.ObjType, out od);
                tile.ObjectDesc = od;
                dict.Add(tile);
            }
            Width = reader.ReadInt32();
            Height = reader.ReadInt32();
            tiles = new WmapTile[Width, Height];
            Version++;
            int enCount = 0;
            var entities = new List<Tuple<IntPoint, ushort, string>>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    WmapTile tile = dict[reader.ReadInt16()];
                    tile.UpdateCount = 1;

                    var desc = tile.ObjectDesc;
                    if (tile.ObjType != 0 &&
                        (!dat.ObjectDescs.TryGetValue(tile.ObjType, out desc) ||
                         !desc.Static || desc.Enemy))
                    {
                        entities.Add(new Tuple<IntPoint, ushort, string>(new IntPoint(x, y), tile.ObjType, tile.Name));
                        tile.ObjType = 0;
                    }

                    if (tile.ObjType != 0)
                    {
                        enCount++;
                        tile.ObjId = idBase + enCount;
                    }

                    tiles[x, y] = tile;
                    AddRegion(tile.Region, x, y);
                }
            this.entities = entities.ToArray();
            return enCount;
        }

        private int LoadV1(BinaryReader reader, int idBase)
        {
            var dict = new List<WmapTile>();
            short c = reader.ReadInt16();
            for (short i = 0; i < c; i++)
            {
                var tile = new WmapTile();
                tile.TileId = reader.ReadUInt16();
                string obj = reader.ReadString();
                tile.ObjType = ObjTypeOf(obj);
                tile.Name = reader.ReadString();
                tile.Terrain = (WmapTerrain) reader.ReadByte();
                tile.Region = (TileRegion) reader.ReadByte();
                tile.Elevation = reader.ReadByte();
                ObjectDesc od;
                dat.ObjectDescs.TryGetValue(tile.ObjType, out od);
                tile.ObjectDesc = od;
                dict.Add(tile);
            }
            Width = reader.ReadInt32();
            Height = reader.ReadInt32();
            tiles = new WmapTile[Width, Height];
            Version++;
            int enCount = 0;
            var entities = new List<Tuple<IntPoint, ushort, string>>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    WmapTile tile = dict[reader.ReadInt16()];
                    tile.UpdateCount = 1;

                    var desc = tile.ObjectDesc;
                    if (tile.ObjType != 0 &&
                        (!dat.ObjectDescs.TryGetValue(tile.ObjType, out desc) ||
                         !desc.Static || desc.Enemy))
                    {
                        entities.Add(new Tuple<IntPoint, ushort, string>(new IntPoint(x, y), tile.ObjType, tile.Name));
                        tile.ObjType = 0;
                    }

                    if (tile.ObjType != 0)
                    {
                        enCount++;
                        tile.ObjId = idBase + enCount;
                    }

                    tiles[x, y] = tile;
                    AddRegion(tile.Region, x, y);
                }
            this.entities = entities.ToArray();
            return enCount;
        }

        private int LoadV2(BinaryReader reader, int idBase)
        {
            var dict = new List<WmapTile>();
            short c = reader.ReadInt16();
            for (short i = 0; i < c; i++)
            {
                var tile = new WmapTile();
                tile.TileId = reader.ReadUInt16();
                string obj = reader.ReadString();
                tile.ObjType = ObjTypeOf(obj);
                tile.Name = reader.ReadString();
                tile.Terrain = (WmapTerrain) reader.ReadByte();
                tile.Region = (TileRegion) reader.ReadByte();
                ObjectDesc od;
                dat.ObjectDescs.TryGetValue(tile.ObjType, out od);
                tile.ObjectDesc = od;
                dict.Add(tile);
            }
            Width = reader.ReadInt32();
            Height = reader.ReadInt32();
            tiles = new WmapTile[Width, Height];
            Version++;
            int enCount = 0;
            var entities = new List<Tuple<IntPoint, ushort, string>>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    WmapTile tile = dict[reader.ReadInt16()];
                    tile.UpdateCount = 1;
                    tile.Elevation = reader.ReadByte();

                    var desc = tile.ObjectDesc;
                    if (tile.ObjType != 0 &&
                        (!dat.ObjectDescs.TryGetValue(tile.ObjType, out desc) ||
                         !desc.Static || desc.Enemy))
                    {
                        entities.Add(new Tuple<IntPoint, ushort, string>(new IntPoint(x, y), tile.ObjType, tile.Name));
                        tile.ObjType = 0;
                    }

                    if (tile.ObjType != 0)
                    {
                        enCount++;
                        tile.ObjId = idBase + enCount;
                    }

                    tiles[x, y] = tile;
                    AddRegion(tile.Region, x, y);
                }
            this.entities = entities.ToArray();
            return enCount;
        }

        private void AddRegion(TileRegion region, int x, int y)
        {
            if (region == TileRegion.None) return;
            if (Regions.ContainsKey(region))
                Regions[region].Add(new IntPoint(x, y));
            else
                Regions.Add(region, new List<IntPoint> {new IntPoint(x, y)});
        }

        public IEnumerable<Entity> InstantiateEntities(RealmManager manager)
        {
            foreach (var i in entities)
            {
                Entity entity = Entity.Resolve(manager, i.Item2);
                entity.Move(i.Item1.X + 0.5f, i.Item1.Y + 0.5f);
                if (i.Item3 != null)
                    foreach (string item in i.Item3.Split(';'))
                    {
                        string[] kv = item.Split(':');
                        switch (kv[0])
                        {
                            case "name":
                                entity.Name = kv[1];
                                break;
                            case "size":
                                entity.Size = Utils.FromString(kv[1]);
                                break;
                            case "style":
                                entity.SetPresentationStyle(kv[1], new RealmTime());
                                break;
                            case "eff":
                                entity.ConditionEffects = (ConditionEffects) (uint) Utils.FromString(kv[1]);
                                break;
                            case "conn":
                                (entity as ConnectedObject).Connection =
                                    ConnectionInfo.Infos[(uint) Utils.FromString(kv[1])];
                                break;
                            case "mtype":
                                (entity as Merchant).mType = Utils.FromString(kv[1]);
                                break;
                            case "mcount":
                                (entity as Merchant).mRemaining = Utils.FromString(kv[1]);
                                break;
                            case "mtime":
                                (entity as Merchant).mTime = Utils.FromString(kv[1]);
                                break;
                            case "mcost":
                                (entity as SellableObject).Price = Utils.FromString(kv[1]);
                                break;
                            case "mcur":
                                (entity as SellableObject).Currency = (CurrencyType) Utils.FromString(kv[1]);
                                break;
                            case "stars":
                                (entity as SellableObject).RankReq = Utils.FromString(kv[1]);
                                break;
                            case "say":
                                if (entity is Crier) ((Crier)entity).Lines = item.Substring(item.IndexOf(':') + 1).Split('|');
                                break;
                            case "every":
                                if (entity is Crier && kv.Length > 1) ((Crier)entity).EverySeconds = Utils.FromString(kv[1]);
                                break;
                        }
                    }
                yield return entity;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
