import re
p='Room.cs'; s=open(p).read()
def r(a,b,n=1):
    global s
    assert s.count(a)>=1,a; s=s.replace(a,b) if n==0 else s.replace(a,b,n)
r("public class Marker { public char ch; public int tx, ty; public string kind; public string[] args; }",
"public class Marker { public char ch; public int tx, ty; public string kind; public string[] args = new string[0]; public J j = J.Empty; public string Key(string room) => $\"{room}:{ch}{tx},{ty}\"; }")
r("public float zoom = 1f;","public float zoom = 1f; public bool dark, sky, open;")
r("""                    case "music": music = p[1]; break;""","""                    case "music": music = p[1]; break; case "dark": dark = true; break; case "sky": sky = true; break; case "open": open = true; break;""")
a=s.index("            h = rows.Count;"); b=s.index("        // ---------------------------------------------------------------- tiles")
s=s[:a]+'''            h = rows.Count; foreach (var r in rows) w = Mathf.Max(w, r.Length);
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
            foreach (var m in markers) if (!m.j.Has("under")) foreach (char liq in "~!") { int n = 0; foreach (var d in Four) if (In(m.tx + d.x, m.ty + d.y) && g[m.tx + d.x, m.ty + d.y] == liq) n++; if (n >= 3) g[m.tx, m.ty] = liq; }
            FindDoors(links);
        }
        public bool hasSpawn; const string Tiles = "#=/\\\\^~!BGCMHOWI*"; public static readonly Vector2Int[] Four = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down }; public bool In(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;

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

'''+s[b:]
r('''            if (look == "sky") return g[Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)];
            return IsDoor(g[Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)]) ? ' ' : '#';''',
'''            char c = g[Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)]; if (IsDoor(c)) return ' ';
            return (open || sky && y < 0) && !Solid(c) ? ' ' : '#';''')
r("public static bool Solid(char c) => c == '#' || c == 'B';","""public static bool Solid(char c) => c is '#' or 'B' or 'G' or 'C' or 'M' or 'I';
        public char AtPx(float x, float y) => At(Fl(x), Fl(y)); public static bool Liquid(char c) => c is '~' or '!';""")
r("for (int ty = y0; ty <= y1; ty++) for (int tx = x0; tx <= x1; tx++) if (Solid(At(tx, ty))) return true;",
  "for (int ty = y0; ty <= y1; ty++) for (int tx = x0; tx <= x1; tx++) { char c = At(tx, ty); if (Solid(c) || c == 'H' && y < ty * U.T + 16) return true; }")
r("        public float GroundBelow(","""        public bool Has(Box b, char ch) => Has(b, ch, out _);
        /// Every connected cell of the same kind, starting here.
        public List<Vector2Int> Flood(Vector2Int at)
        {
            char ch = In(at.x, at.y) ? g[at.x, at.y] : ' '; var l = new List<Vector2Int>(); if (ch == ' ') return l; var seen = new HashSet<Vector2Int> { at }; var q = new Queue<Vector2Int>(); q.Enqueue(at);
            while (q.Count > 0) { var p = q.Dequeue(); l.Add(p); foreach (var d in Four) { var n = p + d; if (In(n.x, n.y) && g[n.x, n.y] == ch && seen.Add(n)) q.Enqueue(n); } } return l;
        }

        public float GroundBelow(""")
open(p,'w').write(s)
