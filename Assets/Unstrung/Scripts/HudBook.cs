using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// The bag (Bead, Knots, Journal, Threadscripts) and the world map.
    public partial class Hud
    {
        int bagTab; bool bagBench; readonly int[] bagSel = new int[5]; string bagNote = ""; static readonly string[] Tabs = { "Bead", "Knots", "The Tale", "Journal", "Threadscripts" }; static readonly string[] Powers = { "dash", "stitch", "sap", "shard", "glide", "magnet", "shell", "pound", "comet", "dbljump", "shrink", "hook", "unravel", "howl", "lantern" };
        public void Bag(int tab, bool bench)
        {
            if (card != "bag") g.snd.Play("menuOpen"); bagTab = tab; bagBench = bench; var p = Panel("bag", "", "panel book"); var tabs = E(p, "tabs"); L(tabs, "tab-key", Keys("{power}")); for (int i = 0; i < 5; i++) { int k = i; var t = L(tabs, i == tab ? "tab tab-on sc" : "tab sc", Tabs[i]); t.pickingMode = PickingMode.Position; t.RegisterCallback<PointerDownEvent>(_ => Bag(k, bench)); } L(tabs, "tab-key", Keys("{dash}")); var body = E(p, "book-body"); switch (tab) { case 0: BeadPage(body); break; case 1: KnotPage(body); break; case 2: TalePage(body); break; case 3: JournalPage(body); break; default: ScriptPage(body); break; }
        }
        VisualElement Cell(VisualElement p, string icon, bool have, string cls = "") { var c = Pic(p, "cell " + cls, have ? "ui/slotfull" : "ui/slot"); if (icon != null) { var i = Pic(c, "cell-pic", icon); if (!have) i.style.unityBackgroundImageTintColor = new Color(.1f, .08f, .18f, .55f); } return c; }

        void BeadPage(VisualElement body)
        {
            var s = g.save; var left = E(body, "page-left"); var face = E(left, "hero"); Pic(face, "hero-curl", "bead/curl"); Pic(face, "hero-ball", "bead/wound"); for (int i = 0; i < 2; i++) Pic(face, i == 0 ? "hero-eye hero-eye1" : "hero-eye hero-eye2", "bead/eye");
            var gb = E(left, "greats"); foreach (var a in new[] { "kilns", "mirror", "bellfry", "archive", "warrens", "frost" }) { var q = Pic(gb, "great", "item/greatbead"); if (!s.items.Has("greatBead_" + a)) q.style.unityBackgroundImageTintColor = new Color(.18f, .14f, .3f, .8f); }
            foreach (var (k, v) in new[] { ("Coats", $"{s.hp} of {s.maxHp}"), ("Spin", $"{Mathf.FloorToInt(s.spin)} of {s.maxSpin}"), ("Yarn", $"{Mathf.CeilToInt(g.bead.Yarn)} of {Mathf.RoundToInt(g.bead.MaxYarn)}"), ("Gilded Rings", $"{s.rings} of 6"), ("Bearings", $"{s.bearings} of 3"), ("Glass Marbles", $"{s.marbles} of 11"), ("Polish", $"{s.polish} of 4"), ("Pale Tin", s.items["ore"].ToString()), ("Beadlings", $"{s.beadlings} of {Beadling.Total}"), ("Time", Clock(s.time)), ("Rewoven", s.Percent() + "%") }) { var r = E(left, "stat"); L(r, "stat-k", k); L(r, "stat-v", v); }
            var right = E(body, "page-right"); L(right, "page-head sc", "Powers"); var grid = E(right, "grid grid7"); var name = L(right, "info-name sc"); var desc = L(right, "info-desc"); desc.style.fontSize = 22; var items = new List<Item>(); foreach (var id in Powers) { if (id == "lantern") continue; bool have = s.Can(id), up = have && s.Can(id + "Up"); string icon = "item/" + id + (up ? "Up" : ""); var c = Cell(grid, have && Art.Has(icon) ? icon : null, have); string i2 = id; items.Add(new Item { el = c, onSel = () => { name.text = !have ? "Not yet found" : up ? Items.AbilityName(i2) + ", " + Items.AbilityName(i2 + "Up") : Items.AbilityName(i2); desc.text = have ? up ? Items.AbilityDesc(i2) + "\n" + Items.AbilityDesc(i2 + "Up") : Items.AbilityDesc(i2) : "Something out there still has this."; bagSel[0] = sel; } }); }
            var carried = DB.Items["keys"].Map.Keys.Where(k => s.Holds(k)).ToList(); L(right, "page-head sc", "Carried"); var row = E(right, "grid grid7"); foreach (var k in carried) { var c = Cell(row, "item/key", true); string k2 = k; items.Add(new Item { el = c, onSel = () => { name.text = Items.KeyName(k2); desc.text = Items.KeyDesc(k2); bagSel[0] = sel; } }); } if (s.Can("lantern")) { var c = Cell(row, "item/lantern", true); items.Add(new Item { el = c, onSel = () => { name.text = Items.AbilityName("lantern"); desc.text = Items.AbilityDesc("lantern"); bagSel[0] = sel; } }); } else if (carried.Count == 0) L(row, "info-desc", "Nothing but lint."); name.BringToFront(); desc.BringToFront(); Wire(Close, items, bagSel[0], 7);
        }

        int Used => g.save.worn.Sum(k => DB.Knots.TryGetValue(k, out var j) ? j.I("cost") : 0);
        void KnotPage(VisualElement body)
        {
            var s = g.save; int used = Used; var left = E(body, "page-wide"); L(left, "page-head sc", bagBench ? "Tie Knots into your thread" : "Knots"); var str = E(left, "string"); for (int i = 0; i < s.notches; i++) Pic(str, i < used ? "bit" : "bit bit-free", "thread/red"); L(str, "string-n", $"{used} of {s.notches} lengths used"); var grid = E(left, "grid grid9"); var side = E(body, "page-side"); var pic = Pic(side, "shop-pic", null); var name = L(side, "shop-name sc"); var cost = L(side, "shop-cost"); var desc = L(side, "shop-desc"); var note = L(side, "shop-note", bagNote); bagNote = ""; var items = new List<Item>();
            foreach (var kv in DB.Knots) { string id = kv.Key; var k = kv.Value; bool own = s.knots.Contains(id), on = s.worn.Contains(id); string icon = Art.Has("knot/" + id) ? "knot/" + id : "item/knot"; var c = Cell(grid, own ? icon : null, own, on ? "cell-tied" : ""); items.Add(new Item { el = c, onSel = () => { Show(pic, own); pic.style.backgroundImage = Art.Tex(icon); name.text = own ? k.S("name") : "Not yet found"; int n = k.I("cost"); cost.text = own ? (on ? "Tied.  " : "") + $"Takes {n} {(n == 1 ? "length" : "lengths")} of string" : ""; desc.text = own ? k.S("desc") : ""; bagSel[1] = sel; }, act = () => { if (!own) { g.snd.Play("deny"); return; } if (!bagBench) { g.snd.Play("deny"); note.text = Keys("Rest at a Spindle, then press {bag} to restring your Knots."); return; } if (on) { s.worn.Remove(id); g.snd.Play("menuClose"); } else if (used + k.I("cost") <= s.notches) { s.worn.Add(id); g.snd.Play("confirm"); } else { g.snd.Play("deny"); note.text = "Not enough string on your thread."; return; } g.Refresh(); s.hp = s.maxHp; s.Write(); KnotAgain(); } }); } Wire(Close, items, bagSel[1], 9);
        }
        void KnotAgain() => Bag(1, bagBench);

        /// A long list down the left page; what is picked is written up on the right.
        void Pages(VisualElement body, string head, int tab, List<(string name, bool known)> rows, Action<int, VisualElement> write)
        {
            const int Rows = 16; var left = E(body, "page-left"); L(left, "page-head sc", head); var list = E(left, "list"); var right = E(body, "page-right"); var labels = new List<Label>(); for (int i = 0; i < Mathf.Min(Rows, rows.Count); i++) labels.Add(L(list, "line")); int at = Mathf.Clamp(bagSel[tab], 0, rows.Count - 1); void Fill() { int top = Mathf.Clamp(at - Rows / 2, 0, Mathf.Max(0, rows.Count - Rows)); for (int i = 0; i < labels.Count; i++) { var r = rows[top + i]; labels[i].text = r.known ? r.name : ". . ."; labels[i].EnableInClassList("line-on", top + i == at); labels[i].EnableInClassList("line-off", !r.known); } bagSel[tab] = at; right.Clear(); write(at, right); }
            for (int i = 0; i < labels.Count; i++) { int k = i; labels[i].pickingMode = PickingMode.Position; labels[i].RegisterCallback<PointerDownEvent>(_ => { at = Mathf.Clamp(at - Rows / 2, 0, Mathf.Max(0, rows.Count - Rows)) + k; g.snd.Play("tick"); Fill(); }); } list.pickingMode = PickingMode.Position; list.RegisterCallback<WheelEvent>(e => { at = Mathf.Clamp(at + (e.delta.y > 0 ? 1 : -1), 0, rows.Count - 1); Fill(); }); Wire(Close, new List<Item>()); steer = (x, y) => { at = Mathf.Clamp(at + y + x * 10, 0, rows.Count - 1); g.snd.Play("tick"); Fill(); }; Fill();
        }
        void JournalPage(VisualElement body)
        {
            var s = g.save; var foes = DB.Foes.Values.Where(f => f.area != "boss").ToList(); var bosses = DB.Bosses.Values.ToList(); var rows = foes.Select(f => (f.name, s.kills.Has(f.id))).Concat(bosses.Select(b => (b.S("name"), s.Has("boss_" + b.S("id"))))).ToList();
            Pages(body, $"Recorded {foes.Count(f => s.kills.Has(f.id))} of {foes.Count}", 3, rows, (i, p) =>
            {
                if (!rows[i].Item2) { L(p, "info-empty", "Not met yet."); return; } var frame = E(p, "portrait"); if (i < foes.Count) { var f = foes[i]; frame.Add(new RigView("foe/" + f.id, 1)); L(p, "info-name sc", f.name); int k = s.kills[f.id]; L(p, "info-gold", $"{DB.AreaName(f.area)}     Beaten {k}{(k >= f.kills ? "" : " of " + f.kills)}"); L(p, "info-desc", k >= f.kills ? f.journal : $"Beat {f.kills - k} more to learn its nature."); }
                else { var b = bosses[i - foes.Count]; string id = b.S("id"); if (Art.Has("face/" + id)) Pic(frame, "portrait-pic", "face/" + id); else frame.Add(new RigView("boss/" + id, 1)); L(p, "info-name sc", b.S("name")); L(p, "info-gold", b.S("epithet")); L(p, "info-desc", s.echoes.Has(id) ? "Its Echo has been bested." : "Its Echo still waits in the Hall."); }
            });
        }
        void ScriptPage(VisualElement body)
        {
            var s = g.save; var all = DB.Lore.Values.ToList(); Pages(body, $"Read {all.Count(l => s.lore.Has(l.S("id")))} of {all.Count}", 4, all.Select(l => (l.S("title"), s.lore.Has(l.S("id")))).ToList(), (i, p) => { var l = all[i]; if (!s.lore.Has(l.S("id"))) { L(p, "info-empty", "Find Threadscript tablets to read the history of the Strand."); return; } L(p, "info-name sc", l.S("title")); Pic(p, "flourish", "ui/flourish"); foreach (var t in l.Strings("pages")) L(p, "script", t); });
        }

        // ================================================================= the map
        const int Px = 5; static readonly Dictionary<string, Texture2D> thumbs = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, string> inks = new Dictionary<string, string> { { "fray", "#8a6fc4" }, { "hollows", "#5fb39a" }, { "town", "#e0a04c" }, { "gardens", "#7cc46a" }, { "catacombs", "#d6a878" }, { "hushwood", "#5b8f63" }, { "bastion", "#b9826a" }, { "cistern", "#4c97b8" }, { "kilns", "#e0673e" }, { "mirror", "#a9c9e8" }, { "bellfry", "#d8b45c" }, { "archive", "#a77cc8" }, { "warrens", "#c98f4a" }, { "frost", "#9cd2ea" }, { "loom", "#d65a78" }, { "cradle", "#e8e2c6" }, { "unwoven", "#7d7a9c" }, { "dunes", "#b8a6b4" }, { "echoes", "#e9c65c" } };
        /// A room as a little inked cut-out, in its kingdom's colour.
        Texture2D Thumb(string id, string area)
        {
            if (thumbs.TryGetValue(id, out var t) && t) return t; var r = g.Plan(id); int W = r.w * Px, H = r.h * Px; var c = Palette.Css(inks.TryGetValue(area, out var k) ? k : "#8a6fc4"); Color32 air = Color.Lerp(c, Palette.Ink, .45f), hi = Color.Lerp(c, Palette.Ink, .3f), rim = Color.Lerp(c, Color.white, .3f), wet = Color.Lerp(new Color(.2f, .45f, .75f), c, .2f), none = new Color32(0, 0, 0, 0); var px = new Color32[W * H]; bool S(int x, int y) { if (!r.In(x, y)) return true; char q = r.g[x, y]; return Room.Solid(q) || q is '*' or '/' or '\\'; }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int tx = x / Px, ty = y / Px; Color32 o = none; if (!S(tx, ty)) { char q = r.g[tx, ty]; bool edge = x % Px == 0 && S(tx - 1, ty) || x % Px == Px - 1 && S(tx + 1, ty) || y % Px == 0 && S(tx, ty - 1) || y % Px == Px - 1 && S(tx, ty + 1); o = edge ? rim : Room.Liquid(q) ? wet : q == '=' && y % Px == 0 ? rim : ty < r.h / 2 ? hi : air; } px[(H - 1 - y) * W + x] = o; }
            t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(false, true); return thumbs[id] = t;
        }
        VisualElement mapSheet, mapView; Vector2 mapAt; float mapZ = 7; readonly List<(VisualElement e, Vector2 at)> mapPins = new List<(VisualElement, Vector2)>();
        VisualElement mapCross; Label mapNote; float mapPulse; readonly List<VisualElement> mapGoals = new List<VisualElement>();
        /// Everything Bead has seen, how it hangs together, which ways are still untried, and where the tale goes next.
        public void Map()
        {
            g.snd.Play("menuOpen"); var p = Panel("map", "", "panel map-panel"); mapView = E(p, "map-view"); mapSheet = E(mapView, "map-sheet"); mapPins.Clear(); mapGoals.Clear(); var s = g.save; var bounds = new Dictionary<string, Rect>(); var got = new Dictionary<string, (int seen, int all)>(); mapSheet.generateVisualContent += Threads; bool keen = g.stats["compass"]; foreach (var m in DB.Map.Values)
            {
                if (!g.HasRoom(m.id)) continue; bool seen = s.seen.Contains(m.id); got.TryGetValue(m.area, out var n); got[m.area] = (n.seen + (seen ? 1 : 0), n.all + 1); if (!seen && !s.maps.Has(m.area)) continue; var e = E(mapSheet, "map-room"); e.style.left = m.box.x * Px; e.style.top = m.box.y * Px; e.style.width = m.box.width * Px; e.style.height = m.box.height * Px; e.style.backgroundImage = Thumb(m.id, m.area); e.style.opacity = seen ? 1 : .32f; bounds[m.area] = bounds.TryGetValue(m.area, out var b) ? Rect.MinMaxRect(Mathf.Min(b.xMin, m.box.xMin), Mathf.Min(b.yMin, m.box.yMin), Mathf.Max(b.xMax, m.box.xMax), Mathf.Max(b.yMax, m.box.yMax)) : m.box;
                if (!seen) continue; foreach (var k in g.Plan(m.id).markers) { string icon = k.kind switch { "spindle" => "map/spindle", "ferry" => "map/ferry", "boss" or "gnarlknot" when Dev.On || s.Has("boss_" + (k.kind == "boss" ? k.j.S("id") : "gnarlknot")) => "map/boss", "npc" when k.j.S("id") is "bobbin" or "gossamer" or "tinsmith" => "map/shop", _ => null }; if (icon != null) Pin(icon, m.box.position + new Vector2(k.tx + .5f, k.ty)); }
                foreach (var d in g.Plan(m.id).doors.Values) if (d.room != null && g.HasRoom(d.room) && !s.seen.Contains(d.room)) Pin("map/loose", m.box.position + new Vector2(d.x0 + d.x1 + 1, d.y0 + d.y1 + 1) / 2, "map-loose");
                if (keen) foreach (var l in Lost(m.id)) Pin("map/note", m.box.position + l, "map-lost");
            }
            foreach (var kv in bounds) { var l = E(mapView, "map-tag"); L(l, "map-label sc shadow", DB.AreaName(kv.Key)); var n = got[kv.Key]; L(l, "map-count shadow", n.seen >= n.all ? "all walked" : $"{n.seen} of {n.all} rooms"); mapPins.Add((l, new Vector2(kv.Value.center.x, kv.Value.yMin - 5))); }
            if (s.tangleRoom != "" && DB.Map.TryGetValue(s.tangleRoom, out var tg)) Pin("map/tangle", tg.box.position + new Vector2(s.tangleX, s.tangleY) / 32); foreach (var v in s.pins) Pin("map/note", v); foreach (var r in Quest.Rooms(g)) if (DB.Map.TryGetValue(r, out var goal)) { Pin("map/goal", goal.box.center, "map-goal"); mapGoals.Add(mapPins[mapPins.Count - 1].Item1); }
            if (DB.Map.TryGetValue(g.room.id, out var here)) { var at = here.box.position + new Vector2(g.bead.cx, g.bead.cy) / 32; Pin("map/bead", at, "map-me"); mapAt = at; }
            mapCross = E(mapView, "map-cross"); var head = E(p, "map-head"); L(head, "map-title sc shadow", DB.AreaName(g.room.look)); var aimed = Quest.Now(s); L(head, "map-aim shadow", aimed.title + ".  " + aimed.line);
            var key = E(p, "map-key"); foreach (var (i, t) in new[] { ("map/bead", "You"), ("map/goal", "The tale"), ("map/loose", "Untried way"), ("map/spindle", "Spindle"), ("map/ferry", "Moth ferry"), ("map/shop", "Shop"), ("map/boss", Dev.On ? "Boss" : "Keeper beaten"), ("map/tangle", "Your tangle"), ("map/note", "Your pin") }) { var r = E(key, "map-row"); Pic(r, "map-row-pic", i); L(r, "map-row-text", t); }
            mapNote = L(p, "map-foot shadow", (s.maps.Has(DB.AreaOf(g.room.id)) ? "" : "No map of this place yet, only where you have been.      ") + Keys("{move} look around     {jump} / {hit} nearer, further     {focus} pin     {dash} next goal     {map} close")); Wire(Close, new List<Item>()); LayMap(); if (Dev.On) DevMap();
        }
        /// What the Homesick Thread can feel: small lost things in rooms already walked.
        IEnumerable<Vector2> Lost(string id) { foreach (var k in g.Plan(id).markers) if (k.kind == "beadling" && !g.save.Has("beadling_" + k.Key(id)) || k.kind == "item" && !g.save.Has("got_" + k.Key(id))) yield return new Vector2(k.tx + .5f, k.ty); }
        int goalAt; void MapKeys(int tab)
        {
            if (card != "map" || openT < .15f) return; if (tab > 0) { var r = Quest.Rooms(g); if (r.Count > 0 && DB.Map.TryGetValue(r[goalAt++ % r.Count], out var m)) { mapAt = m.box.center; g.snd.Play("tick"); } }
            if (Dev.On) { if (GameInput.Take(GameInput.B.Focus)) DevGo(mapAt); return; }
            if (GameInput.Take(GameInput.B.Focus)) { var near = g.save.pins.FindIndex(v => Vector2.Distance(v, mapAt) * mapZ < 34); if (near >= 0) { var v = g.save.pins[near]; g.save.pins.RemoveAt(near); int i = mapPins.FindIndex(q => q.Item2 == v); if (i >= 0) { mapPins[i].Item1.RemoveFromHierarchy(); mapPins.RemoveAt(i); } g.snd.Play("menuClose"); } else if (g.save.pins.Count < 40) { g.save.pins.Add(mapAt); Pin("map/note", mapAt); g.snd.Play("clink"); } g.save.Write(); }
        }
        void Pin(string icon, Vector2 at, string cls = "") => mapPins.Add((Pic(mapView, "map-pin " + cls, icon), at));
        void Threads(MeshGenerationContext m)
        {
            var p = m.painter2D; p.strokeColor = Palette.Red; p.lineCap = LineCap.Round; p.lineWidth = Mathf.Clamp(14 / mapZ, 2, 9); foreach (var id in g.save.seen) { if (!DB.Map.TryGetValue(id, out var a) || !g.HasRoom(id)) continue; foreach (var d in g.Plan(id).doors.Values) { if (d.room == null || string.CompareOrdinal(id, d.room) > 0 && g.save.seen.Contains(d.room) || !DB.Map.TryGetValue(d.room, out var b) || !g.save.seen.Contains(d.room) || !g.Plan(d.room).doors.TryGetValue(d.to, out var e)) continue; Vector2 A = (a.box.position + new Vector2(d.x0 + d.x1 + 1, d.y0 + d.y1 + 1) / 2) * Px, B = (b.box.position + new Vector2(e.x0 + e.x1 + 1, e.y0 + e.y1 + 1) / 2) * Px; if (Vector2.Distance(A, B) < 8) continue; p.BeginPath(); p.MoveTo(A); p.QuadraticCurveTo((A + B) / 2 + new Vector2(0, Vector2.Distance(A, B) * .12f), B); p.Stroke(); } }
        }
        void Pan(float dt) { mapPulse += dt; foreach (var q in mapGoals) q.style.scale = new Scale(Vector3.one * (1 + Mathf.Sin(mapPulse * 4) * .12f)); float sp = 1000 / mapZ * dt; mapAt += new Vector2(GameInput.X, GameInput.Y) * sp; if (openT > .2f) { if (GameInput.Held(GameInput.B.Jump)) mapZ = Mathf.Min(20, mapZ * (1 + dt * 1.8f)); if (GameInput.Held(GameInput.B.Attack)) mapZ = Mathf.Max(1.6f, mapZ / (1 + dt * 1.8f)); } LayMap(); }
        /// Zoom is panel pixels per tile.
        void LayMap() { const float W = 1720, H = 940; float k = mapZ / Px; mapSheet.style.scale = new Scale(new Vector3(k, k, 1)); mapSheet.style.left = W / 2 - mapAt.x * mapZ; mapSheet.style.top = H / 2 - mapAt.y * mapZ; foreach (var (e, at) in mapPins) { e.style.left = W / 2 + (at.x - mapAt.x) * mapZ; e.style.top = H / 2 + (at.y - mapAt.y) * mapZ; } }
    }
}
