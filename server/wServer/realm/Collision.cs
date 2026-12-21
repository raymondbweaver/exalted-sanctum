using System;
using System.Collections.Generic;

namespace wServer.realm
{
    public class CollisionNode<T> where T : ICollidable<T>
    {
        public int Data;

        public CollisionNode<T> Next;
        public ICollidable<T> Parent;
        public CollisionNode<T> Previous;
        internal ushort TypeKey;
        internal int TypeSlot;
        internal bool NotPlayer;

        public void InsertAfter(CollisionNode<T> node)
        {
            if (Next != null)
            {
                node.Next = Next;
                Next.Previous = node;
            }
            else
                node.Next = null;

            node.Previous = this;
            Next = node;
        }

        public CollisionNode<T> Remove()
        {
            CollisionNode<T> ret = null;
            if (Previous != null)
            {
                ret = Previous;
                Previous.Next = Next;
            }
            if (Next != null)
            {
                ret = Next;
                Next.Previous = Previous;
            }
            Previous = null;
            Next = null;
            return ret;
        }
    }

    public interface ICollidable<T> where T : ICollidable<T>
    {
        CollisionMap<T> Parent { get; set; }
        CollisionNode<T> CollisionNode { get; set; }
        float X { get; }
        float Y { get; }
        ushort ObjectType { get; }
    }

    public class CollisionMap<T> where T : ICollidable<T>
    {
        public const int CHUNK_SIZE = 16;
        private const int ACTIVE_RADIUS = 3;
        private readonly int cH;
        private readonly int cW;
        private readonly CollisionNode<T>[,] chunks;
        private readonly int h;
        private readonly byte type;
        private readonly int w;
        private readonly Dictionary<ushort, List<CollisionNode<T>>> byType = new Dictionary<ushort, List<CollisionNode<T>>>();

        public int NotPlayers { get; private set; }

        public CollisionMap(byte type, int w, int h)
        {
            this.type = type;
            chunks = new CollisionNode<T>[
                cW = (w + CHUNK_SIZE - 1)/CHUNK_SIZE,
                cH = (h + CHUNK_SIZE - 1)/CHUNK_SIZE];
            this.w = w;
            this.h = h;
        }

        private int GetData(int chunkX, int chunkY)
        {
            return (chunkX) | (chunkY << 8) | (type << 16);
        }

        public void Insert(T obj)
        {
            if (obj.CollisionNode != null && obj.Parent == this)
                Remove(obj);

            var x = (int) (obj.X/CHUNK_SIZE);
            var y = (int) (obj.Y/CHUNK_SIZE);
            obj.CollisionNode = new CollisionNode<T>
            {
                Data = GetData(x, y),
                Parent = obj,
                TypeKey = obj.ObjectType,
                NotPlayer = !(obj is entities.Player)
            };
            if (obj.CollisionNode.NotPlayer) NotPlayers++;
            obj.Parent = this;
            List<CollisionNode<T>> same;
            if (!byType.TryGetValue(obj.ObjectType, out same)) byType[obj.ObjectType] = same = new List<CollisionNode<T>>();
            obj.CollisionNode.TypeSlot = same.Count;
            same.Add(obj.CollisionNode);

            if (chunks[x, y] == null)
                chunks[x, y] = obj.CollisionNode;
            else
                chunks[x, y].InsertAfter(obj.CollisionNode);
        }

        public void Move(T obj, float newX, float newY)
        {
            if (obj.CollisionNode == null)
            {
                Insert(obj);
                return;
            }
            if (obj.Parent != this)
                throw new InvalidOperationException("Cannot move object accoss different map.");

            var x = (int) (newX/CHUNK_SIZE);
            var y = (int) (newY/CHUNK_SIZE);
            int newDat = GetData(x, y);
            if (obj.CollisionNode.Data != newDat)
            {
                var oldX = obj.CollisionNode.Data & 0xff;
                var oldY = (obj.CollisionNode.Data >> 8) & 0xff;
                if (chunks[oldX, oldY] == obj.CollisionNode)
                    chunks[oldX, oldY] = obj.CollisionNode.Remove();
                else
                    obj.CollisionNode.Remove();

                if (chunks[x, y] == null)
                    chunks[x, y] = obj.CollisionNode;
                else
                    chunks[x, y].InsertAfter(obj.CollisionNode);
                obj.CollisionNode.Data = newDat;
            }
        }

        public void Remove(T obj)
        {
            if (obj.CollisionNode == null)
                return;
            if (obj.Parent != this)
                throw new InvalidOperationException("Cannot remove object accoss different map.");

            var x = obj.CollisionNode.Data & 0xff;
            var y = (obj.CollisionNode.Data >> 8) & 0xff;
            if (chunks[x, y] == obj.CollisionNode)
                chunks[x, y] = obj.CollisionNode.Remove();
            else
                obj.CollisionNode.Remove();
            UnlistType(obj.CollisionNode);
            obj.CollisionNode = null;
        }

        private void UnlistType(CollisionNode<T> node)
        {
            List<CollisionNode<T>> same;
            if (!byType.TryGetValue(node.TypeKey, out same)) return;
            int i = node.TypeSlot, last = same.Count - 1;
            if (i > last || same[i] != node) return;
            if (node.NotPlayer) NotPlayers--;
            if (i != last) { same[i] = same[last]; same[i].TypeSlot = i; }
            same.RemoveAt(last);
        }

        public List<CollisionNode<T>> OfType(ushort objType)
        {
            List<CollisionNode<T>> same;
            return byType.TryGetValue(objType, out same) && same.Count > 0 ? same : null;
        }

        public int ChunksWithin(double _x, double _y, double radius)
        {
            int xl = Math.Max(0, (int) (_x - radius)/CHUNK_SIZE), xh = Math.Min(cW - 1, (int) (_x + radius)/CHUNK_SIZE);
            int yl = Math.Max(0, (int) (_y - radius)/CHUNK_SIZE), yh = Math.Min(cH - 1, (int) (_y + radius)/CHUNK_SIZE);
            return Math.Max(0, xh - xl + 1) * Math.Max(0, yh - yl + 1);
        }

        public Nearby HitTest(Position pos, double radius)
        {
            return HitTest(pos.X, pos.Y, radius);
        }

        public Nearby HitTest(double _x, double _y, double radius)
        {
            int xl = Math.Max(0, (int) (_x - radius)/CHUNK_SIZE);
            int xh = Math.Min(cW - 1, (int) (_x + radius)/CHUNK_SIZE);
            int yl = Math.Max(0, (int) (_y - radius)/CHUNK_SIZE);
            int yh = Math.Min(cH - 1, (int) (_y + radius)/CHUNK_SIZE);
            TickProfile.HitTests++;
            return new Nearby(chunks, xl, xh, yl, yh);
        }

        public struct Nearby : IEnumerable<T>
        {
            private readonly CollisionNode<T>[,] chunks;
            private readonly int xl, xh, yl, yh;
            internal Nearby(CollisionNode<T>[,] chunks, int xl, int xh, int yl, int yh) { this.chunks = chunks; this.xl = xl; this.xh = xh; this.yl = yl; this.yh = yh; }
            public Enumerator GetEnumerator() { return new Enumerator(chunks, xl, xh, yl, yh); }
            IEnumerator<T> IEnumerable<T>.GetEnumerator() { return GetEnumerator(); }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() { return GetEnumerator(); }

            public struct Enumerator : IEnumerator<T>
            {
                private readonly CollisionNode<T>[,] chunks;
                private readonly int xl, xh, yh;
                private int x, y;
                private CollisionNode<T> node;
                private bool started;
                internal Enumerator(CollisionNode<T>[,] chunks, int xl, int xh, int yl, int yh)
                {
                    this.chunks = chunks; this.xl = xl; this.xh = xh; this.yh = yh;
                    x = xl; y = yl; node = null; started = false;
                }
                public T Current { get { return (T) node.Parent; } }
                object System.Collections.IEnumerator.Current { get { return Current; } }
                public bool MoveNext()
                {
                    if (!started)
                    {
                        started = true;
                        if (y > yh || x > xh) return false;
                        node = chunks[x, y];
                    }
                    else if (node != null) node = node.Next;
                    else return false;
                    while (node == null)
                    {
                        if (++x > xh) { x = xl; if (++y > yh) return false; }
                        node = chunks[x, y];
                    }
                    TickProfile.HitTestNodes++;
                    return true;
                }
                public void Reset() { throw new NotSupportedException(); }
                public void Dispose() { }
            }
        }

        public IEnumerable<T> HitTest(double _x, double _y)
        {
            if (_x < 0 || _x >= w || _y <= 0 || _y >= h) yield break;
            int x = (int) _x/CHUNK_SIZE;
            int y = (int) _y/CHUNK_SIZE;
            CollisionNode<T> node = chunks[x, y];
            while (node != null)
            {
                yield return (T) node.Parent;
                node = node.Next;
            }
        }

        private const int INNER_RADIUS = 1;
        private const int OUTER_RADIUS = 2;
        private byte[,] activeMark;
        private readonly List<int> marked = new List<int>();

        private bool AnyWithinSq(float x, float y, float range, float sq)
        {
            int xl = Math.Max(0, (int) (x - range)/CHUNK_SIZE), xh = Math.Min(cW - 1, (int) (x + range)/CHUNK_SIZE);
            int yl = Math.Max(0, (int) (y - range)/CHUNK_SIZE), yh = Math.Min(cH - 1, (int) (y + range)/CHUNK_SIZE);
            for (int cy = yl; cy <= yh; cy++)
                for (int cx = xl; cx <= xh; cx++)
                    for (CollisionNode<T> node = chunks[cx, cy]; node != null; node = node.Next)
                    {
                        float dx = node.Parent.X - x, dy = node.Parent.Y - y;
                        if (dx*dx + dy*dy <= sq) return true;
                    }
            return false;
        }

        public int ChunksWide { get { return cW; } }
        public int ChunksHigh { get { return cH; } }
        public CollisionNode<T> Chunk(int cx, int cy) { return chunks[cx, cy]; }

        public bool AnyWithin(float x, float y, float range, T except)
        {
            int xl = Math.Max(0, (int) (x - range)/CHUNK_SIZE), xh = Math.Min(cW - 1, (int) (x + range)/CHUNK_SIZE);
            int yl = Math.Max(0, (int) (y - range)/CHUNK_SIZE), yh = Math.Min(cH - 1, (int) (y + range)/CHUNK_SIZE);
            float sq = range*range;
            for (int cy = yl; cy <= yh; cy++)
                for (int cx = xl; cx <= xh; cx++)
                    for (CollisionNode<T> node = chunks[cx, cy]; node != null; node = node.Next)
                    {
                        if (ReferenceEquals(node.Parent, except)) continue;
                        float dx = node.Parent.X - x, dy = node.Parent.Y - y;
                        if (dx*dx + dy*dy < sq) return true;
                    }
            return false;
        }

        public struct ViewReach { public float X, Y, R; }
        private const byte VIEW_ONLY = 4;

        private static bool InAnyView(List<ViewReach> views, float x, float y)
        {
            for (int i = 0; i < views.Count; i++)
            {
                float dx = x - views[i].X, dy = y - views[i].Y, r = views[i].R;
                if (dx*dx + dy*dy <= r*r) return true;
            }
            return false;
        }

        public void CollectActive(CollisionMap<T> from, List<T> inner, List<T> outer, float nearRange, float farRange, List<ViewReach> views = null)
        {
            if (from.w != w || from.h != h)
                throw new ArgumentException("from");
            if (activeMark == null) activeMark = new byte[cW, cH];
            foreach (int k in marked) activeMark[k % cW, k / cW] = 0;
            marked.Clear();

            foreach (var same in from.byType.Values)
                for (int n = 0; n < same.Count; n++)
                {
                    int x = same[n].Data & 0xff, y = (same[n].Data >> 8) & 0xff;
                    for (int i = -OUTER_RADIUS; i <= OUTER_RADIUS; i++)
                        for (int j = -OUTER_RADIUS; j <= OUTER_RADIUS; j++)
                        {
                            int xx = x + j, yy = y + i;
                            if (xx < 0 || xx >= cW || yy < 0 || yy >= cH) continue;
                            byte level = (byte) (Math.Max(Math.Abs(i), Math.Abs(j)) <= INNER_RADIUS ? 2 : 1);
                            if (activeMark[xx, yy] == 0) marked.Add(yy * cW + xx);
                            if (activeMark[xx, yy] < level) activeMark[xx, yy] = level;
                        }
                }
            bool anyView = views != null && views.Count > 0;
            if (anyView)
                foreach (var v in views)
                {
                    int xl = Math.Max(0, (int) ((v.X - v.R)/CHUNK_SIZE)), xh = Math.Min(cW - 1, (int) ((v.X + v.R)/CHUNK_SIZE));
                    int yl = Math.Max(0, (int) ((v.Y - v.R)/CHUNK_SIZE)), yh = Math.Min(cH - 1, (int) ((v.Y + v.R)/CHUNK_SIZE));
                    for (int yy = yl; yy <= yh; yy++)
                        for (int xx = xl; xx <= xh; xx++)
                            if (activeMark[xx, yy] == 0) { marked.Add(yy * cW + xx); activeMark[xx, yy] = VIEW_ONLY; }
                }
            marked.Sort();

            float nearSq = nearRange*nearRange, farSq = farRange*farRange, range = Math.Max(nearRange, farRange);
            foreach (int k in marked)
            {
                int x = k % cW, y = k / cW;
                byte level = activeMark[x, y];
                CollisionNode<T> node = chunks[x, y];
                if (level == VIEW_ONLY)
                {
                    for (; node != null; node = node.Next)
                        if (InAnyView(views, node.Parent.X, node.Parent.Y)) inner.Add((T) node.Parent);
                    continue;
                }
                float bandSq = level == 2 ? Math.Max(nearSq, farSq) : nearSq;
                float band = level == 2 ? range : nearRange;
                while (node != null)
                {
                    bool full = from.AnyWithinSq(node.Parent.X, node.Parent.Y, band, bandSq) || (anyView && InAnyView(views, node.Parent.X, node.Parent.Y));
                    (full ? inner : outer).Add((T) node.Parent);
                    node = node.Next;
                }
            }
        }

        public IEnumerable<T> GetActiveChunks(CollisionMap<T> from)
        {
            if (from.w != w || from.h != h)
                throw new ArgumentException("from");

            var ret = new HashSet<T>();
            for (int y = 0; y < cH; y++)
                for (int x = 0; x < cW; x++)
                    if (from.chunks[x, y] != null)
                    {
                        for (int i = -ACTIVE_RADIUS; i <= ACTIVE_RADIUS; i++)
                            for (int j = -ACTIVE_RADIUS; j <= ACTIVE_RADIUS; j++)
                            {
                                if (x + j < 0 || x + j >= cW || y + i < 0 || y + i >= cH)
                                    continue;
                                CollisionNode<T> node = chunks[x + j, y + i];
                                while (node != null)
                                {
                                    ret.Add((T) node.Parent);
                                    node = node.Next;
                                }
                            }
                    }

            return ret;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
