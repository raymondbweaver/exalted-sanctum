#region

using db;
using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

#endregion

namespace wServer.realm.entities
{
    partial class Player
    {
        private readonly bool[] inUse = new bool[BaseSlots + MaxBackpackSlots];
        private readonly List<string> itemsNeeded = new List<string>();
        private readonly Dictionary<Player, int> potentialTrader = new Dictionary<Player, int>();
        private Item[] tradeItems;
        private ItemData[] tradeDatas;
        public bool[] trade;
        public bool tradeAccepted;
        public Player tradeTarget;

        public void RequestTrade(RealmTime time, RequestTradePacket pkt)
        {
            if (!NameChosen)
            {
                SendInfo("You can only trade if you have selected a unique name.");
                return;
            }
            Player target = Owner.GetUniqueNamedPlayer(pkt.Name);
            if (target == null || !target.IsValid())
            {
                SendError("Player not found!");
                return;
            }
            if (tradeTarget != null)
            {
                SendError("You are already trading");
                return;
            }

            if (target.Ignored.Contains(client.Account.AccountId))
            {
                SendError("This person has ignored you!");
                return;
            }

            if (target.Seasonal != Seasonal)
            {
                SendError(Seasonal ? "Seasonal Characters can only trade with other Seasonal Characters." : target.Name + " plays a Seasonal Character, which can only trade with other Seasonal Characters.");
                return;
            }

            if (client.Player == target)
            {
                SendError("Trading with yourself is too pointless to attempt.");
                return;
            }
            if (target.tradeTarget != null && target.tradeTarget != this)
            {
                SendError(target.Name + " is already trading.");
                return;
            }

            if (potentialTrader.ContainsKey(target))
            {
                tradeTarget = target;
                target.tradeTarget = this;
                BeginTrade();
                target.BeginTrade();
                potentialTrader.Clear();
                target.potentialTrader.Clear();

                TradeItem[] my = TradeOffer();
                TradeItem[] your = target.TradeOffer();

                client.SendPacket(new TradeStartPacket
                {
                    MyItems = my,
                    YourName = target.Name,
                    YourItems = your
                });
                target.client.SendPacket(new TradeStartPacket
                {
                    MyItems = your,
                    YourName = Name,
                    YourItems = my
                });
            }
            else
            {
                if (target.potentialTrader.ContainsKey(this)) { SendInfo("You have requested a trade with " + target.Name); return; }
                SendInfo("You have requested a trade with " + target.Name);
                IfFriendsAllow(target, target.TradeFriendsOnly, () =>
                {
                    if (Owner == null || target.Owner == null || target.client == null || !target.IsValid()) return;
                    target.potentialTrader[this] = 1000 * 20;
                    target.client.SendPacket(new TradeRequestedPacket
                    {
                        Name = Name
                    });
                });
            }
        }

        private void BeginTrade()
        {
            trade = new bool[Inventory.Length];
            tradeAccepted = false;
            tradeItems = new Item[Inventory.Length];
            tradeDatas = new ItemData[Inventory.Length];
            for (int i = 0; i < Inventory.Length; i++)
            {
                tradeItems[i] = Inventory[i];
                tradeDatas[i] = Inventory.Data[i];
            }
        }

        private TradeItem[] TradeOffer()
        {
            var items = new TradeItem[Inventory.Length];
            for (int i = 0; i < Inventory.Length; i++)
                items[i] = new TradeItem
                {
                    Item = Inventory[i] == null ? -1 : Inventory[i].ObjectType,
                    Data = Inventory.Data[i] ?? new ItemData(),
                    SlotType = SlotTypes[i],
                    Included = false,
                    Tradeable = CanOffer(i)
                };
            return items;
        }

        private bool CanOffer(int slot)
        {
            Item item = Inventory[slot];
            return slot >= 4 && item != null && !item.Soulbound && !item.AdminOnly && (Inventory.Data[slot] == null || !Inventory.Data[slot].Soulbound);
        }

        public bool usable(int slot, string[] needed)
        {
            if (inUse[slot])
                return false;
            if (Inventory[slot] == null)
                return false;

            for (int i = 0; i < needed.Length; i++)
            {
                if (Inventory[slot].ObjectId != needed[i])
                {
                    if (i == needed.Length)
                        return false;
                }
                else
                {
                    inUse[slot] = true;
                    itemsNeeded.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public void ChangeTrade(RealmTime time, ChangeTradePacket pkt)
        {
            if (tradeTarget == null || pkt.Offers == null || pkt.Offers.Length != Inventory.Length)
                return;

            tradeAccepted = false;
            tradeTarget.tradeAccepted = false;
            trade = new bool[Inventory.Length];
            for (int i = 0; i < trade.Length; i++)
                trade[i] = pkt.Offers[i] && CanOffer(i);

            tradeTarget.client.SendPacket(new TradeChangedPacket
            {
                Offers = trade
            });
        }

        public void AcceptTrade(RealmTime time, AcceptTradePacket pkt)
        {
            if (tradeTarget == null || trade == null || tradeTarget.trade == null || pkt.MyOffers == null || pkt.YourOffers == null)
                return;

            if (!trade.SequenceEqual(pkt.MyOffers) || !tradeTarget.trade.SequenceEqual(pkt.YourOffers))
                return;

            tradeAccepted = true;
            tradeTarget.client.SendPacket(new TradeAcceptedPacket
            {
                MyOffers = tradeTarget.trade,
                YourOffers = trade
            });
            log.InfoFormat("Player {0} accepted trade with {1}", Name, tradeTarget.Name);
        }

        public void CancelTrade()
        {
            if (tradeTarget != null)
                EndTrade("Trade cancelled.");
        }

        private void TradeTick(RealmTime time)
        {
            if (tradeTarget != null)
            {
                if (tradeTarget.Owner == null || tradeTarget.Owner != Owner)
                    EndTrade("Other player left the trade.");
                else if (tradeAccepted && tradeTarget.tradeAccepted && !AwaitingDatabase && !tradeTarget.AwaitingDatabase)
                    DoTrade();
            }
            CheckTradeTimeout(time);
        }

        private void CheckTradeTimeout(RealmTime time)
        {
            if (potentialTrader.Count > 0) TradeTimeouts(time);
        }

        private void TradeTimeouts(RealmTime time)
        {
            List<Tuple<Player, int>> newState =
                potentialTrader.Select(i => new Tuple<Player, int>(i.Key, i.Value - time.thisTickTimes)).ToList();

            foreach (Tuple<Player, int> i in newState)
            {
                if (i.Item2 < 0)
                {
                    {
                        i.Item1.SendError("Your trade request has timed out.");
                    }
                    potentialTrader.Remove(i.Item1);
                }
                else potentialTrader[i.Item1] = i.Item2;
            }
        }

        private void EndTrade(string message)
        {
            Player other = tradeTarget;
            var packet = new TradeDonePacket
            {
                Result = 1,
                Message = message
            };
            client.SendPacket(packet);
            ClearTrade();
            UpdateCount++;
            if (other == null)
                return;
            if (other.Owner != null && other.client != null)
                other.client.SendPacket(packet);
            other.ClearTrade();
            other.UpdateCount++;
        }

        private void ClearTrade()
        {
            tradeTarget = null;
            trade = null;
            tradeAccepted = false;
            tradeItems = null;
            tradeDatas = null;
        }

        private bool OffersUnchanged()
        {
            for (int i = 0; i < trade.Length; i++)
                if (trade[i] && (!CanOffer(i) || Inventory[i] != tradeItems[i] || Inventory.Data[i] != tradeDatas[i]))
                    return false;
            return true;
        }

        private int FreeSlotsAfterTrade()
        {
            int free = 0;
            for (int i = 4; i < Inventory.Length; i++)
                if (SlotTypes[i] == 10 && (Inventory[i] == null || trade[i]))
                    free++;
            return free;
        }

        private void TakeOffered(List<Item> items, List<ItemData> datas)
        {
            for (int i = 0; i < trade.Length; i++)
                if (trade[i])
                {
                    items.Add(Inventory[i]);
                    datas.Add(Inventory.Data[i]);
                    Inventory[i] = null;
                    Inventory.Data[i] = null;
                }
            UpdateCount++;
        }

        private void PutTraded(List<Item> items, List<ItemData> datas)
        {
            int next = 0;
            for (int i = 4; i < Inventory.Length && next < items.Count; i++)
                if (SlotTypes[i] == 10 && Inventory[i] == null)
                {
                    Inventory[i] = items[next];
                    Inventory.Data[i] = datas[next];
                    next++;
                }
            UpdateCount++;
        }

        private void DoTrade()
        {
            Player other = tradeTarget;

            if (!this.IsValid() || !other.IsValid() || !OffersUnchanged() || !other.OffersUnchanged())
            {
                EndTrade("Trade cancelled: an offered item changed.");
                return;
            }
            if (FreeSlotsAfterTrade() < other.trade.Count(_ => _) || other.FreeSlotsAfterTrade() < trade.Count(_ => _))
            {
                EndTrade("Not enough space for trade!");
                return;
            }

            bool done = !client.Leaving && !other.client.Leaving;
            if (done)
            {
                var myItems = new List<Item>();
                var myDatas = new List<ItemData>();
                var yourItems = new List<Item>();
                var yourDatas = new List<ItemData>();
                TakeOffered(myItems, myDatas);
                other.TakeOffered(yourItems, yourDatas);
                PutTraded(yourItems, yourDatas);
                other.PutTraded(myItems, myDatas);

                networking.Client.SaveTogether(client, other.client);
            }
            EndTrade(done ? "Trade successful!" : "Other player left the trade.");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
