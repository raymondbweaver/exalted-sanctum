using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public enum Journey
        {
            EnterRealm = 1, DefeatSomeEnemies = 3, CompleteDungeon = 4, CompleteMission = 5, EnterVault = 6, PutItemInVault = 7,
            CompleteTinkererQuest = 10, EnterPetYard = 20, HatchPetEgg = 21, FeedPet = 22, OpenEnchanter = 30, OpenForge = 40, UseBeacon = 43
        }

        private static readonly Dictionary<Journey, string> JourneyText = new Dictionary<Journey, string>
        {
            { Journey.EnterRealm, "Enter the <color=#ff8800>Realm</color>" },
            { Journey.DefeatSomeEnemies, "Defeat some <color=#ff8800>Realm Enemies</color>" },
            { Journey.CompleteDungeon, "Complete any <color=#ff8800>Dungeon</color>" },
            { Journey.CompleteMission, "Complete and claim a <color=#ff8800>Mission</color>" },
            { Journey.EnterVault, "Enter the <color=#ff8800>Vault</color>" },
            { Journey.PutItemInVault, "Save any item in the <color=#ff8800>Vault Chest</color>" },
            { Journey.CompleteTinkererQuest, "Complete a <color=#ff8800>Daily Quest</color> for the <color=#ff8800>Tinkerer</color>" },
            { Journey.EnterPetYard, "Enter your <color=#ff8800>Pet Yard</color>" },
            { Journey.HatchPetEgg, "Hatch an egg in the <color=#ff8800>Pet Yard</color>" },
            { Journey.FeedPet, "Feed any <color=#ff8800>Pet</color>" },
            { Journey.OpenEnchanter, "Go to the <color=#ff8800>Enchanter</color> in the Vault" },
            { Journey.OpenForge, "Go to the <color=#ff8800>Blacksmith</color> in the Vault" },
            { Journey.UseBeacon, "Teleport to Beach Realm <color=#ff8800>Beacon</color>" },
        };

        internal sealed class JourneyState
        {
            private static readonly Dictionary<Journey, Journey[]> Next = new Dictionary<Journey, Journey[]>
            {
                { Journey.EnterRealm, new[] { Journey.DefeatSomeEnemies, Journey.CompleteDungeon } },
                { Journey.DefeatSomeEnemies, new[] { Journey.CompleteMission, Journey.UseBeacon } },
                { Journey.EnterVault, new[] { Journey.PutItemInVault } },
                { Journey.EnterPetYard, new[] { Journey.HatchPetEgg } },
                { Journey.HatchPetEgg, new[] { Journey.FeedPet } },
            };
            public const int EnemiesWanted = 20;
            private const int Explained = 1, InRealm = 3, Returned = 4;

            public readonly List<Journey> Active = new List<Journey>();
            private readonly Dictionary<Journey, int> counts = new Dictionary<Journey, int>();
            private readonly HashSet<Journey> done = new HashSet<Journey>();
            private int phase = Explained;

            public JourneyState() { Add(Journey.EnterRealm); }

            public bool Done(Journey j) { return done.Contains(j); }

            private bool Add(Journey j)
            {
                if (done.Contains(j) || Active.Contains(j)) return false;
                Active.Add(j);
                return true;
            }

            public bool Did(Journey j)
            {
                if (!Active.Contains(j)) return false;
                int n;
                counts.TryGetValue(j, out n);
                counts[j] = ++n;
                if (n < (j == Journey.DefeatSomeEnemies ? EnemiesWanted : 1)) return true;
                Active.Remove(j); counts.Remove(j); done.Add(j);
                Journey[] next;
                if (Next.TryGetValue(j, out next)) foreach (var f in next) Add(f);
                return true;
            }

            public bool Entered(bool realm, bool nexus, bool vault, bool petYard)
            {
                if (realm)
                {
                    bool was = Did(Journey.EnterRealm);
                    if (phase >= InRealm) return was;
                    phase = InRealm;
                    return true;
                }
                if (nexus && phase == InRealm)
                {
                    phase = Returned;
                    Add(Journey.EnterVault); Add(Journey.CompleteTinkererQuest);
                    return true;
                }
                return (vault && Did(Journey.EnterVault)) || (petYard && Did(Journey.EnterPetYard));
            }

            public bool Level(int claimed)
            {
                bool changed = claimed >= AccountLevels.PetYard && Add(Journey.EnterPetYard);
                if (claimed >= AccountLevels.Enchanter && Add(Journey.OpenEnchanter)) changed = true;
                if (claimed >= AccountLevels.Forge && Add(Journey.OpenForge)) changed = true;
                return changed;
            }

            public string Save()
            {
                var active = new List<string>();
                foreach (var j in Active) { int n; counts.TryGetValue(j, out n); active.Add((int)j + ":" + n); }
                var over = new List<string>();
                foreach (var j in done) over.Add(((int)j).ToString());
                return phase + "|" + string.Join(",", active.ToArray()) + "|" + string.Join(",", over.ToArray());
            }

            public static JourneyState Load(string saved)
            {
                var s = new JourneyState();
                var parts = (saved ?? "").Split('|');
                int n;
                if (parts.Length != 3 || !int.TryParse(parts[0], out n)) return s;
                s.phase = n;
                s.Active.Clear();
                foreach (var d in parts[2].Split(',')) if (int.TryParse(d, out n) && JourneyText.ContainsKey((Journey)n)) s.done.Add((Journey)n);
                foreach (var a in parts[1].Split(','))
                {
                    var pair = a.Split(':');
                    int count;
                    if (pair.Length != 2 || !int.TryParse(pair[0], out n) || !int.TryParse(pair[1], out count) || !JourneyText.ContainsKey((Journey)n)) continue;
                    if (s.Add((Journey)n) && count > 0) s.counts[(Journey)n] = count;
                }
                return s;
            }
        }

        public const string LevelStepLine = "Reach <color=#A862F4>Level 20</color> and become stronger.";
        private const int JourneyRows = 5;

        private static int journeyAccount = -1, journeyLevel = -1;
        private static JourneyState journeyNow;
        private static int vaultSeenId = -1, vaultSeenCount = -1;
        private bool journeyClosed;
        private readonly List<string> journeyLines = new List<string>();

        private static string JourneyKey(int account) { return "TutJourneySave." + account; }

        private static void JourneyFor(int account, int claimed)
        {
            if (account != journeyAccount)
            {
                journeyAccount = account; journeyLevel = -1; vaultSeenId = -1;
                journeyNow = account < 0 ? null : JourneyState.Load(PlayerPrefs.GetString(JourneyKey(account), ""));
                if (journeyNow != null) journeyWorldSeen = null;
            }
            if (journeyNow == null) return;
            if (claimed != journeyLevel) { journeyLevel = claimed; if (journeyNow.Level(claimed)) JourneyKeep(); }
        }

        private static string journeyWorldSeen;

        private static void JourneyWorld(string mapName)
        {
            if (journeyNow == null || mapName == null || mapName == journeyWorldSeen) return;
            journeyWorldSeen = mapName;
            if (journeyNow.Entered(IsRealm(mapName), mapName == "Nexus", mapName == "Vault", mapName.StartsWith("Pet Yard"))) JourneyKeep();
        }

        private static void JourneyKeep()
        {
            PlayerPrefs.SetString(JourneyKey(journeyAccount), journeyNow.Save());
            PlayerPrefs.Save();
        }

        public static void JourneyDone(Journey j) { if (journeyNow != null && journeyNow.Did(j)) JourneyKeep(); }

        public static void JourneyEnemyDied() { JourneyDone(Journey.DefeatSomeEnemies); }

        public static void JourneyReset(int account)
        {
            PlayerPrefs.DeleteKey(JourneyKey(account));
            if (account == journeyAccount) journeyAccount = -1;
        }

        public static void JourneySaw(ServerPacket p)
        {
            var qr = p as QuestRedeemResponsePacket;
            if (qr != null && qr.Ok) { JourneyDone(Journey.CompleteTinkererQuest); return; }
            var mr = p as ClaimMissionResultPacket;
            if (mr != null && mr.Success) { JourneyDone(Journey.CompleteMission); return; }
            if (p is MapInfoPacket) { journeyWorldSeen = null; return; }
            if (p is HatchPetPacket) { JourneyDone(Journey.HatchPetEgg); return; }
            var fed = p as PetUpgradeResultPacket;
            if (fed != null && fed.Success && fed.PetTransType == PetRules.Feed) { JourneyDone(Journey.FeedPet); return; }
            var tn = p as TypedNotificationPacket;
            if (tn != null && tn.Type == NoticeType.Victory) { JourneyDone(Journey.CompleteDungeon); return; }
            var vc = p as VaultContentPacket;
            if (vc == null) return;
            int n = 0;
            if (vc.Items != null) foreach (var i in vc.Items) if (i >= 0) n++;
            if (vc.ObjectId == vaultSeenId && n > vaultSeenCount) JourneyDone(Journey.PutItemInVault);
            vaultSeenId = vc.ObjectId; vaultSeenCount = n;
        }

        private List<string> JourneyLines(int level)
        {
            journeyLines.Clear();
            if (level > 0 && level < 20) journeyLines.Add(LevelStepLine);
            if (journeyNow != null)
                foreach (var j in journeyNow.Active)
                    if (journeyLines.Count < JourneyRows) journeyLines.Add(JourneyText[j]);
            return journeyLines;
        }

        private bool HasJourney(WorldObject me, string mapName, int level)
        {
            if (me != null) { JourneyFor(Stat(me, StatsType.AccountId), Stat(me, StatsType.AccountLevel)); JourneyWorld(mapName); }
            return JourneyLines(level).Count > 0;
        }

        private float DrawJourney(float y, int level, Vector2 vm)
        {
            var lines = journeyLines;
            HudArt.Sliced(new Rect(4f, y, 220f, 2f), "tooltip_separateLine", new Color32(0x7B, 0x7C, 0x7D, 255));
            var button = new Rect(-2f, y + 1.4f, 28f, 28f);
            var arrowArt = HudArt.Texture("quests_arrow_bordered");
            if (arrowArt != null) GuiBatch.DrawTextureWithTexCoords(new Rect(button.center.x - 18f, button.center.y - 18f, 36, 36), arrowArt, journeyClosed ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 1f, -1f, -1f));
            HudArt.Text(new Rect(26.1f, y + 5.4f, 195.1f, 24f), "Your Journey", 20f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            if (button.Contains(vm) && Event.current.type == EventType.MouseDown && Event.current.button == 0) { journeyClosed = !journeyClosed; Event.current.Use(); }
            if (journeyClosed) return y + 31.8f;
            float row = y + 31.8f;
            foreach (var line in lines)
            {
                HudArt.Sliced(new Rect(10f, row - 1f, 18f, 18f), "quests_checkbox");
                HudArt.Text(new Rect(34f, row - 2.5f, 300f, 21f), line, 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
                row += 24f;
            }
            return row - 6f;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
