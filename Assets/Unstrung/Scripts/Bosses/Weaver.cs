using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Weaver, who made the Strand. Blind; she works by touch. She hangs from the thread she pulls out of herself, feels Bead
    /// through the warp, and corrects it like a flaw in the cloth. Every move is a weaver's move. In the third phase she bites her own thread through.
    [BossId("weaver")]
    public class Weaver : Boss
    {
        class Arm { public int s, i; public float L1, L2, glow, rate = 8, ha, bend, bare; public Vector2 tip, shown; public Vector2? tgt; public float? aim; public string grip = "", want; public int flip; public bool near, red; public Transform up, fore, hand, pin; public SpriteRenderer foreR, handR, pinR; }
        class Scrap { public DynSolid solid; public SpriteRenderer pic; public LineRenderer a, b; public float t, life; public bool gone; }
        class Ripple { public float x, t; }
        const float DEG = 57.29578f; static readonly Color Pale = new Color(.93f, .94f, 1), Chalk = new Color(1, .76f, .4f), Blood = new Color(1, .27f, .3f), Haven = new Color(.75f, 1, .84f);
        readonly List<Arm> arms = new List<Arm>(); readonly List<Scrap> woven = new List<Scrap>(); readonly List<Ripple> ripples = new List<Ripple>(); readonly List<KeyValuePair<Shot, SpriteRenderer>> pins = new List<KeyValuePair<Shot, SpriteRenderer>>(); readonly List<Strand> strands = new List<Strand>(); readonly List<GameObject> stage = new List<GameObject>();
        readonly Transform[] part = new Transform[80]; readonly SpriteRenderer[] ink = new SpriteRenderer[80]; readonly Vector3[] home = new Vector3[80];
        readonly LineRenderer rope, stump, weft, ropeL, ropeR, floorA, floorB; readonly LineRenderer[] warp, work = new LineRenderer[8]; readonly SpriteRenderer bar, sky; Material yarn, soft;
        readonly float G, mid, hy, lowY, clothY; string pose = "fold"; float open, hunch, listen, jaw, wake, sac, crack, tilt, tiltV, nod, twang, dim = .55f, barX, unfold, fallV, sat; bool cut, grip, harmless, tangledUp; float tOpen, tHunch, tListen, tSac, tCrack, ox; Arm thrower; Shot shuttleS; SpriteRenderer shuttlePic; float shuttleAng; int shuttleDir = 1; float cradleAng; bool cradling;

        public Weaver(Game g, Marker m) : base(g, m, new BossCfg { id = "weaver", music = "boss_weaver", w = 170, h = 170, air = true, stagger = 85, staggerWindow = 2.6f, staggerTime = 1.5f, glints = 400, introTime = 3.1f, warn = Chalk })
        {
            if (dead) return; faceTurns = false; noPhysics = true; G = groundY; mid = arena.x + arena.w / 2; hy = Max(arena.y + 170, G - 258); lowY = G - 192; clothY = arena.y + 100; SetC(Clamp(cx, L0 + 260, L1 - 260), hy + 26); ox = barX = cx; trigger = new Box(cx - 430, arena.y, 860, arena.h);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { bool inner = i is 1 or 2; arms.Add(new Arm { s = s, i = i, near = i % 2 == 1, L1 = inner ? 168 : 165, L2 = inner ? 192 : 185, flip = s, bend = -s, ha = s > 0 ? 0 : PI }); }
            foreach (var a in arms) { a.tip = RestTip(a, 0); a.shown = a.tip - new Vector2(cx, cy); }
            if (rig != null)
            {
                var r = rig.root; int n = Mathf.Min(80, r.childCount); for (int k = 0; k < n; k++) { part[k] = r.GetChild(k); ink[k] = part[k].GetComponent<SpriteRenderer>(); }
                Arm A(int s, int i) => arms.Find(a => a.s == s && a.i == i); var far = new[] { A(-1, 0), A(1, 0), A(-1, 2), A(1, 2) }; var near = new[] { A(-1, 1), A(1, 1), A(-1, 3), A(1, 3) };
                for (int k = 0; k < 4; k++) { Join(far[k], 4 * k, 4 * k + 1, 4 * k + 2, 4 * k + 3); Join(near[k], 19 + k, 55 + 3 * k, 56 + 3 * k, 57 + 3 * k); }
            }
            // her loom: two posts, the new Strand on its beam, and the warp falling into the dark
            yarn = Art.TexMat("boss/weaver.yarn"); if (yarn.mainTexture) yarn.mainTexture.wrapMode = TextureWrapMode.Repeat; soft = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/weaver.halo") }; LineRenderer L(float w, int order, int pts, bool red = false) { var l = Art.Thread(g.actors, w, order); if (!red) l.sharedMaterial = yarn; l.positionCount = pts; stage.Add(l.gameObject); return l; }
            if (Art.Has(g.look.id + "/sky")) { sky = Art.Put(g.actors, g.look.id + "/sky", Art.Sky + 1, default, 1.95f, 0, false); stage.Add(sky.gameObject); }   // the painted sky is only as wide as the usual frame
            void Stand(string art, float X, float Y, int order, Color c) { var p = Art.Put(g.actors, "boss/weaver." + art, order, U.W(X, Y)); p.color = c; stage.Add(p.gameObject); }
            var dusk = new Color(.62f, .6f, .7f); foreach (float X in new[] { L0 + 14, L1 - 14 }) for (float Y = G + 6; Y > arena.y + 20; Y -= 296) Stand("post", X, Y, -11, dusk); for (float X = mid - 880; X <= mid + 881; X += 440) if (X > L0 - 100 && X < L1 + 100) Stand("cloth", X, clothY - 72, -10, new Color(.8f, .78f, .88f));
            warp = new LineRenderer[Mathf.FloorToInt((arena.w - 80) / 62) + 1]; for (int i = 0; i < warp.Length; i++) { warp[i] = L(i % 4 == 0 ? .075f : .05f, -9, 7); warp[i].startColor = warp[i].endColor = Color.white.A(i % 4 == 0 ? .34f : .2f); }
            rope = L(.17f, Art.Actor - 1, 10, true); stump = L(.15f, Art.Actor - 1, 8, true); weft = L(.1f, Art.Actor + 7, 14, true); ropeL = L(.09f, Art.Actor - 2, 6); ropeR = L(.09f, Art.Actor - 2, 6); floorA = L(.06f, Art.Actor + 3, 72); floorB = L(.045f, Art.Actor + 3, 72); for (int i = 0; i < 8; i++) work[i] = L(.05f, Art.Actor - 2, 2, i % 3 == 1); bar = Art.Put(g.actors, "boss/weaver.bar", Art.Actor - 1); stage.Add(bar.gameObject); shuttlePic = Art.Put(g.actors, "boss/weaver.shuttle", Art.Actor + 8); stage.Add(shuttlePic.gameObject); foreach (var l in new[] { stump, weft, ropeL, ropeR, floorA, floorB }) l.enabled = false; bar.enabled = shuttlePic.enabled = false;
        }
        void Join(Arm a, int up, int fore, int hand, int pin) { a.up = part[up]; a.fore = part[fore]; a.hand = part[hand]; a.pin = part[pin]; a.foreR = ink[fore]; a.handR = ink[hand]; a.pinR = ink[pin]; var c = a.near ? Color.white : new Color(.6f, .57f, .7f); foreach (int k in new[] { up, fore, hand, pin }) if (ink[k]) ink[k].color = c; }
        public override void Gone() { foreach (var o in stage) Kit.Kill(o); foreach (var w in woven) Drop(w); woven.Clear(); if (!dead || mode == "dying") g.cam.focus = null; }
        void Drop(Scrap w) { room.dyn.Remove(w.solid); if (w.pic) Kit.Kill(w.pic.gameObject); if (w.a) Kit.Kill(w.a.gameObject); if (w.b) Kit.Kill(w.b.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float Clx(float X, float pad = 220) => Clamp(X, L0 + pad, L1 - pad); void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; } static float Ease(float k) => k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); Arm Hand(int s, int i) => arms[(s > 0 ? 4 : 0) + i];
        protected override Box BodyBox() => new Box(cx - 58, cy - 82, 116, 160);
        public override IEnumerable<Box> HurtBoxes() { yield return BodyBox(); yield return Lump("sac", 0, 3.6f, 190, 150); yield return Lump("skirt", 0, -1.2f, 104, 74); }
        public override IEnumerable<Box> HitBoxes() { if (!harmless && !stunned && !tangledUp) yield return new Box(cx - 50, cy - 76, 100, 146); foreach (var q in hits) yield return q; }
        Vector2 Shoulder(Arm a) => new Vector2(cx + a.s * (40 + a.i * 5), cy - 44 + a.i * 20);

        Vector2 RestTip(Arm a, float t)
        {
            float s = a.s; int i = a.i; float sw = Sin(t * 1.3f + i * 1.7f + s) * 12; Vector2 V(float X, float Y) => new Vector2(cx + s * X, Y);
            if (mode is "dormant" or "intro" && i >= unfold) return V(26 + i * 8 + Sin(t * 2.4f + i * 1.9f + s) * 13, cy + 78 + i * 15 + Cos(t * 2.4f + i * 1.3f) * 9);
            if (grip && i == 0 && !stunned && pose != "close") return new Vector2(barX + s * 150, cy - 216);
            switch (stunned ? "open" : pose)
            {
                case "raise": return V(74 + i * 74, cy - 262 + i * 40 + sw * .3f);
                case "listen": return V(95 + i * 82, G - 14 - Abs(i - 1.5f) * 16 + Sin(t * 7 + i * 2) * 3);
                case "spread": return V(196 + i * 30, cy - 190 + i * 112 + sw * .2f);
                case "close": return V(24 + i * 7, G - 152 + i * 40);
                case "cradle": return V(64 + i * 44, cy - 236 + i * 44 + sw * .4f);
                case "open": return V(82 + i * 38, cy + 138 + i * 13 + Sin(t * 2.2f + i + s) * 10);
                case "weave": return V(90 + 60 * Sin(t * 6 + i * 1.4f + (s > 0 ? 1.6f : 0)), cy + 60 + i * 30 + Cos(t * 6 + i) * 18);
                default: float an = new[] { -1f, -.4f, .28f, .85f }[i], R = i is 1 or 2 ? 315 : 262; return V(Cos(an) * R + sw * .3f, cy + Sin(an) * R + sw);
            }
        }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(8, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref open, stunned || mode == "dying" ? 1 : tOpen); E(ref hunch, tHunch); E(ref listen, tListen); E(ref sac, tSac); E(ref crack, tCrack); E(ref jaw, crack > .5f ? tele > 0 || stunned ? 1 : .35f : 0); dim = Mathf.MoveTowards(dim, mode == "dormant" ? .55f : 1, dt * 1.4f); twang = Max(0, twang - dt * 1.5f); barX += (cx - barX) * U.Damp(5, dt);
            float vX = (cx - ox) * 60; ox = cx; tiltV += (-tilt * 46 - tiltV * 6 + vX * .34f) * dt; tilt = Clamp(tilt + tiltV * dt, -11, 11);
            foreach (var a in arms) { var to = a.tgt ?? RestTip(a, age); a.tip += (to - a.tip) * Min(1, a.rate * dt); a.glow = Max(0, a.glow - dt * 2); a.bare -= dt; }
            for (int i = ripples.Count - 1; i >= 0; i--) if ((ripples[i].t += dt) > .7f) ripples.RemoveAt(i);
            for (int i = woven.Count - 1; i >= 0; i--) { var s = woven[i]; s.t += dt; if (s.t > s.life && !s.gone) { s.gone = true; s.solid.active = false; Sfx("rustle", 1, 1.3f); fx.Fluff(s.solid.box.cx, s.solid.box.y + 6, 9, Palette.Bone, 200); fx.Bits(s.solid.box.cx, s.solid.box.y + 6, 7, Palette.Red, 220); } if (s.t > s.life + .6f) { Drop(s); woven.RemoveAt(i); } }
            strands.RemoveAll(s => s.dead); if (mode == "fight" && sac > .5f && Rnd() < .16f) fx.Bits(cx + Pick(-1, 1) * Rand(70, 112), cy - 126 + Rand(-30, 40), 1, Palette.Red, 60, 1.57f, 1, .15f, .8f);
            if (mode == "dying") Fall(dt); else if (mode is "intro" or "fight") Frame();
        }
        /// She is as tall as the room: the camera draws back to hold both of them.
        void Frame() { float bx = bead.cx, hw = 32 * (g.cam.HalfW - 3.2f); g.cam.focus = new Vector2(Clamp((bx + cx) / 2, bx - hw, bx + hw), Min(G - 206, bead.cy + 190)); g.cam.focusZoom = 1.14f; }
        void Fall(float dt)
        {   // her thread has gone. She falls, and at the last the stitches let go of her eyes
            float floor = G - 142; if (cy > floor - 12) sat = Min(1, sat + dt * 5); fallV += 1500 * dt; float ny = Min(cy + fallV * dt, floor); if (ny >= floor && fallV > 220) { Shake(10); Sfx("slam", 1.4f, .8f); fx.Dust(cx, G, 24, look.dust, 380); fx.Fluff(cx, G - 10, 14, Palette.Bone, 320, -1.57f, 2.6f); fallV *= -.18f; } else if (ny >= floor) fallV = 0; SetC(cx, ny); foreach (var a in arms) a.tgt = new Vector2(cx + a.s * (120 + a.i * 62), Min(G - 10 - a.i % 2 * 8, cy + (dieT < .5f ? -140 : 200)));
            if (dieT > .9f) wake = Mathf.MoveTowards(wake, 1, dt * 2.2f); if (dieT > .9f && dieT - dt <= .9f) { Sfx("tick", 1.5f, .7f); foreach (int s in new[] { -1, 1 }) fx.Bits(cx + s * 20, cy - 16, 6, Palette.Red, 160); } g.cam.focus = new Vector2(cx, Min(cy - 20, G - 150)); g.cam.focusZoom = .82f;
        }

        protected override void IntroUpdate(float dt, float t)
        {   // the shuttling stops. She lifts her face toward a footstep, and unfolds, one pair of hands at a time
            bool Now(float a) => t > a && t - dt <= a; float k = Ease(Mathf.Clamp01((t - .3f) / 1.7f)); SetC(cx, Lerp(hy + 26, hy, k)); if (Now(.1f)) { Sfx("tick", 1.6f, .6f); twang = .6f; }
            for (int i = 0; i < 4; i++) if (Now(.65f + i * .32f)) { unfold = i + 1; Sfx("clink", 1.1f, .8f + i * .1f); twang = .5f; foreach (var a in arms) if (a.i == i) a.glow = 1.4f; } if (Now(2.05f)) pose = "raise";
            if (Now(2.3f)) { unfold = 9; twang = 1; fx.Ring(cx, cy, 20, 380, .9f, Pale); Sfx("bell", 1.3f, .7f); Shake(7); g.cam.Punch(1); } if (Now(2.7f)) pose = "idle";
        }
        protected override void OnStart() { unfold = 0; pose = "idle"; }
        protected override void OnInterrupt()
        {
            pose = "idle"; tListen = tHunch = tOpen = 0; harmless = noStagger = tangledUp = cradling = false; tele = 0; foreach (var a in arms) { a.tgt = null; a.aim = null; a.rate = 8; a.want = null; } EndShuttle(); foreach (var s in strands) s.Cut(); foreach (var w in woven) w.life = Min(w.life, w.t); foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true;
        }
        void EndShuttle() { if (shuttleS != null) shuttleS.dead = true; shuttleS = null; thrower = null; if (shuttlePic) shuttlePic.enabled = false; if (weft) weft.enabled = false; }
        protected override IEnumerator Staggered()
        {
            stunned = true; pose = "open"; Sfx("bossHit", 1.5f); Shake(7); g.SlowMo(.35f, .3f); fx.Spark(cx, cy - 40, 14, Palette.Candle, 380); fx.Bits(cx, cy, 16, Palette.Red, 380); tiltV += 90 * -DirTo(); yield return Glide(cx, lowY + 10, .35f); yield return cfg.staggerTime; stunned = false; pose = "idle"; yield return Glide(cx, hy, .5f);
        }
        protected override void OnDeath() { OnInterrupt(); grip = false; cut = true; fallV = -160; tiltV = 60; pose = "open"; foreach (var a in arms) a.rate = 5; foreach (var p in pins) p.Key.dead = true; }
        protected override void OnFinish() { g.cam.focus = null; foreach (var l in new[] { rope, stump, ropeL, ropeR }) l.enabled = false; bar.enabled = false; g.hud.Banner("The Weaver sits down", "She knew the clasp the moment it touched her thread."); }

        // ================================================================= words
        IEnumerator Glide(float X, float Y, float T) { float x0 = cx, y0 = cy; X = Clx(X, 170); for (float t = 0; t < T; t += F) { float k = Ease(Min(1, t / T)); SetC(Lerp(x0, X, k), Lerp(y0, Y, k)); yield return null; } SetC(X, Y); }
        /// The opening after a big move: her hands knotted in her own thread, sunk within reach.
        IEnumerator Tangled(float T, bool low = true) { pose = "open"; tOpen = 1; tangledUp = true; if (low) yield return Glide(cx, lowY, .35f); yield return T; tangledUp = false; tOpen = 0; pose = "idle"; yield return .15f; }
        void Loose() { foreach (var a in arms) { a.tgt = null; a.aim = null; a.rate = 8; a.want = null; } }
        Strand Line(float x1, float y1, float x2, float y2, float warn, float live, float W, bool red = false, string sfx = "whip") { var s = new Strand(this, new Vector2(x1, y1), new Vector2(x2, y2), warn / speedMul, live / speedMul, W, red, sfx); strands.Add(s); g.Add(s); return s; }
        Shot Needle(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 8; o.color = "#f4f1ea"; var s = Fire(X, Y, VX, VY, o); var p = Art.Put(s.tr, "boss/weaver.needle", Art.Actor + 8); p.transform.localRotation = Quaternion.Euler(0, 0, -s.rot * DEG); pins.Add(new KeyValuePair<Shot, SpriteRenderer>(s, p)); return s; }
        /// Where a ray from here leaves the arena.
        Vector2 RayEnd(Vector2 p, float a) { float dx = Cos(a), dy = Sin(a), t = 3000; if (dx > 1e-4f) t = Min(t, (L1 - p.x) / dx); else if (dx < -1e-4f) t = Min(t, (L0 - p.x) / dx); if (dy > 1e-4f) t = Min(t, (G - p.y) / dy); else if (dy < -1e-4f) t = Min(t, (arena.y - p.y) / dy); return p + new Vector2(dx, dy) * Max(0, t); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("heddle", Heddle, 2.4f); yield return new Attack("needles", Needles, d > 300 ? 2.6f : 1.3f); yield return new Attack("pluck", Pluck, 2.1f); yield return new Attack("shuttle", Shuttle, 2.1f); yield return new Attack("embrace", Embrace, d < 300 ? 3.4f : d < 460 ? 1 : 0);
            yield return new Attack("cradle", Cradle, 2.3f, () => phase > 1); yield return new Attack("rain", Rain, 1.9f, () => phase > 1); yield return new Attack("unweave", Unweave, .7f, () => phase > 2);
        }

        /// The warp is two sets of threads. She lifts one, then the other: this beat's pockets are where the next beat hangs.
        IEnumerator Heddle()
        {
            yield return Glide(Clx(bead.cx + Rand(-160, 160)), hy - 14, .5f); pose = "raise"; tele = .5f; Sfx("rustle"); yield return .3f; const float sp = 124; float b0 = bead.cx + Rand(-20, 20), warn = phase > 2 ? .62f : .72f; var beats = phase > 2 ? new[] { .5f, .82f, .46f, 0 } : phase > 1 ? new[] { .6f, .88f, 0 } : new[] { .85f, 0 };
            for (int b = 0; b < beats.Length; b++)
            {
                bool first = true; for (int k = -9; k <= 9; k++) { float X = b0 + b % 2 * sp + k * sp * 2; if (X > L0 + 12 && X < L1 - 12) { Line(X, clothY, X, G, warn, .36f, 14, false, first ? "whip" : null); first = false; } } twang = 1; Sfx("tick", 1.3f, .8f);
                foreach (var a in arms) if (!(grip && a.i == 0)) { bool lift = (a.i + b) % 2 == 0; var r = RestTip(a, age); a.tgt = r + new Vector2(0, lift ? -52 : 70); a.rate = 12; if (lift) a.glow = 1; } yield return beats[b] > 0 ? beats[b] : warn + .15f;
            }
            Loose(); if (phase > 2) { pose = "spread"; tele = .6f; Line(L0, G - 150, L1, G - 150, .6f, .35f, 14, true, "laser"); yield return .95f; }   // the weft goes through at hip height: stay low in your pocket
            pose = "idle"; if (phase > 1 && Rnd() < .5f) Chain("shuttle"); yield return phase > 2 ? .4f : .55f;
        }

        /// One hand after another draws back and flicks a needle: 1, 2, 3 ... 4.
        IEnumerator Needles()
        {
            yield return Glide(Clx(bead.cx + (bead.cx < mid ? 330 : -330)), hy - 6, .5f); FacePlayer(); int n = phase > 2 ? 5 : phase > 1 ? 4 : 3; var order = new[] { 1, 2, 3, 1, 2 }; bool stick = phase > 1;
            for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1; var a = Hand(facing, order[i]); var sh = Shoulder(a); a.rate = 10; a.tgt = sh + new Vector2(a.s * (150 - a.i * 12), -150 + a.i * 26); a.glow = 1; a.want = "pinch"; a.bare = 0; float lead = last ? .68f : .46f; if (last) { yield return .25f; tele = lead; } Sfx("charge", .8f, 1.2f); var m = WarnLine(a.tip.x, a.tip.y, bead.cx, bead.cy, 18, lead); float ang = 0;
                for (float t = 0; t < lead; t += F) { if (t < lead - .14f) ang = Atan2(bead.cy - a.tip.y, bead.cx - a.tip.x); a.aim = ang; m.a = a.tip; m.b = RayEnd(a.tip, ang); yield return null; }
                var d = new Vector2(Cos(ang), Sin(ang)); Sfx("throw"); Needle(a.tip.x, a.tip.y, d.x * 920, d.y * 920, new Opt { life = 2.5f, parry = true, stick = stick, stickLife = 2.2f, pogo = stick ? "yes" : "" }); a.tgt = a.tip + d * 120; a.rate = 30; a.bare = .8f; a.want = "hand"; fx.Spark(a.tip.x, a.tip.y, 6, Pale, 260); tiltV += a.s * 26; yield return .06f;
            }
            yield return .35f; Loose(); if (phase > 1 && DistX() < 280) Chain("embrace"); yield return .45f;
        }

        class Spear { public float x, t; public Arm a; public bool done; }
        /// She goes still, fingertips on the floor warp. Every step on the floor is felt, and speared a beat later. Platforms and air she cannot feel.
        IEnumerator Pluck()
        {
            yield return Glide(Clx(bead.cx + Rand(-100, 100), 260), hy - 20, .55f); pose = "listen"; tListen = tHunch = 1; tele = .6f; Sfx("rustle"); yield return .65f; float T = phase > 2 ? 3.8f : phase > 1 ? 3.4f : 2.8f, gap = phase > 2 ? .5f : .6f, lead = phase > 2 ? .46f : .52f, cd = .2f; int max = phase > 2 ? 7 : phase > 1 ? 6 : 4, n = 0, side = 1; var q = new List<Spear>();
            for (float t = 0; t < T || q.Count > 0; t += F)
            {
                bool felt = bead.m.grounded && bead.m.b.y + bead.m.b.h >= G - 6; cd -= F; if (t < T) { if (Abs(bead.cx - cx) > 4) SetC(Clx(cx + DirTo() * 70 * F, 200), cy); }
                if (t < T && felt && cd <= 0 && n < max) { float X = Clamp(bead.cx, L0 + 30, L1 - 30); n++; cd = gap; side = -side; ripples.Add(new Ripple { x = X }); Sfx("tick", 1.2f); Warn(X - 34, G - 170, 68, 170, lead); var a = Hand(X < cx ? -1 : 1, side > 0 ? 1 : 2); a.tgt = new Vector2(X, G - 236); a.aim = PI / 2; a.want = "pinch"; a.bare = 0; a.rate = 14; a.glow = 1; q.Add(new Spear { x = X, t = lead, a = a }); }
                foreach (var s in q) { s.t -= F; if (s.t > 0 || s.done) continue; s.done = true; Zone(s.x - 30, G - 170, 60, 170, .12f); s.a.tgt = new Vector2(s.x, G - 62); s.a.rate = 42; Sfx("thrust", 1.2f); Shake(3, .12f); fx.Slash(s.x, G - 90, PI / 2, 190, Pale, .18f); fx.Dust(s.x, G, 5, look.dust, 220); fx.Spark(s.x, G - 6, 6, Pale, 320, -1.57f, 1.6f); }
                for (int i = q.Count - 1; i >= 0; i--) if (q[i].done && q[i].t < -.26f) { var a = q[i].a; if (a.tgt is Vector2 v && Abs(v.x - q[i].x) < 1) { a.tgt = null; a.aim = null; a.rate = 8; a.want = null; } q.RemoveAt(i); }
                yield return null;
            }
            Loose(); tele = .85f; Sfx("warn"); twang = 1; foreach (var a in arms) if (!(grip && a.i == 0)) { a.tgt = new Vector2(a.tip.x, G - 20); a.want = "pinch"; a.aim = PI / 2; }   // the whole floor warp is drawn tight: be off the floor
            var fl = Line(L0, G - 8, L1, G - 8, .85f, .28f, 18, false, "laser"); fl.onLive = () => { Shake(5, .4f); twang = 1; foreach (var a in arms) if (a.tgt is Vector2 v) { a.tgt = v + new Vector2(0, -46); a.rate = 26; } }; yield return 1.15f; Loose(); tListen = tHunch = 0; yield return Tangled(phase > 2 ? 1 : 1.2f); if (phase > 2 && DistX() < 260) Chain("embrace");
        }

        /// The shuttle runs the low lane (jump), wraps the loom post, and comes home along the high lane (stay down). Then, from phase 2, it is thrown at you.
        IEnumerator Shuttle()
        {
            int side = bead.cx < mid ? 1 : -1, dir = -side; yield return Glide(side > 0 ? L1 - 300 : L0 + 300, hy, .6f); facing = dir; var a = Hand(dir, 2); thrower = a; pose = "idle"; a.tgt = new Vector2(cx - dir * 40, cy - 120); a.aim = dir > 0 ? PI : 0; a.rate = 9; a.glow = 1; a.want = "pinch"; tele = .6f; Sfx("charge"); float low = G - 22, high = G - 112, A = L0 + 40, B = L1 - 40; shuttlePic.enabled = weft.enabled = true; shuttleAng = 0; shuttleDir = dir;
            Warn(L0, low - 22, arena.w, 44, .7f); yield return .7f; a.tgt = new Vector2(cx + dir * 170, low - 40); a.aim = dir > 0 ? .5f : PI - .5f; a.rate = 30; a.want = "hand"; Sfx("throw", 1.3f); Shake(3, .15f); tiltV += dir * 50; float sx = cx + dir * 140, end = dir > 0 ? B : A; var s = shuttleS = Fire(sx, low, dir * 1250, 0, new Opt { art = "none", r = 16, boxW = 96, boxH = 28, ignoreWalls = true, pierce = true, life = 9, noScale = true }); bool told = false;
            while (!s.dead && (dir > 0 ? s.cx < B : s.cx > A)) { if (!told && Abs(s.cx - sx) > Abs(end - sx) * .45f) { told = true; Warn(L0, high - 20, arena.w, 40, Max(.45f, Abs(end - s.cx) / 1250 + .4f) * speedMul); } yield return null; }
            s.vx = 0; s.x = end - s.r; Sfx("rustle"); Shake(4); fx.Spark(end, low, 10, Pale, 420); fx.Fluff(end, low, 6, Palette.Bone, 200); for (float t = 0; t < .4f; t += 1 / 60f) { s.y = Lerp(low, high, Ease(t / .4f)) - s.r; shuttleAng = -dir * PI * Ease(t / .4f); yield return null; }
            shuttleAng = 0; shuttleDir = -dir; s.y = high - s.r; s.vx = -dir * 1150; Sfx("dash"); a.tgt = new Vector2(cx + dir * 150, high - 30); a.aim = dir > 0 ? 0 : PI; a.rate = 6; while (!s.dead && Abs(s.cx - cx) > 150) yield return null;
            if (phase > 1 && !s.dead)
            {   // caught ... and hurled straight at Bead
                s.vx = 0; s.o.boxW = 1; s.o.boxH = 1; Sfx("clink"); a.want = "pinch"; a.tgt = new Vector2(cx - dir * 30, cy - 176); a.rate = 12; tele = .55f; Sfx("charge"); var m = WarnLine(s.cx, s.cy, bead.cx, bead.cy, 44, .6f); float ang = 0, x0 = s.cx, y0 = s.cy;
                for (float t = 0; t < .6f; t += F) { float k = Min(1, t / .12f); s.x = Lerp(x0, a.tip.x, k) - s.r; s.y = Lerp(y0, a.tip.y, k) - s.r; s.life = 3; if (t < .46f) ang = Atan2(bead.cy - s.cy, bead.cx - s.cx); a.aim = ang; m.a = new Vector2(s.cx, s.cy); m.b = RayEnd(m.a, ang); shuttleDir = Cos(ang) < 0 ? -1 : 1; shuttleAng = shuttleDir < 0 ? ang - PI : ang; yield return null; }
                Sfx("throw", 1.4f); s.o.boxW = 56; s.o.boxH = 40; s.vx = Cos(ang) * 1400; s.vy = Sin(ang) * 1400; a.tgt = a.tip + new Vector2(Cos(ang), Sin(ang)) * 170; a.rate = 30; a.want = "hand"; tiltV += (Cos(ang) > 0 ? 1 : -1) * 60; while (!s.dead && s.cx > L0 + 20 && s.cx < L1 - 20 && s.cy < G - 20 && s.cy > arena.y) yield return null; Shake(7); Sfx("slam"); fx.Bits(s.cx, s.cy, 12, Palette.Bone, 340); fx.Bits(s.cx, s.cy, 10, Palette.Red, 340); fx.Dust(s.cx, s.cy, 6, look.dust, 260); EndShuttle(); Loose(); yield return Tangled(.8f, false); yield break;
            }
            Sfx("clink"); EndShuttle(); Loose(); yield return Tangled(.6f, false); yield return .1f;
        }

        /// Eight hands open into a cage and close. Get out sideways.
        IEnumerator Embrace()
        {
            float X = Clx(bead.cx, 200), lead = phase > 1 ? .66f : .78f; pose = "spread"; tele = .7f; Sfx("charge"); foreach (var a in arms) { a.glow = 1; a.want = "claw"; } Warn(X - 150, G - 250, 300, 250, lead); yield return Glide(X, G - 230, lead * .75f); yield return lead * .25f; pose = "close"; foreach (var a in arms) a.rate = 26; Sfx("slam", 1.2f); Sfx("whip"); Shake(6, .25f); g.cam.Punch(.6f); bool got = false; Zone(X - 150, G - 250, 300, 250, .14f, new Opt { art = "none", onHit = _ => got = true });
            fx.Fluff(X, G - 110, 12, Palette.Bone, 300); foreach (int s in new[] { -1, 1 }) fx.Slash(X + s * 70, G - 120, s > 0 ? PI : 0, 190, Pale, .2f); yield return .2f; if (!got && phase > 1 && minions.Count < 2 && Summon("loom_snarl", Mathf.FloorToInt(X / 32), Mathf.FloorToInt(G / 32) - 1, null, .5f) != null) Sfx("drop"); Loose(); yield return Tangled(phase > 2 ? .85f : 1.05f); yield return Glide(cx, hy, .5f); if (phase > 1 && DistX() > 360 && Rnd() < .5f) Chain("cradle");
        }

        /// Red thread stretched between her hands, turning. Its reach is marked: get out from under it, or thread the gaps.
        IEnumerator Cradle()
        {
            yield return Glide(Clx(bead.cx + Rand(-80, 80), 300), hy, .55f); pose = "cradle"; tele = .9f; Sfx("rustle"); int n = phase > 2 ? 3 : 2; const float R = 440, warn = .95f; float live = phase > 2 ? 3 : 2.6f, spin = (Rnd() < .5f ? -1 : 1) * (phase > 2 ? .95f : .85f); cradleAng = Rand(0, PI); cradling = true; var ring = WarnCircle(cx, cy, R, warn, Blood);
            for (int i = 0; i < n; i++) { int k = i; var s = Line(cx, cy, cx, cy, warn, live, 13, true, i == 0 ? "laser" : null); s.track = z => { float a = cradleAng + k * PI / n; var d = new Vector2(Cos(a), Sin(a)) * R; var c = new Vector2(cx, cy); z.A = c - d; z.B = c + d; }; s.track(s); }
            for (float t = 0; t < warn + live; t += F)
            {
                if (t < warn) { ring.x = cx; ring.y = cy; } else { cradleAng += spin * F; twang = .5f; if (phase > 2) SetC(Clx(cx + Clamp(bead.cx - cx, -1, 1) * 75 * F, 200), cy); }
                for (int i = 0; i < 2; i++) { float a = cradleAng + i % n * PI / n, d = 205; var v = new Vector2(Cos(a), Sin(a)); if (v.x < 0) v = -v; for (int s = -1; s <= 1; s += 2) { var h = Hand(s, 1 + i); h.tgt = new Vector2(cx, cy) + v * s * d; h.aim = Atan2(v.y * s, v.x * s); h.want = "pinch"; h.bare = .2f; h.rate = 20; } } yield return null;
            }
            cradling = false; Loose(); pose = "idle"; yield return .4f; if (DistX() > 420) Chain("needles"); else yield return Tangled(.6f, false);
        }

        /// Pins fall from the cloth and leave one pocket. They stick: bounce off them.
        IEnumerator Rain()
        {
            yield return Glide(Clx(bead.cx + Rand(-200, 200)), hy - 14, .5f); pose = "raise"; tele = .6f; Sfx("rustle"); twang = 1; const float gap = 150, g0 = 1500, v0 = 520; float gc = Clamp(bead.cx + Pick(-1, 1) * Rand(60, 170), L0 + 120, L1 - 120), top = Max(clothY, G - 560) + 10, fall = (-v0 + Mathf.Sqrt(v0 * v0 + 2 * g0 * (G - 12 - top))) / g0, lead = Max(1, fall + .35f); var xs = new List<float>(); for (float X = L0 + 30; X < L1 - 20; X += 58) if (Abs(X - gc) > gap / 2 + 10) xs.Add(X + Rand(-5, 5));
            foreach (var X in xs) Warn(X - 14, top, 28, G - top, lead * speedMul); WarnFloor(gc - gap / 2, gap, (lead + .6f) * speedMul, 8, Haven); yield return (lead - fall) * speedMul; pose = "spread"; Sfx("burst"); Shake(4); foreach (var X in xs) Needle(X, top, 0, v0, new Opt { life = 3, gravity = g0, stick = true, stickLife = phase > 2 ? 2.6f : 2.3f, pogo = "yes", noScale = true }); yield return .9f; pose = "idle"; if (Rnd() < (phase > 2 ? .75f : .55f)) Chain("shuttle"); else yield return Tangled(.7f, false); yield return .2f;
        }

        /// The set piece: she tears the floor out of the cloth, weaves scraps to stand on that come apart one by one, and has nothing left to hold with.
        IEnumerator Unweave()
        {
            noStagger = true; yield return Glide(mid + Rand(-120, 120), hy - 20, .6f); pose = "weave"; tele = 1.2f; Sfx("bossRoar"); Shake(6, 1.2f); g.hud.Flash(Blood.A(.22f), .4f); float span = Min(arena.w, 1300), x0 = Clamp(bead.cx - span / 2, L0, L1 - span); var life = bead.cx < mid ? new[] { 6.2f, 5.4f, 4.6f, 3.8f, 3 } : new[] { 3, 3.8f, 4.6f, 5.4f, 6.2f }; var at = new[] { .14f, .32f, .5f, .68f, .86f };
            for (int i = 0; i < 5; i++) { Weave(x0 + span * at[i], G - (i % 2 == 1 ? 150 : 104), life[i] + 1.4f); yield return .12f; }
            const float warn = 1.4f, live = 4.4f; WarnFloor(L0, arena.w, warn, 26, Blood); var fl = Line(L0, G - 8, L1, G - 8, warn, live, 20, true, "laser"); fl.onLive = () => { Shake(5, .5f); twang = 1; }; yield return warn - .6f; pose = "idle"; float t = 0;
            for (int k = 0; t < live; k++)
            {
                var a = Hand(bead.cx > cx ? 1 : -1, 1 + k % 2); a.tgt = Shoulder(a) + new Vector2(a.s * 150, -96); a.glow = 1; a.rate = 12; a.want = "pinch"; a.bare = 0; var m = WarnLine(a.tip.x, a.tip.y, bead.cx, bead.cy, 18, .55f); float ang = 0; Sfx("charge", .7f, 1.3f); for (float u = 0; u < .55f; u += F, t += F) { if (u < .42f) ang = Atan2(bead.cy - a.tip.y, bead.cx - a.tip.x); a.aim = ang; m.a = a.tip; m.b = RayEnd(a.tip, ang); yield return null; }
                Sfx("throw"); Needle(a.tip.x, a.tip.y, Cos(ang) * 820, Sin(ang) * 820, new Opt { life = 2.5f, parry = true }); a.bare = .5f; a.tgt = null; a.aim = null; a.rate = 14; a.want = "hand"; for (float u = 0; u < .4f; u += F, t += F) yield return null; a.want = null; a.rate = 8;
            }
            noStagger = false; Loose(); yield return Tangled(1.7f);
        }
        void Weave(float X, float Y, float life)
        {
            var s = new Scrap { life = life, solid = new DynSolid { box = new Box(X - 66, Y, 132, 10), oneway = true } }; room.dyn.Add(s.solid); s.pic = Art.Put(g.actors, "boss/weaver.plat", Art.Actor - 1, U.W(X, Y)); LineRenderer L() { var l = Art.Thread(g.actors, .05f, Art.Actor - 2); l.sharedMaterial = yarn; l.positionCount = 2; l.startColor = l.endColor = Color.white.A(.5f); return l; } s.a = L(); s.b = L(); woven.Add(s); fx.Spark(X, Y, 8, Pale, 240); Sfx("rustle", 1, 1.2f);
        }

        // ================================================================= phases
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(Turn(n)); }
        IEnumerator Turn(int n)
        {
            noStagger = harmless = true; pose = "raise"; yield return Glide(mid + Clamp(cx - mid, -260, 260), hy, .5f); tele = .8f; g.HitStop(.2f); g.hud.Flash(Palette.Bone.A(.6f), .6f); Shake(12, 1); g.cam.Punch(1); Sfx("bossRoar", 1.3f); Sfx("bell", 1.2f, .8f); twang = 1; fx.Ring(cx, cy, 30, 600, 1.1f, Pale); if (Abs(bead.cx - cx) < 160) bead.Knock(DirTo() * 420, .15f);
            if (n == 2) { tSac = 1; pose = "spread"; fx.Ring(cx, cy - 110, 20, 210, .7f, Blood.A(.45f)); foreach (int s in new[] { -1, 1 }) { fx.Bits(cx + s * 90, cy - 130, 22, Palette.Red, 460, s > 0 ? -.6f : PI + .6f, 1.8f, .3f, 1.2f); fx.Fluff(cx + s * 90, cy - 130, 8, Palette.Red, 300); } Sfx("unravel", 1.2f); yield return 1.1f; }
            else
            {   // she bites through her own thread, and catches the beam
                tSac = tCrack = 1; pose = "close"; Hold(cy - 240); yield return .55f; cut = true; Loose(); Sfx("slash", 1.4f); Shake(10, .5f); g.SlowMo(.3f, .35f); fx.Bits(cx, cy - 262, 26, Palette.Red, 380); fx.Bits(cx + 20, cy - 40, 16, Palette.Bone, 380); pose = "spread"; yield return Glide(cx, hy + 58, .24f); grip = true; barX = cx; pose = "idle"; foreach (var a in arms) if (a.i == 0) a.rate = 30; Sfx("slam", 1.2f); Sfx("hang", 1.3f); Shake(7); tiltV += 90; yield return .2f; yield return Glide(cx, hy, .5f); Loose(); yield return .3f; Chain("unweave");
            }
            pose = "idle"; harmless = noStagger = false; yield return .3f;
        }
        /// Two hands go up for the thread she hangs from.
        void Hold(float Y) { foreach (var a in arms) if (a.i < 2) { a.tgt = new Vector2(cx + a.s * 16, Y + a.i * 26); a.want = "pinch"; a.rate = 14; a.bare = 1; a.aim = a.s > 0 ? PI + .5f : -.5f; } }

        // ================================================================= the puppet. Local pixels: from the middle of the body, y down
        static Vector3 V(float X, float Y) => new Vector3(X / 32, (85 - Y) / 32, 0); readonly Vector3[] p2 = new Vector3[2], p6 = new Vector3[6], p7 = new Vector3[7], p8 = new Vector3[8], p10 = new Vector3[10], p14 = new Vector3[14], p72 = new Vector3[72];
        static Vector2 Turned(Vector2 p, Vector2 o, float deg) { float a = deg / DEG, c = Mathf.Cos(a), s = Mathf.Sin(a); p -= o; return o + new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }
        static readonly Vector2 Hook = new Vector2(0, -130), Neck = new Vector2(0, 40);
        /// Swing a part with the body (and the head), then nudge it.
        void Set(int k, float dx = 0, float dy = 0, float rot = 0, bool head = false) { var t = part[k]; if (!t) return; var q = t.localPosition; var p = new Vector2(q.x * 32, 85 - q.y * 32); float r = -tilt; if (head) { p = Turned(p, Neck, nod); r += nod; p.y += hunch * 9; } p = Turned(p, Hook, -tilt); t.localPosition = V(p.x + dx, p.y + dy); t.localRotation *= Quaternion.Euler(0, 0, -r + rot); }
        /// The weights lie over on their sides when she comes down on them.
        float Lie(int i) { float len = (i == 2 ? 78 : i is 0 or 4 ? 62 : 44) + 24, room_ = G - cy - 116; return room_ >= len ? 0 : Mathf.Acos(Clamp(room_ / len, 0, 1)) * DEG; }
        void Show(int k, bool on) { if (ink[k] && ink[k].enabled != on) ink[k].enabled = on; }

        protected override void Draw(float dt)
        {
            if (rig == null || part[54] == null) return; float t = age, br = Sin(t * 1.5f), bad = stunned || mode == "dying" ? 1 : 0; nod += ((bad > 0 ? 17 : mode == "dormant" ? 9 : Clamp((bead.cx - cx) * -.02f, -6, 6) + Sin(t * .9f) * 1.8f) - nod) * U.Damp(6, dt); if (faded != dim) Fade();
            Set(16); Set(17, 0, br * 1.6f, br * .5f); Set(18, 0, br * 1.6f, br * .5f); part[18].localScale = new Vector3(Mathf.Clamp01(sac * 1.05f), 1, 1); Show(18, sac > .04f); Show(16, sac > .04f); if (ink[16]) ink[16].color = Color.white.A(sac * (.62f + .25f * Sin(t * 4)));
            float bristle = Mathf.Clamp01(twang + (tele > 0 ? .5f : 0) + crack * .2f); for (int i = 0; i < 11; i++) { int k = 23 + i; Set(k, 0, 0, 0, true); part[k].localRotation *= Quaternion.Euler(0, 0, (i - 5) * bristle * -1.6f + Sin(t * (tele > 0 ? 38 : 2.2f) + i * 1.7f) * (.5f + bristle * .9f)); part[k].localPosition += part[k].localRotation * Vector3.up * (bristle * .4f); } Set(34, 0, 0, 0, true);
            Set(35, 0, 0, tilt * .5f + Sin(t * 1.3f) * 1.2f); for (int i = 0; i < 5; i++) Set(36 + i, (i - 2) * 26 * sat, (4 - Abs(i - 2) * 3) * sat, tilt * 2.2f + Sin(t * 1.9f + i * 1.3f) * (3 + twang * 7) * (1 - sat) + (i < 2 ? -1 : 1) * Lie(i)); if (part[35]) part[35].localScale = new Vector3(1 + .16f * sat, 1 - .62f * sat, 1); Set(41); part[41].localScale = new Vector3(1 + br * .012f, 1 - br * .012f, 1); float flare = pose is "raise" or "spread" or "cradle" ? 24 : pose == "open" || bad > 0 ? -5 : pose == "close" ? -12 : 5; drape += (flare - drape) * U.Damp(9, dt); Set(42, 0, 0, -drape + Sin(t * 1.7f) * 2 + tilt * .6f); Set(43, 0, 0, drape - Sin(t * 1.7f + .6f) * 2 + tilt * .6f);
            for (int k = 44; k <= 54; k++) Set(k, 0, 0, 0, true); Set2(46, 0, jaw * 11); Show(45, jaw > .1f); Show(54, crack < .5f); Show(51, crack > .5f); Show(50, wake < .5f); Show(48, wake > .02f); if (wake > .02f) part[48].localScale = new Vector3(1, Mathf.Clamp01(wake), 1); float lit = tele > 0 || listen > .5f ? 1 : crack > .5f ? .55f : 0; eye += (lit - eye) * U.Damp(12, dt); if (ink[49]) ink[49].color = Color.white.A(eye * .8f * (1 - wake)); for (int k = 52; k <= 53; k++) { Show(k, sac > .1f && wake < .5f); part[k].localScale = new Vector3(part[k].localScale.x, Mathf.Clamp01(sac) * (1 + .05f * Sin(t * 2 + k)), 1); }
            foreach (var a in arms) Limb(a, dt); Threads(dt); if (sky) { var cp = g.cam.cam.transform.position; sky.transform.position = new Vector3(cp.x, cp.y, 0); }
            for (int i = pins.Count - 1; i >= 0; i--) { var s = pins[i].Key; var p = pins[i].Value; if (s.dead || !p) { pins.RemoveAt(i); continue; } if (!s.stuck) p.transform.localRotation = Quaternion.Euler(0, 0, -s.rot * DEG); else { p.transform.localPosition = p.transform.localRotation * new Vector3(.12f, 0, 0); p.color = Color.white.A(Mathf.Clamp01(s.life * 3)); } }
        }
        float drape, eye, faded = -1; void Set2(int k, float dx, float dy) { var r = part[k].localRotation; part[k].localPosition += r * new Vector3(dx / 32, -dy / 32, 0); }
        void Fade() { faded = dim; for (int k = 0; k < 80; k++) if (ink[k] && k != 16 && k != 49) { bool far = k < 16; ink[k].color = far ? new Color(.6f * dim, .57f * dim, .7f * dim) : new Color(dim, dim, Min(1, dim * 1.06f)); } }

        void Limb(Arm a, float dt)
        {
            if (!a.up || !a.fore || !a.hand) return; a.shown = Vector2.Lerp(a.shown, a.tip - new Vector2(cx, cy), dt > 0 ? U.Damp(55, dt) : 1); var sh = Turned(new Vector2(a.s * (40 + a.i * 5), -44 + a.i * 20), Hook, -tilt); var o = a.shown; string way = stunned ? "open" : pose; float aim = a.aim ?? (mode == "dormant" || mode == "intro" && a.i >= unfold ? (a.s > 0 ? 2.3f : .84f) : way switch { "raise" => -1.35f * (a.s > 0 ? 1 : 1) - (a.s > 0 ? 0 : .44f), "listen" => PI / 2, "open" => PI / 2 + a.s * -.15f, "close" => a.s > 0 ? PI - .5f : .5f, "spread" => a.s > 0 ? 1.35f - a.i * .1f : PI - 1.35f + a.i * .1f, _ => Atan2(o.y - sh.y, o.x - sh.x) }); if (grip && a.i == 0 && !stunned && way != "close" && a.aim == null) aim = -1.571f;
            a.ha += Mathf.DeltaAngle(a.ha * DEG, aim * DEG) / DEG * U.Damp(16, dt); var d = new Vector2(Mathf.Cos(a.ha), Mathf.Sin(a.ha)); var wr = o - d * 46; float hx = Hypot(wr.x - sh.x, wr.y - sh.y), max = a.L1 + a.L2 - 2; float an = Atan2(wr.y - sh.y, wr.x - sh.x); float want = way == "raise" && a.want == null || wr.y - sh.y < -.95f * Abs(wr.x - sh.x) ? a.s : -a.s; a.bend += (want - a.bend) * U.Damp(11, dt); float D = Clamp(hx, 40, max), cosA = Clamp((a.L1 * a.L1 + D * D - a.L2 * a.L2) / (2 * a.L1 * D), -1, 1), b = Mathf.Acos(cosA) * a.bend, k = hx > max ? hx / max : 1; var el = sh + new Vector2(Mathf.Cos(an + b), Mathf.Sin(an + b)) * a.L1 * k;
            void Bone(Transform q, Vector2 p, Vector2 to) { var v = to - p; q.localPosition = V(p.x, p.y); q.localRotation = Quaternion.Euler(0, 0, -Atan2(v.y, v.x) * DEG); q.localScale = new Vector3(Max(.12f, v.magnitude / 200), a.s, 1); } Bone(a.up, sh, el); Bone(a.fore, el, wr); if (d.x > .35f) a.flip = 1; else if (d.x < -.35f) a.flip = -1;
            var rot = Quaternion.Euler(0, 0, -a.ha * DEG); a.hand.localPosition = V(wr.x, wr.y); a.hand.localRotation = rot; a.hand.localScale = new Vector3(1.06f, a.flip * 1.06f, 1); string g_ = a.want ?? (way switch { "raise" => "pinch", "listen" => "hand", "open" => "hand", "close" => "claw", "spread" => "claw", "cradle" => "pinch", "weave" => "pinch", _ => a.near || mode is "dormant" ? "pinch" : "hand" }); if (grip && a.i == 0 && !stunned) g_ = "claw"; if (stunned || mode == "dying") g_ = "hand"; if (g_ != a.grip) { a.grip = g_; a.handR.sprite = Art.Get("boss/weaver." + g_); }
            bool pin = g_ == "pinch" && a.bare <= 0 && way is not ("raise" or "cradle") && mode != "dormant"; if (a.pinR.enabled != pin) a.pinR.enabled = pin; if (pin) { var q = o + d * 4; a.pin.localPosition = V(q.x, q.y); a.pin.localRotation = rot; } bool red = sac > .5f; if (red != a.red) { a.red = red; a.foreR.sprite = Art.Get(red ? "boss/weaver.forered" : "boss/weaver.fore"); }
        }

        void Threads(float dt)
        {
            float t = age; Vector2 Out(float X, float Y) { var q = Turned(new Vector2(X, Y), Hook, -tilt); var c = tr.position; return new Vector2(c.x * 32 + q.x, -c.y * 32 - 85 + q.y); } var top = Out(0, -264); float sky = Min(arena.y - 60, G - 620), hum = twang * 5;
            rope.enabled = mode != "dying" || !cut; if (!cut) for (int i = 0; i < 10; i++) { float k = i / 9f; p10[i] = U.W(Lerp(top.x - tilt * 3 * (1 - k), top.x, k * k) + Sin(k * PI) * Sin(t * 60) * hum, Lerp(sky, top.y + 6, k)); } else { float sw = Sin(t * 1.7f) * 20; for (int i = 0; i < 10; i++) { float k = i / 9f; p10[i] = U.W(top.x + 60 + sw * k * k, Lerp(sky, G - 470 , k)); } } rope.SetPositions(p10);
            stump.enabled = cut; if (cut) { float sw = Sin(t * 2.1f) * 14; for (int i = 0; i < 8; i++) { float k = i / 7f; p8[i] = U.W(top.x + (-30 - sw) * k * k * 1.6f, top.y + 4 - Sin(k * 2.6f) * 44 + k * k * 40); } stump.SetPositions(p8); }
            bool held = grip && mode != "dying"; bar.enabled = ropeL.enabled = ropeR.enabled = held; if (held) { float by = -tr.position.y * 32 - 85 - 208, r = tilt * .5f; bar.transform.position = U.W(barX, by); bar.transform.rotation = Quaternion.Euler(0, 0, -r); foreach (int s in new[] { -1, 1 }) { var l = s < 0 ? ropeL : ropeR; for (int i = 0; i < 6; i++) { float k = i / 5f; p6[i] = U.W(barX + s * 164 + (1 - k) * (mid - barX) * .08f, Lerp(sky, by + s * r * 2.8f, k)); } l.SetPositions(p6); } }
            for (int i = 0; i < warp.Length; i++) { float X = L0 + 40 + (arena.w - 80) * i / Max(1, warp.Length - 1); for (int j = 0; j < 7; j++) { float k = j / 6f; p7[j] = U.W(X + Sin(k * PI) * Sin(t * 50 + i) * twang * 5, Lerp(clothY - 6, G + 4, k)); } warp[i].SetPositions(p7); }
            // the threads in her hands
            for (int i = 0; i < 8; i++) { var a = arms[i]; var l = work[i]; bool on = pose == "raise" && !stunned && mode != "dying" && !(grip && a.i == 0) || mode == "dormant" || mode == "intro" && a.i >= unfold; l.enabled = on; if (!on) continue; var c = tr.position; p2[0] = U.W(c.x * 32 + a.shown.x, -c.y * 32 - 85 + a.shown.y); p2[1] = mode == "dormant" || mode == "intro" && pose != "raise" ? U.W(cx + Sin(i * 2.1f) * 120, sky) : U.W(a.tip.x + a.s * 14, sky); l.SetPositions(p2); }
            if (shuttlePic.enabled)
            {
                Vector2 h = thrower != null ? thrower.tip : new Vector2(cx, cy), s = shuttleS != null ? new Vector2(shuttleS.cx, shuttleS.cy) : h; shuttlePic.transform.position = U.W(s.x, s.y); shuttlePic.transform.localScale = new Vector3(shuttleDir, 1, 1); shuttlePic.transform.rotation = Quaternion.Euler(0, 0, -shuttleAng * DEG); Vector2 e = s - new Vector2(Cos(shuttleAng), Sin(shuttleAng)) * shuttleDir * 24, m = new Vector2((h.x + e.x) / 2, Min(G - 6, Max(h.y, e.y) + 36)); for (int i = 0; i < 14; i++) { float k = i / 13f; var q = Vector2.Lerp(Vector2.Lerp(h, m, k), Vector2.Lerp(m, e, k), k); p14[i] = U.W(q.x, q.y + Sin(k * 14 - t * 34) * 5 * Sin(k * PI)); } weft.SetPositions(p14);
            }
            foreach (var w in woven) { float k = Min(1, w.t / .3f), fade = w.gone ? Max(0, 1 - (w.t - w.life) / .6f) : 1, warnK = !w.gone && w.life - w.t < .9f ? 1 : 0; var b = w.solid.box; w.pic.transform.localScale = new Vector3(k, 1, 1); w.pic.transform.position = U.W(b.cx + warnK * Sin(t * 60) * 2, b.y + (1 - fade) * 40); w.pic.color = Color.Lerp(Color.white, new Color(1, .5f, .5f), warnK * (.5f + .5f * Sin(t * 30))).A(fade); foreach (int s in new[] { -1, 1 }) { var l = s < 0 ? w.a : w.b; p2[0] = U.W(b.cx + s * 62 * k, b.y + 3); p2[1] = U.W(b.cx + s * 40, sky); l.SetPositions(p2); l.startColor = l.endColor = Color.white.A(.6f * fade); } }
            bool hear = listen > .04f && mode == "fight"; floorA.enabled = floorB.enabled = hear; if (hear) for (int j = 0; j < 2; j++) { var l = j == 0 ? floorA : floorB; for (int i = 0; i < 72; i++) { float X = cx - 540 + i * 15.2f, Y = G - 5 - j * 7; foreach (var r in ripples) { float d = Abs(X - r.x) - r.t * 600; if (Abs(d) < 60) Y -= Cos(d / 60 * 1.57f) * 15 * (1 - r.t / .7f); } p72[i] = U.W(Clamp(X, L0, L1), Y + Sin(X * .05f + t * 22) * 1.2f); } l.SetPositions(p72); l.startColor = l.endColor = Color.white.A(listen * (.85f - j * .3f)); }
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
