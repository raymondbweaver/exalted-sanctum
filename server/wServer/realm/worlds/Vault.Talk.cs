using wServer.networking.svrPackets;

namespace wServer.realm.worlds
{
    public partial class Vault
    {
        private const int SmithEveryMs = 120000, EnchanterAfterMs = 5700;
        private const float EnchanterRange = 10;
        private const byte SmithBubble = 5, EnchanterBubble = 10;

        private static readonly string[] SmithLines =
        {
            "Ain't no one better with the hammah than me!",
            "Dat junk's has to be put towards some good use, pal!",
            "Toss that junk to the fire, lad. You youngins' need muh skills!",
        };

        private static readonly string[] EnchanterLines =
        {
            "Good day, adventurer.",
            "Greetings, hero. If you seek the powers of enchantment, I am at your service.",
            "Hmm...",
            "Did you get any Artifacts from your journeys? Bring them to me, please.",
            "Hello again, traveler. Did you find any enchanted trinkets in the Realm?",
            "The Primal spirits are... discordant today. I shall try to focus their energies for you.",
        };

        private bool talkFound, enchanterSpoke;
        private int smithId = -1, enchanterId = -1;
        private float smithX, smithY, enchanterX, enchanterY;
        private int visitMs, smithLeft = SmithEveryMs;

        private void TickTalk(RealmTime time)
        {
            if (Players.Count == 0) return;
            if (!talkFound) FindTalkers();
            visitMs += time.thisTickTimes;
            if (smithId >= 0 && (smithLeft -= time.thisTickTimes) <= 0)
            {
                smithLeft += SmithEveryMs;
                Talk(smithId, "The Blacksmith", SmithBubble, smithX, smithY, SmithLines[logic.Behavior.Random.Next(SmithLines.Length)]);
            }
            if (enchanterId >= 0 && !enchanterSpoke && visitMs >= EnchanterAfterMs)
                foreach (var p in Players.Values)
                {
                    float dx = p.X - enchanterX, dy = p.Y - enchanterY;
                    if (dx * dx + dy * dy > EnchanterRange * EnchanterRange) continue;
                    enchanterSpoke = true;
                    Talk(enchanterId, "The Enchanter", EnchanterBubble, enchanterX, enchanterY, EnchanterLines[logic.Behavior.Random.Next(EnchanterLines.Length)]);
                    break;
                }
        }

        private void FindTalkers()
        {
            talkFound = true;
            for (int x = 0; x < Map.Width; x++)
                for (int y = 0; y < Map.Height; y++)
                {
                    var tile = Map[x, y];
                    if (tile.ObjType == 0) continue;
                    db.ObjectDesc desc;
                    if (!Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc)) continue;
                    if (desc.ObjectId == entities.Player.ForgeObject) { smithId = tile.ObjId; smithX = x + 0.5f; smithY = y + 0.5f; }
                    else if (desc.ObjectId == entities.Player.EnchanterObject) { enchanterId = tile.ObjId; enchanterX = x + 0.5f; enchanterY = y + 0.5f; }
                }
            foreach (var o in StaticObjects.Values)
            {
                if (o.ObjectDesc == null) continue;
                if (smithId < 0 && o.ObjectDesc.ObjectId == entities.Player.ForgeObject) { smithId = o.Id; smithX = o.X; smithY = o.Y; }
                else if (enchanterId < 0 && o.ObjectDesc.ObjectId == entities.Player.EnchanterObject) { enchanterId = o.Id; enchanterX = o.X; enchanterY = o.Y; }
            }
        }

        private void Talk(int id, string name, byte bubble, float x, float y, string text)
        {
            var packet = new TextPacket { Name = "#" + name, ObjectId = id, Stars = -1, BubbleTime = bubble, Recipient = "", Text = text, CleanText = "" };
            foreach (var p in Players.Values)
            {
                float dx = p.X - x, dy = p.Y - y;
                if (p.Client != null && dx * dx + dy * dy <= SightRadius * SightRadius) p.Client.SendPacket(packet);
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
