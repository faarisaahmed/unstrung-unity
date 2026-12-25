using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Dresses a room's grid in its area's painted kit: ribbons of cloth along every edge, corners tucked over,
    /// thread-grass and keepsakes, water, planks and pins, and four distance layers that slide at their own speed.
    public class Scenery
    {
        public readonly Transform root; readonly Room room; readonly Look look; readonly string A; readonly bool dark; readonly Color front_; Color far = Color.white;
        SpriteRenderer skyPic; class Layer { public Transform t; public float fx, fy, y; } readonly List<Layer> layers = new List<Layer>(); Transform moon;
        class Flow { public Mesh m; public List<Vector2> uv; public Vector2 v; } readonly List<Flow> flows = new List<Flow>();
        const int Pad = 14;
        public Scenery(Room room, Look look, Transform parent)
        {
            this.room = room; this.look = look; A = look.id; front_ = Color.Lerp(look.bg, Color.white, .5f); dark = room.dark; if (dark) far = new Color(.16f, .15f, .22f); root = Kit.Node("scenery " + room.id, parent);
            Fill(); Edges(); Ice(); Blocks(); Planks(); Pins(); Liquid(); Draft(); Guide(); Distance(); if (kept == room && keptK > 0) { stageK = keptK; stageId = keptId; } else { asked = null; askT = keptK = 0; } Stage(0);
        }
        /// What a cell looks like: a secret wall passes for cloth until it has been found.
        char C(int x, int y) { char c = room.At(x, y); return c == '*' ? room.found.Contains(new Vector2Int(x, y)) ? ' ' : '#' : c; }
        bool Sol(int x, int y) => C(x, y) == '#'; bool Slope(int x, int y) => C(x, y) is '/' or '\\'; bool Mass(int x, int y) => C(x, y) is '#' or 'B' or 'G' or 'C' or 'M' or 'I'; static float H(int x, int y, int k) => Kit.Hash(x, y, k);

        // ================================================================= cloth
        Mesh Build(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> t) { var m = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col.ConvertAll(k => k.linear)); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        void Fill()
        {
            var v = new List<Vector3>(); var t = new List<int>(); void Q(params Vector3[] p) { int i = v.Count; v.AddRange(p); t.AddRange(new[] { i, i + 1, i + 2 }); if (p.Length > 3) t.AddRange(new[] { i, i + 2, i + 3 }); }
            for (int y = -Pad; y < room.h + Pad; y++) for (int x = -Pad; x < room.w + Pad; x++)
            {
                char c = C(x, y); if (c == '/') Q(new Vector3(x, -y - 1), new Vector3(x + 1, -y), new Vector3(x + 1, -y - 1)); else if (c == '\\') Q(new Vector3(x, -y), new Vector3(x + 1, -y - 1), new Vector3(x, -y - 1)); if (c != '#') continue;
                int n = 1; while (x + n < room.w + Pad && Sol(x + n, y)) n++; Q(new Vector3(x, -y), new Vector3(x + n, -y), new Vector3(x + n, -y - 1), new Vector3(x, -y - 1)); x += n - 1;
            }
            var uv = new List<Vector2>(); var col = new List<Color>(); foreach (var p in v) { uv.Add(new Vector2(p.x / 8, p.y / 8)); col.Add(Color.white); } Art.Mesh(root, Build(v, uv, col, t), Art.TexMat(A + "/fill"), Art.Fill, "fill");
        }

        /// A strip of art laid along a polyline; `up` is which way the art's top points, `W` how many units one repeat covers.
        MeshRenderer Ribbon(List<Vector2> p, string art, int order, Vector2 up, float above, float below, float W = 16, bool flipU = false, bool fade0 = false, bool fade1 = false, Color? tint = null)
        {
            // where cloth runs into more cloth it carries on a little way and is lost in the dark
            if (fade1) p.Add(p[p.Count - 1] + (p[p.Count - 1] - p[p.Count - 2]).normalized * 1.7f); if (fade0) p.Insert(0, p[0] - (p[1] - p[0]).normalized * 1.7f);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>(); float len = H((int)p[0].x, (int)p[0].y, 1) * W;
            for (int i = 0; i < p.Count; i++) { if (i > 0) len += Vector2.Distance(p[i], p[i - 1]); v.Add(p[i] + up * above); v.Add(p[i] - up * below); float u = len / W * (flipU ? -1 : 1); uv.Add(new Vector2(u, 1)); uv.Add(new Vector2(u, 0)); var cc = (tint ?? Color.white); if (fade0 && i == 0 || fade1 && i == p.Count - 1) cc.a = 0; col.Add(cc); col.Add(cc); if (i > 0) { int k = i * 2; t.AddRange(new[] { k - 2, k, k + 1, k - 2, k + 1, k - 1 }); } }
            return Art.Mesh(root, Build(v, uv, col, t), Art.TexMat(art), order, art);
        }
        void Edges()
        {
            // walls and undersides first, so the ledge cloth hangs over them
            for (int x = -1; x <= room.w; x++) foreach (int s in new[] { -1, 1 }) { int y0 = -999; for (int y = -Pad; y <= room.h + Pad; y++) { bool e = y < room.h + Pad && Sol(x, y) && !Mass(x + s, y) && !Slope(x + s, y); if (e && y0 == -999) y0 = y; if (!e && y0 != -999) { float X = s > 0 ? x + 1 : x; Ribbon(new List<Vector2> { new Vector2(X, -y0), new Vector2(X, -y) }, A + "/side", Art.Side, new Vector2(s, 0), 44 / 128f, 286 / 128f, 16, s < 0, Sol(x + s, y0 - 1) || Slope(x + s, y0 - 1), Sol(x + s, y) || Slope(x + s, y)); y0 = -999; } } }
            for (int y = -1; y <= room.h; y++) { int x0 = -999; for (int x = -Pad; x <= room.w + Pad; x++) { bool e = x < room.w + Pad && Sol(x, y) && !Mass(x, y + 1) && !Slope(x, y + 1); if (e && x0 == -999) x0 = x; if (!e && x0 != -999) { Ribbon(new List<Vector2> { new Vector2(x0, -y - 1), new Vector2(x, -y - 1) }, A + "/under", Art.Under, Vector2.up, 170 / 128f, 300 / 128f, 16, false, Sol(x0 - 1, y + 1), Sol(x, y + 1)); Hang(x0, x, y + 1); x0 = -999; } } }
            // walkable surfaces, slopes included, as continuous lines
            var next = new Dictionary<Vector2Int, Vector2Int>(); var ends = new HashSet<Vector2Int>();
            for (int y = 0; y <= room.h; y++) for (int x = -Pad; x < room.w + Pad; x++) { char c = C(x, y); if (c == '#' && !Mass(x, y - 1) && !Slope(x, y - 1)) next[new Vector2Int(x, y)] = new Vector2Int(x + 1, y); else if (c == '/') next[new Vector2Int(x, y + 1)] = new Vector2Int(x + 1, y); else if (c == '\\') next[new Vector2Int(x, y)] = new Vector2Int(x + 1, y + 1); }
            foreach (var e in next.Values) ends.Add(e);
            foreach (var s in next.Keys)
            {
                if (ends.Contains(s)) continue; var line = new List<Vector2>(); var k = s; line.Add(new Vector2(k.x, -k.y)); while (next.TryGetValue(k, out var q)) { k = q; line.Add(new Vector2(k.x, -k.y)); }
                float a = line[0].x, b = line[line.Count - 1].x; bool in0 = Mass(s.x - 1, s.y - 1) || Mass(s.x - 1, s.y), in1 = Mass(k.x, k.y - 1) || Mass(k.x, k.y); Ribbon(new List<Vector2>(line), A + "/top", Art.Top, Vector2.up, 130 / 128f, 330 / 128f, 16, false, in0, in1); bool narrow = b - a < 3.2f;
                if (!Mass(s.x - 1, s.y)) Corner(line[0], 1, narrow); if (!Mass(k.x, k.y)) Corner(line[line.Count - 1], -1, narrow); Grow(line);
            }
        }
        void Corner(Vector2 at, int s, bool narrow) { var r = Art.Put(root, A + "/corner", Art.Corner, at); r.transform.localScale = new Vector3(s * (narrow ? .7f : 1), 1, 1); r.sortingOrder += s > 0 ? 0 : 1; }

        // ================================================================= things that grew or were left here
        bool Clear(float x, float y, int up) { int tx = Mathf.FloorToInt(x), ty = Mathf.RoundToInt(y); for (int i = 1; i <= up; i++) if (C(tx, ty - i) != ' ') return false; return true; }
        bool Busy(float x, float y, float r) { foreach (var m in room.markers) if (m.kind is not ("enemy" or "foe" or "hint" or "trigger" or "gate") && Mathf.Abs(m.tx + .5f - x) < r && Mathf.Abs(m.ty + 1 - y) < 3.5f) return true; foreach (var d in room.doors.Values) if (Mathf.Abs((d.x0 + d.x1 + 1) / 2f - x) < r && Mathf.Abs(d.y1 + 1 - y) < 4) return true; return false; }
        static readonly string[] FrayProps = { "fray/spool", "fray/button", "fray/needle", "fray/button2" }; static readonly float[] FraySize = { .62f, .8f, .7f, .7f };
        void Grow(List<Vector2> l)
        {
            int sx = Mathf.RoundToInt(l[0].x), sy = Mathf.RoundToInt(l[0].y); float x = l[0].x + .3f + H(sx, sy, 2) * .9f, end = l[l.Count - 1].x - .4f, keep = l[0].x + 1.6f + H(sx, sy, 3) * 5; int n = 0;
            float At(float X) { int i = 0; while (i < l.Count - 2 && l[i + 1].x < X) i++; return Mathf.Lerp(l[i].y, l[i + 1].y, X - l[i].x); }
            while (x < end)
            {
                int ix = Mathf.FloorToInt(x); float y = At(x); if (x > 0 && x < room.w && C(ix, Mathf.RoundToInt(-y) - 1) is ' ' or '~' or '!') { bool front = H(ix, sy, 4) < .38f; var r = Art.Put(root, A + "/tuft" + (H(ix, sy, 5) < .14f ? 3 : H(ix, sy, 6) < .5f ? 1 : 2), front ? Art.FrontGrass : Art.Deco, new Vector2(x, y - (front ? .16f : .02f)), .42f + H(ix, sy, 7) * .4f, H(ix, sy, 8) * 10 - 5); r.flipX = H(ix, sy, 9) < .5f; if (front) { r.color = A == "fray" ? new Color(.55f, .5f, .68f) : front_; clutter.Add((r, r.color)); } }
                x += .5f + H(ix, sy, 10) * 2.1f;
            }
            // bigger keepsakes, behind the action and never crowding anything you can use
            while (keep < end - 1)
            {
                int ix = Mathf.FloorToInt(keep), v = (int)(H(ix, sy, 11) * 4), flat = Mathf.Abs(At(keep - .8f) - At(keep + .8f)) < .05f ? 1 : 0; float y = At(keep);
                if (flat == 1 && keep > 1.5f && keep < room.w - 1.5f && Clear(keep, -y, 3) && Clear(keep - 1, -y, 2) && Clear(keep + 1, -y, 2) && !Busy(keep, -y, 2.6f)) { bool fray = A == "fray"; float s = (fray ? FraySize[v] : 1) * (.72f + H(ix, sy, 12) * .4f); var r = Art.Put(root, fray ? FrayProps[v] : A + "/prop" + (v + 1), Art.Back + 5 + n++ % 3, new Vector2(keep, y - .05f), s, H(ix, sy, 13) * 6 - 3); r.flipX = H(ix, sy, 14) < .5f; r.color = new Color(.84f, .82f, .9f); clutter.Add((r, r.color)); }
                keep += 5.5f + H(ix, sy, 15) * 9;
            }
        }
        void Hang(int x0, int x1, int y)
        {
            float x = x0 + .8f + H(x0, y, 20) * 5; while (x < x1 - .6f) { int ix = Mathf.FloorToInt(x); if (x > .5f && x < room.w - .5f && y > 0 && y < room.h && C(ix, y) == ' ' && C(ix, y + 1) == ' ' && C(ix, y + 2) == ' ' && C(ix, y + 3) == ' ') { var r = Art.Put(root, A + "/hang" + (H(ix, y, 21) < .55f ? 1 : 2), Art.Back + 2, new Vector2(x, -y + .25f), .6f + H(ix, y, 22) * .5f); r.flipX = H(ix, y, 23) < .5f; r.color = new Color(.84f, .82f, .9f); clutter.Add((r, r.color)); } x += 3.5f + H(ix, y, 24) * 8; }
        }

        // ================================================================= special ground
        /// Ice comes by the slab: one frozen mass with a cut edge, and snow along the top.
        void Ice()
        {
            bool I(int x, int y) => C(x, y) == 'I'; bool Open(int x, int y) => !Mass(x, y) && !Slope(x, y); var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>();
            for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++) { if (!I(x, y)) continue; int n = 1; while (I(x + n, y)) n++; int i = v.Count; foreach (var p in new[] { new Vector3(x, -y), new Vector3(x + n, -y), new Vector3(x + n, -y - 1), new Vector3(x, -y - 1) }) { v.Add(p); uv.Add(new Vector2(p.x / 8, p.y / 8)); col.Add(Color.white); } t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); x += n - 1; }
            if (v.Count == 0) return; Art.Mesh(root, Build(v, uv, col, t), Art.TexMat("tile/iceslab"), Art.Corner + 1, "ice"); const float a = 54 / 128f, b = 10 / 128f;
            for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++) if (I(x, y) && Open(x, y + 1)) { int n = 1; while (I(x + n, y) && Open(x + n, y + 1)) n++; Ribbon(new List<Vector2> { new Vector2(x, -y - 1), new Vector2(x + n, -y - 1) }, "tile/iceedge", Art.Corner + 2, Vector2.down, b, a, 8); x += n - 1; }
            for (int x = 0; x < room.w; x++) foreach (int s in new[] { -1, 1 }) for (int y = 0; y < room.h; y++) if (I(x, y) && Open(x + s, y)) { int n = 1; while (I(x, y + n) && Open(x + s, y + n)) n++; float X = s > 0 ? x + 1 : x; Ribbon(new List<Vector2> { new Vector2(X, -y), new Vector2(X, -y - n) }, "tile/iceedge", Art.Corner + 2, new Vector2(s, 0), b, a, 8); y += n - 1; }
            for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++) if (I(x, y) && Open(x, y - 1)) { int n = 1; while (I(x + n, y) && Open(x + n, y - 1)) n++; Ribbon(new List<Vector2> { new Vector2(x, -y), new Vector2(x + n, -y) }, "tile/icetop", Art.Corner + 3, Vector2.up, 20 / 128f, 108 / 128f, 8); x += n - 1; }
        }
        void Blocks()
        {
            for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++)
            {
                char c = room.g[x, y]; string art = c switch { 'B' => "tile/patch", 'G' => "tile/crack", 'C' => "tile/crystal", 'M' => "tile/copper", 'H' => "tile/half", _ => null };
                if (art != null) { var r = Art.Put(root, art + (1 + (int)(H(x, y, 30) * 3)), Art.Corner + 2, new Vector2(x, -y)); if (c == 'C') r.sharedMaterial = Art.Unlit; if (c == 'C' && dark) r.color = new Color(.6f, .6f, .7f); }
                if (c == 'O') { var h = Art.Put(root, "fx/soft", Art.Prop - 1, new Vector2(x + .5f, -y - .5f), 1.3f, 0, false); h.color = look.lamp.A(.22f); Art.Put(root, "tile/hook", Art.Prop, new Vector2(x + .5f, -y - .5f)); }
            }
        }
        void Planks()
        {
            for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++)
            {
                if (room.g[x, y] != '=') continue; int n = 1; while (x + n < room.w && room.g[x + n, y] == '=') n++; bool l = Mass(x - 1, y), r = Mass(x + n, y); float a = x - (l ? .3f : 0), b = x + n + (r ? .3f : 0);
                Ribbon(new List<Vector2> { new Vector2(a, -y), new Vector2(b, -y) }, "tile/plank", Art.Deco - 2, Vector2.up, 30 / 128f, 90 / 128f, 8); if (!l) Art.Put(root, "tile/plankend", Art.Deco - 1, new Vector2(x, -y)); if (!r) Art.Put(root, "tile/plankend", Art.Deco - 1, new Vector2(x + n, -y)).transform.localScale = new Vector3(-1, 1, 1); x += n - 1;
            }
        }
        static Material sting;
        void Pins()
        {
            bool P(int x, int y) => room.In(x, y) && room.g[x, y] == '^'; bool S(int x, int y) => Mass(x, y) || Slope(x, y);
            // 0 up from the floor, 1 down from a ceiling, 2/3 out of a wall
            int Way(int x, int y) => !P(x, y) ? -1 : S(x, y + 1) || P(x, y + 1) ? 0 : S(x, y - 1) || P(x, y - 1) ? 1 : S(x - 1, y) ? 2 : S(x + 1, y) ? 3 : 0;
            // the points are red-hot and shine by themselves, so that they are seen in the dark and against any stone
            const float up = 1.42f, W = 4; if (!sting) sting = new Material(Art.Unlit) { mainTexture = Art.Tex("tile/pinsglow") }; void Row(Vector2 from, Vector2 to, Vector2 way) { Ribbon(new List<Vector2> { from, to }, "tile/pins", Art.Side - 1, way, up, 0, W); Ribbon(new List<Vector2> { from, to }, "tile/pinsglow", Art.Side, way, up, 0, W).sharedMaterial = sting; }
            for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++) { int w = Way(x, y); if (w < 0 || w > 1) continue; int n = 1; while (Way(x + n, y) == w) n++; float Y = w == 0 ? -y - 1.08f : -y + .08f; Row(new Vector2(x, Y), new Vector2(x + n, Y), w == 0 ? Vector2.up : Vector2.down); x += n - 1; }
            for (int x = 0; x < room.w; x++) for (int y = 0; y < room.h; y++) { int w = Way(x, y); if (w < 2) continue; int n = 1; while (Way(x, y + n) == w) n++; float X = w == 2 ? x - .08f : x + 1.08f; Row(new Vector2(X, -y), new Vector2(X, -y - n), w == 2 ? Vector2.right : Vector2.left); y += n - 1; }
        }
        void Liquid()
        {
            var g = (v: new List<Vector3>(), c: new List<Color>(), t: new List<int>()); foreach (char liq in "~!")
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>(); var c = liq == '~' ? look.water : look.acid; bool L(int x, int y) => room.In(x, y) && room.g[x, y] == liq || !room.In(x, y) && room.In(Mathf.Clamp(x, 0, room.w - 1), Mathf.Clamp(y, 0, room.h - 1)) && room.g[Mathf.Clamp(x, 0, room.w - 1), Mathf.Clamp(y, 0, room.h - 1)] == liq;
                // how far each cell lies from open air, by way of the liquid itself
                bool hot = liq == '!'; var D = new int[room.w, room.h]; var open = new Queue<Vector2Int>(); for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++) { D[x, y] = 9; if (L(x, y) && !L(x, y - 1) && !Mass(x, y - 1) && !Slope(x, y - 1)) { D[x, y] = 0; open.Enqueue(new Vector2Int(x, y)); } }
                while (open.Count > 0) { var q = open.Dequeue(); foreach (var o in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down }) { var k = q + o; if (room.In(k.x, k.y) && L(k.x, k.y) && D[k.x, k.y] > D[q.x, q.y] + 1) { D[k.x, k.y] = D[q.x, q.y] + 1; open.Enqueue(k); } } }
                float At(int x, int y) { float s = 0; int k = 0; for (int i = x - 1; i <= x; i++) for (int j = y - 1; j <= y; j++) if (room.In(i, j) && L(i, j)) { s += D[i, j]; k++; } return k == 0 ? 0 : s / k; }
                Color Deep(float d) => hot ? Color.Lerp(Color.Lerp(c, Color.white, .35f), c.X(.62f), Mathf.Sqrt(d / 9)) : c.X(Mathf.Lerp(1, .5f, d / 9)).A(Mathf.Lerp(.46f, .78f, d / 9)); int P(int X, int Y) { v.Add(new Vector3(X, -Y)); uv.Add(new Vector2(X / 4f, -Y / 4f)); col.Add(Deep(At(X, Y))); return v.Count - 1; }
                for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++) if (L(x, y)) { int i = P(x, y); P(x + 1, y); P(x + 1, y + 1); P(x, y + 1); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); if (C(x + 1, y) == '/') { i = P(x + 1, y); P(x + 2, y); P(x + 1, y + 1); t.AddRange(new[] { i, i + 1, i + 2 }); } if (C(x - 1, y) == '\\') { i = P(x - 1, y); P(x, y); P(x, y + 1); t.AddRange(new[] { i, i + 1, i + 2 }); } }
                bool Top(int x, int y) => L(x, y) && !L(x, y - 1) && !Mass(x, y - 1); for (int y = 0; y < room.h; y++) for (int x = 0; x < room.w; x++)
                {
                    if (!Top(x, y)) continue; int n = 1; while (x + n < room.w && Top(x + n, y)) n++; const bool top = true; float a = x - (C(x - 1, y) == '\\' ? 1 : 0), b = x + n + (C(x + n, y) == '/' ? 1 : 0);
                    if (top && hot) { int k = g.v.Count; foreach (var q in new[] { new Vector3(a, -y + 2.4f), new Vector3(b, -y + 2.4f), new Vector3(b, -y), new Vector3(a, -y) }) { g.v.Add(q); g.c.Add(c.A(g.v.Count - k <= 2 ? 0 : .34f)); } g.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
                    if (top) { var r = Ribbon(new List<Vector2> { new Vector2(a, -y), new Vector2(b, -y) }, "tile/surface", Art.FrontGrass - 1, Vector2.up, 30 / 128f, 60 / 128f, 8, false, false, false, Color.Lerp(c, Color.white, liq == '~' ? .45f : .2f)); Moving(r, new Vector2(.022f, 0)); } x += n - 1;
                }
                if (v.Count > 0) { var r = Art.Mesh(root, Build(v, uv, col, t), liq == '~' ? Art.TexMat("tile/deep") : new Material(Art.Unlit) { mainTexture = Art.Tex("tile/molten") }, Art.FrontGrass - 2, "deep"); Moving(r, new Vector2(.006f, .004f)); }
            }
            if (g.v.Count > 0) Art.Mesh(root, Build(g.v, g.v.ConvertAll(q => (Vector2)q), g.c, g.t), Art.Unlit, Art.FrontGrass - 3, "glow");
        }
        void Draft()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>(); for (int x = 0; x < room.w; x++) for (int y = 0; y < room.h; y++)
            {
                if (room.g[x, y] != 'W') continue; int n = 1; while (y + n < room.h && room.g[x, y + n] == 'W') n++; int i = v.Count; bool l = room.At(x - 1, y) != 'W', r = room.At(x + 1, y) != 'W'; Color Cc(bool e) => Color.Lerp(look.mote, Color.white, .4f).A(e ? .12f : .55f);
                foreach (var p in new[] { new Vector3(x, -y + .6f), new Vector3(x + 1, -y + .6f), new Vector3(x + 1, -y - n), new Vector3(x, -y - n) }) { v.Add(p); uv.Add(new Vector2(p.x / 4, p.y / 4)); } col.Add(Cc(l).A(0)); col.Add(Cc(r).A(0)); col.Add(Cc(r)); col.Add(Cc(l)); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); y += n - 1;
            }
            if (v.Count == 0) return; var m = Art.Mesh(root, Build(v, uv, col, t), new Material(Art.Unlit) { mainTexture = Art.Tex("tile/draft") }, Art.Back + 8, "draft"); Moving(m, new Vector2(0, -.55f));
        }
        void Moving(MeshRenderer r, Vector2 v) { var m = r.GetComponent<MeshFilter>().sharedMesh; m.MarkDynamic(); var uv = new List<Vector2>(); m.GetUVs(0, uv); flows.Add(new Flow { m = m, uv = uv, v = v }); }

        // ================================================================= the thread you follow, and what is far away
        void Guide()
        {
            foreach (var line in room.threads) { var l = Art.Thread(root, .085f, Art.Guide); var pts = new List<Vector3>(); for (int i = 0; i < line.Count - 1; i++) { Vector3 a = new Vector3(line[i].x, -line[i].y), b = new Vector3(line[i + 1].x, -line[i + 1].y); var seg = Kit.Curve(a, (a + b) / 2 + Vector3.down * (b - a).magnitude * .2f, b, 16); if (i > 0) seg.RemoveAt(0); pts.AddRange(seg); } l.positionCount = pts.Count; l.SetPositions(pts.ToArray()); foreach (var p in line) if (p.x > 0 && p.x < room.w) Art.Put(root, "fray/button" + (H((int)p.x, (int)p.y, 40) < .5 ? "" : "2"), Art.Guide + 1, new Vector2(p.x, -p.y), .2f, H((int)p.x, (int)p.y, 41) * 90); }
        }
        void Add(Transform t, float fx, float fy, float y) => layers.Add(new Layer { t = t, fx = fx, fy = fy, y = y });
        void Distance()
        {
            skyPic = Art.Put(root, A + "/sky", Art.Sky, default, 1.5f, 0, false); skyPic.color = far; Add(skyPic.transform, 1, 1, 0); var mn = Art.Put(root, A + "/moon", Art.Moon, default, .86f, 0, false); mn.color = far; Add(mn.transform, .985f, .985f, 1.7f); moon = mn.transform;
            void Range(string art, int order, float scale, float f, float y, float x0) { float w = Art.Get(art).bounds.size.x * scale; var t = Kit.Node(art, root); int n = Mathf.CeilToInt((room.w * (1 - f) + 60) / w) + 2; for (int i = -1; i < n; i++) { var P = new Vector2(i * w - 20 - x0, 0); var top = Art.Put(t, art, order, P, scale, 0, false); top.color = far; if (order != Art.Near) continue; var foot = Art.Put(t, art, order - 1, P, scale, 0, false); foot.color = far; foot.flipY = true; foot.transform.localScale = Vector3.Scale(foot.transform.localScale, new Vector3(1, 2.2f, 1)); float lo = top.bounds.min.y, hi = foot.bounds.max.y; foot.transform.localPosition += new Vector3(0, lo - hi + .06f, 0); } Add(t, f, f * .9f, y); }
            Range(A + "/far", Art.Far, .92f, .86f, -4.0f, 3); Range(A + "/mid", Art.Mid, .88f, .7f, -5.0f, 11); Range(A + "/near", Art.Near, .92f, .5f, -5.4f, 6);
        }
        public void Update(Vector3 cam, CameraRig rig, float dt)
        {   // each layer drifts by its own fraction of the camera's travel, measured from the room's floor
            float baseY = -room.h + rig.HalfH; foreach (var l in layers) { float x = cam.x * l.fx, y = l.fx > .98f ? cam.y + l.y : baseY + (cam.y - baseY) * l.fy + l.y; l.t.position = new Vector3(l.t == moon ? cam.x + 4.3f - (cam.x - room.w / 2f) * .02f : x, y, 0); }
            if (skyPic) { var z = skyPic.sprite.bounds.size; float need = Mathf.Max(rig.HalfH * 2.06f * rig.cam.aspect / z.x, rig.HalfH * 2.06f / z.y); skyPic.transform.localScale = Vector3.one * Mathf.Max(1.5f, need); }   // when the camera draws far back the sky grows to fill it
            Stage(dt); if (stagePic && stagePic.enabled)
            {   // always a little larger than the view, and slides a little less than the room does
                var z = stagePic.sprite.bounds.size; float s = Mathf.Max(rig.HalfW * 2 / z.x, rig.HalfH * 2 / z.y) * 1.1f, mx = z.x * s / 2 - rig.HalfW - .05f, my = z.y * s / 2 - rig.HalfH - .05f;
                stagePic.transform.localScale = Vector3.one * s; stagePic.transform.position = new Vector3(cam.x - Mathf.Clamp((cam.x - room.w / 2f) * .08f, -mx, mx), cam.y - Mathf.Clamp((cam.y - baseY) * .08f, -my, my), 0);
            }
            foreach (var f in flows) { for (int i = 0; i < f.uv.Count; i++) f.uv[i] += f.v * dt; f.m.SetUVs(0, f.uv); }
        }

        // ================================================================= the backdrop of a hard fight
        /// A boss with a picture called stage/<its id> gets it for as long as it keeps asking, every frame: the picture covers the distance, and the keepsakes and the grass in front go away. When nobody asks any more it all comes back.
        /// A room that is dressed again in the middle of a fight takes over from where the last one was.
        public static void Ask(string id, bool quick) { if (!Art.Has("stage/" + id)) return; asked = id; askT = .25f; askQuick = quick; }
        static string asked, keptId; static float askT, keptK; static bool askQuick; static Room kept;
        readonly List<(SpriteRenderer r, Color c)> clutter = new List<(SpriteRenderer, Color)>(); SpriteRenderer stagePic; string stageId; float stageK, shownK = -1;
        void Stage(float dt)
        {
            if (dt > 0 && askT > 0 && (askT -= dt) <= 0) asked = null; bool on = asked != null; if (on && stageId != asked && stageK <= 0) stageId = asked; bool mine = on && stageId == asked;
            stageK = Mathf.MoveTowards(stageK, mine ? 1 : 0, dt / (mine && !askQuick ? 1.8f : .9f)); (kept, keptId, keptK) = (room, stageId, stageK); if (stageK == shownK || stageK <= 0 && !stagePic) return; shownK = stageK; float k = Mathf.SmoothStep(0, 1, stageK);
            if (!stagePic) stagePic = Art.Put(root, "stage/" + stageId, Art.Near + 5, default, 1, 0, false); else if (stagePic.name != "stage/" + stageId) { stagePic.name = "stage/" + stageId; stagePic.sprite = Art.Get(stagePic.name); }
            stagePic.enabled = k > 0; stagePic.color = Color.white.A(k); foreach (var (r, c) in clutter) if (r) { r.color = c.A(c.a * (1 - k)); r.enabled = k < 1; } foreach (var l in layers) foreach (var r in l.t.GetComponentsInChildren<SpriteRenderer>()) r.enabled = k < 1;
        }
        public void Remove() { foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) Kit.Kill(mf.sharedMesh); Kit.Kill(root.gameObject); }
    }
}
