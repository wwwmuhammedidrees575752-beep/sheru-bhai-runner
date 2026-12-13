using System.Collections.Generic;
using UnityEngine;

namespace Sheru
{
    /// <summary>
    /// Materials, procedural meshes and procedural textures. Everything the game needs to look good with zero art files.
    /// Only shaders that are always present in Built-in RP builds are used (Standard via the default material, Sprites/Default).
    /// </summary>
    public static class Gfx
    {
        static Material _litBase;
        static Shader _unlitShader;
        static readonly Dictionary<Color, Material> LitCache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> UnlitCache = new Dictionary<Color, Material>();

        static Material LitBase
        {
            get
            {
                if (_litBase == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _litBase = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                    Object.Destroy(tmp);
                }
                return _litBase;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                if (_unlitShader == null) _unlitShader = Shader.Find("Sprites/Default");
                return _unlitShader;
            }
        }

        public static Material Lit(Color c, float smoothness = 0.15f)
        {
            if (LitCache.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(LitBase) { color = c, enableInstancing = true };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            LitCache[c] = m;
            return m;
        }

        public static Material LitTextured(Texture2D tex, Color tint, float smoothness = 0.1f)
        {
            var m = new Material(LitBase) { color = tint, mainTexture = tex, enableInstancing = true };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        /// <summary>Unlit, ignores lights. Used for glowing things: windows, lamps, police lights, sun.</summary>
        public static Material Unlit(Color c)
        {
            if (UnlitCache.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(UnlitShader != null ? UnlitShader : LitBase.shader) { color = c };
            UnlitCache[c] = m;
            return m;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }

        // ================================================================= Primitive helper
        /// <summary>Creates a primitive without a collider (we do our own collision), parented and placed.</summary>
        public static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat,
            Vector3 euler = default, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            if (name != null) go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static GameObject MeshPart(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat,
            Vector3 euler = default, string name = "Mesh")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>
        /// Merges all child meshes of a static model into one mesh per material (huge draw-call saving on mobile).
        /// </summary>
        public static void Bake(GameObject root, bool castShadows = false)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>();
            var byMat = new Dictionary<Material, List<CombineInstance>>();
            var toWorld = root.transform.worldToLocalMatrix;
            foreach (var f in filters)
            {
                var r = f.GetComponent<MeshRenderer>();
                if (r == null || f.sharedMesh == null) continue;
                if (!byMat.TryGetValue(r.sharedMaterial, out var list)) byMat[r.sharedMaterial] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = f.sharedMesh, transform = toWorld * f.transform.localToWorldMatrix });
            }
            foreach (var f in filters) if (f.gameObject != root) Object.Destroy(f.gameObject);
            foreach (var kv in byMat)
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                var go = new GameObject("Baked_" + kv.Key.name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key;
                r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
        }

        // ================================================================= Meshes
        static Mesh _cone, _torus;

        public static Mesh Cone => _cone ? _cone : (_cone = BuildCone(24));
        public static Mesh Torus => _torus ? _torus : (_torus = BuildTorus(1f, 0.12f, 28, 8));

        /// <summary>Unit cone: base radius 0.5 at y=0, apex at y=1.</summary>
        static Mesh BuildCone(int seg)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            // Unity front faces: Cross(b - a, c - a) points to the viewer. Flip if it points inward.
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { var tv = b; b = c; c = tv; var tn = nb; nb = nc; nc = tn; }
                int i0 = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(na); n.Add(nb); n.Add(nc);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            }
            var apex = new Vector3(0, 1, 0);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg, am = (a0 + a1) * 0.5f;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var dm = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                var n0 = (d0 + Vector3.up * 0.5f).normalized;
                var n1 = (d1 + Vector3.up * 0.5f).normalized;
                var nm = (dm + Vector3.up * 0.5f).normalized;
                Tri(d0 * 0.5f, apex, d1 * 0.5f, n0, nm, n1, dm);
                Tri(Vector3.zero, d1 * 0.5f, d0 * 0.5f, Vector3.down, Vector3.down, Vector3.down, Vector3.down);
            }
            var m = new Mesh { name = "Cone" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Torus lying in the XZ plane, major radius R.</summary>
        static Mesh BuildTorus(float R, float r, int seg, int sides)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float u = i * Mathf.PI * 2 / seg;
                var c = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
                for (int j = 0; j <= sides; j++)
                {
                    float w = j * Mathf.PI * 2 / sides;
                    var dir = c * Mathf.Cos(w) + Vector3.up * Mathf.Sin(w);
                    v.Add(c * R + dir * r);
                    n.Add(dir);
                }
            }
            int row = sides + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * row + j, b = a + row;
                    t.Add(a); t.Add(a + 1); t.Add(b);
                    t.Add(b); t.Add(a + 1); t.Add(b + 1);
                }
            var m = new Mesh { name = "Torus" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Box whose UVs are in "tiles" so one tiled texture (windows) looks right at any building size.</summary>
        public static Mesh TiledBox(Vector3 size, Vector2 tileSize)
        {
            var hs = size * 0.5f;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            void Face(Vector3 normal, Vector3 right, Vector3 up, float w, float h, bool tiled)
            {
                int b = v.Count;
                var center = Vector3.Scale(normal, hs);
                var r = right * (w * 0.5f);
                var u = up * (h * 0.5f);
                v.Add(center - r - u); v.Add(center + r - u); v.Add(center + r + u); v.Add(center - r + u);
                for (int k = 0; k < 4; k++) n.Add(normal);
                float tu = tiled ? w / tileSize.x : 0.02f, tv = tiled ? h / tileSize.y : 0.02f;
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(tu, 0)); uv.Add(new Vector2(tu, tv)); uv.Add(new Vector2(0, tv));
                t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
            }
            Face(Vector3.forward, Vector3.left, Vector3.up, size.x, size.y, true);
            Face(Vector3.back, Vector3.right, Vector3.up, size.x, size.y, true);
            Face(Vector3.right, Vector3.forward, Vector3.up, size.z, size.y, true);
            Face(Vector3.left, Vector3.back, Vector3.up, size.z, size.y, true);
            Face(Vector3.up, Vector3.right, Vector3.forward, size.x, size.z, false);
            var m = new Mesh { name = "TiledBox" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // ================================================================= Textures
        static Texture2D _windows, _softDot, _round, _tiles;

        /// <summary>One tile = one window bay. Lower-left pixel area is wall (UV 0..0.02 used for roofs).</summary>
        public static Texture2D WindowTexture
        {
            get
            {
                if (_windows) return _windows;
                const int S = 32;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                var wall = Color.white;
                var glass = new Color(0.35f, 0.42f, 0.55f);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        bool win = x > 6 && x < S - 6 && y > 8 && y < S - 6;
                        Color c = win ? Color.Lerp(glass, new Color(1f, 0.82f, 0.55f), y / (float)S * 0.6f) : wall;
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply(true);
                return _windows = tex;
            }
        }

        /// <summary>Blue/green dotted pattern of the famous tower spheres.</summary>
        public static Texture2D TileDotsTexture
        {
            get
            {
                if (_tiles) return _tiles;
                const int S = 64;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
                var rng = new System.Random(7);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        bool dot = (x % 8 > 1 && x % 8 < 7) && (y % 8 > 1 && y % 8 < 7);
                        Color c = dot
                            ? (rng.Next(3) == 0 ? new Color(0.1f, 0.45f, 0.4f) : new Color(0.12f, 0.3f, 0.55f))
                            : new Color(0.9f, 0.9f, 0.88f);
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply(true);
                return _tiles = tex;
            }
        }

        public static Texture2D SoftDot
        {
            get
            {
                if (_softDot) return _softDot;
                const int S = 32;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                    }
                tex.Apply();
                return _softDot = tex;
            }
        }

        /// <summary>White rounded rectangle used as a 9-sliced sprite for all UI panels and buttons.</summary>
        public static Sprite RoundedSprite
        {
            get
            {
                if (_roundSprite) return _roundSprite;
                const int S = 64, R = 22;
                _round = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                        _round.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(R - d + 0.5f)));
                    }
                _round.Apply();
                _roundSprite = Sprite.Create(_round, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(R, R, R, R));
                return _roundSprite;
            }
        }
        static Sprite _roundSprite;

        static Sprite _circleSprite;
        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite) return _circleSprite;
                const int S = 64;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f));
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(S / 2f - d)));
                    }
                tex.Apply();
                return _circleSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
            }
        }
    }
}
