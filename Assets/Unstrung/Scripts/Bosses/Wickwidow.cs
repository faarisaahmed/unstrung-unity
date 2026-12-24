using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

        public Wickwidow(Game g, Marker m) : base(g, m, new BossCfg { id = "wickwidow", music = "boss", w = 210, h = 120, noPhysics = true, stagger = 44, staggerWindow = 2.4f, staggerTime = 1.4f, glints = 140, introTime = 2.6f, warn = new Color(1, .81f, .55f) })
        {
            if (dead) return; hangY = Max(arena.y + 80, groundY - 178 - h); startY = hangY - 84; y = startY; Jumped(); trigger = new Box(cx - 380, arena.y, 760, arena.h); Lit(300, null, 1, new Vector2(0, 3.2f)); if (rig == null) return;
            foreach (var n in new[] { "c0", "c1", "c2", "c3", "c4", "c5", "c6", "bulb", "cracks.glow", "c7", "c8", "c9", "thorax" }) body_.Add(rig[n]); foreach (var n in new[] { "veil", "ruff", "fangb", "fanga", "mask", "eyes.glow", "eye1", "eye2", "brow", "crack", "hole", "crown" }) head_.Add(rig[n]);
            for (int i = 0; i < 8; i++) { string n = (i < 4 ? "near" : "far") + i % 4; legA[i] = rig[n + "a"]; legB[i] = rig[n + "b"]; foot[i] = Want(i); }
            for (int i = 0; i < 13; i++) { var on = i < 10 ? rig["c" + i] : rig["crown"]; var f = Art.Put(on, "boss/wickwidow.flame", on.GetComponent<SpriteRenderer>().sortingOrder, Tip[i], 1, 0, false); flames[i] = f.transform; }
            sweep = new Sweep(g.actors, "shot/wickwidow_sweep", .62f); silk = Art.Thread(g.actors, .3f, Art.Actor); silk.sharedMaterial = Art.TexMat("shot/wickwidow_silk"); silk.textureScale = new Vector2(.26f, 1); silk.positionCount = 10; pool = Art.Put(g.actors, "shot/wickwidow_puddle", Art.Actor + 6); pool.enabled = false;
        }
        Sweep sweep; public override void Gone() { sweep?.Kill(); if (silk) Kit.Kill(silk.gameObject); if (pool) Kit.Kill(pool.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float R0 => arena.x + arena.w; float FloorTop => groundY - h; float SF => speedMul / 60; float Side => facing < 0 ? 1 : -1; float Clx(float X, float pad) => Clamp(X, L0 + pad, R0 - pad); float CeilAt(float X) => room.CeilingAbove(X, Min(groundY - 200, arena.y + 170)); static float FallTime(float v, float gr, float D) => (-v + Mathf.Sqrt(v * v + 2 * gr * D)) / gr; static float Ease(float k) => k < .5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;
        // drawing units (she faces left, feet at 0) to where that is now, lean and all
        static readonly Vector2 Hub = new Vector2(0, 2.2f), Neck = new Vector2(-1.9f, 2.3f); float lean, drop; static Vector2 Turn(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Cos(a), s = Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        Vector2 Up(Vector2 q) => Turn(q - Hub, lean) + Hub + new Vector2(-p.lunge * .45f, -drop); Vector2 At(float ux, float uy) { var q = Up(new Vector2(ux, uy)); return new Vector2(cx + q.x * 32 * Side, y + h - q.y * 32); } Box Part(float ux, float uy, float W, float H) { var c = At(ux, uy); return new Box(c.x - W / 2, c.y - H / 2, W, H); }
        Vector2 Face => At(-2.6f, 2.6f); Vector2 Spinneret => At(Lerp(4.5f, .9f, p.tuck), Lerp(3.1f, 4.6f, p.tuck));
        protected override Box BodyBox() => Part(1.85f, 2.8f, 146, 116);
        public override IEnumerable<Box> HurtBoxes() { if (sunk || dead) yield break; yield return BodyBox(); yield return Part(-2.4f, 2.65f, 108, 98); }
        public override IEnumerable<Box> HitBoxes() { if (dead) yield break; if (!sunk && !stunned && t.open < .5f) { yield return Part(1.8f, 2.8f, 115, 90); yield return Part(-2.4f, 2.6f, 82, 62); } foreach (var q in hits) yield return q; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(12, dt); void E(ref float v, float to) => v += (to - v) * k; E(ref p.crouch, t.crouch); E(ref p.rear, t.rear); E(ref p.fang, t.fang); E(ref p.flare, t.flare); E(ref p.curl, t.curl); E(ref p.tuck, t.tuck); E(ref p.open, t.open); E(ref p.sink, t.sink); E(ref p.lunge, t.lunge); shudder -= dt;
            float hang = p.curl * (1 - p.tuck); lean = -p.rear * 11 + p.crouch * 3 + p.open * 4 + hang * (13 + Sin(age * 1.3f) * 1.8f); drop = p.crouch * .22f + p.open * .16f - p.rear * .2f + Sin(age * 2.2f) * .035f + (mode == "dying" ? p.tuck * 1.9f : 0);
            if (mode is not ("fight" or "intro") || sunk) return;
            if ((weepT -= dt) <= 0) { weepT = phase >= 3 ? .16f : .42f; var e = Face; fx.Fluff(e.x + Rand(-22, 22), e.y + 12, 1, Wax, 30, 1.57f, .5f, .13f, 1); }
            if (phase >= 3 && Rnd() < .35f) { var e = At(Rand(-.2f, 3.8f), Rand(4.5f, 6)); fx.Spark(e.x, e.y, 1, Fire_, 70, -1.57f, 1, .12f, .8f); } if (threadLit && threadK > 0 && Rnd() < .7f) { var a = Spinneret; fx.Spark(a.x, Lerp(CeilAt(a.x), a.y, Rnd()), 1, Fire_, 60, -1.57f, 3, .15f, .5f); }
        }
        protected override void OnStart() { Sfx("rustle"); FacePlayer(); }
        protected override void IntroUpdate(float dt, float at)
        {
            y = startY + (hangY - startY) * Ease(Mathf.Clamp01((at - .3f) / 1.7f)); wake = Mathf.Clamp01(at / 1.2f); bool cry = at > 1.8f && at < 2.45f; t.flare = t.fang = cry ? 1 : 0; t.rear = cry ? .8f : 0; if (at > 1.8f && at - dt <= 1.8f) { Sfx("screech"); Shake(6, .8f); shudder = .6f; g.cam.Punch(1); var f = Face; fx.Ring(f.x, f.y, 30, 320, .7f, Palette.Candle); }
        }
        protected override void OnInterrupt()
        {
            rot = 0; falling = threadLit = noStagger = clawFast = false; anchor = claw = null; t.crouch = t.rear = t.fang = t.flare = t.tuck = t.sink = t.open = t.lunge = 0; if (sunk) { sunk = false; y = FloorTop; } hittable = harmful = mode == "fight"; tele = 0; if (ceil) { threadK = 1; t.curl = 1; } else { threadK = 0; t.curl = 0; }
        }
        protected override void OnRecover() => t.open = 0;
        protected override void OnDeath() { OnInterrupt(); foreach (var s in webs) s.dead = true; t.open = 1; t.crouch = 1; t.fang = 1; t.tuck = .55f; g.cam.focus = new Vector2(cx, y + 20); g.cam.focusZoom = .72f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The last candle gutters", "There's a table laid for eight in the back. Nobody ever came."); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Kindle() : Candlefall()); }

        protected override IEnumerable<Attack> Attacks()
        {
            bool P2 = phase >= 2, P3 = phase >= 3; float d = DistX(); webs.RemoveAll(s => s.dead); minions.RemoveAll(m => m.dead);
            yield return new Attack("weep", Weep, ceil ? 2.6f : 0); yield return new Attack("volley", Volley, ceil ? 2.2f : 0); yield return new Attack("weave", Weave, webs.Count > 0 || P3 ? 0 : P2 ? 1.8f : 1.2f); yield return new Attack("plumb", Plumb, ceil ? .5f + perchCount * 1.3f : 0); yield return new Attack("swing", Swing, ceil && P2 && !P3 ? 2.2f : 0);
            yield return new Attack("rush", Rush, !ceil ? d > 200 ? 2.6f : 1.1f : 0); yield return new Attack("strikes", Strikes, !ceil ? d < 280 ? 3.2f : .4f : 0); yield return new Attack("mortar", Mortar, !ceil ? 2 : 0); yield return new Attack("brood", Brood, P2 && minions.Count < 2 ? 1 : 0); yield return new Attack("climb", Climb, !ceil && !burnt ? perchCount * 1.1f : 0);
            yield return new Attack("sink", Sink, P3 && !ceil ? 2.4f : 0); yield return new Attack("pyre", Pyre, P3 && !ceil ? 2 : 0); yield return new Attack("kindle", Kindle, P2 && !kindled && !falling ? 99 : 0); yield return new Attack("candlefall", Candlefall, P3 && !burnt && !falling ? 99 : 0);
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
        IEnumerator ToFloor() { if (!ceil) yield break; Sfx("rustle"); t.curl = .3f; yield return GlideTo(x, FloorTop, .35f, "in"); Landed(); Splash(cx, 12, 220); Sfx("land"); Shake(4, .2f); yield return .2f; }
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
            if (!ceil) { if (burnt) yield break; yield return Haul(); } perchCount++; FacePlayer(); t.flare = 1; t.rear = .7f; shudder = .5f; tele = .5f; Sfx("rustle"); yield return .5f; t.rear = 0; t.open = .3f; const float step = 128; int n = Mathf.CeilToInt(arena.w / step / 2) + 1; float x0 = cx;
            for (int i = 0; i < n; i++) { for (int s = i == 0 ? 1 : -1; s <= 1; s += 2) { float X = x0 + s * i * step; if (X > L0 + 10 && X < R0 - 10) Weeping(X); } yield return .11f; }
            if (phase >= 2) { yield return .45f; shudder = .3f; Sfx("rustle"); for (int k = 0; k < 3; k++) { Weeping(bead.cx + bead.m.vx * .25f, .5f, false); yield return .32f; } } t.flare = t.open = 0; yield return .75f;
        }
        IEnumerator Volley()
        {
            if (!ceil) { if (burnt) yield break; yield return Haul(); } perchCount++;
            for (int v = 0; v < (phase >= 2 ? 2 : 1); v++)
            {
                FacePlayer(); float T = v > 0 ? .42f : .6f; t.fang = t.flare = 1; t.rear = .9f; t.lunge = -.35f; tele = shudder = T; Sfx("charge"); yield return null; var f = Face; float a0 = Atan2(bead.cy - f.y, bead.cx - f.x); int n = phase >= 2 ? 5 : 3; var angs = new float[n]; for (int i = 0; i < n; i++) { angs[i] = a0 + (i - (n - 1) / 2f) * .24f + (v > 0 ? .12f : 0); WarnLine(f.x, f.y, f.x + Cos(angs[i]) * 520, f.y + Sin(angs[i]) * 520, 16, T); }
                yield return T; t.lunge = .7f; t.rear = -.3f; foreach (var a in angs) Fire(f.x, f.y, Cos(a) * 300, Sin(a) * 300, new Opt { art = "flame", color = "#ffb45a", r = 9, life = 4 }); Sfx("spit"); fx.Spark(f.x, f.y, 14, Fire_, 420, a0, 1.4f, .2f, .4f); t.fang = .3f; yield return .3f;
            }
            t.fang = t.flare = t.rear = t.lunge = 0; yield return .8f;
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
            yield return ToFloor(); FacePlayer(); tele = shudder = .45f; t.crouch = 1; t.open = .4f; Sfx("splash"); float G = groundY; Warn(cx - 80, G - 22, 160, 22, .45f); yield return .45f; t.sink = 1; yield return .35f; sunk = true; hittable = harmful = false; t.open = 0; var mk = Warn(cx - 80, G - 22, 160, 22, 9);
            for (float q = 0; q < 1.1f; q += 1 / 60f) { x += Clamp(Clx(bead.cx, w / 2) - cx, -430 / 60f, 430 / 60f); mk.box.x = cx - 80; if (Rnd() < .5f) fx.Fluff(cx + Rand(-70, 70), G - 6, 1, Wax, 110, -1.57f, .8f, .2f, .5f); yield return null; }
            mk.dead = true; Warn(cx - 108, G - 180, 216, 180, .5f); Sfx("warn"); shudder = .5f; yield return .5f; FacePlayer(); turn = -facing; sunk = false; hittable = harmful = true; t.sink = 0; p.sink = .55f; t.crouch = 0; t.rear = 1.2f; t.fang = 1; claw = new Vector2(-3, 7.6f); Sfx("burst"); Shake(9); g.cam.Kick(0, -6); g.HitStop(.04f); Squash(.8f, 1.3f); Zone(cx - 108, G - 180, 216, 180, .16f); Splash(cx, 30, 420); fx.Fluff(cx, G - 40, 16, Wax, 460, -1.57f, 1.2f, .45f, .9f);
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
        {   // every candle takes
            noStagger = true; if (ceil && Abs(y - hangY) > 4) yield return GlideTo(Clamp(x, L0, R0 - w), hangY, .4f, "out"); else if (!ceil && y < FloorTop) yield return GlideTo(x, FloorTop, .25f, "in"); t.rear = 1.1f; t.flare = t.fang = 1; tele = shudder = 1; Sfx("bossRoar"); Shake(8, .9f); g.SlowMo(.35f, .4f); g.cam.Punch(1); var f = Face; fx.Bits(f.x, f.y, 10, Palette.Bone, 360); yield return .5f;
            kindled = true; Sfx("burst"); for (int i = 0; i < 6; i++) { var a = At(Rand(0, 4), Rand(5, 6.8f)); fx.Spark(a.x, a.y, 7, Fire_, 420, -1.57f, 2.4f, .2f, .8f); } var c = At(2, 5); fx.Ring(c.x, c.y, 20, 280, .6f, Palette.Candle); yield return .6f; t.rear = t.flare = t.fang = 0; noStagger = false; Chain("brood"); yield return .2f;
        }
        IEnumerator Candlefall()
        {   // two curtains of wax with one gap, and then her thread burns through
            noStagger = falling = true; float G = groundY; t.flare = 1; Sfx("bossRoar"); Shake(8, 1); g.SlowMo(.35f, .4f); g.cam.Punch(1); tele = 1; if (!ceil) yield return Haul(true); yield return GlideTo(arena.cx - w / 2, hangY - 40, .5f); threadLit = true; Sfx("burst"); t.rear = 1; t.fang = 1; shudder = 3; float lo = L0 + 30, hi = R0 - 30, gc = bead.cx;
            for (int wave = 0; wave < 2; wave++)
            {
                const float gap = 150; gc = Clamp(wave == 0 ? gc + Rand(-160, 160) : gc + (Rnd() < .5f ? -1 : 1) * Rand(200, 260), lo + 100, hi - 100); var xs = new List<float>(); for (float X = lo; X < hi; X += 66) if (X + 22 < gc - gap / 2 || X - 22 > gc + gap / 2) xs.Add(X + Rand(-5, 5)); float ft = FallTime(520, G15, G - CeilAt(cx) - 30); foreach (var X in xs) { float c = CeilAt(X); Warn(X - 22, c + 6, 44, G - c - 6, .95f + ft * speedMul); g.Add(new Swell(this, X, c + 2, .95f / speedMul, null)); }
                fx.Ring(gc, G - 20, 60, 20, .9f, Palette.Moon); yield return .95f; foreach (var X in xs) Fire(X, CeilAt(X) + 14, 0, 520, Tear(10, G15, false)); Sfx("drop"); Shake(4); yield return ft * speedMul + .25f;
            }
            Sfx("whip"); Shake(6); burnt = true; threadLit = falling = false; threadK = 0; var a = Spinneret; fx.Spark(a.x, a.y, 24, Fire_, 420, -1.57f, TAU, .2f, .6f); t.rear = -.6f; yield return .3f; t.curl = .6f; t.fang = 0; Warn(cx - 118, G - 60, 236, 60, FallTime(100, 3200, FloorTop - y) * speedMul + .02f); yield return FallDown(100, 3200);
            t.crouch = 1; t.rear = 0; Sfx("slam"); Shake(11, .5f); g.cam.Kick(0, 7); g.HitStop(.06f); Splash(cx - 70, 16, 380); Splash(cx + 70, 16, 380); fx.Bits(Face.x, Face.y, 16, Palette.Bone, 420); fx.Ring(cx, G - 10, 20, 260, .5f, Palette.Candle); t.open = 1; yield return 1.4f; t.open = t.crouch = t.flare = 0; noStagger = false; yield return .2f;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit"); Shake(6); fx.Spark(cx, y + 40, 14, Palette.Candle, 360); t.open = 1; if (y < FloorTop - 2) { threadK = 0; t.curl = .5f; t.rear = -.5f; yield return FallDown(0, 3000); t.rear = 0; Sfx("slam"); Shake(7); Splash(cx, 22, 300); } t.crouch = 1; yield return cfg.staggerTime; stunned = false; t.open = t.crouch = 0; yield return .25f;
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
            if (rig == null) return; var now = (Vector2)tr.position; var moved = now - wasAt; wasAt = now; if (moved.sqrMagnitude > 4) moved = default; bool asleep = mode == "dormant", dying = mode == "dying"; float s = Side, melt = p.sink; body.localScale = Vector3.Scale(body.localScale, new Vector3(1 - melt * .3f, Max(.04f, 1 - melt * .97f), 1)); rig.root.gameObject.SetActive(!sunk);
            rig.root.localRotation = Quaternion.Euler(0, 0, rot * Mathf.Rad2Deg * s); var piv = new Vector3(0, 2.2f, 0); rig.root.localPosition = piv - rig.root.localRotation * piv + Vector3.right * (shudder > 0 ? Sin(age * 70) * .07f : 0);
            // head and body
            float nod = p.curl * (1 - p.tuck) * 5 + p.open * 15 - p.rear * 7 + Sin(age * 1.7f) * 1.4f - rig.look.y * 5, tw = Quaternion.identity.z; var hr = Quaternion.Euler(0, 0, nod); var br = Quaternion.Euler(0, 0, lean); foreach (var q in head_) { var v = Turn((Vector2)q.localPosition - Neck, nod) + Neck + new Vector2(-p.lunge * .62f, p.open * .06f * (1 - p.curl) - p.open * p.curl * .2f + p.rear * .14f + (dying ? p.tuck * 1.3f : 0)); q.localPosition = v; q.localRotation = hr * q.localRotation; }
            foreach (var l in new[] { body_, head_ }) foreach (var q in l) { q.localPosition = Up(q.localPosition); q.localRotation = br * q.localRotation; } float fa = p.fang * 24 + (tele > 0 ? Sin(age * 38) * 3 : 0); rig["fanga"].localRotation *= Quaternion.Euler(0, 0, -fa - 4); rig["fangb"].localRotation *= Quaternion.Euler(0, 0, fa + 4);
            float breath = 1 + Sin(age * 2.2f) * .012f; rig["bulb"].localScale = new Vector3(breath, 1 / breath, 1); float open = asleep ? .1f : Mathf.Clamp01(wake) * (1 - p.open * .55f); foreach (var n in new[] { "eye1", "eye2" }) { var e = rig[n]; e.localScale = new Vector3(e.localScale.x * (1 + p.flare * .12f), e.localScale.y * Mathf.Max(.1f, open) * (1 + p.flare * .12f), 1); } rig.Sprite("eyes.glow").color = Color.white.A(open * (tele > 0 || p.flare > .5f ? 1 : .45f));
            rig.Sprite("brow").color = Color.Lerp(new Color(.25f, .15f, .2f), Color.white, open); rig.Sprite("crack").enabled = phase >= 2 && phase < 3; rig.Sprite("hole").enabled = phase >= 3; var ck = rig.Sprite("cracks.glow"); ck.enabled = phase >= 3; ck.color = Color.white.A((dying ? Mathf.Clamp01(1 - p.tuck) : 1) * (.75f + .25f * Sin(age * 8)));
            // candles: how many are lit tells how angry she is, and they gutter when she is open
            for (int i = 0; i < 10 && phase >= 3; i++) { var c = rig["c" + i]; c.localScale = new Vector3(1.04f, .8f, 1); } for (int i = 0; i < 13; i++) { bool lit = asleep ? i is 2 or 8 : dying ? false : i >= 10 ? wake > .8f : phase >= 2 && kindled || i % 3 != 1; glowing[i] = Mathf.MoveTowards(glowing[i], lit ? 1 : 0, dt * (dying ? .5f + i * .12f : 3)); float k = Big[i] * glowing[i] * (1 + Sin(age * 13 + i * 2.1f) * .08f + p.flare * .5f + (phase >= 3 ? .3f : 0)) * (1 - p.open * .5f); var f = flames[i]; f.gameObject.SetActive(k > .03f); f.localScale = new Vector3(k * (1 - Sin(age * 17 + i) * .06f), k * (1 + Sin(age * 21 + i * 3) * .09f), 1); f.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(moved.x / Max(dt, .008f) * 1.6f, -38, 38) + Sin(age * 5 + i) * 5); }
            // eight legs: planted feet stay where they are and step after her
            bool stand = p.curl < .25f && p.tuck < .25f && melt < .1f && !falling; for (int i = 0; i < 8; i++)
            {
                var want = Want(i); bool plant = stand && !(i % 4 == 0 && claw != null); float lift = 0; if (!plant) { step[i] = 0; foot[i] = Vector2.Lerp(foot[i], want, U.Damp(i % 4 == 0 && claw != null ? clawFast ? 48 : 13 : 11, dt)); } else
                {
                    foot[i].x -= moved.x * s; foot[i].y = Mathf.MoveTowards(foot[i].y, 0, dt * 30); from[i].x -= moved.x * s; float off = Abs(want.x - foot[i].x), thr = .7f + i * 7 % 5 * .16f; if (step[i] > 0) { step[i] -= dt / (off > 2 ? .07f : .12f); float k = Mathf.Clamp01(1 - step[i]); foot[i] = Vector2.Lerp(from[i], want, k * k * (3 - 2 * k)); lift = Sin(k * PI) * .75f; } else if (off > thr && (step[(i + 4) % 8] <= 0 || off > 1.8f)) { step[i] = 1; from[i] = foot[i]; } if (off > 4) { foot[i] = want; step[i] = 0; }
                }
                Leg(i, Up(HipOf(i)), foot[i] + new Vector2(0, lift));
            }
            if (claw != null && clawFast) sweep.Add(rig.root.TransformPoint(foot[0] + new Vector2(.25f, .3f)), age); sweep.Draw(age, Color.white);
            // her thread
            bool line = threadK > .02f && !burnt || threadLit; silk.enabled = line; if (line) { var a = (Vector2)rig.root.TransformPoint(Up(new Vector2(Lerp(4.5f, .9f, p.tuck), Lerp(3.1f, 4.6f, p.tuck)))); var top = anchor != null ? (Vector2)U.W(anchor.Value.x, anchor.Value.y) : (Vector2)U.W(a.x * 32, CeilAt(a.x * 32)); top = Vector2.Lerp(a, top + new Vector2(0, .3f), threadK); for (int i = 0; i < 10; i++) { float k = i / 9f; sp[i] = Vector2.Lerp(top, a, k) + new Vector2(Sin(k * 9 + age * 26) * .05f * Sin(k * PI) * (tele > 0 ? 2 : .5f), 0); } silk.SetPositions(sp); silk.startColor = silk.endColor = threadLit ? new Color(1, .62f, .3f) : Color.white; }
            // the puddle she becomes
            pool.enabled = melt > .06f || sunk; if (pool.enabled) { float k = sunk ? 1 : Mathf.Clamp01(melt * 1.2f); pool.transform.position = new Vector3(now.x, U.W(0, groundY).y - .1f, 0); float wob = Sin(age * 7) * .05f; pool.transform.localScale = new Vector3((.55f + .45f * k) * (1 + wob) * s, (.4f + .75f * k) * (1 - wob) * (shudder > 0 && sunk ? 1.25f + Sin(age * 50) * .12f : 1), 1); pool.color = Color.white.A(Mathf.Clamp01(k * 3)); }
        }
        void Leg(int i, Vector2 H, Vector2 F)
        {   // two bones, knee up
            float a = LF[i % 4], b = LT[i % 4]; var d = F - H; float L = Mathf.Max(.01f, d.magnitude), l = Mathf.Clamp(L, b - a + .05f, a + b - .03f); d /= L; float m = (a * a - b * b + l * l) / (2 * l), hh = Mathf.Sqrt(Mathf.Max(0, a * a - m * m)), s = i % 4 < 2 ? -1 : 1; var N = H + d * m + new Vector2(-d.y, d.x) * hh * s; var T = H + d * l; if (N.y < .4f) N.y = .4f;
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
