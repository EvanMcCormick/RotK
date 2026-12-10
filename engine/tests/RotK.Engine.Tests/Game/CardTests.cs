using System.Linq;
using RotK.Engine.Cards;
using Xunit;
using static RotK.Engine.Tests.Game.TestCards;

namespace RotK.Engine.Tests.Game
{
    /// <summary>C4 and C5: Activity effects, Scripture and Fruit draws, Fruit cancels.</summary>
    public class CardTests : RuleTestBase
    {
        static RotK.Engine.Game DrawAt(int index, ActivityCard card, int players = 2)
        {
            var g = NewGame(players, card);
            Place(g, 0, index - 1);
            return g;
        }

        [Fact]
        public void Effect_Move_ForwardResolvesLanding()
        {
            var g = DrawAt(2, Activity("A1", "Courage", 0, false, Effect(EffectType.Move, spaces: 2)));
            Roll(g, 0, 1);
            Assert.Equal(4, P(g, 0).PathIndex);
            Assert.Single(P(g, 0).Fruit); // landed on the Fruit space
        }

        [Fact]
        public void Effect_Move_BackwardResolvesLanding()
        {
            var g = DrawAt(7, Activity("A1", "Worry", 0, false, Effect(EffectType.Move, spaces: -2)));
            Roll(g, 0, 1);
            Assert.Equal(5, P(g, 0).PathIndex);
            Assert.Equal(20, P(g, 0).Stars); // the bonus corner counts when landed on by a card
        }

        [Fact]
        public void R6_2_MoveAllResolvesClockwiseFromLeftEndingWithDrawer()
        {
            var g = DrawAt(2, Activity("A1", "Praise", 0, false, Effect(EffectType.MoveAll, spaces: 1)), players: 3);
            var moves = Roll(g, 0, 1).OfType<TokenMoved>().Select(m => m.Player).ToList();
            Assert.Equal(new[] { 0, 1, 2, 0 }, moves); // the roll, then left (1), then 2, then the drawer
        }

        [Fact]
        public void R6_2_MoveAllPlayersResolveTheirLandingSpace()
        {
            var g = DrawAt(2, Activity("A1", "Praise", 0, false, Effect(EffectType.MoveAll, spaces: 1)));
            Place(g, 1, 4);
            Roll(g, 0, 1);
            Assert.Equal(20, P(g, 1).Stars); // player 1 moved onto the bonus corner
        }

        [Fact]
        public void Effect_MoveAll_PathOfLifeScopeSkipsOthers()
        {
            var g = DrawAt(2, Activity("A1", "Testimony", 0, false, Effect(EffectType.MoveAll, spaces: 4, scope: "PathOfLife")));
            Roll(g, 0, 1);
            Assert.Equal(0, P(g, 1).PathIndex); // still on Gospel Road, without Righteousness
            Assert.Equal(6, P(g, 0).PathIndex);
        }

        [Fact]
        public void Effect_MoveRolled()
        {
            var g = DrawAt(2, Activity("A1", "Church attendance", 0, false, Effect(EffectType.MoveRolled, multiplier: 2)));
            Roll(g, 0, 1, 2);
            Assert.Equal(6, P(g, 0).PathIndex);
        }

        [Fact]
        public void Effect_LoseTurns()
        {
            var g = DrawAt(2, Activity("A1", "Sadness", 0, false, Effect(EffectType.LoseTurns, turns: 1)));
            Roll(g, 0, 1);
            Roll(g, 1, 1);
            Assert.Equal(1, g.State.CurrentPlayer); // player 0's turn was skipped
        }

        [Fact]
        public void Effect_DrawFruitLeft()
        {
            var g = DrawAt(2, Activity("A1", "Witness", 10, false, Effect(EffectType.DrawFruit, who: Who.Left)), players: 3);
            Place(g, 1, 1);
            Roll(g, 0, 1);
            Assert.Single(P(g, 1).Fruit);
            Assert.Empty(P(g, 2).Fruit);
        }

        [Fact]
        public void Effect_DrawScripturePlayersWithNone()
        {
            var g = DrawAt(2, Activity("A1", "Faith", 10, false, Effect(EffectType.DrawScripture, who: Who.PlayersWithNoScripture)), players: 3);
            Place(g, 1, 1);
            Place(g, 2, 1);
            GiveScripture(g, 1, 1);
            Roll(g, 0, 1);
            Assert.Single(P(g, 0).Scripture);
            Assert.Single(P(g, 1).Scripture);
            Assert.Single(P(g, 2).Scripture);
        }

        [Fact]
        public void Effect_GiveScriptureRightAll()
        {
            var g = DrawAt(2, Activity("A1", "Scripture memorization", 0, false, Effect(EffectType.GiveScripture, to: Who.Right, count: "All")), players: 3);
            Place(g, 2, 1);
            GiveScripture(g, 0, 2);
            Roll(g, 0, 1);
            Assert.Empty(P(g, 0).Scripture);
            Assert.Equal(2, P(g, 2).Scripture.Count);
        }

        [Fact]
        public void Effect_LoseScriptureAll()
        {
            var g = DrawAt(2, Activity("A1", "Hate", 0, false, Effect(EffectType.LoseScripture, count: "All")));
            GiveScripture(g, 0, 2);
            var held = P(g, 0).Scripture.ToList();
            Roll(g, 0, 1);
            Assert.Empty(P(g, 0).Scripture);
            Assert.Equal(held, g.State.ScriptureDeck.Skip(g.State.ScriptureDeck.Count - 2));
        }

        [Fact]
        public void Effect_BackToSidetrack_StartsAPathOfSin()
        {
            var g = DrawAt(7, Activity("A1", "Sin", 0, false, Effect(EffectType.BackToSidetrack)));
            Roll(g, 0, 1);
            Assert.Equal(Id(6), P(g, 0).SpaceId);
            Assert.Equal(DetourKind.PathOfSin, P(g, 0).Detour!.Kind);
        }

        [Fact]
        public void Effect_MoveIfHoldsFruit()
        {
            var card = Activity("A1", "Grace", 10, false, Effect(EffectType.MoveIfHoldsFruit, spaces: 5, fruit: FruitType.Meekness));
            var with = DrawAt(2, card);
            GiveFruit(with, 0, FruitType.Meekness);
            Roll(with, 0, 1);
            Assert.Equal(7, P(with, 0).PathIndex);

            var without = DrawAt(2, card);
            Roll(without, 0, 1);
            Assert.Equal(2, P(without, 0).PathIndex);
        }

        [Fact]
        public void Effect_MovePerChild()
        {
            var g = DrawAt(2, Activity("A1", "Children", 25, false, Effect(EffectType.MovePerChild, spaces: 2)));
            P(g, 0).Children = 2;
            Roll(g, 0, 1);
            Assert.Equal(6, P(g, 0).PathIndex);
        }

        [Fact]
        public void R6_3_KeepableCardGoesToHand()
        {
            var g = DrawAt(2, Activity("IE", "Instant escape card", 0, true, Effect(EffectType.InstantEscape)));
            Roll(g, 0, 1);
            Assert.Equal(new[] { "IE" }, P(g, 0).KeptActivity);
        }

        [Fact]
        public void R3_4_KeepableNotKeptBeforeRighteousness()
        {
            var g = NewGame(2, Activity("IE", "Instant escape card", 0, true, Effect(EffectType.InstantEscape)));
            Place(g, 0, 1, righteous: false);
            Roll(g, 0, 1);
            Assert.Empty(P(g, 0).KeptActivity);
            Assert.Contains("IE", g.State.ActivityDiscard);
        }

        [Fact]
        public void R6_5_DeckReshufflesDiscardWhenEmpty()
        {
            var g = DrawAt(2, Benign("X"));
            g.State.ActivityDiscard.AddRange(g.State.ActivityDeck);
            g.State.ActivityDeck.Clear();
            var events = Roll(g, 0, 1);
            Assert.Contains(new DeckReshuffled("Activity"), events);
            Assert.Single(events.OfType<CardDrawn>());
        }

        [Fact]
        public void R7_1_ScriptureSpaceAddsCardToHand()
        {
            var g = NewGame();
            Place(g, 0, 2);
            Roll(g, 0, 1);
            Assert.Single(P(g, 0).Scripture);
        }

        [Fact]
        public void R10_1_FruitSpaceAddsCardToHand()
        {
            var g = NewGame();
            Place(g, 0, 3);
            Roll(g, 0, 1);
            Assert.Single(P(g, 0).Fruit);
        }

        static RotK.Engine.Game HateWithLove()
        {
            var g = NewGame(2, Activity("H", "Hate", 0, false, Effect(EffectType.Move, spaces: -2)));
            Place(g, 0, 5);
            GiveFruit(g, 0, FruitType.Love);
            Roll(g, 0, 2); // passes the sidetrack entrance and lands on Activity
            return g;
        }

        [Fact]
        public void R10_2_DrawerHoldingMatchingFruitIsOfferedCancel()
        {
            var g = HateWithLove();
            Assert.Equal(Phase.AwaitingDecision, g.State.Phase);
            var legal = g.LegalCommands(0);
            Assert.Contains(new PlayFruitCancel(0, FruitOf(FruitType.Love)), legal);
            Assert.Contains(new DeclineFruitCancel(0), legal);
        }

        [Fact]
        public void R10_2_CancelVoidsAllEffectsAndReturnsFruitToBottom()
        {
            var g = HateWithLove();
            g.Apply(new PlayFruitCancel(0, FruitOf(FruitType.Love)));
            Assert.Equal(7, P(g, 0).PathIndex);
            Assert.Empty(P(g, 0).Fruit);
            Assert.Equal(FruitOf(FruitType.Love), g.State.FruitDeck.Last());
            Assert.Contains("H", g.State.ActivityDiscard);
            Assert.Equal(1, g.State.CurrentPlayer);
        }

        [Fact]
        public void R10_2_DeclineAppliesCard()
        {
            var g = HateWithLove();
            g.Apply(new DeclineFruitCancel(0));
            Assert.Equal(5, P(g, 0).PathIndex);
            Assert.Single(P(g, 0).Fruit);
        }

        [Fact]
        public void R10_2_AlsoKnownAsMatches()
        {
            var card = Activity("P", "Prayer", 0, false, Effect(EffectType.Move, spaces: -3));
            card.AlsoKnownAs.Add("Lack of Prayer");
            var g = NewGame(2, card);
            Place(g, 0, 1);
            GiveFruit(g, 0, FruitType.Faith);
            Roll(g, 0, 1);
            Assert.Equal(DecisionKind.FruitCancel, g.State.Decision!.Kind);
        }
    }
}
