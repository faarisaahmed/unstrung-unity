using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The simulation runs in pixels with y pointing down, exactly like the original game (32 px = 1 tile),
    /// so its tuned jump metrics and level grids carry over. Only rendering converts to world units.
    public static class U
    {
        public const float T = 32f;
        public const float DT = 1f / 120f;
        public static Vector3 W(float px, float py, float z = 0) => new Vector3(px / T, -py / T, z);
        public static float Approach(float v, float to, float step) => v < to ? Mathf.Min(v + step, to) : Mathf.Max(v - step, to);
        public static float Damp(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        public static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);
        public static bool Chance(float perSecond) => UnityEngine.Random.value < perSecond * DT;
    }

    public struct Box
    {
        public float x, y, w, h;
        public Box(float x, float y, float w, float h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public float cx => x + w / 2; public float cy => y + h / 2;
        public bool Hits(Box o) => x < o.x + o.w && x + w > o.x && y < o.y + o.h && y + h > o.y;
    }

    public class DynSolid { public Box box; public bool active = true, oneway; }
    public class Door { public char id; public string edge, room; public char to; public int x0 = 9999, x1 = -1, y0 = 9999, y1 = -1; }
    public class Marker { public char ch; public int tx, ty; public string kind; public string[] args = new string[0]; public J j = J.Empty; public string Key(string room) => $"{room}:{ch}{tx},{ty}"; }

    /// One ASCII-grid room: parsing plus every collision query.
    public class Room
    {
        public string id, name, look = "fray", music = "fray";
        public int w, h, mapX, mapY;
        public char[,] g;
        public Vector2Int spawn = new Vector2Int(2, 2);
        public readonly List<Marker> markers = new List<Marker>();
        public readonly Dictionary<char, Door> doors = new Dictionary<char, Door>();
        /// Secret-wall cells that have been walked into.
        public readonly HashSet<Vector2Int> found = new HashSet<Vector2Int>(); public readonly List<DynSolid> dyn = new List<DynSolid>();
        public float zoom = 1.2f; public bool dark, sky, open;
        readonly List<Vector2> thread = new List<Vector2>(); public readonly List<List<Vector2>> threads = new List<List<Vector2>>();   // the red guide thread, in tiles
        static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        public float PxW => w * U.T; public float PxH => h * U.T;

        // ---------------------------------------------------------------- parsing
        public static Dictionary<string, string> LoadSources(string text)
        {
            var all = new Dictionary<string, string>();
            foreach (var chunk in text.Replace("\r", "").Split(new[] { "\nroom " }, StringSplitOptions.None))
            {
                var c = chunk.StartsWith("room ") ? chunk.Substring(5) : chunk;
                if (c.StartsWith("//") || c.Trim().Length == 0) continue;
                all[c.Substring(0, c.IndexOfAny(new[] { ' ', '\n' }))] = c;
            }
            return all;
        }

        public Room(string src)
        {
            var lines = src.Split('\n');
            var head = lines[0]; int sp = head.IndexOf(' ');
            id = head.Substring(0, sp); name = head.Substring(sp + 1).Trim();
            var legend = new Dictionary<char, string>();
            var links = new Dictionary<char, string>();
            var rows = new List<string>();
            bool tiles = false;
            for (int i = 1; i < lines.Length; i++)
            {
                var l = lines[i];
                if (tiles) { if (l.Length > 0) rows.Add(l); continue; }
                if (l == "tiles") { tiles = true; continue; }
                var p = l.Split(' ');
                switch (p[0])
                {
                    case "map": mapX = int.Parse(p[1]); mapY = int.Parse(p[2]); break;
                    case "look": look = p[1]; break;
                    case "thread": thread.Clear(); for (int k = 1; k < p.Length; k++) { var q = p[k].Split(','); thread.Add(new Vector2(F(q[0]), F(q[1]))); } threads.Add(new List<Vector2>(thread)); break;
                    case "music": music = p[1]; break; case "dark": dark = true; break; case "sky": sky = true; break; case "open": open = true; break;
                    case "zoom": zoom = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); break;
                    case "door": links[p[1][0]] = p[2]; break;
                    case "key": legend[p[1][0]] = l.Substring(6); break;
                }
            }
            h = rows.Count; foreach (var r in rows) w = Mathf.Max(w, r.Length);
            g = new char[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                char ch = x < rows[y].Length ? rows[y][x] : '#';
                if (ch == '@') { spawn = new Vector2Int(x, y); hasSpawn = true; ch = ' '; }
                else if (legend.TryGetValue(ch, out var spec))
                {
                    var a = spec.Split(new[] { ' ' }, 2); var m = new Marker { ch = ch, tx = x, ty = y, kind = a[0] };
                    if (a.Length > 1) { if (a[1][0] == '{') m.j = J.Parse(a[1]); else m.args = a[1].Split('|'); }
                    markers.Add(m); ch = m.j.S("under", " ")[0];
                }
                else if (char.IsLetter(ch) && !Tiles.Contains(ch)) ch = ' ';
                g[x, y] = ch;
            }
            // something floating in a liquid leaves liquid behind it, not a hole
            // and something inside a secret wall is part of the secret
            foreach (var m in markers) if (!m.j.Has("under")) { int n = 0; foreach (var d in Four) if (In(m.tx + d.x, m.ty + d.y) && g[m.tx + d.x, m.ty + d.y] == '*') n++; if (n >= 2) g[m.tx, m.ty] = '*'; }
            foreach (var m in markers) if (!m.j.Has("under")) foreach (char liq in "~!") { int n = 0; foreach (var d in Four) if (In(m.tx + d.x, m.ty + d.y) && g[m.tx + d.x, m.ty + d.y] == liq) n++; if (n >= 3) g[m.tx, m.ty] = liq; }
            FindDoors(links);
        }
        public bool hasSpawn; const string Tiles = "#=/\\^~!BGCMHOWI*"; public static readonly Vector2Int[] Four = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down }; public bool In(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;

        /// A door belongs to whichever edge of the room most of its cells sit on.
        void FindDoors(Dictionary<char, string> links)
        {
            string Edge(int x, int y) => x == 0 ? "left" : x == w - 1 ? "right" : y == 0 ? "top" : y == h - 1 ? "bottom" : "";
            var cells = new Dictionary<char, List<Vector2Int>>(); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (IsDoor(g[x, y])) { if (!cells.TryGetValue(g[x, y], out var l)) cells[g[x, y]] = l = new List<Vector2Int>(); l.Add(new Vector2Int(x, y)); }
            foreach (var kv in cells)
            {
                var d = doors[kv.Key] = new Door { id = kv.Key }; if (links.TryGetValue(kv.Key, out var to)) { var q = to.Split(':'); d.room = q[0]; d.to = q[1][0]; }
                int best = 0; foreach (var e in new[] { "left", "right", "top", "bottom" }) { int n = kv.Value.FindAll(c => Edge(c.x, c.y) == e).Count; if (n > best) { best = n; d.edge = e; } }
                foreach (var c in kv.Value) if (d.edge == null || Edge(c.x, c.y) == d.edge) { d.x0 = Mathf.Min(d.x0, c.x); d.x1 = Mathf.Max(d.x1, c.x); d.y0 = Mathf.Min(d.y0, c.y); d.y1 = Mathf.Max(d.y1, c.y); }
            }
        }

        // ---------------------------------------------------------------- tiles
        static bool IsDoor(char c) => c >= '0' && c <= '9';
        public char At(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < w && y < h) return g[x, y];
            char c = g[Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)]; if (IsDoor(c)) return ' ';
            return (open || sky && y < 0) && !Solid(c) ? ' ' : '#';
        }
        public static bool Solid(char c) => c is '#' or 'B' or 'G' or 'C' or 'M' or 'I';
        public char AtPx(float x, float y) => At(Fl(x), Fl(y)); public static bool Liquid(char c) => c is '~' or '!';
        static int Fl(float v) => Mathf.FloorToInt(v / U.T);

        public bool Blocked(float x, float y, float bw, float bh)
        {
            int x0 = Fl(x), x1 = Fl(x + bw - .001f), y0 = Fl(y), y1 = Fl(y + bh - .001f);
            for (int ty = y0; ty <= y1; ty++) for (int tx = x0; tx <= x1; tx++) { char c = At(tx, ty); if (Solid(c) || c == 'H' && y < ty * U.T + 16) return true; }
            foreach (var d in dyn)
                if (d.active && !d.oneway && x < d.box.x + d.box.w && x + bw > d.box.x && y < d.box.y + d.box.h && y + bh > d.box.y) return true;
            return false;
        }

        public float? OnewayLanding(float x, float bw, float prev, float now)
        {
            float? best = null;
            int x0 = Fl(x), x1 = Fl(x + bw - .001f);
            for (int ty = Mathf.Max(Fl(prev), 0); ty <= Fl(now - .001f); ty++)
            {
                float top = ty * U.T;
                if (prev > top + .01f || now < top) continue;
                for (int tx = x0; tx <= x1; tx++) if (At(tx, ty) == '=' && (best == null || top < best)) best = top;
            }
            foreach (var d in dyn)
                if (d.active && d.oneway && x < d.box.x + d.box.w && x + bw > d.box.x && prev <= d.box.y + .01f && now >= d.box.y && (best == null || d.box.y < best)) best = d.box.y;
            return best;
        }

        public float? SlopeSurface(float cx, float yA, float yB)
        {
            int tx = Fl(cx); float? best = null;
            for (int ty = Fl(yA); ty <= Fl(yB); ty++)
            {
                char c = At(tx, ty); if (c != '/' && c != '\\') continue;
                float lx = cx - tx * U.T, sy = ty * U.T + (c == '/' ? U.T - lx : lx);
                if (sy >= yA && sy <= yB && (best == null || sy < best)) best = sy;
            }
            return best;
        }
        public int SlopeDir(float cx, float y) { char c = At(Fl(cx), Fl(y)); return c == '/' ? 1 : c == '\\' ? -1 : 0; }

        public bool Has(Box b, char ch, out Vector2Int at)
        {
            for (int ty = Fl(b.y); ty <= Fl(b.y + b.h - .001f); ty++) for (int tx = Fl(b.x); tx <= Fl(b.x + b.w - .001f); tx++)
                if (At(tx, ty) == ch) { at = new Vector2Int(tx, ty); return true; }
            at = default; return false;
        }

        public bool Has(Box b, char ch) => Has(b, ch, out _);
        /// Every connected cell of the same kind, starting here.
        public List<Vector2Int> Flood(Vector2Int at)
        {
            char ch = In(at.x, at.y) ? g[at.x, at.y] : ' '; var l = new List<Vector2Int>(); if (ch == ' ') return l; var seen = new HashSet<Vector2Int> { at }; var q = new Queue<Vector2Int>(); q.Enqueue(at);
            while (q.Count > 0) { var p = q.Dequeue(); l.Add(p); foreach (var d in Four) { var n = p + d; if (In(n.x, n.y) && g[n.x, n.y] == ch && seen.Add(n)) q.Enqueue(n); } } return l;
        }

        public float GroundBelow(float x, float y)
        {
            for (float yy = y; yy < PxH + 64; yy += 4) if (Blocked(x - 2, yy, 4, 4) || SlopeSurface(x, yy, yy + 4) != null) return Mathf.Floor(yy / 4) * 4;
            return PxH;
        }
        public float CeilingAbove(float x, float y) { float yy = y; while (yy > 0 && !Blocked(x - 2, yy - 4, 4, 4)) yy -= 4; return yy; }
        public bool LineClear(float x0, float y0, float x1, float y1)
        {
            int n = Mathf.CeilToInt(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) / 10f);
            for (int i = 1; i < n; i++) { float t = i / (float)n; if (Blocked(x0 + (x1 - x0) * t - 2, y0 + (y1 - y0) * t - 2, 4, 4)) return false; }
            return true;
        }

        // ---------------------------------------------------------------- AABB movement
        public bool MoveX(ref Box b, float dx, float stepUp = 0)
        {
            float rem = dx;
            while (rem != 0)
            {
                float s = Mathf.Abs(rem) > 6 ? 6 * Mathf.Sign(rem) : rem;
                if (!Blocked(b.x + s, b.y, b.w, b.h)) { b.x += s; rem -= s; continue; }
                bool stepped = false;
                for (int lift = 1; lift <= stepUp; lift++)
                    if (!Blocked(b.x + s, b.y - lift, b.w, b.h)) { b.y -= lift; b.x += s; rem -= s; stepped = true; break; }
                if (stepped) continue;
                // land flush against the wall
                float dir = Mathf.Sign(s);
                b.x = dir > 0 ? NearestWall(b, 1) : NearestWall(b, -1);
                return true;
            }
            return false;
        }
        float NearestWall(Box b, int dir)
        {
            for (int n = 0; n < 7; n++) { if (Blocked(b.x + dir, b.y, b.w, b.h)) break; b.x += dir; }
            float snapped = dir > 0 ? Mathf.Round((b.x + b.w) / U.T) * U.T - b.w : Mathf.Round(b.x / U.T) * U.T;
            return Mathf.Abs(snapped - b.x) <= 1.01f && !Blocked(snapped, b.y, b.w, b.h) ? snapped : b.x;
        }

        /// 1 = floor, -1 = ceiling, 0 = nothing hit.
        public int MoveY(ref Box b, float dy, bool drop = false, int corner = 0)
        {
            float rem = dy;
            while (rem != 0)
            {
                float s = Mathf.Abs(rem) > 6 ? 6 * Mathf.Sign(rem) : rem;
                if (s > 0 && !drop)
                {
                    var land = OnewayLanding(b.x, b.w, b.y + b.h, b.y + b.h + s);
                    if (land != null) { b.y = land.Value - b.h; return 1; }
                }
                if (!Blocked(b.x, b.y + s, b.w, b.h)) { b.y += s; rem -= s; continue; }
                if (s < 0 && corner > 0)
                {
                    bool ok = false;
                    for (int off = 1; off <= corner && !ok; off++) foreach (int d in new[] { 1, -1 })
                        if (!Blocked(b.x + off * d, b.y + s, b.w, b.h) && !Blocked(b.x + off * d, b.y, b.w, b.h)) { b.x += off * d; ok = true; break; }
                    if (ok) continue;
                }
                int dir = s > 0 ? 1 : -1;
                for (int n = 0; n < 7; n++) { if (Blocked(b.x, b.y + dir, b.w, b.h)) break; b.y += dir; }
                float snap = dir > 0 ? Mathf.Round((b.y + b.h) / U.T) * U.T - b.h : Mathf.Round(b.y / U.T) * U.T;
                if (Mathf.Abs(snap - b.y) <= 1.01f && !Blocked(b.x, snap, b.w, b.h)) b.y = snap;
                return dir;
            }
            return 0;
        }

        public bool SnapSlope(ref Box b, float reach)
        {
            var s = SlopeSurface(b.x + b.w / 2, b.y + b.h - 18, b.y + b.h + reach);
            if (s == null || Blocked(b.x, s.Value - b.h, b.w, b.h)) return false;
            b.y = s.Value - b.h; return true;
        }
    }
}
