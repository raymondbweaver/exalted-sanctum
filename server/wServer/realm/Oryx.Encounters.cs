using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.setpieces;
using wServer.realm.terrain;

namespace wServer.realm
{
    internal partial class Oryx
    {
        private static IEnumerable<Encounter> MoreEncounters()
        {
            yield return new Encounter { Name = "The Lich King", SetPiece = WithGround("The Lich King"), Biome = WmapTerrain.RealmDeadChurch };
            yield return new Encounter { Name = "Well of Souls", SetPiece = WithGround("Well of Souls"), Biome = WmapTerrain.RealmDeadChurch };
            yield return Boss("Crab Sovereign", WmapTerrain.RealmShipwreckCove);
            yield return Boss("Eye of the Storm", WmapTerrain.RealmShipwreckCove);
            yield return new Encounter { Name = "Possessed Pumpkin", SetPiece = WithGround("Possessed Pumpkin"), Biome = WmapTerrain.RealmHauntedHallows };
            yield return new Encounter { Name = "Artificial Slop", SetPiece = WithGround("Artificial Slop"), Biome = WmapTerrain.RealmHauntedHallows };
            yield return Boss("Astral Rift", WmapTerrain.RealmSpriteForest);
            yield return Boss("Stygian Mirror", WmapTerrain.RealmRisenHell);
            yield return Boss("Cold Soul", WmapTerrain.RealmRisenHell);
            yield return Boss("Big Barnacle", WmapTerrain.RealmCoralReefs);
            yield return Boss("World's Oyster", WmapTerrain.RealmCoralReefs);
            yield return new Encounter { Name = "Goblin Patriarch", SetPiece = WithGround("Goblin Patriarch"), Biome = WmapTerrain.RealmAbandonedCity };
            yield return new Encounter { Name = "Bilgewater's Galleon", SetPiece = WithGround("Bilgewater's Galleon"), Biome = WmapTerrain.RealmShipwreckCove, MaxPerRealm = 1 };
            Encounter beer = new Encounter { Name = "New Beer God", SetPiece = WithGround("New Beer God"), Biome = WmapTerrain.RealmShipwreckCove, MaxPerRealm = 2 };
            yield return beer;
            yield return new Encounter { Name = "New Beer God", SetPiece = WithGround("New Beer God"), Biome = WmapTerrain.RealmRunicTundra, MaxPerRealm = 2 }.CountWith(beer);
            yield return new Encounter { Name = "Sentient Monolith", SetPiece = WithGround("Sentient Monolith"), Biome = WmapTerrain.RealmRunicTundra, MaxPerRealm = 1 };
            yield return Boss("Aerial Warship", WmapTerrain.RealmRunicTundra);
            yield return Boss("Ravenous Rot", WmapTerrain.RealmSanguineForest);
            yield return Boss("Skeletal Centipede", WmapTerrain.RealmSanguineForest);
            yield return Boss("Corrupted Bramblethorn", WmapTerrain.RealmFloralEscape);
            yield return Boss("Ancient Kaiju", WmapTerrain.RealmCarboniferous);
            yield return new Encounter { Name = "Flying Behemoth", SetPiece = WithGround("Flying Behemoth"), Biome = WmapTerrain.RealmCarboniferous, MaxPerRealm = 1,
                AliveWith = new[] { "Flying Behemoth Egg" } };

            yield return new Encounter { Name = "New Temple Encounter", SetPiece = WithGround("New Temple Encounter"), Biome = WmapTerrain.RealmAbandonedCity, MaxPerRealm = 2 };
            yield return new Encounter { Name = "New LOD Rock Dragon Head", SetPiece = WithGround("New LOD Rock Dragon Head"), Biome = WmapTerrain.RealmAbandonedCity, MaxPerRealm = 1 };
            yield return new Encounter { Name = "New Hermit God", SetPiece = WithGround("New Hermit God"), Biome = WmapTerrain.RealmCoralReefs, MaxPerRealm = 2 };
            yield return new Encounter { Name = "New shtrs Defense System", SetPiece = WithGround("New shtrs Defense System"), Biome = WmapTerrain.RealmSanguineForest, MaxPerRealm = 1 };
            foreach (var e in OnceIn("New LH Lost Sentry", WmapTerrain.RealmSanguineForest, WmapTerrain.RealmRunicTundra)) yield return e;
            var shrine = new Encounter { Name = "New MV Event Shrine", SetPiece = WithGround("New MV Event Shrine"), Biome = WmapTerrain.RealmFloralEscape, MaxPerRealm = 1 };
            yield return shrine;
            yield return new Encounter { Name = "New MV Event Shrine", SetPiece = WithGround("New MV Event Shrine"), Biome = WmapTerrain.RealmCarboniferous, MaxPerRealm = 1 }.CountWith(shrine);
            foreach (var e in OnceIn("New GC Encounter Gauntlet Controller", WmapTerrain.RealmCarboniferous, WmapTerrain.RealmRunicTundra)) yield return e;
            foreach (var e in OnceIn("New EH Event Hive Summoner", WmapTerrain.RealmFloralEscape, WmapTerrain.RealmSanguineForest)) yield return e;
            yield return new Encounter { Name = "New Beach Bum", SetPiece = new EncounterSetPiece("New Beach Bum"), Biome = WmapTerrain.RealmCoralReefs, MaxPerRealm = 1, Weight = 0.005 };
            yield return new Encounter { Name = "AI Alien UFO", SetPiece = new EncounterSetPiece("AI Alien UFO"), Biome = WmapTerrain.RealmAbandonedCity, MaxPerRealm = 1, EventOnly = true };
            yield return new Encounter { Name = "True Commander Calbrik", SetPiece = new EncounterSetPiece("True Commander Calbrik"), Biome = WmapTerrain.RealmRunicTundra, MaxPerRealm = 1, EventOnly = true };
        }

        private static IEnumerable<Encounter> OnceIn(string name, WmapTerrain first, WmapTerrain second)
        {
            Encounter a = Boss(name, first, 1);
            yield return a;
            yield return Boss(name, second, 1).CountWith(a);
        }

        private static Encounter Boss(string name, WmapTerrain biome, int maxPerRealm = 0)
        {
            return new Encounter { Name = name, SetPiece = new EncounterSetPiece(name), Biome = biome, MaxPerRealm = maxPerRealm };
        }

        private static Tuple<string, TauntData>[] allTaunts;

        private static Tuple<string, TauntData>[] AllTaunts
        {
            get { return allTaunts ?? (allTaunts = criticalEnemies.Concat(moreTaunts).Concat(guardianTaunts).Concat(winterTaunts).ToArray()); }
        }

        private static readonly Tuple<string, TauntData>[] guardianTaunts =
        {
            Guards("Abandoned City"),
            Guards("Carboniferous"),
            Guards("Coral Reefs"),
            Guards("Dead Church"),
            Guards("Deep Sea Abyss"),
            Guards("Floral Escape"),
            Guards("Haunted Hallows"),
            Guards("Risen Hell"),
            Guards("Runic Tundra"),
            Guards("Sanguine Forest"),
            Guards("Shipwreck Cove"),
            Guards("Sprite Forest"),
        };

        private static Tuple<string, TauntData> Guards(string biome)
        {
            return Tuple.Create("Beacon Guardian " + biome, new TauntData
            {
                final = new[] { "As long as my Legion occupies the " + biome + ", you will never claim this Realm!" }
            });
        }

        private static Tuple<string, TauntData> Lines(string kind, string spawn, string one, string death, string killed)
        {
            return Tuple.Create(kind, new TauntData
            {
                spawn = new[] { spawn },
                final = one == null ? null : new[] { one },
                death = new[] { death },
                killed = killed == null ? null : new[] { killed }
            });
        }

        private static readonly Tuple<string, TauntData>[] moreTaunts =
        {
            Lines("The Lich King", "Abandon hope! The Lich King has arrived in the Dead Church!",
                "You will never survive my realm while the Lich King remains!",
                "Impossible! There's no way you could have defeated the Lich King!",
                "Your days are numbered, {KILLER}! The Lich King will not go unavenged!"),
            Lines("Well of Souls", "Abandon hope! The Well of Souls has awakened in the Dead Church!",
                "You will never survive my realm while the Well of Souls remains!",
                "Impossible! There's no way you could have defeated the Well of Souls!",
                "Your days are numbered, {KILLER}! The Well of Souls will return!"),
            Lines("Crab Sovereign", "Your doom is at hand, mortals! My Crab Sovereign will annihilate any opposition in the Shipwreck Cove!",
                "Beg for mercy while you still can, for my Crab Sovereign is indestructible!",
                "Curse you vermin! That Crab Sovereign could have ruled the world! Below my rule, of course.",
                "How could an endoskeletal specimen like {KILLER} defeat my Crab Sovereign?"),
            Lines("Eye of the Storm", "Abandon hope! The Eye of the Storm has arrived in the Shipwreck Cove!",
                "You will never survive my realm while an Eye of the Storm remains!",
                "Impossible! There's no way you could have defeated that Eye of the Storm!",
                "Your days are numbered, {KILLER}! That Eye of the Storm will not go unavenged!"),
            Lines("Possessed Pumpkin", "Abandon hope! A Possessed Pumpkin has awakened in the Haunted Hallows!",
                "You will never survive my realm while a Possessed Pumpkin remains!",
                "Impossible! There's no way you could have defeated that Possessed Pumpkin!",
                "Your days are numbered, {KILLER}! That Possessed Pumpkin will return!"),
            Lines("Artificial Slop", "One of my underlings has gotten lazy and dumped Artificial Slop in the Haunted Hallows!", null,
                "Even I am grateful for such a hideous thing being purged from MY realm. I will grant a slight mercy. Your death will be a quick one!",
                null),
            Lines("Astral Rift", "Abandon hope! An Astral Rift has appeared in the Sprite Forest!",
                "You will never survive my realm while an Astral Rift remains!",
                "Impossible! There's no way you could have defeated that Astral Rift!",
                "Your days are numbered, {KILLER}! That Astral Rift will return!"),
            Lines("Stygian Mirror", "A Stygian Mirror will cut you down with reflections of your pathetic lives!", null,
                "I should never have trusted that lousy ironsmith's work!", null),
            Lines("Cold Soul", "That blasted Cold Soul has upset the natural order of my dominion over the Risen Hell!", null,
                "The banishment of that frigid specter only serves to bolster my reign over the realm!", null),
            Lines("Big Barnacle", "In the Coral Reefs, you'll be ripped limb from limb by the Man-eating Barnacle!", null,
                "I'll rend your flesh from your bones myself for what you've done to the Man-eating Barnacle!",
                "I'll rend your flesh from your bones myself for what you've done, {KILLER}!"),
            Lines("World's Oyster", "Abandon hope! The World's Oyster has awakened in the Coral Reefs!",
                "You will never survive my realm while the World's Oyster remains!",
                "Impossible! There's no way you could have defeated the World's Oyster!",
                "Your days are numbered, {KILLER}! The World's Oyster will not go unavenged!"),
            Lines("Goblin Patriarch", "Abandon hope! The Goblin Patriarch has arrived in the Abandoned City!",
                "You will never survive my realm while a Goblin Patriarch remains!",
                "Impossible! There's no way you could have defeated that Goblin Patriarch!",
                "Your days are numbered, {KILLER}! That Goblin Patriarch will not go unavenged!"),
            Tuple.Create("New Beach Bum", new TauntData
            {
                spawn = new[] { "An elusive Beach Bum is hiding somewhere in the Realm.", "What is this lazy Beach Bum doing in my Realm?!" },
                death = new[] { "The innocent Beach Bum has been slain!" },
                killed = new[] { "{KILLER} has killed the innocent Beach Bum!" }
            }),
            Lines("Bilgewater's Galleon", "Bilgewater's Galleon has arrived in the Shipwreck Cove! It's time he put you crooks in your place!",
                "Bilgewater! Clean up these disgusting rats and I might forgive your past transgressions!",
                "Sinking a wooden ship proves nothing of your strength, you louts! After all, my adamantine armor is far sturdier!",
                "My surplus wine supplies... SINKING! I will have my alcohol, even if I have to squeeze it out of you, {KILLER}!"),
            Tuple.Create("New Beer God", new TauntData
            {
                spawn = new[]
                {
                    "You swaying sots! The drunken rage of my Beer God will crush you.",
                    "At last, a Beer God arrives to drown your feeble attempts at valor!"
                },
                final = new[]
                {
                    "Regret your choices, for my Beer God shall teach you a lesson in inebriation!",
                    "My Beer God will intoxicate you with their might!"
                },
                death = new[]
                {
                    "You beer-spilling buffoons! I will not forgive what you've done to my Beer God!",
                    "You drunken louts! Do not think I'll forget your desecration of my Beer God!",
                    "The foam of my Beer God's demise will be avenged!",
                    "I preferred wine anyway."
                }
            }),
            Lines("Sentient Monolith", "Abandon hope! The Sentient Monolith has awakened in the Runic Tundra!",
                "You will never survive my realm while the Sentient Monolith remains!",
                "Impossible! There's no way you could have defeated the Sentient Monolith!",
                "Your days are numbered, {KILLER}! The Sentient Monolith will return!"),
            Lines("Aerial Warship", "Abandon hope! An Aerial Warship has arrived in the Runic Tundra!",
                "You will never survive my realm while an Aerial Warship remains!",
                "Impossible! There's no way you could have defeated that Aerial Warship!",
                "Your days are numbered, {KILLER}! That Aerial Warship will not go unavenged!"),
            Lines("Ravenous Rot", "Abandon hope! The Ravenous Rot has arrived in the Sanguine Forest!",
                "You will never survive my realm while the Ravenous Rot remains!",
                "Impossible! There's no way you could have defeated the Ravenous Rot!",
                "Your days are numbered, {KILLER}! The Ravenous Rot will return!"),
            Lines("Skeletal Centipede", "Abandon hope! The Skeletal Centipede has arrived in the Sanguine Forest!",
                "You will never survive my realm while a Skeletal Centipede remains!",
                "Impossible! There's no way you could have defeated that Skeletal Centipede!",
                "Your days are numbered, {KILLER}! That Skeletal Centipede will not go unavenged!"),
            Lines("Corrupted Bramblethorn", "Abandon hope! A Corrupted Bramblethorn has arrived in the Floral Escape!",
                "You will never survive my realm while a Corrupted Bramblethorn remains!",
                "Impossible! There's no way you could have defeated that Corrupted Bramblethorn!",
                "Your days are numbered, {KILLER}! That Corrupted Bramblethorn will return!"),
            Lines("Ancient Kaiju", "Abandon hope! The Ancient Kaiju has arrived in the Carboniferous!",
                "You will never survive my realm while an Ancient Kaiju remains!",
                "Impossible! There's no way you could have defeated that Ancient Kaiju!",
                "Your days are numbered, {KILLER}! That Ancient Kaiju will return!"),
            Tuple.Create("Flying Behemoth", new TauntData { spawn = new[] { "Abandon hope! The Flying Behemoth has arrived in the Carboniferous!" } }),
            Lines("Flying Behemoth Egg", "Abandon hope! The Flying Behemoth has arrived in the Carboniferous!",
                "You will never survive my realm while a Flying Behemoth remains!",
                "Impossible! There's no way you could have defeated that Flying Behemoth!",
                "Your days are numbered, {KILLER}! That Flying Behemoth will not go unavenged!"),
            Many("New Temple Encounter",
                new[] { "Awake Guardians! You must protect the Mountain Temple!", "None may enter the Temple and disrupt the Summoning.",
                    "The entrance to the Mountain Temple will forever be guarded." },
                new[] { "Fools! The Mountain Temple is protected by the mighty Blue and Red Onis!",
                    "The Blue and Red Onis will never grant you access to the Mountain Temple!" },
                new[] { "You destroyed the Onis, but will you vanquish Xil?", "You fools, Xil will have your head for this!",
                    "You have been warned, Xil will not stand for this." },
                null),
            Many("New LOD Rock Dragon Head",
                new[] { "The Rock Dragon has been summoned.", "Beware my Rock Dragon. All who face him shall perish." },
                new[] { "My Rock Dragon will end your pathetic existence!", "Fools, no one can withstand the power of my Rock Dragon!",
                    "The Rock Dragon will guard his post until the bitter end.", "The Rock Dragon will never let you enter the Lair of Draconis." },
                new[] { "My Rock Dragon will return!", "The Rock Dragon has failed me!" },
                new[] { "{KILLER} knows not what they have done. That Lair was guarded for the Realm's own protection!",
                    "{KILLER}, you have angered me for the last time!", "{KILLER} will never survive the trials that lie ahead.",
                    "A filthy weakling like {KILLER} could never have defeated my Rock Dragon!!!", "You shall not live to see the next sunrise, {KILLER}!" }),
            Many("New Hermit God",
                new[] { "My Reanimated Hermit God's thousand tentacles shall drag you to a watery grave!" },
                new[] { "You will be pulled to the bottom of the sea by my mighty Reanimated Hermit God.",
                    "Flee from my Reanimated Hermit God, unless you desire a watery grave!",
                    "My Reanimated Hermit God awaits more sacrifices for the majestic Thessal.",
                    "My Reanimated Hermit God will pull you beneath the waves!", "You will make a tasty snack for my Reanimated Hermit God!" },
                new[] { "This is preposterous! There is no way you could have defeated my Reanimated Hermit God!" },
                new[] { "You were lucky this time, {KILLER}! You will rue the day you killed my Reanimated Hermit God!",
                    "You naive imbecile, {KILLER}! Without my Reanimated Hermit God, Dreadstump is free to roam the seas without fear!",
                    "My Reanimated Hermit God was more than you'll ever be, {KILLER}. I will kill you myself!" }),
            Many("New shtrs Defense System",
                new[] { "The Shatters has been discovered!?!", "The Forgotten King has raised his Avatar!" },
                new[] { "Attacking the Avatar of the Forgotten King would be... unwise.", "Kill the Avatar and you risk setting free an abomination.",
                    "Before you enter the Shatters, you must defeat the Avatar of the Forgotten King!" },
                new[] { "The Avatar has been defeated!", "How could simpletons kill The Avatar of the Forgotten King!?" },
                new[] { "{KILLER} has unleashed an evil upon this Realm.", "{KILLER}, you have awoken the Forgotten King. Enjoy a slow death!",
                    "{KILLER} will never survive what lies in the depths of the Shatters.", "Enjoy your little victory while it lasts, {KILLER}!" }),
            Many("New LH Lost Sentry",
                new[] { "What is this? A subject has broken free from those wretched halls!", "That lowly Paladin has escaped the Lost Halls with a vessel!",
                    "The catacombs have been unearthed?! What depraved souls have survived so long?" },
                new[] { "The Spectral Sentry must be subdued!", "The Lost Sentry cannot be allowed off those unholy grounds!",
                    "Hundreds of corrupted souls will be unleashed if that golem is not inhibited!" },
                new[] { "The Spectral Sentry has been repressed... for now.", "The Lost Sentry has crumbled!",
                    "Do not enter those vile halls! You cannot possibly comprehend the wicked acts that once took place within them!" },
                new[] { "{KILLER} has reduced the Lost Sentry to rubble!", "You fool, {KILLER}! Even my top infantry could not withstand the evils of the Lost Halls!",
                    "{KILLER}, your fate was sealed the moment you laid hands on the Lost Sentry!" }),
            Many("New MV Event Shrine",
                new[] { "What manner of sorcery has summoned these irritating wisps before me?",
                    "Repugnant oafs! Your rotten presence has drawn a swarm of maddening spirits to my realm!",
                    "The spirit realm has merged with the corporeal plane!?" },
                new[] { "Insipid dolts! Have you nothing better than to play childish games with those spirits?.",
                    "What is this farce? Those worthless wisps are not even trying to obliterate you!",
                    "Any shrine that refuses to pay tribute to me shall be razed to embers!", "Even for fools like you, dancing with those spirits is laughable!" },
                new[] { "Yes, flee before me, spirits! Your bothersome light shows have no place in my sight!",
                    "Pollute my realm no longer, foul spirits! I shall smash your unsightly shrine into pieces!" },
                null),
            Many("New GC Encounter Gauntlet Controller",
                new[] { "That pathetic dwarf dares intrude in my realm once again?!", "The Steamhammer's Mining Co. has no right to be in my realm!" },
                new[] { "Try digging through my realm, the only thing you will find is my wrath!", "I will crush Steamhammer's motley crew of cowards into rubble!" },
                new[] { "That cavern holds nothing but certain death, you barbaric fools!",
                    "Worthless reprobates! Your greed will be your undoing at the hands of the natives beneath!" },
                null),
            Many("New EH Event Hive Summoner",
                new[] { "The Killer Queen Bee has made her nest in the realm!", "My horde of insects will easily obliterate you lowbrow pests!",
                    "You obtuse half-wits stand no chance against the Killer Bee Queen and her children!",
                    "Beehold the Killer Bee Nest! Not even the sturdiest armor or most powerful healing spell will save you now!" },
                new[] { "Feel the fury of a thousand piercing stingers from the hive of the Killer Bee Queen!",
                    "You disgusting peasants will experience searing pain from the wrath of the Nest!",
                    "Excruciating agony awaits you at the writhing depths of my insect legion!", "Beeware the might of my impenetrable Nest!" },
                new[] { "Accursed fleas! The Nest houses an overwhelming army!", "Preposterous! The other insect army was superior in every way!",
                    "You piteous cretins! The bees will sue humanity over this!", "The Nest was but a fraction of the Killer Bee Queen's army!" },
                new[] { "{KILLER} has unleashed a far greater threat than they can handle!", "The Killer Bee Queen will surely handle you personally, {KILLER}!",
                    "{KILLER}, the residents of the Nest will avenge their brethren that you so foolishly squashed!",
                    "{KILLER} will bee annihilated by the all-engulfing destructive power of the Killer Bee Queen!" }),
            Many("AI Alien UFO", null,
                new[] { "Your pathetic surrender is inevitable with these aliens on my side!",
                    "Retreat back to your deplorable home, peasants! You cannot hope to overcome such otherworldly technology!" },
                new[] { "Only a coward like Commander Calbrik would flee from such trivial pests!",
                    "Those extraterrestrial pushovers were a disappointment anyway. You have only aided me by disposing of them!",
                    "Run away, you sorry swines! Only my own might is fit to crush these insects!" },
                null),
            Many("True Commander Calbrik",
                new[] { "The aliens dare return to my realm to invade the Runic Tundra? Perhaps they will be useful to me this time!" },
                new[] { "Even in his heightened state, Calbrik still is no match for my godly might!" },
                new[] { "With Calbrik gone, this Realm and its blessings shall remain mine alone!" },
                null),
        };

        private static readonly string[] AlienInvasionNew =
        {
            "Invaders in my realm?! Perhaps these could serve as fresh minions!",
            "A possible ally from far away has arrived to eradicate you vexatious brutes!"
        };

        private static Tuple<string, TauntData> Many(string kind, string[] spawn, string[] one, string[] death, string[] killed)
        {
            return Tuple.Create(kind, new TauntData { spawn = spawn, final = one, death = death, killed = killed });
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
