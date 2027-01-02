using System;
using wServer.realm.worlds;
using db;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public const int CloseCountdownMs = 120 * 1000;
        public const int CastleTransferMs = 10000;
        private const string ImpudenceLine = "I WILL SUFFER NO MORE OF YOUR IMPUDENCE!";
        private const string ClosedLine = "I HAVE CLOSED THIS REALM! YOU WILL NOT LIVE TO SEE THE LIGHT OF DAY!";
        private const string FailedLine = "MY MINIONS HAVE FAILED ME!";
        private const string WrathLine = "BUT NOW YOU SHALL FEEL MY WRATH";
        private const string CastleLine = "COME MEET YOUR DOOM AT THE WALLS OF MY CASTLE";
        private long castleAt = -1;

        public bool Close(int countdownMs)
        {
            if (ClosingStarted) return false;
            ClosingStarted = true;
            if (scoreExact < ScoreGoal) scoreExact = ScoreGoal;
            log.InfoFormat("Oryx closes realm {0}({1}); the castle in {2} s", world.Id, world.Name, countdownMs / 1000);
            BroadcastMsg(ImpudenceLine);
            BroadcastMsg(ClosedLine);
            world.Manager.Monitor.WorldClosed(world);
            castleAt = Environment.TickCount64 + countdownMs;
            world.Timers.Add(new WorldTimer(countdownMs, (w, t) => Shake()));
            return true;
        }

        public int SecondsToCastle { get { return ClosingStarted && !RealmClosed ? (int)Math.Max(0, (castleAt - Environment.TickCount64 + 999) / 1000) : -1; } }

        private void Shake()
        {
            BroadcastMsg(FailedLine);
            BroadcastMsg(WrathLine);
            BroadcastMsg(CastleLine);
            foreach (var p in world.Players.Values)
            {
                p.Client.SendPacket(new networking.svrPackets.ShowEffectPacket { EffectType = EffectType.Earthquake, TargetId = p.Id, PosA = new Position(), PosB = new Position(), Color = new ARGB(0) });
                p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = -1 });
            }
            World castle = new OryxCastle();
            world.Manager.AddWorldAsync(castle, built => { });
            world.Timers.Add(new WorldTimer(CastleTransferMs, (w, t) => SendWhenBuilt(castle)));
        }

        private void SendWhenBuilt(World castle)
        {
            if (castle.Building) { world.Timers.Add(new WorldTimer(200, (w, t) => SendWhenBuilt(castle))); return; }
            SendToCastle(castle);
        }

        private void SendToCastle(World castle)
        {
            RealmClosed = true;
            foreach (var p in world.Players.Values)
                if (p.Client != null) p.Client.Reconnect(new networking.svrPackets.ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = castle.Id,
                    Name = castle.Name,
                    Key = Empty<byte>.Array,
                });
            world.Reset();
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
