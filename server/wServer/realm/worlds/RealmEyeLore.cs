using System.Collections.Generic;
using System.Text;

namespace wServer.realm.worlds
{
    internal static class RealmEyeLore
    {
        internal sealed class Topic
        {
            public string Name;
            public string[] Prompts;
            public string Confirm;
            public string[] Lines;
            public string[] OneOf;
            public bool NoFarewell;
            public string ExitSound;
            public bool Archived;
        }

        internal const int AskDelayMs = 7000;
        internal const int HintDelayMs = 15000;
        internal const int LineSpacingMs = 5000;
        internal const string Yes = "yes";

        internal const string Greeting = "Thank you for freeing me, mortals. I am the Eye of the Realm, a spectator since ancient times. These cursed texts must not leave the library, but I will gladly impart some wisdom if you wish.";
        internal const string Ask = "Allow me to express my gratitude. Please, tell me what it is you would like to know more about.";
        internal const string Farewell = "Ahem... I must thank you once more, adventurers. We shall surely meet again!";
        internal static readonly string[] Hints = new[]
        {
            "I may have some information on certain equipment in here.",
            "Perhaps there is a certain dungeon or monster you would be interested in?",
        };

        internal static readonly List<Topic> Topics = new List<Topic>();
        static readonly Dictionary<string, Topic> ByPrompt = new Dictionary<string, Topic>();

        static RealmEyeLore()
        {
            Topics.Add(new Topic
            {
                Name = "Realm",
                Prompts = new[] { "realm" },
                Lines = new[]
                {
                    "Long before there was ever a need for the Nexus, the realm's main continent was inhabited by all manner of civilizations, from lowly goblin clans to sophisticated human kingdoms.",
                    "Some factions warred with each other while others strayed from conflict. The full history of the realm is far greater than I could ever recite.",
                    "This all changed when Oryx rose to power. Although he seldom demonstrates it these days, the full extent of his rage-induced fury can obliterate the mightiest cities in moments.",
                    "Your kind opposed him and fled to the Nexus. Everyone else had abandoned the realm, save for those savage enough to survive under such conditions.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Nexus",
                Prompts = new[] { "nexus" },
                Lines = new[]
                {
                    "The Nexus was built by your kind as a sanctuary from the looming threat of Oryx's wrath. Though rather sloppy in its first forms, expansions over the years have made it quite a spectacle.",
                    "To be certain of their safety, the old heroes knew the only way to escape the Mad God's control of the realms was to be in none at all.",
                    "A gateway was opened to the realm between realms, an empty dimension never before inhabited by living creatures.",
                    "Being the only place in the known universe not bound to a realm, it is outside of Oryx's control. It is for this same reason that I cannot go there myself, for my all-seeing vision would not work in such a place.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Primal",
                Prompts = new[] { "primal" },
                Lines = new[]
                {
                    "The deific entities in the Realm may have manifested from many different corners of existence, whether that be among the stars, the Empyrean Plane, or some other dimension beyond our understanding.",
                    "Some of these entities are native to the Realm itself, and are often referred to as 'Primals'.",
                    "These may have emerged during the Primal Era and played an inconceivable role in the formation of the Realm we know today.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Primal Era",
                Prompts = new[] { "primal era" },
                Lines = new[]
                {
                    "The formative period of the Realm, stretching from birth of the Carboniferous to the earliest traces of stellar creation, is referred to as the 'Primal Era', academically speaking.",
                    "When the primordial battle of ancient elementals subsided, the Realm was ruled by mindless, tyrannical creatures, and civilization would only be present in its very infancy.",
                    "Very few historic accounts date back as far as the Primal Era, and thus our understanding of this period is largely speculative in nature.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Era of Worship",
                Prompts = new[] { "era of worship" },
                Lines = new[]
                {
                    "At the end of the Primal Era, powerful spirits took notice of the curiosity of mortals and made themselves known as deities.",
                    "In the Era of Worship, gods demanded respect through benevolent acts or through fear and shows of power.",
                    "Mortals would rarely practice magic beyond the rituals that borrowed energy from higher powers. Most accounts of this era come from traditions stemming from these rituals.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Era of Kings and Mages",
                Prompts = new[] { "era of kings and mages" },
                Lines = new[]
                {
                    "The Era of Worship would soon be overtaken by advancing civilizations built on the mortal spirit of self-determination.",
                    "Great cities were built on cultural and technological advances that enabled a power ruling class protected by their newfound mastery of magic.",
                    "Gods had no place in the Era of Kings and Mages, and legends would rise in history to slay Gods as proof of their achivement of the Impossible.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Era of Oryx/Contemporary Era",
                Prompts = new[] { "era of oryx", "contemporary era" },
                Lines = new[]
                {
                    "In a twist of fate, the magic-fueled power struggle of kings and mages produced mortals who were powerful enough to be indistinguishable from gods.",
                    "The power balance of the monarchy would be torn apart by these man-made-Gods who could cause city-scale cataclysm at their own whims and desires.",
                    "In the end, Oryx would emerge as the sole victor in this conflict, establishing a new order over the remnants of civilization.",
                    "For the next few thousand years, Oryx would continue to survive attempts to depose his rule. Aside from your kind, the Realm has accepted Oryx the Mad God as their supreme ruler.",
                    "This is the story of the present. Academically, it is named the Contemporary Era, but some others would perer to call it the Era of Oryx",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Abyss Idol",
                Prompts = new[] { "abyss idol" },
                Lines = new[]
                {
                    "The tormented demons of the underworld created a golden idol from what little valuable ore could be found in the abyss, enchanting it with fiery magic.",
                    "They worship the effigy as a protector that will one day liberate their souls from damnation.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Acidic Shambler",
                Prompts = new[] { "acidic shambler" },
                Lines = new[]
                {
                    "The Acidic Shambler's Shambling counterparts are inorganic lifeforms composed of poisonous wastes and decomposed matter.",
                    "Those that inhabit the Sulfurous Wetlands however, have taken up bits of the acidic bog and mud, resulting in a rather volatile foe.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Acidus",
                Prompts = new[] { "acidus" },
                Lines = new[]
                {
                    "Acidus are a native species of Forax. They are dangerous creatures able to influence the weather.",
                    "The frequent tides of Forax has led to the creation of aquatic creatures that must survive on land like Acidus.",
                    "It is said that the endless acid rivers originate from Acidus, while they have certainly had a measurable impact on the climate it is likely that the water has always been acidic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Agonized Titan",
                Prompts = new[] { "agonized titan" },
                Lines = new[]
                {
                    "The Agonized Titan was the first of many iterations of the Marble Colossus. It endured tremendous pain throughout countless inhumane experiments.",
                    "A number of major flaws with the soul infusion process rendered it weak and cowardly, so it was recycled as a test dummy for other experimental magic techniques.",
                    "Forcing additional souls into a body which already possesses a living soul is considered highly taboo, as it inflicts intense pain upon the spirit within.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Alien Invasion",
                Prompts = new[] { "alien invasion" },
                Lines = new[]
                {
                    "This realm is far from the first to be ambushed by alien forces. Led by Commander Calbrik, they hail from a planet heavily geared towards military might and conquering rivals.",
                    "Their exact motive for this is unclear, though the constant construction of military outposts on overthrown planets suggests that they may be assembling a network across the galaxy.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Alien UFO/Commander Calbrik",
                Prompts = new[] { "alien ufo", "commander calbrik" },
                Lines = new[]
                {
                    "Commander Calbrik is the acclaimed leader of his homeworld's notorious army. Though he and Oryx have a mutual interest in killing your kind, he has no intention of negotiating.",
                    "I suspect he wants to control the realm due to its prime position in the galaxy. Conquering it would complete his web of scattered military bases, allowing him to close in on what remains.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Animal Merchant",
                Prompts = new[] { "animal merchant" },
                Lines = new[]
                {
                    "Although pirates are notorious for their smuggling of alcohol, they are also involved in the lesser-known animal trade.",
                    "These illicit markets serve as the shopfront for the unethical sale of species from far-flung lands. Their catalog includes animals from as small as parrots to beasts as large as tigers.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Arachna",
                Prompts = new[] { "arachna", "arachna the spider queen" },
                Lines = new[]
                {
                    "Arachna was once a beautiful maiden whose talent in weaving and crafts were unrivaled. Envious, Oryx had challenged her to weave a greater tapestry than he could.",
                    "Oryx did not actually know the first thing about weaving, and transmogrified Arachna into a hideous spider in a poor attempt to hide this fact.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Archbishop Leucoryx",
                Prompts = new[] { "archbishop leucoryx" },
                Lines = new[]
                {
                    "In contrast to his peers, Leucoryx's title as an archbishop is legitimate. He was indeed a religious leader for his own wicked cult of demonic worship.",
                    "In Oryx's time as a celebrated gladiator, one of his acclaimed feats was to kill that very same demon. Nonetheless, the archbishop's bloodlust was not shaken.",
                    "Leucoryx interpreted this as a divine sign that Oryx is who he is made to follow, and began practicing his same vile sacrifices in the Mad God's name.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Archdemon Malphas",
                Prompts = new[] { "archdemon malphas" },
                Lines = new[]
                {
                    "Malphas was once a gifted stonemason in the angelic realms beyond the mortal plane.",
                    "Banished for imbuing his work with impure charms, he fell from grace and was left tattered in the realm's volcanic mountains.",
                    "Malphas put his talent to use by constructing a den of pyroclastic stone passages in the deepest fissures.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Argus",
                Prompts = new[] { "argus" },
                Lines = new[]
                {
                    "Argus was a leader of the necromantic organization assembled for research in the Lost Halls.",
                    "He specialized in the destabilizing magic, a necessary component for extracting souls from living bodies.",
                    "After the Void Entity took control of the Marble Colossus, he and his four remaining associates retreated beneath the facility to hide from the calamity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Artificial Slop",
                Prompts = new[] { "artificial slop" },
                Lines = new[]
                {
                    "This monstrosity is a failed attempt by Dr.Terrible to automate the process of creating new horrors to join Oryx's ranks.",
                    "Its existence is one of pure suffering, causing it to violently lash out at anything and everything.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Assembled Giant",
                Prompts = new[] { "assembled giant" },
                Lines = new[]
                {
                    "A dormant mechanical giant built from long-forgotten ancient technology. It is reawakened by reestablishing its body's closed circuit.",
                    "The symbols etched upon its construction platform are an ancient script of Dwarven. During the Era of Worship, when gods and mortals worked in unison, it was not uncommon for such feats of technology to exist.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Avalon",
                Prompts = new[] { "avalon", "avalon the archivist" },
                Lines = new[]
                {
                    "Avalon served as the director of this library. His love of literature was second only to his passion for sharing those works with others.",
                    "He did not fall victim to the curse directly, but watching his life's work be overrun and ruined was enough to break his resolve.",
                    "His enthusiasm for sharing intellect evolved into obsessive protection of his collection. Such a wise soul did not deserve this fate.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Avatar of the Forgotten King",
                Prompts = new[] { "avatar of the forgotten king" },
                Lines = new[]
                {
                    "After being trapped in his castle, forgotten by his own sentinel, the king of the Shatters knew he would need to begin his assault on the realm with a more indirect approach.",
                    "The Twilight Archmage's magic granted the king the ability to project a spiritual manifestation of himself into the realm.",
                    "The many horrors of this avatar are actually a much truer depiction of the king's inner madness. His mind is lost in his own delusions of grandeur, and his soul is lost to even darker forces.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Balaam",
                Prompts = new[] { "balaam" },
                Lines = new[]
                {
                    "In myths, Balaam is said to be a demon lord with flawless knowledge of both past and future events. However, this is little more than a fable.",
                    "His only true existence is an image made reality by the will of Malus. The force known as Azamoth brought this desire into the physical plane.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Basaran",
                Prompts = new[] { "basaran" },
                Lines = new[]
                {
                    "Basaran was a leader of the necromantic organization assembled for research in the Lost Halls.",
                    "He specialized in ice magic, which combined with the fire magic of Malus to produce a neutral compound used for binding ethereal souls.",
                    "After the Void Entity took control of the Marble Colossus, he and his four remaining associates retreated beneath the facility to hide from the calamity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Beehemoths/Killer Bee Nest",
                Prompts = new[] { "beehemoths", "killer bee nest" },
                Lines = new[]
                {
                    "The strongest warriors from each of the Killer Bee Queen's three distinct races of children were chosen as protectors of the colony known as the B-Team.",
                    "Knighted by the queen herself, each Beehemoth is tasked with overseeing the development and spread of nest construction by thousands of worker bees.",
                    "Their greatest calling is to protect the nerve center of the colony from invaders, ensuring the queen's safety in her own massive nest.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Beekeeper/Dr. Terrible",
                Prompts = new[] { "beekeeper", "dr. terrible" },
                Lines = new[]
                {
                    "Dr. Terrible surely hails from a realm far more advanced than ours, yet he seemed quite pleased with himself when he and his lab appeared one day.",
                    "The mad doctor is utterly fascinated by everything in this realm, enthralled by even the most basic alchemy despite his own witchcraft being leagues more advanced.",
                    "When Oryx approached him with an offer to help with his research in exchange for scientific services, he agreed without hesitation.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Belladonna",
                Prompts = new[] { "belladonna" },
                Lines = new[]
                {
                    "Belladonna began as an unintentional creation of Dr. Terrible. Once a humble greenhouse plant, a spilled vial gave new life to her roots.",
                    "She could now perceive not just human sense, but the agony of every fellow plant being picked, stomped, and disposed of.",
                    "Belladonna escaped the lab and swore to avenge every last flower whose life had been cut short. Her resentment towards Valentine's Day is immeasurable.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bes",
                Prompts = new[] { "bes" },
                Lines = new[]
                {
                    "Along with Nut and Geb, Bes is one of the oldest deities in the realm. In ancient times, he was a protector of the innocent and god of war.",
                    "As time passed, they were slowly forgotten and abandoned by most worshippers. Angered by this betrayal, the trio became wrathful.",
                    "To prevent the old gods from clashing with the new, their former acolytes now perform inhibition ceremonies on sarcophagi, trapping them in the sands of time.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Biff",
                Prompts = new[] { "biff", "biff the buffed bunny" },
                Lines = new[]
                {
                    "The rabbits of the realm are known to wield unexpected power when aggravated, but Biff's enragement far surpasses that of any other bunny.",
                    "He took a liking to Easter eggs in his youth. When he discovered that humans shatter them for fun, he became uncontrollably livid.",
                    "Even Oryx harbors a grudge against Biff, as he often interferes with the Mad God's attempts to destroy every chicken egg in the realm.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bilgewater's Galleon",
                Prompts = new[] { "bilgewater's galleon" },
                Lines = new[]
                {
                    "As a show of power upon claiming the title of Pirate King, Bilgewater commissioned the building of a large war galleon that would serve as his fleet's flagship.",
                    "It is mounted to the brim with heavy artillery as well as Bilgewater's signature titanic cannon capable of sinking islands, granting the new pirate king absolute dominance in naval warfare.",
                    "The galleon is oftentimes seen stationed within the Deadwater Docks as the base of operations for his illegal alcohol empire.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bonegrind",
                Prompts = new[] { "bonegrind", "bonegrind the butcher" },
                Lines = new[]
                {
                    "As Oryx's head chef, Bonegrind supplies his master with hefty helpings of poultry.",
                    "Not only does this diet help sustain his bulky frame, but the Mad God also finds it mildly therapeutic for his chicken phobia.",
                    "Bonegrind is a bit bothered that his position does not earn him an official spot in Oryx's court, but his loyalty has not wavered.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bradley the Barkeep",
                Prompts = new[] { "bradley the barkeep" },
                Lines = new[]
                {
                    "Ah the Barkeep. The sole owner and operator of the Tavern, one of the few places of recreation within the realm.",
                    "Oryx has allowed him freedom to operate on his own terms in exchange for forgiving the extremely high tab the Mad God has run at his establishment.",
                    "While he goes by the name Bradley to appear more approachable and boost his business, his Orcish name is Borgub.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Carp Emperor",
                Prompts = new[] { "carp emperor" },
                Lines = new[]
                {
                    "Oral tradition speaks of a tale passed in whispers across fisherman and seafarers. It is believed that every thousand years, a carp is born that is fated to rule all others.",
                    "This legendary carp captures the hopes and dreams of every fisherman worth their salt. Those who witness its magnificence are said to be blessed by the fishing gods.",
                    "Crowned by gold, its perfect genes allow it to grow a thousandfold the size of regular carp. Its meat is so succulent and rich that it is highly sought after by gourmets, fetching a fortune on the black market.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Chancellor Dammah",
                Prompts = new[] { "chancellor dammah" },
                Lines = new[]
                {
                    "Being the chancellor of an ungoverned land, with a head of \u201cgovernment\u201d who sees himself as absolute, Chancellor Dammah has long been the invisible hand.",
                    "He is the cold and controlling opposite of Oryx's inflammatory character, but just as insidiously evil. In his arrogant slothfulness, he leaves most of his bidding to those beneath him.",
                    "Percieving himself as a creature of class, Chancellor Dammah is responsible for much of the organization and direction of Oryx's forces when the Mad God's drunken judgement fails him.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Chief Beisa",
                Prompts = new[] { "chief beisa" },
                Lines = new[]
                {
                    "Once a fellow gladiator alongside Oryx in the shattered kingdom, Chief Beisa is tasked with training Oryx's most elite vanguard.",
                    "Though the Mad God surrounds himself with many twisted allies, Beisa is one of the select few Oryx considers a trusted friend.",
                    "As a glutton for power, Chief Beisa was instrumental in Oryx's conquest of the realm's land, asserting a far greater scope of control than he could ever truly need.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Clax",
                Prompts = new[] { "clax" },
                Lines = new[]
                {
                    "Claxs are mysterious creatures from Untaris. Their exact nature is unknown, they first appeared after Untaris was split apart.",
                    "It is often believed that they are the regrets given form of those who perished from the destruction of Untaris but no evidence has been found.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Clingstar",
                Prompts = new[] { "clingstar" },
                Lines = new[]
                {
                    "Clingstars are a native species of Untaris. They are odd creatures that appear to be walking upside down.",
                    "Their legs are capable of creating small almost magnetic platforms allowing them to defy gravity. They often find themselves starving as few food sources exist above Untaris.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cold Soul",
                Prompts = new[] { "cold soul" },
                Lines = new[]
                {
                    "A once legendary huntress that sought to harness elemental ice magic to create an unbreakable bow.",
                    "Although successful, she was cursed to wander the realms without ever knowing warmth again.",
                    "Her time cursed has made her cruel and bitter, looking to share her pain.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Corruption Phantom",
                Prompts = new[] { "corruption phantom" },
                Lines = new[]
                {
                    "That wretched scourge was a creation of Lord Ruthven, designed to destroy the wealth of knowledge stored here.",
                    "The infestation spread swiftly. Like most of Ruthven's magic, it siphoned the souls of those unfortunate enough to be here when the plague struck.",
                    "The eyes that sought knowledge, the lips that spoke truth, the hands that parsed pages, all were mercilessly removed to torment them further.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Copper Sentreenel",
                Prompts = new[] { "copper sentreenel" },
                Lines = new[]
                {
                    "Copper Sentreenels are a remnant of an ancient civilization that once lived on Katalund. They are unable to move and only exist to defend against intruders.",
                    "While little can be gleamed about Katalund's past the construction and metal used appears different from other Katalonian lifeforms. Its shape is not dissimilar to the sprite trees of our world, perhaps it once had a more natural origin and function.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Crab Sovereign",
                Prompts = new[] { "crab sovereign" },
                Lines = new[]
                {
                    "There exist royal lineages of giant crabs that rule over the common crab folk. However, in reality, the royalty is far removed from the lives of their subjects, instead being entrenched in constant, pointless political struggles.",
                    "Due to constant squabbling and betrayal between crab kin, the sovereigns often last no longer than a few days before their throne is usurped. As such, their royal history has never been accurately documented to date.",
                    "Having lost faith in their lords, the common crab folk await the day a true leader might rise who will bring them to victory over their sworn samurai enemies.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Crystal Entity",
                Prompts = new[] { "crystal entity" },
                Lines = new[]
                {
                    "The mystifying Crystal Entity rests deep in the realm's mantle, surrounded by precious stones of incomprehensible value.",
                    "The superstitious mushroom tribes worship it as a god of life, nurturing the fungal dwellers and promising the strength of flawless crystals to those who aid it.",
                    "The true nature of its existence is unclear, but it does indeed posess the power to construct sentient crystal servants mimicking the form of organic life.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Crystal Prisoner",
                Prompts = new[] { "crystal prisoner" },
                Lines = new[]
                {
                    "The Crystal Prisoner was once acclimated to a life of riches as the queen of the kingdom now known as the Shatters.",
                    "When the king was consumed by the Void Entity's influence, the royal guards made a shady deal with Bilgewater's crew to transport her to the mainland.",
                    "Her passage to the realm was safe, but she was soon captured by Oryx as she rode her steed further inland.",
                    "Although trapped inside a prison of her own queenly gemstones, some believe the void had already managed to taint her soul.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Crystal Worm Mother",
                Prompts = new[] { "crystal worm mother" },
                Lines = new[]
                {
                    "The crystal worms emerged from the depths of the mines after the mushroom tribes abruptly went feral.",
                    "Presumably designed as guardians of the Crystal Entity, the Crystal Worm Mother in particular is the last line of defense on the path to the deepest chamber.",
                    "Her segmented body was specifically built to ensnare and overwhelm invaders, but like all gemstones, it can be chipped away with determination and precision.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Crystal Worm Father/Dwarf Miner",
                Prompts = new[] { "crystal worm father", "dwarf miner" },
                Lines = new[]
                {
                    "The entrance to the abandoned dwarven mines was blocked off by the dwarves when they retreated. At the time, the mushroom tribes were appeased once the miners left.",
                    "Once Steamhammer realized how much valuable equipment had been deserted, he insisted on tearing down the barrier and reclaiming their property.",
                    "This ill-advised decision was quickly noticed by the mushroom tribes. Determined to keep people away for good, they have poured into the realm to keep wanderers far from the entrance.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cube Deity",
                Prompts = new[] { "cube deity" },
                Lines = new[]
                {
                    "A Cube God that has ascended by acquiring more surface area.",
                    "The many cracks and crevices of the ocean floor make it ideal for this.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cube God",
                Prompts = new[] { "cube god" },
                Lines = new[]
                {
                    "At a fundamental level beyond your comprehension, our realm is made up of cubes which act as the building blocks of both organic and inorganic matter.",
                    "As such, cubes are a vital part of existence itself, even for the gods. Oryx had once attempted to enlarge individual cubes to assemble overwhelmingly large titans.",
                    "He was able to grow the cubes, but putting them together again is a nearly impossible feat of magic. Disappointed, the Mad God left behind hordes of sentient squares.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cursed Fruit",
                Prompts = new[] { "cursed fruit" },
                Lines = new[]
                {
                    "The now aptly named Cursed Fruit is a set of flowering plants indigenous to the region that preceded the Sulfurous Wetlands.",
                    "In spite of the change in environment, most of the fruit species seem to retain the medicinal properties they were once famed for.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Daichi",
                Prompts = new[] { "daichi", "daichi the fallen" },
                Lines = new[]
                {
                    "Daichi leads the monk clan dwelling among the realm's mountain peaks. He sacrifices the souls of anyone who would dare trespass upon his temple to the demon lord Xil.",
                    "These demonic dealings got him exiled from the brotherhood he once belonged to, permanently marking him with his disgraced title.",
                    "He is now only served by his loyalists who renounced their former monasticism and pledged servitude to Xil.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dancer Miko",
                Prompts = new[] { "dancer miko" },
                Lines = new[]
                {
                    "One of the original students of the danmaku dance, Miko is a powerful spirit who can channel the energy of nature.",
                    "This connection with nature brings a sense of fresh effervescence to all of her performances.",
                    "She performs every night at her village's festival in order to appease the spirits that gather there.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Davy Jones",
                Prompts = new[] { "davy jones" },
                Lines = new[]
                {
                    "Much about Davy Jones, the immortal pirate's devil, is superstitious legend. He was indeed a flesh-and-blood pirate however, and a great enemy to Oryx.",
                    "Jones's endless piracy threatened the influx of alcohol needed to satisfy Oryx, so a battle of the seas was waged, ending with the ruination of Jones's ship.",
                    "The sunken vessel was dragged into a lake on top of a mountain in mockery, but the crew's souls were bound to the wreckage and doomed to sail forevermore.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Decaract",
                Prompts = new[] { "decaract" },
                Lines = new[]
                {
                    "Oryx crunched the numbers and figured that if a creation with five towers kills some people, then a creation with ten towers should kill twice as many people. Thus the Decaract was born.",
                    "The Mad God's math was blatantly wrong, but not in the way anyone expected. In fact, his new creation was so unimaginably effective at killing that Oryx was unable to tell what was happening.",
                    "He had to deliberately weaken his own murderous masterpiece just so he could decipher what made it so potent in the first place. He has yet to replicate its success.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Desire Troll",
                Prompts = new[] { "desire troll" },
                Lines = new[]
                {
                    "Desire Trolls are mythical beings said to toy with the hopes and dreams of those who cross them.",
                    "Their mischievous spells tamper with the vision of others, causing figments of their imagination to seemingly materialize before them.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dirge",
                Prompts = new[] { "dirge" },
                Lines = new[]
                {
                    "Dirge was a leader of the necromantic organization assembled for research in the Lost Halls.",
                    "He specialized in light magic, essential for keeping souls alive during the transition period when they lack a body.",
                    "After the Void Entity took control of the Marble Colossus, he and his four remaining associates retreated beneath the facility to hide from the calamity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dreadstump",
                Prompts = new[] { "dreadstump", "dreadstump the pirate king" },
                Lines = new[]
                {
                    "Once the most dreaded pirate that has ever put a sail to the wind, Dreadstump has become quite complacent wasting away in his hideout.",
                    "He was responsible for extorting liquor as Oryx's tax, but was found drinking it.",
                    "Oryx created the Hermit God to protect his endangered supply of booze from him.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Drummer Kaguya",
                Prompts = new[] { "drummer kaguya" },
                Lines = new[]
                {
                    "One of the original students of the danmaku dance, Kaguya is a powerful spirit whose drums control the weather and are capable of summoning bolts of lightning.",
                    "Her fierce cries have led some to believe that she is born of the thunder itself.",
                    "She performs every night at her village's festival in order to appease the spirits that gather there.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "El Dorado",
                Prompts = new[] { "el dorado" },
                Lines = new[]
                {
                    "El Dorado was discovered when Xolotl's tribe first entered the Secluded Thicket. The first tribesman to touch it died instantaneously, leading them to believe it was a treasure from the gods.",
                    "The cursed statue actually came from an extremely primitive civilization many millennia ago, though the intricacy of its carvings rivals even the art of modern sculptors.",
                    "Due to the severity of its mystical curse, it has never been moved from the place at which it was first found. Even the temple it rests in was built around the statue.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Esben the Unwilling",
                Prompts = new[] { "esben the unwilling" },
                Lines = new[]
                {
                    "Esben was a shaman of a long forgotten frost tribe during the realm's great ice age.",
                    "He ventured into the Ice Cave to perform a traditional burial ceremony on the graves of fallen tribe members, but became lost as glacial movements distorted the cavern's layout.",
                    "Desperate for a way out, he used a forbidden ritual to summon a dark spirit. His feeble body was seized by the spirit as a vessel, denying him the mercy of death for eons.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ethereal Shrine",
                Prompts = new[] { "ethereal shrine" },
                Lines = new[]
                {
                    "Within the realm, there exists both discordant spirits and harmonious spirits. Due to their mostly passive nature, harmonious spirits were seldom encountered by mortals - until very recently.",
                    "A great migration has occurred in the Realm, and thousands of wispy, floating lights have descended upon the land, always traveling but with no cohesive destination.",
                    "In the midst of this change, a ghostly shrine has quietly appeared in the Realm. It serves as the border between the ethereal and the physical, and links to a far away foreign land. Perhaps its appearance within the realm is a result of the frequent crossings that have been occurring recently.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Evil Chicken God",
                Prompts = new[] { "evil chicken god" },
                Lines = new[]
                {
                    "The Evil Chicken God is neither evil nor a god. Oryx only labels it as such to intimidate new adventurers.",
                    "Oryx is continually perplexed by how many heroes have the bravery to face the fearsome fowl head-on.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Factory Control Core",
                Prompts = new[] { "factory control core" },
                Lines = new[]
                {
                    "The Control Core is the most powerful self-improving artificial intelligence the Kogbolds have ever created. Its original purpose was to find ways to improve life for the feeble Kobolds who built it.",
                    "As generations passed from its creation, the Kobolds grew to revere this machine as their god, unquestioningly following its every directive.",
                    "The Core commanded its followers to leave behind their frail mortal bodies in exchange for artificial ones, creating the Kogbolds that exist today.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Feargus",
                Prompts = new[] { "feargus", "feargus the obsidian dragon" },
                Lines = new[]
                {
                    "In an effort to challenge Limon's authority, Oryx captured a Darkness Sprite and fused it with the body of a fabled dragon",
                    "Oryx has personally bred the captive dragon to obey his commands so that he may establish control over the elements.",
                    "The sprite trapped inside yearns to reunite with its original body, now an aimless soul without a host.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "F.E.R.A.L.",
                Prompts = new[] { "f.e.r.a.l" },
                Lines = new[]
                {
                    "The F.E.R.A.L. is one of Dr. Terrible's most successful organic creations. Commissioned by Oryx as a pet, it sustains itself from the very essence of Oryx's rage rather than physical food.",
                    "This has led to several curious side effects in the creature, including limited psychic powers and the ability to generate energy from within itself.",
                    "Although the Mad God is not completely uncaring, he never sets the creation loose. Oryx instead hopes the mad scientist can someday harness these powers for himself.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Flying Behemoth",
                Prompts = new[] { "flying behemoth" },
                Lines = new[]
                {
                    "It is not unusual for the creatures of the Carboniferous to be large, however the size of this gigantic beast seems to defy all laws of nature.",
                    "A whirl of its wings creates gusts of wind so fierce it is able to influence the surrounding weather. The tornadoes found around the nests of these behemoths are a consequence of this phenomenon.",
                    "These massive eggs must be incubated for years before hatching. This would be a severe weakness of the Behemoth, if it were not for the rock-hard exterior of the shell preventing predators from breaching it.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Fountain Spirit",
                Prompts = new[] { "fountain spirit" },
                Lines = new[]
                {
                    "The living spirits offered in the fountain of the Magic Woods breathed life into the waters.",
                    "Dozens of souls became a single entity allowing the humans to transform into ageless fairies.",
                    "In doing so, they forfeited their independent consciousness in favor of the fountain possessing all of their combined spirits.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Frimar",
                Prompts = new[] { "frimar" },
                Lines = new[]
                {
                    "Aspirant to Bes, Frimar passed the time trapped in a glacier by practicing all of his idol's moves.",
                    "The eons spent in the Ice Tomb allowed him to fully master the abilities of the old god he admired.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Gaius",
                Prompts = new[] { "gaius" },
                Lines = new[]
                {
                    "Gaius was a leader of the necromantic organization assembled for research in the Lost Halls.",
                    "He specialized in electric magic, an element vital in the process of connecting a soul to an empty host.",
                    "After the Void Entity took control of the Marble Colossus, he and his four remaining associates retreated beneath the facility to hide from the calamity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Geb",
                Prompts = new[] { "geb" },
                Lines = new[]
                {
                    "Along with Bes and Nut, Geb is one of the oldest deities in the realm. In ancient times, he was a god of the earth.",
                    "As time passed, they were slowly forgotten and abandoned by most worshippers. Angered by this betrayal, the trio became wrathful.",
                    "To prevent the old gods from clashing with the new, their former acolytes now perform inhibition ceremonies on sarcophagi, trapping them in the sands of time.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Genie",
                Prompts = new[] { "genie" },
                Lines = new[]
                {
                    "Genies are wise, ancient spirits that were often revered for their power in the time of the old gods.",
                    "Others vied to claim this power for themselves by using magical lamps of unblemished bronze to capture them, resulting in the myth of wish-granting genies.",
                    "Though they lack that ability, they're more than willing to reward anyone who frees them from their prison, provided they are deemed worthy.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ghost Bride",
                Prompts = new[] { "ghost bride" },
                Lines = new[]
                {
                    "Brutally cut down and murdered on the day of her wedding, the soul of the Ghost Bride remained sorrowful even in the afterlife.",
                    "Although tragic, this injustice made her spirit an ideal candidate for serving as the arbitrator of fate.",
                    "She reluctantly acts as a judge of which lives deserve to be remembered with glory, hoping to one day reunite with her would-be husband in the afterlife.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ghost Ship",
                Prompts = new[] { "ghost ship" },
                Lines = new[]
                {
                    "The Ghost Ship is the accursed vessel captained by the great Davy Jones. It was once the prized flagship of the Royal Navy, but was commandeered by Jones's men.",
                    "The ship inscribed an immortal legacy of terror, but was eventually sunk and dragged out of the seas by Oryx's forces in revenge for stalling his alcohol supply.",
                    "The ship was doomed to float about in a small lake atop a mountain, with the crew's souls bound to its deck in sheer loyalty to their captain.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Giant Crab",
                Prompts = new[] { "giant crab" },
                Lines = new[]
                {
                    "Giant Crabs have been the sworn enemy of the samurai since ancient times. Many legendary battles took place between daring samurais and the giant enemy crabs.",
                    "With their wakizashis, the samurai were able to expose the weak points of the crabs for massive damage.",
                    "The ancestors of these giant enemy crabs have not forgotten what the samurai did to their legacy. To this day, they swear revenge upon those who deprived the crabs of their honor.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Giant Oryx Chicken",
                Prompts = new[] { "giant oryx chicken" },
                Lines = new[]
                {
                    "Seeking a way to weaken Oryx remotely, the wizards and sorcerers of the Nexus came together to reverse engineer pet-stasising magic for use against the Mad God.",
                    "The project was a success, but since transformative magic requires such immense energy, the spell can only be activated once a year for a brief period of time.",
                    "Oryx is still a remarkable gladiator even in this form, but due to his secret fear of chickens, this ordeal is deeply traumatizing for him.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Gigacorn",
                Prompts = new[] { "gigacorn" },
                Lines = new[]
                {
                    "Fables tell of Gigacorns once being used as the steed of choice for military generals, but were hunted to near extinction by rival barbarians.",
                    "The survivors of the species were sent to gradually repopulate in the Candyland, a place seldom touched by hunters at the time.",
                    "The imposing might of Gigacorns serves to remind predators of their illustrious history as powerful war horses.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Glacius",
                Prompts = new[] { "glacius" },
                Lines = new[]
                {
                    "Aspirant to Geb, Glacius passed the time trapped in a glacier by practicing all of his idol's moves.",
                    "The eons spent in the Ice Tomb allowed him to fully master the abilities of the old god he admired.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Glitch",
                Prompts = new[] { "the glitch" },
                Lines = new[]
                {
                    "GEDPOSEKXBBJKGJPSUSPFRSJJQKBWSDQEZQVONSDDUZ",
                    "XCRXMSHLZLOEVCTTMRSNTVTDRBQGSWWPSQYAVUGG",
                    "HPMQUXAIZRRAKIWXKEQOCPHPFMKUNMHPSPIIBTJJKHP",
                    "FKWXCDHLUMDHPOPRGDURNPADRBCLXTCTUMYNLBLITRXFCZDSWUSVDLM HTZHQ",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Golden Oryx Effigy",
                Prompts = new[] { "golden oryx effigy" },
                Lines = new[]
                {
                    "The Golden Oryx Effigy was erected by a gang of bandits after Oryx had discovered their hideout.",
                    "The thieves were crafty and fed into Oryx's ego by creating a golden monument in his image, convincing him to turn a blind eye.",
                    "The hollow effigy was briefly inhabited by the Void Entity, but proved too weak to use as a vessel. A fragment of aimless life essence remains inside.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Golden Sphinx",
                Prompts = new[] { "golden sphinx" },
                Lines = new[]
                {
                    "Golden Sphinxes are a species manufactured on Katalund. They have been created to control and manage factories.",
                    "Their ability to control and direct fellow machines give Golden Sphinxes a noticeable tactical advantage. It is equipped with four reaper drones likely as a form of self-defense.",
                    "Their behavior and name brings to mind the Mad God's own Grand Sphinx. It is remarkable and stimulating to document cultural similarities across two completely different planets.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Grand Sphinx",
                Prompts = new[] { "grand sphinx" },
                Lines = new[]
                {
                    "The Grand Sphinx was once the herald of the old gods, Bes Nut, and Geb. Its presence in the realm signalled a demand of sacrifice from the trio.",
                    "It was crafted as a gift from their worshippers and brought to life as a servant, but in their hubris, the enchantment simply specified that it serve the realm's ruler.",
                    "As the old gods faded and Oryx later became the sovereign ruler of the realm, the Grand Sphinx was bound to serve its new master.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Grave Caretaker",
                Prompts = new[] { "grave caretaker" },
                Lines = new[]
                {
                    "The Grave Caretaker is a humble servant of Skuld, guiding the souls of the forgotten to their final rest.",
                    "When a deceased spirit is deemed neither too good nor too evil to deserve any type of afterlife, they are led to an eternity of empty nothingness.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Gulpord the Slime God",
                Prompts = new[] { "gulpord the slime god" },
                Lines = new[]
                {
                    "The magic residue of the countless spells cast throughout the realm has seeped into the ground over time, often penetrating deep enough to fall into the sewers.",
                    "This indeterminable mixture of various forms of magic combined inside the putrid sewer sludge, granting sentience to an unholy abomination.",
                    "The Slime Gods of the realm originate from the same mire as Gulpord, but have turned brown from picking up other filth as they shamble around.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Heartbat",
                Prompts = new[] { "heartbat" },
                Lines = new[]
                {
                    "Heartbats are a native species of Forax. They use the loud sound caused by their wings to identify the environment.",
                    "The sound a Heartbat makes can be deafeningly loud but it will not stop until it dies. They must keep flapping their wings to keep their heart working.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Heart of the Wetlands",
                Prompts = new[] { "heart of the wetlands" },
                Lines = new[]
                {
                    "The Heart of the Wetlands once towered over the center of the village now known as the Sulfurous Wetlands.",
                    "It was an ordinary willow tree with a network of roots that spread to unimaginable lengths. As a result of this, it was a prime convergence point for Lord Ruthven's corruption spells and now stands as an ominous reminder of what once was.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Hermit God",
                Prompts = new[] { "hermit god" },
                Lines = new[]
                {
                    "The Hermit God was a joint creation by Thessal and Oryx. Though the two would not typically consider each other allies, the agreement benefited both.",
                    "For Thessal, it protected her ocean from the sailors and fishermen who threatened her kind. For Oryx, it defended his mass shipments of liquor from pirates.",
                    "While the Royal Cnidarian surrounds the realm's waters with impassable barriers of electricity, the Hermit God ensures no unapproved vessels can cross the seas.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Horrific Creation",
                Prompts = new[] { "horrific creation" },
                Lines = new[]
                {
                    "The Horrific Creation is a creature given life by Dr Terrible. It was created out of pet fusion technology to be an obedient servant of his own likeness.",
                    "Many of his attempts would eventually deform and turn into monsters. The Horrific Creation in particular was too powerful and had to be sealed in a hidden room.",
                    "The Horrific Creation still appears to care deeply for its creator, in spite of its circumstances.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ivory Wyvern",
                Prompts = new[] { "ivory wyvern" },
                Lines = new[]
                {
                    "Oryx experimented with creating a fifth elemental dragon to control non-elemental magic.",
                    "He fused a Magic Sprite into a newly captured dragon, but since it was not born of stone like the other four, it went rogue.",
                    "After breaking free from Oryx's control, the masterless dragon sought to hoard not just riches, but the powers of his brethren.",
                    "By inheriting all four dragon souls, the Ivory Wyvern could wield all four elements and control the land without Oryx or Limon to stop him.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Jade Statue/Garnet Statue",
                Prompts = new[] { "jade statue", "garnet statue" },
                Lines = new[]
                {
                    "To prevent wanderers from trespassing into their sanctum, Daichi's clan excavated their mountain to mine precious minerals.",
                    "Jade and garnet, gems believed to be sacred by the monks, were abundant throughout the mountain's maw.",
                    "With the aid of Xil's demonic powers, the minerals were molded into two guardians to protect the temple's gates.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Janus the Doorwarden",
                Prompts = new[] { "janus the doorwarden" },
                Lines = new[]
                {
                    "The Court of Oryx was created to allow Oryx's shadowy cabal to meet more easily, but it needed a guardian to keep unwanted mortals out.",
                    "Oryx, in a drunken stupor, pulled the door leading to the court out of the stone walls and breathed sinister life into it, turning it into Janus the Doorwarden.",
                    "Oryx sealed Janus itself behind a wall of stone to be safe, although as a god of doorways it can easily pry the wall open should some intruders vandalize the castle.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Jewel Angler",
                Prompts = new[] { "jewel angler" },
                Lines = new[]
                {
                    "Sunken ships resting in the Deep Sea Abyss hide lost treasure. However, these ships are also home to the sea life residing in this deep zone of the ocean.",
                    "In the darkness of the depths, Jewel Anglers exploit the presence of the glittering treasure to lure in unsuspecting prey. They decorate themselves with the finest jewelry from the stashes as a part of their tactic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Jon Bilgewater the Pirate King",
                Prompts = new[] { "jon bilgewater the pirate king" },
                Lines = new[]
                {
                    "With the death of Davy Jones and the acedia of Dreadstump, a new pirate king clawed his way to the top.",
                    "Bilgewater succeeded where others have failed, since his endless supply of beloved parrots were capable of transporting contraband without the knowledge of Oryx.",
                    "His signature firearm style of wielding several unnecessarily large cannons at once is highly unorthodox, but pirates largely regard it as innovative and effective.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Killer Bee Queen",
                Prompts = new[] { "killer bee queen" },
                Lines = new[]
                {
                    "Possibly the greatest mistake out of the entire pantheon of great mistakes made by Dr. Terrible was the creation of the Killer Bee Queen.",
                    "Tasked with making Hives more impenetrable from adventurers, he had experimented with Pure Evil, the concentrated darkness that inundated the Void.",
                    "The Queen Bee, consumed by Pure Evil, became the puppet of a much greater diabolical force.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Kitsune Umi",
                Prompts = new[] { "kitsune umi" },
                Lines = new[]
                {
                    "Kitsune Umi is the goddess of fire and revelry, the last of a long line of heavenly deities presiding over the Eastern lands long before the age of Oryx.",
                    "She is most well known for inventing the dance known as danmaku. Through her time as a master of the arts, she has taught a few lucky humans the coveted spiritual dance.",
                    "She is often seen hiding in plain sight as a regular villager and loves to trick and play with unsuspecting visitors to her little village.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Kogbolds",
                Prompts = new[] { "kogbolds" },
                Lines = new[]
                {
                    "The Kobolds were an old race which excelled in mining and tinkering. However, they were cursed with very weak bodies and tragically short lifespans.",
                    "Faced with the strength of other ancient races, many were killed or brought into servitude. Eventually, this led to the remnants of their race receding deep underground in hiding.",
                    "More recently, they have resurfaced as Kogbolds. While they may still appear living creatures on the surface, beneath their artificial skin lies nothing but metal components and gears.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lair Spectral Skeleton",
                Prompts = new[] { "lair spectral skeleton" },
                Lines = new[]
                {
                    "The Spectral Skeleton of the Undead Lair is a curious case, seeming to defy all current understanding of undead creatures and the very concept of the afterlife.",
                    "By somehow being both a skeleton and a ghost simultaneously, he has achieved an extremely rare form of double undead status.",
                    "This esteemed position grants him great privileges among his undead peers, but left even the greatest scholars of this library scratching their heads.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Legion General",
                Prompts = new[] { "legion general" },
                Lines = new[]
                {
                    "A key officer during Oryx's initial conquest of the Realm, this imposing general distinguished himself as a potent military force through his versatile skill with various forms of weaponry.",
                    "However, he has since been sidelined with more novel duties, such as hunting down and quashing the Insurgent Rebels. However, the guerilla tactics of the resistance group continue evade his grasp.",
                    "Although he considers himself Beisa's rival, the competition remains a one sided endeavor. Nonetheless, the general seeks the day he is able to return to his former glory.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Leprechaun",
                Prompts = new[] { "leprechaun" },
                Lines = new[]
                {
                    "Leprechauns are elusive aes sidhe, a race of solitary fairy-like creatures most well known for giving riches in exchange for freedom if captured.",
                    "They carry much thanks to their hyperspace hat, although it only works if no eyes are on them. Throwing treasure around is an effective distraction.",
                    "Teleportation is also possible by pulling themselves through their hat, and they are known to reappear in one of Oryx's many distilleries for a free drink.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Limon",
                Prompts = new[] { "limon", "limon the sprite goddess" },
                Lines = new[]
                {
                    "Limon is the mother of all sprites. Her sovereign control of the environment demands respect, even from her adversaries.",
                    "Even Oryx begrudgingly complies with Limon's requests to not excessively harm nature, for he knows that her full power being unleashed would be cataclysmic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Limoz",
                Prompts = new[] { "limoz", "limoz the viridian dragon" },
                Lines = new[]
                {
                    "In an effort to challenge Limon's authority, Oryx captured a Nature Sprite and fused it with the body of a fabled dragon.",
                    "Oryx has personally bred the captive dragon to obey his commands so that he may establish control over the elements.",
                    "The sprite trapped inside yearns to reunite with its original body, now an aimless soul without a host.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lord of the Lost Lands",
                Prompts = new[] { "lord of the lost lands" },
                Lines = new[]
                {
                    "Most of the civilizations formed during the realm's great ice age gradually evolved into more modernized kingdoms as the land became warm once again.",
                    "Those who refused to abandon the tribal ways of the frozen wilderness failed to keep up when the ice age came to an end.",
                    "Few remain from these societies. Those who do have been left to roam an unwelcoming world, and their former home is known only as the lost lands.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lord Ruthven",
                Prompts = new[] { "lord ruthven" },
                Lines = new[]
                {
                    "Lord Ruthven is an adept practitioner of the dark arts, specializing in magic which distorts or steals from the life essence of others.",
                    "He loyally serves Oryx, spearheading many of the Mad God's most wicked plans. It was him who created the very curse which brought this library to its knees.",
                    "Most famously, Ruthven is responsible for the supernatural phenomenon known as \u201clag.\u201d None know how this magic works, but it is wildly effective at killing.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lost Sentry",
                Prompts = new[] { "lost sentry" },
                Lines = new[]
                {
                    "After the cultists turned to using the souls of unwilling prisoners, golems became more resistant and aggressive.",
                    "The Lost Sentry is the only golem to ever escape the Lost Halls. It is inhabited by the spirit of the Red Outlaw, a notorious bandit of his time.",
                    "Although the Red Bandit is only concerned with maintaining his perfect track record of escaping every prison he has ever been in, the Spectral Sentry used the escape opportunity to guard the catacombs.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Malus",
                Prompts = new[] { "malus" },
                Lines = new[]
                {
                    "Malus led the White Titan project of the Lost Halls. He was an accomplished researcher into the art of infusing manmade golems with living souls.",
                    "He felt strong disdain towards the limitations set by the holy paladins guiding the project, eventually violating the restriction against using unwilling souls for infusion.",
                    "This made his spirit impure and unfit to be present when the Marble Colossus was to be activated. His folly was responsible for giving the Void Entity an opportunity to strike.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Mama Megamoth",
                Prompts = new[] { "mama megamoth" },
                Lines = new[]
                {
                    "Megamoths are a species endemic to the Forest Maze. Unlike most moths, they prefer shadowy canopies over bright lights.",
                    "This seclusion lets them far exceed the typical lifespan of other moths. Mama Megamoth in particular is responsible for multiple generations of children.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Man-eating Barnacle",
                Prompts = new[] { "man-eating barnacle" },
                Lines = new[]
                {
                    "Unlike typical filter feeding barnacles, this one has grown to the point where it proactively hunts its prey.",
                    "As a result, it only lightly attaches itself to surfaces so that it may resume its hunt.",
                    "Its appendages are covered in small spines, perfect for ripping flesh from bone.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Marble Colossus",
                Prompts = new[] { "marble colossus" },
                Lines = new[]
                {
                    "The Marble Colossus is the product of years of research and development for a perfect weapon against Oryx.",
                    "Like all golems, it is powered and operated by a soul inside of it. However, it was seized at the very last moment by the Void Entity and is now controlled by much darker forces than intended.",
                    "Should the weaponized titan ever make its way out of the Lost Halls, it would lay waste to the realm.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Marble Defender",
                Prompts = new[] { "marble defender" },
                Lines = new[]
                {
                    "The Marble Defender is one of the later iterations of the Marble Colossus, designed with an emphasis on protection rather than assaulting.",
                    "Inhabited by the spirit of a wise warrior, he witnessed the corruption of the Lost Halls when the Void Entity set his plan into motion.",
                    "As the cultists hid and the church leaders fled to seal the chambers, the Marble Defender knew he must be the one to keep the Marble Colossus locked up.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Masked Party God",
                Prompts = new[] { "masked party god" },
                Lines = new[]
                {
                    "The Masked Party God is Mixcoatl's brother, but their dramatically different lifestyle choices puts strain on the relationship.",
                    "While Mixcoatl trained vigorously to become an adept hunter and survivalist, his brother chose a life of luxury on a tropical island.",
                    "Although Mixcoatl resents the Masked Party God's slothfulness, Xolotl is surprisingly fond of his uncle's way of living.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Masquarerader",
                Prompts = new[] { "masquarerader" },
                Lines = new[]
                {
                    "Many squares and cubes present in the Third Dimension fight fire with fire, taking on the forms of those who have invaded their world in the past.",
                    "The transformations of Masquareraders, on the other hand, are inspired by various creatures present within the realm itself.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Master Rat",
                Prompts = new[] { "master rat" },
                Lines = new[]
                {
                    "The Master Rat is an enigmatic man whose life forever changed when he was turned into a rodent. His riddles are complex. But not without answer.",
                },
                OneOf = new[]
                {
                    "If you are asked \u201cHow do you like your pizza?\u201d, it is in your best interest to answer with \u201cExtra cheese, hold the anchovies.\u201d",
                    "If you are asked \u201cWhat is fast, quiet and hidden by the night? \u201c, it is in your best interest to answer with \u201cA ninja of course!\u201d",
                    "If you are asked \u201cWhere is the safest place in the world? \u201c, it is in your best interest to answer with \u201cInside my shell.\u201d",
                    "If you are asked \u201cWho did this to me?\u201d, it is in your best interest to answer with \u201cDr. Terrible, the mad scientist.\u201d",
                    "If you are asked \u201cWhat time is it?\u201d, it is in your best interest to answer with \u201cIt's pizza time!\u201d",
                },
            });
            Topics.Add(new Topic
            {
                Name = "MegaRototo",
                Prompts = new[] { "megarototo" },
                Lines = new[]
                {
                    "Rototos are the only organic species truly native to the Candyland. Their cutesy appearance may not seem authoritative, but they are actually lords of the sugary forest.",
                    "Usually content with a life of slumber, they only display their more aggressive traits when they feel their home is threatened.",
                    "It is possible that the rare Megarototos played a role in the creation of the Candyland, but they remain an elusive creature and are challenging to study.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Mixcoatl",
                Prompts = new[] { "mixcoatl", "mixcoatl the masked god" },
                Lines = new[]
                {
                    "Mixcoatl is a god of the hunt. When tribes arrived in his jungle, they were in awe of his hunting prowess and followed him with fierce loyalty.",
                    "Adopting both his hunting techniques and his iconic mask, Mixcoatl strongly influenced the culture of these developing tribes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Molek",
                Prompts = new[] { "molek" },
                Lines = new[]
                {
                    "In myths, Molek is said to be a demon who demands sacrifices to be thrown in his fires. However, this is little more than a fable.",
                    "His only true existence is an image made reality by the will of Malus. The force known as Azamoth brought this desire into the physical plane.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Murderous Megamoth",
                Prompts = new[] { "murderous megamoth" },
                Lines = new[]
                {
                    "The Megamoth species is native only to dense lowlands forests. They are considered an invasive species to the highlands.",
                    "Their presence in the Woodland Labyrinth was a test by wildlife researchers to see how the species would perform in a similar ecosystem at a much higher altitude.",
                    "Megamoths did not just survive, they thrived. The species quickly dominated the woods, turned predators into prey, and grew to previously impossible sizes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Neo Commander",
                Prompts = new[] { "neo commander" },
                Lines = new[]
                {
                    "Commander Calbrik angrily landed back on the realm with a combat suit capable of using neo energy to power itself.",
                    "Its capabilities are very reminiscent to the Mad God's own powers. Technology capable of such a feat prove them to be a civilization advanced beyond those known to the realm.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Neo Ptorgian/Neo Znorgian/Neo Waltan/Neo Shred/Neo Hunger/Neo Larveye/Neo Iron Titan/Neo Silver Walker",
                Prompts = new[] { "neo ptorgian", "neo znorgian", "neo waltan", "neo shred", "neo hunger", "neo larveye", "neo iron titan", "neo silver walker" },
                Lines = new[]
                {
                    "Some aliens from planets colonized by Commander Calbrik have been experimented on with the goal of developing powerful bioweapons.",
                    "Though they retain some degree of free will, these neo aliens live a life of captivity and are only released as they become needed.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Nightmare Colony",
                Prompts = new[] { "nightmare colony" },
                Lines = new[]
                {
                    "The nature of the parasites may be ambiguous, but it is clear that the Nightmare Colony is their root.",
                    "The fleshy amalgamation of appendages and maws controls the rest of the hive mind, though it is unclear if the organism is truly capable of thinking or feeling.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Nikao",
                Prompts = new[] { "nikao", "nikao the azure dragon" },
                Lines = new[]
                {
                    "In an effort to challenge Limon's authority, Oryx captured a Ice Sprite and fused it with the body of a fabled dragon.",
                    "Oryx has personally bred the captive dragon to obey his commands so that he may establish control over the elements.",
                    "The sprite trapped inside yearns to reunite with its original body, now an aimless soul without a host.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Null",
                Prompts = new[] { "null" },
                Lines = new[]
                {
                    "JZJVKQQOECYUAGLZMESIQZVFCVUWQOTYQSWINGVDTBFVBJONRTOIITGNWBTVCCOZECOZ",
                    "ZKERNRPRCWRLSZUSIAAOWKJJSKEOKRJRKINWOCITVGDR",
                    "AMODYQMHQHYXHPEULNWLHGCWUJTHJEEXRHHLKVQFGYFQUBSCNOQRXZGHLZITBBAPUH",
                    "LVPCLCZANVCPHSSZVJMXWKRWWOSMQNWKVTXQFEAQZ",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Nut",
                Prompts = new[] { "nut" },
                Lines = new[]
                {
                    "Along with Bes and Geb, Nut is one of the oldest deities in the realm. In ancient times, she was a goddess of the sky.",
                    "As time passed, they were slowly forgotten and abandoned by most worshippers. Angered by this betrayal, the trio became wrathful.",
                    "To prevent the old gods from clashing with the new, their former acolytes now perform inhibition ceremonies on sarcophagi, trapping them in the sands of time.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx",
                Prompts = new[] { "oryx", "oryx the mad god" },
                Confirm = "The story of the Mad God is longer than most others. Are you certain this is the tale you would like me to discuss?",
                Lines = new[]
                {
                    "Very well. Though much of the written documentation of Oryx's past has been erased out of resentment, my memory still serves.",
                    "Oryx began as a champion from the shattered kingdom, quickly gaining notoriety as a gladiator of unrivaled skill and might.",
                    "It was not long before his prowess as a warrior was known throughout the realm's many kingdoms. He was granted immense fame and power  by those who requested his service as a knight.",
                    "Oryx was satisfied for a time. Praise and adoration surrounded him from every corner of the realm, some even hailing him as a god among mortals.",
                    "This endless acclaim made him increasingly boastful. Coupled with his alcoholic tendencies, Oryx began to act irrationally, consumed by the fear of losing his status.",
                    "In his arrogance, he secretly turned to dark forces such as Shaitan and Lord Ruthven, the very adversaries he had become famous for defeating.",
                    "Together, they devised a wicked incantation which would forever change the realm and ensure Oryx's sovereignty remain untouched.",
                    "Traditionally, due to forces beyond the understanding of even the gods, those who fight for just and righteous causes are able to return from the dead after falling in battle.",
                    "Oryx's crowning achievement flipped this force on its head. Instead, any living being which fights against those who oppose Oryx's authority are granted this power to cheat death.",
                    "Those who stand up to his reign, such as yourself, have consequently inherited the curse of permanent death.",
                    "All who attempt to kill your kind are shielded by this enchantment, even those who do not necessarily align themselves as a direct ally of Oryx.",
                    "Oryx has henceforth beared the mock title of Mad God by your people, a final act of spite against his insatiable ego which cost the realm its freedom.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx Horde",
                Prompts = new[] { "oryx horde" },
                Lines = new[]
                {
                    "To commemorate his own self-declared month, Oryx wished to fight his opponents in the realm itself like old times.",
                    "Understanding the danger faced by going in alone, he instructed Craig to put together stone monuments of his minions to bring to life and fight alongside him.",
                    "The Mad God's own statue was to be infused with a small fragment of Oryx's soul, but Craig's inexperience with this technique rendered the spell imperfect.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx Puppet",
                Prompts = new[] { "oryx puppet" },
                Lines = new[]
                {
                    "To dazzle the Mad God and prove the worth of puppeteering, the Puppet Master specially built a puppet in Oryx's likeness.",
                    "He was immediately enthralled by the show, which depicted Oryx utterly annihilating an army of puppet heroes.",
                    "When Oryx ordered his minions to construct a theatre for the Puppet Master, he explicitly requested that his puppet have a room to itself.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx the Exalted God",
                Prompts = new[] { "oryx the exalted god" },
                Lines = new[]
                {
                    "Ah, the Exalted God. I must admit, I am surprised to see your kind even dignify him with that title.",
                    "Oryx would tell you that his exalted form is the result of his holy status, affirming himself as the realm's greatest god.",
                    "In truth, this exaltation comes from a twisted version of a far greater power. Intended to strengthen righteous heroes, he has managed to corrupt it for his own uses.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Pentaract",
                Prompts = new[] { "pentaract" },
                Lines = new[]
                {
                    "Oryx's spies sought to corrupt the realm's holy paladins after they refused to gaze upon an idol of the Mad God as worship.",
                    "The spies stationed five towers around the cathedral to coax the church leaders into a trap, promising the immortality of a god to those who entered. Some rejected the offer, but many defected.",
                    "The powers within did indeed grant limited immortality, but at the cost of reducing the paladins to lone eyes, a deliberate ironic punishment for their previous refusal.",
                    "Yes, I know what you are thinking, and I assure you there is no relation. I have existed far longer than them, and am quite content with my state regardless.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Permafrost Lord",
                Prompts = new[] { "permafrost lord" },
                Lines = new[]
                {
                    "One of the few pleasures of the undead dwarves of the highlands can enjoy is building snowmen in the mountains. Dwarves are natural born craftsmen, even when undead.",
                    "Ice is much sturdier than fresh snow, so the dwarves used frost magic to create a multitude of constructs and an icy titan meant to bring an endless winter upon the realm.",
                    "Oryx was none too pleased when the effects of this creation impacted his castle, so he scattered the Permafrost Lord's energy fragments among dozens of the snowy constructs.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Phaedra",
                Prompts = new[] { "phaedra" },
                Lines = new[]
                {
                    "Very few documents have it on record, but the necromantic organization of the Lost Halls was originally a team of seven leaders, not five.",
                    "I know little of what role Phaedra had among his colleagues, but he was a specialist in sickening magic.",
                    "He and Valus stood too close to the Marble Colossus when the Void Entity invaded. As soon as the rift opened, they were vaporized instantly.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Piratess",
                Prompts = new[] { "piratess" },
                Lines = new[]
                {
                    "The pirate clans are actually major advocates of women's rights and widely known to be one of the most progressive communities in the realm.",
                    "One would not expect these traits from a faction known primarily for slaughter and robbery, but they pride themselves on the concept of equal opportunity plundering.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tarul",
                Prompts = new[] { "tarul" },
                Lines = new[]
                {
                    "Tarul is an invasive species who arrived on Untaris from a large asteroid. The crash led to the destruction of Untaris.",
                    "This parasite has taken the remnants of the planet as its new host. It is the sole reason a place called Untaris still exists.",
                    "Despite having what appears to be a mouth, Tarul doesn't eat the remaining creatures instead preferring to absorb small asteroids.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Plague Doctor",
                Prompts = new[] { "the plague doctor" },
                Lines = new[]
                {
                    "The dawn of the Era of Kings and Mages saw the wrath of the old gods descend upon mortals. Pestilence was one of the many methods used by deities to punish those who turned away from worship.",
                    "During this period, a single doctor sought to treat and cure the masses who had been stricken with disease. His benevolent efforts spread throughout the lands, and he became viewed as a bringer of miracles in those times of uncertainty.",
                    "However, it would not be long before he too succumbed to the diseases plaguing mankind. Rumors say that in his desperation, he made a pact with unholy forces to forever seal the blights within his body, ultimately at the cost of his humanity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Polaris",
                Prompts = new[] { "polaris" },
                Lines = new[]
                {
                    "Aspirant to Nut, Polaris passed the time trapped in a glacier by practicing all of his idol's moves.",
                    "The eons spent in the Ice Tomb allowed him to fully master the abilities of the old god he admired.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Possessed Pumpkin",
                Prompts = new[] { "possessed pumpkin" },
                Lines = new[]
                {
                    "On one night of the full moon, Totalia, in her mischief, decided to play a trick on unsuspecting villagers.",
                    "Using her magic, she hexed a vegetable patch to give sentience to the pumpkins growing there. The villagers fled in terror as they were terrorized by Totalia's new creations.",
                    "These pumpkins now seek righteous revenge against humankind for all of the times they have been smashed, cooked, and eaten at their hands.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Prismimic",
                Prompts = new[] { "prismimic" },
                Lines = new[]
                {
                    "As one of many efforts to penetrate the realm's surface, the Crystal Entity designed the Prismimic for covert operations.",
                    "By studying various creatures, they can almost perfectly mimic their likeness. With this capability, the Crystal Entity hoped to silently replace much of the realm's population.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Pumpkin King",
                Prompts = new[] { "pumpkin king" },
                Lines = new[]
                {
                    "Contrary to what you might reasonably expect, there is absolutely no relation between the Pumpkin King and the Pumpkin Master.",
                    "Though the Pumpkin King fancies himself a king over a rather inconsequential matter, he is arguably more sane than the Pumpkin Master.",
                    "Quite a misfit among most of the graveyard's residents, although some say he was there before any others. For unclear reasons, he despises being called the Pumpking.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Pumpkin Master",
                Prompts = new[] { "pumpkin master" },
                Lines = new[]
                {
                    "The Pumpkin Master is a distant relative of the Puppet Master who became obsessed with jack-o'-lanterns instead of puppets.",
                    "Skuld could not help but be slightly impressed by his passion for all things Halloween, so she granted him a small plot of land in the cemetery.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Puppet Master",
                Prompts = new[] { "puppet master" },
                Lines = new[]
                {
                    "A former travelling act, the Puppet Master planted his feet in the realm after Oryx requested that he become this kingdom's jester.",
                    "Madly obsessed with the art of puppetry, he worked out a deal with Oryx to infuse his creations with living souls to enhance his performances.",
                    "In the afterlife, the Puppet Master bargained with a shadowy figure willing to reincarnate him with greater strength if he relinquished his army of puppet souls for the entity's own use.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Pyyr",
                Prompts = new[] { "pyyr", "pyyr the crimson dragon" },
                Lines = new[]
                {
                    "In an effort to challenge Limon's authority, Oryx captured a Fire Sprite and fused it with the body of a fabled dragon.",
                    "Oryx has personally bred the captive dragon to obey his commands so that he may establish control over the elements.",
                    "The sprite trapped inside yearns to reunite with its original body, now an aimless soul without a host.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Queen Bee",
                Prompts = new[] { "queen bee" },
                Lines = new[]
                {
                    "The Queen Bee is a magical matriarch who commands a hive's society with the Mellis Regalia, a set consisting of a royal scepter and orb.",
                    "Under threat of annihilation from Oryx, she had transformed her colony from a simple hive to a honey mine that works nonstop to provide mead for him.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ravenous Rot",
                Prompts = new[] { "ravenous rot" },
                Lines = new[]
                {
                    "While the Sanguine Forest is home to a vast selection of evolving microorganisms, this particular strain was exposed to Corruption and began proliferating at an alarming rate beyond the biome's own capacity to support life.",
                    "When a particular colony reaches critical mass, it develops the properties of a cancerous growth, consuming nearly all surrounding matter to fuel its proliferation. When the colony loses access to nutrients, it vacates its places of origin, discharging massive piles of decomposing biomass.",
                    "The stench of death and disease emanating from these ravenous colonies can be sensed from fields away. Terrifyingly, this might only mark the beginning of the horrific mutations to come.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Rock Dragon",
                Prompts = new[] { "rock dragon" },
                Lines = new[]
                {
                    "While Malphas secretly sculpted the dragon statues which would later be used as elemental hosts, a great deal of chiseled stone was left unused.",
                    "Not one to put any building material to waste, Malphas repurposed the fragmented rubble into an enchanted beast of many segments.",
                    "The Rock Dragon was too feral and uncontrollable to remain inside the lair, but it made for an effective deterrent from the outside.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Roonogian",
                Prompts = new[] { "roonogian" },
                Lines = new[]
                {
                    "Roonogians are a native species of Malogia. They may look nonthreatening from the outside but this could not be further from the truth.",
                    "One effective strategy to subdue a Roonogian would be to pick it up like a ball. Unfortunately the majority of Malogia's inhabitants are incapable of such a feat and have suffered as a result.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Royal Cnidarian",
                Prompts = new[] { "royal cnidarian" },
                Lines = new[]
                {
                    "The Royal Cnidarian's stingers are exceptionally powerful, capable of spreading electricity throughout miles of ocean water at once.",
                    "Oryx commissioned the great jellyfish to use this a means of locking those inside his realm. Swimming out too far would result in immediate electrocution.",
                    "Combined with the Hermit God preventing any ships from setting sail, the deadly duo has made it impossible to safely navigate the realm's seas.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sage Genji",
                Prompts = new[] { "sage genji" },
                Lines = new[]
                {
                    "One of the original students of the danmaku dance, Genji is a powerful spirit who is able to harness the unyielding power of water.",
                    "His movements are strengthened by the currents of the nearby river.",
                    "He performs every night at his village's festival in order to appease the spirits that gather there.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sandstone Titan",
                Prompts = new[] { "sandstone titan" },
                Lines = new[]
                {
                    "The colossal terracotta golem residing within the desert's ruins is the single greatest artifact of what used to take place within that shrine.",
                    "It serves as a vessel for spirits to freely interact with our mortal world. In essence, a very unrefined version of the practices that took place within the Lost Halls.",
                    "While its original purpose during the shrine's proper history is unclear, it would seem the spirits do not desire the events from the ruin's past to be repeated.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sentient Monolith",
                Prompts = new[] { "sentient monolith" },
                Lines = new[]
                {
                    "This monolith was erected by a long bygone society during a period in which the Daeva actively intervened in the mortal realm. It served as a monument of worship in reverence of their angelic guardians.",
                    "The surface of the monolith is etched with indecipherable cryptograms. These engravings appear to be imbued with a mysterious energy that grants the inanimate slab power and even a degree of sentience, allowing it to defend itself against vandals.",
                    "However, upon shortly reaching its zenith the civilization mysteriously vanished and all records of its existence have since faded from history bar the existence of the monolith. Sadly, none remain even within this vast library of knowledge.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Septavius",
                Prompts = new[] { "septavius", "septavius the ghost god" },
                Lines = new[]
                {
                    "Lord of the undead, Septavius uses the souls received from Skuld to create skeletons, vampires, ghosts, mummies, constructs and other reanimated monsters.",
                    "He was a distinguished combatant in his living days, proficient as both a mage and a marksman in the ancient kingdom he served.",
                    "His valiant spirit has persisted for centuries after his passing, making him an authority over fallen warriors.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Shadow Cube God",
                Prompts = new[] { "shadow cube god" },
                Lines = new[]
                {
                    "The Shadow Cube God was born from the Tesseract Goddess' shadow, functioning as a guardian against those who wished its master harm. Despite being a shadow, it curiously has mass.",
                    "Upon its destruction, many denizens of the Third Dimension may ascend to a higher dimension, gaining great power in the process.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Shaitan",
                Prompts = new[] { "shaitan", "shaitan the advisor" },
                Lines = new[]
                {
                    "Shaitan is Oryx's top advisor and one of his oldest allies. As king of the Djinn, his presence has been felt in the realm for many years.",
                    "To most, his life in the ever-changing state of fire is symbolic of his unstable nature and lack of trustworthiness.",
                    "Interestingly, his loyalty to Oryx is unwavering. It is believed that the two may have had dealings even before Oryx initially rose to power.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sigma Werewolf",
                Prompts = new[] { "sigma werewolf" },
                Lines = new[]
                {
                    "Werewolves have highly developed social hierarchies with clearly defined roles that their members adhere to. They often roam in packs to cover for their individual weaknesses.",
                    "The Sigma Werewolf, however, does not fit this mold. Having been shunned and outcast by werewolf society, it lives a life of complete solitude.",
                    "It has grown much larger and stronger than other werewolves while fending for its independent nature. It does not seek redemption from its brethren but instead continues on its stoic journey to seek further gains.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sinister Scarecrow",
                Prompts = new[] { "sinister scarecrow" },
                Lines = new[]
                {
                    "On one night of the full moon, Totalia, in her mischief, decided to play a trick on unsuspecting villagers.",
                    "Using her magic, she hexed a scarecrow to turn on its masters. Rather than scaring crows, it now harasses humans, pretending to be lifeless before startling them with abrupt movement.",
                    "However, it still remains nailed to its post with no agency to leave. To stave off loneliness, it has befriended the crows that gather on its shoulders.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Skuld",
                Prompts = new[] { "skuld" },
                Lines = new[]
                {
                    "Skuld is the master of the afterlife, ultimately deciding what is done with each passed soul.",
                    "Many are sent to Septavius or Malphas for use as undead minions or demons respectively.",
                    "However, the spirits of those who lead especially noteworthy lives of good or evil are taken by the Void Entity, facing a much more uncertain fate.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Skull Shrine",
                Prompts = new[] { "skull shrine" },
                Lines = new[]
                {
                    "A mystic once attempted to plant a cursed bloodstone in the heart of Oryx's Castle. The seer had used a twisted enchantment, causing the stone to burn the flesh of all who touch it.",
                    "Oryx caught her before she managed to escape the fortress. To punish this act of defiance, he used the bloodstone on its maker.",
                    "The mystic's charred cranium is now the centerpiece of the Mad God's prized Skull Shrine. Mockingly, the bloodstone was stuck inside the mystic's orb and crammed into her skull.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Snakepit Guard",
                Prompts = new[] { "snakepit guard" },
                Lines = new[]
                {
                    "Stheno's most impressive minion is a large red cobra, her designated guardian of the temple.",
                    "To dispose of any explorers raiding her domain, she rigged her guardian's room with deadly arrow traps.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Son of Arachna",
                Prompts = new[] { "son of arachna" },
                Lines = new[]
                {
                    "Arachna birthed thousands of daughters in her den, but only her very first child was a male.",
                    "At first, the spider queen took great pride in her son's might, but he soon became a threat to the rest of her children.",
                    "He was banished by his mother, left to fend for himself in the wild and create a family of his own.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Spoiled Creampuff",
                Prompts = new[] { "spoiled creampuff" },
                Lines = new[]
                {
                    "Candyland fairies have tried numerous times to bring various sweets to life for their entertainment, but their edible companions always go stale after a  few days.",
                    "The Spoiled Creampuff was no exception. As the pastries went sour, so did their attitudes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Stheno",
                Prompts = new[] { "stheno", "stheno the snake queen" },
                Lines = new[]
                {
                    "Unlike her sister, Stheno took to a more reclusive life in the depths of a ruined temple.",
                    "She lacks the raw power of Medusa, but her skilled handling of dual blades led Oryx to make her a general.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Stone Guardians",
                Prompts = new[] { "stone guardians" },
                Lines = new[]
                {
                    "Oryx invested far too many resources in creating over sixty identical suits of armor to adorn his castle rather than making any final defenses for his chamber.",
                    "To rectify this oversight, Oryx used the soul-channeling magic of golems to imbue two of the statues with the souls of his greatest lieutenants.",
                    "The Mad God had hoped for this magic to make them invincible inside their new stone bodies, but failed to realize that immortality and indestructibility are two very different matters.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Stygian Mirror",
                Prompts = new[] { "stygian mirror" },
                Lines = new[]
                {
                    "A cursed obsidian mirror made by the Infernal Ironsmith at the request of Malphas.",
                    "It was created as a means of turning the heroes' own darkness against them by conjuring dark reflections.",
                    "Despite being made of obsidian, it was too delicate to move anywhere outside of the Risen Hell.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Suesogian",
                Prompts = new[] { "suesogian" },
                Lines = new[]
                {
                    "Suesogians are a native species of Malogia. They are powerful creatures considered the kings of Malogia's animal world.",
                    "As you may surmise from a first impression, Suesogians will not hesitate to punch anything they see as lesser than themselves.",
                    "A fight between other creatures may often end pre-maturely if a Suesogian happens to be nearby. The attempts to escape often turn into deadly stampedes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Syogian",
                Prompts = new[] { "syogian" },
                Lines = new[]
                {
                    "Syogians are a native species of Malogia. They are primarily psychic creatures who would rather be left alone.",
                    "When a Syogian feels threatened they will use their psychic abilities to throw whatever is closest to them at their target. Despite their appearance they do not hesitate to whip up any nearby danger.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Swoll Fairy",
                Prompts = new[] { "swoll fairy" },
                Lines = new[]
                {
                    "Fairy wings are not particularly powerful, requiring their owners to remain very small and lightweight to fly effectively.",
                    "Living in an environment full of sugary sweets had an adverse on this goal, to say the least.",
                    "To compensate, the fae of the Candyland maintain an impressively rigorous workout regiment to strengthen their wings and sustain healthy muscle mass.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tawny Warg/Demon Warg",
                Prompts = new[] { "tawny warg", "demon warg" },
                Lines = new[]
                {
                    "Wargs were once a feared species of great wolves. Primitive legends depict them as terrors upon desert tribes, but they were slowly domesticated in later years.",
                    "A band of lesser demons possessed many of the realm's wild wargs to attack nomads, but missed the memo that the species had not been feared for a very long time.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tesseract Goddess",
                Prompts = new[] { "tesseract goddess" },
                Lines = new[]
                {
                    "Though it was nigh impossible to create great titans from the overgrown cubes as Oryx had hoped, he was able to bring a fourth-dimensional being, the Tesseract Goddess, into existence.",
                    "Being able to ascend to higher dimensions, she took residence in the Third Dimension where she commands an army of cubes against the realm.",
                    "Outside of the fourth dimension, the Tesseract Goddess' form is quite unstable. She is bound to her home dimension and must periodically return to avoid being undone.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tezcacoatl",
                Prompts = new[] { "tezcacoatl", "tezcacoatl the great basilisk" },
                Lines = new[]
                {
                    "Tezcacoatl is the oldest known basilisk in the realm. He has fought, survived, and outlived several generations who have tried to claim his head for glory.",
                    "The many attempts on Tezcacoatl's life have only made him stronger, as his skin becomes tougher with every cut and stab.",
                    "His thick skin is comparable to solid concrete. Even the highly resilient armor of most swordsmen cannot compete with the raw durability of Tezcacoatl's hide.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tin Cannon",
                Prompts = new[] { "tin cannon" },
                Lines = new[]
                {
                    "Tin Cannons are a species manufactured on Katalund. They are packed with destructive power ready to fire on any enemy.",
                    "Their treads was built to withstand the roughest terrains of Katalund allowing them to easily navigate the dunes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Appetizer",
                Prompts = new[] { "the appetizer" },
                Lines = new[]
                {
                    "Oryx values Bonegrind for both meat preparation and his work to control the chicken population, but the butcher's broader cooking skills leave much to be desired.",
                    "The Appetizer, or so he nicknames himself, is exceptionally skilled in culinary arts. Although the source of his ingredients is often illegitimate, the result is indeed appetizing.",
                    "As a personal project, the Appetizer is also determined to prove the quality of his cooking by finding ingredients tasty enough for even Oryx's pet to consume real food.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Bridge Sentinel",
                Prompts = new[] { "the bridge sentinel" },
                Lines = new[]
                {
                    "The stalwart sentinel positioned at the main gate of the Shatters was once the head of the royal guard.",
                    "He was among the first to sense something wrong with his lord. When the possessed king was finally ready to launch his assault on the realm, the sentinel knew what must be done.",
                    "As the crystal clear waters of the castle moat were devoured by a purple sea of Pure Evil, the sentinel jammed the drawbridge of his castle, locking the king inside.",
                    "The effort was not enough to prevent the villagers of the kingdom from being consumed, but he was at least able to stop his king from reaching the realm.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Forgotten King",
                Prompts = new[] { "the forgotten king" },
                Lines = new[]
                {
                    "The Forgotten King was once beloved by his people and widely respected by the other kingdoms of the realm.",
                    "His leadership skills were second to none, earning him many accolades as a firm but fair ruler which other kings should aspire to match.",
                    "But behind the scenes in matters known only by the few closest to him, he desired much more. He considered his island kingdom just a fraction of what he could accomplish with total control.",
                    "The elite royal army he assembled was not just for protection, it was designed for conquest.",
                    "This lust for power led him down a dark road which ultimately brought his kingdom to ruin, its name forever forgotten.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Keyper",
                Prompts = new[] { "the keyper" },
                Lines = new[]
                {
                    "The Keyper was once a talented delver, regarded highly among Steamhammer's Mining Co. and frequently managing major dig sites.",
                    "His profession only gave him a taste of the satisfaction he craved. He longed to explore beyond the realm into uncharted territories.",
                    "When he was left behind in the Crystal Cavern as the dwarves evacuated, he was brought before the Crystal Entity.",
                    "Impressively, the two managed to strike a deal. The dwarf would construct crystal towers throughout the realm, and in return the Crystal Entity would produce magic keys to anywhere he desired.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Thessal",
                Prompts = new[] { "thessal", "thessal the mermaid goddess" },
                Lines = new[]
                {
                    "Thessal is the ruler of the realm beneath the waves, but her kind had struggled to survive since mortals became capable of naval combat.",
                    "Her contact with the surface world is limited, but when Oryx came to her with a treaty for mutual protection, she agreed out of desperation.",
                    "With Thessal's dominion over sea monsters and Oryx's strengthening magic, the duo created the Hermit God to stop ships from ever setting sail again.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Thorned Drake",
                Prompts = new[] { "thorned drake" },
                Lines = new[]
                {
                    "The Thorned Drake is a subspecies of the fairly common Horned Drake.",
                    "Prolonged exposure over generations has forced the Horned Drakes once native to the Sulfurous Wetlands to evolve with stronger hides to both withstand the acidic swamp as well as the razor-sharp vegetation.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Towering Perfection",
                Prompts = new[] { "towering perfection" },
                Lines = new[]
                {
                    "Although Oryx's attempts to assemble the cubes had failed, many were able to coalesce into near invincible forms.",
                    "Unfortunately for them, they are prone to being toppled by the slightest hinderance in their way.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Treasurer Gemsbok",
                Prompts = new[] { "treasurer gemsbok" },
                Lines = new[]
                {
                    "Initially a wealthy emperor, Treasurer Gemsbok's insatiable greed led him to betray his own kingdom to join Oryx's rule willingly.",
                    "Impressed by the cruelty of this self-serving act, Oryx put him in charge of the financial affairs of the newly overtaken realm.",
                    "The few surviving kingdoms from the Mad God's rampage were brought to their knees through Gemsbok's oppressive taxes, crumbling any remaining economic structure.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Troll Matriarch",
                Prompts = new[] { "troll matriarch" },
                Lines = new[]
                {
                    "The hideous Troll Matriarch was once the joyful mother of the Ghost Bride. Overcome with grief at her daughter's murder, she stood by her tomb forever.",
                    "As the cemetery fell to decay, surrounding trees and vines became entwined in her still-living body.",
                    "She no longer remembers who she was. All she knows is that she must protect the soul of her lost child from anyone who would threaten her.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Twilight Archmage",
                Prompts = new[] { "twilight archmage" },
                Lines = new[]
                {
                    "The Twilight Archmage is the chief alchemist of the Shatters. Being extremely adept in both fire and ice magic, he trained the kingdom's mages for combat application.",
                    "When he heard of his king's aspirations for conquest, the archmage suggested that he commune with an entity from the dimension of lost souls to grant him otherworldly power.",
                    "I know not what the archmage intended with this recommendation, but his dealings in the dark arts indicate that he may have had more sinister motives for leading the king down this path.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Urgle",
                Prompts = new[] { "urgle" },
                Lines = new[]
                {
                    "One of Oryx's most abominable underlings is the Urgle, a grotesque creature put together using the severed limbs of many different beasts.",
                    "They have been known to prey on weak pets who have been heartlessly released into the wild after being deemed undesirable.",
                    "Their muscular exterior creates a shell around whatever pet they have ensnared with their traps. The tendrils inside feed off of the pet's life force, powering the rest of the fleshy monstrosity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Valus",
                Prompts = new[] { "valus" },
                Lines = new[]
                {
                    "Very few documents have it on record, but the necromantic organization of the Lost Halls was originally a team of seven leaders, not five.",
                    "I know little of what role Valus had among his colleagues, but he was a specialist in dark magic.",
                    "He and Phaedra stood too close to the Marble Colossus when the Void Entity invaded. As soon as the rift opened, they were vaporized instantly.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Void Entity",
                Prompts = new[] { "void entity" },
                Lines = new[]
                {
                    "The Void Entity is a tremendously powerful spirit of malice native to the Void, a dimension manifested by Pure Evil.",
                    "He is the spiritual embodiment of evil itself, but his raw form can only be sustained within the Void.",
                    "After many unsuccessful attempts to claim a suitable vessel in the realm, he nearly triumphed when managing to take control of the Marble Colossus, a weapon designed to counteract Oryx.",
                    "Within the confines of the Void, he has raised a hive mind of corrupt souls to act as an army and claim the life essence of others.",
                    "Unlike other foes, the Void Entity does not seek great riches or unchallenged authority. He is motivated purely by the desire to bring complete and utter annihilation to the realm.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Warped Ent Ancient",
                Prompts = new[] { "warped ent ancient" },
                Lines = new[]
                {
                    "Forests of Ent Ancients still populate the Realm to this day. Though sparsely grown, some Ent Ancients remained dormant for centuries in the Sulfurous Wetlands.",
                    "A synergistic connection with the Heart of the Wetlands' root network culminated in a more twisted and aggressive Ent Ancient.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Waste",
                Prompts = new[] { "waste" },
                Lines = new[]
                {
                    "Wastes are a native species of Forax. They are a form of goop that collect the remains of fallen creatures.",
                    "They emit a very strong smell that keeps other creatures at bay allowing them to gather from even the most dangerous of creatures.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Xolotl",
                Prompts = new[] { "xolotl", "xolotl the lightning god" },
                Lines = new[]
                {
                    "Xolotl is one of Mixcoatl's four hundred sons, though he quickly became considerably stronger than his father.",
                    "Despite his tribal nature, Xolotl's mastery of lightning caught the attention of the Mad God. Oryx recruited him as the official bounty hunter of his court.",
                    "His lightning assaults are used as a means of quickly dispatching foes at Oryx's command, making him a valuable asset.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Zombie Horde",
                Prompts = new[] { "zombie horde" },
                Lines = new[]
                {
                    "Limon pleaded with Oryx to do something more environmentally conscious with the dead bodies of mortals piling up throughout the realm.",
                    "The Mad God consulted Skuld on this matter. Together, they hatched the idea that there would be no greater opponent against your kind than yourselves.",
                    "Skuld's zombifying magic worked, leaving Oryx quite proud of his recycling efforts. Limon, on the other hand, was not thrilled to learn that Oryx's idea of going green related to skin tone.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Abyss of Demons",
                Prompts = new[] { "abyss of demons" },
                Lines = new[]
                {
                    "The depraved depths of the abyss were made by Archdemon Malphas. At first it was nothing more than a personal shelter, but it soon became the home of many demons.",
                    "The souls of the wicked are disposed of in the realm's lava fissures, left to endure an agonizing eternity together.",
                    "Strictly speaking, Archdemon Malphas is the ruler of these lesser demons since he created the chambers. But in reality, he suffers just as much as them.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ancient Ruins",
                Prompts = new[] { "ancient ruins" },
                Lines = new[]
                {
                    "The Ancient Ruins found within the realm's deserts predate even Oryx's rise to power within the realm.",
                    "They were once a shrine used to communicate with the world of spirits. However, these planes were never meant to link.",
                    "In a single catastrophic moment instigated from the other side, the shrine was detroyed, and all sources of natural life vanished with it.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Battle for the Nexus",
                Prompts = new[] { "battle for the nexus" },
                Lines = new[]
                {
                    "With the aid of a traitorous adventurer, Oryx managed to infiltrate the Nexus itself on one fateful day.",
                    "The Mad God took full advantage of this opportunity and struck the supposed safe haven with an ambush of unrivaled aggression.",
                    "Time quite literally stood still that day. The moment of this infamous event is still accessible by heroes daring enough to defend the Nexus itself.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Beachzone",
                Prompts = new[] { "beachzone" },
                Lines = new[]
                {
                    "Far off the realm's coasts is a tiny, tropical island so negligible that it does not appear on the maps of most cartographers.",
                    "It was a highly exclusive vacation spot for the elite classes of ancient times, but Oryx's reign drove out most noblemen.",
                    "Forgotten by all but the most determined explorers, it is now indefinitely reserved for just a single patron.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Belladonna's Garden",
                Prompts = new[] { "belladonna's garden" },
                Lines = new[]
                {
                    "Horrified by the careless treatment of the realm's flora, Belladonna escaped to an unharmed forest to shield herself with a thick wall of foliage.",
                    "But it was not enough. To strengthen the defenses, Belladonna embedded her roots into the soil to sprout a virtually impregnable tree barrier.",
                    "Now permanently stuck in her grove, she has had time for her loving heart to harden into intense hatred for all who recklessly stamp down upon her kind.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Candyland",
                Prompts = new[] { "candyland", "candyland hunting grounds" },
                Lines = new[]
                {
                    "Truthfully, none know exactly how the Candyland came to be. A completely edible biome defies all research in the rest of the realm.",
                    "The strange land was rarely trespassed in ancient times due to superstitions about its origin, causing the wildlife to massively overpopulate.",
                    "For this very reason, it has become a popular hunting spot in recent years.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cave of a Thousand Treasures",
                Prompts = new[] { "cave of a thousand treasures" },
                Lines = new[]
                {
                    "A group of skillful thieves gather in their cave of treasures to store the spoils of their heists.",
                    "The robbers thoroughly booby trapped the den to dissuade anyone from attempting to reclaim their stolen goods.",
                    "To further protect the hoarded riches, the crooks have gone to great lengths to make their hideout extraordinarily difficult to locate.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cnidarian Reef",
                Prompts = new[] { "cnidarian reef" },
                Lines = new[]
                {
                    "The Royal Cnidarian is invaluable to Oryx, as its electric jellyfish ensnare all trespassers moving in or out of the Realm's seas and imprisons them to await judgement.",
                    "However, the cnidarian had long suffered during the weekly machinations of Oryx's court, as it is 95 percent water and was drying out at each meeting.",
                    "A reef was created at the mouth of a great river to house the Royal Cnidarian. The outflow carries the electricity of its stingers, creating a swath of unnavigable seas.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Consolation of Draconis",
                Prompts = new[] { "consolation of draconis" },
                Lines = new[]
                {
                    "While Oryx was preparing the Lair of Draconis, he accidentally let keys to the dungeon fall into the hands of adventurers far earlier than he had planned.",
                    "He cursed the keys in a frantic attempt to keep his project concealed, causing the portals to lead to a decoy room instead.",
                    "Nobody was fooled.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Court of Oryx",
                Prompts = new[] { "court of oryx" },
                Lines = new[]
                {
                    "Oryx's court consists of his most valued and trusted allies.",
                    "Holding conferences in the same room proved difficult due to disputes in environmental preference, especially between Shaitan and the Royal Cnidarian.",
                    "As a compromise, Oryx commanded the first minion he saw to immediately reconstruct their living quarters and allow easy traversal for each court member.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cursed Library",
                Prompts = new[] { "cursed library" },
                Lines = new[]
                {
                    "This place was once the realm's hub of knowledge. History's finest researchers, educators, and philosophers gathered here in its prime.",
                    "Oryx saw this shared wisdom as a threat to his dominance, so he conspired with Lord Ruthven to launch a surprise attack.",
                    "The vicious curse you just fought back was the handiwork of the vampire lord, designed to eradicate this library and horrifically mutate those inside.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cultist Hideout",
                Prompts = new[] { "cultist hideout" },
                Lines = new[]
                {
                    "When researchers ran out of souls from voluntary donors, the necromantic cultists turned to imprisoned outlaws for additional souls.",
                    "Fearing pushback from the holy church leaders overseeing the project, the cultists put together a secret hideout further beneath the corridors for concealing their captives.",
                    "When the halls were overtaken by the Void Entity, the remaining necromancers were sealed inside and had to retreat to their hideout.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Davy Jones' Locker",
                Prompts = new[] { "davy jones' locker" },
                Lines = new[]
                {
                    "The sunken wreckage of Davy Jones' former flagship is still guarded by the ghosts of his loyal crew.",
                    "To protect their captain and his plundered loot, Davy's pirates locked most of the ship's cabins before fully submerging.",
                    "Davy Jones' watery grave was the push Oryx needed to convince other sailing marauders to take him seriously. The high seas have been his ever since.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Deadwater Docks",
                Prompts = new[] { "deadwater docks" },
                Lines = new[]
                {
                    "As Dreadstump became more interested with parties than piracy, Jon Bilgewater and his crew seized the opportunity to make a name for themselves.",
                    "For several years, Bilgewater's buccaneers ran an efficient smuggling syndicate carrying prohibited goods between their grotto and the kingdom now known as the Shatters.",
                    "Though they were caught by authorities on many occasions, they always managed to weasel their way out of any serious consequences.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Forax",
                Prompts = new[] { "forax" },
                Lines = new[]
                {
                    "Forax is composed mostly of acid water, engulfing the majority of its solid ground. Its lone moon travels unusually quickly through its orbit path, causing erratic and rapid changes in Forax's tides.",
                    "Its overwhelmingly hostile environment made the planet undesirable for most would-be invaders to even bother conquering.",
                    "Forax remained independent until Commander Calbrik, wanting only to add another notch to his belt, ended its freedom.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Forbidden Jungle",
                Prompts = new[] { "forbidden jungle" },
                Lines = new[]
                {
                    "Most residents living in the realm retreated to the Nexus during Oryx's uprising, but some refused to abandon their land.",
                    "The lack of societal structure led these small clans to become much more primitive, forming tribes in the shelter of the realm's dense jungles.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Forest Maze",
                Prompts = new[] { "forest maze" },
                Lines = new[]
                {
                    "Unlike most other landmarks in the realm's lowlands, the Forest Maze was not discovered for many years.",
                    "This allowed time for the creatures within to grow to monstrous sizes while lost goblins honed their combat abilities.",
                    "The monsters lure in adventurers with the fabled speed-enhancing plants found in the forest, hoping to slay them and steal their armor.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Fungal Cavern/Crystal Cavern",
                Prompts = new[] { "fungal cavern", "crystal cavern" },
                Lines = new[]
                {
                    "Steamhammer's Mining Co. began an ambitious operation to dig deeper beneath the realm than any humanoid had ever gone.",
                    "Surpassing even the depth of other subterranean manmade feats like the Toxic Sewers and Lost Halls, this enormous mineshaft extended nearly to Shaitan's personal domain.",
                    "But Steamhammer's gang pushed their luck and encountered an unexpected threat dwelling far beyond normal reach.",
                    "At first, the miners were able to make some amount of peace with the puzzling mushroom tribes. The dwarves were allowed to continue undisturbed and even engaged in some trade.",
                    "After a few weeks, the dwarves uncovered a chamber packed with more valuable ore than the entire realm had ever known to possess.",
                    "Eager to begin the haul, the dwarves started to chip away at the abundant crystals. But with a single strike of a pickaxe, the passive mushroom tribesmen were sent into a ravenous frenzy.",
                    "The miners were chased out of the cavern in a panic. Many were lost, and the survivors remained unsure of exactly what flipped a switch among the tribesmen.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Halloween Haunted Cemetery",
                Prompts = new[] { "halloween haunted cemetery" },
                Lines = new[]
                {
                    "In the years that the Haunted Cemetery was in operation, certain plots of land were never put to use.",
                    "After Skuld came to control the graveyard, she allowed the Pumpkin Master to use an undesirable part of the property for his own devices.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Haunted Cemetery",
                Prompts = new[] { "haunted cemetery" },
                Lines = new[]
                {
                    "Many years ago, adventurers such as yourself would commonly have their graves robbed by fellow explorers.",
                    "To prevent this desecration, body collectors would move the corpses of the most legendary heroes to an enclosed cemetery.",
                    "Grave robbery was eventually outlawed, so the graveyard fell to disuse. The heroic spirits littered within attracted Skuld, master of the afterlife, to take residence.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "High Tech Terror",
                Prompts = new[] { "high tech terror" },
                Lines = new[]
                {
                    "To house his unusual pet, Oryx uses a small laboratory in his castle to contain the F.E.R.A.L. and test its powers.",
                    "The test chamber is rigged with numerous other inventions of Dr. Terrible to experiment with the creature's interactions in a secure environment.",
                    "I am certain the acronyms assigned to these creations hold meaning, but their names elude even I. Perhaps they can still be discovered, but their inventor is especially secretive on this matter.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ice Cave",
                Prompts = new[] { "ice cave" },
                Lines = new[]
                {
                    "The frigid beasts that thrived during the realm's great ice age eons ago were forced to take shelter in forming caverns of pure permafrost.",
                    "As the frozen tundra began to melt, an elder shaman from one of the many wasteland tribes became lost in the caves while performing a burial ritual.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ice Tomb",
                Prompts = new[] { "ice tomb" },
                Lines = new[]
                {
                    "During a great ice age several millennia ago, three demigods found themselves trapped in a massive glacier.",
                    "Each lacking the full power of a god to free themselves, they bided their time by mimicking the ancient gods they idolized.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Katalund",
                Prompts = new[] { "katalund" },
                Lines = new[]
                {
                    "Katalund is a vast desert planet swallowed in its own toxic clouds. Only inorganic lifeforms make their home on its surface, rebuilding themselves from the scrap of an ancient civilization.",
                    "Commander Calbrik aims to build a mobile military base that would move within the pockets of breathable air, virtually unassailable thanks to the planet's natural defense.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Kogbold Steamworks",
                Prompts = new[] { "kogbold steamworks" },
                Lines = new[]
                {
                    "The Steamworks, home to the Kogbolds, is a city-sized factory which produces all manner of technology unlike anything within the realm.",
                    "Within live the Kogbolds, working to produce the secreations under the absolute command of the Factory Control Core residing at its center.",
                    "The factory's emergence within the realm has been signaled by expeditionary forces sent out to survey and subjugate other realm denizens.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lair of Draconis",
                Prompts = new[] { "lair of draconis" },
                Lines = new[]
                {
                    "The Lair of Draconis was once the subject of fables, tales which told of four fearsome dragons made of stone and brought to life with forbidden enchantments.",
                    "The dragons did exist in actuality, but they were not truly living as the fables described. Malphas had in fact created them many decades prior.",
                    "When Oryx found the lair of these dragons, he deemed their soulless husks perfect test subjects for fusion with elemental sprites.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lair of Shaitan",
                Prompts = new[] { "lair of shaitan" },
                Lines = new[]
                {
                    "The scorching hot domain of Shaitan is located extremely close to core of the realm. Even most demons find the heat of his lair to be unbearable.",
                    "It is in those fires that the Skull of Endless Torment was crafted, a monument to the pain that his victims may endure.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lost Halls",
                Prompts = new[] { "lost halls" },
                Lines = new[]
                {
                    "Oryx's takeover of the realm resulted in many different efforts to reclaim the land. While fighters such as yourself attacked directly, researchers explored more scientific solutions.",
                    "To safely conduct research inside the realm, an enormous network of experimentation rooms were built deep underground, spanning almost the entire realm.",
                    "Highly unethical tests took place in the now abandoned halls. Documentation in this library is limited, but I believe written texts with greater detail exist somewhere in this world.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Mad God Mayhem",
                Prompts = new[] { "mad god mayhem" },
                Lines = new[]
                {
                    "To lure adventurers into the chamber of his special creation, Oryx constructed simulacrums of past foes with the enticing offer of three mighty abilities.",
                    "The enemies are nothing more than the mirror images of the monsters they represent, but like Oryx's own simulacrum, the threat they pose is very real.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Mad Lab",
                Prompts = new[] { "mad lab" },
                Lines = new[]
                {
                    "The Mad Lab was transported from a dimension far removed from ours. The methods of alchemy practiced within are unlike any other known science.",
                    "The technology stolen from the laboratory was eventually repurposed to transform passive creatures into powerful sidekicks.",
                    "The pets your kind uses as allies would not be possible without Dr. Terrible's highly advanced scientific tools.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Magic Woods",
                Prompts = new[] { "magic woods" },
                Lines = new[]
                {
                    "A legendary guild once congregated at the heart of the Magic Woods in the pursuit of eternal life.",
                    "To preserve their spirits, they collectively gave their lives in the pure waters of a great spring.",
                    "Each member lives on as a fairy, but the lack of an independent consciousness has since caused them to forget their purpose.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Malogia",
                Prompts = new[] { "malogia" },
                Lines = new[]
                {
                    "Malogia is a planet not so different from our own, at least in terms of environment. The natives have only started to form some semblance of what you could call a civilization.",
                    "Despite being so primitive, they are deceptively ferocious in combat. Colonizing their planet was not as easy as Commander Calbrik anticipated, though he did ultimately prevail.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Manor of the Immortals",
                Prompts = new[] { "manor of the immortals" },
                Lines = new[]
                {
                    "As a reward for his continued service and loyalty, Oryx granted Lord Ruthven a stately manor in the same dark ocean as his own castle.",
                    "Ruthven was quick to populate it with his vampiric associates. The mansion became a center of activity for practicing the dark arts.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Moonlight Village",
                Prompts = new[] { "moonlight village" },
                Lines = new[]
                {
                    "The Moonlight Village is an old eastern fishing village, lying far away from the grasps of Oryx's rule. What lies here may be the spiritual remnants of a long, bygone culture of exquisite dance.",
                    "This village is not without its occupants - ethereal dancers of an ancient, and yet strangely recognizable art. Every night, a festival of remembrance is held to soothe any spirits that have wandered into the village.",
                    "However, what you might not realize is that their form of dance may be far more lethal than it appears.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Mountain Temple",
                Prompts = new[] { "mountain temple" },
                Lines = new[]
                {
                    "An order of monks hide among the realm's sheer cliffs to isolate themselves from Oryx's tyranny far below.",
                    "The pray to a powerful demon lord for protection and guidance. In exchange, they slaughter any living beings on the mountain and offer them as sacrifices.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ocean Trench",
                Prompts = new[] { "ocean trench" },
                Lines = new[]
                {
                    "Mermaids were long thought to be an extinct race, but they still exist in small numbers at the farthest depths of the ocean.",
                    "The extreme water pressure in the Ocean Trench kills most wildlife, but mermaids harness it to control the waves above.",
                    "When the mermaid population was higher, the Ocean Trench was the grave of many sailors lured to their demise by the singing sirens.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx's Castle",
                Prompts = new[] { "oryx's castle" },
                Lines = new[]
                {
                    "When Oryx first took control of the realm, he lived on the mainland. However, his minions were still quite weak at the time, leaving him too vulnerable to stay.",
                    "For protection, he transferred half of his militia to a large, faraway island and ordered to construct a mighty fortress for him.",
                    "To handle the inevitably high traffic of overseas liquor deliveries, Oryx's underlings installed four separate ports for incoming ships.",
                    "Unfortunately for Oryx, this glaring design flaw created several key entry points for invaders in his otherwise impenetrable fortifications.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx's Kitchen",
                Prompts = new[] { "oryx's kitchen" },
                Lines = new[]
                {
                    "Oryx's personal cooks have worked tirelessly to capture every chicken in the realm for his consumption.",
                    "The kitchen doubles as a prison cell for new adventurers who make their way through the storage room.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Oryx's Sanctuary",
                Prompts = new[] { "oryx's sanctuary" },
                Lines = new[]
                {
                    "For as much as Oryx values his own wine cellar, he recognizes the filthy mess it has become after years of invasions and reckless partying.",
                    "To satisfy his ego, he demanded a new chamber of his castle that he claimed would be more befitting of his splendor.",
                    "That private sanctuary, built into the cliffside of the Mad God's castle island, is where Oryx retreats in his rare moments of sobriety to scheme with his most sinister allies.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Parasite Chambers",
                Prompts = new[] { "parasite chambers" },
                Lines = new[]
                {
                    "None truly know where the parasites came from, not even I. They simply showed up one day in the realm, and their chambers were uncovered soon after.",
                    "The presence of infected adventurers within the catacombs suggests that they may have been lurking for far longer than people realized.",
                    "Some theorize that the chambers are actually the decrepit remains of a guild hall after something went terribly wrong, but this is pure speculation.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Pirate Cave",
                Prompts = new[] { "pirate cave" },
                Lines = new[]
                {
                    "Dreadstump's ragtag crew of pirates once ravaged the realm's shores. Reckless and consistently drunk, they one day crashed into an inlet on the shoreline.",
                    "The stranded swashbucklers used the wreckage of their galleon to assemble a makeshift network of wooden planks around the cove.",
                    "Over time, this improvised hideout earned a reputation among seafaring criminal circles as a safe haven for drinking, free from Oryx's oppression.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Puppet Master's Theatre",
                Prompts = new[] { "puppet master's theatre" },
                Lines = new[]
                {
                    "When the Puppet Master was asked to remain in the realm as Oryx's court jester, he requested that he be granted a theatre to host his plays in.",
                    "Oryx eagerly agreed and ordered his minions to begin construction immediately, so a large auditorium and numerous storage rooms were hastily built.",
                    "The Puppet Master regularly invites Oryx and his villainous colleagues to the threatre to watch his latest performances.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Puppet Master's Encore",
                Prompts = new[] { "puppet master's encore" },
                Lines = new[]
                {
                    "The Puppet Master granted the souls of his puppet collection to the Void Entity in the afterlife, and in return he was brought back much stronger than his former self.",
                    "Without any souls, he locked himself in his workshop and brought his four favorite puppets to life with his own enchantments.",
                    "The sealed room serves as an asylum for his insanity, leaving him more motivated than ever to collect fresh human souls and restore true life and vibrancy to his creations.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Rainbow Road",
                Prompts = new[] { "rainbow road" },
                Lines = new[]
                {
                    "As natural occurrences, rainbows are exceptionally rare in the realm. Most rainbows witnessed today are actually magical constructs.",
                    "The beacon in the sky directly links hidden treasures with the leprechaun they belong to, connected by a tangible bridge of light rays.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Santa's Workshop",
                Prompts = new[] { "santa's workshop" },
                Lines = new[]
                {
                    "'Twas the night before Oryxmas, when all through the realm...",
                    "Not a loot bag was dropping, not even a helm.",
                    "For reasons the Mad God could not comprehend...",
                    "All the heroes went missing right at the year's end.",
                    "It happened each season at this time...",
                    "None were around to plunder his wine.",
                    "\u201dPerhaps they had more important things to do?\u201d",
                    "\u201dNo, that's ridiculous, it couldn't be true!\u201d",
                    "Craig saw firsthand the misery of his boss...",
                    "He sought to please him, but was left at a loss.",
                    "At last, the intern put together some plans.",
                    "\u201dI'll gather tributes from all of his fans!\u201d",
                    "So Craig rushed around fetching gifts from each minion...",
                    "The presents piled up from those under his dominion.",
                    "Oryx woke up that day after a sorrowful night...",
                    "As expected, he found not a peasant in sight.",
                    "Craig grabbed him to show all the equipment he'd brought...",
                    "Oryx couldn't use any of it, but he appreciated the thought.",
                    "The gesture briefly turned Oryx's dark heart to light...",
                    "\u201dMerry Oryxmas to all, and to all a good night!\u201d",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Secluded Thicket",
                Prompts = new[] { "secluded thicket" },
                Lines = new[]
                {
                    "At the far reaches of the realm is a remote rainforest inhabited by an uncontacted tribe and the god of lightning, Xolotl.",
                    "Xolotl and the tribesmen intentionally withdrew from Oryx's gaze, but were later discovered due to his connections with Mixcoatl.",
                    "The lightning god initially resisted, but struck a mutually beneficial deal by becoming Oryx's bounty hunter in exchange for continued privacy.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Shatters",
                Prompts = new[] { "shatters" },
                Lines = new[]
                {
                    "The shattered kingdom was a city-state on an island separate from the realm's main continent. Like many small kingdoms at the time, it was a monarchy.",
                    "Although isolated from the mainland, they were known as one of the most powerful kingdoms of their time, simultaneously raising formidable gladiators and making strides in magic research.",
                    "In truth, even Oryx himself was formerly a champion of this kingdom before his ambitions of conquest consumed him.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Snake Pit",
                Prompts = new[] { "snake pit" },
                Lines = new[]
                {
                    "The Snake Pit was previously a temple used long ago by church leaders for communion with the gods.",
                    "Left to rot when Oryx took over, hundreds of serpents throughout the realm took refuge in the cracked stone walls.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Spider Den",
                Prompts = new[] { "spider den" },
                Lines = new[]
                {
                    "Arachna the Spider Queen dug out massive dirt tunnels to house her thousands of children until maturity.",
                    "Her offspring may be weak, but their strength in numbers is enough to deter most other monsters that would seek to intrude on her turf.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sprite World",
                Prompts = new[] { "sprite world" },
                Lines = new[]
                {
                    "The Sprite World is a dimensional plane found among the stars. The sprites oversee the environmental affairs of the realm from the cosmos.",
                    "Sprites themselves are the manifestation of elemental energy. They rarely enter the realm personally, but may appear when nature is threatened.",
                    "Since the Sprite World is not meant for corporeal beings, the dimension becomes unstable in the presence of mortals.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sulfurous Wetlands",
                Prompts = new[] { "sulfurous wetlands" },
                Lines = new[]
                {
                    "What was once a quaint village has been reduced to rubble. Yet another victim to Lord Ruthven's ever-spreading corruption, the Sulfurous Wetlands were home to a regular village nestled within a swamp.",
                    "The Heart of the Wetlands was once the willow tree that stood tall in the center square for generations. Its mere presence was something many of the citizens held dear.",
                    "Though the Wetlands are too far gone, maybe you can stop Oryx and his subordinates to ensure nowhere else in the Realm shares the same fate as this village?",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Crawling Depths",
                Prompts = new[] { "the crawling depths" },
                Lines = new[]
                {
                    "After Arachna exiled her son, he stole hundreds of her unhatched eggs and carried them further inland.",
                    "Burrowing deep into the tough mountain soil, he raised his siblings to be capable fighters and defend their new subterranean lair.",
                    "The banished son has gradually amassed an army of spider warriors. He craves the opportunity to exact revenge on his mother.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Hive",
                Prompts = new[] { "the hive" },
                Lines = new[]
                {
                    "The legion of bees that dot the realms had at some point formed a pact with Oryx.",
                    "So long as they tirelessly work to produce honey and slake Oryx's thirst for mead, he would spare them from his mad conquest.",
                    "Their artifacts reveal the rich legacy of their warrior culture, leaving historians uncertain of how willing they truly were to agree to the deal.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Machine",
                Prompts = new[] { "the machine" },
                Lines = new[]
                {
                    "CVKTFASVQVQVROTUBFMSSVKLXCOCETYOPRWMZUJHFWOAUJOYAORFGIYLMLIASTYIPDHIG",
                    "KKWJXJMTLPKSZTI",
                    "CVKIKBQMOUGKUQEGHBETCIVBXZUZRVBVTKGKYVSUKDWVEUSCRQGQGBPDKCGTDDQBPZ",
                    "FQIXAUYJNLTEHGQVAUXGYPLINTMV XDB",
                    "AFGHMCJIDMYUNGQUCUENNALJCFURKMIYZEPELKVUTOZLQUPZBUCOFIUNAYGOBGZDJOHR",
                    "VUFXJRRGDTTSAIOPGYQKGWYGICVYUZPSZHJVVKITUEVMCNYBQRWWDBPTZFOALWTSAR",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Nest",
                Prompts = new[] { "the nest" },
                Lines = new[]
                {
                    "Oryx's frustrations with adventurers destroying his precious sources of honey lead to him subjecting a hive to the arcane experiments of Dr Terrible.",
                    "The foolish doctor had poured a misguided concoction of Pure Evil and Ambrosia into the hives, turning the captive bees savage.",
                    "Even as they grew more feral, his meddling never ceased. Soon, they grew too powerful for him to contain and he turned from the prison warden to a prisoner.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Tavern",
                Prompts = new[] { "the tavern" },
                Lines = new[]
                {
                    "So you wish to know about the tavern? The tavern is as it sounds, a tavern that serves food and drink to any customers that stop by.",
                    "The Barkeep there serves a wide variety of drinks appropriate for the various patrons, there are few other places within the realm you will find the different factions of oryx's forces mingling together.",
                    "It's entrance is guarded from the heroes of the nexus by the Beer God, who acts as a bouncer in exchange for copious amounts of alcohol.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Third Dimension",
                Prompts = new[] { "third dimension" },
                Lines = new[]
                {
                    "The Third Dimension is a plane of reality above our own. It is home to many angular foes, the greatest of all being the Tesseract Goddess.",
                    "Once functioning as a workshop for Oryx's failed cubic creations, the scrap of this dimension is now governed by the Tesseract Goddess and her own evolutions.",
                    "Various beings in the Third Dimension can ascend to another upon coming into contact with a greater cube, or when a cubic shadow is erased. This phenomenon is known as squaring.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tomb of the Ancients",
                Prompts = new[] { "tomb of the ancients" },
                Lines = new[]
                {
                    "The final resting place of the old gods is considered by archaeologists to be a time capsule of ancient culture.",
                    "However, research is limited due to the infestation of cursed monsters. They were brought to life through forgotten necromancy and designed as guardians of the tombs.",
                    "Generations of mortals have survived in the catacombs as well, perpetually carrying out ceremonies to prevent the awakening of the old gods.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Toxic Sewers",
                Prompts = new[] { "toxic sewers" },
                Lines = new[]
                {
                    "In the age when the realm was peacefully populated, a remarkably advanced drainage system was in operation.",
                    "When Oryx came to power and the realm was abandoned, the sewers were left without maintenance.",
                    "The sickly environment became a home for many of the realm's most reviled creatures.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Tutorial",
                Prompts = new[] { "tutorial" },
                Lines = new[]
                {
                    "The so-called tutorial is actually a storage room for Bonegrind's poultry before they are brought to the chopping block.",
                    "Despite Oryx's otherwise brazen confidence, he has a paralyzing fear of chickens. Moreover, he irrationally believes everyone else shares this fear.",
                    "The Mad God deliberately ensures that new incarnations of adventurers begin in a chamber of chickens, hoping to scare them off immediately.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Undead Lair",
                Prompts = new[] { "undead lair" },
                Lines = new[]
                {
                    "The crypt Septavius dwells in was originally built as a chapel for a now lost kingdom.",
                    "When the empire began to collapse, it was used as a burial chamber for the legions of slain soldiers.",
                    "Among these bodies was Septavius himself, whose undying spirit used the thousands of skeletal remains as the basis of his undead army.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Untaris",
                Prompts = new[] { "untaris" },
                Lines = new[]
                {
                    "Untaris was once a complete planet, but millenia of being positioned in an asteroid belt has fractured the surface into little more than a cluster of chunks drifting through space.",
                    "The segmentation left the planet poorly fortified and hopeless against invaders. This plague of misfortune has understandably put the remaining natives in a less than welcoming mood ever since.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Void",
                Prompts = new[] { "void" },
                Lines = new[]
                {
                    "I am not able to peer into the realm of the void myself, but it is my understanding that the dimension is little more than a barren expanse of Pure Evil.",
                    "When Skuld distributes the spirits of the dead, the Void Entity claims the most powerful souls and pulls them into the void.",
                    "It is an unfortunate reality that many of the heroes that came before you, including your own ancestors, have likely become his pawns after falling in battle.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wine Cellar",
                Prompts = new[] { "wine cellar" },
                Lines = new[]
                {
                    "Few things are of greater value to Oryx than alcohol, so it is no surprise that the Mad God would keep an extensive storage room for his liquor collection.",
                    "As soon as the foundations of his fortress was laid, Oryx demanded that an underground cellar be the first room built.",
                    "Despite having an immaculate castle, he spends the majority of his time in that single room with his most loyal minions. His taste in wine is known to be shockingly exquisite.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Woodland Labyrinth",
                Prompts = new[] { "woodland labyrinth" },
                Lines = new[]
                {
                    "The ecosystem of the Woodland Labyrinth is remarkably similar to that of the Forest Maze despite being located in the upper highlands.",
                    "Notably, the increased elevation initiates a chemical reaction in some of the vegetation, causing it to violently eject plant matter with the force of a bullet.",
                    "The labyrinth was once rather tame, but the introduction of the Megamoth species made the jungle much more feared among explorers.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Shortbow",
                Prompts = new[] { "shortbow" },
                Lines = new[]
                {
                    "You would use my oracular vision to explain a Shortbow? Very well...",
                    "It is a sturdy little bow that has been assembled by an amateur bowyer.",
                    "It was the only weapon they had when they were kidnapped by Oryx.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Reinforced Bow",
                Prompts = new[] { "reinforced bow" },
                Lines = new[]
                {
                    "You would use my oracular vision to explain a Reinforced Bow? Very well...",
                    "Pirates are careless with bows, and they often \u201creinforce\u201d them with cheap iron when they inevitably break.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Crossbow (archived, replaced with Hardwood Bow)",
                Prompts = new[] { "crossbow" },
                Lines = new[]
                {
                    "You would use my oracular vision to explain a Crossbow? Very well...",
                    "A novice arbalist had repurposed an ordinary wooden bow into something more modern.",
                    "It was not meant to fire such heavy arrows, but it remains rather effective.",
                },
                Archived = true,
            });
            Topics.Add(new Topic
            {
                Name = "Hardwood Bow",
                Prompts = new[] { "hardwood bow" },
                Lines = new[]
                {
                    "Ah yes, I do know a thing or two on Hardwood Bows.",
                    "The stiff hardwood within these bows make them very sturdy but inflexible.",
                    "They are more useful for hunting than combat.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Greywood Bow",
                Prompts = new[] { "greywood bow" },
                Lines = new[]
                {
                    "You would use my oracular vision to explain a Greywood Bow? Very well...",
                    "Forest dwellers often use these kinds of bows, but only a small amount of its whole craft is genuine greywood due to its rarity.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ironwood Bow",
                Prompts = new[] { "ironwood bow" },
                Lines = new[]
                {
                    "Ah yes, I do know a thing or two about Ironwood Bows.",
                    "They are often self-bows carved entirely out of a single piece of ironwood.",
                    "Since Ironwood trees grow in soil enchanted by forest magic, its wood is magically charged as well.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Fire Bow",
                Prompts = new[] { "fire bow" },
                Lines = new[]
                {
                    "Ah yes, I do know a thing or two on Fire Bows.",
                    "They use crystal magics imbedded in their grip to create arrows made entirely of fire.",
                    "These crystals are quite prone to corruption by dark magic, but this certainly does not make them weaker.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Double Bow (archived, replaced with Sharpshooter Bow)",
                Prompts = new[] { "double bow" },
                Lines = new[]
                {
                    "Ah yes, I do know a thing or two on Double Bows.",
                    "They are built with a compartment for extra arrows in their upper limb.",
                    "Nocking a second arrow is thus very convenient, but at the cost of inaccurate aiming.",
                },
                Archived = true,
            });
            Topics.Add(new Topic
            {
                Name = "Sharpshooter Bow",
                Prompts = new[] { "sharpshooter bow" },
                Lines = new[]
                {
                    "Ah yes, I do know a thing or two on Sharpshooter Bows.",
                    "They are built with jagged edges, theoretically to help marksmen aim better.",
                    "Alas, that was just a marketing tactic from medieval bowyers.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Heavy Crossbow (archived, replaced with Redwood Bow)",
                Prompts = new[] { "heavy crossbow" },
                Lines = new[]
                {
                    "Ah yes, I do know a thing or two on Heavy Crossbows.",
                    "They are assembled with power over convenience in mind, likely to be in the hands of those well out of combat.",
                    "As a result, its arrows outrange even magical bows crafted by gods.",
                },
                Archived = true,
            });
            Topics.Add(new Topic
            {
                Name = "Redwood Bow",
                Prompts = new[] { "redwood bow" },
                Lines = new[]
                {
                    "You would use my oracular vision to explain a Redwood Bow? Very well...",
                    "They are mainly sought after for the material they are made of, that being enchanted redwood.",
                    "However, they are merely training bows for advanced elven tribes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Golden Bow",
                Prompts = new[] { "golden bow" },
                Lines = new[]
                {
                    "Yes, my archives have some information on Golden Bows.",
                    "In spite of the name, its bowstring is the only actual gold in it, being made from pure golden fleece.",
                    "This gives it the ability to fire many arrows at once without losing much tensile strength.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Verdant Bow",
                Prompts = new[] { "verdant bow" },
                Lines = new[]
                {
                    "Yes, my archives have some information on Verdant Bows.",
                    "Rather than being carved or built, forest sprites grew these bows like a plant.",
                    "Creating them in this manner embeds them with potent terrestrial magic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bow of Fey Magic",
                Prompts = new[] { "bow of fey magic" },
                Lines = new[]
                {
                    "Yes, my archives have some informaton on Bows of Fey Magic.",
                    "I understand they were assembled by a reclusive society of dryads.",
                    "It is potent with dark energy, but it remains pure and uncorrupted from evil due to blessings from the full moon.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bow of Innocent Blood",
                Prompts = new[] { "bow of innocent blood" },
                Lines = new[]
                {
                    "I have just the knowledge you seek on the Bow of Innocent Blood.",
                    "Many centuries ago, a cult of blood magic was slain by a king who feared uprising.",
                    "Their accursed magic is still quite present in this bow, possibly due to its intricate runic carvings.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bow of Covert Havens",
                Prompts = new[] { "bow of covert havens" },
                Lines = new[]
                {
                    "I have just the knowledge you seek on the Bow of Covert Havens.",
                    "It shines brilliantly in the light, as if forged with extremely flexible mythsteel and has pure diamondwire as a bowstring. The latter is also considered one of the strongest materials ever formed.",
                    "They are the weapons of choice for guardian seraphs defending the portal to their realm. While even I cannot peer into what secrets they protect, countless unholy forces have tried and failed.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bow of Mystical Energy",
                Prompts = new[] { "bow of mystical energy" },
                Lines = new[]
                {
                    "I have just the knowledge you seek on the Bow of Mystical Energy.",
                    "This masterpiece of bowcraft was not made for mortals at all, but for the use of inconceivable, wondrous beings that reside among the stars themselves.",
                    "These could only reach us by drifting for eons away from their creators, collecting deep cosmic energy in its stellar composition to fire arrows of pure light.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Bow of Deep Enchantment",
                Prompts = new[] { "bow of deep enchantment" },
                Lines = new[]
                {
                    "Astonishing that a mortal would know of the Bow of Deep Enchantment. Very well, I shall tell you what I know.",
                    "These bows are more ancient than even our own world, as the nightmatter that composes it was only present during the nebulae that formed the stars.",
                    "Even the tiniest flaw would cause the nightmatter to eventually fade into stardust, so their existence alone shows the consummate skills of its creators.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Steel Dagger",
                Prompts = new[] { "steel dagger" },
                Lines = new[]
                {
                    "You... need an explanation for a cheap trinket like a Steel Dagger?",
                    "It is a simple dagger made by an apprentice knifesmith.",
                    "It was the only thing many had on hand before they were imprisoned by Oryx.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dirk",
                Prompts = new[] { "dirk" },
                Lines = new[]
                {
                    "You... need an explanation for a cheap trinket like a Dirk?",
                    "It is a dagger that specializes in puncturing more than cutting.",
                    "Surprisingly, they are a rather adept tool at preparing poultry.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Blue Steel Dagger",
                Prompts = new[] { "blue steel dagger" },
                Lines = new[]
                {
                    "You... need an explanation for a cheap trinket like a Blue Steel Dagger?",
                    "The impurities in lowland metal causes its steel to take on a blued hue.",
                    "It is still a handy day-to-day tool for dwarves and hobbits.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dusky Rose Dagger",
                Prompts = new[] { "dusky rose dagger" },
                Lines = new[]
                {
                    "You... need an explanation for a cheap trinket like a Dusky Rose Dagger?",
                    "It is an adequate dagger that has been crafted out of lowland metal.",
                    "Its impurities have been mostly stamped out, leaving it with a rosy tint that gives it its namesake.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Silver Dagger",
                Prompts = new[] { "silver dagger" },
                Lines = new[]
                {
                    "So you wish to learn of Silver Daggers?",
                    "Coating daggers in silver as a monster ward is a centuries-old practice.",
                    "This technique requires a very pure silver, however, and many are not pure enough to be effective in this manner.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Golden Dagger",
                Prompts = new[] { "golden dagger" },
                Lines = new[]
                {
                    "So you wish to learn of Golden Daggers?",
                    "They are a sacrificial dagger that have been gilded so that blood does not tarnish their edge.",
                    "Symbols are carved into them, serving as instructions on how to perform rituals involving brief disruptions in the space-time continuum, usually for about ten minutes.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Obsidian Dagger",
                Prompts = new[] { "obsidian dagger" },
                Lines = new[]
                {
                    "So you wish to learn of Obsidian Daggers?",
                    "Weapons made from obsidian are among the sharpest of any nonmagic weapons, naturally being remarkably sharp and thin.",
                    "It is common practice to stack them together and throw many of them in one quick volley, though this technique is looked down upon by more professional assassins.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Mithril Dagger",
                Prompts = new[] { "mithril dagger" },
                Lines = new[]
                {
                    "So you wish to learn of Mithril Daggers?",
                    "They are made from a metal so valuable, kingdoms are built on deposits holding it.",
                    "Bladesmiths bear allegiance to their king by crafting this weapon for them.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Fire Dagger",
                Prompts = new[] { "fire dagger" },
                Lines = new[]
                {
                    "Ah, a fine weapon, the Fire Dagger.",
                    "They utilize crystal magics when constructed to generate a never ending fire.",
                    "The crystal is often tainted with dark magic, but that has made it even more effective.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ragetalon Dagger",
                Prompts = new[] { "ragetalon dagger" },
                Lines = new[]
                {
                    "Ah, a fine weapon, the Ragetalon Dagger.",
                    "These garnet daggers were used in Earth-worshipping rituals held by the druids.",
                    "They are passed down generationally, accruing great power over time.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Emeraldshard Dagger",
                Prompts = new[] { "emeraldshard dagger" },
                Lines = new[]
                {
                    "Dazzling weapon, the Emeraldshard Dagger is.",
                    "Yes, emeralds conduct magical power quite easily, often used as crystal toppers to staves.",
                    "Still, daggers hewn from them are most certainly effective as well.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Agateclaw Dagger",
                Prompts = new[] { "agateclaw dagger" },
                Lines = new[]
                {
                    "The Agateclaw Dagger? I believe I know a few things about this...",
                    "Volcanic agate makes for a brutally sharp dagger, but it is extremely difficult to excavate in large numbers.",
                    "Only demons could withstand the heat needed to mine them, and they often enchant the mineral with profane magic while doing so.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dagger of Foul Malevolence",
                Prompts = new[] { "dagger of foul malevolence" },
                Lines = new[]
                {
                    "The Dagger of Foul Malevolence? I believe I know a few things about this...",
                    "It is an abominable dagger that is alloyed from feliron and infinitium. These are rare metals found only in the unforgiving Orclands.",
                    "Oryx's reign of terror in those lands spilled much blood, which has corrupted the metals and materials found here with the hatred of hundreds of lost souls.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dagger of Sinister Deeds",
                Prompts = new[] { "dagger of sinister deeds" },
                Lines = new[]
                {
                    "The Dagger of Sinister Deeds? I believe I know a few things about this...",
                    "They are spined daggers that have been forged not on Earth, but by captive souls in the underworld. My vision cannot reach such a realm, so I cannot say how it is made.",
                    "I do know that its moonsteel blade was made by great heroes in their afterlife. Corrupting such a sacred metal is considered a grave, unforgivable blasphemy.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dagger of Dire Hatred",
                Prompts = new[] { "dagger of dire hatred" },
                Lines = new[]
                {
                    "Remarkable that a mortal would know of the Dagger of Dire Hatred. Very well, I shall tell you what I know.",
                    "This is a weapon not of any material realm, but forged from souls melded together over millennia. The method is an enigma, but it results in this ethereal dagger.",
                    "The wretched souls that dwell in this unholy blade claw and grasp at the living. Take heed, for their doomed lives may be your own one day.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Rusty Katana",
                Prompts = new[] { "rusty katana" },
                Lines = new[]
                {
                    "You have come all this way just to ask about a Rusty Katana...",
                    "It is a rather crudely made katana that has not been cared for properly, judging by all the... well, rust.",
                    "Oryx's forces have traveled far and wide for new people to feed his minions, it seems.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Kendo Stick",
                Prompts = new[] { "kendo stick" },
                Lines = new[]
                {
                    "You have come all this way just to ask me about a Kendo Stick...",
                    "It is a stick carved from driftwood to resemble a type of weapon known as Shinai.",
                    "If you could believe it, the superstitious swear by it as a good luck charm!",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Plain Katana",
                Prompts = new[] { "plain katana" },
                Lines = new[]
                {
                    "You have come all this way just for me to tell you about a  Plain Katana...",
                    "These are basic weapons that are used for test-cutting displays rather than actual combat.",
                    "It is built for cutting grain bundles or bamboo, and does not fare against armor well.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Thunder Katana",
                Prompts = new[] { "thunder katana" },
                Lines = new[]
                {
                    "You have come all this way just to ask about a Thunder Katana...",
                    "It is a mass-produced katana that was designed with functionality above all else.",
                    "In the process of saving metal, it is quite lightweight and has a quick swing.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Line Kutter Katana/Line Cutter Katana",
                Prompts = new[] { "line kutter katana", "line cutter katana" },
                Lines = new[]
                {
                    "Ah, the Line Cutter... er, Line Kutter Katana?",
                    "Named for its incredibly thin blade towards the tip, these katanas eschew many features for the sake of having a quick and convenient draw.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Night Edge",
                Prompts = new[] { "night edge" },
                Lines = new[]
                {
                    "Ah, the Night Edge?",
                    "These katana have their entire blade and hilt lacquered with a black carbon texture.",
                    "This is to minimize the light it reflects when stealth is of the utmost importance.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sky Edge",
                Prompts = new[] { "sky edge" },
                Lines = new[]
                {
                    "Ah, the Sky Edge?",
                    "An important step in forging this blade is quenching it in a mineral spring, which gives it both a eye-catching luster and greater resilience.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Buster Katana",
                Prompts = new[] { "buster katana" },
                Lines = new[]
                {
                    "Ah, the Buster Katana?",
                    "This is a replica of a single-edged broadsword from a far-off realm, although reduced in width to be more wieldy.",
                    "It remains heavy, even with many holes bored into it. These holes were meant to fit gems into, although that does not appear to be a useful tactic here.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Demon Edge",
                Prompts = new[] { "demon edge" },
                Lines = new[]
                {
                    "Ah ha, the fearsome Demon Edge!",
                    "After forging this blade in intense heat, it is quenched in the cursed blood of an oni, creating a highly durable blade with a menacing eye-like pattern along it.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Jewel Eye Katana",
                Prompts = new[] { "jewel eye katana" },
                Lines = new[]
                {
                    "Ah ha, the glorious Jewel Eye Katana!",
                    "The gem fixed into its hilt could be any jewel, but since its original creator had used a ruby, smiths would traditionally use them when crafting a new blade.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ichimonji",
                Prompts = new[] { "ichimonji" },
                Lines = new[]
                {
                    "Ah ha, the legendary Ichimonji!",
                    "One of a set of blades that was created under the tutelage of one of the greatest swordsmen in the eastern realms.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Muramasa",
                Prompts = new[] { "muramasa" },
                Lines = new[]
                {
                    "Yes, the collection has what you seek regarding the Muramasa...",
                    "It is long believed to be cursed, and those who forge blades of its likeness are doomed to die should they choose to wield it in battle.",
                    "In actuality, this was propaganda made to dissuade its usage against the ruling class, but its superb bladecraft has made its fearsome reputation well-earned.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Masamune",
                Prompts = new[] { "masamune" },
                Lines = new[]
                {
                    "Yes, the archives have what you seek regarding the Masamune...",
                    "Forged by the finest bladesmith in the eastern realms, the eponymous creator had a lifelong pursuit of creating a katana of absolute, infalliable purity.",
                    "Some believe that he even traveled to heaven and back to do so, although this may have been a tall tale to hide his trade secret. When swung in a precise arc, one can hear the songs of the ocean.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sadamune",
                Prompts = new[] { "sadamune" },
                Lines = new[]
                {
                    "Yes, the archives have what you seek regarding the Sadamune...",
                    "Sadamune was a student of Masamune, and was such an excellent disciple that he had been chosen to adopt the \u201cmune\u201d suffix.",
                    "This particular blade was not made by his own hand but by generations of his students across time polishing and perfecting every flaw across their entire lives.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Kusanagi",
                Prompts = new[] { "kusanagi" },
                Lines = new[]
                {
                    "Incredible that a mortal would know of such a weapon. Very well, I shall tell you what I know.",
                    "The eastern realms are united under the icon of this katana, which has long been accounted in legend as a powerful weapon whose swings control the wind and can slay the immortal.",
                    "It was gifted from the heavens unto mortals for some unknown purpose, but I can say that those who are unworthy of even seeing this gift may be stricken from life by divine judgment.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Energy Staff",
                Prompts = new[] { "energy staff" },
                Lines = new[]
                {
                    "You did not need these endless archives to learn about an Energy Staff. But if you insist...",
                    "It is a wooden staff hand-built by a pupil of the magical arts.",
                    "Many were taken by Oryx before they could ever complete their studies, however.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Firebrand Staff",
                Prompts = new[] { "firebrand staff" },
                Lines = new[]
                {
                    "You did not need these endless archives to learn about a Firebrand Staff. But if you insist...",
                    "Students of magic had carved some runes into this staff to embed it with fire energy.",
                    "If one had a steadier hand when writing, they could get more potent magic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Comet Staff",
                Prompts = new[] { "comet staff" },
                Lines = new[]
                {
                    "You did not need these endless archives to learn about a Comet Staff. But if you insist...",
                    "These draw power from a small meteorite to create ice magic.",
                    "The size is important, as the wooden handle cannot contain its power effectively without twisting out of shape.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Serpentine Staff",
                Prompts = new[] { "serpentine staff" },
                Lines = new[]
                {
                    "You did not need these endless archives to learn about a Serpentine Staff. But if you insist...",
                    "While wooden staves can often fail to contain the power of their own magic, Serpentine Staves utilize snake fangs in their hilt to help redirect their power.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Meteor Staff",
                Prompts = new[] { "meteor staff" },
                Lines = new[]
                {
                    "Curious about Meteor Staves?",
                    "They are topped with chunks of meteorite to cast magic, as the name would suggest.",
                    "Interestingly, more power can be safely drawn at once by using longer, thinner fragments.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Slayer Staff",
                Prompts = new[] { "slayer staff" },
                Lines = new[]
                {
                    "Curious about Slayer Staves?",
                    "They are masterful weapons of the demonic realms. Topped with rubies and made from resilient bloodwood, they are a common sight in the hands of evil.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Avenger Staff",
                Prompts = new[] { "avenger staff" },
                Lines = new[]
                {
                    "Curious about Avenger Staves?",
                    "After losing a great war long ago, a convent of magicians came together to construct them in remembrance of their fallen comrades.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of Destruction",
                Prompts = new[] { "staff of destruction" },
                Lines = new[]
                {
                    "Curious about the Staves of Destruction?",
                    "In spite of its age, these staves are still powerful. However, the handle can only barely contain the power of its crystal, and constantly spews vapors and noise.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of Horror",
                Prompts = new[] { "staff of horror" },
                Lines = new[]
                {
                    "Yes, I do have some pages on the Staff of Horror.",
                    "The \u201cHorror\u201d in their names come from the metal sigils that are applied along its hilt, which create odd human-sounding shrieks as the staff conducts magic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of Necrotic Arcana",
                Prompts = new[] { "staff of necrotic arcana" },
                Lines = new[]
                {
                    "Yes, I do have some pages on the Staff of Necrotic Arcana.",
                    "Gold is an excellent material for staff hilts, though rare and hard to maintain.",
                    "Crystals potent with death magic, like these staves boast, would easily destroy most wooden staves with a single cast.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of Diabolic Secrets",
                Prompts = new[] { "staff of diabolic secrets" },
                Lines = new[]
                {
                    "Yes, I do have some pages on the Staff of Diabolic Secrets.",
                    "It has long been described as having a certain aura that fills mortals with a sensation of dread.",
                    "Nevertheless, it is a righteous weapon, albeit one that is quite burdensome to wield at times.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of Astral Knowledge",
                Prompts = new[] { "staff of astral knowledge" },
                Lines = new[]
                {
                    "You have come to the right place if you wish to know about the Staff of Astral Knowledge.",
                    "The gold that was used in the construction of this staff was enchanted with the power to vanquish evil, so they are often used in rituals to purify crystals corrupted by malignant energies.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of the Cosmic Whole",
                Prompts = new[] { "staff of the cosmic whole" },
                Lines = new[]
                {
                    "You have come to the right place if you wish to know about the Staff of the Cosmic Whole.",
                    "The crystals at this staff's tip formed within the heat of cosmic creation. The amount of power they have absorbed over eons is beyond measure.",
                    "Utilizing this power was nearly impossible until a society of magic intellectuals constructed an ornate, spiraling handle that diffused its awe-inspiring energy.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of the Vital Unity",
                Prompts = new[] { "staff of the vital unity" },
                Lines = new[]
                {
                    "You have come to the right place if you wish to know about the Staff of the Vital Unity.",
                    "It is a most holy weapon that was said in legend to be created out of a pillar that supported the heavens. In spite of its sheer length and golden composition, it remains very lightweight.",
                    "Its composition is acutally a subject of great speculation, as many scholars believe that it is made of a pure, radiant energy condensed into material form.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Staff of the Fundamental Core",
                Prompts = new[] { "staff of the fundamental core" },
                Lines = new[]
                {
                    "Inconceivable that a mortal would know of the Staff of the Fundamental Core. Very well, I shall tell you what I know.",
                    "The fundamental core is a mysterious, highly debated entity, one whose presence is beyond my vision. What little is known of it is as a result of the very staff you mentioned.",
                    "Astralmancers speculate it is the origin point of the universe and is creating new matter at all times. This staff may very well come from a pillar of some unknown material that extends across light years.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Short Sword",
                Prompts = new[] { "short sword" },
                Lines = new[]
                {
                    "Why on Earth do you need me to explain a Short Sword to you?",
                    "It is a modest sword, likely forged by a novice bladesmith.",
                    "Oryx must have figured anyone using such a thing would be easy pickings for his minions.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Broad Sword",
                Prompts = new[] { "broad sword" },
                Lines = new[]
                {
                    "Why on Earth do you need me to explain a Broad Sword to you?",
                    "The more even weight and the addition of a hand guard makes a Broad Sword ideal for learning fundamental swordplay forms.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Saber",
                Prompts = new[] { "saber" },
                Lines = new[]
                {
                    "Why on Earth do you need me to explain a Saber to you?",
                    "It is a lightweight backsword that is often used for its cheap and easy construction.",
                    "It lacks a second edge, but does have a point for thrusting attacks.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Long Sword",
                Prompts = new[] { "long sword" },
                Lines = new[]
                {
                    "Why on Earth do you need me to explain a Long Sword to you?",
                    "While they are indeed longer than most standard swords, they are actually defined by their longer grip which makes it easier to wield dual-handedly.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Falchion",
                Prompts = new[] { "falchion" },
                Lines = new[]
                {
                    "Oh, a fan of Falchions I see.",
                    "A very wide and thin blade gives the Falchion great cutting power, even when swung with one hand.",
                    "Some varieties add more weight to the tip to allow for an even more powerful swing.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Fire Sword",
                Prompts = new[] { "fire sword" },
                Lines = new[]
                {
                    "Oh, a fan of Fire Swords I see.",
                    "Fire Crystals are often embedded in weapons, but are prone to corruption from dark magic.",
                    "Fire Swords are unusually unblemished for a fire weapon, and so are considered items of luck by many.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Glass Sword",
                Prompts = new[] { "glass sword" },
                Lines = new[]
                {
                    "Oh, a fan of Glass Swords I see.",
                    "When magical lightning strikes sand, it can form an impressive spire of fulgurite glass.",
                    "While it is not evenly sharp and too resilent to resharpen, it can still make a handy sword blade as-is.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Golden Sword",
                Prompts = new[] { "golden sword" },
                Lines = new[]
                {
                    "Oh, a fan of Golden Swords I see.",
                    "In the middle of battle, a leader would often wield a distinctive sword like this so as to visible to their soldiers.",
                    "The gilded blade makes it a lavish status symbol among aristocracy as well.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ravenheart Sword",
                Prompts = new[] { "ravenheart sword" },
                Lines = new[]
                {
                    "Ah, quite the blade, the Ravenheart Sword.",
                    "Named after its sable blade, which is comparable to their plumage, the Ravenheart is highly conductive to dark magic, but becomes more silver as it loses its enchantments.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Dragonsoul Sword",
                Prompts = new[] { "dragonsoul sword" },
                Lines = new[]
                {
                    "Oh, quite the blade, the Dragonsoul Sword.",
                    "When it is formed from hardened drakeiron, this sword's blade is placed in magma to be soft enough to smith.",
                    "Once it is shaped, it is quenched by the magic flames of a dragon, endowing it with great power.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Archon Sword",
                Prompts = new[] { "archon sword" },
                Lines = new[]
                {
                    "Ah, quite the blade, the Archon Sword.",
                    "The Archon were a group of magistrates who enforced magical law, and hunted practitioners of forbidden spellcraft.",
                    "Little is known of them but the very weapons that they used and the abandoned laws they wrote long ago.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Skysplitter Sword",
                Prompts = new[] { "skysplitter sword" },
                Lines = new[]
                {
                    "Yes, I'll share my knowledge of the Skysplitter Sword with you.",
                    "It is a mithril sword forged during an enormous war that took place between the elementals, who vied for control over the material realm.",
                    "They were extraordinarily long at some point, but their blades unavoidably shattered when they fell from the hands of the air elementals, and were later reshaped.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sword of Acclaim",
                Prompts = new[] { "sword of acclaim" },
                Lines = new[]
                {
                    "Yes, I'll share my knowledge of the Sword of Acclaim with you.",
                    "Should a mortal live a noble life and die a heroic death, this blade will be made by the gods of metallurgy and given to their lineage as a memento of their glory.",
                    "Alas, Oryx would go on to confiscate each and every one of these swords from their rightful owners, perhaps in some ill-minded attempt to claim their worth.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sword of Splendor",
                Prompts = new[] { "sword of splendor" },
                Lines = new[]
                {
                    "Yes, I'll share my knowledge of the Sword of Splendor with you.",
                    "It is a platinum-mithril sword that was long used as regalia that determines the legitimacy of a family's kingship. Unfortunately, these legacies ended long ago.",
                    "Despite this, the spirit of past wielders possesses this sword and grant it unwavering strength until it can be wielded by royalty, when it may sleep again.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Sword of Majesty",
                Prompts = new[] { "sword of majesty" },
                Lines = new[]
                {
                    "Extraordinary that a mortal would know of such a weapon. Very well, I shall tell you what I know.",
                    "The entire world was once unified under the banner of the Fearless Commander-Lord Carosburg, the only mortal to conquer lands of the demonic realms.",
                    "The volcanic obsidian that constitutes this sword was fashioned by a legion of demons as deference. Fitting for Carosburg, it is the pinnacle of all bladesmithing.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Fire Wand",
                Prompts = new[] { "fire wand" },
                Lines = new[]
                {
                    "Is my all-knowing vision just a toy to you? Alright, well, the Fire Wand...",
                    "It is a carved tree branch that has been enchanted with fire magic.",
                    "Its users could not put up much of a fight against Oryx's forces before being taken away.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Force Wand",
                Prompts = new[] { "force wand" },
                Lines = new[]
                {
                    "Is my all-knowing vision just a toy to you? Alright, well, the Force Wand...",
                    "By using a less clouded marble at its tip, it can focus energy into its shots more efficiently.",
                    "However, the crude assemblage usually found on them creates soot with every bolt.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Power Wand",
                Prompts = new[] { "power wand" },
                Lines = new[]
                {
                    "Is my all-knowing vision just a toy to you? Alright, well, the Power Wand...",
                    "The copper ball at the end of it collects electrical energy and sparks with every swing.",
                    "Bandits may love the spectacle, but they cannot actually use it, so they uselessly hoard it. Tragic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Missile Wand",
                Prompts = new[] { "missile wand" },
                Lines = new[]
                {
                    "Is my all-knowing vision just a toy to you? Alright, well, the Missile Wand...",
                    "Many wands like this one will not conduct elemental energy at all, but instead accumulate kinetic energy and fire a bolt of pure, concussive force.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Eldritch Wand",
                Prompts = new[] { "eldritch wand" },
                Lines = new[]
                {
                    "Eldritch Wands... yes, here is some information.",
                    "They are indispensable wands to use for demonic pyromancy, as normal fire produces far too much light.",
                    "Eldritch fires channeled by these wands are invaluable for rituals as a result, although they still make good weapons in a pinch.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Hell's Fire Wand",
                Prompts = new[] { "hell's fire wand" },
                Lines = new[]
                {
                    "Hell's Fire Wands... yes, here is some information.",
                    "These are a fine example of a wand that does not create its own energy.",
                    "Rather, they channel energy from a place irrespective of location. In this case, they take from the sulfur and flames of the afterlife.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Dark Magic",
                Prompts = new[] { "wand of dark magic" },
                Lines = new[]
                {
                    "Wands of Dark Magic... yes, here is some information.",
                    "These wands can pull energy from the very shadow cast by its user, making it powerful against the light that would overwhelm most dark magic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Arcane Flame",
                Prompts = new[] { "wand of arcane flame" },
                Lines = new[]
                {
                    "Wands of Arcane Flame... yes, here is some information.",
                    "They are well known for their gilded handle that redirects heat around the hand.",
                    "It is quite an important feature, as it materializes flames out of a never ending inferno that engulfs a realm of the afterlife.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Death",
                Prompts = new[] { "wand of death" },
                Lines = new[]
                {
                    "The Wand of Death, a fine weapon to inquire about.",
                    "These require true dedication to wandcraft, for they draw magical bolts from entropy itself.",
                    "Given the sheer difficulty of tapping into such a thing, its true potential is far removed from what it can do now.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Deep Sorcery",
                Prompts = new[] { "wand of deep sorcery" },
                Lines = new[]
                {
                    "The Wand of Deep Sorcery, a fine weapon to inquire about.",
                    "These wands are made entirely from the curious saddlewood, which absorbs mystical energies as it grows.",
                    "Its tip is actually made from the same energy, but concentrated into a physical form.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Shadow",
                Prompts = new[] { "wand of shadow" },
                Lines = new[]
                {
                    "The Wand of Shadow, a fine weapon to inquire about.",
                    "The tip of this kind of wand is made from pure darkness, and has no actual presence.",
                    "Nonetheless, it can somehow conduct magic flawlesssly, and exudes a fog that protects itself from light.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Ancient Warning",
                Prompts = new[] { "wand of ancient warning" },
                Lines = new[]
                {
                    "Certainly, the Wand of Ancient Warning has quite the tale to tell.",
                    "While it is an effective weapon among magic users, its true value lies in its use as a chronomancy device that predicts calamity.",
                    "Should this wand be used a certain amount of time into the future, it will glow brilliantly in the present. Employing it only in great emergencies foretells impending danger.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Recompense",
                Prompts = new[] { "wand of recompense" },
                Lines = new[]
                {
                    "Certainly, the Wand of Recompense has quite the tale to tell.",
                    "It is a holy relic that is crafted from the golden halos of angels slain in battle. In turn, it is a horrific weapon that judges the wicked-hearted before incinerating them.",
                    "The jewel at its head is thought to be made from the spirit of the angel that constitutes the wand itself, so to some extent it may be alive and cognizant.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Evocation",
                Prompts = new[] { "wand of evocation" },
                Lines = new[]
                {
                    "Certainly, the Wand of Evocation has quite the tale to tell.",
                    "It is a sinister weapon that can condense seas of chaos into magical force. To channel so much energy at once takes a material that, by all calculations, should not even exist.",
                    "The archmagus that built this wand was consequently branded as an enemy of the gods. He fled into whatever dimension the wand was built in, never to return.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Wand of Retribution",
                Prompts = new[] { "wand of retribution" },
                Lines = new[]
                {
                    "Stupefying that a mortal would know of such a weapon. Very well, I shall tell you what I know.",
                    "The realms of ice and flame are beyond my vision, but I understand that they are in some way responsible for all elements in our reality.",
                    "Instead of funneling power out of some other plane, these wands form ontological energies that spontaneously transmute into a cataclysmic form of elemental magic.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Ase",
                Prompts = new[] { "ase" },
                Lines = new[]
                {
                    "That name...",
                    "... you must not speak it ever again",
                    "... you must not speak it ever again",
                    "... you must not speak it ever again",
                    "Or he will\u2013",
                },
                NoFarewell = true,
                ExitSound = "magic_nova",
            });
            Topics.Add(new Topic
            {
                Name = "Azamoth",
                Prompts = new[] { "azamoth" },
                Lines = new[]
                {
                    "Azamoth... now that is a fascinating name. One which has shown up in many strange and contradictory places throughout the realm's history, and has left even myself wondering!",
                    "I regrettably know nothing of the name firsthand, and all written accounts are at odds, each in their own confounding way.",
                    "Some tell of Azamoth as a god, yet to others, a demon. Certain texts describe it as a far broader force than a single being, or even a primitive form of magical arts.",
                    "Further sources know it as the name of monarchs and leaders, but these writings are seldom clear and often tragically damaged.",
                    "Could the name originate from a still higher power, overseeing the realm for eons and meddling with history?",
                    "Perhaps this name has been misattributed throughout time, mistakingly bestowed to more comprehensible sources while the truth still surpasses the minds of this realm?",
                    "Ah, ignore my pontificating! This is terribly out of character for me. Please understand, when one knows as much as I, there is a certain allure to what little knowledge escapes my gaze",
                    "I grow wistful at the thought of such mysteries going unsolved, like a nostalgia for that which will never happen.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Blacksmith/Forge",
                Prompts = new[] { "blacksmith", "forge" },
                Lines = new[]
                {
                    "Truth be told, I have seen the Blacksmith quite a few times already. Don't ask her, but she's old. Like, quite old. She was first seen in the eastern lands, then here and there. She wanted to study the craftsmanship of artifacts all around the realm.",
                    "While traveling, she was always taking frantic notes with extreme interest on crafting methods of the different civilizations. I know she also accompanied Davy Jones' fleet for a while before he lost against Oryx, and she mourned the loss of her friend.",
                    "Somehow, after Oryx opened his Sanctuary, things went sour and she got serious. She found the Nexus and decided to take the adventurers' side. But most of her notes on the items she studied are lost and scattered around the realm, and who knows where else.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Carosburg",
                Prompts = new[] { "carosburg" },
                Lines = new[]
                {
                    "Carosburg was the first scourge of the world, having conquered the realms long before the time of the Mad God Oryx.",
                    "He was the first known mortal to wield the power of magical projection as a means of cunning warfare, the form of power that has now become standard in battle within Oryx's realm.",
                    "Many saw his power as a reason for fear, others as a reason for reverence, obedience, or even worship.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Craig",
                Prompts = new[] { "craig", "craig the intern" },
                Lines = new[]
                {
                    "Craig is a sprite who left the Sprite World in search of a new life. His true name is over ten thousand letters long, but it's pronounced exactly like \u201cCraig,\u201d so the name stuck.",
                    "His internship is filled with misfortune as he often suffers from Oryx's drunken decisions, like when his residence was randomly rebuilt into Oryx's new court.",
                    "In spite of his misgivings, he is optimistic about his career choice, yet somehow blissfully naive towards his boss's conquest of the realm.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Cronus",
                Prompts = new[] { "cronus" },
                Lines = new[]
                {
                    "Once a hero of the Nexus, Cronus has long since passed into legend as the Ascendant.",
                    "He challenged many existing dogmas of mage society, and is believed to been the first mortal to surpass time itself.",
                    "He disappeared long before academia could catch up with his achievements, and many of his followers have chosen to wear a white mask in respect to his passing.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Eden",
                Prompts = new[] { "eden" },
                Lines = new[]
                {
                    "...",
                    "Despite recognizing this name, I cannot seem to recall any of my memories about this subject. I could not even tell you if this was a person or a place.",
                    "It seems that I have attained some kind of... memory loss.",
                    "However, I believe this to not be a form of age-based decay of functions. This experience is more akin to a powerful magical force that manifests upon the very mention of specific ideas. When it manifests, it actively clouds any form of active thought regarding that particular topic.",
                    "...",
                    "For as long as I have existed, I have benefitted from a sort of immunity, or active exclusion from, many widespread magical forces throughout the Realm's history. I have never heard of a force capable of distorting even my own capability to peer into the unknown.",
                    "This troubles me greatly. I am unsure of this force's capabilities to distort what other ideas I may have shared with you, both in present and past times.",
                    "Ahem... I wish you the best of fortune in pursuing deeper knowledge.",
                    "This world has not always been the kindest to those who seek truth. I recommend treading the unknown with great caution.",
                    "Farewell. I hope we shall meet again.",
                },
                NoFarewell = true,
            });
            Topics.Add(new Topic
            {
                Name = "Emperor Nozrak",
                Prompts = new[] { "emperor nozrak" },
                Lines = new[]
                {
                    "Little is known about Emperor Nozrak, the little records recovered from Commander Calbrik's ship do not offer much details.",
                    "The Emperor has been in charge of the Vylar Empire for a long time. They reside on the Imperial planet of Vylaria.",
                    "Their motive, appearance and abilities remain a complete mystery. All that we can be certain of is that getting the attention of such an individual would be ill-advised.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Frontier",
                Prompts = new[] { "frontier" },
                Lines = new[]
                {
                    "Frontier is an intangible, primal force known as the Ancient of Nature.",
                    "This force represents cycles, traditions, and the force of law.",
                    "Detailed accounts of Frontier point to an ancient draconic deity whose name roughly translates to 'Xil'.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Guill",
                Prompts = new[] { "guill" },
                Lines = new[]
                {
                    "The man known as Guillermo is one whom I have studied closely, yet his ways still puzzle me. Though I sense no evil in his heart, he speaks of things even I am not aware of.",
                    "The beings he mentions are intriguing, yet troubling. He could very well just be soft in the head, but perhaps he is considerably wiser than he looks.",
                    "In either case, I would suggest some caution. If what he speaks is true, it is of great concern.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Hearth",
                Prompts = new[] { "hearth" },
                Lines = new[]
                {
                    "Health is an intangible, primal force known as the Ancient of Fire.",
                    "This force represents many forms of energy, passion, and the potential of change.",
                    "Hearth is believed to have been manifested in the Eastern goddess Inari, who may have passed on her powers through succession.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Horizon",
                Prompts = new[] { "horizon" },
                Lines = new[]
                {
                    "Horizon is an intangible, primal force known as the Ancient of Darkness.",
                    "This force represents uncertainty, subtlety, and concealment.",
                    "Historically, this force is only referenced in passing, with no known accounts ever detailing Horizon's physical manifestation.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Insurgent Rebel",
                Prompts = new[] { "insurgent rebel" },
                Lines = new[]
                {
                    "The Insurgent Rebels were former members of Oryx's army who became resentful after witnessing the atrocities carried out in the name of Oryx's brutal regime. They abandoned their posts and vowed to put an end to the Mad God's tyranny.",
                    "Despite this, other factions who also oppose Oryx still hold distrust towards them, fearing they might be double agents sent to infiltrate his enemies.",
                    "Their current base of operations lies within the ruins of the Abandoned City, using its layout for guerilla style skirmishes against the militias who have been sent to quash their rebellion.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Kanayama",
                Prompts = new[] { "kanayama" },
                Lines = new[]
                {
                    "Kanayama is the heiress of the Forge and a former student of Inari. She is constantly at odds with Umi, the beloved town fox which her mentor uplifted to the status of their successor. Kanayama was stubborn, but slowly, the two grew a bond as students under their mentor.",
                    "Kanayama would later leave the village in an attempt to prove herself and to find people who would accept her work. She would travel for many years and learn the ways of human adventurers - improving not only her craft but her humility along the voyage.",
                    "Though she took a liking to the outside world, she still infrequently returns to the village to visit Umi. You may know her by the title of Blacksmith.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Legion",
                Prompts = new[] { "legion" },
                Lines = new[]
                {
                    "Oryx's Legion, more commonly known as 'the Legion,' is the socioeconomic establishment of primarily military and government forces presiding over the Realm.",
                    "The Legion began as a conflicted merger of many civilizations held together only by the threat of extermination. However, this empire vastly overextended its ability to manage the conquered territories, and for many people this resulted in little change in daily life.",
                    "What the Legion brought to many was stability in the form of a common enemy for all that disapproved of their new ruler. Insurrection grew just as quickly as it was quelled by Oryx's overwhelming strength.",
                    "Over time, Oryx's own oversight over the Legion diminished in favor of personal pursuits. His trustees stepped in to manage, and as a result, the Legion very slowly adapted towards a structure that could meet the needs of its people.",
                    "The modern Legion you know is a chaotic melting pot of many diverse sub-factions, each with their own pursuits and sentiments towards the state of the world. Despite the dissatisfaction among many subjects of the Legion, many others still see it as the only society they have ever known.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Legion Intelligence",
                Prompts = new[] { "legion intelligence" },
                Lines = new[]
                {
                    "A number of private, elite forces have been commissioned by the Legion throughout its history, most ending with dissolution from failure to meet the Mad God's increasing demands. Despite a poor record of performance, a vast amount of investment is poured into the research and creation of powerful magical equipment for elite agents in service of Oryx.",
                    "One group that has eluded dismissal to this day is the Legion Intelligence, whose name is known by little and whose actions are known by even fewer. Judging from my few personal encounters with this group, I would say their role is not to gather intelligence but to contain the spread of information that harms the Legion.",
                    "Curiously, the few I have met bear striking resemblance to heroes of the Nexus.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Lumen",
                Prompts = new[] { "lumen" },
                Lines = new[]
                {
                    "Lumen is an intangible, primal force known as the Ancient of Light.",
                    "This force represents truth, division, and understanding.",
                    "To my knowledge, Lumen has only manifested itself as the goddess of Sprites.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Neo Essence",
                Prompts = new[] { "neo essence" },
                Lines = new[]
                {
                    "Commander Calbrik and his subordinates appear to be using an energy source heretofore unknown to us.",
                    "Based on the limited records their invasion left behind, this so-called neo energy is used to power and enhance both technology and biology.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Recent Issue",
                Prompts = new[] { "recent issue" },
                Lines = new[]
                {
                    "I appreciate your eagerness to offer your mind towards my current predicament. This will take some time to explain.",
                    "Recently, I have been approached by some curious individuals from the Legion Intelligence on a breadth of seemingly unrelated topics. However, I believe these questions were constructed in a pointed manner so as to expose a certain... weakness in my functions.",
                    "Upon trying to recall these topics, I struggled to locate any kind of meaningful information. After these agents left the Library, I continued to ponder these topics in search of any fruitful answer I could come up with.",
                    "One topic that consistently evades any formulation of thought is... Eden. You can ask me about this next time for a more... direct demonstration.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Reverie",
                Prompts = new[] { "reverie" },
                Lines = new[]
                {
                    "Reverie is an intangible, primal force known as the Ancient of Magic.",
                    "This force represents magic, creativity, and the power of entropy.",
                    "Accounts of Reverie amount to mere sightings at best, and it is believed that this force manifests itself sporadically.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Secret Sheep Level",
                Prompts = new[] { "secret sheep level" },
                Lines = new[]
                {
                    "...",
                    "There is no secret sheep level.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Squall",
                Prompts = new[] { "squall" },
                Lines = new[]
                {
                    "Squall is an intangible, primal force known as the Ancient of Ice.",
                    "This force represents strength, construction, and the resistance of change.",
                    "The most recent records of Squall's manifestations date back to the Era of Worship, and is unclear if any have survived to this day.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "The Realm Eye",
                Prompts = new[] { "the realm eye", "you" },
                Lines = new[]
                {
                    "Me? How very kind of you. I have existed for many millennia, silently watching the affairs of the realm and beyond.",
                    "I took residence in this library as it reached its zenith, sharing my knowledge with the scribes so they may make records. Some came to know me as \u201dMr. Eyeball\u201d in more casual discussions.",
                    "When the curse was cast upon this place, the corruption's core specifically targeted this chamber, leaving me trapped ever since.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "Vylaria/Vylar Empire/Titun VII",
                Prompts = new[] { "vylaria", "vylar empire", "titun vii" },
                Lines = new[]
                {
                    "Based on records recovered from alien ships, the Vylar Empire appears to be the faction Commander Calbrik belongs to. It is ruled by Emperor Nozrak.",
                    "The Empire appears to be composed of its Imperial planet, Vylaria, noble planets that hold great influence, commoner planets that exist to serve the empire, prison planets that hold and torture enemies and colony planets fated only to be exploited.",
                    "Commander Calbrik's homeworld, Titun VII, is one of the many commoner planets belonging to the empire and despite its military prowess, it does not appear to hold much influence.",
                },
            });
            Topics.Add(new Topic
            {
                Name = "What's New? (Pre-Exalt Version 5.6.0.0 (Jan 2025))",
                Prompts = new[] { "what's new" },
                Lines = new[]
                {
                    "I have been reorganizing some historic catalogues and have new information to provide concerning the eras. If that interests you, you can ask me about the Primal Era next time we meet.",
                    "I have recently received inquiries about a 'new Realm' and many of its denizens that have evaded proper documentation until now. If that suits your fancy, you can ask me about a Flying Behemoth next time we meet.",
                },
                Archived = true,
            });
            Topics.Add(new Topic
            {
                Name = "What's New? (Post-Exalt Version 5.6.0.0 (Jan 2025))",
                Prompts = new[] { "what's new" },
                Lines = new[]
                {
                    "Proper study and documentation of the denizens of the 'new Realm' is still underway. Of course, this is a slow and error-fraught process given the present state of the Library.",
                    "In total, I have 10 new references from this investigation. If you'd like to see one of these findings, you can ask me about the Ravenous Rot.",
                    "I have been unfortunately occupied with a different issue that has greatly perplexed me. The issue, if properly uncovered, may have strong implications on the literature of the past and present.",
                    "If you are interested in assisting me in an intellectual pursuit, please ask me about my recent issue.",
                },
            });
            foreach (var t in Topics)
                if (!t.Archived)
                    foreach (var p in t.Prompts)
                        if (!ByPrompt.ContainsKey(p))
                            ByPrompt[p] = t;
        }

        internal static Topic Find(string chat)
        {
            Topic t;
            return chat != null && ByPrompt.TryGetValue(Normalize(chat), out t) ? t : null;
        }

        internal static string Normalize(string chat)
        {
            var sb = new StringBuilder(chat.Length);
            foreach (var word in chat.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (sb.Length > 0)
                    sb.Append(' ');
                sb.Append(word.Replace('\u2019', '\'').Replace('\u2018', '\'').ToLowerInvariant());
            }
            int n = sb.Length;
            while (n > 0 && ".!?,;: ".IndexOf(sb[n - 1]) >= 0)
                n--;
            return sb.ToString(0, n);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
