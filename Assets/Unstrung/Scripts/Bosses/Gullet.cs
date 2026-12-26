using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// Gullet, the Cistern Leviathan: a long blind thing out of deep water, all beak and corset bones. It hunts by a light on a stalk,
    /// and when it starts to lose it bleeds its ink into the whole pool. The head drives a path; the body follows it exactly.
    [BossId("gullet")]
    public class Gullet : Boss
    {
        const int N = 48; const float D = 1 / 60f, Len = 680, SP = Len / (N - 1); struct Dot { public float x, y, t, f; }
        // the room: W is the water's top (or the floor, in a dry arena)
        readonly float mx, floor, poolL, poolR, baseSpeed; float W, deep; readonly bool wet;
        // the eel
        float hx, hy, ha = Mathf.PI, flipK = -1, jaw, jawTo, pouch, pouchTo, open, openK, bulge, prevHy, prevTail, ox, oy, oa; bool dazed, holdPath, sky, roared; int lead, flip = -1; float? aim; Vector2? look2; Vector2 dieAt; readonly List<Dot> path = new List<Dot>(); readonly Dot[] seg = new Dot[N], old = new Dot[N];
        class Tail { public float x, rise, ang, lure; public int dir; public bool harm, stalk; } Tail tail; bool lureLive, lureStruck; float tailK, lureK; /// The back's half width, and how far the cage of stays hangs under it (rib() in the art).
        static float Rad(float u) => 12 * Mathf.Pow(Max(0, 1 - u), .5f) + 3; static float Ribs(float u) => 62 * Mathf.Pow(Max(0, Sin(PI * Mathf.Pow(Mathf.Clamp01((u - .07f) / .6f), .72f))), .8f);
        class Jet { public Vector2 a, b; public float w; } Jet jet; class Slick { public float x0, x1, warn, life, t; public SpriteRenderer r; } readonly List<Slick> slicks = new List<Slick>(); class Rip { public float x, life, k, next; } readonly List<Rip> rips = new List<Rip>();
        // the Black Tide
        bool tide; float tideX, tideR, tideA; readonly List<Vector2Int> inked = new List<Vector2Int>();

        public Gullet(Game g, Marker m) : base(g, m, new BossCfg { id = "gullet", music = "boss_gullet", w = 90, h = 70, air = true, noPhysics = true, glints = 170, introTime = 2.4f, staged = true, meet = 6.5f, stagger = 70, staggerWindow = 2.4f, staggerTime = 1.5f })
        {
            if (dead) return; faceTurns = false; float px0 = room.PxW / 2, G = groundY, top = float.NaN; for (int i = 1; i < 8; i++) { float X = arena.x + arena.w * i / 8; for (float Y = arena.y + 16; Y < arena.y + arena.h; Y += 32) if (Room.Liquid(room.AtPx(X, Y))) { float T = Mathf.Floor(Y / 32) * 32; top = float.IsNaN(top) ? T : Max(top, T); break; } }
            floor = GroundAt(px0, G - 40); wet = !float.IsNaN(top) && top < floor - 40; W = wet ? top : floor; groundY = W; float l = px0, r = px0, y1 = W - 144, up = W - 8; while (l > arena.x && !room.Blocked(l - 4, y1, 4, 4)) l -= 4; while (r < arena.x + arena.w && !room.Blocked(r, y1, 4, 4)) r += 4; while (up > arena.y && !room.Blocked(px0 - 2, up - 4, 4, 4)) up -= 4;
            arena = new Box(l, up, r - l, Max(W - up, (wet ? floor : W + 120) - up)); mx = l + (r - l) / 2; poolL = l; poolR = r; if (wet) { l = r = mx; while (l > arena.x && Room.Liquid(room.AtPx(l - 4, W + 16))) l -= 4; while (r < arena.x + arena.w && Room.Liquid(room.AtPx(r + 4, W + 16))) r += 4; poolL = Mathf.Floor(l / 32) * 32; poolR = Mathf.Ceil(r / 32) * 32; trigger = new Box(poolL + 40, arena.y, poolR - poolL - 80, arena.h); }
            deep = wet ? W + Min(116, (floor - W) * .66f) : floor + 100; baseSpeed = speedMul; hx = mx - 120; hy = wet ? floor - 40 : deep; prevHy = prevTail = hy; for (int k = 0; k < 170; k++) path.Add(new Dot { x = hx + k * 5 - Max(0, k - 60) * 2.2f, y = hy - (wet ? (1 - Cos(k * .075f)) * 15 : 0), t = -9, f = -1 }); Layout(); Sync(); ox = hx; oy = hy; oa = ha; seg.CopyTo(old, 0); Build(); Pipes_();
        }
        float GroundAt(float X, float Y) { for (int ty = Max0(Y / 32); ty < room.h; ty++) if (room.Blocked(X - 2, ty * 32 + 2, 4, 4)) return ty * 32; return room.PxH - 32; } static int Max0(float v) => Mathf.Max(0, Mathf.FloorToInt(v));

        // ================================================================= where things are
        bool Shore(float X) => wet && (X < poolL - 2 || X > poolR + 2); bool OnShore => Shore(bead.cx); int Side => bead.cx < mx ? -1 : 1; float Edge(int s) => s < 0 ? poolL : poolR; float End(int s) => s < 0 ? arena.x + 64 : arena.x + arena.w - 64; float ShoreY(int s) => wet ? GroundAt(Edge(s) + s * 40, (W0 > 0 ? W0 : W) - 40) : W; float Base(float X) => Shore(X) ? ShoreY(X < mx ? -1 : 1) : W; float Pool(float X, float m = 70) => Clamp(X, poolL + m, poolR - m);
        /// The ground Bead is using: a plank high over the pool counts.
        float Feet() { float b = Base(bead.cx), y1 = bead.m.b.y + bead.m.b.h; if (y1 > b - 70) return b; var p = room.OnewayLanding(bead.cx - 4, 8, y1 - 4, b); return p ?? b; }
        Vector2 Mouth => new Vector2(hx + Cos(ha) * 84, hy + Sin(ha) * 84 + 8); bool Out => hy < Base(hx) - 6; float Ap(float v, float to, float rate) => v + (to - v) * Min(1, rate * D);
        void Sync() { x = hx - 45; y = hy - 35; w = 90; h = 70; if (inPipe || sky || drained) { x = Clamp(x, arena.x, arena.x + arena.w - w); y = Clamp(y, arena.y, floor0 - h); } }   // in the pipes: its place in the hall is the mouth it left by
        void Trail(float a) { path.Clear(); for (int k = 0; k < 170; k++) path.Add(new Dot { x = hx - Cos(a) * k * 5, y = hy - Sin(a) * k * 5, t = anim, f = flipK }); }
        void Layout()
        {
            var h0 = new Dot { x = hx, y = hy, t = anim, f = flipK }; int back = 0; float near = 1e9f; for (int j = 0; j < 30 && j < path.Count; j++) { float q = Hypot(hx - path[j].x, hy - path[j].y); if (q < near) { near = q; back = j; } } if (back > 0) path.RemoveRange(0, back);   // drawing back pulls the neck in along itself
            if (path.Count == 0 || Hypot(hx - path[0].x, hy - path[0].y) >= 3) path.Insert(0, h0); else path[0] = h0; if (path.Count > 440) path.RemoveRange(440, path.Count - 440);
            // a neck folded back on itself opens out again
            if (!holdPath) { float a = 0; int cut = 0; for (int j = 1; j < path.Count && a < 420; j++) { a += Hypot(path[j].x - path[j - 1].x, path[j].y - path[j - 1].y); if (a > 60 && a > 1.45f * Hypot(path[j].x - hx, path[j].y - hy)) cut = j; } if (cut > 1) for (int j = 1; j < cut; j++) { var q = path[j]; float k = j / (float)cut; q.x = Ap(q.x, Lerp(hx, path[cut].x, k), 9); q.y = Ap(q.y, Lerp(hy, path[cut].y, k), 9); path[j] = q; } }
            // what trails behind lets go after a moment and lays itself out along the deep; the neck keeps its pose
            if (!holdPath && mode != "dormant") { float a = 0, ax = hx, a0 = 0; int dir = flip < 0 ? 1 : -1; for (int j = 1; j < path.Count; j++) { var q = path[j]; var o = path[j - 1]; a += Hypot(q.x - o.x, q.y - o.y); if (a < 240) { if (lead != 0 && q.f != lead) { q.f = Mathf.MoveTowards(q.f, lead, D * 14); path[j] = q; } ax = q.x; a0 = a; if (j > 3 && lead == 0) dir = q.x > hx + 30 ? 1 : q.x < hx - 30 ? -1 : dir; continue; } if (q.y < deep - 6 && anim - q.t > .9f || q.f * flip < .9f && anim - q.t > .25f) q.t = -99; if (q.t == -99) { q.f = Mathf.MoveTowards(q.f, flip, D * 9); float X = Clamp(ax + dir * (j * 4.4f - a0 * .6f), arena.x + 40, arena.x + arena.w - 40), dx = X - q.x, dy = deep - q.y, dd = Hypot(dx, dy), st = 300 * D; if (dd <= st) { q.x = X; q.y = deep; if (q.f == flip) q.t = 0; } else { q.x += dx / dd * st * .8f; q.y += dy / dd * st; } path[j] = q; } } }
            float need = 26, acc = 0; int n = 0; for (int j = 1; j < path.Count && n < N; j++) { var a = path[j - 1]; var b = path[j]; float d = Hypot(b.x - a.x, b.y - a.y); while (d > 0 && acc + d >= need && n < N) { float k = (need - acc) / d; seg[n++] = new Dot { x = Lerp(a.x, b.x, k), y = Lerp(a.y, b.y, k), f = Lerp(a.f, b.f, k) }; need += SP; } acc += d; } for (; n < N; n++) { if (n < 2) { seg[n] = h0; seg[n].x -= (n + 1) * 4 * flip; continue; } var q = seg[n - 1]; float dx = q.x - seg[n - 2].x, dy = q.y - seg[n - 2].y, d = Max(.1f, Hypot(dx, dy)); q.x += dx / d * SP; q.y += dy / d * SP; seg[n] = q; }
            // the head looks along its path unless a move aims it; then the neck bends to suit
            float want = aim ?? (wet && !holdPath && mode != "dormant" && hy > deep - 24 ? flip > 0 ? 0 : PI : Atan2(hy - seg[1].y, hx - seg[1].x)); ha += Mathf.DeltaAngle(ha * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (aim != null ? .22f : .5f); for (int i = 0; i < 9; i++) { float k = i / 9f, q = 26 + i * SP; k = k * k * (3 - 2 * k); seg[i].x = Lerp(hx - Cos(ha) * q, seg[i].x, k); seg[i].y = Lerp(hy - Sin(ha) * q, seg[i].y, k); }
            // a spine has no corners: ease the bends out, never moving the neck or the very tip
            for (int pass = 0; pass < 22; pass++) { var a = seg[0]; for (int i = 1; i < N - 1; i++) { var q = seg[i]; var z = seg[i + 1]; var keep = q; q.x = (a.x + q.x * 2 + z.x) / 4; q.y = (a.y + q.y * 2 + z.y) / 4; a = keep; seg[i] = q; } }
            // and it is never straight: a slow wave runs down it, wide in the deep and tighter in the air
            for (int i = 7; i < N; i++) { var q = seg[i]; var o = seg[i - 1]; float dx = q.x - o.x, dy = q.y - o.y, d = Max(.1f, Hypot(dx, dy)), u = i / (N - 1f), amp = (q.y > W + 20 ? 19 : 10) * Mathf.SmoothStep(0, 1, (i - 7) / 16f) * (1 - .35f * u) * Sin(i * .33f - anim * (mode == "dormant" ? .8f : 2.6f)); wavy[i] = new Vector2(-dy / d, dx / d) * amp * (q.f < 0 ? -1 : 1); } for (int i = 7; i < N; i++) { seg[i].x += wavy[i].x; seg[i].y += wavy[i].y; }
            float c = Cos(ha); if (lead != 0) flip = lead; else if (c > .2f) flip = 1; else if (c < -.2f) flip = -1; flipK = Mathf.MoveTowards(flipK, flip, D * 16);
        }
        readonly Vector2[] wavy = new Vector2[N];
        void TailPts(float[] X, float[] Y)
        {   // 0 and 1 are under the surface, the last is the lure
            float L = 235 * tail.rise, by = W + 10, tx = tail.x + Sin(tail.ang) * L, ty = by - Cos(tail.ang) * L, kx = tail.x + Sin(tail.ang * .5f) * L * .55f - tail.dir * 20 * tail.rise, ky = by - Cos(tail.ang * .5f) * L * .55f; X[0] = tail.x + tail.dir * 14; Y[0] = W + 96; X[1] = tail.x + tail.dir * 6; Y[1] = W + 52; for (int i = 0; i <= 10; i++) { float k = i / 10f, m = 1 - k; X[i + 2] = m * m * tail.x + 2 * m * k * kx + k * k * tx; Y[i + 2] = m * m * by + 2 * m * k * ky + k * k * ty; float sw = Sin(k * 6.283f + .4f) * (tail.stalk ? 7 : 13) * tail.rise * Max(0, Cos(tail.ang)); X[i + 2] += sw * tail.dir * Cos(tail.ang); Y[i + 2] += sw * tail.dir * Sin(tail.ang); }
        }
        readonly float[] tX = new float[13], tY = new float[13];
        Vector2 Lure() { TailPts(tX, tY); return new Vector2(tX[12], tY[12]); } static readonly List<Box> none = new List<Box>();

        /// Skull, lower jaw, the back and the cage under it, wherever they are out of the water; the whip when it stands; the light when it is offered.
        protected override IEnumerable<Box> Shape()
        {
            if (dead || away || mode != "fight") yield break; foreach (var q in Limb("skull", .8f, .1f, -3.9f, .12f, 13)) if (Dry(q)) yield return q; foreach (var q in Limb("jaw", -.6f, -.25f, -4.6f, -.05f, 10)) if (Dry(q)) yield return q; var c = new Box(hx - 21, hy - 21, 42, 42); if (Dry(c)) yield return c;
            for (int i = 1; i < N - 3; i += 2) { var s = seg[i]; var d = new Vector2(seg[i - 1].x - seg[i + 1].x, seg[i - 1].y - seg[i + 1].y).normalized; float u = i / (N - 1f), rib = Ribs(u) * .6f, r = Rad(u) + rib * .5f, f = Mathf.Sign(s.f); var q = new Box(s.x - d.y * f * rib * .5f - r, s.y + d.x * f * rib * .5f - r, r * 2, r * 2); if (q.y > arena.y - 60 && Dry(q)) yield return q; }
            if (tail == null || tail.rise < .2f) yield break; TailPts(tX, tY); if (!tail.stalk) for (int i = 2; i < 13; i++) { float r = i > 11 ? 18 : 15 - i * .7f; var q = new Box(tX[i] - r, tY[i] - r, r * 2, r * 2); if (Dry(q)) yield return q; } if (lureLive) yield return new Box(tX[12] - 26, tY[12] - 26, 52, 52);
        }
        bool Dry(Box q) => q.y + q.h / 2 < Base(q.x + q.w / 2) - 2; protected override bool Solid => !stunned && !away && open < .4f && (tail == null || tail.harm);
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || away || mode != "fight") return; if (lureLive && tail != null) { var q = Lure(); if (Hypot(bead.cx - q.x, bead.cy - q.y) < 100) lureStruck = true; } fx.Bits(bead.cx + bead.m.facing * 36, bead.cy, 4, Css("#c9ad9f"), 260); base.Hurt(open > .4f ? dmg * 1.45f : dmg * 1.05f, dir, src);
        }

        // ================================================================= hooks
        // The arena's gates can be hopped over, so the doorways themselves are pinned shut while the fight lasts.
        readonly List<DynSolid> seals = new List<DynSolid>(); readonly List<GameObject> sealPins = new List<GameObject>();
        void Seal()
        {
            foreach (var d in room.doors.Values) { if (d.room == null || d.x1 < 0) continue; var q = new Box(d.x0 * 32, d.y0 * 32, (d.x1 - d.x0 + 1) * 32, (d.y1 - d.y0 + 1) * 32); var s = new DynSolid { box = q }; room.dyn.Add(s); seals.Add(s); float len = q.h / 32; for (int i = 0; i < 2; i++) { var r = Art.Put(g.actors, "prop/gate.pin", Art.Fill - 2, U.W(q.x + 8 + i * 16, q.y + q.h) + new Vector3(0, len + .45f, 0)); r.transform.localScale = new Vector3(.62f, (len + .7f) / 3.33f, 1); sealPins.Add(r.gameObject); } }
        }
        void Unseal() { foreach (var s in seals) room.dyn.Remove(s); seals.Clear(); foreach (var o in sealPins) if (o) Kit.Kill(o); sealPins.Clear(); }

                public override void Step(float dt)
        {
            ox = hx; oy = hy; oa = ha; seg.CopyTo(old, 0); base.Step(dt); if (mode is "intro" or "fight" or "dying") g.cam.foe = look2 ?? new Vector2(hx, Min(hy, W + 20)); if (mode == "dying") Dying(dt);
        }
        protected override void Think(float dt)
        {
            Animate(dt); var hb = bead.Hurtbox; if (jet != null) { var m = Mouth; jet.a = m; if (Seg(bead.cx, bead.cy, jet.a, jet.b) < jet.w / 2 + 9) { int s = bead.cx < jet.a.x ? -1 : 1; hits.Add(new Box(hb.x - s * 6, hb.y, hb.w, hb.h)); } }
            foreach (var s in slicks) if (s.warn <= 0 && s.life > 0) hits.Add(new Box(s.x0, wet ? W - 10 : W - 16, s.x1 - s.x0, wet ? floor - W + 10 : 16));
            // once the pool is ink, a wash of it must set Bead down on stone or on a plank, never in the ink
            if (tide) { var q = bead.safe; if (q.x < arena.x + 70 && q.y > W - 60 || q.x > arena.x + arena.w - 90 && q.y > W - 60 || q.y > W - 26 && !Shore(q.x + 12)) { int s = q.x + 12 < mx ? -1 : 1; bead.safe = new Vector2((Edge(s) + End(s)) / 2 - 12, ShoreY(s) - bead.m.b.h); } }
        }
        static float Seg(float X, float Y, Vector2 a, Vector2 b) { var d = b - a; float k = Mathf.Clamp01(Vector2.Dot(new Vector2(X, Y) - a, d) / Max(1, d.sqrMagnitude)); return (new Vector2(X, Y) - (a + d * k)).magnitude; }
        protected override void OnPhase(int p) { speedMul = baseSpeed * (1 + .08f * (p - 1)); Interrupt(p == 3 && wet ? BlackTide() : p == 2 && wet ? Drain() : Wrath(p == 3)); Chain("pipes"); }
        protected override void OnInterrupt() { if (away || inPipe) { bool gone_ = away || hx < arena.x + 30 || hx > arena.x + arena.w - 30 || hy < arena.y; away = inPipe = false; if (gone_) { hx = Pool(bead.cx < mx ? bead.cx + 300 : bead.cx - 300, 160); hy = deep; Trail(bead.cx < hx ? PI : 0); } } tail = null; jet = null; lureLive = sky = holdPath = noStagger = false; look2 = null; aim = null; lead = 0; dazed = false; open = pouchTo = jawTo = 0; tele = 0; }
        protected override void OnDeath() { OnInterrupt(); foreach (var s in slicks) s.life = Min(s.life, 0); dieAt = new Vector2(Pool(hx, 120), 0); lead = seg[16].x > hx ? -1 : 1; holdPath = false; for (int j = 0; j < path.Count; j++) { var q = path[j]; q.t = -9; path[j] = q; } if (hy < arena.y) { hx = dieAt.x; hy = deep; Trail(-PI / 2); } jawTo = 1; g.cam.focus = new Vector2(dieAt.x, W - 110); g.cam.focusZoom = .8f; }
        void Dying(float dt)
        {   // rears, thrashes, and falls across the surface; the ink thins out
            float k = dieT, tx = dieAt.x + Sin(k * 9) * 34 * Max(0, 1 - k / 1.6f), ty = k < .9f ? W - 240 : W - 240 + Min(1, (k - .9f) / .9f) * 225; hx = Ap(hx, tx, 5); hy = Ap(hy, ty, 5); aim = k < .9f ? -PI / 2 + (.35f + .35f * Sin(k * 13)) * flip : flip > 0 ? .12f : PI - .12f; if (k > 1.2f) { jawTo = .5f; dazed = true; } Unink(6); Animate(dt);
        }
        protected override void OnFinish() { Unseal(); Unink(99999); g.cam.focus = null; if (drained) { drained = false; W = groundY = W0; deep = W + Min(116, (floor - W) * .66f); } foreach (var q in holes) q.gush = 0; for (int i = 0; i < N; i += 2) { fx.Bits(seg[i].x, seg[i].y, 4, Css(i % 4 == 0 ? "#5d3a6e" : "#ecd9bd"), 300); fx.Fluff(seg[i].x, seg[i].y, 2, Palette.Cotton, 200); } g.hud.Banner("The leviathan comes undone", "Its lamp goes on swinging for a while."); }
        public override void Gone() { Unseal(); Unink(99999); if (g.cam.focus != null && mode == "dying") g.cam.focus = null; foreach (var o in made) if (o) Kit.Kill(o); foreach (var s in slicks) if (s.r) Kit.Kill(s.r.gameObject); foreach (var p in pics) if (p.r) Kit.Kill(p.r.gameObject); foreach (var m in mats) if (m) Kit.Kill(m); foreach (var m in meshes) if (m) Kit.Kill(m); }

        protected override IEnumerator Staggered()
        {   // limp, chin on the surface, or beached on Bead's shore
            stunned = true; Sfx("bossHit", 1.4f); Shake(7); g.SlowMo(.3f, .3f); fx.Spark(hx, hy, 14, Palette.Moon, 420); fx.Bits(hx, hy, 14, Css("#c9ad9f"), 380); if (hy < arena.y) { hx = Pool(bead.cx, 140); hy = arena.y - 20; Trail(PI / 2); } bool sh = OnShore; int s = Side; float X = sh ? Edge(s) + s * 64 : Pool(hx + flip * 50, 170), Y = sh ? ShoreY(s) - 34 : W - 20; int d = sh ? s : flip; jawTo = .75f; dazed = true; lead = d; aim = d > 0 ? .1f : PI - .1f; yield return Curve(X - d * 70, Max(Y - 70, hy), X, Y, 1500); Shake(4); if (!sh) Splash(X, 1); jawTo = .45f;
            for (float t = 0; t < cfg.staggerTime; t += D) { hx += Sin(t * 5) * .4f; hy = Y + Sin(t * 3) * 3; aim = d > 0 ? .1f + .05f * Sin(t * 2.4f) : PI - .1f - .05f * Sin(t * 2.4f); yield return null; } dazed = false; jawTo = 0; stunned = false; yield return .25f; aim = null; lead = 0; yield return Curve(X + d * 30, Y + 20, X - d * 90, deep, 700);
        }

        // ================================================================= the pipes
        class Hole { public SpriteRenderer back, front; public int kind; public Vector2 at; public float knock, gush; } readonly List<Hole> holes = new List<Hole>(); bool away, drained, inPipe; float W0, floor0, knockT = 2, lit = 1; readonly float[] on = new float[10]; float lureOn = 1; readonly List<SpriteRenderer> walls = new List<SpriteRenderer>(); float wallA; SpriteRenderer plug; float plugT = -1;
        void Pipes_()
        {
            W0 = W; floor0 = floor; if (!wet) return; float py = Max(arena.y + 150, W - 330); foreach (int k in new[] { -1, 1, 0 }) { string n = k == 0 ? "drain" : "pipe"; var at_ = k == 0 ? new Vector2(mx, arena.y) : new Vector2(k < 0 ? arena.x : arena.x + arena.w, py); var h_ = new Hole { kind = k, at = at_ }; h_.back = Art.Put(g.actors, "boss/gullet." + n, Art.Fill - 9, U.W(at_.x, at_.y)); h_.front = Art.Put(g.actors, "boss/gullet." + n + ".front", Art.Fill - 1, U.W(at_.x, at_.y)); if (k > 0) { h_.back.transform.localScale = h_.front.transform.localScale = new Vector3(-1, 1, 1); } made.Add(h_.back.gameObject); made.Add(h_.front.gameObject); holes.Add(h_); }
            for (int i = 0; i < 5; i++) { var r = Art.Put(g.actors, "boss/gullet.wall", Art.Fill - 12, U.W(poolL + (i + .5f) * (poolR - poolL) / 5, W)); r.transform.localScale = new Vector3((poolR - poolL) / 5 / 320 * 1.004f, (floor - W) / 32 / 5.2f, 1); r.enabled = false; walls.Add(r); made.Add(r.gameObject); } plug = Art.Put(g.actors, "boss/gullet.plug", Art.Fill - 7, default); plug.enabled = false; made.Add(plug.gameObject); for (int i = 0; i < 10; i++) on[i] = 1;
        }
        Hole Mouth_(int k) => holes.Find(q => q.kind == k); Vector2 Lip(Hole q) => q.kind == 0 ? q.at + new Vector2(0, 112) : q.at + new Vector2(-q.kind * 114, 0);
        void PipeStep(float dt)
        {
            foreach (var q in holes) { q.knock = Max(0, q.knock - dt); var j = q.knock > 0 ? new Vector2(Sin(clock * 70), Cos(clock * 83)) * 3.5f * Min(1, q.knock * 3) : Vector2.zero; q.back.transform.position = q.front.transform.position = U.W(q.at.x + j.x, q.at.y + j.y); var l = Lip(q); if (q.gush > 0) { q.gush -= dt; var c = tide || phase > 2 ? Css(Rnd() < .5f ? "#4e2f92" : "#2a1656") : Drop; for (int i = 0; i < 3; i++) fx.Bits(l.x + Rand(-10, 10), l.y + (q.kind == 0 ? 0 : Rand(-20, 60)), 1, c, q.kind == 0 ? 200 : 420, q.kind == 0 ? 1.57f : q.kind < 0 ? .5f : 2.64f, .5f, .36f, 1.3f); fx.Fluff(l.x - q.kind * Rand(0, 60), l.y + 40, 1, c, 300, q.kind == 0 ? 1.57f : q.kind < 0 ? .7f : 2.4f, .5f, .6f, .9f); } else if (Rnd() < .02f) fx.Spark(l.x, l.y + (q.kind == 0 ? 8 : 62), 1, Drop, 60, 1.57f, .3f, .08f, .9f); }
            wallA = Mathf.MoveTowards(wallA, W > W0 + 8 ? 1 : 0, dt * 1.5f); foreach (var r in walls) { r.enabled = wallA > .01f; r.color = Color.white.A(wallA); } if (plugT >= 0 && plug) { plugT += dt; plug.enabled = plugT < 1.6f; plug.color = Color.white.A(Mathf.Clamp01((1.6f - plugT) * 3)); }
        }
        void Knock(Hole q, float k = .5f) { q.knock = k; Sfx("bonkWall", .7f, .55f); var l = Lip(q); fx.Bits(l.x, l.y, 5, Css("#7a4a2c"), 160); }

        /// In at one wall and out at the other, through the whole hall: the pipe it will come from knocks twice first.
        IEnumerator Pipes()
        {
            int n = phase, s = bead.cx < mx ? 1 : -1; yield return Vanish();
            for (int i = 0; i < n; i++)
            {
                bool high = i == 2; var a = Mouth_(s); var b = Mouth_(-s); if (phase >= 3 && i == 1) a = Mouth_(0); var la = Lip(a); var lb = Lip(b); float bx = Clamp(bead.cx, arena.x + 330, arena.x + arena.w - 330), by = Clamp(bead.cy + 4, W0 - 250, W - 20), t0 = (bx - la.x) / (lb.x - la.x); t0 = Mathf.Clamp(Abs(lb.x - la.x) < 10 ? .5f : t0, .22f, .78f); if (a.kind == 0) t0 = .42f;
                // a bow hung between the two mouths that passes through where Bead is
                float m0 = 1 - t0; var P = new Vector2(bx, by); var c = (P - m0 * m0 * la - t0 * t0 * lb) / (2 * m0 * t0); Vector2 At_(float k) { float m = 1 - k; var v = m * m * la + 2 * m * k * c + k * k * lb; v.y = Min(v.y, drained ? W - 24 : floor - 34); return v; }
                float wt = i == 0 ? .95f : .7f; Knock(a); look2 = new Vector2(Lerp(la.x, bead.cx, .5f), Lerp(la.y, bead.cy, .4f)); for (int j = 0; j < 12; j++) { var u = At_(j / 12f); var v = At_((j + 1) / 12f); WarnLine(u.x, u.y, v.x, v.y, 78, wt); } g.After(.3f / speedMul, () => { if (mode == "fight") Knock(a, .4f); }); yield return wt;
                var from = a.kind == 0 ? la + new Vector2(0, -190) : la + new Vector2(a.kind * 190, 0); hx = from.x; hy = from.y; Trail(a.kind == 0 ? PI / 2 : a.kind < 0 ? 0 : PI); lead = lb.x > la.x ? 1 : -1; flipK = flip = lead; holdPath = sky = inPipe = true; away = false; jawTo = 1; Sfx("splash", 1.1f, .6f); Sfx("whip", 1, .7f); Shake(5, .3f); fx.Fluff(la.x, la.y, 10, Drop, 300, a.kind == 0 ? 1.57f : a.kind < 0 ? 0 : PI, 1, .4f);
                yield return To(la.x, la.y, 1500); float len = 0; for (int j = 0; j < 20; j++) len += (At_((j + 1) / 20f) - At_(j / 20f)).magnitude; float T = len / (1500 * speedMul); bool roar = false; for (float t = 0; t < T;) { t += D; var q = At_(Min(1, t / T)); hx = q.x; hy = q.y; if (!roar && t > T * t0 - .1f) { roar = true; Sfx("slash"); Shake(6, .3f); g.cam.Kick(-s * 4, 0); jawTo = .1f; if (hy > W - 40) Splash(hx, 1); } yield return null; }
                Knock(b, .7f); Sfx("splash", .8f, .7f); float bd = b.kind < 0 ? -1 : 1; yield return To(lb.x + bd * 900, lb.y, 1500); away = true; look2 = null; s = -s; if (b.kind == s) { } if (i < n - 1) yield return .12f;
            }
            yield return Flop();
        }
        /// Down through the floor and gone.
        IEnumerator Vanish() { look2 = null; if (!away) { if (hy < W) yield return Curve(hx + flip * 50, hy - 10, Pool(hx + flip * 90), deep, 900); lead = 0; holdPath = sky = true; yield return To(hx + flip * 60, deep + 60, 900); yield return To(hx + flip * 60, deep + 780, 1900); } sky = holdPath = true; away = inPipe = true; }
        /// It drops out of the drain in the vault, winded, and lies where Bead can reach it.
        IEnumerator Flop()
        {
            float X = Pool(Clamp(bead.cx + (bead.cx < mx ? 150 : -150), poolL + 150, poolR - 150), 150); int d = bead.cx < X ? -1 : 1; if (OnShore) d = Side; away = false; sky = holdPath = inPipe = false; hx = X - d * 210; hy = deep + 60; Trail(d > 0 ? 0 : PI); lead = d; Ripple(X - d * 60, .35f, 1.3f); yield return .3f; jawTo = .5f; yield return Curve(X - d * 90, W - 170, X, W - 22, 900); Splash(hx, 1); Shake(5, .2f); Sfx("slam", .8f); aim = d > 0 ? .08f : PI - .08f; open = 1; dazed = true; float y0 = hy; for (float t = 0; t < 1.75f; t += D) { hy = y0 + Sin(t * 5) * 3; jawTo = .3f + .14f * Sin(t * 9); yield return null; } dazed = false; open = jawTo = 0; aim = null; yield return Curve(hx + d * 60, W + 10, hx + d * 130, deep, 750); lead = 0; yield return .2f;
        }

        /// Out of the drain in the vault, held by its tail: it swings through the hall on a chalked arc, and at the end it hangs there with its tongue out.
        IEnumerator Hang()
        {
            var o = Lip(Mouth_(0)); int s = bead.cx < mx ? -1 : 1, n = 1 + phase; yield return Vanish(); Knock(Mouth_(0)); Ripple(mx, .4f, .8f); yield return .55f; const float top = 1.02f; float R = Reach_(o), a = s * top, r = 20; away = false; sky = holdPath = inPipe = true; lead = -s; flipK = flip = lead; Sfx("splash", 1, .6f); Sfx("rustle", 1.2f, .7f); Shake(4, .3f);
            for (float t = 0; t < .5f; t += D) { float k = Min(1, t / .5f); r = Lerp(20, R, k * k * (3 - 2 * k)); Dangle(o, a * k, r, 0); yield return null; } Dangle(o, a, R, 0);
            for (int i = 0; i < n; i++)
            {
                float a0 = a, a1 = -a, R0 = R; R = Reach_(o); float wt = i == 0 ? .75f : .55f; jawTo = .7f; tele = wt; Sfx("warn", .7f); for (int j = 0; j < 9; j++) { float p0 = Lerp(a0, a1, j / 9f), p1 = Lerp(a0, a1, (j + 1) / 9f); WarnLine(o.x + Sin(p0) * R, o.y + Cos(p0) * R, o.x + Sin(p1) * R, o.y + Cos(p1) * R, 76, wt); }
                for (float t = 0, T = wt / speedMul; t < T; t += D) { float k = t / T; Dangle(o, a0 * (1 + .07f * Sin(k * PI)), Lerp(R0, R, k), 0); yield return null; }
                Sfx("whip", 1.2f, .7f); lead = a1 > a0 ? 1 : -1; jawTo = 1; float D1 = .95f - .06f * phase; for (float t = 0; t < D1; t += speedMul * D) { float k = Min(1, t / D1), e = .5f - .5f * Cos(k * PI); a = Lerp(a0, a1, e); if (k > .55f) jawTo = .1f; Dangle(o, a, R, Sin(k * PI) * (a1 > a0 ? 1 : -1)); if (Rnd() < .3f) fx.Bits(hx, hy + 20, 1, Drop, 120, 1.57f, 1, .12f, .7f); yield return null; } a = a1; Sfx("slash", .7f); if (i % 2 == 1 && i < n - 1) yield return .25f;
            }
            // winded, head down beside Bead
            jawTo = .3f; open = 1; dazed = true; float want = Mathf.Clamp(Atan2(Pool(bead.cx, 120) - o.x, W - 60 - o.y), -.9f, .9f), Rl = Min(Len - 40, (W - 52 - o.y) / Max(.5f, Cos(want))); a = a % 7; for (float t = 0; t < 1.9f; t += D) { a = Ap(a, want, 4); R = Ap(R, Rl, 4); Dangle(o, a + Sin(t * 3) * .035f, R, 0); jawTo = .25f + .12f * Sin(t * 9); yield return null; } dazed = false; open = jawTo = 0;
            holdPath = sky = inPipe = false; lead = 0; float vy_ = 0; while (hy < deep) { vy_ += 2400 * D; hy += vy_ * D; yield return null; } Shake(3); yield return .25f;
        }
        float Reach_(Vector2 o) => Mathf.Clamp(Hypot(bead.cx - o.x, Min(bead.cy, W - 10) - o.y), 430, Len - 30);
        /// The body as a rope from the drain to the head, bowed against the swing.
        void Dangle(Vector2 o, float a, float r, float bow)
        {
            hx = o.x + Sin(a) * r; hy = o.y + Cos(a) * r; var h_ = new Vector2(hx, hy); var side = new Vector2(Cos(a), -Sin(a)); path.Clear(); int n = Mathf.Max(3, (int)(r / 6)); for (int k = 0; k <= n; k++) { float u = k / (float)n; var q = Vector2.Lerp(h_, o, u) - side * (bow * 58 * Sin(u * PI)); path.Add(new Dot { x = q.x, y = q.y, t = anim, f = lead != 0 ? lead : flip }); } for (int k = 1; k < 90; k++) path.Add(new Dot { x = o.x, y = o.y - k * 9, t = anim, f = lead != 0 ? lead : flip });
        }

        // ================================================================= before, and the entrance
        protected override void Idle(float dt)
        {
            if (knockT > 90) return; if (holes.Count > 0 && !dimmed) { dimmed = true; Mood("#6f94c8", .5f, .05f); } if ((knockT -= dt) <= 0) { knockT = Rand(2.4f, 4.5f); if (Abs(bead.cx - mx) < 1300 && holes.Count > 0) { var q = holes[(int)(Rnd() * 2.99f)]; q.knock = .45f; g.snd.Play("bonkWall", .4f, .5f, 0); g.After(.35f, () => { q.knock = .3f; g.snd.Play("bonkWall", .25f, .5f, 0); }); } }
            for (int i = 0; i < 10; i++) on[i] = i == 0 ? .8f : .25f; Animate(dt);
        }
        bool dimmed;
        protected override void OnStart() { Seal(); Chain("pipes"); Mood("#2c4470", .16f, .7f); side0 = bead.cx < mx ? 1 : -1; }
        int side0 = 1; Vector2 leapA;
        /// Dark. Then one light after another comes on under the water, and they are all one animal.
        protected override void IntroUpdate(float dt, float t)
        {
            bool Now(float a) => t >= a && t - dt < a; float lights = Met ? .05f : 1.0f, step = Met ? .05f : .25f, outAt = Met ? .75f : 4.1f, leap = Met ? .85f : 4.75f, air = 1.45f; int d = side0;
            if (t < outAt) { if (Now(dt * .5f) || t <= dt) { float hx0 = Clamp(bead.cx - d * 40, poolL + 130, poolR - 130); hx = hx0; hy = W + 74; path.Clear(); for (int k = 0; k < 170; k++) path.Add(new Dot { x = hx + d * k * 5, y = hy + Sin(k * .09f) * 16 * Min(1, k / 20f), t = 1e6f, f = -d }); lead = -d; flip = -d; flipK = -d; holdPath = true; } for (int i = 0; i < 10; i++) on[i] = 0; int lit_ = Mathf.FloorToInt((t - lights) / step); for (int i = 0; i < 10; i++) { int from = 9 - i; if (from <= lit_) on[i] = 1.6f + Max(0, 1 - (t - lights - from * step) * 3) * 1.6f; } lureOn = lit_ > 10 ? 1 : 0; for (int i = 0; i < 10; i++) if (Now(lights + i * step) && !Met) { g.snd.Play("bell", .22f, .5f + i * .045f, 0); Ripple(hx + d * (9 - i) * 57, .2f, .5f); } if (!Met && Now(lights + 11 * step)) g.snd.Play("bell", .4f, 1.1f, 0); hx -= d * dt * (t > lights + 10 * step ? 26 : 7); }
            else if (t < leap) { for (int i = 0; i < 10; i++) on[i] = 0; lureOn = 0; if (Now(outAt)) { g.snd.Play("tick", .5f, .6f, 0); leapA = new Vector2(Clamp(bead.cx, poolL + 330, poolR - 330), 0); holdPath = false; hx = leapA.x + d * 330; hy = deep + 40; Trail(d > 0 ? PI : 0); lead = -d; Mood("#1c2c4c", .07f, .2f); } }
            else if (t < leap + air) { float k = (t - leap) / air, ap = Min(300, W - arena.y - 110); hx = leapA.x + d * Lerp(300, -300, k); hy = W + 80 - 4 * k * (1 - k) * (ap + 80); jawTo = k > .1f && k < .7f ? 1 : 0; if (!roared && k > .12f) { roared = true; Reveal(); for (int i = 0; i < 10; i++) on[i] = 1; lureOn = 1; Mood("#d8ecff", 1.1f, .12f); Sfx("bossRoar", 1.3f, .8f); Sfx("splash", 1.3f, .6f); Shake(10, .9f); g.cam.Punch(1.2f); g.SlowMo(.35f, .35f); fx.Ring(hx, hy, 30, 420, .7f, Palette.Moon); foreach (var q in holes) q.knock = .8f; } }
            else { lead = 0; hx = Ap(hx, leapA.x - d * 420, 4); hy = Ap(hy, deep, 4); jawTo = 0; if (Now(leap + air + .1f)) { g.cam.focus = null; Wide(1.22f); Mood("#c4dcff", .92f, 1); } }
            if (t < leap + air) { g.cam.focus = new Vector2(Lerp(bead.cx, mx, .15f), W - (t < outAt ? 60 : 120)); g.cam.focusZoom = 1.02f; } Animate(dt);
        }

        // ================================================================= the plug, and the ink
        IEnumerator Drain()
        {
            if (drained || !wet) yield break; noStagger = true; hittable = false; float X = Pool(mx, 200); if (away) { away = false; sky = holdPath = inPipe = false; hx = X - 200; hy = deep; Trail(0); } if (hy > W + 10 || hy < arena.y) yield return To(Pool(hx, 160), deep, 1200); yield return Under(X - 60); look2 = new Vector2(X, W - 60); Sfx("rustle", 1.2f, .6f); jawTo = .8f; yield return To(X, floor - 34, 900); jawTo = 0; Sfx("clink", 1.2f, .5f); Shake(4, .6f); for (float t = 0; t < .55f; t += D) { hx = X + Sin(t * 40) * 5; hy = floor - 34 - 14 * Abs(Sin(t * 12)); yield return null; }
            plugT = 0; aim = -PI / 2; Sfx("burst", 1.4f, .6f); Sfx("bossRoar", 1.1f, .85f); Shake(12, 1.6f); g.cam.Punch(1); stage = 2; for (int i = 0; i < 7; i++) Pic("shard", hx + Rand(-30, 30), hy - 34, Rand(.7f, 1.1f), Rand(.5f, 1.1f)); int r0 = Mathf.RoundToInt(W / 32), r1 = Mathf.RoundToInt(floor / 32), c0 = Mathf.RoundToInt(poolL / 32), c1 = Mathf.RoundToInt(poolR / 32); Mood("#b9c8e0", .84f, 2); float y0 = hy;
            for (int r = r0; r < r1; r++) { Ripple(X, .3f, 1.8f); Ripple(X - 260, .25f, 1.1f); Ripple(X + 260, .25f, 1.1f); Sfx("splash", .9f, .55f + (r - r0) * .06f); for (float t = 0; t < .26f; t += D) { hy = Lerp(y0, W0 - 60, Min(1, (r - r0 + t / .26f) / 4f)); hx = X + Sin(t * 30) * 4; plug.transform.position = U.W(Mouth.x, Mouth.y + 60); plug.transform.localRotation = Quaternion.Euler(0, 0, Sin(clock * 9) * 16); fx.Fluff(X + Rand(-160, 160), W, 2, Drop, 200, 1.57f, 1, .4f, .6f); yield return null; } Carve(c0, r, c1 - c0, 1, ' '); W += 32; groundY = W; prevHy = prevTail = W + 50; }
            drained = true; deep = floor + 36; Sfx("slam", 1.2f, .6f); Carve(c0, r1 - 2, 3, 1, '='); Carve(c1 - 3, r1 - 2, 3, 1, '='); for (int i = 0; i < 12; i++) fx.Dust(poolL + 60 + i * (poolR - poolL - 120) / 11, W, 5, Css("#6a8296"), 200); aim = null; look2 = null; hittable = true; yield return Curve(X + 40, W0 - 100, X + 150, deep, 900); noStagger = false; yield return .3f;
        }
        /// The pool comes back as ink, out of the pipes; the lids of the drains float up to stand on.
        IEnumerator Refill()
        {
            if (!wet) yield break; int r0 = Mathf.RoundToInt(W0 / 32), r1 = Mathf.RoundToInt(floor / 32), c0 = Mathf.RoundToInt(poolL / 32), c1 = Mathf.RoundToInt(poolR / 32); foreach (var q in holes) { Knock(q, 1.4f); q.gush = 3.4f; } Sfx("burst", 1.2f, .6f); Shake(8, 1); Mood("#9a84f0", .62f, 2.4f);
            if (drained) { Carve(c0, r1 - 2, 3, 1, ' '); Carve(c1 - 3, r1 - 2, 3, 1, ' '); for (int r = r1 - 1; r >= r0; r--) { for (float t = 0; t < .24f; t += D) yield return null; Carve(c0, r, c1 - c0, 1, '~'); W -= 32; groundY = W; prevHy = prevTail = W + 50; Sfx("splash", .8f, .6f + (r1 - r) * .05f); Splash(mx + Rand(-300, 300), .7f); } W = groundY = W0; drained = false; deep = W + Min(116, (floor - W) * .66f); }
            foreach (int f in new[] { 4, 13, 22, 31, 40 }) { int tx = c0 + f; Carve(tx, r0 - 1, 6, 1, '='); fx.Fluff(tx * 32 + 96, W, 6, Drop, 200, -1.57f, 1, .3f); } Sfx("land", .8f);
        }

        // ================================================================= every frame
        void Animate(float dt)
        {
            PipeStep(dt); if (!inPipe) hx = Clamp(hx, arena.x + 30, arena.x + arena.w - 30); if (!sky) hy = Max(hy, arena.y + 40); jaw = Ap(jaw, jawTo, 14); pouch = Ap(pouch, pouchTo, 5); openK = Ap(openK, open, 8); bulge = Max(0, bulge - dt * 1.5f); tailK = Ap(tailK, tail != null && !tail.stalk ? 1 : 0, 9); lureK = Ap(lureK, tail?.lure ?? .3f, 10); Layout(); if (mode == "dormant") { Sync(); return; }
            if ((prevHy - W) * (hy - W) < 0 && hx > poolL - 20 && hx < poolR + 20) Splash(hx, Mathf.Clamp(Abs(hy - prevHy) / D / 1000, .45f, 1.25f)); prevHy = hy; var e = seg[N - 1]; if ((prevTail - W) * (e.y - W) < 0 && e.x > poolL && e.x < poolR && e.y > arena.y - 30) Splash(e.x, .4f); prevTail = e.y;
            for (int i = rips.Count - 1; i >= 0; i--) { var r = rips[i]; if ((r.life -= dt) <= 0) { rips.RemoveAt(i); continue; } if ((r.next -= dt) <= 0) { r.next = .17f; Pic("ripple", r.x, W - 1, .55f, r.k); } if (Rnd() < .3f * r.k) fx.Spark(r.x + Rand(-20, 20) * r.k, W - 2, 1, Drop, 200, -1.57f, .7f, .09f, .35f); }
            foreach (var s in slicks) { if (s.warn > 0) s.warn -= dt; else s.life -= dt; s.t += dt; } for (int i = slicks.Count - 1; i >= 0; i--) if (slicks[i].life < -.6f) { if (slicks[i].r) Kit.Kill(slicks[i].r.gameObject); slicks.RemoveAt(i); }
            if (tide && mode == "fight" && tideR < poolR - poolL) { tideR += 260 * dt; Ink(tideX - tideR, tideX + tideR); foreach (int s in new[] { -1, 1 }) { float X = tideX + s * tideR; if (X > poolL && X < poolR) { fx.Fluff(X, W, 1, Css("#4e2f92"), 220, -1.57f + s * .5f, 1, .35f, .6f); if (Rnd() < .1f) Pic("ripple", X, W, .5f, .8f); } } }
            if (hy > W + 20 && Rnd() < .04f && mode != "intro") Pic("ripple", hx + Rand(-30, 30), W, .7f, .45f); if (Rnd() < .4f) { int i = Random.Range(2, N); if (seg[i].y < W - 24) fx.Bits(seg[i].x, seg[i].y + Rad(i / (N - 1f)) * .7f, 1, phase > 2 ? Css("#6a43b8") : Drop, 40, 1.57f, .6f, .1f, .7f); } if (phase > 1 && mode == "fight" && Out && Rnd() < .25f) fx.Bits(hx - Cos(ha) * 20, hy + 20, 1, Css("#1a0c36"), 60, 1.57f, 1, .16f, .8f); Sync();
        }
        Color Drop => tide ? Css("#a684ea") : Css("#bfeaf0");
        void Ink(float a, float b) { int x0 = Mathf.Max(Mathf.FloorToInt(poolL / 32), Mathf.FloorToInt(a / 32)), x1 = Mathf.Min(Mathf.CeilToInt(poolR / 32) - 1, Mathf.FloorToInt(b / 32)); for (int tx = x0; tx <= x1; tx++) for (int ty = Mathf.FloorToInt(W / 32); ty < Mathf.CeilToInt(floor / 32); ty++) if (room.In(tx, ty) && room.g[tx, ty] == '~') { room.g[tx, ty] = '!'; inked.Add(new Vector2Int(tx, ty)); } }
        void Unink(int n) { while (inked.Count > 0 && n-- > 0) { var q = inked[inked.Count - 1]; inked.RemoveAt(inked.Count - 1); if (room.In(q.x, q.y) && room.g[q.x, q.y] == '!') room.g[q.x, q.y] = '~'; } if (inked.Count == 0) tide = false; }
        void Splash(float X, float k) { Pic("splash", X, W + 4, .42f + k * .16f, k); Pic("ripple", X, W, .6f, .8f + k * .5f); fx.Spark(X, W - 6, (int)(9 * k) + 2, Drop, 380 * k + 100, -1.57f, 1.7f, .1f, .5f); fx.Fluff(X, W - 4, (int)(6 * k) + 1, Drop, 260 * k, -1.57f, 1.9f, .3f, .6f); Sfx("splash", .7f + k * .4f, Lerp(1.25f, .8f, k)); }
        void Bite(float X, float Y, float an, float k) { Pic("snap", X, Y, .2f, k); pics[pics.Count - 1].r.transform.localRotation = Quaternion.Euler(0, 0, Cos(an) < -.5f ? 0 : 180 - an * Mathf.Rad2Deg); fx.Spark(X, Y, 8, Palette.Steel, 520, an, 1.6f, .1f, .25f); }
        void Ripple(float X, float life, float k) => rips.Add(new Rip { x = X, life = life, k = k }); void Slk(float a, float b, float warn, float life) { var s = new Slick { x0 = Max(a, poolL), x1 = Min(b, poolR), warn = warn, life = life }; s.r = Art.Put(g.actors, wet ? "boss/gullet.slick" : "boss/gullet.puddle", wet ? Art.FrontGrass + 1 : Art.Actor + 7); s.r.color = Color.clear; slicks.Add(s); Warn(s.x0, wet ? W - 12 : W - 16, s.x1 - s.x0, wet ? floor - W + 12 : 16, warn * speedMul); }
        void Wave(float X, int dir, float speed, float crest) { float below = wet ? 36 : 0, H = crest + below; var s = Fire(X, W - crest + H / 2, dir * speed, 0, new Opt { art = "none", r = 0, boxW = 46, boxH = H, life = 3.5f, pierce = true }); var p = Art.Put(s.tr, tide ? "boss/gullet.wave3" : "boss/gullet.wave", wet ? Art.FrontGrass - 3 : Art.Actor + 7, new Vector2(dir * -.55f, -(H / 2) / 32 - .1f), crest / 48 * .92f); p.flipX = dir > 0; }

        class Glob : Shot
        {   // a heavy drop of ink: lost in the pool, or a puddle on stone for a moment
            readonly Gullet e; readonly SpriteRenderer fly, lie; public Glob(Gullet e, float x, float y, float vx, float vy, float r, float grav, float stay) : base(e.g, x, y, vx, vy, new Opt { art = "none", r = r, gravity = grav, stick = true, stickLife = stay, life = 4, color = "#6a43b8" }) { this.e = e; fly = Art.Put(tr, "boss/gullet.ink", Art.Actor + 9, default, r / 15); lie = Art.Put(tr, "boss/gullet.puddle", Art.Actor + 7, new Vector2(0, -r / 32), .1f); lie.enabled = false; }
            public override void Step(float dt) { base.Step(dt); if (!dead && !stuck && e.wet && vy > 0 && cy > e.W && cx > e.poolL && cx < e.poolR) { Die(true); e.Pic("splash", cx, e.W + 2, .35f, .25f); } }
            public override void Render(float a, float dt) { base.Render(a, dt); fly.enabled = !stuck; lie.enabled = stuck; if (!stuck) fly.transform.localRotation = Quaternion.Euler(0, 0, 180 - rot * Mathf.Rad2Deg); else { float k = Mathf.Clamp01(life * 4) * r / 11; lie.transform.localScale = new Vector3(k, k * (1 + .06f * Mathf.Sin(age * 8)), 1); } }
        }
        void Drops(float X, float Y, float VX, float VY, float r = 10, float grav = 1100, float stay = 1.3f) => g.Add(new Glob(this, X, Y, VX, VY, r, grav, stay));

        // ================================================================= moving the head
        IEnumerator To(float X, float Y, float speed) { while (true) { float dx = X - hx, dy = Y - hy, d = Hypot(dx, dy), s = speed * speedMul * D; if (d <= s) { hx = X; hy = Y; yield break; } hx += dx / d * s; hy += dy / d * s; yield return null; } }
        IEnumerator Curve(float kx, float ky, float X, float Y, float speed) { float x0 = hx, y0 = hy, T = Max(.03f, (Hypot(kx - x0, ky - y0) + Hypot(X - kx, Y - ky)) / (speed * speedMul)); for (float t = 0; t < T;) { t += D; float k = Min(1, t / T), m = 1 - k; hx = m * m * x0 + 2 * m * k * kx + k * k * X; hy = m * m * y0 + 2 * m * k * ky + k * k * Y; yield return null; } }
        IEnumerator Under(float X) { X = Pool(X, 130); aim = null; if (Abs(X - hx) > 40) lead = X > hx ? 1 : -1; if (hy < W + 60) yield return Curve(hx + (X > hx ? 60 : -60), hy, Pool(hx + (X > hx ? 90 : -90), 40), deep, 850); yield return To(X, deep, 1100); }
        /// Up to (X, Y) over an arched neck, arriving with the head facing f.
        IEnumerator Rise(float X, float Y, int f, float speed = 900) { yield return Under(X - f * 100); lead = f; yield return Curve(X - f * 120, Y - 96, X, Y, speed); }
        IEnumerator Sway(float T, float X, float Y) { T /= speedMul; for (float t = 0; t < T; t += D) { hx = X + Sin(t * 18) * 3; hy = Y - 10 * t / T; yield return null; } }
        IEnumerator Chew(float T, float a, float k, float rate) { for (float t = 0; t < T; t += D) { jawTo = a + k * Sin(t * rate); yield return null; } }

        // ================================================================= attacks
        protected override IEnumerable<Attack> Attacks()
        {
            bool sh = OnShore, up = sh && drained; yield return new Attack("pipes", Pipes, wet ? drained ? 4 : 3.4f : 0); yield return new Attack("hang", Hang, wet && !drained ? 3.8f : 0); yield return new Attack("lure", () => Lured(false), tide && sh ? 0 : sh ? 1 : 3); yield return new Attack("breach", Breach, sh || tide ? 0 : 2); yield return new Attack("strike", () => OnShore ? Snap() : Strike(false), sh ? 3.6f : 2.4f); yield return new Attack("inhale", Inhale, up ? 0 : 1.6f); yield return new Attack("tail", Lash, up ? 0 : 1.6f); yield return new Attack("jet", JetLanes, phase > 1 ? 2.4f : 0); yield return new Attack("plunge", Plunge, phase > 1 ? 1.8f : 0); yield return new Attack("spatter", Spatter, phase > 2 ? 2.4f : 0);
        }

        /// The light rises and drifts to Bead; when it goes out, the jaws come straight up. Bonk the light first and it flinches.
        IEnumerator Lured(bool second)
        {
            int s = bead.cx < mx ? 1 : -1; float lx = Pool(bead.cx + s * Rand(150, 210), 50); yield return Under(lx + s * 170); tail = new Tail { x = lx, dir = -s, stalk = true }; lureLive = true; lureStruck = false; Sfx("rustle"); Sfx("bell", .5f, 1.6f); Ripple(lx, .4f, .7f); for (float t = 0; t < .4f; t += D) { float k = t / .4f; tail.rise = .74f * k * k * (3 - 2 * k); tail.lure = k; yield return null; }
            float T = (second ? .55f : phase > 1 ? .95f : 1.25f) / speedMul; for (float t = 0; t < T && !lureStruck; t += D) { float want = bead.cx + (tail.x < bead.cx ? -80 : 80); tail.x = Pool(tail.x + Clamp(want - tail.x, -85 * D, 85 * D), 40); tail.ang = Sin(t * 3.2f) * .22f; tail.lure = 1; hx = Ap(hx, tail.x + s * 170, 2); look2 = new Vector2(tail.x, W - 100); yield return null; }
            lureLive = false; look2 = null; if (lureStruck) { yield return Flinch(); yield break; }
            tail.lure = 0; float gx = Pool(bead.cx, 60), hx0 = hx; const float H = 250, wt = .55f; Warn(gx - 72, W - H, 144, wet ? floor - W + H : H, wt); Ripple(gx, wt, 1.5f); Sfx("charge"); for (float t = 0, T2 = wt / speedMul; t < T2; t += D) { float k = t / T2, e = Min(1, k * 1.4f); tail.rise = .74f * (1 - k); hx = Lerp(hx0, gx, e * e * (3 - 2 * e)); hy = Ap(hy, deep + 12, 6); yield return null; }
            tail = null; jawTo = 1; Sfx("whip"); Zone(gx - 70, W - H, 140, wet ? floor - W + H : H, .2f); yield return To(gx, W - H + 70, 2000); jawTo = 0; Sfx("slash"); Sfx("slam", .8f, 1.2f); Shake(8, .25f); g.cam.Kick(0, -5); Bite(gx, W - H + 60, -PI / 2, 1.27f);
            // it hangs there, chewing on nothing
            aim = Rnd() < .5f ? .25f : PI - .25f; lead = Cos(aim.Value) > 0 ? 1 : -1; open = 1; float hang = phase > 2 ? .65f : .9f; for (float t = 0; t < hang; t += D) { hy = Ap(hy, W - 124, 3); hx = gx + Sin(t * 5) * 5; jawTo = .14f + .14f * Sin(t * 16); yield return null; } open = jawTo = 0; if (phase > 1 && !second) Chain(() => Lured(true)); int d = Cos(aim.Value) < 0 ? -1 : 1; aim = null; yield return Curve(gx + d * 40, W - 150, gx + d * 110, deep, 760); yield return .3f;
        }
        IEnumerator Flinch()
        {
            float X = tail.x; int d = hx < X ? 1 : -1; var q = Lure(); Sfx("glassHit", 1.4f); Sfx("bossHit"); Shake(6); g.HitStop(.08f); fx.Spark(q.x, q.y, 22, Palette.Moon, 520); fx.Ring(q.x, q.y, 8, 150, .45f, Palette.Moon); for (float t = 0; t < .2f; t += D) { tail.rise *= .85f; tail.lure *= .8f; yield return null; } tail = null; yield return To(X - d * 60, W + 30, 1400); dazed = true; open = 1; lead = d; yield return Curve(X, W - 60, X + d * 70, W - 18, 900); aim = d > 0 ? .1f : PI - .1f; jawTo = .5f; Splash(hx, .7f); float y0 = hy; for (float t = 0; t < 1.35f; t += D) { hy = y0 + Sin(t * 4) * 4; jawTo = .45f + .1f * Sin(t * 7); yield return null; } dazed = false; open = jawTo = 0; aim = null; yield return Curve(X + d * 120, W, X + d * 160, deep, 600);
        }

        /// A leap clean over the pool along a chalked arc; later it drops ink from the top and fouls the water where it dives.
        IEnumerator Breach()
        {
            for (int i = 0, n = phase > 2 ? 2 : 1; i < n; i++)
            {
                float x0 = Pool(bead.cx + Rand(-30, 30), 90); int d = x0 - arena.x > arena.x + arena.w - x0 ? -1 : 1; float x1 = Pool(x0 + d * (440 + 40 * phase), 60), ap = Min(310, W - arena.y - 110), Tb = 1.1f / speedMul; const float wt = .75f, fall = .55f; yield return Under(x0 - d * 70); lead = d; Vector2 Arc(float k) => new Vector2(Lerp(x0 - d * 30, x1, k), W + 70 - 4 * k * (1 - k) * (ap + 70));
                for (int j = 0; j < 8; j++) { var a = Arc(.1f + j * .1f); var b = Arc(.2f + j * .1f); if (a.y < W && b.y < W) WarnLine(a.x, a.y, b.x, b.y, 74, wt); } Ripple(x0, wt, 1.4f); Ripple(x1, wt, .9f); bool rain = phase > 1; var xs = new List<float>(); if (rain) foreach (float o in new[] { -120f, 0, 120 }) { float X = Clamp((x0 + x1) / 2 + o, arena.x + 30, arena.x + arena.w - 30); xs.Add(X); WarnFloor(X - 26, 52, wt + Tb * speedMul * .5f + fall * speedMul, 18); } Sfx("rustle"); yield return wt;
                bool dropped = false; jawTo = 1; Sfx("leap", 1.2f, .7f); for (float t = 0; t < Tb;) { t += D; float k = Min(1, t / Tb); var q = Arc(k); hx = q.x; hy = q.y; if (k > .55f) jawTo = 0; if (rain && !dropped && k >= .5f) { dropped = true; Sfx("spit"); foreach (float X in xs) { Drops(X, hy + 24, 0, 60, 10, 1300); fx.Fluff(X, hy + 20, 2, Css("#4e2f92"), 90, 1.57f, 1, .3f); } } yield return null; }
                if (rain) Slk(x1 - 130, x1 + 130, .5f, 2.2f); yield return To(x1 + d * 60, deep, 900); if (phase > 1 && i == n - 1 && Rnd() < .45f) { yield return .2f; Chain("plunge"); yield break; } yield return i < n - 1 ? .2f : .6f;
            }
        }

        /// Rears beside Bead, sways, and lunges through where Bead was. Later it whips round and comes again, higher.
        IEnumerator Strike(bool second)
        {
            int s = second ? hx < bead.cx ? -1 : 1 : bead.cx < mx ? 1 : -1; float xr = Pool(bead.cx + s * (second ? 270 : 340), 80), ry = W - (second ? 190 : 150); int f = bead.cx < xr ? -1 : 1; if (second) { lead = 0; yield return Curve(xr - f * 60, W + 40, xr, ry, 1300); lead = f; } else { yield return Under(xr - f * 90); Ripple(xr, .45f, 1.1f); yield return .45f; yield return Rise(xr, ry, f); }
            jawTo = 1; float wt = phase > 2 ? .45f : second ? .42f : .55f, tx = bead.cx, ty = bead.cy; tele = wt; Sfx("screech"); var line = WarnLine(hx, hy, tx, ty, 74, wt); for (float t = 0, T = wt / speedMul; t < T; t += D) { if (t < T - .16f) { tx = Clamp(bead.cx, arena.x + 40, arena.x + arena.w - 40); ty = Clamp(bead.cy, arena.y + 60, W - 16); } hx = xr + Sin(t * 18) * 3 - f * 34 * (t / T); hy = ry - 20 * (t / T); aim = Atan2(ty - hy, tx - hx); line.a = new Vector2(hx, hy); line.b = new Vector2(tx, ty); yield return null; }
            Sfx("whip"); aim = null; yield return Curve(Lerp(hx, tx, .5f), Min(hy, ty) - 50, tx - f * 40, ty, 1200); jawTo = 0; Sfx("slash"); Shake(4); Zone(tx - 46, ty - 34, 92, 68, .12f); Bite(tx + f * 34, ty, f > 0 ? 0 : PI, .9f);
            if (phase > 1 && !second) { yield return Curve(tx + f * 80, W + 30, tx + f * 140, W + 60, 1000); yield return .1f; yield return Strike(true); yield break; }
            open = 1; aim = f > 0 ? .06f : PI - .06f; yield return Curve(tx + f * 60, W - 14, tx + f * 140, W - 18, 520); yield return Chew(phase > 1 ? .5f : .6f, .14f, .12f, 18); open = jawTo = 0; aim = null; yield return Curve(hx + f * 60, W + 10, hx + f * 110, deep, 700); yield return .35f;
        }

        /// Over the water's edge and along the shore: low (jump it), then high (stay down); then it lies beached.
        IEnumerator Snap()
        {
            int s = Side; float e = Edge(s), gy = ShoreY(s), L = Min(190, Abs(End(s) - e) - 60), zx = s < 0 ? e - L : e; yield return Under(e - s * 160); Ripple(e - s * 40, .45f, 1.2f); Sfx("rustle"); yield return .3f; holdPath = true; lead = s; float A(float down) => s > 0 ? down : PI - down; yield return Curve(e - s * 110, gy - 60, e - s * 50, gy - 150, 950); aim = A(.35f); float wt = phase > 2 ? .45f : .55f; jawTo = 1; tele = wt; Sfx("screech"); Warn(zx, gy - 66, L, 66, wt); yield return Sway(wt, hx, hy);
            Sfx("whip"); aim = A(.05f); yield return Curve(e - s * 10, gy - 80, e + s * (L - 118), gy - 46, 1300); jawTo = 0; Sfx("slash"); Shake(7, .25f); Zone(zx, gy - 66, L, 66, .12f); Bite(e + s * (L - 50), gy - 40, s > 0 ? 0 : PI, 1); fx.Dust(e + s * (L - 20), gy, 8, look.dust, 220);
            if (phase > 1) { jawTo = 1; yield return .12f; aim = A(.1f); yield return Curve(e - s * 20, gy - 70, e - s * 56, gy - 180, 1000); const float w2 = .45f; tele = w2; Sfx("screech", .8f, 1.2f); Warn(zx, gy - 176, L, 108, w2); yield return Sway(w2, hx, hy); Sfx("whip"); aim = A(0); yield return Curve(e + s * 10, gy - 176, e + s * (L - 118), gy - 122, 1400); jawTo = 0; Sfx("slash"); Zone(zx, gy - 176, L, 108, .12f); Bite(e + s * (L - 50), gy - 122, s > 0 ? 0 : PI, 1); open = 1; aim = A(.05f); yield return To(e + s * (L - 122), gy - 44, 500); Shake(4); fx.Dust(hx, gy, 8, look.dust, 200); }
            open = 1; for (float t = 0, T = phase > 2 ? .95f : 1.15f; t < T; t += D) { jawTo = .18f + .15f * Sin(t * 14); hy = gy - 44 + Sin(t * 7) * 2; aim = A(.04f + .03f * Sin(t * 7)); yield return null; } open = jawTo = 0; if (phase > 2 && Rnd() < .5f) Chain("inhale"); aim = null; yield return Curve(e - s * 60, gy - 110, e - s * 150, deep, 750); holdPath = false; lead = 0; yield return .3f;
        }

        /// The jaw comes unhinged and the pouch fills; everything is dragged toward it. Then it shuts.
        IEnumerator Inhale()
        {
            if (drained && OnShore) { yield return .1f; yield break; } float xr; int f; if (OnShore) { int s = Side; xr = Edge(s) - s * 70; f = s; } else { int s = bead.cx < mx ? 1 : -1; xr = Pool(bead.cx + s * 380, 80); f = -s; } float ry = W - 110; yield return Rise(xr, ry, f); aim = f > 0 ? .04f : PI - .04f; jawTo = 1; pouchTo = 1; tele = .6f; Sfx("charge"); float dur = phase > 2 ? 1.6f : phase > 1 ? 1.45f : 1.25f; var bite = new Box(f > 0 ? xr + 30 : xr - 190, ry - 70, 160, Max(140, Base(xr + f * 110) - ry + 70)); Warn(bite.x, bite.y, bite.w, bite.h, .6f + dur * speedMul); yield return .6f;
            Sfx("howl", 1.3f, .7f); for (float t = 0; t < dur; t += D) { var m = Mouth; float dx = m.x - bead.cx; if (Mathf.Sign(-dx) == f && Abs(dx) < 760 && !bead.dead) room.MoveX(ref bead.m.b, Mathf.Sign(dx) * (phase > 2 ? 200 : 165) * (1 - Abs(dx) / 900) * D); if (Rnd() < .85f) { float px = m.x + f * Rand(80, 460), py = Base(px) - Rand(6, 240); fx.Spark(px, py, 1, Drop, Hypot(m.x - px, m.y - py) * 2.6f, Atan2(m.y - py, m.x - px), .05f, .1f, .4f); } if (Rnd() < .25f) { float px = m.x + f * Rand(100, 300); fx.Fluff(px, Base(px) - 8, 1, Drop, 300, Atan2(m.y - Base(px), m.x - px), .3f, .3f, .5f); } hx = xr + Sin(t * 30) * 1.6f; yield return null; }
            pouchTo = jawTo = 0; jaw = .3f; Sfx("slam", 1.3f); Shake(8, .25f); g.cam.Kick(f * 4, 0); bool caught = bead.Hurtbox.Hits(bite); Zone(bite.x, bite.y, bite.w, bite.h, .16f); Bite(hx + f * 100, ry, f > 0 ? 0 : PI, 1.47f); yield return .12f; open = 1; yield return Chew(phase > 2 ? .65f : .95f, .3f, .2f, 9); open = jawTo = 0; if (!caught && phase > 1 && !(drained && OnShore)) Chain("tail"); aim = null; yield return Curve(hx + f * 40, W - 40, hx - f * 20, deep, 700); yield return .3f;
        }

        /// The tail stands up out of the water, cocks, and comes down on the chalk. Waves run both ways, or ink off the stone.
        IEnumerator Lash()
        {
            if (drained && OnShore) { yield return .1f; yield break; }
            for (int i = 0, n = phase > 1 ? 2 : 1; i < n; i++)
            {
                int d; float hit, xt; if (drained && OnShore) break; if (OnShore) { d = Side; hit = Clamp(bead.cx, Min(Edge(d), End(d)) + 30, Max(Edge(d), End(d)) - 30); xt = Pool(hit - d * 205, 30); hit = xt + d * 205; } else { d = (i % 2 == 1 ? -1 : 1) * (bead.cx < mx ? -1 : 1); xt = Pool(bead.cx - d * 205 + Rand(-20, 20), 50); hit = Clamp(xt + d * 205, arena.x + 40, arena.x + arena.w - 40); }
                yield return Under(xt - d * 260); Ripple(xt, .5f, 1); float gy = Base(hit); Warn(hit - 70, gy - 54, 140, 54, .4f + (.4f + .16f) * speedMul + .5f); look2 = new Vector2(xt, W - 100); yield return .4f; tail = new Tail { x = xt, dir = d, lure = .4f, harm = true }; Splash(xt, .6f); for (float t = 0; t < .4f;) { t += D; float k = Min(1, t / .4f); tail.rise = k * k * (3 - 2 * k); tail.ang = -d * .3f * tail.rise; yield return null; }
                Sfx("charge"); for (float t = 0; t < .5f / speedMul; t += D) { tail.ang = Ap(tail.ang, -d * .55f, 6) + Sin(t * 40) * .008f; tail.lure = .4f + t; yield return null; } float a0 = tail.ang; Sfx("whip", 1.3f, .8f); for (float t = 0; t < .16f;) { t += D; float k = Min(1, t / .16f); tail.ang = Lerp(a0, d * 1.45f, k * k); yield return null; }
                Zone(hit - 70, gy - 54, 140, 54, .12f); Shake(9, .35f); g.cam.Kick(0, 5); Sfx("slam", 1.3f); if (Shore(hit)) { fx.Dust(hit, gy, 16, look.dust, 280); fx.Bits(hit, gy - 6, 8, look.dust, 300, -1.57f, 2.2f); foreach (int v in new[] { -1, 1 }) Drops(hit, gy - 30, v * 170, -520, 9); } else { Splash(hit, 1.25f); foreach (int q in new[] { -1, 1 }) Wave(hit + q * 50, q, 340 + 40 * phase, phase > 2 ? 52 : 46); }
                tail.lure = 1; tail.harm = false; yield return .5f; for (float t = 0; t < .3f; t += D) { tail.rise = 1 - t / .3f; yield return null; } tail = null; look2 = null; yield return .25f;
            } yield return .35f;
        }

        /// Gorges, then fires along the ground (jump) and at head height (stay down).
        IEnumerator JetLanes()
        {
            int s = bead.cx < mx ? 1 : -1, f = -s; float xr = Pool(OnShore ? Edge(-s) + s * 480 : bead.cx + s * 460, 90); yield return Rise(xr, W - 62, f); aim = f > 0 ? 0 : PI; pouchTo = .9f; bulge = 1; jawTo = .3f; tele = .5f; Sfx("charge"); yield return .5f; bool p3 = phase > 2; float[] lanes = p3 ? new[] { 16f, 104, 16 } : new[] { 16f, 104 }, gaps = p3 ? new[] { .55f, .42f, .75f } : new[] { .55f, .45f };
            for (int i = 0; i < lanes.Length; i++)
            {
                var m = Mouth; float an = Atan2(Feet() - lanes[i] - m.y, bead.cx - m.x); if (Cos(an) * f < .3f) an = f > 0 ? 0 : PI; aim = an; var end = Ray(m, an); float lw = lanes[i] > 50 ? 34 : 28; WarnLine(m.x, m.y, end.x, end.y, lw, gaps[i]); jawTo = .5f; tele = gaps[i]; Sfx("warn"); yield return gaps[i]; jet = new Jet { a = m, b = end, w = lw }; jawTo = .85f; Sfx("laser", 1.1f, .85f); Sfx("splash", 1, .7f); Shake(4); g.cam.Kick(f * 3, 0);
                for (float t = 0; t < .45f; t += D) { if (Rnd() < .7f) { fx.Spark(end.x, end.y, 2, Drop, 360, an + PI, 1.6f, .1f, .35f); fx.Fluff(end.x, end.y, 1, Drop, 200, an + PI, 1.6f, .3f, .45f); } hx = xr - f * 5 * Sin(t * 50); yield return null; } jet = null; jawTo = .3f; pouchTo = Max(0, .9f - (i + 1) * .32f);
            }
            pouchTo = 0; jawTo = .25f; open = 1; aim = f > 0 ? .1f : PI - .1f; yield return To(hx, W - 26, 400); yield return Chew(.8f, .2f, .12f, 11); open = jawTo = 0; aim = null; yield return Curve(hx + f * 30, W + 30, hx - f * 30, deep, 700); yield return .3f;
        }
        Vector2 Ray(Vector2 o, float an) { float dx = Cos(an), dy = Sin(an), t = 3000; if (dx > 1e-4f) t = Min(t, (arena.x + arena.w - o.x) / dx); else if (dx < -1e-4f) t = Min(t, (arena.x - o.x) / dx); if (dy > 1e-4f) { for (float k = 20; k < t; k += 8) if (o.y + dy * k >= Base(o.x + dx * k)) { t = k; break; } } else if (dy < -1e-4f) t = Min(t, (arena.y - o.y) / dy); return o + new Vector2(dx, dy) * t; }

        /// Straight up into the dark. A column of chalk hunts Bead, stops, and it spears down hard enough to stick.
        IEnumerator Plunge()
        {
            float x0 = Pool(bead.cx + Pick(-1, 1) * 260, 80); yield return Under(x0); Ripple(x0, .4f, 1.4f); Sfx("rustle"); yield return .4f; jawTo = .3f; Sfx("whip"); sky = holdPath = true; yield return To(x0, arena.y - 660, 1700); jawTo = 0; float lo = arena.x + 60, hi = arena.x + arena.w - 60, tx = Clamp(bead.cx, lo, hi); look2 = new Vector2(tx, W - 230); float Low(float X) => wet && !Shore(X) ? floor : Base(X); var col = Warn(tx - 55, arena.y, 110, Low(tx) - arena.y, 1.15f);
            for (float t = 0, T = 1.15f / speedMul; t < T; t += D) { if (t < T - .4f) tx = Ap(tx, Clamp(bead.cx, lo, hi), 7); col.box = new Box(tx - 55, arena.y, 110, Low(tx) - arena.y); look2 = new Vector2(tx, W - 230); if (Rnd() < .5f) fx.Bits(tx + Rand(-45, 45), arena.y + 200 + Rand(0, 200), 1, Drop, 500, 1.57f, .1f, .1f, .5f); yield return null; }
            hx = tx; hy = arena.y - 360; Trail(PI / 2); jawTo = 1; Sfx("screech"); float gy = Base(tx); bool sh = Shore(tx); Zone(tx - 46, arena.y, 92, Low(tx) - arena.y, .34f / speedMul); yield return To(tx, gy + 16, 2100); jawTo = .15f; jaw = .2f; Sfx("slam", 1.5f, .85f); Shake(12, .45f); g.HitStop(.05f); g.cam.Kick(0, 7); Zone(tx - 55, gy - 60, 110, 60, .14f); if (sh || !wet) { fx.Dust(tx, gy, 20, look.dust, 340); fx.Bits(tx, gy - 6, 14, look.dust, 420, -1.57f, 2.4f); } else Splash(tx, 1.3f); if (phase > 2) foreach (int v in new[] { -1, 1 }) Drops(tx + v * 30, gy - 40, v * 220, -560, 9);
            // stuck fast, standing on its head
            yield return .1f; open = 1; for (float t = 0; t < 1.2f; t += D) { hy = gy + 16 + Sin(t * 40) * 1.5f; hx = tx + Sin(t * 23) * 1.5f; if (Rnd() < .06f) Sfx("rustle", .5f); yield return null; } open = jawTo = 0; int d = sh ? tx < mx ? 1 : -1 : Pick(-1, 1); float ex = Pool(tx + d * 220, 50);
            if (sh) yield return Curve(tx + d * 20, gy - 200, ex, deep, 760); else { holdPath = false; yield return To(ex, deep, 650); } sky = holdPath = false; look2 = null; yield return .3f;
        }

        /// Two volleys of ink; the second falls in the gaps of the first.
        IEnumerator Spatter()
        {
            int s = Side; bool sh = OnShore; float xr = Pool(sh ? Edge(s) - s * 360 : bead.cx - s * 420, 90); yield return Rise(xr, W - 170, s); aim = s > 0 ? -.3f : PI + .3f; const float G = 1100, T = .85f; for (int v = 0; v < 2; v++)
            {
                bulge = 1; jawTo = .4f; pouchTo = .8f; tele = .5f; Sfx("charge"); float lo = sh ? Min(Edge(s), End(s)) + 16 : arena.x + 30, hi = sh ? Max(Edge(s), End(s)) - 16 : arena.x + arena.w - 30; var xs = new List<float>(); if (sh) for (int i = 0; i < 3; i++) xs.Add(lo + (hi - lo) * (i + (v > 0 ? .5f : 0) + .25f) / 3.2f); else for (int i = 0; i < 4; i++) xs.Add(Clamp(bead.cx + (i - 1.5f + (v > 0 ? .5f : 0)) * 140, lo, hi)); foreach (float X in xs) Warn(X - 26, Base(X) - 20, 52, 20, .5f + T * speedMul); yield return .5f;
                jawTo = 1; pouchTo = 0; Sfx("spit", 1.4f, .8f); Shake(3); var m = Mouth; fx.Fluff(m.x, m.y, 8, Css("#4e2f92"), 300, s > 0 ? -.6f : PI + .6f, 1, .4f); foreach (float X in xs) { var q = ArcVel(m.x, m.y, X, Base(X) - 10, T, G); Drops(m.x, m.y, q.x, q.y, 11, G, .7f); } yield return .3f; jawTo = 0; yield return .45f;
            } open = 1; jawTo = .2f; aim = s > 0 ? .15f : PI - .15f; yield return To(hx, W - 44, 400); yield return Chew(.6f, .16f, .1f, 10); open = jawTo = 0; yield return Under(hx - s * 100); yield return .3f;
        }

        // ================================================================= the turns of the fight
        IEnumerator Wrath(bool big)
        {   // it surfaces, the mask cracks, and it starts to bleed
            noStagger = true; hittable = false; float X = Pool(hx, 160); if (hy < arena.y) { hx = X; hy = deep; Trail(-PI / 2); } if (hy > W) yield return To(X, deep, 1200); yield return Curve(X, W - 60, X + flip * 30, W - 200, 1100); lead = flip; aim = flip > 0 ? -.35f : PI + .35f; jawTo = pouchTo = 1; tele = .9f; Sfx("bossRoar", 1.4f, .9f); Sfx("glassHit", 1.3f, .7f); Shake(10, .9f); g.SlowMo(.3f, .4f); g.cam.Punch(1); stage = big ? 3 : 2; fx.Ring(hx, hy, 30, 340, .7f, Palette.Moon); for (int i = 0; i < 7; i++) Pic("shard", hx + flip * 20 + Rand(-30, 30), hy - 34, Rand(.7f, 1.1f), Rand(.5f, 1.1f)); Slk(X - (big ? 360 : 200), X + (big ? 360 : 200), .7f, big ? 3.4f : 2.4f); float bx = hx; for (float t = 0; t < 1; t += D) { hx = bx + Sin(t * 25) * 4; if (Rnd() < .4f) fx.Bits(Mouth.x, Mouth.y, 1, Css("#1a0c36"), 200, 1.57f, 1.4f, .24f, .8f); yield return null; } pouchTo = jawTo = 0; hittable = true; aim = null; yield return Curve(hx + flip * 60, W - 120, hx + flip * 120, deep, 800); noStagger = false; yield return .2f;
        }
        IEnumerator BlackTide()
        {   // it empties itself into the pool. From here on only the shores and the planks are safe.
            noStagger = true; hittable = false; if (hy < arena.y) { hx = Pool(hx, 160); hy = deep; Trail(-PI / 2); } float X = Pool(mx, 200); g.cam.focus = null; yield return Under(X - 40); yield return Refill(); yield return Curve(X, W - 60, X + 10, W - 230, 900); lead = flip; aim = flip > 0 ? -.5f : PI + .5f; jawTo = .35f; pouchTo = 1; bulge = 1; tele = 1.6f; Sfx("bossRoar", 1.4f, .8f); Shake(10, 1.6f); g.cam.Punch(1); stage = 3; for (int i = 0; i < 9; i++) Pic("shard", hx + Rand(-40, 40), hy - 34, Rand(.7f, 1.2f), Rand(.6f, 1.3f)); g.hud.Banner("The pool turns", "Get out of the ink."); Warn(poolL, W - 8, poolR - poolL, floor - W + 8, 1.7f * speedMul, Css("#b48cff")); float bx = hx, by = hy; for (float t = 0; t < 1.7f; t += D) { hx = bx + Sin(t * 22) * 3; if (Rnd() < .5f) fx.Bits(Mouth.x, Mouth.y, 1, Css("#1a0c36"), 120, 1.57f, 1, .22f, .8f); yield return null; }
            aim = flip > 0 ? .7f : PI - .7f; jawTo = 1; pouchTo = 0; Sfx("burst", 1.4f, .7f); Sfx("splash", 1.3f, .6f); tide = true; tideX = X; tideR = 0; g.hud.Flash(Css("#281446").A(.4f), .4f); Splash(X, 1.3f); for (float t = 0; t < 1.4f; t += D) { var m = Mouth; fx.Bits(m.x, m.y, 2, Css(Rnd() < .5f ? "#1a0c36" : "#4e2f92"), 420, 1.5f, 1.5f, .34f, .8f); fx.Fluff(m.x, m.y, 1, Css("#4e2f92"), 420, 1.57f, 1, .5f, .7f); hx = bx + Sin(t * 30) * 4; hy = by + Sin(t * 9) * 8; yield return null; } jawTo = 0; hittable = true; aim = null; yield return Curve(hx + flip * 60, W - 160, hx + flip * 130, deep, 800); noStagger = false; yield return .4f;
        }

        // ================================================================= the puppet
        int stage = 1, shownStage; readonly List<GameObject> made = new List<GameObject>(); readonly List<Material> mats = new List<Material>(); readonly List<Mesh> meshes = new List<Mesh>(); Mesh skin, whip, sea; MeshRenderer skinR, whipR, seaR, foam; Material skinM, skinF, whipF, whipM, seaM, foamM, jetM; readonly SpriteRenderer[] lamps = new SpriteRenderer[10]; SpriteRenderer lure, halo; LineRenderer cord, rind, spray; Material stemM; Vector2 lureP, lureV; bool lureSet; readonly Vector3[] stem = new Vector3[20]; UnityEngine.Rendering.Universal.Light2D light2;
        readonly Vector3[] sv = new Vector3[N * 4], wv = new Vector3[13 * 3]; readonly Color[] sc = new Color[N * 4], wc = new Color[13 * 3]; Color[] seaC, foamC; readonly Vector2[] at = new Vector2[N], nr = new Vector2[N]; static readonly float[] Rows = { 290 / 3f, 24, 0, -74 }; readonly Vector3[] four = new Vector3[8];
        class Bit { public SpriteRenderer r; public string kind; public float t, life, k, x, y, vx, vy, rot; } readonly List<Bit> pics = new List<Bit>(); float clock, bent;
        void Pic(string kind, float X, float Y, float life, float k) { var r = Art.Put(g.actors, "boss/gullet." + kind, kind == "splash" ? Art.FrontGrass + 1 : kind == "ripple" ? Art.FrontGrass : Art.Actor + 9, U.W(X, Y), .01f); if (tide && kind != "shard" && kind != "snap") r.color = Css("#a684ea"); if (kind == "splash") r.flipX = Rnd() < .5f; pics.Add(new Bit { r = r, kind = kind, life = life, k = k, x = X, y = Y, vx = Rand(-230, 230), vy = Rand(-520, -180), rot = Rand(-400, 400) }); }

        Mesh NewMesh(int cols, int rows, System.Func<int, int, Vector2> uv, int vis = 4) { var m = new Mesh(); m.MarkDynamic(); var v = new Vector3[cols * rows]; var u = new Vector2[cols * rows]; var t = new List<int>(); for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++) { u[i * rows + j] = uv(i, j); if (i < cols - 1 && j < rows - 1) { int k = i * rows + j; t.AddRange(new[] { k, k + rows, k + rows + 1, k, k + rows + 1, k + 1 }); } } m.vertices = v; m.uv = u; m.triangles = t.ToArray(); m.bounds = new Bounds(Vector3.zero, Vector3.one * 9999); meshes.Add(m); return m; }
        MeshRenderer Show(Mesh m, Material mat, int order, string n) { var r = Art.Mesh(g.actors, m, mat, order, n); made.Add(r.gameObject); return r; } Material Own(Material from, string art) { var m = new Material(from) { mainTexture = Art.Tex(art) }; mats.Add(m); return m; }
        void Build()
        {
            if (rig != null) { var sg = rig.root.GetComponent<SortingGroup>(); if (sg) { sg.sortingOrder = Art.Fill - 2; SortingGroup.UpdateAllSortingGroups(); } }
            skin = NewMesh(N, 4, (i, j) => new Vector2(i / (N - 1f) * Len * 3 / 2048, 1 - (Rows[0] - Rows[j]) * 3 / 512)); skinM = Own(Art.Lit, "boss/gullet.body1"); skinF = Own(Art.Flash, "boss/gullet.body1"); skinR = Show(skin, skinM, Art.Fill - 6, "gullet body"); whip = NewMesh(13, 3, (i, j) => new Vector2(i / 12f, 1 - j / 2f)); whipM = Own(Art.Lit, "boss/gullet.whip"); whipF = Own(Art.Flash, "boss/gullet.whip"); whipR = Show(whip, whipM, Art.Fill - 4, "gullet whip");
            for (int i = 0; i < lamps.Length; i++) { lamps[i] = Art.Put(g.actors, "boss/gullet.pearl.glow", Art.Fill - 5, default, .5f, 0, false); made.Add(lamps[i].gameObject); } halo = Art.Put(g.actors, "boss/gullet.lure.glow", Art.Fill - 4, default, 1, 0, false); lure = Art.Put(g.actors, "boss/gullet.lure", Art.Fill - 3); light2 = Art.Lamp(lure.transform, Css("#ffbe5c"), 1, 7); made.Add(halo.gameObject); made.Add(lure.gameObject); stemM = new Material(Art.Unlit) { mainTexture = Texture2D.whiteTexture }; mats.Add(stemM); rind = Stem(Art.Fill - 5, .2f, Palette.Ink); cord = Stem(Art.Fill - 4, .1f, Css("#8fb0c4"));
            var tx = Art.Tex("boss/gullet.jet"); if (tx) tx.wrapModeU = TextureWrapMode.Repeat; jetM = Own(Art.Unlit, "boss/gullet.jet"); spray = Art.Thread(g.actors, 1, Art.Actor + 9); spray.sharedMaterial = jetM; spray.positionCount = 8; spray.numCapVertices = 6; spray.enabled = false; made.Add(spray.gameObject);
            if (!wet) return; int c = Mathf.RoundToInt((poolR - poolL) / 32) + 1, r = Mathf.RoundToInt((floor - W) / 32) + 1; sea = NewMesh(c, r, (i, j) => new Vector2((poolL / 32 + i) / 4, -(W / 32 + j) / 4)); var v = new Vector3[c * r]; for (int i = 0; i < c; i++) for (int j = 0; j < r; j++) v[i * r + j] = U.W(poolL + i * 32, W + j * 32); sea.vertices = v; seaC = new Color[c * r]; seaM = Own(Art.Unlit, "tile/molten"); seaR = Show(sea, seaM, Art.FrontGrass, "gullet tide"); seaR.enabled = false;
            var top = NewMesh(c, 2, (i, j) => new Vector2(i / 8f, 1 - j)); v = new Vector3[c * 2]; for (int i = 0; i < c; i++) { v[i * 2] = U.W(poolL + i * 32, W - 7.5f); v[i * 2 + 1] = U.W(poolL + i * 32, W + 15); } top.vertices = v; foamC = new Color[c * 2]; foamM = Own(Art.Lit, "tile/surface"); foam = Show(top, foamM, Art.FrontGrass, "gullet foam"); foam.enabled = false;
        }
        LineRenderer Stem(int order, float w, Color c) { var l = Art.Thread(g.actors, w, order, c); l.sharedMaterial = stemM; l.positionCount = stem.Length; l.widthMultiplier = w * 1.6f; l.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .55f)); made.Add(l.gameObject); return l; }
        float Blend(float a) { float p = px, q = b.x; px = 0; b.x = 1; float k = Shown(a).x; px = p; b.x = q; return Mathf.Clamp01(k); } float alpha = 1; public override void Render(float a, float dt) { alpha = Blend(a); base.Render(a, dt); }
        Color Deep(float Y) => Color.Lerp(Color.white, new Color(.5f, .58f, .8f), wet ? Mathf.Clamp01((Y - W) / 60) : 0);
        protected override void Draw(float dt)
        {
            if (rig == null || !skin) return; clock += dt; float k = alpha, X = Lerp(ox, hx, k), Y = Lerp(oy, hy, k), an = Mathf.LerpAngle(oa * Mathf.Rad2Deg, ha * Mathf.Rad2Deg, k); if (Abs(hx - ox) + Abs(hy - oy) > 140) { X = hx; Y = hy; an = ha * Mathf.Rad2Deg; k = 1; } bool hit = flashT > 0; rig.shut = mode == "dormant" || dazed;
            // skin: a painted strip laid along the path, back uppermost
            for (int i = 0; i < N; i++) at[i] = new Vector2(Lerp(old[i].x, seg[i].x, k), Lerp(old[i].y, seg[i].y, k)); for (int i = 0; i < N; i++)
            {
                var a = i == 0 ? new Vector2(X, Y) : at[i - 1]; var z = i == N - 1 ? at[i] : at[i + 1]; var d = (a - z).normalized; float f = seg[i].f; if (Abs(f) < .4f) f = f < 0 ? -.4f : .4f; var n = new Vector2(d.y, -d.x) * f; nr[i] = n; float br = 1 + Sin(clock * 2.4f - i * .3f) * .035f + (i > 5 && i < 18 ? bulge * .22f * Max(0, Sin((i - 5) / 13f * PI)) : 0), fade = 1 - tailK * Mathf.Clamp01((i / (N - 1f) - .45f) * 5); var col = Deep(at[i].y).A(fade); float lag = Sin(clock * 5 - i * .45f) * 5 * (1 - i / (float)N);
                var e1 = at[Mathf.Max(0, i - 3)] - at[i]; var e2 = at[i] - at[Mathf.Min(N - 1, i + 3)]; float turn = Vector2.SignedAngle(e2, e1) * Mathf.Deg2Rad * Mathf.Sign(seg[i].f) / (SP * 3); bent = Lerp(bent, turn, .5f);
                for (int j = 0; j < 4; j++) { float row = Rows[j]; if (row * bent < -.01f) row = Mathf.Sign(row) * Min(Abs(row), .85f / Abs(bent)); var q = at[i] + n * row * br - (j == 0 ? d * lag : Vector2.zero); sv[i * 4 + j] = U.W(q.x, q.y); sc[i * 4 + j] = col; }
            }
            skin.vertices = sv; skin.colors = sc; if (stage != shownStage) { shownStage = stage; skinM.mainTexture = skinF.mainTexture = Art.Tex("boss/gullet.body" + stage); for (int i = 1; i <= 3; i++) rig.Sprite("mask" + i).enabled = i == stage; rig.Sprite("eye").enabled = stage < 3; rig.Sprite("eye3").enabled = stage > 2; SortingGroup.UpdateAllSortingGroups(); } skinR.sharedMaterial = hit ? skinF : skinM;
            var tint = stage > 2 ? Css("#b48cff") : Css("#9ff4ff"); for (int i = 0; i < lamps.Length; i++) { float dist = 32 + i * 57.4f, u = dist / Len; int q = Mathf.Min(N - 1, Mathf.RoundToInt(dist / SP)); var p = at[q] ; lamps[i].transform.position = U.W(p.x, p.y); lamps[i].transform.localScale = Vector3.one * Lerp(.8f, .4f, u); float pu = .5f + .5f * Sin(clock * (phase > 1 ? 7 : 4) - i * 1.1f); lamps[i].color = tint.A((mode == "dormant" ? .12f : .2f + .7f * pu * pu) * (1 - tailK * Mathf.Clamp01((u - .45f) * 5)) * (1 - openK * .7f) * Mathf.Min(1, on[i])); if (on[i] > 1) { lamps[i].transform.localScale *= on[i]; lamps[i].color = tint.A(Mathf.Clamp01(on[i] * .7f)); } lamps[i].sortingOrder = mode == "intro" && !roared ? Art.FrontGrass + 3 : Art.Fill - 5; }
            // head
            float jx = mode == "dying" ? U.Rand(-3, 3) : 0, sgn = Abs(flipK) < .6f ? -.6f * Mathf.Sign(flipK + 1e-4f) : -flipK, gape = 1.5f + jaw * 44 + pouch * 6 + (mode == "dormant" ? Sin(clock * 1.4f) * 1.5f + 1.5f : 0); var root = rig.root; root.position = U.W(X + jx, Y); root.rotation = Quaternion.Euler(0, 0, 180 - an - gape * .3f * Mathf.Sign(sgn)); root.localScale = new Vector3(1 + jaw * .03f, sgn, 1); rig.Tint(Deep(Y));
            var lip = Quaternion.Euler(0, 0, gape); rig["jaw"].localRotation = lip; var sac = rig["sac"]; sac.localRotation = lip; sac.localScale = new Vector3(1, .1f + pouch * .95f + Sin(clock * 3) * .02f, 1); rig.Sprite("sac").enabled = pouch > .06f; var li = rig["lining"]; li.localRotation = Quaternion.Euler(0, 0, gape / 2); li.localScale = new Vector3(1 + pouch * .05f, Mathf.Tan(gape * .5f * Mathf.Deg2Rad) / .4877f, 1); rig.Sprite("lining").enabled = gape > 4;
            var cr = rig["crest"]; float fl = tele > 0 ? 1 : 0; cr.localRotation *= Quaternion.Euler(0, 0, -jaw * 9 + openK * 14 + fl * Sin(clock * 50) * 2); cr.localScale = Vector3.one * (1 + jaw * .1f - openK * .12f); rig["fin"].localRotation *= Quaternion.Euler(0, 0, jaw * -20 + Sin(clock * 3) * 4); rig.Sprite("eye.glow").color = (stage > 2 ? Css("#c08cff") : Color.white).A(rig.shut || lureOn == 0 ? 0 : tele > 0 ? .95f : .3f * (1 - openK));
            // the whip when it stands up out of the water, and the light: held out ahead of the brow, or sent up through the surface on its own
            float D2 = Min(dt, .05f); Vector2 lp, fw = new Vector2(Cos(an * Mathf.Deg2Rad), Sin(an * Mathf.Deg2Rad)), up = new Vector2(fw.y, -fw.x) * -sgn, root2 = new Vector2(X, Y) + up * 25 + fw * 4; whipR.enabled = tail != null && !tail.stalk; float ang = 0; if (tail != null) TailPts(tX, tY);
            if (whipR.enabled) { for (int i = 0; i < 13; i++) { int a = Mathf.Max(0, i - 1), z = Mathf.Min(12, i + 1); var d = new Vector2(tX[z] - tX[a], tY[z] - tY[a]).normalized; var n = new Vector2(d.y, -d.x) * 40; if (tail.dir < 0) n = -n; var o = new Vector2(tX[i], tY[i]); var c = Deep(tY[i]).A(i == 0 ? 0 : Mathf.Clamp01(tail.rise * 4)); for (int j = 0; j < 3; j++) { var q = o + n * (1 - j); wv[i * 3 + j] = U.W(q.x, q.y); wc[i * 3 + j] = c; } } whip.vertices = wv; whip.colors = wc; whipR.sharedMaterial = hit ? whipF : whipM; }
            if (tail != null && tail.stalk)
            {
                lp = new Vector2(tX[12], tY[12]); var p1 = new Vector2(tX[2], tY[2]); var kn = new Vector2(p1.x * 2 - tX[4], p1.y + 95); for (int i = 0; i < 20; i++) { Vector2 q; if (i < 9) { float t = i / 9f, m = 1 - t; q = m * m * root2 + 2 * m * t * kn + t * t * p1; } else q = new Vector2(tX[i - 7], tY[i - 7]); stem[i] = U.W(q.x, q.y); } lureP = lp; lureV = default; ang = tail.ang * -30;
            }
            else
            {
                var hang = root2 + fw * (78 - jaw * 26) + up * (62 + jaw * 16) + new Vector2(Sin(clock * 1.7f) * 5, 12 + Sin(clock * 2.3f) * 4); if (!lureSet || (lureP - hang).magnitude > 500) { lureSet = true; lureP = hang; lureV = default; } lureV += ((hang - lureP) * 130 - lureV * 13) * D2; lureP += lureV * D2; var off = lureP - root2; if (off.magnitude > 190) lureP = root2 + off.normalized * 190; lp = lureP; var kn = root2 + up * 92 + fw * 6; for (int i = 0; i < 20; i++) { float t = i / 19f, m = 1 - t; var q = m * m * root2 + 2 * m * t * kn + t * t * (lp - new Vector2(0, 9)); stem[i] = U.W(q.x, q.y); } ang = Mathf.Clamp(lureV.x * -.08f, -40, 40);
            }
            cord.enabled = rind.enabled = !away && lureOn > 0; cord.SetPositions(stem); rind.SetPositions(stem); cord.startColor = cord.endColor = Css("#8fb0c4") * Deep(Y);             float pulse = .8f + .2f * Sin(clock * 6), lk = lureK * (stage > 2 ? .85f : 1) * lureOn; bool lit = tail != null && tail.stalk || !away && !(hy < arena.y - 100 && sky); lure.enabled = halo.enabled = lit; lure.transform.position = halo.transform.position = U.W(lp.x, lp.y); lure.transform.localScale = Vector3.one * (tail != null && tail.stalk ? 1 : .62f); lure.transform.rotation = Quaternion.Euler(0, 0, ang + Sin(clock * 2.6f) * 9); lure.color = Color.Lerp(new Color(.35f, .42f, .6f), Color.white, Mathf.Clamp01(lk * 1.3f)); halo.color = Css("#ffe2a4").A((.12f + .88f * lk) * pulse); halo.transform.localScale = Vector3.one * (.3f + 1.05f * lk) * (.94f + .06f * pulse); if (light2) light2.intensity = lit ? lk * 1.3f * pulse : 0;
            // the jet
            spray.enabled = jet != null; if (jet != null) { var m = Mouth; spray.widthMultiplier = jet.w * 1.7f / 32 * (1 + Sin(clock * 60) * .08f); spray.textureScale = new Vector2(.5f / spray.widthMultiplier, 1); jetM.mainTextureOffset = new Vector2(-clock * 9, 0); jetM.color = tide ? Css("#b48cff") : Color.white; for (int i = 0; i < 8; i++) { float t = i / 7f; four[i] = U.W(Lerp(m.x, jet.b.x, t), Lerp(m.y, jet.b.y, t) + Sin(clock * 40 + i * 2) * 1.5f); } spray.SetPositions(four); }
            Water(dt);
        }
        void Water(float dt)
        {
            for (int i = pics.Count - 1; i >= 0; i--)
            {
                var p = pics[i]; p.t += dt; float f = p.t / p.life; if (f >= 1 || !p.r) { if (p.r) Kit.Kill(p.r.gameObject); pics.RemoveAt(i); continue; } var t = p.r.transform; if (p.kind == "splash") { float up = Sin(Mathf.Pow(f, .6f) * PI), wd = .7f + f * .7f; t.localScale = new Vector3(p.k * wd, Max(.02f, p.k * up), 1); p.r.color = p.r.color.A(Mathf.Clamp01((1 - f) * 3)); }
                else if (p.kind == "snap") { t.localScale = new Vector3(1, Lerp(1.5f, .7f, Min(1, f * 3)), 1) * p.k; p.r.color = Color.white.A(Mathf.Clamp01((1 - f) * 2.5f)); }
                else if (p.kind == "ripple") { t.localScale = new Vector3(1, .8f, 1) * p.k * (.25f + f * .95f); p.r.color = p.r.color.A((1 - f) * .85f); } else { p.vy += 1100 * dt; p.x += p.vx * dt; p.y += p.vy * dt; t.position = U.W(p.x, p.y); t.localRotation = Quaternion.Euler(0, 0, p.rot * p.t); t.localScale = Vector3.one * p.k; p.r.color = Color.white.A(Mathf.Clamp01((1 - f) * 4)); }
            }
            foreach (var s in slicks) { if (!s.r) continue; float grow = s.warn > 0 ? .25f + .25f * Min(1, s.t * 2) : Min(1, .5f + s.t * .8f), a = grow * Mathf.Clamp01((s.life + .6f) / .6f), wd = (s.x1 - s.x0) / 32; s.r.transform.position = U.W((s.x0 + s.x1) / 2, wet ? W - 5 : W - 3); s.r.transform.localScale = wet ? new Vector3(wd / 5.1f, (floor - W) / 32 / 2.9f * (.6f + .4f * grow), 1) : new Vector3(wd / 2.25f * (.4f + .6f * grow), 1, 1); s.r.color = Color.white.A(s.warn > 0 ? a * .8f : a); }
            if (!wet) return; tideA = Mathf.MoveTowards(tideA, tide || inked.Count > 0 ? 1 : 0, dt * (tide ? 6 : 1.2f)); seaR.enabled = foam.enabled = tideA > .01f; if (!seaR.enabled) return; int c = foamC.Length / 2, r = seaC.Length / c; float dying = mode == "dying" ? Mathf.Clamp01(1.5f - dieT) : 1; var ink = look.acid; for (int i = 0; i < c; i++) { float a = Mathf.Clamp01((tideR - Abs(poolL + i * 32 - tideX)) / 90 + .3f) * tideA * dying; for (int j = 0; j < r; j++) { float d = j / (r - 1f), near = Mathf.Clamp01(Hypot(poolL + i * 32 - bead.cx, (W + j * 32 - bead.cy) * 1.2f) / 118); /* it thins round Bead: whoever falls in can still see where to swim */ seaC[i * r + j] = Color.Lerp(Css("#4a2ba0"), Css("#06020f"), Mathf.Pow(d, .42f)).A(a * Mathf.Lerp(.8f, .95f, d) * Mathf.Lerp(.42f, 1, near * near)); } foamC[i * 2] = foamC[i * 2 + 1] = (Color.Lerp(ink, Color.white, .3f) * (1.35f + .25f * Sin(anim * 1.7f + i * .5f))).A(a); } sea.colors = seaC; foam.GetComponent<MeshFilter>().sharedMesh.colors = foamC; seaM.mainTextureOffset += new Vector2(.006f, .004f) * dt * 4; foamM.mainTextureOffset += new Vector2(.022f, 0) * dt;
        }
    }
}
