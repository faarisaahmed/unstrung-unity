using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// The Brine Matron, Mother of Tides: a hermit crab the size of a cottage in a drowned sewing basket. Bead's blunder wakes the children, and that wakes her.
    /// The water in the room is hers. It comes in when she calls and she swims it, breaches over it, and is left on her back when it goes. Then it comes in and stays.
    /// When the basket bursts she comes out soft, fast and furious, with a storm over her.
    [BossId("brinematron")]
    public class BrineMatron : Boss
    {
        const float D = 1 / 60f; const string A_ = "boss/brinematron."; float lo, hi; readonly float baseSpeed, GY; static Color Foam => Css("#d8f6ff"); static Color Rope => Css("#d9b27a");
        // pose, eased toward its targets. claw: -1 slammed, 0 at rest, 1 raised; inv: upside down on her spire; roll: on her back
        float tucked = 1, tuckTo = 1, claw, clawTo, reach, reachTo, snip, rear, rearTo, siphon, brood, roll, rollTo, inv, walkT, skitter, open, clock, fall; bool naked, bubbled, hunting; int stage, order = Art.Actor + 1;
        class Spout { public float x, warn, h; public bool fired, heard; } readonly List<Spout> spouts = new List<Spout>(); class Mark { public float x, t; } readonly List<Mark> marks = new List<Mark>(); class Pic { public string kind; public SpriteRenderer r; public float t, life, x, y, vx, vy, rot, k; } readonly List<Pic> pics = new List<Pic>(); SpriteRenderer wreck, shadow;

        public BrineMatron(Game g, Marker m) : base(g, m, new BossCfg { id = "brinematron", hp = 880, w = 200, h = 150, music = "boss_mid", glints = 180, introTime = 2.9f, staged = true, meet = 6.2f, stagger = 56, staggerWindow = 2.4f, staggerTime = 1.6f, warn = Css("#beefff") })
        {
            if (dead) return; GY = groundY; baseSpeed = speedMul * 1.06f; DB.Minion("{\"id\":\"matron_brood\",\"name\":\"Brineling\",\"hp\":14,\"dmg\":1,\"size\":[30,22],\"behavior\":\"hopper\",\"params\":{\"interval\":1.1,\"vx\":170,\"vy\":460,\"sight\":600},\"journal\":\"Each one hatched with a thimble too big for it, and each one scuttles straight at whatever upsets its mother.\"}");
            // she keeps out of the dye at the arena's ends
            lo = arena.x; hi = arena.x + arena.w; while (lo < cx && Room.Liquid(room.AtPx(lo + 2, GY - 8))) lo += 32; while (hi > cx && Room.Liquid(room.AtPx(hi - 2, GY - 8))) hi -= 32;
            speedMul = baseSpeed; tide = 12; N = Mathf.CeilToInt((arena.w + 128) / 16) + 1; sh = new float[N]; sv = new float[N]; seaV = new Vector3[N * 3]; seaC = new Color[N * 3]; topV = new Vector3[N * 2]; topC = new Color[N * 2]; var su = new Vector2[N * 3]; var tu = new Vector2[N * 2]; var st = new List<int>(); var tt = new List<int>(); sea = new Mesh(); crest = new Mesh(); sea.MarkDynamic(); crest.MarkDynamic();
            for (int i = 0; i < N; i++) { for (int k = 0; k < 3; k++) su[i * 3 + k] = new Vector2(i / 8f, -k * .9f); tu[i * 2] = new Vector2(i / 16f, 1); tu[i * 2 + 1] = new Vector2(i / 16f, 0); if (i == N - 1) break; for (int k = 0; k < 2; k++) { int a = i * 3 + k; st.AddRange(new[] { a, a + 3, a + 4, a, a + 4, a + 1 }); } { int a = i * 2; tt.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 }); } }
            sea.vertices = seaV; sea.uv = su; sea.colors = seaC; sea.triangles = st.ToArray(); crest.vertices = topV; crest.uv = tu; crest.colors = topC; crest.triangles = tt.ToArray(); seaR = Art.Mesh(g.actors, sea, Art.TexMat("tile/deep"), Art.FrontGrass - 2, "sea"); crestR = Art.Mesh(g.actors, crest, Art.TexMat("tile/surface"), Art.FrontGrass - 1, "crest"); foreach (var m_ in new[] { sea, crest }) m_.bounds = new Bounds(U.W(arena.x + arena.w / 2, GY), new Vector3(200, 80, 1));
            for (int i = 0; i < 9; i++) { var r = Art.Put(g.actors, A_ + "egg", Art.Actor + 5, default, .7f); cot.Add(new Cot { r = r, x = cx - 250 + i * 62, y = GY - 210 - Abs(i - 4) * -22 - (i % 2) * 44, seed = i * 1.7f }); }
            for (int i = 0; i < 2; i++) { rain[i] = Art.Put(g.actors, A_ + "rain", i == 0 ? Art.Actor - 2 : Art.FrontGrass + 2, default, 1, 0, false); rain[i].drawMode = SpriteDrawMode.Tiled; rain[i].size = new Vector2(80, 48); rain[i].enabled = false; } bolt = Art.Thread(g.actors, .2f, Art.FrontGrass + 3, Css("#f4fbff")); bolt.positionCount = 12; bolt.enabled = false; lamp = Art.Lamp(g.actors, Css("#bfeaff"), 0, 9); lamp2 = Art.Lamp(g.actors, Css("#ffe2c8"), 0, 4.5f);
            shadow = Art.Put(g.actors, A_ + "shadow", Art.Prop + 2, U.W(cx, GY - 1)); shadow.color = Color.clear;
        }
        float Ap(float v, float to, float rate) => v + (to - v) * Min(1, rate * D); float In(float X) => Clamp(X, lo + w / 2, hi - w / 2);

        // ================================================================= life
        class Cot { public SpriteRenderer r; public float x, y, seed; public bool gone; } readonly List<Cot> cot = new List<Cot>();
        /// A cork the size of a boat. It rides whatever the water does.
        class Late { public float t; public System.Action act; } readonly List<Late> later = new List<Late>(); float skyT = 2; bool screaming; class Roller { public Shot s; public float up; } readonly List<Roller> rollers = new List<Roller>();
        class Cork { public readonly DynSolid s = new DynSolid { oneway = true }; public float x, y, hx, vx, vy, k, tip; public SpriteRenderer pic; } readonly List<Cork> corks = new List<Cork>();
        readonly int N; readonly float[] sh, sv; readonly Vector3[] seaV, topV; readonly Color[] seaC, topC; readonly Mesh sea, crest; readonly MeshRenderer seaR, crestR; readonly SpriteRenderer[] rain = new SpriteRenderer[2]; readonly LineRenderer bolt; readonly UnityEngine.Rendering.Universal.Light2D lamp, lamp2; readonly Dictionary<Vector2Int, char> dry = new Dictionary<Vector2Int, char>();
        float tide, tideTo = 12, tideRate = 160, whirl, whirlTo, whirlX, heave, boltT, stormK, pitch, pitchTo, landX, slideX; int wet, shed; float shedT; bool ram, storm, washed; Vector2 leapFrom;
        public override void Step(float dt) { base.Step(dt); if (dead) return; Sea(dt); if (mode == "dying") Dying(dt); if (mode is "intro" or "fight" or "dying") g.cam.foe = new Vector2(cx, Min(GY - 130, cy - 40)); }

        // ================================================================= the water
        /// Height of the surface at X, in room pixels.
        float Surf(float X) { float i = Clamp((X - arena.x + 64) / 16, 0, N - 1.01f); int a = (int)i; float d = X - whirlX; return GY - tide - Lerp(sh[a], sh[a + 1], i - a) * Clamp(tide / 40, .15f, 1) - Swell(X) + whirl * 74 * Mathf.Exp(-d * d / 52000); }
        float Swell(float X) => Clamp(tide / 90, .1f, 1) * (Sin(X * .011f + clock * 1.7f) * (3 + stormK * 9) + Sin(X * .019f - clock * 2.3f) * (2 + stormK * 5));
        void Splash(float X, float power, float R = 90) { for (int i = 0; i < N; i++) { float d = (arena.x - 64 + i * 16 - X) / R; if (Abs(d) < 3) sv[i] += power * (1 - d * d) * Mathf.Exp(-d * d); } float s = Surf(X); fx.Fluff(X, s, (int)Min(26, Abs(power) / 14), Foam, Abs(power) * 1.1f, -1.57f, 2, .34f, .8f); fx.Bits(X, s, (int)Min(20, Abs(power) / 18), Foam, Abs(power) * 1.4f, -1.57f, 1.6f, .16f, .7f); }
        void Sea(float dt)
        {
            tide = Mathf.MoveTowards(tide, tideTo, tideRate * dt); whirl = Mathf.MoveTowards(whirl, whirlTo, dt * 1.4f); stormK = Mathf.MoveTowards(stormK, storm && mode == "fight" ? 1 : 0, dt * .7f); boltT -= dt;
            for (int n = 0; n < 2; n++) { for (int i = 0; i < N; i++) { float l = sh[i > 0 ? i - 1 : 0], r = sh[i < N - 1 ? i + 1 : i]; sv[i] += ((l + r - 2 * sh[i]) * 900 - sh[i] * 14 - sv[i] * 1.7f) * dt / 2; } for (int i = 0; i < N; i++) sh[i] = Clamp(sh[i] + sv[i] * dt / 2, -70, 110); }
            int rows = Mathf.RoundToInt(tide / 32); if (rows != wet) Wet(rows); if (Abs(tide - tideTo) > 6 && Rnd() < .5f) { float X = Clamp(bead.cx + Rand(-560, 560), arena.x, arena.x + arena.w); fx.Fluff(X, Surf(X), 1, Foam, 90, -1.57f, 1, .2f, .5f); }
            if (heave != 0 && mode == "fight") { bool afloat = bead.m.inWater || bead.m.grounded && corks.Exists(On); if (afloat && !bead.m.dashing) room.MoveX(ref bead.m.b, Sign(whirlX - bead.cx) * Min(Abs(whirlX - bead.cx), heave * dt)); }
            foreach (var c in corks) StepCork(c, dt);
            for (int i = rollers.Count - 1; i >= 0; i--) { var q = rollers[i]; if (q.s.dead) rollers.RemoveAt(i); else q.s.y = RollY - q.up - q.s.h / 2; }   // the waves ride the water, and go down with it
            if (mode == "fight") { Sky(dt); for (int i = later.Count - 1; i >= 0; i--) if ((later[i].t -= dt) <= 0) { var act = later[i].act; later.RemoveAt(i); act(); } }
        }
        /// The cells the water fills. The picture of it is the two meshes; the painted room is left alone.
        void Wet(int rows)
        {
            int a = Tile(arena.x), z = Tile(arena.x + arena.w - 1); for (int k = 0; k < Mathf.Max(rows, wet); k++) for (int X = a; X <= z; X++) { var p = new Vector2Int(X, FloorTy - 1 - k); if (!room.In(p.x, p.y)) continue; if (k < rows) { if (room.g[p.x, p.y] == ' ') { dry[p] = ' '; room.g[p.x, p.y] = '~'; } } else if (dry.TryGetValue(p, out var c)) { room.g[p.x, p.y] = c; dry.Remove(p); } } wet = rows;
        }
        /// The first pull of the tide takes the dye with it.
        void Wash() { if (washed) return; washed = true; int x0 = 999, x1 = -1, y0 = 999, y1 = -1; for (int X = Tile(arena.x); X <= Tile(arena.x + arena.w - 1); X++) for (int Y = Tile(arena.y); Y < FloorTy; Y++) if (room.In(X, Y) && room.g[X, Y] == '!') { x0 = Mathf.Min(x0, X); x1 = Mathf.Max(x1, X); y0 = Mathf.Min(y0, Y); y1 = Mathf.Max(y1, Y); } if (x1 >= 0) Carve(x0, y0, x1 - x0 + 1, y1 - y0 + 1, ' '); lo = arena.x; hi = arena.x + arena.w; }
        void Tide(float to, float rate) { tideTo = to; tideRate = rate; if (Abs(to - tide) > 40) Sfx("swim", 1.3f, to > tide ? .6f : .45f); }
        float Base => phase == 1 ? 12 : phase == 2 ? 192 : 112;

        bool On(Cork r) { var b = bead.m.b; return r.s.active && bead.m.grounded && Abs(b.y + b.h - r.y) < 5 && b.x < r.x + 76 && b.x + b.w > r.x - 76; }
        void Float(float X) { var c = new Cork { x = X, hx = X, y = GY + 40 }; c.pic = Art.Put(g.actors, A_ + "cork", Art.Actor - 1); c.s.box = new Box(X - 76, c.y, 152, 12); c.s.active = false; room.dyn.Add(c.s); corks.Add(c); }
        void Sink(Cork c) { room.dyn.Remove(c.s); if (c.pic) Kit.Kill(c.pic.gameObject); }
        void StepCork(Cork c, float dt)
        {
            bool on = On(c); c.k = Mathf.MoveTowards(c.k, 1, dt * .9f); float want = tide < 40 ? GY - 26 : Surf(c.x) - 15 + (on ? 7 : 0); c.vy += ((want - c.y) * 70 - c.vy * 9) * dt; float ny = Min(GY - 24, c.y + c.vy * dt); if (c.k < .5f) ny = Min(GY + 40, c.y + (want - c.y) * Min(1, dt * 2.4f));
            float tx = c.hx + Sin(clock * .5f + c.hx) * 26; c.vx += (Clamp((heave > 0 || whirl > .4f ? Lerp(tx, whirlX + Sign(c.hx - whirlX) * 210, .7f) : tx) - c.x, -90, 90) - c.vx) * dt * 2; float nx = Clamp(c.x + c.vx * dt, arena.x + 80, arena.x + arena.w - 80), dx = nx - c.x, dy = ny - c.y; c.x = nx; c.y = ny; c.s.active = c.k > .5f; c.s.box = new Box(nx - 76, ny, 152, 12); if (on) { room.MoveX(ref bead.m.b, dx); if (dy > 0 || !room.Blocked(bead.m.b.x, bead.m.b.y + dy, bead.m.b.w, bead.m.b.h)) bead.m.b.y += dy; } c.tip = Lerp(c.tip, (Surf(nx + 60) - Surf(nx - 60)) / 120 * -57 + (on ? Clamp((nx - bead.cx) / 9, -7, 7) : 0), Min(1, dt * 5));
        }
        void DrawSea(float dt)
        {
            bool on = tide > 2; seaR.enabled = crestR.enabled = on; var wc = Color.Lerp(Color.Lerp(look.water, Css("#5fd2ff"), .85f), Css("#4a86ac"), stormK * .7f); if (on) { float shallow = Mathf.Clamp01(tide / 60); for (int i = 0; i < N; i++) { float X = arena.x - 64 + i * 16, s = Surf(X); var top = U.W(X, s); var bot = U.W(X, Max(s + 2, GY + 5)); seaV[i * 3] = top; seaV[i * 3 + 1] = Vector3.Lerp(top, bot, .5f); seaV[i * 3 + 2] = bot; seaC[i * 3] = wc.A(.34f * shallow + .1f); seaC[i * 3 + 1] = wc.X(.8f).A(.43f * shallow + .1f); seaC[i * 3 + 2] = wc.X(.6f).A(.55f * shallow + .1f); float thin = Lerp(.4f, 1, shallow); topV[i * 2] = top + new Vector3(0, .24f * thin, 0); topV[i * 2 + 1] = top - new Vector3(0, .47f * thin, 0); topC[i * 2] = topC[i * 2 + 1] = Color.Lerp(wc, Color.white, .5f).A(Lerp(.6f, 1, shallow)); } sea.vertices = seaV; sea.colors = seaC; crest.vertices = topV; crest.colors = topC; }
            foreach (var c in corks) { c.pic.transform.position = U.W(c.x, c.y); c.pic.transform.localScale = Vector3.one * (.95f * Mathf.SmoothStep(.3f, 1, c.k)); c.pic.transform.localRotation = Quaternion.Euler(0, 0, c.tip); c.pic.color = Color.white.A(Mathf.Clamp01(c.k * 3)); }
            foreach (var c in cot) { c.r.enabled = !c.gone; if (c.gone) continue; float near = Mathf.Clamp01(1 - Hypot(bead.cx - c.x, bead.cy - c.y) / 260); c.r.transform.position = U.W(c.x + Sin(clock * .7f + c.seed) * 9 + (near > 0 ? Sin(clock * 40) * near * 2 : 0), c.y + Sin(clock * 1.1f + c.seed) * 8); c.r.transform.localRotation = Quaternion.Euler(0, 0, Sin(clock * .8f + c.seed) * 14); }
            for (int i = 0; i < 2; i++) { var r = rain[i]; r.enabled = stormK > .02f; if (!r.enabled) continue; float v = i == 0 ? 15 : 21, q = clock * v, s = i == 0 ? 1 : 1.5f; r.transform.localScale = Vector3.one * s; r.transform.position = U.W(arena.x + arena.w / 2, GY - 330) + new Vector3(-Mathf.Repeat(q * .22f, 8 * s), -Mathf.Repeat(q, 8 * s), 0); r.color = Color.white.A(stormK * (i == 0 ? .35f : .6f)); }
            bolt.enabled = boltT > 0; if (bolt.enabled) bolt.widthMultiplier = .26f * Mathf.Clamp01(boltT * 6); lamp2.transform.position = U.W(bead.cx, bead.cy); lamp2.intensity = Mathf.Lerp(lamp2.intensity, mode == "fight" ? (stormK * .8f + Mathf.Clamp01(tide / 150) * .5f) : 0, U.Damp(5, dt)); lamp.transform.position = U.W(cx, cy - 60); lamp.intensity = Mathf.Lerp(lamp.intensity, mode is "fight" or "dying" ? stormK * 1.3f : 0, U.Damp(5, dt)); if (wreck) { float X = wreck.transform.position.x * 32; wreck.transform.position = U.W(X, Min(GY + 8, Surf(X) + 96)); wreck.transform.localRotation = Quaternion.Euler(0, 0, Sin(clock * .9f) * 2.4f); }
        }

        // ================================================================= the entrance: somebody woke the children
        /// The basket rocks like a cradle under a ring of sleeping bubbles. They shiver when Bead comes near.
        protected override void Idle(float dt) { pitchTo = Sin(clock * 1.3f) * 4; tide = tideTo = 11 + Sin(clock * 1.3f) * 7; Animate(dt); Sea(dt); if (Rnd() < .02f) fx.Fluff(cx - 40, GY - 90, 1, Foam, 40, -1.57f, .6f, .16f, 1.6f); }
        protected override void Think(float dt) => Animate(dt);
        protected override void OnStart() { Seal(); Wide(1.28f); noPhysics = true; slideX = cx; if (!Met) return; foreach (var c in cot) Pop(c); Wash(); }
        void Pop(Cot c) { if (c.gone) return; c.gone = true; fx.Ring(c.x, c.y, 6, 40, .25f, Foam); fx.Fluff(c.x, c.y, 5, Foam, 200, 0, TAU, .2f, .4f); Sfx("glassHit", .5f, 1.5f); }
        void Rear() { rearTo = clawTo = 1; var m = Mouth; Sfx("splash", 1.2f, .8f); Shake(7, .6f); fx.Fluff(m.x, m.y, 14, Foam, 240, -1.57f, 3, .35f, .8f); fx.Ring(m.x, m.y, 20, 300, .6f, Foam); }
        protected override void IntroUpdate(float dt, float t)
        {
            if (Met)
            {   // straight up on a spout, over once, down with her claws out
                FacePlayer(); if (At(t, dt, .1f)) { Tide(70, 400); New("spout", cx, GY + 4, .6f, 1); Splash(cx, 300, 130); Sfx("splash", 1.3f, .7f); Shake(6, .4f); } if (t < 1.15f) { float k = Mathf.Clamp01((t - .1f) / 1.05f); y = GY - h - Sin(k * PI) * 230; pitchTo = pitch = -360 * Ease(k); if (k > .5f) { tuckTo = 0; clawTo = .8f; } }
                if (At(t, dt, 1.15f)) { y = GY - h; pitch = pitchTo = 0; Sfx("slam", 1.2f); Shake(9, .4f); Splash(cx, -260, 150); Dust(cx, 18); clawTo = -1; } if (At(t, dt, 1.5f)) { Rear(); Tide(12, 90); } if (At(t, dt, 2.5f)) { rearTo = clawTo = 0; noPhysics = false; } Animate(dt); return;
            }
            int from = bead.cx < cx ? 0 : cot.Count - 1, way = from == 0 ? 1 : -1; for (int i = 0; i < cot.Count; i++) if (At(t, dt, .25f + i * (.17f - i * .008f))) Pop(cot[from + i * way]);                         // one goes, and the rest go after it
            float edge = arena.x + arena.w - 120; g.cam.focusZoom = 1; g.cam.focus = new Vector2(Lerp((bead.cx + slideX) / 2, Clamp(bead.cx + 60, arena.x + 400, arena.x + arena.w - 600), Ease(Mathf.Clamp01((t - 1.7f) / 1.1f))), GY - 190);
            pitchTo = t < 1.3f ? Sin(t * (6 + t * 9)) * (4 + t * 5) : 0; if (At(t, dt, 1.35f)) { Sfx("tick", 1, .4f); }                                                       // the cradle stops
            if (At(t, dt, 1.65f)) { Tide(0, 60); Sfx("swim", 1.4f, .4f); Wash(); } if (t > 1.65f && t < 2.9f) { float k = (t - 1.65f) / 1.25f; x = Lerp(slideX, edge, k * k) - w / 2; pitchTo = -9; if (Rnd() < .8f) fx.Spark(Rand(arena.x + 200, edge), GY - Rand(2, 14), 1, Foam, 520, 0, .1f, .16f, .5f); if (Rnd() < .3f) fx.Fluff(cx - 100, GY - 8, 1, Foam, 160, PI, 1, .3f, .6f); }    // the water goes out, and takes the cradle with it
            if (t > 3 && t < 3.6f) { Shake((t - 3) * 9, .1f); pitchTo = 0; }                                                                                                       // an empty room. Something is coming back
            if (At(t, dt, 3.45f)) { Tide(150, 330); Sfx("splash", 1.4f, .5f); tuckTo = 0; for (int i = N * 2 / 3; i < N; i++) sv[i] += 420; var p = New("tide", edge - 200, GY + 4, .5f, 1); p.r.flipX = false; }
            if (At(t, dt, 3.75f)) { leapFrom = new Vector2(cx, GY); facing = -1; landX = bead.cx - 330 > arena.x + 160 ? bead.cx - 330 : bead.cx + 330; reachTo = .4f; skitter = 1; Splash(cx, 380, 130); Sfx("leap", 1.3f, .6f); }
            if (t >= 3.75f && t < 4.85f) { float k = (t - 3.75f) / 1.1f; Arc(leapFrom, landX, 340, k); if (At(t, dt, 4.2f)) { Reveal(null, .5f); Sfx("whip", 1, .5f); g.SlowMo(.4f, .3f); } }                                                  // over Bead's head, the whole length of her
            if (At(t, dt, 4.85f)) { Arc(leapFrom, landX, 340, 1); pitchTo = reachTo = skitter = 0; Splash(cx, -420, 170); Sfx("slam", 1.5f, .7f); Shake(13, .5f); g.cam.Punch(.8f); Tide(12, 110); FacePlayer(); clawTo = -1; } if (t > 3.8f) g.cam.focus = new Vector2(Lerp(g.cam.pos.x * 32, (bead.cx * 1.2f + (t < 4.85f ? cx : landX) * .8f) / 2, .16f), GY - (t < 4.7f ? 260 : 200));
            if (At(t, dt, 5.15f)) Rear(); if (At(t, dt, 5.95f)) { rearTo = clawTo = 0; noPhysics = false; } Animate(dt);
        }
        static bool At(float t, float dt, float when) => t >= when && t - dt < when;
        /// k 0..1 along a leap from a foot point to X on the floor, `up` px over the higher end, nose first.
        void Arc(Vector2 from, float X, float up, float k) { float x0 = from.x, y0 = from.y; k = Mathf.Clamp01(k); x = Lerp(x0, X, k) - w / 2; float y1 = Lerp(y0, GY, k) - 4 * up * k * (1 - k); y = y1 - h; float slope = (GY - y0 - 4 * up * (1 - 2 * k)); pitchTo = Clamp(-slope / Max(200, Abs(X - x0)) * 57, -48, 48); }

        protected override void OnPhase(int p) { speedMul = baseSpeed * (1 + .07f * (p - 1)); Interrupt(p == 2 ? Bellow() : Shatter()); noStagger = true; }
        protected override void OnInterrupt()
        {
            inv = 0; hunting = ram = false; reachTo = 0; reach = Min(reach, .5f); skitter = open = rollTo = clawTo = rearTo = tele = 0; pitchTo = heave = whirlTo = 0; shed = 0; harmful = hittable = mode == "fight"; noStagger = airborne = noPhysics = false; surface = "floor"; feet = 0; if (!naked) tuckTo = 0; if (y + h > GY) { y = GY - h; vy = 0; } spouts.Clear(); later.Clear(); screaming = false; if (mode == "fight") { Tide(Base, 160); Light(.5f); }
        }
        void Light(float sec) { if (phase > 2) Mood("#9cc0e4", .74f, sec, .25f); else if (phase > 1) Mood("#b4e2ff", 1, sec, .18f); else Mood("#ffffff", 1.05f, sec, .05f); }
        protected override void OnDeath() { OnInterrupt(); marks.Clear(); tuckTo = 0; vx = 0; storm = false; Tide(0, 110); Mood("#dff4ff", 1.05f, 1.5f); g.cam.focus = new Vector2(cx * .7f + bead.cx * .3f, GY - 170); g.cam.focusZoom = .95f; }
        void Dying(float dt)
        {   // rears up, claws high, then her legs go and she keels over as the last of the water leaves
            if (y + h < GY) { vy = Min(vy + 1500 * dt, 700); y = Min(GY - h, y + vy * dt); } float k = dieT; rearTo = clawTo = k < 1.1f ? 1 : -1; if (k > 1.1f) { if (fall == 0) { Sfx("slam", 1.4f, .8f); Shake(9, .4f); Dust(cx, 22); Splash(cx, -200); } fall = Ap(Max(fall, .01f), 1, 9); } skitter = k < 1.1f ? 1 : 0; Animate(dt);
        }
        protected override void OnFinish() { g.cam.focus = null; Wet(0); Unseal(); Clear(); for (int i = 0; i < 14; i++) Fling("rope", cx + Rand(-90, 90), GY - Rand(30, 220), 1); fx.Fluff(cx, GY - 60, 24, Foam, 420, -1.57f, 3, .4f, 1.2f); if (naked && wreck) { fx.Dust(wreck.transform.position.x * 32, GY, 12, look.dust, 200); } }
        void Clear() { foreach (var c in corks) Sink(c); corks.Clear(); foreach (var r in rain) if (r) r.enabled = false; if (bolt) bolt.enabled = false; if (seaR) seaR.enabled = crestR.enabled = false; if (lamp) lamp.intensity = lamp2.intensity = 0; }
        public override void Gone() { Wet(0); Unseal(); Clear(); foreach (var p in pics) if (p.r) Kit.Kill(p.r.gameObject); foreach (var c in cot) if (c.r) Kit.Kill(c.r.gameObject); foreach (var r in rain) if (r) Kit.Kill(r.gameObject); if (wreck) Kit.Kill(wreck.gameObject); if (shadow) Kit.Kill(shadow.gameObject); if (bolt) Kit.Kill(bolt.gameObject); if (lamp) { Kit.Kill(lamp.gameObject); Kit.Kill(lamp2.gameObject); } if (seaR) Kit.Kill(seaR.gameObject); if (crestR) Kit.Kill(crestR.gameObject); if (sea) Kit.Kill(sea); if (crest) Kit.Kill(crest); }

        // The arena's gates can be hopped over, so the doorways themselves are pinned shut while the fight lasts.
        readonly List<DynSolid> seals = new List<DynSolid>(); readonly List<GameObject> sealPins = new List<GameObject>();
        void Seal()
        {
            foreach (var d in room.doors.Values) { if (d.room == null || d.x1 < 0) continue; var q = new Box(d.x0 * 32, d.y0 * 32, (d.x1 - d.x0 + 1) * 32, (d.y1 - d.y0 + 1) * 32); var s = new DynSolid { box = q }; room.dyn.Add(s); seals.Add(s); float len = q.h / 32; for (int i = 0; i < 2; i++) { var r = Art.Put(g.actors, "prop/gate.pin", Art.Fill - 2, U.W(q.x + 8 + i * 16, q.y + q.h) + new Vector3(0, len + .45f, 0)); r.transform.localScale = new Vector3(.62f, (len + .7f) / 3.33f, 1); sealPins.Add(r.gameObject); } }
        }
        void Unseal() { foreach (var s in seals) room.dyn.Remove(s); seals.Clear(); foreach (var o in sealPins) if (o) Kit.Kill(o); sealPins.Clear(); }

        protected override Box BodyBox() { if (inv > .5f) return new Box(cx - 80, y + h - 300, 160, 300); if (naked) return new Box(cx - 70, y + 40, 140, h - 40); return new Box(x + 12, y + 8, w - 24, h - 8); }
        public override IEnumerable<Box> HurtBoxes() { yield return BodyBox(); if (tucked < .5f && inv <= .5f) yield return Lump("mask1", 0, .1f, 92, 104); if (inv > .5f || naked) yield break; foreach (var q in Limb("shell1", 1, 1.6f, 3, 4.4f, 46)) yield return q; foreach (var q in Limb("shell1", 3.4f, 5, 5, 6.8f, 24)) yield return q; }
        public override IEnumerable<Box> HitBoxes()
        {   // brushing past her is harmless. Being landed on is not
            if (ram) { var q = BodyBox(); yield return new Box(q.x + 14, q.y + 12, q.w - 28, q.h - 12); } foreach (var z in hits) yield return z;
        }
        bool Shut => tucked > .5f && inv <= 0; protected override bool Shielded(int dir) => Shut && !(dir == 0 && bead.cy < y + 30);
        public override void Hurt(float dmg, int dir, string src) { if (Shut && src != "bonk" && dmg < 100 && mode == "fight") { Sfx("clink"); fx.Spark(cx, y + 20, 6, Palette.Steel, 260); return; } base.Hurt(dmg * (naked ? 1.3f : 1) * (open > 0 && !stunned ? 1.55f : 1), dir, src); if (tucked > .5f) fx.Bits(cx, y + 10, 8, Rope, 260); }

        Vector2 At(float ax, float ay) => new Vector2(cx - facing * ax / 4f, y + h + ay / 4f); // a point of the drawing (px, facing left) in the room
        Vector2 Mouth => At(-404, -200 - rear * 86); Vector2 Hand { get { var q = Wrist(out _); return At(q.x - 280, q.y); } } float Front(float W) => facing > 0 ? x + w - 20 : x + 20 - W;
        void Dust(float X, int n) { fx.Dust(X, GY, n, look.dust, 300); fx.Bits(X, GY - 6, n / 2, Foam, 380, -1.57f, 2.4f, .16f, .6f); }

        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.3f); yield return Down(); Shake(7); g.SlowMo(.3f, .3f); fx.Spark(cx, y + 30, 14, Foam, 420); fx.Bits(cx, y + 40, 12, naked ? Css("#f3bfae") : Rope, 340); tuckTo = clawTo = reachTo = 0; rollTo = 1; yield return .16f; Shake(5); Dust(cx, 14); yield return cfg.staggerTime; rollTo = 0; yield return .35f; stunned = false;
        }

        void Animate(float dt)
        {
            clock += dt; tucked = Ap(tucked, tuckTo, 7); claw = Ap(claw, clawTo, clawTo < claw - .3f ? 26 : 9); reach = Ap(reach, reachTo, reachTo > reach ? 22 : 6); rear = Ap(rear, rearTo, 6); roll = Ap(roll, rollTo, 7); snip = Max(0, snip - dt * 3); siphon = Max(0, siphon - dt * 1.5f); brood = Max(0, brood - dt * 1.2f); walkT += (Abs(vx) + skitter * 600) * dt * .06f; if (!noPhysics && (mode is "fight" or "dying")) x = Clamp(x, lo, hi - w);
            if (shed > 0 && surface == "ceil" && mode == "fight" && (shedT -= dt) <= 0) { shedT = shed % 3 == 1 ? .5f : .26f; shed--; marks.Add(new Mark { x = cx, t = .3f }); WarnFloor(cx - 16, 32, 1.1f, 18); }
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t -= dt; if (Rnd() < .25f) fx.Bits(m.x + Rand(-6, 6), arena.y + 6, 1, Rope, 60, 1.57f, .4f, .12f, .7f); if (m.t <= 0) { marks.RemoveAt(i); var s = Fire(m.x, arena.y + 10, 0, 520, new Opt { art = "none", gravity = 900, r = 9, life = 3, noScale = true, color = "#bcc4d3", onDie = q => { if (q.cy > GY - 60) { fx.Bits(q.cx, GY - 6, 5, Palette.Steel, 260); fx.Dust(q.cx, GY, 3, look.dust, 120); } } }); Art.Put(s.tr, A_ + "thimble", Art.Actor + 8, default, .62f); } }
            if (mode == "fight")
            {
                bool any = false; foreach (var s in spouts) { s.warn -= dt; if (s.warn > 0) { if (Rnd() < .3f) fx.Bits(s.x + Rand(-18, 18), GY - 2, 1, Foam, 190, -1.57f, .7f, .14f, .4f); if (Rnd() < .05f) New("foam", s.x, GY, .4f, .55f); } else { s.fired = any = true; Zone(s.x - 28, GY - s.h, 56, s.h, .45f); New("spout", s.x, GY + 4, .5f, s.h / 236); fx.Fluff(s.x, GY - 4, 5, Foam, 420, -1.57f, .7f, .3f, .6f); } }
                if (any) { Sfx("splash", 1.3f, .85f); Shake(4, .14f); spouts.RemoveAll(s => s.fired); } if (Rnd() < .04f && tucked < .5f) { var m = Mouth; fx.Fluff(m.x, m.y, 1, Foam, 50, -1.57f, 1, .16f, 1.2f); } if (naked && Rnd() < .12f) fx.Bits(cx - facing * 30 + Rand(-30, 30), GY - 60, 1, Css("#f3bfae"), 60, 1.57f, 1, .1f, .6f);
            }
            for (int i = pics.Count - 1; i >= 0; i--) { var p = pics[i]; if ((p.t += dt) >= p.life) { Kit.Kill(p.r.gameObject); pics.RemoveAt(i); continue; } if (p.kind is "rope" or "thimble") { p.vy += 1000 * dt; p.x += p.vx * dt; p.y += p.vy * dt; if (p.y > GY - 6 && p.vy > 0) { p.y = GY - 6; p.vy *= -.35f; p.vx *= .6f; p.rot *= .5f; } } }
            if (stage != (naked ? 3 : phase > 1 ? 2 : 1)) { stage = naked ? 3 : phase > 1 ? 2 : 1; if (rig != null) { for (int i = 1; i < 4; i++) { rig.Sprite("mask" + i).enabled = i == stage; if (i < 3) rig.Sprite("shell" + i).enabled = i == stage; } rig.Sprite("belly").enabled = naked; foreach (var n in new[] { "kelp", "brood", "brood.glow" }) rig.Sprite(n).enabled = !naked; } SortingGroup.UpdateAllSortingGroups(); }
        }
        Pic New(string kind, float X, float Y, float life, float k) { var r = Art.Put(g.actors, A_ + kind, kind is "tide" or "spout" or "foam" ? Art.Actor + 7 : Art.Actor + 9, U.W(X, Y), .01f); var p = new Pic { kind = kind, r = r, life = life, x = X, y = Y, k = k }; if (kind is "spout" or "foam") r.flipX = Rnd() < .5f; pics.Add(p); return p; }
        void Fling(string kind, float X, float Y, float k) { var p = New(kind, X, Y, Rand(.9f, 1.5f), k); p.vx = Rand(-360, 360); p.vy = Rand(-620, -200); p.rot = Rand(-420, 420); }

        // ================================================================= what she does
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); int eggs = minions.Count; foreach (var e in g.ents) if (e is Egg q && !q.dead) eggs++; bool P1 = phase == 1, P2 = phase == 2, P3 = phase > 2;
            yield return new Attack("claw", Crush, P1 ? 2.4f : 0); yield return new Attack("breach", Breach, P3 ? 0 : 2.6f); yield return new Attack("eggs", Nursery, eggs < 3 ? P3 ? 1.1f : 1.8f : 0); yield return new Attack("undertow", Undertow, P3 ? 0 : 2); yield return new Attack("drop", SpireDrop, P3 ? 0 : 2);
            yield return new Attack("snap", Snap, P2 ? 2.4f : 0); yield return new Attack("geysers", Geysers, P2 ? 1.3f : P3 ? 1.6f : 0); yield return new Attack("maelstrom", Maelstrom, P2 ? 2 : 0);
            yield return new Attack("scuttle", Scuttle, P3 ? 2 : 0); yield return new Attack("leap", Pinball, P3 ? 2.8f : 0); yield return new Attack("storm", Storm, P3 ? 2.4f : 0);
        }
        IEnumerator During(float sec, System.Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += D) { fn(t / T); yield return null; } fn(1); }
        IEnumerator Run(float X, float speed, float maxT) { X = In(X); for (float t = 0; t < maxT; t += D) { float dx = X - cx; if (Abs(dx) < 16 || hitWall) break; vx = Sign(dx) * speed * speedMul; if (Rnd() < .2f) fx.Dust(cx + Rand(-70, 70), GY, 1, look.dust, 90); yield return null; } vx = 0; }

        /// A low sweep (jump it), then the shears go up and hold before they fall. Later a third beat: a long thrust, or two quick snips.
        IEnumerator Crush()
        {
            FacePlayer(); if (DistX() > 200) yield return Run(bead.cx - DirTo() * 170, naked ? 380 : 250, 1); FacePlayer(); int f = facing; float fast = naked ? .92f : 1; clawTo = .2f; rearTo = .2f; tele = .45f * fast; Sfx("rustle"); var r1 = new Box(Front(228), GY - 58, 228, 58); Warn(r1.x, r1.y, r1.w, r1.h, Read(.45f * fast)); yield return Read(.45f * fast);
            clawTo = -1; Sfx("slash"); Zone(r1.x, r1.y, r1.w, r1.h, .12f); fx.Fluff(cx + f * 170, GY - 6, 8, Foam, 260, -1.57f + f * .6f, .9f, .25f, .5f); yield return .22f;
            FacePlayer(); f = facing; clawTo = rearTo = 1; float hold = (phase >= 2 ? Pick(.55f, .85f) : .75f) * fast; tele = hold; Sfx("rustle", 1, .7f); var r2 = new Box(Front(222), GY - 170, 222, 170); Warn(r2.x, r2.y, r2.w, r2.h, hold); yield return hold;
            clawTo = -1; rearTo = 0; Sfx("slam"); Shake(8); g.HitStop(.03f); Zone(r2.x, r2.y, r2.w, r2.h, .14f); Dust(cx + f * 180, 14); Chase(.55f, 3);
            if (phase >= 2)
            {
                yield return .2f; FacePlayer();
                if (DistX() > 230)
                {   // the long thrust, at mid height: stay on the ground
                    clawTo = 0; reachTo = -.15f; tele = .42f; var r3 = new Box(Front(330), GY - 120, 330, 74); Warn(r3.x, r3.y, r3.w, r3.h, Read(.42f)); yield return Read(.42f); reachTo = 1; Sfx("whip"); Zone(r3.x, r3.y, r3.w, r3.h, .14f); yield return .2f; open = 1; yield return .6f; reachTo = open = 0; yield return .3f; yield break;
                }
                for (int i = 0; i < 2; i++) { FacePlayer(); clawTo = .55f; var r4 = new Box(Front(120), GY - 96, 120, 70); tele = .42f; Warn(r4.x, r4.y, r4.w, r4.h, Read(.42f)); yield return Read(.42f); snip = 1; Sfx("slash", 1, 1.2f); Zone(r4.x, r4.y, r4.w, r4.h, .1f); yield return .18f; }
            }
            open = 1; yield return naked ? .55f : .85f; open = 0; clawTo = 0; yield return .35f; // stuck in the floor
        }

        /// Eggs in bubbles, blown after Bead. Pop them, or they sink and hatch.
        IEnumerator Eggs()
        {
            FacePlayer(); rearTo = siphon = brood = 1; tele = .55f; Sfx("charge"); var m = Mouth; WarnCircle(m.x, m.y, 40, .55f); yield return .55f; int n = naked ? 4 : phase >= 2 ? 3 : 2;
            for (int i = 0; i < n; i++) { m = Mouth; float a = -PI / 2 + facing * (.45f + i * .32f); g.Add(new Egg(this, m.x, m.y - 10, Cos(a) * 240, Sin(a) * 240, 4 + i * .35f)); Sfx("splash", .8f, 1.3f); siphon = 1; fx.Fluff(m.x, m.y, 3, Foam, 160, a, 1, .2f, .5f); if (surface == "floor") yield return .28f; else yield return During(.28f, _ => { skitter = 1; y = Max(y - 4.5f, Ceil + 40); }); } rearTo = skitter = 0; yield return surface == "floor" ? .8f : .3f;
        }

        // ---- getting about
        /// The wall to go to: the one nearest Bead that is not right on top of Bead.
        int Wall { get { float l = bead.cx - lo, r = hi - bead.cx; return l > 460 && (l < r || r <= 460) ? -1 : 1; } }
        float Mid => (lo + hi) / 2; float Ceil => CeilY(780);
        /// Down off whatever she is on, feet first.
        IEnumerator Down() { ram = false; if (surface != "floor") yield return Drop(cx, .35f); noPhysics = false; for (float t = 0; t < .8f && y + h < GY - 3; t += D) yield return null; }
        /// Along the bottom, fast, with only the spire showing over the water.
        IEnumerator Swim(float X, float speed = 760) { X = In(X); noPhysics = false; skitter = 1; for (float t = 0; t < 2.6f; t += D) { float dx = X - cx; if (Abs(dx) < 18 || hitWall && t > .1f) break; vx = Sign(dx) * Min(Abs(dx) * 9 + 60, speed * speedMul); facing = Sign(dx); pitchTo = -5; if (tide > 60) { int i = (int)Clamp((cx + facing * 40 - arena.x + 64) / 16, 1, N - 2); sv[i] += 34; if (Rnd() < .5f) fx.Fluff(cx + Rand(-40, 40), Surf(cx), 1, Foam, 120, -1.57f, 1.2f, .26f, .5f); } else if (Rnd() < .4f) fx.Dust(cx + Rand(-70, 70), GY, 1, look.dust, 120); if ((int)(t * 60) % 16 == 0) Sfx(tide > 60 ? "swim" : "rustle", .6f, .7f); yield return null; } vx = skitter = pitchTo = 0; }
        List<Fx.LineWarning> Trail(System.Func<float, Vector2> path, float W, float life, int n = 8) { var l = new List<Fx.LineWarning>(); for (int i = 0; i < n; i++) { var a = path(i / (float)n); var b = path((i + 1) / (float)n); l.Add(WarnLine(a.x, a.y, b.x, b.y, W, life)); } return l; }
        /// No warning is ever on the screen for less than .46 of a real second, however fast she has got.
        float Read(float sec) => Max(sec, .46f * speedMul * Game.Pace);
        /// Where Bead will be if it keeps going the way it is going.
        float Ahead(float sec) => In(bead.cx + Clamp(bead.m.vx * sec, -150, 150));
        void Later(float sec, System.Action act) => later.Add(new Late { t = sec / speedMul, act = act });
        /// What she displaces goes somewhere: a low roller each way from where she came down. Over it, or under it where the water is deep.
        void Wakes(float X) { foreach (int s in new[] { -1, 1 }) { float x0 = X + s * 165; if (x0 < arena.x + 20 || x0 > arena.x + arena.w - 20) continue; float sp = 400; var q = Fire(x0, RollY - 28, s * sp, 0, new Opt { art = "none", r = 0, boxW = 58, boxH = 54, life = 1.15f, pierce = true, ignoreWalls = true, noScale = true }); Art.Put(q.tr, A_ + "tide", Art.Actor + 7, new Vector2(0, -30 / 32f), .6f).flipX = s > 0; rollers.Add(new Roller { s = q, up = 28 }); } }
        float RollY => GY - Max(0, tide - 16);
        /// A roller from one end of the room, chalked where it rises.
        void Surge(int d, float lead) { lead = Read(lead); float x0 = (d > 0 ? arena.x : arena.x + arena.w) + d * 48, wy = RollY; Warn(x0 - 48, wy - 92, 96, 92, lead); var p = New("tide", x0, wy + 4, lead / speedMul, 1); p.r.flipX = d > 0; Sfx("splash", 1.1f, .7f); Later(lead, () => { float sp = 430; var s = Fire(x0, wy - 46, d * sp, 0, new Opt { art = "none", r = 0, boxW = 88, boxH = 86, life = (arena.w + 96) / sp, pierce = true, ignoreWalls = true, noScale = true }); Art.Put(s.tr, A_ + "tide", Art.Actor + 7, new Vector2(0, -50 / 32f), .9f).flipX = d > 0; rollers.Add(new Roller { s = s, up = 46 }); }); }
        /// Up through the floor on the side Bead went to, and again a step further on: turn back, do not run on.
        void Chase(float T, int n = 2)
        {
            T = Read(T); float X = Ahead(.4f), way = Abs(bead.m.vx) > 60 ? Sign(bead.m.vx) : Sign(bead.cx - cx), H = Max(150, tide + 66); for (int i = 0; i < n; i++) { float q = X + way * i * 118, t = T + i * .26f; if (q < arena.x + 40 || q > arena.x + arena.w - 40) break; spouts.Add(new Spout { x = q, warn = t / speedMul, h = H }); Warn(q - 28, GY - H, 56, H, t, Foam); }
        }
        /// Lightning looks for Bead by itself while she is busy.
        void Sky(float dt) { if (!storm || !naked || mode != "fight" || stunned || open > 0 || screaming) { skyT = Max(skyT, .8f); return; } if ((skyT -= dt) > 0) return; skyT = 1.9f; float X = Clamp(Ahead(.35f), arena.x + 40, arena.x + arena.w - 40), T = .85f; Warn(X - 34, Ceil, 68, GY - Ceil, T); Later(T, () => { Strike(X); Zone(X - 28, Ceil, 56, GY - Ceil, .1f); }); }
        /// One of the children, washed out of the basket.
        void Stray() { int n = minions.FindAll(m => !m.dead).Count; foreach (var e in g.ents) if (e is Egg q && !q.dead) n++; if (n >= 3) return; var o = Mouth; g.Add(new Egg(this, o.x, o.y - 10, -facing * 120, -260, 3.2f)); Sfx("splash", .8f, 1.3f); }
        /// Out of wherever she is, over the top, and down on X. The landing is the hit; so is she, all the way.
        IEnumerator Leap(float X, float up, float hold, float T, bool feint = false, bool wake = true)
        {
            if (feint)
            {   // she sets herself for where Bead is, checks, and goes for where Bead went
                float X0 = In(X); var f0 = new Vector2(cx, y + h); if (Abs(X0 - f0.x) < 40) X0 = In(X0 + Sign(Mid - X0) * 60); facing = X0 > cx ? 1 : -1; var sham = Trail(k => new Vector2(Lerp(f0.x, X0, k), Lerp(f0.y, GY, k) - 4 * up * k * (1 - k) - 80), 150, .8f); var pad = Warn(X0 - 135, GY - Max(110, tide + 40), 270, Max(110, tide + 40), .8f); tele = .5f; Sfx("charge", .7f, .6f); rearTo = -.5f; clawTo = .6f; yield return .5f;
                foreach (var l in sham) l.dead = true; pad.dead = true; rearTo = .6f; clawTo = 1; Sfx("rustle", 1.1f, 1.3f); fx.Fluff(cx, cy, 6, Foam, 220, -1.57f, 2, .25f, .5f); yield return .14f; X = Ahead(.3f);
            }
            hold = Read(hold); X = In(X); var from = new Vector2(cx, y + h); if (Abs(X - from.x) < 40) X = In(X + Sign(Mid - X) * 60); facing = X > cx ? 1 : -1; tele = hold; Vector2 At_(float k) => new Vector2(Lerp(from.x, X, k), Lerp(from.y, GY, k) - 4 * up * k * (1 - k) - 80); Trail(At_, 150, hold); Warn(X - 135, GY - Max(110, tide + 40), 270, Max(110, tide + 40), hold + T * .7f); if (wake) foreach (int s in new[] { -1, 1 }) Warn(s > 0 ? X + 135 : X - 325, RollY - 54, 190, 54, hold + T); Sfx("charge", .8f, .7f); rearTo = -.4f; clawTo = .5f; yield return hold;
            rearTo = 0; clawTo = 0; reachTo = .45f; skitter = 1; feet = 0; surface = "floor"; noPhysics = airborne = true; vx = vy = 0; if (wake && phase > 1) Later(T * .45f, () => Chase(.55f, 2)); Sfx("leap", 1.2f, .7f); if (from.y > GY - 40) Splash(from.x, tide > 60 ? 330 : 120, 110); bool inAir = false; ram = true; yield return During(T, k => { Arc(from, X, up, k); if (Rnd() < .7f) fx.Bits(cx + Rand(-60, 60), cy + 40, 1, Foam, 90, 1.57f, 1, .16f, .6f); if (!inAir && k > .5f) { inAir = true; clawTo = .9f; } });
            ram = airborne = noPhysics = false; pitchTo = reachTo = skitter = 0; clawTo = -1; y = GY - h; Sfx("slam", 1.2f, .8f); Sfx("splash", 1.1f, .7f); Shake(9, .35f); g.HitStop(.03f); g.cam.Kick(0, 5); Splash(X, tide > 60 ? -380 : -160, 140); Dust(X, 14); Zone(X - 130, GY - Max(105, tide + 34), 260, Max(105, tide + 34), .14f); if (wake) Wakes(X); if (wake) Chase(.6f, phase > 1 ? 3 : 2); yield return .16f;
        }
        /// Up the nearer wall, or the one she is told, and holding on.
        IEnumerator Cling(int side, float up, float speed = 760) { yield return Swim(side > 0 ? hi - w / 2 : lo + w / 2, 820); Sfx("rustle", 1, .8f); skitter = 1; yield return Crawl(side > 0 ? "right" : "left", up, speed, Ceil); skitter = 0; facing = side > 0 ? 1 : -1; }

        // ---- the tide comes in, and goes
        IEnumerator Breach()
        {   // in comes the water, and she goes through it like a whale: over, over, wait, over. Then it goes out from under her
            if (phase == 1) { rearTo = 1; Sfx("bossRoar", .7f, .9f); tele = .5f; Tide(160, 250); yield return .5f; rearTo = 0; } yield return Swim(cx < Mid ? lo + 190 : hi - 190, 900);
            for (int i = 0; i < 3; i++) { float X = i == 1 ? Ahead(.3f) : bead.cx; if (Abs(X - cx) < 380) X = cx + (Abs(X - cx) < 60 ? Sign(Mid - cx) : Sign(X - cx)) * 380; if (X < lo + 90 || X > hi - 90) X = cx + Sign(Mid - cx) * 420; yield return Leap(X, 300 + i * 20, i == 2 ? .55f : .42f, .78f, i == 2 && phase > 1 || i == 2 && Rnd() < .5f); clawTo = 0; if (phase > 1 && i == 0) Stray(); if (i == 1) Surge(bead.cx < Mid ? 1 : -1, .6f); if (i == 1) yield return Swim(In(cx + Sign(Mid - cx) * 260), 820); }
            if (phase == 1) Tide(12, 330); rollTo = open = 1; Sfx("rustle", 1, .6f); yield return .3f; Shake(5); Dust(cx, 10); yield return 1.4f; rollTo = open = 0; yield return .35f;
        }
        IEnumerator Nursery()
        {   // bubbles from up on the wall, and then the mother after them
            int side = Wall; yield return Cling(side, 330); Later(.5f, () => Surge(side, .6f)); yield return Eggs(); yield return Leap(Ahead(.25f), 90, .5f, .7f); open = 1; yield return .9f; open = clawTo = 0; yield return .2f;
        }

        /// From the wall she calls the sea in: it drags at Bead, then the surge rolls home from the far end: jump it. Later a second one crosses it. Then she comes herself.
        IEnumerator Undertow()
        {
            int side = Wall; yield return Cling(side, 300); int f = -side; facing = side; rearTo = 1; clawTo = .6f; Sfx("bossRoar"); Shake(5, .5f); tele = .5f; if (phase == 1) Tide(0, 40); yield return .35f;
            for (float t = 0; t < .8f; t += D) { float d = cx - bead.cx; if (Sign(d) == -f && (bead.m.grounded || bead.m.inWater)) room.MoveX(ref bead.m.b, Sign(d) * 110 * D); if (Rnd() < .8f) { float X = cx + f * Rand(140, 1100); fx.Spark(X, Surf(X) - Rand(2, 10), 1, Foam, 420, f > 0 ? PI : 0, .1f, .16f, .5f); } yield return null; }
            var dirs = phase >= 2 ? new[] { -f, f } : new[] { -f, -f }; for (int i = 0; i < 2; i++)
            {
                int d = dirs[i]; float X = d > 0 ? arena.x : arena.x + arena.w, x0 = X + d * 48, wy = GY - Max(0, tideTo - 24), lead = i == 0 ? .7f : .5f; Warn(x0 - 48, wy - 92, 96, 92, lead); var p = New("tide", x0, wy + 4, lead / speedMul, 1); p.r.flipX = d > 0; Shake(3, .5f); Sfx("splash", 1.2f, .7f); yield return lead;
                float sp = (380 + 25 * phase) * Mathf.Sqrt(speedMul); var s = Fire(x0, wy - 46, d * sp, 0, new Opt { art = "none", r = 0, boxW = 88, boxH = 86, life = (arena.w + 96) / sp, pierce = true, ignoreWalls = true, noScale = true }); Art.Put(s.tr, A_ + "tide", Art.Actor + 7, new Vector2(0, -50 / 32f), .9f).flipX = d > 0; rollers.Add(new Roller { s = s, up = 46 }); Sfx("slam", .8f, 1.2f); Chase(.6f, 3); Later(.75f, () => Chase(.55f, 2)); float up = i == 0 ? 440 : 230; yield return Crawl(side > 0 ? "right" : "left", up, i == 0 ? 240 : 270, Ceil); facing = side;
            }
            rearTo = clawTo = 0; if (phase == 1) Tide(12, 60); yield return Leap(bead.cx, 110, .65f, .75f); open = 1; yield return 1.1f; open = clawTo = 0; yield return .3f;
        }

        /// Up the wall and along the ceiling, shedding thimbles; her shadow hunts; down she comes spire first and sticks, with all the soft of her hanging out.
        IEnumerator SpireDrop()
        {
            int side = cx > Mid ? 1 : -1; float ceil = Ceil; yield return Cling(side, 260); shed = phase + 2; shedT = .5f; skitter = 1; yield return Crawl("ceil", In(bead.cx) + side * 60, 640, ceil); skitter = 0; tuckTo = 1; Sfx("rustle"); feet = 0; surface = "floor"; noPhysics = airborne = true; float y0 = y; harmful = hittable = false; yield return During(.3f, k => { inv = Max(.02f, k); y = y0 + 150 * k; }); yield return SpireFall(1.05f, true); yield return Stuck(1.4f);
        }
        IEnumerator SpireFall(float hold, bool hunt)
        {
            inv = 1; hunting = true; harmful = hittable = false; float tx = In(hunt ? bead.cx : cx), x0 = cx, top = Min(y, Ceil); var col = Warn(tx - 80, top, 160, GY - top, hold); for (float t = 0, T = hold / speedMul; t < T; t += D) { if (hunt && t < T - .4f) tx = Ap(tx, In(bead.cx), 6); col.box = new Box(tx - 80, top, 160, GY - top); x = Lerp(x0, tx, Min(1, t * 5)) - w / 2 + (t > T - .4f ? Sin(t * 70) * 3 : 0); yield return null; }
            harmful = hittable = ram = true; Sfx("whip", 1.3f, .7f); float yEnd = GY - h; for (float v = 300; y < yEnd; v += 5200 * D) { y = Min(yEnd, y + v * D * speedMul); yield return null; }
            hunting = airborne = ram = false; Sfx("slam", 1.5f, .8f); Shake(13, .5f); g.HitStop(.05f); g.cam.Kick(0, 7); Zone(tx - 80, GY - Max(70, tide + 20), 160, Max(70, tide + 20), .14f); Splash(tx, tide > 60 ? -480 : -200, 130); Dust(tx, 24); Wakes(tx); Chase(.6f, phase + 1); fx.Bits(tx, GY - 6, 18, Rope, 460, -1.57f, 2.4f); if (phase >= 2) { Barnacles(1); Surge(tx < Mid ? 1 : -1, .6f); }
        }
        IEnumerator Stuck(float sec)
        {
            tuckTo = 0; open = 1; float yEnd = GY - h; for (float t = 0, T = sec / speedMul; t < T; t += D) { skitter = 1; yield return null; } skitter = open = 0;
            tuckTo = 1; yield return .2f; Sfx("rustle"); for (float t = 0, T = .35f / speedMul; t < T; t += D) { inv = 1 - t / T; y = yEnd - Sin(t / T * PI) * 60; yield return null; } inv = 0; y = yEnd; noPhysics = false; Shake(4); Dust(cx, 8); tuckTo = 0; yield return .25f;
        }

        // ---- when the water stays in
        IEnumerator Snap()
        {   // only the spire shows, going round. Then the shears come up from under: snip, snip, wait, snip
            yield return Swim(cx < Mid ? hi - 260 : lo + 260, 900); for (int i = 0; i < 3; i++)
            {
                float side = Sign(bead.cx - cx); if (i == 1) Surge(-(int)side, .6f); yield return Swim(Ahead(.2f) - side * 112, 960); facing = side > 0 ? 1 : -1; float hold = i == 2 ? .9f : Read(.46f), X = Clamp(cx + facing * 112, arena.x + 30, arena.x + arena.w - 30), H = Max(230, tide + 120); clawTo = .4f; tele = hold; Warn(X - 66, GY - H, 132, H, hold); Sfx("rustle", 1, .6f); for (float t = 0; t < hold / speedMul; t += D) { if (Rnd() < .5f) fx.Fluff(X + Rand(-50, 50), Surf(X), 1, Foam, 110, -1.57f, 1, .24f, .5f); yield return null; }
                clawTo = rearTo = 1; Sfx("slash", 1.2f, .8f); Splash(X, 300, 60); Zone(X - 62, GY - H, 124, H, .16f); Shake(5); Chase(.5f, 2); yield return .24f; if (i < 2) { clawTo = rearTo = 0; }
            }
            open = 1; yield return 1; open = clawTo = rearTo = 0; yield return .25f;   // she has bitten something and will not let go
        }
        IEnumerator Maelstrom()
        {   // she turns on the bottom and the whole room turns with her. It pulls, pulls, waits, pulls. Swim out, and over what it brings in. Then she comes up the middle of it
            noStagger = true; whirlX = Mid; yield return Swim(Mid, 900); tuckTo = .7f; Tide(224, 90); whirlTo = 1; Sfx("charge", 1.2f, .5f); Shake(3, 1); float spin = 0; void Turn_() { spin += D; vx = Cos(spin * 5.2f) * 420; skitter = 1; facing = Mathf.Repeat(spin, .36f) < .18f ? 1 : -1; if (Rnd() < .9f) { float a = Rand(120, 760) * Pick(-1, 1), X = whirlX + a; if (X > arena.x && X < arena.x + arena.w) fx.Spark(X, Surf(X) - 3, 1, Foam, heave > 0 ? 520 : 200, a > 0 ? PI : 0, .1f, .18f, .5f); } if (Rnd() < .2f) fx.Bits(whirlX + Rand(-60, 60), Surf(whirlX), 1, Rope, 260, -1.57f, 1); }
            yield return During(.8f, _ => Turn_()); for (int i = 0; i < 3; i++)
            {
                float cue = i == 2 ? 1 : .6f; Warn(whirlX - 120, GY - tide - 20, 240, tide + 20, cue); foreach (int s in new[] { -1, 1 }) { float X = s < 0 ? arena.x + 24 : arena.x + arena.w - 24; Warn(X - 20, Surf(X) - 34, 40, 40, cue); } Sfx("swim", 1.3f, .4f); yield return During(cue, _ => Turn_());
                heave = 235; Sfx("whip", .9f, .4f); Shake(4, .6f); Zone(whirlX - 104, GY - tide, 208, tide, .95f); foreach (int s in new[] { -1, 1 }) { float X = s < 0 ? arena.x + 24 : arena.x + arena.w - 24; var q = Fire(X, GY - tide - 8, -s * 400, 0, new Opt { art = "none", r = 15, life = Abs(whirlX - X) / 400, pierce = true, noScale = true, quiet = true, color = "#bcc4d3" }); Art.Put(q.tr, A_ + "thimble", Art.Actor + 8, default, .8f); } yield return During(1, _ => Turn_()); heave = 0;
            }
            vx = skitter = 0; whirlTo = 0; facing = 1; yield return Swim(whirlX, 700); Warn(whirlX - 120, GY - 520, 240, 520, .95f); tele = .95f; tuckTo = 1; Sfx("charge", 1.2f, .8f); yield return .95f; Sfx("splash", 1.5f, .6f); Sfx("leap", 1.2f, .6f); Splash(whirlX, 520, 150); New("spout", whirlX, GY + 4, .6f, 1.6f); noPhysics = airborne = ram = true; Tide(Base, 120); float y0 = GY - h; yield return During(.45f, k => { y = y0 - 440 * (1 - (1 - k) * (1 - k)); inv = k; }); ram = false; yield return SpireFall(.75f, true); noStagger = false; yield return Stuck(1.7f);
        }
        /// Thimbles off the ceiling in waves; each fills the gaps of the last.
        void Barnacles(int waves) { float a = arena.x + 40, b = arena.x + arena.w - 40, S = 150, off = Rand(0, S); for (int k = 0; k < waves; k++) for (float X = a + off + k * S / 2; X < b; X += S) { float t = (.8f + k * .9f) / speedMul; marks.Add(new Mark { x = X, t = t }); WarnFloor(X - 14, 28, (t + .9f) * speedMul, 18); } }

        /// Columns of water in two sets, then the gaps between: stand where the last ones blew.
        IEnumerator Geysers()
        {
            FacePlayer(); rearTo = .3f; siphon = 1; clawTo = -.4f; tele = .5f; Sfx("charge"); yield return .4f; const float S = 160; float hgt = Min(230, GY - arena.y - 20), off = ((bead.cx - arena.x) % S + S) % S, end = arena.x + arena.w - 30; List<float> a = new List<float>(), b = new List<float>(); bool Ok(float X) => X > lo + 20 && X < hi - 20 && X < end && Abs(X - cx) > w / 2 + 10; for (float X = arena.x + 30 + (off + S / 2) % S; X < end; X += S) { if (Ok(X)) a.Add(X); if (Ok(X + S / 2)) b.Add(X + S / 2); }
            float From = cx; Surge(cx < Mid ? 1 : -1, .7f); var seq = phase >= 3 ? new[] { a, b, a } : new[] { a, b }; float gap = phase >= 3 ? .62f : .75f, t0 = .75f; for (int i = 0; i < seq.Length; i++) foreach (float X in seq[i]) { float t = t0 + i * gap; spouts.Add(new Spout { x = X, warn = t / speedMul, h = hgt }); Warn(X - 28, GY - hgt, 56, hgt, t, Foam); }
            for (float t = 0, T = (t0 + (seq.Length - 1) * gap + .5f) / speedMul; t < T; t += D) { siphon = 1; float to = From < Mid ? hi - 260 : lo + 260, dx = to - cx; bool go = Abs(dx) > 24 && !hitWall; vx = go ? Sign(dx) * Min(480, Abs(dx) * 5) : 0; skitter = go ? 1 : 0; if (go) facing = Sign(dx); yield return null; } vx = skitter = 0; FacePlayer(); open = 1; clawTo = 0; yield return .6f; open = rearTo = 0; yield return .3f;
        }

        /// Naked: a sideways rush that stops short, then snip-SNIP.
        IEnumerator Scuttle()
        {
            FacePlayer(); skitter = 1; tele = .3f; Sfx("rustle", 1.3f, 1.2f); yield return .3f; yield return Run(bead.cx - DirTo() * 150, 620, .8f); skitter = 0; FacePlayer(); clawTo = .55f; var r1 = new Box(Front(130), GY - 100, 130, 70); tele = .46f; Warn(r1.x, r1.y, r1.w, r1.h, Read(.46f)); yield return Read(.46f); snip = 1; Sfx("slash", 1, 1.2f); Zone(r1.x, r1.y, r1.w, r1.h, .1f); yield return .16f;
            var r2 = new Box(Front(228), GY - 54, 228, 54); clawTo = .2f; tele = .46f; Warn(r2.x, r2.y, r2.w, r2.h, Read(.46f)); yield return Read(.46f); clawTo = -1; Sfx("slash"); Zone(r2.x, r2.y, r2.w, r2.h, .12f); fx.Fluff(cx + facing * 170, GY - 6, 6, Foam, 240, -1.57f, 1.4f, .25f, .5f); Chase(.5f, 2); open = 1; yield return .6f; open = clawTo = 0; yield return .25f; if (Rnd() < .4f) Chain("leap");
        }

        // ---- the storm
        IEnumerator Pinball()
        {   // off the wall, down on Bead, up the other wall: twice, a wait, and once more
            for (int i = 0; i < 3; i++) { int side = i == 1 ? -Wall : Wall; yield return Cling(side, 210 + 60 * (i % 2), 1000); yield return Leap(i == 1 ? Ahead(.3f) : bead.cx, 120, i == 2 ? .55f : .42f, .58f, i == 2); clawTo = 0; if (i == 0) Stray(); } clawTo = -1; open = 1; yield return 1.25f; open = clawTo = 0; yield return .2f;
        }
        IEnumerator Storm()
        {   // up to the ceiling, where she screams at it, and it comes down on the water: be out of the water when it does. Twice, a wait, and once more
            int side = cx > Mid ? 1 : -1; yield return Cling(side, 240, 1000); skitter = 1; yield return Crawl("ceil", Clamp(Mid + side * 260, lo + 100, hi - 100), 820, Ceil); skitter = 0; clawTo = rearTo = 1; Sfx("bossRoar", 1, 1.2f); Shake(5, .6f); Mood("#8fa8d0", .5f, .4f, .2f); screaming = true; yield return .3f;
            for (int i = 0; i < 3; i++)
            {
                side = -side; skitter = 1; float T = i == 2 ? 1.35f : 1, X = Clamp(bead.cx, arena.x + 40, arena.x + arena.w - 40); tele = T; Warn(X - 40, Ceil, 80, GY - Ceil, T); Warn(arena.x, GY - tide - 4, arena.w, tide + 2, T); Sfx("charge", .8f, 1.2f); for (float t = 0; t < T / speedMul; t += D) { float go = Clamp(Mid + side * 330 - cx, -7, 7); x += go; if (Abs(go) > 1) facing = go > 0 ? 1 : -1; else skitter = 0; if (Rnd() < .7f) { float q = Rand(arena.x, arena.x + arena.w); fx.Spark(q, Surf(q) - 2, 1, Css("#f6ffd8"), 130, -1.57f, .6f, .12f, .4f); } yield return null; }
                Strike(X); Zone(X - 34, Ceil, 68, GY - Ceil, .12f); Zone(arena.x, GY - tide + 6, arena.w, tide - 6, .12f); yield return .22f;
            }
            skitter = clawTo = rearTo = 0; Light(.5f); screaming = false; yield return Leap(Ahead(.25f), 20, .55f, .6f); open = 1; yield return 1.25f; open = clawTo = 0; yield return .2f;
        }
        void Strike(float X) { float a = Ceil - 30, b = GY - tide; for (int i = 0; i < 12; i++) { float k = i / 11f; bolt.SetPosition(i, U.W(X + (i is 0 or 11 ? 0 : Rand(-26, 26)), Lerp(a, b, k))); } boltT = .24f; g.hud.Flash(Css("#eaf6ff").A(.22f), .22f); Sfx("glassHit", 1.1f, .5f); Sfx("rockBreak", 1, .6f); Shake(9, .35f); Splash(X, 300, 70); for (int i = 0; i < 26; i++) { float q = Rand(arena.x, arena.x + arena.w); fx.Spark(q, Surf(q) - 2, 1, Css("#f6ffd8"), 320, -1.57f, 1, .16f, .4f); } }

        // ================================================================= the turns of the fight
        IEnumerator Bellow()
        {   // she has had enough of its coming and going. In it comes, and it stays
            noStagger = true; hittable = false; yield return Down(); tuckTo = 0; rearTo = clawTo = 1; Sfx("bossRoar", 1.3f, .85f); Shake(8, .9f); g.cam.Punch(.7f); tele = .8f; var m = Mouth; fx.Fluff(m.x, m.y, 18, Foam, 300, -1.57f, 3, .35f, .8f); fx.Ring(m.x, m.y, 20, 320, .7f, Foam); var c = At(40, -560); fx.Bits(c.x, c.y, 16, Rope, 380); for (int i = 0; i < 6; i++) Fling(i < 4 ? "rope" : "thimble", c.x, c.y, .8f); yield return .8f;
            Light(1.4f); Tide(192, 150); Sfx("splash", 1.4f, .5f); for (int i = 0; i < 6; i++) sv[i] += 500; for (int i = N - 6; i < N; i++) sv[i] += 500; Shake(5, 1.2f); rearTo = 0; clawTo = -1; foreach (float X in new[] { -430f, 0, 430 }) Float(Mid + X); yield return 1.4f; clawTo = 0; hittable = true; noStagger = false; Stray(); Stray(); Chain("breach");
        }
        IEnumerator Shatter()
        {   // the basket gives. The lamps go, the roof lets the rain in, and there she is without it
            noStagger = true; hittable = false; yield return Down(); tuckTo = .6f; tele = 1; Sfx("charge", 1.3f, .7f); Mood("#8fb4d6", .2f, .9f); for (float t = 0, T = 1 / speedMul; t < T; t += D) { x += Sin(t * 60) * 1.5f; if (Rnd() < .25f) { var q = At(Rand(-60, 300), Rand(-700, -300)); fx.Bits(q.x, q.y, 2, Rope, 260); } yield return null; }
            Sfx("glassHit", 1.4f, .7f); Sfx("bossRoar", 1.4f, 1.15f); Shake(12, .9f); g.cam.Punch(1); g.HitStop(.08f); g.hud.Flash(Foam.A(.35f), .3f); var c = At(140, -520); fx.Bits(c.x, c.y, 40, Rope, 620, 0, TAU, .3f, 1.1f); fx.Bits(c.x, c.y, 16, Css("#3f8f92"), 520, 0, TAU, .28f, 1); for (int i = 0; i < 18; i++) Fling(i % 4 == 3 ? "thimble" : "rope", c.x + Rand(-60, 60), c.y + Rand(-60, 60), Rand(.8f, 1.5f)); Splash(cx, 500, 200);
            if (wreck) Kit.Kill(wreck.gameObject); wreck = Art.Put(g.actors, A_ + "wreck", Art.Prop + 1, U.W(Clamp(cx - facing * 90, arena.x + 150, arena.x + arena.w - 150), GY + 8), 1); wreck.flipX = facing > 0; wreck.color = new Color(.62f, .68f, .84f); naked = true; tucked = tuckTo = 0; rearTo = clawTo = 1; storm = true; Light(.8f); Tide(Base, 90); if (corks.Count == 0) foreach (float X in new[] { -430f, 0, 430 }) Float(Mid + X); yield return .7f; rearTo = clawTo = 0; hittable = true; noStagger = false; Chain("leap"); yield return .1f;
        }


        /// An egg in a bubble. It drifts after Bead; a Bonk pops it, or it sinks and hatches.
        class Egg : Shot
        {
            readonly BrineMatron e; readonly float ph; readonly SpriteRenderer pic, halo; public Egg(BrineMatron e, float x, float y, float vx, float vy, float life) : base(e.g, x, y, vx, vy, new Opt { art = "none", r = 19, life = life, dmg = 1, quiet = true }) { this.e = e; hittable = true; ph = Rand(0, TAU); halo = Art.Put(tr, A_ + "egg.glow", Art.Actor + 7, default, .8f, 0, false); pic = Art.Put(tr, A_ + "egg", Art.Actor + 8, default, .95f); }
            public override void Step(float dt)
            {
                life -= dt; if (life <= 0) { Hatch(); return; } if (life < .9f) { vx *= 1 - 3 * dt; vy = Min(vy + 500 * dt, 260); } else { float dx = bead.cx + Cos(ph + age) * 46 - cx, dy = bead.cy - 30 + Sin(ph + age) * 34 - cy, d = Max(1, Hypot(dx, dy)); vx += dx / d * 150 * dt; vy += dy / d * 150 * dt - 20 * dt; float sp = Hypot(vx, vy); if (sp > 108) { float k = Max(108 / sp, 1 - 4 * dt); vx *= k; vy *= k; } }
                x += (vx + Sin(age * 4 + ph) * 20) * dt; y += vy * dt; if (y + h > e.GY) { y = e.GY - h; if (life < .9f) { Hatch(); return; } } if (room.Blocked(x + 4, y + 4, w - 8, h - 8)) { vy = Abs(vy) * .5f; vx *= -.5f; }
            }
            void Pop(Color c) { dead = true; g.fx.Ring(cx, cy, 6, 38, .25f, c); g.fx.Fluff(cx, cy, 5, c, 200, 0, TAU, .2f, .4f); g.fx.Bits(cx, cy, 6, c, 240); }
            public override bool OnBonk(float dmg, int dir) { if (dead) return false; Pop(Foam); g.snd.Play("splash", .9f, 1.4f); return true; } public override void OnHitPlayer() => Pop(Foam);
            void Hatch() { if (dead) return; Pop(Css("#ffe6c8")); if (e.mode != "fight" || e.dead || e.minions.FindAll(m => !m.dead).Count >= 3) return; var b = e.Summon("matron_brood", Mathf.FloorToInt(cx / 32), Mathf.FloorToInt(e.GY / 32) - 1); if (b != null) b.facing = bead.cx < cx ? -1 : 1; }
            public override void Render(float a, float dt) { base.Render(a, dt); bool late = life < 1.2f; float k = Sin(age * 6 + ph) * .05f; pic.transform.localScale = new Vector3(.95f * (1 + k), .95f * (1 - k), 1); pic.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 2 + ph) * 12); halo.color = Color.white.A(late ? .6f + .4f * Sin(age * 20) : .25f); }
        }

        // ================================================================= the puppet: drawing pixels, foot at 0,0, facing left
        static Vector2 P(float ax, float ay) => new Vector2(ax / 128, -ay / 128); static readonly Vector2 Lip = P(-186, -292), Hub = P(96, -403), Neck = P(-190, -190); float outK;
        Vector2 Wrist(out float ang)
        {   // the great claw's wrist, in drawing pixels, and how it points
            float c = claw, up = Max(0, c), dn = Max(0, -c), X = c >= 0 ? Lerp(-590, -450, up) : Lerp(-590, -650, dn), Y = c >= 0 ? Lerp(-200, -760, up) : Lerp(-200, -140, dn); ang = c >= 0 ? Lerp(4, -98, up) : Lerp(4, 0, dn); X -= reach * 460; Y -= reach * 150; ang -= Max(0, reach) * 4; Y -= rear * 30 * (1 - dn); return new Vector2(X, Y);
        }
        const float Big = 1.16f; static Vector2 Turn(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        /// A part of the crab: pulled small and close into the mouth of the shell when she tucks in.
        void Set(string n, Vector2 p, float rot, float sx_ = 1, float sy_ = 1) { var t = rig[n]; if (!t) return; float s = Lerp(.3f, 1, outK); t.localPosition = Vector2.Lerp(Lip + P(0, tucked * 40), p, outK); t.localRotation = Quaternion.Euler(0, 0, rot); t.localScale = new Vector3(sx_ * s, sy_ * s, 1); t.GetComponent<SpriteRenderer>().enabled = outK > .07f; }
        /// Two bones from a to b, bending upward (side 1) or down; both parts are drawn running left from their joint.
        void Limb(string upper, string lower, Vector2 a, Vector2 b, float l1, float l2, float side = 1)
        {
            l1 /= 128; l2 /= 128; var d = b - a; float L = Mathf.Max(.05f, d.magnitude), k = Mathf.Max(1, L / (l1 + l2) * 1.01f); l1 *= k; l2 *= k; L = Mathf.Max(L, Mathf.Abs(l1 - l2) * 1.01f); float bend = Mathf.Acos(Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2 * l1 * L), -1, 1)) * Mathf.Rad2Deg, dir = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; var j1 = a + Turn(new Vector2(l1, 0), dir + bend); var j2 = a + Turn(new Vector2(l1, 0), dir - bend); var j = j1.y > j2.y == side > 0 ? j1 : j2; Bone(upper, a, j, k); Bone(lower, j, b, k);
        }
        void Bone(string n, Vector2 a, Vector2 b, float k) { var d = b - a; float len = n[0] is 'f' or 'b' ? n[1] == 't' ? 238 : 476 : n == "arm1" ? 200 : n == "arm2" ? 190 : 150; Set(n, a, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 180, d.magnitude * 128 / len, Mathf.Lerp(1, 1 / k, .4f)); }

        protected override void Draw(float dt)
        {
            if (rig == null) return; float t = rig.Time; outK = Mathf.Clamp01(1 - tucked); bool hurt = stunned || mode == "dying" && dieT > 1.1f, moving = Mathf.Abs(vx) > 10 || skitter > 0; float flail = inv > .5f && outK > .2f || roll > .5f ? 1 : 0, breath = Mathf.Sin(t * 1.9f), shake = tele > 0 ? Mathf.Sin(t * 70) * 3 : 0, strain = open > 0 && inv <= 0 ? Mathf.Sin(t * 26) * 5 : 0;
            // legs: three a side, stepping under her or thrashing at the sky
            for (int b = 0; b < 2; b++) for (int i = 0; i < 3; i++)
            {
                float ph = walkT * 6 + i * 2.1f + b * 1.05f, lift = moving ? Mathf.Max(0, Mathf.Sin(ph)) * 70 : 0; var hip = new Vector2(-150 - i * 80 + b * 150, -205 - rear * 20 + fall * 70); var foot = new Vector2((b == 0 ? -60 - i * 230 : 330 - i * 190) - (moving ? Mathf.Cos(ph) * 56 : 0) + fall * (i - 1) * -130, -lift + 62 * outK * (1 - fall));
                if (flail > 0) { float q = Mathf.Sin(t * 22 + i * 1.7f + b); foot = new Vector2(-260 - i * 190 - q * 66 + b * 120, -520 - i * 40 + b * -60 + q * 70); } string s = b == 0 ? "f" : "b"; Limb(s + "t" + (i + 1), s + "s" + (i + 1), P(hip.x, hip.y), P(foot.x, foot.y), 238, 476);
            }
            // the head and everything on it nods about the neck
            float nod = rear * -9 + breath * .8f + (hurt ? 10 + Mathf.Sin(t * 5) * 4 : 0) + strain * .3f + (moving ? Mathf.Sin(walkT * 12) * 2 : 0); var off = P(shake + (reach > 0 ? -reach * 90 : 0), -rear * 80 + breath * 5 - fall * 20);
            foreach (var n in new[] { "stalk1", "stalk2", "dome", "beard", "mask1", "mask2", "mask3", "eyes.glow" }) { var p = rig[n]; if (!p) continue; bool on = !n.StartsWith("mask") || n[4] - '0' == stage; float r = p.localEulerAngles.z; var q = Neck + Turn((Vector2)p.localPosition - Neck, nod) * Big + off; if (n[0] == 's') r += (tele > 0 ? -6 : 0) * (n == "stalk1" ? 1 : -1) + (hurt ? (n == "stalk1" ? 38 : -34) : 0) + open * (n == "stalk1" ? 16 : -14); Set(n, q, nod + r, Big, Big); if (!on) p.GetComponent<SpriteRenderer>().enabled = false; }
            var eyes = rig.Sprite("eyes.glow"); eyes.color = (naked ? Css("#ffb07a") : Color.white).A(hurt ? .12f : tele > 0 ? 1 : .55f);
            // the small snips
            var sh = Neck + Turn(P(-330, -330) - Neck, nod) + off; float jab = snip; float cockd = tele > 0 && claw > .3f && claw < .7f ? 1 : 0; var sw = P(-585 - jab * 60 + cockd * 40, -455 - rear * 60 + jab * 205 - cockd * 30 + Mathf.Sin(t * 2) * 8); float sa = Mathf.Lerp(-18 + Mathf.Sin(t * 2) * 5, 8, jab) - rear * 30; var sd = sw - sh; Set("sarm", sh, Mathf.Atan2(sd.y, sd.x) * Mathf.Rad2Deg - 180, sd.magnitude * 128 / 150, 1); Set("spalm", sw, sa, 1.3f, 1.3f); Set("sblade", sw + Turn(P(-88, -34) * 1.3f, sa), sa - (jab > .5f ? 2 : 24 + 12 * Mathf.Sin(t * 3)), 1.3f, 1.3f);
            // the shears
            var so = Neck + Turn(P(-288, -210) - Neck, nod * .6f) + off; var wq = Wrist(out float wa); wq.x += strain; if (flail > 0) { wq = new Vector2(-560 + Mathf.Sin(t * 9) * 60, -560 + Mathf.Cos(t * 7) * 60); wa = -50 + Mathf.Sin(t * 8) * 16; } if (fall > 0) wa = Mathf.Lerp(wa, 0, fall); var wr = P(wq.x, wq.y); Limb("arm1", "arm2", so, wr, 200, 190); float gape = reach > .5f ? 4 : claw > .3f ? 46 : claw < -.3f ? 2 : 16 + 8 * Mathf.Sin(t * 2.5f); if (flail > 0) gape = 24 + 20 * Mathf.Sin(t * 14);
            // tucked in, they are the door
            float plug = tucked * tucked, s0 = Mathf.Lerp(.9f, .84f, plug); var pp = Vector2.Lerp(wr, P(-116, -66), plug); float pa = Mathf.LerpAngle(wa, -72, plug), ga = Mathf.Lerp(gape, 1, plug); foreach (var n in new[] { "palm", "blade" }) { var q = rig[n]; bool hinge = n == "blade"; q.localPosition = pp + (hinge ? Turn(P(-212, -76) * s0, pa) : Vector2.zero); q.localRotation = Quaternion.Euler(0, 0, pa - (hinge ? ga : 0)); q.localScale = Vector3.one * s0; }
            // eyes on stalks peep over the door
            if (outK < .5f) for (int i = 1; i < 3; i++) { var q = rig["stalk" + i]; float k = Mathf.Clamp01(1 - outK * 2), peep = mode == "dormant" ? Mathf.Clamp01(Mathf.Sin(t * .7f) * 3) : 1; q.GetComponent<SpriteRenderer>().enabled = true; q.localPosition = Vector2.Lerp(q.localPosition, P(-240 + i * 66, -330 - peep * 74), k); q.localScale = Vector3.one * Mathf.Lerp(q.localScale.x, .62f, k); }
            // the shell settles when she is in it, and rides her walk when she is not
            float ride = moving ? Mathf.Sin(walkT * 12) * 1.6f : breath * .5f, jolt = (siphon > 0 ? Mathf.Sin(t * 34) * 3 * siphon : 0) + (mode == "fight" && phase == 3 && !naked ? Mathf.Sin(t * 80) * 7 : 0); foreach (var n in new[] { "shell1", "shell2", "kelp", "brood", "brood.glow", "belly" }) { var q = rig[n]; if (!q) continue; var o = (Vector2)q.localPosition; q.localPosition = P(96, -200) + Turn(o - P(96, -200), ride) + P(jolt, tucked * 46 + (n == "belly" ? fall * 30 : -rear * 14)); q.localRotation *= Quaternion.Euler(0, 0, ride); }
            var bg = rig.Sprite("brood.glow"); bg.color = Color.white.A(.35f + .5f * brood + .12f * Mathf.Sin(t * 3));
            // over she goes: onto her back, or right over onto the spire
            pitch = Mathf.Lerp(pitch, pitchTo, U.Damp(9, dt)); float an = inv > 0 ? -139 * Ease(inv) : roll * (naked ? -52 : -58) - pitch, hop = inv > 0 ? inv * 330 : roll * (naked ? -150 : 6); float stand = 62 * outK * (1 - fall) * (1 - Mathf.Clamp01(inv * 3)) * (1 - roll); var R = rig.root; hop += stand; R.localRotation = Quaternion.Euler(0, 0, an); R.localPosition = Hub + P(0, -hop) - Turn(Hub, an);
            int want = inv > .5f ? Art.Fill - 2 : Art.Actor + 1; if (want != order) { order = want; R.GetComponent<SortingGroup>().sortingOrder = want; SortingGroup.UpdateAllSortingGroups(); }
            DrawSea(dt); shadow.transform.position = U.W(Shown(1).x + w / 2, GY - 1); float hk = Mathf.Clamp01((GY - h - y) / 700); shadow.transform.localScale = new Vector3(Mathf.Lerp(2, hunting ? 1.5f : 1, hk), 1, 1); shadow.color = Color.white.A(mode == "dying" ? 0 : hunting ? .95f : surface != "floor" ? 0 : .6f * (1 - hk));
            foreach (var p in pics) { float k = p.t / p.life; p.r.transform.position = U.W(p.x + (p.kind == "foam" ? p.vx * p.t : 0), p.y); switch (p.kind) { case "tide": p.r.transform.localScale = new Vector3(.9f * Mathf.Lerp(.4f, 1, k), .9f * k * k, 1); break; case "spout": { float up = Mathf.Min(1, p.t * 14) * (k > .75f ? 1 - (k - .75f) * 3.2f : 1); p.r.transform.localScale = new Vector3(1.05f * (1 + Mathf.Sin(p.t * 50) * .05f), p.k * up, 1); break; } case "foam": p.r.transform.localScale = Vector3.one * p.k * Mathf.Sin(k * PI); break; default: p.r.transform.localScale = Vector3.one * p.k * .8f; p.r.transform.localRotation = Quaternion.Euler(0, 0, p.rot * p.t); p.r.color = Color.white.A(Mathf.Clamp01((1 - k) * 3)); break; } }
        }
        static float Ease(float k) => k * k * (3 - 2 * k);
    }
}
