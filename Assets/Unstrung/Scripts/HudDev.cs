using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// The pages of dev mode. What the buttons do is in Dev.cs.
    public partial class Hud
    {
        public void DevKey() { if (menu != null && card.StartsWith("dev")) Close(); else DevMenu(); }
        static Item Flip(string name, Func<bool> get, Action<bool> set) => new Item { text = () => name + "  " + (get() ? "on" : "off"), adjust = _ => set(!get()) };
        public void DevMenu()
        {
            if (menu == null) g.snd.Play("menuOpen"); var p = Panel("dev", "Dev menu"); var l = new List<Item> { It("Fight a boss", () => DevBosses(0)), It("Go anywhere", Map), It("Powers and upgrades", DevKit) }; var now = Dev.Now(g); string f = Dev.Fighting;
            if (now != null) l.Add(It(now.phase <= now.cfg.phases.Length ? "Skip to its next act" : "Beat it now", () => { Close(); Dev.NextAct(g); })); if (f != null) l.Add(It("Fight " + DB.Bosses[f].S("name") + " again", () => { Close(); Dev.Fight(g, f); }));
            l.Add(Flip("Can't be hurt", () => g.god, v => g.god = v)); l.Add(Flip("Endless Spin and yarn", () => Dev.EndlessSpin, v => Dev.EndlessSpin = v)); l.Add(Flip("Gates stay open", () => Dev.GatesOpen, v => Dev.GatesOpen = v)); l.Add(Flip("Show hitboxes", () => Boxes.On, v => Boxes.On = v)); l.Add(Flip("Story scenes", () => !Scenes.Off, v => Scenes.Off = !v)); l.Add(It("Close", Close));
            SetMenu(p, Close, l.ToArray()); L(p, "foot", "Open this any time with  `  or  F1");
        }
        void DevBosses(int from)
        {
            var p = Panel("devboss", "Fight a boss", "panel dev-panel"); var body = E(p, "dev-body"); var grid = E(body, "dev-grid"); var side = E(body, "dev-side"); var frame = E(side, "dev-face"); var name = L(side, "shop-name sc"); var sub = L(side, "shop-cost"); var info = L(side, "shop-desc"); var items = new List<Item>();
            void Tell(string n, string s, string d) { frame.Clear(); name.text = n; sub.text = s; info.text = d; }
            foreach (var kv in DB.Bosses) { string id = kv.Key; var b = kv.Value; var e = L(grid, "item dev-item"); items.Add(new Item { el = e, label = e, text = () => b.S("name"), act = () => { Close(); Dev.Fight(g, id); }, onSel = () => { Tell(b.S("name"), b.S("epithet"), $"{DB.AreaName(b.S("area"))}\nUsual polish by then: {b.I("polish")} of 4"); if (Art.Has("face/" + id)) Pic(frame, "portrait-pic", "face/" + id); else frame.Add(new RigView("boss/" + id, 1)); } }); }
            void Foot(Func<string> t, Action a, string n, string d) { var e = L(grid, "item dev-item dev-set"); items.Add(new Item { el = e, label = e, text = t, act = a, onSel = () => Tell(n, "", d) }); }
            Foot(() => Dev.Fair ? "Strength: fair" : "Strength: yours", () => Dev.Fair = !Dev.Fair, "Strength", "Yours: fight with whatever you have now.\nFair: polish, Coats and Spin are set to what a player would usually have by that boss. Use it to judge how hard a fight is.");
            Foot(() => Dev.FullEntrance ? "Entrance: full" : "Entrance: short", () => Dev.FullEntrance = !Dev.FullEntrance, "Entrance", "Full is what a player sees the first time. Short is what they see on every try after that."); Foot(() => "Back", DevMenu, "Back", ""); Wire(DevMenu, items, from, 3);
        }
        void DevKit()
        {
            var p = Panel("devkit", "Powers and upgrades"); var s = g.save; SetMenu(p, DevMenu, It("Give me everything", () => { Dev.Everything(g); g.snd.Play("abilityGet"); }), It("Start from nothing", () => { Dev.Nothing(g); g.snd.Play("menuClose"); }), new Item { text = () => $"Polish  {s.polish} of {Dev.MaxPolish}", adjust = d => Dev.Adjust(g, d, 0, 0) }, new Item { text = () => $"Coats  {s.maxHp}", adjust = d => Dev.Adjust(g, 0, d, 0) }, new Item { text = () => $"Spin  {s.maxSpin}", adjust = d => Dev.Adjust(g, 0, 0, d) }, It("Abilities", DevAbilities), It("Tie Knots", () => Bag(1, true)), It("Back", DevMenu));
        }
        void DevAbilities()
        {
            var p = Panel("devpowers", "Abilities", "panel dev-panel"); var body = E(p, "dev-body"); var grid = E(body, "dev-grid"); var side = E(body, "dev-side"); var pic = Pic(side, "shop-pic", null); var name = L(side, "shop-name sc"); var desc = L(side, "shop-desc"); var items = new List<Item>();
            void Add(string n, string d, string art, Tally t, string id) { var e = L(grid, "item dev-item"); items.Add(new Item { el = e, label = e, text = () => n, act = () => { t[id] = t.Has(id) ? 0 : 1; g.Refresh(); }, onSel = () => { name.text = n + (t.Has(id) ? "" : "  (off)"); desc.text = d; Show(pic, art != null); if (art != null) pic.style.backgroundImage = Art.Tex(art); foreach (var i in items) i.el.EnableInClassList("dev-off", !(i.on?.Invoke() ?? true)); }, on = () => t.Has(id) }); }
            foreach (var a in DB.Items["abilities"].Map.Keys) Add(Items.AbilityName(a), Items.AbilityDesc(a), Items.Icon(J.Parse("{\"item\":\"ability\",\"id\":\"" + a + "\"}")), g.save.abilities, a); foreach (var t in Dev.Techniques) Add(char.ToUpper(t[0]) + t.Substring(1), "A technique from the Rollmasters.", null, g.save.techniques, t);
            var b = L(grid, "item dev-item dev-set"); items.Add(new Item { el = b, label = b, text = () => "Back", act = DevKit }); Wire(DevKit, items, 0, 3);
        }

        // ---------------------------------------------------------------- the map as a way to travel
        string mapHelp; const string DevHelp = "Click a room to go there, or bring it to the middle and press {pin}.     Drag or {look} to look around     Wheel or {near} / {far} to zoom     {shut} close";
        /// The room under a point of the map, in map tiles.
        static DB.Spot SpotAt(Game g, Vector2 t) { foreach (var m in DB.Map.Values) if (m.box.Contains(t) && g.HasRoom(m.id)) return m; return null; }
        void DevMap()
        {
            mapHelp = Keys(DevHelp); mapNote.text = mapHelp; var v = mapView;
            v.RegisterCallback<PointerMoveEvent>(e => { var s = SpotAt(g, TileAt(e.localPosition)); mapNote.text = s != null ? $"{g.Plan(s.id).name}  ({DB.AreaName(s.area)})     Click to go there" : mapHelp; });
        }
        public void DevGo(Vector2 t) { var s = SpotAt(g, t); if (s == null) { g.snd.Play("deny"); return; } g.snd.Play("confirm"); Close(); Dev.Go(g, s.id, new Vector2Int(Mathf.FloorToInt(t.x - s.box.x), Mathf.FloorToInt(t.y - s.box.y))); }
    }
}
