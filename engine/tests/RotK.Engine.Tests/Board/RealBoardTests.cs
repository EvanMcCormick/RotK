using System.IO;
using RotK.Engine.Board;
using Xunit;

namespace RotK.Engine.Tests.Board
{
    public class RealBoardTests
    {
        static BoardDefinition Load() => BoardLoader.FromJson(File.ReadAllText(RepoPaths.Data("board.json")));

        [Fact] public void RealBoardIsStructurallyValid() => Assert.Empty(BoardValidator.Validate(Load()));

        [Fact] public void RealBoardMatchesMarginStatisticsOrExplainsWhy() => Assert.Empty(BoardValidator.UnexplainedCountMismatches(Load()));
    }
}
