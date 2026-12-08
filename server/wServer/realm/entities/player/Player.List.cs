#region

using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;

#endregion

namespace wServer.realm.entities
{
    partial class Player
    {
        public void EditAccountList(int listId, bool add, int accountId)
        {
            var list = listId == Client.LOCKED_LIST_ID ? Locked : listId == Client.IGNORED_LIST_ID ? Ignored : null;
            if (list == null) return;
            if (list.Contains(accountId) == add) { SendAccountList(list, listId); return; }
            list.Remove(accountId);
            if (add) list.Add(accountId);
            UpdateCount++;
            SendAccountList(list, listId);

            int me = AccountId;
            Client.QueueDatabaseOperation(db =>
            {
                if (listId == Client.LOCKED_LIST_ID)
                {
                    if (add) db.AddLock(me, accountId); else db.RemoveLock(me, accountId);
                }
                else
                {
                    if (add) db.AddIgnore(me, accountId); else db.RemoveIgnore(me, accountId);
                }
            });
        }

        public void SendAccountList(List<int> list, int id)
        {
            Client.SendPacket(new AccountListPacket
            {
                AccountListId = id,
                AccountIds = list.ToArray(),
            });
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
