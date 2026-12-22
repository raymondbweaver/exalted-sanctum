using System;
using System.Collections.Generic;

namespace db
{
    public class MissionRow
    {
        public int Season, Mission, Claims;
        public int[] Progress = new int[4];
        public DateTime? ClaimedAt;
    }

    public partial class Database
    {
        public List<MissionRow> ReadMissions(int accId)
        {
            var rows = new List<MissionRow>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season, mission, c0, c1, c2, c3, claimedAt, claims FROM missions WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        var r = new MissionRow { Season = rdr.GetInt32("season"), Mission = rdr.GetInt32("mission"), Claims = rdr.GetInt32("claims") };
                        for (int i = 0; i < 4; i++) r.Progress[i] = rdr.GetInt32("c" + i);
                        int at = rdr.GetOrdinal("claimedAt");
                        if (!rdr.IsDBNull(at)) r.ClaimedAt = DateTime.SpecifyKind(rdr.GetDateTime(at), DateTimeKind.Utc);
                        rows.Add(r);
                    }
            }
            return rows;
        }

        public void AddMissionProgress(int accId, int season, int mission, int[] add, int[] cap)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO missions(accId, season, mission, c0, c1, c2, c3) VALUES(@accId, @season, @mission, " +
                                  "LEAST(@a0,@m0), LEAST(@a1,@m1), LEAST(@a2,@m2), LEAST(@a3,@m3)) ON DUPLICATE KEY UPDATE " +
                                  "c0=LEAST(c0+@a0,@m0), c1=LEAST(c1+@a1,@m1), c2=LEAST(c2+@a2,@m2), c3=LEAST(c3+@a3,@m3);";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@mission", mission);
                for (int i = 0; i < 4; i++)
                {
                    cmd.Parameters.AddWithValue("@a" + i, i < add.Length ? add[i] : 0);
                    cmd.Parameters.AddWithValue("@m" + i, i < cap.Length ? cap[i] : 0);
                }
                cmd.ExecuteNonQuery();
            }
        }

        public bool ClaimMission(int accId, int season, int mission, int[] need, DateTime now, DateTime? openBefore)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE missions SET c0=0, c1=0, c2=0, c3=0, claimedAt=@now, claims=claims+1 WHERE accId=@accId AND " +
                                  "season=@season AND mission=@mission AND c0>=@n0 AND c1>=@n1 AND c2>=@n2 AND c3>=@n3 AND " +
                                  (openBefore == null ? "claimedAt IS NULL;" : "(claimedAt IS NULL OR claimedAt<=@open);");
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@mission", mission);
                cmd.Parameters.AddWithValue("@now", now);
                if (openBefore != null) cmd.Parameters.AddWithValue("@open", openBefore.Value);
                for (int i = 0; i < 4; i++) cmd.Parameters.AddWithValue("@n" + i, i < need.Length ? need[i] : 0);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public void UnclaimMission(int accId, int season, int mission, int[] need, DateTime? claimedAt)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE missions SET c0=@n0, c1=@n1, c2=@n2, c3=@n3, claimedAt=@at, claims=GREATEST(claims-1,0) " +
                                  "WHERE accId=@accId AND season=@season AND mission=@mission;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@mission", mission);
                cmd.Parameters.AddWithValue("@at", (object)claimedAt ?? DBNull.Value);
                for (int i = 0; i < 4; i++) cmd.Parameters.AddWithValue("@n" + i, i < need.Length ? need[i] : 0);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
