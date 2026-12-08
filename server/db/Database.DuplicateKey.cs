using System;
using MySqlConnector;

namespace db
{
    partial class Database
    {
        public static bool IsDuplicateKey(Exception e)
        {
            for (; e != null; e = e.InnerException)
                if (e is MySqlException m && m.Number == 1062) return true;
            return false;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
