using System;

namespace db
{
    public class LoginCalendarRow
    {
        public int Days;
        public DateTime LastDay;
        public int Claimed;
    }

    public partial class Database
    {
        public void CountLoginDay(int accId, DateTime today)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO logincalendar(accId, month, days, lastDay) VALUES(@accId, @month, 1, @today) " +
                                  "ON DUPLICATE KEY UPDATE days=days+IF(lastDay<@today,1,0), lastDay=GREATEST(lastDay,@today);";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@month", LoginCalendarList.Month(today));
                cmd.Parameters.AddWithValue("@today", today.Date);
                cmd.ExecuteNonQuery();
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "DELETE FROM logincalendar WHERE accId=@accId AND month<@month;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@month", LoginCalendarList.Month(today));
                cmd.ExecuteNonQuery();
            }
        }

        public LoginCalendarRow LoadLoginCalendar(int accId, DateTime today)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT days, lastDay, claimed FROM logincalendar WHERE accId=@accId AND month=@month;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@month", LoginCalendarList.Month(today));
                using (var rdr = cmd.ExecuteReader())
                    if (rdr.Read())
                        return new LoginCalendarRow { Days = rdr.GetInt32("days"), LastDay = rdr.GetDateTime("lastDay"), Claimed = rdr.GetInt32("claimed") };
            }
            return new LoginCalendarRow { LastDay = DateTime.MinValue };
        }

        public bool ClaimLoginDays(int accId, DateTime today, int mask, int lastDay)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE logincalendar SET claimed=claimed|@mask WHERE accId=@accId AND month=@month AND (claimed&@mask)=0 AND days>=@last;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@month", LoginCalendarList.Month(today));
                cmd.Parameters.AddWithValue("@mask", mask);
                cmd.Parameters.AddWithValue("@last", lastDay);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public void UnclaimLoginDays(int accId, DateTime today, int mask)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE logincalendar SET claimed=claimed&~@mask WHERE accId=@accId AND month=@month;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@month", LoginCalendarList.Month(today));
                cmd.Parameters.AddWithValue("@mask", mask);
                cmd.ExecuteNonQuery();
            }
        }

        public int AddLoginDay(int accId, DateTime today)
        {
            CountLoginDay(accId, today);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE logincalendar SET days=LEAST(days+1,@max) WHERE accId=@accId AND month=@month;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@month", LoginCalendarList.Month(today));
                cmd.Parameters.AddWithValue("@max", DateTime.DaysInMonth(today.Year, today.Month));
                cmd.ExecuteNonQuery();
            }
            return LoadLoginCalendar(accId, today).Days;
        }

        private const string LoginCalendarTable =
            "CREATE TABLE IF NOT EXISTS logincalendar (accId int(11) NOT NULL, month date NOT NULL, days int(11) NOT NULL DEFAULT 0, " +
            "lastDay date NOT NULL, claimed int(11) NOT NULL DEFAULT 0, PRIMARY KEY (accId, month)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
