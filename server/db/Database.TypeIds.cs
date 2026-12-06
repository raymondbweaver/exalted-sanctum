using System;
using System.Collections.Generic;
using System.Linq;

namespace db
{
    public partial class Database
    {
        public int CharactersOffClasses(IEnumerable<ushort> classes, out bool migrated)
        {
            var list = string.Join(",", classes.Select(c => ((int)c).ToString()));
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = 'type_id_moves';";
                migrated = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                if (migrated)
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM type_id_moves WHERE kind = 'class' AND accId = 0;";
                    migrated = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
                cmd.CommandText = "SELECT COUNT(*) FROM characters WHERE dead = 0 AND charType NOT IN (" + list + ");";
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
