using System;
using System.Linq;
using RotK.Engine.Board;
using Xunit;

namespace RotK.Engine.Tests.Board
{
    public class BoardValidatorTests
    {
        static BoardDefinition Load(Action<BoardDefinition>? change = null)
        {
            var b = BoardLoader.FromJson(TestBoards.MinimalJson);
            change?.Invoke(b);
            return b;
        }

        static void AssertIssue(BoardDefinition b, string expected)
        {
            var issues = BoardValidator.Validate(b);
            Assert.True(issues.Any(i => i.Message.Contains(expected)),
                $"Expected an issue containing '{expected}', got: [{string.Join("; ", issues)}]");
        }

        [Fact] public void ValidBoardHasNoIssues() => Assert.Empty(BoardValidator.Validate(Load()));

        [Fact] public void DuplicateIds() => AssertIssue(Load(b => b.Spaces.Add(new SpaceDefinition { Id = "M003", Type = SpaceType.Activity, Next = { "M004" } })), "duplicate id");

        [Fact] public void DanglingNext() => AssertIssue(Load(b => b.Get("M003").Next[0] = "M999"), "unknown space 'M999'");

        [Fact] public void NeedsExactlyOneStartAndHeaven() => AssertIssue(Load(b => b.Get("M001").Type = SpaceType.Path), "exactly one Start");

        [Fact] public void NonTerminalWithoutNext() => AssertIssue(Load(b => b.Get("M005").Next.Clear()), "has no next");

        [Fact] public void LaneOnlyOnEntrances() => AssertIssue(Load(b => b.Get("M003").Lane = new() { "T01-1" }), "lane only allowed");

        [Fact] public void EntranceNeedsLane() => AssertIssue(Load(b => b.Get("M004").Lane = null), "needs a lane");

        [Fact] public void LaneSpaceTypeMustMatchEntrance() => AssertIssue(Load(b => b.Get("T01-1").Type = SpaceType.SinLane), "lane space type");

        [Fact] public void CrownSpaceNeedsCrown() => AssertIssue(Load(b => b.Get("M002").Crown = null), "needs a crown");

        [Fact] public void DuplicateCrown() => AssertIssue(Load(b => { b.Get("M003").Type = SpaceType.Crown; b.Get("M003").Crown = CrownType.Righteousness; }), "crown Righteousness appears");

        [Fact] public void BonusNeedsStars() => AssertIssue(Load(b => b.Get("M005").Stars = null), "needs stars");

        [Fact] public void CoordinatesInRange() => AssertIssue(Load(b => b.Get("M003").X = 1.5), "outside 0..1");

        [Fact] public void HeavenReachable() => AssertIssue(Load(b => b.Get("M006").Next[0] = "M001"), "Heaven is not reachable");

        [Fact]
        public void CountMismatchWithoutNoteIsReported()
        {
            var b = Load(x => x.Meta.ExpectedCounts["Activity"] = 2);
            Assert.Contains("Activity: expected 2, found 1", BoardValidator.UnexplainedCountMismatches(b));
        }

        [Fact]
        public void CountMismatchWithNoteIsAccepted()
        {
            var b = Load(x => { x.Meta.ExpectedCounts["Activity"] = 2; x.Meta.CountNotes.Add("Activity: board revised after stats were written"); });
            Assert.Empty(BoardValidator.UnexplainedCountMismatches(b));
        }

        [Fact]
        public void MinimalBoardMatchesItsOwnCounts() => Assert.Empty(BoardValidator.UnexplainedCountMismatches(Load()));
    }
}
