using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;

namespace RotK.Engine.Tests.Game
{
    using Game = RotK.Engine.Game;

    /// <summary>Builds games on the real data or on small hand-made boards.</summary>
    public static class TestGames
    {
        static BoardDefinition? _board;
        static CardSet? _cards;

        public static BoardDefinition RealBoard => _board ??= BoardLoader.FromJson(File.ReadAllText(RepoPaths.Data("board.json")));

        public static CardSet RealCards => _cards ??= CardLoader.FromJson(
            File.ReadAllText(RepoPaths.Data("cards", "activity.json")), File.ReadAllText(RepoPaths.Data("cards", "scripture.json")),
            File.ReadAllText(RepoPaths.Data("cards", "fruit.json")), File.ReadAllText(RepoPaths.Data("cards", "crowns.json")));

        public static List<PlayerSetup> Players(int n) =>
            Enumerable.Range(0, n).Select(i => new PlayerSetup("P" + i, false)).ToList();

        public static Game Real(int players, ulong seed)
        {
            var g = new Game(RealBoard, RealCards);
            g.Apply(new StartGame(0, seed, Players(players)));
            return g;
        }

        /// <summary>A started game on a test board. Player 0 is to roll; every deck is in file order.</summary>
        public static Game Custom(BoardDefinition board, CardSet cards, int players = 2)
        {
            var g = new Game(board, cards);
            g.Apply(new StartGame(0, 1, Players(players)));
            g.State.CurrentPlayer = 0;
            g.State.ActivityDeck = cards.Activity.Cards.Select(c => c.Id).ToList();
            g.State.ActivityDiscard.Clear();
            g.State.ScriptureDeck = cards.Scripture.Cards.Select(c => c.Id).ToList();
            g.State.FruitDeck = cards.Fruit.Cards.Select(c => c.Id).ToList();
            return g;
        }

        /// <summary>Puts a player on a main-path space, optionally already holding Righteousness.</summary>
        public static void Place(Game g, int player, string spaceId, bool righteous = true)
        {
            var p = g.State.Players[player];
            p.SpaceId = spaceId;
            p.PathIndex = g.Routes.IndexOf(spaceId);
            if (righteous && !p.Crowns.Contains(CrownType.Righteousness)) p.Crowns.Add(CrownType.Righteousness);
        }
    }

    /// <summary>Sends the first legal command for whoever has to act.</summary>
    public static class Driver
    {
        public static IReadOnlyList<GameEvent> Step(Game g)
        {
            for (int p = 0; p < g.State.Players.Count; p++)
            {
                var legal = g.LegalCommands(p);
                if (legal.Count > 0) return g.Apply(legal[0]);
            }
            return Array.Empty<GameEvent>();
        }
    }

    /// <summary>Loads the dice: sets the RNG so the next die rolls come out as given.</summary>
    public static class Dice
    {
        public static void Next(GameState state, params int[] rolls)
        {
            for (ulong seed = 0; seed < 10_000_000; seed++)
            {
                var r = new Rng(seed);
                if (rolls.All(v => r.RollDie() == v)) { state.Rng.State = seed; return; }
            }
            throw new InvalidOperationException("No seed found for those rolls.");
        }
    }

    /// <summary>
    /// A straight test board from specs: "Start", "Crown:Life", "Activity", "Scripture", "Fruit", "Bonus:20",
    /// "Side:LLE" (a Temptation Sidetrack whose lane is L = lane space, E = Instant Escape), "Promoted", "Blank", "Heaven".
    /// Main spaces are M001, M002...; lane spaces are T{entrance}-1, -2...
    /// </summary>
    public static class Boards
    {
        public static BoardDefinition Linear(params string[] specs)
        {
            var b = new BoardDefinition { Version = 1 };
            var main = new List<SpaceDefinition>();
            for (int i = 0; i < specs.Length; i++)
            {
                var parts = specs[i].Split(':');
                var id = $"M{i + 1:000}";
                var s = new SpaceDefinition { Id = id, X = 0.5, Y = 0.5 };
                switch (parts[0])
                {
                    case "Crown": s.Type = SpaceType.Crown; s.Crown = Enum.Parse<CrownType>(parts[1]); break;
                    case "Bonus": s.Type = SpaceType.BonusPoints; s.Stars = int.Parse(parts[1]); break;
                    case "Promoted": s.Type = SpaceType.PromotedToGlory; break;
                    case "Side":
                        s.Type = SpaceType.TemptationSidetrack;
                        s.Lane = new List<string>();
                        for (int k = 0; k < parts[1].Length; k++)
                        {
                            var lid = $"T{i + 1:000}-{k + 1}";
                            s.Lane.Add(lid);
                            b.Spaces.Add(new SpaceDefinition { Id = lid, X = 0.5, Y = 0.5, Type = parts[1][k] == 'E' ? SpaceType.InstantEscape : SpaceType.SidetrackLane });
                        }
                        break;
                    default: s.Type = Enum.Parse<SpaceType>(parts[0]); break;
                }
                main.Add(s);
            }
            for (int i = 0; i + 1 < main.Count; i++) main[i].Next.Add(main[i + 1].Id);
            b.Spaces.InsertRange(0, main);
            return b;
        }
    }

    /// <summary>Hand-made card sets. Fruit cards cancel the same titles as the real deck.</summary>
    public static class TestCards
    {
        public static readonly Dictionary<FruitType, string> Cancels = new Dictionary<FruitType, string>
        {
            [FruitType.Love] = "Hate", [FruitType.Joy] = "Sadness", [FruitType.Peace] = "Worry",
            [FruitType.Longsuffering] = "Impatient", [FruitType.Gentleness] = "Vengeance", [FruitType.Goodness] = "Sin",
            [FruitType.Faith] = "Lack of Prayer", [FruitType.Meekness] = "Greed", [FruitType.Temperance] = "Over Indulgence",
        };

        public static ActivityCard Activity(string id, string title, int stars = 0, bool keep = false, params CardEffect[] effects) =>
            new ActivityCard { Id = id, Title = title, Stars = stars, Keep = keep, Image = "x.jpg", Effects = effects.ToList() };

        public static CardEffect Effect(EffectType type, int? spaces = null, Who? who = null, Who? to = null, string? count = null,
                                        string? scope = null, FruitType? fruit = null, int? turns = null, int? multiplier = null, bool noScripture = false) =>
            new CardEffect { Type = type, Spaces = spaces, Who = who, To = to, Count = count, Scope = scope, Fruit = fruit,
                             Turns = turns, Multiplier = multiplier, NoScripture = noScripture };

        public static CardSet Set(IEnumerable<ActivityCard> activity, int scripture = 12, int fruitPerType = 2)
        {
            var set = new CardSet();
            set.Activity.Cards.AddRange(activity);
            for (int i = 1; i <= scripture; i++)
                set.Scripture.Cards.Add(new ScriptureCard { Id = $"S{i:000}", Heading = "H", Text = "T", Reference = "R", Image = "x.jpg" });
            for (int k = 0; k < fruitPerType; k++)
                foreach (var kv in Cancels)
                    set.Fruit.Cards.Add(new FruitCard { Id = $"F-{kv.Key}-{k}", Fruit = kv.Key, Cancels = new List<string> { kv.Value }, Image = "x.jpg" });
            foreach (CrownType c in Enum.GetValues(typeof(CrownType)))
                set.Crowns.Cards.Add(new CrownCard { Id = "C-" + c, Crown = c, Stars = 100, Image = "x.jpg" });
            return set;
        }
    }
}
