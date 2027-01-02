using System.Linq;
using log4net;
using System;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public class ChatManager
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (ChatManager));

        private readonly RealmManager manager;

        private static readonly System.Text.RegularExpressions.Regex SpriteTag = new System.Text.RegularExpressions.Regex(@"<sprite name=([^>]*)>", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
        public const int MinEmoteIntervalMs = 1000;
        private readonly System.Collections.Generic.Dictionary<int, long> lastEmote = new System.Collections.Generic.Dictionary<int, long>();

        public bool EmoteAllowed(Player src, string text)
        {
            if (text.IndexOf("<sprite", StringComparison.OrdinalIgnoreCase) < 0) return true;
            var tags = SpriteTag.Matches(text);
            if (tags.Count == 0 || tags.Count > 8 || SpriteTag.Replace(text, "").IndexOf("<sprite", StringComparison.OrdinalIgnoreCase) >= 0)
            { src.SendError("Not an emote."); return false; }
            foreach (System.Text.RegularExpressions.Match t in tags)
            {
                ushort type; string name = t.Groups[1].Value;
                XmlData data = manager.GameData;
                System.Xml.Linq.XElement el;
                if (!data.IdToObjectType.TryGetValue(name, out type) || !data.ObjectTypeToElement.TryGetValue(type, out el) || (string)el.Element("Class") != "Emote")
                { src.SendError("Not an emote."); return false; }
                if (!src.OwnsEmote(type, el)) { src.SendError("You have not unlocked the " + Player.EmoteName(el) + " emote."); return false; }
            }
            int wait = EmoteWaitMs(src);
            if (wait > 0) { src.SendError(Player.EmoteCooldownText(wait)); return false; }
            return true;
        }

        public int EmoteWaitMs(Player src)
        {
            long now = Environment.TickCount64;
            lock (lastEmote)
            {
                long last;
                if (lastEmote.TryGetValue(src.AccountId, out last) && now - last < MinEmoteIntervalMs) return (int)(MinEmoteIntervalMs - (now - last));
                lastEmote[src.AccountId] = now;
            }
            return 0;
        }

        public ChatManager(RealmManager manager)
        {
            this.manager = manager;
        }

        public const float ChatRadius = 15f;

        public void Say(Player src, string text)
        {
            if (src.Client.Account.Muted) return;
            if (!EmoteAllowed(src, text)) return;
            string tag = "";
            if (src.Client.Account.Tag != "")
                tag = "[" + src.Client.Account.Tag + "] ";
            var line = new TextPacket
            {
                Name = (src.Client.Account.Rank > 6 ? "!" : (src.Client.Account.Rank >= 6 && src.Client.Account.Rank < 7) ? "@" : "") + tag + src.Name,
                ObjectId = src.Id,
                Stars = src.Stars,
                BubbleTime = 10,
                Recipient = "",
                Text = text.ToSafeText(),
                CleanText = WordFilter.Mask(text.ToSafeText(), manager.GameData.FilterList)
            };
            bool near = src.Owner is wServer.realm.worlds.Nexus;
            foreach (var p in src.Owner.Players.Values)
                if (p == src || !near || p.DistSqr(src) <= ChatRadius * ChatRadius)
                    p.Client.SendPacket(line);
            log.InfoFormat("[{0}({1})] <{2}> {3}", src.Owner.Name, src.Owner.Id, src.Name, text);
        }

        public void SayGuild(Player src, string text)
        {
            if (src.Client.Account.Muted) return;
            foreach (Client i in src.Manager.Clients.Values.Where(i => i.Player != null).Where(i => String.Equals(src.Guild, i.Player.Guild)))
            {
                i.SendPacket(new TextPacket()
                {
                    Name = src.ResolveGuildChatName(),
                    ObjectId = src.Id,
                    Stars = src.Stars,
                    BubbleTime = 10,
                    Recipient = "*Guild*",
                    Text = text.ToSafeText(),
                    CleanText = WordFilter.Mask(text.ToSafeText(), manager.GameData.FilterList)
                });
            }
        }

        public void SayParty(Player src, string text)
        {
            if (src.Client.Account.Muted) return;
            src.Party.SendPacket(new TextPacket()
            {
                Name = src.Name,
                ObjectId = src.Id,
                Stars = src.Stars,
                BubbleTime = 10,
                Recipient = "*Party*",
                Text = text.ToSafeText(),
                CleanText = WordFilter.Mask(text.ToSafeText(), manager.GameData.FilterList)
            }, null);
        }

        public void Announce(string text)
        {
            foreach (Client i in manager.Clients.Values)
                i.SendPacket(new TextPacket
                {
                    BubbleTime = 0,
                    Stars = -1,
                    Name = "@ANNOUNCEMENT",
                    Text = text.ToSafeText()
                });
            log.InfoFormat("<ANNOUNCEMENT> {0}", text);
        }

        public void Oryx(World world, string text)
        {
            world.BroadcastPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "#Oryx the Mad God",
                Text = text.ToSafeText()
            }, null);
            log.InfoFormat("[{0}({1})] <Oryx the Mad God> {2}", world.Name, world.Id, text);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
