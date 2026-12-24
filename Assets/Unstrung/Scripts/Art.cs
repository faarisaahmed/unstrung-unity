using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The painted 2D art: sprites by name, the draw order, ribbons of cloth and 2D lights.
    public static class Art
    {
        // back to front
        public const int Sky = -100, Moon = -95, Far = -90, Mid = -80, Near = -70, Shaft = -60, Back = -40, Guide = -30, Fill = -20, Side = -18, Under = -16, Top = -14, Corner = -13, Deco = -8, Prop = -5, Actor = 0, Hero = 20, FrontGrass = 30, FxO = 40, Front = 60;
        static readonly Dictionary<string, Sprite> all = new Dictionary<string, Sprite>(); static Dictionary<string, Vector3> meta; static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); static Material lit, unlit, flash;
        public static Material Lit => lit ? lit : lit = new Material(Resources.Load<Material>("Shaders/SpriteLit")); public static Material Unlit => unlit ? unlit : unlit = new Material(Resources.Load<Material>("Shaders/SpriteUnlit")); public static Material Flash => flash ? flash : flash = new Material(Resources.Load<Shader>("Shaders/Flash"));
        public static Texture2D Tex(string n) => Resources.Load<Texture2D>("Art/" + n);
        static void Index() { if (meta != null) return; meta = new Dictionary<string, Vector3>(); foreach (var l in Resources.Load<TextAsset>("Art/art").text.Split('\n')) { var p = l.Split(' '); if (p.Length == 4) meta[p[0]] = new Vector3(F(p[1]), F(p[2]), F(p[3])); } }
        public static bool Has(string n) { Index(); return meta.ContainsKey(n); }
        public static Sprite Get(string n)
        {
            if (all.TryGetValue(n, out var s) && s) return s; if (n == "fx/white") return all[n] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4); Index(); if (!meta.ContainsKey(n)) { Debug.LogError("no art: " + n); return null; }
            var t = Tex(n); if (!t) { Debug.LogError("no art: " + n); return null; } var m = meta[n]; return all[n] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(m.y, m.z), m.x, 0, SpriteMeshType.FullRect);
        }
        /// Forget everything read so far, so newly drawn art is picked up while playing.
        public static void Reset() { meta = null; all.Clear(); mats.Clear(); }
        static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        public static SpriteRenderer Put(Transform parent, string art, int order, Vector2 pos = default, float scale = 1, float rot = 0, bool lit = true)
        {
            var t = Kit.Node(art, parent, pos); t.localScale = Vector3.one * scale; t.localRotation = Quaternion.Euler(0, 0, rot); var r = t.gameObject.AddComponent<SpriteRenderer>(); r.sprite = Get(art); r.sharedMaterial = lit ? Lit : Unlit; r.sortingOrder = order; return r;
        }
        public static Material TexMat(string art) { if (mats.TryGetValue(art, out var m) && m) return m; m = new Material(Lit) { mainTexture = Tex(art) }; return mats[art] = m; }
        public static MeshRenderer Mesh(Transform parent, Mesh mesh, Material m, int order, string name) { var t = Kit.Node(name, parent); t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = order; return r; }
        public static LineRenderer Thread(Transform parent, float width, int order, Color? c = null)
        {
            var l = Kit.Node("thread", parent).gameObject.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.textureMode = LineTextureMode.Tile; l.sharedMaterial = TexMat("thread/red"); l.widthMultiplier = width * 1.6f; l.textureScale = new Vector2(.53f / width, 1); l.numCornerVertices = 3; l.numCapVertices = 2; l.sortingOrder = order; l.startColor = l.endColor = c ?? Color.white; l.alignment = LineAlignment.TransformZ; return l;
        }
        static readonly System.Reflection.FieldInfo layers = typeof(Light2D).GetField("m_ApplyToSortingLayers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        public static Light2D Lamp(Transform parent, Color c, float intensity, float radius, Vector2 pos = default, bool global = false)
        {
            var g = Kit.Node("light", parent, pos).gameObject; g.SetActive(false); var l = g.AddComponent<Light2D>(); layers?.SetValue(l, new[] { SortingLayer.NameToID("Default") }); l.lightType = global ? Light2D.LightType.Global : Light2D.LightType.Point; l.color = c; l.intensity = intensity; if (!global) { l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * .1f; l.falloffIntensity = .62f; } g.SetActive(true); return l;
        }
    }
}
