using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Owl Without a Sound: night-felt feathers on steel quills, a bone heart for a face, her beak sewn shut. She flies
    /// silently, so everything she does is told by her eyes and by chalk; she can put the wood out like a lamp.
    [BossId("hush")]
    public class Hush : Boss
    {
        const string A_ = "boss/hush."; const float S_ = .8f;
        /// Wings: `arm` and `hand` are the angles of the two halves, tip down positive. `talon` 0 tucked, 1 out; `land` stands her on them.
        class Pose { public float arm = -8, hand = 6, flap = 1, rot, talon, land, beak, eye = 1, open, tilt, nod, puff, fold; public void Ease(Pose t, float k) { void E(ref float v, float to) => v += (to - v) * k; E(ref arm, t.arm); E(ref hand, t.hand); E(ref flap, t.flap); E(ref rot, t.rot); E(ref talon, t.talon); E(ref land, t.land); E(ref beak, t.beak); E(ref eye, t.eye); E(ref open, t.open); E(ref tilt, t.tilt); E(ref nod, t.nod); E(ref puff, t.puff); E(ref fold, t.fold); } }
        struct Path { public float x0, y0, cx, cy, x2, y2; public Vector2 At(float q) { float a = (1 - q) * (1 - q), b = 2 * (1 - q) * q, c = q * q; return new Vector2(a * x0 + b * cx + c * x2, a * y0 + b * cy + c * y2); } public int Dir => x2 > x0 ? 1 : -1; }
        class Ghost { public Path p; public float t; public Vector2 at; }
        class Curve { public LineRenderer l; public float t, life, w; }
        class Decoy { public Vector2 at; public float t; public int i, f; }
        readonly Pose p = new Pose(), q = new Pose(); readonly float lo, hi, ceil, top, hoverY, perchY; float alpha = 1, eyes, eyeFlash, dim, dimT, flapPh, downT, still; bool night; float dieY;
        readonly List<Ghost> ghosts = new List<Ghost>(); readonly List<Decoy> decoys = new List<Decoy>(); readonly List<Curve> curves = new List<Curve>(); readonly Material chalk; readonly List<GameObject> mine = new List<GameObject>();
        readonly SpriteRenderer dark, gaze; readonly SpriteRenderer[] dEyes = new SpriteRenderer[3], shades = new SpriteRenderer[2];
        readonly Dictionary<string, SpriteRenderer> by = new Dictionary<string, SpriteRenderer>(); readonly Transform[] arms = new Transform[2], hands = new Transform[2], legs = new Transform[2], ears = new Transform[2], lids = new Transform[2], pins = new Transform[2];

        public Hush(Game g, Marker m) : base(g, m, new BossCfg { id = "hush", music = "boss_hush", w = 140, h = 150, air = true, noPhysics = true, scale = S_, glints = 220, introTime = 1.7f, staged = true, meet = 5.4f, stagger = 52, staggerWindow = 2.4f, staggerTime = 1.5f, warn = new Color(.89f, .86f, 1) })
        {
            if (dead) return; float mid = arena.x + arena.w / 2; ceil = room.CeilingAbove(mid, GY - 80); lo = arena.x + 80; hi = arena.x + arena.w - 80; top = Max(ceil + 90, arena.y + 90); hoverY = GY - 250;
            var spots = new List<float>(); perchY = GY; for (float X = cx - 320; X < cx + 320; X += 16) if (room.OnewayLanding(X - 4, 8, GY - 230, GY - 70) is float f) { spots.Add(X); perchY = f; } float at = cx; if (spots.Count > 0) at = (spots[0] + spots[spots.Count - 1]) / 2;   // asleep on the nearest low branch
            Put_(at, perchY - h / 2); trigger = new Box(at - 270, arena.y, 540, arena.h); var tex = Art.Tex(A_ + "chalk"); tex.wrapMode = TextureWrapMode.Repeat; chalk = new Material(Art.Unlit) { mainTexture = tex };
            SpriteRenderer Own(string n, int order) { var r = Art.Put(g.actors, A_ + n, order, default, 1, 0, false); r.enabled = false; mine.Add(r.gameObject); return r; }
            dark = Own("dark", 36); gaze = Own("eyes", 38); for (int i = 0; i < 3; i++) dEyes[i] = Own("eyes", 38); for (int i = 0; i < 2; i++) shades[i] = Own("shade", 48);
            Asleep(); p.Ease(q, 1); Wood_(); if (rig == null) return;
            foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) { string n = r.name.Substring(A_.Length); by.TryAdd(n, r); int s = r.transform.localPosition.x < -.24f ? 0 : 1; var t = r.transform; if (n == "arm") arms[s] = t; if (n == "hand") hands[s] = t; if (n == "leg") legs[s] = t; if (n == "ear") ears[s] = t; if (n == "lash") lids[s] = t; if (n == "eye") pins[s] = t; }
        }
        public override void Gone() { foreach (var o in mine) if (o) Kit.Kill(o); Wipe(); if (chalk) Kit.Kill(chalk); WoodGone(); } void Wipe() { foreach (var c in curves) if (c.l) Kit.Kill(c.l.gameObject); curves.Clear(); }

        float GY => groundY; void Put_(float X, float Y) { x = X - w / 2; y = Y - h / 2; } Vector2 At(float X, float Y) => new Vector2(Clamp(X, lo, hi) - w / 2, Clamp(Y, top, GY - 62) - h / 2);
        IEnumerator Go(float X, float Y, float time, string ease = "inout") { var a = At(X, Y); return GlideTo(a.x, a.y, time, ease); }
        Vector2 HeadW => new Vector2(cx + facing * 7, cy - 48); Color Down => new Color(.33f, .29f, .5f);
        bool Seen => alpha > .5f && depth < .3f && !hush_ && mode == "fight";
        public override IEnumerable<Box> HurtBoxes() { if (Seen) yield return new Box(cx - 54, cy - 104, 108, 166); }
        /// Her body and claws; the wings are soft, and folded or winded she is harmless.
        public override IEnumerable<Box> HitBoxes() { if (Seen && !stunned && p.open < .5f) yield return new Box(cx - 38, cy - 48, 76, 114); foreach (var gh in ghosts) if (gh.t > 0 && gh.t < .8f) yield return new Box(gh.at.x - 40, gh.at.y - 46, 80, 112); foreach (var z in hits) yield return z; }

        // ================================================================= wings
        void Hover() { q.arm = -8; q.hand = 6; q.flap = 1; q.fold = 0; } void Fold() { q.arm = 46; q.hand = 72; q.flap = 0; q.fold = 1; } void Raise() { q.fold = 0; q.arm = -52; q.hand = -40; q.flap = .12f; } void Cloak() { q.arm = 38; q.hand = 128; q.flap = 0; } void Beat() { q.arm = 34; q.hand = 26; q.flap = 0; } void Dive() { q.arm = -58; q.hand = 14; q.flap = 0; } void Splay() { q.arm = 26; q.hand = 44; q.flap = .06f; }
        void Asleep() { Fold(); q.eye = 0; q.nod = 1; q.land = 1; q.talon = .8f; q.puff = 1; }
        void Rest() { Hover(); q.rot = q.talon = q.land = q.beak = q.open = q.tilt = q.nod = q.puff = 0; q.eye = 1; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; WoodStep(dt); p.Ease(q, U.Damp(13, dt)); flapPh += dt * (4.6f + phase * .5f) * (mode == "dying" ? .5f : 1); eyeFlash = Max(0, eyeFlash - dt);
            if (dimT > 0) dimT -= dt; float want = mode is "dying" or "dormant" ? 0 : night ? (listening ? .5f : Lerp(.42f, .9f, Mathf.Clamp01((cryT - .5f) / 2))) : dimT > 0 ? 1 : 0; dim += (want - dim) * Min(1, dt * (want > dim ? 2.5f : 1.2f)); hittable = harmful = Seen || mode == "fight" && !hush_ && ghosts.Count > 0;
            if ((downT -= dt) <= 0 && alpha > .4f && mode != "dormant") { downT = Rand(.5f, 1.1f); Shed(1, 40); }
            if (mode == "dying") { if (dieT < .1f) dieY = y; if (dieT > .7f) { Fold(); q.eye = q.beak = q.rot = 0; q.nod = q.land = q.puff = 1; q.talon = .8f; float k = Mathf.Clamp01((dieT - .7f) / 1.1f); y = Lerp(dieY, GY - h, k * k * (3 - 2 * k)); } if (Rnd() < dt * 9) Shed(1, 90); }
        }
        void Shed(int n, float R) { while (n-- > 0) g.Add(new Plume(g, cx + Rand(-R, R), cy + Rand(-R, R) * .6f)); }
        protected override void OnInterrupt() { g.cam.focus = null; alpha = 1; eyes = 1; ghosts.Clear(); decoys.Clear(); Wipe(); tele = 0; noStagger = false; hush_ = listening = false; depthTo = depth = 0; drainTo = 0; drainRate = 5; Rest(); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(Rouse(n)); Chain(n >= 3 ? "round" : "listen"); }
        protected override void OnDeath() { OnInterrupt(); dimT = 0; night = false; depth = 0; Raise(); q.beak = 1; q.talon = .5f; dieY = y; g.cam.focus = new Vector2(cx, Min(cy + 60, GY - 150)); g.cam.focusZoom = .85f; }
        protected override void OnFinish() { g.cam.focus = null; foreach (var q in trees) if (q.r.enabled) { fx.Scrap(q.r, 0); q.r.enabled = false; q.t = -1; } if (grey) grey.weight = drain = drainTo = 0; wake = false; foreach (var f in flies) f.on = .9f; Shed(16, 110); g.hud.Banner("The quiet lifts", "Somewhere in the roost, a cricket tries one note."); }
        protected override IEnumerator Staggered()
        {
            stunned = true; alpha = 1; Sfx("bossHit"); Shake(6); g.SlowMo(.3f, .3f); Splay(); q.beak = .6f; q.open = 1; q.rot = 14; q.eye = .25f; q.land = .6f; q.talon = .6f; Shed(8, 80); fx.Fluff(cx, cy, 18, Down, 320); float y0 = y, y1 = GY - h; for (float t = 0; t < .4f; t += 1 / 60f) { y = y0 + (y1 - y0) * (t / .4f) * (t / .4f); yield return null; }
            y = y1; Shake(5); fx.Dust(cx, GY, 14, look.dust, 220); Squash(1.15f, .85f); q.rot = 5; yield return cfg.staggerTime; stunned = false; Rest(); yield return Go(cx, hoverY, .5f); yield return .15f;
        }
        protected override void Think(float dt)
        {
            for (int i = ghosts.Count - 1; i >= 0; i--) { var o = ghosts[i]; o.t += dt * speedMul; if (o.t >= .8f) { ghosts.RemoveAt(i); continue; } o.at = o.p.At(Mathf.Clamp01(o.t / .8f)); } foreach (var e in decoys) e.t += dt; if (night && cryT > 2.7f && alpha > .5f) { cryT = 0; var hd = HeadW; g.snd.Play("phase", .3f, 1.5f, 0); fx.Ring(hd.x, hd.y + 14, 14, 820, .8f, cfg.warn.A(.5f)); fx.Ring(hd.x, hd.y + 14, 8, 620, .9f, cfg.warn.A(.35f)); eyeFlash = .3f; } for (int i = curves.Count - 1; i >= 0; i--) { var c = curves[i]; if ((c.t += dt) > c.life + .04f) { Kit.Kill(c.l.gameObject); curves.RemoveAt(i); } }
        }

        // ================================================================= what the silence is made of
        class Fly_ { public SpriteRenderer r; public float x, y, ph, on = 1; } class Nut { public SpriteRenderer r; public float x, y, vy, t; public bool down; } class Tree { public SpriteRenderer r; public float foot, t = -1, a; public int dir, tx; public bool lies; }
        readonly List<Fly_> flies = new List<Fly_>(); readonly List<Nut> nuts = new List<Nut>(); readonly List<Tree> trees = new List<Tree>(); UnityEngine.Rendering.Volume grey; UnityEngine.Rendering.VolumeProfile greyP; float drain, drainTo, drainRate = 2, depth, depthTo, chirp = 2, blinkT = 5, cryT = 9, noiseT = 9, ringT, introFeather; Vector2 noiseAt; bool wake, listening, fell2, fell3;
        void Wood_()
        {
            greyP = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); var ca = greyP.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(false); ca.saturation.overrideState = true; ca.saturation.value = -100; ca.postExposure.overrideState = true; ca.postExposure.value = -.25f; var go = Kit.Node("hush grey", g.actors).gameObject; mine.Add(go); grey = go.AddComponent<UnityEngine.Rendering.Volume>(); grey.isGlobal = true; grey.priority = 20; grey.profile = greyP; grey.weight = 0;
            for (int i = 0; i < 9; i++) { var r = Art.Put(g.actors, "fx/soft", Art.Actor - 2, default, .4f, 0, false); mine.Add(r.gameObject); flies.Add(new Fly_ { r = r, x = Lerp(lo, hi, (i + .5f) / 9) + Rand(-60, 60), y = GY - Rand(70, 260), ph = Rnd() * 6 }); }
            foreach (var (tx, dir) in new[] { (33, 1), (23, -1) }) { var r = Art.Put(g.actors, A_ + "log", -30, default); r.enabled = false; mine.Add(r.gameObject); trees.Add(new Tree { r = r, foot = tx * 32, tx = dir > 0 ? tx : tx - 9, dir = dir }); }
        }
        void WoodStep(float dt)
        {
            if (!grey) return; drain = Mathf.MoveTowards(drain, drainTo, dt * drainRate); grey.weight = drain; depth = Mathf.MoveTowards(depth, depthTo, dt * 2.6f); cryT += dt; noiseT += dt;
            foreach (var f in flies) { f.on = Mathf.MoveTowards(f.on, wake || mode == "dying" ? 0 : 1, 0); float a = f.on * (.45f + .3f * Sin(age * 1.9f + f.ph)); f.r.enabled = f.on > .01f; f.r.transform.position = U.W(f.x + (wake ? 0 : Sin(age * .5f + f.ph) * 34), f.y + (wake ? 0 : Cos(age * .8f + f.ph) * 18)); f.r.color = new Color(1, .86f, .5f, Mathf.Clamp01(a)); }
            for (int i = nuts.Count - 1; i >= 0; i--) { var n = nuts[i]; n.t += dt; if (!n.down) { n.vy += 1500 * dt; n.y += n.vy * dt; if (n.y >= GY) { n.y = GY; n.down = true; Sfx("clink", .9f, .7f); fx.Ring(n.x, GY - 8, 6, 130, .5f, cfg.warn); fx.Ring(n.x, GY - 8, 3, 70, .4f, Palette.Candle); } } n.r.transform.position = U.W(n.x, n.y); n.r.transform.localRotation = Quaternion.Euler(0, 0, n.down ? 80 : n.t * 260); if (n.t > 3.5f || mode != "fight") { Kit.Kill(n.r.gameObject); nuts.RemoveAt(i); } }
            foreach (var q in trees) if (q.t >= 0)
            {
                float was = q.t; q.t += dt; const float up = 1.25f, go = .75f; float k = Mathf.Clamp01((q.t - up) / go), a = 90 * (1 - k * k * k) + (q.t < up ? Sin(q.t * 34) * 1.2f * q.t : 0); if (q.t > up + go) a = Mathf.Max(0, Sin((q.t - up - go) * 12) * 2.4f * Mathf.Exp(-(q.t - up - go) * 5));
                q.r.enabled = true; q.r.transform.position = U.W(q.foot - q.dir * 6, GY + 4); q.r.transform.localScale = new Vector3(q.dir, 1, 1); q.r.transform.localRotation = Quaternion.Euler(0, 0, a * q.dir); q.r.sortingOrder = k > .2f ? -5 : -30; q.r.color = Color.Lerp(new Color(.5f, .4f, .62f, 0), Color.white, Mathf.Clamp01(q.t * 2.4f)).A(Mathf.Clamp01(q.t * 2.4f));
                if (was < up + go && q.t >= up + go && !q.lies) { q.lies = true; Carve(q.tx, (int)(GY / 32) - 3, 9, 1, '='); if (mode == "fight") Zone(q.tx * 32, GY - 92, 288, 90, .08f); Sfx("slam", 1.2f, .8f); Sfx("rockBreak", .7f, .8f); Shake(11, .5f); g.cam.Kick(0, 7); for (int i = 0; i < 9; i++) fx.Dust(q.tx * 32 + 16 + i * 32, GY, 5, look.dust, 280); Shed(6, 120); }
            }
            // who makes a sound: a ring on the ground wherever Bead runs, lands or swings
            if (listening && mode == "fight") { ringT -= dt; bool loud = Abs(bead.m.vx) > 55 || !bead.m.grounded || bead.AttackBox() != null; if (loud) { noiseT = 0; noiseAt = new Vector2(bead.cx, bead.cy); if (ringT <= 0) { ringT = .13f; fx.Ring(bead.cx, bead.cy + 8, 8, 96, .5f, new Color(1, .9f, .6f)); } } }
        }
        void WoodGone() { foreach (var n in nuts) if (n.r) Kit.Kill(n.r.gameObject); nuts.Clear(); if (greyP) Kit.Kill(greyP); }
        void Fell(int i) { var q = trees[i]; if (q.t >= 0) return; q.t = 0; Warn(q.tx * 32, GY - 92, 288, 92, 2 * speedMul); Sfx("hang", 1, .6f); }

        /// Asleep, and not to be seen: crickets and fireflies all over the wood, except where the bare branch is. They stop when Bead comes near.
        protected override void Idle(float dt)
        {
            alpha = 0; depth = depthTo = 0; float d = Abs(bead.cx - cx); foreach (var f in flies) f.on = Mathf.MoveTowards(f.on, Abs(f.x - cx) < 210 || d < 520 && Abs(f.x - bead.cx) < 130 ? 0 : 1, dt * 1.6f); if ((chirp -= dt) <= 0) { chirp = Rand(.5f, 1.3f); if (d > 480 && d < 1500) { g.snd.Play("tick", .16f, 2.1f, 0); g.After(.09f, () => g.snd.Play("tick", .12f, 2.2f, 0)); } }
            if ((blinkT -= dt) <= 0) { blinkT = Rand(4, 7); if (d < 900) Shed(1, 20); } eyes = blinkT > .5f && blinkT < .8f ? 1 : 0;
        }
        protected override void OnStart() { wake = true; alpha = 0; eyes = 0; foreach (var f in flies) f.on = f.on > .1f ? 1 : 0; drainTo = 1; drainRate = Met ? 5 : .75f; if (!Met) Mood("#c6c2dc", .5f, 1.4f); }
        /// First the lights and the colours go out, one after another. Then nothing at all for a second. Then two eyes, right over Bead.
        protected override void IntroUpdate(float dt, float t)
        {
            bool Now(float a) => t > a && t - dt <= a; float T = Met ? .75f : 4.1f; if (t < T) { g.cam.focus = new Vector2(bead.cx, GY - (t > (Met ? 0 : 2.9f) ? 190 : 130)); g.cam.focusZoom = Met ? .95f : t < 1.9f ? .95f : .82f; }
            if (!Met) for (int i = 0; i < flies.Count; i++) if (Now(.35f + i * .19f)) { int far = -1; for (int j = 0; j < flies.Count; j++) if (flies[j].on > 0 && (far < 0 || Abs(flies[j].x - bead.cx) > Abs(flies[far].x - bead.cx))) far = j; if (far >= 0) { var f = flies[far]; f.on = 0; g.snd.Play("tick", .35f, 1.5f - i * .09f, 0); fx.Ring(f.x, f.y, 14, 2, .25f, Palette.Candle); } }
            if (Met && t < dt * 1.5f) foreach (var f in flies) f.on = 0;
            if (!Met && Now(2.7f)) { var pl = new Plume(g, bead.cx + 26, GY - 215); g.Add(pl); }
            if (Now(Met ? .12f : 3.35f)) { facing = bead.m.facing > 0 ? -1 : 1; Put_(Clamp(bead.cx, lo, hi), Clamp(GY - 205, top, GY - 150)); Raise(); q.eye = p.eye = 1; q.land = p.land = 0; q.nod = p.nod = .8f; q.puff = 0; eyes = 1; eyeFlash = .7f; }
            if (Now(T)) { Reveal(); drainTo = 0; drainRate = 9; alpha = 1; eyes = 1; Mood("#b9a6f2", .8f, .15f); Beat(); q.beak = .7f; q.nod = 0; q.talon = 1; eyeFlash = .6f; Shake(9, .8f); g.cam.Punch(1.2f); g.cam.Kick(0, 6); Sfx("dash", .9f, .5f); Shed(18, 130); fx.Fluff(cx, cy, 34, Down, 480, 0, 6.28f, .45f, 1.4f); fx.Dust(bead.cx, GY, 16, look.dust, 340); for (int i = 0; i < 3; i++) fx.Ring(cx, cy - 30, 20 + i * 24, 360 + i * 80, .8f + i * .2f, cfg.warn.A(.6f)); for (int k = -2; k <= 2; k++) if (k != 0) g.Add(new Gust(g, cx + k * 90, GY - 60, 5, 1.6f, 0, k * 420, .5f)); }
            if (t > T + .25f) { Rest(); q.beak = t < T + .9f ? .5f : 0; float k = Mathf.Clamp01((t - T - .25f) / .9f); Put_(cx, Mathf.Lerp(cy, hoverY, k * .12f)); } if (Now(T + .5f)) { g.cam.focus = null; Wide(1.14f); }
        }

        // ================================================================= listen: she shuts her eyes. What makes a sound gets the claws
        IEnumerator Listen()
        {
            if (alpha < 1) yield return Fade(1, .2f); FacePlayer(); int side = bead.cx < (lo + hi) / 2 ? 1 : -1; yield return Go(bead.cx + side * 250, GY - 300, .55f); q.eye = 0; q.tilt = .9f; q.puff = .5f; drainTo = night ? .3f : .6f; drainRate = 3; listening = true; noiseT = 9; ringT = 0; Sfx("rustle", .5f, .7f);
            // she shows it once: an acorn falls, and she is on it
            float ax = Clamp(bead.cx + side * 330, lo + 20, hi - 20); if (Abs(ax - bead.cx) < 200) ax = bead.cx - side * 330; Acorn(ax); yield return .5f; q.tilt = -.9f; yield return Pounce(ax, .42f); Sfx("rockBreak", .5f, 1.3f); yield return .2f; int rounds = phase + 1;
            for (int i = 0; i < rounds; i++)
            {
                q.eye = 0; q.talon = q.land = 0; Hover(); q.tilt = i % 2 == 0 ? .9f : -.9f; yield return Go(Clamp(bead.cx + (i % 2 == 0 ? 1 : -1) * 170, lo, hi), GY - 290, .5f); noiseT = 9; float nx = Clamp(bead.cx + (bead.cx > (lo + hi) / 2 ? -1 : 1) * Rand(170, 240), lo, hi), W = phase >= 3 ? .8f : .95f; bool dropped = false;
                for (float t = 0; t < W; t += speedMul / 60f) { if (!dropped && t > W - .5f) { dropped = true; Acorn(nx); } yield return null; }
                bool heard = noiseT < .3f; float X = heard ? noiseAt.x : nx; q.tilt = 0; eyeFlash = .4f; yield return Pounce(X, .44f); if (heard) { yield return .12f; continue; }
                Splay(); q.land = 1; q.open = 1; q.eye = .4f; q.beak = .3f; fx.Dust(cx, GY, 8, look.dust, 160); yield return 1.15f; q.open = 0; Rest(); q.eye = 0;   // only an acorn, and her hooks are in the moss
            }
            listening = false; drainTo = 0; Rest(); yield return Go(cx, hoverY, .45f); yield return Drift(.9f);
        }
        void Acorn(float X) { var r = Art.Put(g.actors, A_ + "acorn", 37, default, 2.1f, 0, false); nuts.Add(new Nut { r = r, x = X, y = GY - 330, vy = 150 }); }
        IEnumerator Pounce(float X, float t)
        {
            X = Clamp(X, lo - 40, hi + 40); Warn(X - 58, GY - 110, 116, 110, t + .16f); Raise(); q.talon = .7f; q.nod = .6f; float x0 = x, y0 = y; for (float k = 0; k < t; k += speedMul / 60f) { float e = Soft(Mathf.Clamp01(k / t)); x = Lerp(x0, X - w / 2, e); y = Lerp(y0, GY - 300 - h / 2, e); yield return null; }
            Dive(); q.talon = 1; q.nod = 1; Sfx("dash", .5f, .7f); g.Add(new Gust(g, X, GY - 170, 3.4f, 3, 90, 0, .22f)); yield return GlideTo(X - w / 2, GY - h, .16f, "in"); Zone(X - 58, GY - 76, 116, 76, .1f); Sfx("slam", .9f); Shake(6); g.cam.Kick(0, 4); fx.Dust(X, GY, 13, look.dust, 290); Squash(1.14f, .84f); Splay(); q.arm = 4; q.land = 1;
        }

        // ================================================================= round: behind the trees, small and dark across the moon, and in again from the side
        IEnumerator Round()
        {
            if (alpha < 1) yield return Fade(1, .15f); int dir = bead.cx > cx ? 1 : -1, n = phase >= 3 ? 3 : 2; for (int k = 0; k < n; k++)
            {
                Rest(); Raise(); depthTo = 1; eyes = 0; float x0 = cx, y0 = cy, x1 = dir > 0 ? arena.x + arena.w - w / 2 - 2 : arena.x + w / 2 + 2, T = Max(.75f, Abs(x1 - x0) / 1150); facing = dir; Sfx("dash", .3f, .6f); for (float t = 0; t < T; t += speedMul / 60f) { float u = t / T; Loose(Lerp(x0, x1, u), Lerp(y0, GY - 330, Mathf.Min(1, u * 2)) - Sin(u * PI) * 40); q.rot = -dir * 10; Hover(); q.flap = 1.3f; alpha = 1 - Mathf.Clamp01((u - .8f) * 5); yield return null; }
                depth = depthTo = 0; bool dip = k % 2 == 1; int back = -dir; facing = back; float yy = GY - 168; Path P; float half = 520; float bx = Clamp(bead.cx, lo + 60, hi - 60);
                if (dip) { P = Dip(x1, GY - 300, bx - (x1 - bx), bx); } else P = new Path { x0 = x1, y0 = yy, cx = (lo + hi) / 2, cy = yy, x2 = dir > 0 ? arena.x + 60 : arena.x + arena.w - 60, y2 = yy };
                Loose(P.x0, P.y0); eyes = 1; alpha = 0; eyeFlash = .5f; Chalk(P, .62f, 122); Sfx("warn", .35f, dip ? .7f : .95f); yield return .5f; yield return Fade(1, .1f); q.talon = 1; Sfx("dash", .6f, .75f); g.cam.Kick(back * 5, 0); float D = (dip ? .85f : Abs(P.x2 - P.x0) / 1450); int laid = 0; q.rot = 0; Dive();
                for (float t = 0; t < D; t += speedMul / 60f) { float u = Min(1, t / D); var a = P.At(u); Loose(Clamp(a.x, arena.x + w / 2 + 2, arena.x + arena.w - w / 2 - 2), a.y); if (dip) q.rot = (.5f - u) * 62 ; else { q.arm = -20 + Sin(u * 20) * 6; q.hand = 4; if (u * 9 > laid && laid < 9) { laid++; if (Abs(a.x - bead.cx) > 40) Quill(a.x, a.y + 60, back * 60, 90, 620, .8f); } } if (Rnd() < .3f) fx.Fluff(cx, cy, 1, Down, 60, 0, 6.28f, .3f, .7f); yield return null; }
                q.rot = q.talon = 0; Hover(); dir = back; if (k < n - 1) yield return k == 1 ? .4f : .12f; _ = half;
            }
            yield return Go(Clamp(bead.cx - dir * 130, lo, hi), GY - 170, .5f, "out"); yield return Drift(1.15f);
        }
        void Loose(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        /// Out of breath: she lets herself down like a leaf, side to side, within reach.
        IEnumerator Drift(float time) { Splay(); q.flap = .25f; q.eye = .5f; q.open = 1; float x0 = cx, y0 = cy, y1 = Min(GY - 105, Max(cy, GY - 135)); int d = x0 > (lo + hi) / 2 ? -1 : 1; for (float t = 0; t < time; t += speedMul / 60f) { float u = t / time; q.rot = Sin(t * 4.2f) * 9 * -d; Loose(Clamp(x0 + d * (Sin(t * 4.2f) * 60 + u * 46), lo, hi), Lerp(y0, y1, Soft(Mathf.Clamp01(u * 1.6f)))); yield return null; } Rest(); }
        /// The change: one great beat of the wings, and a tree comes down for good.
        IEnumerator Rouse(int n)
        {
            noStagger = true; listening = false; drainTo = 0; hush_ = true; Rest(); int side = n == 2 ? -1 : 1; yield return Go((lo + hi) / 2 + side * 330, hoverY - 40, .5f); facing = -side; Raise(); q.puff = 1; tele = .8f; drainTo = 1; drainRate = 4; yield return .55f; drainTo = 0; drainRate = 8; Beat(); q.beak = 1; q.eye = 1; eyeFlash = .9f; Shake(8, .8f); g.cam.Punch(.9f); Sfx("dash", 1, .5f); var f = HeadW; Shed(18, 130); fx.Fluff(cx, cy, 30, Down, 420, 0, 6.28f, .45f, 1.4f); for (int i = 0; i < 3; i++) { fx.Ring(f.x, f.y + 14, 10 + i * 20, 330 + i * 60, .9f + i * .2f, cfg.warn.A(.6f)); g.Add(new Gust(g, cx - side * (150 + i * 150), GY - 90 - i * 40, 7, 1.8f, 0, -side * 900, .5f)); }
            if (n >= 3) { fx.Bits(f.x, f.y + 26, 18, new Color(.73f, .68f, .89f), 480, 1.57f, 2.6f); Sfx("clink", 1.2f); Sfx("howl", .7f, 1.25f); if (!fell2) { fell2 = true; Fell(0); } if (!fell3) { fell3 = true; Fell(1); } Mood("#7a68d8", .5f, .8f); night = true; cryT = 0; } else { Sfx("phase", 1); if (!fell2) { fell2 = true; Fell(0); } Mood("#a698f4", .74f, 1.2f); Wide(1.2f); }
            yield return .5f; Raise(); yield return .25f; Beat(); Shake(5); yield return 1.15f; Rest(); hush_ = noStagger = false; yield return .1f;
        }
        bool hush_; static float Soft(float k) => k * k * (3 - 2 * k);

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            bool P2 = phase >= 2, P3 = phase >= 3; float d = DistX();
            yield return new Attack("swoop", () => Swoop(P2 ? 2 : 1), 2.6f); yield return new Attack("snatch", Snatch, 2.4f); yield return new Attack("knives", Knives, d > 240 ? 2.4f : 1.4f); yield return new Attack("molt", Molt, 1.6f); yield return new Attack("hush", Screech, !P3 && dimT <= 0 ? P2 ? 1.4f : .9f : 0); yield return new Attack("round", Round, 2.4f); yield return new Attack("listen", Listen, P2 ? 2 : 1.5f); yield return new Attack("gale", Gale, 1.6f, () => P2); yield return new Attack("manyeyes", ManyEyes, 1.6f, () => P3);
        }
        IEnumerator Fade(float to, float time) { float a = alpha; for (float t = 0; t < time; t += 1 / 60f) { alpha = Lerp(a, to, t / time); yield return null; } alpha = to; }
        Path Dip(float x0, float y0, float x2, float bx) { x0 = Clamp(x0, lo, hi); x2 = Clamp(x2, lo, hi); return new Path { x0 = x0, y0 = y0, x2 = x2, y2 = y0, cx = 2 * bx - (x0 + x2) / 2, cy = 2 * (GY - 74) - y0 }; }
        /// One long chalk curve instead of a row of boxes; it covers exactly the band her body and claws sweep.
        void Chalk(Path P, float life, float W = 122) { var l = Art.Thread(g.actors, W / 32, 47); l.sharedMaterial = chalk; l.textureScale = new Vector2(1 / 7f, 1); l.numCapVertices = 0; l.numCornerVertices = 0; l.positionCount = 41; for (int i = 0; i <= 40; i++) { var a = P.At(i / 40f); l.SetPosition(i, U.W(a.x, a.y + 12)); } l.startColor = l.endColor = Color.clear; curves.Add(new Curve { l = l, life = life / speedMul, w = W / 32 }); }
        IEnumerator Fly(Path P, float T)
        {
            q.talon = 1; Sfx("dash", .35f, .7f); for (float t = 0; t < T; t += speedMul / 60f) { float k = Min(1, t / T); var a = P.At(k); Put_(a.x, a.y); q.rot = (.5f - k) * 62; if (k < .55f) Dive(); else { q.arm = -16; q.hand = -4; q.flap = .3f; } if (Abs(k - .5f) < .03f) fx.Dust(cx, GY, 3, look.dust, 200); if (Rnd() < .25f) fx.Fluff(cx, cy, 1, Down, 60, 0, 6.28f, .3f, .7f); yield return null; } q.rot = q.talon = 0; Hover();
        }

        IEnumerator Swoop(int passes)
        {   // she goes out like a candle; two eyes open at the end of a long chalk curve
            Raise(); yield return Fade(0, .35f); eyes = 0; int side = Rnd() < .5f ? -1 : 1; float yT = Clamp(GY - 330, top, GY - 200);
            for (int k = 0; k < passes; k++)
            {
                float bx = Clamp(bead.cx, lo + 60, hi - 60); if (phase >= 3 && k == 0 && Rnd() < .6f) { var a = At(bx - side * 420, yT); x = a.x; y = a.y; facing = side; eyes = 1; eyeFlash = .3f; yield return .45f; eyes = 0; yield return .2f; side = -side; }   // a feint: they open, blink, and open on the other side
                var P = Dip(bx + side * 430, yT, bx - side * 430, bx); Put_(P.x0, yT); facing = -side; eyes = 1; eyeFlash = .5f; Raise(); q.rot = 20; float life = k == 0 ? .75f : .55f; Chalk(P, life); Sfx("warn", .3f, .8f); yield return life - .15f; yield return Fade(1, .15f); yield return Fly(P, .95f - phase * .06f); side = -side; if (k < passes - 1) { yield return Fade(0, .18f); eyes = 0; yield return .12f; }
            }
            yield return Go(cx - facing * 60, hoverY, .45f, "out"); yield return Drift(.95f);   // a breath on the air, wings hanging
        }

        IEnumerator Snatch()
        {   // straight down, claws first
            int n = phase; for (int i = 0; i < n; i++)
            {
                Rest(); eyes = 1; if (alpha < 1) yield return Fade(1, .2f); yield return Go(bead.cx, Clamp(GY - 320, top, GY - 220), i > 0 ? .32f : .5f, "out"); q.talon = .6f; q.nod = .5f; eyeFlash = .4f; FacePlayer(); Raise(); q.flap = .5f; float track = i > 0 ? .42f : .7f; var c = Warn(cx - 55, cy + 40, 110, GY - cy - 40, track + .28f); Sfx("warn", .4f, .8f);
                for (float t = 0; t < track; t += speedMul / 60f) { float sp = 420 * speedMul / 60; x = Clamp(x + Clamp(bead.cx - cx, -sp, sp), lo - w / 2, hi - w / 2); c.box.x = cx - 55; yield return null; }
                Dive(); q.talon = 1; q.nod = 1; tele = .28f; yield return .28f; Sfx("dash", .5f, .7f); g.Add(new Gust(g, cx, GY - 190, 3.6f, 3.2f, 90, 0, .22f)); yield return GlideTo(x, GY - h, .2f, "in"); Zone(cx - 58, GY - 76, 116, 76, .12f); Sfx("slam"); Shake(7); g.cam.Kick(0, 5); fx.Dust(cx, GY, 16, look.dust, 300); fx.Bits(cx, GY - 6, 12, look.dust, 420); Shed(3, 60); Squash(1.14f, .84f); Splay(); q.arm = 4; q.land = 1; if (i < n - 1) { yield return .25f; continue; }
                q.open = 1; Splay(); q.eye = .5f; q.beak = .25f; yield return .95f;   // the hooks are caught in the moss
            }
            Rest(); yield return Go(cx, hoverY, .5f); yield return .15f;
        }

        IEnumerator Knives()
        {   // she wraps herself up like a parcel and flings it open
            int side = bead.cx < (lo + hi) / 2 ? 1 : -1; Hover(); if (alpha < 1) yield return Fade(1, .2f); yield return Go(bead.cx + side * 380, GY - 230, .55f); FacePlayer(); int n = phase >= 3 ? 6 : 5; const float gap = .16f;
            for (int k = 0; k < phase; k++)
            {
                Cloak(); q.nod = .6f; q.puff = 1; eyeFlash = .3f; Sfx("rustle", .7f); var o = new Vector2(cx, cy - 20); float a0 = Atan2(bead.cy - o.y, bead.cx - o.x) + k % 2 * gap / 2, life = k == 0 ? .62f : .44f; tele = life; for (int i = 0; i < n; i++) { float a = a0 + (i - (n - 1) / 2f) * gap; WarnLine(o.x + Cos(a) * 50, o.y + Sin(a) * 50, o.x + Cos(a) * 580, o.y + Sin(a) * 580, 22, life); } yield return life;
                q.arm = -24; q.hand = -30; q.flap = 0; q.nod = q.puff = 0; Squash(1.12f, .92f); Sfx("throw", .8f); for (int i = 0; i < n; i++) { float a = a0 + (i - (n - 1) / 2f) * gap; Quill(o.x + Cos(a) * 50, o.y + Sin(a) * 50, Cos(a) * 640, Sin(a) * 640, 0, 1.3f); } yield return .24f;
            }
            yield return Drift(.95f);
        }
        Shot Quill(float X, float Y, float VX, float VY, float grav, float stay, bool exact = false) => Fire(X, Y, VX, VY, new Opt { art = A_ + "quill", r = 16, color = "#ddd0ff", life = 3, gravity = grav, stick = stay > 0, stickLife = stay, noScale = exact, onStick = s => { fx.Dust(s.cx, s.cy, 2, look.dust, 90); s.harmful = false; } });

        IEnumerator Molt()
        {   // up in the rafters she shakes, and the quills come down in rows
            Hover(); if (alpha < 1) yield return Fade(1, .2f); yield return Go(bead.cx, GY - 290, .6f); FacePlayer(); q.puff = 1; q.nod = .7f; q.arm = 8; q.hand = 16; q.flap = .25f; still = .7f; eyeFlash = .3f; tele = .75f; bool sweep = phase >= 2; float px0 = bead.cx, gap = Clamp(px0 + Rand(-150, 150), lo, hi); var xs = new List<float>(); for (float X = px0 - 560; X < px0 + 560; X += 72) if (X > arena.x + 16 && X < arena.x + arena.w - 16 && Abs(X - gap) >= 62) xs.Add(X); if (px0 >= cx) xs.Reverse();
            var tops = new List<float>(); for (int i = 0; i < xs.Count; i++) { float c = room.CeilingAbove(xs[i], GY - 60); tops.Add(c); Warn(xs[i] - 16, c, 32, GY - c, .75f + (sweep ? i * .05f : 0)); } Sfx("rustle", 1); yield return .75f; still = 0; Raise(); q.puff = 0; Sfx("throw", .6f, .8f); Shake(3); Shed(5, 110);
            for (int i = 0; i < xs.Count; i++) { Quill(xs[i], tops[i] + 16, 0, 560, 300, 1.1f); if (sweep) yield return .05f; } yield return .15f; Rest(); yield return Go(bead.cx + (bead.cx > cx ? -120 : 120), GY - 170, .5f); yield return Drift(.95f);
        }

        IEnumerator Screech()
        {   // the stitches strain; no sound comes out; the wood goes dark
            FacePlayer(); if (alpha < 1) yield return Fade(1, .2f); Raise(); q.beak = .85f; q.nod = -.6f; tele = .7f; eyeFlash = .7f; still = 1; yield return .7f; still = 0; q.arm = 2; q.hand = -8; q.nod = .4f; var f = HeadW; for (int i = 0; i < 3; i++) fx.Ring(f.x, f.y + 14, 10 + i * 20, 360 + i * 70, .9f + i * .2f, cfg.warn.A(.5f)); dimT = 6 + phase * .5f; yield return .6f; Rest(); yield return .3f; Chain(Rnd() < .6f ? "swoop" : "snatch");
        }

        IEnumerator Gale()
        {   // three great wingbeats, each with one gap to stand, jump or hang in
            int side = bead.cx < (lo + hi) / 2 ? 1 : -1, dir = -side; Hover(); if (alpha < 1) yield return Fade(1, .2f); yield return Go(Clamp(bead.cx + side * 360, lo + 40, hi - 40), GY - 150, .6f); facing = dir; tele = .6f; eyeFlash = .4f; Raise(); yield return .4f; var lanes = new[] { GY - 18, GY - 84, GY - 150 }; int prev = -1;
            for (int beat = 0; beat < 3; beat++)
            {
                int hole = (int)(Rnd() * 2.999f); if (hole == prev) hole = (hole + 1 + (int)(Rnd() * 1.999f)) % 3; prev = hole; float x0 = cx + dir * 50, x1 = dir > 0 ? arena.x + arena.w : arena.x; Raise(); q.rot = -10; q.puff = 1; for (int i = 0; i < 3; i++) if (i != hole) WarnLine(x0, lanes[i], x1, lanes[i], 26, .5f); Sfx("charge", .4f); yield return .5f;
                Beat(); q.rot = 14; q.puff = 0; Sfx("dash", .7f, .6f); Shake(4); g.cam.Kick(dir * 5, 0); for (int i = 0; i < 3; i++) if (i != hole) for (int k = 0; k < 3; k++) Quill(x0 - dir * k * 46, lanes[i], dir * 700, 0, 0, 0, true); for (int k = 0; k < 3; k++) g.Add(new Gust(g, cx + dir * (150 + k * 130), GY - 90 + Rand(-30, 30), 6, 1.6f, 0, dir * 800, .4f)); fx.Dust(cx + dir * 80, GY, 10, look.dust, 340, dir > 0 ? -.3f : -2.84f, .6f);
                for (float t = 0; t < .35f; t += speedMul / 60f) { if (!g.stats["noKnock"] && !bead.dead) room.MoveX(ref bead.m.b, dir * 230 / 60f); yield return null; } yield return .12f;
            }
            Rest(); yield return Drift(1.05f); yield return Go(bead.cx - dir * 200, hoverY, .45f);
        }

        IEnumerator ManyEyes()
        {   // three pairs of eyes, three curves. The third is her
            Raise(); yield return Fade(0, .3f); eyes = 0; float bx = Clamp(bead.cx, lo + 60, hi - 60), yT = Clamp(GY - 330, top, GY - 200); var orders = new[] { new[] { -1, 1, 0 }, new[] { 1, -1, 0 }, new[] { 0, -1, 1 }, new[] { 0, 1, -1 } }; var from = orders[(int)(Rnd() * 3.999f)]; var P = new Path[3]; for (int i = 0; i < 3; i++) { int s = from[i]; float X = s == 0 ? bx + (Rnd() < .5f ? -170 : 170) : bx + s * 430; P[i] = Dip(X, s == 0 ? top : yT, 2 * bx - X, bx); }
            const float GAP = .55f, FIRST = 1; for (int i = 0; i < 3; i++) { decoys.Add(new Decoy { at = new Vector2(P[i].x0, P[i].y0), i = i, f = P[i].Dir }); Chalk(P[i], FIRST + i * GAP - i * .3f); Sfx("warn", .35f, .8f + i * .1f); yield return .3f; } yield return FIRST - .9f; for (int i = 0; i < 2; i++) ghosts.Add(new Ghost { p = P[i], t = -i * GAP, at = P[i].At(0) }); Sfx("dash", .35f, .7f); decoys.RemoveAll(e => e.i == 0); yield return GAP; Sfx("dash", .35f, .75f); decoys.RemoveAll(e => e.i == 1); yield return GAP - .12f; decoys.Clear();
            Put_(P[2].x0, P[2].y0); facing = P[2].Dir; eyes = 1; eyeFlash = .5f; q.rot = 24; yield return Fade(1, .12f); yield return Fly(P[2], .85f); q.land = .6f; q.talon = 1; Splay(); q.arm = -20; yield return GlideTo(x, GY - h, .35f, "in"); Shake(6); Sfx("slam", .8f); fx.Dust(cx, GY, 14, look.dust, 240); Shed(6, 90); Splay(); q.land = 1; q.open = 1; q.eye = .3f; q.beak = .4f; q.nod = .5f; yield return 1.3f; Rest(); yield return Go(cx, hoverY, .5f);   // spent, wings in the moss
        }

        // ================================================================= the puppet
        static Vector3 Rot(Vector3 v, float deg) => Quaternion.Euler(0, 0, deg) * v;
        protected override void Draw(float dt)
        {
            if (rig == null) return; float fl = Sin(flapPh) * 24 * p.flap, fl2 = Sin(flapPh - .9f) * 26 * p.flap, trem = (tele > 0 ? .02f : 0) + still * .035f, bob = -Cos(flapPh - .4f) * .13f * p.flap, breathe = Sin(age * (mode == "dormant" ? 1.4f : 2.6f)) * .012f;
            var c = new Vector3(0, 2.35f * S_, 0); rig.root.localRotation = Quaternion.Euler(0, 0, p.rot); rig.root.localPosition = new Vector3(U.Rand(-trem, trem), .62f + bob + U.Rand(-trem, trem), 0) + c - Rot(c, p.rot); float far = 1 - .52f * Soft(depth); if (depth > .01f) rig.root.localPosition += new Vector3(0, 1.2f * (1 - far), 0); rig.root.localScale = new Vector3(S_ * far * (1 + p.puff * .04f + breathe), S_ * far * (1 + breathe - (stunned ? .03f : 0)), 1); rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = depth > .45f ? -75 : Art.Actor;
            for (int s = 0; s < 2; s++)
            {   // 0 is the left wing as drawn, 1 its mirror
                float m = s == 0 ? 1 : -1, a = p.arm + fl + Sin(age * 1.7f + s) * 1.2f, b = p.hand + fl2 + Sin(age * 1.7f + s - .6f) * 2; var sh = arms[s].localPosition; arms[s].localRotation = Quaternion.Euler(0, 0, a * m); arms[s].localScale = new Vector3(m * (1 - .48f * p.fold), 1 - .1f * p.fold, 1); hands[s].localScale = new Vector3(m, 1, 1) * (1 - .2f * p.fold); hands[s].localPosition = sh + Rot(new Vector3(-2.53f * m * (1 - .48f * p.fold), .29f, 0), a * m); hands[s].localRotation = Quaternion.Euler(0, 0, b * m);
                float tuck = 1 - Mathf.Clamp01(p.talon * 1.3f); legs[s].localPosition += new Vector3(p.talon * (1 - p.land) * -.16f, tuck * .5f + p.land * .3f, 0); legs[s].localRotation = Quaternion.Euler(0, 0, (p.talon * -26 + tuck * 24) * (1 - p.land) + Sin(age * 2 + s) * 2 * (1 - p.land));
            }
            Bone("tail").localRotation = Quaternion.Euler(0, 0, 10 - p.rot * .5f + Sin(flapPh - 1.4f) * 7 * p.flap - p.land * 8); Bone("body").localScale = new Vector3(1 + p.puff * .06f, 1 + p.puff * .03f, 1);
            // the head turns on its own, the way an owl's does
            var pv = new Vector3(-.15f, 4.05f, 0); float ht = -p.tilt * 34 - p.rot * .6f + Sin(age * 1.1f) * 2.5f, mx = rig.look.x * .08f, my = rig.look.y * .07f - p.nod * .24f, eye = Mathf.Clamp01(p.eye) * (mode == "fight" && !stunned && age % 4.3f < .11f ? .1f : 1); var off = new Vector3(-p.nod * .06f, -p.nod * .3f, 0); void Head(Transform t, float par) { t.localPosition = pv + off + Rot(t.localPosition - pv + new Vector3(mx, my, 0) * par, ht); t.localRotation = Quaternion.Euler(0, 0, ht) * t.localRotation; }
            float gape = p.beak, sewn = phase >= 3 ? 0 : 1; for (int s = 0; s < 2; s++) { float m = s == 0 ? 1 : -1; ears[s].localRotation = Quaternion.Euler(0, 0, (s == 0 ? 18 : -24) + m * (Sin(age * 2.1f + s) * 2 + p.nod * 9 - eyeFlash * 16 + (1 - p.eye) * 12)); Head(ears[s], .3f); lids[s].localScale = Vector3.Scale(lids[s].localScale, new Vector3(1.18f, Mathf.Lerp(1.3f, .5f, eye), 1)); lids[s].localPosition += new Vector3(0, .02f + eye * .2f, 0); lids[s].GetComponent<SpriteRenderer>().enabled = eye < .75f; Head(lids[s], 1); pins[s].localScale *= 1 + eyeFlash * .5f; pins[s].GetComponent<SpriteRenderer>().enabled = eye > .2f; Head(pins[s], 1.1f); }
            Head(Bone("head"), .15f); foreach (var n in new[] { "mask", "crack1", "crack2", "eyes.glow" }) Head(Bone(n), 1); var gp = Bone("gape"); gp.localScale = new Vector3(.7f + gape * .3f, Mathf.Max(.02f, gape * (sewn > 0 ? .62f : 1)), 1); Head(gp, 1); var bk = Bone("beak"); bk.localScale = new Vector3(1, 1 - gape * .22f, 1); bk.localPosition += new Vector3(0, gape * .12f, 0); Head(bk, 1.2f); var sw = Bone("sew"); sw.localScale = new Vector3(1 - gape * .08f, 1 + gape * .4f, 1); sw.localPosition += new Vector3(0, -gape * .06f, 0); Head(sw, 1.2f); Head(Bone("snap"), 1.2f);
            by["gape"].enabled = gape > .04f; by["sew"].enabled = sewn > 0; by["snap"].enabled = sewn == 0; by["crack1"].enabled = phase >= 2; by["crack2"].enabled = phase >= 3; by["eyes.glow"].enabled = eye > .2f;
            // out of sight, all that is left is the eyes
            float al = mode == "dying" ? 1 : alpha; var tone = Color.Lerp(new Color(.25f, .16f, .45f), Color.white, al * al).A(Mathf.Clamp01(al * 1.5f)); rig.Tint(Color.Lerp(tone, new Color(.13f, .07f, .2f), depth)); by["eyes.glow"].color = Color.white.A(al * .4f * (1 - depth));
            float gz = mode is "dying" ? 0 : al > .5f ? dim * Mathf.Clamp01(eye * 1.4f - .4f) : eyes; gaze.enabled = gz > .02f; if (gaze.enabled) { var gt = gaze.transform; gt.position = Bone("eyes.glow").position; gt.localScale = Vector3.one * S_ * (mode == "intro" && alpha < .5f ? 1.35f : 1) * (1 + eyeFlash * .5f) * (.94f + .06f * Sin(age * 9)); gt.rotation = Bone("eyes.glow").rotation; gaze.color = Color.white.A(Mathf.Clamp01(gz)); }
            for (int i = 0; i < 3; i++) { bool on = i < decoys.Count; dEyes[i].enabled = on; if (on) { var e = decoys[i]; var t = dEyes[i].transform; t.position = U.W(e.at.x + e.f * 7, e.at.y - 56); t.localScale = new Vector3(1, Min(1, e.t * 7), 1) * S_ * (1 + Max(0, .4f - e.t)); dEyes[i].color = Color.white.A(Min(1, e.t * 5)); } }
            for (int i = 0; i < 2; i++) { bool on = i < ghosts.Count && ghosts[i].t > 0; shades[i].enabled = on; if (on) { var o = ghosts[i]; float k = o.t / .8f; var t = shades[i].transform; int d = o.p.Dir; t.position = U.W(o.at.x, o.at.y - 6); t.localScale = new Vector3(-d, 1, 1) * .98f; t.localRotation = Quaternion.Euler(0, 0, (.5f - k) * -62 * d); shades[i].color = Color.white.A(Mathf.Clamp01(k * 8) * Mathf.Clamp01((1 - k) * 6) * .96f); } }
            foreach (var u in curves) { float k = Mathf.Clamp01(u.t / u.life); u.l.widthMultiplier = u.w * (.6f + .4f * k); u.l.startColor = u.l.endColor = cfg.warn.A(Mathf.Clamp01(u.t * 9) * (.45f + .5f * k)); }
            dark.enabled = dim > .01f; if (dark.enabled) { dark.transform.position = U.W(bead.cx, bead.cy); dark.transform.localScale = Vector3.one * (night ? 1 : .84f); dark.color = Color.white.A(dim * .96f); }
        }
        Transform Bone(string n) => by[n].transform;

        /// A feather let go of, rocking down.
        class Plume : Ent
        {
            readonly SpriteRenderer r; readonly float ph = Rnd() * 6, life = Rand(1.8f, 2.8f), k = Rand(.5f, .95f); public Plume(Game g, float X, float Y) : base(g, X, Y, 1, 1, "plume") { r = Art.Put(tr, A_ + "down", Rnd() < .5f ? Art.Actor + 6 : Art.Actor - 1, default, k); r.flipX = Rnd() < .5f; }
            public override void Step(float dt) { x += Cos(age * 2.6f + ph) * 70 * dt; y += (46 + Abs(Sin(age * 2.6f + ph)) * 40) * dt; if (age > life) dead = true; } public override void Render(float al, float dt) { base.Render(al, dt); r.transform.localRotation = Quaternion.Euler(0, 0, 70 + Sin(age * 2.6f + ph) * 40); r.color = Color.white.A(Mathf.Clamp01((life - age) * 2)); }
        }
        /// Air with somewhere to be.
        class Gust : Ent
        {
            readonly SpriteRenderer r; readonly float life; public Gust(Game g, float X, float Y, float W, float H, float deg, float v, float life) : base(g, X, Y, 1, 1, "gust") { vx = v; this.life = life; r = Art.Put(tr, A_ + "gust", Art.Actor + 7, default, 1, deg, false); r.transform.localScale = new Vector3(W / 7 * (v < 0 ? 1 : -1), H / 1.6f, 1); }
            public override void Step(float dt) { x += vx * dt; if (age > life) dead = true; } public override void Render(float al, float dt) { base.Render(al, dt); float k = age / life; r.color = Color.white.A(Mathf.Clamp01(k * 8) * (1 - k * k) * .7f); }
        }
    }
}
