using System.Linq;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class QuestsCommand : Command
    {
        public QuestsCommand() : base("quests", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int level;
            if (!int.TryParse(args.Trim(), out level)) level = player.Level;
            var quest = player.FindQuest();
            player.SendInfo("Quest: " + (quest == null ? "none" : quest.ObjectDesc.ObjectId + " at " + (int)quest.X + ", " + (int)quest.Y));
            var offered = player.Owner.Quests.Values
                .Select(e => new { Name = e.ObjectDesc?.ObjectId, Desc = e.ObjectDesc, Range = Player.QuestRange(e.ObjectDesc) })
                .Where(e => e.Range != null && level >= e.Range.Item2 && level <= e.Range.Item3)
                .GroupBy(e => e.Name)
                .OrderByDescending(g => g.First().Range.Item4).ThenBy(g => g.Key)
                .Select(g =>
                {
                    var r = g.First().Range;
                    string kind = g.First().Desc.Encounter ? ", Encounter" : g.First().Desc.Hero ? ", Hero" : "";
                    return g.Key + " x" + g.Count() + " (" + r.Item1 + ", " + r.Item2 + "-" + r.Item3 + kind + ")";
                }).ToList();
            player.SendInfo("Quests at level " + level + ": " + (offered.Count == 0 ? "none" : string.Join("; ", offered)));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
