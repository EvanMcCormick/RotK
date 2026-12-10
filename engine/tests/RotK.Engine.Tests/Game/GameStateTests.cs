using Xunit;

namespace RotK.Engine.Tests.Game
{
    public class GameStateTests
    {
        [Fact]
        public void StateRoundTripsThroughJson()
        {
            var g = TestGames.Real(4, seed: 9);
            for (int i = 0; i < 40 && g.State.Phase != Phase.GameOver; i++) Driver.Step(g);
            var json = GameStateJson.Serialize(g.State);
            var back = GameStateJson.Deserialize(json);
            Assert.Equal(json, GameStateJson.Serialize(back));
            Assert.Equal(GameStateJson.Hash(g.State), GameStateJson.Hash(back));
        }

        [Fact]
        public void RestoredGameContinuesIdentically()
        {
            var a = TestGames.Real(3, seed: 5);
            for (int i = 0; i < 20; i++) Driver.Step(a);
            var b = new RotK.Engine.Game(a.Board, a.Cards, GameStateJson.Deserialize(GameStateJson.Serialize(a.State)));
            for (int i = 0; i < 40 && a.State.Phase != Phase.GameOver; i++) { Driver.Step(a); Driver.Step(b); }
            Assert.Equal(GameStateJson.Hash(a.State), GameStateJson.Hash(b.State));
        }
    }
}
