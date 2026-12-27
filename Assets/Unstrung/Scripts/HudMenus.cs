using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// Something on a shop's shelf.
    public class Ware { public string key, name, desc, icon, give; public int price; public Func<Save, bool> cond; }
    public class ShopDef { public string title, keeper; public List<Ware> wares = new List<Ware>(); }

    public partial class Hud
    {
        class Item { public Func<string> text; public Action act; public Action<int> adjust; public VisualElement el; public Label label; public Action onSel; public Func<bool> on; } List<Item> menu; int sel, cols = 1; Action back; Action<int, int> steer; string card = ""; float openT; public bool Blocking => menu != null;
        void SetMenu(VisualElement host, Action onBack, params Item[] items) { foreach (var i in items) i.el = i.label = L(host, "item"); Wire(onBack, items); }
        void Wire(Action onBack, IList<Item> items, int start = 0, int columns = 1)
        {
            menu = new List<Item>(items); back = onBack; cols = columns; steer = null; sel = Mathf.Clamp(start, 0, Mathf.Max(0, menu.Count - 1)); openT = 0; GameInput.Eat();
            for (int i = 0; i < menu.Count; i++) { int k = i; var it = menu[i]; if (it.el == null) continue; it.el.pickingMode = PickingMode.Position; it.el.RegisterCallback<PointerMoveEvent>(e => { if (e.deltaPosition.sqrMagnitude > 0 && sel != k && menu != null && menu.Contains(it)) { sel = k; g.snd.Play("tick"); Paint(); } }); it.el.RegisterCallback<PointerDownEvent>(_ => { if (menu == null || !menu.Contains(it)) return; sel = k; if (it.adjust != null) it.adjust(1); else it.act?.Invoke(); }); } Paint();
        }
        static Item It(string t, Action a) => new Item { text = () => t, act = a };
        void Paint() { if (menu == null) return; for (int i = 0; i < menu.Count; i++) { var m = menu[i]; if (m.label != null && m.text != null) m.label.text = m.text(); m.el?.EnableInClassList(m.label == m.el ? "item-on" : "cell-on", i == sel); } if (sel < menu.Count) menu[sel].onSel?.Invoke(); }
        void Menus(float dt)
        {
            openT += dt; int y = (GameInput.Take(GameInput.B.Down) ? 1 : 0) - (GameInput.Take(GameInput.B.Up) ? 1 : 0), x = (GameInput.Take(GameInput.B.Right) ? 1 : 0) - (GameInput.Take(GameInput.B.Left) ? 1 : 0), was = sel; var it = sel < menu.Count ? menu[sel] : null; bool esc = GameInput.Take(GameInput.B.Pause) | (card == "map" && GameInput.Take(GameInput.B.Map)) | (card == "bag" && GameInput.Take(GameInput.B.Bag)), ok = GameInput.Take(GameInput.B.Confirm); int tab = (GameInput.Take(GameInput.B.Dash) ? 1 : 0) - (GameInput.Take(GameInput.B.Ability) ? 1 : 0); if (card == "map") { Pan(dt); MapKeys(tab); } GameInput.Eat();
            if (tab != 0 && card == "bag") { g.snd.Play("tick"); Bag((bagTab + tab + 5) % 5, bagBench); return; } if (steer != null && (x != 0 || y != 0)) steer(x, y); else if (menu.Count > 0) { if (cols > 1) { if (x != 0) sel = (sel + x + menu.Count) % menu.Count; if (y != 0) { int n = sel + y * cols; if (n >= 0 && n < menu.Count) sel = n; else if (y > 0 && sel / cols < (menu.Count - 1) / cols) sel = menu.Count - 1; } } else if (y != 0) sel = (sel + y + menu.Count) % menu.Count; if (sel != was) { g.snd.Play("tick"); it = menu[sel]; } }
            if (x != 0 && it?.adjust != null) { it.adjust(x); g.snd.Play("blip"); } if (openT < .12f) { Paint(); return; }
            if (esc && back != null) { g.snd.Play("menuClose"); back(); } else if (ok && it != null) { if (it.adjust != null) { it.adjust(1); g.snd.Play("blip"); } else { if (card != "bag" && card != "shop") g.snd.Play("confirm"); it.act?.Invoke(); } } Paint();
        }
        VisualElement Panel(string name, string head, string cls = "panel") { card = name; over.Clear(); Show(over, true); over.EnableInClassList("scrim", true); over.EnableInClassList("center", true); var p = E(over, cls); if (head != "") L(p, "panel-title sc shadow", head); return p; }
        void Close() { menu = null; card = ""; Show(over, false); over.Clear(); GameInput.Eat(); g.Refresh(); }

        // ================================================================= title
        Leaf front;   // the painting behind the title
        public void Title()
        {
            story = null; Hush(); Show(play, false); Show(over, false); over.Clear(); Show(title, true); title.Clear(); card = "title"; front = Paint(title, 0); Pic(title, "logo", "ui/logo"); L(title, "logo-sub shadow", "A tale of the smallest bead"); var m = E(title, "title-menu"); bool any = Save.Exists(0) || Save.Exists(1) || Save.Exists(2);
            var l = new List<Item> { It(any ? "Continue" : "Begin", Slots), It("How to play", () => HowTo(Title)), It("Settings", () => Settings(Title)), It("Credits", g.Credits) }; if (Dev.Allowed) l.Add(It("Dev mode", g.BeginDev)); l.Add(It("Quit", Quit)); SetMenu(m, null, l.ToArray());
        }
        static void Quit() {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        public static string Clock(float s) => $"{Mathf.FloorToInt(s / 3600)}h {Mathf.FloorToInt(s / 60) % 60:00}m";
        void Slots() => Slots(0); void Slots(int at)
        {
            Show(title, false); var p = Panel("slots", "Choose a thread", "panel panel-wide"); var items = new List<Item>(); for (int i = 0; i < 3; i++)
            {
                int k = i; var row = E(p, "slot-row"); L(row, "slot-num sc", (i + 1).ToString()); var mid = E(row, "slot-mid"); Action act; if (!Save.Exists(i)) { L(mid, "slot-name dim", "New thread"); act = () => Fresh(k); }
                else { var s = Save.Load(i); L(mid, "slot-name", s.lost ? "This thread has snapped" : DB.AreaName(DB.AreaOf(s.room))); L(mid, "slot-info", $"{Clock(s.time)}     {s.Percent()}% rewoven     {s.glints} Glints{(s.brittle ? "     Brittle" : "")}"); var c = E(row, "slot-coats"); for (int n = 0; n < s.maxHp; n++) Pic(c, "slot-coat", "ui/button" + (n < s.hp ? 1 : 0)); if (s.lost) act = () => Erase(k); else act = () => g.Begin(k, false); }
                items.Add(new Item { el = row, act = act });
            }
            var foot = L(p, "item"); items.Add(new Item { el = foot, label = foot, text = () => "Cut a thread", act = () => EraseWhich() }); var b = L(p, "item"); items.Add(new Item { el = b, label = b, text = () => "Back", act = Title }); Wire(Title, items, at);
        }
        void Fresh(int slot) { var p = Panel("fresh", "New thread"); SetMenu(p, () => Slots(slot), It("Begin", () => g.Begin(slot, true)), It("Brittle thread (one life)", () => g.Begin(slot, true, true)), It("Back", () => Slots(slot))); }
        void EraseWhich() { var p = Panel("which", "Cut which thread?"); var l = new List<Item>(); for (int i = 0; i < 3; i++) { int k = i; if (Save.Exists(i)) l.Add(It("Thread " + (i + 1), () => Erase(k))); } l.Add(It("None", Slots)); SetMenu(p, Slots, l.ToArray()); }
        void Erase(int slot) { var p = Panel("erase", "Cut this thread?"); L(p, "panel-text", "It will be gone for good."); SetMenu(p, () => Slots(slot), It("Keep it", () => Slots(slot)), It("Cut it", () => { Save.Cut(slot); Slots(slot); })); }

        // ================================================================= pause
        public void Pause() { g.snd.Play("menuOpen"); var p = Panel("pause", "Paused"); var l = new List<Item> { It("Continue", Close), It("Map", Map), It("Bag", () => Bag(0, false)), It("How to play", () => HowTo(Pause)), It("Settings", () => Settings(Pause)), It("Save and quit to title", () => { Close(); g.ToTitle(); }) }; if (Dev.On) l.Insert(1, It("Dev menu", DevMenu)); SetMenu(p, Close, l.ToArray()); }
        void HowTo(Action ret)
        {
            Show(title, false); var p = Panel("howto", "How to play", "panel panel-wide"); var c = E(p, "lessons"); foreach (var (pic, h, t) in new[] { ("ui/lessonbonk", "Bonk", "{hit} throws Bead's own thread. Hold {up} to strike upward. In the air, hold {down} to bounce off foes and pins. Small foes go flying: aim them at the pins."), ("item/stitch", "Snag", "Swing just as a blow lands and your thread catches it. A Snag hurts whoever threw it and winds Spin. Only a fresh swing counts: flailing catches nothing."), ("ui/button1", "Coats", "You are a small glass bead with yarn wound round it. Each layer is a Coat, and has a button to hold it shut. A blow tears one off. Lose them all and you leave your Glints in a Tangle where you fell."), ("ui/bobbinfront", "Spin", "Spin is twist. Rolling fast puts it in, and so does Bonking. Yarn with no twist in it is only fluff, and will not hold together as a Coat."), ("ui/lessonbuff", "Buff", "Roll at full speed and hold {focus}. The twist pulls your loose yarn down tight, the ground rubs it smooth, and you have a new Coat. Keep rolling until it is done."), ("item/dash", "Yarn", "The red strand under your ribbon is what is still wound on you. Your tricks are made of it, and you get smaller as it goes. It winds back when you touch the ground, faster if you roll. Run right out and you come undone."), ("ui/lessonspindle", "Spindles", "Rest with {up} to heal and save. While resting, press {bag} to tie Knots into your thread."), ("map/bead", "The map", "Press {map}. Each kingdom hides its map somewhere near the way in.") })
            { var r = E(c, "lesson"); var i = Pic(E(r, "lesson-slot"), "lesson-pic", Art.Has(pic) ? pic : "ui/glint"); var w = E(r, "lesson-words"); L(w, "lesson-head sc", h); L(w, "lesson-text", Keys(t)); } SetMenu(p, ret, It("Back", ret));
        }
        void Settings(Action ret)
        {
            Show(title, false); var p = Panel("settings", "Settings"); var c = E(p, "controls"); foreach (var (k, d) in GameInput.Pad ? new[] { ("Stick", "Move"), ("A", "Jump"), ("X", "Bonk"), ("Down + X", "Bounce in the air"), ("RB", "Unroll"), ("Hold Down", "Tuck and roll"), ("Y", "Tap power, hold Buff"), ("LB", "Pound, hook, shrink"), ("Select", "Map"), ("LT", "Bag"), ("RT", "Backstitch") } : new[] { ("Arrows, WASD", "Move"), ("Z, Space", "Jump"), ("X, J", "Bonk"), ("Down + X", "Bounce in the air"), ("C, Shift", "Unroll"), ("Hold Down", "Tuck and roll"), ("F, L", "Tap power, hold Buff"), ("V, I", "Pound, hook, shrink"), ("Tab, M", "Map"), ("E", "Bag"), ("Q, U", "Backstitch") }) { var r = E(c, "control"); L(r, "control-key", k); L(r, "", d); }
            static string Bar(float v) => Mathf.RoundToInt(v * 10) * 10 + "%"; static float Adj(float v, int d) { v += d * .1f; return v > 1.05f ? 0 : Mathf.Clamp01(v); }
            SetMenu(p, ret, new Item { text = () => "Music  " + Bar(Sound.MusicVol), adjust = d => { Sound.MusicVol = Adj(Sound.MusicVol, d); PlayerPrefs.SetFloat("music", Sound.MusicVol); } }, new Item { text = () => "Effects  " + Bar(Sound.SfxVol), adjust = d => { Sound.SfxVol = Adj(Sound.SfxVol, d); PlayerPrefs.SetFloat("sfx", Sound.SfxVol); } }, new Item { text = () => "Screen shake  " + (CameraRig.Shake ? "on" : "off"), adjust = d => { CameraRig.Shake = !CameraRig.Shake; PlayerPrefs.SetInt("shake", CameraRig.Shake ? 1 : 0); } }, new Item { text = () => "Fullscreen  " + (Screen.fullScreen ? "on" : "off"), adjust = d => Screen.fullScreen = !Screen.fullScreen }, It("Back", ret));
        }

        // ================================================================= shop and ferry
        public void Shop(ShopDef d) => Shop(d, 0); void Shop(ShopDef d, int at, string note = "")
        {
            if (card != "shop") g.snd.Play("menuOpen"); var p = Panel("shop", d.title, "panel panel-wide"); var purse = E(p, "shop-purse"); Pic(purse, "purse-icon", "ui/glint"); L(purse, "glints", g.save.glints.ToString()); var body = E(p, "shop"); var shelf = E(body, "shelf"); var side = E(body, "shop-side"); var pic = Pic(side, "shop-pic", null); var name = L(side, "shop-name sc"); var desc = L(side, "shop-desc"); var msg = L(side, "shop-note", note); var items = new List<Item>();
            foreach (var w in d.wares) { if (g.save.Has("bought_" + w.key) || w.cond != null && !w.cond(g.save)) continue; var row = E(shelf, "ware"); Pic(E(row, "ware-slot"), "ware-pic", w.icon); L(row, "ware-name", w.name); bool can = g.save.glints >= w.price; L(row, can ? "ware-price" : "ware-price ware-poor", w.price.ToString()); int k = items.Count; items.Add(new Item { el = row, onSel = () => { pic.style.backgroundImage = Art.Tex(w.icon); name.text = w.name; desc.text = w.desc; }, act = () => { if (g.save.glints < w.price) { g.snd.Play("deny"); msg.text = "Not enough Glints."; return; } g.save.glints -= w.price; g.save.Set("bought_" + w.key); g.snd.Play("buy", 1.3f); Items.Grant(g, w.give); hold = false; bannerA = 0; g.Refresh(); g.save.Write(); Shop(d, k, w.name + " is yours."); } }); }
            if (items.Count == 0) { L(shelf, "shop-desc", "Sold out."); name.text = "Bare shelves"; desc.text = "You've bought the lot."; } var b = L(p, "item"); items.Add(new Item { el = b, label = b, text = () => "Leave", act = Close }); Wire(Close, items, at);
        }
        public void FerryMenu(Ferry from)
        {
            g.snd.Play("menuOpen"); var p = Panel("ferry", "Moth Ferry"); if (!g.save.Holds("ferryPass")) { L(p, "panel-text", "The moth watches you, unimpressed.\nIt will not carry you without a Ferry Pass from Spindletown."); SetMenu(p, Close, It("Leave", Close)); return; }
            var l = new List<Item>(); for (int i = 0; i < g.save.ferryIds.Count; i++) { string room = g.save.ferryRooms[i]; bool here = room == g.room.id; if (here) continue; l.Add(It(DB.AreaName(DB.AreaOf(room)), () => { Close(); g.FerryTo(room); })); } if (l.Count == 0) L(p, "panel-text", "You have not found another station yet."); l.Add(It("Stay", Close)); SetMenu(p, Close, l.ToArray());
        }

        // ================================================================= the story, told plainly on a dark page
        class Tale { public string title, art; public string[] pages, credits; public Action done; public int i; public float t, y; public Label text, head; public VisualElement roll, book; public Leaf leaf, last; } Tale story;
        /// One painting: three sheets, back to front, that drift past one another while it is on screen.
        class Leaf { public VisualElement box; public VisualElement[] sheets, motes; public float t, fade; public int n; public string art; }
        public void Story(string head, string[] pages, string art, string[] credits, Action done)
        {
            menu = null; Hush(); Show(title, false); Show(play, false); card = "story"; over.Clear(); Show(over, true); over.EnableInClassList("scrim", false); over.EnableInClassList("center", false); var p = E(over, "fill story"); story = new Tale { title = head, art = art, pages = pages, credits = credits, done = done }; story.book = E(p, "fill"); if (Shown(0)) E(p, "story-foot"); var w = E(p, "story-words"); if (head != "") story.head = L(w, "story-title sc shadow", head); story.text = L(w, "story-text shadow"); L(p, "story-more", Keys("{jump}")); GameInput.Eat(); if (pages.Length == 0) Roll();
        }
        /// Which patch of the picture book goes with each page.
        static readonly Dictionary<string, int[]> Book = new Dictionary<string, int[]> { ["intro"] = new[] { 1, 2, 3, 4, 5, 6, 7 }, ["A"] = new[] { 12, 12, 12, 14, 11, 4, 4, 11, 11 }, ["B"] = new[] { 13, 6, 2, 9, 1, 15, 15, 14 }, ["C"] = new[] { 3, 3, 1, 7, 7, 9, 10, 10, 10 }, ["snapped"] = new[] { 6 }, ["moon"] = new[] { 2 }, ["call"] = new[] { 6 }, ["truth"] = new[] { 3, 11, 11, 4, 11, 12, 13, 13, 3, 11, 13, 7 } };
        bool Shown(int i)
        {
            if ((story.art ?? "").StartsWith("mem_")) { if (story.leaf == null) { story.leaf = Paint(story.book, 3, "ui/" + story.art); story.leaf.box.style.opacity = 0; } return true; } if (!Book.TryGetValue(story.art ?? "", out var b)) return false; int n = b[Mathf.Min(i, b.Length - 1)]; if (story.leaf != null && story.leaf.n == n) return true;
            if (story.last != null) story.last.box.RemoveFromHierarchy(); story.last = story.leaf; story.leaf = Paint(story.book, n); story.leaf.box.style.opacity = 0; return true;
        }
        static Leaf Paint(VisualElement under, int n, string from = null)
        {
            var box = E(under, "fill leaf"); string art = from ?? "ui/story" + n; string Sheet(string x) => Art.Has(art + x) ? art + x : null; var f = new Leaf { n = n, box = box, sheets = new[] { Pic(box, "leaf-sheet", art), Pic(box, "leaf-sheet", Sheet(".mid")), Pic(box, "leaf-sheet", Sheet(".near")) }, motes = new VisualElement[16] };
            for (int k = 0; k < 16; k++) { f.motes[k] = Pic(box, "leaf-mote", "fx/soft"); float z = 14 + k * 37 % 30; f.motes[k].style.width = f.motes[k].style.height = z; } return f;
        }
        /// The slow push into a painting: far things barely move, near things slide; dust hangs in the light.
        static void Drift(Leaf f, float dt)
        {
            f.t += dt; float u = 1 - Mathf.Exp(-f.t / 14), side = f.n % 2 == 0 ? 1 : -1; for (int k = 0; k < 3; k++) { float z = 1.035f + (k == 0 ? .02f : k == 1 ? .05f : .1f) * u, x = side * (k == 0 ? 8 : k == 1 ? 20 : 44) * (u * 2 - 1) * .7f, y = Mathf.Sin(f.t * .45f + k) * (k == 1 ? 5 : 2) + (k == 2 ? 16 * u : 0); f.sheets[k].style.scale = new Scale(new Vector2(z, z)); f.sheets[k].style.translate = new Translate(x, y); }
            for (int k = 0; k < f.motes.Length; k++) { float a = k * 2.4f + f.n, x = Mathf.Repeat(k * 311 + f.n * 97 + f.t * (5 + k % 4 * 3), 1960) - 20, y = 120 + k * 173 % 720 + Mathf.Sin(f.t * .5f + a) * 24 - f.t * (k % 3) * 2; f.motes[k].style.translate = new Translate(x, y); f.motes[k].style.opacity = f.n == 1 ? 0 : .12f + .3f * Mathf.Max(0, Mathf.Sin(f.t * .7f + a)); }
        }
        void Tell(float dt)
        {
            var s = story; s.t += dt; bool go = GameInput.Take(GameInput.B.Confirm) | GameInput.Take(GameInput.B.Attack), esc = GameInput.Take(GameInput.B.Pause); GameInput.Eat(); if (s.leaf != null) { Drift(s.leaf, dt); s.leaf.fade = Mathf.MoveTowards(s.leaf.fade, 1, dt * .8f); s.leaf.box.style.opacity = Mathf.SmoothStep(0, 1, s.leaf.fade); if (s.last != null) { Drift(s.last, dt); if (s.leaf.fade >= 1) { s.last.box.RemoveFromHierarchy(); s.last = null; } } }
            if (s.roll != null) { s.y -= dt * (GameInput.Held(GameInput.B.Confirm) ? 380 : 86); s.roll.style.top = s.y; float h = s.roll.resolvedStyle.height; if (esc || !float.IsNaN(h) && h > 0 && s.t > 1 && s.y < -h) Done(); return; }
            Shown(s.i); string line = s.pages[s.i]; s.text.text = line; if (s.head != null) s.head.style.display = s.i == 0 ? DisplayStyle.Flex : DisplayStyle.None; float len = 4 + line.Length * .045f; s.text.style.opacity = Mathf.Clamp01(Mathf.Min(s.t / .8f, (len - s.t) / .5f)); if (esc) { if (s.credits != null) Roll(); else Done(); return; } if (go && s.t > .5f || s.t > len) { s.t = 0; if (++s.i >= s.pages.Length) { s.i--; if (s.credits != null) Roll(); else Done(); } }
        }
        void Done() { var d = story.done; story.text.style.opacity = 0; story = null; menu = null; d?.Invoke(); }
        void Roll() { var s = story; if (s.roll != null) return; over.Clear(); var p = E(over, "fill story"); s.t = 0; s.roll = E(p, "roll"); s.y = 1080; s.roll.style.top = s.y; Pic(s.roll, "roll-logo", "ui/logo"); foreach (var l in s.credits) { if (l == "# UNSTRUNG") continue; L(s.roll, l.StartsWith("#") ? "roll-head sc" : "roll-line", l.TrimStart('#', ' ')); } }
    }
}
