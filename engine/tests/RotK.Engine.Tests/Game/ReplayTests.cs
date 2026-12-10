using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using RotK.Engine.Bots;
using Xunit;

namespace RotK.Engine.Tests.Game
{
    using Game = RotK.Engine.Game;

    /// <summary>
    /// C10: a recorded 4-player game must replay to the same final state. If a rule changes on purpose,
    /// regenerate the fixture by setting ROTK_REGENERATE_REPLAY=1, and say so in the commit message.
    /// </summary>
    public class ReplayTests
    {
        static string FixturePath => Path.Combine(RepoPaths.Root, "engine", "tests", "RotK.Engine.Tests", "Fixtures", "replay-seed-42.json");

        static (List<Command> commands, string hash) Record()
        {
            var g = new Game(TestGames.RealBoard, TestGames.RealCards);
            var commands = new List<Command> { new StartGame(0, 42, TestGames.Players(4)) };
            g.Apply(commands[0]);
            var bot = new NormalBot();
            int timerTurn = -1;
            while (g.State.Phase != Phase.GameOver)
            {
                if (g.State.TimerMinutes != null && timerTurn < 0) timerTurn = g.State.TurnNumber;
                Command c;
                if (g.State.TimerMinutes is int m && g.State.TurnNumber - timerTurn >= m * 2) c = new TimeUp(0);
                else
                {
                    int actor = g.State.Phase == Phase.AwaitingDecision ? g.State.Decision!.Player : g.State.CurrentPlayer;
                    c = bot.Choose(g, actor);
                }
                commands.Add(c);
                g.Apply(c);
            }
            return (commands, GameStateJson.Hash(g.State));
        }

        [Fact]
        public void CommandsRoundTripThroughJson()
        {
            var cmds = new List<Command>
            {
                new StartGame(0, 7, TestGames.Players(3)), new RollDie(1), new ChooseEscape(2, EscapeKind.Fruit, "F9A"),
                new DeclineEscape(0), new PlayFruitCancel(1, "F1A"), new DeclineFruitCancel(1), new TimeUp(0),
            };
            var back = CommandJson.Deserialize(CommandJson.Serialize(cmds));
            Assert.Equal(CommandJson.Serialize(cmds), CommandJson.Serialize(back));
            Assert.Equal(cmds.Skip(1), back.Skip(1)); // StartGame holds a list, so compare it by JSON above
        }

        [Fact]
        public void RecordedGameReplaysToSameState()
        {
            if (System.Environment.GetEnvironmentVariable("ROTK_REGENERATE_REPLAY") == "1" || !File.Exists(FixturePath))
            {
                var (cmds, h) = Record();
                var doc = new JObject { ["seed"] = 42, ["finalStateHash"] = h, ["commands"] = JArray.Parse(CommandJson.Serialize(cmds)) };
                File.WriteAllText(FixturePath, doc.ToString());
            }
            var fixture = JObject.Parse(File.ReadAllText(FixturePath));
            var commands = CommandJson.Deserialize(fixture["commands"]!.ToString());
            var g = new Game(TestGames.RealBoard, TestGames.RealCards);
            foreach (var c in commands) g.Apply(c);
            Assert.Equal(Phase.GameOver, g.State.Phase);
            Assert.Equal((string)fixture["finalStateHash"]!, GameStateJson.Hash(g.State));
        }
    }
}
