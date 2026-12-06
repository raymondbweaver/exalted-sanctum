using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.setpieces;
using System.Linq;

namespace wServer.realm.commands
{
    internal class SpawnCommand : Command
    {
        public SpawnCommand() : base("spawn", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerGM())
            {
                player.SendError("Unknown entity!");
                return false;
            }

            int index = args.IndexOf(' ');
            int num;
            string name = args;

            if (args.IndexOf(' ') > 0 && int.TryParse(args.Substring(0, args.IndexOf(' ')), out num))
                name = args.Substring(index + 1);
            else
                num = 1;

            num = Math.Min(num, 20);

            ushort objType;
            if (!player.Manager.GameData.IdToObjectType.TryGetValue(name, out objType)
                || !player.Manager.GameData.ObjectDescs.ContainsKey(objType) && !player.Manager.GameData.Portals.ContainsKey(objType))
            {
                player.SendError("Unknown entity!");
                return false;
            }

            for (var i = num - 1; i >= 0; i--)
            {
                ObjectDesc desc;
                Entity entity = player.Manager.GameData.ObjectDescs.TryGetValue(objType, out desc) && desc.Class == "Summon"
                    ? new Creep(player, objType, 20000, false) : Entity.Resolve(player.Manager, objType);
                entity.Move(player.X, player.Y);
                var enemy = entity as Enemy;
                if (enemy != null && player.Owner is worlds.GameWorld) enemy.Terrain = player.Owner.Map[(int) player.X, (int) player.Y].Terrain;
                player.Owner.EnterWorld(entity);
            }
            if (num > 1)
                if (!args.ToLower().EndsWith("s"))
                    player.SendInfo("Sucessfully spawned " + num + " : " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(args.Substring(index + 1).ToLower() + "s"));
                else
                    player.SendInfo("Sucessfully spawned " + num + " : " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(args.Substring(index + 1).ToLower() + "'"));
            else
                player.SendInfo("Sucessfully spawned " + num + " : " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(args.ToLower()));
            return true;
        }
    }
	internal class AutoTradeCommand : Command
	{
		public AutoTradeCommand() : base("autotrade", 6) { }

		protected override bool Process(Player player, RealmTime time, string args)
		{
			if (!player.IsServerHighStaff())
				return false;

			Player plr = player.Manager.FindPlayer(args);
			if (plr != null && plr.Owner == player.Owner)
			{
				player.RequestTrade(time, new networking.cliPackets.RequestTradePacket { Name = plr.Name });
				plr.RequestTrade(time, new networking.cliPackets.RequestTradePacket { Name = player.Name });
				return true;
			}
			return true;
		}
	}
    internal class CleanseCommand : Command
    {
        public CleanseCommand() : base("cleanse", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            float range;
            if (!float.TryParse(args, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out range)) range = 10f;
            player.CleansePlayersInRange(range);
            return true;
        }
    }

    internal class ToggleEffCommand : Command
    {
        public ToggleEffCommand() : base("eff", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Invalid effect!");
                return false;
            }
            string who = null;
            int space = (args ?? "").Trim().IndexOf(' ');
            if (space > 0) { who = args.Trim().Substring(space + 1).Trim(); args = args.Trim().Substring(0, space); }
            ConditionEffectIndex effect;
            if (!ConditionEffect.TryParse(args, out effect))
            {
                player.SendError("Invalid effect!");
                return false;
            }
            if (who != null)
            {
                var target = player.Owner.GetUniqueNamedPlayer(who);
                if (target == null) { player.SendError("Unable to find player: " + who); return false; }
                player = target;
            }
            player.ForceConditions = true;
            try {
            if ((player.ConditionEffects & ConditionEffect.Flag(effect)) != 0)
            {
                player.ApplyConditionEffect(new ConditionEffect
                {
                    Effect = effect,
                    DurationMS = 0
                });
                player.SendInfo("Sucessfully removed effect : " + args);
            }
            else
            {
                player.ApplyConditionEffect(new ConditionEffect
                {
                    Effect = effect,
                    DurationMS = -1
                });
                player.SendInfo("Sucessfully added effect : " + args);
            }
            } finally { player.ForceConditions = false; }
            return true;
        }
    }

    internal class EnemyEffCommand : Command
    {
        public EnemyEffCommand() : base("enemyeff", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Trim().Split(' ');
            float seconds = 10;
            string name = args.Trim();
            if (parts.Length > 1 && float.TryParse(parts[parts.Length - 1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds))
                name = string.Join(" ", parts.Take(parts.Length - 1));
            else
                seconds = 10;
            ConditionEffectIndex effect;
            if (!ConditionEffect.TryParse(name, out effect))
            {
                player.SendError("Unknown condition: " + name);
                return false;
            }
            int count = 0;
            foreach (var enemy in player.Owner.Enemies.Values.Where(e => e.Dist(player) <= 10).ToArray())
            {
                if (enemy.ImmuneTo(effect)) continue;
                enemy.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = (int)(seconds * 1000) });
                count++;
            }
            player.SendInfo(effect + " for " + seconds + " s on " + count + " enemies");
            return true;
        }
    }

    internal class SkinCommand : Command
    {
        public SkinCommand() : base("skin", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var skins = player.Manager.GameData.Skins.Values.Where(s => !s.SetSkin);
            var wanted = args.Trim().Equals("class", StringComparison.OrdinalIgnoreCase)
                ? skins.Where(s => s.PlayerClassType == player.ObjectType).ToList()
                : skins.Where(s => string.Equals(s.ObjectId, args.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (wanted.Count == 0)
            {
                player.SendError("Unknown skin! /skin NAME or /skin class");
                return false;
            }
            int accId = player.AccountId, added = 0;
            var acc = player.Client.Account;
            player.DatabaseStep(db => { foreach (var s in wanted) if (db.AddOwnedSkin(accId, s.ObjectType)) added++; db.ReadOwnedSkins(acc); return added; }, (n, error) =>
                player.SendInfo(error != null ? "Could not unlock: the database failed." : wanted.Count == 1 ? "Skin unlocked: " + wanted[0].ObjectId : n + " skins unlocked"));
            return true;
        }
    }

    internal class TitleCommand : Command
    {
        public TitleCommand() : base("title", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Trim().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            var titles = parts.Length == 2 ? Player.TitlesNamed(player.Manager, parts[1].Trim()) : null;
            if (titles == null || titles.Count == 0)
            {
                player.SendHelp("Usage: /title <player> <title>, e.g. /title " + player.Name + " the Mad, or /title <player> all");
                return false;
            }
            string name = parts[0];
            var types = titles.Select(t => t.Type).ToList();
            player.Client.DatabaseThen(db => db.AddOwnedTitles(name, types), (accId, err) =>
            {
                if (err != null || accId < 0) { player.SendError(err != null ? "The title could not be saved." : "No player is named " + name + "."); return; }
                player.SendInfo(titles.Count == 1 ? name + " owns the title " + titles[0].Name + (titles[0].Free ? " (every account's already)" : "")
                                                  : name + " owns every title (" + titles.Count + ")");
            });
            return true;
        }
    }

    internal class ExaltCommand : Command
    {
        public ExaltCommand() : base("exalt", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int level, stat = parts.Length == 3 ? ExaltedSanctum.Protocol.Exaltation.StatIndex(parts[1]) : -1;
            var cls = parts.Length == 3 ? player.Manager.GameData.ObjectDescs.Values.FirstOrDefault(d => d.Player && string.Equals(d.ObjectId, parts[0], StringComparison.OrdinalIgnoreCase)) : null;
            if (cls == null || stat < 0 || !int.TryParse(parts[2], out level) || level < 0 || level > ExaltedSanctum.Protocol.Exaltation.MaxLevel)
            {
                player.SendHelp("Usage: /exalt <class> <stat> <level 0-5>, e.g. /exalt Wizard Dexterity 2");
                return false;
            }
            player.SetExaltation(cls.ObjectType, stat, level);
            player.SendInfo(cls.ObjectId + " " + ExaltedSanctum.Protocol.Exaltation.Names[stat] + " Exaltation: level " + level +
                            " (+" + player.Manager.GameData.Exaltations.Bonus(stat, level) + ")");
            return true;
        }
    }

    internal class GiveCommand : Command
    {
        public GiveCommand() : base("give", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerEligible())
            {
                player.SendError("Unknown item type!");
                return false;
            }
            string item = args;
            string data = "";
            if (args.IndexOf("{") >= 0 && args.EndsWith("}"))
            {
                item = args.Remove(args.IndexOf("{")).TrimEnd();
                Console.WriteLine(item);
                data = args.Substring(args.IndexOf("{"));
            }
            ushort objType;
            if (!player.Manager.GameData.IdToObjectType.TryGetValue(item, out objType))
            {
                var shown = player.Manager.GameData.Items.Values.FirstOrDefault(i => string.Equals(i.DisplayId, item, StringComparison.OrdinalIgnoreCase));
                if (shown == null)
                {
                    player.SendError("Unknown item type!");
                    return false;
                }
                objType = shown.ObjectType;
            }
            if (!player.Manager.GameData.Items.ContainsKey(objType))
            {
                player.SendError("Not an item!");
                return false;
            }
            for (int i = 4; i < player.Inventory.Length; i++)
                if (player.Inventory[i] == null) 
                { 
                    player.Inventory[i] = player.Manager.GameData.Items[objType];
                    if (data != "")
                    {
                        try
                        {
                            player.Inventory.Data[i] = ItemData.CreateData(data);
                        }
                        catch
                        {
                            player.Inventory.Data[i] = new ItemData { Soulbound = true };
                        }
                    }
                    if (player.Inventory.Data[i] != null)
                        player.Inventory.Data[i].Soulbound = true;
                    else
                        player.Inventory.Data[i] = new ItemData { Soulbound = true };
                    player.UpdateCount++; 
                    return true; 
                }
            player.SendError("Not enough space in inventory!");
            return false;

        }
    }

    internal class GiftCommand : Command
    {
        public const int MaxCount = 64;

        public GiftCommand() : base("gift", 7) { }

        private static bool FindItem(Player player, string itemName, out ushort objType)
        {
            if (player.Manager.GameData.IdToObjectType.TryGetValue(itemName, out objType) && player.Manager.GameData.Items.ContainsKey(objType)) return true;
            var shown = player.Manager.GameData.Items.Values.FirstOrDefault(i => string.Equals(i.DisplayId, itemName, StringComparison.OrdinalIgnoreCase));
            if (shown == null) return false;
            objType = shown.ObjectType;
            return true;
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string[] words = args.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int count = 1;
            int last = words.Length;
            if (words.Length > 1 && int.TryParse(words[words.Length - 1], out count)) last--;
            else count = 1;
            if (last < 1 || count < 1 || count > MaxCount)
            {
                player.SendHelp("Usage: /gift [player] <item> [count 1 to " + MaxCount + "]; without a player the gift is for you");
                return false;
            }
            string name, itemName;
            ushort objType;
            if (FindItem(player, string.Join(" ", words, 0, last), out objType))
            {
                name = player.Name;
                itemName = null;
            }
            else
            {
                name = words[0];
                itemName = last > 1 ? string.Join(" ", words, 1, last - 1) : null;
                if (itemName == null || !FindItem(player, itemName, out objType))
                {
                    player.SendError("Unknown item type!");
                    return false;
                }
            }
            Player target = player.Manager.FindPlayer(name);
            string data = new ItemData { Soulbound = true }.GetJson();
            player.DatabaseStep(db =>
            {
                int accId = target != null ? target.AccountId : db.AccountIdByName(name);
                var gifts = new List<Database.Gift>();
                if (accId != 0)
                    for (int i = 0; i < count; i++)
                        gifts.Add(new Database.Gift { Id = db.AddGift(accId, objType, data), Type = objType, Data = data });
                return gifts;
            }, (gifts, error) =>
            {
                if (error != null) { player.SendError("The gift could not be saved: the database failed."); return; }
                if (gifts.Count == 0)
                {
                    player.SendError("No player named " + name + ".");
                    return;
                }
                if (target != null)
                {
                    var vault = target.Owner as worlds.Vault;
                    if (vault != null) foreach (var gift in gifts) vault.GiftArrived(gift);
                    target.SendInfo(gifts.Count > 1 ? "New Gifts in Vault" : "New Gift in Vault");
                }
                player.SendInfo(string.Format("{0} x{1} sent to {2}'s Gift Chest.", player.Manager.GameData.Items[objType].ObjectId, count, target?.Name ?? name));
            });
            return true;
        }
    }

    internal class GoldCommand : Command
    {
        public GoldCommand() : base("gold", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return CurrencyCommand.Add(player, args, false);
        }
    }

    internal class FameCommand : Command
    {
        public FameCommand() : base("fame", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return CurrencyCommand.Add(player, args, true);
        }
    }

    internal static class CurrencyCommand
    {
        public static bool Add(Player player, string args, bool fame)
        {
            string name = fame ? "Fame" : "Gold";
            Account acc = player.Client.Account;
            int amount;
            if (!int.TryParse(args.Trim(), out amount) || amount == 0)
            {
                player.SendHelp("Usage: /" + name.ToLower() + " <amount>");
                return false;
            }
            player.DatabaseStep(db =>
            {
                db.ReadStats(acc);
                int held = fame ? acc.Stats.Fame : acc.Credits;
                return fame ? db.UpdateFame(acc, Math.Max(amount, -held)) : db.UpdateCredit(acc, Math.Max(amount, -held));
            }, (left, error) =>
            {
                if (error != null) { player.SendError(name + " could not be changed: the database failed."); return; }
                if (fame) player.CurrentFame = acc.Stats.Fame = left;
                else player.Credits = acc.Credits = left;
                player.UpdateCount++;
                player.SendInfo(name + ": " + left);
            });
            return true;
        }
    }

    internal class TpPosCommand : Command
    {
        public TpPosCommand() : base("tpPos", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Invalid coordinates!");
                return false;
            }

            string[] coordinates = args.Split(' ');
            if (coordinates.Length != 2)
            {
                player.SendError("Invalid coordinates!");
                return false;
            }

            int x, y;
            if (!int.TryParse(coordinates[0], out x) || !int.TryParse(coordinates[1], out y))
            {
                player.SendError("Invalid coordinates!");
                return false;
            }
            if (x < 0 || y < 0 || x >= player.Owner.Map.Width || y >= player.Owner.Map.Height)
            {
                player.SendError("Outside the map: " + player.Owner.Name + " is " + player.Owner.Map.Width + " x " + player.Owner.Map.Height + "!");
                return false;
            }

            player.Move(x + 0.5f, y + 0.5f);
            player.SetNewbiePeriod();
            player.UpdateCount++;
            player.Owner.BroadcastPacket(new GotoPacket
            {
                ObjectId = player.Id,
                Position = new Position
                {
                    X = player.X,
                    Y = player.Y
                }
            }, null);
            return true;
        }
    }

    internal class TpQuestCommand : Command
    {
        public TpQuestCommand() : base("tpq", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("error...");
                return false;
            }

            if (player.Quest == null)
                return false;

            player.Move(player.Quest.X + 0.5f, player.Quest.Y + 0.5f);
            player.SetNewbiePeriod();
            player.UpdateCount++;
            player.Owner.BroadcastPacket(new GotoPacket
            {
                ObjectId = player.Id,
                Position = new Position
                {
                    X = player.Quest.X,
                    Y = player.Quest.Y
                }
            }, null);
            return true;
        }
    }

    internal static class RankRule
    {
        public static bool TryParse(string text, out int rank)
        {
            return int.TryParse(text, out rank) && (rank == 0 || rank == 6 || rank == 7);
        }
    }

    internal class RankCommand : Command
    {
        public RankCommand() : base("rank", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = (args ?? "").Trim().Split(' ');
            if (data.Length != 2)
            {
                player.SendError("Usage: /rank <player name> <rank 0, 6 or 7>");
                return false;
            }

            if (!player.IsServerHighStaff())
            {
                player.SendError("Unable to find player");
                return false;
            }

            var recipient = player.Manager.FindPlayer(data[0]);
            if (recipient != null)
            {
                int rank;
                if (!RankRule.TryParse(data[1], out rank))
                {
                    player.SendError("Invalid Rank! Use 0, 6 or 7.");
                    return false;
                }
                var acc = recipient.Client.Account;
                player.DatabaseStep(db => db.SetRank(acc.Name, rank), (rows, error) =>
                {
                    if (error != null) { player.SendError("The rank could not be set: the database failed."); return; }
                    acc.Rank = rank;
                    recipient.UpdateCount++;
                    recipient.SendInfo("Your rank is now " + rank + ".");
                    player.SendInfo("Success!");
                });
                return true;
            }
            player.SendError("Unable to find player: " + data[0]);
            return false;
        }
    }

    internal class OfflineRankCommand : Command
    {
        public OfflineRankCommand() : base("offrank", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = (args ?? "").Trim().Split(' ');
            if (data.Length != 2)
            {
                player.SendError("Usage: /offrank <player name> <rank 0, 6 or 7>");
                return false;
            }

            if (!player.IsServerHighStaff())
            {
                player.SendError("Unable to find player");
                return false;
            }

            string name = data[0];
            if (name != "")
            {
                int rank;
                if (!RankRule.TryParse(data[1], out rank))
                {
                    player.SendError("Invalid Rank! Use 0, 6 or 7.");
                    return false;
                }
                player.DatabaseStep(db => db.SetRank(name, rank), (rows, error) =>
                {
                    if (error != null) { player.SendError("The rank could not be set: the database failed."); return; }
                    if (rows <= 0) { player.SendError("Unable to find account: " + name); return; }
                    player.SendInfo("Success!");
                    foreach (Client i in player.Manager.Clients.Values)
                        if (i.Account.Name.EqualsIgnoreCase(name))
                        {
                            i.Account.Rank = rank;
                            if (i.Player != null) i.Player.SendInfo("Your rank is now " + rank + ".");
                        }
                });
                return true;
            }
            player.SendError("Invalid name!");
            return false;
        }
    }

    internal class SetpieceCommand : Command
    {
        public SetpieceCommand() : base("setpiece", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            var piece = (ISetPiece) Activator.CreateInstance(Type.GetType(
                "wServer.realm.setpieces." + args, true, true));
            piece.RenderSetPiece(player.Owner, new IntPoint((int) player.X + 1, (int) player.Y + 1));
            return true;
        }
    }

    internal class DebugCommand : Command
    {
        public DebugCommand() : base("debug", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            player.Owner.EnterWorld(new Locater(player));
            return true;
        }

        private class Locater : Enemy
        {
            private readonly Player player;

            public Locater(Player player) : base(player.Manager, 0x0d5d)
            {
                this.player = player;
                Move(player.X, player.Y);
                ApplyConditionEffect(new ConditionEffect
                {
                    Effect = ConditionEffectIndex.Invincible,
                    DurationMS = -1
                });
            }

            public override void Tick(RealmTime time)
            {
                Move(player.X, player.Y);
                UpdateCount++;
                base.Tick(time);
            }
        }
    }

    internal class AllOnlineCommand : Command
    {
        public AllOnlineCommand() : base("online", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            var sb = new StringBuilder("Users online: \r\n");
            foreach (Client i in player.Manager.Clients.Values)
            {
                if (i.Stage == ProtocalStage.Disconnected || i.Player == null || i.Player.Owner == null) continue;
                sb.AppendFormat("{0}#{1}@{2}\r\n",
                    i.Account.Name,
                    i.Player.Owner.Name,
                    i.Socket.RemoteEndPoint);
            }

            player.SendInfo(sb.ToString());
            return true;
        }
    }

    internal class DespawnAll : Command
    {
        public DespawnAll() : base("despawnAll", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }

            int count = 0;
            foreach (var i in player.Owner.Enemies.Values.Where(_ => _.ObjectDesc?.ObjectId?.ContainsIgnoreCase(args) == true))
            {
                player.Owner.LeaveWorld(i);
                count++;
            }
            player.SendInfo(string.Format("{0} of object '{1}' despawned!", count, args));
            return true;
        }
    }

    internal class KillAllCommand : Command
    {
        public KillAllCommand() : base("killAll", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }

            int count = 0;
            double radius = double.MaxValue;
            int r;
            if (args != null && args.StartsWith("~") && args.IndexOf(' ') > 1 && int.TryParse(args.Substring(1, args.IndexOf(' ') - 1), out r))
            {
                radius = r;
                args = args.Substring(args.IndexOf(' ') + 1);
            }
            bool exact = args != null && args.StartsWith("=");
            string name = exact ? args.Substring(1) : args;
            bool all = string.IsNullOrEmpty(name);
            foreach (var i in player.Owner.Enemies.Values.Where(_ => _.ObjectDesc?.ObjectId != null && _.Dist(player) <= radius && (!all || _.ObjectDesc.Enemy) &&
                (exact ? _.ObjectDesc.ObjectId.Equals(name, StringComparison.OrdinalIgnoreCase) : _.ObjectDesc.ObjectId.ContainsIgnoreCase(name))).ToList())
            {
                i.AdminKill(player, time);
                count++;
            }
            player.SendInfo(string.Format("{0} of enemy '{1}' killed!", count, args));
            return true;
        }
    }

    internal class KickCommand : Command
    {
        public KickCommand() : base("kick", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unable to find player: " + args);
                return false;
            }

            foreach (Client i in player.Manager.Clients.Values.Where(_ => _.Account.Name.EqualsIgnoreCase(args)))
            {
                i.Disconnect("kicked by " + player.Name);
                i.Save();
                player.SendInfo("Player disconnected!");
                return true;
            }
            player.SendError(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

    internal class GetQuestCommand : Command
    {
        public GetQuestCommand() : base("getQuest", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.Quest == null)
            {
                player.SendError("Player does not have a quest!");
                return false;
            }
            player.SendInfo("Quest location: (" + player.Quest.X + ", " + player.Quest.Y + ")");
            return true;
        }
    }

    internal class OryxSayCommand : Command
    {
        public OryxSayCommand() : base("oryxSay", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            player.Manager.Chat.Oryx(player.Owner, args);
            return true;
        }
    }

    internal class AnnounceCommand : Command
    {
        public AnnounceCommand() : base("announce", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            player.Manager.Chat.Announce(args);
            return true;
        }
    }

    internal class SummonCommand : Command
    {
        public SummonCommand() : base("summon", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unable to find player");
                return false;
            }

            var target = player.Manager.Clients.Values.FirstOrDefault(_ => _.Player != null && _.Player.Name.EqualsIgnoreCase(args));

            if (target == null || !target.Player.IsValid())
            {
                player.SendError(string.Format("Unable to find player: {0}", args));
                return false;
            }

            if ((target.Player.Owner == player.Owner) && target != null && target.Player.Owner != null && target.Player != null)
            {
                target.Player.Move(player.X, player.Y);
                target.SendPacket(new GotoPacket
                {
                    ObjectId = target.Player.Id,
                    Position = new Position
                    {
                        X = player.X,
                        Y = player.Y
                    }
                });
                target.Player.UpdateCount++;
                player.SendInfo("Target moved to your position!");
                return true;
            }

            if ((target.Player.Owner != player.Owner) && target != null && target.Player.Owner != null && target.Player != null)
            {
                target.Reconnect(new ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = player.Owner.Id,
                    Name = "Summoned by " + player.Name,
                    Key = Empty<byte>.Array
                });
                player.SendInfo("Target connecting to your world!");
            }
            return true;
        }
    }

    internal class SummonAllCommand : Command
    {
        public SummonAllCommand() : base("summonall", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            foreach (var i in player.Manager.Clients.Values)
            {
                if (i.Player != null && i != null && i.Player.Owner != null && (player.Owner != i.Player.Owner))
                {
                    i.Reconnect(new ReconnectPacket
                    {
                        Host = "",
                        Port = Program.Port,
                        GameId = player.Owner.Id,
                        Name = "Summoned by " + player.Name,
                        Key = Empty<byte>.Array,
                    });
                }
             }
            player.SendInfo("All online players connecting to your world!");
            return true;
        }
    }

    internal class KillPlayerCommand : Command
    {
        public KillPlayerCommand() : base("killPlayer", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unable to find player");
                return false;
            }

            foreach (var i in player.Manager.Clients.Values.Where(_ => _.Account.Name.EqualsIgnoreCase(args)))
            {
                i.Player.HP = 0;
                i.Player.Death("Moderator");
                player.SendInfo("Player killed!");
                return true;
            }
            player.SendError(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

    internal class VanishCommand : Command
    {
        public VanishCommand() : base("vanish", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.isNotVisible)
            {
                player.isNotVisible = true;
                player.Owner.PlayersCollision.Remove(player);
                player.SendInfo("You're now hidden from all players!");
                return true;
            }
            player.isNotVisible = false;

            player.SendInfo("You're now visible to all players!");
            return true;
        }
    }

    internal class SaveCommand : Command
    {
        public SaveCommand() : base("save", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            foreach (Client i in player.Manager.Clients.Values)
                if (i?.Player?.Owner != null)
                i.Save();

            player.SendInfo("Saved all clients!");
            return true;
        }
    }

    internal class RestartCommand : Command
    {
        public RestartCommand() : base("restart", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            var timer = new System.Timers.Timer(10000);
            timer.Elapsed += Program.AutoRestartc;
            
            foreach (Client i in player.Manager.Clients.Values)
            {
                if (i?.Player?.Owner != null)
                {
                    i.Save();
                    i.Player.SendText("-------------------------", args);
                    i.Player.SendText("Server will restart in 10 seconds!", args);
                    i.Player.SendText("-------------------------", args);
                    i.QueueDatabaseOperation(db => db.UnlockAccount(i.Account));
                }
            }
            timer.Start();
            
            return true;
        }
    }

    internal class CleanMRCommand : Command
    {
        public CleanMRCommand() : base("cleanMR", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }

            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced);
            GC.WaitForPendingFinalizers();
            return true;
        }
    }

    internal class PlayerSizeCommand : Command
    {
        public PlayerSizeCommand(): base("size", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }

            if (args.Length < 1)
            {
                player.SendHelp("Use /size <Size>");
                return false;
            }

            var size = player.Size;
            int.TryParse(args, out size);
            player.Size = Math.Min(size, 500);
            player.UpdateCount++;
            player.SendInfo("Success!");

            return true;
        }
    }

    internal class VisitCommand : Command
    {
        public VisitCommand() : base("visit", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            if (args.Length < 1)
            {
                player.SendHelp("Usage: /visit <playername>");
                return false;
            }
            else if (string.Equals(player.Name.ToLower(), args.ToLower()))
            {
                player.SendInfo("You are You.");
                return false;
            }
            foreach (Client i in player.Manager.Clients.Values)
            {
                if (i.Player != null && i != null && i.Player.Owner != null)
                {
                    if (string.Equals(i.Player.Name.ToLower(), args.ToLower()) && (player.Owner == i.Player.Owner))
                    {
                        player.SendInfo("You are already in the same world as this Player.");
                        return false;
                    }
                    if (string.Equals(i.Player.Name.ToLower(), args.ToLower()) && player.Owner != i.Player.Owner)
                    {
                        player.Client.Reconnect(new ReconnectPacket
                        {
                            Host = "",
                            Port = Program.Port,
                            GameId = i.Player.Owner.Id,
                            Key = Empty<byte>.Array,
                            Name = i.Player.Owner.Name,
                        });
                        return true;
                    }
                }
            }
            player.SendError(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

    internal class UptimeCommand : Command
    {
        public UptimeCommand() : base("uptime", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var uptime = DateTime.Now - Program.StartTime;
            var minutes = uptime.TotalMinutes;
            player.SendInfo("Server Uptime: " + uptime.ToString());
            return true;
        }
    }

    internal class DevChatCommand : Command
    {
        public DevChatCommand() : base("d", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            foreach (Client client in player.Manager.Clients.Values)
                if (client.Account.Rank > 5)
                    client.Player.SendText("@[DEV] - " + player.Name + "", args);
            return true;
        }
    }

    internal class StatCommand : Command
    {
        public RealmManager Manager { get; private set; }

        public StatCommand() : base("stats", 6)
        {
        }

        private const string Usage = "Usage: /stats <hp|mp|att|def|spd|vit|wis|dex|lvl|gold|fame|cfame|all> <amount>";

        private static readonly Dictionary<string, string> StatNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "hp", "hp" }, { "health", "hp" }, { "life", "hp" },
            { "mp", "mp" }, { "mana", "mp" }, { "magic", "mp" },
            { "att", "att" }, { "atk", "att" }, { "attack", "att" },
            { "def", "def" }, { "defense", "def" }, { "defence", "def" },
            { "spd", "spd" }, { "speed", "spd" },
            { "vit", "vit" }, { "vitality", "vit" },
            { "wis", "wis" }, { "wisdom", "wis" },
            { "dex", "dex" }, { "dexterity", "dex" },
            { "lvl", "lvl" }, { "level", "lvl" },
            { "gold", "gold" }, { "credits", "gold" },
            { "fame", "fame" }, { "cfame", "cfame" }, { "all", "all" },
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }

            int index = args.Trim().IndexOf(' ');
            int num;
            string stat;
            if (index <= 0 || !int.TryParse(args.Trim().Substring(index).Trim(), out num) || !StatNames.TryGetValue(args.Trim().Substring(0, index), out stat))
            {
                player.SendHelp(Usage);
                return false;
            }

            if (player.Owner.Players.Count != 1 && player.Client.Account.Rank <= 6)
            {
            player.SendHelp("Be alone!");
            return false;
            }
            
            if (player.Client.Account.Rank <= 6 && num >= 100 || num <= 0)
                    {
                    	player.SendError("Has to be smaller then 100 and higher then 0!");
                    	return false;
                    }

            switch (stat)
            {
                case "hp":
                    player.Stats[0] = num;
                    player.UpdateCount++;
                    break;
                case "mp":
                    player.Stats[1] = num;
                    player.UpdateCount++;
                    break;
                case "att":
                    player.Stats[2] = num;
                    player.UpdateCount++;
                    break;
                case "def":
                    player.Stats[3] = num;
                    player.UpdateCount++;
                    break;
                case "spd":
                    player.Stats[4] = num;
                    player.UpdateCount++;
                    break;
                case "vit":
                    player.Stats[5] = num;
                    player.UpdateCount++;
                    break;
                case "wis":
                    player.Stats[6] = num;
                    player.UpdateCount++;
                    break;
                case "dex":
                    player.Stats[7] = num;
                    player.UpdateCount++;
                    break;
                case "lvl":
                    player.Level = num;
                    player.UpdateCount++;
                    break;
                case "gold":
                    player.Credits = num;
                    player.UpdateCount++;
                    break;
                case "cfame":
                    player.Fame = num;
                    player.UpdateCount++;
                    break;
                case "fame":
                    player.CurrentFame = num;
                    player.UpdateCount++;
                    break;
                case "all":
                    player.Stats[2] = num;
                    player.Stats[3] = num;
                    player.Stats[4] = num;
                    player.Stats[5] = num;
                    player.Stats[6] = num;
                    player.Stats[7] = num;
                    player.UpdateCount++;
                    break;
                default:
                    player.SendHelp(Usage);
                    return false;
            }
            player.SaveToCharacter();
            player.SendInfo("Successully updated stat!");
            return true;
        }
    }

    internal class UpdateCommand : Command
    {
        public UpdateCommand() : base("update", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }

            var users = player.Owner.Players.Values.ToList();
            player.DatabaseStep(db => users.Select(u => new KeyValuePair<Player, Account>(u, db.GetAccount(u.AccountId))).ToList(), (read, error) =>
            {
                if (error != null) { player.SendError("The users could not be updated: the database failed."); return; }
                foreach (var pair in read)
                {
                    Player usr = pair.Key;
                    Account x = pair.Value;
                    usr.Name = x.Name;
                    usr.Client.Account.Rank = x.Rank;
                    usr.Client.Account.Tag = x.Tag;
                    usr.Client.Account.Guild.Id = x.Guild.Id;
                    usr.Client.Account.Guild.Fame = x.Guild.Fame;
                    usr.Client.Account.Guild.Rank = x.Guild.Rank;

                    usr.UpdateCount++;
                }
                player.SendInfo("Users Updated.");
            });
            return true;
        }
    }

    internal class TeamCommand : Command
    {
        public TeamCommand() : base("team", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            try
            {
                player.Team = Convert.ToInt32(args);
                player.SendInfo("Updated to team #" + Convert.ToInt32(args));
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    internal class BanCommand : Command
    {
        public BanCommand() : base("ban", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            string name = args;
            
            if (name != "")
            {
                player.DatabaseStep(db =>
                {
                    using (var cmd = db.CreateQuery())
                    {
                        cmd.CommandText = "UPDATE accounts SET banned=1 WHERE name=@name LIMIT 1";
                        cmd.Parameters.AddWithValue("@name", name);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }, (banned, error) =>
                {
                    if (error != null) { player.SendError("The ban failed: the database failed."); return; }
                    if (banned)
                    {
                        player.SendInfo("User was successfully banned");
                        foreach (Client i in player.Manager.Clients.Values)
                        {
                            if (i.Account.Name.EqualsIgnoreCase(name))
                                i.Disconnect("banned by " + player.Name);
                        }
                        return;
                    }
                    player.SendInfo("You can't ban him/her, he/she's cool!");
                });
                return true;
            }
            return false;
        }
    }
    
    internal class UnbanCommand : Command
    {
        public UnbanCommand() : base("unban", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            string name = args;
            
            if (name != "")
            {
                player.DatabaseStep(db =>
                {
                    using (var cmd = db.CreateQuery())
                    {
                        cmd.CommandText = "UPDATE accounts SET banned=0 WHERE name=@name LIMIT 1";
                        cmd.Parameters.AddWithValue("@name", name);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }, (unbanned, error) =>
                {
                    if (error != null) player.SendError("The unban failed: the database failed.");
                    else if (unbanned) player.SendInfo("User was successfully unbanned");
                });
                return true;
            }
            return false;
        }
    }

    internal class MuteCommand : Command
    {
        public MuteCommand() : base ("mute", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            string name = args;

            if (name != "")
            {
                var users = player.Owner.Players.Values.Where(p => p.Name != "$Bledixon$" && p.Name != "Thessal" && p.Name != "Lunar" && p.Name != "Antidote" && p.Name != "Jade" && p.Name != "Quest").ToList();
                player.DatabaseStep(db =>
                {
                    bool muted;
                    using (var cmd = db.CreateQuery())
                    {
                        cmd.CommandText = "UPDATE accounts SET muted=1 WHERE name=@name LIMIT 1";
                        cmd.Parameters.AddWithValue("@name", name);
                        muted = cmd.ExecuteNonQuery() > 0;
                    }
                    return new KeyValuePair<bool, List<KeyValuePair<Player, Account>>>(muted, !muted ? null :
                        users.Select(u => new KeyValuePair<Player, Account>(u, db.GetAccount(u.AccountId))).ToList());
                }, (result, error) =>
                {
                    if (error != null) { player.SendError("The mute failed: the database failed."); return; }
                    if (!result.Key) { player.SendInfo("You can't mute him/her, he/she's cool!"); return; }
                    foreach (var pair in result.Value)
                    {
                        pair.Key.Client.Account.Muted = pair.Value.Muted;
                        pair.Key.UpdateCount++;
                    }
                    player.SendInfo("User was successfully muted");
                });
                return true;
            }
            return false;
        }
    }

    internal class UnmuteCommand : Command
    {
        public UnmuteCommand() : base("unmute", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Unknown error!");
                return false;
            }
            string name = args;

            if (name != "")
            {
                var users = player.Owner.Players.Values.ToList();
                player.DatabaseStep(db =>
                {
                    bool unmuted;
                    using (var cmd = db.CreateQuery())
                    {
                        cmd.CommandText = "UPDATE accounts SET muted=0 WHERE name=@name LIMIT 1";
                        cmd.Parameters.AddWithValue("@name", name);
                        unmuted = cmd.ExecuteNonQuery() > 0;
                    }
                    return new KeyValuePair<bool, List<KeyValuePair<Player, Account>>>(unmuted, !unmuted ? null :
                        users.Select(u => new KeyValuePair<Player, Account>(u, db.GetAccount(u.AccountId))).ToList());
                }, (result, error) =>
                {
                    if (error != null) { player.SendError("The unmute failed: the database failed."); return; }
                    if (!result.Key) return;
                    player.SendInfo("User was successfully unmuted");
                    foreach (var pair in result.Value)
                    {
                        pair.Key.Client.Account.Muted = pair.Value.Muted;
                        pair.Key.UpdateCount++;
                    }
                });
                return true;
            }
            return false;
        }
    }

    internal class CommandCommand : Command
    {
        public CommandCommand() : base("cmd", permLevel: 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerDev())
            {
                player.SendError("Unknown error!");
                return false;
            }
            player.Client.SendPacket(new GetTextInputPacket
            {
                Action = "sendCommand",
                Name = "Type the command"
            });
            return true;
        }
    }
    
    
    class GodCommand : Command
    {
        public GodCommand() : base("god", permLevel: 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerHighStaff())
            {
                player.SendError("Godmode is now enabled");
                return false;
            }
            if (player.HasConditionEffect(ConditionEffects.Invincible))
            {
                player.ApplyConditionEffect(new ConditionEffect()
                {
                    Effect = ConditionEffectIndex.Invincible,
                    DurationMS = 0,
                });
            	player.SendInfo("Godmode is now disabled");
                return false;
            }
            else
            {
                player.ApplyConditionEffect(new ConditionEffect()
                {
                    Effect = ConditionEffectIndex.Invincible,
                    DurationMS = -1
                });
                player.SendInfo("Godmode is now enabled");
            }
            return true;
        }
    }
    
    internal class ClearInv : Command
    {
        public ClearInv() :base("clear", 6)
        {
        }
        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.IsServerEligible())
            {
                player.SendError("Unknown error!");
                return false;
            }

            for (int i = 4; i < player.Inventory.Length; i++)
            {
                player.Inventory[i] = null;
                player.Inventory.Data[i] = null;
            }
            player.UpdateCount++;
            player.SendInfo("Player Inventory Cleared!");
            return true;
        }
    }

    internal class WalkCheckCommand : Command
    {
        public WalkCheckCommand() : base("walkcheck", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendInfo("Walk: " + player.WalkSummary);
            return true;
        }
    }

    internal class SummonHpCommand : Command
    {
        public SummonHpCommand() : base("summonhp", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int hp;
            if (!int.TryParse((args ?? "").Trim(), out hp) || hp < 1)
            {
                player.SendError("Usage: /summonhp <hp>");
                return false;
            }
            player.SendInfo(player.SetSummonHealth(hp) + " summons set to " + hp + " HP");
            return true;
        }
    }

    internal class PstatCommand : Command
    {
        public PstatCommand() : base("pstat", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = args.Split(' ');
            if (data.Length != 3)
            {
                player.SendError("Usage: /pstat <player name> <stat> <num>");
                return false;
            }

            if (!player.IsServerHighStaff())
            {
                player.SendError("Unable to find player");
                return false;
            }

            int num;
            if (!int.TryParse(data[2], out num) && data[1] != "tag")
            {
                player.SendError("Usage: /pstat <player name> <stat> <num>");
                return false;
            }
            string stat = data[1];
            var recipient = player.Manager.FindPlayer(data[0]);
            if (recipient != null)
            {
                if (stat != "tag" && stat != "gold" && stat != "fame")
                {
                    player.SendError("Currently avaiable: tag, gold, fame");
                    return false;
                }
                var acc = recipient.Client.Account;
                player.DatabaseStep(db =>
                {
                    switch (stat)
                    {
                        case "tag": db.UpdateTag(acc, data[2]); break;
                        case "gold": db.UpdateCredit(acc, num); break;
                        default: db.UpdateFame(acc, num); break;
                    }
                    return true;
                }, (ok, error) =>
                {
                    if (error != null) { player.SendError("The change failed: the database failed."); return; }
                    recipient.UpdateCount++;
                    recipient.SendInfo(player.Name + " changed your " + stat + " to: " + data[2]);
                    player.SendInfo("Success!");
                });
                return true;
            }
            player.SendError("Unable to find player: " + data[0]);
            return false;
        }
    }

    internal class RealmEventCommand : Command
    {
        public RealmEventCommand() : base("realmevent", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as worlds.GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string noGround;
            string where = oryx.SpawnRandomEvent(string.IsNullOrWhiteSpace(args) ? null : args.Trim(), out noGround);
            if (where == null)
            {
                player.SendError(noGround != null ? "No Encounter came: " + noGround + "." :
                    "No Encounter came (an unknown name, one of its kind alive, or its limit reached).");
                return false;
            }
            player.SendInfo("Event spawned: " + where);
            return true;
        }
    }

    internal class BiomesCommand : Command
    {
        public BiomesCommand() : base("biomes", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as worlds.GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            foreach (string line in oryx.Densities(args.Trim() == "who")) player.SendInfo(line);
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
