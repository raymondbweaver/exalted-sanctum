namespace ExaltedSanctum.Protocol
{
    public sealed class NetworkStep
    {
        public const int StepMs = 100;

        public bool ReadEveryFrame = true;

        private int next;
        private bool started;

        public bool SendDue { get; private set; }

        public bool Frame(int nowMs)
        {
            SendDue = !started || nowMs >= next;
            if (SendDue)
            {
                next = started && nowMs - next < StepMs ? next + StepMs : nowMs + StepMs;
                started = true;
            }
            return SendDue || ReadEveryFrame;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
