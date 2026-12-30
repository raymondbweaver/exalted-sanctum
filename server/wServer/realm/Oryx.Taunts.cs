using System;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm
{
    internal partial class Oryx
    {
        private void BroadcastMsg(string message)
        {
            world.Manager.Chat.Oryx(world, message);
        }

        public const int TauntMs = 120 * 1000;
        private static Tuple<string, TauntData>[] announced;
        private static Tuple<string, TauntData>[] Announced
        {
            get { return announced ?? (announced = AllTaunts.Where(t => t.Item2.final != null || t.Item2.numberOfEnemies != null).ToArray()); }
        }

        public string HandleAnnouncements(string kind = null)
        {
            Tuple<string, TauntData> taunt = kind == null ? Announced[rand.Next(0, Announced.Length)] : Announced.FirstOrDefault(t => t.Item1 == kind);
            if (taunt == null) return null;
            int count = 0;
            foreach (var i in world.Enemies)
                if (i.Value.ObjectDesc != null && i.Value.ObjectDesc.ObjectId == taunt.Item1 && i.Value.HP > 0) count++;
            if (count == 0) return null;
            string[] arr = count > 1 && taunt.Item2.numberOfEnemies != null ? taunt.Item2.numberOfEnemies : taunt.Item2.final ?? taunt.Item2.numberOfEnemies;
            string msg = arr[rand.Next(0, arr.Length)].Replace("{COUNT}", count.ToString());
            BroadcastMsg(msg);
            return msg;
        }

        public void OnPlayerEntered(Player player)
        {
            player.SendEnemy("Oryx the Mad God", "You are food for my minions!");
        }

        private static TauntData? Taunts(string objectId)
        {
            foreach (var i in AllTaunts)
                if (i.Item1 == objectId) return i.Item2;
            return null;
        }

        private struct TauntData
        {
            public string[] final;
            public string[] killed;
            public string[] death;
            public string[] numberOfEnemies;
            public string[] spawn;
        }

        private static readonly Tuple<string, TauntData>[] criticalEnemies =
        {
            Tuple.Create("Legion General", new TauntData
            {
                spawn = new[]
                {
                    "A proper Legion General shall claim this Abandoned City for my rule alone!"
                },
                final = new[]
                {
                    "I expect the Legion to easily trample these cowards!"
                },
                death = new[]
                {
                    "A disgraceful general deserves no rank in my Legion!"
                },
                killed = new[]
                {
                    "{KILLER}, I must thank you for ridding my Legion of such an unworthy general!"
                }
            }),
            Tuple.Create("New Cube God", new TauntData
            {
                spawn = new[]
                {
                    "Your meager abilities cannot possibly challenge a Calcium God!"
                },
                numberOfEnemies = new[]
                {
                    "You piteous cretins! {COUNT} Calcium Gods still guard me!",
                    "Your pathetic rabble will never survive against my {COUNT} Calcium Gods!",
                    "Filthy vermin! My {COUNT} Calcium Gods will exterminate you!",
                    "You feeble creatures have no hope against my {COUNT} Calcium Gods!",
                    "Loathsome slugs! My {COUNT} Calcium Gods will defeat you!"
                },
                final = new[]
                {
                    "Worthless mortals! A mighty Calcium God defends me!",
                    "Wretched mongrels! An unconquerable Calcium God is my bulwark!"
                },
                death = new[]
                {
                    "You have dispatched my Calcium God, but you will never escape my Realm!"
                },
                killed = new[]
                {
                    "{KILLER}, you pathetic swine! How dare you assault my Calcium God?",
                    "{KILLER}, you wretched dog! You killed my Calcium God!",
                    "{KILLER}, you may have destroyed my Calcium God but you will never defeat me!",
                    "I have many more Calcium Gods, {KILLER}!"
                }
            }),
            Tuple.Create("Maze Minotaur", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Maze Minotaur has awakened in the Abandoned City!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Maze Minotaur remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Maze Minotaur!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Maze Minotaur will not go unavenged!"
                }
            }),
            Tuple.Create("Towering Perfection", new TauntData
            {
                spawn = new[]
                {
                    "Those cubes in the Sprite Forest have assembled themselves into an unstoppable Towering Perfection!"
                },
                death = new[]
                {
                    "How could you have toppled perfection? I will see to it personally that your death is a painful one!"
                }
            }),
            Tuple.Create("The Plague Doctor", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Plague Doctor has arrived in the Dead Church!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Plague Doctor remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Plague Doctor!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Plague Doctor will not go unavenged!"
                }
            }),
            Tuple.Create("Sigma Werewolf", new TauntData
            {
                spawn = new[]
                {
                    "Ah, the Sigma Werewolf! Troublesome as it is, I'm sure it will crush any opposition in the Haunted Hallows!"
                },
                final = new[]
                {
                    "The longer the Sigma Werewolf stays away from my Castle the better!"
                },
                death = new[]
                {
                    "What kind of soulless monster would kill the Sigma Werewolf?"
                },
                killed = new[]
                {
                    "What did the Sigma Werewolf ever do to you, {KILLER}?"
                }
            }),
            Tuple.Create("Daughter of Limon", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Daughter of Limon has arrived in the Sprite Forest!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Daughter of Limon remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated the Daughter of Limon!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! The Daughter of Limon will return!"
                }
            }),
            Tuple.Create("Bloodroot Heart", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Bloodroot Heart has awakened in the Sanguine Forest!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Bloodroot Heart remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated the Bloodroot Heart!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! The Bloodroot Heart will return!"
                }
            }),
            Tuple.Create("Adult Baneserpent", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Adult Baneserpent has arrived in the Deep Sea Abyss!"
                },
                final = new[]
                {
                    "You will never survive my realm while an Adult Baneserpent remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Adult Baneserpent!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Adult Baneserpent will not go unavenged!"
                }
            }),
            Tuple.Create("Cube Deity", new TauntData
            {
                spawn = new[]
                {
                    "A Cube Deity in the Deep Sea Abyss will succeed where my Cube Gods have failed in your extermination!"
                },
                death = new[]
                {
                    "You will pay with your life for your butchering of the Cube Deity!"
                }
            }),
            Tuple.Create("Skull Knight", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! A Skull Knight has arrived in the Haunted Hallows!"
                },
                final = new[]
                {
                    "You will never survive my realm while a Skull Knight remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Skull Knight!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Skull Knight will not go unavenged!"
                }
            }),
            Tuple.Create("New Train Encounter", new TauntData
            {
                spawn = new[]
                {
                    "Those puny Kogbolds are sending out another Expedition Engine!",
                    "That chuffing Core thinks it will be able to subjugate my realm?"
                },
                final = new[]
                {
                    "I will send those Kogbolds back to the stone age!",
                    "The only thing those Kogbolds will find up here is death!"
                },
                death = new[]
                {
                    "The Kogbolds Expeditionary force has been defeated!",
                    "You fools will meet your fates at the machines that lie within that factory."
                },
                killed = new[]
                {
                    "The Kogbolds Expeditionary force has been defeated!",
                    "You fools will meet your fates at the machines that lie within that factory."
                }
            }),
            Tuple.Create("Lich", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "I am invincible while my {COUNT} Liches still stand!",
                    "My {COUNT} Liches will feast on your essence!"
                },
                final = new[]
                {
                    "My final Lich will protect me forever!",
                    "My final Lich shall consume your souls!"
                }
            }),
            Tuple.Create("Ent Ancient", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Mortal scum! My {COUNT} Ent Ancients will defend me forever!",
                    "My forest of {COUNT} Ent Ancients is all the protection I need!"
                },
                final = new[]
                {
                    "My final Ent Ancient will destroy you all!",
                    "My final Ent Ancient shall crush you!"
                }
            }),
            Tuple.Create("Oasis Giant", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "My {COUNT} Oasis Giants will feast on your flesh!",
                    "You have no hope against my {COUNT} Oasis Giants!"
                },
                final = new[]
                {
                    "A powerful Oasis Giant still fights for me!",
                    "You will never defeat me while an Oasis Giant remains!"
                }
            }),
            Tuple.Create("Phoenix Lord", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Maggots! My {COUNT} Phoenix Lords will burn you to ash!",
                    "My {COUNT} Phoenix Lords will serve me forever!"
                },
                final = new[]
                {
                    "My last Phoenix Lord will blacken your bones!",
                    "My final Phoenix Lord will never fall!"
                }
            }),
            Tuple.Create("Ghost King", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "My {COUNT} Ghost Kings give me more than enough protection!",
                    "Pathetic humans! My {COUNT} Ghost Kings shall destroy you utterly!"
                },
                final = new[]
                {
                    "A mighty Ghost King remains to guard me!",
                    "My final Ghost King is untouchable!"
                }
            }),
            Tuple.Create("Cyclops God", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "My {COUNT} powerful Cyclops Gods will smash you!",
                    "Cretins! I have {COUNT} Cyclops Gods to guard me!"
                },
                final = new[]
                {
                    "My last Cyclops God will smash you to pieces!",
                    "My final Cyclops God shall crush your puny skulls!"
                }
            }),
            Tuple.Create("Red Demon", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Fools! There is no escape from my {COUNT} Red Demons!",
                    "My legion of {COUNT} Red Demons live only to serve me!"
                },
                final = new[]
                {
                    "My final Red Demon is unassailable!",
                    "A Red Demon still guards me!"
                }
            }),
            Tuple.Create("Deathmage", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Fools! I still have {COUNT} deathmages protecting me!",
                    "My {COUNT} deathmages will collect your bones!"
                },
                final = new[]
                {
                    "My final Deathmage will kill you all!",
                    "My final Deathmage shall exterminate you!"
                }
            }),
            Tuple.Create("New Pentaract", new TauntData
            {
                spawn = new[]
                {
                    "Behold my Pentaract, and despair!"
                },
                numberOfEnemies = new[]
                {
                    "Wretched creatures! {COUNT} Pentaracts remain!",
                    "You detestable humans will never defeat my {COUNT} Pentaracts!",
                    "My {COUNT} Pentaracts will protect me forever!",
                    "Your weak efforts will never overcome my {COUNT} Pentaracts!",
                    "Defiance is useless! My {COUNT} Pentaracts will crush you!"
                },
                final = new[]
                {
                    "I am invincible while my Pentaract stands!",
                    "Ignorant fools! A Pentaract guards me still!"
                },
                death = new[]
                {
                    "That was but one of many Pentaracts!",
                    "You have razed my Pentaract, but you will die here in my Realm!"
                },
                killed = new[]
                {
                    "{KILLER}, you lowly scum! You'll regret that you ever touched my Pentaract!",
                    "{KILLER}, you flea-ridden animal! You destroyed my Pentaract!",
                    "{KILLER}, by destroying my Pentaract you have sealed your own doom!"
                }
            }),
            Tuple.Create("New Skull Shrine", new TauntData
            {
                spawn = new[]
                {
                    "Your futile efforts are no match for a Skull Shrine!"
                },
                numberOfEnemies = new[]
                {
                    "Insects! {COUNT} Skull Shrines still protect me",
                    "You hairless apes will never overcome my {COUNT} Skull Shrines!",
                    "You frail humans will never defeat my {COUNT} Skull Shrines!",
                    "Miserable worms like you cannot stand against my {COUNT} Skull Shrines!",
                    "Imbeciles! My {COUNT} Skull Shrines make me invincible!"
                },
                final = new[]
                {
                    "Pathetic fools! A Skull Shrine guards me!",
                    "Miserable scum! My Skull Shrine is invincible!"
                },
                death = new[]
                {
                    "You defaced a Skull Shrine! Minions, to arms!"
                },
                killed = new[]
                {
                    "{KILLER}, you insignificant cur! The penalty for destroying a Skull Shrine is death!",
                    "{KILLER}, you contemptible pig! Ruining my Skull Shrine will be the last mistake you ever make!",
                    "{KILLER}, you will rue the day you dared to defile my Skull Shrine!",
                    "{KILLER} razed one of my Skull Shrines - I WILL HAVE MY REVENGE!"
                }
            }),
            Tuple.Create("New Ghost Ship", new TauntData
            {
                spawn = new[]
                {
                    "The Flying Dutchman has entered the realm!",
                    "Who DARES disturb the Flying Dutchman?"
                },
                final = new[]
                {
                    "The Flying Dutchman will give you a burial at sea!",
                    "The Flying Dutchman shall set the Seven Seas ablaze with fear!",
                    "The Flying Dutchman's frights will spook your pathetic Knights!"
                },
                death = new[]
                {
                    "Fools! The loot in Davy Jones's Locker is only BASED on a real treasure!",
                    "Your victory is meaningless! It shall not be long before the Flying Dutchman buffs out those scratches!"
                },
                killed = new[]
                {
                    "{KILLER}, you foul creature. I shall see to your death personally!",
                    "{KILLER} has crossed me for the last time! The Flying Dutchman will sail again!",
                    "{KILLER} is such a jerk!",
                    "How could a creature like {KILLER} defeat the dreaded Flying Dutchman?!",
                    "The spirits of the sea will seek revenge on your worthless soul, {KILLER}!"
                }
            }),
            Tuple.Create("New Grand Sphinx", new TauntData
            {
                spawn = new[]
                {
                    "At last, a Withered Sphinx will teach you to respect!"
                },
                numberOfEnemies = new[]
                {
                    "My Withered Sphinxes will bewitch you with their beauty!",
                    "My {COUNT} Withered Sphinxes protect my Chamber with their lives!",
                    "Regret your choices, blasphemers! My {COUNT} Withered Sphinxes will teach you respect!",
                    "You dull-spirited apes! You shall pose no challenge for {COUNT} Withered Sphinxes!"
                },
                final = new[]
                {
                    "A Withered Sphinx is more than a match for this rabble.",
                    "Gaze upon the beauty of the Withered Sphinx and feel your last hopes drain away.",
                    "You festering rat-catchers! A Withered Sphinx will make you doubt your purpose!"
                },
                death = new[]
                {
                    "The death of my Withered Sphinx shall be avenged!"
                },
                killed = new[]
                {
                    "{KILLER}, you up-jumped goat herder! You shall pay for defeating my Withered Sphinx!",
                    "{KILLER}, you foul ruffian! Do not think I forget your defiling of my Withered Sphinx!",
                    "{KILLER}, you pestiferous lout! I will not forget what you did to my Withered Sphinx!",
                    "My Withered Sphinx, she was so beautiful. I will kill you myself, {KILLER}!",
                    "My Withered Sphinx had lived for thousands of years! You, {KILLER}, will not survive the day!"
                }
            }),
            Tuple.Create("New Lord of the Lost Lands", new TauntData
            {
                spawn = new[]
                {
                    "Cower in fear of my Lord of the Lost Lands!",
                    "My Lord of the Lost Lands will make short work of you!",
                    "Cower in fear of my Lord of the Lost Lands!"
                },
                numberOfEnemies = new[]
                {
                    "Cower before your destroyer! You stand no chance against {COUNT} Lords of the Lost Lands!",
                    "Your pathetic band of fighters will be crushed under the mighty feet of my {COUNT} Lords of the Lost Lands!",
                    "Feel the awesome might of my {COUNT} Lords of the Lost Lands!",
                    "Together, my {COUNT} Lords of the Lost Lands will squash you like a bug!",
                    "Do not run! My {COUNT} Lords of the Lost Lands only wish to greet you!"
                },
                final = new[]
                {
                    "Give up now! You stand no chance against a Lord of the Lost Lands!",
                    "Pathetic fools! MyLord of the Lost Lands will crush you all!",
                    "You are nothing but disgusting slime to be scraped off the foot of my Lord of the Lost Lands!",
                    "Pathetic fools! My Lord of the Lost Lands will crush you all!"
                },
                death = new[]
                {
                    "How dare you foul-mouthed hooligans treat my Lord of the Lost Lands with such indignity!",
                    "What trickery is this?! My Lord of the Lost Lands was invincible!",
                    "What trickery is this?! My Lord of the Lost Lands was invincible!"
                },
                killed = new[]
                {
                    "You win this time, {KILLER}, but mark my words: You will fall before the day is done.",
                    "{KILLER}, I will never forget you exploited my Lord of the Lost Lands' weakness!",
                    "{KILLER}, you have done me a service! That Lord of the Lost Lands was not worthy of serving me.",
                    "You got lucky this time {KILLER}, but you stand no chance against me!"
                }
            }),
            Tuple.Create("Hermit God", new TauntData
            {
                spawn = new[]
                {
                    "My Reanimated Hermit God's thousand tentacles shall drag you to a watery grave!"
                },
                numberOfEnemies = new[]
                {
                    "You will make a tasty snack for my Reanimated Hermit Gods!",
                    "I will enjoy watching my {COUNT} Reanimated Hermit Gods fight over your corpse!"
                },
                final = new[]
                {
                    "You will be pulled to the bottom of the sea by my mighty Reanimated Hermit God.",
                    "Flee from my Reanimated Hermit God, unless you desire a watery grave!",
                    "My Reanimated Hermit God awaits more sacrifices for the majestic Thessal.",
                    "My Reanimated Hermit God will pull you beneath the waves!",
                    "You will make a tasty snack for my Reanimated Hermit God!"
                },
                death = new[]
                {
                    "This is preposterous! There is no way you could have defeated my Reanimated Hermit God!"
                },
                killed = new[]
                {
                    "You were lucky this time, {KILLER}! You will rue the day you killed my Reanimated Hermit God!",
                    "You naive imbecile, {KILLER}! Without my Reanimated Hermit God, Dreadstump is free to roam the seas without fear!",
                    "My Reanimated Hermit God was more than you'll ever be, {KILLER}. I will kill you myself!"
                }
            })
        };
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
