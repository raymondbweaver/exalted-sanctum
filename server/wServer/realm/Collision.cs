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
                Parent = obj
            };
            obj.Parent = this;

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
            obj.CollisionNode = null;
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

        private float NearestSq(float x, float y, float range)
        {
            float best = float.MaxValue;
            int xl = Math.Max(0, (int) (x - range)/CHUNK_SIZE), xh = Math.Min(cW - 1, (int) (x + range)/CHUNK_SIZE);
            int yl = Math.Max(0, (int) (y - range)/CHUNK_SIZE), yh = Math.Min(cH - 1, (int) (y + range)/CHUNK_SIZE);
            for (int cy = yl; cy <= yh; cy++)
                for (int cx = xl; cx <= xh; cx++)
                    for (CollisionNode<T> node = chunks[cx, cy]; node != null; node = node.Next)
                    {
                        float dx = node.Parent.X - x, dy = node.Parent.Y - y, d = dx*dx + dy*dy;
                        if (d < best) best = d;
                    }
            return best;
        }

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

        public void CollectActive(CollisionMap<T> from, List<T> inner, List<T> outer, float nearRange, float farRange)
        {
            if (from.w != w || from.h != h)
                throw new ArgumentException("from");
            if (activeMark == null) activeMark = new byte[cW, cH];
            else Array.Clear(activeMark, 0, activeMark.Length);

            for (int y = 0; y < cH; y++)
                for (int x = 0; x < cW; x++)
                    if (from.chunks[x, y] != null)
                        for (int i = -OUTER_RADIUS; i <= OUTER_RADIUS; i++)
                            for (int j = -OUTER_RADIUS; j <= OUTER_RADIUS; j++)
                            {
                                int xx = x + j, yy = y + i;
                                if (xx < 0 || xx >= cW || yy < 0 || yy >= cH) continue;
                                byte level = (byte) (Math.Max(Math.Abs(i), Math.Abs(j)) <= INNER_RADIUS ? 2 : 1);
                                if (activeMark[xx, yy] < level) activeMark[xx, yy] = level;
                            }

            float nearSq = nearRange*nearRange, farSq = farRange*farRange, range = Math.Max(nearRange, farRange);
            for (int y = 0; y < cH; y++)
                for (int x = 0; x < cW; x++)
                {
                    byte level = activeMark[x, y];
                    if (level == 0) continue;
                    CollisionNode<T> node = chunks[x, y];
                    while (node != null)
                    {
                        float d = from.NearestSq(node.Parent.X, node.Parent.Y, range);
                        (d <= nearSq || (level == 2 && d <= farSq) ? inner : outer).Add((T) node.Parent);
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
