using System.Collections.Generic;
using RotK.Engine.Board;

namespace RotK.Engine
{
    public abstract record GameEvent;

    public sealed record GameStarted(int Players) : GameEvent;
    /// <summary>Each round of turn-order rolls, one entry per seat (0 = did not roll that round), and who starts.</summary>
    public sealed record TurnOrderRolled(IReadOnlyList<IReadOnlyList<int>> Rounds, int FirstPlayer) : GameEvent;
    public sealed record TurnStarted(int Player) : GameEvent;
    public sealed record DieRolled(int Player, int Value) : GameEvent;
    /// <summary>The spaces the token stepped through, in order, ending where it stopped.</summary>
    public sealed record TokenMoved(int Player, IReadOnlyList<string> Path) : GameEvent;
    public sealed record MoveBlocked(int Player, string Reason) : GameEvent;
    public sealed record CrownAwarded(int Player, CrownType Crown) : GameEvent;
    public sealed record StarsAwarded(int Player, int Amount, string Reason) : GameEvent;
    public sealed record CardDrawn(int Player, string Deck, string CardId) : GameEvent;
    public sealed record CardKept(int Player, string CardId) : GameEvent;
    public sealed record CardReturned(int Player, string Deck, string CardId) : GameEvent;
    public sealed record CardGiven(int From, int To, string Deck, string CardId) : GameEvent;
    public sealed record CardCancelled(int Player, string ActivityId, string FruitId) : GameEvent;
    public sealed record DeckReshuffled(string Deck) : GameEvent;
    public sealed record DetourStarted(int Player, DetourKind Kind, string EntranceId) : GameEvent;
    /// <summary>How: ScriptureTrio, InstantEscapeCard, Fruit (avoided), InstantEscapeSpace or Completed.</summary>
    public sealed record DetourEnded(int Player, string How) : GameEvent;
    public sealed record DecisionRequired(int Player, Decision Decision) : GameEvent;
    public sealed record TurnsLost(int Player, int Turns) : GameEvent;
    public sealed record TurnSkipped(int Player, int Remaining) : GameEvent;
    public sealed record PromotedToGlory(int Player) : GameEvent;
    public sealed record EnteredHeaven(int Player) : GameEvent;
    public sealed record EndTimerStarted(int Minutes, int DieValue) : GameEvent;
    public sealed record RaptureDrawn(int Player) : GameEvent;
    public sealed record GameEnded(string Reason, IReadOnlyList<PlayerScore> Scores, int? Winner, IReadOnlyList<int> TieRolls) : GameEvent;
}
