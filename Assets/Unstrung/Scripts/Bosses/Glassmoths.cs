using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Lumen & Lacuna: two leaded-glass moths sharing one life. One is a lamp, the other the shadow it throws: wherever the light
    /// falls, the dark strikes from the far side. Every few attacks they spiral together and trade.
    /// At first Bead only sees one, a pretty one, until she turns round. The window behind them turns with the fight: day, night, then an empty frame.
    /// Their own move is that turn: closed up into one moth, gold side to hit, dark side to run from. At the end each has one wing left, and they share.
    [BossId("glassmoths")]
    public class Glassmoths : Boss
    {
        /// One of the sisters. The sim is x, y; she owns a light puppet and a dark one and wears the one that fits her part.
        class Moth
        {
            public int idx, facing = -1; public bool shadow, locked, lockFace; public float x, y, vx, vy, sx, sy, retarget, rest, alpha = 1, tele, flashT, open, flare, spread, fold, aim, fall, blade;
            // eased for the drawing
            public float flap, eOpen, eFlare, eSpread, eFold, eAim, eBlade, eAlpha = 1, squash, turn; public Vector2 shown; public Transform root; public Rig a, b; public UnityEngine.Rendering.Universal.Light2D lamp; public Rig Now => shadow ? b : a;
        }
        class Beam { public char kind; public float x1, y1, x2, y2, w, t, tele, dur; public bool on, dead, warned; public SpriteRenderer pic, pool; }
        class Smear { public SpriteRenderer r; public Vector2 a, b; public float life; public Moth m; }
        readonly Moth[] moths = new Moth[2]; readonly List<Beam> beams = new List<Beam>(); readonly List<Smear> smears = new List<Smear>(); int since, crack; float dark, darkTo, coronaK, coronaOn, riseT, castK, castX; int castDir; bool cast; Vector2 corona; Vector2 riseAt; readonly List<float> rays = new List<float>();
        readonly SpriteRenderer veil, sun, both, shade, peep, rise; readonly SpriteRenderer[] stars = new SpriteRenderer[6], ticks = new SpriteRenderer[22];
        static readonly Color Gold = Palette.Css("#ffe08a"), Violet = Palette.Css("#c58cff"), Ink = Palette.Css("#3a2670"); const string B_ = "boss/glassmoths.";

        public Glassmoths(Game g, Marker m) : base(g, m, new BossCfg { id = "glassmoths", rig = "-", music = "boss_glassmoths", w = 70, h = 60, air = true, noPhysics = true, stagger = 48, staggerWindow = 2.4f, staggerTime = 1.5f, glints = 180, introTime = 2, staged = true, meet = 7.6f, warn = new Color(1, .94f, .78f) })
        {
            if (dead) return; noPhysics = true; trigger = new Box(cx - 420, arena.y, 840, arena.h);
            for (int i = 0; i < 2; i++) { float X = cx + (i == 1 ? 150 : -150); var q = moths[i] = new Moth { idx = i, shadow = i == 1, x = X, y = GY - 215, sx = X, sy = GY - 215, flap = i * 1.7f, facing = i == 1 ? -1 : 1 }; q.root = Kit.Node("moth", g.actors); q.a = new Rig(q.root, "boss/glassmoths", Art.Actor + 3, 1); q.b = new Rig(q.root, "boss/glassmoths_dark", Art.Actor + 2, 1); q.shown = new Vector2(X, q.y); q.lamp = Art.Lamp(q.root, Palette.Css("#ffd98a"), 0, 9); }
            veil = Art.Put(g.actors, "fx/white", Art.Prop - 1, default, 1, 0, false); sun = Art.Put(g.actors, B_ + "corona", Art.Actor + 4, default, 1, 0, false); both = Art.Put(g.actors, B_ + "both", Art.Actor + 5, default, 1, 0, false); shade = Art.Put(g.actors, B_ + "shade", Art.Actor + 1); peep = Art.Put(g.actors, B_ + "peep.glow", Art.Actor + 2, default, 1, 0, false); rise = Art.Put(g.actors, B_ + "rise", Art.Actor + 1); for (int i = 0; i < 6; i++) stars[i] = Art.Put(g.actors, B_ + "stun.glow", Art.Actor + 7, default, .5f, 0, false); for (int i = 0; i < 22; i++) ticks[i] = Art.Put(g.actors, B_ + "shard", Art.Actor + 6, default, .4f, 0, false);
            foreach (var r in new[] { veil, sun, both, shade, peep, rise }) r.enabled = false; foreach (var r in stars) r.enabled = false; foreach (var r in ticks) r.enabled = false; Mid(); Hang();
        }
        public override void Gone() { if (moths[0] == null) return; foreach (var m in moths) Kit.Kill(m.root.gameObject); foreach (var r in new[] { rose, moon, gloom, half }) if (r) Kit.Kill(r.gameObject); foreach (var l in cords) if (l) Kit.Kill(l.gameObject); if (glow) Kit.Kill(glow.gameObject); foreach (var q in panes) Away(q); panes.Clear(); foreach (var q in blades) if (q.r) Kit.Kill(q.r.gameObject); blades.Clear(); foreach (var r in new[] { veil, sun, both, shade, peep, rise }) Kit.Kill(r.gameObject); foreach (var r in stars) Kit.Kill(r.gameObject); foreach (var r in ticks) Kit.Kill(r.gameObject); foreach (var b in beams) Drop(b); foreach (var s in smears) Kit.Kill(s.r.gameObject); beams.Clear(); smears.Clear(); }

        // ================================================================= body
        float GY => groundY; float Hi => arena.x + arena.w; float MidX => arena.x + arena.w / 2; float F => speedMul / 60; Moth Lumen => moths[0].shadow ? moths[1] : moths[0]; Moth Lacuna => moths[0].shadow ? moths[0] : moths[1]; static Color Tint(Moth m) => m.shadow ? Violet : Gold;
        void Mid() { x = (moths[0].x + moths[1].x) / 2 - w / 2; y = (moths[0].y + moths[1].y) / 2 - h / 2; }
        public override IEnumerable<Box> HurtBoxes() { if (one > 0) { yield return new Box(ox - 72, oy - 66, 144, 122); yield break; } foreach (var m in moths) if (m != null && m.alpha > .5f) { yield return new Box(m.x - 46, m.y - 42, 92, 80); if (m.fold < .5f) yield return new Box(m.x - 88, m.y - 66, 176, 62); } }
        public override IEnumerable<Box> HitBoxes() { if (one > 0) { if (mode == "fight" && !stunned && moths[0].open < .5f && (one == 1 ? Cos(spin) < -.35f : cutting)) yield return one == 1 ? new Box(ox - 54, oy - 50, 108, 104) : new Box(ox - 28, oy - 34, 56, 72); } else foreach (var m in moths) if (m != null && m.alpha > .5f && m.open < .5f && !stunned && mode == "fight") yield return m.fold > .5f ? new Box(m.x - 28, m.y - 36, 56, 80) : new Box(m.x - 24, m.y - 30, 48, 62); foreach (var q in hits) yield return q; }
        public override void Hurt(float dmg, int dir, string src)
        {
            if (one == 1 && mode == "fight") { if (Cos(spin) < .1f) { if (spite <= 0) { spite = .5f; WarnCircle(ox, oy, 60, .5f, Violet); Sfx("clink", 1, .7f); } return; } golds++; dmg *= 1.25f; }
            if (hittable && mode == "fight") { Moth m = null; float best = 1e9f; foreach (var q in moths) { float d = Hypot(q.x - bead.cx, q.y - bead.cy); if (q.alpha > .5f && d < best) { best = d; m = q; } } if (m != null) { m.flashT = .1f; m.squash = 1; Sfx("glassHit", .6f, Rand(1, 1.3f)); fx.Bits(m.x, m.y, 5, Tint(m), 300); if (!m.locked) { m.vx += dir * 90; m.vy -= 40; } } } base.Hurt(dmg, dir, src); if (!torn && phase >= 3 && mode == "fight" && hp <= maxHp * .16f && one == 0 && hittable) { torn = true; Interrupt(Share()); }
        }
        // ================================================================= waking
        /// Asleep on a thread: one moth, a pretty one. The shadow under her has its eyes open.
        protected override void Idle(float dt)
        {
            var L = moths[0]; var D = moths[1]; L.locked = D.locked = true; L.x = D.x = MidX; L.y = D.y = GY - 150 + Sin(anim * .9f) * 4; L.sx = L.x; L.sy = L.y; L.fold = .8f; D.alpha = 0; D.eAlpha = 0; D.shown = new Vector2(D.x, D.y); cast = true; castX = L.x; castDir = bead.cx < L.x ? -1 : 1;
        }
        float homeX, homeY; int ds; bool parted;
        protected override void OnStart() { homeX = moths[0].x; homeY = moths[0].y; ds = bead.cx < MidX ? 1 : -1; moths[0].locked = moths[1].locked = true; moths[1].alpha = 0; }
        void Coin(float X, float Y) { if (one != 1) { one = 1; drive = true; spin = 0; moths[0].alpha = moths[1].alpha = 1; } ox = X; oy = Y; foreach (var m in moths) { m.fold = 0; m.x = X; m.y = Y; } }
        /// One moth comes apart into two.
        void Part(float push)
        {
            one = 0; drive = false; parted = true; cast = false; foreach (var m in moths) { m.alpha = 1; m.locked = m.lockFace = false; m.fold = 0; int s = m == Lumen ? -1 : 1; if (mode == "intro") s = m == Lumen ? ds : -ds; m.x = ox + s * 30; m.y = oy; m.vx = s * push; m.vy = -160; m.shown = new Vector2(m.x, m.y); m.squash = 1; fx.Bits(m.x, m.y, 14, Tint(m), 420); Station(m, m.x + s * 210, GY - (m.shadow ? 230 : 280), 1.4f); }
            fx.Ring(ox, oy, 10, 210, .6f, Gold); fx.Ring(ox, oy, 10, 150, .5f, Violet);
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float a) => t > a && t - dt <= a; var L = moths[0]; var D = moths[1];
            if (Met)
            {
                if (t < .4f) { Idle(dt); return; } if (t < 1.05f) { float k = (t - .4f) / .65f; Coin(homeX, homeY - 40 * k); spin = 3 * PI * k * k; if (k > .5f) Mood("#c9b2ff", .9f, .3f); } else if (!parted) { spin = PI; Part(420); Mood("#fff2da", 1, .8f); Sfx("glassHit", 1, .8f); Shake(5, .3f); foreach (var m in moths) m.spread = m.flare = 1; } if (t > 1.7f) foreach (var m in moths) m.spread = m.flare = 0; return;
            }
            float bx = bead.cx, by = bead.cy; if (t > .9f && t < 6.4f) bead.m.facing = L.x < bx ? -1 : 1;
            if (t < .75f) Idle(dt); if (At(.4f)) Sfx("tick", .5f, 1.5f); if (At(.75f)) { L.fold = 0; L.squash = 1; cast = false; Sfx("glassHit", .35f, 1.5f); Mood("#ffeec4", 1, 1.4f); }
            // she wakes, sees Bead, and dances once round it and a half
            if (t >= .75f && t < 3.6f) { float k = (t - .75f) / 2.85f, e = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .75f) / 1.1f)), a = (ds > 0 ? 0 : PI) - ds * k * TAU * 1.5f; L.locked = true; float px = L.x; L.x = Lerp(homeX, bx + Cos(a) * 165, e); L.y = Lerp(homeY, Min(GY - 90, by - 105 + Sin(a) * 62), e); L.vx = (L.x - px) / Max(dt, .001f) * .4f; L.flare = .6f; if (Rnd() < .5f) fx.Spark(L.x + Rand(-60, 60), L.y + Rand(-20, 40), 1, Gold, 40, 1.57f, 1, .1f, 1.2f); }
            foreach (var (a, pitch) in new[] { (1.1f, 1.3f), (1.7f, 1.5f), (2.3f, 1.4f), (2.9f, 1.7f) }) if (At(a)) Sfx("glassHit", .28f, pitch); if (At(2.45f) && bead.m.grounded) { bead.m.vy = -345; bead.Impulse(.76f, 1.3f); Sfx("jump"); }
            // she settles in front of it. Behind the light there is a long shadow, and it looks up
            float fx0 = Clamp(bx + ds * 150, arena.x + 120, Hi - 120), fy = GY - 104; if (t >= 3.6f && t < 4.5f) { L.x = Lerp(L.x, fx0, U.Damp(7, dt)); L.y = Lerp(L.y, fy, U.Damp(7, dt)); L.vx = 0; L.flare = 1; cast = t > 3.8f; castX = L.x; castDir = -ds; }
            // then she turns round
            if (t >= 4.5f && t < 6.4f) { Coin(Lerp(L.x, fx0, .1f), Lerp(L.y, fy, .1f)); cast = true; castX = ox; castDir = -ds; float k = Mathf.Clamp01((t - 4.5f) / 1.45f); int n0 = Mathf.FloorToInt(spin / PI + .5f); spin = 5 * PI * k * k; int n1 = Mathf.FloorToInt(spin / PI + .5f); if (n1 != n0) { Sfx("glassHit", .3f + n1 * .06f, 1.5f - n1 * .17f); Mood(n1 % 2 == 1 ? "#b59cf2" : "#ffeec4", n1 >= 5 ? .8f : .95f, .16f); } foreach (var m in moths) m.flare = 0; }
            if (t >= 6.4f && !parted) { spin = PI; Part(560); Reveal(); Mood("#fff2da", 1, 1); g.cam.Punch(1); Shake(6, .4f); Sfx("glassHit", 1, .8f); foreach (var m in moths) m.spread = m.flare = 1; } if (t > 7.2f) foreach (var m in moths) m.spread = m.flare = 0;
            g.cam.focus = t < .9f ? new Vector2(Lerp(bx, homeX, .6f), GY - 130) : new Vector2(Lerp(bx, one == 1 ? ox : L.x, .35f), GY - (t < 6.4f ? 110 : 170)); g.cam.focusZoom = t < 6.4f ? .62f : .9f; if (t > 7.45f) g.cam.focus = null;
        }
        protected override void OnInterrupt()
        {
            foreach (var m in moths) { m.locked = m.lockFace = false; m.alpha = 1; m.flare = m.spread = m.open = m.fold = m.aim = m.blade = m.tele = 0; m.vx *= .3f; m.vy *= .3f; m.y = Min(m.y, GY - 40); } if (one == 1) Part(260); drive = cutting = false; if (one == 2) { foreach (var m in moths) m.locked = true; oxT = ox; oyT = oy; } foreach (var q in blades) if (q.t < q.tele) q.t = 99; spite = 0; foreach (var b in beams) if (!b.on) b.dead = true; cast = false; coronaOn = 0; rays.Clear(); darkTo = 0; noStagger = false;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("glassHit", 1.4f, .7f); Sfx("bossHit"); g.SlowMo(.3f, .3f); Shake(7); oxT = ox; oyT = GY - 58; foreach (var m in moths) { m.open = 1; Station(m, m.x, GY - 58, 2); m.rest = 2; fx.Bits(m.x, m.y, 16, Tint(m), 380); } yield return .35f; foreach (var m in moths) fx.Dust(m.x, GY, 6, look.dust, 160); Sfx("land"); yield return cfg.staggerTime; stunned = false; foreach (var m in moths) Wake(m); yield return .3f;
        }
        protected override void OnPhase(int n) { crack = n - 1; speedMul *= 1.07f; Sfx("bossRoar", .9f, 1.2f); Sfx("crystalBreak"); g.SlowMo(.3f, .35f); g.cam.Punch(1); Shake(7, .5f); Interrupt(n == 2 ? Nightfall() : Empty()); foreach (var m in moths) { fx.Ring(m.x, m.y, 10, 200, .6f, Tint(m)); fx.Bits(m.x, m.y, 22, Tint(m), 520, -1.57f, TAU, .32f, 1.1f); Dress(m); } Chain(n == 2 ? "turn" : "eclipse"); }
        /// Panes fall out of the lead as they are beaten.
        void Dress(Moth m) { foreach (var (r, k) in new[] { (m.a, "L."), (m.b, "D.") }) foreach (Transform t in r.root) { if (!t.name.StartsWith(B_ + k)) continue; string n = t.name.Substring((B_ + k).Length); string to = n == "fore" ? crack > 1 ? "foreC" : "foreB" : n == "hind" && crack > 1 ? "hindC" : n == "head" ? crack > 1 ? "headC" : "headB" : null; if (to != null) t.GetComponent<SpriteRenderer>().sprite = Art.Get(B_ + k + to); } }
        protected override void OnDeath() { foreach (var b in beams) b.dead = true; OnInterrupt(); gloomTo = 0; if (one == 2) { one = 0; moths[0].x = ox - 24; moths[1].x = ox + 24; foreach (var m in moths) { m.y = oy; m.shown = new Vector2(m.x, m.y); } fx.Ring(ox, oy, 10, 200, .7f, Palette.Bone); } int left = moths[0].x <= moths[1].x ? 0 : 1; foreach (var m in moths) { m.locked = true; m.open = 1; m.vy = -140; m.vx = (m.idx == left ? -1 : 1) * Lerp(230, 40, Mathf.Clamp01(Abs(moths[0].x - moths[1].x) / 280)); fx.Bits(m.x, m.y, 30, Tint(m), 520, -1.57f, TAU, .34f, 1.3f); } g.cam.focus = new Vector2(cx, GY - 130); g.cam.focusZoom = .9f; }
        protected override void OnFinish() { g.cam.focus = null; if (lost) foreach (var m in moths) foreach (Transform t in m.Now.root) if ((t.name.Contains(".fore") || t.name.Contains(".hind")) && t.localScale.x < 0 == m.shadow) t.gameObject.SetActive(false); foreach (var m in moths) { m.Now.Scatter(g, m.x, m.y, 0); fx.Bits(m.x, m.y, 26, Tint(m), 460); fx.Ring(m.x, m.y, 14, 170, .7f, Tint(m)); m.root.gameObject.SetActive(false); } over = true; fx.Scrap(bare ? moon : moon.enabled ? moon : rose, 0); if (half) half.enabled = false; foreach (var q in panes) { fx.Bits(q.x, q.y, 14, Gold, 240); Away(q); } panes.Clear(); g.hud.Banner("The lamp goes out", "And the shadow goes with it."); }

        public override void Step(float dt) { base.Step(dt); if (moths[0] != null && !dead) Animate(dt); }
        void Animate(float dt)
        {
            Room_(dt); dark += (darkTo - dark) * U.Damp(3, dt); if (one > 0 && mode != "dying") One(dt); foreach (var m in moths)
            {
                if (m.tele > 0) m.tele -= dt; m.flashT -= dt; m.squash = Max(0, m.squash - dt * 5); if (mode == "dying") { m.vy = Min(m.vy + 420 * dt, 260); m.vx *= .985f; m.x += m.vx * dt; m.y = Min(m.y + m.vy * dt, GY - 50); continue; }
                if (mode == "fight" && !m.locked) { m.retarget -= dt; m.rest -= dt; if (m.retarget <= 0 && m.rest <= 0) PickStation(m); }
                if (!m.locked) { float wob = m.open > .5f || mode == "dormant" ? 0 : Sin(anim * 1.3f + m.idx * 2) * 18, ax = (m.sx + wob - m.x) * 7 - m.vx * 4.2f, ay = (m.sy + Sin(anim * 2.1f + m.idx) * (m.open > .5f ? 4 : 10) - m.y) * 7 - m.vy * 4.2f; float pull = m.open > .5f ? 2.4f : 1; m.vx += ax * pull * dt; m.vy += ay * pull * dt; m.x += m.vx * dt; m.y += m.vy * dt; }
                if (mode == "dormant" || mode == "intro" && m.alpha < .5f) { Mid(); if (mode == "dormant") continue; } m.x = Clamp(m.x, arena.x + 40, Hi - 40); m.y = Clamp(m.y, arena.y + 40, GY - 26); if (mode != "dormant" && !m.lockFace) m.facing = bead.cx < m.x ? -1 : 1; if (mode != "dormant" && Rnd() < .14f * m.alpha) { if (m.shadow) fx.Bits(m.x + Rand(-70, 70), m.y + Rand(-10, 60), 1, Ink, 40, 1.57f, 1, .2f, 1); else fx.Spark(m.x + Rand(-80, 80), m.y + Rand(-30, 50), 1, Gold, 30, -1.57f, 1, .09f, 1); }
            }
            if (mode == "fight") { var p = moths[0].locked || !moths[1].locked && moths[0].retarget > moths[1].retarget ? moths[0] : moths[1]; var o = moths[1 - p.idx]; float gx = o.x - p.x; if (!o.locked && (o.retarget < 2.3f || o.open > .5f) && p.alpha > .5f && Abs(gx) < 250 && Abs(o.y - p.y) < 200) { int s = gx < 0 ? -1 : 1; if (p.x + s * 250 > Hi - 50) s = -1; else if (p.x + s * 250 < arena.x + 50) s = 1; o.sx = p.x + s * 260; o.vx += s * 900 * dt; } }
            Mid(); foreach (var b in beams)
            {
                b.t += dt * speedMul; if (b.t < 0) continue; if (!b.warned) { b.warned = true; if (b.kind == 'v') Warn(b.x1 - b.w / 2, b.y1, b.w, b.y2 - b.y1, b.tele); else if (b.kind == 'h') Warn(b.x1, b.y1 - b.w / 2, b.x2 - b.x1, b.w, b.tele); else WarnLine(b.x1, b.y1, b.x2, b.y2, b.w, b.tele); }
                if (!b.on && b.t >= b.tele) { b.on = true; Sfx("laser", .9f, b.kind == 'v' ? 1.1f : .8f); Shake(3, .15f); b.pic = Art.Put(g.actors, B_ + "beam", Art.Actor + 1, default, 1, 0, false); if (b.kind != 'h' && b.y2 > GY - 4) b.pool = Art.Put(g.actors, B_ + "pool", Art.Actor + 2, U.W(b.x2, GY - 2), 1, 0, false); }
                if (b.on) { if (mode == "fight") Burn(b); if (b.y2 > GY - 4 && b.kind != 'h' && Rnd() < .6f) fx.Spark(b.x2, GY - 4, 1, Gold, 300, -1.57f, 2, .11f, .4f); if (b.t > b.tele + b.dur) b.dead = true; } if (mode != "fight") b.dead = true;
            }
            foreach (var b in beams) if (b.dead) Drop(b); beams.RemoveAll(b => b.dead);
        }
        void Drop(Beam b) { if (b.pic) Kit.Kill(b.pic.gameObject); if (b.pool) Kit.Kill(b.pool.gameObject); }
        void Burn(Beam b) { if (b.kind == 'v') { hits.Add(new Box(b.x1 - b.w / 2, b.y1, b.w, b.y2 - b.y1)); return; } if (b.kind == 'h') { hits.Add(new Box(b.x1, b.y1 - b.w / 2, b.x2 - b.x1, b.w)); return; } float L = Hypot(b.x2 - b.x1, b.y2 - b.y1), s = b.w * .8f; int n = Mathf.CeilToInt(L / s); for (int i = 0; i <= n; i++) { float k = i / (float)n; hits.Add(new Box(Lerp(b.x1, b.x2, k) - s / 2, Lerp(b.y1, b.y2, k) - s / 2, s, s)); } }

        void PickStation(Moth m) { var o = moths[1 - m.idx]; int side = o.sx < bead.cx ? 1 : -1; if (Rnd() < .25f) side = -side; m.sx = Clamp(bead.cx + side * (Rnd() < .3f ? Rand(400, 560) : Rand(190, 330)), arena.x + 70, Hi - 70); m.sy = GY - (m.shadow ? Rand(175, 235) : Rand(230, 290)); m.retarget = Rand(1.1f, 1.8f); }
        void Station(Moth m, float X, float Y, float hold = 1.5f) { m.sx = Clamp(X, arena.x + 60, Hi - 60); m.sy = Clamp(Y, arena.y + 50, GY - 40); m.retarget = hold; }
        static bool There(Moth m) => Hypot(m.sx - m.x, m.sy - m.y) < 30;
        IEnumerator Settle(Moth m, float T = 1) { for (float t = 0; t < T && !There(m); t += 1 / 60f) yield return null; } IEnumerator SettleBoth(float T = 1) { for (float t = 0; t < T && !(There(moths[0]) && There(moths[1])); t += 1 / 60f) yield return null; }
        /// Spent: she sinks low and flutters weakly. An opening.
        void Daze(Moth m, float time) { m.locked = m.lockFace = false; m.open = 1; m.alpha = 1; m.spread = m.fold = m.aim = m.blade = m.flare = 0; Station(m, m.x, GY - 62, time + .3f); m.rest = time + .3f; } void Wake(Moth m) { m.open = 0; m.rest = m.retarget = 0; }
        void Trail(Moth m, float fromX, float fromY) { var r = Art.Put(g.actors, B_ + "streak", Art.Actor + 1); r.sharedMaterial = Art.Unlit; if (!m.shadow) r.color = Palette.Css("#ffd070"); smears.Add(new Smear { r = r, a = new Vector2(fromX, fromY), b = new Vector2(m.x, m.y), life = .35f, m = m }); }
        void EndTrail(Moth m) { foreach (var s in smears) if (s.m == m) s.m = null; }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            bool sw = since > 5; if (torn) { yield return new Attack("halves", Halves, 2); yield return new Attack("cut", Cut, 1.8f); yield break; } System.Func<IEnumerator> N(System.Func<IEnumerator> f) => () => { since++; return f(); }; float W(float w) => sw ? 0 : w; yield return new Attack("swap", Swap, sw ? 50 : 0);
            yield return new Attack("pillars", N(Pillars), W(1.8f)); yield return new Attack("prism", N(Prism), W(1.8f)); yield return new Attack("beam", N(WallBeam), W(1.5f)); yield return new Attack("dash", N(Dash), W(2.2f)); yield return new Attack("step", N(ShadowStep), W(2.4f)); yield return new Attack("refract", N(Refract), W(2.2f), () => phase > 1); yield return new Attack("pincer", N(Pincer), W(2.2f), () => phase > 1); yield return new Attack("eclipse", N(Eclipse), W(1.6f), () => phase > 2); yield return new Attack("turn", N(Turn), W(1.9f), () => phase > 1);
        }

        void PushPillars(int waves, float delay = 0) { for (int q = 0; q < waves; q++) { float at = bead.cx + (q % 2 == 1 ? 95 : 0) + Rand(-20, 20); for (int k = -3; k <= 3; k++) { float X = at + k * 190; if (X < arena.x + 20 || X > Hi - 20) continue; beams.Add(new Beam { kind = 'v', x1 = X, x2 = X, y1 = room.CeilingAbove(X, GY - 60), y2 = GY, w = 46, t = -q * .75f - delay, tele = .75f, dur = .35f }); } } }
        IEnumerator Pillars()
        {   // columns from the roof, in waves: stand in the gaps
            var L = Lumen; Station(L, bead.cx + Rand(-120, 120), GY - 300, 2.5f); L.tele = .8f; L.spread = L.flare = 1; Sfx("charge"); int n = Min3(phase); PushPillars(n); for (int i = 0; i < n; i++) { yield return .75f; L.squash = 1; } yield return .6f; L.spread = L.flare = 0; yield return .5f;
        }
        static int Min3(int n) => n > 3 ? 3 : n;
        IEnumerator Prism()
        {   // aimed shards of light: Bonk them back
            var L = Lumen; Station(L, bead.cx + (L.x < bead.cx ? -280 : 280), GY - 220, 2.5f); yield return Settle(L, .6f); L.tele = .6f; L.spread = L.flare = 1; Sfx("charge", 1, 1.2f); var c = WarnCircle(L.x, L.y + 20, 46, .6f); for (float t = 0; t < .6f; t += F) { c.x = L.x; c.y = L.y + 20; yield return null; } int volleys = phase > 1 ? 2 : 1;
            for (int v = 0; v < volleys; v++) { Sfx("glassHit"); L.squash = 1; L.vy -= 60; for (int i = -2; i <= 2; i++) FireAt(L.x, L.y + 20, 330, new Opt { art = B_ + "shard", r = 14, life = 3.5f, offset = i * .2f + (v > 0 ? .1f : 0), parry = true, parryDmg = 12 }); fx.Ring(L.x, L.y + 20, 6, 80, .3f, Gold); fx.Spark(L.x, L.y + 20, 12, Gold, 420); yield return .45f; }
            L.spread = L.flare = 0; if (phase > 1 && Rnd() < .45f) { yield return .2f; Chain("step"); yield break; } yield return .6f;
        }
        IEnumerator WallBeam()
        {   // a beam from her to the far wall, low (jump it) or high (stay down)
            var L = Lumen; int side = bead.cx < MidX ? 1 : -1; float wx = Clamp(bead.cx + side * 430, arena.x + 60, Hi - 60); bool low = Rnd() < .55f; int n = phase > 1 ? 2 : 1; Station(L, wx, GY - 240, 3); yield return Settle(L, .8f);
            for (int i = 0; i < n; i++)
            {
                float Y = low ? GY - 30 : GY - 104; Station(L, wx, low ? GY - 66 : Y - 14, 3); yield return Settle(L, .6f); float T = i > 0 ? .6f : .8f; L.tele = T; L.spread = L.flare = 1; Sfx("charge", 1, low ? .8f : 1.1f); beams.Add(new Beam { kind = 'h', x1 = side > 0 ? arena.x : L.x, x2 = side > 0 ? L.x : Hi, y1 = Y, y2 = Y, w = 34, tele = T, dur = .42f }); yield return T; L.squash = 1; yield return .45f; low = !low;
            }
            L.spread = L.flare = 0; L.rest = .6f; yield return .4f;
        }
        IEnumerator Fade(Moth m, float to, int frames) { float a = m.alpha; for (int k = 1; k <= frames; k++) { m.alpha = Lerp(a, to, k / (float)frames); yield return null; } }
        IEnumerator Dash()
        {   // she blinks out, picks a line through you, and cuts along it. Then she is winded.
            var D = Lacuna; D.locked = true; float px = D.x, py = D.y;
            for (int i = 0; i < phase; i++)
            {
                Sfx("phase", .9f, 1.2f); fx.Bits(D.x, D.y, 12, Ink, 260); yield return Fade(D, .06f, 16); float right = Hi - bead.cx, left = bead.cx - arena.x; int side = right > left ? 1 : -1; D.x = Clamp(bead.cx + side * Rand(280, 340), arena.x + 50, Hi - 50); D.y = Clamp(bead.cy - Rand(60, 150), arena.y + 50, GY - 70); D.vx = D.vy = 0; D.shown = new Vector2(D.x, D.y);
                float an = Atan2(Min(bead.cy, GY - 58) - D.y, bead.cx - D.x), c = Cos(an), s = Sin(an), L = 780; if (s > .05f) L = Min(L, (GY - 56 - D.y) / s); WarnLine(D.x, D.y, D.x + c * (L + 20), D.y + s * (L + 20), 56, .62f, Violet); D.tele = .6f; D.aim = Turned(an); D.blade = .5f; D.lockFace = true; yield return Fade(D, 1, 12); yield return .42f;
                Sfx("dash", 1.2f); Sfx("slash", .9f, 1.2f); D.fold = 1; D.blade = 1; px = D.x; py = D.y; Trail(D, px, py); for (float d = 0; d < L;) { float st = 980 * F; D.x += c * st; D.y += s * st; d += st; fx.Bits(D.x, D.y, 1, Ink, 60, 0, TAU, .24f, .5f); if (D.x < arena.x + 40 || D.x > Hi - 40 || D.y > GY - 50 || D.y < arena.y + 40) break; yield return null; }
                EndTrail(D); D.fold = D.aim = D.blade = 0; D.lockFace = false; D.vx = c * 200; D.vy = s * 200; if (D.y > GY - 70) { fx.Dust(D.x, GY, 6, look.dust, 200); Sfx("clink"); } yield return .22f;
            }
            Daze(D, 1.2f); if (phase > 1 && Rnd() < .5f) { PushPillars(1, .15f); Lumen.tele = .8f; } yield return 1.2f; Wake(D);
        }
        /// How far to roll so that her head leads along this sim angle (degrees, counter-clockwise), going the short way.
        static float Turned(float a) => Mathf.DeltaAngle(90, -a * Mathf.Rad2Deg);
        IEnumerator ShadowStep()
        {   // Lumen flares on one flank, your shadow stretches the other way, and Lacuna comes up out of it: move toward the light
            var L = Lumen; var D = Lacuna; int side = Rnd() < .5f ? -1 : 1; if (bead.cx + side * 300 < arena.x + 80 || bead.cx + side * 300 > Hi - 80) side = -side; Station(L, bead.cx + side * 300, GY - 240, 3); yield return Settle(L, .7f); L.flare = L.spread = 1; L.tele = 1; Sfx("charge");
            D.locked = true; Sfx("phase", 1, .8f); D.fold = 1; float y0 = D.y; for (int k = 0; k < 16; k++) { D.alpha = 1 - k / 16f * .97f; D.y += 5; yield return null; } D.alpha = .02f; cast = true; castDir = -side; castX = -1; int n = phase > 2 ? 2 : 1;
            for (int q = 0; q < n; q++)
            {
                if (q > 0) { cast = true; castDir = -side; castX = -1; L.flare = 1; } yield return .5f; float X = Clamp(bead.cx - side * 26, arena.x + 50, Hi - 50); Warn(X - 44, GY - 230, 88, 230, .45f, Violet); castX = X; Sfx("warn", .7f, .7f); yield return .45f; cast = false;
                D.x = X; D.y = GY - 50; D.shown = new Vector2(X, D.y); D.alpha = 1; D.fold = 1; D.blade = 1; D.squash = 0; Sfx("slash", 1.3f, .8f); Sfx("thrust"); Shake(7, .2f); g.cam.Kick(0, -5); riseAt = new Vector2(X, GY); riseT = .42f; fx.Bits(X, GY - 6, 20, Ink, 560, -1.57f, .9f, .3f, .8f); fx.Spark(X, GY - 10, 10, Violet, 700, -1.57f, .5f);
                for (float t = 0; t < .18f; t += 1 / 60f) { D.y = Lerp(GY - 50, GY - 230, t / .18f); float top = Min(D.y - 30, GY - 60); hits.Add(new Box(X - 38, top, 76, GY - top)); yield return null; } if (q < n - 1) { side = -side; Station(L, bead.cx + side * 300, GY - 240, 3); yield return Fade(D, .02f, 10); yield return .15f; }
            }
            L.flare = L.spread = 0; D.fold = D.blade = 0; D.locked = false; Station(D, D.x, GY - 220, 1.2f); if (phase > 1 && Rnd() < .5f) { yield return .3f; Chain("dash"); yield break; } yield return .8f;
        }
        IEnumerator Refract()
        {   // Lumen fires into Lacuna's glass, which splits the beam into a fan of rays
            var L = Lumen; var D = Lacuna; float dx = Clamp(bead.cx + Rand(-60, 60), arena.x + 200, Hi - 200), dy = GY - 285; int side = dx < MidX ? 1 : -1; Station(D, dx, dy, 4); Station(L, Clamp(dx + side * 420, arena.x + 70, Hi - 70), dy + 20, 4); yield return SettleBoth(1); L.locked = D.locked = true; L.vx = L.vy = D.vx = D.vy = 0; D.spread = L.spread = L.flare = 1; L.tele = .75f; D.tele = 1.1f; Sfx("charge");
            int n = phase > 2 ? 5 : 3; float sp = phase > 2 ? 150 : 200, off = Rand(-40, 40); const float t1 = .75f, t2 = .4f; beams.Add(new Beam { kind = 's', x1 = L.x, y1 = L.y + 20, x2 = D.x, y2 = D.y, w = 28, tele = t1, dur = t2 + .5f }); for (int i = 0; i < n; i++) beams.Add(new Beam { kind = 's', x1 = D.x, y1 = D.y, x2 = Clamp(D.x + (i - (n - 1) / 2f) * sp + off, arena.x + 20, Hi - 20), y2 = GY, w = 32, tele = t1 + t2, dur = .45f });
            yield return t1; Sfx("glassHit"); D.flashT = .08f; D.squash = 1; fx.Ring(D.x, D.y, 10, 120, .35f, Gold); fx.Bits(D.x, D.y, 8, Violet, 300); yield return t2; D.squash = 1; yield return .5f; Daze(L, 1.3f); Daze(D, 1.3f); yield return 1.3f; Wake(L); Wake(D); yield return .2f;
        }
        IEnumerator Pincer()
        {   // both dive along crossing lines, one after the other, then lie dazed
            int first = Rnd() < .5f ? 0 : 1; Moth a = moths[first], b = moths[1 - first]; Station(a, bead.cx - 360, GY - 290, 4); Station(b, bead.cx + 360, GY - 290, 4); yield return SettleBoth(1); var two = new[] { a, b }; foreach (var m in moths) { m.locked = m.lockFace = true; m.tele = .8f; m.vx = m.vy = 0; m.blade = .5f; } Sfx("charge"); var lines = new Fx.LineWarning[2]; var ends = new Vector2[2]; for (int i = 0; i < 2; i++) lines[i] = WarnLine(two[i].x, two[i].y, two[i].x, two[i].y, 60, .9f, Tint(two[i])); float tx = bead.cx, ty = bead.cy;
            for (float t = 0; t < .9f; t += F) { if (t < .6f) { tx = bead.cx; ty = GY - 58; } for (int i = 0; i < 2; i++) { var m = two[i]; float an = Atan2(ty - m.y, tx + (i > 0 ? 24 : -24) - m.x), len = Max(60, (GY - 58 - m.y) / Max(.2f, Sin(an))); ends[i] = new Vector2(m.x + Cos(an) * len, m.y + Sin(an) * len); lines[i].b = ends[i] + new Vector2(Cos(an), Sin(an)) * 20; m.aim = Turned(an); } yield return null; }
            for (int i = 0; i < 2; i++)
            {
                var m = two[i]; if (i > 0) yield return .24f; Sfx("dash", 1.2f, i > 0 ? 1.15f : 1); m.fold = m.blade = 1; float x0 = m.x, y0 = m.y, T = Hypot(ends[i].x - x0, ends[i].y - y0) / 1150; Trail(m, x0, y0); for (float t = 0; t < T; t += F) { float k = Min(1, t / T); m.x = Lerp(x0, ends[i].x, k * k); m.y = Lerp(y0, ends[i].y, k * k); yield return null; }
                m.x = ends[i].x; m.y = ends[i].y; EndTrail(m); Sfx("glassHit", 1.2f); Shake(6, .2f); g.cam.Kick(0, 4); fx.Bits(m.x, GY - 6, 16, Tint(m), 420, -1.57f, 2); fx.Dust(m.x, GY, 8, look.dust, 220);
            }
            yield return .15f; foreach (var m in moths) Daze(m, 1.3f); a.sx = Max(arena.x + 60, a.sx - 110); b.sx = Min(Hi - 60, b.sx + 110); yield return 1.3f; foreach (var m in moths) Wake(m); yield return .2f;
        }
        IEnumerator Eclipse()
        {   // they merge overhead, the loft goes dark, and rings of light pour out with a turning gap
            var L = Lumen; var D = Lacuna; float X = Clamp(bead.cx, arena.x + 300, Hi - 300), Y = GY - 256; noStagger = true; foreach (var m in moths) { m.locked = true; m.alpha = 1; m.spread = 1; m.tele = 1.4f; } Sfx("charge", 1.2f, .7f); float lx = L.x, ly = L.y, dx = D.x, dy = D.y;
            for (float t = 0; t < .9f; t += F) { float k = t / .9f, e = k * k * (3 - 2 * k), sp = (1 - e) * 60; L.x = Lerp(lx, X, e) + Cos(k * 9) * sp * k; L.y = Lerp(ly, Y, e) + Sin(k * 9) * sp * k; D.x = Lerp(dx, X, e) - Cos(k * 9) * sp * k; D.y = Lerp(dy, Y, e) - Sin(k * 9) * sp * k; yield return null; }
            D.aim = 180; L.x = D.x = X; L.y = D.y = Y; darkTo = 1; Sfx("phase", 1.4f, .6f); Sfx("bossRoar", .9f, .7f); Shake(8, .6f); g.cam.Punch(1); fx.Ring(X, Y, 40, 420, .8f, Gold); corona = new Vector2(X, Y); coronaOn = 1; const int rings = 4, N = 22, gapN = 3; float gapA = Atan2(bead.cy - Y, bead.cx - X), step = TAU / N;
            for (int r = 0; r < rings; r++)
            {
                if (r > 0) gapA += (Rnd() < .5f ? -1 : 1) * Rand(.32f, .45f); gapA = Clamp(gapA, .5f, PI - .5f); rays.Clear(); for (int i = 0; i < N - gapN; i++) rays.Add(gapA + step * (gapN / 2f + .5f) + i * step); float T = r > 0 ? .55f : .85f; for (float t = 0; t < T; t += F) { coronaK = t / T; yield return null; }
                Sfx("glassHit", 1.1f, r % 2 == 1 ? 1.2f : 1); Shake(3, .1f); foreach (var a in rays) Fire(X + Cos(a) * 60, Y + Sin(a) * 60, Cos(a) * 220, Sin(a) * 220, new Opt { art = B_ + (r % 2 == 1 ? "umbra" : "shard"), r = 10, life = 3, ignoreWalls = true }); fx.Ring(X, Y, 50, 170, .4f, r % 2 == 1 ? Violet : Gold); rays.Clear(); coronaK = 0; yield return .25f;
            }
            yield return .4f; coronaOn = 0; darkTo = 0; Sfx("crystalBreak", 1.2f); Shake(8, .4f); fx.Bits(X, Y, 24, Gold, 480); fx.Bits(X, Y, 24, Violet, 480); L.vx = -160; D.vx = 160; Daze(L, 1.6f); Daze(D, 1.6f); Station(L, X - 140, GY - 62, 1.9f); Station(D, X + 140, GY - 62, 1.9f); noStagger = false; yield return 1.6f; Wake(L); Wake(D); yield return .2f;
        }
        IEnumerator Swap()
        {   // they spiral together and trade light for shadow
            since = 0; float X = Clamp(bead.cx, arena.x + 200, Hi - 200), Y = GY - 270; foreach (var m in moths) { m.locked = true; m.alpha = 1; m.tele = 1.4f; m.open = 0; m.spread = .6f; m.flare = .6f; } Sfx("charge", 1, 1.3f); float a = Atan2(moths[0].y - Y, moths[0].x - X); var from = new[] { new Vector2(moths[0].x, moths[0].y), new Vector2(moths[1].x, moths[1].y) }; const float T = 1.2f, R = 96; if (phase > 1) WarnCircle(X, Y, 100, T);
            for (float t = 0; t < T; t += F) { a += .06f * speedMul * (1 + t); float k = Min(1, t / .5f), rr = R * (1 - .55f * Mathf.Clamp01((t - .7f) / .5f)); k = k * k * (3 - 2 * k); for (int i = 0; i < 2; i++) { var m = moths[i]; m.x = Lerp(from[i].x, X + Cos(a + i * PI) * rr, k); m.y = Lerp(from[i].y, Y + Sin(a + i * PI) * rr * .6f, k); } if (Rnd() < .6f) fx.Spark(X + Rand(-R, R), Y + Rand(-50, 50), 1, Rnd() < .5f ? Gold : Violet, 120, -1.57f, TAU, .12f, .5f); yield return null; }
            Sfx("glassHit", 1.3f); Sfx("phase"); Shake(5, .3f); g.HitStop(.04f); fx.Ring(X, Y, 20, 280, .6f, Palette.Bone); foreach (var m in moths) { m.shadow = !m.shadow; m.flashT = .16f; m.squash = 1; m.spread = m.flare = 0; fx.Bits(m.x, m.y, 14, Tint(m), 380); }
            if (phase > 1) { const int n = 16; float ga = Atan2(bead.cy - Y, bead.cx - X) + Rand(-.3f, .3f); for (int i = 0; i < n; i++) { float an = ga + (i + 1.5f) / (n + 2) * TAU; Fire(X, Y, Cos(an) * 190, Sin(an) * 190, new Opt { art = B_ + (i % 2 == 1 ? "shard" : "umbra"), r = 10, life = 3.5f, ignoreWalls = i % 2 == 0 }); } }
            foreach (var m in moths) { m.locked = false; m.vx = (m.x - X) * 5; m.vy = (m.y - Y) * 3; PickStation(m); } yield return .9f;
        }

        // ================================================================= the turn
        // `one`: 1 = closed up into one moth that turns like a coin, 2 = grown together for good, half of each. ox, oy is where she is.
        int one, golds; float ox, oy, ovx, ovy, oxT, oyT, spin, spite; bool drive, cutting, torn, told, over; SpriteRenderer half;
        void One(float dt)
        {
            if (!drive) { float k = stunned || moths[0].open > .5f ? 14 : 8; ovx += ((oxT - ox) * k - ovx * 4.6f) * dt; ovy += ((oyT - oy) * k - ovy * 4.6f) * dt; ox += ovx * dt; oy += ovy * dt; } ox = Clamp(ox, arena.x + 60, Hi - 60); oy = Clamp(oy, arena.y + 50, GY - 50); foreach (var m in moths) { m.locked = true; m.x = ox; m.y = oy; }
            if (spite > 0) { spite -= dt; if (spite <= 0 && mode == "fight") { Sfx("glassHit", .8f, .8f); for (int i = -1; i <= 1; i++) FireAt(ox, oy, 300, new Opt { art = B_ + "umbra", r = 11, life = 3, offset = i * .26f, parry = true, parryDmg = 12 }); } }
        }
        IEnumerator Close(float X, float Y, float T)
        {   // the two of them wind round each other until they are one
            noStagger = true; float ax = moths[0].x, ay = moths[0].y, bx = moths[1].x, by = moths[1].y; foreach (var m in moths) { m.locked = true; m.alpha = 1; m.open = 0; m.spread = .6f; m.flare = .6f; m.tele = T; } Sfx("charge", .8f, 1.2f);
            for (float t = 0; t < T; t += F) { float k = t / T, e = k * k * (3 - 2 * k), r = (1 - e) * 90 * Min(1, k * 3); moths[0].x = Lerp(ax, X, e) + Cos(k * 8) * r; moths[0].y = Lerp(ay, Y, e) + Sin(k * 8) * r * .6f; moths[1].x = Lerp(bx, X, e) - Cos(k * 8) * r; moths[1].y = Lerp(by, Y, e) - Sin(k * 8) * r * .6f; yield return null; }
            foreach (var m in moths) { m.spread = m.flare = 0; m.squash = 1; } ox = X; oy = Y; ovx = ovy = 0; Sfx("glassHit", .9f, 1.2f); fx.Ring(X, Y, 60, 12, .3f, Palette.Bone);
        }
        IEnumerator Spin(float to, float T) { float a = spin; for (float t = 0; t < T; t += F) { float k = t / T; spin = Lerp(a, to, k * k * (3 - 2 * k)); yield return null; } spin = to; }
        IEnumerator Turn()
        {   // gold side out she drifts past and can be hit; dark side out she comes for you, and whatever hits her comes back
            float X = Clamp(bead.cx + (bead.cx < MidX ? 260 : -260), arena.x + 160, Hi - 160); yield return Close(X, GY - 120, .9f); one = 1; drive = true; spin = 0; golds = 0; foreach (var m in moths) { m.open = m.fold = 0; m.flare = m.shadow ? 0 : .8f; } if (!told) { told = true; g.hud.Line("", "Hit the gold side.", 2.2f); }
            int way = ox < bead.cx ? 1 : -1, turns = phase > 2 ? 3 : 2; float wave = 0; const int need = 6;
            for (int i = 0; i <= turns && golds < need; i++)
            {
                float T = i == turns ? 1.5f : 2.1f; bool warned = false; Fx.CircleWarning c = null; for (float t = 0; t < T && golds < need; t += F)
                {   // gold: a slow, pretty line through the room
                    wave += F * 2.4f; ox += way * 215 * F; if (ox > Hi - 130) way = -1; if (ox < arena.x + 130) way = 1; oy = Lerp(oy, GY - 92 + Sin(wave) * 26, .08f); spin = Mathf.Round(spin / PI) * PI + Sin(wave * 1.4f) * .3f; if (i < turns && t > T - .6f) { if (!warned) { warned = true; Sfx("tick", 1.2f, .7f); c = WarnCircle(ox, oy, 74, .85f, Violet); } spin += Sin(t * 60) * .12f; } if (c != null) { c.x = ox; c.y = oy; } yield return null;
                }
                if (golds >= need || i == turns) break; float a = Mathf.Round(spin / PI) * PI; spin = a; for (float t = 0; t < .28f; t += F) { spin = Lerp(a, a + PI, t / .28f); if (c != null) { c.x = ox; c.y = oy; } yield return null; } spin = a + PI; Sfx("phase", .8f, .8f); fx.Ring(ox, oy, 20, 110, .3f, Violet);
                float ux = 0; for (float t = 0; t < 1.5f; t += F) { ux = Mathf.MoveTowards(ux, bead.cx > ox ? 1 : -1, F * 2.6f); ox += ux * 285 * F; oy = Lerp(oy, Clamp(bead.cy - 10, GY - 230, GY - 66), .035f); ox = Clamp(ox, arena.x + 60, Hi - 60); if (Rnd() < .5f) fx.Bits(ox + Rand(-40, 40), oy + Rand(-30, 40), 1, Ink, 60, 1.57f, 1, .22f, .8f); yield return null; }
                way = ux > 0 ? 1 : -1; yield return Spin(spin + PI, .3f); Sfx("glassHit", .5f, 1.4f);
            }
            bool won = golds >= need; spin = 0; if (won) { Sfx("crystalBreak", 1); Shake(6, .3f); g.HitStop(.06f); fx.Bits(ox, oy, 26, Gold, 480); } else { Sfx("glassHit", 1, .9f); for (int i = 0; i < 12; i++) { float an = (i + .5f) / 12 * TAU; Fire(ox, oy, Cos(an) * 180, Sin(an) * 180, new Opt { art = B_ + (i % 2 == 1 ? "shard" : "umbra"), r = 10, life = 3, ignoreWalls = true }); } }
            Part(won ? 240 : 420); noStagger = false; foreach (var m in moths) { m.flare = 0; if (won) Daze(m, 2.1f); else Daze(m, 1.2f); } yield return won ? 2.1f : 1.2f; foreach (var m in moths) Wake(m); yield return .2f;
        }

        // ================================================================= the last wings
        class Blade { public SpriteRenderer r; public float x, t, tele; public bool up; } readonly List<Blade> blades = new List<Blade>();
        void Thrust(float X, float delay, float tele) { if (X < arena.x + 30 || X > Hi - 30) return; blades.Add(new Blade { x = X, t = -delay, tele = tele }); }
        /// Each has one wing left. They put the two together.
        IEnumerator Share()
        {
            noStagger = true; hittable = false; one = 0; Sfx("crystalBreak"); Shake(7, .5f); g.SlowMo(.35f, .4f); float X = Clamp(bead.cx, arena.x + 320, Hi - 320); foreach (var m in moths) { m.alpha = 1; m.open = 1; int s = m == Lumen ? -1 : 1; Station(m, X + s * 190, GY - 120, 4); m.rest = 4; fx.Bits(m.x, m.y, 30, Tint(m), 460, -1.57f, TAU, .34f, 1.4f); } lost = true; gloomTo = .84f; Mood("#e6dcff", .96f, 1.2f); g.cam.focus = new Vector2(X, GY - 170); g.cam.focusZoom = .86f; yield return 1.05f;
            foreach (var m in moths) m.rest = 0; yield return Close(X, GY - 170, .8f); one = 2; drive = false; spin = 0; oxT = X; oyT = GY - 210; if (!half) half = Art.Put(g.actors, B_ + "half", Art.Actor + 6, default, 1, 0, false); foreach (var m in moths) { m.spread = 1; m.flare = 1; } Sfx("bossRoar", .8f, 1.35f); g.cam.Punch(1); Shake(6, .4f); fx.Ring(X, GY - 170, 20, 300, .8f, Palette.Bone); yield return .8f; foreach (var m in moths) { m.spread = 0; m.flare = .5f; } g.cam.focus = null; speedMul *= 1.08f; hittable = true; noStagger = false; Chain("halves");
        }
        bool lost;
        IEnumerator Halves()
        {   // light falls on her gold side, blades come up on her dark side. Then she flips over
            foreach (var m in moths) { m.open = 0; m.flare = .8f; } drive = false; int n = 4; for (int b = 0; b < n; b++)
            {
                oxT = Clamp(bead.cx + (b % 2 == 0 ? 1 : -1) * Rand(90, 190), arena.x + 160, Hi - 160); oyT = GY - 245; yield return .42f; int gold = Cos(spin) > 0 ? -1 : 1; float X = ox; foreach (var m in moths) { m.tele = .7f; m.spread = 1; } Sfx("charge", .7f, 1.2f + b * .08f); oxT = X;
                for (int k = 0; k < 4; k++) { float g_ = X + gold * (62 + k * 165), d = X - gold * (62 + k * 150); if (g_ > arena.x + 20 && g_ < Hi - 20) beams.Add(new Beam { kind = 'v', x1 = g_, x2 = g_, y1 = room.CeilingAbove(g_, GY - 60), y2 = GY, w = 46, t = -k * .07f, tele = .68f, dur = .3f }); Thrust(d, k * .07f, .68f); }
                yield return .8f; foreach (var m in moths) { m.squash = 1; m.spread = 0; } yield return Spin(spin + PI, .3f);
            }
            yield return Fall(); foreach (var m in moths) { m.flare = .5f; m.open = 1; } oxT = ox; oyT = GY - 60; ovx = ovy = 0; yield return 1.35f; foreach (var m in moths) m.open = 0; oyT = GY - 220; yield return .25f;
        }
        IEnumerator Fall()
        {   // and down, wherever you are
            oxT = bead.cx; oyT = GY - 260; for (float t = 0; t < .5f; t += F) { oxT = bead.cx; yield return null; } Warn(ox - 46, oy, 92, GY - oy, .5f, Violet); Sfx("warn", .7f, .8f); drive = true; foreach (var m in moths) m.tele = .5f; float y0 = oy; for (float t = 0; t < .5f; t += F) { oy = y0 - 26 * Sin(t / .5f * PI / 2); yield return null; } y0 = oy; cutting = true; foreach (var m in moths) m.fold = m.blade = 1; Sfx("dash", 1, .9f); for (float t = 0; t < .2f; t += F) { float k = t / .2f; oy = Lerp(y0, GY - 56, k * k); yield return null; } oy = GY - 56; cutting = false; foreach (var m in moths) m.fold = m.blade = 0; drive = false; ovx = ovy = 0; Sfx("land"); Shake(6, .25f); fx.Dust(ox, GY, 12, look.dust, 260); fx.Ring(ox, GY - 20, 10, 130, .35f, Palette.Bone);
        }
        IEnumerator Cut()
        {   // three lines through the room, a turn at every corner
            foreach (var m in moths) { m.open = 0; m.flare = .8f; } drive = false; for (int i = 0; i < 3; i++)
            {
                int s = ox < bead.cx ? -1 : 1; bool flat = i % 2 == 0; if (bead.cx + s * 300 < arena.x + 70 || bead.cx + s * 300 > Hi - 70) s = -s; float qx = ox, qy = oy, zx = Clamp(bead.cx + s * (flat ? 360 : 420), arena.x + 70, Hi - 70), zy = flat ? GY - 62 : GY - 270; drive = true; for (float t = 0; t < .4f; t += F) { float k = t / .4f; k = k * k * (3 - 2 * k); ox = Lerp(qx, zx, k); oy = Lerp(qy, zy, k) - Sin(k * PI) * 40; yield return null; } ox = zx; oy = zy; float an = flat ? s < 0 ? 0 : PI : Atan2(Min(bead.cy, GY - 60) - oy, bead.cx - ox), c = Cos(an), sn = Sin(an), L = 760; if (sn > .05f) L = Min(L, (GY - 58 - oy) / sn); if (c > .05f) L = Min(L, (Hi - 62 - ox) / c); if (c < -.05f) L = Min(L, (arena.x + 62 - ox) / c); WarnLine(ox, oy, ox + c * (L + 20), oy + sn * (L + 20), 62, .55f, i % 2 == 0 ? Gold : Violet); foreach (var m in moths) { m.tele = .5f; m.blade = .5f; } Sfx("charge", .7f, 1.4f); yield return .55f;
                Sfx("dash", 1.1f, 1.1f); cutting = true; foreach (var m in moths) { m.fold = .6f; m.blade = 1; } moths[0].x = ox; moths[0].y = oy; var tr = moths[0]; Trail(tr, ox, oy); float d = 0, a0 = spin; while (d < L) { float st = Min(L - d + .01f, 1020 * F); ox += c * st; oy += sn * st; d += st; spin = a0 + PI * Min(1, d / L); yield return null; } spin = a0 + PI; EndTrail(tr); cutting = false; foreach (var m in moths) m.fold = m.blade = 0; drive = false; ovx = c * 160; ovy = -120; oxT = ox; oyT = oy; if (oy > GY - 80) { fx.Dust(ox, GY, 8, look.dust, 220); Sfx("clink"); }
                for (int k = 0; k < 6; k++) { float a = (k + .5f) / 6 * TAU; Fire(ox, oy, Cos(a) * 170, Sin(a) * 170, new Opt { art = B_ + (k % 2 == 1 ? "shard" : "umbra"), r = 10, life = 1.6f, ignoreWalls = true }); } yield return .16f;
            }
            foreach (var m in moths) { m.flare = .5f; m.open = 1; } oxT = ox; oyT = GY - 60; yield return 1.35f; foreach (var m in moths) m.open = 0; oyT = GY - 220; yield return .25f;
        }

        // ================================================================= the loft
        SpriteRenderer rose, moon, gloom; readonly LineRenderer[] cords = new LineRenderer[3]; UnityEngine.Rendering.Universal.Light2D glow; float winA, winTo, gloomK, gloomTo, winDrop, winV; bool bare;
        class Pane { public SpriteRenderer a, b; public DynSolid solid; public float x, y, w, ang, next, shake; public bool night; } readonly List<Pane> panes = new List<Pane>(); void Away(Pane q) { if (q.a) Kit.Kill(q.a.gameObject); if (q.b) Kit.Kill(q.b.gameObject); room.dyn.Remove(q.solid); }
        void Hang()
        {
            rose = Art.Put(g.actors, B_ + "rose", Art.Guide - 3, default, 1, 0, false); moon = Art.Put(g.actors, B_ + "moon", Art.Guide - 3, default, 1, 0, false); gloom = Art.Put(g.actors, "fx/white", Art.Guide - 5, default, 1, 0, false); gloom.enabled = false; for (int i = 0; i < 3; i++) cords[i] = Art.Thread(g.actors, .05f, i == 2 ? Art.Actor + 1 : Art.Guide - 4, Palette.Css(i == 2 ? "#e8c98a" : "#5a4a2c")); glow = Art.Lamp(g.actors, Gold, .3f, 12, U.W(MidX, GY - 300)); Room_(0);
        }
        void Room_(float dt)
        {
            if (!rose) return; winA = Mathf.MoveTowards(winA, winTo, dt * 2.6f); gloomK = Mathf.MoveTowards(gloomK, gloomTo, dt * .8f); float c = Cos(winA), WX = MidX, WY = GY - 300 + Sin(anim * .8f) * 3, sc = .92f, tilt = Sin(anim * .6f) * 1.2f; rose.enabled = c >= 0; moon.enabled = c < 0; foreach (var r in new[] { rose, moon }) { r.transform.position = U.W(WX, WY); r.transform.rotation = Quaternion.Euler(0, 0, tilt); r.transform.localScale = new Vector3(Max(.03f, Abs(c)) * sc, sc, 1); float v = bare ? .75f : .64f + .3f * gloomK; r.color = new Color(v, v, v, 1); }
            glow.intensity = bare ? .1f : .35f + gloomK * .3f; glow.color = c >= 0 ? Gold : Violet; float top = arena.y - 40; for (int i = 0; i < 2; i++) { float X = WX + (i == 0 ? -90 : 90) * Abs(c); cords[i].positionCount = 2; cords[i].SetPosition(0, U.W(X, WY - 108)); cords[i].SetPosition(1, U.W(X * .6f + WX * .4f, top)); } bool hung = mode == "dormant" || mode == "intro" && introT < (Met ? .4f : .75f); cords[2].enabled = hung; if (hung) { cords[2].positionCount = 2; cords[2].SetPosition(0, U.W(moths[0].x, moths[0].y - 40)); cords[2].SetPosition(1, U.W(moths[0].x, GY - 352)); }
            gloom.enabled = gloomK > .01f; if (gloom.enabled) { var p = g.cam.cam.transform.position; gloom.transform.position = new Vector3(p.x, p.y, 0); gloom.transform.localScale = new Vector3(60, 40, 1); gloom.color = new Color(.055f, .035f, .16f, gloomK); }
            foreach (var q in panes)
            {   // gold side up it carries, then it rattles and turns over
                if (mode == "fight") q.next -= dt; bool rattle = !q.night && q.next < .9f; if (q.next <= 0) { q.night = !q.night; q.next = q.night ? 2.4f : Rand(5.5f, 7.5f); if (Abs(q.x - bead.cx) < 420) Sfx("glassHit", .35f, q.night ? .8f : 1.3f); } q.ang = Mathf.MoveTowards(q.ang, q.night ? PI : 0, dt * 9); float k = Cos(q.ang); q.solid.active = k > .5f; q.a.enabled = k >= 0; q.b.enabled = k < 0; foreach (var r in new[] { q.a, q.b }) { r.transform.position = U.W(q.x, q.y + 7 + (rattle ? Sin(anim * 50) * 2 : 0)); r.transform.rotation = Quaternion.Euler(0, 0, rattle ? Sin(anim * 37) * .8f : 0); r.transform.localScale = new Vector3(q.w / 224, Max(.12f, Abs(k)), 1); r.color = r == q.b ? new Color(.62f, .6f, .75f, .75f) : Color.white; }
            }
            for (int i = blades.Count - 1; i >= 0; i--)
            {
                var q = blades[i]; float t0 = q.t; q.t += dt * speedMul; if (mode != "fight" && !q.up) q.t = 99; if (t0 <= 0 && q.t > 0 && q.t < 9) Warn(q.x - 38, GY - 215, 76, 215, q.tele, Violet); if (!q.up && q.t >= q.tele && q.t < 9) { q.up = true; q.r = Art.Put(g.actors, B_ + "rise", Art.Actor + 1); Sfx("thrust", .6f, Rand(.9f, 1.1f)); fx.Bits(q.x, GY - 6, 8, Ink, 460, -1.57f, .9f, .3f, .7f); Shake(3, .12f); }
                float k = (q.t - q.tele) / .42f; if (q.up && k < .5f && mode == "fight") { float hi = GY - 215 * Min(1, k / .3f); hits.Add(new Box(q.x - 32, hi, 64, GY - hi)); } if (q.r) { float up = k < .3f ? Mathf.Sin(k / .3f * PI / 2) : 1, f = Mathf.Clamp01((1 - k) * 2.2f); q.r.transform.position = U.W(q.x, GY + 4); q.r.transform.localScale = new Vector3(.66f * (.7f + .3f * f), up * .88f, 1); q.r.color = Color.white.A(f); } if (k >= 1 || q.t > 9) { if (q.r) Kit.Kill(q.r.gameObject); blades.RemoveAt(i); }
            }
        }
        IEnumerator Up(float T, float R)
        {   // both of them up to the window, one on each side of it
            var f = new[] { new Vector2(moths[0].x, moths[0].y), new Vector2(moths[1].x, moths[1].y) }; foreach (var m in moths) { m.locked = true; m.alpha = 1; m.open = m.fold = 0; m.spread = .4f; } g.cam.focus = new Vector2(Lerp(bead.cx, MidX, .7f), GY - 210); g.cam.focusZoom = 1; for (float t = 0; t < T; t += F) { float k = t / T, e = k * k * (3 - 2 * k); for (int i = 0; i < 2; i++) { var m = moths[i]; int s = f[0].x <= f[1].x == (i == 0) ? -1 : 1; m.x = Lerp(f[i].x, MidX + s * R, e); m.y = Lerp(f[i].y, GY - 300, e); } yield return null; }
        }
        /// The first turn of the window: day to night. The ledges turn to glass with it, and from now on they turn over too.
        IEnumerator Nightfall()
        {
            noStagger = true; hittable = false; since = 0; yield return Up(.6f, 175); foreach (var m in moths) { m.spread = m.flare = 1; m.squash = 1; } Sfx("charge", .9f, .8f); winTo = PI; gloomTo = .5f; Mood("#cdbcff", .96f, 1.1f); Wide(1.08f); yield return .6f; Sfx("glassHit", 1, .7f); Shake(4, .3f); fx.Ring(MidX, GY - 300, 130, 330, .8f, Violet); Glaze(); foreach (var m in moths) { m.shadow = !m.shadow; m.flashT = .16f; m.squash = 1; } yield return .7f; foreach (var m in moths) { m.spread = m.flare = 0; m.locked = false; PickStation(m); } g.cam.focus = null; hittable = true; noStagger = false;
        }
        void Glaze()
        {
            if (panes.Count > 0) return; var old = new List<(int x, int y, int n)>(); for (int ty = Tile(arena.y); ty < FloorTy; ty++) for (int tx = Tile(arena.x); tx <= Tile(Hi - 1); tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=') { int n = 0; while (room.In(tx + n, ty) && room.g[tx + n, ty] == '=') n++; old.Add((tx, ty, n)); tx += n; }
            float d = 4; foreach (var (tx, ty, n) in old) { Carve(tx, ty, n, 1, ' '); var q = new Pane { x = (tx + n / 2f) * 32, y = ty * 32, w = n * 32, next = d, solid = new DynSolid { oneway = true, box = new Box(tx * 32, ty * 32, n * 32, 10) }, a = Art.Put(g.actors, B_ + "pane", Art.Deco + 3), b = Art.Put(g.actors, B_ + "panb", Art.Deco + 3) }; fx.Bits(q.x, q.y, 10, Gold, 200); room.dyn.Add(q.solid); panes.Add(q); d += 2.1f; }
        }
        /// The glass goes out of the window and comes down along both walls, and stays there as pins.
        IEnumerator Empty()
        {
            noStagger = true; hittable = false; since = 0; yield return Up(.55f, 60); foreach (var m in moths) { m.spread = m.flare = 1; m.squash = 1; } Sfx("crystalBreak"); g.hud.Flash(Violet.A(.25f), .3f); Shake(8, .7f); g.cam.Punch(1); bare = true; moon.sprite = Art.Get(B_ + "lead"); for (int i = 0; i < 40; i++) { float a = Rand(0, TAU), r = Rand(20, 130); fx.Bits(MidX + Cos(a) * r, GY - 300 + Sin(a) * r, 1, i % 3 == 0 ? Gold : Violet, 420, -1.57f, 2.6f, .4f, 1.8f); }
            gloomTo = .66f; Mood("#bba8ff", .92f, 1); Wide(1.14f); foreach (var m in moths) { int s = m.x < MidX ? -1 : 1; Station(m, MidX + s * 260, GY - 290, 3); m.locked = false; } Warn(arena.x, GY - 32, 128, 32, 1.1f, Violet); Warn(Hi - 128, GY - 32, 128, 32, 1.1f, Violet); yield return 1.1f; Sfx("glassHit", 1, .7f); Shake(5, .3f); Carve(Tile(arena.x + 1), FloorTy - 1, 4, 1, '^'); Carve(Tile(Hi - 1) - 3, FloorTy - 1, 4, 1, '^'); foreach (float X in new[] { arena.x + 64, Hi - 64 }) fx.Bits(X, GY - 20, 18, Violet, 360); yield return .45f; foreach (var m in moths) m.spread = m.flare = 0; g.cam.focus = null; hittable = true; noStagger = false;
        }

        // ================================================================= the puppets
        protected override void Draw(float dt)
        {
            if (moths[0] == null) return; float T = anim; int star = 0; bool asleep = mode == "dormant"; foreach (var m in moths)
            {
                float k = U.Damp(12, dt), q = U.Damp(m.fold > .5f ? 26 : 9, dt); m.eOpen += (m.open - m.eOpen) * k; m.eFlare += (m.flare - m.eFlare) * k; m.eSpread += (Max(m.spread, m.tele > 0 && m.fold < .5f ? .5f : 0) - m.eSpread) * k; m.eFold += (m.fold - m.eFold) * q; m.eAim = Mathf.Lerp(m.eAim, m.aim, U.Damp(16, dt)); m.eBlade += (m.blade - m.eBlade) * U.Damp(20, dt); m.eAlpha += (m.alpha - m.eAlpha) * U.Damp(30, dt); m.flap += dt * (asleep ? 1.6f : m.open > .5f ? 5 : m.shadow ? 11 : 8.5f) * (1 - m.eFold * .7f);
                m.shown = Vector2.Lerp(m.shown, new Vector2(m.x, m.y), U.Damp(40, dt)); m.turn = Mathf.MoveTowards(m.turn, m.facing, dt * 7); float fl = Sin(m.flap), amp = Lerp(1, .4f, m.eOpen) * (1 - m.eFold) * (asleep ? .3f : 1), bank = Mathf.Clamp(-m.vx * .035f, -14, 14) * (m.locked ? 0 : 1);
                m.root.position = U.W(m.shown.x, m.shown.y + (1 - m.eFold) * fl * 3); m.root.rotation = Quaternion.Euler(0, 0, m.eAim + bank + (m.eOpen > .05f ? Sin(T * 3 + m.idx * 2) * 9 * m.eOpen : 0) + (mode == "dying" ? Sin(T * 20 + m.idx) * 5 : 0)); float cs = Cos(spin), seen = one == 1 ? m.shadow ? -cs : cs : 1; m.root.localScale = new Vector3((1 + m.squash * .12f) * (one == 1 ? Max(.04f, seen) : one == 2 ? Abs(cs) < .05f ? .05f : cs : 1), 1 - m.squash * .1f, 1); if (!over && m.root.gameObject.activeSelf != seen > 0) m.root.gameObject.SetActive(seen > 0);
                m.a.root.gameObject.SetActive(!m.shadow); m.b.root.gameObject.SetActive(m.shadow); var r = m.Now; r.shut = asleep || stunned || m.open > .5f || mode == "dying"; r.look = new Vector2(Mathf.Clamp((bead.cx - m.x) / 160, -1, 1), Mathf.Clamp((m.y - bead.cy) / 160, -1, 1)); r.tele = m.tele; r.Pose(dt);
                float low = Mathf.Clamp01((138 - (GY - m.shown.y)) / 62) * (1 - m.eFold); // no room beneath her: the tails lie out along the floor
                // wings: side +1 is the drawn one, -1 its mirror
                float fore = 5 + fl * 20 * amp + m.eSpread * 11 - m.eFold * 66 - m.eOpen * 24 * (1 - low * .5f), hind = -12 + Sin(m.flap - .7f) * 15 * amp - m.eSpread * 4 - m.eFold * 30 - m.eOpen * 5 * (1 - low) + low * 62, wide = (1 - .13f * (1 - Cos(m.flap)) * amp) * (1 - m.eFold * .22f);
                foreach (Transform t in r.root)
                {
                    int side = t.localScale.x < 0 ? -1 : 1; string n = t.name.Substring(t.name.LastIndexOf('.') + 1); if (t.name.EndsWith(".eye.glow")) n = "eye"; var sr = t.GetComponent<SpriteRenderer>(); float a = m.eAlpha; if (one == 2) { bool sided = n == "fore" || n == "hind" || n == "horn" || n == "arm" && m.shadow; if (sided ? side > 0 != m.shadow : m.shadow || n == "head" || n == "eye" || n == "arm" || n == "halo") a = 0; } else if (lost && (n == "fore" || n == "hind") && side > 0 != m.shadow) a = 0; sr.sharedMaterial = n == "eye" || n == "halo" ? Art.Unlit : m.flashT > 0 ? FlashOf(sr.sprite.texture) : Art.Lit; void Turn(float d, float sx = 1, float sy = 1) { t.localRotation *= Quaternion.Euler(0, 0, d * side); t.localScale = new Vector3(t.localScale.x * sx, t.localScale.y * sy, 1); }
                    switch (n)
                    {
                        case "fore": Turn(fore, wide); break; case "hind": Turn(hind, wide); break; case "tail": Turn(Sin(T * 2.2f + m.idx) * 5 + Mathf.Clamp(m.vx * .05f, -18, 18) + m.eOpen * 8, 1, 1 + m.eFold * .15f - low * .5f); break; case "horn": Turn(Sin(T * 2.4f + m.idx + side) * 4 - m.eFold * 34 - m.eOpen * 26); break;
                        case "head": t.localPosition += new Vector3(m.turn * .07f, -m.eOpen * .12f, 0); Turn(-m.turn * 5 * side + m.eOpen * 8 * side); break; case "eye": t.localPosition += new Vector3(m.turn * .1f, -m.eOpen * .1f, 0); if (m.flashT > 0) a = 0; break;
                        case "arm": if (m.shadow) Turn(m.eBlade * 118 + m.eOpen * 34 + (m.tele > 0 ? Sin(T * 40) * 3 : Sin(T * 2 + side) * 4), 1 + m.eBlade * .12f, 1 + m.eBlade * .12f); else { t.localPosition += new Vector3(0, m.eSpread * .12f - m.eOpen * .1f, 0); float s = 1 + m.eFlare * .22f + (m.tele > 0 ? Sin(T * 40) * .03f : 0); t.localScale = new Vector3(t.localScale.x * s, t.localScale.y * s, 1); } break;
                        case "halo": a *= m.shadow ? 1 - m.eOpen * .5f : Mathf.Clamp01(.4f + m.eFlare * .6f - m.eOpen * .25f) * (asleep ? .5f : 1); t.localScale *= m.shadow ? 1 : 1 + m.eFlare * .5f; if (m.shadow) t.rotation = Quaternion.identity; break;
                    }
                    var c = sr.color; c.a = a; sr.color = c;
                }
                m.lamp.intensity = m.shadow ? 0 : (.5f + m.eFlare * 1.1f + dark * .5f) * m.eAlpha * (asleep ? .5f : 1);
                if (one == 2 && half && !m.shadow) { half.transform.position = m.root.position + m.root.rotation * new Vector3(0, 1.05f - m.eOpen * .12f, 0); half.transform.rotation = m.root.rotation; half.transform.localScale = new Vector3(.86f * m.root.localScale.x, .86f * m.root.localScale.y, 1); half.color = m.flashT > 0 ? new Color(1, .7f, .7f) : Color.white; } bool dizzy = m.open > .5f && mode == "fight"; for (int i = 0; i < 3; i++) { var s = stars[star++]; s.enabled = dizzy; if (dizzy) { float an = T * 5 + i * TAU / 3; s.transform.position = U.W(m.shown.x + Cos(an) * 44, m.shown.y - 92 + Sin(an) * 9); s.transform.localScale = Vector3.one * (1.25f + Sin(an) * .3f); s.color = m.shadow ? Violet : Color.white; } }
            }
            if (half) half.enabled = one == 2 && !over; foreach (var b in beams)
            {
                if (!b.pic) continue; float k = Min(1, (b.t - b.tele) / .06f), fade = Mathf.Clamp01((b.tele + b.dur - b.t) / .12f), W = b.w / 32 * k * (.92f + Sin(T * 70) * .08f); Vector3 p = U.W(b.x1, b.y1), e = U.W(b.x2, b.y2); var d = e - p; b.pic.transform.position = (p + e) / 2; b.pic.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90); b.pic.transform.localScale = new Vector3(W / .95f, d.magnitude / 4.27f, 1); b.pic.color = Color.white.A(fade); if (b.pool) { b.pool.transform.localScale = Vector3.one * (b.w / 46 * (.8f + k * .3f + Sin(T * 60) * .05f)); b.pool.color = Color.white.A(fade); }
            }
            for (int i = smears.Count - 1; i >= 0; i--) { var s = smears[i]; if (s.m != null) s.b = s.m.shown; else s.life -= dt; if (s.life <= 0) { Kit.Kill(s.r.gameObject); smears.RemoveAt(i); continue; } Vector3 p = U.W(s.a.x, s.a.y), e = U.W(s.b.x, s.b.y); var d = e - p; s.r.transform.position = (p + e) / 2; s.r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); float f = s.life / .35f; s.r.transform.localScale = new Vector3(Max(.05f, d.magnitude / 6), f, 1); s.r.color = s.r.color.A(f * .9f); }
            // the room goes dark behind everyone
            veil.enabled = dark > .02f; if (veil.enabled) { var c = g.cam.cam.transform.position; veil.transform.position = new Vector3(c.x, c.y, 0); veil.transform.localScale = new Vector3(44, 28, 1); veil.color = new Color(.03f, .015f, .08f, .8f * dark); }
            coronaS = Mathf.Lerp(coronaS, coronaOn, U.Damp(coronaOn > 0 ? 9 : 16, dt)); sun.enabled = coronaS > .03f; if (sun.enabled) { sun.transform.position = U.W(corona.x, corona.y); sun.transform.rotation = Quaternion.Euler(0, 0, T * 24); sun.transform.localScale = Vector3.one * coronaS * (.92f + coronaK * .2f + Sin(T * 9) * .015f); } both.enabled = sun.enabled; if (sun.enabled) { both.transform.position = U.W(corona.x + (coronaK > .7f ? Sin(T * 60) * 1.5f : 0), corona.y); both.transform.localScale = Vector3.one * coronaS * (.86f + coronaK * .06f); }
            for (int i = 0; i < 22; i++) { var t = ticks[i]; t.enabled = i < rays.Count && coronaK > 0; if (!t.enabled) continue; float R = 96 + 44 * coronaK, an = rays[i]; t.transform.position = U.W(corona.x + Cos(an) * R, corona.y + Sin(an) * R); t.transform.rotation = Quaternion.Euler(0, 0, -an * Mathf.Rad2Deg); t.transform.localScale = Vector3.one * (.35f + .55f * coronaK); t.color = Color.white.A(.35f + .65f * coronaK); }
            // Bead's shadow, stretched away from the lamp
            castK = Mathf.MoveTowards(castK, cast && mode != "dying" ? 1 : 0, dt * (cast ? 2.6f : 9)); shade.enabled = castK > .02f; peep.enabled = castK > .55f; if (shade.enabled) { float X = castX > 0 ? castX : bead.cx; shade.transform.position = U.W(X, GY - 3); shade.transform.localScale = new Vector3(castDir * castK * (1.35f + Sin(T * 6) * .05f), 1.35f, 1); peep.transform.position = U.W(X + castDir * (castX > 0 ? mode == "fight" ? 6 : 96 : 62), GY - 8 - (castX > 0 ? 12 : 0)); peep.transform.localScale = new Vector3(1.1f, 1.1f * (Sin(T * 3) > .96f ? .1f : 1), 1); }
            riseT = Max(0, riseT - dt); rise.enabled = riseT > 0; if (rise.enabled) { float k = 1 - riseT / .42f, up = k < .3f ? Mathf.Sin(k / .3f * PI / 2) : 1, f = Mathf.Clamp01((1 - k) * 2.2f); rise.transform.position = U.W(riseAt.x, riseAt.y + 4); rise.transform.localScale = new Vector3(.74f * (.7f + .3f * f), up * .93f * (1 + (1 - f) * .05f), 1); rise.color = Color.white.A(f); }
        }
        float coronaS;
        // one flash material per picture: sharing a single one draws every part with the first part's picture
        static readonly Dictionary<Texture, Material> flashes = new Dictionary<Texture, Material>(); static Material FlashOf(Texture t) { if (!flashes.TryGetValue(t, out var m) || !m) flashes[t] = m = new Material(Art.Flash) { mainTexture = t }; return m; }
    }
}
