#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RotK.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace RotK.Game
{
    /// <summary>The app shell: title, setup, how to play, pause and end screens, over the 3D board.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class App : MonoBehaviour
    {
        public static App I = null!;

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            I = null!;
        }

        Canvas _ui = null!;
        BoardView _board = null!;
        CameraRig _cam = null!;
        GameController? _game;
        /// <summary>The game in progress, if any (used by the editor playtest).</summary>
        public GameController? CurrentGame => _game;
        GameObject? _screen;
        List<SeatSetup> _seats = DefaultSeats();

        static readonly string[] BotNames = { "Ruth", "Caleb", "Esther", "Gideon", "Lydia", "Barnabas" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<App>() == null) new GameObject("App").AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            UiKit.EnsureEventSystem();
            _ui = UiKit.Canvas("Screens", 30);
            _ui.transform.SetParent(transform, false);
            Sfx.Init(this);
            _board = BoardView.Create();
            _cam = CameraRig.Create();
            ShowTitle();
            var args = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(args, "-rotk-shots");
            if (k >= 0 && k + 1 < args.Length) StartCoroutine(Automation(args[k + 1]));
        }

        /// <summary>
        /// Test hook: -rotk-shots DIR captures the menus, a pass-and-play game with autopiloted people,
        /// the popups, pause, save-and-continue and the end screen, then quits. Add -rotk-quick for a short
        /// run (layout checks at other resolutions). Used to check builds without an editor.
        /// </summary>
        System.Collections.IEnumerator Automation(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            bool quick = Array.IndexOf(Environment.GetCommandLineArgs(), "-rotk-quick") >= 0;
            int n = 0;
            var seen = new Dictionary<string, int>();
            string? pending = null;
            Hud.ModalOpened = kind =>
            {
                seen.TryGetValue(kind, out int c);
                if (c < 2 && pending == null) { seen[kind] = c + 1; pending = kind.ToLowerInvariant(); }
            };
            System.Collections.IEnumerator Shot(string name)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"{n++:00}-{name}.png"));
                yield return null;
            }
            System.Collections.IEnumerator Play(int shots, float every)
            {
                for (int i = 0; i < shots && _game != null; i++)
                {
                    for (float t = 0; t < every; t += Time.unscaledDeltaTime)
                    {
                        if (pending != null)
                        {
                            yield return new WaitForSecondsRealtime(0.4f);
                            var name = pending;
                            pending = null;
                            yield return Shot(name);
                        }
                        yield return null;
                    }
                    yield return Shot("game");
                }
            }

            yield return new WaitForSeconds(3f);
            yield return Shot("title");
            ShowSetup();
            yield return new WaitForSeconds(1f);
            yield return Shot("setup");
            if (!quick)
            {
                ShowHowTo(ShowTitle);
                yield return new WaitForSeconds(1f);
                yield return Shot("howto");
            }
            // Two people sharing the device and three computer players.
            var seats = DefaultSeats();
            seats[1] = new SeatSetup { Name = "Player 2", Kind = SeatKind.Human, Color = 1, Children = 3 };
            seats.Add(new SeatSetup { Name = BotNames[3], Kind = SeatKind.BotEasy, Color = 4 });
            GameController.Autopilot = true;
            StartGame(seats);
            // Give the two people a starting hand so the escape and cancel prompts come up early.
            var st = _game!.Session.Game.State;
            var cards = _game.Session.Game.Cards;
            foreach (int p in new[] { 0, 1 })
            {
                for (int k = 0; k < 3; k++) { st.Players[p].Scripture.Add(st.ScriptureDeck[0]); st.ScriptureDeck.RemoveAt(0); }
                foreach (var f in new[] { RotK.Engine.Cards.FruitType.Temperance, RotK.Engine.Cards.FruitType.Love, RotK.Engine.Cards.FruitType.Joy })
                {
                    var id = st.FruitDeck.FirstOrDefault(x => _game.Session.Game.Fruit(x).Fruit == f);
                    if (id != null) { st.Players[p].Fruit.Add(id); st.FruitDeck.Remove(id); }
                }
            }
            _game.Hud.Refresh();
            Time.timeScale = 3f;
            yield return Play(quick ? 6 : 24, 2.5f);
            if (quick) { Application.Quit(); yield break; }

            // Read a card from the hand, then pause.
            bool over() => _game == null || _game.Session.Game.State.Phase == Phase.GameOver;
            if (!over() && !_game!.Hud.ModalOpen && _game.Hud.OpenFirstHandCard())
            {
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("handcard");
                _game.Hud.CloseModal();
            }
            if (!over())
            {
                ShowPause(_game!);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("pause");
                // Save and return to the menu, then continue the saved game.
                CloseScreen();
                ShowTitle();
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("title-continue");
                ContinueGame();
                yield return new WaitForSecondsRealtime(2f);
                yield return Shot("continued");
            }
            yield return Play(16, 2.5f);

            // Fast-forward to the end screen.
            Time.timeScale = 25f;
            for (int i = 0; i < 240 && _game != null && _game.Session.Game.State.Phase != Phase.GameOver; i++)
                yield return new WaitForSecondsRealtime(0.5f);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot("end");
            Application.Quit();
        }

        static List<SeatSetup> DefaultSeats() => new List<SeatSetup>
        {
            new SeatSetup { Name = "Player 1", Kind = SeatKind.Human, Color = 0 },
            new SeatSetup { Name = BotNames[0], Kind = SeatKind.BotNormal, Color = 1 },
            new SeatSetup { Name = BotNames[1], Kind = SeatKind.BotNormal, Color = 2 },
            new SeatSetup { Name = BotNames[2], Kind = SeatKind.BotNormal, Color = 3 },
        };

        RectTransform NewScreen(string name, Color shade)
        {
            if (_screen != null) Destroy(_screen);
            var bg = UiKit.Panel(name, _ui.transform, shade);
            bg.rectTransform.Fill();
            _screen = bg.gameObject;
            return bg.rectTransform;
        }

        void CloseScreen()
        {
            if (_screen != null) Destroy(_screen);
            _screen = null;
        }

        RectTransform Card(RectTransform parent, Vector2 size)
        {
            var box = UiKit.Panel("Box", parent, UiKit.Navy).Outline(UiKit.Gold, 3);
            return box.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, size);
        }

        // ---------- title ----------

        public void ShowTitle()
        {
            if (_game != null) { _game.End(); _game = null; }
            _cam.Overview();
            _cam.Attract = true;
            var root = NewScreen("Title", new Color(0, 0, 0, 0.35f));
            var box = UiKit.Panel("Box", root, new Color(0.05f, 0.06f, 0.11f, 0.9f)).Outline(UiKit.Gold, 3).rectTransform;
            box.At(new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(760, 900));
            var col = UiKit.Column(box, 16, new RectOffset(48, 48, 50, 40));
            col.childAlignment = TextAnchor.UpperCenter;

            UiKit.Label("Title", box, "Rewards of the\nKingdom", 76, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).Size(height: 190);
            UiKit.Label("Sub", box, "The family board game of the Gospel Road", 26, UiKit.Parchment, TextAnchor.MiddleCenter, FontStyle.Italic).Size(height: 40);
            UiKit.Label("Gap", box, "", 10, UiKit.Muted).Size(height: 16);
            if (SaveGame.Exists)
                UiKit.Button("Continue", box, "Continue game", ContinueGame, 32).Size(height: 84);
            UiKit.Button("New", box, "New game", ShowSetup, 32).Size(height: 84);
            UiKit.Button("HowTo", box, "How to play", () => ShowHowTo(ShowTitle), 28, UiKit.NavyLight).GetComponentInChildren<Text>().color = UiKit.Parchment;
            box.GetChild(box.childCount - 1).GetComponent<Button>().Size(height: 70);
            var credits = UiKit.Button("Credits", box, "Credits", () => ShowCredits(ShowTitle), 28, UiKit.NavyLight);
            credits.GetComponentInChildren<Text>().color = UiKit.Parchment;
            credits.Size(height: 70);
#if !UNITY_IOS
            var quit = UiKit.Button("Quit", box, "Quit", Application.Quit, 28, UiKit.NavyLight);
            quit.GetComponentInChildren<Text>().color = UiKit.Parchment;
            quit.Size(height: 70);
#endif
            UiKit.Label("Gap2", box, "", 10, UiKit.Muted).Size(height: 10);
            UiKit.Label("Dedication", box,
                "Dedicated to Rev. David A. Wagner, who made this game for his family.\nFountain Family Games, Windsor, Ontario",
                20, UiKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic).Size(height: 70);
        }

        // ---------- setup ----------

        public void ShowSetup()
        {
            _cam.Attract = true;
            var root = NewScreen("Setup", new Color(0, 0, 0, 0.55f));
            var box = Card(root, new Vector2(1240, 940));
            var title = UiKit.Label("Title", box, "New game", 48, UiKit.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -90), new Vector2(0, -24));

            var count = UiKit.Rect("Count", box).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -160), new Vector2(-60, -100));
            var countRow = UiKit.Row(count, 16);
            countRow.childAlignment = TextAnchor.MiddleCenter;
            UiKit.Label("Label", count, $"Players: {_seats.Count}", 32, UiKit.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold).Size(width: 260);
            UiKit.Button("Less", count, "−", () => { if (_seats.Count > 2) { _seats.RemoveAt(_seats.Count - 1); ShowSetup(); } }, 36).Size(width: 80);
            UiKit.Button("More", count, "+", () =>
            {
                if (_seats.Count >= 6) return;
                int color = Enumerable.Range(0, 6).First(c => _seats.All(s => s.Color != c));
                _seats.Add(new SeatSetup { Name = BotNames[_seats.Count % BotNames.Length], Kind = SeatKind.BotNormal, Color = color });
                ShowSetup();
            }, 36).Size(width: 80);

            var list = UiKit.Rect("Seats", box).Place(Vector2.zero, Vector2.one, new Vector2(60, 170), new Vector2(-60, -176));
            UiKit.Column(list, 10);
            for (int i = 0; i < _seats.Count; i++) SeatRow(list, i);

            var note = UiKit.Label("Note", box,
                "Children is only used by one Activity card, which moves you 2 spaces for each child you have. Two or more people can share one device: the game asks you to pass it at each turn.",
                19, UiKit.Muted, TextAnchor.UpperCenter);
            note.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 110), new Vector2(-60, 160));
            var back = UiKit.Button("Back", box, "Back", ShowTitle, 28, UiKit.NavyLight);
            back.GetComponentInChildren<Text>().color = UiKit.Parchment;
            ((RectTransform)back.transform).At(new Vector2(0, 0), new Vector2(60, 26), new Vector2(220, 74));
            var start = UiKit.Button("Start", box, "Start the game", () => StartGame(_seats.Select(Clone).ToList()), 32);
            ((RectTransform)start.transform).At(new Vector2(1, 0), new Vector2(-60, 26), new Vector2(360, 74));
        }

        static SeatSetup Clone(SeatSetup s) => new SeatSetup { Name = string.IsNullOrWhiteSpace(s.Name) ? "Player" : s.Name.Trim(), Kind = s.Kind, Color = s.Color, Children = s.Children };

        void SeatRow(RectTransform list, int i)
        {
            var seat = _seats[i];
            var row = UiKit.Panel("Seat" + i, list, UiKit.NavyLight);
            row.Size(height: 84);
            var r = row.rectTransform;
            UiKit.Row(r, 14, new RectOffset(14, 14, 10, 10)).childAlignment = TextAnchor.MiddleLeft;

            var swatch = UiKit.Button("Colour", r, Palette.Names[seat.Color], () =>
            {
                for (int k = 1; k <= 6; k++)
                {
                    int c = (seat.Color + k) % 6;
                    if (_seats.All(s => s == seat || s.Color != c)) { seat.Color = c; break; }
                }
                ShowSetup();
            }, 22, Palette.Players[seat.Color]);
            swatch.Size(width: 150);

            var field = NameField(r, seat.Name, v => seat.Name = v);
            field.Size(width: 380);

            var kind = UiKit.Button("Kind", r, seat.Kind switch { SeatKind.Human => "Person", SeatKind.BotNormal => "Computer", _ => "Computer (easy)" }, () =>
            {
                seat.Kind = (SeatKind)(((int)seat.Kind + 1) % 3);
                if (seat.Kind != SeatKind.Human && seat.Name.StartsWith("Player")) seat.Name = BotNames[i % BotNames.Length];
                if (seat.Kind == SeatKind.Human && BotNames.Contains(seat.Name)) seat.Name = $"Player {i + 1}";
                ShowSetup();
            }, 22, UiKit.Parchment);
            kind.Size(width: 230);

            UiKit.Label("Kids", r, $"Children: {seat.Children}", 22, UiKit.Parchment, TextAnchor.MiddleRight).Size(width: 150);
            UiKit.Button("KidsLess", r, "−", () => { seat.Children = Math.Max(0, seat.Children - 1); ShowSetup(); }, 28).Size(width: 56);
            UiKit.Button("KidsMore", r, "+", () => { seat.Children = Math.Min(20, seat.Children + 1); ShowSetup(); }, 28).Size(width: 56);
        }

        static InputField NameField(Transform parent, string value, Action<string> onChange)
        {
            var bg = UiKit.Panel("Name", parent, new Color(0.98f, 0.96f, 0.9f));
            var text = UiKit.Label("Text", bg.transform, "", 26, new Color(0.1f, 0.08f, 0.05f), TextAnchor.MiddleLeft);
            text.rectTransform.Fill(12);
            text.supportRichText = false;
            text.GetComponent<Shadow>().enabled = false;
            var field = bg.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.characterLimit = 16;
            field.text = value;
            field.onValueChanged.AddListener(v => onChange(v));
            return field;
        }

        // ---------- how to play ----------

        public void ShowHowTo(Action back)
        {
            var root = NewScreen("HowTo", new Color(0, 0, 0, 0.6f));
            var box = Card(root, new Vector2(1300, 980));
            var title = UiKit.Label("Title", box, "How to play", 46, UiKit.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -84), new Vector2(0, -20));

            var view = UiKit.Panel("Viewport", box, new Color(0, 0, 0, 0.15f));
            view.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(40, 120), new Vector2(-40, -96));
            view.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Label("Rules", view.transform, HowToText, 24, UiKit.Parchment, TextAnchor.UpperLeft);
            content.rectTransform.anchorMin = new Vector2(0, 1);
            content.rectTransform.anchorMax = new Vector2(1, 1);
            content.rectTransform.pivot = new Vector2(0.5f, 1);
            content.rectTransform.offsetMin = new Vector2(20, 0);
            content.rectTransform.offsetMax = new Vector2(-20, 0);
            content.lineSpacing = 1.1f;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;

            var ok = UiKit.Button("Back", box, "Back", back, 30);
            ((RectTransform)ok.transform).At(new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(280, 74));
        }

        public void ShowCredits(Action back)
        {
            var root = NewScreen("Credits", new Color(0, 0, 0, 0.6f));
            var box = Card(root, new Vector2(1100, 900));
            var title = UiKit.Label("Title", box, "Credits", 46, UiKit.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -84), new Vector2(0, -20));
            var body = UiKit.Label("Body", box, CreditsText, 26, UiKit.Parchment, TextAnchor.UpperCenter);
            body.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(50, 120), new Vector2(-50, -100));
            body.lineSpacing = 1.15f;
            var ok = UiKit.Button("Back", box, "Back", back, 30);
            ((RectTransform)ok.transform).At(new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(280, 74));
        }

        const string CreditsText =
@"<b><color=#EEC254>Rewards of the Kingdom</color></b>
Created by Rev. David A. Wagner
Fountain Family Games, Windsor, Ontario

<i>Dedicated to Rev. David A. Wagner, who made this game for his family.</i>

This computer edition is made with the blessing of the Wagner family.
It uses David's own hand-drawn board and handwritten cards.

<b><color=#EEC254>Scripture</color></b>
King James Version

<b><color=#EEC254>Scripture reading</color></b>
A computer voice (Microsoft Richard), until a narrator records it

<b><color=#EEC254>Made with</color></b>
Unity and Blender

<size=20><color=#9AA3B8>Christmas 2026 prototype</color></size>";

        const string HowToText =
@"<b><color=#EEC254>The aim</color></b>
Walk the Gospel Road to Heaven, earning stars and crowns along the way. The highest score wins.

<b><color=#EEC254>Your turn</color></b>
Roll the die and move that many spaces along the path. The space you land on tells you what happens.

<b><color=#EEC254>Crowns</color></b>
You receive a crown when you pass or land on a crown space. Each crown is worth 100 stars. The first is the Crown of Righteousness (salvation): until you have it, you earn no stars and keep no cards.

<b><color=#EEC254>Activity spaces</color></b>
Draw an Activity card. It may give stars, move you, cost you a turn or affect other players.

<b><color=#EEC254>Scripture spaces</color></b>
Take a Scripture card and read it aloud to everyone. Three Scripture cards can be handed in to escape a Temptation Sidetrack or a Path of Sin.

<b><color=#EEC254>Fruit of the Spirit spaces</color></b>
Take a Fruit card. When you draw an Activity card that your Fruit cancels (Love cancels Hate, for example), you may play the Fruit to cancel the whole card. Temperance (self-control) resists a Temptation Sidetrack.

<b><color=#EEC254>Temptation Sidetracks and Paths of Sin</color></b>
Landing on a sidetrack entrance is temptation: escape with 3 Scripture cards, an Instant Means of Escape card or Temperance, or go down the lane and back. Some sin cards send you back to the nearest sidetrack as a Path of Sin: there only God's Word (3 Scripture cards) or an Instant Means of Escape can save you. Instant Escape spaces on the lanes bring you straight back.

<b><color=#EEC254>Promoted to Glory and Heaven</color></b>
Once you pass Promoted to Glory, nothing can move you backward. You need the exact roll to enter Heaven. The first player in rolls the die: odd gives everyone else 5 more minutes, even gives 10.

<b><color=#EEC254>The Rapture</color></b>
The Rapture card ends the game at once. A player on a Path of Sin loses. A player on a sidetrack keeps only the Crown of Righteousness and no card bonus.

<b><color=#EEC254>Scoring</color></b>
Stars, plus 100 for each crown, plus 5 for each Scripture or Fruit card held, plus 150 for holding all nine Fruits of the Spirit. Ties are settled with the die.

<i><color=#C0BBAA>A few rules on the original rules page are missing. Where they are, this edition uses temporary answers drawn from the King James Bible, until the Wagner family confirms them.</color></i>";

        // ---------- games ----------

        public void StartGame(List<SeatSetup> seats)
        {
            CloseScreen();
            if (_game != null) { _game.End(); _game = null; }
            SaveGame.Delete();
            _seats = seats.Select(Clone).ToList();
            var session = GameSession.New(seats, (ulong)DateTime.UtcNow.Ticks);
            _game = GameController.Begin(session, _board, _cam);
        }

        void ContinueGame()
        {
            var saved = SaveGame.Read();
            if (saved == null) { SaveGame.Delete(); ShowTitle(); return; }
            CloseScreen();
            _seats = saved.Value.session.Seats.Select(Clone).ToList();
            _game = GameController.Begin(saved.Value.session, _board, _cam, saved.Value.timer);
        }

        // ---------- pause ----------

        public void ShowPause(GameController game)
        {
            game.SetPaused(true);
            var root = NewScreen("Pause", new Color(0, 0, 0, 0.6f));
            var box = Card(root, new Vector2(640, 780));
            var col = UiKit.Column(box, 14, new RectOffset(50, 50, 40, 40));
            col.childAlignment = TextAnchor.UpperCenter;
            UiKit.Label("Title", box, "Paused", 46, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).Size(height: 80);
            UiKit.Button("Resume", box, "Resume", () => { CloseScreen(); game.SetPaused(false); }, 30).Size(height: 80);
            VolumeRow(box, "Music", () => Sfx.MusicVolume, v => Sfx.MusicVolume = v);
            VolumeRow(box, "Sounds", () => Sfx.EffectsVolume, v => Sfx.EffectsVolume = v);
            VolumeRow(box, "Reading", () => Sfx.VoiceVolume, v => Sfx.VoiceVolume = v);
            var how = UiKit.Button("HowTo", box, "How to play", () => ShowHowTo(() => ShowPause(game)), 26, UiKit.NavyLight);
            how.GetComponentInChildren<Text>().color = UiKit.Parchment;
            how.Size(height: 70);
            var menu = UiKit.Button("Menu", box, "Save and return to menu", () => { CloseScreen(); ShowTitle(); }, 26, UiKit.NavyLight);
            menu.GetComponentInChildren<Text>().color = UiKit.Parchment;
            menu.Size(height: 70);
        }

        void VolumeRow(RectTransform parent, string name, Func<float> get, Action<float> set)
        {
            var row = UiKit.Rect(name, parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
            UiKit.Row(row, 12).childAlignment = TextAnchor.MiddleCenter;
            string Text() => get() <= 0.001f ? $"{name}: off" : $"{name}: {Mathf.RoundToInt(get() * 100)}%";
            var label = UiKit.Label("Label", row, Text(), 26, UiKit.Parchment, TextAnchor.MiddleLeft);
            label.Size(width: 280);
            UiKit.Button("Less", row, "−", () => { set(get() - 0.1f); label.text = Text(); }, 30).Size(width: 80);
            UiKit.Button("More", row, "+", () => { set(get() + 0.1f); label.text = Text(); Sfx.Play(Sfx.Click); }, 30).Size(width: 80);
        }

        // ---------- end ----------

        public void ShowEnd(GameController game, GameEnded ended)
        {
            var s = game.Session;
            var root = NewScreen("End", new Color(0, 0, 0, 0.55f));
            var box = Card(root, new Vector2(1300, 860));
            string reason = ended.Reason switch
            {
                "Rapture" => "The Rapture card was drawn.",
                "AllInHeaven" => "Everyone has reached Heaven.",
                "TimeUp" => "Time is up.",
                _ => ended.Reason,
            };
            string winner = ended.Winner is int w ? $"{Who(s, w)} wins!" : "The game is over";
            var title = UiKit.Label("Title", box, winner, 54, UiKit.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(0, -26));
            var sub = UiKit.Label("Reason", box, reason + (ended.TieRolls.Count > 0 ? "  A tie was settled with the die." : ""), 26, UiKit.Parchment, TextAnchor.UpperCenter);
            sub.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -150), new Vector2(0, -104));

            var table = UiKit.Rect("Scores", box).Place(Vector2.zero, Vector2.one, new Vector2(50, 130), new Vector2(-50, -170));
            UiKit.Column(table, 6);
            ScoreRow(table, new[] { "Player", "Stars", "Crowns", "Cards", "All fruit", "Total" }, UiKit.Gold, true);
            foreach (var sc in ended.Scores.OrderByDescending(x => x.Total))
                ScoreRow(table, new[]
                {
                    Who(s, sc.Player) + (sc.Lost ? "  <size=18><color=#F08070>(on a Path of Sin)</color></size>" : ""),
                    sc.Stars.ToString(), sc.CrownStars.ToString(), sc.CardBonus.ToString(), sc.AllFruitBonus.ToString(), sc.Total.ToString(),
                }, UiKit.Parchment, false);

            var again = UiKit.Button("Again", box, "Play again", () => StartGame(s.Seats), 30);
            ((RectTransform)again.transform).At(new Vector2(1, 0), new Vector2(-50, 30), new Vector2(300, 76));
            var menu = UiKit.Button("Menu", box, "Main menu", ShowTitle, 28, UiKit.NavyLight);
            menu.GetComponentInChildren<Text>().color = UiKit.Parchment;
            ((RectTransform)menu.transform).At(new Vector2(0, 0), new Vector2(50, 30), new Vector2(260, 76));
        }

        static string Who(GameSession s, int seat) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Players[s.Seats[seat].Color])}>{s.Seats[seat].Name}</color>";

        static void ScoreRow(RectTransform table, string[] cells, Color color, bool header)
        {
            var row = UiKit.Panel("Row", table, header ? new Color(0, 0, 0, 0) : UiKit.NavyLight);
            row.Size(height: header ? 44 : 64);
            UiKit.Row(row.rectTransform, 8, new RectOffset(16, 16, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < cells.Length; i++)
            {
                var t = UiKit.Label("Cell", row.transform, cells[i], header ? 22 : 28, i == cells.Length - 1 && !header ? UiKit.Gold : color,
                    i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, header || i == cells.Length - 1 ? FontStyle.Bold : FontStyle.Normal);
                t.Size(width: i == 0 ? 420 : 140);
            }
        }
    }
}
