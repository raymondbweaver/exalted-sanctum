#region

using System;

#endregion

namespace wServer.realm.entities
{
    partial class Player
    {
        public bool TradeFriendsOnly, WhisperFriendsOnly;

        internal void IfFriendsAllow(Player target, bool friendsOnly, Action then)
        {
            if (!friendsOnly) { then(); return; }
            int me = AccountId, them = target.AccountId;
            Client.DatabaseThen(db => db.AreFriends(them, me), (friends, error) =>
            {
                if (error == null && friends) then();
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
