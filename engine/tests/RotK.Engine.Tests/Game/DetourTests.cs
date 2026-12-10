using System.Linq;
using RotK.Engine.Cards;
using Xunit;
using static RotK.Engine.Tests.Game.TestCards;

namespace RotK.Engine.Tests.Game
{
    /// <summary>C6: Temptation Sidetracks, Paths of Sin and escapes. The test lane is L L E L L (route of 9 steps).</summary>
    public class DetourTests : RuleTestBase
    {
        static RotK.Engine.Game AtEntrance(System.Action<RotK.Engine.Game>? setup = null)
        {
            var g = NewGame();
            Place(g, 0, 5);
            setup?.Invoke(g);
            Roll(g, 0, 1);
            return g;
        }

        [Fact]
        public void R8_1_LandingOnEntranceOffersOnlyAvailableEscapes()
        {
            var g = AtEntrance(x => { GiveScripture(x, 0, 3); GiveFruit(x, 0, FruitType.Temperance); GiveFruit(x, 0, FruitType.Love); });
            var legal = g.LegalCommands(0);
            Assert.Equal(new Command[]
            {
                new ChooseEscape(0, EscapeKind.ScriptureTrio),
                new ChooseEscape(0, EscapeKind.Fruit, FruitOf(FruitType.Temperance)),
                new DeclineEscape(0),
            }, legal);
        }

        [Fact]
        public void R8_1_NoEscapesStartsDetourImmediately()
        {
            var g = AtEntrance();
            Assert.Equal(DetourKind.TemptationSidetrack, P(g, 0).Detour!.Kind);
            Assert.Equal(Phase.AwaitingRoll, g.State.Phase);
            Assert.Equal(1, g.State.CurrentPlayer);
        }

        [Fact]
        public void R7_2_ScriptureTrioCancelsAndReturnsThreeToBottom()
        {
            var g = AtEntrance(x => GiveScripture(x, 0, 4));
            var three = P(g, 0).Scripture.Take(3).ToList();
            g.Apply(new ChooseEscape(0, EscapeKind.ScriptureTrio));
            Assert.Null(P(g, 0).Detour);
            Assert.Single(P(g, 0).Scripture);
            Assert.Equal(three, g.State.ScriptureDeck.Skip(g.State.ScriptureDeck.Count - 3));
        }

        [Fact]
        public void R7_3_AfterCancelPlayerStaysUntilNextTurn()
        {
            var g = AtEntrance(x => GiveScripture(x, 0, 3));
            g.Apply(new ChooseEscape(0, EscapeKind.ScriptureTrio));
            Assert.Equal(6, P(g, 0).PathIndex);
            Assert.Equal(1, g.State.CurrentPlayer);
        }

        [Fact]
        public void R8_1d_InstantEscapeCardCancels()
        {
            var g = NewGame(2, Activity("IE", "Instant escape card", 0, true, Effect(EffectType.InstantEscape)));
            Place(g, 0, 1);
            Roll(g, 0, 1); // draws and keeps the card
            Roll(g, 1, 1);
            Place(g, 0, 5);
            Roll(g, 0, 1);
            g.Apply(new ChooseEscape(0, EscapeKind.InstantEscapeCard, "IE"));
            Assert.Null(P(g, 0).Detour);
            Assert.Empty(P(g, 0).KeptActivity);
            Assert.Contains("IE", g.State.ActivityDiscard);
        }

        [Fact]
        public void R8_1e_FruitCancelsSidetrack()
        {
            var g = AtEntrance(x => GiveFruit(x, 0, FruitType.Temperance));
            g.Apply(new ChooseEscape(0, EscapeKind.Fruit, FruitOf(FruitType.Temperance)));
            Assert.Null(P(g, 0).Detour);
            Assert.Equal(FruitOf(FruitType.Temperance), g.State.FruitDeck.Last());
        }

        [Fact]
        public void R8_2_PassingEntranceHasNoEffect()
        {
            var g = NewGame();
            Place(g, 0, 5);
            Roll(g, 0, 2);
            Assert.Null(P(g, 0).Detour);
            Assert.Equal(7, P(g, 0).PathIndex);
        }

        [Fact]
        public void R8_3_LaneMovementOutAndBackWithOverflow()
        {
            var g = AtEntrance();                 // detour starts at step -1
            Roll(g, 1, 1);
            Roll(g, 0, 2);                        // step 1 (second lane space)
            Assert.Equal(1, P(g, 0).Detour!.Step);
            Roll(g, 1, 1);
            Roll(g, 0, 4);                        // step 5 (on the way back)
            Assert.Equal(5, P(g, 0).Detour!.Step);
            Roll(g, 1, 1);
            var events = Roll(g, 0, 5);           // 3 steps to the entrance, 1 more along the main path... plus 1
            Assert.Null(P(g, 0).Detour);
            Assert.Equal(7, P(g, 0).PathIndex);
            Assert.Contains(new DetourEnded(0, "Completed"), events);
        }

        [Fact]
        public void R8_3_ExactReturnDoesNotRetrigger()
        {
            var g = AtEntrance();
            Roll(g, 1, 1);
            Roll(g, 0, 2);
            Roll(g, 1, 1);
            Roll(g, 0, 4);
            Roll(g, 1, 1);
            Roll(g, 0, 4);                        // exactly back to the entrance
            Assert.Null(P(g, 0).Detour);
            Assert.Equal(6, P(g, 0).PathIndex);
            Assert.Equal(1, g.State.CurrentPlayer);
        }

        [Fact]
        public void R8_4_LandingOnInstantEscapeSpaceReturnsToEntrance()
        {
            var g = AtEntrance();
            Roll(g, 1, 1);
            var events = Roll(g, 0, 3);
            Assert.Null(P(g, 0).Detour);
            Assert.Equal(Id(6), P(g, 0).SpaceId);
            Assert.Contains(new DetourEnded(0, "InstantEscapeSpace"), events);
        }

        [Fact]
        public void R9_2_PathOfSinUsesSameEscapesButNoFruit()
        {
            var g = NewGame(2, Activity("S", "Sin", 0, false, Effect(EffectType.BackToSidetrack)));
            Place(g, 0, 6 + 0);
            P(g, 0).PathIndex = 6; // on the entrance, about to roll 1 onto the Activity space
            GiveScripture(g, 0, 3);
            GiveFruit(g, 0, FruitType.Temperance);
            Roll(g, 0, 1);
            Assert.Equal(new Command[] { new ChooseEscape(0, EscapeKind.ScriptureTrio), new DeclineEscape(0) }, g.LegalCommands(0));
            Assert.Equal(DetourKind.PathOfSin, g.State.Decision!.DetourKind);
        }

        [Fact]
        public void R9_2_CarnalMindForbidsScripture()
        {
            var g = NewGame(2, Activity("C", "Carnal mind", 0, false, Effect(EffectType.BackToSidetrack, noScripture: true)));
            Place(g, 0, 6);
            GiveScripture(g, 0, 3);
            Roll(g, 0, 1);
            Assert.Equal(DetourKind.PathOfSin, P(g, 0).Detour!.Kind); // no escape could be offered
        }
    }
}
