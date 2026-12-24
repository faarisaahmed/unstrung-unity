using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Great Bell Wakes: a ringer cast in bronze whose skirt is the bell. He hung the bead inside himself for a tongue and struck himself with
    /// his own hammer until he cracked. The hall is his instrument: rings of sound with gaps in them, the little bells in the rafters, the floor he drops on.
    [BossId("carillon")]
    public class Carillon : Boss
    {
        const float BW = 180, BH = 208; static readonly Color Rock = new Color(.43f, .5f, .58f), Brass = new Color(.87f, .68f, .33f), Chalky = new Color(1, .93f, .76f);
        float bx, by, rot, ang, angV, px_, py_, restLen, len, jit, squash, shadow, open, glow, wallGlow, clapA, clapV, clapDrop, clapDropT, awake; bool loose, swinging, manual, dangling, wheel; int crack; Fx.LineWarning[] arc;
        class Lash_ { public float tx, ty, k; public bool sweep, live = true; } Lash_ lash; class Later_ { public float t; public Action fn; } readonly List<Later_> timers = new List<Later_>(); readonly List<Kin> kin = new List<Kin>();
        class Ring { public bool ghost, hum, echo, eL, eR, follow; public float x, y, r, v, th = 16, gw = .32f, life = 7, max = 7; public float[] gaps = new float[0]; public LineRenderer[] l, ray; } readonly List<Ring> rings = new List<Ring>();
        class Chime { public float x, y, lit, sw, swV; public SpriteRenderer pic, halo; public LineRenderer cord; } readonly Chime[] chimes = new Chime[6]; class Harp { public float x, top, t; public LineRenderer[] l; } readonly List<Harp> harps = new List<Harp>();

        public Carillon(Game g, Marker m) : base(g, m, new BossCfg { id = "carillon", music = "boss_keeper", w = BW, h = BH, air = true, noPhysics = true, glints = 320, introTime = 2.6f, stagger = 95, staggerWindow = 2.6f, staggerTime = 1.5f, warn = new Color(1, .84f, .59f) })
        {
            if (dead) return; faceTurns = false; px_ = Clamp(cx, L0 + BW, L1 - BW); py_ = arena.y + 4; restLen = len = Max(110, groundY - 102 - .6f * BH - py_); Place(); Jumped(); Lit(300, new Color(1, .75f, .42f), .9f, new Vector2(0, .4f));
            trigger = new Box(cx - 330, arena.y, 660, arena.h); rope = Line("rope", .66f, Art.Prop + 1); yoke = Art.Put(g.actors, "boss/carillon.yoke", Art.Prop + 2, U.W(px_, py_ - 4)); shade = Art.Put(g.actors, "fx/soft", Art.Prop + 3, default, 1, 0, false); tail = Line("rope", .6f, Art.Actor); tail.positionCount = tp.Length; tail.enabled = false;
            for (int i = 0; i < 6; i++) { var c = chimes[i] = new Chime { x = arena.x + arena.w * (i + .5f) / 6, y = groundY - 330 + i % 2 * 26 }; c.cord = Line("cord", .3f, Art.Prop); c.cord.positionCount = 6; c.halo = Art.Put(g.actors, "boss/carillon.chime.glow", Art.Prop + 1, default, 1, 0, false); c.pic = Art.Put(g.actors, "boss/carillon.chime", Art.Prop + 2, default, .92f); }
            if (rig == null) return; chain = Line("chain", .62f, 8); chain.transform.SetParent(rig.root, false); chain.positionCount = cp.Length; Bones();
        }
        public override void Gone() { foreach (var o in new UnityEngine.Object[] { rope, yoke, shade, tail }) Drop(o); foreach (var c in chimes) if (c != null) { Drop(c.cord); Drop(c.halo); Drop(c.pic); } foreach (var r in rings) Clear(r); foreach (var h_ in harps) foreach (var l in h_.l) Drop(l); }
        static void Drop(UnityEngine.Object o) { if (o is Component c && c) Kit.Kill(c.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float RestBy => groundY - Ext(0); static float Ease(float k) => k * k * (3 - 2 * k); static float AngDiff(float a, float b) => Mathf.DeltaAngle(b * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        void Place() { if (!loose) { bx = px_ + Sin(ang) * len; by = py_ + Cos(ang) * len; rot = -ang; } x = bx - w / 2; y = by - h / 2; }
        float Ext(float r)
        {   // from his middle to the floor, however he is tipped: hem, shoulders, crown of the yoke, and his arms when he goes over on them
            float c = Cos(r), s = Sin(r), e = Max(121 * c + 84 * Abs(s), -186 * c); e = Max(e, -70 * c + 58 * Abs(s)); return wheel ? Max(e, 150 * Abs(s) - 60 * c) : e;
        }
        Vector2 To(float lx, float ly) { float c = Cos(rot), s = Sin(rot); return new Vector2(bx + lx * c - ly * s, by + lx * s + ly * c); } Vector2 Mouth => To(0, .5f * BH); Vector2 RingFrom => loose ? new Vector2(bx, by) : Mouth; float Wrapped => Mathf.DeltaAngle(0, rot * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        Vector2 Tongue { get { float L = .68f * BH + clapDrop * 26; return To(Sin(clapA) * L, -.05f * BH + Cos(clapA) * L); } } void After(float t, Action fn) => timers.Add(new Later_ { t = t, fn = fn });
        protected override bool Solid => !stunned && open < .5f;
        protected override IEnumerable<Box> Shape()
        {   // skirt, bodice and head. The yoke and crown are air
            foreach (var q in Limb("skirt", -1.62f, -3.02f, 1.86f, -3.02f, 17)) yield return q; foreach (var q in Limb("skirt", -.86f, -2.15f, 1, -2.15f, 17)) yield return q; foreach (var q in Limb("skirt", -.2f, -1.2f, .3f, -1.2f, 17)) yield return q; foreach (var q in Limb("skirt", 0, .3f, .03f, -.6f, 14)) yield return q;
            foreach (var q in Limb("torso", 0, .5f, 0, 1.55f, 22)) yield return q; yield return Lump("head", -.3f, .8f, 38, 50); if (wheel) foreach (var q in Arms()) yield return q;
        }
        IEnumerable<Box> Arms() { foreach (var n in new[] { "upl", "upr" }) foreach (var q in Limb(n, 0, -.3f, 0, -1.8f, 10)) yield return q; foreach (var n in new[] { "forel", "forer" }) foreach (var q in Limb(n, 0, 0, 0, -2, 10)) yield return q; yield return Lump("hammer", 0, -1.12f, 38, 34); }
        /// His arms can be struck, but only hurt when he goes over on them.
        public override IEnumerable<Box> HurtBoxes() { foreach (var q in Shape()) yield return q; if (!wheel) foreach (var q in Arms()) yield return q; if (lash != null && lash.k > .5f) yield return new Box(lash.tx - 24, lash.ty - 24, 48, 48); }
        public override void Hurt(float dmg, int dir, string src) { if (hittable && mode == "fight") { Sfx("clink", .5f, .6f); clapV += dir * 3; fx.Bits(Clamp(bead.cx, x, x + w), Clamp(bead.cy, y, y + h), 3, Brass, 300); } base.Hurt(open > .5f ? dmg * 1.15f : dmg, dir, src); }

        protected override void Idle(float dt) { ang = Sin(anim * .7f) * .025f; Swing_(dt); Place(); }
        protected override void IntroUpdate(float dt, float t)
        {
            pose = t < .3f ? "" : t < .5f ? "wind" : t < .75f ? "hit" : ""; awake = Mathf.Clamp01(t - .4f); ang = Sin(t * 9) * .07f * Mathf.Clamp01(1.4f - t * .5f); if (t > .5f && t - dt <= .5f) { Sfx("bell", 1.4f, .7f); glow = 1; Shake(9, .6f); g.cam.Punch(1); var m = Mouth; Hum(m, 620, 1); Hum(m, 420, 1); Hum(m, 240, 1); }
            for (int i = 0; i < 6; i++) { float at = .9f + i * .18f; if (t >= at && t - dt < at) { Strike(chimes[i], 1, 5); Sfx("bell", .5f, 1.5f + i * .12f); } } if (Rnd() < .3f) Grit(Rand(L0, L1)); Swing_(dt); Sound(dt); Place();
        }
        void Grit(float X) => fx.Dust(X, Max(arena.y + 4, groundY - 420), 1, look.dust, 40, 1.57f, 1, .3f, 1); static void Strike(Chime c, float lit, float push) { c.lit = Mathf.Max(c.lit, lit); c.swV += push; }
        void Swing_(float dt)
        {   // the clapper lags behind the swing; so do the rafter bells
            float to = -angV * .35f + Sin(anim * 1.7f) * .05f; clapV += (to - clapA) * 40 * dt; clapV *= .92f; clapA = Clamp(clapA + clapV * dt, -.7f, .7f); clapDrop += (clapDropT - clapDrop) * U.Damp(8, dt); glow = Max(0, glow - dt * 1.6f); wallGlow = Max(0, wallGlow - dt * .8f); foreach (var c in chimes) { c.swV += (-c.sw * 30 - c.swV * 2.2f) * dt; c.sw += c.swV * dt; c.lit = Max(0, c.lit - dt * 1.4f); }
        }
        protected override void Think(float dt)
        {
            Swing_(dt); if (!swinging && !loose && !manual) { angV += (-ang * 9 - angV * 3) * dt; ang += angV * dt + Sin(anim * .9f) * .0006f; } Place();
            for (int i = 0; i < timers.Count; i++) { var q = timers[i]; if ((q.t -= dt * speedMul) <= 0) { timers.RemoveAt(i--); q.fn(); } } Sound(dt); for (int i = harps.Count - 1; i >= 0; i--) if ((harps[i].t += dt) > .5f) { foreach (var l in harps[i].l) Drop(l); harps.RemoveAt(i); }
            if (lash != null && lash.live && lash.k > .05f) { var m = Mouth; var e = Vector2.Lerp(m, new Vector2(lash.tx, lash.ty), lash.k); if (lash.sweep) hits.Add(new Box(e.x - 22, e.y - 22, 44, 44)); else { int n = Mathf.CeilToInt((e - m).magnitude / 24); for (int i = 1; i <= n; i++) { var p = Vector2.Lerp(m, e, i / (float)n); float r = i == n ? 22 : 11; hits.Add(new Box(p.x - r, p.y - r, r * 2, r * 2)); } } }
            if (swinging && clapDrop > .6f && lash == null) { var c = Tongue; hits.Add(new Box(c.x - 18, c.y - 18, 36, 36)); } if (phase >= 3 && Rnd() < .25f) { var c = To(Rand(20, 66), Rand(-90, -40)); fx.Spark(c.x, c.y, 1, Palette.Candle, 90, -1.57f, 1, .13f, .7f); } kin.RemoveAll(k => k.dead);
        }
        public override void Step(float dt)
        {
            base.Step(dt); if (mode != "dying") return; Swing_(dt); if (!loose) { fallV += 2200 * dt; len += fallV * dt; ang *= .96f; Place(); if (by >= RestBy) { loose = true; Snapped(); Sfx("slam", 1.4f); Sfx("bell", 1.2f, .55f); Shake(12, .5f); fx.Dust(bx, groundY, 16, look.dust, 300); } } else { rot = Lerp(Wrapped, .42f, U.Damp(3.4f, dt)); by = Min(groundY - Ext(rot), by + 700 * dt); Place(); }
        }
        float fallV;

        // ================================================================= rings of sound
        Ring Add(Vector2 o, float r0, float speed, float[] gaps, float gw, float th, bool echo = false) { var R = new Ring { x = o.x, y = o.y, r = r0, v = speed, gaps = gaps, gw = gw, th = th, echo = echo }; rings.Add(R); return R; }
        /// A harmless shiver of sound: one thin thread, gone in a moment.
        void Hum(Vector2 o, float speed = 520, float life = .55f) => rings.Add(new Ring { hum = true, x = o.x, y = o.y, r = 40, v = speed, th = 7, life = life, max = life });
        /// The next ring, chalked round him before it sounds. The rays run out from its gaps: stand between them.
        void Ghost(Vector2 o, float[] gaps, float gw, float life, bool accent, bool still) => rings.Add(new Ring { ghost = true, x = o.x, y = o.y, r = BW * .66f, gaps = gaps, gw = gw, life = life / speedMul, max = life / speedMul, th = accent ? 15 : 10, follow = !loose && !still });
        void Sound(float dt)
        {
            for (int i = 0; i < rings.Count; i++)
            {
                var R = rings[i]; R.life -= dt; if (R.ghost) { if (R.follow) { var m = RingFrom; R.x = m.x; R.y = m.y; } }
                else
                {
                    R.r += R.v * dt * speedMul; if (R.echo) for (int s = -1; s <= 1; s += 2) { float wx = s < 0 ? L0 : L1; if ((s < 0 ? R.eL : R.eR) || R.r < Abs(wx - R.x)) continue; if (s < 0) R.eL = true; else R.eR = true; var gp = new float[R.gaps.Length]; for (int k = 0; k < gp.Length; k++) gp[k] = PI - R.gaps[k]; var E = Add(new Vector2(2 * wx - R.x, R.y), R.r, R.v, gp, R.gw, R.th); E.life = Min(R.life, 6); wallGlow = 1; Sfx("bell", .4f, 1.25f); fx.Spark(wx, R.y, 12, Palette.Candle, 420, s < 0 ? 0 : PI, 2); }
                    float dx = bead.cx - R.x, dy = bead.cy - R.y; if (!R.hum && mode == "fight" && Abs(Hypot(dx, dy) - R.r) < R.th / 2 + 8) { float a = Atan2(dy, dx); bool safe = false; foreach (var q in R.gaps) if (Abs(AngDiff(a, q)) < R.gw + .02f) safe = true; if (!safe && !bead.dead) bead.Hurt(1, R.x); }
                }
                if (R.life <= 0 || R.r > 3800) { Clear(R); rings.RemoveAt(i--); }
            }
        }
        /// For a ring from the floor: stay down, or be up high when it passes.
        static float[] Low = { .3f, PI - .3f }, High = { -.3f, PI + .3f }; (float[], float) GapSet(bool jump) => jump ? (High, .3f) : (Low, .28f);
        /// For a ring from overhead: a patch of floor beside Bead, and its mirror.
        float[] GapAt(Vector2 o, float X) { float a = Atan2(groundY - 14 - o.y, Clamp(X, L0 + 40, L1 - 40) - o.x); return new[] { a, PI - a }; }
        void Clear(Ring r) { if (r.l != null) foreach (var l in r.l) Drop(l); if (r.ray != null) foreach (var l in r.ray) Drop(l); r.l = r.ray = null; }

        // ================================================================= words
        IEnumerator During(float sec, Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        IEnumerator SlidePivot(float X, float speed) { X = Clamp(X, L0 + BW * .7f, L1 - BW * .7f); for (int i = 0; i < 400 && Abs(px_ - X) > 2; i++) { float s = Mathf.Sign(X - px_) * Min(Abs(X - px_), speed * F); px_ += s; angV -= s * .012f; yield return null; } }
        IEnumerator Ready()
        {   // back to neutral, after an interrupt left him low, tipped or in the air
            pose = ""; wheel = false; facing = DirTo();
            if (loose) { float r0 = Wrapped, b0 = by, b1 = RestBy; if (Abs(r0) > .02f || Abs(b0 - b1) > 2) yield return During(.35f, k => { rot = Lerp(r0, 0, Ease(k)); by = Min(Lerp(b0, b1, Ease(k)), groundY - Ext(rot)); }); rot = 0; by = b1; squash = 0; }
            else { if (Abs(len - restLen) > 3) { float l0 = len; yield return During(.4f, k => len = Lerp(l0, restLen, Ease(k))); } len = restLen; }
        }
        void Toll(float vol = 1, float pitch = 1) { Sfx("bell", vol, pitch); glow = 1; } void Kick(float X, int n, float sp) { fx.Dust(X, groundY, n, look.dust, sp, -1.57f, 2.6f, .7f); fx.Bits(X, groundY, n / 2, Rock, sp * 1.3f, -1.57f, 2.2f, .16f); }
        void Impact(int rubble)
        {
            Sfx("slam", 1.4f); Toll(1.2f, .8f); Shake(11, .5f); g.cam.Kick(0, 7); g.HitStop(.05f); Kick(bx - 60, 12, 380); Kick(bx + 60, 12, 380); Hum(new Vector2(bx, groundY - 40), 700, .5f); Hum(new Vector2(bx, groundY - 40), 460, .5f); for (int i = 0; i < 10; i++) Grit(Rand(L0, L1)); foreach (var c in chimes) c.swV += Rand(-3, 3);
            // the tower sheds stone: one near Bead, the rest well apart
            var xs = new List<float>(); if (rubble > 0) xs.Add(Clamp(bead.cx + Pick(-1, 1) * Rand(40, 110), L0 + 30, L1 - 30)); for (int i = 0; xs.Count < rubble && i < 60; i++) { float X = Rand(L0 + 40, L1 - 40); if (xs.TrueForAll(q => Abs(q - X) > 140) && Abs(X - bx) > BW * .6f) xs.Add(X); } for (int i = 0; i < xs.Count; i++) Rubble(xs[i], .25f + i * .2f);
        }
        float FallTime(float h_) => (-60 + Mathf.Sqrt(3600 + 3000 * h_)) / 1500;
        void Fall(float X, float delay, string art, float r, Color? c, Action<Shot> land)
        {   // the marker stays until it lands
            float y0 = Max(arena.y + 12, groundY - 620); WarnFloor(X - r - 11, r * 2 + 22, delay + FallTime(groundY - r - y0) * speedMul, 22, c); After(delay, () => { if (mode == "fight") Fire(X, y0, 0, 60, new Opt { gravity = 1500, art = art, r = r, life = 3, noScale = true, quiet = true, onDie = land }); });
        }
        void Rubble(float X, float delay) => Fall(X, delay, "shot/carillon_rubble", 14, new Color(.82f, .88f, .95f), p => { fx.Bits(p.cx, p.cy, 8, Rock, 280, -1.57f, 2.2f); fx.Dust(p.cx, p.cy, 5, look.dust, 140); Sfx("rockBreak", .7f); });

        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX();
            if (loose) { yield return new Attack("roll", Roll, 2.4f); yield return new Attack("bound", Bound, 2.2f); yield return new Attack("knell", Knell, 1.8f); yield return new Attack("lash", Lash, d < 520 ? 2.2f : .8f); yield return new Attack("melody", Melody, 1.4f); yield return new Attack("echo", EchoToll, 1.2f); yield break; }
            yield return new Attack("toll", TollMeasure, 2.2f); yield return new Attack("swing", Swing, 2.2f); yield return new Attack("lash", Lash, d < 520 ? 2.6f : .9f); yield return new Attack("drop", BellDrop, 2.2f); yield return new Attack("melody", Melody, 1.8f); yield return new Attack("echo", EchoToll, phase >= 2 ? 1.8f : 0); yield return new Attack("rain", BellRain, phase >= 2 ? 1.3f : 0);
        }

        // ================================================================= hanging
        IEnumerator TollMeasure()
        {   // one, two, ...THREE: the last is held, then struck hard. Each ring's gaps sit somewhere new
            yield return Ready(); FacePlayer(); var beats = phase >= 2 ? new[] { .6f, .5f, .5f, .85f } : new[] { .6f, .55f, .85f }; int side = Pick(-1, 1); bool jump = Rnd() < .5f; Sfx("warn"); tele = .6f;
            for (int i = 0; i < beats.Length; i++)
            {
                bool acc = i == beats.Length - 1; var o = RingFrom; float[] gaps; float gw; if (loose) { (gaps, gw) = GapSet(jump); jump = !jump; } else { gaps = GapAt(o, bead.cx + side * Rand(150, 230)); gw = acc ? .24f : .3f; side = -side; }
                float pre = beats[i], a0 = ang; int lean = DirTo(); pose = acc ? "windup" : "wind"; Ghost(o, gaps, gw, pre, acc, false); tele = pre;
                yield return During(pre, k => { glow = Max(glow, k); jit = acc ? k * 4 : k * 1.5f; if (!loose) ang = a0 + Sin(k * PI) * (acc ? .2f : .09f) * -lean; else squash = Sin(k * PI) * (acc ? .08f : .04f); });
                jit = squash = 0; var m = RingFrom; Add(m, BW * .45f, (acc ? 300 : 235) + phase * 15, gaps, gw, acc ? 26 : 16); Rap(); Toll(1, acc ? .75f : 1); Shake(acc ? 8 : 4, .25f); if (acc) { Sfx("slam"); for (int k = 0; k < 6; k++) Grit(Rand(L0, L1)); } if (!loose) angV += (i % 2 > 0 ? 1 : -1) * (acc ? 1.2f : .5f); 
            }
            yield return .9f;
        }

        IEnumerator Swing()
        {   // the rope pays out and he sweeps the hall a hand's breadth off the floor: the ledges and the air are death, the floor is safe, but his tongue lolls out beneath. Phase 2: the last pass scrapes the floor
            yield return Ready(); pose = "swing"; yield return SlidePivot(L0 + arena.w / 2, 460); float len1 = Max(restLen, groundY - 92 - .57f * BH - py_), lenS = groundY - 4 - .57f * BH - py_, space = Min(px_ - L0, L1 - px_) - 150 - BW * .5f, amp = Clamp(Mathf.Asin(Clamp(space / (len1 + .5f * BH), .2f, .95f)), .35f, .95f); int dir = DirTo(); float from = -dir * amp;
            swinging = true; clapDropT = 1; Sfx("charge"); tele = .9f; Vector2 On(float a) => new Vector2(px_ + Sin(a) * len1, py_ + Cos(a) * len1); arc = new Fx.LineWarning[7]; for (int i = 0; i < 7; i++) { var a = On(Lerp(from, -from, i / 7f)); var b_ = On(Lerp(from, -from, (i + 1) / 7f)); arc[i] = WarnLine(a.x, a.y, b_.x, b_.y, 176, .98f); }
            float a0 = ang, l0 = len; yield return During(.9f, k => { float e = Ease(k); ang = Lerp(a0, from, e); len = Lerp(l0, len1, e); jit = k > .7f ? 3 : 0; }); jit = 0; yield return .1f;
            int halves = phase >= 2 ? 3 : 2, last_ = 0; const float Th = .95f; Apex(true); Sfx("whip");
            yield return During(Th * halves, k =>
            {
                float hk = Min(halves - .0001f, k * halves), prev = ang; int half = (int)hk; float f = hk - half; ang = from * Cos(hk * PI); angV = (ang - prev) * 60; if (half != last_) { last_ = half; bool scrape = phase >= 2 && half == halves - 1; Apex(!scrape); Sfx("whip"); if (scrape) { Warn(px_ - 270, groundY - 80, 540, 80, Th * .5f); Sfx("warn"); } }
                if (phase >= 2 && half == halves - 1) { len = f < .5f ? Lerp(len1, lenS, Ease(Min(1, f / .4f))) : Lerp(lenS, len1, Ease((f - .5f) / .5f)); if (Abs(f - .5f) < .14f) { var lip = To(Rand(-70, 70), .55f * BH); fx.Spark(lip.x, groundY - 4, 3, Palette.Candle, 460, -1.57f, 1.5f); if (Rnd() < .5f) { Kick(lip.x, 3, 260); Shake(4, .1f); } } }
                if (Abs(angV) > 1.2f && Rnd() < .5f) { var q = To(Rand(-90, 90), Rand(-80, 80)); fx.Spark(q.x, q.y, 1, Palette.Moon, 120, angV > 0 ? PI : 0, .3f, .1f, .3f); }
            });
            Apex(false); clapDropT = 0; float a1 = ang, l1 = len; yield return During(.9f, k => { float e = Ease(k); ang = Lerp(a1, 0, e); len = Lerp(l1, restLen, e); }); angV = 0; swinging = false; open = 1; dangling = true; pose = ""; yield return .8f; open = 0; dangling = false; yield return .2f;   // winded, swaying
        }
        void Apex(bool notes)
        {
            Toll(); Shake(3, .2f); var m = Mouth; Hum(m); if (!notes) return; int n = phase >= 2 ? 3 : 2; float to = Atan2(bead.cy - m.y, bead.cx - m.x); for (int i = 0; i < n; i++) { float a = to + (i - (n - 1) / 2f) * .32f; Fire(m.x, m.y, Cos(a) * 250, Sin(a) * 250, new Opt { art = "shot/carillon_note", r = 10, life = 4, parry = true }); }
        }

        IEnumerator Lash()
        {   // aimed lash (sidestep the line), then the tongue drags low across the floor (jump it); from phase 2 a held slam that sticks in the floor
            yield return Ready(); FacePlayer(); Vector2 Reach(float tx, float ty, float extra) { var m = Mouth; var v = new Vector2(tx, ty) - m; float d = Max(1, v.magnitude), R = Min(470, d + extra); return new Vector2(Clamp(m.x + v.x / d * R, L0 + 14, L1 - 14), Min(m.y + v.y / d * R, groundY - 14)); }
            float lean = loose ? -DirTo() * .55f : 0, r0 = rot; void Tip(float k) { if (loose) { rot = Lerp(r0, lean, Ease(Mathf.Clamp01(k))); by = groundY - Ext(rot); Place(); } } var L = lash = new Lash_ { tx = bead.cx, ty = bead.cy }; pose = "aim"; aim = new Vector2(bead.cx, bead.cy); clapDropT = -.8f; var m0 = Mouth; var mk = WarnLine(m0.x, m0.y, L.tx, L.ty, 44, .6f); tele = .6f; Sfx("rustle"); int f = DirTo();
            yield return During(.6f, k => { Tip(k * 2); if (k < .72f) { var t = Reach(bead.cx, bead.cy, 80); L.tx = t.x; L.ty = t.y; aim = t; } mk.a = Mouth; mk.b = new Vector2(L.tx, L.ty); glow = Max(glow, k * .8f); if (!loose) ang = Lerp(ang, -f * .16f, .08f); });
            Sfx("whip", 1.3f); pose = "fling"; clapDropT = 0; if (!loose) angV += f * 1.4f; yield return During(.09f, k => L.k = k); Shake(4, .15f); Sfx("clink"); fx.Spark(L.tx, L.ty, 10, Palette.Candle, 420); yield return .16f; yield return During(.22f, k => L.k = 1 - k);
            int dir = DirTo(); var m1 = Mouth; float xa = Clamp(m1.x - dir * 360, L0 + 30, L1 - 30), xb = Clamp(m1.x + dir * 420, L0 + 30, L1 - 30); L.sweep = true; L.k = 0; L.tx = xa; L.ty = groundY - 24; Warn(Min(xa, xb) - 24, groundY - 50, Abs(xb - xa) + 48, 50, .5f); pose = "aim"; aim = new Vector2(xa, L.ty); tele = .45f; r0 = rot; lean = loose ? dir * .4f : 0; yield return During(.35f, k => { Tip(k); if (!loose) ang = Lerp(ang, dir * .12f, .1f); });
            yield return During(.15f, k => L.k = k); Sfx("whip", 1.2f, .85f); r0 = rot; lean = loose ? -dir * .45f : 0; yield return During(.55f, k => { Tip(k); L.tx = Lerp(xa, xb, Ease(k)); aim = new Vector2(L.tx, L.ty); if (Rnd() < .7f) { fx.Spark(L.tx, groundY - 3, 2, Palette.Candle, 300, -1.57f - dir * .6f, .8f); fx.Dust(L.tx, groundY, 1, look.dust, 120); } }); yield return During(.2f, k => L.k = 1 - k);
            if (phase >= 2)
            {
                L.sweep = false; L.k = 0; Vector2 Aim() { var m = Mouth; float dy = groundY - 20 - m.y, mx = Mathf.Sqrt(Max(0, 470 * 470 - dy * dy)); return new Vector2(Clamp(m.x + Clamp(bead.cx - m.x, -mx, mx), L0 + 20, L1 - 20), groundY - 20); } var t = Aim(); L.tx = t.x; L.ty = t.y; var mm = Mouth; var k2 = WarnLine(mm.x, mm.y, t.x, t.y, 60, .85f); tele = .85f; pose = "windup"; Sfx("charge"); f = DirTo(); r0 = rot; lean = loose ? -f * .55f : 0; clapDropT = -.8f;
                yield return During(.85f, k => { Tip(k * 2); if (k < .55f) { var q = Aim(); L.tx = q.x; L.ty = q.y; } k2.a = Mouth; k2.b = new Vector2(L.tx, L.ty); jit = k > .6f ? 2.5f : 0; glow = Max(glow, k); if (!loose) ang = Lerp(ang, -f * .2f, .06f); });
                jit = 0; clapDropT = 0; pose = "slam"; Sfx("whip", 1.3f); if (!loose) angV += f * 1.6f; yield return During(.08f, k => L.k = k); Sfx("slam", 1.2f); Toll(.8f, .8f); Shake(8); g.cam.Kick(0, 5); Kick(L.tx, 14, 330); fx.Ring(L.tx, groundY - 8, 10, 130, .35f, Palette.Candle); yield return .12f; L.live = false; open = 1; yield return .85f; yield return During(.3f, k => L.k = 1 - k); open = 0;
            }
            lash = null; pose = ""; if (loose) yield return Ready(); yield return .5f;
        }

        IEnumerator BellDrop()
        {
            yield return Ready(); manual = true; Sfx("rustle", 1.3f); float l0 = len; yield return During(1, k => { float s = Clamp(Clamp(bead.cx, L0 + BW * .6f, L1 - BW * .6f) - px_, -460 * F, 460 * F); px_ += s; ang = Clamp(ang * .9f - s * .004f, -.3f, .3f); len = Lerp(l0, restLen - 60, Min(1, k * 2)); shadow = k; });
            float to = groundY - .57f * BH - py_, D = Max(0, to - len), fallT = (-300 + Mathf.Sqrt(90000 + 6400 * D)) / 3200; Warn(px_ - BW * .52f, groundY - 60, BW * 1.04f, 60, .45f + fallT); tele = .45f; pose = "windup"; Sfx("warn"); clapDropT = -.8f; yield return During(.45f, k => { jit = 4; ang *= .85f; shadow = 1; }); jit = ang = 0;
            for (float v = 300; len < to;) { v += 3200 / 60f * speedMul; len = Min(to, len + v / 60 * speedMul); yield return null; } len = to; shadow = 0; clapDropT = 0; pose = "slam"; Impact(phase >= 2 ? 3 : 2);
            open = 1; dangling = true; yield return During(1.35f, k => ang = Sin(k * 30) * .03f * (1 - k)); open = 0; dangling = false; pose = ""; Sfx("rustle"); yield return During(.9f, k => len = Lerp(to, restLen, Ease(k))); manual = false; yield return .35f;   // stuck lip-deep, dazed
        }

        IEnumerator Melody()
        {   // the rafter bells light one by one in a rhythm; a moment later each rings, in the same order and rhythm, straight down
            yield return Ready(); int n = phase >= 2 ? 5 : 4; var beat = Pick(new[] { .42f, .42f, .84f, .42f, .42f }, new[] { .84f, .42f, .42f, .42f, .84f }, new[] { .42f, .84f, .42f, .84f, .42f }); int cur = 0; for (int i = 1; i < 6; i++) if (Abs(chimes[i].x - bead.cx) < Abs(chimes[cur].x - bead.cx)) cur = i;
            var seq = new List<int> { cur }; for (int i = 1; i < n; i++) { var o = new List<int>(); for (int j = 0; j < 6; j++) if (j != cur && !(seq.Count > 1 && j == seq[seq.Count - 2])) o.Add(j); cur = o[UnityEngine.Random.Range(0, o.Count)]; seq.Add(cur); }
            tele = .5f; Sfx("charge"); glow = 1; if (!loose) angV += .9f * DirTo(); yield return .45f; float lead = .55f; for (int i = 0; i < n; i++) lead += beat[i];
            for (int i = 0; i < n; i++) { Cue(seq[i], lead); if (phase >= 2 && i == n - 1) Cue((seq[i] + 3) % 6, lead); Sfx("bell", .7f, 1.3f + seq[i] * .12f); glow = Max(glow, .6f); tele = .3f; if (!loose) angV += (i % 2 > 0 ? 1 : -1) * .35f; else squash = .05f; yield return beat[i] * .5f; squash = 0; yield return beat[i] * .5f; }
            yield return .5f; pose = ""; yield return .25f; open = 1; yield return .5f; open = 0; yield return .3f;
        }
        void Cue(int j, float lead) { var c = chimes[j]; pose = "call"; aim = new Vector2(c.x, c.y); beat_ = 1; Strike(c, 1.3f, 4); Warn(c.x - 62, c.y + 20, 124, groundY - c.y - 20, lead); After(lead, () => Pillar(j)); }
        void Pillar(int j)
        {
            if (mode != "fight") return; var c = chimes[j]; float top = c.y + 20; Zone(c.x - 62, top, 124, groundY - top, .22f); Strike(c, 1.6f, 9); Sfx("bell", .8f, 1.3f + j * .12f); Shake(3, .15f); var p = new Harp { x = c.x, top = top, l = new LineRenderer[7] }; for (int i = 0; i < 7; i++) { p.l[i] = Line("string", i % 3 == 0 ? .3f : .2f, Art.Actor + 7, false); p.l[i].positionCount = 16; } harps.Add(p); fx.Ring(c.x, groundY - 8, 10, 100, .35f, Palette.Candle); fx.Spark(c.x, groundY - 4, 12, Palette.Candle, 380, -1.57f, 1.8f); fx.Dust(c.x, groundY, 6, look.dust, 160);
        }

        IEnumerator EchoToll()
        {   // two big rings that rebound: the echoes roll back in from both walls, their gaps mirrored
            yield return Ready(); FacePlayer(); Sfx("warn"); bool jump = Rnd() < .5f;
            for (int i = 0; i < 2; i++)
            {
                var o = RingFrom; float[] gaps; float gw; if (loose) { (gaps, gw) = GapSet(jump); jump = !jump; } else { gaps = GapAt(o, bead.cx + Pick(-1, 1) * Rand(120, 220)); gw = .3f; } float pre = i > 0 ? .9f : .75f, a0 = ang; tele = pre; Ghost(o, gaps, gw, pre, true, false); pose = "spread"; int s = i > 0 ? 1 : -1; yield return During(pre, k => { glow = Max(glow, k); jit = k * 3; wallGlow = Max(wallGlow, k * .6f); if (!loose) ang = a0 + Sin(k * PI) * .14f * s; else squash = Sin(k * PI) * .07f; });
                jit = squash = 0; Rap(); Add(RingFrom, BW * .45f, 330, gaps, gw, 20, true); Toll(1.2f, .7f); Sfx("slam"); Shake(6); if (!loose) angV += s * .9f;
            }
            yield return 2f; open = 1; yield return .4f; open = 0;
        }

        IEnumerator BellRain()
        {   // his children let go of the rafters, and some of them hatch
            yield return Ready(); pose = "shake"; tele = .5f; Toll(1.2f, 1.2f); if (!loose) angV += 1.4f * DirTo(); Shake(5, .6f); foreach (var c in chimes) Strike(c, .8f, Rand(-6, 6)); yield return .5f; int n = 4 + phase; var xs = new List<float> { Clamp(bead.cx, L0 + 30, L1 - 30) }; for (int i = 0; xs.Count < n && i < 200; i++) { float X = Rand(L0 + 40, L1 - 40); if (xs.TrueForAll(q => Abs(q - X) > 110)) xs.Add(X); }
            foreach (var X in xs) { Fall(X, .7f, "shot/carillon_minibell", 16, null, Hatch); angV += Rand(-.3f, .3f); glow = Max(glow, .5f); yield return .2f; } pose = ""; yield return 1.1f;
        }
        void Hatch(Shot p) { if (mode != "fight") return; Sfx("clink", 1, .8f); fx.Bits(p.cx, p.cy, 7, Brass, 300); fx.Ring(p.cx, p.cy, 4, 50, .3f, Palette.Candle); if (phase >= 2 && kin.Count < 2 && Rnd() < .4f) { var k = new Kin(g, p.cx, groundY); kin.Add(k); g.Add(k); } }

        // ================================================================= cracking
        protected override void OnPhase(int n) => Interrupt(n == 2 ? Peal() : Snap());
        protected override void OnInterrupt() { lash = null; pose = ""; swinging = manual = dangling = noStagger = wheel = false; hittable = mode == "fight"; shadow = jit = squash = clapDropT = open = 0; tele = 0; timers.RemoveAll(t => mode != "fight"); for (int i = rings.Count - 1; i >= 0; i--) if (rings[i].ghost) { Clear(rings[i]); rings.RemoveAt(i); } }
        IEnumerator Peal()
        {   // the darning bursts. He shrieks, and every bell in the hall rings with him
            noStagger = true; yield return Ready(); pose = "windup"; Sfx("bossRoar", 1.3f); tele = 1; yield return During(.6f, k => { jit = 2 + k * 4; glow = Max(glow, k); }); jit = 0; crack = 1; Rap(); Toll(1.4f, .6f); Sfx("slam", 1.3f); Sfx("phase"); Shake(9, .7f); g.SlowMo(.3f, .4f); g.cam.Punch(1); g.hud.Flash(Palette.Candle.A(.35f), .25f); fx.Bits(bx + 48, by, 30, Brass, 520); fx.Fluff(bx + 48, by + 10, 14, Palette.Cotton, 330); var m = Mouth; Hum(m, 700, .8f); Hum(m, 480, .8f); Hum(m, 280, .8f);
            for (int i = 0; i < 6; i++) { var c = chimes[i]; After(.1f + i * .08f, () => { Strike(c, 1.3f, 8); Sfx("bell", .4f, 1.4f); }); } angV += 1.4f; yield return .8f; noStagger = false; Chain("echo");
        }
        void Snapped()
        {   // the rope lets go
            crack = Mathf.Max(crack, 2); var top = To(0, -.8f * BH); for (int i = 0; i < 9; i++) { var q = Vector2.Lerp(new Vector2(px_, Max(py_, by - 420)), top, i / 9f); fx.Bits(q.x, q.y, 4, Palette.Wood, 300); fx.Fluff(q.x, q.y, 2, Palette.Cotton, 160); } snapX = px_;
        }
        float snapX;
        IEnumerator Snap()
        {
            noStagger = true; manual = true; hittable = false; pose = "shake"; Sfx("bossRoar", 1.4f, .85f); tele = 1; float a0 = ang; yield return During(1, k => { jit = 2 + k * 6; ang = a0 * (1 - k) + Sin(k * 40) * .05f; glow = 1; if (Rnd() < .5f) fx.Bits(px_ + Rand(-14, 14), by - 150 - Rand(0, 80), 1, Palette.Wood, 160); });
            jit = 0; Sfx("whip", 1.4f, .7f); Sfx("slam"); Shake(12, .6f); g.hud.Flash(Palette.Bone.A(.5f), .25f); loose = true; pose = "fling"; Snapped(); float vr = Rand(.8f, 1.5f) * Pick(-1, 1), v = 0; bx = Clamp(bx, L0 + BW * .6f, L1 - BW * .6f); Warn(bx - BW * .52f, groundY - 60, BW * 1.04f, 60, .4f);
            for (int i = 0; i < 300; i++) { v += 2600 / 60f; by += v / 60; rot += vr / 60; if (by + Ext(rot) >= groundY) break; yield return null; } by = groundY - Ext(rot); pose = "slam"; Impact(3); Zone(bx - BW * .5f, groundY - 60, BW, 60, .12f); fx.Bits(bx + 70, by - 90, 26, Brass, 560); g.SlowMo(.3f, .4f); float r0 = rot;
            yield return During(.7f, k => { rot = Lerp(r0, 0, k) + Sin(k * 14) * .12f * (1 - k); by = groundY - Ext(rot); }); rot = 0; by = RestBy; manual = false; hittable = true; noStagger = false; yield return .6f; Chain("knell");
        }

        // ================================================================= loose
        IEnumerator Roll()
        {   // leans back and goes end over end at Bead, hopping clean over anyone on the ground (so don't jump), and cracks into the wall
            yield return Ready(); int dir = DirTo(); facing = dir; tele = .6f; Sfx("charge"); float back = -dir * .5f, wall = dir > 0 ? L1 : L0; pose = "wheel"; Warn(Min(bx, wall), groundY - 290, Abs(wall - bx), 290, .75f); yield return During(.55f, k => { rot = back * Ease(k); by = groundY - Ext(rot); jit = k > .6f ? 3 : 0; }); yield return .14f; jit = 0; Sfx("whip", 1, .7f); yield return During(.06f, k => { rot = Lerp(back, 0, k); by = groundY - Ext(rot); });
            wheel = true; float sp = 440 * speedMul, v = 0, hop = 0, spin = 0; bool up = false; int beat = 0;
            for (int i = 0; i < 600; i++)
            {
                hop -= 1 / 60f; bx = Clamp(bx + dir * sp / 60, L0 + BH * .5f, L1 - BH * .5f); spin += sp / 60 / 132; rot = dir * spin; float ahead = (bead.cx - bx) * dir; if (!up && hop <= 0 && ahead > 0 && ahead < 220 && bead.cy > groundY - 260) { up = true; v = -1060; hop = .9f; Sfx("leap", 1.3f); Kick(bx, 10, 240); }
                if (up) { v += 2300 / 60f; by += v / 60; if (v > 0 && by + Ext(rot) >= groundY) { up = false; by = groundY - Ext(rot); Sfx("slam"); Toll(.8f, .9f); Shake(6, .25f); Kick(bx, 12, 280); } } else { by = groundY - Ext(rot); int n = (int)((spin + .5f) / (PI / 2)); if (n != beat) { beat = n; Sfx("slam", .7f); Sfx("bell", .5f, .7f + n % 2 * .15f); glow = 1; Shake(4, .12f); Kick(bx + dir * 60, 6, 220); } if (Rnd() < .5f) fx.Dust(bx - dir * 60, groundY, 1, look.dust, 130); }
                if ((dir > 0 ? L1 - bx : bx - L0) < BH * .6f && !up) break; yield return null;
            }
            bx = Clamp(bx, L0 + BH * .6f, L1 - BH * .6f); by = groundY - Ext(rot); pose = "fling"; Impact(3); g.cam.Kick(dir * 9, 0); wallGlow = 1; v = -700; float r0 = Wrapped; for (int i = 0; i < 300; i++) { v += 2300 / 60f; bx -= dir * 260 / 60f; by += v / 60; rot = Lerp(r0, 0, Min(1, i / 40f)); if (i > 20) wheel = false; if (v > 0 && by + Ext(rot) >= groundY) break; yield return null; }
            bx = Clamp(bx, L0 + BW * .6f, L1 - BW * .6f); rot = 0; wheel = false; pose = ""; by = RestBy; Sfx("slam"); Shake(5, .2f); Kick(bx, 10, 260); open = 1; dangling = true; yield return .95f; open = 0; dangling = false; yield return .2f;
        }
        IEnumerator Bound()
        {   // two ringing hops (the chalk says whether to stay down or jump), then a high one that hangs, tracking, and comes down hard
            yield return Ready(); bool jump = Rnd() < .5f; float gy = RestBy;
            for (int i = 0; i < 3; i++)
            {
                FacePlayer(); pose = "wind"; tele = .45f; yield return During(i == 0 ? .5f : .38f, k => squash = Sin(k * PI) * .14f); squash = 0; pose = "leap"; Sfx("leap", 1.2f); Kick(bx, 8, 220); float to = Clamp(bead.cx, L0 + BW * .6f, L1 - BW * .6f), x0 = bx, y0 = by;
                if (i < 2)
                {
                    float spin = (to > x0 ? 1 : -1) * TAU; const float T = .8f; var (gaps, gw) = GapSet(jump); jump = !jump; Warn(to - BW * .48f, groundY - 60, BW * .96f, 60, T); Ghost(new Vector2(to, gy), gaps, gw, T, false, true); yield return During(T, k => { bx = Lerp(x0, to, k); by = Lerp(y0, gy, k) - 1000 * k * (1 - k); rot = spin * Ease(k); });
                    rot = 0; by = gy; pose = "slam"; Sfx("slam"); Toll(); Shake(7); g.cam.Kick(0, 5); Kick(bx, 12, 330); Add(new Vector2(bx, by), BW * .45f, 280, gaps, gw, 18); squash = .1f; yield return During(.3f, k => squash = .1f * (1 - k));
                }
                else
                {
                    yield return During(.5f, k => { by = Lerp(y0, gy - 380, 1 - (1 - k) * (1 - k)); bx = Lerp(x0, to, k); }); var mk = Warn(bx - BW * .5f, groundY - 60, BW, 60, .77f); Sfx("warn"); pose = "windup"; tele = .55f; yield return During(.55f, k => { bx += Clamp(Clamp(bead.cx, L0 + BW * .6f, L1 - BW * .6f) - bx, -7, 7) * (k < .8f ? 1 : 0); mk.box.x = bx - BW * .5f; jit = 2; });
                    jit = 0; float top = by; yield return During(.22f, k => by = Lerp(top, gy, k * k)); by = gy; pose = "slam"; Impact(3); open = 1; dangling = true; yield return During(1.3f, k => squash = -.05f * Sin(k * 20) * (1 - k)); squash = open = 0; dangling = false; pose = "";
                }
            }
            yield return .3f;
        }
        IEnumerator Knell()
        {   // a measure of six: stay down, jump, stay down. The third and sixth are held and shake stone loose. Then he is spent
            yield return Ready(); FacePlayer(); Sfx("charge"); bool jump = Rnd() < .5f; for (int i = 0; i < 6; i++)
            {
                bool acc = i % 3 == 2; var (gaps, gw) = GapSet(jump); jump = !jump; float pre = i == 0 || acc ? .8f : .5f; tele = pre; pose = acc ? "windup" : "wind"; facing = DirTo(); float hx = Clamp(bx + facing * 128, L0 + 40, L1 - 40); if (acc) WarnFloor(hx - 44, 88, pre, 40); int s = acc ? facing : i % 2 * 2 - 1; Ghost(new Vector2(bx, RestBy), gaps, gw, pre, acc, true); yield return During(pre, k => { glow = Max(glow, k); squash = Sin(k * PI) * (acc ? .1f : .05f); rot = Sin(k * PI) * (acc ? .2f : .1f) * s; by = groundY - Ext(rot); jit = acc ? k * 4 : 0; });
                squash = jit = rot = 0; by = RestBy; if (acc) { pose = "smash"; Zone(hx - 40, groundY - 44, 80, 44, .14f); Kick(hx, 12, 320); } else Rap(); Add(new Vector2(bx, by), BW * .45f, acc ? 300 : 250, gaps, gw, acc ? 26 : 16); Toll(1.1f, acc ? .65f : .9f); Shake(acc ? 8 : 4, .25f); if (acc) { Sfx("slam"); Kick(bx, 10, 260); Rubble(Clamp(bead.cx + Rand(-200, 200), L0 + 30, L1 - 30), .1f); }
            }
            yield return .7f; pose = ""; open = 1; dangling = true; yield return 1.5f; open = 0; dangling = false; yield return .3f;
        }

        protected override IEnumerator Staggered()
        {
            stunned = true; pose = ""; Toll(1.3f, .6f); Sfx("bossHit", 1.4f); g.SlowMo(.3f, .35f); Shake(8, .4f); fx.Spark(bx, by, 22, Palette.Candle, 460); fx.Bits(bx, by, 16, Brass, 420); open = 1; dangling = true; clapDropT = 1.4f;
            if (!loose) { angV += Pick(-1, 1) * 1.8f; float l0 = len, l1 = Max(restLen + 40, groundY - 74 - .57f * BH - py_); yield return During(.3f, k => len = Lerp(l0, l1, Ease(k))); } else { float r0 = Wrapped, b0 = by, r1 = .3f * Pick(-1, 1); yield return During(.4f, k => { rot = Lerp(r0, r1, k) + Sin(k * 20) * .1f * (1 - k); by = Min(Lerp(b0, groundY - Ext(rot), k * k), groundY - Ext(rot)); }); }
            yield return cfg.staggerTime; stunned = dangling = false; open = clapDropT = 0; yield return Ready(); yield return .2f;
        }
        protected override void OnDeath() { OnInterrupt(); timers.Clear(); foreach (var r in rings) Clear(r); rings.Clear(); foreach (var k in kin) if (!k.dead) k.Die(0); dangling = true; clapDropT = 1; Sfx("bell", 1.4f, .5f); g.cam.focus = new Vector2(bx, by); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; Sfx("bell", 1, .5f); g.hud.Banner("The Great Bell is still", "He rang every hour, so that she would know where to look."); }

        // ================================================================= the puppet
        string pose = ""; Vector2 aim; float beat_, rapT, hipA, torA, headA, hamA, turnX = 1, bowL = -1, bowR = 1; Vector2 hl = new Vector2(-1.4f, -1.8f), hr = new Vector2(1.4f, -1.8f); readonly LineRenderer rope, tail, chain; readonly SpriteRenderer yoke, shade; readonly Vector3[] rp = new Vector3[8], tp = new Vector3[16], cp = new Vector3[14], pp = new Vector3[90], hp_ = new Vector3[16], kp = new Vector3[6]; readonly List<Vector2> cut = new List<Vector2>(), arcs = new List<Vector2>(); float rotShown, lid = 1, yawn, inked; static Material ringMat, chalkMat, stringMat;
        /// A strip of drawn cord, `W` units from edge to edge of the picture.
        LineRenderer Line(string art, float W, int order, bool lit = true) { string n = "shot/carillon_" + art; var t = Art.Tex(n); t.wrapModeU = TextureWrapMode.Repeat; var l = Art.Thread(g.actors, W, order); l.widthMultiplier = W; l.sharedMaterial = lit ? Art.TexMat(n) : Bright(n, t); l.textureScale = new Vector2(t.height / (float)t.width / W, 1); return l; }
        static readonly Dictionary<string, Material> bright = new Dictionary<string, Material>(); static Material Bright(string n, Texture2D t) { if (bright.TryGetValue(n, out var m) && m && m.mainTexture == t) return m; return bright[n] = new Material(Art.Unlit) { mainTexture = t }; }
        void Order(string n, int o) { var s = rig.Sprite(n); if (s) s.sortingOrder = o; } void Show(string n, bool on) { var s = rig.Sprite(n); if (s) s.enabled = on; }

        /// The parts of a ring still sounding: not in its gaps, not past the walls, the floor or the roof.
        void Arcs(Ring R)
        {
            cut.Clear(); arcs.Clear(); void Cut(float a, float b_) { a = Mathf.Repeat(a, TAU); b_ = Mathf.Repeat(b_, TAU); if (a <= b_) cut.Add(new Vector2(a, b_)); else { cut.Add(new Vector2(a, TAU)); cut.Add(new Vector2(0, b_)); } }
            foreach (var q in R.gaps) Cut(q - R.gw, q + R.gw); float k = (groundY - R.y) / R.r; if (k < 1 && k > -1) { float a = Mathf.Asin(k); Cut(a, PI - a); } k = (R.y - arena.y) / R.r; if (k < 1 && k > -1) { float a = Mathf.Asin(k); Cut(a - PI, -a); } k = (L1 - R.x) / R.r; if (k < 1 && k > -1) { float c = Mathf.Acos(k); Cut(-c, c); } k = (R.x - L0) / R.r; if (k < 1 && k > -1) { float c = Mathf.Acos(k); Cut(PI - c, PI + c); }
            cut.Sort((a, b_) => a.x.CompareTo(b_.x)); float at = 0; foreach (var c in cut) { if (c.x > at) arcs.Add(new Vector2(at, c.x)); at = Mathf.Max(at, c.y); } if (at < TAU) arcs.Add(new Vector2(at, TAU)); if (arcs.Count > 1 && arcs[0].x == 0 && arcs[arcs.Count - 1].y == TAU) { arcs[0] = new Vector2(arcs[arcs.Count - 1].x - TAU, arcs[0].y); arcs.RemoveAt(arcs.Count - 1); }
        }
        void DrawRing(Ring R)
        {
            Arcs(R); float k = R.ghost ? 1 - R.life / R.max : 1; if (R.l == null) { R.l = new LineRenderer[R.ghost ? 3 : 6]; for (int i = 0; i < R.l.Length; i++) { R.l[i] = Line(R.ghost ? "chalk" : R.hum ? "string" : "ring", R.ghost ? R.th / 32 * 1.5f : R.th / 32 * 1.45f, R.ghost ? Art.Actor + 7 : Art.Actor, false); R.l[i].numCapVertices = 0; } }
            for (int i = 0; i < R.l.Length; i++) { var l = R.l[i]; bool on = i < arcs.Count && (arcs[i].y - arcs[i].x) * R.r > 5; l.enabled = on; if (!on) continue; var a = arcs[i]; int n = pp.Length; l.positionCount = n; for (int j = 0; j < n; j++) { float t = Lerp(a.x, a.y, j / (n - 1f)), r = R.r + (R.ghost ? 0 : Sin(t * 9 + age * 30) * Min(1.6f, R.r * .01f)); pp[j] = U.W(R.x + Cos(t) * r, R.y + Sin(t) * r); } l.SetPositions(pp); l.startColor = l.endColor = R.ghost ? Chalky.A(.35f + .65f * k) : R.hum ? Color.white.A(.75f * R.life / R.max) : Color.white; }
            if (!R.ghost) return; if (R.ray == null) { R.ray = new LineRenderer[R.gaps.Length * 2]; for (int i = 0; i < R.ray.Length; i++) { R.ray[i] = Line("chalk", .34f, Art.Actor + 7, false); R.ray[i].positionCount = 2; } }
            for (int i = 0; i < R.ray.Length; i++) { float a = R.gaps[i / 2] + (i % 2 * 2 - 1) * R.gw, c = Cos(a), s = Sin(a), D = 1400; if (s > .001f) D = Min(D, (groundY - R.y) / s); if (c > .001f) D = Min(D, (L1 - R.x) / c); else if (c < -.001f) D = Min(D, (L0 - R.x) / c); float r1 = Lerp(R.r, Max(R.r, D), Ease(Min(1, k * 2.4f))); R.ray[i].SetPosition(0, U.W(R.x + c * R.r, R.y + s * R.r)); R.ray[i].SetPosition(1, U.W(R.x + c * r1, R.y + s * r1)); R.ray[i].startColor = Color.white.A(.35f + .6f * k); R.ray[i].endColor = Color.white.A(.2f + .55f * k); }
        }

        // ---- joints. Every part keeps its own place in the drawing; Bone() hangs it from another one
        readonly Dictionary<string, Vector3> rest = new Dictionary<string, Vector3>(); readonly Dictionary<string, (Vector3 p, float a)> at = new Dictionary<string, (Vector3, float)>(); int top_;
        static readonly string[] Skirt = { "maw", "maw.glow", "inner", "skirt", "skirt2", "crack.glow", "ruin.glow" }, All = { "arch", "arch2", "jingl", "jingr", "upr", "forer", "grip", "palm", "maw", "maw.glow", "clap.glow", "clap", "inner", "skirt", "skirt2", "crack.glow", "ruin.glow", "torso", "sash", "head", "eyes.glow", "upl", "forel", "hammer", "capl", "capr" };
        void Bones() { for (int i = 0; i < All.Length; i++) { rest[All[i]] = rig[All[i]].localPosition; Order(All[i], i * 2); } rest["hip"] = new Vector3(0, .49f); top_ = All.Length * 2; }
        void Bone(string n, string on, float a) { var P = at[on]; var q = P.p + Quaternion.Euler(0, 0, P.a) * (rest[n] - rest[on]); a += P.a; at[n] = (q, a); var t = rig[n]; if (!t) return; t.localPosition = q; t.localRotation = Quaternion.Euler(0, 0, a); }
        static float Down(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
        /// Shoulder and elbow bend so that the wrist comes to `to` (in his own units); `bow` says which way the elbow points.
        void Arm(string up, string fore, string hand, Vector2 to, int side, ref float bow, float wrist, float dt)
        {
            const float A = 2, C = 2.2f; Bone(up, "torso", 0); Vector2 s = at[up].p, v = to - s; bow += ((v.y > 1.2f ? -side : side) - bow) * U.Damp(12, dt); float d = Mathf.Clamp(v.magnitude, .5f, A + C - .02f), k = Mathf.Acos(Mathf.Clamp((A * A + d * d - C * C) / (2 * A * d), -1, 1)) * Mathf.Rad2Deg, a = Down(v) + bow * k; var P = at["torso"]; Bone(up, "torso", a - P.a); Vector2 e = s + (Vector2)(Quaternion.Euler(0, 0, a) * Vector3.down * A); float f = Down(s + v.normalized * d - e); Bone(fore, up, f - a); Bone(hand, fore, wrist);
        }
        void Rap() { pose = "hit"; rapT = .24f; var q = rig != null ? Sim(rig["skirt"].TransformPoint(-1.9f, -2.6f, 0)) : Mouth; fx.Spark(q.x, q.y, 9, Palette.Candle, 420); }

        protected override void Draw(float dt)
        {
            if (rig == null) return; void E(ref float v, float to, float rate) => v += (to - v) * U.Damp(rate, dt); rotShown = Mathf.LerpAngle(rotShown, -rot * Mathf.Rad2Deg, U.Damp(46, dt)); turnX = Mathf.MoveTowards(turnX, -facing, dt * 9); float flat = Mathf.Abs(turnX) < .25f ? .25f * (turnX < 0 ? -1 : 1) : turnX;
            var root = rig.root; root.localPosition = new Vector3(U.Rand(-jit, jit) / 64, h / 64 - squash * 3.7f + U.Rand(-jit, jit) / 64, 0); root.localRotation = Quaternion.Euler(0, 0, rotShown); root.localScale = new Vector3((1 + squash * .6f) * flat, 1 - squash, 1);
            bool asleep = mode == "dormant", dying = mode == "dying", dazed = stunned || dangling || dying; if (rapT > 0 && (rapT -= dt) <= 0 && pose == "hit") pose = ""; beat_ = Max(0, beat_ - dt * 3.4f); string P = asleep || dazed && pose != "slam" ? "limp" : pose;
            // what his arms want: L the hammer hand, R the rope hand. Then lean of the bodice, bow of the head, cock of the hammer
            float br = Sin(age * 1.5f), lag = Mathf.Clamp(angV, -2.4f, 2.4f) * -Mathf.Sign(flat), lean = br * 1.2f, bow = 12, ham = 8, quick = 9; bool grip = !loose; Vector2 L = loose ? new Vector2(-2.5f, -.95f + br * .05f) : new Vector2(-1.95f + lag * .3f, -1.35f + br * .08f), R = loose ? new Vector2(2.1f, -.7f + br * .1f) : new Vector2(.42f, 5.62f);
            switch (P)
            {
                case "limp": lean = loose || dying ? 24 : 7; bow = 27; L = new Vector2(-1.5f + lag * .5f, -1.9f); R = new Vector2(loose ? .5f : 1.3f + lag * .5f, -1.8f); grip = false; ham = 0; quick = 5; if (loose || dying) L.x -= .9f; if (dying) { lean = 44; bow = 46; L = new Vector2(-3.1f, -2.3f); R = new Vector2(-1.2f, -1.6f); quick = 2.6f; } break;
                case "wind": lean = -6; bow = 4; L = new Vector2(-3.9f, 2.3f); ham = -38; if (loose) R = new Vector2(3.2f, .6f); break;
                case "windup": lean = -10; bow = -8; L = new Vector2(-2.3f, 5.3f); R = loose ? new Vector2(3, 4.6f) : R; ham = -50; break;
                case "hit": lean = 9; bow = 20; L = new Vector2(-2.95f, -1.55f); R = loose ? new Vector2(2.6f, 1.2f) : R; ham = 62; quick = 34; break;
                case "slam": lean = 16; bow = 22; L = new Vector2(-2.9f, -1.7f); R = new Vector2(2.7f, -1.5f); grip = false; ham = 12; quick = 30; break;
                case "smash": lean = 36; bow = 6; L = new Vector2(-3.75f, -2.62f); R = new Vector2(2.7f, 2.6f); ham = 8; quick = 34; break;
                case "spread": lean = -4; bow = -8; L = new Vector2(-4.6f, 3.2f); R = new Vector2(4.6f, 3.2f); grip = false; ham = -30; break;
                case "swing": bow = 8; L = new Vector2(-2.6f + lag * .8f, .2f - Mathf.Abs(lag) * .2f); ham = lag * 10; break;
                case "fling": lean = -12; bow = -4; L = new Vector2(-3.5f, 3.9f); R = new Vector2(3.3f, 3.6f); ham = -20; grip = false; quick = 24; break;
                case "leap": lean = -6; bow = 0; L = new Vector2(-2.6f, 5.2f); R = new Vector2(2.8f, 5); ham = -14; quick = 14; break;
                case "wheel": lean = 0; bow = 4; L = new Vector2(-4.6f, 2.1f); R = new Vector2(4.7f, 2.1f); ham = 0; quick = 16; break;
                case "shake": lean = Sin(age * 22) * 2; bow = -6; R.y += Sin(age * 22) * .35f; L = new Vector2(-3.4f, 3.4f + Sin(age * 22) * .3f); ham = -30; quick = 20; break;
                case "aim": case "call": { var to = root.InverseTransformPoint(U.W(aim.x, aim.y)); var s = at.TryGetValue("upl", out var q) ? (Vector2)q.p : new Vector2(-1, 2.1f); if (P == "call" && to.x > .4f) { grip = false; var o = at.TryGetValue("upr", out var q2) ? (Vector2)q2.p : new Vector2(1, 2.1f); R = o + ((Vector2)to - o).normalized * (3.4f + beat_ * .7f); quick = 13; bow = -6; break; } var v = ((Vector2)to - s).normalized; if (v.x > -.15f && P == "aim") v = new Vector2(-.15f, v.y).normalized; L = s + v * (P == "call" ? 3.5f + beat_ * .6f : 4.1f); ham = P == "call" ? -beat_ * 24 : 0; lean = Mathf.Clamp(-v.x * 7, -7, 7); bow = v.y > 0 ? -16 : 12; quick = 13; break; }
            }
            if (tele > 0 && P != "limp") bow += Sin(age * 40) * .7f; hl = Vector2.Lerp(hl, L, U.Damp(quick, dt)); hr = Vector2.Lerp(hr, R, U.Damp(quick, dt)); E(ref hamA, ham, quick * 1.2f); E(ref torA, lean, quick * .8f); E(ref headA, bow + Mathf.Clamp((bead.cy - by) / 60, -5, 5) - torA * .5f, 8); E(ref hipA, loose ? 0 : lag * 4.5f, 6);
            at["hip"] = (rest["hip"], hipA); foreach (var n in Skirt) Bone(n, "hip", 0); at["hip"] = (rest["hip"], 0); Bone("torso", "hip", torA); foreach (var n in new[] { "arch", "arch2", "capl", "capr" }) Bone(n, "torso", 0); Bone("sash", "torso", -torA + hipA * 1.6f + Sin(age * 1.9f) * 2); Bone("head", "torso", headA); Bone("eyes.glow", "head", 0);
            Arm("upl", "forel", "hammer", hl, -1, ref bowL, hamA, dt); bool held = grip && Mathf.Abs(hr.y - 5.6f) < 1.2f; Arm("upr", "forer", held ? "grip" : "palm", hr, 1, ref bowR, held ? -at["forer"].a * .75f : 6, dt); Show("grip", held); Show("palm", !held); float jl = Mathf.Clamp(clapA * 60, -50, 50) - rotShown * Mathf.Sign(flat); Bone("jingl", "arch", 0); Bone("jingr", "arch", 0); foreach (var n in new[] { "jingl", "jingr" }) rig[n].localRotation = Quaternion.Euler(0, 0, jl + Sin(age * 2.3f + (n == "jingl" ? 0 : 1)) * 5);
            // his mouth is the hem: it burns when he rings, as far open as the floor lets it be
            float lip = U.W(0, groundY).y, under = Mathf.Abs(Mathf.DeltaAngle(rotShown, 0)) > 28 ? 1 : Mathf.Clamp01((root.TransformPoint(0, -3.42f, 0).y - lip) / .42f); E(ref yawn, asleep ? .55f : .8f + glow * .25f, 14); float maw = Min(yawn, under) + .04f; rig["maw"].localScale = new Vector3(1, maw, 1); rig["maw.glow"].localScale = new Vector3(1, maw * 1.1f, 1); rig.Sprite("maw.glow").color = Color.white.A(asleep ? .15f : .35f + glow * .65f);
            // eyes: two lit ovals that narrow, widen and gutter out
            E(ref lid, asleep ? 1 : mode == "intro" ? 1 - awake : dazed ? .72f : 0, 11); float blink = age % 4.3f < .1f && tele <= 0 ? .85f : 0; rig["eyes.glow"].localScale = new Vector3(1 + (tele > 0 ? .12f : 0), Mathf.Max(.03f, 1 - Mathf.Max(lid, blink)) * (tele > 0 ? 1.15f : 1), 1); rig.Sprite("eyes.glow").color = Color.white.A(asleep ? 0 : dying ? Mathf.Clamp01(1 - dieT * .6f) : 1);
            bool ruin = crack > 1; Show("skirt", !ruin); Show("skirt2", ruin); Show("inner", ruin); Show("arch", !ruin); Show("arch2", ruin); Show("crack.glow", crack > 0); Show("ruin.glow", ruin); if (crack > 0) { float p = .9f + .1f * Sin(age * 5) + glow * .25f; rig.Sprite("crack.glow").color = rig.Sprite("ruin.glow").color = new Color(p, p, p, 1); }
            Tongue_(dt); Rigging(dt); foreach (var R_ in rings) DrawRing(R_); foreach (var p in harps) for (int i = 0; i < 7; i++) { var l = p.l[i]; float f = Mathf.Clamp01(1 - p.t / .5f), X = p.x + (i - 3) * 17.5f, A = 9 * f; for (int j = 0; j < 16; j++) { float t = j / 15f; hp_[j] = U.W(X + Sin(t * PI * 3) * Sin(age * 70 + i) * A, Lerp(p.top - 6, groundY, t)); } l.SetPositions(hp_); l.startColor = l.endColor = Color.white.A(Mathf.Clamp01(f * 1.8f)); }
        }
        void Tongue_(float dt)
        {
            var root = rig.root; var c = rig["clap"]; Vector3 from, tip; bool front = false;
            if (lash != null && lash.k > .02f) { from = rig["skirt"].TransformPoint(0, -3.3f, 0); tip = Vector3.Lerp(from, U.W(lash.tx, lash.ty), lash.k); front = tip.y > from.y + .2f || loose; }
            else { from = root.TransformPoint(0, .3f, 0); float L = (.68f * BH + clapDrop * 26) / 32; var a = root.rotation * new Vector3(Sin(clapA) * L, -Cos(clapA) * L, 0); tip = from + a; float lo = U.W(0, groundY).y + .75f; if (tip.y < lo) tip.y = lo; }
            var d = (tip - from).normalized; c.position = tip - d * .79f; c.localRotation = Quaternion.Euler(0, 0, Down(root.InverseTransformVector(d))); int o = front ? top_ + 2 : 21; chain.sortingOrder = o; Order("clap", o + 1); Order("clap.glow", o - 1); rig["clap.glow"].position = tip; float lit = mode == "dormant" ? .25f : .55f + glow * .45f; rig.Sprite("clap.glow").color = Color.white.A(lit); var end = c.position; float slack = lash != null && lash.sweep ? .5f : 0;
            for (int i = 0; i < cp.Length; i++) { float t = i / (cp.Length - 1f); cp[i] = Vector3.Lerp(from, end, t) + Vector3.down * Sin(t * PI) * slack * (lash != null ? lash.k : 0) + (lash != null && lash.k < 1 ? Vector3.up * Sin(t * 12 + age * 50) * .12f * Sin(t * PI) : Vector3.zero); } chain.SetPositions(cp);
        }
        void Rigging(float dt)
        {
            var yk = rig["arch"]; var top = yk.TransformPoint(0, 3.68f, 0); var hook = U.W(loose ? snapX : px_, py_); yoke.transform.position = hook + Vector3.up * .3f; int n = rp.Length; rope.positionCount = n; if (loose) { for (int i = 0; i < n; i++) { float t = i / (n - 1f); rp[i] = hook + new Vector3(Sin(age * 1.3f) * .4f * t * t, -4.4f * t, 0); } } else for (int i = 0; i < n; i++) { float t = i / (n - 1f); rp[i] = Vector3.Lerp(hook, top, t) + Vector3.right * Sin(t * PI) * Mathf.Clamp(angV, -2, 2) * -.12f; } rope.SetPositions(rp);
            tail.enabled = loose; if (loose) { for (int i = 0; i < tp.Length; i++) { float t = i / (tp.Length - 1f); var to = yk.TransformPoint(1.5f * Sin(t * 1.9f), 3.68f + .75f * Sin(t * 3.1f) - 1.5f * t * t, 0) + new Vector3(Sin(age * 2 - t * 3) * .12f * t, 0, 0); tp[i] = i == 0 || inked < 1 ? to : Vector3.Lerp(tp[i], to, U.Damp(Lerp(38, 9, t), dt)); } inked = 1; tail.SetPositions(tp); }
            float up = Mathf.Max(0, groundY - by - Ext(rot)), near = 1 / (1 + up / 170); shade.transform.position = U.W(bx, groundY - 2); shade.transform.localScale = new Vector3(3.2f * (.55f + .45f * near), .3f + .2f * near, 1); shade.color = new Color(.03f, .02f, .08f, .4f + .45f * near + shadow * .15f);
            foreach (var c in chimes) { var at = U.W(c.x + Sin(c.sw) * 8, c.y - 34); c.pic.transform.position = at; c.pic.transform.rotation = Quaternion.Euler(0, 0, c.sw * 34); c.halo.transform.position = at + Vector3.down * .7f; float k = Mathf.Clamp01(c.lit); c.halo.color = Color.white.A(k); c.halo.transform.localScale = Vector3.one * (.7f + k * .5f); var o = U.W(c.x, arena.y); for (int i = 0; i < 6; i++) kp[i] = Vector3.Lerp(o, at, i / 5f); c.cord.SetPositions(kp); }
        }

        /// A chip of the Great Bell that learned to hop.
        class Kin : Mob
        {
            readonly Rig rig; readonly Transform squash; float t, flash, sq = 1, sqV, life = 24;
            public Kin(Game g, float X, float floor) : base(g, X - 15, floor - 33, 30, 32, "bellkin") { hp = maxHp = 34; squash = Kit.Node("squash", tr); rig = new Rig(squash, "boss/carillon_kin", Art.Actor + 3); facing = bead.cx < cx ? -1 : 1; vy = -320; vx = facing * 60; }
            public override void Step(float dt) { t += dt; flash -= dt; if ((life -= dt) < 0) { Die(0); return; } bool was = grounded; if (grounded) { vx *= .7f; rig.tele = t > .72f ? .1f : 0; if (t > 1.05f) { t = 0; facing = bead.cx < cx ? -1 : 1; vx = facing * 160 * Rand(.7f, 1.2f); vy = -560 * Rand(.85f, 1.1f); grounded = false; sqV += 7; g.snd.Play("clink", .4f, 1.4f); } } Physics(dt); if (grounded && !was) { sqV -= 6; t = 0; } }
            public override bool OnBonk(float dmg, int dir) { Hurt(dmg, dir, "bonk"); return true; }
            public override void Hurt(float dmg, int dir, string src) { if (dead) return; hp -= dmg; flash = .1f; g.snd.Play("hit"); g.snd.Play("bell", .35f, 1.9f); g.fx.Bits(cx, cy, 5, Brass, 280); vx = dir * 240; sqV += 5; if (hp <= 0) Die(dir); }
            public void Die(int dir) { if (dead) return; dead = true; g.snd.Play("enemyDie"); rig.Scatter(g, cx, cy, dir); g.fx.Pop(cx, cy, 80, Palette.Bone); g.fx.Fluff(cx, cy, 7, Palette.Cotton, 220); }
            public override void Render(float a, float dt) { base.Render(a, dt); if (dt > 0) { sqV += ((1 - sq) * 260 - sqV * 14) * Mathf.Min(dt, .03f); sq = Mathf.Clamp(sq + sqV * Mathf.Min(dt, .03f), .6f, 1.5f); } squash.localScale = new Vector3((facing > 0 ? -1 : 1) * (2 - sq), sq, 1); rig.walk = cx * .06f; rig.look = new Vector2(1, 0); rig.Pose(dt); rig.Paint(flash > 0 ? Art.Flash : null); }
        }
    }
}
