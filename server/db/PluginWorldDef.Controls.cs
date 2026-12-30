using System.Collections.Generic;

namespace db
{

    public sealed partial class PluginWorldDef
    {
        public Dictionary<string, PluginBoard> Boards;
        public Dictionary<string, PluginTable> Tables;
        public Dictionary<string, PluginStamp> Stamps;
        public Dictionary<string, PluginSpot> Points;
        public Dictionary<string, PluginPrompt> Prompts;
    }

    public sealed class PluginBoard
    {
        public float Near;
        public int HoldMs;
        public int PriorityMs, RestMs;
        public string Busy, Rest;
        public List<PluginCondition> OfferIf = new List<PluginCondition>();
        public bool OfferWaits;
    }

    public sealed class PluginTable
    {
        public int Start;
        public List<string> Inputs;
        public int[][] Next;
        public int[] Score;
        public string Board;
        public string StateVar, ScoreVar;
    }

    public sealed class PluginCountdown
    {
        public int Ms;
        public int LongestMs;
        public int GraceMs;
        public float Threshold;
    }

    public sealed class PluginStamp
    {
        public int Width, Height;
        public List<PluginSpot> Squares;
        public PluginTileState State;
        public float Margin;
        public int Ring;
        public int Ms, DeferMs;
    }

    public sealed class PluginPrompt
    {
        public int Ms, Done;
        public string Say, From, Note, Steps;
    }

    public enum PluginOccupied { Change, Skip, Defer }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
