using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// The bag (Bead, Knots, Journal, Threadscripts). The map is in HudMap.cs.
    public partial class Hud
    {
        int bagTab; bool bagBench; readonly int[] bagSel = new int[5]; string bagNote = ""; static readonly string[] Tabs = { "Bead", "Knots", "The Tale", "Journal", "Threadscripts" }; static readonly string[] Powers = { "dash", "stitch", "sap", "shard", "glide", "magnet", "shell", "pound", "comet", "dbljump", "shrink", "hook", "unravel", "howl", "lantern" };
        public void Bag(int tab, bool bench)
        {
            if (card != "bag") g.snd.Play("menuOpen"); bagTab = tab; bagBench = bench; var p = Panel("bag", "", "panel book"); var tabs = E(p, "tabs"); L(tabs, "tab-key", Keys("{tabl}")); for (int i = 0; i < 5; i++) { int k = i; var t = L(tabs, i == tab ? "tab tab-on sc" : "tab sc", Tabs[i]); t.pickingMode = PickingMode.Position; t.RegisterCallback<PointerDownEvent>(_ => Bag(k, bench)); } L(tabs, "tab-key", Keys("{tabr}")); stale = () => Bag(bagTab, bagBench); var body = E(p, "book-body"); switch (tab) { case 0: BeadPage(body); break; case 1: KnotPage(body); break; case 2: TalePage(body); break; case 3: JournalPage(body); break; default: ScriptPage(body); break; }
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
            var s = g.save; var all = DB.Lore.Values.ToList(); Pages(body, $"Read {all.Count(l => s.lore.Has(l.S("id")))} of {all.Count}", 4, all.Select(l => (l.S("title"), s.lore.Has(l.S("id")))).ToList(), (i, p) => { var l = all[i]; if (!s.lore.Has(l.S("id"))) { L(p, "info-empty", "Read the Threadscript tablets to see what people wrote down."); return; } L(p, "info-name sc", l.S("title")); Pic(p, "flourish", "ui/flourish"); foreach (var t in l.Strings("pages")) L(p, "script", t); });
        }
    }
}
