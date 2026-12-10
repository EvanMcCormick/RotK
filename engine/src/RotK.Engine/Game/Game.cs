using System;
using System.Collections.Generic;
using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;

namespace RotK.Engine
{
    public sealed class InvalidCommandException : Exception
    {
        public InvalidCommandException(string message) : base(message) { }
    }

    /// <summary>
    /// The rules engine. Every rule cites its ID in docs/rules/RULES.md. Commands go in, events come out,
    /// and <see cref="State"/> is plain data that can be saved or handed to another host at any moment.
    /// </summary>
    public sealed partial class Game
    {
        readonly Dictionary<string, ActivityCard> _activity;
        readonly Dictionary<string, ScriptureCard> _scripture;
        readonly Dictionary<string, FruitCard> _fruit;
        List<GameEvent> _events = new List<GameEvent>();

        public BoardDefinition Board { get; }
        public CardSet Cards { get; }
        public BoardRoutes Routes { get; }
        public GameState State { get; private set; }

        public Game(BoardDefinition board, CardSet cards, GameState? state = null)
        {
            Board = board;
            Cards = cards;
            Routes = new BoardRoutes(board);
            _activity = cards.Activity.Cards.ToDictionary(c => c.Id);
            _scripture = cards.Scripture.Cards.ToDictionary(c => c.Id);
            _fruit = cards.Fruit.Cards.ToDictionary(c => c.Id);
            State = state ?? new GameState();
        }

        public ActivityCard Activity(string id) => _activity[id];
        public ScriptureCard Scripture(string id) => _scripture[id];
        public FruitCard Fruit(string id) => _fruit[id];

        /// <summary>Validates and applies a command. Returns the events it produced, in order.</summary>
        public IReadOnlyList<GameEvent> Apply(Command command)
        {
            _events = new List<GameEvent>();
            switch (command)
            {
                case StartGame s:
                    if (State.Phase != Phase.NotStarted) throw new InvalidCommandException("The game has already started.");
                    Start(s);
                    break;
                case TimeUp _:
                    if (State.Phase == Phase.GameOver) throw new InvalidCommandException("The game is over.");
                    if (State.TimerMinutes == null) throw new InvalidCommandException("The end timer has not started (R12.4).");
                    State.CommandCount++;
                    EndGame("TimeUp");
                    break;
                default:
                    if (!LegalCommands(command.PlayerIndex).Contains(command))
                        throw new InvalidCommandException($"{command} is not legal now (phase {State.Phase}).");
                    State.CommandCount++;
                    Handle(command);
                    break;
            }
            return _events;
        }

        /// <summary>Commands the given player may send right now (used by the UI and bots). TimeUp is the host's and is not listed.</summary>
        public IReadOnlyList<Command> LegalCommands(int player)
        {
            var list = new List<Command>();
            switch (State.Phase)
            {
                case Phase.AwaitingRoll when player == State.CurrentPlayer:
                    list.Add(new RollDie(player));
                    break;
                case Phase.AwaitingDecision when State.Decision != null && State.Decision.Player == player:
                    var d = State.Decision;
                    if (d.Kind == DecisionKind.Escape)
                    {
                        list.AddRange(d.Escapes.Select(o => new ChooseEscape(player, o.Kind, o.CardId)));
                        list.Add(new DeclineEscape(player));
                    }
                    else
                    {
                        list.AddRange(d.FruitIds.Select(f => new PlayFruitCancel(player, f)));
                        list.Add(new DeclineFruitCancel(player));
                    }
                    break;
            }
            return list;
        }

        void Emit(GameEvent e) => _events.Add(e);

        // ---------- Start and turns (R1, R2) ----------

        void Start(StartGame s)
        {
            if (s.Players.Count < 2 || s.Players.Count > 6) throw new InvalidCommandException("2 to 6 players (R1.1).");
            State.Rng = new Rng(s.Seed);
            var start = Board.StartSpace.Id;
            State.Players = s.Players.Select(p => new PlayerState
            {
                Name = p.Name, IsBot = p.IsBot, Children = Math.Max(0, p.Children), SpaceId = start, PathIndex = 0, // R3.1
            }).ToList();

            // R1.2: shuffle every deck (the Rapture card is part of the Activity deck).
            State.ActivityDeck = Cards.Activity.Cards.Select(c => c.Id).ToList();
            State.ScriptureDeck = Cards.Scripture.Cards.Select(c => c.Id).ToList();
            State.FruitDeck = Cards.Fruit.Cards.Select(c => c.Id).ToList();
            State.Rng.Shuffle(State.ActivityDeck);
            State.Rng.Shuffle(State.ScriptureDeck);
            State.Rng.Shuffle(State.FruitDeck);
            Emit(new GameStarted(s.Players.Count));

            // R2.1: everyone rolls; the highest starts; tied highest rollers roll again.
            var rounds = new List<IReadOnlyList<int>>();
            var contenders = Enumerable.Range(0, s.Players.Count).ToList();
            while (true)
            {
                var rolls = new int[s.Players.Count];
                foreach (var p in contenders) rolls[p] = State.Rng.RollDie();
                rounds.Add(rolls);
                int best = contenders.Max(p => rolls[p]);
                contenders = contenders.Where(p => rolls[p] == best).ToList();
                if (contenders.Count == 1) break;
            }
            State.CurrentPlayer = contenders[0];
            Emit(new TurnOrderRolled(rounds, State.CurrentPlayer));
            State.Phase = Phase.AwaitingRoll;
            Emit(new TurnStarted(State.CurrentPlayer));
        }

        void Handle(Command command)
        {
            switch (command)
            {
                case RollDie r:
                    {
                        int v = State.Rng.RollDie();
                        State.TurnNumber++;
                        Emit(new DieRolled(r.PlayerIndex, v));
                        Move(r.PlayerIndex, v, resolve: true); // R2.2
                        break;
                    }
                case ChooseEscape c:
                    {
                        var d = State.Decision!;
                        State.Decision = null;
                        UseEscape(d, c);
                        break;
                    }
                case DeclineEscape _:
                    {
                        var d = State.Decision!;
                        State.Decision = null;
                        StartDetour(d.Player, d.DetourKind, d.EntranceId!, d.NoScripture);
                        break;
                    }
                case PlayFruitCancel f:
                    {
                        var d = State.Decision!;
                        State.Decision = null;
                        // R10.2: the Fruit card cancels all the Activity card's effects and goes to the bottom of its deck.
                        State.Players[d.Player].Fruit.Remove(f.FruitId);
                        State.FruitDeck.Add(f.FruitId);
                        State.ActivityDiscard.Add(d.ActivityCardId!);
                        Emit(new CardCancelled(d.Player, d.ActivityCardId!, f.FruitId));
                        break;
                    }
                case DeclineFruitCancel _:
                    {
                        var d = State.Decision!;
                        State.Decision = null;
                        PushFront(new PendingTask { Kind = TaskKind.ApplyActivity, Player = d.Player, CardId = d.ActivityCardId });
                        break;
                    }
            }
            Continue();
        }

        /// <summary>Runs queued work until it is done, a decision is needed, or the game ends; then ends the turn.</summary>
        void Continue()
        {
            State.Phase = Phase.Resolving;
            while (State.Phase == Phase.Resolving && State.Decision == null && State.Pending.Count > 0)
            {
                var t = State.Pending[0];
                State.Pending.RemoveAt(0);
                Execute(t);
            }
            if (State.Phase == Phase.GameOver) return;
            if (State.Decision != null)
            {
                State.Phase = Phase.AwaitingDecision;
                Emit(new DecisionRequired(State.Decision.Player, State.Decision));
                return;
            }
            EndTurn();
        }

        void PushFront(params PendingTask[] tasks) => State.Pending.InsertRange(0, tasks);

        void EndTurn()
        {
            if (State.Players.All(p => p.InHeaven)) { EndGame("AllInHeaven"); return; } // R13.1
            if (State.ExtraTurn && !State.Players[State.CurrentPlayer].InHeaven)
            {
                State.ExtraTurn = false;
                State.Phase = Phase.AwaitingRoll;
                Emit(new TurnStarted(State.CurrentPlayer));
                return;
            }
            State.ExtraTurn = false;
            int n = State.Players.Count, cur = State.CurrentPlayer;
            while (true)
            {
                cur = (cur + 1) % n; // clockwise
                var p = State.Players[cur];
                if (p.InHeaven) continue; // R12.5
                if (p.MissTurns > 0)
                {
                    p.MissTurns--;
                    Emit(new TurnSkipped(cur, p.MissTurns));
                    continue;
                }
                break;
            }
            State.CurrentPlayer = cur;
            State.Phase = Phase.AwaitingRoll;
            Emit(new TurnStarted(cur));
        }

        int LeftOf(int p) => (p + 1) % State.Players.Count;
        int RightOf(int p) => (p - 1 + State.Players.Count) % State.Players.Count;
    }
}
