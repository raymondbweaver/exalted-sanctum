using System;
using db;
using System.IO;
using System.Linq;
using System.Text;
using log4net;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm
{
    public abstract partial class World
    {
        public volatile bool Quarantined;

        internal Entity TickingEntity;

        int quarantineTicks;

        void Quarantine(RealmTime time, Exception ex)
        {
            if (Quarantined) return;
            var entity = TickingEntity;
            TickingEntity = null;
            Quarantined = true;
            var players = Players.Values.ToList();
            string file = WriteIncident(time, ex, entity, players);
            log.Error(string.Format("World {0}({1}) {2} quarantined: its tick threw {3} ({4}); {5} player(s) go to the Nexus; incident file {6}",
                Name, Id, GetType().Name, ex.GetType().Name, ex.Message, players.Count, file ?? "NOT WRITTEN"), ex);
            isDisposing = true;
            foreach (var p in players)
            {
                try
                {
                    p.SendInfo("This world was closed after an error. You are being sent to the Nexus.");
                    if (p.Client != null)
                        p.Client.Reconnect(new ReconnectPacket
                        {
                            Host = "",
                            Port = Program.Port,
                            GameId = NEXUS_ID,
                            Name = "Nexus",
                            Key = Empty<byte>.Array,
                        });
                }
                catch (Exception e)
                {
                    log.Error("Sending " + p.Name + " to the Nexus from the quarantined " + Name + "(" + Id + ") failed", e);
                }
            }
        }

        internal void QuarantineStep()
        {
            var m = Manager;
            if (m == null) return;
            if (PlayerCount > 0 && ++quarantineTicks < m.Logic.TicksFor(10000)) return;
            m.RemoveWorld(this);
        }

        string WriteIncident(RealmTime time, Exception ex, Entity entity, System.Collections.Generic.List<Player> players)
        {
            try
            {
                string dir = Path.GetFullPath(Path.Combine("logs", "incidents"));
                Directory.CreateDirectory(dir);
                var safe = new string(Name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
                string path = Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + safe + "-" + Id + ".txt");
                var sb = new StringBuilder();
                sb.AppendLine("World: " + Name + " (id " + Id + ", " + GetType().Name + ", map " + (MapName ?? "none") + ")");
                sb.AppendLine("Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " local, " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff") + " UTC");
                sb.AppendLine("Tick: " + time.tickCount + " (game clock " + time.tickTimes + " ms)");
                sb.AppendLine("Players: " + players.Count + (players.Count > 0 ? " (" + string.Join(", ", players.Select(p => p.Name)) + ")" : ""));
                if (entity != null)
                    sb.AppendLine("Entity: " + (entity.ObjectDesc != null ? entity.ObjectDesc.ObjectId : entity.GetType().Name) + " (" + entity.GetType().Name
                        + ", object " + entity.Id + ") at " + entity.X.ToString("F1") + ", " + entity.Y.ToString("F1"));
                else
                    sb.AppendLine("Entity: none (the tick threw outside an entity's own tick)");
                sb.AppendLine("Exception: " + ex.GetType().FullName);
                sb.AppendLine("Message: " + ex.Message);
                sb.AppendLine("Stack:");
                sb.AppendLine(ex.ToString());
                string tmp = path + ".tmp";
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = new UTF8Encoding(false).GetBytes(sb.ToString());
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
                File.Move(tmp, path);
                return path;
            }
            catch (Exception e)
            {
                log.Error("The incident file for " + Name + "(" + Id + ") could not be written", e);
                return null;
            }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
