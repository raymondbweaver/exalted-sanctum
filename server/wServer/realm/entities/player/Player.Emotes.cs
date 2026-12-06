using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using db;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private HashSet<int> ownedEmotes = new HashSet<int>();
        private int[] emotePresets;
        private int emoteActive, emoteVictory;

        private void LoadOwnedEmotes(PlayerPreload pre)
        {
            if (pre.OwnedEmotes != null) ownedEmotes = pre.OwnedEmotes;
            ParseEmotePresets(pre.EmotePresets);
        }

        public bool OwnsEmote(ushort type, XElement el)
        {
            return el.Element("SecretEmote") == null || ownedEmotes.Contains(type);
        }

        internal void EmotesUnlocked(HashSet<int> owned, IEnumerable<string> added)
        {
            ownedEmotes = owned;
            SendOwnedEmotes();
            foreach (var name in added) SendInfo("You unlocked a new emote: " + name);
        }

        private void SendOwnedEmotes()
        {
            client.SendPacket(new OwnedEmotesPacket
            {
                Types = ownedEmotes.OrderBy(t => t).ToArray(),
                HasPresets = emotePresets != null,
                Active = emoteActive,
                Victory = emoteVictory,
                Presets = emotePresets
            });
        }

        private XElement EmoteElement(int type)
        {
            XElement el;
            return type > 0 && type <= ushort.MaxValue && Manager.GameData.ObjectTypeToElement.TryGetValue((ushort)type, out el)
                && (string)el.Element("Class") == "Emote" ? el : null;
        }

        internal static string EmoteName(XElement el)
        {
            var n = (string)el.Element("DisplayId") ?? (string)el.Attribute("id");
            return n.EndsWith(" (emote)") ? n.Substring(0, n.Length - 8) : n;
        }

        internal void EmoteRequest(EmoteRequestPacket p)
        {
            if (p.Kind == EmoteRequestPacket.Save) { SaveEmotePresets(p); return; }
            if (p.Kind == EmoteRequestPacket.Buy) { BuyEmote(p.Type); return; }
            var el = EmoteElement(p.Type);
            if (el == null) { SendError("Not an emote."); return; }
            if (!OwnsEmote((ushort)p.Type, el)) { SendError("You have not unlocked the " + EmoteName(el) + " emote."); return; }
            int wait = Manager.Chat.EmoteWaitMs(this);
            if (wait > 0) { SendError(EmoteCooldownText(wait)); return; }
            Owner.BroadcastPacket(new EmoteShowPacket { ObjectId = Id, Type = p.Type }, null);
        }

        private void BuyEmote(int type)
        {
            var el = EmoteElement(type);
            if (el == null) { SendError("Not an emote."); SendOwnedEmotes(); return; }
            if (OwnsEmote((ushort)type, el)) { SendError("You already own the " + EmoteName(el) + " emote."); SendOwnedEmotes(); return; }
            int price = Manager.GameData.EmotePrices.Gold(type);
            if (price <= 0) { SendError("This emote is not currently purchasable."); SendOwnedEmotes(); return; }
            if (!AtWardrobe) { SendError("You can only buy emotes at the Wardrobe."); SendOwnedEmotes(); return; }
            int accId = AccountId;
            ShopSpend(false, price, db => db.AddOwnedEmotes(accId, new[] { type }), (left, owned, error) =>
            {
                if (Owner == null) return;
                if (error != null) { SendError("The emote could not be bought, try again."); SendOwnedEmotes(); return; }
                if (left < 0) { SendError("You do not have enough Gold."); SendOwnedEmotes(); return; }
                EmotesUnlocked(owned, new[] { EmoteName(el) });
            });
        }

        private bool UseEmoteItem(Item item, ItemData data, int slot)
        {
            var el = EmoteElement(item.ObjectType);
            if (el == null) { SendError("This item unlocks no emote."); return false; }
            if (OwnsEmote(item.ObjectType, el)) { SendError("You already own the " + EmoteName(el) + " emote."); return false; }
            int accId = AccountId, type = item.ObjectType;
            DatabaseStep(db => db.AddOwnedEmotes(accId, new[] { type }), (owned, error) =>
            {
                if (error != null || !owned.Contains(type)) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The emote could not be unlocked, try again."); return; }
                if (Owner == null) return;
                EmotesUnlocked(owned, new[] { EmoteName(el) });
            });
            return true;
        }

        internal static string EmoteCooldownText(int waitMs)
        {
            return string.Format("You cannot do that again for {0} seconds", (waitMs / 1000.0).ToString("0.##", CultureInfo.InvariantCulture));
        }

        private void SaveEmotePresets(EmoteRequestPacket p)
        {
            var cells = p.Presets;
            if (cells == null || cells.Length != EmoteShowPacket.PresetCells || p.Active < 0 || p.Active >= 8) { SendOwnedEmotes(); return; }
            foreach (int t in cells.Concat(new[] { p.Victory }))
            {
                if (t == 0) continue;
                var el = EmoteElement(t);
                if (el == null) { SendError("Not an emote."); SendOwnedEmotes(); return; }
                if (!OwnsEmote((ushort)t, el)) { SendError("You have not unlocked the " + EmoteName(el) + " emote."); SendOwnedEmotes(); return; }
            }
            emotePresets = (int[])cells.Clone();
            emoteActive = p.Active;
            emoteVictory = p.Victory;
            int accId = AccountId;
            string text = emoteActive + ";" + emoteVictory + ";" + string.Join(",", emotePresets);
            client.QueueDatabaseOperation(db => db.WriteEmotePresets(accId, text));
        }

        private void ParseEmotePresets(string text)
        {
            emotePresets = null;
            var parts = (text ?? "").Split(';');
            if (parts.Length != 3) return;
            var cells = parts[2].Split(',');
            if (cells.Length != EmoteShowPacket.PresetCells) return;
            var list = new int[cells.Length];
            for (int i = 0; i < cells.Length; i++) int.TryParse(cells[i], out list[i]);
            int.TryParse(parts[0], out emoteActive);
            int.TryParse(parts[1], out emoteVictory);
            if (emoteActive < 0 || emoteActive >= 8) emoteActive = 0;
            emotePresets = list;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
