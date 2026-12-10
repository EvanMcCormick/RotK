using System;
using System.Collections.Generic;
using System.Linq;
using RotK.Engine.Bots;
using Xunit;
using Xunit.Abstractions;

namespace RotK.Engine.Tests.Game
{
    using Game = RotK.Engine.Game;

    /// <summary>C9: bots and the 10,000-game simulation.</summary>
    public class SimulationTests
    {
        readonly ITestOutputHelper _out;
        public SimulationTests(ITestOutputHelper output) { _out = output; }

        /// <summary>Plays one game to the end. The host sends TimeUp after two turns per timer minute.</summary>
        public static (Game game, int commands) Play(ulong seed, int players, Func<int, IBot> botFor, Action<Game>? afterEach = null)
        {
            var g = new Game(TestGames.RealBoard, TestGames.RealCards);
            g.Apply(new StartGame(0, seed, TestGames.Players(players)));
            var bots = Enumerable.Range(0, players).Select(botFor).ToArray();
            int commands = 0, timerTurn = -1;
            while (g.State.Phase != Phase.GameOver)
            {
                if (++commands > 2000) throw new Exception($"Seed {seed}: game did not end within 2,000 commands.");
                if (g.State.TimerMinutes is int m)
                {
                    if (timerTurn < 0) timerTurn = g.State.TurnNumber;
                    if (g.State.TurnNumber - timerTurn >= m * 2) { g.Apply(new TimeUp(0)); break; }
                }
                int actor = g.State.Phase == Phase.AwaitingDecision ? g.State.Decision!.Player : g.State.CurrentPlayer;
                var cmd = bots[actor].Choose(g, actor);
                Assert.Contains(cmd, g.LegalCommands(actor));
                g.Apply(cmd);
                afterEach?.Invoke(g);
            }
            return (g, commands);
        }

        static void CheckInvariants(Game g, int[] lastStars)
        {
            var s = g.State;
            for (int i = 0; i < s.Players.Count; i++)
            {
                var p = s.Players[i];
                Assert.True(p.Stars >= lastStars[i], "R4.3: stars never decrease");
                lastStars[i] = p.Stars;
                Assert.True(g.Board.TryGet(p.SpaceId, out _), $"token on unknown space {p.SpaceId}");
                if (p.Detour == null) Assert.Equal(g.Routes.MainPath[p.PathIndex], p.SpaceId);
            }
            Assert.Equal(g.Cards.Activity.Cards.Count, s.ActivityDeck.Count + s.ActivityDiscard.Count + s.Players.Sum(p => p.KeptActivity.Count)
                + (s.Decision?.Kind == DecisionKind.FruitCancel ? 1 : 0) + s.Pending.Count(t => t.Kind == TaskKind.ApplyActivity));
            Assert.Equal(g.Cards.Scripture.Cards.Count, s.ScriptureDeck.Count + s.Players.Sum(p => p.Scripture.Count));
            Assert.Equal(g.Cards.Fruit.Cards.Count, s.FruitDeck.Count + s.Players.Sum(p => p.Fruit.Count));
        }

        [Fact]
        public void BotsOnlyChooseLegalCommands()
        {
            foreach (ulong seed in new ulong[] { 1, 2, 3 })
                Play(seed, 4, i => i % 2 == 0 ? new NormalBot() : (IBot)new EasyBot(seed * 10 + (ulong)i));
        }

        [Fact]
        public void NormalBotEscapesPathOfSinWithScriptureFirst()
        {
            var g = new Game(TestGames.RealBoard, TestGames.RealCards);
            g.Apply(new StartGame(0, 1, TestGames.Players(2)));
            g.State.Phase = Phase.AwaitingDecision;
            g.State.Decision = new Decision
            {
                Kind = DecisionKind.Escape, Player = 0, DetourKind = DetourKind.PathOfSin, EntranceId = "M013",
                Escapes = { new EscapeOption { Kind = EscapeKind.InstantEscapeCard, CardId = "A091" }, new EscapeOption { Kind = EscapeKind.ScriptureTrio } },
            };
            Assert.Equal(new ChooseEscape(0, EscapeKind.ScriptureTrio), new NormalBot().Choose(g, 0));
        }

        [Fact]
        [Trait("Category", "Simulation")]
        public void TenThousandGamesEndCleanly()
        {
            int games = 10_000;
            long totalTurns = 0, rapture = 0, heaven = 0, timeUp = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                int players = 2 + (int)(seed % 5);
                var stars = new int[players];
                var (g, _) = Play(seed, players, i => (seed + (ulong)i) % 3 == 0 ? new EasyBot(seed * 7 + (ulong)i) : (IBot)new NormalBot(),
                                  x => CheckInvariants(x, stars));
                totalTurns += g.State.TurnNumber;
                if (g.State.EndReason == "Rapture") rapture++;
                else if (g.State.EndReason == "AllInHeaven") heaven++;
                else timeUp++;
            }
            _out.WriteLine($"{games} games: average {totalTurns / (double)games:F1} turns; ended by Rapture {rapture}, all in Heaven {heaven}, timer {timeUp}.");
        }
    }
}
