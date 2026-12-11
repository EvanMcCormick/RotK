#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RotK.Engine;
using RotK.Engine.Cards;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RotK.Game
{
    /// <summary>
    /// Runs one game: plays back engine events as animations, prompts humans, drives bots,
    /// runs the end timer and autosaves. It never decides a rule; the engine does.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GameController : MonoBehaviour
    {
        /// <summary>Test hook: human seats are played by the Normal bot, with every prompt still shown briefly.</summary>
        public static bool Autopilot;

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Autopilot = false;
        }

        static readonly RotK.Engine.Bots.NormalBot Pilot = new RotK.Engine.Bots.NormalBot();
        float _pilotClock;

        public GameSession Session { get; private set; } = null!;
        public float TimerRemaining { get; private set; } = -1;
        BoardView _board = null!;
        CameraRig _cam = null!;
        Hud _hud = null!;
        bool _busy, _prompted, _paused;
        float _busySince;
        float _botClock;
        int _holder = -1; // the human currently holding the device (pass-and-play)

        bool HumansShareDevice => Session.Seats.Count(s => s.Kind == SeatKind.Human) > 1;
        int SoleHuman => Session.Seats.FindIndex(s => s.Kind == SeatKind.Human);

        public static GameController Begin(GameSession s, BoardView board, CameraRig cam, float timerRemaining = -1)
        {
            var go = new GameObject("Game");
            var c = go.AddComponent<GameController>();
            c.Session = s;
            c._board = board;
            c._cam = cam;
            c.TimerRemaining = timerRemaining;
            board.CreateTokens(s);
            board.SyncDecks(s);
            c._hud = Hud.Create(s);
            c._hud.transform.SetParent(go.transform);
            c._hud.OnRoll = c.Roll;
            c._hud.OnMenu = () => App.I.ShowPause(c);
            c._hud.OnFollow = () => { cam.Follow = !cam.Follow; c._hud.SetFollow(cam.Follow); };
            c._hud.OnOverview = () => { cam.Follow = false; c._hud.SetFollow(false); cam.Overview(); };
            cam.Attract = false;
            cam.Follow = true;
            c._hud.SetFollow(true);
            c._hud.HandOwner = c.HumansShareDevice ? -1 : c.SoleHuman;
            c._hud.SetTimer(timerRemaining);
            c._hud.Refresh();
            c.FocusCurrent();
            return c;
        }

        public void SetPaused(bool paused) => _paused = paused;

        // Plain summaries of the game, for tests and tools that don't reference the engine.
        public bool IsOver => Session.Game.State.Phase == Phase.GameOver;
        public string? EndReason => Session.Game.State.EndReason;
        public int TurnNumber => Session.Game.State.TurnNumber;
        public string StarsSummary => string.Join(" ", Session.Game.State.Players.Select(p => p.Stars));
        public Hud Hud => _hud;

        public void End()
        {
            _board.ClearTokens();
            foreach (var deck in _board.Decks.Values) deck.CancelDraw();
            Destroy(gameObject);
        }

        void FocusCurrent()
        {
            var st = Session.Game.State;
            if (st.Players.Count == 0) return;
            _cam.FocusOn(_board.Tokens[st.CurrentPlayer].transform);
        }

        void Roll()
        {
            int actor = Session.Actor;
            if (_busy || actor < 0 || Session.IsBot(actor) || Session.Game.State.Phase != Phase.AwaitingRoll) return;
            _hud.SetRollEnabled(false);
            Apply(new RollDie(actor));
        }

        void Apply(Command c)
        {
            _prompted = false;
            if (Session.Apply(c) && Session.Game.State.Phase != Phase.GameOver) SaveGame.Write(Session, TimerRemaining);
        }

        void Update()
        {
            if (_paused) return;
            var st = Session.Game.State;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { App.I.ShowPause(this); return; }

            if (TimerRemaining > 0 && st.Phase != Phase.GameOver)
            {
                TimerRemaining -= Time.deltaTime;
                _hud.SetTimer(TimerRemaining);
                if (TimerRemaining <= 0)
                {
                    TimerRemaining = 0;
                    Apply(new TimeUp(0));
                }
            }

            if (_busy)
            {
                // Watchdog: if playback ever stops on an error, recover instead of freezing the game.
                if (!_hud.ModalOpen && Time.time - _busySince > 30f)
                {
                    Debug.LogError("Event playback stalled; resyncing the board.");
                    StopAllCoroutines();
                    _busy = false;
                    _board.SyncTokens(Session);
                    _hud.Refresh();
                }
                return;
            }
            if (Session.Events.Count > 0) { StartCoroutine(PlayEvents()); return; }
            if (st.Phase == Phase.GameOver) return;

            int actor = Session.Actor;
            if (actor < 0) return;
            if (Session.IsBot(actor))
            {
                _hud.SetRollEnabled(false);
                _hud.SetHint(st.Phase == Phase.AwaitingDecision ? "Thinking…" : "");
                _botClock += Time.deltaTime;
                if (_botClock < 0.8f) return;
                _botClock = 0;
                Apply(Session.Bot(actor)!.Choose(Session.Game, actor));
                return;
            }

            if (Autopilot)
            {
                _pilotClock += Time.deltaTime;
                if (_pilotClock > 2.2f)
                {
                    _pilotClock = 0;
                    if (_hud.ModalOpen && _prompted && st.Phase == Phase.AwaitingDecision)
                    {
                        _hud.CloseModal();
                        Apply(Pilot.Choose(Session.Game, actor));
                        return;
                    }
                    if (_hud.ModalOpen) { _hud.PressDefault(); return; }
                    if (st.Phase == Phase.AwaitingRoll && !_prompted && (!HumansShareDevice || _holder == actor)) { Roll(); return; }
                }
            }
            if (_prompted || _hud.ModalOpen) return;
            if (HumansShareDevice && _holder != actor)
            {
                _prompted = true;
                _hud.HandOwner = -1;
                _hud.Refresh();
                _hud.ShowPass(actor, () => { _holder = actor; _hud.HandOwner = actor; _hud.Refresh(); _prompted = false; });
                return;
            }
            if (st.Phase == Phase.AwaitingRoll)
            {
                _hud.SetRollEnabled(true);
                _hud.SetHint("Roll the die");
            }
            else if (st.Phase == Phase.AwaitingDecision)
            {
                _prompted = true;
                PromptDecision(actor);
            }
        }

        // ---------- decisions ----------

        void PromptDecision(int actor)
        {
            var g = Session.Game;
            var d = g.State.Decision!;
            var options = new List<(string, System.Action)>();
            foreach (var c in g.LegalCommands(actor))
            {
                var cmd = c;
                options.Add((Label(cmd, d), () => Apply(cmd)));
            }
            _hud.SetHint("Choose");
            if (d.Kind == DecisionKind.FruitCancel)
            {
                var card = g.Activity(d.ActivityCardId!);
                _hud.ShowChoice($"{_hud.Who(actor)} drew \"{card.Title}\"",
                    "You hold a Fruit of the Spirit that cancels this card (Galatians 5:22–23).", "Activity", d.ActivityCardId, options);
            }
            else
            {
                bool sin = d.DetourKind == DetourKind.PathOfSin;
                _hud.ShowChoice(sin ? $"{_hud.Who(actor)} is sent down a Path of Sin" : $"{_hud.Who(actor)} has landed on a Temptation Sidetrack",
                    sin ? "\"Thy word have I hid in mine heart, that I might not sin against thee.\"\nPsalm 119:11"
                        : "\"God is faithful... will with the temptation also make a way to escape.\"\n1\u00A0Corinthians 10:13",
                    null, null, options);
            }
        }

        string Label(Command c, Decision d) => c switch
        {
            ChooseEscape e when e.Kind == EscapeKind.ScriptureTrio => "Hand in 3 Scripture cards",
            ChooseEscape e when e.Kind == EscapeKind.InstantEscapeCard => "Use an Instant Means of Escape card",
            ChooseEscape e when e.Kind == EscapeKind.Fruit => $"Play {Hud.FruitName(Session.Game.Fruit(e.CardId!).Fruit)} (Fruit of the Spirit)",
            DeclineEscape _ => d.DetourKind == DetourKind.PathOfSin ? "Walk the Path of Sin" : "Go down the sidetrack",
            PlayFruitCancel f => $"Play {Hud.FruitName(Session.Game.Fruit(f.FruitId).Fruit)} to cancel it",
            DeclineFruitCancel _ => "Accept the card",
            _ => c.GetType().Name,
        };

        // ---------- event playback ----------

        IEnumerator PlayEvents()
        {
            _busy = true;
            _hud.SetRollEnabled(false);
            _busySince = Time.time;
            while (Session.Events.Count > 0)
            {
                var e = Session.Events.Dequeue();
                _busySince = Time.time;
                yield return Show(e);
                while (_paused) yield return null;
            }
            _board.SyncTokens(Session);
            _board.SyncDecks(Session);
            _hud.Refresh();
            _busy = false;
        }

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Show(GameEvent e)
        {
            var st = Session.Game.State;
            switch (e)
            {
                case TurnOrderRolled r:
                    _hud.Toast($"Each player rolled the die. {_hud.Who(r.FirstPlayer)} rolled highest and goes first.", 4f, true);
                    yield return Wait(1.6f);
                    break;
                case TurnStarted t:
                    _hud.Refresh();
                    _cam.FocusOn(_board.Tokens[t.Player].transform);
                    _hud.SetHint(Session.IsBot(t.Player) ? "" : "Roll the die");
                    yield return Wait(0.25f);
                    break;
                case DieRolled d:
                    _hud.SetHint("");
                    StartCoroutine(_board.RollDie(d.Value, _board.Tokens[d.Player].transform.position));
                    yield return _hud.RollDie(d.Value);
                    yield return Wait(0.3f);
                    break;
                case TokenMoved m:
                    _cam.FocusOn(_board.Tokens[m.Player].transform);
                    yield return _board.MoveToken(m.Player, m.Path);
                    break;
                case MoveBlocked b:
                    _hud.Toast(b.Reason switch
                    {
                        "ExactRollForHeaven" => $"{_hud.Who(b.Player)} needs the exact roll to enter Heaven",
                        "PromotedToGlory" => $"{_hud.Who(b.Player)} is Promoted to Glory and cannot be moved back",
                        "StartOfBoard" => $"{_hud.Who(b.Player)} is already at the start of the Gospel Road",
                        "NoSidetrackBehind" => $"There is no sidetrack behind {_hud.Who(b.Player)}",
                        _ => b.Reason,
                    });
                    yield return Wait(0.9f);
                    break;
                case CrownAwarded c:
                    Sfx.Play(Sfx.Chime);
                    _hud.Toast($"{_hud.Who(c.Player)} receives the {Hud.CrownName(c.Crown)}!", 3.5f, true);
                    _hud.Float(_board.Tokens[c.Player].transform.position, "Crown!", UiKit.Gold);
                    _hud.Refresh();
                    yield return Wait(1.4f);
                    break;
                case StarsAwarded s:
                    _hud.Float(_board.Tokens[s.Player].transform.position, $"+{s.Amount} stars", UiKit.Gold);
                    _hud.Refresh();
                    yield return Wait(0.5f);
                    break;
                case CardDrawn c:
                    yield return ShowDrawn(c);
                    break;
                case CardKept k:
                    if (k.CardId.StartsWith("A")) _hud.Toast($"{_hud.Who(k.Player)} keeps \"{Session.Game.Activity(k.CardId).Title}\" for later");
                    _hud.Refresh();
                    yield return Wait(0.5f);
                    break;
                case CardReturned r:
                    _hud.Toast(st.Players[r.Player].Righteous || r.Deck == "Activity"
                        ? $"{_hud.Who(r.Player)} returns a {r.Deck} card"
                        : $"{_hud.Who(r.Player)} returns the {r.Deck} card: the Crown of Righteousness comes first");
                    _hud.Refresh();
                    yield return Wait(0.6f);
                    break;
                case CardGiven g:
                    _hud.Toast($"{_hud.Who(g.From)} gives a {g.Deck} card to {_hud.Who(g.To)}");
                    _hud.Refresh();
                    yield return Wait(0.6f);
                    break;
                case CardCancelled x:
                    Sfx.Play(Sfx.Chime, 0.6f);
                    _hud.Toast($"{_hud.Who(x.Player)} plays {Hud.FruitName(Session.Game.Fruit(x.FruitId).Fruit)}. The card is cancelled.", 3f, true);
                    yield return Wait(1.2f);
                    break;
                case DeckReshuffled r:
                    _hud.Toast($"The {r.Deck} deck is reshuffled");
                    yield return Wait(0.4f);
                    break;
                case DetourStarted d:
                    _hud.Toast(d.Kind == DetourKind.PathOfSin
                        ? $"{_hud.Who(d.Player)} goes down a Path of Sin"
                        : $"{_hud.Who(d.Player)} goes down a Temptation Sidetrack", 3f, true);
                    yield return Wait(1.0f);
                    break;
                case DetourEnded d:
                    _hud.Toast(d.How switch
                    {
                        "Completed" => $"{_hud.Who(d.Player)} is back on the path",
                        "InstantEscapeSpace" => $"{_hud.Who(d.Player)} found an Instant Means of Escape",
                        "ScriptureTrio" => $"{_hud.Who(d.Player)} hands in 3 Scripture cards and escapes",
                        "InstantEscapeCard" => $"{_hud.Who(d.Player)} uses an Instant Means of Escape card",
                        "Fruit" => $"{_hud.Who(d.Player)} resists the temptation with the Fruit of the Spirit",
                        _ => $"{_hud.Who(d.Player)} escapes",
                    }, 3f);
                    yield return Wait(0.8f);
                    break;
                case TurnsLost l:
                    _hud.Toast($"{_hud.Who(l.Player)} loses {l.Turns} turn{(l.Turns > 1 ? "s" : "")}");
                    yield return Wait(0.5f);
                    break;
                case TurnSkipped s:
                    _hud.Toast($"{_hud.Who(s.Player)} misses this turn");
                    yield return Wait(0.8f);
                    break;
                case PromotedToGlory p:
                    Sfx.Play(Sfx.Chime);
                    _hud.Toast($"{_hud.Who(p.Player)} is Promoted to Glory", 3.5f, true);
                    yield return Wait(1.2f);
                    break;
                case EnteredHeaven h:
                    Sfx.Play(Sfx.Chime);
                    _hud.Toast($"{_hud.Who(h.Player)} enters Heaven!", 4f, true);
                    yield return Wait(1.6f);
                    break;
                case EndTimerStarted t:
                    TimerRemaining = t.Minutes * 60f;
                    _hud.SetTimer(TimerRemaining);
                    _hud.Toast($"The die shows {t.DieValue}: {t.Minutes} minutes remain for everyone else", 5f, true);
                    yield return Wait(1.8f);
                    break;
                case RaptureDrawn r:
                    Sfx.Play(Sfx.Chime);
                    _hud.Toast("The Rapture! The game ends at once.", 5f, true);
                    yield return Wait(2.2f);
                    break;
                case GameEnded g:
                    SaveGame.Delete();
                    _board.SyncTokens(Session);
                    _hud.Refresh();
                    yield return Wait(1.0f);
                    App.I.ShowEnd(this, g);
                    break;
            }
        }

        IEnumerator ShowDrawn(CardDrawn c)
        {
            bool done = false;
            string heading = c.Deck switch
            {
                "Scripture" => $"{_hud.Who(c.Player)} receives God's Word\n<size=24>Read it aloud together</size>",
                "Fruit" => $"{_hud.Who(c.Player)} receives a Fruit of the Spirit",
                _ => $"{_hud.Who(c.Player)} draws an Activity card",
            };
            string? note = null;
            if (c.Deck == "Activity")
            {
                var card = Session.Game.Activity(c.CardId);
                if (card.Stars > 0 && !Session.Game.State.Players[c.Player].Righteous && card.Effects.All(x => x.Type != EffectType.Rapture))
                    note = "No stars until the Crown of Righteousness is received.";
            }
            // Scripture is read aloud to everyone (original rules); a computer player's card stays up until the reading ends.
            float reading = c.Deck == "Scripture" ? Sfx.Speak(c.CardId) : 0f;
            // The top card lifts off its deck and flips towards the viewer before the popup opens.
            if (_board.Decks.TryGetValue(c.Deck, out var deck))
            {
                var img = GameData.ImageOf(Session.Game, c.Deck, c.CardId);
                _board.SyncDecks(Session);
                deck.gameObject.SetActive(true);
                yield return deck.Draw(img == null ? null : GameData.CardArt(img));
                _board.SyncDecks(Session);
            }
            float auto = Autopilot ? (c.Deck == "Scripture" ? 4.5f : 2.8f)
                : Session.IsBot(c.Player) ? (c.Deck == "Scripture" ? Mathf.Max(4.5f, reading + 1f) : 2.8f)
                : -1f;
            _hud.ShowCard(heading, c.Deck, c.CardId, () => done = true, auto, note);
            while (!done) yield return null;
        }
    }
}
