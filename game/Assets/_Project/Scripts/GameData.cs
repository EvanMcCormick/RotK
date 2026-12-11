#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using RotK.Engine;
using RotK.Engine.Board;
using RotK.Engine.Bots;
using RotK.Engine.Cards;
using UnityEngine;

namespace RotK.Game
{
    /// <summary>The board and card data, loaded once from Resources/Data (copied there by the engine build).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameData
    {
        static BoardDefinition? _board;
        static CardSet? _cards;

        public static BoardDefinition Board => _board ??= BoardLoader.FromJson(Text("Data/board"));

        public static CardSet Cards => _cards ??= CardLoader.FromJson(
            Text("Data/cards/activity"), Text("Data/cards/scripture"), Text("Data/cards/fruit"), Text("Data/cards/crowns"));

        static string Text(string path) =>
            (Resources.Load<TextAsset>(path) ?? throw new FileNotFoundException("Missing Resources/" + path + ".json. Run: dotnet build engine/RotK.sln")).text;

        static readonly Dictionary<string, Texture2D> _cardArt = new Dictionary<string, Texture2D>();

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _board = null;
            _cards = null;
            _cardArt.Clear();
        }


        /// <summary>The original scan for a card image path such as "activity/activity_003.jpg".</summary>
        public static Texture2D? CardArt(string image)
        {
            if (_cardArt.TryGetValue(image, out var t)) return t;
            var path = "Cards/" + Path.ChangeExtension(image, null).Replace('\\', '/');
            t = Resources.Load<Texture2D>(path);
            if (t != null) _cardArt[image] = t;
            return t;
        }

        public static string? ImageOf(RotK.Engine.Game g, string deck, string id) => deck switch
        {
            "Activity" => g.Activity(id).Image,
            "Scripture" => g.Scripture(id).Image,
            "Fruit" => g.Fruit(id).Image,
            _ => null,
        };
    }

    public enum SeatKind { Human, BotNormal, BotEasy }

    [Serializable]
    public sealed class SeatSetup
    {
        public string Name = "";
        public SeatKind Kind;
        public int Color;    // index into Palette.Players
        public int Children; // only the Children card uses this (D5)
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // read-only colours and names
    public static class Palette
    {
        /// <summary>The six original token colours.</summary>
        public static readonly Color[] Players =
        {
            new Color(0.98f, 0.82f, 0.12f), // yellow
            new Color(0.13f, 0.62f, 0.30f), // green
            new Color(0.12f, 0.45f, 0.85f), // blue
            new Color(0.85f, 0.15f, 0.18f), // red
            new Color(0.97f, 0.50f, 0.10f), // orange
            new Color(0.50f, 0.25f, 0.70f), // purple
        };

        public static readonly string[] Names = { "Yellow", "Green", "Blue", "Red", "Orange", "Purple" };
    }

    /// <summary>A running game plus who sits where. Commands go in; events queue up for the views to play back.</summary>
    public sealed class GameSession
    {
        public RotK.Engine.Game Game { get; }
        public List<SeatSetup> Seats { get; }
        public readonly Queue<GameEvent> Events = new Queue<GameEvent>();
        readonly IBot?[] _bots;

        GameSession(RotK.Engine.Game game, List<SeatSetup> seats)
        {
            Game = game;
            Seats = seats;
            _bots = new IBot?[seats.Count];
            for (int i = 0; i < seats.Count; i++)
                _bots[i] = seats[i].Kind switch
                {
                    SeatKind.BotNormal => new NormalBot(),
                    SeatKind.BotEasy => new EasyBot((ulong)(Environment.TickCount + i * 7919)),
                    _ => null,
                };
        }

        public static GameSession New(List<SeatSetup> seats, ulong seed)
        {
            var s = new GameSession(new RotK.Engine.Game(GameData.Board, GameData.Cards), seats);
            var setups = new List<PlayerSetup>();
            foreach (var seat in seats) setups.Add(new PlayerSetup(seat.Name, seat.Kind != SeatKind.Human, seat.Children));
            s.Apply(new StartGame(0, seed, setups));
            return s;
        }

        public static GameSession Restore(List<SeatSetup> seats, GameState state) =>
            new GameSession(new RotK.Engine.Game(GameData.Board, GameData.Cards, state), seats);

        public bool IsBot(int seat) => _bots[seat] != null;
        public IBot? Bot(int seat) => _bots[seat];

        /// <summary>The seat that must act now, or -1 when nobody can (game over or resolving).</summary>
        public int Actor => Game.State.Phase switch
        {
            Phase.AwaitingRoll => Game.State.CurrentPlayer,
            Phase.AwaitingDecision => Game.State.Decision!.Player,
            _ => -1,
        };

        public bool Apply(Command c)
        {
            try
            {
                foreach (var e in Game.Apply(c)) Events.Enqueue(e);
                return true;
            }
            catch (InvalidCommandException ex)
            {
                Debug.LogWarning("Rejected command: " + ex.Message);
                return false;
            }
        }
    }

    /// <summary>Autosave: the seats and the engine state, written after every turn.</summary>
    public static class SaveGame
    {
        [Serializable]
        sealed class Wrapper
        {
            public List<SeatSetup> Seats = new List<SeatSetup>();
            public string State = "";
            public float TimerRemaining = -1;
        }

        static string PathOf => System.IO.Path.Combine(Application.persistentDataPath, "autosave.json");

        public static bool Exists => File.Exists(PathOf);

        public static void Write(GameSession s, float timerRemaining)
        {
            try
            {
                var w = new Wrapper { Seats = s.Seats, State = GameStateJson.Serialize(s.Game.State), TimerRemaining = timerRemaining };
                File.WriteAllText(PathOf, JsonUtility.ToJson(w));
            }
            catch (Exception e) { Debug.LogWarning("Autosave failed: " + e.Message); }
        }

        public static (GameSession session, float timer)? Read()
        {
            try
            {
                var w = JsonUtility.FromJson<Wrapper>(File.ReadAllText(PathOf));
                var state = GameStateJson.Deserialize(w.State);
                if (state.Phase == Phase.GameOver) return null;
                return (GameSession.Restore(w.Seats, state), w.TimerRemaining);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not read the autosave: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (File.Exists(PathOf)) File.Delete(PathOf);
        }
    }
}
