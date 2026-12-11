#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RotK.Engine;
using RotK.Engine.Board;
using RotK.Engine.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace RotK.Game
{
    /// <summary>The in-game interface: player list, turn banner, roll button, die, hand, toasts, card and decision popups.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Hud : MonoBehaviour
    {
        GameSession _s = null!;
        Canvas _canvas = null!, _popups = null!;
        RectTransform _players = null!, _toasts = null!, _hand = null!;
        Text _banner = null!, _hint = null!, _timer = null!, _handTitle = null!;
        Image _bannerBar = null!;
        Button _roll = null!, _follow = null!;
        RectTransform _die = null!;
        GameObject? _modal;
        public bool ModalOpen => _modal != null;
        public int HandOwner = -1;
        public Action? OnRoll, OnMenu, OnFollow, OnOverview;
        /// <summary>Raised with the popup's name ("Card", "Decision", "Pass") when one opens. Used by the screenshot test.</summary>
        public static Action<string>? ModalOpened;

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ModalOpened = null;
        }


        public static Hud Create(GameSession s)
        {
            var go = new GameObject("Hud");
            var h = go.AddComponent<Hud>();
            h._s = s;
            h.Build();
            return h;
        }

        void Build()
        {
            UiKit.EnsureEventSystem();
            _canvas = UiKit.Canvas("HudCanvas", 5);
            _canvas.transform.SetParent(transform, false);
            _popups = UiKit.Canvas("PopupCanvas", 20);
            _popups.transform.SetParent(transform, false);
            var root = _canvas.transform;

            // Turn banner, top centre.
            _bannerBar = UiKit.Panel("Banner", root, UiKit.Navy).Outline(UiKit.Gold);
            _bannerBar.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(760, 92));
            _banner = UiKit.Label("Text", _bannerBar.transform, "", 36, UiKit.Parchment, TextAnchor.UpperCenter, FontStyle.Bold);
            _banner.rectTransform.Fill(8);
            _hint = UiKit.Label("Hint", _bannerBar.transform, "", 22, UiKit.Muted, TextAnchor.LowerCenter);
            _hint.rectTransform.Fill(8);

            // Players, left.
            _players = UiKit.Rect("Players", root).At(new Vector2(0, 1), new Vector2(16, -16), new Vector2(400, 760));
            UiKit.Column(_players, 8);

            // Menu and timer, top right.
            var menu = UiKit.Button("Menu", root, "Menu", () => OnMenu?.Invoke(), 26);
            ((RectTransform)menu.transform).At(new Vector2(1, 1), new Vector2(-16, -16), new Vector2(150, 64));
            _timer = UiKit.Label("Timer", root, "", 30, UiKit.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            _timer.rectTransform.At(new Vector2(1, 1), new Vector2(-16, -90), new Vector2(420, 50));

            // Camera controls, bottom left.
            _follow = UiKit.Button("Follow", root, "Follow: on", () => OnFollow?.Invoke(), 22, UiKit.NavyLight);
            _follow.GetComponentInChildren<Text>().color = UiKit.Parchment;
            ((RectTransform)_follow.transform).At(new Vector2(0, 0), new Vector2(16, 16), new Vector2(190, 56));
            var whole = UiKit.Button("Overview", root, "Whole board", () => OnOverview?.Invoke(), 22, UiKit.NavyLight);
            whole.GetComponentInChildren<Text>().color = UiKit.Parchment;
            ((RectTransform)whole.transform).At(new Vector2(0, 0), new Vector2(216, 16), new Vector2(190, 56));

            // Roll button and die, bottom right.
            _roll = UiKit.Button("Roll", root, "Roll the die", () => OnRoll?.Invoke(), 34);
            ((RectTransform)_roll.transform).At(new Vector2(1, 0), new Vector2(-16, 16), new Vector2(290, 100));
            _die = UiKit.Panel("Die", root, new Color(0.97f, 0.95f, 0.88f)).Outline(new Color(0.3f, 0.25f, 0.2f), 3).rectTransform;
            _die.At(new Vector2(1, 0), new Vector2(-326, 16), new Vector2(100, 100));
            _die.gameObject.SetActive(false);

            // Hand, bottom centre.
            var handBg = UiKit.Panel("HandBg", root, new Color(0.07f, 0.09f, 0.16f, 0.75f));
            // Stretches between the camera buttons (left) and the die and roll button (right), whatever the aspect.
            handBg.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(424, 12), new Vector2(-440, 196));
            _handTitle = UiKit.Label("HandTitle", handBg.transform, "", 22, UiKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            _handTitle.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(14, 0), new Vector2(-14, -6));
            _hand = UiKit.Rect("Cards", handBg.transform).Place(Vector2.zero, Vector2.one, new Vector2(12, 10), new Vector2(-12, -40));

            // Toasts, under the banner.
            _toasts = UiKit.Rect("Toasts", root).At(new Vector2(0.5f, 1f), new Vector2(0, -124), new Vector2(900, 400));
            var col = UiKit.Column(_toasts, 6);
            col.childAlignment = TextAnchor.UpperCenter;
        }

        // ---------- text helpers ----------

        public string Who(int seat)
        {
            var c = ColorUtility.ToHtmlStringRGB(Palette.Players[_s.Seats[seat].Color]);
            return $"<color=#{c}>{_s.Seats[seat].Name}</color>";
        }

        public static string CrownName(CrownType c) => c switch
        {
            CrownType.Righteousness => "Crown of Righteousness",
            CrownType.Life => "Crown of Life",
            CrownType.Glory => "Crown of Glory",
            CrownType.Incorruption => "Incorruptible Crown",
            CrownType.Rejoicing => "Crown of Rejoicing",
            _ => c.ToString(),
        };

        public static string FruitName(FruitType f) => f == FruitType.Longsuffering ? "Longsuffering" : f.ToString();

        public string CardTitle(string deck, string id) => deck switch
        {
            "Activity" => _s.Game.Activity(id).Title,
            "Scripture" => _s.Game.Scripture(id).Reference ?? _s.Game.Scripture(id).Heading ?? "Scripture",
            "Fruit" => FruitName(_s.Game.Fruit(id).Fruit),
            _ => id,
        };

        // ---------- state display ----------

        public void Refresh()
        {
            var st = _s.Game.State;
            UiKit.Clear(_players);
            for (int i = 0; i < st.Players.Count; i++) PlayerRow(i, st);
            RefreshHand();
            if (st.Phase != Phase.GameOver)
            {
                int cur = st.CurrentPlayer;
                _banner.text = Who(cur) + (_s.IsBot(cur) ? " (computer) is playing" : "'s turn");
                _bannerBar.color = Color.Lerp(UiKit.Navy, Palette.Players[_s.Seats[cur].Color], 0.18f);
            }
            else
            {
                _banner.text = "The game is over";
                _hint.text = "";
                _bannerBar.color = UiKit.Navy;
            }
        }

        public void SetHint(string text) => _hint.text = text;

        public void SetRollEnabled(bool on) => _roll.interactable = on;

        public void SetFollow(bool on) => _follow.SetText(on ? "Follow: on" : "Follow: off");

        public void SetTimer(float seconds)
        {
            if (seconds < 0) { _timer.text = ""; return; }
            int s = Mathf.CeilToInt(seconds);
            _timer.text = $"Time left  {s / 60}:{s % 60:00}";
            _timer.color = s <= 30 ? new Color(1f, 0.45f, 0.35f) : UiKit.Gold;
        }

        void PlayerRow(int i, GameState st)
        {
            var p = st.Players[i];
            bool current = st.Phase != Phase.GameOver && st.CurrentPlayer == i;
            var row = UiKit.Panel("Player" + i, _players, current ? UiKit.NavyLight : UiKit.Navy);
            row.Size(height: 122);
            if (current) row.Outline(UiKit.Gold, 3);
            var swatch = UiKit.Panel("Swatch", row.transform, Palette.Players[_s.Seats[i].Color]);
            swatch.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(12, 0));

            var name = UiKit.Label("Name", row.transform, _s.Seats[i].Name + (_s.IsBot(i) ? "  <size=18>(computer)</size>" : ""), 26, UiKit.Parchment, TextAnchor.UpperLeft, FontStyle.Bold);
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -44), new Vector2(-110, -8));
            var stars = UiKit.Label("Stars", row.transform, $"{p.Stars} <size=16>stars</size>", 30, UiKit.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            stars.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-14, -8));

            string crowns = p.Crowns.Count == 0 ? "No crowns yet" : string.Join(", ", p.Crowns.Select(c => c switch
            {
                CrownType.Righteousness => p.Crowns.Count > 3 ? "Righteous." : "Righteousness",
                CrownType.Incorruption => "Incorruptible",
                CrownType.Rejoicing => p.Crowns.Count > 3 ? "Rejoice" : "Rejoicing",
                _ => c.ToString(),
            }));
            var line2 = UiKit.Label("Crowns", row.transform, "Crowns: " + crowns, p.Crowns.Count > 3 ? 16 : 18, UiKit.Muted, TextAnchor.MiddleLeft);
            line2.horizontalOverflow = HorizontalWrapMode.Overflow;
            line2.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -70), new Vector2(-90, -46));
            string status = Status(p);
            var line3 = UiKit.Label("Cards", row.transform,
                $"Scripture {p.Scripture.Count}   Fruit {p.Fruit.Count}" + (p.KeptActivity.Count > 0 ? $"   Escape cards {p.KeptActivity.Count}" : ""), 18, UiKit.Parchment, TextAnchor.MiddleLeft);
            line3.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -94), new Vector2(-14, -72));
            var line4 = UiKit.Label("Status", row.transform, status, 18, new Color(0.95f, 0.77f, 0.42f), TextAnchor.MiddleLeft, FontStyle.Bold);
            line4.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -118), new Vector2(-14, -96));
        }

        static string Status(PlayerState p)
        {
            if (p.InHeaven) return "In Heaven";
            var parts = new List<string>();
            if (p.Detour != null) parts.Add(p.Detour.Kind == DetourKind.PathOfSin ? "On a Path of Sin" : "On a Temptation Sidetrack");
            if (p.Promoted) parts.Add("Promoted to Glory");
            if (p.MissTurns > 0) parts.Add($"Misses {p.MissTurns} turn{(p.MissTurns > 1 ? "s" : "")}");
            return string.Join(" · ", parts);
        }

        void RefreshHand()
        {
            UiKit.Clear(_hand);
            if (HandOwner < 0) { _handTitle.text = "Hands are hidden until the next player takes the device"; return; }
            var p = _s.Game.State.Players[HandOwner];
            var cards = new List<(string deck, string id)>();
            cards.AddRange(p.KeptActivity.Select(id => ("Activity", id)));
            cards.AddRange(p.Fruit.Select(id => ("Fruit", id)));
            cards.AddRange(p.Scripture.Select(id => ("Scripture", id)));
            _handTitle.text = cards.Count == 0 ? $"{Who(HandOwner)}'s hand is empty" : $"{Who(HandOwner)}'s hand  <size=18><color=#C0BBAA>(tap a card to read it)</color></size>";
            Canvas.ForceUpdateCanvases();
            const float w = 160, h = 112;
            float room = Mathf.Max(320f, _hand.rect.width);
            float step = cards.Count <= 1 ? w : Mathf.Min(w + 6, (room - w) / (cards.Count - 1));
            for (int i = 0; i < cards.Count; i++)
            {
                var (deck, id) = cards[i];
                var img = GameData.ImageOf(_s.Game, deck, id);
                var tex = img == null ? null : GameData.CardArt(img);
                var thumb = UiKit.Picture("Card", _hand, tex);
                thumb.rectTransform.At(new Vector2(0, 0.5f), new Vector2(i * step, 0), new Vector2(w, h));
                var b = thumb.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => ShowCard($"{Who(HandOwner)}'s {deck} card", deck, id, null));
            }
        }

        // ---------- die ----------

        public IEnumerator RollDie(int value)
        {
            _die.gameObject.SetActive(true);
            Sfx.Play(Sfx.Dice);
            for (int i = 0; i < 8; i++)
            {
                DrawDie(UnityEngine.Random.Range(1, 7));
                _die.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-25f, 25f));
                yield return new WaitForSeconds(0.05f + i * 0.012f);
            }
            _die.localRotation = Quaternion.identity;
            DrawDie(value);
            yield return new WaitForSeconds(0.35f);
        }

        void DrawDie(int v)
        {
            UiKit.Clear(_die);
            var spots = new Dictionary<int, Vector2[]>
            {
                [1] = new[] { new Vector2(0, 0) },
                [2] = new[] { new Vector2(-1, 1), new Vector2(1, -1) },
                [3] = new[] { new Vector2(-1, 1), new Vector2(0, 0), new Vector2(1, -1) },
                [4] = new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1) },
                [5] = new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-1, -1), new Vector2(1, -1) },
                [6] = new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, 0), new Vector2(1, 0), new Vector2(-1, -1), new Vector2(1, -1) },
            };
            foreach (var s in spots[v])
            {
                var pip = UiKit.Panel("Pip", _die, v == 1 ? new Color(0.7f, 0.08f, 0.08f) : new Color(0.12f, 0.1f, 0.08f));
                pip.rectTransform.At(new Vector2(0.5f, 0.5f), s * 26f, new Vector2(18, 18));
                pip.raycastTarget = false;
            }
        }

        // ---------- toasts ----------

        public void Toast(string text, float seconds = 2.6f, bool big = false)
        {
            var bg = UiKit.Panel("Toast", _toasts, big ? new Color(0.20f, 0.13f, 0.03f, 0.95f) : new Color(0.07f, 0.09f, 0.16f, 0.88f));
            if (big) bg.Outline(UiKit.Gold, 2);
            var t = UiKit.Label("Text", bg.transform, text, big ? 34 : 24, big ? UiKit.Gold : UiKit.Parchment, TextAnchor.MiddleCenter, big ? FontStyle.Bold : FontStyle.Normal);
            t.rectTransform.Fill(10);
            bg.Size(height: big ? 74 : 46);
            bg.raycastTarget = false;
            if (_toasts.childCount > 5) Destroy(_toasts.GetChild(0).gameObject);
            StartCoroutine(FadeOut(bg.gameObject, seconds));
        }

        IEnumerator FadeOut(GameObject go, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            var group = go != null ? go.AddComponent<CanvasGroup>() : null;
            for (float k = 1; k > 0 && go != null; k -= Time.deltaTime * 3f)
            {
                group!.alpha = k;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        public void Float(Vector3 world, string text, Color color)
        {
            var t = UiKit.Label("Float", _canvas.transform, text, 34, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.sizeDelta = new Vector2(300, 60);
            StartCoroutine(Rise(t, world));
        }

        IEnumerator Rise(Text t, Vector3 world)
        {
            var cam = Camera.main;
            var rt = (RectTransform)_canvas.transform;
            for (float k = 0; k < 1.4f; k += Time.deltaTime)
            {
                if (cam == null) break;
                var sp = cam.WorldToScreenPoint(world + Vector3.up * (0.25f + k * 0.25f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, null, out var local);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.anchoredPosition = local;
                t.color = new Color(t.color.r, t.color.g, t.color.b, Mathf.Clamp01(1.4f - k));
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ---------- popups ----------

        GameObject Modal(string name, out RectTransform box, Vector2 size)
        {
            CloseModal();
            var shade = UiKit.Panel(name, _popups.transform, UiKit.Shade);
            shade.rectTransform.Fill();
            var panel = UiKit.Panel("Box", shade.transform, UiKit.Navy).Outline(UiKit.Gold, 3);
            box = panel.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, size);
            _modal = shade.gameObject;
            ModalOpened?.Invoke(name);
            return shade.gameObject;
        }

        /// <summary>Opens the first card in the hand strip, if any (used by the screenshot test).</summary>
        public bool OpenFirstHandCard()
        {
            var b = _hand.GetComponentInChildren<Button>();
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
        }

        /// <summary>Presses the first button of the open popup (used by the test autopilot).</summary>
        public void PressDefault()
        {
            var b = _modal != null ? _modal.GetComponentInChildren<Button>() : null;
            if (b != null) b.onClick.Invoke();
        }

        public void CloseModal()
        {
            if (_modal != null) Destroy(_modal);
            _modal = null;
        }

        /// <summary>Shows a card's original scan. Calls onClose when dismissed; auto-closes after autoClose seconds if given.</summary>
        public void ShowCard(string heading, string deck, string id, Action? onClose, float autoClose = -1, string? note = null)
        {
            Sfx.Play(Sfx.Flip);
            var go = Modal("Card", out var box, new Vector2(1240, 880));
            var title = UiKit.Label("Heading", box, heading, 32, UiKit.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -110), new Vector2(-20, -18));
            var img = GameData.ImageOf(_s.Game, deck, id);
            var tex = img == null ? null : GameData.CardArt(img);
            var pic = UiKit.Picture("Scan", box, tex);
            pic.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(40, 130), new Vector2(-40, -118));
            if (tex != null)
            {
                var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = tex.width / (float)tex.height;
            }
            else
            {
                var fallback = UiKit.Label("Text", pic.transform, CardTitle(deck, id), 40, Color.black, TextAnchor.MiddleCenter);
                fallback.rectTransform.Fill(20);
            }
            if (note != null)
            {
                var n = UiKit.Label("Note", box, note, 22, UiKit.Parchment, TextAnchor.LowerCenter);
                n.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 104), new Vector2(-20, 130));
            }
            bool closed = false;
            void Close()
            {
                if (closed) return;
                closed = true;
                if (deck == "Scripture") Sfx.StopVoice();
                if (_modal == go) CloseModal();
                onClose?.Invoke();
            }
            var ok = UiKit.Button("Continue", box, autoClose > 0 ? "Continue" : "Continue", Close, 30);
            ((RectTransform)ok.transform).At(new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(300, 74));
            if (autoClose > 0) StartCoroutine(AutoClose(autoClose, () => Close()));
        }

        IEnumerator AutoClose(float seconds, Action close)
        {
            yield return new WaitForSeconds(seconds);
            close();
        }

        /// <summary>One button per option. The card scan is shown when the decision is about an Activity card.</summary>
        public void ShowChoice(string heading, string body, string? cardDeck, string? cardId, IList<(string label, Action act)> options)
        {
            bool withCard = cardId != null;
            var go = Modal("Decision", out var box, new Vector2(withCard ? 1280 : 900, withCard ? 820 : 260 + options.Count * 96));
            var title = UiKit.Label("Heading", box, heading, 34, UiKit.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -100), new Vector2(-24, -20));
            var text = UiKit.Label("Body", box, body, 24, UiKit.Parchment, TextAnchor.UpperCenter);
            text.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -170), new Vector2(-24, -96));

            var list = UiKit.Rect("Options", box);
            if (withCard)
            {
                var img = GameData.ImageOf(_s.Game, cardDeck!, cardId!);
                var tex = img == null ? null : GameData.CardArt(img);
                var pic = UiKit.Picture("Scan", box, tex);
                pic.rectTransform.Place(new Vector2(0, 0), new Vector2(0.45f, 1), new Vector2(40, 40), new Vector2(0, -180));
                if (tex != null)
                {
                    var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                    fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                    fit.aspectRatio = tex.width / (float)tex.height;
                }
                list.Place(new Vector2(0.48f, 0), new Vector2(1, 1), new Vector2(0, 40), new Vector2(-40, -190));
            }
            else list.Place(Vector2.zero, Vector2.one, new Vector2(60, 30), new Vector2(-60, -184));
            var col = UiKit.Column(list, 14);
            col.childAlignment = TextAnchor.UpperCenter;
            foreach (var (label, act) in options)
            {
                var b = UiKit.Button("Option", list, label, () => { if (_modal == go) CloseModal(); Sfx.Play(Sfx.Click); act(); }, 26);
                b.Size(height: 80);
            }
        }

        /// <summary>A full-screen "pass the device" cover for pass-and-play.</summary>
        public void ShowPass(int seat, Action onReady)
        {
            CloseModal();
            var shade = UiKit.Panel("Pass", _popups.transform, new Color(0.04f, 0.05f, 0.09f, 0.97f));
            shade.rectTransform.Fill();
            _modal = shade.gameObject;
            ModalOpened?.Invoke("Pass");
            var t = UiKit.Label("Text", shade.transform, $"Pass the device to\n<size=72>{Who(seat)}</size>", 40, UiKit.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Place(new Vector2(0, 0.45f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero);
            var b = UiKit.Button("Ready", shade.transform, $"I'm {_s.Seats[seat].Name} — show my turn", () => { CloseModal(); onReady(); }, 30);
            ((RectTransform)b.transform).At(new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(640, 96));
        }
    }
}
