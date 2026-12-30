using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    internal sealed partial class PluginContent : PluginEnemyReader.INames
    {
        private const string EncounterFolder = "server/encounters/";

        public readonly List<PluginEnemy> Enemies = new List<PluginEnemy>(), Bosses = new List<PluginEnemy>();

        private void ReadEnemies()
        {
            var children = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in files.Paths.Where(p => IsIn(p, EncounterFolder)))
            {
                if (!PluginLint.Kept(() =>
                {
                if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) throw Refuse(path + " is not a .json file");
                var file = PluginManifest.ReadObject(files.Read(path), path);
                bool boss = file["phases"] != null;
                Needs(boss ? "bosses.1" : "enemies.1", path);
                string name = TextOf(file, "enemy", path), at = path + ", \"" + name + "\"";
                Def d;
                if (!Objects.TryGetValue(name, out d) || !d.Enemy || d.Class != "Character") throw Refuse(at + ": it is not an enemy (Class Character, with <Enemy />) of this plugin").About("name", name);
                if (children.ContainsKey(d.Full)) throw Refuse(at + ": this enemy has another file already");
                var reader = new PluginEnemyReader(d.Element, this);
                (boss ? Bosses : Enemies).Add(new PluginEnemy { Plugin = manifest.Id, Name = d.Full, Root = boss ? reader.ReadBoss(file, at) : reader.Read(file, at) });
                foreach (var n in reader.WorldNames) PluginLint.Kept(() => CheckWorldName(n));
                foreach (var n in reader.AreaNames)
                    PluginLint.Kept(() =>
                    {
                        if (!Worlds.Any(w => w.Areas.ContainsKey(n[1])))
                            throw Refuse(n[0] + ": no world of this plugin has the area \"" + n[1] + "\"").About("world", "").About("named", n[1]);
                    });
                UsesEffects |= reader.Warns;
                if (reader.Throws) { UsesEffects = true; ClientFeatures.Add(PluginEffectRules.ThrowFeature); }
                children[d.Full] = reader.Children.ToList();
                if (reader.HasLoot && Loot.Any(c => string.Equals((string)c.Attribute("id"), d.Full, StringComparison.OrdinalIgnoreCase)))
                    throw Refuse(at + ": it has loot here and in a <QuestChests> file");
                })) PluginLint.Lose("boss");
            }
            PluginLint.Kept(() =>
            {
            foreach (var name in children.Keys)
                if (Makes(name, name, children, new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                    throw Refuse(EncounterFolder.TrimEnd('/') + ": \"" + name + "\" makes enemies that make it again, without end");
            });
            PluginLint.Kept(CheckFightRules);
        }

        private void CheckWorldName(string[] name)
        {
            if (name.Length == 2)
            {
                if (!Worlds.Any(w => w.Vars.ContainsKey(name[1]))) throw Refuse(name[0] + ": no world of this plugin has the variable \"" + name[1] + "\"").About("world", "").About("named", name[1]);
                return;
            }
            PluginTiles tiles;
            if (!Worlds.Any(w => w.Tiles.TryGetValue(name[1], out tiles) && tiles.States.ContainsKey(name[2])))
                throw Refuse(name[0] + ": no world of this plugin has the tiles \"" + name[1] + "\" with the state \"" + name[2] + "\"").About("world", "").About("named", name[1]).About("named", name[2]);
        }

        private void CheckFightRules()
        {
            foreach (var w in Worlds)
                foreach (var r in w.Rules)
                {
                    var music = r.Do.FirstOrDefault(a => a.Kind == PluginDo.Music && a.Fight != null && !Bosses.Any(b => string.Equals(b.Name, a.Fight, StringComparison.OrdinalIgnoreCase)));
                    if (music != null) PluginLint.Fault(Refuse("server/worlds/" + w.Name.Substring(w.Name.IndexOf(':') + 1) + ".json, rule \"" + r.Name + "\", fight: \"" + music.Fight + "\" is not a boss of this plugin (an enemy whose file has phases)").About("boss", ""));
                }
            CheckWarnedRules();
            foreach (var w in Worlds)
                foreach (var r in w.Rules.Where(r => r.When == PluginEvent.Phase || r.When == PluginEvent.PhaseEnded || r.When == PluginEvent.FightLost))
                {
                  PluginLint.Kept(() =>
                  {
                    string at = "server/worlds/" + w.Name.Substring(w.Name.IndexOf(':') + 1) + ".json, rule \"" + r.Name + "\"";
                    var of = r.Subject.Split(new[] { '|' }, 2);
                    var boss = Bosses.FirstOrDefault(b => string.Equals(b.Name, of[0], StringComparison.OrdinalIgnoreCase));
                    if (boss == null) throw Refuse(at + ": \"" + of[0] + "\" is not a boss of this plugin (an enemy whose file has phases)").About("boss", "");
                    if (of.Length > 1 && !boss.Root["phases"].Any(p => (string)p["name"] == of[1])) throw Refuse(at + ": \"" + of[0] + "\" has no phase \"" + of[1] + "\"").About("boss", "");
                  });
                }
        }

        private void CheckShotProfiles(Def d)
        {
            foreach (var e in d.Element.Descendants("ShotProfile"))
            {
                string at = d.Element.Annotation<string>() + ", ShotProfile", cover = (string)e.Attribute("cover") ?? "normal", ground = (string)e.Attribute("ground") ?? "normal";
                Needs(ShotCover.Feature, at);
                ClientFeatures.Add(ShotCover.Feature);
                if (!d.Enemy || e.Parent.Name != "Projectile" || e.Parent.Parent != d.Element || e.Parent.Elements("ShotProfile").Count() > 1) throw Refuse(at + ": it belongs in an enemy's Projectile, once");
                var other = e.Attributes().FirstOrDefault(a => a.Name != "cover" && a.Name != "ground");
                if (other != null) throw Refuse(at + ": the attribute " + other.Name + " is not known");
                if (Array.IndexOf(ExaltedSanctum.Protocol.ShotCover.Covers, cover) < 0) throw Refuse(at + ": cover is none of " + string.Join(", ", ExaltedSanctum.Protocol.ShotCover.Covers));
                if (ground != "normal" && ground != "none") throw Refuse(at + ": ground is normal or none");
                if (e.Elements().Any(o => o.Name != "ObjectId" && o.Name != "GroundId")) throw Refuse(at + ": it holds something else than ObjectId and GroundId");
                CheckSeenOver(e, at);
                if (cover == "only" != e.Elements("ObjectId").Any()) throw Refuse(at + ": cover=\"only\" and the ObjectIds it counts belong together");
                foreach (var o in e.Elements("ObjectId"))
                {
                    ushort type;
                    var thing = data.IdToObjectType.TryGetValue(o.Value, out type) ? data.ObjectTypeToElement[type] : Find(o.Value).Element;
                    if (thing.Element("Static") == null || thing.Element("Enemy") != null) throw Refuse(at + ": \"" + o.Value + "\" is no wall or other fixed thing");
                }
            }
        }

        private void CheckSeenOver(System.Xml.Linq.XElement profile, string at)
        {
            var seen = profile.Elements("GroundId").Select(g => g.Value).ToList();
            if (seen.Count == 0) return;
            Needs(ShotCover.SeenFeature, at);
            ClientFeatures.Add(ShotCover.SeenFeature);
            if (seen.Count > ShotCover.MaxSeen) throw Refuse(at + ": it names " + seen.Count + " grounds, and " + ShotCover.MaxSeen + " are the most");
            if (profile.Parent.Element("LaserDistance") != null) throw Refuse(at + ": a laser is drawn whole, so it takes no GroundId");
            if (seen.Distinct().Count() != seen.Count) throw Refuse(at + ": it names a ground twice");
        }

        private static bool Makes(string from, string what, Dictionary<string, List<string>> children, HashSet<string> seen)
        {
            List<string> made;
            if (!seen.Add(from) || !children.TryGetValue(from, out made)) return false;
            return made.Any(m => string.Equals(m, what, StringComparison.OrdinalIgnoreCase) || Makes(m, what, children, seen));
        }

        void PluginEnemyReader.INames.Needs(string feature, string at) { Needs(feature, at); }

        string PluginEnemyReader.INames.Enemy(string name, string at)
        {
            string full = Full(name, false, true, at, "it makes");
            ushort type;
            ObjectDesc desc;
            bool enemy = data.IdToObjectType.TryGetValue(full, out type) ? data.ObjectDescs.TryGetValue(type, out desc) && desc.Enemy && desc.Class == "Character" : Find(full).Enemy;
            if (!enemy) throw Refuse(at + ": it makes \"" + name + "\", which is not an enemy");
            return full;
        }

        string PluginEnemyReader.INames.Thing(string name, string at)
        {
            string full = Full(name, false, true, at, "it names");
            ushort type;
            if (data.IdToObjectType.TryGetValue(full, out type) ? data.Items.ContainsKey(type) : Find(full).Item) throw Refuse(at + ": it names \"" + name + "\", which is an item");
            return full;
        }

        string PluginEnemyReader.INames.Item(string name, string at) { return ItemName(name, at); }

        string PluginEnemyReader.INames.Ground(string name, string at) { return Full(name, true, true, at, "it names the ground"); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
