namespace wServer.logic
{
    public enum CycleStatus
    {
        NotStarted,
        InProgress,
        Completed
    }

    public abstract class CycleBehavior : Behavior
    {
        public CycleStatus Status { get; protected set; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
