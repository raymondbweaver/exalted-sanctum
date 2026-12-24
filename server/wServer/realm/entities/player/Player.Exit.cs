using db;
namespace wServer.realm.entities
{
    partial class Player
    {
        private bool exitAccepted;
        private int exitRefusedAt = -1;

        internal const int ExitRefusedMS = 2000;

        internal void AcceptExit()
        {
            if (exitRefusedAt >= 0 && LogicTicker.ServerMs - exitRefusedAt < ExitRefusedMS) return;
            exitAccepted = true;
        }

        private void RefuseExit()
        {
            if (exitAccepted) exitRefusedAt = LogicTicker.ServerMs;
            exitAccepted = false;
        }

        protected override bool RefusesCondition(ConditionEffectIndex effect)
        {
            return exitAccepted && effect != ConditionEffectIndex.Invincible;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
