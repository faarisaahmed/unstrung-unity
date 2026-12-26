using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// Who Weeps Wax: a widow the size of a hearse, her abdomen a pincushion of candles, her face a doll's.
    /// She hangs on one lit thread and weeps on whoever comes to court her; when it burns through she is grounded for good.
    [BossId("wickwidow")]
    public class Wickwidow : Boss
    {
        static readonly string Brood_ = DB.Minion("{\"id\":\"wickwidow_wickling\",\"name\":\"Wickling\",\"hp\":10,\"dmg\":1,\"size\":[22,32],\"behavior\":\"exploder\",\"params\":{\"speed\":70,\"rush\":190,\"sight\":900,\"fuse\":0.65,\"radius\":50,\"rig\":\"catacombs_wickling\"},\"light\":90,\"weight\":1}");
        static readonly Color Glow_ = new Color(1, .78f, .5f), Wax = new Color(.95f, .87f, .69f), Fire_ = new Color(1, .7f, .35f);
        const float G15 = 1500; bool ceil = true, burnt, kindled, falling, sunk, threadLit, clawFast; int perchCount; readonly float hangY, startY; float threadK = 1, shudder, weepT, wake, rot; Vector2? anchor, claw;
        readonly List<Silk> webs = new List<Silk>();
        // the pose: p eases toward t
        class Pose { public float crouch, rear, fang, flare, curl, tuck, open, sink, lunge; } readonly Pose p = new Pose { curl = 1 }, t = new Pose { curl = 1 };

        public Wickwidow(Game g, Marker m) : base(g, m, new BossCfg { id = "wickwidow", music = "boss_wickwidow", w = 210, h = 120, noPhysics = true, stagger = 44, staggerWindow = 2.4f, staggerTime = 1.4f, glints = 140, introTime = 1.9f, staged = true, meet = 6.3f, warn = new Color(1, .81f, .55f) })
        {
            if (dead) return; hangY = Max(arena.y + 80, groundY - 178 - h); startY = hangY - 84; y = startY; Jumped(); trigger = new Box(cx - 380, arena.y, 760, arena.h); glim = Art.Lamp(tr, Glow_, 0, 11.5f, new Vector2(0, 3.2f)); if (rig == null) return; Furnish();
            foreach (var n in new[] { "c0", "c1", "c2", "c3", "c4", "c5", "c6", "bulb", "cracks.glow", "c7", "c8", "c9", "thorax" }) body_.Add(rig[n]); foreach (var n in new[] { "veil", "ruff", "fangb", "fanga", "mask", "eyes.glow", "eye1", "eye2", "brow", "crack", "hole", "crown" }) head_.Add(rig[n]);
            for (int i = 0; i < 8; i++) { string n = (i < 4 ? "near" : "far") + i % 4; legA[i] = rig[n + "a"]; legB[i] = rig[n + "b"]; foot[i] = Want(i); }
            for (int i = 0; i < 13; i++) { var on = i < 10 ? rig["c" + i] : rig["crown"]; var f = Art.Put(on, "boss/wickwidow.flame", on.GetComponent<SpriteRenderer>().sortingOrder, Tip[i], 1, 0, false); flames[i] = f.transform; }
            sweep = new Sweep(g.actors, "shot/wickwidow_sweep", .62f); silk = Art.Thread(g.actors, .3f, Art.Actor); silk.sharedMaterial = Art.TexMat("shot/wickwidow_silk"); silk.textureScale = new Vector2(.26f, 1); silk.positionCount = 10; pool = Art.Put(g.actors, "shot/wickwidow_puddle", Art.Actor + 6); pool.enabled = false;
        }
        UnityEngine.Rendering.Universal.Light2D glim; Sweep sweep; public override void Gone() { sweep?.Kill(); Strip_(); if (silk) Kit.Kill(silk.gameObject); if (pool) Kit.Kill(pool.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float R0 => arena.x + arena.w; float FloorTop => groundY - h; float SF => speedMul / 60; float Side => facing < 0 ? 1 : -1; float Clx(float X, float pad) => Clamp(X, L0 + pad, R0 - pad); float CeilAt(float X) => room.CeilingAbove(X, Min(groundY - 200, arena.y + 170)); static float FallTime(float v, float gr, float D) => (-v + Mathf.Sqrt(v * v + 2 * gr * D)) / gr; static float Ease(float k) => k < .5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;
        // drawing units (she faces left, feet at 0) to where that is now, lean and all
        static readonly Vector2 Hub = new Vector2(0, 2.2f), Neck = new Vector2(-1.9f, 2.3f); float lean, drop; static Vector2 Turn(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Cos(a), s = Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        Vector2 Up(Vector2 q) => Turn(q - Hub, lean) + Hub + new Vector2(-p.lunge * .45f, -drop); Vector2 At(float ux, float uy) { var q = Up(new Vector2(ux, uy)); var d = Turn(new Vector2(q.x * 32 * Side, q.y * 32 - h / 2), feetB); return new Vector2(cx + d.x, y + h / 2 - d.y); } Box Part(float ux, float uy, float W, float H) { var c = At(ux, uy); if (surface is "left" or "right") (W, H) = (H, W); return new Box(c.x - W / 2, c.y - H / 2, W, H); }
        Vector2 Face => At(-2.6f, 2.6f); Vector2 Spinneret => At(Lerp(4.5f, .9f, p.tuck), Lerp(3.1f, 4.6f, p.tuck));
        protected override Box BodyBox() => Part(1.85f, 2.8f, 146, 116);
        public override IEnumerable<Box> HurtBoxes() { if (sunk || dead) yield break; if (legsOnly) { for (int i = 0; i < 8; i++) if (stab[i] is Vector2 v && v.y >= groundY - 1) yield return new Box(v.x - 17, groundY - 130, 34, 130); yield break; } yield return BodyBox(); yield return Part(-2.4f, 2.65f, 108, 98); }
        public override IEnumerable<Box> HitBoxes() { if (dead) yield break; if (!sunk && !stunned && !legsOnly && !inShow && veil > .7f && t.open < .5f) { yield return Part(1.8f, 2.8f, 115, 90); yield return Part(-2.4f, 2.6f, 82, 62); } foreach (var q in hits) yield return q; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(12, dt); void E(ref float v, float to) => v += (to - v) * k; E(ref p.crouch, t.crouch); E(ref p.rear, t.rear); E(ref p.fang, t.fang); E(ref p.flare, t.flare); E(ref p.curl, t.curl); E(ref p.tuck, t.tuck); E(ref p.open, t.open); E(ref p.sink, t.sink); E(ref p.lunge, t.lunge); shudder -= dt;
            Parlour(dt); float hang = p.curl * (1 - p.tuck); lean = -p.rear * 11 + p.crouch * 3 + p.open * 4 + hang * (13 + Sin(age * 1.3f) * 1.8f); drop = p.crouch * .22f + p.open * .16f - p.rear * .2f + Sin(age * 2.2f) * .035f + (mode == "dying" ? p.tuck * 1.9f : 0);
            if (mode is not ("fight" or "intro") || sunk || veil < .5f) return;
            if ((weepT -= dt) <= 0) { weepT = phase >= 3 ? .16f : .42f; var e = Face; fx.Fluff(e.x + Rand(-22, 22), e.y + 12, 1, Wax, 30, 1.57f, .5f, .13f, 1); }
            if (phase >= 3 && Rnd() < .35f) { var e = At(Rand(-.2f, 3.8f), Rand(4.5f, 6)); fx.Spark(e.x, e.y, 1, Fire_, 70, -1.57f, 1, .12f, .8f); } if (threadLit && threadK > 0 && Rnd() < .7f) { var a = Spinneret; fx.Spark(a.x, Lerp(CeilAt(a.x), a.y, Rnd()), 1, Fire_, 60, -1.57f, 3, .15f, .5f); }
        }
        protected override void OnInterrupt()
        {
            rot = spin = 0; inShow = legsOnly = false; veil = Max(veil, .4f); veilTo = legVeilTo = 1; veilRate = 5; Unstab(); if (shadeUp && mode == "fight") Shade(.5f); if (!ceil && y < FloorTop && mode == "fight" && !(y > hangY - 6 && y < hangY + 6)) { } falling = threadLit = noStagger = clawFast = false; anchor = claw = null; t.crouch = t.rear = t.fang = t.flare = t.tuck = t.sink = t.open = t.lunge = 0; if (sunk) { sunk = false; y = FloorTop; } hittable = harmful = mode == "fight"; tele = 0; if (ceil) { threadK = 1; t.curl = 1; } else { threadK = 0; t.curl = 0; }
        }
        protected override void OnRecover() => t.open = 0;
        protected override void OnDeath() { OnInterrupt(); feet = 0; surface = "floor"; foreach (var q in wheels) if (!q.cut) q.litTo = 1; Mood("#ffdcb0", .7f, 1); AllTips(0); foreach (var s in webs) s.dead = true; t.open = 1; t.crouch = 1; t.fang = 1; t.tuck = .55f; g.cam.focus = new Vector2(cx, y + 20); g.cam.focusZoom = .72f; }
        protected override void OnFinish() { foreach (var q in wheels) if (q.down) { fx.Fluff(q.tx * 32 + 80, groundY - 60, 18, Wax, 260); fx.Dust(q.tx * 32 + 80, groundY, 14, look.dust, 240); } Strip_(); g.cam.focus = null; g.hud.Banner("The last candle gutters", "There's a table laid for eight in the back. Nobody ever came."); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Kindle() : Candlefall()); }

        protected override IEnumerable<Attack> Attacks()
        {
            bool P2 = phase >= 2, P3 = phase >= 3; float d = DistX(); webs.RemoveAll(s => s.dead); minions.RemoveAll(m => m.dead);
            sinceEight++; bool up = ceil;
            yield return new Attack("round", Round, 2.6f); yield return new Attack("walls", Walls, 2.4f); yield return new Attack("spin", Spin, P2 ? 2.2f : 0); yield return new Attack("eight", Eight, P2 && sinceEight > 7 ? 3.2f : 0);
            yield return new Attack("weep", Weep, up ? 1.5f : 0); yield return new Attack("volley", Volley, up ? 1.7f : 0); yield return new Attack("weave", Weave, webs.Count > 0 || P3 ? 0 : .8f); yield return new Attack("plumb", Plumb, up ? 1.4f + perchCount : 0); yield return new Attack("swing", Swing, up && P2 && !P3 ? 2.2f : 0);
            yield return new Attack("rush", Rush, !up ? d > 200 ? 2 : .8f : 0); yield return new Attack("strikes", Strikes, !up ? d < 280 ? 2 : .2f : 0); yield return new Attack("mortar", Mortar, !up ? 1 : 0); yield return new Attack("brood", Brood, P2 && !P3 && minions.Count < 2 ? .7f : 0); yield return new Attack("climb", Climb, !up && !burnt ? .5f + perchCount * .5f : 0);
            yield return new Attack("sink", Sink, P3 && !up ? 2 : 0); yield return new Attack("pyre", Pyre, P3 && !up ? 1.4f : 0);
yield return new Attack("kindle", Kindle, P2 && !kindled && !falling ? 99 : 0); yield return new Attack("candlefall", Candlefall, P3 && !burnt && !falling ? 99 : 0);
        }

        // ================================================================= wax and silk
        Opt Tear(float r, float gr, bool puddle) => new Opt { gravity = gr, art = "shot/wickwidow_tear", color = "#fff2d6", r = r, life = 3, noScale = true, onDie = puddle ? Puddle : (System.Action<Shot>)null };
        void Puddle(Shot s) { if (s.life <= 0 || mode != "fight") return; for (float yy = s.cy - 14; yy < s.cy + 40; yy += 2) if (room.Blocked(s.cx - 2, yy, 4, 2)) { Pool(s.cx, yy, phase >= 3 ? 1.4f : .9f); return; } }
        void Pool(float X, float Y, float life) { g.Add(new Hot(this, X, Y, 64, 12, life, "pool")); fx.Fluff(X, Y - 4, 5, Wax, 170, -1.57f, 2.2f, .2f, .45f); }
        /// A tear swells on the vault, then falls. The marker lasts until it lands.
        void Weeping(float X, float form = .55f, bool puddle = true) { X = Clx(X, 24); float y0 = CeilAt(X) + 8; Warn(X - 24, groundY - 24, 48, 24, form + FallTime(420, G15, groundY - 10 - y0) * speedMul); g.Add(new Swell(this, X, y0 - 6, form / speedMul, () => { Fire(X, y0, 0, 420, Tear(9, G15, puddle)); Sfx("drop", .7f); })); }
        void Lob(Vector2 from, float X, float T, float gr, float r) { var v = ArcVel(from.x, from.y, X, groundY - 10, T, gr); Fire(from.x, from.y, v.x, v.y, Tear(r, gr, true)); }
        void Web(float x1, float y1, float x2, float y2, bool lit) { var s = new Silk(this, new Vector2(x1, y1), new Vector2(x2, y2), lit, 3 + phase * .4f); webs.Add(s); g.Add(s); WarnLine(x1, y1, x2, y2, 14, Silk.Arm * speedMul); }
        void Splash(float X, int n, float sp) { fx.Fluff(X, groundY - 4, n, Wax, sp, -1.57f, 2.8f, .34f, .7f); fx.Dust(X, groundY, n / 2, look.dust, sp * .7f); }

        // ================================================================= up and down the thread
        IEnumerator ToFloor() { if (surface != "floor") { feet = 0; surface = "floor"; yield return FallDown(0, 2600); } if (!ceil) yield break; Sfx("rustle"); t.curl = .3f; yield return GlideTo(x, FloorTop, .35f, "in"); Landed(); Splash(cx, 12, 220); Sfx("land"); Shake(4, .2f); yield return .2f; }
        void Landed() { y = FloorTop; ceil = false; perchCount = 0; threadK = 0; t.curl = 0; }
        IEnumerator FallDown(float vy0, float grav) { for (float v = vy0; y < FloorTop;) { v += grav / 60; y = Min(FloorTop, y + v / 60); yield return null; } Landed(); }
        IEnumerator Haul(bool fast = false)
        {
            Sfx("rustle"); t.crouch = .8f; t.rear = 0; Sfx("whip", .8f); for (float q = 0; q < .35f; q += 1 / 60f) { threadK = q / .35f; yield return null; } threadK = 1; t.crouch = 0; float y0 = y, T = fast ? .55f : .9f; int dripped = 0;
            for (float q = 0; q < T; q += SF) { float k = Ease(Min(1, q / T)); y = y0 + (hangY - y0) * k; t.curl = k; if (phase >= 2 && !fast && dripped < 2 && q > .3f + dripped * .3f) { dripped++; var a = At(2, 1); Fire(a.x, a.y, Rand(-90, 90), 0, Tear(8, G15, true)); } yield return null; } y = hangY; ceil = true; perchCount = 0; t.curl = 1;
        }
        IEnumerator Climb() { if (burnt || ceil) { yield return .3f; yield break; } tele = .4f; yield return Haul(); yield return .35f; }

        // ================================================================= from the ceiling
        IEnumerator Weep()
        {   // tears march outward from beneath her: stand between the markers
            if (!ceil) { if (burnt) yield break; yield return Haul(); } perchCount++; FacePlayer(); t.flare = 1; t.rear = .7f; shudder = .5f; tele = .5f; Sfx("rustle"); yield return .5f; t.rear = 0; t.open = .3f; const float step = 128; int n = Mathf.CeilToInt(arena.w / step / 2) + 1; float x0 = cx; int away = cx < bead.cx ? -1 : 1; if (away < 0 ? cx < L0 + 320 : cx > R0 - 320) away = -away;
            for (int i = 0; i < n; i++) { for (int s = i == 0 ? 1 : -1; s <= 1; s += 2) { float X = x0 + s * i * step; if (X > L0 + 10 && X < R0 - 10) Weeping(X); } for (float q = 0; q < .11f; q += SF) { x = Clamp(x + away * 330 * SF, L0, R0 - w); yield return null; } }
            if (phase >= 2) { yield return .45f; shudder = .3f; Sfx("rustle"); for (int k = 0; k < 3; k++) { Weeping(bead.cx + bead.m.vx * .25f, .5f, false); yield return .32f; } } t.flare = t.open = 0; yield return .75f;
        }
        IEnumerator Volley()
        {
            if (!ceil) { if (burnt) yield break; yield return Haul(); } perchCount++;
            for (int v = 0; v < (phase >= 2 ? 2 : 1); v++)
            {
                if (v > 0 || Abs(DistX()) > 420) { float X = Clx(bead.cx + (cx < bead.cx ? 1 : -1) * 250 * (v > 0 ? 1 : -1), w / 2 + 40); Sfx("rustle"); yield return GlideTo(X - w / 2, hangY + (v > 0 ? -34 : 10), .5f); } FacePlayer(); float T = v > 0 ? .42f : .6f; t.fang = t.flare = 1; t.rear = .9f; t.lunge = -.35f; tele = shudder = T; Sfx("charge"); yield return null; var f = Face; float a0 = Atan2(bead.cy - f.y, bead.cx - f.x); int n = phase >= 2 ? 5 : 3; var angs = new float[n]; for (int i = 0; i < n; i++) { angs[i] = a0 + (i - (n - 1) / 2f) * .24f + (v > 0 ? .12f : 0); WarnLine(f.x, f.y, f.x + Cos(angs[i]) * 520, f.y + Sin(angs[i]) * 520, 16, T); }
                yield return T; t.lunge = .7f; t.rear = -.3f; foreach (var a in angs) Fire(f.x, f.y, Cos(a) * 300, Sin(a) * 300, new Opt { art = "flame", color = "#ffb45a", r = 9, life = 4 }); Sfx("spit"); fx.Spark(f.x, f.y, 14, Fire_, 420, a0, 1.4f, .2f, .4f); t.fang = .3f; yield return .3f;
            }
            t.fang = t.flare = t.rear = t.lunge = 0; yield return GlideTo(x + (x + w / 2 < bead.cx ? -1 : 1) * Min(120, x + w / 2 < bead.cx ? x - L0 : R0 - w - x), hangY, .8f);
        }
        IEnumerator Weave()
        {   // strands across the bower: Bonk them to cut. From phase 2 they are fuses
            perchCount++; Sfx("rustle"); tele = shudder = .45f; t.rear = 1; yield return .45f; float L = L0, R = R0, G = groundY, W = arena.w; bool lit = phase >= 2; var s = Spinneret; int k = (int)(Rnd() * (lit ? 5 : 3)); if (k == 2 && !ceil) k = 0;
            switch (k)
            {
                case 0: Web(L, G - 150, L + W * .4f, G, lit); Web(R, G - 150, L + W * .6f, G, lit); break; case 1: Web(L, G - 64, R, G - 64, lit); break; case 2: for (int d = -1; d <= 1; d++) Web(s.x, s.y, Clamp(s.x + d * 320, L, R), G, lit); break;
                case 3: Web(L, G - 64, R, G - 64, true); Web(L, G - 210, L + W * .45f, G - 120, false); Web(R, G - 210, L + W * .55f, G - 120, false); break; default: Web(L, G - 30, L + W * .5f, G - 190, true); Web(R, G - 30, L + W * .5f, G - 190, true); break;
            }
            Sfx("whip"); t.rear = -.2f; yield return .6f; t.rear = 0; yield return .35f;
        }
        IEnumerator Plumb()
        {   // slides along above Bead, legs spread, and drops fangs first
            if (!ceil) { if (burnt) yield break; yield return Haul(); } Sfx("rustle"); float G = groundY; const float H = 118; var sh = Warn(cx - H, G - 70, H * 2, 70, 9); t.rear = -.5f; for (float q = 0; q < .8f; q += 1 / 60f) { x += Clamp(Clx(bead.cx, w / 2) - cx, -560 / 60f, 560 / 60f); sh.box.x = cx - H; yield return null; }
            t.fang = 1; t.curl = .75f; t.rear = -1; tele = shudder = .45f; Sfx("warn"); sh.dead = true; Warn(cx - H, G - 70, H * 2, 70, .45f + FallTime(300, 3600, FloorTop - y) * speedMul); yield return .45f; t.rear = -.8f; Sfx("whip"); yield return FallDown(300, 3600);
            t.crouch = 1; t.fang = -.2f; t.rear = 0; Sfx("slam"); Shake(9, .4f); g.cam.Kick(0, 6); g.HitStop(.05f); Zone(cx - H, G - 70, H * 2, 70, .14f); Splash(cx - 60, 14, 330); Splash(cx + 60, 14, 330); fx.Ring(cx, G - 10, 20, 200, .4f, Palette.Candle);
            foreach (int dx in new[] { -220, -130, 130, 220 }) { float X = Clx(cx + dx, 20); Warn(X - 26, G - 16, 52, 16, .6f * speedMul); Lob(new Vector2(cx + dx * .2f, G - 100), X, .6f, G15, 8); } t.open = 1; yield return .9f; t.open = t.crouch = 0; if (phase >= 2 && DistX() < 260) Chain("strikes"); yield return .15f;
        }
        IEnumerator Swing()
        {   // a pendulum on her own thread: it passes just over a Bead who stays down
            if (!ceil) { if (burnt) yield break; yield return Haul(); } perchCount++; float low = groundY - 92; const float th0 = .82f; float half = (low - CeilAt(cx)) * Sin(th0), ax = Clamp(cx, L0 + half + 110, R0 - half - 110); if (L0 + half + 110 > R0 - half - 110) ax = arena.cx; float ay = CeilAt(ax); Vector2 At_(float th) => new Vector2(ax + (low - ay) * Sin(th), ay + (low - ay) * Cos(th));
            int s = bead.cx > ax ? -1 : 1; anchor = new Vector2(ax, ay); t.tuck = 1; t.curl = 0; Sfx("rustle"); var p0 = At_(s * th0); yield return GlideTo(p0.x - w / 2, p0.y - 50, .55f); facing = -s; tele = shudder = .75f; Sfx("charge"); for (int i = 0; i < 10; i++) { var a = At_(s * th0 * (1 - i / 5f)); var b_ = At_(s * th0 * (1 - (i + 1) / 5f)); WarnLine(a.x, a.y + 4, b_.x, b_.y + 4, 84, .75f); }
            for (float q = 0; q < .75f; q += SF) { rot = Lerp(rot, s * th0 * .8f, .12f); yield return null; } int passes = phase >= 3 ? 3 : 2; t.flare = 1;
            for (int n = 0; n < passes; n++) { Sfx("whip"); facing = -s; const float T = .85f; for (float q = 0; q < T; q += SF) { float th = s * th0 * Cos(PI * q / T); var c = At_(th); x = c.x - w / 2; y = c.y - 50; rot = th * .8f; if (Rnd() < .6f) { var a = At(3, 6); fx.Spark(a.x, a.y, 1, Fire_, 50, -1.57f, 3, .16f, .5f); } yield return null; } s = -s; if (n < passes - 1) yield return .08f; }
            anchor = null; t.flare = 0; for (float y0 = y, r0 = rot, q = 0; q < .5f; q += SF) { float k = q / .5f; k = 1 - (1 - k) * (1 - k); y = Lerp(y0, hangY, k); rot = r0 * (1 - k); t.tuck = 1 - k; t.curl = k; yield return null; } y = hangY; rot = 0; t.tuck = 0; t.curl = t.open = 1; yield return .7f; t.open = 0; yield return .15f;
        }

        // ================================================================= her parlour
        /// A candle wheel on its chain; cut down it lies where it fell and can be stood on.
        class Wheel { public float x, y, v, lit, litTo, swing, sv; public int tx; public bool cut, down; public SpriteRenderer r, wreck; public readonly Transform[] fl = new Transform[6]; public Light2D lamp; }
        readonly List<Wheel> wheels = new List<Wheel>(); static readonly Vector2[] Wick = { new Vector2(-1.29f, 2.13f), new Vector2(1.27f, 2.23f), new Vector2(-1.92f, 1.92f), new Vector2(-.97f, 1.76f), new Vector2(.87f, 1.64f), new Vector2(1.92f, 1.87f) };
        const float Tall = 178; float Vault; float veil = 1, veilTo = 1, veilRate = 4, legVeil = 1, legVeilTo = 1, spin, feetB, candleX, hop, dizzy; bool legsOnly, inShow, shadeUp; int legHits, sinceEight = 1; readonly Vector2?[] stab = new Vector2?[8]; readonly float[] stabV = new float[8], tip = new float[8], tipTo = new float[8], flare_ = new float[8]; readonly Transform[] tips = new Transform[8]; readonly SpriteRenderer[] tipWax = new SpriteRenderer[8]; readonly Light2D[] tipLamp = new Light2D[8];
        static readonly float[] Round8 = { -250, -140, 95, 235, -195, -88, 50, 165 }; static readonly int[] LightUp = { 0, 3, 4, 7, 1, 2, 5, 6 };
        void Furnish()
        {
            Vault = 76; candleX = cx - 150; foreach (var (tx, yy) in new[] { (17, 262f), (25, 214f), (35, 250f) })
            {
                var q = new Wheel { x = tx == 25 ? arena.cx : tx * 32 + 80, tx = tx, y = yy, lit = 0 }; q.r = Art.Put(g.actors, "boss/wickwidow.wheel", -16, U.W(q.x, yy), .98f); q.wreck = Art.Put(g.actors, "boss/wickwidow.wreck", -16, U.W(tx * 32 + 80, groundY), 1.05f); q.wreck.enabled = false; for (int i = 0; i < 6; i++) q.fl[i] = Art.Put(q.r.transform, "boss/wickwidow.flame", -15, Wick[i], .4f, 0, false).transform; q.lamp = Art.Lamp(q.r.transform, Glow_, 0, 11, new Vector2(0, 1.2f)); wheels.Add(q);
            }
            for (int i = 0; i < 8; i++) { tips[i] = Art.Put(g.actors, "boss/wickwidow.flame", Art.Actor + 7, default, .5f, 0, false).transform; tipWax[i] = Art.Put(g.actors, "shot/wickwidow_pool", Art.Actor + 6, default, .26f); tipLamp[i] = Art.Lamp(tips[i], Glow_, 0, 4.2f, new Vector2(0, .6f)); }
            veil = veilTo = legVeil = legVeilTo = 0; for (int i = 0; i < 8; i++) stab[i] = new Vector2(candleX, groundY);
        }
        void Strip_() { foreach (var q in wheels) { if (q.r) Kit.Kill(q.r.gameObject); if (q.wreck) Kit.Kill(q.wreck.gameObject); } wheels.Clear(); for (int i = 0; i < 8; i++) { if (tips[i]) Kit.Kill(tips[i].gameObject); if (tipWax[i]) Kit.Kill(tipWax[i].gameObject); tips[i] = null; tipWax[i] = null; } }
        /// The light of each act: her wheels, then one wheel, then only her.
        void Shade(float sec = .8f) { shadeUp = false; if (phase >= 3) Mood("#8478d8", .2f, sec); else if (phase == 2) Mood("#c89a86", .46f, sec); else Mood("#ffdcb0", .92f, sec); foreach (var q in wheels) q.litTo = q.cut || phase >= 3 ? 0 : 1; }
        void Darken(float sec = .4f) { shadeUp = true; Mood("#8478d0", .22f, sec); foreach (var q in wheels) q.litTo = 0; }
        void Parlour(float dt)
        {
            foreach (var q in wheels)
            {
                if (!q.r) continue; q.lit = Mathf.MoveTowards(q.lit, q.litTo, dt * 3); if (q.down) continue; q.sv += (-q.swing * 14 - q.sv * .9f) * dt; q.swing += q.sv * dt;
                if (q.cut) { q.v += 2300 * dt; q.y += q.v * dt; q.swing *= .96f; if (q.y >= groundY - 40) { q.down = true; q.r.enabled = false; q.lamp.intensity = 0; foreach (var f in q.fl) f.gameObject.SetActive(false); q.wreck.enabled = true; float X = q.tx * 32 + 80; Zone(X - 88, groundY - 92, 176, 92, .12f); Carve(q.tx, FloorTy - 3, 5, 1, '='); if (new Box(X - 80, groundY - 100, 160, 26).Hits(bead.m.b)) bead.m.b.y = groundY - 97 - bead.m.b.h; Sfx("slam"); Sfx("clink", 1, .6f); Shake(9, .4f); g.cam.Kick(0, 6); Splash(X, 22, 380); fx.Spark(X, groundY - 60, 22, Fire_, 460, -1.57f, 2.6f, .2f, .6f); fx.Ring(X, groundY - 20, 20, 220, .4f, Palette.Candle); continue; } }
                q.r.transform.position = U.W(q.x, q.y); var top = new Vector3(0, 4.75f, 0) * .98f; q.r.transform.localRotation = Quaternion.Euler(0, 0, q.swing); q.r.transform.position += top - q.r.transform.localRotation * top; float w1 = 1 + Sin(age * 12 + q.x) * .06f; q.lamp.intensity = q.lit * 1.7f * w1; for (int i = 0; i < 6; i++) { float k = Mathf.Clamp01(q.lit * 2.4f - i * .24f) * .46f; q.fl[i].gameObject.SetActive(k > .02f); float m = 1 + Sin(age * 14 + i * 2.3f) * .1f; q.fl[i].localScale = new Vector3(k / m, k * m, 1); q.fl[i].rotation = Quaternion.Euler(0, 0, q.sv * .5f); }
            }
            feetB = Mathf.LerpAngle(feetB, feet, U.Damp(9, dt)); if (surface != "floor" || Abs(Mathf.DeltaAngle(feetB, feet)) > 12) turn = -facing; veil = Mathf.MoveTowards(veil, veilTo, dt * veilRate); legVeil = Mathf.MoveTowards(legVeil, legVeilTo, dt * veilRate); for (int i = 0; i < 8; i++) { tip[i] = Mathf.MoveTowards(tip[i], tipTo[i], dt * 7); flare_[i] = Max(0, flare_[i] - dt * 3); stabV[i] = Max(0, stabV[i] - dt); } dizzy = Mathf.MoveTowards(dizzy, 0, dt); if (glim) glim.intensity = (mode is "dormant" ? 0 : 1.15f) * veil;
        }
        void AllTips(float k) { for (int i = 0; i < 8; i++) tipTo[i] = k; }
        void Unstab() { for (int i = 0; i < 8; i++) stab[i] = null; AllTips(phase >= 3 ? .62f : 0); }
        /// In the dark a little candle stands by itself. Now and then it takes a step.
        protected override void Idle(float dt)
        {
            if (hop == 0 && !shadeUp) { shadeUp = true; Mood("#8d80c8", .2f, .05f); tipTo[0] = 1; } hop += dt; float k = hop % 2.6f, s = Mathf.Clamp01((k - 2.2f) / .4f); int way = (int)(hop / 2.6f) % 4 < 2 ? 1 : -1; if (s > 0) { candleX += way * 34 * dt / .4f; if (k - dt <= 2.2f) Sfx("tick", .5f, .8f); } stab[0] = new Vector2(candleX, groundY - Sin(s * PI) * 16);
        }
        protected override void OnStart()
        {
            FacePlayer(); wake = 0; threadK = 0; t.curl = p.curl = 0; float c = Clx(bead.cx + 20, 270); x = c - w / 2; y = FloorTop - Tall; Mood("#8d80c8", .16f, .3f); if (Met) { veilRate = 5; for (int i = 0; i < 8; i++) { stab[i] = new Vector2(c + Round8[i], groundY); tipTo[i] = 1; } }
        }
        protected override void IntroUpdate(float dt, float at)
        {
            bool On(float T) => at >= T && at - dt < T; float c = cx, G = groundY; void Lift(float up) { for (int i = 0; i < 8; i++) stab[i] = new Vector2(c + Round8[i], G - up); }
            void Cry() { Sfx("screech"); Shake(7, .8f); shudder = .6f; g.cam.Punch(1); var f = Face; fx.Ring(f.x, f.y, 30, 340, .7f, Palette.Candle); wake = 1; Shade(.5f); foreach (var q in wheels) q.sv = Rand(-26, 26); }
            g.cam.focusZoom = .92f; if (at < a_(4.9f)) g.cam.focus = new Vector2(c, G - (at < 3.5f && !Met ? 70 : 150)); float a0, a1; if (Met)
            {
                if (On(.45f)) { legVeilTo = veilTo = 1; Lift(56); Sfx("rustle", 1.2f, .7f); } if (On(.8f)) { Lift(0); Sfx("thrust"); Cry(); t.flare = t.fang = 1; t.rear = .8f; } a0 = 1.25f; a1 = 1.85f; if (at < .8f) wake = Mathf.Clamp01(at / .7f);
            }
            else
            {
                if (at < .7f) { float s = Mathf.Clamp01(at / .5f); stab[0] = new Vector2(candleX, G - Sin(s * PI) * 20); if (On(.02f)) Sfx("tick", .7f, .8f); } if (On(.75f)) { tipTo[0] = 0; tip[0] = 0; Sfx("blip", .5f, .4f); fx.Fluff(candleX, G - 26, 4, new Color(.6f, .55f, .6f), 40, -1.57f, .6f, .14f, .9f); }
                for (int n = 0; n < 8; n++) { float T = 1.35f + new[] { 0, .42f, .78f, 1.08f, 1.32f, 1.5f, 1.63f, 1.73f }[n]; if (On(T)) { int i = LightUp[n]; stab[i] = new Vector2(c + Round8[i], G); tipTo[i] = 1; flare_[i] = 1; stabV[i] = 9; Sfx("tick", .8f, .8f + n * .06f); fx.Spark(c + Round8[i], G - 16, 4, Fire_, 90, -1.57f, 1, .12f, .5f); } }
                if (On(3.55f)) { veilRate = 1.6f; legVeilTo = 1; Sfx("rustle", 1.3f, .55f); Lift(64); } if (On(4.05f)) { Lift(0); Sfx("land", 1.2f, .7f); Shake(5, .25f); for (int i = 0; i < 8; i++) fx.Dust(c + Round8[i], G, 2, look.dust, 90); } if (On(4.15f)) { veilTo = 1; veilRate = 2.4f; } wake = Mathf.Max(wake, Mathf.Clamp01((at - 4.35f) / .3f)); if (at > 4.1f && at < 4.7f) { y = FloorTop - Lerp(Tall, 118, Ease((at - 4.1f) / .6f)); t.rear = -.9f; t.lunge = .6f; }
                if (On(4.85f)) { Reveal(); Cry(); t.flare = t.fang = 1; t.rear = .9f; t.lunge = 0; veilRate = 4; } a0 = 5.55f; a1 = 6.2f;
            }
            if (On(a0)) { g.cam.focus = null; Wide(1.28f); t.flare = t.fang = t.rear = 0; t.curl = 1; Unstab(); Sfx("whip", .8f); from0 = y; } if (at >= a0) { float k = Ease(Mathf.Clamp01((at - a0) / (a1 - a0))); y = Lerp(from0, hangY, k); threadK = k; ceil = true; }
        }
        float a_(float T) => Met ? 1.2f : T; float from0;

        // ================================================================= up the walls and over
        void LookDown() => facing = surface == "ceil" ? bead.cx < cx ? 1 : -1 : surface == "right" ? -1 : surface == "left" ? 1 : bead.cx < cx ? -1 : 1;
        /// From wherever she is to the vault, feet to the stone.
        IEnumerator Aloft(float at, float sp, int way = 0) { if (ceil) { Sfx("whip", .7f); ceil = false; t.curl = 0; surface = "ceil"; feet = 180; for (float q = 0, y0 = y, k0 = threadK; q < .42f; q += SF) { float k = Ease(q / .42f); y = Lerp(y0, Vault, k); threadK = k0 * (1 - k); yield return null; } y = Vault; threadK = 0; } else { Sfx("rustle"); yield return Crawl("ceil", at, sp, Vault, way); } }
        /// Lets herself down on a thread again.
        IEnumerator Unhang() { surface = "floor"; feet = 0; t.curl = 1; Sfx("whip", .7f); for (float q = 0, y0 = y; q < .45f; q += SF) { float k = Ease(q / .45f); y = Lerp(y0, hangY, k); threadK = k; yield return null; } y = hangY; threadK = 1; ceil = true; perchCount = 0; }
        /// Drops on a chalked place from a wall or the vault and is stuck there a moment.
        IEnumerator Pounce(float X, float T, float hop_, float half = 112)
        {
            X = Clx(X, w / 2); float x0 = x, y0 = y, x1 = X - w / 2, S = T / speedMul; feet = 0; surface = "floor"; facing = X < cx ? -1 : 1; t.fang = 1; t.rear = -.5f; Sfx("whip"); for (float q = 1 / 60f; ; q += 1 / 60f) { float k = Min(1, q / S); x = Lerp(x0, x1, k); y = y0 + (FloorTop - y0) * k * k - hop_ * 4 * k * (1 - k); if (k >= 1) break; yield return null; }
            Landed(); t.fang = t.rear = 0; t.crouch = 1; Sfx("slam", .9f); Shake(7, .3f); g.cam.Kick(0, 5); Zone(X - half, groundY - 74, half * 2, 74, .12f); Splash(X - 60, 10, 300); Splash(X + 60, 10, 300); fx.Ring(X, groundY - 10, 20, 190, .35f, Palette.Candle);
        }
        IEnumerator Reel(float T) { t.open = 1; t.crouch = .8f; dizzy = T / speedMul; float x0 = x, S = T / speedMul; for (float q = 0; q < S; q += 1 / 60f) { x = Clamp(x0 + Sin(q * 3.6f) * 13, L0, R0 - w); yield return null; } t.open = t.crouch = 0; }
        IEnumerator Round()
        {   // up a wall and across the vault over Bead, dripping; then down on it
            perchCount++; int d = cx < arena.cx ? 1 : -1; tele = .25f; t.crouch = .7f; shudder = .25f; yield return .22f; t.crouch = 0; float sp = 600 + phase * 70;
            if (ceil) { yield return Aloft(0, 0); d = bead.cx < cx ? -1 : 1; if (d > 0 ? cx > R0 - 420 : cx < L0 + 420) d = -d; } else yield return Aloft(d > 0 ? L0 + 170 : R0 - 170, 980, -d);
            for (int pass = 0; pass < (phase >= 2 ? 2 : 1); pass++) { float end = d > 0 ? R0 - 150 : L0 + 150, next = cx; Sfx("rustle"); while ((end - cx) * d > 0) { facing = -d; x += d * sp * SF; if ((cx - next) * d >= 0) { Weeping(cx, .42f, phase < 3); next += d * 156; } yield return null; } d = -d; yield return .1f; }
            for (float q = 0; q < .5f; q += SF) { float dx = Clx(bead.cx, w / 2) - cx; if (Abs(dx) > 6) facing = dx > 0 ? -1 : 1; x += Clamp(dx, -820 * SF, 820 * SF); yield return null; }
            { float X = Clx(bead.cx, w / 2); tele = shudder = .3f; Sfx("warn"); Warn(X - 112, groundY - 74, 224, 74, .62f); yield return .26f; yield return Pounce(X, .36f, 0); } yield return Reel(1.05f);
        }
        IEnumerator Walls()
        {   // spits from one wall, springs, climbs the other, springs again
            perchCount++; if (ceil) yield return Aloft(0, 0); int hops = phase >= 2 ? 3 : 2; string side = cx < arena.cx ? "left" : "right";
            for (int i = 0; i < hops; i++)
            {
                float at = 215 + 60 * (i % 2); yield return Crawl(side, at, 1050 + phase * 60, Vault); LookDown(); float T = i == 0 ? .5f : .36f; t.flare = t.fang = 1; t.lunge = -.4f; tele = shudder = T; Sfx("charge", .8f); yield return .08f; var f = Face;
                if (i < hops - 1 || phase >= 3) { float a0 = Atan2(bead.cy - f.y, bead.cx - f.x); int n = phase >= 2 ? 4 : 3; var an = new float[n]; for (int j = 0; j < n; j++) { an[j] = a0 + (j - (n - 1) / 2f) * .25f; WarnLine(f.x, f.y, f.x + Cos(an[j]) * 620, f.y + Sin(an[j]) * 620, 14, T); } yield return T; t.lunge = .7f; foreach (var a in an) Fire(f.x, f.y, Cos(a) * 340, Sin(a) * 340, new Opt { art = "flame", color = "#ffb45a", r = 9, life = 4 }); Sfx("spit"); fx.Spark(f.x, f.y, 12, Fire_, 400, a0, 1.3f, .2f, .4f); yield return .16f; }
                t.flare = t.fang = t.lunge = 0; float X = Clx(bead.cx + bead.m.vx * .2f, w / 2), PT = .5f; Warn(X - 112, groundY - 74, 224, 74, .12f + PT); yield return .12f; yield return Pounce(X, PT, 46); if (i < hops - 1) { t.crouch = 0; yield return i == 1 ? .3f : .12f; side = side == "left" ? "right" : "left"; }
            }
            yield return Reel(1.15f);
        }
        IEnumerator Spin()
        {   // whirls on a thread from wall to wall, flinging fire off all ten candles
            perchCount++; if (ceil) yield return Aloft(0, 0); string side = cx < arena.cx ? "left" : "right"; int n = phase >= 3 ? 3 : 2; float at = 322; yield return Crawl(side, at, 1100, Vault); float a0 = Rand(0, TAU);
            for (int i = 0; i < n; i++)
            {
                string to = side == "left" ? "right" : "left"; float next = i % 2 == 0 ? 186 : 322, y1 = groundY - (i % 2 == 0 ? 322 : 186) - h / 2; LookDown(); if (Abs(y - y1) > 4) yield return GlideTo(x, y1, .25f); float x1 = to == "right" ? R0 - h / 2 - w / 2 : L0 + h / 2 - w / 2, T = i == 0 ? .7f : .45f; WarnLine(cx, cy, x1 + w / 2, cy, 104, T); tele = shudder = T; t.tuck = .7f; t.flare = 1; Sfx("charge"); yield return T;
                feet = 0; surface = "floor"; spin = .001f; Sfx("whip"); float G_ = 1.35f, shot = .12f, x0 = x; for (float q = 0; q < G_; q += SF) { spin += SF; x = Lerp(x0, x1, Ease(q / G_)); if ((shot -= SF) <= 0) { shot = .27f; a0 += .42f; for (int k = 0; k < 4; k++) { float a = a0 + k * TAU / 4; Fire(cx + Cos(a) * 60, cy + Sin(a) * 50, Cos(a) * 215, Sin(a) * 215, new Opt { art = "flame", color = "#ffb45a", r = 9, life = 5 }); } Sfx("whip", .35f, 1.3f); } yield return null; }
                x = x1; spin = 0; side = to; surface = to; feet = FeetOn(to); t.tuck = 0; Sfx("land", .7f); Shake(3); yield return .1f;
            }
            t.flare = 0; Sfx("rustle"); yield return .15f; feet = 0; surface = "floor"; yield return FallDown(0, 2600); Sfx("slam", .8f); Shake(6); Splash(cx, 16, 260); yield return Reel(1.5f);
        }

        // ================================================================= the signature: eight candles
        /// Waits, drifting to stay over Bead; feet left too far behind are brought along.
        IEnumerator Loom(float T, float sp = 190) { for (float q = 0; q < T; q += SF) { x += Clamp(Clx(bead.cx + 20, 250) - cx, -sp * SF, sp * SF) + Cos(age * 2.4f) * .8f; for (int i = 0; i < 8; i++) if (stab[i] is Vector2 v && v.y >= groundY - 1 && Abs(v.x - cx) > 330 && stabV[i] <= 0) { stab[i] = new Vector2(Clx(cx + Round8[i], 10), groundY); stabV[i] = .3f; } yield return null; } }
        IEnumerator StandOver()
        {
            noStagger = true; Darken(.35f); Sfx("rustle", 1, .6f); FacePlayer(); if (surface != "floor") yield return Unhang(); ceil = false; t.curl = 0; float x0 = x, y0 = y, x1 = Clx(bead.cx + 20, 250) - w / 2, k0 = threadK; for (int i = 0; i < 8; i++) { stab[i] = new Vector2(Clx(x1 + w / 2 + Round8[i], 10), groundY); tipTo[i] = 1; stabV[i] = .3f; }
            turn = 1; facing = -1; for (float q = 0; q < .6f; q += SF) { float k = Ease(q / .6f); x = Lerp(x0, x1, k); y = Lerp(y0, FloorTop - Tall, k); threadK = k0 * (1 - k); yield return null; } y = FloorTop - Tall; threadK = 0; legsOnly = true; legHits = 0; veilRate = 3; veilTo = .1f; Sfx("land", .8f, .7f); Shake(3);
        }
        /// One foot comes up over X, burns bright, and comes down.
        void Raise(int i, float X, float T) { stab[i] = new Vector2(X, groundY - 128); stabV[i] = .3f; flare_[i] = 1 + T; Warn(X - 24, groundY - 176, 48, 176, T); Sfx("tick", .8f, 1.2f); }
        void Stick(int i) { if (!(stab[i] is Vector2 v)) return; stab[i] = new Vector2(v.x, groundY); stabV[i] = 1.2f; Zone(v.x - 22, groundY - 176, 44, 176, .1f); Sfx("thrust"); Shake(3.5f); fx.Dust(v.x, groundY, 6, look.dust, 170); fx.Spark(v.x, groundY - 8, 6, Fire_, 220, -1.57f, 1.8f, .14f, .4f); }
        IEnumerator Eight()
        {
            sinceEight = 0; perchCount++; yield return StandOver(); int k = 0; var order = new[] { 5, 2, 0, 7, 6, 1, 4, 3 }; int Near(float X) { int b_ = -1; float bd = 1e9f; for (int j = 0; j < 8; j++) { int i = order[(k + j) % 8]; if (stab[i] is Vector2 v && (stabV[i] <= .6f)) { float d = Abs(cx + HipOf(i).x * 32 - X) + j * 14; if (d < bd) { bd = d; b_ = i; } } } k++; return b_ < 0 ? order[k % 8] : b_; } float At1(float off = 0) => Clamp(bead.cx + bead.m.vx * .16f + off, Max(L0 + 14, cx - 330), Min(R0 - 14, cx + 330));
            if (phase < 3)
            {
                yield return Loom(.35f); for (int r = 0; r < 3; r++)
                {   // one, one, wait, two
                    for (int j = 0; j < 2; j++) { int i = Near(bead.cx); Raise(i, At1(), r == 0 && j == 0 ? .72f : .5f); yield return Loom(r == 0 && j == 0 ? .72f : .5f); Stick(i); yield return Loom(.2f); }
                    yield return Loom(.4f); { int a = Near(bead.cx - 60); float X = At1(); Raise(a, X, .52f); stabV[a] = 2; int c = Near(bead.cx + 60); Raise(c, Clamp(X + (bead.cx < cx ? 92 : -92), L0 + 14, R0 - 14), .52f); yield return Loom(.52f); Stick(a); Stick(c); } yield return Loom(.62f);
                }
            }
            else for (int r = 0; r < 2; r++)
            {   // the candles light one after another; the feet come down in the same order
                var off = new List<float> { -225, -135, -45, 45, 135, 225 }; for (int j = 5; j > 0; j--) { int m = (int)(Rnd() * (j + 1)); (off[j], off[m]) = (off[m], off[j]); } float c0 = Clx(bead.cx, 262); for (float q = 0; q < .3f; q += SF) { x += (c0 - cx) * .15f; yield return null; } var legs = new List<int>(); AllTips(.12f); yield return .15f;
                for (int j = 0; j < 6; j++) { int best = -1; float bd = 1e9f; for (int i = 0; i < 8; i++) if (!legs.Contains(i)) { float d = Abs(Round8[i] - off[j]); if (d < bd) { bd = d; best = i; } } legs.Add(best); stab[best] = new Vector2(c0 + off[j], groundY - 128); stabV[best] = .3f; tipTo[best] = 1; flare_[best] = 2.4f; Sfx("tick", 1, .8f + j * .1f); for (float q = 0; q < .25f; q += SF) { x += Cos(age * 2.4f) * .8f; yield return null; } } yield return .3f;
                const float gap = .36f, lead = .5f; int up = 0, dn = 0; for (float q = 0; dn < 6; q += SF) { if (up < 6 && q >= up * gap) { float X = c0 + off[up]; Warn(X - 40, groundY - 176, 80, 176, lead); flare_[legs[up]] = 1.5f; up++; } if (q >= lead + dn * gap) { int i = legs[dn]; Stick(i); Zone(c0 + off[dn] - 38, groundY - 176, 76, 176, .1f); dn++; } x += Cos(age * 2.4f) * .8f; yield return null; } AllTips(1); yield return Loom(.7f);
            }
            yield return Settle();
        }
        IEnumerator Settle()
        {   // and the rest of her comes down
            veilTo = 1; tele = shudder = .6f; Sfx("screech", .8f); float X = cx; Warn(X - 118, groundY - 76, 236, 76, .74f); yield return .55f; legsOnly = false; float y0 = y; for (float q = 0; q < .19f; q += SF) { y = Lerp(y0, FloorTop, q / .19f); yield return null; } Landed(); Unstab(); Sfx("slam"); Shake(8); g.cam.Kick(0, 6); Zone(X - 118, groundY - 76, 236, 76, .12f); Splash(X, 26, 360); Shade(.5f); noStagger = false; yield return Reel(1.2f);
        }
        /// Enough blows on her feet and she sits down hard.
        IEnumerator Buckle() { noStagger = true; stunned = true; veil = Max(veil, .5f); veilTo = 1; legsOnly = false; ceil = false; t.open = 1; t.curl = 0; threadK = 0; Sfx("screech", 1, .8f); Shake(6); g.HitStop(.08f); yield return FallDown(0, 2800); Sfx("slam"); Shake(9); Splash(cx, 26, 360); fx.Ring(cx, groundY - 10, 20, 240, .4f, Palette.Bone); Shade(.4f); t.crouch = 1; yield return Reel(2.1f); stunned = noStagger = false; }
        protected override void OnHurt(float dmg, string src)
        {
            if (!legsOnly) return; int n = -1; for (int i = 0; i < 8; i++) if (stab[i] is Vector2 v && v.y >= groundY - 1 && (n < 0 || Abs(v.x - bead.cx) < Abs(stab[n].Value.x - bead.cx))) n = i; if (n >= 0) { flare_[n] = 1.4f; stabV[n] = .5f; fx.Spark(stab[n].Value.x, groundY - 40, 8, Fire_, 300, -1.57f, 2, .16f, .4f); } shudder = .25f; Sfx("clink", .7f, .8f); if (++legHits >= 5 && hp > 0) { legHits = 0; Interrupt(Buckle()); }
        }

        // ================================================================= on the floor
        IEnumerator Rush()
        {
            yield return ToFloor(); perchCount++; FacePlayer(); int f = facing; float tx = Clx(bead.cx - f * 95, w / 2), dist = Abs(tx - cx), G = groundY; if ((tx - cx) * f < 0) dist = 0; t.crouch = 1; t.fang = 1; t.lunge = -1.3f; t.rear = -.4f; tele = .5f; Sfx("charge"); float x0 = cx, x1 = cx + f * (dist + 150); Warn(Min(x0, x1), G - 76, Abs(x1 - x0), 76, .5f); yield return .5f;
            Sfx("dash"); t.lunge = .5f; t.rear = 0; float T = Max(.2f, dist / 980), sx_ = x, dropT = 0; for (float q = 0; q < T; q += SF) { float k = 1 - (1 - q / T) * (1 - q / T); x = Clamp(sx_ + f * dist * k, L0, R0 - w); hits.Add(new Box(f > 0 ? cx + 60 : cx - 120, G - 70, 60, 64)); fx.Dust(cx - f * 90, G, 1, look.dust, 120); if (phase >= 3 && (dropT -= 1 / 60f) <= 0) { dropT = .1f; Pool(cx - f * 60, G, 1.1f); } yield return null; }
            t.fang = -.3f; t.lunge = 1.5f; Sfx("slash"); Zone(f > 0 ? cx + 60 : cx - 150, G - 74, 90, 74, .12f); fx.Spark(cx + f * 128, G - 40, 9, Palette.Bone, 340, f > 0 ? 0 : PI, 1.6f, .18f, .3f); yield return .18f; t.crouch = t.fang = t.lunge = 0; if (DistX() < 240 && Rnd() < (phase >= 2 ? .8f : .5f)) { Chain("strikes"); yield return .1f; yield break; } t.open = 1; yield return .6f; t.open = 0;
        }
        IEnumerator Strikes()
        {
            yield return ToFloor(); perchCount++; float G = groundY; float Front(float off, float W) => facing > 0 ? cx + off : cx - off - W; void Claw(float ux, float uy, bool fast) { claw = new Vector2(ux, uy); clawFast = fast; }
            // a low sweep: jump it
            FacePlayer(); t.rear = .3f; t.crouch = .6f; Claw(-5.2f, 4.6f, false); tele = .5f; Sfx("rustle"); Warn(Front(70, 200), G - 52, 200, 52, .5f); yield return .5f; t.rear = 0; Sfx("slash"); Claw(-7.7f, .25f, true); float X = Front(70, 200); yield return Lunge(facing, 30, .1f); Zone(X, G - 52, 200, 52, .12f); fx.Dust(cx + facing * 190, G, 10, look.dust, 220); Shake(3); yield return .2f;
            // rears, and spears the air above: stay down
            FacePlayer(); t.rear = 1; t.crouch = 0; Claw(-3.4f, 7.6f, false); tele = .36f; Warn(Front(56, 170), G - 190, 170, 148, .36f); yield return .36f; t.rear = .4f; t.lunge = .5f; Sfx("thrust"); Claw(-7.1f, 3.4f, true); X = Front(56, 170); yield return Lunge(facing, 26, .08f); Zone(X, G - 190, 170, 148, .12f); t.lunge = 0;
            if (phase >= 2)
            {   // held, then both legs together
                yield return .15f; FacePlayer(); t.rear = 1.3f; t.fang = 1; Claw(-2.6f, 8, false); tele = shudder = .8f; Sfx("screech"); X = Front(20, 240); Warn(X, G - 100, 240, 100, .8f); yield return .8f; Claw(-7.4f, .15f, true); t.rear = -.2f; t.crouch = 1; t.fang = 0; yield return .05f; Sfx("slam"); Shake(8); g.cam.Kick(0, 5); g.HitStop(.05f); Zone(X, G - 100, 240, 100, .14f); Splash(cx + facing * 210, 16, 320); fx.Ring(cx + facing * 200, G - 8, 10, 150, .35f, Palette.Candle); foreach (var s in new[] { .6f, 1 }) Fire(cx + facing * 140, G - 60, facing * 260 * s, -520, Tear(8, G15, true));
            }
            clawFast = false; t.open = 1; yield return .8f - phase * .08f; claw = null; t.open = t.rear = t.crouch = 0; yield return .15f;   // tips stuck in the floor
        }
        IEnumerator Mortar()
        {
            yield return ToFloor(); perchCount++; FacePlayer();
            for (int v = 0; v < (phase >= 2 ? 2 : 1); v++)
            {
                t.flare = 1; t.crouch = .9f; t.rear = -.5f; tele = shudder = .5f; Sfx("charge"); int n = 3 + Mathf.Min(2, phase); var xs = new float[n]; float sp = Rand(118, 140); const float T = .95f; for (int i = 0; i < n; i++) { xs[i] = Clx(bead.cx + (i - (n - 1) / 2f) * sp + (v > 0 ? sp / 2 : 0) + Rand(-14, 14), 24); Warn(xs[i] - 28, groundY - 18, 56, 18, .5f + (T + i * .04f) * speedMul); }
                yield return .5f; t.crouch = 0; t.rear = .3f; Squash(.94f, 1.08f); int c = 0; foreach (var X in xs) { var from = At(.8f + (c++ * 1.7f) % 2.6f, 6); Lob(from, X, T, 1100, 12); fx.Spark(from.x, from.y, 5, Fire_, 260, -1.57f, 1.2f, .16f, .4f); Sfx("spit", .6f); yield return .04f; } t.flare = t.rear = 0; yield return .55f;
            }
            t.open = .6f; yield return .6f; t.open = 0;
        }
        IEnumerator Brood()
        {
            perchCount++; t.flare = t.fang = 1; t.rear = .8f; tele = shudder = .6f; Sfx("screech"); var xs = new[] { Clx(cx - 150, 40), Clx(cx + 150, 40) }; foreach (var X in xs) { Warn(X - 20, groundY - 30, 40, 30, .6f); var from = At(2, 1.2f); fx.Fluff(X, groundY - 6, 5, Wax, 90, -1.57f, 1.5f, .25f, .6f); } yield return .6f;
            foreach (var X in xs) { var m = Summon(Brood_, Mathf.FloorToInt(X / 32), Mathf.FloorToInt((groundY - 1) / 32)); if (m != null) { m.facing = X < cx ? -1 : 1; m.state = "rush"; } fx.Spark(X, groundY - 12, 12, Fire_, 260, -1.57f, 2.4f, .18f, .5f); fx.Fluff(X, groundY - 6, 6, Wax, 200, -1.57f, 2); } t.flare = t.fang = t.rear = 0; yield return .9f;
        }
        IEnumerator Sink()
        {   // melts into her own wax, hunts, erupts
            yield return ToFloor(); FacePlayer(); tele = shudder = .45f; t.crouch = 1; t.open = .4f; Sfx("splash"); float G = groundY; Warn(cx - 80, G - 22, 160, 22, .45f); yield return .45f; t.sink = 1; yield return .35f; sunk = true; hittable = harmful = false; AllTips(0); t.open = 0; var mk = Warn(cx - 80, G - 22, 160, 22, 9);
            for (float q = 0; q < 1.1f; q += 1 / 60f) { x += Clamp(Clx(bead.cx, w / 2) - cx, -430 / 60f, 430 / 60f); mk.box.x = cx - 80; if (Rnd() < .5f) fx.Fluff(cx + Rand(-70, 70), G - 6, 1, Wax, 110, -1.57f, .8f, .2f, .5f); yield return null; }
            mk.dead = true; Warn(cx - 108, G - 180, 216, 180, .5f); Sfx("warn"); shudder = .5f; yield return .5f; FacePlayer(); turn = -facing; sunk = false; hittable = harmful = true; AllTips(.62f); t.sink = 0; p.sink = .55f; t.crouch = 0; t.rear = 1.2f; t.fang = 1; claw = new Vector2(-3, 7.6f); Sfx("burst"); Shake(9); g.cam.Kick(0, -6); g.HitStop(.04f); Squash(.8f, 1.3f); Zone(cx - 108, G - 180, 216, 180, .16f); Splash(cx, 30, 420); fx.Fluff(cx, G - 40, 16, Wax, 460, -1.57f, 1.2f, .45f, .9f);
            foreach (int dx in new[] { -170, 170 }) { float X = Clx(cx + dx, 20); Warn(X - 26, G - 16, 52, 16, .65f * speedMul); Lob(new Vector2(cx, G - 100), X, .65f, G15, 8); } yield return .25f; claw = null; t.rear = t.fang = 0; t.crouch = t.open = 1; yield return .9f; t.open = t.crouch = 0; yield return .15f;
        }
        IEnumerator Pyre()
        {   // columns ripple outward, twice, offset
            yield return ToFloor(); FacePlayer(); t.rear = 1; t.flare = 1; claw = new Vector2(-4.4f, 7); tele = shudder = .6f; Sfx("bossRoar"); float G = groundY; const float H = 200; float c0 = cx;
            foreach (int off in new[] { 0, 85 })
            {
                var cols = new List<Vector2>(); for (int k = 0; k < 7; k++) foreach (int s in new[] { -1, 1 }) { float X = c0 + s * (150 + off + k * 170); if (X > L0 + 20 && X < R0 - 20) { cols.Add(new Vector2(X, k)); Warn(X - 26, G - H, 52, H, .65f + k * .1f); } }
                yield return .65f; claw = new Vector2(-6.6f, .15f); clawFast = true; t.rear = 0; t.crouch = .7f; Shake(5); for (int k = 0; k < 7; k++) { bool any = false; foreach (var c in cols) if (c.y == k) { g.Add(new Hot(this, c.x, G, 52, H, .38f, "pillar")); any = true; } if (any) Sfx("burst", .6f); yield return .1f; } if (off == 0) { claw = new Vector2(-4.4f, 7); clawFast = false; t.rear = 1; t.crouch = 0; } yield return .3f;
            }
            claw = null; clawFast = false; t.rear = t.flare = t.crouch = 0; t.open = 1; yield return .8f; t.open = 0;
        }

        // ================================================================= phases
        IEnumerator Kindle()
        {   // she runs round over the ceiling and cuts two of the wheels down; what they lit stays dark
            noStagger = inShow = true; hittable = false; if (ceil || y < FloorTop) { t.curl = .3f; yield return FallDown(0, 2800); Sfx("land"); Shake(5); } FacePlayer(); t.rear = 1.1f; t.flare = t.fang = 1; tele = shudder = .7f; Sfx("bossRoar"); Shake(8, .9f); g.cam.Punch(1); var f = Face; fx.Bits(f.x, f.y, 10, Palette.Bone, 360); kindled = true; for (int i = 0; i < 6; i++) { var a = At(Rand(0, 4), Rand(5, 6.8f)); fx.Spark(a.x, a.y, 7, Fire_, 420, -1.57f, 2.4f, .2f, .8f); } yield return .55f; t.rear = t.flare = t.fang = 0;
            var one = wheels[cx < arena.cx ? 0 : 2]; var two = wheels[cx < arena.cx ? 2 : 0]; float sp = 1500, wall = one.x < arena.cx ? L0 : R0, run = (Abs(cx - wall) + groundY - Vault + Abs(one.x - wall) - h) / sp, wait = Max(0, 1.05f - run - .5f); float fall = .46f * speedMul; Vector2 C(Wheel q) => new Vector2(q.tx * 32 + 80, groundY); Warn(C(one).x - 88, groundY - 92, 176, 92, run + wait + fall); Warn(C(two).x - 88, groundY - 92, 176, 92, run + wait + .16f + Abs(two.x - one.x) / sp + fall);
            yield return wait; Sfx("rustle", 1.3f); yield return Crawl("ceil", one.x, sp, Vault, one.x < arena.cx ? -1 : 1); Cut(one); Mood("#d8a890", .66f, .3f); yield return .16f; yield return Crawl("ceil", two.x, sp, Vault); Cut(two); yield return .5f; Shade(.6f); hittable = true; inShow = false; yield return Unhang(); noStagger = false; sinceEight = 9; Chain("eight");
        }
        void Cut(Wheel q) { q.cut = true; q.litTo = 0; q.v = 60; q.sv = Rand(-40, 40); Sfx("slash"); Sfx("clink", 1, 1.3f); fx.Spark(q.x, Vault + 20, 12, Palette.Bone, 380); }
        IEnumerator Candlefall()
        {   // two curtains of wax with one gap, and then her thread burns through
            foreach (var q in wheels) if (!q.cut && q.tx != 25) Cut(q); kindled = noStagger = falling = inShow = true; hittable = false; float G = groundY; t.flare = 1; Sfx("bossRoar"); Shake(8, 1); g.cam.Punch(1); tele = 1; if (surface != "floor") yield return Unhang(); if (!ceil && y < FloorTop) yield return FallDown(0, 2800); if (!ceil) yield return Haul(true); yield return GlideTo(arena.cx - w / 2, hangY - 40, .5f); threadLit = true; Sfx("burst"); t.rear = 1; t.fang = 1; shudder = 3; float lo = L0 + 30, hi = R0 - 30, gc = bead.cx;
            for (int wave = 0; wave < 2; wave++)
            {
                const float gap = 150; gc = Clamp(wave == 0 ? gc + Rand(-160, 160) : gc + (Rnd() < .5f ? -1 : 1) * Rand(200, 260), lo + 100, hi - 100); var xs = new List<float>(); for (float X = lo; X < hi; X += 66) if (X + 22 < gc - gap / 2 || X - 22 > gc + gap / 2) xs.Add(X + Rand(-5, 5)); float ft = FallTime(520, G15, G - CeilAt(cx) - 30); foreach (var X in xs) { float c = CeilAt(X); Warn(X - 22, c + 6, 44, G - c - 6, .95f + ft * speedMul); g.Add(new Swell(this, X, c + 2, .95f / speedMul, null)); }
                fx.Ring(gc, G - 20, 60, 20, .9f, Palette.Moon); yield return .95f; foreach (var X in xs) Fire(X, CeilAt(X) + 14, 0, 520, Tear(10, G15, false)); Sfx("drop"); Shake(4); yield return ft * speedMul + .25f;
            }
            Shade(.35f); Sfx("whip"); Shake(6); burnt = true; hittable = true; threadLit = falling = false; threadK = 0; var a = Spinneret; fx.Spark(a.x, a.y, 24, Fire_, 420, -1.57f, TAU, .2f, .6f); t.rear = -.6f; yield return .3f; t.curl = .6f; t.fang = 0; Warn(cx - 118, G - 60, 236, 60, FallTime(100, 3200, FloorTop - y) * speedMul + .02f); yield return FallDown(100, 3200);
            t.crouch = 1; t.rear = 0; Sfx("slam"); Shake(11, .5f); g.cam.Kick(0, 7); g.HitStop(.06f); Splash(cx - 70, 16, 380); Splash(cx + 70, 16, 380); fx.Bits(Face.x, Face.y, 16, Palette.Bone, 420); fx.Ring(cx, G - 10, 20, 260, .5f, Palette.Candle); inShow = false; AllTips(.62f); yield return Reel(1.4f); t.flare = 0; noStagger = false; sinceEight = 9; Chain("eight");
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit"); Shake(6); fx.Spark(cx, y + 40, 14, Palette.Candle, 360); t.open = 1; if (y < FloorTop - 2) { ceil = false; threadK = 0; t.curl = .5f; t.rear = -.5f; yield return FallDown(0, 3000); t.rear = 0; Sfx("slam"); Shake(7); Splash(cx, 22, 300); } t.crouch = 1; yield return cfg.staggerTime; stunned = false; t.open = t.crouch = 0; yield return .25f;
        }

        // ================================================================= the puppet
        readonly List<Transform> body_ = new List<Transform>(), head_ = new List<Transform>(); readonly Transform[] legA = new Transform[8], legB = new Transform[8], flames = new Transform[13]; readonly Vector2[] foot = new Vector2[8], from = new Vector2[8]; readonly float[] step = new float[8], glowing = new float[13]; readonly LineRenderer silk; readonly SpriteRenderer pool; readonly Vector3[] sp = new Vector3[10]; Vector2 wasAt; float slack;
        static readonly Vector2[] Hip = { new Vector2(-1.95f, 2.1f), new Vector2(-1.3f, 1.95f), new Vector2(-.75f, 1.95f), new Vector2(-.35f, 2.15f) }, Stand = { new Vector2(-6.4f, 0), new Vector2(-4.3f, 0), new Vector2(2.5f, 0), new Vector2(5.3f, 0) }, Hang = { new Vector2(-5, -.2f), new Vector2(-2.4f, -3.4f), new Vector2(2.1f, -3.3f), new Vector2(4.6f, -1.2f) }, Tuck = { new Vector2(-3.4f, .4f), new Vector2(-1.7f, -1), new Vector2(1.9f, -1), new Vector2(3.6f, .3f) };
        static readonly float[] LF = { 3.7f, 3.1f, 3.2f, 3.7f }, LT = { 5.8f, 4.9f, 5, 5.9f };
        // where each wick is, on its own candle
        static readonly Vector2[] Tip = { new Vector2(-.17f, 1.72f), new Vector2(-.11f, 2.26f), new Vector2(0, 2.7f), new Vector2(.06f, 2.06f), new Vector2(.19f, 2.4f), new Vector2(.22f, 1.63f), new Vector2(.25f, 1.19f), new Vector2(-.12f, .91f), new Vector2(.04f, 1.15f), new Vector2(.13f, .7f), new Vector2(-.67f, .5f), new Vector2(-.09f, .9f), new Vector2(.55f, .6f) }; static readonly float[] Big = { .62f, .72f, .85f, .68f, .75f, .62f, .52f, .66f, .74f, .56f, .4f, .52f, .44f };
        Vector2 HipOf(int i) => Hip[i % 4] + (i > 3 ? new Vector2(.25f, .12f) : default);
        Vector2 Want(int i)
        {
            int k = i % 4; bool far = i > 3; float f = far ? .84f : 1, ph = age * 2.2f + k * 1.3f + (far ? 2 : 0); var g_ = Stand[k] * f + new Vector2(far ? .2f : 0, 0); var hp = HipOf(i); var hung = hp + Turn(Hang[k] * f + new Vector2(Sin(ph), Sin(ph + 1)) * .2f, lean * .6f); g_.x *= 1 - p.sink * .62f; var tk = hp + Tuck[k] * f; if (tk.y < .5f) tk.y = .5f; var v = Vector2.Lerp(Vector2.Lerp(g_, hung, p.curl), tk, p.tuck); if (k == 0 && claw != null) v = claw.Value + (far ? new Vector2(1.1f, clawFast && claw.Value.y > 1 ? 1.5f : .15f) : default) + (tele > 0 ? new Vector2(Sin(age * 45 + i), 0) * .05f : default); return v;
        }
        protected override void Draw(float dt)
        {
            if (rig == null) return; var now = (Vector2)tr.position; var moved = now - wasAt; wasAt = now; if (moved.sqrMagnitude > 4) moved = default; var mv = (Vector2)rig.root.InverseTransformVector(moved); bool asleep = mode == "dormant", dying = mode == "dying"; float s = Side, melt = p.sink; body.localScale = Vector3.Scale(body.localScale, new Vector3(1 - melt * .3f, Max(.04f, 1 - melt * .97f), 1)); rig.root.gameObject.SetActive(!sunk && (veil > .01f || legVeil > .01f)); if (spin > 0) { float c_ = Cos(spin * 15); body.localScale = new Vector3(body.localScale.x * (Abs(c_) < .16f ? .16f : c_), body.localScale.y, 1); }
            rig.root.localRotation = Quaternion.Euler(0, 0, rot * Mathf.Rad2Deg * s); var piv = new Vector3(0, 2.2f, 0); rig.root.localPosition = piv - rig.root.localRotation * piv + Vector3.right * (shudder > 0 ? Sin(age * 70) * .07f : 0);
            // head and body
            float nod = p.curl * (1 - p.tuck) * 5 + p.open * 15 - p.rear * 7 + Sin(age * 1.7f) * 1.4f - rig.look.y * 5, tw = Quaternion.identity.z; var hr = Quaternion.Euler(0, 0, nod); var br = Quaternion.Euler(0, 0, lean); foreach (var q in head_) { var v = Turn((Vector2)q.localPosition - Neck, nod) + Neck + new Vector2(-p.lunge * .62f, p.open * .06f * (1 - p.curl) - p.open * p.curl * .2f + p.rear * .14f + (dying ? p.tuck * 1.3f : 0)); q.localPosition = v; q.localRotation = hr * q.localRotation; }
            foreach (var l in new[] { body_, head_ }) foreach (var q in l) { q.localPosition = Up(q.localPosition); q.localRotation = br * q.localRotation; } float fa = p.fang * 24 + (tele > 0 ? Sin(age * 38) * 3 : 0); rig["fanga"].localRotation *= Quaternion.Euler(0, 0, -fa - 4); rig["fangb"].localRotation *= Quaternion.Euler(0, 0, fa + 4);
            float breath = 1 + Sin(age * 2.2f) * .012f; rig["bulb"].localScale = new Vector3(breath, 1 / breath, 1); float open = asleep ? .1f : Mathf.Clamp01(wake) * (1 - p.open * .55f); foreach (var n in new[] { "eye1", "eye2" }) { var e = rig[n]; e.localScale = new Vector3(e.localScale.x * (1 + p.flare * .12f), e.localScale.y * Mathf.Max(.1f, open) * (1 + p.flare * .12f), 1); } rig.Sprite("eyes.glow").color = Color.white.A(open * (tele > 0 || p.flare > .5f ? 1 : .45f));
            rig.Sprite("brow").color = Color.Lerp(new Color(.25f, .15f, .2f), Color.white, open); rig.Sprite("crack").enabled = phase >= 2 && phase < 3; rig.Sprite("hole").enabled = phase >= 3; var ck = rig.Sprite("cracks.glow"); ck.enabled = phase >= 3; ck.color = Color.white.A((dying ? Mathf.Clamp01(1 - p.tuck) : 1) * (.75f + .25f * Sin(age * 8)));
            // candles: how many are lit tells how angry she is, and they gutter when she is open
            for (int i = 0; i < 10 && phase >= 3; i++) { var c = rig["c" + i]; c.localScale = new Vector3(1.04f, .8f, 1); } for (int i = 0; i < 13; i++) { bool lit = asleep ? i is 2 or 8 : dying ? false : i >= 10 ? wake > .8f : phase >= 2 && kindled || i % 3 != 1; glowing[i] = Mathf.MoveTowards(glowing[i], lit ? 1 : 0, dt * (dying ? .5f + i * .12f : 3)); float k = Big[i] * glowing[i] * (1 + Sin(age * 13 + i * 2.1f) * .08f + p.flare * .5f + (phase >= 3 ? .3f : 0)) * (1 - p.open * .5f); var f = flames[i]; f.gameObject.SetActive(k > .03f); f.localScale = new Vector3(k * (1 - Sin(age * 17 + i) * .06f), k * (1 + Sin(age * 21 + i * 3) * .09f), 1); f.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(moved.x / Max(dt, .008f) * 1.6f, -38, 38) + Sin(age * 5 + i) * 5 + Mathf.DeltaAngle(0, feetB) * .62f); }
            // eight legs: planted feet stay where they are and step after her
            bool stand = p.curl < .25f && p.tuck < .25f && melt < .1f && !falling; for (int i = 0; i < 8; i++)
            {
                var want = Want(i); if (stab[i] is Vector2 sv) { var to = (Vector2)rig.root.InverseTransformPoint(U.W(sv.x, sv.y)); if (stabV[i] > 0 && sv.y >= groundY - 1) to.x += Sin(age * 60 + i) * .03f; foot[i] = mode == "dormant" || legVeil < .02f ? to : Vector2.Lerp(foot[i], to, U.Damp(sv.y >= groundY - 1 && stabV[i] > .6f ? 60 : 15, dt)); step[i] = 0; Leg(i, Up(HipOf(i)), foot[i], true); continue; } bool plant = stand && !(i % 4 == 0 && claw != null); float lift = 0; if (!plant) { step[i] = 0; foot[i] = Vector2.Lerp(foot[i], want, U.Damp(i % 4 == 0 && claw != null ? clawFast ? 48 : 13 : 11, dt)); } else
                {
                    foot[i].x -= mv.x; foot[i].y = Mathf.MoveTowards(foot[i].y, 0, dt * 30); from[i].x -= mv.x; float off = Abs(want.x - foot[i].x), thr = .7f + i * 7 % 5 * .16f; if (step[i] > 0) { step[i] -= dt / (off > 2 ? .07f : .12f); float k = Mathf.Clamp01(1 - step[i]); foot[i] = Vector2.Lerp(from[i], want, k * k * (3 - 2 * k)); lift = Sin(k * PI) * .75f; } else if (off > thr && (step[(i + 4) % 8] <= 0 || off > 1.8f)) { step[i] = 1; from[i] = foot[i]; } if (off > 4) { foot[i] = want; step[i] = 0; }
                }
                Leg(i, Up(HipOf(i)), foot[i] + new Vector2(0, lift));
            }
            if (claw != null && clawFast) sweep.Add(rig.root.TransformPoint(foot[0] + new Vector2(.25f, .3f)), age); sweep.Draw(age, Color.white); Tips();
            // her thread
            bool line = threadK > .02f && !burnt || threadLit; silk.enabled = line; if (line) { var a = (Vector2)rig.root.TransformPoint(Up(new Vector2(Lerp(4.5f, .9f, p.tuck), Lerp(3.1f, 4.6f, p.tuck)))); var top = anchor != null ? (Vector2)U.W(anchor.Value.x, anchor.Value.y) : (Vector2)U.W(a.x * 32, CeilAt(a.x * 32)); top = Vector2.Lerp(a, top + new Vector2(0, .3f), threadK); for (int i = 0; i < 10; i++) { float k = i / 9f; sp[i] = Vector2.Lerp(top, a, k) + new Vector2(Sin(k * 9 + age * 26) * .05f * Sin(k * PI) * (tele > 0 ? 2 : .5f), 0); } silk.SetPositions(sp); silk.startColor = silk.endColor = threadLit ? new Color(1, .62f, .3f) : Color.white; }
            // the puddle she becomes
            pool.enabled = melt > .06f || sunk; if (pool.enabled) { float k = sunk ? 1 : Mathf.Clamp01(melt * 1.2f); pool.transform.position = new Vector3(now.x, U.W(0, groundY).y - .1f, 0); float wob = Sin(age * 7) * .05f; pool.transform.localScale = new Vector3((.55f + .45f * k) * (1 + wob) * s, (.4f + .75f * k) * (1 - wob) * (shudder > 0 && sunk ? 1.25f + Sin(age * 50) * .12f : 1), 1); pool.color = Color.white.A(Mathf.Clamp01(k * 3)); }
        }
        /// The candles on her toes; and how much of her the dark lets be seen.
        void Tips()
        {
            for (int i = 0; i < 8; i++) { if (!tips[i]) continue; bool on = tip[i] > .02f && !sunk; tips[i].gameObject.SetActive(on); bool low = false; if (on) { var q = rig.root.TransformPoint(foot[i]); if (stab[i] is Vector2 v && (mode == "dormant" || legVeil < .02f)) q = U.W(v.x, v.y); low = -q.y * 32 > groundY - 8; float k = tip[i] * (mode == "fight" ? .66f : .72f) * (1 + flare_[i] * .6f) * (1 + Sin(age * 12 + i * 1.7f) * .07f); tips[i].position = new Vector3(q.x, q.y + (low ? .2f : .05f), 0); tips[i].localScale = new Vector3(k * (1 - Sin(age * 15 + i) * .05f), k * (1 + Sin(age * 19 + i) * .08f), 1); tips[i].rotation = Quaternion.identity; tipLamp[i].intensity = tip[i] * (1.3f + flare_[i] * .9f); tipWax[i].transform.position = new Vector3(q.x, q.y + .02f, 0); } tipWax[i].enabled = on && low; }
            for (int i = 0; i < 8; i++) { var c = Color.Lerp(new Color(.05f, .03f, .08f, 0), Color.white, legVeil); rig.Sprite((i < 4 ? "near" : "far") + i % 4 + "a").color = rig.Sprite((i < 4 ? "near" : "far") + i % 4 + "b").color = c; }
            if (veil < 1 || veiled) { veiled = veil < 1; var c = Color.Lerp(new Color(.05f, .03f, .08f, 0), Color.white, veil); foreach (var l in new[] { body_, head_ }) foreach (var q in l) { var sr = q.GetComponent<SpriteRenderer>(); if (sr) sr.color = q.name.Contains("glow") ? sr.color.A(sr.color.a * veil) : c; } foreach (var f in flames) f.localScale *= Mathf.Clamp01(veil * 1.6f - .5f); }
        }
        bool veiled;
        void Leg(int i, Vector2 H, Vector2 F, bool reach = false)
        {   // two bones, knee up
            float a = LF[i % 4], b = LT[i % 4]; var d = F - H; float L = Mathf.Max(.01f, d.magnitude), z = reach ? Mathf.Clamp(L / (a + b) * 1.04f, 1, 1.6f) : 1; a *= z; b *= z; legA[i].localScale = legB[i].localScale = new Vector3(1, z, 1); float l = Mathf.Clamp(L, b - a + .05f, a + b - .03f); d /= L; float m = (a * a - b * b + l * l) / (2 * l), hh = Mathf.Sqrt(Mathf.Max(0, a * a - m * m)), s = i % 4 < 2 ? -1 : 1; var N = H + d * m + new Vector2(-d.y, d.x) * hh * s; var T = H + d * l; if (N.y < .4f) N.y = .4f;
            legA[i].localPosition = H; legA[i].localRotation = Quaternion.Euler(0, 0, Atan2(N.x - H.x, H.y - N.y) * Mathf.Rad2Deg); legB[i].localPosition = N; legB[i].localRotation = Quaternion.Euler(0, 0, Atan2(T.x - N.x, N.y - T.y) * Mathf.Rad2Deg);
        }

        // ================================================================= what she leaves about
        /// A brush stroke of light behind a blade.
        class Sweep
        {
            readonly LineRenderer l; readonly List<Vector3> pts = new List<Vector3>(); readonly List<float> at = new List<float>(); readonly Vector3[] buf = new Vector3[40]; public float width;
            public Sweep(Transform parent, string art, float width) { this.width = width; l = Art.Thread(parent, .1f, Art.Actor + 9); l.sharedMaterial = Art.TexMat(art); l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; l.numCapVertices = 0; l.numCornerVertices = 0; l.widthCurve = new AnimationCurve(new Keyframe(0, .25f), new Keyframe(.5f, .8f), new Keyframe(1, 1)); l.enabled = false; }
            public void Clear() { pts.Clear(); at.Clear(); } public void Add(Vector3 q, float now) { if (pts.Count > 0 && (pts[pts.Count - 1] - q).sqrMagnitude < .004f) return; if (pts.Count == 40) { pts.RemoveAt(0); at.RemoveAt(0); } pts.Add(q); at.Add(now); }
            public void Draw(float now, Color c) { while (at.Count > 0 && now - at[0] > .15f) { at.RemoveAt(0); pts.RemoveAt(0); } l.enabled = pts.Count > 2; if (!l.enabled) return; pts.CopyTo(buf); l.positionCount = pts.Count; l.SetPositions(buf); l.widthMultiplier = width; l.startColor = l.endColor = c.A(Mathf.Clamp01(1.1f - (now - at[at.Count - 1]) * 7) * .8f); }
            public void Kill() { if (l) Kit.Kill(l.gameObject); }
        }
        /// A bead of wax swelling on the vault before it falls.
        class Swell : Ent
        {
            readonly float life; readonly System.Action done; readonly Wickwidow o; readonly SpriteRenderer pic;
            public Swell(Wickwidow o, float X, float Y, float life, System.Action done) : base(o.g, X - 2, Y, 4, 4, "swell") { this.o = o; this.life = life; this.done = done; pic = Art.Put(tr, "shot/wickwidow_tear", Art.Actor + 2, new Vector2(0, .1f), .1f, -90); }
            public override void Step(float dt) { if (o.mode != "fight") dead = true; else if (age >= life) { dead = true; done?.Invoke(); } }
            public override void Render(float a, float dt) { base.Render(a, dt); float k = Mathf.Clamp01(age / life); pic.transform.localScale = new Vector3(.2f + .42f * k, .25f + .4f * k, 1); pic.transform.localPosition = new Vector3(Sin(age * 40) * .02f * k, .15f - .2f * k, 0); }
        }
        /// Burning wax on the floor, or a column of fire: hurts while it lasts.
        class Hot : Ent
        {
            readonly float life; readonly bool pillar; readonly SpriteRenderer pic; readonly Transform[] fl = new Transform[3]; readonly Box hot; readonly Wickwidow o;
            public Hot(Wickwidow o, float X, float Y, float W, float H, float life, string kind) : base(o.g, X - W / 2, Y - H, W, H, kind)
            {
                this.o = o; this.life = life; pillar = kind == "pillar"; hot = new Box(X - W / 2, Y - H, W, H); pic = Art.Put(tr, pillar ? "shot/wickwidow_pillar" : "shot/wickwidow_pool", Art.Actor + 7, default, .1f, 0, !pillar); if (pillar) { pic.flipX = Rnd() < .5f; g.fx.Spark(X, Y, 8, Palette.Candle, 420, -1.57f, .9f, .2f, .5f); } else for (int i = 0; i < 3; i++) fl[i] = Art.Put(tr, "boss/wickwidow.flame", Art.Actor + 8, new Vector2((i - 1) * .62f, .16f), .3f, 0, false).transform;
            }
            public override bool Harmful => age > .04f && life - age > .1f; public override IEnumerable<Box> HitBoxes() { yield return hot; }
            public override void Step(float dt) { if (age >= life || o.mode != "fight") dead = true; }
            public override void Render(float a, float dt)
            {
                base.Render(a, dt); float up = Mathf.Clamp01(age * (pillar ? 14 : 9)), end = Mathf.Clamp01((life - age) * (pillar ? 8 : 4)); if (pillar) { pic.transform.localScale = new Vector3(1.5f * (.4f + .6f * end) * (1 + Sin(age * 60) * .06f), .96f * up * (.6f + .4f * end), 1); pic.color = Color.white.A(end); return; }
                pic.transform.localScale = new Vector3(.8f * up, .85f * up, 1); pic.color = Glow_.A(end); for (int i = 0; i < 3; i++) { float k = (.6f + .12f * Sin(age * 19 + i * 2)) * up * end * (i == 1 ? 1.2f : 1); fl[i].localScale = new Vector3(k, k * (1 + .15f * Sin(age * 23 + i)), 1); }
            }
        }
        /// A strand across the bower. A Bonk cuts it; a lit one is a fuse, eaten from its first end.
        class Silk : Ent
        {
            public const float Arm = .85f; readonly Vector2 A, B; readonly bool lit; readonly float life; readonly Wickwidow o; readonly LineRenderer l; readonly SpriteRenderer spark; float burn; readonly Vector3[] pts = new Vector3[14];
            public Silk(Wickwidow o, Vector2 a, Vector2 b_, bool lit, float hold) : base(o.g, a.x, a.y, 2, 2, "silk") { this.o = o; A = a; B = b_; this.lit = lit; life = lit ? Arm + 1.9f : Arm + hold; l = Art.Thread(tr, .34f, Art.Actor + 7); l.sharedMaterial = Art.TexMat("shot/wickwidow_silk"); l.textureScale = new Vector2(.23f, 1); l.positionCount = 14; if (lit) spark = Art.Put(tr, "boss/wickwidow.flame", Art.Actor + 8, default, .1f, 0, false); }
            bool Armed => age >= Arm && age < life - .25f; Vector2 Near(Vector2 q, Vector2 a) { var d = B - a; return a + d * Mathf.Clamp01(Vector2.Dot(q - a, d) / Max(1, d.sqrMagnitude)); } Vector2 End => Vector2.Lerp(A, B, burn);
            public override bool Hittable => Armed; public override bool Harmful => Armed && !o.sunk;
            public override IEnumerable<Box> HurtBoxes() { int n = Mathf.CeilToInt((B - End).magnitude / 12); for (int i = 0; i <= n; i++) { var q = Vector2.Lerp(End, B, n == 0 ? 0 : i / (float)n); yield return new Box(q.x - 3, q.y - 3, 6, 6); } }
            public override IEnumerable<Box> HitBoxes() { var q = Near(new Vector2(bead.cx, bead.cy), End); yield return new Box(q.x - 5, q.y - 5, 10, 10); if (lit && burn > 0) yield return new Box(End.x - 12, End.y - 12, 24, 24); }
            public override bool OnBonk(float dmg, int dir) { dead = true; var q = Near(new Vector2(bead.cx + dir * 40, bead.cy), End); g.snd.Play("whip"); g.fx.Spark(q.x, q.y, 8, Palette.Bone, 300); g.fx.Bits(q.x, q.y, 6, Palette.Bone, 240); for (int i = 0; i < 6; i++) { var e = Vector2.Lerp(End, B, Rnd()); g.fx.Fluff(e.x, e.y, 1, Wax, 80); } return true; }
            public override void Step(float dt) { if (age >= life || o.mode != "fight") { dead = true; return; } if (!lit || age < Arm) return; burn = Mathf.Clamp01((age - Arm - .5f) / 1.1f); var e = End; if (burn > 0 && Rnd() < .5f) g.fx.Spark(e.x, e.y, 1, Fire_, 160, 0, TAU, .16f, .4f); if (burn >= 1) { dead = true; g.fx.Spark(B.x, B.y, 12, Fire_, 300, 0, TAU, .18f, .4f); } }
            public override void Render(float a, float dt)
            {
                float born = Mathf.Clamp01(age / .22f), al = age < Arm ? .3f + .15f * Sin(age * 30) : Mathf.Clamp01((life - age) * 4), hum = age < Arm ? 4 : age < Arm + .2f ? 7 * (1 - (age - Arm) * 5) : .8f; Vector2 e = End, to = Vector2.Lerp(A, B, born), n = (B - A).normalized; n = new Vector2(-n.y, n.x); for (int i = 0; i < 14; i++) { float k = i / 13f; var q = Vector2.Lerp(e, to, k) + n * Sin(k * 10 + age * 50) * hum * Sin(k * PI); pts[i] = U.W(q.x, q.y); } l.SetPositions(pts); l.startColor = l.endColor = Color.white.A(al);
                if (spark) { spark.transform.position = U.W(e.x, e.y + 5); float k = burn > 0 ? .5f : age < Arm ? .16f : .34f; spark.transform.localScale = Vector3.one * k * (1 + .2f * Sin(age * 24)); }
            }
        }
    }
}
