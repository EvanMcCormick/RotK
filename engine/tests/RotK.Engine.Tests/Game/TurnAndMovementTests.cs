using System.Linq;
using RotK.Engine.Board;
using Xunit;

namespace RotK.Engine.Tests.Game
{
    /// <summary>C2 and C3: start, turn order, movement, crowns and stars.</summary>
    public class TurnAndMovementTests : RuleTestBase
    {
        [Fact]
        public void R2_1_HighestRollStartsClockwise()
        {
            for (ulong seed = 1; seed <= 50; seed++)
            {
                var g = new RotK.Engine.Game(TestGames.RealBoard, TestGames.RealCards);
                var e = g.Apply(new StartGame(0, seed, TestGames.Players(4))).OfType<TurnOrderRolled>().Single();
                var last = e.Rounds.Last();
                Assert.Equal(last.Max(), last[e.FirstPlayer]);
                Assert.Single(last, v => v == last.Max());
                Assert.Equal(e.FirstPlayer, g.State.CurrentPlayer);
            }
        }

        [Fact]
        public void R2_1_TiedHighestRollersReroll()
        {
            for (ulong seed = 1; seed <= 500; seed++)
            {
                var g = new RotK.Engine.Game(TestGames.RealBoard, TestGames.RealCards);
                var e = g.Apply(new StartGame(0, seed, TestGames.Players(6))).OfType<TurnOrderRolled>().Single();
                if (e.Rounds.Count < 2) continue;
                var first = e.Rounds[0];
                var tied = Enumerable.Range(0, 6).Where(i => first[i] == first.Max()).ToList();
                Assert.True(tied.Count > 1);
                Assert.Equal(tied, Enumerable.Range(0, 6).Where(i => e.Rounds[1][i] > 0));
                Assert.Contains(e.FirstPlayer, tied);
                return;
            }
            Assert.Fail("No seed produced a tie.");
        }

        [Fact]
        public void R3_1_AllTokensStartOnGospelRoad()
        {
            var g = TestGames.Real(5, seed: 3);
            Assert.All(g.State.Players, p => Assert.Equal(TestGames.RealBoard.StartSpace.Id, p.SpaceId));
        }

        [Fact]
        public void R2_2_RollMovesForwardThatManySpaces()
        {
            var g = NewGame();
            Roll(g, 0, 3);
            Assert.Equal(3, P(g, 0).PathIndex);
            Assert.Equal(Id(3), P(g, 0).SpaceId);
        }

        [Fact]
        public void R2_2_WrongPlayerCannotRoll()
        {
            var g = NewGame();
            Assert.Throws<InvalidCommandException>(() => g.Apply(new RollDie(1)));
        }

        [Fact]
        public void TurnPassesClockwise()
        {
            var g = NewGame(3);
            Roll(g, 0, 1);
            Assert.Equal(1, g.State.CurrentPlayer);
            Roll(g, 1, 1);
            Assert.Equal(2, g.State.CurrentPlayer);
            Roll(g, 2, 1);
            Assert.Equal(0, g.State.CurrentPlayer);
        }

        [Fact]
        public void R5_1_PassingOverCrownAwardsIt()
        {
            var g = NewGame();
            var events = Roll(g, 0, 2);
            Assert.Contains(CrownType.Righteousness, P(g, 0).Crowns);
            Assert.Contains(new CrownAwarded(0, CrownType.Righteousness), events);
        }

        [Fact]
        public void R5_1_LandingOnCrownAwardsIt()
        {
            var g = NewGame();
            Roll(g, 0, 1);
            Assert.Contains(CrownType.Righteousness, P(g, 0).Crowns);
        }

        [Fact]
        public void R3_3_NoStarsBeforeRighteousness()
        {
            var g = NewGame();
            Place(g, 0, 3, righteous: false);
            Roll(g, 0, 2); // lands on the 20-star bonus corner
            Assert.Equal(0, P(g, 0).Stars);
        }

        [Fact]
        public void R4_1_LandingOnBonusCornerAwardsStars()
        {
            var g = NewGame();
            Place(g, 0, 3);
            Roll(g, 0, 2);
            Assert.Equal(20, P(g, 0).Stars);
        }

        [Fact]
        public void R4_1_PassingBonusCornerAwardsNothing()
        {
            var g = NewGame();
            Place(g, 0, 4);
            Roll(g, 0, 3); // passes the bonus corner and the sidetrack entrance, lands on Activity
            Assert.Equal(0, P(g, 0).Stars);
            Assert.Equal(7, P(g, 0).PathIndex);
        }

        [Fact]
        public void R4_2_ActivityCardStarsAwarded()
        {
            var g = NewGame(2, TestCards.Activity("A1", "Temptation", stars: 15));
            Place(g, 0, 1);
            Roll(g, 0, 1);
            Assert.Equal(15, P(g, 0).Stars);
        }

        [Fact]
        public void R3_5_BackwardMoveNeverPassesGospelRoadAndKeepsCrowns()
        {
            var g = NewGame(2, TestCards.Activity("A1", "Lack", 0, false, TestCards.Effect(RotK.Engine.Cards.EffectType.Move, spaces: -6)));
            Place(g, 0, 1);
            Roll(g, 0, 1);
            Assert.Equal(0, P(g, 0).PathIndex);
            Assert.Contains(CrownType.Righteousness, P(g, 0).Crowns);
        }
    }
}
