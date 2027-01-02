using System;
using System.Collections.Generic;
using System.IO;
using wServer.realm.entities;
using db;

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
        RealmEternalFrost,
    }

    public struct WmapTile
    {
        public int ObjId;
        private int nameIndex;
        public ushort ObjType;
        public ushort TileId;
        private ushort descType;
        public byte Elevation;
        public TileRegion Region;
        public WmapTerrain Terrain;
        public byte UpdateCount;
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

        private static readonly KeyValuePair<StatsType, object>[] NoStats = new KeyValuePair<StatsType, object>[0];

        public ObjectDef ToDef(int x, int y)
        {
            List<KeyValuePair<StatsType, object>> stats = null;
            if (!string.IsNullOrEmpty(Name))
            {
                stats = new List<KeyValuePair<StatsType, object>>();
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
                    Stats = stats == null ? NoStats : stats.ToArray()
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
        private WmapTile[] tiles;

        public Wmap(XmlData dat)
        {
            this.dat = dat;
        }

        public int Width { get; set; }
        public int Height { get; set; }

        public WmapTile this[int x, int y]
        {
            get { return tiles[Index(x, y)]; }
            set
            {
                int i = Index(x, y);
                ushort was = tiles[i].TileId;
                if (was != value.TileId) Changed(x, y, was);
                byte count = tiles[i].UpdateCount;
                if (was != value.TileId || value.UpdateCount != count) value.UpdateCount = WmapTile.NextCount(count);
                tiles[i] = value;
                Version++;
                regionStamp[(y >> RegionShift) * regionsWide + (x >> RegionShift)] = Version;
            }
        }

        private int Index(int x, int y)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) throw new IndexOutOfRangeException();
            return x + y * Width;
        }

        public int Version { get; private set; }

        private const int RegionShift = 5;
        private int[] regionStamp;
        private int regionsWide;

        public bool ChangedSince(int version, int cx, int cy, int radius)
        {
            int x0 = Math.Max(0, cx - radius) >> RegionShift, x1 = Math.Min(Width - 1, cx + radius) >> RegionShift;
            int y0 = Math.Max(0, cy - radius) >> RegionShift, y1 = Math.Min(Height - 1, cy + radius) >> RegionShift;
            for (int ry = y0; ry <= y1; ry++)
                for (int rx = x0; rx <= x1; rx++)
                    if (regionStamp[ry * regionsWide + rx] > version) return true;
            return false;
        }

        private readonly Dictionary<long, KeyValuePair<ushort, long>> changed = new Dictionary<long, KeyValuePair<ushort, long>>();
        public const int GroundChangeGraceMs = 1000;
        private long prunedAt = Environment.TickCount64;

        private void Changed(int x, int y, ushort was)
        {
            long now = Environment.TickCount64;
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
                KeyValuePair<ushort, long> c0;
                if (!changed.TryGetValue(key, out c0) || now - c0.Value >= GroundChangeGraceMs) changed[key] = new KeyValuePair<ushort, long>(was, now);
            }
        }

        public bool GroundBefore(int x, int y, out ushort tileId)
        {
            tileId = 0;
            lock (changed)
            {
                if (changed.Count == 0) return false;
                long key = ((long)x << 32) | (uint)y;
                KeyValuePair<ushort, long> c;
                if (!changed.TryGetValue(key, out c)) return false;
                if (Environment.TickCount64 - c.Value >= GroundChangeGraceMs) { changed.Remove(key); return false; }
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
            if (ver < 0 || ver > 3) throw new NotSupportedException("WMap version " + ver);
            byte[] buf;
            int pos, end;
            if (ver == 3)
            {
                var ms = stream as MemoryStream;
                ArraySegment<byte> seg;
                if (ms != null && ms.TryGetBuffer(out seg)) { buf = seg.Array; pos = seg.Offset + (int)ms.Position; end = seg.Offset + seg.Count; }
                else
                {
                    var copy = new MemoryStream();
                    stream.CopyTo(copy);
                    buf = copy.GetBuffer(); pos = 0; end = (int)copy.Length;
                }
            }
            else
            {
                var raw = new MemoryStream();
                using (var z = new System.IO.Compression.ZLibStream(stream, System.IO.Compression.CompressionMode.Decompress)) z.CopyTo(raw, 1 << 16);
                buf = raw.GetBuffer(); pos = 0; end = (int)raw.Length;
            }
            using (var reader = new BinaryReader(new MemoryStream(buf, pos, end - pos, false)))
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
                    if (ver == 1) tile.Elevation = reader.ReadByte();
                    ObjectDesc od;
                    dat.ObjectDescs.TryGetValue(tile.ObjType, out od);
                    tile.ObjectDesc = od;
                    dict.Add(tile);
                }
                Width = reader.ReadInt32();
                Height = reader.ReadInt32();
                return ReadTiles(buf, pos + (int)reader.BaseStream.Position, end, dict, ver >= 2, idBase);
            }
        }

        private int ReadTiles(byte[] buf, int pos, int end, List<WmapTile> dict, bool elevation, int idBase)
        {
            int stride = elevation ? 3 : 2;
            if ((long)Width * Height * stride > end - pos) throw new EndOfStreamException("WMap: the squares end early");
            int n = dict.Count;
            var entry = new WmapTile[n];
            var isEntity = new bool[n];
            var visit = new bool[n];
            for (int i = 0; i < n; i++)
            {
                WmapTile t = dict[i];
                ObjectDesc desc;
                isEntity[i] = t.ObjType != 0 && (!dat.ObjectDescs.TryGetValue(t.ObjType, out desc) || !desc.Static || desc.Enemy);
                visit[i] = t.ObjType != 0 || t.Region != TileRegion.None;
                t.UpdateCount = 1;
                if (isEntity[i]) t.ObjType = 0;
                entry[i] = t;
            }
            int w = Width, h = Height;
            tiles = new WmapTile[w * h];
            Version++;
            regionsWide = (w >> RegionShift) + 1;
            regionStamp = new int[regionsWide * ((h >> RegionShift) + 1)];
            Array.Fill(regionStamp, Version);
            int enCount = 0;
            var entities = new List<Tuple<IntPoint, ushort, string>>();
            for (int y = 0, k = 0, p = pos; y < h; y++)
                for (int x = 0; x < w; x++, k++, p += stride)
                {
                    int i = (short)(buf[p] | (buf[p + 1] << 8));
                    WmapTile t = entry[i];
                    if (elevation) t.Elevation = buf[p + 2];
                    if (visit[i])
                    {
                        if (isEntity[i]) entities.Add(new Tuple<IntPoint, ushort, string>(new IntPoint(x, y), dict[i].ObjType, t.Name));
                        else if (t.ObjType != 0) t.ObjId = idBase + ++enCount;
                        AddRegion(t.Region, x, y);
                    }
                    tiles[k] = t;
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
// Last modified by raymond at 11:20 PM EST January 1st, 2027
