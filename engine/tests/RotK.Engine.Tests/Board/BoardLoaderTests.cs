using RotK.Engine.Board;
using Xunit;

namespace RotK.Engine.Tests.Board
{
    public class BoardLoaderTests
    {
        [Fact]
        public void LoadsSpacesWithTypesAndLinks()
        {
            var board = BoardLoader.FromJson(TestBoards.MinimalJson);
            Assert.Equal(SpaceType.Start, board.Spaces[0].Type);
            Assert.Equal(new[] { "M002" }, board.Spaces[0].Next);
            Assert.Equal(CrownType.Righteousness, board.Get("M002").Crown);
        }

        [Fact]
        public void LoadsLaneOnSidetrackEntrance()
        {
            var board = BoardLoader.FromJson(TestBoards.MinimalJson);
            Assert.Equal(new[] { "T01-1", "T01-2" }, board.Get("M004").Lane);
        }

        [Fact]
        public void UnknownPropertyIsAnError()
        {
            var json = TestBoards.MinimalJson.Replace("\"label\"", "\"lable\"");
            Assert.ThrowsAny<Newtonsoft.Json.JsonException>(() => BoardLoader.FromJson(json));
        }
    }
}
