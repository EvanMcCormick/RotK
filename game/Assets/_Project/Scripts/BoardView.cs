#nullable enable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RotK.Game
{
    /// <summary>The table, the board and the tokens on it. Board image coordinates (0..1, y down) map onto the XZ plane.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        public const float Width = 6f;
        public float Height { get; private set; } = 7f;
        public readonly List<TokenView> Tokens = new List<TokenView>();
        /// <summary>The three draw piles, keyed by deck name (Activity, Scripture, Fruit).</summary>
        public readonly Dictionary<string, DeckView> Decks = new Dictionary<string, DeckView>();

        public static Material NewLit(Color color, float smoothness = 0.3f)
        {
            var template = Resources.Load<Material>("Materials/Lit");
            var m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        public static BoardView Create()
        {
            var go = new GameObject("Board");
            var v = go.AddComponent<BoardView>();
            v.Build();
            return v;
        }

        void Build()
        {
            var tex = Resources.Load<Texture2D>("Board/board_rectified");
            if (tex != null) Height = Width * tex.height / (float)tex.width;
            // The original image is 4096x4761; the imported texture may be resized to a power of two.
            if (tex != null && tex.width == tex.height) Height = Width * 4761f / 4096f;

            var table = GameObject.CreatePrimitive(PrimitiveType.Plane);
            table.name = "Table";
            Destroy(table.GetComponent<Collider>());
            table.transform.SetParent(transform, false);
            table.transform.localPosition = new Vector3(0, -0.07f, 0);
            table.transform.localScale = new Vector3(4, 1, 4);
            var wood = NewLit(Color.white, 0.45f);
            wood.SetTexture("_BaseMap", WoodTexture());
            wood.SetTextureScale("_BaseMap", new Vector2(3, 3));
            table.GetComponent<Renderer>().sharedMaterial = wood;

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "BoardSlab";
            Destroy(slab.GetComponent<Collider>());
            slab.transform.SetParent(transform, false);
            slab.transform.localScale = new Vector3(Width + 0.16f, 0.07f, Height + 0.16f);
            slab.transform.localPosition = new Vector3(0, -0.035f, 0);
            slab.GetComponent<Renderer>().sharedMaterial = NewLit(new Color(0.10f, 0.18f, 0.13f), 0.2f);

            var top = GameObject.CreatePrimitive(PrimitiveType.Quad);
            top.name = "BoardFace";
            Destroy(top.GetComponent<Collider>());
            top.transform.SetParent(transform, false);
            top.transform.localRotation = Quaternion.Euler(90, 0, 0);
            top.transform.localScale = new Vector3(Width, Height, 1);
            top.transform.localPosition = new Vector3(0, 0.001f, 0);
            var face = NewLit(Color.white, 0.18f);
            if (tex != null) face.SetTexture("_BaseMap", tex);
            top.GetComponent<Renderer>().sharedMaterial = face;

            // The decks sit on the card boxes printed along the bottom edge of the original board.
            Decks["Scripture"] = DeckView.Create(transform, "Scripture", ImagePos(0.115f, 0.928f), "scripture/scripture_073.jpg");
            Decks["Activity"] = DeckView.Create(transform, "Activity", ImagePos(0.505f, 0.928f), "activity/activity_097.jpg");
            Decks["Fruit"] = DeckView.Create(transform, "Fruit", ImagePos(0.885f, 0.925f), "fruit/fruit_055.jpg");
        }

        /// <summary>A point on the board face from board-image coordinates (0..1, y down).</summary>
        public Vector3 ImagePos(float x, float y) => transform.TransformPoint(new Vector3((x - 0.5f) * Width, 0.002f, (0.5f - y) * Height));

        public void SyncDecks(GameSession s)
        {
            var st = s.Game.State;
            Decks["Activity"].SetCount(st.ActivityDeck.Count);
            Decks["Scripture"].SetCount(st.ScriptureDeck.Count);
            Decks["Fruit"].SetCount(st.FruitDeck.Count);
        }

        static Texture2D WoodTexture()
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, name = "Wood" };
            var light = new Color(0.55f, 0.36f, 0.20f);
            var dark = new Color(0.33f, 0.20f, 0.10f);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    float grain = Mathf.PerlinNoise(u * 3f, v * 40f) * 0.6f + Mathf.PerlinNoise(u * 12f, v * 140f) * 0.4f;
                    float rings = Mathf.Sin((v * 30f + grain * 6f) * Mathf.PI) * 0.5f + 0.5f;
                    px[y * n + x] = Color.Lerp(dark, light, Mathf.Clamp01(grain * 0.7f + rings * 0.3f));
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        public Vector3 WorldPos(string spaceId)
        {
            var s = GameData.Board.Get(spaceId);
            return transform.TransformPoint(new Vector3(((float)s.X - 0.5f) * Width, 0f, (0.5f - (float)s.Y) * Height));
        }

        /// <summary>Each seat has its own spot around the space centre, so up to six tokens can share a space.</summary>
        public Vector3 SlotPos(string spaceId, int seat, int seats)
        {
            var c = WorldPos(spaceId);
            if (seats <= 1) return c;
            float a = seat / (float)seats * Mathf.PI * 2f + 0.4f;
            return c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.095f;
        }

        public void ClearTokens()
        {
            foreach (var t in Tokens) if (t != null) Destroy(t.gameObject);
            Tokens.Clear();
        }

        public void CreateTokens(GameSession s)
        {
            ClearTokens();
            for (int i = 0; i < s.Seats.Count; i++)
            {
                var t = TokenView.Create(transform, Palette.Players[s.Seats[i].Color], i);
                t.SpaceId = s.Game.State.Players[i].SpaceId;
                t.transform.position = SlotPos(t.SpaceId, i, s.Seats.Count);
                Tokens.Add(t);
            }
        }

        public void SyncTokens(GameSession s)
        {
            for (int i = 0; i < Tokens.Count; i++)
            {
                var id = s.Game.State.Players[i].SpaceId;
                Tokens[i].SpaceId = id;
                Tokens[i].transform.position = SlotPos(id, i, Tokens.Count);
            }
        }

        DieView? _die;

        /// <summary>Tumbles the 3D die onto the table beside a token, landing with <paramref name="value"/> on top.</summary>
        public IEnumerator RollDie(int value, Vector3 near)
        {
            _die ??= DieView.Create(transform);
            if (_die == null) yield break;
            var cam = Camera.main;
            var side = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized : Vector3.right;
            var toward = cam != null ? -Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.back;
            var land = near + side * 0.42f + toward * 0.12f + Vector3.up * 0.08f;
            yield return _die.Roll(value, land, side);
        }

        public IEnumerator MoveToken(int seat, IReadOnlyList<string> path)
        {
            var t = Tokens[seat];
            foreach (var id in path)
            {
                var from = t.transform.position;
                var to = SlotPos(id, seat, Tokens.Count);
                float dist = Vector3.Distance(from, to);
                bool jump = dist > 0.7f;
                float dur = jump ? 0.55f : 0.17f, arc = jump ? 0.6f : 0.12f;
                for (float k = 0; k < 1f; k += Time.deltaTime / dur)
                {
                    var p = Vector3.Lerp(from, to, k);
                    p.y += Mathf.Sin(k * Mathf.PI) * arc;
                    t.transform.position = p;
                    yield return null;
                }
                t.transform.position = to;
                t.SpaceId = id;
                Sfx.Play(Sfx.Step, 0.5f);
            }
        }
    }

    /// <summary>A cone pawn like the originals. Uses the Blender model in Resources/Models/token when present.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class TokenView : MonoBehaviour
    {
        public string SpaceId = "";
        public int Seat;

        static Mesh? _cone;

        // Play mode starts without a domain reload in this project, so statics are reset here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _cone = null;
        }


        public static TokenView Create(Transform parent, Color color, int seat)
        {
            var go = new GameObject("Token " + seat);
            go.transform.SetParent(parent, false);
            var model = Resources.Load<GameObject>("Models/token");
            Material mat = BoardView.NewLit(color, 0.75f);
            if (model != null)
            {
                var m = Instantiate(model, go.transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                foreach (var r in m.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                go.transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = _cone ??= ConeMesh();
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.transform.localScale = Vector3.one * 1.5f;
            }
            var v = go.AddComponent<TokenView>();
            v.Seat = seat;
            return v;
        }

        /// <summary>A lathed cone: wide flat base, tapering body, rounded tip. About 0.2 board units tall.</summary>
        static Mesh ConeMesh()
        {
            var profile = new List<Vector2> // (radius, height)
            {
                new Vector2(0f, 0f), new Vector2(0.062f, 0f), new Vector2(0.066f, 0.006f), new Vector2(0.064f, 0.016f),
                new Vector2(0.048f, 0.06f), new Vector2(0.034f, 0.11f), new Vector2(0.022f, 0.16f),
                new Vector2(0.018f, 0.18f), new Vector2(0.021f, 0.195f), new Vector2(0.018f, 0.212f), new Vector2(0.009f, 0.222f), new Vector2(0f, 0.225f),
            };
            const int seg = 28;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < profile.Count; i++)
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
                }
            for (int i = 0; i < profile.Count - 1; i++)
                for (int s = 0; s < seg; s++)
                {
                    int a = i * (seg + 1) + s, b = a + seg + 1;
                    tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var mesh = new Mesh { name = "Cone" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>The Blender die. Which face shows which number is read from the pip geometry, so axis conversions cannot get it wrong.</summary>
    public sealed class DieView : MonoBehaviour
    {
        readonly Dictionary<int, Vector3> _faceUp = new Dictionary<int, Vector3>();

        public static DieView? Create(Transform parent)
        {
            var model = Resources.Load<GameObject>("Models/die");
            if (model == null) return null;
            var go = Instantiate(model, parent);
            go.name = "Die";
            var v = go.AddComponent<DieView>();
            var mf = go.GetComponentInChildren<MeshFilter>();
            var mr = go.GetComponentInChildren<MeshRenderer>();
            if (mf == null || mr == null) return v;
            var mesh = mf.sharedMesh;
            var ivory = BoardView.NewLit(new Color(0.94f, 0.91f, 0.82f), 0.65f);
            var black = BoardView.NewLit(new Color(0.05f, 0.04f, 0.04f), 0.4f);
            var mats = new Material[mesh.subMeshCount];
            int pipSub = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                bool pip = i < mr.sharedMaterials.Length && mr.sharedMaterials[i] != null && mr.sharedMaterials[i].name.Contains("Pip");
                mats[i] = pip ? black : ivory;
                if (pip) pipSub = i;
            }
            if (pipSub < 0 && mats.Length > 1) { pipSub = 1; mats[1] = black; }
            mr.sharedMaterials = mats;
            if (pipSub >= 0) v.ReadFaces(mesh, pipSub, mf.transform, go.transform);
            go.SetActive(false);
            return v;
        }

        void ReadFaces(Mesh mesh, int pipSub, Transform meshT, Transform root)
        {
            var verts = mesh.vertices;
            var counts = new Dictionary<Vector3, HashSet<int>>();
            foreach (int i in mesh.GetTriangles(pipSub))
            {
                // Direction in the die root's space, snapped to the nearest axis.
                var p = root.InverseTransformPoint(meshT.TransformPoint(verts[i]));
                var a = new Vector3(Mathf.Abs(p.x), Mathf.Abs(p.y), Mathf.Abs(p.z));
                Vector3 dir = a.x >= a.y && a.x >= a.z ? new Vector3(Mathf.Sign(p.x), 0, 0)
                            : a.y >= a.z ? new Vector3(0, Mathf.Sign(p.y), 0) : new Vector3(0, 0, Mathf.Sign(p.z));
                if (!counts.TryGetValue(dir, out var set)) counts[dir] = set = new HashSet<int>();
                set.Add(i);
            }
            int value = 1;
            foreach (var kv in System.Linq.Enumerable.OrderBy(counts, kv => kv.Value.Count)) _faceUp[value++] = kv.Key;
        }

        public IEnumerator Roll(int value, Vector3 land, Vector3 side)
        {
            gameObject.SetActive(true);
            var start = land - side * 0.5f + Vector3.up * 0.5f;
            var spin = Random.rotation;
            var dir = _faceUp.TryGetValue(value, out var d) ? d : Vector3.up;
            var final = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Quaternion.FromToRotation(dir, Vector3.up);
            var axis = Random.onUnitSphere;
            const float dur = 0.75f;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float e = 1f - (1f - t) * (1f - t);
                var pos = Vector3.Lerp(start, land, e);
                pos.y = land.y + Mathf.Abs(Mathf.Cos(t * Mathf.PI * 1.5f)) * 0.5f * (1f - t);
                transform.position = pos;
                transform.rotation = Quaternion.Slerp(spin * Quaternion.AngleAxis((1f - t) * 720f, axis), final, e * e);
                yield return null;
            }
            transform.position = land;
            transform.rotation = final;
        }
    }
}
