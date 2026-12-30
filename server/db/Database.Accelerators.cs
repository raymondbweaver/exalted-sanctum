using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace db
{
    public partial class Database
    {
        public string ReadAccelerators(int accId)
        {
            return ReadTextOrEmpty(accId, "accelerators");
        }

        public Tuple<AcceleratorRules.StartResult, List<Accelerator>> StartAccelerator(int accId, Accelerator add, int minutes, bool timeStack, long nowUnix)
        {
            for (int attempt = 0; ; attempt++)
            {
                string old = ReadAccelerators(accId);
                var list = AcceleratorRules.Parse(old, nowUnix);
                var result = AcceleratorRules.Start(list, add, minutes, timeStack, nowUnix);
                if (result == AcceleratorRules.StartResult.AlreadyRunning) return Tuple.Create(result, list);
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE accounts SET accelerators=@new WHERE id=@accId AND accelerators=@old;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    cmd.Parameters.AddWithValue("@new", AcceleratorRules.Write(list));
                    cmd.Parameters.AddWithValue("@old", old);
                    if (cmd.ExecuteNonQuery() == 1) return Tuple.Create(result, list);
                }
                if (attempt >= 3) throw new InvalidOperationException("accounts.accelerators of " + accId + " kept changing");
                add = new Accelerator { Id = add.Id, Labels = add.Labels, DustTypes = add.DustTypes, Mult = add.Mult, Display = add.Display, Season = add.Season };
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
