using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Small building blocks shared by everything that draws.
    public static class Kit
    {
        /// Destroy at the end of the frame; in a playtest there are no frames, so at once.
        public static void Kill(Object o) { if (!o) return; if (Game.Hold) Object.DestroyImmediate(o); else Object.Destroy(o); }
        static Shader glow; static Mesh quad; public static Shader GlowShader => glow ? glow : glow = Resources.Load<Shader>("Shaders/Glow");
        /// shape: 0 soft disc, 2 ring, 3 running stitch (see Glow.shader)
        public static Material NewGlow(Color c, float shape) { var m = new Material(GlowShader); m.SetColor("_Color", c); m.SetFloat("_Shape", shape); return m; }
        public static Mesh Quad { get { if (quad) return quad; quad = new Mesh { name = "quad", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; quad.RecalculateBounds(); return quad; } }
        public static Transform Node(string name, Transform parent, Vector3 pos = default) { var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; return g.transform; }
        /// A quadratic curve from a to c, pulled towards b.
        public static List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, int n = 10) { var l = new List<Vector3>(); for (int i = 0; i <= n; i++) { float t = i / (float)n; l.Add(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t)); } return l; }
        /// A steady 0..1 for a place, so scenery never reshuffles.
        public static float Hash(int x, int y, int k) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + k * 1442695041); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; } }
    }
}

