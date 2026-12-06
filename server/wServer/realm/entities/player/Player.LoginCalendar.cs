using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool calendarBusy;

        public void FetchLoginCalendar()
        {
            var today = LoginCalendarList.Today;
            int acc = AccountId;
            Client.DatabaseThen(db => db.LoadLoginCalendar(acc, today), (row, err) =>
            {
                if (err != null || row == null || Client?.Player != this) return;
                SendLoginCalendar(row, today, 0, "");
            });
        }

        private void SendLoginCalendar(LoginCalendarRow row, DateTime today, int claimedNow, string message)
        {
            var days = Manager.GameData.LoginCalendar.For(today);
            int last = DateTime.DaysInMonth(today.Year, today.Month);
            var items = new int[last];
            var counts = new int[last];
            foreach (var d in days) { items[d.Day - 1] = d.Item; counts[d.Day - 1] = d.Quantity; }
            Client.SendPacket(new LoginCalendarPacket
            {
                Month = today.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture),
                DaysCounted = row.Days, Claimed = row.Claimed, SecondsLeft = LoginCalendarList.SecondsToMonthEnd,
                Items = items, Quantities = counts, ClaimedNow = (byte)claimedNow, Message = message
            });
        }

        private void CalendarRefused(string text)
        {
            SendError(text);
            FetchLoginCalendarWith(text);
        }

        private void FetchLoginCalendarWith(string message)
        {
            var today = LoginCalendarList.Today;
            int acc = AccountId;
            Client.DatabaseThen(db => db.LoadLoginCalendar(acc, today), (row, err) =>
            {
                if (err != null || row == null || Client?.Player != this) return;
                SendLoginCalendar(row, today, 0, message);
            });
        }

        public void ClaimLoginCalendar(int day)
        {
            if (!(Owner is DailyQuestRoom)) { CalendarRefused("Visit the Login Seer in the Daily Quest Room to claim your rewards."); return; }
            if (calendarBusy) { CalendarRefused("The Login Seer is still busy with your last claim."); return; }
            var list = Manager.GameData.LoginCalendar;
            var today = LoginCalendarList.Today;
            int acc = AccountId;
            int monthDays = DateTime.DaysInMonth(today.Year, today.Month);
            if (day < 0 || day > monthDays) { CalendarRefused("That day is not on this month's calendar."); return; }
            string data = new ItemData { Soulbound = true }.GetJson();
            calendarBusy = true;
            Client.DatabaseThen(db =>
            {
                var row = db.LoadLoginCalendar(acc, today);
                var claim = new List<LoginReward>();
                for (int d = day == 0 ? 1 : day; d <= (day == 0 ? Math.Min(row.Days, monthDays) : day); d++)
                {
                    var r = list.Get(d);
                    if (r != null && (row.Claimed & (1 << (d - 1))) == 0) claim.Add(r);
                }
                if (day > 0 && (row.Claimed & (1 << (day - 1))) != 0) return Tuple.Create(row, 0, 0, "You have already claimed this reward.");
                if (day > row.Days) return Tuple.Create(row, 0, 0, "Log in on " + day + " days this month to claim this reward.");
                if (claim.Count == 0) return Tuple.Create(row, 0, 0, "There are no rewards ready to claim.");
                int mask = claim.Aggregate(0, (m, r) => m | 1 << (r.Day - 1));
                if (!db.ClaimLoginDays(acc, today, mask, claim.Max(r => r.Day)))
                    return Tuple.Create(db.LoadLoginCalendar(acc, today), 0, 0, "You have already claimed this reward.");
                var gifts = new List<int>();
                try
                {
                    foreach (var r in claim)
                        for (int i = 0; i < r.Quantity; i++) gifts.Add(db.AddGift(acc, r.Item, data));
                }
                catch
                {
                    foreach (var g in gifts) db.DeleteGift(acc, g);
                    db.UnclaimLoginDays(acc, today, mask);
                    throw;
                }
                return Tuple.Create(db.LoadLoginCalendar(acc, today), claim.Count, gifts.Count, "");
            }, (done, err) =>
            {
                calendarBusy = false;
                if (Client?.Player != this) return;
                if (err != null || done == null) { CalendarRefused("The Login Seer could not send your reward. Try again."); return; }
                if (done.Item4 != "") SendError(done.Item4);
                else SendInfo(done.Item3 > 1 ? "New Gifts in Vault" : "New Gift in Vault");
                SendLoginCalendar(done.Item1, today, done.Item2, done.Item4);
            });
        }

        public void AddLoginDay()
        {
            var today = LoginCalendarList.Today;
            int acc = AccountId;
            Client.DatabaseThen(db => db.AddLoginDay(acc, today), (n, err) =>
            {
                if (Client?.Player != this) return;
                if (err != null) { SendError("The login day could not be counted."); return; }
                SendInfo("Login days this month: " + n + ".");
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
