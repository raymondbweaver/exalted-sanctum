using System;
using System.Collections.Generic;

namespace db
{
    public sealed class MissionSwitch
    {
        public int Season, Mission;
        public bool Off;
        public DateTime? Start, End;
        public DateTime ChangedAt;
        public string ChangedBy = "";

        public bool HasWindow { get { return Start != null || End != null; } }

        public bool InWindow(DateTime utc) { return (Start == null || utc >= Start) && (End == null || utc < End); }
    }

    public sealed class MissionTotal
    {
        public int Season, Mission, Progressed, Claimed;
        public long Claims;
    }

    public partial class Database
    {
        public const string MissionSwitchesTable = "mission_switches";

        public List<MissionSwitch> ReadMissionSwitches()
        {
            var rows = new List<MissionSwitch>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season, mission, off, startAt, endAt, changedAt, changedBy FROM " + MissionSwitchesTable + " ORDER BY season, mission;";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                        rows.Add(new MissionSwitch
                        {
                            Season = rdr.GetInt32(0), Mission = rdr.GetInt32(1), Off = rdr.GetBoolean(2),
                            Start = rdr.IsDBNull(3) ? (DateTime?)null : DateTime.SpecifyKind(rdr.GetDateTime(3), DateTimeKind.Utc),
                            End = rdr.IsDBNull(4) ? (DateTime?)null : DateTime.SpecifyKind(rdr.GetDateTime(4), DateTimeKind.Utc),
                            ChangedAt = DateTime.SpecifyKind(rdr.GetDateTime(5), DateTimeKind.Utc), ChangedBy = rdr.GetString(6)
                        });
            }
            return rows;
        }

        public void SaveMissionSwitch(MissionSwitch row)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO " + MissionSwitchesTable + "(season, mission, off, startAt, endAt, changedAt, changedBy) VALUES(@season, @mission, @off, @start, @end, @at, @by) " +
                                  "ON DUPLICATE KEY UPDATE off=@off, startAt=@start, endAt=@end, changedAt=@at, changedBy=@by;";
                cmd.Parameters.AddWithValue("@season", row.Season);
                cmd.Parameters.AddWithValue("@mission", row.Mission);
                cmd.Parameters.AddWithValue("@off", row.Off);
                cmd.Parameters.AddWithValue("@start", (object)row.Start ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@end", (object)row.End ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@at", row.ChangedAt);
                cmd.Parameters.AddWithValue("@by", row.ChangedBy);
                cmd.ExecuteNonQuery();
            }
        }

        public bool RemoveMissionSwitch(int season, int mission)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "DELETE FROM " + MissionSwitchesTable + " WHERE season=@season AND mission=@mission;";
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@mission", mission);
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public List<MissionTotal> ReadMissionTotals()
        {
            var rows = new List<MissionTotal>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season, mission, CAST(SUM(claims>0 OR c0+c1+c2+c3>0) AS SIGNED), CAST(SUM(claims>0) AS SIGNED), CAST(SUM(claims) AS SIGNED) FROM missions GROUP BY season, mission;";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                        rows.Add(new MissionTotal { Season = rdr.GetInt32(0), Mission = rdr.GetInt32(1), Progressed = rdr.GetInt32(2), Claimed = rdr.GetInt32(3), Claims = rdr.GetInt64(4) });
            }
            return rows;
        }

        public void SetMission(int accId, int season, int mission, int[] progress)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO missions(accId, season, mission, c0, c1, c2, c3) VALUES(@accId, @season, @mission, @c0, @c1, @c2, @c3) " +
                                  "ON DUPLICATE KEY UPDATE c0=@c0, c1=@c1, c2=@c2, c3=@c3, claimedAt=NULL;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@mission", mission);
                for (int i = 0; i < 4; i++) cmd.Parameters.AddWithValue("@c" + i, i < progress.Length ? progress[i] : 0);
                cmd.ExecuteNonQuery();
            }
        }

        public string AccountNameById(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT name FROM accounts WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                return cmd.ExecuteScalar() as string;
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
