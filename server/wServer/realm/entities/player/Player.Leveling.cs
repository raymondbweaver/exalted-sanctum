using db;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private static readonly Dictionary<string, Tuple<int, int>> QuestLevels = new Dictionary<string, Tuple<int, int>>
        {
            {"Deathmage", Tuple.Create(1, 11)},
            {"Great Coil Snake", Tuple.Create(6, 20)},
            {"Lich", Tuple.Create(5, 20)},
            {"Actual Lich", Tuple.Create(5, 20)},
            {"Ent Ancient", Tuple.Create(5, 20)},
            {"Actual Ent Ancient", Tuple.Create(5, 20)},
            {"Oasis Giant", Tuple.Create(8, 20)},
            {"Ghost King", Tuple.Create(10, 20)},
            {"Actual Ghost King", Tuple.Create(10, 20)},
            {"Cyclops God", Tuple.Create(10, 20)},
            {"Phoenix Lord", Tuple.Create(9, 20)},
            {"Phoenix Reborn", Tuple.Create(9, 20)},
            {"Red Demon", Tuple.Create(15, 20)},
        };

        public static Tuple<int, int, int, int> QuestRange(ObjectDesc desc)
        {
            if (desc == null || !desc.Quest) return null;
            return questRanges.GetOrAdd(desc, MakeQuestRange);
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<ObjectDesc, Tuple<int, int, int, int>> questRanges =
            new System.Collections.Concurrent.ConcurrentDictionary<ObjectDesc, Tuple<int, int, int, int>>();
        private static readonly Func<ObjectDesc, Tuple<int, int, int, int>> MakeQuestRange = desc =>
        {
            int level = desc.Level ?? 20;
            int kind = desc.Encounter ? 3 : desc.Hero ? 2 : 1;
            int min = Math.Max(1, level - 5), max = desc.Hero || desc.Encounter || level >= 8 ? 20 : level + 5;
            Tuple<int, int> range;
            if (!desc.Encounter && QuestLevels.TryGetValue(desc.ObjectId, out range)) { min = range.Item1; max = range.Item2; }
            if (level < 19) max = Math.Min(max, 19);
            return Tuple.Create(level, min, max, kind);
        };

        private bool QuestOffered(Enemy e)
        {
            var q = QuestRange(e.ObjectDesc);
            return q != null && Level >= q.Item2 && Level <= q.Item3;
        }

        private Entity questEntity;

        public Entity Quest
        {
            get { return questEntity; }
        }

        private static int GetExpGoal(int level)
        {
            if (level < 120) return 50 + (level - 1) * 100;
        	return 50;
        }
        

        private static int GetLevelExp(int level)
        {
            if (level == 0) return 0;
            if (level < 120) return 50*(level - 1) + (level - 2)*(level - 1)*50;
            return 2000;
        }

        private static int GetFameGoal(int fame)
        {
            if (fame >= 15000) return 0;
            if (fame >= 5000) return 15000;
            if (fame >= 1500) return 5000;
            if (fame >= 500) return 1500;
            if (fame >= 20) return 500;
            return 20;
        }

        public int GetStars()
        {
            int ret = 0;
            foreach (ClassStats i in client.Account.Stats.ClassStates)
            {
                if (i.BestFame >= 15000) ret += 5;
                else if (i.BestFame >= 5000) ret += 4;
                else if (i.BestFame >= 1500) ret += 3;
                else if (i.BestFame >= 500) ret += 2;
                else if (i.BestFame >= 20) ret += 1;
            }
            return ret;
        }

        public bool HasStars(int required)
        {
            return client.Account.Rank >= 6 || Stars >= required;
        }

        public Entity FindQuest()
        {
            Entity ret = null, other = null;
            double best = double.MaxValue, otherScore = double.MaxValue;
            foreach (var kv in Owner.Quests)
            {
                Enemy i = kv.Value;
                var q = QuestRange(i.ObjectDesc);
                if (q == null) continue;
                double dist = this.DistSqr(i);
                if (Level >= q.Item2 && Level <= q.Item3)
                {
                    if (dist < best) { best = dist; ret = i; }
                    continue;
                }
                double score = Math.Abs(q.Item1 - Level)*1e8 + dist;
                if (score < otherScore) { otherScore = score; other = i; }
            }
            return ret ?? other;
        }

        private void HandleQuest(RealmTime time)
        {
            if (time.tickCount % Manager.Logic.TicksFor(5000) == 0 ||
 questEntity == null || questEntity.Owner == null)
            {
                Entity newQuest = FindQuest();
                if (newQuest != null && newQuest != questEntity)
                {
                    SendQuestSoon(newQuest.Id);
                    questEntity = newQuest;
                    announcedQuests.Add(newQuest.Id);
                }
                else if (newQuest == null && questEntity != null)
                {
                    questEntity = null;
                    client.SendPacket(new QuestObjIdPacket { ObjectID = -1 });
                }
            }
            if (time.tickCount % Manager.Logic.TicksFor(1000) == 0) AnnounceNearbyQuests();
        }

        private void SendQuestSoon(int questId)
        {
            Owner.Timers.Add(new WorldTimer(100, (w, t) => client.SendPacket(new QuestObjIdPacket { ObjectID = questId })));
        }

        internal void SendBossBars(params int[] ids)
        {
            client.SendPacket(new QuestObjIdPacket { ObjectID = questEntity != null && questEntity.Owner != null ? questEntity.Id : -1, Bars = ids });
        }

        private readonly HashSet<int> announcedQuests = new HashSet<int>();
        private void AnnounceNearbyQuests()
        {
            announcedQuests.RemoveWhere(id => !Owner.Quests.ContainsKey(id));
            var quest = questEntity as Enemy;
            bool offeredOnly = quest != null && quest.Owner != null && QuestOffered(quest);
            bool sent = false;
            foreach (var kv in Owner.Quests)
            {
                Enemy i = kv.Value;
                if (announcedQuests.Count >= 5) break;
                if (i.ObjectDesc == null || !i.ObjectDesc.Quest || announcedQuests.Contains(i.Id)) continue;
                if (MathsUtils.DistSqr(i.X, i.Y, X, Y) > 30 * 30) continue;
                if (offeredOnly && !QuestOffered(i)) continue;
                announcedQuests.Add(i.Id);
                client.SendPacket(new QuestObjIdPacket { ObjectID = i.Id });
                sent = true;
            }
            if (sent && questEntity != null && questEntity.Owner != null) client.SendPacket(new QuestObjIdPacket { ObjectID = questEntity.Id });
        }

        private void CalculateFame()
        {
            int newFame = 0;
            const int level20Xp = 18050;
            if (Experience <= level20Xp) newFame = Experience/900;
            else newFame = level20Xp/900 + (Experience - level20Xp)/2000;
            if (newFame != Fame && this != null && this.Owner != null)
            {
                Fame = newFame;
                int newGoal;
                ClassStats state = client.Account.Stats.ClassStates.SingleOrDefault(_ => _.ObjectType == ObjectType);
                if (state != null && state.BestFame > Fame)
                    newGoal = GetFameGoal(state.BestFame);
                else
                    newGoal = GetFameGoal(Fame);
                if (newGoal != FameGoal)
                {
                    BroadcastSync(new NotificationPacket
                    {
                        ObjectId = Id,
                        Color = new ARGB(0xFF00FF00),
                        Text = "Class Quest Completed!"
                    }, p => this.Dist(p) < 25);
                    if (state == null) client.Account.Stats.ClassStates.Add(state = new ClassStats { ObjectType = ObjectType });
                    state.BestFame = Math.Max(state.BestFame, Fame);
                    Stars = GetStars();
                }
                FameGoal = newGoal;
                UpdateCount++;
            }
        }

        private static Random LevelRoll => wServer.logic.Behavior.Random;

        public bool CheckLevelUp()
        {
            if (Experience - GetLevelExp(Level) >= ExperienceGoal && Level < 20)
            {
                Level++;
                if (Level == 20 && XpBoost > 0)
                    XpBoost = 0;
                ExperienceGoal = GetExpGoal(Level);
                if (Level < 21 && this != null && this.Owner != null && this.Client != null)
                {
                    try
                    {
                        foreach (XElement i in Manager.GameData.ObjectTypeToElement[ObjectType].Elements("LevelIncrease"))
                        {
                            int min = int.Parse(i.Attribute("min").Value);
                            int max = int.Parse(i.Attribute("max").Value) + 1;
                            int limit =
                                int.Parse(
                                    Manager.GameData.ObjectTypeToElement[ObjectType].Element(i.Value).Attribute("max").Value);
                            int idx = StatsManager.StatsNameToIndex(i.Value);
                            if (Level < 21)
                            {
                                lock (LevelRoll) Stats[idx] += LevelRoll.Next(min, max);
                            }
                            if (Stats[idx] > limit)
                            {
                                Stats[idx] = limit;
                            }
                        }
                    }
                    catch { }
                    if (BloodRitualLevel != 0) CalculateBoost();
                    HP = Stats[0] + Boost[0];
                    MP = Stats[1] + Boost[1];
                    UpdateCount++;
                }

                questEntity = null;
                if (Level == 5 || Level == 20) client.Save();
                return true;
            }
            CalculateFame();
            return false;
        }

        public int GearXpBonus()
        {
            int sum = 0;
            for (int i = 0; i < 4 && i < Inventory.Length; i++)
                if (Inventory[i] != null) sum += Inventory[i].XpBonus;
            return sum + EnchantXpPercent;
        }

        public int BoostedXp(int exp)
        {
            long percent = 100 + ((XpBoost ?? 0) > 1 ? (XpBoost.Value - 1) * 100 : 0) + GearXpBonus() + ExaltationXpPercent;
            var fx = DungeonEffects;
            if (fx != null && System.Math.Abs(fx.XpMult - 1) > 1e-9)
                return (int)(exp * percent / 100.0 * fx.XpMult + 1e-6);
            return (int)(exp * percent / 100);
        }

        public void KillXpNearby(int exp)
        {
            if (exp <= 0) return;
            Experience += BoostedXp(exp);
            UpdateCount++;
            CheckLevelUp();
        }

        public bool EnemyKilled(Enemy enemy, int exp, bool killer, int slotId)
        {
            try
            {
                if (enemy == questEntity)
                    BroadcastSync(new NotificationPacket
                    {
                        ObjectId = Id,
                        Color = new ARGB(0xFF00FF00),
                        Text = "Quest Complete!"
                    }, p => this.Dist(p) < 25);
                if (exp > 0)
                {
                    Experience += BoostedXp(exp);
                    UpdateCount++;
                }
                fames.Killed(enemy, killer, slotId);
                FillMeters(enemy, exp);
                AccountXpKilled(enemy);
                MissionKilled(enemy);
                return CheckLevelUp();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return false;
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
