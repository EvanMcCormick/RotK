using System.Collections.Generic;
using RotK.Engine.Board;

namespace RotK.Engine
{
    public enum Phase { NotStarted, AwaitingRoll, AwaitingDecision, Resolving, GameOver }

    /// <summary>A lane trip is a Temptation Sidetrack when the player lands on the entrance, and a Path of Sin when a card sends them (R9.0).</summary>
    public enum DetourKind { TemptationSidetrack, PathOfSin }

    public enum EscapeKind { ScriptureTrio, InstantEscapeCard, Fruit }

    public enum DecisionKind { Escape, FruitCancel }

    public enum TaskKind { Move, ResolveLanding, ApplyActivity, ApplyEffect }

    public sealed class Detour
    {
        public string EntranceId { get; set; } = "";
        public DetourKind Kind { get; set; }
        /// <summary>Position along the out-and-back route; -1 means still on the entrance.</summary>
        public int Step { get; set; } = -1;
        /// <summary>Scripture cards may not be used to get out (Carnal Mind).</summary>
        public bool NoScripture { get; set; }
    }

    public sealed class PlayerState
    {
        public string Name { get; set; } = "";
        public bool IsBot { get; set; }
        /// <summary>Used only by the Children card (D5).</summary>
        public int Children { get; set; }
        public string SpaceId { get; set; } = "";
        /// <summary>Index on the main path; while on a detour, the entrance's index.</summary>
        public int PathIndex { get; set; }
        public Detour? Detour { get; set; }
        public int Stars { get; set; }
        public List<CrownType> Crowns { get; set; } = new List<CrownType>();
        public List<string> Scripture { get; set; } = new List<string>();
        public List<string> Fruit { get; set; } = new List<string>();
        /// <summary>Keepable Activity cards in hand (Instant Means of Escape).</summary>
        public List<string> KeptActivity { get; set; } = new List<string>();
        public int MissTurns { get; set; }
        public bool Promoted { get; set; }
        public bool InHeaven { get; set; }

        public bool Righteous => Crowns.Contains(CrownType.Righteousness);
    }

    public sealed class EscapeOption
    {
        public EscapeKind Kind { get; set; }
        public string? CardId { get; set; }
    }

    /// <summary>A choice the engine is waiting for. Only <see cref="Player"/> may answer it.</summary>
    public sealed class Decision
    {
        public DecisionKind Kind { get; set; }
        public int Player { get; set; }
        /// <summary>Escape: the lane entrance and what kind of trip it would be.</summary>
        public string? EntranceId { get; set; }
        public DetourKind DetourKind { get; set; }
        public bool NoScripture { get; set; }
        public List<EscapeOption> Escapes { get; set; } = new List<EscapeOption>();
        /// <summary>FruitCancel: the Activity card drawn and the Fruit cards that can cancel it.</summary>
        public string? ActivityCardId { get; set; }
        public List<string> FruitIds { get; set; } = new List<string>();
    }

    /// <summary>One step of resolving a turn. Steps a step creates run before older ones.</summary>
    public sealed class PendingTask
    {
        public TaskKind Kind { get; set; }
        public int Player { get; set; }
        public int Spaces { get; set; }
        public string? CardId { get; set; }
        public int EffectIndex { get; set; }
        /// <summary>For Move: the drawer of the card, so all-player moves are reported against it.</summary>
        public bool Resolve { get; set; } = true;
    }

    public sealed class PlayerScore
    {
        public int Player { get; set; }
        public int Stars { get; set; }
        public int CrownStars { get; set; }
        public int CardBonus { get; set; }
        public int AllFruitBonus { get; set; }
        public int Total { get; set; }
        /// <summary>On a Path of Sin when the Rapture came (R11.2).</summary>
        public bool Lost { get; set; }
    }

    /// <summary>The whole game as plain data: save it, send it, or hand it to a new host.</summary>
    public sealed class GameState
    {
        public int Version { get; set; } = 1;
        public string RulesVersion { get; set; } = EngineInfo.RulesVersion;
        public Phase Phase { get; set; } = Phase.NotStarted;
        public List<PlayerState> Players { get; set; } = new List<PlayerState>();
        /// <summary>Seat whose turn it is. Seats run clockwise; the player to a seat's left is the next seat.</summary>
        public int CurrentPlayer { get; set; }
        public Rng Rng { get; set; } = new Rng(0);
        /// <summary>Top of each deck is index 0.</summary>
        public List<string> ActivityDeck { get; set; } = new List<string>();
        public List<string> ActivityDiscard { get; set; } = new List<string>();
        public List<string> ScriptureDeck { get; set; } = new List<string>();
        public List<string> FruitDeck { get; set; } = new List<string>();
        public Decision? Decision { get; set; }
        public List<PendingTask> Pending { get; set; } = new List<PendingTask>();
        public bool ExtraTurn { get; set; }
        /// <summary>Minutes on the end timer once the first player reaches Heaven (R12.4).</summary>
        public int? TimerMinutes { get; set; }
        public int TurnNumber { get; set; }
        public int CommandCount { get; set; }
        public string? EndReason { get; set; }
        public List<PlayerScore> Scores { get; set; } = new List<PlayerScore>();
        public int? Winner { get; set; }
    }
}
