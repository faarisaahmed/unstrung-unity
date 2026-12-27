using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Money. Worth 1, 5 or 25.
    public class Glint : Ent
    {
        readonly int value; readonly Transform face; readonly float size, spin = U.Rand(0, 9); static readonly object change = new object(); float fly; bool home;
        // Loose Change: struck, it flies off through whatever is in the way, then comes back
        public override bool Hittable => g.stats["change"] && age > .25f && fly <= 0 && !home; public override IEnumerable<Box> HurtBoxes() { yield return new Box(x - 6, y - 6, w + 12, h + 12); }
        public override bool OnBonk(float dmg, int dir) { fly = .5f; var a = bead.dir; vx = a.x * 860 + U.Rand(-60, 60); vy = a.y * 860 + U.Rand(-90, 20); g.snd.Play("glint", .8f, 1.4f); return false; }
        Glint(Game g, float x, float y, int v) : base(g, x - 5, y - 5, 10, 10, "glint") { value = v; vx = U.Rand(-170, 170); vy = U.Rand(-440, -190); size = v >= 25 ? .62f : v >= 5 ? .48f : .36f; var r = Art.Put(tr, "prop/glint.coin", Art.Prop + 2, new Vector2(0, .13f), size); r.color = Color.Lerp(Color.white, g.look.glint, .35f); face = r.transform; }
        public override void Step(float dt)
        {
            float dx = bead.cx - cx, dy = bead.cy - cy, d = Mathf.Max(1, Hypot(dx, dy)), reach = 130; if (fly > 0) { fly -= dt; bool wall = room.MoveX(ref b, vx * dt) | room.MoveY(ref b, vy * dt, true) != 0; foreach (var e in g.ents) if (e is Mob q && !q.dead && q.hittable) foreach (var t in q.Target()) if (t.Hits(b)) { if (q.HitAgo(change, .14f)) { q.Hurt(Mathf.Max(1, Mathf.Round(bead.Bonk * .6f)), vx > 0 ? 1 : -1, "knot"); g.fx.Spark(cx, cy, 6, Palette.Gold, 260); } break; } if (wall || fly <= 0) { fly = 0; home = true; } return; } if (home && !bead.dead) { reach = 1e4f; b.x += dx / d * Mathf.Min(d, 620 * dt); b.y += dy / d * Mathf.Min(d, 620 * dt); if (d >= 24) return; } if (age > .4f && d < reach && !bead.dead) { float k = (1 - d / (reach * 1.2f)) * 5400 * dt; vx += dx / d * k; vy += dy / d * k; vx *= 1 - 3 * dt; vy *= 1 - 3 * dt; b.x += vx * dt; b.y += vy * dt; if (d < 24) { dead = true; save.glints += value; g.snd.Play("glint", 1, value >= 25 ? .8f : 1); g.fx.Spark(cx, cy, 3, Palette.Gold, 160); } return; }
            vy += 1500 * dt; if (room.MoveX(ref b, vx * dt)) vx *= -.5f; int r = room.MoveY(ref b, vy * dt); if (r == 0 && vy > 0 && room.SnapSlope(ref b, 0)) r = 1; if (r != 0) { vy *= -.42f; vx *= .7f; if (Mathf.Abs(vy) < 60) vy = 0; } if (age > 40 || b.y > room.PxH + 50) dead = true;
        }
        public override void Render(float a, float dt) { base.Render(a, dt); face.localScale = new Vector3(size * Mathf.Cos(age * 6 + spin), size, 1); }
        public static void Burst(Game g, float x, float y, int n) { while (n > 0) { int v = n >= 60 ? 25 : n >= 14 ? 5 : 1; n -= v; g.Add(new Glint(g, x, y, v)); } }
    }

    public class Pot : Ent
    {
        readonly int value; readonly string flag; int left; readonly Rig rig; float shake;
        public Pot(Game g, Marker m) : base(g, MX(m, 26), MY(m, 28), 26, 28, "pot")
        {
            bool cache = m.j.B("cache") || m.args.Length > 1; value = m.args.Length > 0 ? int.Parse(m.args[0]) : m.j.I("value", 6); left = cache ? 5 : 1; if (cache) { flag = m.args.Length > 1 ? m.args[1] : "pot_" + m.Key(g.room.id); dead = save.Has(flag); }
            rig = new Rig(tr, cache ? "prop/potbig" : "prop/pot", Art.Prop, 1); rig.root.localRotation = Quaternion.Euler(0, 0, Kit.Hash(m.tx, m.ty, 3) * 8 - 4);
        }
        public override bool Hittable => true;
        public override bool OnBonk(float d, int dir) { left--; shake = 1; if (flag != null) { g.snd.Play("bonkRock"); Glint.Burst(g, cx, cy, Mathf.CeilToInt(value / 5f)); } g.fx.Bits(cx, cy, 5, Palette.Steel, 260); if (left > 0) return true; dead = true; if (flag != null) save.Set(flag); g.snd.Play("potBreak"); rig.Scatter(g, cx, cy, dir); g.fx.Bits(cx, cy, 8, Palette.Steel, 320); g.fx.Spark(cx, cy, 8, Palette.Gold); g.cam.AddTrauma(.12f); Glint.Burst(g, cx, cy, value); return true; }
        public override void Render(float a, float dt) { base.Render(a, dt); shake = Mathf.MoveTowards(shake, 0, dt * 4); rig.Pose(dt); if (shake > 0) rig.root.localPosition = new Vector3(Mathf.Sin(shake * 40) * .06f * shake, 0, 0); }
    }

    /// Rest point: a great spool you can wind yourself onto.
    public class Spindle : Ent
    {
        readonly Rig rig; float use; public bool resting; public Spindle(Game g, Marker m) : base(g, MX(m, 64), MY(m, 64), 64, 64, "spindle") { rig = new Rig(tr, "prop/spindle", Art.Prop - 1); Lit(210, Palette.Candle, 1.25f, new Vector2(0, 2)); }
        public override string Prompt => !Near() ? null : resting ? "{bag} Tie Knots" : "Rest";
        public override void Step(float dt) { if (resting && !Near()) resting = false; }
        public override void Use()
        {
            if (resting) return; resting = true; use = 1.1f; save.bench = room.id; save.room = room.id; g.Refresh(); save.hp = save.maxHp; bead.Refill(); save.fallen.Clear(); save.Write(); g.hud.Coats(1); g.hud.Toast("Rested. Your thread is safe."); g.snd.Play("rest", 1.2f); g.fx.Ring(cx, cy, 10, 130, .8f, Palette.Candle); g.fx.Spark(cx, cy, 22, Palette.Candle, 260, 0, 6.28f, .12f, .8f); bead.Impulse(1.25f, .8f); g.Rewake();
        }
        public override void Render(float a, float dt) { base.Render(a, dt); use = Mathf.Max(0, use - dt); rig.rate = 1 + use * 4; rig.Pose(dt); if (rig["flame"]) rig["flame"].localScale *= 1 + use * .5f; if (U.Chance(3)) g.fx.Spark(cx + U.Rand(-14, 14), y - 4, 1, Palette.Candle, 30, -1.57f, .6f, .07f, 1.4f); }
    }

    public class Lever : Ent
    {
        readonly string flag; bool on; float k; readonly Rig rig; public Lever(Game g, Marker m) : base(g, m.tx * 32 + 4, m.ty * 32 + 2, 24, 30, "lever") { flag = m.j.S("flag"); on = save.Has(flag); k = on ? 1 : 0; rig = new Rig(tr, "prop/lever", Art.Prop); }
        public override bool Hittable => !on; public override bool OnBonk(float d, int dir) { on = true; save.Set(flag); g.snd.Play("lever"); g.cam.AddTrauma(.2f); g.HitStop(.08f); g.fx.Spark(cx, y, 10, Palette.Candle); return true; }
        public override void Render(float a, float dt) { base.Render(a, dt); k = Mathf.Lerp(k, on ? 1 : 0, U.Damp(14, dt)); rig.Pose(dt); if (rig["arm"]) rig["arm"].localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(28, -28, k)); }
    }

    /// Hatpins driven through a doorway until something says otherwise.
    public class Gate : Ent
    {
        readonly DynSolid s; readonly J j; readonly string flag; readonly bool arena, lying; bool open; float k; readonly List<Transform> pins = new List<Transform>(); readonly float len; readonly LineRenderer lace; readonly int top;
        public Gate(Game g, Marker m) : base(g, m.tx * 32, m.ty * 32, m.j.F("w", 1) * 32, (m.args.Length > 0 ? int.Parse(m.args[0]) : m.j.F("h", 3)) * 32, "gate")
        {
            j = m.j; arena = m.args.Length > 0 || j.B("arena"); flag = j.S("flag", null); open = arena ? !g.arenaLock : Allowed(); k = open ? 1 : 0; s = new DynSolid { box = b, active = !open }; room.dyn.Add(s);
            lying = w > h; len = Mathf.Max(w, h) / U.T; int n = Mathf.Max(2, Mathf.RoundToInt((lying ? h : w) / 13)); for (int i = 0; i < n; i++) { var t = Kit.Node("pin", tr); var r = Art.Put(t, "prop/gate.pin", Art.Fill - 2); r.transform.localScale = new Vector3(.62f, (len + .7f) / 3.33f, 1); pins.Add(t); }
            if (arena && !lying) { int up = 0; while (up < 40 && m.ty - 1 - up > -8 && !Room.Solid(room.At(m.tx, m.ty - 1 - up))) up++; if (up > 0) { s.box = new Box(x, y - up * 32, w, h + up * 32); lace = Art.Thread(tr, .07f, Art.Fill - 3); lace.useWorldSpace = false; top = up; } }
        }
        bool Allowed() => Dev.On && Dev.GatesOpen || flag != null && save.Has(flag) || j.Has("item") && save.Has("gate_" + j.S("item")) || j.Has("beads") && save.greatBeads >= j.I("beads") || j.Has("ability") && save.Can(j.S("ability"));
        public override void Step(float dt)
        {
            bool want = arena ? !g.arenaLock : open || Allowed(); if (!want && j.Has("item") && save.Holds(j.S("item")) && Abs(bead.cx - cx) < 60 && Abs(bead.cy - cy) < 80) { want = true; save.Set("gate_" + j.S("item")); g.hud.Toast(Items.KeyName(j.S("item")) + " used"); }
            if (want != open) { open = want; g.snd.Play(open ? "gateOpen" : "gateClose"); g.cam.AddTrauma(.25f); if (!open) g.fx.Dust(cx, y + h, 8, g.look.dust, 140); } k += ((open ? 1 : 0) - k) * Min(1, dt * (open ? 5 : 16)); s.active = k < .6f; if (s.active && !open && s.box.Hits(bead.m.b)) { if (lying) bead.m.b.y = bead.cy < cy ? y - bead.m.b.h - 1 : y + h + 1; else bead.m.b.x = (arena ? cx < room.PxW / 2 : bead.cx > cx) ? x + w + 1 : x - bead.m.b.w - 1; }
        }
        public override void Render(float a, float dt)
        {
            base.Render(a, dt); bool vis = k < .98f; Lace(vis); for (int i = 0; i < pins.Count; i++) { var t = pins[i]; if (t.gameObject.activeSelf != vis) t.gameObject.SetActive(vis); float o = (i + .5f) / pins.Count - .5f, stagger = Mathf.Clamp01(k * 1.25f - i * .06f); if (lying) { t.localPosition = new Vector3(-w / 64 - .35f - stagger * (len + 1.2f), h / 64 + o * h / 32, 0); t.localRotation = Quaternion.Euler(0, 0, 90); } else { t.localPosition = new Vector3(o * w / 32, len + .45f + stagger * (len + 1.2f), 0); t.localRotation = Quaternion.identity; } }
        }
        /// Above the pins a shut arena is laced up to the ceiling, so nobody hops out of a fight.
        void Lace(bool vis)
        {
            if (!lace) return; lace.enabled = vis; if (!vis) return; float grow = Mathf.Clamp01(1.15f - k * 1.25f); int n = Mathf.CeilToInt(top * 1.5f) + 1; lace.positionCount = n; for (int i = 0; i < n; i++) { float f = i / (float)(n - 1); lace.SetPosition(i, new Vector3((i % 2 == 0 ? -.42f : .42f) * w / 32, h / 32 - .1f + (top + .2f) * Mathf.Min(f, grow), 0)); }
        }
        public override void Gone() => room.dyn.Remove(s);
    }

    /// Threadscript tablets.
    public class Tablet : Ent
    {
        readonly Rig rig; readonly string id, title; readonly string[] pages; public Tablet(Game g, Marker m) : base(g, MX(m, 40), MY(m, 52), 40, 52, "lore")
        {
            if (m.args.Length > 0) { title = m.args[0]; pages = new string[m.args.Length - 1]; Array.Copy(m.args, 1, pages, 0, pages.Length); id = "fray_" + m.Key(g.room.id); } else { id = m.j.S("id"); if (DB.Lore.TryGetValue(id, out var l)) { title = l.S("title", "Threadscript"); pages = l.Strings("pages"); } else { title = "Threadscript"; pages = new[] { "The threads here are too frayed to read." }; } }
            rig = new Rig(tr, "prop/lore", Art.Prop - 1); Lit(100, null, .7f, Vector2.up);
        }
        public override string Prompt => Near() ? "Read" : null; public override void Use() { save.lore[id] = 1; g.hud.Say(title, pages, new Talk { lore = true }); } public override void Render(float a, float dt) { base.Render(a, dt); rig.Pose(dt); }
    }

    /// The townsfolk and wanderers. What they say is in Npcs.cs.
    public class Npc : Ent
    {
        public readonly string id; public readonly NpcDef def; Rig rig; string worn; public string Look => id == "burl_loom" && save.Has("burl_end") ? "burl_curled" : id; public int facing; float turn = 1; readonly bool floats; public Npc(Game g, string id, int tx, int ty, int facing) : base(g, tx * 32 + 16 - Npcs.Get(id).w / 2, (ty + 1) * 32 - Npcs.Get(id).h, Npcs.Get(id).w, Npcs.Get(id).h, id)
        {
            this.id = id; def = Npcs.Get(id); this.facing = facing == 0 ? -1 : facing; dead = def.hideIf != null && def.hideIf(save); if (dead) return; string r = "npc/" + (id == "threadwisp" && !Rig.Exists("npc/threadwisp") ? "wisp" : worn = Look); floats = r == "npc/wisp"; rig = new Rig(tr, Rig.Exists(r) ? r : "npc/pip", Art.Prop + 1); if (def.light > 0) Lit(def.light, null, .9f, Vector2.up);
        }
        public override string Prompt => Near() ? def.verb : null; public override void Step(float dt) { if (Abs(bead.cx - cx) < 170) facing = bead.cx < cx ? -1 : 1; }
        public override void Use() { var t = queued ?? always; queued = null; if (t == null) { t = def.talk(g, this); Npcs.Ask(g, this, t); } if (t != null) { t.voice = def.voice; g.hud.Say(t.who ?? def.name, t.pages, t, this); } }
        Talk queued; public Talk always; /// Carry on the conversation with this.
        public void Next(Talk t) { queued = t; Use(); } public void Next(params string[] pages) => Next(new Talk(pages));
        public override void Render(float a, float dt) { base.Render(a, dt); if (worn != null && worn != Look) { Kit.Kill(rig.root.gameObject); rig = new Rig(tr, "npc/" + (worn = Look), Art.Prop + 1); } turn = Mathf.MoveTowards(turn, -facing, dt * 9); float f = Mathf.Abs(turn) < .2f ? .2f * (turn < 0 ? -1 : 1) : turn; rig.root.localScale = new Vector3(f, 1, 1); if (floats) rig.root.localPosition = new Vector3(Mathf.Sin(Time.time * .8f) * .15f, 1.15f + Mathf.Sin(Time.time * 1.7f) * .13f, 0); rig.strike = g.hud.Speaking && g.hud.With == this ? 1 : 0; rig.look = new Vector2(Mathf.Clamp((bead.cx - cx) / 90, -1, 1) * (f > 0 ? 1 : -1), 0); rig.Pose(dt); }
    }

    /// A little bead in a glass jar. Two Bonks and it rolls home.
    public class Beadling : Ent
    {
        readonly string flag; int hits; float fly = -1; readonly Rig rig; Rig free; float shake; public Beadling(Game g, Marker m) : base(g, MX(m, 28), MY(m, 34), 28, 34, "beadling") { flag = "beadling_" + m.Key(g.room.id); if (save.Has(flag)) { dead = true; return; } rig = new Rig(tr, "prop/beadlingjar", Art.Prop); Lit(100, Palette.Candle, .9f, new Vector2(0, .5f)); }
        public override bool Hittable => fly < 0;
        public override bool OnBonk(float d, int dir) { shake = 1; g.snd.Play("glassHit"); g.fx.Bits(cx, cy, 5, Palette.Moon, 200); if (++hits < 2) return true; fly = 0; save.Set(flag); save.beadlings++; save.Write(); g.snd.Play("beadling", 1.4f); rig.Scatter(g, cx, cy, dir); rig.root.gameObject.SetActive(false); free = new Rig(tr, "prop/beadling", Art.Prop + 3); g.fx.Bits(cx, cy, 14, Palette.Moon, 320); g.fx.Ring(cx, cy, 8, 90, .6f, Palette.Candle); g.hud.Toast($"Beadling freed. {save.beadlings} of {Total}"); return true; }
        public const int Total = 49; public override void Step(float dt) { if (fly >= 0 && (fly += dt) > 1.6f) dead = true; }
        public override void Render(float a, float dt) { base.Render(a, dt); shake = Mathf.MoveTowards(shake, 0, dt * 3); if (free == null) { rig.Pose(dt); rig.root.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(shake * 30) * 9 * shake); return; } free.Pose(dt); free.root.localPosition = new Vector3(Mathf.Sin(fly * 8) * .3f, fly * fly * 3.2f, 0); free.Tint(Color.white.A(Mathf.Clamp01(3.2f - fly * 2))); if (U.Chance(50)) g.fx.Spark(cx, cy - fly * fly * 100, 1, Palette.Candle, 60, 0, 6.3f, .12f, .6f); }
    }

    /// Left where Bead came undone. Three Bonks and your Glints come loose.
    public class Tangle : Mob
    {
        readonly Vector2 home; int hits; readonly Rig rig; float shake; public Tangle(Game g, float x, float y) : base(g, x - 18, y - 18, 36, 36, "tangle") { home = new Vector2(this.x, this.y); harmful = false; rig = new Rig(tr, "prop/tangle", Art.Actor + 2); Lit(130, Palette.Red, .9f); }
        public override void Hurt(float d, int dir, string src) { shake = 1; g.snd.Play("tangleHit"); g.fx.Bits(cx, cy, 8, Palette.Red, 260); if (++hits < 3 || dead) return; dead = true; Glint.Burst(g, cx, cy, save.tangleGlints); save.tangleRoom = ""; save.tangleGlints = 0; g.snd.Play("tangleFree"); g.fx.Ring(cx, cy, 10, 90, .6f, Palette.Red); g.fx.Bits(cx, cy, 20, Palette.Red, 380); save.Write(); }
        public override bool OnBonk(float d, int dir) { Hurt(d, dir, "bonk"); return true; } public override void Step(float dt) { x = home.x + Sin(age * .9f) * 30; y = home.y + Sin(age * 1.7f) * 12; }
        public override void Render(float a, float dt) { var p = Shown(a); tr.localPosition = U.W(p.x + 18, p.y + 18); shake = Mathf.MoveTowards(shake, 0, dt * 3); rig.root.localScale = Vector3.one * (1 + Mathf.Sin(shake * 20) * .2f * shake); rig.Pose(dt); }
    }

    /// Moth Ferry post.
    public class Ferry : Ent
    {
        public readonly string id; readonly Rig rig; public Ferry(Game g, Marker m) : base(g, MX(m, 64), MY(m, 64), 64, 64, "ferry") { id = m.j.S("id"); rig = new Rig(tr, "prop/ferry", Art.Prop - 1); Lit(170, null, 1, new Vector2(1.2f, 2.6f)); }
        public override void Step(float dt) { if (save.Ferry(id) == null && Near()) { save.ferryIds.Add(id); save.ferryRooms.Add(room.id); save.Write(); g.hud.Banner("Moth Ferry station", "You can fly here from any other station now."); g.snd.Play("unlock"); } }
        public override string Prompt => Near() ? "Call a moth" : null; public override void Use() => g.hud.FerryMenu(this); public override void Render(float a, float dt) { base.Render(a, dt); rig.Pose(dt); }
    }

    /// Something to take away.
    public class Pickup : Ent
    {
        readonly J spec; readonly string flag; readonly SpriteRenderer pic, halo; readonly float size; public bool bound; public Pickup(Game g, Marker m, J spec, string flag = null) : base(g, MX(m, 24), m.ty * 32 + 4, 24, 24, "item") { this.spec = spec; this.flag = flag ?? "got_" + m.Key(g.room.id); if (save.Has(this.flag)) { dead = true; return; } halo = Art.Put(tr, "fx/soft", Art.Prop + 1, new Vector2(0, .4f), 1.6f, 0, false); halo.color = Palette.Candle.A(.35f); pic = Art.Put(tr, Items.Icon(spec), Art.Prop + 2, new Vector2(0, .4f)); size = 1.05f / Mathf.Max(pic.sprite.bounds.size.x, pic.sprite.bounds.size.y); Lit(120, null, .9f, new Vector2(0, .4f)); }
        public override void OnTouch() { if (dead || bound) return; dead = true; save.Set(flag); g.fx.Pop(cx, cy, 160, Palette.Candle, .2f); g.fx.Ring(cx, cy, 6, 80, .5f, Palette.Candle); g.fx.Spark(cx, cy, 16, Palette.Candle, 300); Items.Grant(g, spec); }
        public override void Render(float a, float dt) { base.Render(a, dt); pic.transform.localPosition = new Vector3(0, .45f + Mathf.Sin(age * 2.4f) * .09f, 0); pic.transform.localScale = Vector3.one * size; pic.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 1.5f) * 6); halo.transform.localScale = Vector3.one * (1.6f + Mathf.Sin(age * 3) * .15f); if (U.Chance(4)) g.fx.Spark(cx + U.Rand(-14, 14), cy + 6, 1, Palette.Candle, 40, -1.57f, .5f, .08f, 1); }
    }

    /// The area's hanging lamp, on a thread from whatever ceiling is above.
    public class Lantern : Ent
    {
        readonly UnityEngine.Rendering.Universal.Light2D l; readonly Transform swing; readonly float seed = U.Rand(0, 9); readonly string area; public Lantern(Game g, Marker m) : base(g, MX(m, 20), MY(m, 32), 20, 32, "lantern")
        {
            area = g.look.id; float up = m.args.Length > 0 ? int.Parse(m.args[0]) : 1, bottom = (b.y + b.h) / U.T - up, top = Mathf.Min(room.CeilingAbove(cx, b.y) / U.T, bottom - .6f), len = Mathf.Min(bottom - top + .5f, 24); swing = Kit.Node("swing", tr, new Vector3(0, up + len, 0)); var th = Art.Thread(swing, .06f, Art.Back + 1); th.useWorldSpace = false; th.positionCount = 2; th.SetPositions(new[] { Vector3.zero, new Vector3(0, -len, 0) });
            var bod = Kit.Node("body", swing, new Vector3(0, -len, 0)); var c = g.look.lamp; float s = area == "fray" ? .62f : .9f; var pic = Art.Put(bod, area + "/lamp", Art.Back + 3, Vector2.zero, s, 0, false); float mid = pic.sprite.bounds.center.y * s; var h = Art.Put(bod, "fx/soft", Art.Back + 2, new Vector2(0, mid), 2.6f, 0, false); h.color = c.A(.26f); l = Art.Lamp(bod, c, 1.5f, 6.5f, new Vector2(0, mid)); light = 150;
        }
        public override void Render(float a, float dt) { base.Render(a, dt); swing.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * .9f + seed) * 2.2f); l.intensity = 1.35f + Mathf.PerlinNoise(Time.time * 4, seed) * .4f; }
    }

    /// Things that are only there to be looked at.
    public class Deco : Ent
    {
        readonly List<Rig> rigs = new List<Rig>(); readonly string text; TextMesh word; public Deco(Game g, Marker m) : base(g, m.tx * 32, m.ty * 32, 32, 32, m.j.S("kind", "deco"))
        {
            string k = m.j.S("kind"); int back = Art.Back + 6; Rig R(string id, float dx, int o, float s = 1) { var r = new Rig(tr, "prop/" + id, o, s); r.root.localPosition = new Vector3(dx, 0, 0); rigs.Add(r); return r; }
            float jig = Kit.Hash(m.tx, m.ty, 5); switch (k)
            {
                case "house": { float w = m.j.F("w", 6), hh = m.j.F("h", 5); var r = R("house", w / 2 - .5f, Art.Back - 4 + m.tx % 3); r.root.localScale = new Vector3(w / 4.75f * (jig < .5f ? -1 : 1), hh / 5.2f, 1); Lit(170, null, 1, new Vector2(w / 2 - .5f, hh * .35f)); break; }
                case "fence": { int n = Mathf.Max(1, Mathf.RoundToInt(m.j.F("w", 4) / 5.4f)); for (int i = 0; i < n; i++) R("fence", i * 2.7f + 1, back); break; }
                case "banner": { var r = R("banner", 0, Art.Back + 3); r.root.localPosition = new Vector3(0, 1, 0); if (m.j.Has("color")) r.Tint(Color.Lerp(Color.white, Css(m.j.S("color")), .35f)); break; }
                case "candle": R("candle", 0, back); Lit(120, Palette.Candle, .9f, new Vector2(0, .6f)); break; case "lamppost": R("lamppost", 0, back); Lit(200, null, 1.2f, new Vector2(-.5f, 2.7f)); break;
                default: { var r = R(Rig.Exists("prop/" + k) ? k : "bones", 0, back); if (k is "statue" or "bones" && jig < .5f) r.root.localScale = new Vector3(-1, 1, 1); break; }
            }
            text = m.j.S("text", null);
        }
        public override string Prompt => null;
        public override void Render(float a, float dt)
        {
            base.Render(a, dt); foreach (var r in rigs) r.Pose(dt); if (text == null) return; bool near = Abs(bead.cx - cx) < 70 && Abs(bead.cy - cy) < 70; if (near) g.hud.Sign(text, cx, y - 34);
        }
    }

    /// An invisible place that says something or remembers something, once.
    public class Trigger : Ent
    {
        readonly J j; public Trigger(Game g, Marker m) : base(g, m.tx * 32, m.ty * 32, m.j.F("w", 1) * 32, m.j.F("h", 1) * 32, "trigger") { j = m.j; if (j.Has("flag") && save.Has(j.S("flag"))) dead = true; }
        public override void OnTouch() { if (dead) return; if (j.Has("flag")) save.Set(j.S("flag")); if (j.Has("text")) g.hud.Say(j.S("speaker"), j.Strings("text"), new Talk { lore = j.S("style") == "lore" }); if (j.Has("hint")) g.hud.Banner(j.S("hint"), j.S("desc"), j.F("dur", 4.5f)); if (!j.B("repeat")) dead = true; }
    }
    public class Hint : Ent
    {
        readonly string key, text; public Hint(Game g, Marker m) : base(g, m.tx * 32, m.ty * 32 - 96, int.Parse(m.args[0]) * 32, 128, "hint") { key = m.args[1]; text = m.args[2]; if (save.Has("h_" + key)) dead = true; }
        public override void OnTouch() { if (dead || g.cutscene != null || key == "dash" && !save.Can("dash")) return; dead = true; save.Set("h_" + key); g.hud.Hint(text); }
    }

    /// Locks the room and sends waves. args: flag | wave | wave ...  where a wave is "kind,x,y;kind,x,y"
    public class Ambush : Ent
    {
        readonly Marker m; int wave = -1; float wait; readonly List<Foe> foes = new List<Foe>(); public Ambush(Game g, Marker m) : base(g, m.tx * 32, m.ty * 32 - 200, 64, 232, "ambush") { this.m = m; if (save.Has(m.args[0])) dead = true; }
        public override void Step(float dt)
        {
            if (wave < 0) { if (b.Hits(bead.m.b)) { wave = 0; wait = .9f; g.SetArena(true); g.snd.Play("screech"); g.snd.Music("boss"); } return; } foes.RemoveAll(f => f.dead); if (foes.Count > 0 || (wait -= dt) > 0) return; wave++;
            if (wave >= m.args.Length) { dead = true; g.SetArena(false); save.Set(m.args[0]); save.Write(); g.snd.Play("unlock", 1.3f); g.snd.Music(room.music); g.SlowMo(.35f, .7f); Glint.Burst(g, bead.cx, bead.cy - 120, 18); return; }
            wait = .7f; foreach (var s in m.args[wave].Split(';')) { var p = s.Split(','); var f = Foe.At(g, "fray_" + p[0], int.Parse(p[1]), int.Parse(p[2])); foes.Add(f); g.Add(f); g.fx.Ring(f.cx, f.cy, 50, 6, .35f, Palette.Red); g.fx.Bits(f.cx, f.cy, 10, Palette.Red); }
        }
    }

    /// Hall of Echoes: challenge a boss you have beaten, or a whole string of them.
    public class EchoStatue : Ent
    {
        readonly string boss; readonly Rig rig; readonly SpriteRenderer beaten; readonly bool open; public EchoStatue(Game g, Marker m) : base(g, MX(m, 64), MY(m, 96), 64, 96, "statue")
        { boss = m.j.S("boss"); open = save.Has("boss_" + boss); rig = new Rig(tr, "prop/bossstatue", Art.Prop - 2); if (Art.Has("face/" + boss)) Art.Put(tr, "face/" + boss, Art.Prop - 1, new Vector2(0, 2.06f)).color = open ? Color.white : new Color(.16f, .14f, .22f); if (!open) rig.Tint(new Color(.5f, .48f, .6f)); if (save.echoes.Has(boss)) { beaten = Art.Put(tr, "prop/glint.coin", Art.Prop + 1, new Vector2(0, 3.75f), .8f); } Lit(open ? 120 : 60, null, open ? 1 : .4f, new Vector2(0, 2)); }
        public override string Prompt => open && Near() ? "Challenge" : null; string Name => DB.Bosses.TryGetValue(boss, out var i) ? i.S("name") + ", " + i.S("epithet") : boss;
        public override void Use() => g.hud.Say("Echo Statue", new[] { Name + ".", save.echoes.Has(boss) ? "Its Echo has been bested. It would answer again." : "Its Echo waits to answer you." }, new Talk { lore = true }.Choice("Challenge", () => g.StartEcho(new List<string> { boss }, null)).Choice("Leave"));
        public override void Render(float a, float dt) { base.Render(a, dt); rig.Pose(dt); if (open && Abs(bead.cx - cx) < 60 && Abs(bead.cy - cy) < 80) g.hud.Sign(Name, cx, y - 20); }
    }
    public class Pantheon : Ent
    {
        static readonly string[][] Lists = { null, new[] { "gnarlknot", "mossmother", "brassbeetle", "petalmaw", "glassmoths", "wickwidow", "ossuaryknight", "sporecap" }, new[] { "hush", "gearwright", "choir", "gullet", "brinematron", "vitrius", "cindertwins", "prismwarden" }, new[] { "reflection", "carillon", "galeharrow", "quill", "inkwraith", "gnash", "stingercourt", "rimehorn" }, new[] { "sentinel", "lintking", "hoarder", "rollmasters", "unraveller", "weaver", "selene" } }; static readonly string[] Names = { "", "Pantheon of the Fallen Necklace", "Pantheon of Engines and Tides", "Pantheon of the Keepers", "Pantheon of the Unstrung" };
        readonly int id; readonly Rig rig; public Pantheon(Game g, Marker m) : base(g, MX(m, 64), MY(m, 128), 64, 128, "pantheon") { id = m.j.I("id"); rig = new Rig(tr, "prop/pantheon", Art.Prop - 2); bool on = Open; if (!on) rig.Tint(new Color(.5f, .48f, .6f)); Lit(on ? 170 : 90, null, on ? 1.2f : .5f, new Vector2(0, 2)); }
        bool Open => Array.TrueForAll(Lists[id], b => save.Has("boss_" + b)); public override string Prompt => Near() ? "Enter" : null;
        public override void Use()
        {
            if (!Open) { int n = Array.FindAll(Lists[id], b => save.Has("boss_" + b)).Length; g.hud.Say(Names[id], new[] { $"The door is silent. {n} of the {Lists[id].Length} names inside it have been answered." }, new Talk { lore = true }); return; }
            g.hud.Say(Names[id], new[] { $"{Lists[id].Length} Echoes, one after another. No rest between them.{(save.Has("pantheon" + id + "_clear") ? " You have cleared it before." : "")}" }, new Talk { lore = true }.Choice("Begin", () => g.StartEcho(new List<string>(Lists[id]), id)).Choice("Leave"));
        }
        public override void Render(float a, float dt) { base.Render(a, dt); rig.Pose(dt); }
    }

    /// The snapped end of the thread, over the edge of the world: a place to stop and look.
    public class Vista : Ent
    {
        float t = -1; public Vista(Game g, Marker m) : base(g, m.tx * 32 - 40, m.ty * 32 - 200, 80, 232, "vista") { if (save.Has("vista_fray")) dead = true; }
        public override void OnTouch() { if (t < 0 && bead.m.grounded && !dead) { t = 0; g.cutscene = "vista"; g.cam.focus = new Vector2(cx + 60, cy - 60); g.cam.focusZoom = 1.35f; } }
        public override void Step(float dt) { if (t < 0) return; t += dt; if (t > 4.6f) { dead = true; save.Set("vista_fray"); g.cutscene = null; g.cam.focus = null; } else if (t > .8f && t - dt <= .8f) g.hud.Banner("The world beyond the Fray", "Nineteen kingdoms, and a red thread through every one.", 3.6f); }
    }
}
