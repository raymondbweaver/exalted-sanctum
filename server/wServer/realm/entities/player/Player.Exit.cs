using db;
namespace wServer.realm.entities
{
    partial class Player
    {
        private bool exitAccepted;
        private int exitRefusedAt = -1;

        internal const int ExitRefusedMS = 2000;

        public bool ExitAccepted { get { return exitAccepted; } }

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
// Last modified by raymond at 1:10 AM EST December 14th, 2026
