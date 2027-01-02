using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.terrain;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private readonly Dictionary<long, MissionRow> missions = new Dictionary<long, MissionRow>();
        private bool missionsLoaded, missionClaimBusy;
        private MissionSwitches.State missionSwitchesSeen;

        public static event Action<Player, int, int> MissionClaimed;

        private MissionTable MissionData { get { return Manager?.GameData?.Missions ?? EmptyMissions; } }
        private static readonly MissionTable EmptyMissions = new MissionTable();

        public void LoadMissions()
        {
            int accId = AccountId;
            Client.DatabaseThen(db => db.ReadMissions(accId), (rows, err) =>
            {
                if (Client?.Player != this || rows == null) return;
                missions.Clear();
                foreach (var r in rows) missions[MissionText.Key(r.Season, r.Mission)] = r;
                missionsLoaded = true;
                SendMissionList();
            });
        }

        private MissionRow Row(MissionDef def)
        {
            MissionRow r;
            long key = MissionText.Key(def.Season, def.Id);
            if (!missions.TryGetValue(key, out r)) missions[key] = r = new MissionRow { Season = def.Season, Mission = def.Id };
            return r;
        }

        private static bool Waiting(MissionDef def, MissionRow r, DateTime now)
        {
            if (r.ClaimedAt == null) return false;
            if (!def.Repeatable) return true;
            return r.ClaimedAt.Value.AddHours(def.IntervalHours) > now;
        }

        private static bool Complete(MissionDef def, MissionRow r)
        {
            for (int i = 0; i < def.Conds.Count; i++)
                if (r.Progress[i] < def.Conds[i].Amount) return false;
            return def.Conds.Count > 0;
        }

        private void SendMissionList()
        {
            var now = MissionClock.Now;
            missionSwitchesSeen = MissionSwitches.Now;
            var live = MissionData.Seasons.ToDictionary(s => s, s => s.Missions.Where(m => MissionClock.Live(s, m)).ToList());
            var open = MissionData.Seasons.Where(s => live[s].Count > 0 || s.Missions.Count == 0 && MissionClock.Open(s)).ToList();
            var states = new List<MissionState>();
            foreach (var def in open.SelectMany(s => live[s]))
            {
                var r = Row(def);
                bool waiting = Waiting(def, r, now);
                var st = new MissionState { Season = def.Season, Id = def.Id, Claimed = waiting };
                Array.Copy(r.Progress, st.Progress, MissionTable.MaxConds);
                if (waiting && def.Repeatable)
                    st.ReopenSeconds = (int)Math.Max(1, (r.ClaimedAt.Value.AddHours(def.IntervalHours) - now).TotalSeconds);
                states.Add(st);
            }
            Client.SendPacket(new MissionListPacket { Text = MissionText.List(open.Select(s => s.Id), states) });
        }

        private void MissionKilled(Enemy enemy)
        {
            if (!missionsLoaded || enemy?.ObjectDesc == null) return;
            var labels = enemy.ObjectDesc.Labels;
            if (labels != null && labels.Contains("NOMISSIONKILLCOUNT")) return;
            string biome = BiomeName(enemy.Terrain);
            string tier = enemy.ObjectDesc.Encounter && enemy.Terrain != WmapTerrain.None
                ? (Oryx.MarkOf(enemy.Terrain) == Oryx.VeteranMark ? "Veteran" : "Adept") : null;
            CountMissions((type, target, cond) =>
                type == "KillBiome" && biome != null && string.Equals(target, biome, StringComparison.OrdinalIgnoreCase) ||
                type == "KillEncounter" && tier != null && string.Equals(target, tier, StringComparison.OrdinalIgnoreCase));
        }

        public void MissionDungeonCompleted(string world)
        {
            if (!missionsLoaded || string.IsNullOrEmpty(world)) return;
            int difficulty = WorldLimits.DifficultyOfName(world);
            CountMissions((type, target, cond) => type == "CompleteDungeon" && string.Equals(target, world, StringComparison.OrdinalIgnoreCase) ||
                type == "CompleteDifficulty" && difficulty >= cond.Min && difficulty <= cond.Max);
        }

        public bool AddMissionProgress(int season, int id, int cond, int n)
        {
            var def = MissionData.Get(season, id);
            if (def == null || cond < 0 || cond >= def.Conds.Count || !missionsLoaded) return false;
            var add = new int[MissionTable.MaxConds];
            add[cond] = n;
            return Count(def, add);
        }

        private void CountMissions(Func<string, string, MissionCond, bool> matches)
        {
            var moved = new List<KeyValuePair<MissionDef, int[]>>();
            foreach (var def in MissionData.Seasons.SelectMany(s => s.Missions.Where(m => MissionClock.Live(s, m))))
            {
                if (def.Seasonal && !Seasonal) continue;
                var add = new int[MissionTable.MaxConds];
                bool any = false;
                for (int i = 0; i < def.Conds.Count; i++)
                    if (matches(def.Conds[i].Type, def.Conds[i].Target, def.Conds[i])) { add[i] = 1; any = true; }
                if (any && Count(def, add, false)) moved.Add(new KeyValuePair<MissionDef, int[]>(def, add));
            }
            if (moved.Count > 0) Client.SendPacket(new MissionProgressPacket { Text = MissionText.Progress(moved) });
        }

        private bool Count(MissionDef def, int[] add, bool send = true)
        {
            var r = Row(def);
            if (Waiting(def, r, MissionClock.Now) || Complete(def, r)) return false;
            var cap = def.Conds.Select(c => c.Amount).ToArray();
            var real = new int[MissionTable.MaxConds];
            bool any = false;
            for (int i = 0; i < def.Conds.Count; i++)
            {
                real[i] = Math.Max(0, Math.Min(add[i], cap[i] - r.Progress[i]));
                if (real[i] > 0) any = true;
                add[i] = real[i];
            }
            if (!any) return false;
            for (int i = 0; i < def.Conds.Count; i++) r.Progress[i] += real[i];
            int accId = AccountId;
            Client.QueueDatabaseOperation(db => db.AddMissionProgress(accId, def.Season, def.Id, real, cap));
            if (send) Client.SendPacket(new MissionProgressPacket { Text = MissionText.Progress(new[] { new KeyValuePair<MissionDef, int[]>(def, real) }) });
            if (Complete(def, r)) SendInfo("The mission \"" + def.Name + "\" is now completed");
            return true;
        }

        public void ClaimMission(int season, int id, byte request)
        {
            var def = MissionData.Get(season, id);
            var seasonDef = MissionData.Season(season);
            if (def == null || seasonDef == null || !MissionClock.Live(seasonDef, def)) { MissionRefused(request, "This mission is not available."); return; }
            if (!missionsLoaded || missionClaimBusy) { MissionRefused(request, "Your last claim is still being handled."); return; }
            var r = Row(def);
            var now = MissionClock.Now;
            if (Waiting(def, r, now)) { MissionRefused(request, "You have already claimed this mission's rewards."); return; }
            if (!Complete(def, r)) { MissionRefused(request, "Complete the mission before claiming its rewards."); return; }
            int accId = AccountId;
            var storage = Storage;
            var need = def.Conds.Select(c => c.Amount).ToArray();
            DateTime? before = r.ClaimedAt;
            DateTime? openBefore = def.Repeatable ? now.AddHours(-def.IntervalHours) : (DateTime?)null;
            string data = new ItemData { Soulbound = true }.GetJson();
            var ids = Manager.GameData.IdToObjectType;
            missionClaimBusy = true;
            DatabaseStep(db =>
            {
                if (!db.ClaimMission(accId, season, id, need, now, openBefore)) return -1;
                var gifts = new List<int>();
                try
                {
                    foreach (var reward in def.Rewards)
                    {
                        ushort type;
                        if (!ids.TryGetValue(reward.Item, out type)) continue;
                        for (int n = 0; n < reward.Amount; n++) gifts.Add(db.AddGift(storage, type, data));
                    }
                }
                catch
                {
                    foreach (var g in gifts) db.DeleteGift(accId, g);
                    db.UnclaimMission(accId, season, id, need, before);
                    throw;
                }
                return gifts.Count;
            }, (gifts, err) =>
            {
                missionClaimBusy = false;
                if (Client?.Player != this) return;
                if (err != null) { MissionRefused(request, "Your reward could not be sent. Try again."); return; }
                if (gifts < 0) { MissionRefused(request, "You have already claimed this mission's rewards."); return; }
                r.ClaimedAt = now;
                r.Claims++;
                Array.Clear(r.Progress, 0, r.Progress.Length);
                if (gifts > 0) SendInfo(gifts > 1 ? "New Gifts in Vault" : "New Gift in Vault");
                Client.SendPacket(new ClaimMissionResultPacket { Request = request, Success = true, Error = "" });
                SendMissionList();
                GainBxp(def.Bxp);
                MissionClaimed?.Invoke(this, season, id);
            });
        }

        private void MissionRefused(byte request, string text)
        {
            SendError(text);
            Client.SendPacket(new ClaimMissionResultPacket { Request = request, Success = false, Error = text });
        }

        public void RefreshMissions() { if (missionsLoaded) SendMissionList(); }

        private void TickMissions() { if (missionsLoaded && MissionSwitches.Now != missionSwitchesSeen) SendMissionList(); }

        internal string SetMission(MissionDef def, bool complete, Action<Exception> done)
        {
            if (!missionsLoaded) return "They are between two worlds. Try again in a few seconds.";
            if (missionClaimBusy) return "A claim of theirs is being handled. Try again in a few seconds.";
            var progress = new int[MissionTable.MaxConds];
            if (complete) for (int i = 0; i < def.Conds.Count; i++) progress[i] = def.Conds[i].Amount;
            var r = Row(def);
            Array.Copy(progress, r.Progress, progress.Length);
            r.ClaimedAt = null;
            int accId = AccountId;
            Client.QueueDatabaseWrite(db => db.SetMission(accId, def.Season, def.Id, progress), done);
            SendMissionList();
            if (complete) SendInfo("The mission \"" + def.Name + "\" is now completed");
            return null;
        }

        private static string BiomeName(WmapTerrain t)
        {
            switch (t)
            {
                case WmapTerrain.RealmEternalFrost: return "Eternal Frost";
                case WmapTerrain.None: return null;
                default:
                    var s = t.ToString();
                    return s.StartsWith("Realm") ? s.Substring(5) : s;
            }
        }
    }

    public static class MissionClock
    {
        public static TimeSpan Offset { get; set; } = TimeSpan.Zero;
        public static HashSet<int> Forced { get; } = new HashSet<int>();

        public static DateTime Now { get { return DateTime.UtcNow + Offset; } }

        public static bool Open(MissionSeason s)
        {
            if (Forced.Contains(s.Id)) return true;
            return s.Active == "winter" ? Season.WinterActive : SeasonCalendar.Now.Id != 0 && string.Equals(s.Active, SeasonCalendar.Now.Name, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool Live(MissionSeason tree, MissionDef def, MissionSwitches.State by = null)
        {
            by = by ?? MissionSwitches.Now;
            var whole = MissionSwitches.Of(by, tree.Id, MissionSwitches.WholeTree);
            var own = MissionSwitches.Of(by, tree.Id, def.Id);
            if (whole != null && whole.Off || own != null && own.Off) return false;
            var window = own != null && own.HasWindow ? own : whole != null && whole.HasWindow ? whole : null;
            return window != null ? window.InWindow(Now) : Open(tree);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
