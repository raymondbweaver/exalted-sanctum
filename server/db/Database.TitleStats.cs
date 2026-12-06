using System;
using System.Collections.Generic;
using Ionic.Zlib;

namespace db
{
    public partial class Database
    {
        public Dictionary<int, long> ReadAccountCounters(int accId, int exceptCharId)
        {
            var totals = new Dictionary<int, long>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT fameStats FROM characters WHERE accId=@accId AND charId<>@charId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@charId", exceptCharId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        string blob = rdr.IsDBNull(0) ? "" : rdr.GetString(0);
                        if (blob.Length == 0) continue;
                        var stats = new FameStats();
                        try { stats.Read(ZlibStream.UncompressBuffer(Convert.FromBase64String(blob.Replace('-', '+').Replace('_', '/')))); }
                        catch (Exception) { continue; }
                        for (int i = 0; i < MaxCounter; i++)
                        {
                            int v = stats.Get(i);
                            if (v > 0) { long sum; totals.TryGetValue(i, out sum); totals[i] = sum + v; }
                        }
                    }
            }
            return totals;
        }

        private const int MaxCounter = 200;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
