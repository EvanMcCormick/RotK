using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;
using Xunit;
using static RotK.Engine.Tests.Game.TestCards;

namespace RotK.Engine.Tests.Game
{
    /// <summary>C7 and C8: the end of the path, Heaven, the timer, the Rapture and scoring.</summary>
    public class EndGameTests : RuleTestBase
    {
        static ActivityCard Rapture() => Activity("R", "Rapture card", 0, false, Effect(EffectType.Rapture));

        [Fact]
        public void R12_2_PromotedPlayerIgnoresBackwardCards()
        {
            var g = NewGame(2, Activity("A", "Lack of faithfulness", 0, false, Effect(EffectType.MoveAll, spaces: -3)));
            g.State.CurrentPlayer = 1;
            Place(g, 1, 1);
            Place(g, 0, 12);
            P(g, 0).Promoted = true;
            Roll(g, 1, 1);
            Assert.Equal(12, P(g, 0).PathIndex);
        }

        [Fact]
        public void R12_2_PassingPromotedToGlorySetsIt()
        {
            var g = NewGame();
            Place(g, 0, 10);
            var events = Roll(g, 0, 2);
            Assert.True(P(g, 0).Promoted);
            Assert.Contains(new PromotedToGlory(0), events);
        }

        [Fact]
        public void R12_3_ExactRollRequiredForHeaven()
        {
            var g = NewGame();
            Place(g, 0, 12);
            Roll(g, 0, 2, 1);
            Assert.True(P(g, 0).InHeaven);
        }

        [Fact]
        public void R12_3_OvershootDoesNotMove()
        {
            var g = NewGame();
            Place(g, 0, 12);
            var events = Roll(g, 0, 3);
            Assert.Equal(12, P(g, 0).PathIndex);
            Assert.Contains(new MoveBlocked(0, "ExactRollForHeaven"), events);
            Assert.Equal(1, g.State.CurrentPlayer);
        }

        [Theory]
        [InlineData(1, 5)]
        [InlineData(4, 10)]
        public void R12_4_FirstIntoHeavenStartsTimer_OddFiveEvenTen(int die, int minutes)
        {
            var g = NewGame();
            Place(g, 0, 12);
            var events = Roll(g, 0, 2, die);
            Assert.Contains(new EndTimerStarted(minutes, die), events);
            Assert.Equal(minutes, g.State.TimerMinutes);
        }

        [Fact]
        public void R12_5_PlayersInHeavenAreSkipped()
        {
            var g = NewGame(3);
            P(g, 1).InHeaven = true;
            Roll(g, 0, 1);
            Assert.Equal(2, g.State.CurrentPlayer);
        }

        [Fact]
        public void R13_1_AllInHeavenEndsGame()
        {
            var g = NewGame();
            P(g, 1).InHeaven = true;
            Place(g, 0, 12);
            var events = Roll(g, 0, 2, 1);
            Assert.Equal(Phase.GameOver, g.State.Phase);
            Assert.Equal("AllInHeaven", g.State.EndReason);
            Assert.Single(events.OfType<GameEnded>());
        }

        [Fact]
        public void R13_1_TimeUpEndsGame()
        {
            var g = NewGame();
            Place(g, 0, 12);
            Roll(g, 0, 2, 1);
            g.Apply(new TimeUp(0));
            Assert.Equal(Phase.GameOver, g.State.Phase);
            Assert.Equal("TimeUp", g.State.EndReason);
        }

        [Fact]
        public void R13_1_TimeUpBeforeTimerStartedIsInvalid()
        {
            var g = NewGame();
            Assert.Throws<InvalidCommandException>(() => g.Apply(new TimeUp(0)));
        }

        [Fact]
        public void R11_1_RaptureEndsImmediately()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            var events = Roll(g, 0, 1);
            Assert.Contains(new RaptureDrawn(0), events);
            Assert.Equal(Phase.GameOver, g.State.Phase);
            Assert.Empty(g.LegalCommands(0));
            Assert.Empty(g.LegalCommands(1));
        }

        [Fact]
        public void R11_2_PlayerOnPathOfSinLoses()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            Place(g, 1, 6);
            P(g, 1).Stars = 500;
            P(g, 1).Detour = new Detour { EntranceId = Id(6), Kind = DetourKind.PathOfSin };
            Roll(g, 0, 1);
            var s = g.State.Scores[1];
            Assert.True(s.Lost);
            Assert.Equal(0, s.Total);
            Assert.Equal(0, g.State.Winner);
        }

        [Fact]
        public void R11_3_PlayerOnSidetrackKeepsOnlyRighteousnessAndNoCardBonus()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            Place(g, 1, 6);
            P(g, 1).Crowns.Add(CrownType.Life);
            P(g, 1).Stars = 50;
            GiveScripture(g, 1, 2);
            P(g, 1).Detour = new Detour { EntranceId = Id(6), Kind = DetourKind.TemptationSidetrack };
            Roll(g, 0, 1);
            var s = g.State.Scores[1];
            Assert.False(s.Lost);
            Assert.Equal(100, s.CrownStars);
            Assert.Equal(0, s.CardBonus);
            Assert.Equal(150, s.Total);
        }

        [Fact]
        public void R14_1_ScoreIsStarsPlusCrownValues()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            P(g, 0).Crowns.Add(CrownType.Life);
            P(g, 0).Stars = 35;
            Roll(g, 0, 1);
            Assert.Equal(235, g.State.Scores[0].Total);
        }

        [Fact]
        public void R14_2_FivePerScriptureOrFruitHeld()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            GiveScripture(g, 0, 2);
            GiveFruit(g, 0, FruitType.Joy);
            Roll(g, 0, 1);
            Assert.Equal(15, g.State.Scores[0].CardBonus);
        }

        [Fact]
        public void R14_3_AllNineFruitsGives150()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            foreach (FruitType f in System.Enum.GetValues(typeof(FruitType))) GiveFruit(g, 0, f);
            Roll(g, 0, 1);
            Assert.Equal(150, g.State.Scores[0].AllFruitBonus);
            Assert.Equal(45, g.State.Scores[0].CardBonus);
        }

        [Fact]
        public void R14_4_TieDecidedByDieRoll()
        {
            var g = NewGame(2, Rapture());
            Place(g, 0, 1);
            Place(g, 1, 1);
            var ended = Roll(g, 0, 1).OfType<GameEnded>().Single();
            Assert.Equal(g.State.Scores[0].Total, g.State.Scores[1].Total);
            Assert.NotEmpty(ended.TieRolls);
            Assert.NotNull(ended.Winner);
        }
    }
}
