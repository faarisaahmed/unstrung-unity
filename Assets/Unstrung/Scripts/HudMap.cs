using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// The map: a piece of linen Bead carries. Each kingdom is sewn on in felt as it is walked; rooms on a bought map that nobody has walked yet are only marked out in dashes.
    /// The pictures are drawn by ArtSource/art-46-map.js. Everything is measured in tiles; mapZ is panel pixels per tile.
    public partial class Hud
    {
        const int Px = 5; const float MapW = 1720, MapH = 744, MinZ = .56f, MaxZ = 13, Far = 2.1f;
        static readonly Dictionary<string, Color> dyes = new Dictionary<string, string> { { "fray", "#7d5cc2" }, { "hollows", "#2f9a80" }, { "town", "#d98a2b" }, { "gardens", "#5aa544" }, { "catacombs", "#b5794a" }, { "hushwood", "#3f7d55" }, { "bastion", "#a85f4c" }, { "cistern", "#2f7fa8" }, { "kilns", "#cf4f2a" }, { "mirror", "#6d97cf" }, { "bellfry", "#c79a2c" }, { "archive", "#9155b8" }, { "warrens", "#b0722c" }, { "frost", "#5fa9cf" }, { "loom", "#c23a62" }, { "cradle", "#a99f74" }, { "unwoven", "#5d5a86" }, { "dunes", "#a07f92" }, { "echoes", "#cfa62f" } }.ToDictionary(k => k.Key, k => Palette.Css(k.Value));
        static Dictionary<string, (Vector2 name, Vector2 mid)> mapTags;
        class MapPin { public VisualElement e; public Vector2 at, push; public float size; public int rank; public bool near; }
        class MapArt { public VisualElement e; public string art; public Rect at; }
        class MapLink { public string a, b; public Vector2 A, B; }
        VisualElement mapSheet, mapView, mapThreads, mapNames, mapFar, mapNow; Label mapNote, mapTitle, mapRoom; VisualElement mapSign; Vector2 mapAt; float mapZ = 5, mapPulse, pushedAt; Rect mapAll; string mapOver;
        readonly List<MapPin> mapPins = new List<MapPin>(); readonly List<MapLink> mapLinks = new List<MapLink>(); readonly List<(VisualElement e, float at)> mapNew = new List<(VisualElement, float)>(); static readonly HashSet<string> sewn = new HashSet<string>(); static Save sewnBy; readonly List<MapArt> mapArt = new List<MapArt>();

        static Rect Join(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        /// A picture on the cloth, `m` tiles bigger than its room all round.
        VisualElement Patch(VisualElement layer, string art, Rect b, float m) { var e = E(layer, "map-room"); mapArt.Add(new MapArt { e = e, art = art, at = new Rect(b.x - m, b.y - m, b.width + 2 * m, b.height + 2 * m) }); e.style.left = (b.x - m) * Px; e.style.top = (b.y - m) * Px; e.style.width = (b.width + 2 * m) * Px; e.style.height = (b.height + 2 * m) * Px; return e; }
        /// Pictures are only fetched once they come into sight: what is in the middle first, and never enough in one frame to be felt.
        void Fetch(float most)
        {
            var see = new Vector2(MapW, MapH) / mapZ; var view = new Rect(mapAt - see / 2, see); float t0 = Time.realtimeSinceStartup;
            for (int i = mapArt.Count - 1; i >= 0; i--) { var a = mapArt[i]; if (!view.Overlaps(a.at)) continue; a.e.style.backgroundImage = Art.Tex(a.art); mapArt.RemoveAt(i); if (Time.realtimeSinceStartup - t0 > most) return; }
        }
        static Vector2 DoorAt(Rect box, Door d) => box.position + new Vector2(d.x0 + d.x1 + 1, d.y0 + d.y1 + 1) / 2;

        public void Map()
        {
            if (mapTags == null) { mapTags = new Dictionary<string, (Vector2, Vector2)>(); foreach (var l in Resources.Load<TextAsset>("Data/maptags").text.Split('\n')) { var q = l.Split(' '); if (q.Length == 5) mapTags[q[0]] = (new Vector2(int.Parse(q[1]), int.Parse(q[2])), new Vector2(int.Parse(q[3]), int.Parse(q[4]))); } }
            g.snd.Play("menuOpen"); var s = g.save; var p = Panel("map", "", "panel map-panel"); mapPins.Clear(); mapLinks.Clear(); mapNew.Clear(); mapArt.Clear(); mapOver = null; pushedAt = 0; mapPulse = 0; bool first = sewnBy != s; if (first) { sewn.Clear(); sewnBy = s; }
            mapView = Pic(p, "map-view", "map/linen"); mapSheet = E(mapView, "map-sheet"); var shade = E(mapSheet, "map-layer"); var felt = E(mapSheet, "map-layer"); mapNow = E(mapSheet, "map-layer"); var cut = E(mapSheet, "map-layer"); mapThreads = E(mapSheet, "map-layer"); mapThreads.generateVisualContent += Threads; mapNames = E(mapSheet, "map-layer"); mapFar = E(mapView, "fill");
            var got = new Dictionary<string, (int seen, int all)>(); var bounds = new Dictionary<string, Rect>(); bool keen = g.stats["compass"]; string here = g.room.id;
            foreach (var m in DB.Map.Values)
            {
                if (!g.HasRoom(m.id)) continue; bool seen = s.seen.Contains(m.id); got.TryGetValue(m.area, out var n); got[m.area] = (n.seen + (seen ? 1 : 0), n.all + 1); if (!seen && !s.maps.Has(m.area)) continue; bounds[m.area] = bounds.TryGetValue(m.area, out var b) ? Join(b, m.box) : m.box;
                if (!seen) { Patch(cut, "map/p/" + m.id, m.box, 1); continue; }
                var sh = Patch(shade, "map/f/" + m.id, new Rect(m.box.x + .4f, m.box.y + 1.8f, m.box.width, m.box.height), 8.4f); sh.style.unityBackgroundImageTintColor = new Color(.09f, .04f, .12f, .5f); var f = Patch(felt, "map/f/" + m.id, m.box, 8); var r = Patch(cut, "map/r/" + m.id, m.box, 1);
                if (m.id == here) { var glow = Patch(mapNow, "map/f/" + m.id, m.box, 8); glow.style.unityBackgroundImageTintColor = Palette.Candle; }
                if (sewn.Add(m.id) && !first && mapNew.Count < 60) { float at = .25f + mapNew.Count / 3 * .13f; foreach (var e in new[] { sh, f, r }) { e.style.opacity = 0; mapNew.Add((e, at)); } }
                var plan = g.Plan(m.id); foreach (var k in plan.markers) { string icon = k.kind switch { "spindle" => "map/spindle", "ferry" => "map/ferry", "boss" or "gnarlknot" when Dev.On || s.Has("boss_" + (k.kind == "boss" ? k.j.S("id") : "gnarlknot")) => "map/boss", "npc" when k.j.S("id") is "bobbin" or "gossamer" or "tinsmith" => "map/shop", _ => null }; if (icon != null) Pin(icon, m.box.position + new Vector2(k.tx + .5f, k.ty), 50, icon is "map/spindle" ? 3 : 2, true); }
                foreach (var kv in plan.doors) { var d = kv.Value; if (d.room == null || !g.HasRoom(d.room)) continue; var A = DoorAt(m.box, d); if (!s.seen.Contains(d.room)) { Pin("map/loose", A, 42, 1, true); continue; } if (string.CompareOrdinal(m.id, d.room) > 0 || !DB.Map.TryGetValue(d.room, out var o) || !g.Plan(d.room).doors.TryGetValue(d.to, out var to)) continue; var B = DoorAt(o.box, to); if (Vector2.Distance(A, B) < 4) continue; mapLinks.Add(new MapLink { a = m.id, b = d.room, A = A, B = B }); if (Vector2.Distance(A, B) > 40) { Knob(A, B, o.area); Knob(B, A, m.area); } }
                if (keen) foreach (var l in Lost(m.id)) Pin("map/note", m.box.position + l, 36, 0, true);
            }
            foreach (var kv in bounds)
            {
                var n = got[kv.Key]; string count = n.seen >= n.all ? "all walked" : $"{n.seen} of {n.all} rooms"; var tag = mapTags.TryGetValue(kv.Key, out var where) ? where : (kv.Value.center, kv.Value.center);
                var l = E(mapNames, "map-name"); l.style.left = tag.Item1.x * Px; l.style.top = tag.Item1.y * Px; Pic(l, "map-name-sign", "map/em/" + kv.Key); var w = E(l, "map-name-words"); L(w, "map-name-text sc", DB.AreaName(kv.Key)); L(w, "map-name-count", count);
                var far = E(mapFar, "map-far"); Pic(far, "map-far-sign", "map/em/" + kv.Key); L(far, "map-far-text sc", DB.AreaName(kv.Key)); mapPins.Add(new MapPin { e = far, at = kv.Value.center, size = 0, rank = -1 });
            }
            foreach (var v in s.pins) Pin("map/note", v, 46, 2); foreach (var r in Quest.Rooms(g)) if (DB.Map.TryGetValue(r, out var goal)) Pin("map/goal", goal.box.center, 74, 4); if (s.tangleRoom != "" && DB.Map.TryGetValue(s.tangleRoom, out var tg)) Pin("map/tangle", tg.box.position + new Vector2(s.tangleX, s.tangleY) / 32, 56, 4);
            string area = DB.AreaOf(here); mapAll = new Rect(0, 0, 1, 1); bool any = false; foreach (var b in bounds.Values) { mapAll = any ? Join(mapAll, b) : b; any = true; }
            if (DB.Map.TryGetValue(here, out var h)) { var at = h.box.position + new Vector2(g.bead.cx, g.bead.cy) / 32; Pin("map/bead", at, 66, 5); Fit(bounds.TryGetValue(area, out var b) ? b : h.box, at); }
            Pic(mapView, "fill map-vig", "map/vig"); E(mapView, "map-cross");
            var head = E(p, "map-head"); mapSign = Pic(head, "map-head-sign", null); var left = E(head, "map-head-left"); mapTitle = L(left, "map-title sc shadow"); mapRoom = L(left, "map-room-name"); var right = E(head, "map-head-right"); var aimed = Quest.Now(s); L(right, "map-aim sc", aimed.title); L(right, "map-aim-line", aimed.line);
            var key = E(p, "map-key"); foreach (var (i, t) in new[] { ("map/bead", "You"), ("map/goal", "Where next"), ("map/loose", "Untried way"), ("map/spindle", "Spindle"), ("map/ferry", "Moth ferry"), ("map/shop", "Shop"), ("map/boss", Dev.On ? "Boss" : "Keeper beaten"), ("map/tangle", "Your tangle"), ("map/note", "Your pin") }) { var r = E(key, "map-row"); Pic(r, "map-row-pic", i); L(r, "map-row-text", t); }
            mapNote = L(p, "map-foot", Keys(MapHelp)); stale = () => mapNote.text = mapHelp = Keys(Dev.On ? DevHelp : MapHelp); Wire(Close, new List<Item>()); LayMap(); Fetch(1); MapMouse(); if (Dev.On) DevMap();
        }
        /// Open on the whole of this kingdom if it can be read that way, and otherwise as much of it round Bead as can.
        void Fit(Rect b, Vector2 at)
        {
            mapZ = Mathf.Clamp(Mathf.Min(MapW / (b.width + 50), MapH / (b.height + 44)), 3.4f, 6.5f); float Keep(float v, float lo, float hi, float half) => hi - lo <= half * 2 ? (lo + hi) / 2 : Mathf.Clamp(v, lo + half, hi - half); mapAt = new Vector2(Keep(at.x, b.xMin - 25, b.xMax + 25, MapW / 2 / mapZ), Keep(at.y, b.yMin - 22, b.yMax + 22, MapH / 2 / mapZ));
        }
        /// What the Homesick Thread can feel: small lost things in rooms already walked.
        IEnumerable<Vector2> Lost(string id) { foreach (var k in g.Plan(id).markers) if (k.kind == "beadling" && !g.save.Has("beadling_" + k.Key(id)) || k.kind == "item" && !g.save.Has("got_" + k.Key(id))) yield return new Vector2(k.tx + .5f, k.ty); }
        const string MapHelp = "{look} or drag to look around      {near} / {far} nearer, further      {pin} pin      {tabr} next goal      {shut} close"; int goalAt = -1; void MapKeys(int tab)
        {
            if (card != "map" || openT < .15f) return; if (tab != 0) { var r = Quest.Rooms(g); if (r.Count > 0) goalAt = goalAt < 0 ? 0 : (goalAt + tab + r.Count) % r.Count; if (r.Count > 0 && DB.Map.TryGetValue(r[goalAt], out var m)) { mapAt = m.box.center; mapZ = Mathf.Max(mapZ, 3); g.snd.Play("tick"); } }
            if (Dev.On) { if (GameInput.Take(GameInput.B.Pin)) DevGo(mapAt); return; }
            if (GameInput.Take(GameInput.B.Pin)) { var near = g.save.pins.FindIndex(v => Vector2.Distance(v, mapAt) * mapZ < 34); if (near >= 0) { var v = g.save.pins[near]; g.save.pins.RemoveAt(near); int i = mapPins.FindIndex(q => q.at == v && q.rank == 2); if (i >= 0) { mapPins[i].e.RemoveFromHierarchy(); mapPins.RemoveAt(i); } g.snd.Play("menuClose"); } else if (g.save.pins.Count < 40) { g.save.pins.Add(mapAt); Pin("map/note", mapAt, 46, 2); pushedAt = 0; g.snd.Play("clink"); } g.save.Write(); }
        }
        void Pin(string icon, Vector2 at, float size, int rank, bool near = false) { var e = Pic(mapFar, "map-pin", icon); mapPins.Add(new MapPin { e = e, at = at, size = size, rank = rank, near = near }); }
        /// A way that goes right across the cloth is not drawn there: each end is tied off with a button in the colour of where it leads.
        void Knob(Vector2 at, Vector2 to, string area) { var e = Pic(mapSheet, "map-knob", "map/knob"); var q = at + (to - at).normalized * 9; e.style.left = q.x * Px; e.style.top = q.y * Px; e.style.unityBackgroundImageTintColor = dyes.TryGetValue(area, out var c) ? Color.Lerp(c, Color.white, .25f) : Color.white; }
        void Threads(MeshGenerationContext m)
        {
            var p = m.painter2D; p.lineCap = LineCap.Round;
            foreach (var l in mapLinks)
            {
                float d = Vector2.Distance(l.A, l.B); var dir = (l.B - l.A) / d; var side = new Vector2(-dir.y, dir.x); if (d <= 40) { Sew(p, l.A, l.B, side * d * .1f, false); continue; }
                bool on = mapOver == l.a || mapOver == l.b; if (on) Sew(p, l.A, l.B, side * Mathf.Min(40, d * .1f), true); else { Sew(p, l.A, l.A + dir * 9, side * 1.6f, false); Sew(p, l.B, l.B - dir * 9, side * 1.6f, false); }
            }
        }
        /// Red thread, whole or in long running stitches.
        static void Sew(Painter2D p, Vector2 a, Vector2 b, Vector2 bow, bool stitches)
        {
            float d = Vector2.Distance(a, b); int n = stitches ? Mathf.Max(3, Mathf.RoundToInt(d / 5)) : 1; Vector2 At(float t) => (Vector2.Lerp(a, b, t) + bow * (4 * t * (1 - t))) * Px; foreach (var (c, w) in new[] { (Palette.Ink, 9f), (Palette.Red, 5f) }) { p.strokeColor = c; p.lineWidth = w; for (int i = 0; i < n; i++) { float u = i / (float)n, v = (i + (stitches ? .62f : 1)) / n; p.BeginPath(); p.MoveTo(At(u)); int q = stitches ? 2 : 10; for (int k = 1; k <= q; k++) p.LineTo(At(Mathf.Lerp(u, v, k / (float)q))); p.Stroke(); } }
        }
        void Pan(float dt)
        {
            float sp = 1000 / mapZ * dt; mapPulse += dt; mapAt += GameInput.Roam * sp; if (openT > .2f) { if (GameInput.Held(GameInput.B.Near)) mapZ *= 1 + dt * 1.8f; if (GameInput.Held(GameInput.B.Far)) { mapZ /= 1 + dt * 1.8f; Settle(dt * 3); } }
            for (int i = 0; i < mapNew.Count; i++) { var (e, at) = mapNew[i]; float k = Mathf.Clamp01((mapPulse - at) / .35f); if (k > 0 && mapPulse - dt <= at && i % 3 == 0) g.snd.Play("tick", .7f, 1.1f); e.style.opacity = k; e.style.scale = new Scale(Vector3.one * (1 + (1 - k) * .1f)); } LayMap(); Fetch(.004f);
        }
        /// Going far enough out brings the whole cloth into the middle.
        void Settle(float k) => mapAt = Vector2.Lerp(mapAt, mapAll.center, Mathf.Clamp01(k) * Mathf.InverseLerp(1.5f, MinZ, mapZ));
        Vector2 TileAt(Vector2 p) => mapAt + (p - new Vector2(MapW, MapH) / 2) / mapZ;
        void LayMap()
        {
            mapZ = Mathf.Clamp(mapZ, MinZ, MaxZ); mapAt = new Vector2(Mathf.Clamp(mapAt.x, mapAll.xMin - 30, mapAll.xMax + 30), Mathf.Clamp(mapAt.y, mapAll.yMin - 30, mapAll.yMax + 30)); var mid = new Vector2(MapW, MapH) / 2; float k = mapZ / Px; mapSheet.style.scale = new Scale(new Vector3(k, k, 1)); mapSheet.style.left = mid.x - mapAt.x * mapZ; mapSheet.style.top = mid.y - mapAt.y * mapZ;
            mapView.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left, Mathf.Repeat(mid.x - mapAt.x * mapZ, 512) - 512); mapView.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, Mathf.Repeat(mid.y - mapAt.y * mapZ, 512) - 512);
            float close = Mathf.InverseLerp(Far - .25f, Far + .25f, mapZ); mapNames.style.opacity = close; mapNow.style.opacity = .3f + .3f * Mathf.Sin(mapPulse * 3.2f); if (Mathf.Abs(mapZ / Mathf.Max(.01f, pushedAt) - 1) > .02f) Part();
            foreach (var q in mapPins) { var at = mid + (q.at - mapAt) * mapZ + q.push; q.e.style.left = at.x; q.e.style.top = at.y; if (q.rank < 0) q.e.style.opacity = 1 - close; else if (q.near) q.e.style.opacity = close; if (q.rank == 4) q.e.style.scale = new Scale(Vector3.one * (Grow(q) * (1 + Mathf.Sin(mapPulse * 4) * .1f))); }
            string over = null; foreach (var m in DB.Map.Values) if (m.box.Contains(mapAt) && g.HasRoom(m.id)) { over = m.id; if (g.save.seen.Contains(m.id)) break; } if (over == mapOver && mapOver != null) return;
            bool changed = over != mapOver; mapOver = over; string area = over != null ? DB.AreaOf(over) : DB.AreaOf(g.room.id); if (mapTitle == null || !changed && mapTitle.text != "") return; bool known = over != null && g.save.seen.Contains(over); if (over != null && !known && !g.save.maps.Has(area)) { over = null; area = DB.AreaOf(g.room.id); }
            mapTitle.text = DB.AreaName(area); mapSign.style.backgroundImage = Art.Tex("map/em/" + area); mapRoom.text = known ? g.Plan(over).name : over != null ? "Not walked yet" : g.save.maps.Has(area) ? g.room.name : "No map of this kingdom yet, only where you have been"; mapThreads.MarkDirtyRepaint();
        }
        float Grow(MapPin q) => Mathf.Clamp(mapZ / 4.6f, q.rank >= 4 ? .72f : .5f, 1);
        /// Pins that land on top of one another are nudged apart. The important ones hold still.
        void Part()
        {
            pushedAt = mapZ; if (mapZ < Far && !(mapView.resolvedStyle.width > 1)) pushedAt = 0; var l = mapPins.Where(q => q.rank >= 0 && !(q.near && mapZ < Far)).ToList(); foreach (var q in l) { q.push = Vector2.zero; float s = q.size * Grow(q); q.e.style.width = q.size; q.e.style.height = q.size; q.e.style.scale = new Scale(Vector3.one * (s / q.size)); }
            // a kingdom's name slides aside for Bead and for the goal
            foreach (var q in mapPins) { if (q.rank >= 0) continue; q.push = Vector2.zero; float half = q.e.resolvedStyle.width / 2; if (float.IsNaN(half) || half < 1 || mapZ > Far + .3f) continue; foreach (var o in l) { if (o.rank < 4) continue; var d = (o.at - q.at) * mapZ - q.push; float r = o.size * Grow(o) / 2; if (Mathf.Abs(d.y) < r + 12 && Mathf.Abs(d.x) < half + r) q.push.x += d.x > 0 ? d.x - half - r : d.x + half + r; } }
            for (int it = 0; it < 8; it++) for (int i = 0; i < l.Count; i++) for (int j = 0; j < i; j++) { var a = l[i]; var b = l[j]; float want = (a.size * Grow(a) + b.size * Grow(b)) * .4f; var d = (a.at - b.at) * mapZ + a.push - b.push; if (Mathf.Abs(d.x) > want || Mathf.Abs(d.y) > want) continue; float n = d.magnitude; if (n >= want) continue; var u = n < 1 ? new Vector2(1, 0) : d / n; u = new Vector2(u.x, u.y * .5f).normalized; float gap = want - n, w = a.rank == b.rank ? .5f : a.rank < b.rank ? 1 : 0; a.push = Vector2.ClampMagnitude(a.push + u * gap * w, 60); b.push = Vector2.ClampMagnitude(b.push - u * gap * (1 - w), 60); }
        }
        // ---- the mouse: drag to look around, wheel to come nearer
        Vector2 mapDown; bool mapHeld, mapMoved;
        void MapMouse()
        {
            mapHeld = false; mapView.pickingMode = PickingMode.Position; var v = mapView;
            v.RegisterCallback<PointerDownEvent>(e => { mapHeld = true; mapMoved = false; mapDown = e.localPosition; v.CapturePointer(e.pointerId); });
            v.RegisterCallback<PointerMoveEvent>(e => { Vector2 p = e.localPosition; if (!mapHeld) return; if ((p - mapDown).magnitude > 8) mapMoved = true; if (mapMoved) { mapAt -= (p - mapDown) / mapZ; mapDown = p; LayMap(); } });
            v.RegisterCallback<PointerUpEvent>(e => { if (v.HasPointerCapture(e.pointerId)) v.ReleasePointer(e.pointerId); bool click = mapHeld && !mapMoved; mapHeld = false; if (click && Dev.On) DevGo(TileAt(e.localPosition)); });
            v.RegisterCallback<WheelEvent>(e => { var under = TileAt(e.localMousePosition); mapZ = Mathf.Clamp(mapZ * (e.delta.y > 0 ? .88f : 1.14f), MinZ, MaxZ); mapAt += under - TileAt(e.localMousePosition); if (e.delta.y > 0) Settle(.4f); LayMap(); });
        }
    }
}
