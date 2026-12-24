using db;

namespace server.friends
{
    [HttpUrlRequest("/friends/getList")]
    internal class getList : RequestHandler
    {
        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var acc = ResolveAccountRow(db);
                if (acc == null) { WriteError("Account credentials not valid"); return; }
                Write(db.HttpFriendList(acc.AccountId));
            }
        }
    }

    [HttpUrlRequest("/friends/getRequests")]
    internal class getRequests : RequestHandler
    {
        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var acc = ResolveAccountRow(db);
                if (acc == null) { WriteError("Account credentials not valid"); return; }
                Write(db.HttpFriendRequests(acc.AccountId));
            }
        }
    }

    internal abstract class FriendAction : RequestHandler
    {
        protected abstract string Act(Database db, Account acc, string targetName);
        protected override bool PostOnly => true;

        protected override void HandleRequest()
        {
            string target = (NameValueCollection["targetName"] ?? "").Trim();
            if (target.Length == 0 || target.Length > 20) { WriteError(Database.FriendNotFound); return; }
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var acc = ResolveAccountRow(db);
                if (acc == null) { WriteError("Account credentials not valid"); return; }
                string error = Act(db, acc, target);
                if (error != null) WriteError(error);
                else Write("<Success/>");
            }
        }
    }

    [HttpUrlRequest("/friends/requestFriend")]
    internal class requestFriend : FriendAction
    {
        protected override string Act(Database db, Account acc, string targetName) { return db.RequestFriend(acc, targetName); }
    }

    [HttpUrlRequest("/friends/acceptRequest")]
    internal class acceptRequest : FriendAction
    {
        protected override string Act(Database db, Account acc, string targetName) { return db.AcceptFriend(acc, targetName); }
    }

    [HttpUrlRequest("/friends/rejectRequest")]
    internal class rejectRequest : FriendAction
    {
        protected override string Act(Database db, Account acc, string targetName) { return db.RejectFriend(acc, targetName); }
    }

    [HttpUrlRequest("/friends/blockRequest")]
    internal class blockRequest : FriendAction
    {
        protected override string Act(Database db, Account acc, string targetName) { return db.BlockFriendRequest(acc, targetName); }
    }

    [HttpUrlRequest("/friends/setNote")]
    internal class setNote : FriendAction
    {
        protected override string Act(Database db, Account acc, string targetName) { return db.SetFriendNote(acc, targetName, NameValueCollection["noteContent"]); }
    }

    [HttpUrlRequest("/friends/removeFriend")]
    internal class removeFriend : FriendAction
    {
        protected override string Act(Database db, Account acc, string targetName) { return db.RemoveFriend(acc, targetName); }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
