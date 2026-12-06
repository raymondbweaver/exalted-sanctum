using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public sealed class MapLoad
    {
        public const int Piece = 256;
        public const float HoldMax = 4f;
        private const double Budget = 4.0, HoldBudget = 16.0;

        private readonly WorldView world;
        private readonly Queue<TileData[]> pending = new Queue<TileData[]>();
        private int pendingDone;
        private bool tilesSinceTick, serverDone;
        private float holdSince;

        public MapLoad(WorldView world) { this.world = world; }

        public bool Holding { get; private set; }

        public int Waiting
        {
            get { int n = -pendingDone; foreach (var t in pending) n += t.Length; return n; }
        }

        public static bool IsWholeMap(TileData[] firstTiles) { return firstTiles.Length > 1500; }

        public static bool MoreToCome(TileData[] firstTiles) { return firstTiles.Length > 2048; }

        public void Reset() { pending.Clear(); pendingDone = 0; Holding = false; }

        public void BeginHold(float now, bool moreToCome = true) { Holding = true; tilesSinceTick = true; serverDone = !moreToCome; holdSince = now; }

        public void Update(TileData[] tiles)
        {
            if (pending.Count == 0 && tiles.Length <= 4 * Piece) world.SetTiles(tiles);
            else if (tiles.Length > 0) pending.Enqueue(tiles);
            if (tiles.Length > 0) tilesSinceTick = true;
        }

        public void Tick()
        {
            if (Holding && !tilesSinceTick) serverDone = true;
            tilesSinceTick = false;
        }

        public void Apply()
        {
            world.GroundBudgetMs = Holding ? HoldBudget : WorldView.DrainBudgetMs;
            if (pending.Count == 0) return;
            double budget = Holding ? HoldBudget : Budget;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (pending.Count > 0 && clock.Elapsed.TotalMilliseconds < budget)
            {
                var tiles = pending.Peek();
                int n = Math.Min(Piece, tiles.Length - pendingDone);
                var piece = new TileData[n];
                Array.Copy(tiles, pendingDone, piece, 0, n);
                world.SetTiles(piece);
                pendingDone += n;
                if (pendingDone >= tiles.Length) { pending.Dequeue(); pendingDone = 0; }
            }
        }

        public string Lift(float now)
        {
            if (!Holding) return null;
            string why = null;
            if (pending.Count == 0 && world.AllGroundKnown && world.GroundDrawn) why = "whole map";
            else if (pending.Count == 0 && serverDone && world.GroundDrawn) why = "server done";
            else if (now - holdSince > HoldMax) why = "too slow";
            if (why != null) Holding = false;
            return why;
        }

        public float HoldSeconds(float now) { return now - holdSince; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
