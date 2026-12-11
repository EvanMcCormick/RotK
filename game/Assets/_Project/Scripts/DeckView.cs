#nullable enable
using System.Collections;
using UnityEngine;

namespace RotK.Game
{
    /// <summary>
    /// A stack of cards on one of the board's printed card boxes, topped with the original handwritten card back.
    /// Its height follows the number of cards left; <see cref="Draw"/> lifts the top card and flips it towards the camera.
    /// </summary>
    public sealed class DeckView : MonoBehaviour
    {
        const float CardWidth = 0.72f, CardDepth = 0.48f, PerCard = 0.0018f;

        Transform _stack = null!, _top = null!;
        Texture2D? _back;
        GameObject? _flying;

        public static DeckView Create(Transform parent, string name, Vector3 position, string backImage)
        {
            var go = new GameObject(name + "Deck");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var d = go.AddComponent<DeckView>();
            d._back = GameData.CardArt(backImage);

            var stack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stack.name = "Stack";
            Destroy(stack.GetComponent<Collider>());
            stack.transform.SetParent(go.transform, false);
            stack.GetComponent<Renderer>().sharedMaterial = BoardView.NewLit(new Color(0.93f, 0.91f, 0.86f), 0.1f);
            d._stack = stack.transform;

            d._top = Face("Back", go.transform, d._back, lit: true, faceUp: true);
            d.SetCount(40);
            return d;
        }

        public void SetCount(int cards)
        {
            gameObject.SetActive(cards > 0);
            float h = Mathf.Max(1, cards) * PerCard;
            _stack.localScale = new Vector3(CardWidth, h, CardDepth);
            _stack.localPosition = new Vector3(0, h / 2f, 0);
            _top.localPosition = new Vector3(0, h + 0.0008f, 0);
        }

        /// <summary>Lifts the top card, flips it face up towards the camera, then removes it (the popup takes over).</summary>
        public IEnumerator Draw(Texture2D? face, float seconds = 0.55f)
        {
            var cam = Camera.main;
            if (cam == null) yield break;
            CancelDraw();
            var card = new GameObject("DrawnCard").transform;
            _flying = card.gameObject;
            card.position = _top.position;
            card.rotation = transform.rotation;
            Face("Back", card, _back, lit: false, faceUp: true);
            Face("Front", card, face, lit: false, faceUp: false);

            var start = card.position;
            var lift = start + Vector3.up * 0.45f;
            var end = cam.transform.position + cam.transform.forward * 1.05f;
            var startRot = card.rotation;
            // Face down (-Y) towards the camera with the writing upright on screen.
            var endRot = Quaternion.LookRotation(-cam.transform.up, cam.transform.forward);
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                // Quadratic Bezier: up off the deck, then towards the viewer.
                card.position = Vector3.Lerp(Vector3.Lerp(start, lift, k), Vector3.Lerp(lift, end, k), k);
                card.rotation = Quaternion.Slerp(startRot, endRot, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 1f, t)));
                yield return null;
            }
            CancelDraw();
        }

        /// <summary>Removes a card still in flight, for example when the game ends during a draw.</summary>
        public void CancelDraw()
        {
            if (_flying != null) Destroy(_flying);
            _flying = null;
        }

        /// <summary>A card-sized quad facing up (+Y) or down (-Y) of its parent, writing upright when seen from the south edge.</summary>
        static Transform Face(string name, Transform parent, Texture2D? tex, bool lit, bool faceUp)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localRotation = Quaternion.Euler(faceUp ? 90 : -90, 0, 0);
            q.transform.localPosition = new Vector3(0, faceUp ? 0.0004f : -0.0004f, 0);
            q.transform.localScale = new Vector3(CardWidth, CardDepth, 1);
            Material m;
            if (lit) m = BoardView.NewLit(Color.white, 0.15f);
            else
            {
                var template = Resources.Load<Material>("Materials/Unlit");
                m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            }
            if (tex != null) m.SetTexture("_BaseMap", tex);
            q.GetComponent<Renderer>().sharedMaterial = m;
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q.transform;
        }
    }
}
