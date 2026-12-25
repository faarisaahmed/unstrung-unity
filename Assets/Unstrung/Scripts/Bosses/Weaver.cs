using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Weaver, who made the Strand. Blind; she works by touch, and her room is an instrument strung for it. She walks the floor, the walls and her beam on eight hands,
    /// slings herself along threads, drops out of the dark. Second phase: the loom itself goes to work. Third: she bites her own thread through and starts weaving Bead back in.
    [BossId("weaver")]
    public class Weaver : Boss
    {
        class Arm { public int s, i; public float L1, L2, glow, rate = 8, ha, bend, bare, st, T, pu; public bool held, walks; public Vector2 tip, shown, from; public Vector2? tgt; public float? aim; public string grip = "", want; public int flip; public bool near, red; public Transform up, fore, hand, pin; public SpriteRenderer foreR, handR, pinR; }
        class Scrap { public DynSolid solid; public SpriteRenderer pic; public LineRenderer a, b; public float t, life; public bool gone; }
        /// One heddle of the working loom: a floor that is lifted and let down.
        class Tread { public DynSolid solid; public SpriteRenderer pic; public LineRenderer a, b; public float X, Y, ph, rise; }
        class Ripple { public float x, t; }
        const float DEG = 57.29578f; static readonly Color Pale = new Color(.93f, .94f, 1), Chalk = new Color(1, .76f, .4f), Blood = new Color(1, .27f, .3f), Haven = new Color(.75f, 1, .84f);
        readonly List<Arm> arms = new List<Arm>(); readonly List<Scrap> woven = new List<Scrap>(); readonly List<Tread> treads = new List<Tread>(); readonly List<Ripple> ripples = new List<Ripple>(); readonly List<KeyValuePair<Shot, SpriteRenderer>> pins = new List<KeyValuePair<Shot, SpriteRenderer>>(); readonly List<Strand> strands = new List<Strand>(); readonly List<GameObject> stage = new List<GameObject>();
        readonly Transform[] part = new Transform[80]; readonly SpriteRenderer[] ink = new SpriteRenderer[80]; readonly Vector3[] home = new Vector3[80];
        readonly LineRenderer rope, stump, weft, floorA, floorB; readonly LineRenderer[] warp, work = new LineRenderer[8], webs = new LineRenderer[6]; readonly DynSolid[] webS = new DynSolid[2]; readonly SpriteRenderer sky; Material yarn, soft;
        readonly float G, hy, lowY; string pose = "fold"; float open, hunch, listen, jaw, wake, sac, crack, tilt, tiltV, nod, twang, dim = .55f, fallV, sat; bool cut, tangledUp; float tOpen, tHunch, tListen, tSac, tCrack, ox, still, beadWas; Arm thrower; Shot shuttleS; SpriteRenderer shuttlePic; float shuttleAng; int shuttleDir = 1; float cradleAng; Knot knot; Comb comb; float lens = 1.3f; readonly UnityEngine.Rendering.Universal.Light2D lamp; float mid => arena.x + arena.w / 2;

        public Weaver(Game g, Marker m) : base(g, m, new BossCfg { id = "weaver", music = "boss_weaver", w = 170, h = 170, air = true, stagger = 95, staggerWindow = 2.6f, staggerTime = 1.5f, glints = 400, staged = true, meet = 7.6f, introTime = 1.9f, warn = Chalk })
        {
            if (dead) return; faceTurns = false; noPhysics = true; feetRate = 60; G = groundY; room0 = arena; ceil = Max(arena.y + 60, G - 600); hy = G - 258; lowY = G - 192; SetC(Clamp(cx, L0 + 260, L1 - 260), G - 760); ox = moorX = cx; trigger = new Box(cx - 300, arena.y, 600, arena.h);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { bool inner = i is 1 or 2; arms.Add(new Arm { s = s, i = i, near = i % 2 == 1, L1 = inner ? 168 : 165, L2 = inner ? 192 : 185, flip = s, bend = -s, ha = s > 0 ? 0 : PI }); }
            foreach (var a in arms) { a.tip = RestTip(a, 0); a.shown = a.tip - new Vector2(cx, cy); }
            if (rig != null)
            {
                var r = rig.root; int n = Mathf.Min(80, r.childCount); for (int k = 0; k < n; k++) { part[k] = r.GetChild(k); ink[k] = part[k].GetComponent<SpriteRenderer>(); }
                Arm A(int s, int i) => arms.Find(a => a.s == s && a.i == i); var far = new[] { A(-1, 0), A(1, 0), A(-1, 2), A(1, 2) }; var near = new[] { A(-1, 1), A(1, 1), A(-1, 3), A(1, 3) };
                for (int k = 0; k < 4; k++) { Join(far[k], 4 * k, 4 * k + 1, 4 * k + 2, 4 * k + 3); Join(near[k], 19 + k, 55 + 3 * k, 56 + 3 * k, 57 + 3 * k); }
            }
            // her loom: two posts, the beam she walks under with the new Strand on it, and the warp falling to the floor
            yarn = Art.TexMat("boss/weaver.yarn"); if (yarn.mainTexture) yarn.mainTexture.wrapMode = TextureWrapMode.Repeat; soft = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/weaver.halo") }; LineRenderer L(float w, int order, int pts, bool red = false) { var l = Art.Thread(g.actors, w, order); if (!red) l.sharedMaterial = yarn; l.positionCount = pts; stage.Add(l.gameObject); return l; }
            if (Art.Has(g.look.id + "/sky")) { sky = Art.Put(g.actors, g.look.id + "/sky", Art.Sky + 1, default, 1.95f, 0, false); stage.Add(sky.gameObject); }   // the painted sky is only as wide as the usual frame
            void Put(string art, float X, float Y, int order, Color c) { var p = Art.Put(g.actors, "boss/weaver." + art, order, U.W(X, Y)); p.color = c; stage.Add(p.gameObject); }
            var dusk = new Color(.62f, .6f, .7f); foreach (float X in new[] { L0 + 14, L1 - 14 }) for (float Y = G + 6; Y > arena.y + 20; Y -= 296) Put("post", X, Y, -11, dusk); for (float X = mid - 880; X <= mid + 881; X += 440) { if (X > L0 - 100 && X < L1 + 100) Put("cloth", X, ceil - 118, -10, new Color(.8f, .78f, .88f)); } for (float X = L0 + 220; X < L1 + 220; X += 440) Put("beam", X, ceil, -9, new Color(.85f, .83f, .92f));
            warp = new LineRenderer[Mathf.FloorToInt((arena.w - 80) / 62) + 1]; for (int i = 0; i < warp.Length; i++) { warp[i] = L(i % 4 == 0 ? .075f : .05f, -10, 7); warp[i].startColor = warp[i].endColor = Color.white.A(i % 4 == 0 ? .34f : .2f); }
            rope = L(.17f, Art.Actor - 1, 12, true); stump = L(.15f, Art.Actor - 1, 8, true); weft = L(.1f, Art.Actor + 7, 14, true); floorA = L(.06f, Art.Actor + 3, 72); floorB = L(.045f, Art.Actor + 3, 72); for (int i = 0; i < 8; i++) work[i] = L(.05f, Art.Actor - 2, 2, i % 3 == 1); for (int i = 0; i < 6; i++) { webs[i] = L(i % 3 == 0 ? .11f : .06f, Art.Actor + 9, i % 3 == 0 ? 14 : 44, i % 3 == 1); webs[i].enabled = false; } shuttlePic = Art.Put(g.actors, "boss/weaver.shuttle", Art.Actor + 8); stage.Add(shuttlePic.gameObject); foreach (var l in new[] { rope, stump, weft, floorA, floorB }) l.enabled = false; shuttlePic.enabled = false; lamp = Art.Lamp(g.actors, new Color(1, .86f, .84f), 0, 11); stage.Add(lamp.gameObject);
        }
        void Join(Arm a, int up, int fore, int hand, int pin) { a.up = part[up]; a.fore = part[fore]; a.hand = part[hand]; a.pin = part[pin]; a.foreR = ink[fore]; a.handR = ink[hand]; a.pinR = ink[pin]; var c = a.near ? Color.white : new Color(.6f, .57f, .7f); foreach (int k in new[] { up, fore, hand, pin }) if (ink[k]) ink[k].color = c; }
        public override void Gone() { foreach (var o in stage) Kit.Kill(o); foreach (var w in woven) Drop(w); woven.Clear(); foreach (var t in treads) Drop(t); treads.Clear(); foreach (var s in webS) if (s != null) room.dyn.Remove(s); if (!dead || mode == "dying") g.cam.focus = null; }
        void Drop(Scrap w) { room.dyn.Remove(w.solid); if (w.pic) Kit.Kill(w.pic.gameObject); if (w.a) Kit.Kill(w.a.gameObject); if (w.b) Kit.Kill(w.b.gameObject); }
        void Drop(Tread w) { room.dyn.Remove(w.solid); if (w.pic) Kit.Kill(w.pic.gameObject); if (w.a) Kit.Kill(w.a.gameObject); if (w.b) Kit.Kill(w.b.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float Clx(float X, float pad = 220) => Clamp(X, L0 + pad, L1 - pad); void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; } static float Ease(float k) => k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); Arm Hand(int s, int i) => arms[(s > 0 ? 4 : 0) + i];
        /// From the way she is turned to the way the room is (y down), and back.
        static Vector2 Out(Vector2 v, float deg) { float r = deg / DEG, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(v.x * c + v.y * s, -v.x * s + v.y * c); }
        protected override Box BodyBox() { float q = Abs(Sin(ang / DEG)), W = Lerp(58, 82, q), H = Lerp(82, 58, q); return new Box(cx - W, cy - H, W * 2, H * 2); }
        public override IEnumerable<Box> HurtBoxes() { yield return BodyBox(); yield return Lump("sac", 0, 3.6f, 180, 150); yield return Lump("skirt", 0, -1.2f, 104, 74); }
        /// Brushing against her does nothing. She is only dangerous while she is throwing herself at something.
        public override IEnumerable<Box> HitBoxes() { if (ram && !stunned) { var q = BodyBox(); yield return new Box(q.x + 9, q.y + 9, q.w - 18, q.h - 18); } foreach (var q in hits) yield return q; }
        Vector2 Shoulder(Arm a) => new Vector2(cx, cy) + Out(new Vector2(a.s * (40 + a.i * 5), -44 + a.i * 20), ang);

        Vector2 RestTip(Arm a, float t)
        {
            float s = a.s; int i = a.i; float sw = Sin(t * 1.3f + i * 1.7f + s) * 12; Vector2 V(float X, float Y) => new Vector2(cx + s * X, Min(G - 8, Y));
            if (mode == "dormant") { float busy = still > .25f ? 1 : .06f; work_ += busy * .004f; return i is 1 or 2 ? V(30 + i * 30 + Sin(work_ * 5 + i * 2.2f + s) * 26, G - 372 + i * 26 + Cos(work_ * 5 + i * 1.3f + s * .7f) * 16) : V(90 + i * 40, cy + 170); }
            switch (stunned ? "open" : pose)
            {
                case "raise": return V(74 + i * 74, cy - 262 + i * 40 + sw * .3f);
                case "listen": return V(70 + i * 88, Min(G - 120, cy + 250 - Abs(i - 1.5f) * 22 + Sin(t * 7 + i * 2) * 4));
                case "spread": return V(196 + i * 30, cy - 190 + i * 112 + sw * .2f);
                case "close": return V(24 + i * 7, Max(cy + 60, G - 152 + i * 40));
                case "cradle": return V(64 + i * 44, cy - 236 + i * 44 + sw * .4f);
                case "open": return V(82 + i * 48, cy + 138 + i * 13 + Sin(t * 2.2f + i + s) * 10);
                case "weave": return V(90 + 60 * Sin(t * 6 + i * 1.4f + (s > 0 ? 1.6f : 0)), cy + 60 + i * 30 + Cos(t * 6 + i) * 18);
                default: float an = new[] { -1f, -.4f, .28f, .85f }[i], R = i is 1 or 2 ? 315 : 262; return V(Cos(an) * R + sw * .3f, cy + Sin(an) * R + sw);
            }
        }
        float work_;

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(8, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref open, stunned || mode == "dying" ? 1 : tOpen); E(ref hunch, tHunch); E(ref listen, tListen); E(ref sac, tSac); E(ref crack, tCrack); E(ref jaw, crack > .5f ? tele > 0 || stunned ? 1 : .35f : 0); dim = Mathf.MoveTowards(dim, mode == "dormant" ? .55f : 1, dt * 1.4f); twang = Max(0, twang - dt * 1.5f);
            float vX = (cx - ox) * 60; ox = cx; tiltV += (-tilt * 46 - tiltV * 6 + (loco == "rope" ? vX * .34f : 0)) * dt; tilt = Clamp(tilt + tiltV * dt, -11, 11); if (loco == "crawl" && upright) { at = On("ceil", cx); stance = cy - ceil; runV = -vX; }
            if (loco != "air" && !(loco == "crawl" && !upright)) ang = Mathf.LerpAngle(ang, lean, U.Damp(loco == "swing" ? 14 : 7, dt)); feet = ang; moorX += ((loco is "swing" ? moorX : cx) - moorX) * U.Damp(loco == "rope" ? 6 : .7f, dt); still = Abs(bead.cx - beadWas) < .6f ? still + dt : 0; beadWas = bead.cx;
            Fence(); Gait(dt); foreach (var a in arms) { if (!a.walks) { var to = a.tgt ?? RestTip(a, age); a.tip += (to - a.tip) * Min(1, a.rate * dt); } a.glow = Max(0, a.glow - dt * 2); a.bare -= dt; }
            for (int i = ripples.Count - 1; i >= 0; i--) if ((ripples[i].t += dt) > .7f) ripples.RemoveAt(i); Works(dt); Webs(dt);
            for (int i = woven.Count - 1; i >= 0; i--) { var s = woven[i]; s.t += dt; if (s.t > s.life && !s.gone) { s.gone = true; s.solid.active = false; Sfx("rustle", 1, 1.3f); fx.Fluff(s.solid.box.cx, s.solid.box.y + 6, 9, Palette.Bone, 200); fx.Bits(s.solid.box.cx, s.solid.box.y + 6, 7, Palette.Red, 220); } if (s.t > s.life + .6f) { Drop(s); woven.RemoveAt(i); } }
            strands.RemoveAll(s => s.dead); if (mode == "fight" && sac > .5f && Rnd() < .16f) { var q = new Vector2(cx, cy) + Out(new Vector2(Pick(-1, 1) * Rand(70, 112), -126 + Rand(-30, 40)), ang); fx.Bits(q.x, q.y, 1, Palette.Red, 60, 1.57f, 1, .15f, .8f); }
            if (mode == "dying") Fall(dt); else if (mode is "intro" or "fight") Frame();
        }
        /// The gate is only three tiles high: nobody hops over it and out of the fight.
        void Fence() { if (!g.arenaLock) return; float lo = arena.x, hi = L1; foreach (var m in room.markers) if (m.kind == "gate") { if (m.tx * 64 < room.PxW) lo = Max(lo, m.tx * 32 + 33); else hi = Min(hi, m.tx * 32 - 1); } bead.m.b.x = Clamp(bead.m.b.x, lo, hi - bead.m.b.w); }
        /// The heddles go up and down in two sets, and carry whoever stands on them.
        void Works(float dt)
        {
            if (mode == "fight") Loom(dt);
            foreach (var t in treads) { t.rise = Mathf.MoveTowards(t.rise, 1, dt * .7f); float up = Lerp(t.Y - 340, t.Y + Sin(age * 1.35f + t.ph) * 82, Ease(t.rise)), was = t.solid.box.y; var b = bead.m.b; if (bead.m.grounded && Abs(b.y + b.h - was) < 3 && b.x < t.solid.box.x + t.solid.box.w && b.x + b.w > t.solid.box.x && !room.Blocked(b.x, b.y + up - was, b.w, b.h)) bead.m.b.y += up - was; t.solid.box.y = up; t.solid.active = t.rise > .8f; }
        }
        /// Third phase: the web comes in from both sides, slowly, until Bead cuts it open.
        void Webs(float dt)
        {
            if (mode == "dying") insetTo = 0; else if (phase > 2 && insetTo > 0 && mode == "fight" && knot == null) insetTo = Min(430, insetTo + 9 * dt); if (Abs(insetTo - inset) < .01f && inset == 0) { foreach (var s in webS) if (s != null) s.active = false; return; } string side = SideAt(at, out float v); float was = inset; inset = Mathf.MoveTowards(inset, insetTo, (insetTo < inset ? 1500 : 420) * dt); arena = new Box(room0.x + inset, room0.y, room0.w - 2 * inset, room0.h); at = Raw(side, Clamp(v, side is "floor" or "ceil" ? L0 : 0, side is "floor" or "ceil" ? L1 : PH)); if (loco == "crawl" && !upright && mode == "fight" && !stunned) Cling(); foreach (var a in arms) a.held &= Abs(inset - was) < 3;
            for (int s = 0; s < 2; s++) { webS[s] ??= Web(); var q = webS[s]; q.active = inset > 6; q.box = new Box(s == 0 ? room0.x - 40 : L1, room0.y, inset + 40, room0.h); var b = bead.m.b; if (!q.active || !q.box.Hits(b)) continue; bead.m.b.x = s == 0 ? L0 + .5f : L1 - b.w - .5f; if (s == 0 ? bead.m.vx < 0 : bead.m.vx > 0) bead.m.vx = 0; }
        }
        DynSolid Web() { var d = new DynSolid(); room.dyn.Add(d); return d; }
        /// She is as tall as the room: the camera draws back until floor and beam are both in it.
        void Frame()
        {
            if (mode == "intro" && !Met) { g.cam.focus = new Vector2(Lerp(bead.cx, cx, .5f), G + 52 - 32 * g.cam.HalfH); g.cam.focusZoom = introT < 6.2f ? 1.08f : lens; return; }
            float bx = bead.cx, hw = 32 * (g.cam.HalfW - 3.4f), hh = 32 * g.cam.HalfH; g.cam.focus = new Vector2(Clamp((bx + cx) / 2, bx - hw, bx + hw), G + 58 - hh); g.cam.focusZoom = lens;
        }
        void Fall(float dt)
        {   // her thread has gone. She falls, and at the last the stitches let go of her eyes
            float floor = G - 142; if (cy > floor - 12) sat = Min(1, sat + dt * 5); fallV += 1500 * dt; float ny = Min(cy + fallV * dt, floor); if (ny >= floor && fallV > 220) { Shake(10); Sfx("slam", 1.4f, .8f); fx.Dust(cx, G, 24, look.dust, 380); fx.Fluff(cx, G - 10, 14, Palette.Bone, 320, -1.57f, 2.6f); fallV *= -.18f; } else if (ny >= floor) fallV = 0; SetC(cx, ny); foreach (var a in arms) a.tgt = new Vector2(cx + a.s * (120 + a.i * 62), Min(G - 10 - a.i % 2 * 8, cy + (dieT < .5f ? -140 : 200)));
            if (dieT > .9f) wake = Mathf.MoveTowards(wake, 1, dt * 2.2f); if (dieT > .9f && dieT - dt <= .9f) { Sfx("tick", 1.5f, .7f); foreach (int s in new[] { -1, 1 }) fx.Bits(cx + s * 20, cy - 16, 6, Palette.Red, 160); } g.cam.focus = new Vector2(cx, Min(cy - 20, G - 150)); g.cam.focusZoom = .82f;
        }

        // ================================================================= the entrance
        /// Two pale hands hang out of the dark, working. They stop whenever Bead moves.
        protected override void Idle(float dt) { loco = "dark"; if (still < .02f && Rnd() < .06f) twang = Max(twang, .22f); }
        protected override void OnStart() { speedMul = 1.12f; pose = "idle"; tel = 0; if (Met) { loco = "rope"; big = 1; return; } Mood("#8f8fd0", .2f, .9f); foreach (var a in arms) { a.tgt = new Vector2(cx + a.s * 60, G - 900); a.rate = 5; } }
        int tel; static readonly float[] Lands = { 1.5f, 2.2f, 2.75f, 3.15f, 3.45f, 3.65f, 3.8f, 3.92f }; static readonly int[] Order = { 1, 5, 2, 6, 3, 7, 0, 4 };
        protected override void IntroUpdate(float dt, float t)
        {
            bool Now(float a) => t > a && t - dt <= a; if (Met) { float k_ = Ease(Mathf.Clamp01(t / 1.3f)); SetC(cx, Lerp(G - 760, hy, k_)); if (Now(.9f)) { pose = "raise"; twang = 1; Sfx("bell", 1, .7f); Shake(5); } if (Now(1.6f)) pose = "idle"; return; }
            // hands first, out of the dark, one after another, all round Bead ... then the face, much too large
            float X = Clx(bead.cx, 330); if (t < 1.2f) { SetC(cx, G - 1000 + (G - 760 - G + 1000) * Max(0, 1 - t * 2)); return; } if (Now(1.2f) || big == 1 && t < 6) { big = 2.15f; SetC(X, G - 960); Jumped(); foreach (var a in arms) { a.tgt = a.tip = new Vector2(X + a.s * (170 + a.i * 60), G - 760); a.shown = a.tip - new Vector2(cx, cy); } }
            if (t < 6.2f)
            {
                SetC(cx, Lerp(G - 960, G - 330, Ease(Mathf.Clamp01((t - 3.9f) / 1.25f)))); while (tel < 8 && t > Lands[tel] - .16f) { var a = arms[Order[tel]]; a.tgt = new Vector2(cx + a.s * (150 + a.i * 92), G - 6); a.rate = 34; a.want = "hand"; a.aim = PI / 2 - a.s * .25f; a.glow = 1; tel++; }
                for (int i = 0; i < 8; i++) if (Now(Lands[i])) { var a = arms[Order[i]]; fx.Dust(a.tip.x, G, 8, look.dust, 240); Shake(3 + i * .4f, .12f); Sfx("land", 1.4f, .5f + i * .02f); twang = .5f; } if (Now(4.0f)) Sfx("rustle", 1.2f, .6f); if (Now(5.2f)) { Sfx("tick", 1.4f, .6f); twang = .4f; } nodTo = t > 5.2f ? 13 : 0; return;
            }
            if (Now(6.2f)) { nodTo = 0; tele = 1; loco = "rope"; pose = "raise"; Reveal(null, .6f); Mood("#c8c4ff", .95f, .5f); twang = 1; fx.Ring(cx, cy, 60, 700, 1, Pale); Sfx("bell", 1.3f, .7f); g.hud.Flash(Pale.A(.35f), .4f); g.cam.Punch(1); foreach (var a in arms) { a.tgt = null; a.aim = null; a.want = null; a.rate = 11; a.glow = 1.4f; } }
            { float k = Mathf.Clamp01((t - 6.25f) / .7f); big = Lerp(2.15f, 1, Ease(k)); SetC(cx, Lerp(G - 330, hy, Ease(k))); if (Now(7.2f)) pose = "idle"; }
        }
        float nodTo; void Day() { if (phase > 2) Mood("#a48cff", .52f, 1.2f); else if (phase > 1) Mood("#ffb896", .9f, 1.2f); else Unmood(.8f); }

        protected override void OnInterrupt()
        {
            pose = "idle"; tListen = tHunch = tOpen = 0; ram = noStagger = tangledUp = towed = false; tele = 0; lean = 0; big = 1; lens = 1.3f; foreach (var a in arms) { a.tgt = null; a.aim = null; a.rate = 8; a.want = null; } EndShuttle(); foreach (var s in strands) s.Cut(); foreach (var w in woven) w.life = Min(w.life, w.t); foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; if (knot != null) knot.dead = true; knot = null; if (comb != null) comb.dead = true; comb = null; if (loco is "swing" or "air") loco = "air"; Day();
        }
        void EndShuttle() { if (shuttleS != null) shuttleS.dead = true; shuttleS = null; thrower = null; if (shuttlePic) shuttlePic.enabled = false; if (weft) weft.enabled = false; }
        protected override IEnumerator Staggered()
        {
            stunned = true; pose = "open"; Sfx("bossHit", 1.5f); Shake(7); g.SlowMo(.35f, .3f); fx.Spark(cx, cy - 40, 14, Palette.Candle, 380); fx.Bits(cx, cy, 16, Palette.Red, 380); tiltV += 90 * -DirTo(); yield return Slump(.35f); yield return stunFor > 0 ? stunFor : cfg.staggerTime; stunFor = 0; stunned = false; pose = "idle"; yield return Mount("floor", cx, .25f);
        }
        float stunFor;
        float loomT = 3; int loomN;
        /// The loom goes on working whatever she is doing: spare shuttles cross the room in the second act, and in the third the web walls string a thread across at the height Bead is at.
        void Loom(float dt)
        {
            if (phase < 2 || !hittable || tangledUp || stunned || LastAttack is "cocoon" or "batten" or "shuttle" or "unweave") { loomT = Max(loomT, 1.2f); return; } if ((loomT -= dt * speedMul) > 0) return; loomN++;
            if (phase > 2) { loomT = 2.9f; float Y = Clamp(bead.cy, G - 420, G - 16); Line(L0, Y, L1, Y, .62f, .3f, 12, loomN % 2 == 0); return; }
            loomT = 3.1f; int d = loomN % 2 == 0 ? 1 : -1; float y0 = loomN % 3 == 0 ? G - 112 : G - 22, lead = .6f; Warn(L0, y0 - 20, arena.w, 40, lead); g.After(lead / speedMul / Game.Pace, () => { if (dead || mode != "fight" || phase != 2 || !hittable) return; Sfx("throw", .8f, 1.2f); var s = Fire(d > 0 ? L0 + 30 : L1 - 30, y0, d * 1150, 0, new Opt { art = "none", r = 14, boxW = 90, boxH = 26, ignoreWalls = true, pierce = true, life = arena.w / 1150, noScale = true }); var p = Art.Put(s.tr, "boss/weaver.shuttle", Art.Actor + 7); p.transform.localScale = new Vector3(d, 1, 1); });
        }
        protected override void OnDeath() { OnInterrupt(); Unmood(.6f); foreach (var t in treads) { t.solid.active = false; fx.Bits(t.X, t.solid.box.y, 12, Palette.Bone, 300); Drop(t); } treads.Clear(); cut = true; loco = "air"; ang = Mathf.DeltaAngle(0, ang); fallV = -160; tiltV = 60; pose = "open"; foreach (var a in arms) a.rate = 5; foreach (var p in pins) p.Key.dead = true; }
        protected override void OnFinish() { g.cam.focus = null; foreach (var l in new[] { rope, stump }) l.enabled = false; g.hud.Banner("The Weaver sits down", "She knew the clasp the moment it touched her thread."); }

        // ================================================================= getting about. She lives on the inside edge of the room: `at` runs along the floor, up the right wall, back along her beam and down the left
        string loco = "dark"; float at, stance = 190, ang, runV, lean, big = 1, moorX, inset, insetTo, ceil; bool upright, ram; Box room0; Vector2 tow; bool towed;
        float PW => arena.w; float PH => G - ceil; float Per => 2 * (PW + PH); static float Mod(float a, float m) => (a % m + m) % m;
        void Edge(float u, out Vector2 p, out Vector2 n) { u = Mod(u, Per); if (u < PW) { p = new Vector2(L0 + u, G); n = new Vector2(0, -1); return; } u -= PW; if (u < PH) { p = new Vector2(L1, G - u); n = new Vector2(-1, 0); return; } u -= PH; if (u < PW) { p = new Vector2(L1 - u, ceil); n = new Vector2(0, 1); return; } u -= PW; p = new Vector2(L0, ceil + u); n = new Vector2(1, 0); }
        /// Where on that edge: X for the floor and the beam, height above the floor for the walls.
        float On(string side, float v) => side switch { "right" => PW + Clamp(v, 150, PH - 150), "ceil" => PW + PH + L1 - Clx(v, 190), "left" => 2 * PW + PH + PH - Clamp(v, 150, PH - 150), _ => Clx(v, 190) - L0 };
        float Raw(string side, float v) => side switch { "right" => PW + v, "ceil" => PW + PH + L1 - v, "left" => 2 * PW + PH + PH - v, _ => v - L0 };
        string SideAt(float u, out float v) { u = Mod(u, Per); if (u < PW) { v = L0 + u; return "floor"; } u -= PW; if (u < PH) { v = u; return "right"; } u -= PH; if (u < PW) { v = L1 - u; return "ceil"; } v = PH - (u - PW); return "left"; }
        void Clung(float u, out Vector2 c, out float a) { c = default; var m = Vector2.zero; for (int k = -4; k <= 4; k++) { Edge(u + k * 45, out var p, out var n); c += p + n * stance; m += n; } c /= 9; a = Atan2(-m.x, -m.y) * DEG; }
        void Cling() { Clung(at, out var c, out ang); SetC(c.x, c.y); }
        /// Off a thread (or out of the air) and on to an edge, hands first.
        IEnumerator Mount(string side, float v, float T)
        {
            upright = false; loco = "air"; ram = false; at = On(side, v); float x0 = cx, y0 = cy, a0 = ang; foreach (var a in arms) a.st = 0; for (float t = 0; t < T; t += F) { float k = Min(1, t / T), e = side == "floor" ? k * k : Ease(k); Clung(at, out var c, out float a1); SetC(Lerp(x0, c.x, e), Lerp(y0, c.y, e)); ang = Mathf.LerpAngle(a0, a1, Ease(k)); yield return null; }
            loco = "crawl"; runV = 0; Cling(); Edge(at, out var p, out var n); Thump(p, n, 3); foreach (var a in arms) a.st = 0;
        }
        void Thump(Vector2 p, Vector2 n, float s) { fx.Dust(p.x, p.y, (int)(s * 3), look.dust, 60 * s, Atan2(n.y, n.x), 2.6f); Shake(s, .12f); Sfx("land", .7f, .7f); twang = Max(twang, .3f); }
        /// Along the edge on all her hands. way: 1 = floor, right wall, beam, left wall; -1 the other way about; 0 = whichever is shorter.
        IEnumerator Go(string side, float v, float speed, float tall = 190, int way = 0, Action each = null)
        {
            if (loco != "crawl" || upright) yield return Mount(side == "ceil" || side != "floor" && cy < G - 300 ? "ceil" : "floor", cx, .34f); if (way == 0) way = Mod(On(side, v) - at, Per) < Per / 2 ? 1 : -1; float sp = 160;
            while (true)
            {
                float d = Mod((On(side, v) - at) * way, Per); if (d > Per - 80) d = 0; sp = Min(Mathf.MoveTowards(sp, speed, 3600 * F), 150 + d * 8); stance += (tall - stance) * Min(1, 9 * F); if (d <= Max(2, sp * F)) { at = On(side, v); Cling(); runV = 0; each?.Invoke(); yield break; } at += way * sp * F; runV = way * sp; Cling(); each?.Invoke(); yield return null;
            }
        }
        IEnumerator Stand(float tall, float T) { float s0 = stance; for (float t = 0; t < T; t += F) { stance = Lerp(s0, tall, Ease(Min(1, t / T))); if (loco == "crawl" && !upright) Cling(); yield return null; } stance = tall; }
        /// Eight hands walk by themselves: a hand left too far behind swings over to where it should be, and the ones beside it wait.
        void Gait(float dt)
        {
            int busy = 0; foreach (var a in arms) if (a.st > 0) busy |= 1 << (a.i + (a.s > 0 ? 1 : 0)) % 2; bool walk = loco == "crawl" && !stunned && mode != "dying"; foreach (var a in arms)
            {
                a.walks = walk && a.tgt == null && !(upright && a.i > 1); if (!a.walks) { a.st = 0; a.held = false; continue; } float ideal = at + (upright ? -a.s * (70 + a.i * 90) : a.s * (100 + a.i * 78)) + runV * .09f, d = Abs(Mod(a.pu - ideal + Per / 2, Per) - Per / 2); int grp = 1 << (a.i + (a.s > 0 ? 1 : 0)) % 2;
                if (a.st <= 0 && (!a.held || d > (runV == 0 ? 26 : 64) && ((busy & ~grp) == 0 || d > 150))) { a.T = a.st = Clamp(95 / Max(1, Abs(runV)), .055f, .15f); a.from = a.tip; a.pu = ideal + Mathf.Sign(runV) * (runV == 0 ? 0 : 46); busy |= grp; }
                Edge(a.pu, out var p, out var n); if (a.st > 0) { a.st -= dt; float k = Mathf.Clamp01(1 - a.st / a.T); a.tip = Vector2.Lerp(a.from, p, k) + n * (Sin(k * PI) * 44); if (a.st <= 0) { a.held = true; a.tip = p; if (Abs(runV) > 300) fx.Dust(p.x, p.y, 1, look.dust, 90, Atan2(n.y, n.x), 1.6f); } } else a.tip = p;
            }
        }
        /// Up on her thread; once that is cut, by her own hands from the beam.
        IEnumerator Station(float X, float Y, float T) { X = Clx(X, 210); if (cut && !(loco == "crawl" && upright)) { yield return Go("ceil", X, 1300); upright = true; ang = Mathf.DeltaAngle(0, ang); T = Max(T, .35f); } else if (!cut && loco != "rope") { loco = "rope"; moorX = X; } if (!cut) T = Max(T, Hypot(X - cx, Y - cy) / 1300); yield return Glide(X, Y, T); }
        float ShortUp => cut ? Max(ceil + 262, G - 338) : G - 420;

        // ================================================================= words
        IEnumerator Glide(float X, float Y, float T) { float x0 = cx, y0 = cy; X = Clx(X, 170); for (float t = 0; t < T; t += F) { float k = Ease(Min(1, t / T)); SetC(Lerp(x0, X, k), Lerp(y0, Y, k)); yield return null; } SetC(X, Y); }
        /// Down on the floor in a heap, whatever she was holding on to.
        IEnumerator Slump(float T) { loco = "air"; upright = ram = towed = false; float x0 = Clx(cx, 170), y0 = cy, x1 = cx, a0 = Mathf.DeltaAngle(0, ang), Y = G - 172; for (float t = 0; t < T; t += F) { float k = Min(1, t / T); SetC(Lerp(x1, x0, k), Lerp(y0, Y, k * k)); ang = Lerp(a0, 0, Ease(k)); yield return null; } SetC(x0, Y); ang = 0; if (y0 < G - 260) Thump(new Vector2(x0, G), new Vector2(0, -1), 5); }
        /// The opening after a big move: her hands knotted in her own thread, down within reach.
        IEnumerator Tangled(float T) { pose = "open"; tOpen = 1; tangledUp = true; yield return Slump(.32f); yield return T + .65f; tangledUp = false; tOpen = 0; pose = "idle"; yield return Mount("floor", cx, .16f); }
        void Loose() { foreach (var a in arms) { a.tgt = null; a.aim = null; a.rate = 8; a.want = null; } }
        Strand Line(float x1, float y1, float x2, float y2, float warn, float live, float W, bool red = false, string sfx = "whip") { var s = new Strand(this, new Vector2(x1, y1), new Vector2(x2, y2), warn / speedMul, live / speedMul, W, red, sfx); strands.Add(s); g.Add(s); return s; }
        Shot Needle(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 8; o.color = "#f4f1ea"; var s = Fire(X, Y, VX, VY, o); var p = Art.Put(s.tr, "boss/weaver.needle", Art.Actor + 8); p.transform.localRotation = Quaternion.Euler(0, 0, -s.rot * DEG); pins.Add(new KeyValuePair<Shot, SpriteRenderer>(s, p)); return s; }
        /// Where a ray from here leaves the room (drawn in by `in_` on every side).
        Vector2 RayEnd(Vector2 p, float a, float in_ = 0) { float dx = Cos(a), dy = Sin(a), t = 3000; if (dx > 1e-4f) t = Min(t, (L1 - in_ - p.x) / dx); else if (dx < -1e-4f) t = Min(t, (L0 + in_ - p.x) / dx); if (dy > 1e-4f) t = Min(t, (G - in_ - p.y) / dy); else if (dy < -1e-4f) t = Min(t, (ceil + in_ - p.y) / dy); return p + new Vector2(dx, dy) * Max(0, t); }
        /// One hand draws back and flicks a needle (or a spread of three).
        IEnumerator Flick(int s, int i, float lead, int fan = 1, bool stick = false)
        {
            var a = Hand(s, i); var sh = Shoulder(a); var back = new Vector2(cx, cy) + Out(new Vector2(s * 210, -130), upright || loco != "crawl" ? 0 : ang * .5f); a.rate = 14; a.tgt = new Vector2(Clamp(back.x, L0 + 30, L1 - 30), Clamp(back.y, ceil + 20, G - 60)); a.glow = 1; a.want = "pinch"; a.bare = 0; tele = lead; Sfx("charge", .6f, 1.3f); var ms = new Fx.LineWarning[fan]; for (int k = 0; k < fan; k++) ms[k] = WarnLine(a.tip.x, a.tip.y, bead.cx, bead.cy, 18, lead); float an = 0;
            for (float t = 0; t < lead; t += F) { if (t < lead - .14f) an = Atan2(bead.cy - a.tip.y, bead.cx - a.tip.x); a.aim = an; for (int k = 0; k < fan; k++) { ms[k].a = a.tip; ms[k].b = RayEnd(a.tip, an + (k - (fan - 1) / 2f) * .3f); } yield return null; }
            Sfx("throw"); for (int k = 0; k < fan; k++) { float q = an + (k - (fan - 1) / 2f) * .3f; Needle(a.tip.x, a.tip.y, Cos(q) * 920, Sin(q) * 920, new Opt { life = 2.5f, parry = true, stick = stick, stickLife = 2, pogo = stick ? "yes" : "" }); } a.tgt = a.tip + new Vector2(Cos(an), Sin(an)) * 110; a.rate = 30; a.bare = .6f; a.want = "hand"; fx.Spark(a.tip.x, a.tip.y, 6, Pale, 260); tiltV += s * 26; yield return .1f; a.tgt = null; a.aim = null; a.want = null; a.rate = 8;
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); int p = phase; bool due = p > 2 && inset > 300; float k = due ? 0 : 1; yield return new Attack("scuttle", Scuttle, k * 2.2f, () => phase < 3); yield return new Attack("sling", Sling, k * 2.4f); yield return new Attack("heddle", Heddle, k * 2); yield return new Attack("swing", Swing, 2.3f, () => !cut); yield return new Attack("needles", Needles, k * (d > 300 ? 1.9f : 1)); yield return new Attack("pluck", Pluck, k * 1.7f); yield return new Attack("shuttle", Shuttle, k * 1.7f); yield return new Attack("embrace", Embrace, k * (d < 300 ? 2.6f : 1.1f));
            yield return new Attack("batten", Batten, k * 2.6f, () => phase > 1); yield return new Attack("cradle", Cradle, k * 1.6f, () => phase > 1); yield return new Attack("rain", Rain, k * 1.4f, () => phase > 1); yield return new Attack("orbit", Orbit, k * 3, () => phase > 2); yield return new Attack("cocoon", Cocoon, due ? 5 : .6f, () => phase > 2); yield return new Attack("unweave", Unweave, k * .8f, () => phase > 2);
        }

        /// Across the room on her thread, low over the floor (stay down), a flick or two from the far end, and back again.
        IEnumerator Swing()
        {
            int d = bead.cx < cx ? -1 : 1; if (d > 0 ? cx - L0 < 420 && bead.cx - cx < 200 : false) d = -d; float X0 = Clx(bead.cx - d * 560, 210), X1 = Clx(bead.cx + d * 560, 210); int n = phase > 1 ? 3 : 2; yield return Station(X0, G - 420, .5f);
            for (int i = 0; i < n; i++)
            {
                float A = i % 2 == 0 ? X0 : X1, B = i % 2 == 0 ? X1 : X0, lead = i == 0 ? .65f : .5f, T = i == 0 ? .98f : .8f; if (i == 2) yield return .4f; pose = "spread"; tele = lead; tHunch = 1; Sfx("rustle"); lean = -Mathf.Sign(B - A) * -24; Vector2 At(float k) { float q = .5f - .5f * Cos(k * PI); return new Vector2(Lerp(A, B, q), Lerp(G - 420, G - 212, Mathf.Pow(Sin(k * PI), .75f))); }
                var p = At(.04f); for (int j = 1; j <= 8; j++) { var q = At(.04f + j * .115f); WarnLine(p.x, p.y, q.x, q.y, 132, lead); p = q; } yield return lead; loco = "swing"; ram = true; Sfx("dash", 1.2f, .7f); moorX = (A + B) / 2; for (float t = 0; t < T; t += F) { var q = At(Min(1, t / T)); SetC(q.x, q.y); lean = Mathf.Atan2(q.x - moorX, q.y - (G - 1080)) * DEG; if (Rnd() < .5f) fx.Fluff(cx, cy + 60, 1, Palette.Bone, 60); yield return null; }
                ram = false; loco = "rope"; lean = 0; tHunch = 0; pose = "idle"; Shake(3); if (i < n - 1) { int s = bead.cx > cx ? 1 : -1; yield return Flick(s, 1, .38f); yield return Flick(s, 2, .35f, phase > 1 ? 3 : 1); }
            }
            yield return Tangled(phase > 1 ? 1 : 1.2f);
        }

        /// Down on the floor and across it. Arched low: roll under her. Standing tall with a red thread stretched between her hands: jump it.
        IEnumerator Scuttle()
        {
            int side = bead.cx < mid ? 1 : -1; string A = side > 0 ? "right" : "left", B = side > 0 ? "left" : "right"; yield return Go(A, 210, 1700); yield return Rush(-side, false, phase > 1 ? .5f : .6f); yield return Go(B, 380, 900); yield return Flick(side, 1, .38f, 3); yield return .22f; yield return Rush(side, true, phase > 1 ? .56f : .66f, phase < 2); if (phase > 1) { yield return Go(A, 300, 900); yield return .35f; yield return Rush(-side, false, .5f, true); } yield return Tangled(phase > 1 ? 1 : 1.2f);
        }
        /// One crossing of the floor, wall to wall.
        IEnumerator Rush(int dir, bool wire, float lead, bool trip = false)
        {
            float from = dir > 0 ? L0 : L1, tall = wire ? 268 : 216, sp = (wire ? 700 : 830) * (phase > 2 ? 1.12f : 1); string back = dir > 0 ? "left" : "right"; yield return Go(back, 175, 900, 200); tele = lead; tHunch = 1; Sfx("warn", .8f); if (wire) { Warn(L0, G - 46, arena.w, 38, lead, Blood); Warn(L0, G - tall - 74, arena.w, 156, lead); } else Warn(L0, G - tall - 74, arena.w, 156, lead);
            for (float t = 0; t < lead; t += F) { if (Mathf.FloorToInt(t * 9) != Mathf.FloorToInt((t - F) * 9)) { var h = Hand(dir, Mathf.FloorToInt(t * 9) % 2 + 1); h.held = false; h.pu += 1; twang = .4f; Sfx("tick", .8f, .7f); } yield return null; }
            Sfx("dash", 1.1f, .6f); Strand s = null; if (wire) { s = Line(cx, G - 26, cx, G - 26, 0, 9, 12, true, "laser"); s.track = z => { z.A = new Vector2(Clamp(cx - 128, L0, L1), G - 27); z.B = new Vector2(Clamp(cx + 128, L0, L1), G - 27); }; s.track(s); }
            string to = dir > 0 ? "right" : "left"; float stop = Clx(bead.cx + dir * 330, 230); yield return Go(trip ? "floor" : to, trip ? stop : 185, sp, tall, dir, () => { ram = cx > L0 + 190 && cx < L1 - 190; if (Rnd() < .3f) fx.Dust(cx - dir * 120, G, 1, look.dust, 140); if (wire) { int q = 0; foreach (int sd in new[] { -1, 1 }) { var h = Hand(sd, 0); h.tgt = new Vector2(Clamp(cx + sd * 128, L0 + 6, L1 - 6), G - 27); h.rate = 60; h.want = "pinch"; h.aim = PI / 2; q++; } } }); ram = false; tHunch = 0; s?.Cut(); Loose(); Shake(5); Sfx("slam", .7f, .8f);
        }

        /// Head down along the beam, letting the warp fall behind her thread by thread. Stand between; then she comes back, and lets the other half go.
        IEnumerator Heddle()
        {
            int d = bead.cx < cx ? -1 : 1; float b0 = bead.cx, X0 = Clx(b0 - d * 620, 190), X1 = Clx(b0 + d * 620, 190); const float sp = 112; int n = phase > 1 ? 3 : 2; float warn = phase > 1 ? .48f : .54f, run = phase > 1 ? 760 : 640; yield return Go("ceil", X0, 1400);
            for (int i = 0; i < n; i++)
            {
                float A = i % 2 == 0 ? X0 : X1, B = i % 2 == 0 ? X1 : X0; int w = B > A ? 1 : -1, last = -99; tele = .4f; twang = 1; Sfx("rustle"); yield return .25f; int beat = i; yield return Go("ceil", B, run, 190, B > A ? -1 : 1, () => { float X = cx + w * 40; int k = Mathf.FloorToInt((X - b0) / sp * w); if (k == last) return; last = k; float at_ = b0 + (k * w + (beat % 2 == 0 ? .5f : 0)) * sp; if (at_ < L0 + 12 || at_ > L1 - 12) return; Line(at_, ceil, at_, G, warn, .34f, 14, false, k % 2 == 0 ? "whip" : null); twang = .6f; }); if (i < n - 1) yield return Flick(bead.cx > cx ? 1 : -1, 1, .4f, 3);
            }
            yield return .25f; yield return Embrace();
        }

        /// She plucks a thread straight through where Bead stands and hauls herself along it, hands first, to whatever is on the far side. Hit, hit ... and hit.
        IEnumerator Sling()
        {
            int n = phase > 2 ? 5 : phase > 1 ? 4 : 3; if (loco != "crawl") yield return Go(Rnd() < .5f ? "left" : "right", 330, 1300); else if (Hypot(bead.cx - cx, bead.cy - cy) < 430) yield return Mount("ceil", bead.cx < mid ? bead.cx + 520 : bead.cx - 520, .42f);
            for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1; if (i > 0 && Hypot(bead.cx - cx, bead.cy - cy) < 430) yield return Mount("ceil", bead.cx < mid ? bead.cx + 520 : bead.cx - 520, .42f); if (last) { yield return .45f; twang = 1; } float lead = last ? .64f : i == 0 ? .62f : .5f; tele = lead; Sfx("charge", .8f, .9f + i * .1f); var c = new Vector2(cx, cy); float an = Atan2(bead.cy - cy, bead.cx - cx); var m = WarnLine(cx, cy, bead.cx, bead.cy, 118, lead); tow = c; towed = true; Vector2 end = c;
                for (float t = 0; t < lead; t += F) { if (t < lead - .22f) an = Atan2(bead.cy - 6 - cy, bead.cx - cx); end = RayEnd(c, an); var q = new Vector2(Cos(an), Sin(an)); if ((end - c).magnitude < 420 && Abs(q.y) < .8f) end = RayEnd(c, an); m.a = c + q * 60; m.b = end; tow = Vector2.Lerp(c, end, Min(1, t / .18f)); for (int s = -1; s <= 1; s += 2) { var h = Hand(s, 1); h.tgt = c + q * 190 + new Vector2(-q.y, q.x) * s * 22; h.want = "claw"; h.aim = an; h.rate = 16; } yield return null; }
                var dir = new Vector2(Cos(an), Sin(an)); float D = Max(40, (end - c).magnitude - 178), T = Max(.16f, D / 1750), a0 = ang, a1 = Mathf.Atan2(dir.x, dir.y) * DEG; loco = "air"; ram = true; Sfx("dash", 1.3f); Sfx("whip"); foreach (var a in arms) { a.rate = 40; a.want = "claw"; a.aim = an; }
                for (float t = 0; t < T; t += F) { float k = Min(1, t / T); var p = c + dir * D * k; SetC(p.x, p.y); ang = Mathf.LerpAngle(a0, a1, Min(1, k * 3)); foreach (var a in arms) a.tgt = p + dir * (a.i < 2 ? 178 - a.i * 14 : -150 + a.i * 20) + new Vector2(-dir.y, dir.x) * a.s * (a.i < 2 ? 26 + a.i * 26 : 70 + a.i * 20); var f = p + dir * 140; hits.Add(new Box(f.x - 44, f.y - 44, 88, 88)); if (Rnd() < .6f) fx.Fluff(p.x, p.y, 1, Palette.Bone, 80); yield return null; }
                ram = towed = false; Shake(7, .2f); Sfx("slam", 1.1f); g.cam.Punch(.4f); fx.Dust(end.x, end.y, 12, look.dust, 300, an + PI, 2.6f); fx.Spark(end.x, end.y, 8, Pale, 380, an + PI, 2); Loose(); string sd = Min(end.x - L0, L1 - end.x) < 3 ? end.x < mid ? "left" : "right" : end.y > G - 3 ? "floor" : "ceil"; yield return Mount(sd, sd is "floor" or "ceil" ? end.x : G - end.y, .13f); Line(c.x, c.y, end.x, end.y, .3f, last ? .9f : 1.5f, 11); if (last) break; if (phase > 1 && i % 2 == 0) yield return Flick(bead.cx > cx ? 1 : -1, 1, .36f); else yield return .06f;
            }
            yield return Tangled(phase > 1 ? 1.05f : 1.25f);
        }

        /// From one wall and then the other, with a run along the beam between.
        IEnumerator Needles()
        {
            int s = bead.cx < mid ? 1 : -1; int n = phase > 1 ? 3 : 3; for (int w = 0; w < 2; w++)
            {
                yield return Go(s > 0 ? "right" : "left", 360, 1900); for (int i = 0; i < n; i++) { bool last = i == n - 1; if (last) yield return .22f; yield return Flick(-s, i % 2 + 1, last ? .5f : .36f, last || phase > 1 ? 3 : 1, phase > 1); } s = -s;
            }
            yield return .2f; yield return Embrace();
        }

        class Spear { public float x, t; public Arm a; public bool done; }
        /// The light goes. She hangs above with her fingers out, and every step on the floor is felt, and speared a beat later. Ledges and air she cannot feel.
        IEnumerator Pluck()
        {
            Mood("#7f86d8", .26f, .5f); yield return Station(Clx(bead.cx + Rand(-100, 100), 260), ShortUp, .55f); pose = "listen"; tListen = tHunch = 1; tele = .6f; Sfx("rustle"); yield return .75f; float T = phase > 2 ? 4 : phase > 1 ? 3.6f : 3.2f, gap = phase > 2 ? .4f : .47f, lead = phase > 2 ? .38f : .42f, cd = .2f; int max = phase > 2 ? 8 : phase > 1 ? 6 : 5, n = 0, side = 1; var q = new List<Spear>();
            for (float t = 0; t < T || q.Count > 0; t += F)
            {
                bool felt = bead.m.grounded && bead.m.b.y + bead.m.b.h >= G - 6; cd -= F; if (t < T) SetC(Clx(cx + Clamp((bead.cx - cx) * 2.4f, -250, 250) * F, 200), ShortUp + Sin(t * 2.6f) * 16);
                if (t < T && felt && cd <= 0 && n < max) { float X = Clamp(bead.cx, L0 + 30, L1 - 30); n++; cd = gap; side = -side; ripples.Add(new Ripple { x = X }); Sfx("tick", 1.2f); Warn(X - 34, G - 170, 68, 170, lead); var a = Hand(X < cx ? -1 : 1, side > 0 ? 2 : 3); a.tgt = new Vector2(X, G - 215); a.aim = PI / 2; a.want = "pinch"; a.bare = 0; a.rate = 14; a.glow = 1; q.Add(new Spear { x = X, t = lead, a = a }); }
                foreach (var s in q) { s.t -= F; if (s.t > 0 || s.done) continue; s.done = true; Zone(s.x - 30, G - 170, 60, 170, .12f); s.a.tgt = new Vector2(s.x, G - 62); s.a.rate = 42; Sfx("thrust", 1.2f); Shake(3, .12f); fx.Slash(s.x, G - 90, PI / 2, 190, Pale, .18f); fx.Dust(s.x, G, 5, look.dust, 220); fx.Spark(s.x, G - 6, 6, Pale, 320, -1.57f, 1.6f); }
                for (int i = q.Count - 1; i >= 0; i--) if (q[i].done && q[i].t < -.26f) { var a = q[i].a; if (a.tgt is Vector2 v && Abs(v.x - q[i].x) < 1) { a.tgt = null; a.aim = null; a.rate = 8; a.want = null; } q.RemoveAt(i); }
                yield return null;
            }
            Loose(); tele = .85f; Sfx("warn"); twang = 1; foreach (var a in arms) if (!(cut && a.i < 2)) { a.tgt = new Vector2(a.tip.x, G - 60); a.want = "pinch"; a.aim = PI / 2; }   // the whole floor warp is drawn tight: be off the floor
            var fl = Line(L0, G - 8, L1, G - 8, .85f, .28f, 18, false, "laser"); fl.onLive = () => { Shake(5, .4f); twang = 1; foreach (var a in arms) if (a.tgt is Vector2 v) { a.tgt = v + new Vector2(0, -46); a.rate = 26; } }; yield return 1.15f; Loose(); tListen = tHunch = 0; Day(); yield return Tangled(phase > 2 ? 1 : 1.2f);
        }

        /// The shuttle runs the low lane (jump), and she runs the beam to be there before it. It comes home along the high lane (stay down), and so does she.
        IEnumerator Shuttle()
        {
            int side = bead.cx < mid ? 1 : -1, dir = -side; const float grab = 290; string Near(int s) => s > 0 ? "right" : "left"; yield return Go(Near(side), grab, 1400); var a = Hand(side > 0 ? -1 : 1, 0); float low = G - 22, high = G - 112; shuttlePic.enabled = weft.enabled = true; shuttleAng = 0; Shot s = null; int n = phase > 1 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                float lane = i % 2 == 0 ? low : high; a = Hand(i % 2 == 0 ? -side : side, 1); a = Hand(-dir > 0 ? -1 : 1, 1); thrower = a; float X0 = -dir > 0 ? L1 - 60 : L0 + 60; a.tgt = new Vector2(X0 + dir * 60, lane - 70); a.aim = dir > 0 ? .6f : PI - .6f; a.rate = 14; a.glow = 1; a.want = "pinch"; shuttleDir = dir; tele = .6f; Sfx("charge", .7f); Warn(L0, lane - 22, arena.w, 44, i == 0 ? .62f : .5f); yield return i == 0 ? .62f : .5f;
                Sfx("throw", 1.3f); Shake(3, .15f); a.want = "hand"; a.rate = 30; a.tgt = new Vector2(X0 + dir * 110, lane); if (s != null) s.dead = true; s = shuttleS = Fire(X0 + dir * 60, lane, dir * (phase > 2 ? 1320 : 1200), 0, new Opt { art = "none", r = 16, boxW = 96, boxH = 28, ignoreWalls = true, pierce = true, life = 9, noScale = true }); yield return .1f; a.tgt = null; a.aim = null; a.want = null; a.rate = 8;
                float far = dir > 0 ? L1 - 46 : L0 + 46; void Hold() { if (s == null || s.dead) return; if (dir > 0 ? s.cx >= far : s.cx <= far) { if (s.vx != 0) { Sfx("clink"); Shake(4); fx.Spark(far, lane, 10, Pale, 420); } s.vx = 0; s.x = far - s.r; } } yield return Go(Near(dir), grab, 1900, 190, dir > 0 ? -1 : 1, Hold); for (int q = 0; q < 90 && s != null && !s.dead && s.vx != 0; q++) { Hold(); yield return null; } s.harmful = false; dir = -dir; yield return .12f;
            }
            if (phase > 1 && s != null && !s.dead)
            {   // caught ... and hurled straight at Bead
                a = Hand(-dir > 0 ? -1 : 1, 1); thrower = a; s.o.boxW = s.o.boxH = 1; Sfx("clink"); a.want = "pinch"; a.tgt = new Vector2(cx + dir * 120, cy - 130); a.rate = 12; tele = .6f; Sfx("charge"); var m = WarnLine(s.cx, s.cy, bead.cx, bead.cy, 44, .65f); float an = 0, x0 = s.cx, y0 = s.cy;
                for (float t = 0; t < .65f; t += F) { float k = Min(1, t / .14f); s.x = Lerp(x0, a.tip.x, k) - s.r; s.y = Lerp(y0, a.tip.y, k) - s.r; s.life = 3; if (t < .48f) an = Atan2(bead.cy - s.cy, bead.cx - s.cx); a.aim = an; m.a = new Vector2(s.cx, s.cy); m.b = RayEnd(m.a, an); shuttleDir = Cos(an) < 0 ? -1 : 1; shuttleAng = shuttleDir < 0 ? an - PI : an; yield return null; }
                Sfx("throw", 1.4f); s.harmful = true; s.o.boxW = 56; s.o.boxH = 40; s.vx = Cos(an) * 1400; s.vy = Sin(an) * 1400; a.tgt = a.tip + new Vector2(Cos(an), Sin(an)) * 150; a.rate = 30; a.want = "hand"; while (!s.dead && s.cx > L0 + 20 && s.cx < L1 - 20 && s.cy < G - 20 && s.cy > arena.y) yield return null; Shake(7); Sfx("slam"); fx.Bits(s.cx, s.cy, 12, Palette.Bone, 340); fx.Bits(s.cx, s.cy, 10, Palette.Red, 340); fx.Dust(s.cx, s.cy, 6, look.dust, 260);
            }
            EndShuttle(); Loose(); yield return Go(-dir > 0 ? "right" : "left", 200, 900); yield return Tangled(1.1f);
        }

        /// Straight above Bead, and then not above: eight hands open into a cage and close. Get out sideways.
        IEnumerator Embrace()
        {
            float lead = phase > 1 ? .54f : .64f; if (loco == "crawl") { upright = false; yield return Go("ceil", bead.cx, 1700); } else yield return Station(bead.cx, hy, .35f); float X = Clx(bead.cx, 200); tele = .7f; Sfx("charge"); foreach (var a in arms) { a.glow = 1; a.want = "claw"; } Warn(X - 150, G - 250, 300, 250, lead); if (loco == "rope" || upright) pose = "spread"; yield return lead - .24f; twang = 1;
            loco = "air"; upright = false; { float x0 = cx, y0 = cy, a0 = Mathf.DeltaAngle(0, ang); pose = "spread"; foreach (var a in arms) a.rate = 20; for (float t = 0; t < .24f; t += F) { float k = Min(1, t / .24f); SetC(Lerp(x0, X, k), Lerp(y0, G - 230, k * k)); ang = Lerp(a0, 0, k); yield return null; } }
            ang = 0; pose = "close"; foreach (var a in arms) a.rate = 26; Sfx("slam", 1.2f); Sfx("whip"); Shake(7, .25f); g.cam.Punch(.6f); Zone(X - 150, G - 250, 300, 250, .14f); fx.Fluff(X, G - 110, 12, Palette.Bone, 300); fx.Dust(X, G, 14, look.dust, 320); foreach (int s in new[] { -1, 1 }) fx.Slash(X + s * 70, G - 120, s > 0 ? PI : 0, 190, Pale, .2f); yield return .22f; Loose(); yield return Tangled(phase > 2 ? .95f : 1.15f);
        }

        /// Red thread stretched between her hands, turning, and she walks it after you along the beam. Get out from under, or thread the gaps.
        IEnumerator Cradle()
        {
            yield return Station(Clx(bead.cx + Pick(-1, 1) * 260, 300), hy, .5f); pose = "cradle"; tele = .9f; Sfx("rustle"); int n = phase > 2 ? 3 : 2; const float R = 440, warn = .95f; float live = phase > 2 ? 3.4f : 3, spin = (Rnd() < .5f ? -1 : 1) * (phase > 2 ? .95f : .85f); cradleAng = Rand(0, PI); var ring = WarnCircle(cx, cy, R, warn, Blood);
            for (int i = 0; i < n; i++) { int k = i; var s = Line(cx, cy, cx, cy, warn, live, 13, true, i == 0 ? "laser" : null); s.track = z => { float a = cradleAng + k * PI / n; var d = new Vector2(Cos(a), Sin(a)) * R; var c = new Vector2(cx, cy); z.A = c - d; z.B = c + d; }; s.track(s); }
            for (float t = 0; t < warn + live; t += F)
            {
                if (t < warn) { ring.x = cx; ring.y = cy; } else { cradleAng += spin * F; twang = .5f; SetC(Clx(cx + Clamp((bead.cx - cx) * 2, -1, 1) * 125 * F, 200), hy + Sin(t * 2) * 14); }
                for (int i = 0; i < 2; i++) { float a = cradleAng + i % n * PI / n, d = 205; var v = new Vector2(Cos(a), Sin(a)); if (v.x < 0) v = -v; for (int s = -1; s <= 1; s += 2) { var h = Hand(s, 2 + i); h.tgt = new Vector2(cx, cy) + v * s * d; h.aim = Atan2(v.y * s, v.x * s); h.want = "pinch"; h.bare = .2f; h.rate = 20; } } yield return null;
            }
            Loose(); pose = "idle"; yield return Tangled(1.1f);
        }

        /// Pins fall from the cloth and leave one pocket. They stick: bounce off them. She has already gone somewhere else.
        IEnumerator Rain()
        {
            yield return Go("ceil", Clx(bead.cx + Pick(-1, 1) * 420), 1500); tele = .6f; Sfx("rustle"); twang = 1; const float gap = 150, g0 = 1500, v0 = 520; int waves = phase > 2 ? 2 : 1; for (int w = 0; w < waves; w++)
            {
                float gc = Clamp(bead.cx + Pick(-1, 1) * Rand(60, 170), L0 + 120, L1 - 120), top = ceil + 10, fall = (-v0 + Mathf.Sqrt(v0 * v0 + 2 * g0 * (G - 12 - top))) / g0, lead = Max(1, fall + .35f); var xs = new List<float>(); for (float X = L0 + 30; X < L1 - 20; X += 58) if (Abs(X - gc) > gap / 2 + 10) xs.Add(X + Rand(-5, 5));
                foreach (var X in xs) Warn(X - 14, top, 28, G - top, lead * speedMul); WarnFloor(gc - gap / 2, gap, (lead + .6f) * speedMul, 8, Haven); yield return (lead - fall) * speedMul; Sfx("burst"); Shake(6); foreach (var X in xs) Needle(X, top, 0, v0, new Opt { life = 3, gravity = g0, stick = true, stickLife = 1.7f, pogo = "yes", noScale = true }); yield return Go("ceil", cx > mid ? L0 + 260 : L1 - 260, 1300); yield return .15f;
            }
            yield return Go(cx > mid ? "right" : "left", 330, 1200); yield return Sling();
        }

        /// The loom beats up: a wall of steel teeth with one gap in it goes across the room, she walks the beam behind it and pushes. Then it comes back, and the gap has moved.
        IEnumerator Batten()
        {
            int d = bead.cx < mid ? -1 : 1; yield return Go("ceil", d > 0 ? L0 + 200 : L1 - 200, 1500); int[] rows = Rnd() < .5f ? new[] { 2, 0, 3 } : new[] { 3, 1, 2 }; int n = phase > 2 ? 3 : 2; for (int i = 0; i < n; i++)
            {
                float X0 = d > 0 ? L0 + 24 : L1 - 24, lead = i == 0 ? 1.05f : .8f; int r = rows[i]; if (comb == null || comb.dead) g.Add(comb = new Comb(this, X0)); comb.Turn(d, r); comb.X = X0; tele = lead; if (r > 0) Warn(L0, G - r * 50, arena.w, r * 50, lead); Warn(L0, G - (r + 3) * 50 - 130, arena.w, 130, lead); Sfx("warn"); Sfx("rustle", 1, .6f); for (float t = 0; t < lead; t += F) { comb.X = X0 + Sin(t * 50) * 2; yield return null; }
                comb.on = true; Sfx("slam", .8f, .7f); Shake(4, .3f); float sp = i > 0 ? 760 : 620, goal = d > 0 ? L1 - 24 : L0 + 24; int way = d > 0 ? -1 : 1; string side = "ceil"; var c = comb; IEnumerator push = Go(side, d > 0 ? L1 - 190 : L0 + 190, sp, 190, way); while (c != null && !c.dead && (goal - c.X) * d > 0) { if ((c.X - cx) * d > 150 || (goal - c.X) * d < 200) Push(push); c.X += d * sp * F; foreach (int s in new[] { 1 }) { var h = Hand(-d, 0); h.tgt = new Vector2(c.X - d * 14, ceil + 120); h.want = "claw"; h.aim = d > 0 ? 0 : PI; h.rate = 40; } if (Rnd() < .5f) fx.Dust(c.X, G, 1, look.dust, 120); yield return null; }
                c.X = goal; c.on = false; Shake(8, .25f); Sfx("slam", 1.2f, .8f); g.cam.Punch(.4f); Loose(); d = -d; yield return .15f;
            }
            comb.Leave(); comb = null; yield return .1f; yield return Embrace();
        }
        /// Runs one frame of a script that is being run beside another.
        static void Push(IEnumerator e) { if (e.MoveNext() && e.Current is IEnumerator) { } }

        // ================================================================= third phase
        /// Round and round the room: floor, wall, beam, wall. Needles from above, and over Bead's head or under Bead's feet each time she comes by.
        IEnumerator Orbit()
        {
            int d = bead.cx < cx ? -1 : 1; string A(int k) => k > 0 ? "right" : "left"; yield return Go(A(-d), 210, 1500); for (int i = 0; i < 3; i++)
            {
                yield return Rush(d, i == 1, i == 0 ? .7f : .6f, i == 2); if (i == 2) break; float next = 0; yield return Go(A(d), 330, 1500); int k = 0; yield return Go("ceil", d > 0 ? L0 + 200 : L1 - 200, 1250, 190, d, () => { if ((next -= F) > 0 || Abs(cx - bead.cx) > 480) return; next = .2f; k++; float X = cx; Warn(X - 14, cy, 28, G - cy, .45f); g.After(.45f / speedMul / Game.Pace, () => { if (!dead && mode == "fight") Needle(X, ceil + 60, 0, 1500, new Opt { life = 1.6f, stick = true, stickLife = .5f, pogo = "yes", noScale = true }); }); });
            }
            yield return Tangled(1.25f);
        }

        /// She stops trying to hit Bead and starts sewing it in. Thread by thread the tent closes. There is one knot: cut it, and the whole web comes down on her.
        IEnumerator Cocoon()
        {
            noStagger = true; yield return Station(Clx(bead.cx, 360), hy - 70, .55f); float X = cx; pose = "weave"; tele = 1; twang = 1; Mood("#ff5a6a", .42f, .8f); Sfx("rustle", 1.2f, .7f); g.Add(knot = new Knot(this, X, G - 152)); var k = knot; float[] wide = { 350, 262, 190, 128 }; lens = 1.16f;
            for (int i = 0; i < 4 && !k.dead; i++) { foreach (int s in new[] { -1, 1 }) { Line(X + s * 14, G - 420, X + s * wide[i], G, i == 0 ? .8f : .7f, 30, 11, true, s > 0 ? "whip" : null); var h = Hand(s, 2 + i % 2); h.tgt = new Vector2(X + s * (150 + i * 20), G - 190); h.rate = 14; h.want = "pinch"; h.glow = 1; } for (float t = 0; t < (i == 0 ? 1.15f : .95f) && !k.dead; t += F) yield return null; Loose(); }
            for (float t = 0; t < 1.5f && !k.dead; t += F) yield return null;
            if (!k.dead) { tele = .9f; Sfx("charge", 1.3f); foreach (var a in arms) if (a.i > 1) { a.tgt = new Vector2(X + a.s * 40, G - 230); a.want = "claw"; a.rate = 10; } Warn(X - 122, G - 210, 244, 210, .95f, Blood); for (float t = 0; t < .95f && !k.dead; t += F) yield return null; }
            lens = 1.3f; bool won = k.dead && k.count <= 0; knot = null; foreach (var s in strands) s.Cut(); Loose(); noStagger = false; if (won) { Freed(X); yield break; }
            k.dead = true; Zone(X - 122, G - 210, 244, 210, .14f, new Opt { art = "none", dmg = 2 }); Sfx("slam", 1.3f); Shake(9); fx.Ring(X, G - 100, 150, 20, .3f, Blood); fx.Bits(X, G - 90, 20, Palette.Red, 380); Day(); insetTo = Min(insetTo, 170); yield return .3f; yield return Tangled(1.3f);
        }
        /// Every thread she had in the room goes slack at once.
        void Freed(float X) { insetTo = .001f; g.HitStop(.12f); g.SlowMo(.3f, .5f); g.hud.Flash(Palette.Bone.A(.5f), .4f); Sfx("unravel", 1.4f); Sfx("slash", 1.3f); Shake(11, .5f); fx.Ring(X, G - 152, 20, 700, .8f, Blood); fx.Bits(X, G - 152, 50, Palette.Red, 700); foreach (int s in new[] { 0, 1 }) for (int i = 0; i < 10; i++) fx.Bits(s == 0 ? L0 : L1, G - i * 60, 3, Palette.Bone, 420, s == 0 ? 0 : PI, 2); hp = Max(1, hp - 40); stunFor = 2.9f; Interrupt(Staggered()); g.After(4.5f, () => { if (!dead && mode == "fight" && phase > 2) insetTo = Max(insetTo, 110); }); }

        /// She tears the floor out of the cloth, weaves scraps to stand on that come apart one by one, and has nothing left to hold with.
        IEnumerator Unweave()
        {
            noStagger = true; yield return Station(mid + Rand(-120, 120), hy - 20, .6f); pose = "weave"; tele = 1.2f; Sfx("bossRoar"); Shake(6, 1.2f); g.hud.Flash(Blood.A(.22f), .4f); float span = Min(arena.w, 1300), x0 = Clamp(bead.cx - span / 2, L0, L1 - span); var life = bead.cx < mid ? new[] { 6.2f, 5.4f, 4.6f, 3.8f, 3 } : new[] { 3, 3.8f, 4.6f, 5.4f, 6.2f }; var at_ = new[] { .14f, .32f, .5f, .68f, .86f };
            for (int i = 0; i < 5; i++) { Weave(x0 + span * at_[i], G - (i % 2 == 1 ? 150 : 104), life[i] + 1.4f); yield return .12f; }
            const float warn = 1.4f, live = 4.4f; WarnFloor(L0, arena.w, warn, 26, Blood); var fl = Line(L0, G - 8, L1, G - 8, warn, live, 20, true, "laser"); fl.onLive = () => { Shake(5, .5f); twang = 1; }; yield return warn - .6f; pose = "idle"; float t = 0; int d = 1;
            for (int k = 0; t < live; k++)
            {   // she runs the beam end to end over them, flicking as she goes
                float u0 = age; yield return Glide(Clx(cx + d * 330, 260), hy - 20, .4f); if (cx > L1 - 300 || cx < L0 + 300) d = -d; yield return Flick(bead.cx > cx ? 1 : -1, 2 + k % 2, .5f); t += (age - u0) * speedMul;
            }
            noStagger = false; Loose(); yield return Tangled(1.7f);
        }
        void Weave(float X, float Y, float life)
        {
            var s = new Scrap { life = life, solid = new DynSolid { box = new Box(X - 66, Y, 132, 10), oneway = true } }; room.dyn.Add(s.solid); s.pic = Art.Put(g.actors, "boss/weaver.plat", Art.Actor - 1, U.W(X, Y)); s.a = Cord(); s.b = Cord(); woven.Add(s); fx.Spark(X, Y, 8, Pale, 240); Sfx("rustle", 1, 1.2f);
        }
        LineRenderer Cord() { var l = Art.Thread(g.actors, .05f, Art.Actor - 2); l.sharedMaterial = yarn; l.positionCount = 2; l.startColor = l.endColor = Color.white.A(.5f); return l; }

        // ================================================================= phases
        protected override void OnPhase(int n) { speedMul *= 1.08f; Interrupt(Turn(n)); }
        IEnumerator Turn(int n)
        {
            noStagger = true; hittable = false; pose = "raise"; if (loco == "crawl" && !upright) ang = Mathf.DeltaAngle(0, ang); if (loco == "crawl" || loco == "air") { loco = "rope"; upright = false; moorX = cx; } yield return Glide(mid + Clamp(cx - mid, -260, 260), hy, .5f); tele = .8f; g.HitStop(.2f); g.hud.Flash(Palette.Bone.A(.6f), .6f); Shake(12, 1); g.cam.Punch(1); Sfx("bossRoar", 1.3f); Sfx("bell", 1.2f, .8f); twang = 1; fx.Ring(cx, cy, 30, 600, 1.1f, Pale); if (Abs(bead.cx - cx) < 160) bead.Knock(DirTo() * 420, .15f);
            if (n == 2)
            {   // she comes open, takes hold of the beam and sets the whole loom going: the old ledges are pulled out, and its heddles come down to be floors
                tSac = 1; fx.Ring(cx, cy - 110, 20, 210, .7f, Blood.A(.45f)); foreach (int s in new[] { -1, 1 }) { fx.Bits(cx + s * 90, cy - 130, 22, Palette.Red, 460, s > 0 ? -.6f : PI + .6f, 1.8f, .3f, 1.2f); fx.Fluff(cx + s * 90, cy - 130, 8, Palette.Red, 300); } Sfx("unravel", 1.2f); Day(); yield return .3f; yield return Glide(cx, hy - 90, .35f); yield return Glide(cx, hy + 20, .14f); Shake(12, .6f); Sfx("slam", 1.3f, .7f); Sfx("gateOpen", 1.2f, .7f); Ledges();
                for (int i = 0; i < 4; i++) { var t = new Tread { X = Lerp(room0.x, room0.x + room0.w, new[] { .14f, .38f, .62f, .86f }[i]), Y = G - 172, ph = i % 2 * PI, solid = new DynSolid { oneway = true, active = false } }; t.solid.box = new Box(t.X - 98, t.Y - 340, 196, 10); room.dyn.Add(t.solid); t.pic = Art.Put(g.actors, "boss/weaver.heddle", Art.Actor - 3, U.W(t.X, t.solid.box.y)); t.a = Cord(); t.b = Cord(); treads.Add(t); } yield return 1.1f;
            }
            else
            {   // she bites through her own thread, drops, and the web starts to come in from the sides
                tSac = tCrack = 1; pose = "close"; Hold(cy - 240); yield return .55f; Theme("boss_weaver_2"); cut = true; Loose(); Sfx("slash", 1.4f); Shake(10, .5f); g.SlowMo(.3f, .35f); fx.Bits(cx, cy - 262, 26, Palette.Red, 380); fx.Bits(cx + 20, cy - 40, 16, Palette.Bone, 380); Mood("#8a78ff", .2f, .3f); pose = "spread"; yield return Slump(.32f); Shake(12, .5f); Sfx("slam", 1.4f, .7f); foreach (var a in arms) { a.held = false; } yield return .25f; foreach (var t in treads) { fx.Bits(t.X, t.solid.box.y, 14, Palette.Bone, 320); Drop(t); } treads.Clear();
                hunchUp = true; yield return Mount("floor", cx, .3f); hunchUp = false; tele = .8f; insetTo = 150; Sfx("bossRoar", 1.2f, .8f); Sfx("unravel", 1, .7f); Shake(8, 1); Day(); yield return .9f; Chain("cocoon");
            }
            pose = "idle"; hittable = true; noStagger = false; yield return .15f;
        }
        bool hunchUp;
        /// Takes the painted ledges out of the room.
        void Ledges() { for (int ty = Tile(room0.y); ty < FloorTy; ty++) for (int tx = Tile(room0.x); tx <= Tile(room0.x + room0.w - 1); tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=') { int n = 0; while (room.In(tx + n, ty) && room.g[tx + n, ty] == '=') { fx.Bits((tx + n) * 32 + 16, ty * 32 + 8, 3, Palette.Bone, 260); n++; } Carve(tx, ty, n, 1, ' '); } }
        /// Two hands go up for the thread she hangs from.
        void Hold(float Y) { foreach (var a in arms) if (a.i < 2) { a.tgt = new Vector2(cx + a.s * 16, Y + a.i * 26); a.want = "pinch"; a.rate = 14; a.bare = 1; a.aim = a.s > 0 ? PI + .5f : -.5f; } }

        // ================================================================= the puppet. Local pixels: from the middle of the body, y down
        static Vector3 V(float X, float Y) => new Vector3(X / 32, (85 - Y) / 32, 0); readonly Vector3[] p2 = new Vector3[2], p7 = new Vector3[7], p8 = new Vector3[8], p12 = new Vector3[12], p44 = new Vector3[44], p14 = new Vector3[14], p72 = new Vector3[72];
        static Vector2 Turned(Vector2 p, Vector2 o, float deg) { float a = deg / DEG, c = Mathf.Cos(a), s = Mathf.Sin(a); p -= o; return o + new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }
        static readonly Vector2 Hook = new Vector2(0, -130), Neck = new Vector2(0, 40);
        /// Swing a part with the body (and the head), then nudge it.
        void Set(int k, float dx = 0, float dy = 0, float rot = 0, bool head = false) { var t = part[k]; if (!t) return; var q = t.localPosition; var p = new Vector2(q.x * 32, 85 - q.y * 32); float r = -tilt; if (head) { p = Turned(p, Neck, nod); r += nod; p.y += hunch * 9; } p = Turned(p, Hook, -tilt); t.localPosition = V(p.x + dx, p.y + dy); t.localRotation *= Quaternion.Euler(0, 0, -r + rot); }
        /// The weights lie over on their sides when she comes down on them.
        float Lie(int i) { float len = (i == 2 ? 78 : i is 0 or 4 ? 62 : 44) + 24, room_ = G - cy - 116; return room_ >= len ? 0 : Mathf.Acos(Clamp(room_ / len, 0, 1)) * DEG; }
        /// How much of the way she is turned a dangling thing makes up for.
        float Hang => Clamp(Mathf.DeltaAngle(turned, 0), -62, 62);
        void Show(int k, bool on) { if (ink[k] && ink[k].enabled != on) ink[k].enabled = on; }

        protected override void Draw(float dt)
        {
            if (rig == null || part[54] == null) return; if (big != 1) { var q0 = body.localRotation; body.localPosition = new Vector3(0, 85 / 32f, 0) - q0 * new Vector3(0, 85 / 32f * big, 0); body.localScale *= big; } turned = body.localEulerAngles.z; if (lamp) { lamp.transform.position = part[46].position; lamp.intensity = Lerp(lamp.intensity, mode == "dormant" ? 0 : mode == "intro" && !Met && introT < 6.2f ? (introT > 4 ? 1.15f : 0) : phase > 2 ? .95f : .35f, U.Damp(3, dt)); } float t = age, br = Sin(t * 1.5f), bad = stunned || mode == "dying" ? 1 : 0; nod += ((bad > 0 ? 17 : mode == "dormant" ? 9 : mode == "intro" ? nodTo : Clamp((bead.cx - cx) * -.02f, -6, 6) + Sin(t * .9f) * 1.8f) - nod) * U.Damp(6, dt); if (faded != dim) Fade();
            Set(16); Set(17, 0, br * 1.6f, br * .5f); Set(18, 0, br * 1.6f, br * .5f); part[18].localScale = new Vector3(Mathf.Clamp01(sac * 1.05f), 1, 1); Show(18, sac > .04f); Show(16, sac > .04f); if (ink[16]) ink[16].color = Color.white.A(sac * (.62f + .25f * Sin(t * 4)));
            float bristle = Mathf.Clamp01(twang + (tele > 0 ? .5f : 0) + crack * .2f); for (int i = 0; i < 11; i++) { int k = 23 + i; Set(k, 0, 0, 0, true); part[k].localRotation *= Quaternion.Euler(0, 0, (i - 5) * bristle * -1.6f + Sin(t * (tele > 0 ? 38 : 2.2f) + i * 1.7f) * (.5f + bristle * .9f)); part[k].localPosition += part[k].localRotation * Vector3.up * (bristle * .4f); } Set(34, 0, 0, 0, true);
            Set(35, 0, 0, tilt * .5f + Sin(t * 1.3f) * 1.2f + Hang * .22f); bool near_ = big > 1.3f; for (int i = 35; i < 41; i++) Show(i, !near_); for (int i = 0; i < 5; i++) Set(36 + i, (i - 2) * 26 * sat, (4 - Abs(i - 2) * 3) * sat, tilt * 2.2f + Sin(t * 1.9f + i * 1.3f) * (3 + twang * 7) * (1 - sat) + (i < 2 ? -1 : 1) * (Abs(Hang) < 20 ? Lie(i) : 0) + Hang); if (part[35]) part[35].localScale = new Vector3(1 + .16f * sat, 1 - .62f * sat, 1); Set(41); part[41].localScale = new Vector3(1 + br * .012f, 1 - br * .012f, 1); float flare = loco == "crawl" && !upright ? 14 : pose is "raise" or "spread" or "cradle" ? 24 : pose == "open" || bad > 0 ? -5 : pose == "close" ? -12 : 5; drape += (flare - drape) * U.Damp(9, dt); Set(42, 0, 0, -drape + Sin(t * 1.7f) * 2 + tilt * .6f); Set(43, 0, 0, drape - Sin(t * 1.7f + .6f) * 2 + tilt * .6f);
            for (int k = 44; k <= 54; k++) Set(k, 0, 0, 0, true); Set2(46, 0, jaw * 11); Show(45, jaw > .1f); Show(54, crack < .5f); Show(51, crack > .5f); Show(50, wake < .5f); Show(48, wake > .02f); if (wake > .02f) part[48].localScale = new Vector3(1, Mathf.Clamp01(wake), 1); float lit = tele > 0 || listen > .5f ? 1 : crack > .5f ? .55f : 0; eye += (lit - eye) * U.Damp(12, dt); if (ink[49]) ink[49].color = Color.white.A(eye * .8f * (1 - wake)); for (int k = 52; k <= 53; k++) { Show(k, sac > .1f && wake < .5f); part[k].localScale = new Vector3(part[k].localScale.x, Mathf.Clamp01(sac) * (1 + .05f * Sin(t * 2 + k)), 1); }
            foreach (var a in arms) Limb(a, dt); Threads(dt); if (sky) { var cp = g.cam.cam.transform.position; sky.transform.position = new Vector3(cp.x, cp.y, 0); }
            for (int i = pins.Count - 1; i >= 0; i--) { var s = pins[i].Key; var p = pins[i].Value; if (s.dead || !p) { pins.RemoveAt(i); continue; } if (!s.stuck) p.transform.localRotation = Quaternion.Euler(0, 0, -s.rot * DEG); else { p.transform.localPosition = p.transform.localRotation * new Vector3(.12f, 0, 0); p.color = Color.white.A(Mathf.Clamp01(s.life * 3)); } }
        }
        float drape, eye, faded = -1, turned; void Set2(int k, float dx, float dy) { var r = part[k].localRotation; part[k].localPosition += r * new Vector3(dx / 32, -dy / 32, 0); }
        void Fade() { faded = dim; for (int k = 0; k < 80; k++) if (ink[k] && k != 16 && k != 49) { bool far = k < 16; ink[k].color = far ? new Color(.6f * dim, .57f * dim, .7f * dim) : new Color(dim, dim, Min(1, dim * 1.06f)); } }

        void Limb(Arm a, float dt)
        {
            if (!a.up || !a.fore || !a.hand) return; a.shown = Vector2.Lerp(a.shown, a.tip - new Vector2(cx, cy), dt > 0 ? U.Damp(55, dt) : 1); var sh = Turned(new Vector2(a.s * (40 + a.i * 5), -44 + a.i * 20), Hook, -tilt); var o = Out(a.shown, -turned) / big; string way = stunned ? "open" : pose; float aim = a.aim is float wa ? wa + turned / DEG : a.walks ? upright ? -PI / 2 + a.s * .3f : PI / 2 - a.s * .42f : (mode == "dormant" ? PI / 2 : way switch { "raise" => -1.35f * (a.s > 0 ? 1 : 1) - (a.s > 0 ? 0 : .44f), "listen" => PI / 2, "open" => PI / 2 + a.s * -.15f, "close" => a.s > 0 ? PI - .5f : .5f, "spread" => a.s > 0 ? 1.35f - a.i * .1f : PI - 1.35f + a.i * .1f, _ => Atan2(o.y - sh.y, o.x - sh.x) });
            a.ha += Mathf.DeltaAngle(a.ha * DEG, aim * DEG) / DEG * U.Damp(16, dt); var d = new Vector2(Mathf.Cos(a.ha), Mathf.Sin(a.ha)); var wr = o - d * 46; float hx = Hypot(wr.x - sh.x, wr.y - sh.y), max = a.L1 + a.L2 - 2; float an = Atan2(wr.y - sh.y, wr.x - sh.x); float want = way == "raise" && a.want == null && !a.walks || wr.y - sh.y < -.95f * Abs(wr.x - sh.x) ? a.s : -a.s; a.bend += (want - a.bend) * U.Damp(11, dt); float D = Clamp(hx, 40, max), cosA = Clamp((a.L1 * a.L1 + D * D - a.L2 * a.L2) / (2 * a.L1 * D), -1, 1), b = Mathf.Acos(cosA) * a.bend, k = hx > max ? hx / max : 1; var el = sh + new Vector2(Mathf.Cos(an + b), Mathf.Sin(an + b)) * a.L1 * k;
            void Bone(Transform q, Vector2 p, Vector2 to) { var v = to - p; q.localPosition = V(p.x, p.y); q.localRotation = Quaternion.Euler(0, 0, -Atan2(v.y, v.x) * DEG); q.localScale = new Vector3(Max(.12f, v.magnitude / 200), a.s, 1); } Bone(a.up, sh, el); Bone(a.fore, el, wr); if (d.x > .35f) a.flip = 1; else if (d.x < -.35f) a.flip = -1;
            var rot = Quaternion.Euler(0, 0, -a.ha * DEG); a.hand.localPosition = V(wr.x, wr.y); a.hand.localRotation = rot; a.hand.localScale = new Vector3(1.06f, a.flip * 1.06f, 1); string g_ = a.want ?? (way switch { "raise" => "pinch", "listen" => "hand", "open" => "hand", "close" => "claw", "spread" => "claw", "cradle" => "pinch", "weave" => "pinch", _ => a.near || mode is "dormant" ? "pinch" : "hand" }); if (a.walks && a.want == null) g_ = upright || Abs(Mathf.DeltaAngle(turned, 0)) > 45 ? "claw" : "hand"; if (stunned || mode == "dying") g_ = "hand"; if (g_ != a.grip) { a.grip = g_; a.handR.sprite = Art.Get("boss/weaver." + g_); }
            bool pin = g_ == "pinch" && a.bare <= 0 && way is not ("raise" or "cradle") && mode != "dormant"; if (a.pinR.enabled != pin) a.pinR.enabled = pin; if (pin) { var q = o + d * 4; a.pin.localPosition = V(q.x, q.y); a.pin.localRotation = rot; } bool red = sac > .5f; if (red != a.red) { a.red = red; a.foreR.sprite = Art.Get(red ? "boss/weaver.forered" : "boss/weaver.fore"); }
        }

        void Threads(float dt)
        {
            float t = age, sky = Min(arena.y - 60, G - 900), hum = twang * 5; var c0 = tr.position; var mid0 = new Vector2(c0.x * 32, -c0.y * 32 - 85); var top = mid0 + Out(Turned(new Vector2(0, -264), Hook, -tilt), turned) * big;
            // the thread she came down on: taut when she hangs from it, let out behind her when she walks
            rope.enabled = !(mode == "dormant" || mode == "intro" && !Met && introT < 6.2f || mode == "dying" && cut); if (!cut) { bool taut = loco is "rope" or "swing"; float sag = taut ? 0 : 46; for (int i = 0; i < 12; i++) { float k = i / 11f; p12[i] = U.W(Lerp(moorX, top.x, taut ? Mathf.Pow(k, loco == "swing" ? 1 : 1.6f) : k) + Sin(k * PI) * Sin(t * 60) * hum, Lerp(taut ? loco == "swing" ? G - 1100 : sky : ceil - 6, top.y + 4, k) + Sin(k * PI) * sag); } } else { float sw = Sin(t * 1.7f) * 20; for (int i = 0; i < 12; i++) { float k = i / 11f; p12[i] = U.W(room0.cx + 60 + sw * k * k, Lerp(sky, G - 470, k)); } } rope.SetPositions(p12);
            stump.enabled = cut; if (cut) { float sw = Sin(t * 2.1f) * 14; for (int i = 0; i < 8; i++) { float k = i / 7f; var q = Turned(new Vector2((-30 - sw) * k * k * 1.6f, -260 - Sin(k * 2.6f) * 44 + k * k * 40), Hook, -tilt); q = mid0 + Out(q, turned) * big; p8[i] = U.W(q.x, q.y); } stump.SetPositions(p8); }
            if (towed && !shuttlePic.enabled) { weft.enabled = true; var h = (Hand(-1, 1).tip + Hand(1, 1).tip) / 2; for (int i = 0; i < 14; i++) { float k = i / 13f; var q = Vector2.Lerp(h, tow, k); float hz = Sin(k * PI) * Sin(t * 70) * 6; p14[i] = U.W(q.x + hz, q.y + hz); } weft.SetPositions(p14); } else if (!shuttlePic.enabled) weft.enabled = false;
            WebDraw(t);
            for (int i = 0; i < warp.Length; i++) { float X = room0.x + 40 + (room0.w - 80) * i / Max(1, warp.Length - 1); for (int j = 0; j < 7; j++) { float k = j / 6f; p7[j] = U.W(X + Sin(k * PI) * Sin(t * 50 + i) * twang * 5, Lerp(ceil - 6, G + 4, k)); } warp[i].SetPositions(p7); }
            // the threads in her hands
            for (int i = 0; i < 8; i++) { var a = arms[i]; var l = work[i]; bool on = pose == "raise" && !stunned && mode != "dying" && !a.walks && big == 1 || mode == "dormant" && a.i is 1 or 2 && mode == "dormant" || pose == "weave" && !a.walks && mode == "fight"; l.enabled = on; if (!on) continue; var c = tr.position; p2[0] = U.W(c.x * 32 + a.shown.x, -c.y * 32 - 85 + a.shown.y); p2[1] = U.W(mode == "dormant" ? cx + Sin(i * 2.1f) * 120 : a.tip.x + a.s * 14, ceil - 6); l.SetPositions(p2); }
            if (shuttlePic.enabled)
            {
                Vector2 h = thrower != null ? thrower.tip : new Vector2(cx, cy), s = shuttleS != null ? new Vector2(shuttleS.cx, shuttleS.cy) : h; shuttlePic.transform.position = U.W(s.x, s.y); shuttlePic.transform.localScale = new Vector3(shuttleDir, 1, 1); shuttlePic.transform.rotation = Quaternion.Euler(0, 0, -shuttleAng * DEG); Vector2 e = s - new Vector2(Cos(shuttleAng), Sin(shuttleAng)) * shuttleDir * 24, m = new Vector2((h.x + e.x) / 2, Min(G - 6, Max(h.y, e.y) + 36)); for (int i = 0; i < 14; i++) { float k = i / 13f; var q = Vector2.Lerp(Vector2.Lerp(h, m, k), Vector2.Lerp(m, e, k), k); p14[i] = U.W(q.x, q.y + Sin(k * 14 - t * 34) * 5 * Sin(k * PI)); } weft.SetPositions(p14);
            }
            foreach (var w in woven) { float k = Min(1, w.t / .3f), fade = w.gone ? Max(0, 1 - (w.t - w.life) / .6f) : 1, warnK = !w.gone && w.life - w.t < .9f ? 1 : 0; var b = w.solid.box; w.pic.transform.localScale = new Vector3(k, 1, 1); w.pic.transform.position = U.W(b.cx + warnK * Sin(t * 60) * 2, b.y + (1 - fade) * 40); w.pic.color = Color.Lerp(Color.white, new Color(1, .5f, .5f), warnK * (.5f + .5f * Sin(t * 30))).A(fade); foreach (int s in new[] { -1, 1 }) { var l = s < 0 ? w.a : w.b; p2[0] = U.W(b.cx + s * 62 * k, b.y + 3); p2[1] = U.W(b.cx + s * 40, ceil); l.SetPositions(p2); l.startColor = l.endColor = Color.white.A(.6f * fade); } }
            foreach (var w in treads) { var b = w.solid.box; float k = Mathf.Clamp01(w.rise * 2); w.pic.transform.position = U.W(b.cx, b.y); w.pic.color = Color.white.A(k); foreach (int s in new[] { -1, 1 }) { var l = s < 0 ? w.a : w.b; p2[0] = U.W(b.cx + s * 90, b.y - 2); p2[1] = U.W(b.cx + s * 90, ceil); l.SetPositions(p2); l.startColor = l.endColor = Color.white.A(.7f * k); } }
            bool hear = listen > .04f && mode == "fight"; floorA.enabled = floorB.enabled = hear; if (hear) for (int j = 0; j < 2; j++) { var l = j == 0 ? floorA : floorB; for (int i = 0; i < 72; i++) { float X = cx - 540 + i * 15.2f, Y = G - 5 - j * 7; foreach (var r in ripples) { float d = Abs(X - r.x) - r.t * 600; if (Abs(d) < 60) Y -= Cos(d / 60 * 1.57f) * 15 * (1 - r.t / .7f); } p72[i] = U.W(Clamp(X, L0, L1), Y + Sin(X * .05f + t * 22) * 1.2f); } l.SetPositions(p72); l.startColor = l.endColor = Color.white.A(listen * (.85f - j * .3f)); }
        }

        /// The web at either side: a taut edge, a red lacing and a pale one.
        void WebDraw(float t)
        {
            for (int s = 0; s < 2; s++) { bool on = inset > 4; for (int j = 0; j < 3; j++) webs[s * 3 + j].enabled = on; if (!on) continue; float A = s == 0 ? room0.x : room0.x + room0.w, B = s == 0 ? L0 : L1, d = s == 0 ? -1 : 1; for (int i = 0; i < 14; i++) { float k = i / 13f; p14[i] = U.W(B + d * (Sin(k * PI) * 7 + Sin(t * 40 + i) * twang * 3), Lerp(ceil - 90, G, k)); } webs[s * 3].SetPositions(p14); for (int j = 1; j < 3; j++) { for (int i = 0; i < 44; i++) { float k = i / 43f; p44[i] = U.W(i % 2 == (j - 1) ? B + d * 2 : A + d * 20, Lerp(ceil - 90, G + (j == 1 ? 0 : -20), k) + Sin(i * 2.3f + j) * 10); } webs[s * 3 + j].SetPositions(p44); } }
        }

        // ================================================================= the knot of the web: four good blows and it all comes undone
        class Knot : Mob
        {
            readonly Weaver o; public int count = 4; readonly SpriteRenderer pic; readonly LineRenderer up; float shake; public Knot(Weaver o, float X, float Y) : base(o.g, X - 34, Y - 34, 68, 68, "knot") { this.o = o; hp = maxHp = 4; harmful = false; pic = Art.Put(tr, "boss/weaver.knot", Art.Actor + 12, new Vector2(0, 34 / 32f), .1f); up = Art.Thread(tr, .12f, Art.Actor + 11); up.positionCount = 2; Lit(190, Blood, 1.1f, new Vector2(0, 1)); }
            public override void Step(float dt) { if (o.dead || o.mode != "fight") dead = true; }
            public override bool OnBonk(float dmg, int dir) { Hurt(dmg, dir, "bonk"); return true; }
            public override void Hurt(float dmg, int dir, string src) { if (dead || !HitAgo(this, .1f)) return; count--; shake = 1; g.snd.Play("tangleHit", 1.2f, 1 + (4 - count) * .08f); g.HitStop(.05f); g.fx.Bits(cx, cy, 14, Palette.Red, 420); g.fx.Fluff(cx, cy, 5, Palette.Red, 220); g.cam.AddTrauma(.25f); o.twang = 1; if (count <= 0) dead = true; }
            public override void Render(float a, float dt) { base.Render(a, dt); shake = Max(0, shake - dt * 4); float k = Mathf.Clamp01(age / .35f), pulse = 1 + Sin(age * 6) * .035f; pic.transform.localScale = Vector3.one * k * pulse * (1 + shake * .18f) * (.72f + .1f * count); pic.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 60) * shake * 10 + Sin(age * 2) * 4); up.SetPosition(0, U.W(cx, cy - 20)); up.SetPosition(1, U.W(cx, o.G - 420)); }
        }

        // ================================================================= the reed that beats across the room, with one gap in its teeth
        class Comb : Ent
        {
            const int N = 12; readonly Weaver o; public float X; public bool on; int dir = 1, row; readonly SpriteRenderer[] pic = new SpriteRenderer[N], ends = new SpriteRenderer[2]; bool gone; float left; public Comb(Weaver o, float X) : base(o.g, X, o.ceil, 1, 1, "comb") { this.o = o; this.X = X; for (int i = 0; i < N; i++) pic[i] = Art.Put(tr, "boss/weaver.comb", Art.Actor + 7); for (int i = 0; i < 2; i++) ends[i] = Art.Put(tr, "boss/weaver.combend", Art.Actor + 8); }
            public void Turn(int d, int r) { dir = d; row = r; } public void Leave() { gone = true; on = false; }
            bool Gap(int i) => i >= row && i < row + 3; public override bool Harmful => on && !dead;
            public override IEnumerable<Box> HitBoxes() { float A = X + (dir > 0 ? -10 : -40), low = row * 50; if (row > 0) yield return new Box(A, o.G - low + 5, 50, low - 5); yield return new Box(A, o.ceil, 50, o.G - o.ceil - low - 155); }
            public override void Step(float dt) { x = X; y = o.ceil; if (o.dead || o.mode != "fight") gone = true; if (gone && (left += dt) > .4f) dead = true; }
            public override void Render(float a, float dt)
            {
                float fade = gone ? Mathf.Clamp01(1 - left / .4f) : Mathf.Clamp01(age / .25f); for (int i = 0; i < N; i++) { bool gap = Gap(i); var p = pic[i]; if (p.enabled == gap) p.enabled = !gap; p.transform.position = U.W(X, o.G - 25 - i * 50 - (gone ? left * 900 : 0)); p.transform.localScale = new Vector3(dir, 1, 1); p.color = Color.white.A(fade); }
                for (int i = 0; i < 2; i++) { ends[i].transform.position = U.W(X, o.G - (row + i * 3) * 50 - (gone ? left * 900 : 0)); ends[i].transform.localScale = new Vector3(dir, 1, 1); ends[i].color = Color.white.A(fade); ends[i].enabled = row > 0 || i > 0; }
            }
        }

        // ================================================================= a thread that cuts
        class Strand : Ent
        {
            readonly Weaver o; public Vector2 A, B; readonly float warn; float live; readonly float W; readonly bool red; readonly string sfx; public Action<Strand> track; public Action onLive; readonly LineRenderer l, halo; readonly Fx.LineWarning chalk; bool on; float end = -1; readonly Vector3[] p = new Vector3[16];
            public Strand(Weaver o, Vector2 a, Vector2 b_, float warn, float live, float W, bool red, string sfx) : base(o.g, a.x, a.y, 1, 1, "strand") { this.o = o; A = a; B = b_; this.warn = warn; this.live = live; this.W = W; this.red = red; this.sfx = sfx; halo = Art.Thread(tr, .1f, Art.Actor + 5); halo.sharedMaterial = o.soft; halo.textureMode = LineTextureMode.Stretch; halo.widthMultiplier = W * 4.4f / 32; halo.positionCount = 2; halo.enabled = false; l = Art.Thread(tr, W * 1.15f / 32, Art.Actor + 6); l.sharedMaterial = o.yarn; l.textureScale = new Vector2(1 / (W * .46f), 1); l.positionCount = 16; chalk = o.WarnLine(a.x, a.y, b_.x, b_.y, W + 6, warn * o.speedMul, red ? Blood : Chalk); }
            public void Cut() { if (end < 0) end = age; chalk.dead = true; }
            public override bool Harmful => on && end < 0;
            public override IEnumerable<Box> HitBoxes() { var hb = bead.Hurtbox; var q = new Vector2(bead.cx, bead.cy); var d = B - A; var c = A + d * Mathf.Clamp01(Vector2.Dot(q - A, d) / Max(1, d.sqrMagnitude)); if ((q - c).magnitude < W * .5f + Min(hb.w, hb.h) * .45f) yield return hb; }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight" && end < 0) Cut(); track?.Invoke(this); chalk.a = A; chalk.b = B; if (end >= 0) { if (age > end + .22f) dead = true; return; }
                if (!on && age >= warn) { on = true; onLive?.Invoke(); if (sfx != null) g.snd.Play(sfx); if (red) return; for (int i = 0; i < 3; i++) { var q = Vector2.Lerp(A, B, .6f + .2f * i); g.fx.Fluff(q.x, q.y, 1, Palette.Bone, 90); } } if (age >= warn + live) end = age;
            }
            public override void Render(float a, float dt)
            {
                track?.Invoke(this); var n = (B - A).normalized; n = new Vector2(-n.y, n.x); float fade = end < 0 ? 1 : Mathf.Clamp01(1 - (age - end) / .22f), k = Mathf.Clamp01(age / Mathf.Max(.01f, warn)), amp = on ? 5 * fade : 1.5f + 3 * k, wide = on ? 1 : .3f + .2f * k; for (int i = 0; i < 16; i++) { float u = i / 15f; var q = Vector2.Lerp(A, B, u) + n * Sin(u * 31.4f + age * (on ? 95 : 60)) * amp * Mathf.Min(1, 4 * u * (1 - u) * 2); p[i] = U.W(q.x, q.y); } l.SetPositions(p); l.startColor = l.endColor = (red ? new Color(1, .2f, .24f) : Color.white).A((on ? 1 : .35f + .4f * k) * fade); l.widthMultiplier = W * 1.15f / 32 * 1.6f * wide * (end < 0 ? 1 : .4f + .6f * fade);
                halo.enabled = on; if (on) { halo.SetPosition(0, U.W(A.x, A.y)); halo.SetPosition(1, U.W(B.x, B.y)); halo.startColor = halo.endColor = (red ? Blood : Pale).A((red ? .34f : .5f) * fade); }
            }
        }
    }
}
