using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Wind Without Rest: a storm wearing the shape of a bird. Its wind is the fight: it shoves, drags, lifts and pins,
    /// and the weathervane through its skull always tells which way the air is about to go. The storm comes first; the bird is what is found inside it.
    [BossId("galeharrow")]
    public class Galeharrow : Boss
    {
        static readonly Color Slate = new Color(.36f, .45f, .63f), Pale = new Color(.86f, .94f, 1), Ice = new Color(.72f, .92f, 1), Lamp = new Color(1, .82f, .5f); const float Sit = 46, SK = .84f;
        class Gust { public int dir, cur; public float str, t, tele, dur, flipAt; public bool warned; } Gust gust; class Storm { public float t, tele = 1, dur = 4.6f, a, emit; public int dir; } Storm storm;
        class Streak { public SpriteRenderer pic; public float x, y, vx, vy, t, life, a, k; public bool on; } readonly List<Streak> streaks = new List<Streak>(); class Later_ { public float t; public Action fn; } readonly List<Later_> timers = new List<Later_>();
        class Twist { public float x, t, tele = .9f, dur = 3.6f, v; public LineRenderer l, shade; } readonly List<Twist> twists = new List<Twist>(); class Bolt { public float x, t, tele; public bool struck; public LineRenderer l; public float jag; } readonly List<Bolt> bolts = new List<Bolt>(); readonly LineRenderer[] arms = new LineRenderer[3];
        // where it wants to hang, and the shape it wants to be in
        float tx, ty, homeY, flap, flapRate = 7, dive, inhaling, wake, fallV; bool drift = true; float spread, fold, beak, ground, open, lean, beat, reach;
        readonly SpriteRenderer shade;

        public Galeharrow(Game g, Marker m) : base(g, m, new BossCfg { id = "galeharrow", music = "boss_galeharrow", w = 140, h = 112, air = true, noPhysics = true, glints = 260, staged = true, meet = 7.2f, introTime = 1.9f, phases = new[] { .66f, .33f, .15f }, stagger = 70, staggerWindow = 2.4f, staggerTime = 1.6f, scale = SK, warn = new Color(.86f, .95f, 1) })
        {
            if (dead) return; homeY = Max(arena.y + 90, groundY - 218); At(Mid, homeY); tx = cx; ty = cy; Sky(); Jumped(); trigger = new Box(cx - 330, arena.y, 660, arena.h); Lit(280, Lamp, .8f, new Vector2(-1.8f, 1.2f)); lamp0 = Art.Lamp(g.actors, Lamp, 0, 11); stage.Add(lamp0.gameObject);
            shade = Art.Put(g.actors, "fx/soft", Art.Prop + 3, default, 1, 0, false); for (int i = 0; i < 3; i++) { arms[i] = Line("coil", .34f, Art.Prop + 4); arms[i].positionCount = sp.Length; arms[i].enabled = false; }
        }
        public override void Gone() { foreach (var o in stage) if (o) Kit.Kill(o); stage.Clear(); foreach (var q in scraps) Drop(q.pic); scraps.Clear(); g.cam.focus = null; Drop(shade); foreach (var s in streaks) Drop(s.pic); foreach (var t in twists) { Drop(t.l); Drop(t.shade); } foreach (var b_ in bolts) Drop(b_.l); foreach (var a in arms) Drop(a); }
        static void Drop(UnityEngine.Object o) { if (o is Component c && c) Kit.Kill(c.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float L1 => arena.x + arena.w; float Mid => arena.x + arena.w / 2; float SideX(int s) => s < 0 ? L0 + 130 : L1 - 130; static float Ease(float k) => k * k * (3 - 2 * k); void At(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        protected override Box BodyBox() => new Box(cx - 50, cy - 40, 100, 84);
        public override IEnumerable<Box> HurtBoxes() { if (hidden) yield break; yield return BodyBox(); yield return Lump("head", -.7f, .1f, 56, 54); yield return Lump("head", -2.2f, -.1f, 52, 34); }
        public override IEnumerable<Box> HitBoxes() { if (dead) yield break; if (!hidden && !stunned && (dive != 0 || ram)) yield return BodyBox(); foreach (var q in hits) yield return q; }
        public override void Hurt(float dmg, int dir, string src) { if (hidden) return; if (hittable && mode == "fight") { if (open > .5f || stunned) dmg *= 1.8f; dmg *= 1.2f; fx.Bits(Clamp(bead.cx, x, x + w), Clamp(bead.cy, y, y + h), 4, Slate, 320); fx.Fluff(cx, cy, 2, Pale, 240); } base.Hurt(dmg, dir, src); }
        void Hover(float dt, float k) { if (!drift) return; if (mode == "fight" && ground < .5f) { roam += dt * 1.15f; float want = Clamp(bead.cx + Sin(roam) * 250, SideX(-1), SideX(1)); tx = U.Approach(tx, want, 210 * dt); ty = U.Approach(ty, homeY + 6 + Sin(roam * 2) * 48, 120 * dt); if (tele <= 0 && Abs(bead.cx - cx) > 50) FacePlayer(); } x += (tx - cx) * Min(1, k * dt); y += (ty + Sin(anim * 2.2f) * 10 - cy) * Min(1, k * dt); }
        /// The wind takes Bead by the coat.
        void Push(float dx)
        {
            if (bead.dead || g.cutscene != null || mode != "fight") return; var m = bead.m; if (m.mode is BeadMotor.Mode.Hang or BeadMotor.Mode.Hook or BeadMotor.Mode.Magnet or BeadMotor.Mode.Pound) return; var q = m.b; room.MoveX(ref q, dx, m.grounded ? 10 : 0); m.b = q;
        }
        void Beat(float k = 1) { beat = k; flap = 0; }
        void After(float t, Action fn) => timers.Add(new Later_ { t = t, fn = fn });

        // ================================================================= the storm: what it tears loose, the clouds it pulls over, the holes it leaves in the roof
        readonly List<GameObject> stage = new List<GameObject>(); UnityEngine.Rendering.Universal.Light2D lamp0; class Scrap { public SpriteRenderer pic; public float a, k, h, spin, rot, u, vx, vy, x, y, t; public int st; public Color c; } readonly List<Scrap> scraps = new List<Scrap>(); LineRenderer rope, rope2; float snapT = -1;
        readonly List<(SpriteRenderer r, float a, float d, float k)> ball = new List<(SpriteRenderer, float, float, float)>(); readonly List<(SpriteRenderer r, float x, float k)> banks = new List<(SpriteRenderer, float, float)>(); readonly List<SpriteRenderer> rain = new List<SpriteRenderer>(); SpriteRenderer lid, pane;
        float puff, puffTo, burst, eyeK, eyeTo, whirl, whirlR = 46, whirlRTo = 46, whirlY, whirlYTo, whirlA, whirlV = 2.4f, cloudK, cloudTo, wet, wetTo, flash, roam, ringK, ringTo, sink; int ringDir = 1; bool hidden, ram, ringOn; readonly List<int> holes = new List<int>(); const int HoleW = 4;
        const string N = "boss/galeharrow."; static float LineY(float u) => 74 * 4 * u * (1 - u);
        void Sky()
        {
            whirlY = whirlYTo = groundY - 60; SpriteRenderer P(string n, int order, bool lit = true) { var r = Art.Put(g.actors, N + n, order, default, 1, 0, lit); stage.Add(r.gameObject); return r; }
            rope = Art.Thread(g.actors, .09f, Art.Prop - 8, new Color(.82f, .74f, .58f)); rope2 = Art.Thread(g.actors, .09f, Art.Prop - 8, new Color(.82f, .74f, .58f)); rope.positionCount = rope2.positionCount = 24; stage.Add(rope.gameObject); stage.Add(rope2.gameObject); foreach (var l in new[] { rope, rope2 }) { l.sharedMaterial = Bright("fx/white", Art.Tex("fx/white")); l.widthMultiplier = .07f; }
            var tints = new[] { new Color(1, .8f, .42f), new Color(.98f, .96f, .9f), new Color(.6f, .74f, .92f) }; int n = Mathf.Clamp((int)(arena.w / 52), 12, 34); for (int i = 0; i < n; i++) scraps.Add(new Scrap { pic = Art.Put(g.actors, N + "pennant", Art.Prop - 7), u = (i + .5f) / n, a = i * 2.4f, k = Rand(.6f, 1.25f), h = Rand(-1f, 1), spin = Rand(-260, 260), c = tints[i % 3] });
            for (int i = 0; i < 18; i++) scraps.Add(new Scrap { pic = Art.Put(g.actors, N + "slate", Art.Prop - 7), st = 3, a = i * 1.7f, k = Rand(.5f, 1.3f), h = Rand(-1f, 1), spin = Rand(-320, 320), c = Color.white, t = i }); foreach (var q in scraps) q.pic.enabled = q.st == 0;
            for (int i = 0; i < 15; i++) { bool in_ = i > 9; float a = in_ ? i * TAU / 5 : i * TAU / 10; ball.Add((P(i % 2 == 0 ? "puff1" : "puff2", Art.Actor + (in_ ? 3 : i % 3)), a, in_ ? 42 : i % 2 == 0 ? 112 : 88, Rand(.85f, 1.1f))); } lid = P("lid", Art.Actor + 4); pane = P("eye.glow", Art.Actor + 5, false);
            for (float X = L0 + 40; X < L1 + 200; X += 330) banks.Add((P("bank", Art.Back + 12 + banks.Count % 2), X, Rand(.95f, 1.2f))); for (int i = 0; i < 46; i++) { var r = Art.Put(g.actors, "fx/white", Art.Actor + 7, default, 1, 0, false); stage.Add(r.gameObject); r.enabled = false; rain.Add(r); }
        }
        /// A piece comes off and goes with the wind (or is thrown clear).
        void Loose(Scrap q, bool fling = false) { if (q.st == 0) { q.x = L0 + arena.w * q.u; q.y = RopeY + LineY(q.u); } else if (q.st == 3) { q.x = Rand(L0 + 40, L1 - 40); q.y = groundY - 6; fx.Bits(q.x, groundY, 4, look.dust, 340, -1.57f, .8f); fx.Dust(q.x, groundY, 2, look.dust, 160); } q.t = 0; q.st = fling ? 2 : 1; if (fling) { q.vx = Rand(-700, 700); q.vy = Rand(-620, 40); } else { q.vx = q.x; q.vy = q.y; } }
        float RopeY => Max(arena.y + 60, groundY - 400);
        /// The breath the whole roof takes. Everything loose goes round (wx, whirlY).
        void Storming(float dt)
        {
            puff += (puffTo - puff) * U.Damp(puffTo > puff ? 2.6f : 9, dt); eyeK += (eyeTo - eyeK) * U.Damp(12, dt); whirlR += (whirlRTo - whirlR) * U.Damp(1.7f, dt); whirlY += (whirlYTo - whirlY) * U.Damp(1.7f, dt); whirl += (whirlV - whirl) * U.Damp(whirlV < whirl ? 7 : 2, dt); whirlA += whirl * dt; cloudK = U.Approach(cloudK, cloudTo, dt * .7f); wet = U.Approach(wet, wetTo, dt * .6f); flash = U.Approach(flash, 0, dt * 2.6f); ringK = U.Approach(ringK, ringTo, dt * (ringTo > ringK ? 1.1f : 2.4f)); burst = burst > 0 ? burst + dt : 0;
            float RX = Lerp(whirlR, arena.w * .44f, ringK), RY = Lerp(whirlR * .34f, 190, ringK), CY = Lerp(whirlY, groundY - 270, ringK); int dir = ringOn ? ringDir : 1; float wa_ = ringOn ? ringA : whirlA;
            foreach (var q in scraps)
            {
                q.t += dt; var tr_ = q.pic.transform; if (q.st == 3) { q.pic.enabled = false; continue; } q.pic.enabled = true; float X, Y;
                if (q.st == 0)
                {   // on the line: every pennant points at the same place
                    X = L0 + arena.w * q.u; Y = RopeY + LineY(q.u); float inward = q.u < .5f ? 1 : -1, near = 1 - Abs(q.u - .5f) * 1.2f; q.rot = inward * (26 + 34 * near * Mathf.Clamp01(whirl / 5) + 9 * Sin(age * (4 + whirl) - q.u * 22 * inward)); tr_.position = U.W(X, Y); tr_.rotation = Quaternion.Euler(0, 0, q.rot); tr_.localScale = Vector3.one * 1.15f; q.pic.color = q.c; continue;
                }
                if (q.st == 2) { q.vy += 900 * dt; q.x += q.vx * dt; q.y += q.vy * dt; X = q.x; Y = q.y; if (Y > groundY + 60) { q.pic.enabled = false; q.st = 4; } q.pic.color = q.c; }
                else if (q.st == 4) { if (ringK > .05f || wet > .4f) { q.st = 1; q.t = 0; q.vx = L0 + Rand(0, arena.w); q.vy = arena.y - 40; } q.pic.enabled = false; continue; }
                else { float a = q.a + wa_ * dir * (.75f + .5f * q.k), join = Mathf.Clamp01(q.t / 1.1f); join = join * join * (3 - 2 * join); float tx_ = Mid + Cos(a) * RX * q.k, ty_ = CY + Sin(a) * RY * q.k + q.h * RY * .5f; X = Lerp(q.vx, tx_, join); Y = Min(groundY - 8, Lerp(q.vy, ty_, join) - Sin(join * PI) * 90); bool far = Sin(a) < 0 || mode == "fight" && !ringOn; int o = far ? Art.Back + 16 : ringOn ? Art.Prop - 6 : Art.Actor + 6; if (q.pic.sortingOrder != o) q.pic.sortingOrder = o; float dim = far ? .55f : ringOn ? .7f : 1, al = ringOn ? ringK * .9f : 1; if (ringOn && ringK < .05f) al = 0; q.pic.color = new Color(q.c.r * dim, q.c.g * dim, q.c.b * dim, al); q.x = X; q.y = Y; }
                q.rot += q.spin * (.3f + Min(2, whirl * .3f)) * dt; tr_.position = U.W(X, Y); tr_.rotation = Quaternion.Euler(0, 0, q.rot); tr_.localScale = new Vector3(1.15f * (.45f + .55f * Abs(Cos(age * 3 * q.k + q.a))), 1.15f, 1);
            }
            Rope(dt);
            for (int i = 0; i < ball.Count; i++) { var (r, a0, d, k) = ball[i]; bool on = puff > .02f; if (r.enabled != on) r.enabled = on; if (!on) continue; float a = a0 + whirlA * .22f, D = d * (.4f + .6f * puff) + (burst > 0 ? burst * 1500 : 0), sc = k * (.3f + .7f * puff) * (1 + .04f * Sin(age * 2 + i)); r.transform.position = U.W(Mid + Cos(a) * D * 1.5f, whirlY + Sin(a) * D * .8f); r.transform.rotation = Quaternion.Euler(0, 0, -whirlA * 5 + i * 50); r.transform.localScale = Vector3.one * sc; float al = burst > 0 ? Mathf.Clamp01(1 - burst * 2.6f) : Mathf.Clamp01(puff * 2.2f); r.color = new Color(1, 1, 1, al); if (burst > .5f) puff = puffTo = 0; }
            bool look_ = eyeK > .02f && puff > .1f; lid.enabled = pane.enabled = look_; if (look_) { var u = new Vector2(Mathf.Clamp((bead.cx - Mid) * .05f, -20, 20), Mathf.Clamp((bead.cy - whirlY) * .05f, -8, 14)); lid.transform.position = U.W(Mid, whirlY - 6); lid.transform.localScale = new Vector3(1.25f, 1.25f * eyeK, 1); pane.transform.position = U.W(Mid + u.x, whirlY - 6 + u.y); pane.transform.localScale = new Vector3(1.9f, 1.9f * eyeK, 1); }
            float glow = Mathf.Max(eyeK * 1.5f, mode == "fight" ? cloudK * .8f + ringK * .5f : 0) + flash * 1.5f; lamp0.intensity += (glow - lamp0.intensity) * U.Damp(9, dt); lamp0.transform.position = mode == "fight" && !hidden ? U.W(cx, cy) : U.W(Mid, whirlY);
            for (int i = 0; i < banks.Count; i++) { var (r, X, k) = banks[i]; bool on = cloudK > .01f; if (r.enabled != on) r.enabled = on; if (!on) continue; float e = Ease(cloudK); r.transform.position = U.W(X + (i % 2 == 0 ? -1 : 1) * (1 - e) * 900 + Sin(age * .3f + i) * 24, arena.y + 46 - (1 - e) * 160 + (i % 2) * 34 + Sin(age * .5f + i * 2) * 6); r.transform.localScale = Vector3.one * k; float f = flash; r.color = Color.Lerp(new Color(.74f, .78f, .9f), new Color(1.5f, 1.6f, 1.8f), f); }
            var cam = g.cam.cam.transform.position; for (int i = 0; i < rain.Count; i++) { var r = rain[i]; bool on = wet > .02f && i < wet * rain.Count; if (r.enabled != on) r.enabled = on; if (!on) continue; float sp_ = 24 + i % 5 * 3, lx = Mathf.Repeat(i * 7.31f - age * 7 * windX, 38) - 19, ly = Mathf.Repeat(i * 3.77f - age * sp_, 22) - 11; r.transform.position = new Vector3(cam.x + lx, cam.y + ly, 0); r.transform.rotation = Quaternion.Euler(0, 0, 15 * windX); r.transform.localScale = new Vector3(.035f, .9f, 1) * RainK; r.color = new Color(.8f, .9f, 1, .34f); }
            if (mode == "fight") { whirlRTo = 760; whirlYTo = groundY - 300; } if (mode is "fight" or "dying") { foreach (int hx in holes) { float X = (hx + HoleW / 2f) * 32; if (Rnd() < .4f) Whisk(X + Rand(-44, 44), groundY - Rand(0, 60), 0, -640, .55f, .5f, .6f); if (Rnd() < .06f) fx.Bits(X + Rand(-50, 50), groundY + 20, 1, look.dust, 420, -1.57f, .3f, .1f); } Lift(dt); }
        }
        float ringA, windX = 1; static float rainK; static float RainK { get { if (rainK == 0) { var q = Art.Get("fx/white"); rainK = q ? 1 / Mathf.Max(.01f, q.bounds.size.x) : 1; } return rainK; } }
        void Rope(float dt)
        {   // it parts in the middle and the two halves crack like whips
            if (snapT < 0) { rope.enabled = true; rope2.enabled = false; for (int i = 0; i < 24; i++) { float u = i / 23f; rope.SetPosition(i, U.W(L0 + arena.w * u, RopeY + LineY(u) + Sin(age * 5 - u * 16) * (2 + whirl * .6f))); } return; }
            snapT += dt; float fall = Mathf.Clamp01(snapT * 1.6f), al = Mathf.Clamp01((3.4f - snapT) * 1.4f); for (int h_ = 0; h_ < 2; h_++) { var l = h_ == 0 ? rope : rope2; l.enabled = al > 0; if (al <= 0) continue; int s_ = h_ == 0 ? 1 : -1; float X0 = h_ == 0 ? L0 : L1; for (int i = 0; i < 24; i++) { float u = i / 23f; l.SetPosition(i, U.W(X0 + s_ * arena.w * .5f * u * (1 - fall * .35f), RopeY + LineY(u * .5f) * (1 - fall) + fall * (Sin(age * 17 - u * 9) * 46 * u - 60 * u))); } l.startColor = l.endColor = new Color(.82f, .74f, .58f, al); }
        }
        /// The shafts of air over the holes carry anything small.
        void Lift(float dt) { if (bead.dead || g.cutscene != null) return; var m = bead.m; if (m.mode != BeadMotor.Mode.Normal || room.AtPx(bead.cx, bead.cy) != 'W') return; m.grounded = false; m.vy = U.Approach(m.vy, -470, 5600 * dt); }
        /// Four cells of plain roof with plain sky above them, as near as can be to that part of the arena.
        int FindHole(float at)
        {
            int a = Tile(L0) + 3, b_ = Tile(L1) - 3 - HoleW, want = (int)Lerp(a, b_, at), best = -1; for (int X = a; X <= b_; X++) { bool ok = true; for (int i = 0; i < HoleW && ok; i++) { for (int r = 0; r < 2; r++) if (room.At(X + i, FloorTy + r) != '#') ok = false; for (int r = 1; r < 13; r++) if (room.At(X + i, FloorTy - r) != ' ') ok = false; } if (ok && (best < 0 || Abs(X - want) < Abs(best - want))) best = X; } return best;
        }
        /// Somewhere it can lie down.
        float Firm(float X) { foreach (int q in holes) { float a = q * 32 - 70, b_ = (q + HoleW) * 32 + 70; if (X > a && X < b_) X = X - a < b_ - X && a > L0 + 90 ? a : b_ < L1 - 90 ? b_ : a; } return X; }

        protected override void Idle(float dt) { hidden = true; whirlV = 2.4f; whirlRTo = Met ? 70 : 46; whirlYTo = groundY - 60; int n = 0; foreach (var q in scraps) if (q.st == 3 && n++ < 5) { Loose(q); q.vx = Mid + Rand(-30, 30); } n = 0; foreach (var q in scraps) if (q.st == 1) n++; if (Rnd() < .1f) { int s_ = Pick(-1, 1); Whisk(Mid - s_ * Rand(300, 640), groundY - Rand(8, 240), s_ * Rand(260, 420), 0, .4f, 1.3f, .7f); } if (Rnd() < .06f) fx.Dust(Mid + Rand(-20, 20), groundY, 1, look.dust, 90); Air(dt); }
        protected override void OnStart() { Wide(1.12f); At(Mid, homeY); tx = cx; ty = cy; if (!Met) { g.cam.focus = new Vector2(Mid, groundY - 190); g.cam.focusZoom = .98f; } }
        void Burst()
        {   // out of the middle of it, all at once
            hidden = false; spread = beak = 1; ground = fold = lean = 0; wake = 1; Beat(); burst = .001f; eyeTo = 0; foreach (var q in scraps) if (q.st is 0 or 1) Loose(q, true); for (int i = 0; i < 30; i++) Whisk(Mid, whirlY + Rand(-60, 60), Rand(-1300, 1300), Rand(-420, 300), 1, .7f); fx.Fluff(cx, cy, 24, Pale, 620); fx.Bits(cx, cy, 24, Slate, 560); if (snapT < 0) snapT = 0; g.cam.Punch(1); whirlV = 1.4f;
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At_(float q) => t >= q && t - dt < q; if (Met)
            {   // it knows Bead now. No waiting about
                if (t <= dt) { whirlR = 70; whirlRTo = 200; whirlYTo = homeY; whirlY = Lerp(groundY, homeY, .5f); whirlV = 13; puffTo = 1; puff = .4f; Sfx("howl"); snapT = 0; foreach (var q in scraps) if (q.st == 0) Loose(q); } if (t < .8f) Shake(3, .1f); if (At_(.85f)) { whirlY = homeY; Burst(); Sfx("screech", 1.2f); Shake(8, .4f); } if (t > .85f) { Hover(dt, 4); flap += dt * flapRate; } if (At_(1.6f)) spread = beak = 0; if (Rnd() < .6f) Blow(Pick(-1, 1), .8f); Air(dt); return;
            }
            if (t <= dt) Sfx("rustle"); if (t < 3.7f) { float k = Mathf.Clamp01(t / 2.6f); if (Rnd() < .25f + k * .7f) { int s_ = Pick(-1, 1); Whisk(Mid - s_ * Rand(260, 760), Lerp(groundY, whirlY, .5f) + Rand(-190, 170), s_ * Lerp(420, 1150, k), Rand(-60, 40), .4f + .6f * k, .7f); } }
            whirlV = t < 3.8f ? 2.4f + 8 * Mathf.Clamp01((t - .5f) / 2.4f) : t < 5.75f ? .05f : 1.4f;
            if (At_(1)) { snapT = 0; Sfx("whip", 1.2f); Shake(4, .2f); g.cam.Punch(.4f); } if (t is > 1 and < 3.2f) foreach (var q in scraps) { if (q.st == 0 && t > 1 + Abs(q.u - .5f) * 2.2f) { Loose(q); if (Rnd() < .4f) Sfx("rustle", .5f, Rand(1, 1.5f)); } if (q.st == 3 && t > 1.3f + q.t * 0 + (q.a / 31f) * 1.8f) { Loose(q); if (Rnd() < .5f) Sfx("clink", .5f, Rand(.6f, 1)); } }
            if (At_(1.5f)) { Sfx("howl", .9f); Mood("#8fa6cc", .34f, 2.1f); whirlRTo = 330; whirlYTo = homeY; cloudTo = .75f; } if (At_(2.2f)) { puffTo = 1; Sfx("howl", 1.3f, .8f); } if (t is > 1.6f and < 3.8f) Shake(2 + 3 * (t - 1.6f) / 2.2f, .1f);
            if (At_(3.8f)) { foreach (var s in streaks) s.on = false; Shake(0, 0); g.cam.focusZoom = .84f; g.cam.focus = new Vector2(Mid, groundY - 215); } if (At_(4.4f)) { eyeTo = 1; Sfx("tick", 1, .6f); } if (At_(5.15f)) eyeTo = .08f; if (At_(5.28f)) eyeTo = 1;
            if (At_(5.75f)) { whirlY = homeY; Burst(); g.cam.focusZoom = .98f; g.cam.focus = new Vector2(Mid, groundY - 190); Mood("#dfe9f6", 1, .8f); cloudTo = 0; Reveal(null, .5f); Sfx("screech", 1.3f, .8f); Shake(10, .7f); g.hud.Flash(Pale.A(.35f), .2f); }
            if (t > 5.75f) { Hover(dt, 3); flapRate = t < 6.5f ? 14 : 8; flap += dt * flapRate; if (Rnd() < .5f) Blow(Pick(-1, 1), .7f); if (At_(6.7f)) { spread = beak = 0; flapRate = 7; g.cam.focus = null; } if (t > 6) { whirlRTo = 700; } } Air(dt);
        }
        protected override void Think(float dt)
        {
            if (g.cam.focus != null) g.cam.focus = null; Hover(dt, 2.5f); flap += dt * flapRate; if (ringOn) Ring(dt); for (int i = 0; i < timers.Count; i++) { var q = timers[i]; if ((q.t -= dt * speedMul) <= 0) { timers.RemoveAt(i--); q.fn(); } }
            if (gust != null)
            {   // it leans in, slackens for a breath, and may come back from the other side
                var G = gust; G.t += dt; bool on = G.t > G.tele; int dir = G.flipAt > 0 && G.t > G.flipAt ? -G.dir : G.dir; float lull = G.flipAt > 0 ? Mathf.Clamp01(Abs(G.t - G.flipAt) * 3 - .25f) : 1; if (G.flipAt > 0 && !G.warned && G.t > G.flipAt - .55f) { G.warned = true; Sfx("rustle", 1.2f, 1.2f); }
                if (G.cur != dir) { if (G.cur != 0) { Sfx("screech"); Shake(4, .3f); Beat(); } G.cur = dir; } if (Rnd() < (on ? .95f * lull : .4f)) Blow(dir, on ? 1 : .5f); if (on) Push(dir * G.str * lull * Min(1, (G.t - G.tele) * 3) * dt); if (G.t > G.tele + G.dur) gust = null;
            }
            if (inhaling > 0) { float d = cx - bead.cx; if (Abs(d) > 80) Push(Mathf.Sign(d) * inhaling * dt); if (Rnd() < .85f) Suck(); if (Rnd() < .3f) { float X = cx + facing * Rand(160, 520); fx.Bits(X, groundY - 6, 1, look.dust, 260, facing > 0 ? -2.7f : -.45f, .4f, .14f); } }
            foreach (var T in twists)
            {
                T.t += dt; float k = T.t - T.tele; if (k <= 0 || k >= T.dur) continue; T.x = Clamp(T.x + Clamp(bead.cx - T.x, -1, 1) * T.v * dt, L0 + 40, L1 - 40); hits.Add(new Box(T.x - 26, arena.y, 52, groundY - arena.y)); float d = bead.cx - T.x; if (Abs(d) < 230 && Abs(d) > 20) Push(-Mathf.Sign(d) * 110 * (1 - Abs(d) / 230) * dt); if (Rnd() < .5f) fx.Dust(T.x, groundY, 1, look.dust, 160); if (Rnd() < .2f) fx.Bits(T.x, groundY - Rand(0, 300), 1, Slate, 200);
            }
            for (int i = twists.Count - 1; i >= 0; i--) if (twists[i].t > twists[i].tele + twists[i].dur + .5f) { Drop(twists[i].l); Drop(twists[i].shade); twists.RemoveAt(i); }
            foreach (var q in bolts) { q.t += dt; if (q.t > q.tele && !q.struck) { q.struck = true; flash = 1; Sfx("laser", .8f, .8f); Sfx("crystalBreak", .4f, .7f); Shake(5, .2f); fx.Spark(q.x, groundY - 4, 12, Ice, 420, -1.57f, 2.4f); fx.Dust(q.x, groundY, 5, look.dust, 180); } if (q.t > q.tele && q.t < q.tele + .22f) hits.Add(new Box(q.x - 20, arena.y, 40, groundY - arena.y)); }
            for (int i = bolts.Count - 1; i >= 0; i--) if (bolts[i].t > bolts[i].tele + .5f) { Drop(bolts[i].l); bolts.RemoveAt(i); }
            if (storm != null) Wheel(dt); if (dive != 0 && Rnd() < .8f) fx.Dust(cx + Rand(-30, 30), cy + Rand(-20, 20), 1, Pale, 60); if (phase >= 3 && Rnd() < .08f) fx.Spark(cx + Rand(-50, 50), cy + Rand(-36, 36), 3, Ice, 180, 0, TAU, .09f); Air(dt);
            x = Clamp(x, L0, L1 - w); y = Clamp(y, arena.y - 10, groundY - Sit - h / 2);
        }
        /// The last act: the wind goes round the arena for good, along the roof, up one wall, back over the top and down the other, and Bead goes with it. Against it Bead can just about stand still.
        void Ring(float dt)
        {
            ringA += dt * 1.25f * ringK; windX = ringDir * (.4f + ringK); if (ringK < .02f) return; float mid = groundY - 235, over = Mathf.Clamp((mid - bead.cy) / 70, -1, 1); if (Rnd() < .8f * ringK) Whisk(bead.cx - ringDir * Rand(100, 620), groundY - Rand(6, 170), ringDir * Rand(700, 1000), 0, .9f, .9f); if (Rnd() < .6f * ringK) Whisk(bead.cx + ringDir * Rand(100, 620), arena.y + Rand(30, 210), -ringDir * Rand(700, 1000), 0, .7f, .9f); float up = ringDir > 0 ? L1 : L0, dn = ringDir > 0 ? L0 : L1; if (Rnd() < .7f * ringK) Whisk(up - ringDir * Rand(6, 130), groundY - Rand(0, 160), 0, -820, .9f, .7f); if (Rnd() < .4f * ringK) Whisk(dn + ringDir * Rand(6, 110), arena.y + Rand(60, 200), 0, 760, .7f, .5f);
            if (bead.dead || g.cutscene != null) return; Push(-over * ringDir * 205 * ringK * dt); var m = bead.m; if (m.mode != BeadMotor.Mode.Normal) return; if (Abs(up - bead.cx) < 130 && bead.cy > arena.y + 130) { m.grounded = false; m.vy = U.Approach(m.vy, -540 * ringK, 4200 * dt); } else if (over > 0 && Abs(dn - bead.cx) > 150 && m.vy > 0) m.vy = Min(m.vy, 70 + 200 * (1 - ringK));
        }
        /// The whole hall wheels round it: one wall lifts, the floor carries one way and the roof the other.
        void Wheel(float dt)
        {
            var S = storm; S.t += dt; bool on = S.t > S.tele && S.t < S.tele + S.dur; S.a += S.dir * (on ? .95f : .3f) * dt; bool below = bead.cy > cy; if (Rnd() < .8f) Blow(Rnd() < .5f ? -S.dir : S.dir, on ? .8f : .4f, true); if (Rnd() < .7f) { float X = S.dir > 0 ? L0 + Rand(4, 140) : L1 - Rand(4, 140); Whisk(X, groundY - Rand(0, 200), 0, -700, .8f, .9f); }
            if (on) { Push(S.dir * (below ? -1 : 1) * 150 * dt); bool lift = S.dir > 0 ? bead.cx < L0 + 150 : bead.cx > L1 - 150; if (lift && bead.cy > arena.y + 120 && bead.m.mode != BeadMotor.Mode.Hang && !bead.dead && g.cutscene == null) bead.m.vy = Min(bead.m.vy, -430); if ((S.emit -= dt) <= 0) { S.emit = .3f; for (int k = 0; k < 3; k++) { float a = S.a + k * TAU / 3; Quill(cx + Cos(a) * 60, cy + Sin(a) * 60, Cos(a) * 230, Sin(a) * 230, 4.5f); } } }
            if (S.t > S.tele + S.dur) storm = null;
        }
        public override void Step(float dt)
        {   // dying, it comes down like washing off a line
            base.Step(dt); if (stage.Count > 0) Storming(dt); if (mode != "dying") return; Air(dt); ground = 1; float to = groundY - Sit - h / 2; if (y < to) { fallV += 900 * dt; y = Min(to, y + fallV * dt); if (y >= to) { Sfx("slam"); Shake(9, .4f); fx.Dust(cx, groundY, 18, look.dust, 320); fx.Fluff(cx, groundY - 20, 14, Pale, 300); } } x = Clamp(x, L0, L1 - w);
        }

        // ================================================================= wind you can see
        Vector2 Beak => new Vector2(cx + facing * 128, cy - 14 + lean * 24);
        void Whisk(float X, float Y, float VX, float VY, float a, float life, float k = 1) { Streak s = null; foreach (var q in streaks) if (!q.on) { s = q; break; } if (s == null) { if (streaks.Count >= 70) return; s = new Streak { pic = Art.Put(g.actors, "shot/galeharrow_wind" + (streaks.Count % 3 == 0 ? 2 : 1), Art.Actor + 6, default, 1, 0, false) }; streaks.Add(s); } s.x = X; s.y = Y; s.vx = VX; s.vy = VY; s.a = a; s.t = 0; s.life = life; s.k = k * Rand(.8f, 1.5f); s.on = true; }
        void Blow(int dir, float a, bool wide = false) { Whisk(bead.cx - dir * Rand(60, 660), groundY - Rand(8, 460), dir * Rand(700, 1200), wide ? Rand(-60, 60) : 0, a, 1.1f); }
        void Suck() { var b_ = Beak; float d = Rand(260, 560), Y = Rand(-170, 130); Whisk(b_.x + facing * d, b_.y + Y, -facing * d * 1.7f, -Y * 1.7f, 1, .56f, .8f); }
        void Air(float dt) { foreach (var s in streaks) { if (!s.on) continue; s.t += dt; s.x += s.vx * dt; s.y += s.vy * dt; if (s.t > s.life) s.on = false; } }

        // ================================================================= words
        IEnumerator During(float sec, Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        IEnumerator FlyTo(float X, float Y, float time)
        {
            X = Clamp(X, L0 + w / 2 + 10, L1 - w / 2 - 10); Y = Clamp(Y, arena.y + h / 2, groundY - Sit); drift = false; ground = 0; float x0 = cx, y0 = cy; time = Max(time, Hypot(X - x0, Y - y0) / 950); if (Abs(X - x0) > 60) facing = X > x0 ? 1 : -1;
            yield return During(time, k => { float e = Ease(k), nx = Lerp(x0, X, e), ny = Lerp(y0, Y, e); vx = (nx - cx) * 60; vy = (ny - cy) * 60; At(nx, ny); }); vx = vy = 0; tx = cx; ty = cy; drift = true;
        }
        IEnumerator Rise() { ground = open = 0; Beat(); flapRate = 14; Sfx("rustle"); fx.Dust(cx, groundY, 8, look.dust, 240); yield return FlyTo(cx, homeY, .6f); flapRate = 7; }
        static void Big(float k, Shot s) { var p = s.tr.Find("pic"); if (p) p.localScale = Vector3.one * k; }
        Shot Quill(float X, float Y, float VX, float VY, float life = 4) { var s = Fire(X, Y, VX, VY, new Opt { art = "shot/galeharrow_feather", r = 8, life = life, tint = Pale }); Big(1.9f, s); return s; }

        protected override IEnumerable<Attack> Attacks()
        {
            if (phase >= 4) { int q_ = turn % 5; yield return new Attack("cross", Cross, q_ is 0 or 2 ? 1 : 0); yield return new Attack("spokes", Spokes, q_ is 1 or 3 ? 1 : 0); yield return new Attack("lull", Lull, q_ == 4 ? 1 : 0); yield break; }
            yield return new Attack("under", Under, holes.Count > 1 ? 2.6f : 0, () => phase >= 2); yield return new Attack("gust", Headwind, gust != null ? 0 : 2); yield return new Attack("inhale", Inhale, DistX() > 260 ? 2 : 1); yield return new Attack("dive", Stoop, 2.2f); yield return new Attack("swoop", Swoop, 1.9f); yield return new Attack("feathers", Fan, 1.7f);
            yield return new Attack("tornado", Tornado, twists.Count > 0 ? 0 : 1.8f, () => phase >= 2); yield return new Attack("thunder", Thunder, 1.7f, () => phase >= 3); yield return new Attack("eye", EyeOfIt, .55f, () => phase >= 3);
        }

        /// No chalk of hers is up for less than .47 s of real time, however fast she has got.
        float Tl(float t) => Max(t, .48f * speedMul * Game.Pace);
        /// The wind gets in under the roof where Bead is going: chalk first, then n columns of air with slates in them. There is room to stand between them.
        void Drafts(int n, float gap = 124, float T = .54f, bool again = true)
        {
            T = Tl(T); if (again && phase >= 2) After(.5f, () => { if (mode == "fight" && open < .5f && !stunned) Drafts(2, 130, .54f, false); }); float real = T / (speedMul * Game.Pace), X0 = Clamp(bead.cx + bead.m.vx * real, L0 + 40, L1 - 40), H = phase >= 4 ? 300 : 180;
            for (int i = 0; i < n; i++)
            {
                float X = X0 + (i - (n - 1) / 2f) * gap; if (X < L0 + 18 || X > L1 - 18) continue; bool over = false; foreach (int q in holes) if (X > q * 32 - 20 && X < (q + HoleW) * 32 + 20) over = true; if (over) continue; Warn(X - 26, groundY - H, 52, H, T); int k = i;
                After(T, () => { if (mode != "fight") return; Zone(X - 22, groundY - H, 44, H, .26f); for (int j = 0; j < 7; j++) Whisk(X + Rand(-16, 16), groundY - Rand(0, 60), Rand(-20, 20), -Rand(700, 1000), 1, .34f, .7f); fx.Bits(X, groundY, 5, Slate, 520, -1.57f, .35f); fx.Dust(X, groundY, 4, look.dust, 220); foreach (int d in new[] { -1, 1 }) { var z = Fire(X + d * 9, groundY - 24, 0, d > 0 ? -760 : -600, new Opt { art = N + "slate", r = 9, life = 1.1f, gravity = 2100, ignoreWalls = true, quiet = true }); Big(.8f, z); } if (k == 0) { Sfx("rockBreak", .4f, 1.3f); Shake(3, .1f); } });
            }
        }

        // ================================================================= what it does
        IEnumerator Headwind()
        {   // the wind gathers, then shoves Bead at a wall; feathers ride it in four lanes, one always open. Later it veers halfway
            int dir = bead.cx < Mid ? -1 : 1; yield return FlyTo(Clamp(bead.cx - dir * 410, SideX(-1), SideX(1)), homeY - 10, .7f); facing = dir; spread = 1; tele = .75f; Sfx("screech"); float dur = 2.7f + phase * .3f; gust = new Gust { dir = dir, str = 170 + phase * 30, tele = .75f, dur = dur, flipAt = phase >= 2 ? .75f + dur * .5f : 0 }; yield return .75f; flapRate = 16; spread = .45f; Sfx("howl"); int last = -1;
            for (int i = 0, n = 3 + phase; i < n; i++)
            {
                int fd = gust != null && gust.cur != 0 ? gust.cur : dir, rows = phase >= 2 ? 4 : 3, gap = Mathf.Min(rows - 1, (int)(Rnd() * rows)); if (gap == last) gap = (gap + 1) % rows; last = gap; float sx = fd == dir ? cx + dir * 40 : fd > 0 ? L0 + 10 : L1 - 10; float Tw = Tl(.44f); Lanes(fd, sx, gap, Tw); yield return Tw;
                Beat(.6f); for (int r = 0; r < 4; r++) if (r != gap) Quill(sx, groundY - 18 - r * 46, fd * 340, 0, 6); Sfx("throw"); if (i % 2 > 0) Drafts(2); yield return .45f;
            }
            for (int i = 0; i < 400 && gust != null; i++) yield return null; gust = null; flapRate = 7; spread = 0; if (Rnd() < .5f) { Chain("swoop"); yield break; } yield return Pant();
        }
        void Lanes(int fd, float sx, int gap, float life) { for (int r = 0; r < 4; r++) if (r != gap) Warn(fd > 0 ? sx : sx - 240, groundY - 18 - r * 46 - 11, 240, 22, life); }

        IEnumerator Inhale()
        {   // one long breath drags Bead across the hall to its beak. The wind dies: that is the snap coming
            int side = bead.cx < Mid ? 1 : -1; yield return FlyTo(Clamp(bead.cx + side * 430, SideX(-1), SideX(1)), groundY - 120, .7f); FacePlayer(); drift = false; beak = .8f; lean = 1; tele = .5f; Sfx("rustle"); yield return .5f; inhaling = 220 + phase * 20; Sfx("freezeBreath", 1.2f, .8f); yield return 1.5f;
            inhaling = 0; int f = facing; var z = new Box(f > 0 ? cx + 50 : cx - 280, cy - 60, 230, groundY - cy + 60); float Ts = Tl(.48f); Warn(z.x, z.y, z.w, z.h, Ts); beak = 1.25f; reach = -.5f; tele = Ts; Sfx("tick"); yield return Ts; Drafts(3);
            beak = 0; reach = 1; Sfx("slash", 1.3f, .7f); Sfx("clink", 1, .6f); Shake(7, .2f); g.cam.Kick(f * 6, 0); float x0 = cx, y0 = cy; Zone(z.x, z.y, z.w, z.h, .16f); fx.Spark(cx + f * 215, cy + 50, 16, Palette.Bone, 520); fx.Dust(cx + f * 200, groundY, 8, look.dust, 260); yield return During(.08f, k => At(Clamp(x0 + f * 50 * k, L0 + w / 2, L1 - w / 2), y0 + 34 * k)); yield return .25f;
            reach = lean = 0; float y1 = cy; yield return During(.15f, k => At(cx, Lerp(y1, y0, k))); if (phase >= 2 && DistX() > 220) { tx = cx; ty = homeY; drift = true; Chain("feathers"); yield return .2f; yield break; }
            // winded: it coughs the air back out, harmlessly, and hangs there
            Yank(bead.cx * 2 - cx, 380, -160); beak = .6f; for (int i = 0; i < 12; i++) Whisk(Beak.x, Beak.y + Rand(-30, 30), f * Rand(700, 1100), Rand(-160, 160), 1, .5f); fx.Fluff(Beak.x, Beak.y, 10, Pale, 380, f > 0 ? 0 : PI, 1); Sfx("rustle", 1, .7f); open = 1; yield return 1.1f; open = beak = 0; drift = true; tx = cx; ty = homeY; yield return .3f;
        }

        IEnumerator Stoop()
        {   // locks a line and drops like a stone, ploughs a furrow, and lies there dazed; then a wing-beat shoves Bead off
            int reps = phase >= 2 && Rnd() < .65f ? 2 : 1;
            for (int r = 0; r < reps; r++)
            {
                float sx = Clamp(bead.cx + Pick(-1, 1) * Rand(180, 280), L0 + 100, L1 - 100); yield return FlyTo(sx, Max(arena.y + 80, groundY - (r > 0 ? 280 : 320)), r > 0 ? .35f : .5f); FacePlayer(); drift = false; float ax = Firm(bead.cx), T = Tl(r > 0 ? .62f : .7f), y1 = groundY - Sit; bool locked = false; var line = WarnLine(cx, cy, ax, y1, 88, T + .1f); tele = T; Sfx("screech"); spread = 1; Fx.Warning rut = null;
                yield return During(T, k =>
                {
                    if (k < .5f) { ax = Firm(Clamp(bead.cx, L0 + 80, L1 - 80)); FacePlayer(); } else if (!locked) { locked = true; facing = ax >= cx ? 1 : -1; float a = ax - facing * 40, b_ = Clamp(ax + facing * 200, L0, L1); rut = Warn(Min(a, b_), groundY - 60, Abs(b_ - a), 60, Max(T * .5f + .4f, Tl(.5f))); }
                    line.a = new Vector2(cx, cy); line.b = new Vector2(ax, y1); y -= .5f * (1 - k);
                });
                spread = 0; fold = 1; float x0 = cx, y0 = cy, d = Hypot(ax - x0, y1 - y0), sp_ = 1150 * speedMul; dive = Atan2(y1 - y0, Abs(ax - x0)); facing = ax >= x0 ? 1 : -1; Sfx("dash", 1.2f, .7f); for (float s = 0; s < d; s += sp_ / 60) { At(Lerp(x0, ax, s / d), Lerp(y0, y1, s / d)); yield return null; }
                At(ax, y1); dive = 0; Sfx("slam", 1.2f); Drafts(3); Shake(9, .35f); g.HitStop(.04f); g.cam.Kick(0, 7); fx.Dust(cx, groundY, 18, look.dust, 340); fx.Fluff(cx, groundY - 10, 8, Pale, 300); fold = 0; ground = 1; reach = .6f; int f = facing;
                yield return During(.32f, k => { x = Clamp(x + f * 520 * (1 - k) / 60, L0, L1 - w); hits.Add(new Box(f > 0 ? cx + 30 : cx - 120, groundY - 60, 90, 60)); if (Rnd() < .8f) { fx.Bits(cx + f * 90, groundY - 2, 2, look.dust, 320, -1.57f + f * .6f, .8f, .16f); fx.Dust(cx + f * 60, groundY, 1, look.dust, 200); } }); reach = 0;
                if (r < reps - 1) { tele = .3f; yield return .28f; ground = 0; Beat(); continue; }
                open = 1; yield return 1.05f; open = 0; spread = 1; tele = .4f; Sfx("rustle"); yield return .4f; if (DistX() < 320) Yank(bead.cx * 2 - cx, 520, -240); for (int i = 0; i < 14; i++) { int s = i % 2 * 2 - 1; Whisk(cx + s * 40, groundY - Rand(10, 130), s * Rand(600, 1100), 0, 1, .5f); } fx.Dust(cx, groundY, 16, look.dust, 420); Sfx("howl"); spread = 0; yield return Rise();
            }
            drift = true; tx = cx; ty = homeY; yield return .3f;
        }

        IEnumerator Swoop()
        {   // skims the floor from end to end, wheels, and beats a wall of wind back over the hall with one gap in it
            int side = bead.cx < Mid ? 1 : -1; float xa = SideX(side), xb = SideX(-side), top = Max(arena.y + 80, groundY - 300), low = groundY - Sit; yield return FlyTo(xa, top, .6f); facing = -side; tele = .7f; Sfx("screech"); spread = 1; drift = false; Vector2 On(float k) => new Vector2(Lerp(xa, xb, k), top + (low - top) * Sin(PI * k)); for (int i = 0; i < 10; i++) { var a = On(i / 10f); var b_ = On((i + 1) / 10f); WarnLine(a.x, a.y, b_.x, b_.y, 88, .7f + i * .11f); } After(1.15f, () => Drafts(2));
            yield return During(.7f, k => { }); spread = 0; fold = .55f; Sfx("dash", 1.2f, .8f); float px_ = cx, py_ = cy; yield return During(1.25f, k => { var p = On(k); vx = (p.x - px_) * 60; vy = (p.y - py_) * 60; px_ = p.x; py_ = p.y; At(p.x, p.y); dive = Atan2(vy, Abs(vx)) * .8f; if (cy > groundY - 110) { fx.Dust(cx, groundY, 1, look.dust, 260); if (Rnd() < .5f) Whisk(cx, groundY - Rand(4, 60), vx * .5f, -60, .8f, .4f); } });
            dive = vx = vy = 0; fold = 0; facing = side; int last = -1, sets = phase >= 2 ? 3 : 2;
            for (int wv = 0; wv < (phase >= 2 ? 2 : 1); wv++)
            {
                float Tb = Tl(.5f); int gs = Mathf.Min(sets - 1, (int)(Rnd() * sets)); if (gs == last) gs = (gs + 1) % sets; last = gs; float X = cx + side * 60; void Block(int a, int b_) { if (b_ >= a) Warn(X - 16, groundY - 18 - b_ * 36 - 16, 32, (b_ - a) * 36 + 32, Tb); } Block(0, gs * 2 - 1); Block(gs * 2 + 2, 7); spread = 1; tele = Tb; Sfx("rustle"); yield return Tb;
                spread = 0; Beat(); Sfx("throw", 1.2f, .7f); Sfx("howl"); Shake(4, .15f); for (int i = 0; i < 8; i++) if (i / 2 != gs) Big(1.45f, Fire(X, groundY - 18 - i * 36, side * 420, 0, new Opt { art = "shot/galeharrow_gale", r = 14, life = arena.w / 420 + .6f, ignoreWalls = true, tint = Pale, quiet = true })); for (int i = 0; i < 6; i++) Whisk(X, groundY - Rand(20, 290), side * 760, 0, .7f, .7f); yield return .6f;
            }
            yield return Pant();
        }

        /// Out of breath: it sinks to where Bead can reach it, for a good second.
        IEnumerator Pant()
        {
            int s_ = cx < bead.cx ? -1 : 1; float X = Clamp(bead.cx + s_ * 190, L0 + 110, L1 - 110); yield return FlyTo(X, groundY - 96, .5f); FacePlayer(); drift = false; open = .9f; flapRate = 4; beak = .4f; Sfx("rustle", .8f, .7f); yield return 1.3f; flapRate = 7; open = beak = 0; drift = true; yield return .1f;
        }

        IEnumerator Fan()
        {   // aimed fans that alternate their offset: what was safe is not, next time
            FacePlayer(); drift = true; ty = homeY - 30; spread = 1; tele = .6f; Sfx("rustle"); int n = 5 + phase;
            for (int v = 0; v < (phase >= 2 ? 4 : 3); v++)
            {
                // chalk rays follow Bead, then hold still for a breath before the volley
                bool ring = phase >= 3 && v % 2 > 0; int m = ring ? 14 : n; float a0 = 0, T = Tl(v == 0 ? .75f : .5f); float Ray(int i) => ring ? a0 + .22f + i * TAU / 14 : a0 + (i - (n - 1) / 2f) * .2f + (v % 2 > 0 ? .1f : 0); var rays = new Fx.LineWarning[m]; for (int i = 0; i < m; i++) rays[i] = WarnLine(cx, cy, cx, cy + 1, 12, T); spread = .95f; tele = T;
                yield return During(T, k => { if (k < .4f || a0 == 0) { FacePlayer(); a0 = Atan2(bead.cy - cy, bead.cx - cx); } for (int i = 0; i < m; i++) { var u = new Vector2(Cos(Ray(i)), Sin(Ray(i))); var c = new Vector2(cx, cy); rays[i].a = c + u * 60; rays[i].b = c + u * (ring ? 170 : 250); } }); spread = 0; Beat(); for (int i = 0; i < m; i++) { float a = Ray(i), sp_ = ring ? 240 : 360; Quill(cx + Cos(a) * 40, cy + Sin(a) * 40, Cos(a) * sp_, Sin(a) * sp_); }
                Sfx("throw"); if (v % 2 == 0) Drafts(2); yield return .16f;
            }
            spread = 0; if (Rnd() < .55f) { Chain(phase > 1 && holes.Count > 1 && Rnd() < .4f ? "under" : "dive"); yield return .1f; yield break; } open = .4f; yield return .6f; open = 0;
        }

        IEnumerator Tornado()
        {   // winds cloud on to nothing until it stands up by itself, and goes looking
            drift = true; ty = homeY; tele = .6f; spread = 1; flapRate = 14; Sfx("rustle"); float px_ = bead.cx; var xs = new List<float> { Clamp(px_ + Pick(-1, 1) * 230, L0 + 60, L1 - 60) }; xs.Add(Clamp(px_ * 2 - xs[0], L0 + 60, L1 - 60)); if (phase >= 3) xs.Add(px_ < Mid ? L1 - 90 : L0 + 90);
            foreach (float X in xs) { var T = new Twist { x = X, v = 70 + phase * 12, tele = .9f / speedMul, shade = Line("coil", .72f, Art.Prop + 5), l = Line("coil", .5f, Art.Actor + 5) }; T.shade.positionCount = T.l.positionCount = tw.Length; twists.Add(T); Warn(X - 27, arena.y, 54, groundY - arena.y, .9f); }
            yield return .9f; Sfx("burst"); Sfx("howl"); Shake(5, .3f); yield return .4f; Drafts(2); yield return .9f; flapRate = 7; spread = 0; Drafts(3); yield return .4f;
        }

        void Strike(float X, float tele_, float delay = 0) { if (X < L0 + 20 || X > L1 - 20) return; void Go() { if (mode != "fight") return; Warn(X - 20, arena.y, 40, groundY - arena.y, tele_); bolts.Add(new Bolt { x = X, tele = tele_ / speedMul }); } if (delay > 0) After(delay, Go); else Go(); }
        IEnumerator Thunder()
        {   // three rows of lightning, each stitched between the last
            drift = true; ty = homeY - 40; tele = .5f; spread = 1; Sfx("warn"); yield return .5f; for (int v = 0; v < 3; v++) { float b_ = bead.cx + (v % 2 > 0 ? 95 : 0); for (int i = -2; i <= 2; i++) Strike(b_ + i * 190, .7f); Sfx("charge"); tele = .7f; beak = .3f; yield return .7f; beak = 0; Beat(.7f); spread = .3f; yield return .15f; spread = 1; } spread = 0; yield return Pant();
        }

        IEnumerator EyeOfIt()
        {   // the hall wheels round it: arms of feathers, a wall that lifts. Then it has nothing left and falls out of the sky
            noStagger = true; yield return FlyTo(Mid, arena.y + arena.h * .36f, .8f); drift = false; spread = 1; beak = .8f; tele = 1; Sfx("screech", 1.3f, .8f); Shake(6, 1); WarnCircle(cx, cy, 120, 1); storm = new Storm { tele = 1 / speedMul, dir = Pick(-1, 1), a = Rand(0, TAU) }; flapRate = 18; for (int i = 0; i < 900 && storm != null; i++) { if (i == 60) beak = 0; yield return null; }
            storm = null; flapRate = 3; spread = 0; open = .4f; noStagger = false; Sfx("screech", 1, .6f); Warn(cx - 54, groundY - 90, 108, 90, .85f); float y0 = cy, x0 = cx; yield return During(.4f, k => At(x0 + Sin(k * 30) * 4, y0 - 14 * Sin(k * PI))); fold = .5f; yield return During(.45f, k => At(x0, Lerp(y0, groundY - Sit, k * k)));
            fold = 0; Sfx("slam", 1.2f); Shake(9, .3f); fx.Dust(cx, groundY, 18, look.dust, 340); fx.Fluff(cx, groundY - 10, 12, Pale, 320); ground = open = 1; yield return 2f; yield return Rise(); yield return .3f;
        }

        IEnumerator Under()
        {   // the roof is its hiding place now: down through one hole, a rattle along under the slates, up out of another
            int from = holes[0]; foreach (int q in holes) if (Abs((q + 2) * 32 - cx) < Abs((from + 2) * 32 - cx)) from = q; int reps = phase >= 3 ? 3 : 2; noStagger = true;
            for (int r = 0; r < reps; r++)
            {
                float X = (from + HoleW / 2f) * 32; yield return FlyTo(X, Max(arena.y + 70, groundY - 330), r > 0 ? .2f : .55f); drift = false; Warn(X - 62, cy + 40, 124, groundY - cy - 40, Tl(.5f)); tele = Tl(.5f); spread = 1; Sfx("screech"); yield return Tl(.5f); spread = 0; fold = 1; dive = 1.5f; Sfx("dash", 1.2f, .7f); float y0 = cy; yield return During(.24f, k => At(X, Lerp(y0, groundY - Sit, k * k)));
                Sfx("slam", .8f); Shake(6, .25f); fx.Dust(X, groundY, 16, look.dust, 340); fx.Bits(X, groundY, 12, Slate, 420, -1.57f, 1.2f); behind = true; hittable = false; yield return During(.16f, k => sink = 190 * k); hidden = true; dive = 0;
                int to = from; float best = 1e9f; foreach (int q in holes) if (q != from && Abs((q + 2) * 32 - bead.cx) < best) { best = Abs((q + 2) * 32 - bead.cx); to = q; } bool feint = phase >= 3 && r == 1; if (feint) to = from; float Xb = (to + HoleW / 2f) * 32, far = feint ? Clamp(X + Mathf.Sign(bead.cx - X) * 420, L0 + 60, L1 - 60) : Xb; int beats = 0;
                void Rattle(float a, float b_, float k) { float q = Lerp(a, b_, k); At(q, groundY - Sit); if (Rnd() < .8f) fx.Bits(q + Rand(-20, 20), groundY - 2, 2, Slate, 300, -1.57f, .7f, .2f); fx.Dust(q, groundY, 1, look.dust, 170); if ((int)(k * 6) != beats) { beats = (int)(k * 6); Sfx("clink", .8f, .7f + k * .4f); Shake(2, .08f); } }
                yield return During(Mathf.Clamp(Abs(far - X) / 780, .45f, 1.1f), k => Rattle(X, far, k)); if (feint) { yield return .12f; yield return During(Abs(far - Xb) / 900, k => Rattle(far, Xb, k)); }
                At(Xb, groundY - Sit); tele = .55f; float top = Max(arena.y + 60, groundY - 380); Warn(Xb - 66, top, 132, groundY - top, Tl(.55f)); Sfx("rustle", 1.3f); yield return During(Tl(.55f), k => { if (Rnd() < .8f) fx.Bits(Xb + Rand(-50, 50), groundY, 1, Slate, 380, -1.57f, .5f, .16f); });
                hidden = false; hittable = true; dive = -1.5f; FacePlayer(); Sfx("burst", 1.1f); Sfx("howl", 1.1f, 1.2f); Shake(8, .3f); fx.Dust(Xb, groundY, 18, look.dust, 420); fx.Bits(Xb, groundY, 20, Slate, 640, -1.57f, .9f); yield return During(.3f, k => { float e = 1 - (1 - k) * (1 - k); sink = Lerp(190, 0, Min(1, k * 4)); behind = k < .2f; At(Xb, Lerp(groundY - Sit, top + 60, e)); });
                dive = sink = 0; fold = 0; Beat(); spread = 1; for (int i = 0; i < 4 + phase; i++) { float a = -PI * (i + .5f) / (4 + phase); { var f_ = Fire(cx, cy, Cos(a) * 300, Sin(a) * 260, new Opt { art = "shot/galeharrow_feather", r = 8, life = 5, tint = Pale, gravity = 420 }); Big(1.9f, f_); } } Sfx("throw"); Drafts(2); from = to; yield return r < reps - 1 ? .22f : .3f; spread = 0;
            }
            // out of breath and low: hit it now
            noStagger = false; open = 1; Sfx("screech", .8f, .7f); yield return During(.35f, k => { }); drift = false; float ya = cy; float lowY = groundY - 120; yield return During(.4f, k => At(cx, Lerp(ya, lowY, Ease(k)))); yield return 1.2f; open = 0; drift = true; yield return .2f;
        }
        bool behind;

        // ================================================================= the last act: round and round
        int turn; Vector2 Hub => new Vector2(Mid, groundY - 235);
        IEnumerator Cross()
        {   // through the ring from side to side, three times: now, now, wait, now. The line is drawn where Bead was, and the wind has already moved Bead on
            turn++; int side = cx < Mid ? -1 : 1; for (int r = 0; r < 3; r++)
            {
                float top = Max(arena.y + 70, groundY - 380); yield return FlyTo(SideX(side), top, r == 0 ? .5f : .12f); facing = -side; drift = false; if (r == 2) { spread = 1; yield return .5f; } var a = new Vector2(cx, cy); var c = new Vector2(SideX(-side), top); var b_ = new Vector2(bead.cx, bead.cy); Vector2 On(float k) { var q = 2 * b_ - (a + c) / 2; return a * ((1 - k) * (1 - k)) + q * (2 * k * (1 - k)) + c * (k * k); }
                b_.x = Clamp(b_.x, L0 + 170, L1 - 170); b_.y = Clamp(b_.y, top + 40, groundY - Sit); float T = Tl(r == 1 ? .54f : .6f); for (int i = 0; i < 12; i++) { var p = On(i / 12f); var q = On((i + 1) / 12f); WarnLine(p.x, p.y, q.x, q.y, 84, T + i * .055f); } tele = T; spread = 1; Sfx("screech"); yield return T;
                spread = 0; fold = .7f; Sfx("dash", 1.2f, .8f); Vector2 was_ = new Vector2(cx, cy); yield return During(.72f, k => { var p = On(k); vx = (p.x - was_.x) * 60; vy = (p.y - was_.y) * 60; was_ = p; At(p.x, p.y); dive = Atan2(vy, Abs(vx)); if (dive == 0) dive = .01f; if (Rnd() < .6f) Whisk(cx, cy + Rand(-30, 30), vx * .4f, vy * .4f, .8f, .35f); }); dive = vx = vy = fold = 0; side = -side; Drafts(2);
            }
            tx = cx; ty = cy; yield return .15f;
        }
        IEnumerator Spokes()
        {   // from the hub, arms of feathers turning with the wind: go round between two of them
            turn++; yield return FlyTo(Hub.x, Hub.y, .6f); drift = false; spread = 1; beak = .8f; tele = .8f; Sfx("rustle", 1.3f); WarnCircle(cx, cy, 100, .8f); storm = new Storm { tele = .8f / speedMul, dur = 3.2f, dir = ringDir, a = Atan2(bead.cy - cy, bead.cx - cx) + PI / 3 }; flapRate = 18; Sfx("howl"); for (int i = 0; i < 600 && storm != null; i++) { if (i == 50) beak = 0; if (i is 80 or 150) Strike(bead.cx + bead.m.vx * .4f, .75f); float q = Mathf.Clamp01(i / 60f), o = i / 60f * 1.5f * ringDir; At(Lerp(cx, Hub.x + Sin(o) * 190, .08f * q), Lerp(cy, Hub.y + Sin(o * 2) * 44, .08f * q)); yield return null; } storm = null; flapRate = 7; spread = 0; drift = true; yield return .25f;
        }
        IEnumerator Lull()
        {   // the wind stops. Everything that was up comes down, and so does it. Then it blows the other way
            turn++; noStagger = true; yield return FlyTo(Clamp(cx, L0 + 260, L1 - 260), homeY - 40, .3f); drift = false; ringTo = 0; wetTo = .25f; Sfx("screech", 1, .6f); Mood("#c3d4ee", .85f, .7f); float X = Firm(cx), x0 = cx, y0 = cy; Warn(X - 60, groundY - 90, 120, 90, .75f); yield return During(.45f, k => At(Lerp(x0, X, k) + Sin(k * 30) * 4, y0 - 10 * Sin(k * PI))); fold = .5f; yield return During(.35f, k => At(X, Lerp(y0, groundY - Sit, k * k)));
            fold = 0; Sfx("slam", 1.2f); Shake(8, .3f); fx.Dust(cx, groundY, 18, look.dust, 340); fx.Fluff(cx, groundY - 10, 12, Pale, 320); ground = open = 1; yield return 2.1f; noStagger = false; ringDir = -ringDir; open = 0; spread = 1; tele = .5f; Sfx("rustle", 1.2f); yield return .5f; Mood("#979ee0", .6f, .8f); ringTo = 1; wetTo = 1; Sfx("howl", 1.3f); yield return Rise(); spread = 0;
        }

        // ================================================================= turning points
        protected override void OnPhase(int n) { Sfx("screech"); Shake(7, .6f); tele = .8f; speedMul *= 1.07f; if (n == 3) g.hud.Flash(Ice.A(.4f), .3f); Interrupt(n == 2 ? Tear() : n == 3 ? Veer() : LetGo()); if (n == 3) Chain("eye"); }
        IEnumerator Tear()
        {   // three wing-beats, and the roof comes off in two places. What was holding the wind down there comes up
            noStagger = true; hittable = false; Wide(1.3f); yield return FlyTo(Mid, homeY - 40, .5f); drift = false; spread = beak = 1; torn = 2; Sfx("bossRoar"); Sfx("howl", 1.3f); cloudTo = 1; wetTo = .6f; Mood("#a9bee2", .9f, 1.6f, .1f); g.cam.Punch(1); foreach (float q in new[] { .3f, .82f }) { int X = FindHole(q); if (X >= 0 && !holes.Exists(o => Abs(o - X) < 8)) holesNext.Add(X); }
            foreach (int q in holesNext) Warn(q * 32, groundY - 26, HoleW * 32, 90, 1.25f); for (int b_ = 0; b_ < 3; b_++) { spread = 1; yield return .22f; spread = .2f; Beat(); Sfx("rustle", 1.2f, .8f); Shake(4 + b_ * 2, .2f); foreach (int q in holesNext) { fx.Bits((q + 2) * 32, groundY, 8, Slate, 380 + b_ * 90, -1.57f, 1, .3f); fx.Dust((q + 2) * 32, groundY, 6, look.dust, 220); } for (int i = 0; i < 10; i++) Blow(i % 2 * 2 - 1, 1); yield return .2f; }
            foreach (int q in holesNext) { Carve(q, FloorTy, HoleW, 2, 'W'); Carve(q, FloorTy - 9, HoleW, 9, 'W'); fx.Bits((q + 2) * 32, groundY, 26, Slate, 760, -1.57f, .8f); fx.Dust((q + 2) * 32, groundY, 16, look.dust, 420); holes.Add(q); } holesNext.Clear(); int n = 0; foreach (var q in scraps) if (q.st == 3 || q.st == 4) if (n++ < 14) { q.st = 3; Loose(q, true); } Sfx("rockBreak", 1.2f); Sfx("burst"); Shake(10, .5f); yield return .5f; spread = beak = 0; hittable = true; noStagger = false; drift = true; Chain("under");
        }
        readonly List<int> holesNext = new List<int>();
        IEnumerator LetGo()
        {   // the ledges go, and there is nothing left on the roof that is tied down. Bead included
            noStagger = true; hittable = false; yield return FlyTo(Hub.x, Hub.y - 40, .5f); drift = false; spread = beak = 1; Sfx("bossRoar"); Sfx("howl", 1.4f, .8f); Mood("#979ee0", .6f, 1.4f); wetTo = 1; ringDir = bead.cx < Mid ? 1 : -1; for (int Y = 0; Y < FloorTy; Y++) for (int X = Tile(L0); X <= Tile(L1); X++) if (room.At(X, Y) == '=') { int n = 1; while (room.At(X + n, Y) == '=') n++; ledges.Add((X, Y, n)); Warn(X * 32, Y * 32 - 4, n * 32, 24, 1); X += n; }
            yield return During(1f, k => { Shake(3 + 4 * k, .1f); if (Rnd() < .5f) foreach (var (X, Y, n) in ledges) fx.Bits((X + Rand(0, n)) * 32, Y * 32, 1, look.dust, 200); }); foreach (var (X, Y, n) in ledges) { Carve(X, Y, n, 1, ' '); for (int i = 0; i + 1 < n; i += 3) { var r = Art.Put(g.actors, N + "plank", Art.Prop - 6); scraps.Add(new Scrap { pic = r, st = 1, a = Rand(0, 6), k = Rand(.7f, 1.05f), h = Rand(-.6f, .6f), spin = Rand(-140, 140), c = Color.white, vx = (X + i + 1.5f) * 32, vy = Y * 32 }); } } ledges.Clear(); Sfx("rockBreak"); Sfx("whip", 1.2f);
            foreach (var q in scraps) if (q.st == 3 || q.st == 4) { q.st = 3; Loose(q); } ringOn = true; ringTo = 1; turn = 0; flash = 1; yield return .7f; spread = beak = 0; hittable = true; noStagger = false; drift = true;
        }
        readonly List<(int x, int y, int n)> ledges = new List<(int, int, int)>();
        IEnumerator Veer()
        {   // it screams, and the wind changes
            noStagger = true; hittable = false; yield return FlyTo(cx, homeY - 30, .4f); spread = beak = 1; torn = phase; cloudTo = wetTo = 1; Mood("#979ee0", .68f, 1.2f, .1f); flash = 1; Sfx("bossRoar"); Sfx("howl", 1.3f); g.cam.Punch(1); for (int i = 0; i < 26; i++) Blow(i % 2 * 2 - 1, 1); fx.Bits(cx, cy, 26, Slate, 420); fx.Fluff(cx, cy, 16, Pale, 380); for (int i = 0; i < 4; i++) Strike(cx + Rand(-300, 300), .6f, .02f + i * .15f); yield return 1f; spread = beak = 0; noStagger = false; hittable = true; yield return .25f;
        }
        int torn = 1;
        protected override void OnInterrupt() { hidden = ram = behind = false; sink = 0; if (mode == "fight") hittable = true; dive = inhaling = spread = beak = fold = ground = open = lean = reach = vy = 0; gust = null; storm = null; noStagger = false; torn = Mathf.Max(torn, 1); flapRate = 7; tx = cx; ty = cy; drift = true; }
        protected override IEnumerator Staggered()
        {
            stunned = true; drift = false; Sfx("bossHit", 1.3f); Sfx("screech", 1, .7f); Shake(7, .3f); g.SlowMo(.4f, .3f); fx.Bits(cx, cy, 18, Slate, 380); fx.Fluff(cx, cy, 10, Pale, 300); float y0 = cy, xa_ = cx, xb_ = Firm(cx); fold = .3f; yield return During(.4f, k => At(Lerp(xa_, xb_, k), Lerp(y0, groundY - Sit, k * k))); fold = 0; ground = 1; fx.Dust(cx, groundY, 12, look.dust, 260); Sfx("slam", .8f); yield return cfg.staggerTime; stunned = false; yield return Rise(); yield return .2f;
        }
        protected override void OnDeath() { OnInterrupt(); ringTo = wetTo = cloudTo = 0; whirlV = .4f; foreach (var q in scraps) if (q.st == 1) { q.t = 0; q.st = 2; q.vx = Rand(-60, 60); q.vy = 0; } timers.Clear(); foreach (var t in twists) t.t = Mathf.Max(t.t, t.tele + t.dur); foreach (var q in bolts) q.t = 99; open = ground = beak = 1; fallV = 0; g.cam.focus = new Vector2(cx, groundY - 90); g.cam.focusZoom = .82f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The wind lies down", "All the bunting in town hangs straight for the first time in years."); }

        // ================================================================= the puppet
        readonly Vector3[] tw = new Vector3[300], sp = new Vector3[46], bo = new Vector3[16]; float s_, f_, b_k, g_, o_, l_, r_, d_, bt, wk, vane, creak, hd; static readonly Dictionary<string, Material> bright = new Dictionary<string, Material>();
        static Material Bright(string n, Texture2D t) { if (bright.TryGetValue(n, out var m) && m && m.mainTexture == t) return m; return bright[n] = new Material(Art.Unlit) { mainTexture = t }; }
        LineRenderer Line(string art, float W, int order) { string n = "shot/galeharrow_" + art; var t = Art.Tex(n); t.wrapModeU = TextureWrapMode.Repeat; var l = Art.Thread(g.actors, W, order); l.widthMultiplier = W; l.sharedMaterial = Bright(n, t); l.textureScale = new Vector2(t.height / (float)t.width / W, 1); l.numCapVertices = 0; return l; }
        static Vector3 Turn(Vector3 v, float deg) => Quaternion.Euler(0, 0, deg) * v; void Put(string n, Vector3 at, float deg, float sx = 1, float sy = 1) { var t = rig[n]; if (!t) return; t.localPosition = at; t.localRotation = Quaternion.Euler(0, 0, deg); t.localScale = new Vector3(sx, sy, 1); }
        void Alpha(string n, float a) { var s = rig.Sprite(n); if (!s) return; s.enabled = a > .01f; s.color = Color.white.A(a); }

        /// Shoulder, wrist, fingers. `m` is 1 for the near wing, -1 for the far one, which is its mirror.
        void Wing(string a, string h_, string t, int m, float A, float H, float T, float sx, float sy)
        {
            var p = rig[a].localPosition; Put(a, p, A * m, sx, sy); var q = p + Turn(new Vector3(2.89f * m * sx, .234f * sy, 0), A * m); Put(h_, q, (A + H) * m, sx, sy); var e = q + Turn(new Vector3(2.2f * m * sx, -.05f * sy, 0), (A + H) * m); Put(t, e, (A + H + T) * m, sx, sy);
            if (m > 0) { Put("varm.glow", p, A, sx, sy); Put("vhand.glow", q, A + H, sx, sy); }
        }
        protected override void Draw(float dt)
        {
            Weather(dt); if (rig == null) return; void E(ref float v, float to, float rate) => v += (to - v) * U.Damp(rate, dt); bool asleep = mode == "dormant", dazed = stunned || mode == "dying" || open > .5f;
            E(ref s_, spread, 9); E(ref f_, fold, 16); E(ref b_k, mode == "dying" && y > groundY - Sit - h / 2 - 40 ? 0 : beak, beak > b_k ? 9 : 30); E(ref g_, ground, 11); E(ref o_, open, 8); E(ref l_, lean, 8); E(ref r_, reach, 24); d_ = Mathf.LerpAngle(d_, dive * 57.3f * .86f + (ground < .5f && dive == 0 ? Mathf.Clamp(Abs(vx) * .014f, 0, 12) : 0), U.Damp(ground > .5f ? 40 : 18, dt)); beat = Mathf.MoveTowards(beat, 0, dt * 3.2f); E(ref bt, beat, 26); E(ref wk, asleep ? 0 : mode == "intro" ? wake : 1, 14);
            bool see = !hidden; if (rig.root.gameObject.activeSelf != see) rig.root.gameObject.SetActive(see); shade.enabled = see; if (!see) return; var sg = rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); if (sg) sg.sortingOrder = behind ? Art.Back + 14 : Art.Actor; float fs = Sin(flap), quiet = Mathf.Clamp01(1 - g_ - f_) * (1 - s_ * .82f) * (1 - o_ * .5f), tr_ = tele > 0 && spread > .5f ? Sin(age * 46) * 1.6f : 0, sag = asleep ? 1 : 0; var root = rig.root; root.localPosition = new Vector3(0, h / 64 - fs * .13f * quiet + (asleep ? Sin(age * 1.4f) * .04f : 0) + (dazed ? 0 : bt * .3f) - sink / 32, 0); root.localRotation = Quaternion.Euler(0, 0, d_ + Sin(age * 1.3f) * 2.4f * (1 - g_) + l_ * 5 * (1 - g_) - s_ * 7 + bt * 9); 
            // wings: hanging in the air, thrown wide, swept back for the stoop, or spilled along the floor
            float A = 20 + 34 * fs, H = 4 + 20 * Sin(flap - .8f), T = 2 + 18 * Sin(flap - 1.5f); void Mix(float k, float a, float h_, float t) { A = Lerp(A, a, k); H = Lerp(H, h_, k); T = Lerp(T, t, k); } float br = Sin(age * 2.6f) * 3; Mix(o_ * .85f, -16 + br, -16, -14); Mix(s_, 50 + br + tr_, 8, 9); Mix(bt, -34, -20, -26); float Af = A, Hf = H, Tf = T, sy = 1 - .28f * o_; Mix(f_, 14, -10, -8); Af = Lerp(Af, 128, f_); Hf = Lerp(Hf, 14, f_); Tf = Lerp(Tf, 10, f_); float gx = g_ * (1 - s_);
            if (asleep) { A = 2; H = -2; T = 2; Af = -3; Hf = 5; Tf = 4; } else { A = Lerp(A, -12 + (dazed ? br : 0), gx); H = Lerp(H, 9, gx); T = Lerp(T, 5, gx); Af = Lerp(Af, -10 + (dazed ? -br : 0), gx); Hf = Lerp(Hf, 6, gx); Tf = Lerp(Tf, 6, gx); } float low = Lerp(-70, -4, Mathf.Clamp01(1.4f - (groundY - cy - Sit) / 70)); if (f_ < .3f && gx < .5f) { A = Mathf.Max(A, low); Af = Mathf.Max(Af, low); if (A + H < low * 1.4f) H = low * 1.4f - A; if (Af + Hf < low * 1.4f) Hf = low * 1.4f - Af; } sy *= Lerp(1, .62f, f_) * Lerp(1, .42f, gx); Wing("narm", "nhand", "ntip", 1, An(ref wa, A, dt), An(ref wh, H, dt), An(ref wt, T, dt), Lerp(1, .9f, Mathf.Max(f_, gx)), sy); Wing("farm", "fhand", "ftip", -1, An(ref va, Af, dt), An(ref vh, Hf, dt), An(ref vt, Tf, dt), Lerp(.94f, .78f, Mathf.Max(f_, gx)), sy);
            // tail and legs drag behind whatever the rest is doing
            float drag = Mathf.Clamp(vy * .02f, -14, 22) * (1 - g_); int i_ = 0; foreach (var n in new[] { "tail1", "tail2", "tail3" }) { var t = rig[n]; t.localRotation = Quaternion.Euler(0, 0, (i_ - 1) * (9 + s_ * 9) - 10 * (1 - g_) - drag * .5f + Sin(age * (4.4f + f_ * 9) - i_ * .9f) * (5 - f_ * 2) + g_ * 7); i_++; }
            float tuck = Mathf.Max(g_, Mathf.Clamp01(1.25f - (groundY - cy - Sit) / 90)), leg = Lerp(Lerp(8 + Sin(flap - 1) * 7 * quiet + s_ * -16, 92, Min(1, f_ * 1.7f)), 116, tuck); Put("legn", rig["legn"].localPosition + new Vector3(0, tuck * .32f, 0), leg); Put("legf", rig["legf"].localPosition + new Vector3(0, tuck * .32f, 0), Lerp(leg + 9, -84, tuck)); var hang = rig["legn"].localPosition + Turn(new Vector3(-.05f, -1.55f, 0), leg); Put("bunting", hang, (-14 - drag + Sin(age * 5) * 7) * (1 - tuck) + f_ * 14 * (1 - tuck) + tuck * 9);
            // the head goes where it looks, on a neck that can be paid out
            float aim = asleep || dazed ? 0 : Mathf.Clamp(Mathf.Atan2(bead.cy - cy + 30, Abs(bead.cx - cx) + 60) * 57.3f, -30, 40) * .4f, wantH = asleep ? 13 : dazed ? 20 + Sin(age * 5) * 7 : aim - b_k * 13 + l_ * 4 - s_ * 5; hd = Mathf.LerpAngle(hd, wantH, U.Damp(12, dt)); var neck = rig["neck"]; var np = neck.localPosition; Vector3 hb = new Vector3(-2.344f, .9375f, 0), hp_ = hb + new Vector3(-r_ * 1.55f - l_ * .35f, -r_ * .5f - l_ * .75f - g_ * .62f - (mode == "dying" ? -.12f : dazed ? .22f : 0) + Sin(age * 2.2f) * .05f + s_ * .16f, 0); if (asleep) hp_ = new Vector3(-2.3f, .22f + Sin(age * 1.4f - .4f) * .05f, 0); hs = hs == default ? hp_ : Vector3.Lerp(hs, hp_, U.Damp(26, dt)); hp_ = hs;
            var nv = hp_ - np; float na = Mathf.Atan2(-nv.y, -nv.x) * 57.3f; Put("neck", np, na, nv.magnitude / 1.42f, 1 - Mathf.Clamp01(r_) * .14f); Put("ruff", rig["ruff"].localPosition + nv * .08f, na * .5f + Sin(age * 6) * 1.2f, 1 + (tele > 0 ? .08f : 0), 1 + (tele > 0 ? .08f : 0));
            void Head(string n, float r = 0, float sx = 1, float sy_ = 1) { var t = rig[n]; if (!t) return; Put(n, hp_ + Turn(t.localPosition - hb, hd), hd + r, sx, sy_); } Head("head"); Head("crack"); Head("pole"); Head("jaw", Mathf.Max(0, b_k) * 29 + (asleep ? 0 : dazed ? 9 + Sin(age * 6) * 4 : 0)); for (int i = 0; i < 3; i++) Head("crest" + (i + 1), (new[] { -24f, -7, 12 })[i] * (1 + s_ * .5f - f_ * .6f) + Sin(age * (5 + f_ * 8) - i) * 4 + g_ * 6 - bt * 10); Head("eye.glow"); Head("eyeb.glow"); E(ref frown, asleep ? 1.6f : dazed ? -1 : tele > 0 ? 1 : .2f, 11); Head("brow", frown * 5 + (tele > 0 ? Sin(age * 42) * 1.2f : 0)); rig["brow"].localPosition += Turn(new Vector3(0, -.1f * frown, 0), hd); Head("daze.glow", age * 260);
            float lit = wk * (mode == "dying" ? Mathf.Clamp01(1.6f - dieT) : 1), fl = .88f + .12f * Mathf.PerlinNoise(age * 7, 3); bool spin = dazed && mode != "dying"; Alpha("daze.glow", spin ? 1 : 0); Alpha("eye.glow", spin || torn > 2 ? 0 : lit * fl * (tele > 0 ? 1 : .9f)); Alpha("eyeb.glow", spin || torn < 3 ? 0 : lit * (Mathf.PerlinNoise(age * 22, 1) > .4f ? 1 : .72f)); if (tele > 0) { rig["eye.glow"].localScale = rig["eyeb.glow"].localScale = Vector3.one * 1.14f; }
            Alpha("crack", torn > 1 ? 1 : 0); Alpha("seam", torn < 2 ? 1 : 0); Alpha("heart", torn > 1 ? 1 : 0); Alpha("swirl.glow", torn > 1 ? .75f + .25f * Sin(age * 5) : 0); rig["swirl.glow"].localRotation = Quaternion.Euler(0, 0, -age * (torn > 2 ? 300 : 170)); rig["swirl.glow"].localScale = Vector3.one * (1 + (inhaling > 0 ? .25f : 0)); float v_ = torn > 2 && !asleep ? (Mathf.PerlinNoise(age * 11, 7) > .42f ? 1 : .15f) * (tele > 0 || storm != null ? 1 : .8f) * lit : 0; Alpha("veins.glow", v_); Alpha("varm.glow", v_); Alpha("vhand.glow", torn > 2 && !asleep ? (Mathf.PerlinNoise(age * 11, 29) > .42f ? 1 : .15f) * lit : 0);
            // the vane: the way the wind will go, before it goes
            int wd = 0; if (gust != null) wd = gust.warned ? -gust.dir : gust.dir; else if (inhaling > 0 || lean > .5f) wd = -facing; else if (storm != null) wd = -storm.dir; creak += dt * (asleep ? .5f : dazed || storm != null ? 9 : 1.6f); float to = wd == 0 ? 35 + Sin(creak) * 60 : wd == facing ? 0 : 180; if (storm != null && wd != 0) to = creak * 57.3f; vane = Mathf.MoveTowards(vane, to, Mathf.Max(60, Abs(to - vane) * 9) * dt); float vs = Mathf.Cos(vane * Mathf.Deg2Rad); if (Abs(vs) < .12f) vs = vs < 0 ? -.12f : .12f; Head("vane", wd != 0 ? Sin(age * 38) * 2.5f : Sin(age * 3) * 2, vs);
            float air = Max(0, groundY - cy - Sit), sk = 1 / (1 + air / 180); shade.transform.position = U.W(cx, groundY - 1); shade.transform.localScale = new Vector3(9 * sk + 2, .8f * sk + .2f, 1); shade.color = new Color(.04f, .05f, .12f, .42f * sk);
        }
        float frown, wa, wh, wt, va = 0, vh, vt; Vector3 hs; float An(ref float v, float to, float dt) => v += (to - v) * U.Damp(22, dt);
        void Weather(float dt)
        {
            foreach (var s in streaks) { if (s.pic.enabled != s.on) s.pic.enabled = s.on; if (!s.on) continue; float k = s.t / s.life; s.pic.transform.position = U.W(s.x, s.y); s.pic.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-s.vy, s.vx) * 57.3f); s.pic.transform.localScale = new Vector3(s.k * (.7f + k * .7f), s.k, 1); s.pic.color = Color.white.A(Mathf.Clamp01(s.t * 9) * Mathf.Clamp01((1 - k) * 2.4f) * .85f * s.a); }
            foreach (var T in twists)
            {
                float k = Mathf.Clamp01(T.t / T.tele), on = T.t - T.tele, fade = on < T.dur ? 1 : Mathf.Clamp01(1 - (on - T.dur) / .5f), tall = on < 0 ? k * k * 90 : Lerp(90, groundY - arena.y, Mathf.Clamp01(on * 5)); int n = tw.Length; for (int side = 0; side < 2; side++) { for (int j = 0; j < n; j++) { float u = j / (n - 1f), ph = u * 17 * TAU * Lerp(.22f, 1, tall / (groundY - arena.y)) - age * 15 + (side > 0 ? 2.7f : 0), W = Lerp(15, 44, u * u * .6f + u * .4f) * (1 + .2f * Sin(ph * .31f + age * 5)) * (on < 0 ? .7f : 1) * (.4f + .6f * fade), Y = groundY - 4 - u * tall; tw[j] = U.W(T.x + Sin(u * 7 + age * 4) * 7 * u + Cos(ph) * W, Y + Sin(ph) * (4 + u * 5)); } var l = side > 0 ? T.shade : T.l; l.SetPositions(tw); l.startColor = l.endColor = side > 0 ? new Color(.5f, .6f, .76f, .9f * fade) : Color.white.A((on < 0 ? .75f : 1) * fade); }
            }
            foreach (var q in bolts) { if (q.t < q.tele || q.t > q.tele + .5f) { if (q.l) q.l.enabled = false; continue; } if (!q.l) { q.l = Line("bolt", 1.5f, Art.Actor + 9); q.l.positionCount = bo.Length; } q.l.enabled = true; float k = (q.t - q.tele) / .5f; if ((q.jag -= dt) <= 0) { q.jag = .05f; for (int j = 0; j < bo.Length; j++) { float u = j / (bo.Length - 1f); bo[j] = U.W(q.x + (j == 0 || j == bo.Length - 1 ? 0 : (j % 2 * 2 - 1) * Rand(5, 17)), Lerp(arena.y - 40, groundY, u)); } q.l.SetPositions(bo); } q.l.widthMultiplier = 1.5f * (1 - k * k); q.l.startColor = q.l.endColor = Color.white.A(1 - k * k); }
            for (int i = 0; i < 3; i++) { var l = arms[i]; bool on = storm != null; if (l.enabled != on) l.enabled = on; if (!on) continue; float k = Mathf.Clamp01(storm.t / storm.tele), out_ = Mathf.Clamp01((storm.tele + storm.dur - storm.t) / .5f); for (int j = 0; j < sp.Length; j++) { float u = j / (sp.Length - 1f), r = 60 + u * 720 * k, a = storm.a + i * TAU / 3 - u * 3.1f * storm.dir; sp[j] = U.W(cx + Cos(a) * r, cy + Sin(a) * r * .86f); } l.SetPositions(sp); l.startColor = Color.white.A(.75f * k * out_); l.endColor = Color.white.A(0); }
        }
    }
}
