using System.Collections.Generic;
using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;
using static RotK.Engine.Tests.Game.TestCards;

namespace RotK.Engine.Tests.Game
{
    using Game = RotK.Engine.Game;

    /// <summary>
    /// The shared test board, by main-path index:
    /// 0 Start, 1 Crown:Righteousness, 2 Activity, 3 Scripture, 4 Fruit, 5 Bonus:20, 6 Side (lane L L E L L),
    /// 7 Activity, 8 Crown:Life, 9 Blank, 10 Blank, 11 Promoted, 12 Blank, 13 Blank, 14 Heaven.
    /// Space ids are M001..M015 (index + 1).
    /// </summary>
    public abstract class RuleTestBase
    {
        protected static readonly BoardDefinition Board = Boards.Linear(
            "Start", "Crown:Righteousness", "Activity", "Scripture", "Fruit", "Bonus:20", "Side:LLELL",
            "Activity", "Crown:Life", "Blank", "Blank", "Promoted", "Blank", "Blank", "Heaven");

        protected static string Id(int index) => $"M{index + 1:000}";

        protected static ActivityCard Benign(string id) => Activity(id, "Will of God", stars: 0);

        /// <summary>A game on the test board. The Activity deck is <paramref name="top"/> followed by plenty of harmless cards.</summary>
        protected static Game NewGame(int players = 2, params ActivityCard[] top)
        {
            var cards = top.Concat(Enumerable.Range(1, 30).Select(i => Benign("B" + i))).ToList();
            return TestGames.Custom(Board, Set(cards), players);
        }

        protected static IReadOnlyList<GameEvent> Roll(Game g, int player, params int[] dice)
        {
            Dice.Next(g.State, dice);
            return g.Apply(new RollDie(player));
        }

        protected static PlayerState P(Game g, int i) => g.State.Players[i];

        protected static void Place(Game g, int player, int index, bool righteous = true) => TestGames.Place(g, player, Id(index), righteous);

        protected static string FruitOf(FruitType f, int copy = 0) => $"F-{f}-{copy}";

        /// <summary>Takes a card out of the deck and puts it in a player's hand.</summary>
        protected static void GiveFruit(Game g, int player, FruitType f, int copy = 0)
        {
            var id = FruitOf(f, copy);
            g.State.FruitDeck.Remove(id);
            P(g, player).Fruit.Add(id);
        }

        protected static void GiveScripture(Game g, int player, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var id = g.State.ScriptureDeck[0];
                g.State.ScriptureDeck.RemoveAt(0);
                P(g, player).Scripture.Add(id);
            }
        }
    }
}
