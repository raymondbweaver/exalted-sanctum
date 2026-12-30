using System.Collections.Generic;

namespace db
{

    public sealed partial class PluginWorldDef
    {
        public string Plugin, Name, World, Portal;
        public string Text;
        public int Capacity, Lifetime, Difficulty;
        public string Music;
        public bool AllowTeleport, AdminsOnly, Walls;

        public List<string> Bases { get; } = new List<string>();
        public List<PluginPiece> Pieces { get; } = new List<PluginPiece>();

        public Dictionary<string, int> Vars, PlayerVars;
        public Dictionary<string, PluginArea> Areas;
        public Dictionary<string, PluginSpot> Spots;
        public Dictionary<string, PluginTiles> Tiles;
        public Dictionary<string, PluginGathering> Gatherings;
        public Dictionary<string, PluginDevice> Devices;
        public Dictionary<string, PluginHiddenArea> Hidden;
        public Dictionary<string, PluginWorldLook> Looks;
        public Dictionary<string, PluginSteps> Steps;
        public Dictionary<string, PluginNote> Notes;
        public List<PluginRule> Rules { get; } = new List<PluginRule>();
    }

    public sealed class PluginWorldLook
    {
        public ExaltedSanctum.Protocol.PluginLook Look;
        public string Ground, Object;
    }

    public sealed class PluginPiece
    {
        public int X, Y;
        public string As;
        public string Name;
        public List<string> Maps { get; } = new List<string>();
    }

    public sealed class PluginArea
    {
        public int X0, Y0, X1, Y1;
        public bool Contains(float x, float y) { return x >= X0 && y >= Y0 && x < X1 + 1 && y < Y1 + 1; }
    }

    public struct PluginSpot { public float X, Y; }

    public sealed class PluginHiddenArea
    {
        public PluginArea Area;
        public List<PluginSpot> Squares;
        public bool StartsHidden;

        public int Count { get { return Area == null ? Squares.Count : (Area.X1 - Area.X0 + 1) * (Area.Y1 - Area.Y0 + 1); } }

        public IEnumerable<int> On(int width)
        {
            if (Area == null) { foreach (var s in Squares) yield return (int)s.Y * width + (int)s.X; yield break; }
            for (int y = Area.Y0; y <= Area.Y1; y++)
                for (int x = Area.X0; x <= Area.X1; x++) yield return y * width + x;
        }
    }

    public sealed class PluginTiles
    {
        public PluginArea Area;
        public string Start;
        public Dictionary<string, PluginTileState> States;
    }

    public sealed class PluginTileState
    {
        public string Ground;
        public string Object;
        public bool SetsObject;
    }

    public sealed class PluginDevice
    {
        public string Object, Board, Refusal;
        public PluginSpot At;
        public int WaitMs, PlayerWaitMs;
        public bool Turns;
        public List<PluginCondition> If;
        public PluginPanel Panel;
        public string Note;
    }

    public sealed class PluginPanel
    {
        public string Title, Text;
        public List<PluginPanelButton> Buttons { get; } = new List<PluginPanelButton>();
    }

    public sealed class PluginPanelButton
    {
        public string Name, Label;
        public List<PluginCondition> If;
    }

    public sealed class PluginSteps
    {
        public string Title;
        public int Count;
        public List<string> Names;
    }

    public sealed class PluginNote { public string Title, Text; public ExaltedSanctum.Protocol.PluginNotePicture Picture; }

    public sealed class PluginGathering
    {
        public string Area, Tiles, Open, Closed;
        public int Players;
        public float Share;
        public int WaitMs;
        public bool Latecomers;
        public PluginCountdown Countdown;
    }

    public enum PluginEvent { Start, Arrived, Died, Enter, Leave, Used, After, Every, Timer, Var, PlayerVar, Gathered, Wiped, Phase, PhaseEnded, FightLost, Pressed,
        Taken, Offered, Released, PlayerTimer, PlayerTimerLost, Counting, Stamped, StampDeferred, StampSkipped, StampEnded, PromptEnded, Warned }

    public sealed class PluginRule
    {
        public string Name;
        public PluginEvent When;
        public string Subject;
        public int Ms;
        public PluginCompare Compare;
        public bool OncePerWorld, OncePerPlayer;
        public List<PluginCondition> If = new List<PluginCondition>();
        public List<PluginAction> Do { get; } = new List<PluginAction>();

        public bool HasPlayer { get { return PlayerOf(When); } }
        public static bool PlayerOf(PluginEvent e)
        {
            return e == PluginEvent.Arrived || e == PluginEvent.Enter || e == PluginEvent.Leave || e == PluginEvent.Used || e == PluginEvent.PlayerVar || e == PluginEvent.Pressed
                || e == PluginEvent.Taken || e == PluginEvent.Offered || e == PluginEvent.PlayerTimer || e == PluginEvent.PromptEnded;
        }
    }

    public sealed class PluginCompare
    {
        public int? Is, Not, AtLeast, AtMost;
        public bool Holds(int n) { return (Is == null || n == Is) && (Not == null || n != Not) && (AtLeast == null || n >= AtLeast) && (AtMost == null || n <= AtMost); }
    }

    public enum PluginSubject { Var, PlayerVar, Alive, Inside, Tiles, Prompt }

    public sealed class PluginCondition
    {
        public PluginSubject Kind;
        public string Subject, State;
        public PluginCompare Compare;
    }

    public enum PluginDo { Set, Add, Random, SetPlayer, AddPlayer, Tiles, Say, Timer, StopTimer, Spawn, Remove, Move, Device, Finish, Credit, Effect, CancelEffect, Hide, Show, Look, Steps, HideSteps, Note,
        Progress, Release, Step, ResetTable, PlayerTimer, StopPlayerTimer, Save, Stamp, CancelStamp, Prompt, EndPrompt, Beneath, Trail, Music, Carry, PutDown }
    public enum PluginWho { Player, World, Area }

    public sealed partial class PluginAction
    {
        public PluginDo Kind;
        public string Subject;
        public string To;
        public int N, M;
        public PluginWho Who;
        public string Text, From;
        public PluginSpot At;
        public bool Flag;
        public float Share;
        public ExaltedSanctum.Protocol.PluginEffect Effect;
        public string On, EndOn, Gathering;
        public bool HasPlace;
        public PluginSpot End;
        public PluginOccupied Occupied;
        public float Margin;
        public string Saved, SavedBy;
        public string Fight;
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
