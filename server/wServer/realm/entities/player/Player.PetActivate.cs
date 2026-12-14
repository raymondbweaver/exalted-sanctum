using db;
namespace wServer.realm.entities
{
    partial class Player
    {
        private void ActivatePet(ActivateEffect eff)
        {
            if (eff.Proc != null && WearAllowed(eff.Proc)) SpawnFollower(eff.Proc);
        }

        private void SpawnFollower(ProcEffect eff)
        {
            ushort type;
            if (eff.ObjectId == null || !Manager.GameData.IdToObjectType.TryGetValue(eff.ObjectId, out type))
            {
                Missing("Pet object", eff.ObjectId);
                return;
            }
            float x = X, y = Y;
            if (eff.PosJitter > 0)
            {
                x += (float)(procRandom.NextDouble() * 2 - 1) * eff.PosJitter;
                y += (float)(procRandom.NextDouble() * 2 - 1) * eff.PosJitter;
                if (x < 0 || y < 0 || x >= Owner.Map.Width || y >= Owner.Map.Height || !Owner.IsPassable((int)x, (int)y, false)) { x = X; y = Y; }
            }
            int life = eff.LifetimeMS > 0 ? eff.LifetimeMS : eff.DurationMS;
            var follower = new Follower(this, type, life > 0 ? life : CreepLifeMS) { LifeGiven = life > 0 };
            Enlist(follower, new Position { X = x, Y = y }, 0);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
