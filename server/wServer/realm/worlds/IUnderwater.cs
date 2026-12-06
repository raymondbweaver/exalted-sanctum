namespace wServer.realm.worlds
{
    public interface IUnderwater
    {
        double BreathDrainPerSecond { get; }
        double BreathFillPerSecond { get; }

        bool NearAir(float x, float y);
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
