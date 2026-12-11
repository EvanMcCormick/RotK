#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RotK.Game
{
    /// <summary>Builds uGUI elements from code with one consistent look: deep navy panels, gold accents, warm parchment text.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiKit
    {
        public static readonly Color Navy = new Color(0.07f, 0.09f, 0.16f, 0.92f);
        public static readonly Color NavyLight = new Color(0.13f, 0.16f, 0.27f, 0.95f);
        public static readonly Color Gold = new Color(0.93f, 0.76f, 0.33f);
        public static readonly Color Parchment = new Color(0.98f, 0.95f, 0.86f);
        public static readonly Color Muted = new Color(0.75f, 0.73f, 0.66f);
        public static readonly Color Shade = new Color(0, 0, 0, 0.6f);

        static Font? _font;

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _font = null;
        }

        public static Font Font => _font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchors a rect to a parent corner region: anchorMin/Max in 0..1, plus pixel offsets.</summary>
        public static RectTransform Place(this RectTransform r, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.offsetMin = offsetMin; r.offsetMax = offsetMax;
            return r;
        }

        public static RectTransform Fill(this RectTransform r, float inset = 0) =>
            r.Place(Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));

        /// <summary>A fixed-size rect anchored at a point of the parent (pivot matches the anchor).</summary>
        public static RectTransform At(this RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>Adds a frame. The panel is made opaque, since the frame is drawn behind it and would tint a see-through panel.</summary>
        public static Image Outline(this Image img, Color color, float width = 2)
        {
            var c = img.color;
            img.color = new Color(c.r, c.g, c.b, 1f);
            var o = img.gameObject.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(width, -width);
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var r = Rect(name, parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = r.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.5f);
            shadow.effectDistance = new Vector2(1, -1);
            return t;
        }

        public static Button Button(string name, Transform parent, string text, Action onClick, int size = 30, Color? fill = null)
        {
            var img = Panel(name, parent, fill ?? Gold);
            img.Outline(new Color(0.35f, 0.25f, 0.05f, 0.9f));
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            b.colors = colors;
            b.onClick.AddListener(() => onClick());
            var label = Label("Label", img.transform, text, size, new Color(0.12f, 0.09f, 0.03f), TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.Fill(8);
            label.GetComponent<Shadow>().enabled = false;
            return b;
        }

        public static void SetText(this Button b, string text) => b.GetComponentInChildren<Text>().text = text;

        public static RawImage Picture(string name, Transform parent, Texture? tex)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            return img;
        }

        /// <summary>A vertical stack that sizes its children.</summary>
        public static VerticalLayoutGroup Column(RectTransform r, float spacing, RectOffset? padding = null, bool expandHeight = false)
        {
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset(0, 0, 0, 0);
            v.childControlHeight = true; v.childControlWidth = true;
            v.childForceExpandHeight = expandHeight; v.childForceExpandWidth = true;
            return v;
        }

        public static HorizontalLayoutGroup Row(RectTransform r, float spacing, RectOffset? padding = null)
        {
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset(0, 0, 0, 0);
            h.childControlHeight = true; h.childControlWidth = true;
            h.childForceExpandHeight = true; h.childForceExpandWidth = false;
            return h;
        }

        public static LayoutElement Size(this Component c, float? width = null, float? height = null, float? flexW = null)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (width != null) le.preferredWidth = width.Value;
            if (height != null) { le.preferredHeight = height.Value; le.flexibleHeight = 0; }
            if (flexW != null) le.flexibleWidth = flexW.Value;
            return le;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
