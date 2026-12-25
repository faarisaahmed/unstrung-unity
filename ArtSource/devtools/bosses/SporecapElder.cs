using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Softest Voice: an ancient mushroom-priest, bent double under a wide cap, one hand on his crook and the other in his beard. The biggest mushroom in the
    /// clearing turns out to be him. He goes under the moss, rides loose caps, swings on his bell rope, and sings the wood into a dream where everything falls slowly.
    /// At the last he nods off himself, and the cap on his head opens its eyes: it was never his hat, he was only its stem.
    [BossId("sporecap")]
    public class SporecapElder : Boss
    {
        const float Brim = 110; const string A_ = "boss/sporecap.";
        class Pose { public float crouch, rise, lean, bow, staff = .2f, mouth, eye, droop, open, shudder, split, arm, lift; public void Ease(Pose t, float k, float f) { float slow = k; void E(ref float v, float to) => v += (to - v) * k; E(ref crouch, t.crouch); E(ref rise, t.rise); k = f; E(ref lean, t.lean); E(ref staff, t.staff); E(ref lift, t.lift); k = slow; E(ref bow, t.bow); E(ref mouth, t.mouth); E(ref eye, t.eye); E(ref droop, t.droop); E(ref open, t.open); E(ref shudder, t.shudder); E(ref split, t.split); E(ref arm, t.arm); } }
        class Song { public float x, y, r = 30, v, th = 30, speed, max, gapA, gw; public float[] gaps; public bool ghost; public LineRenderer l; public SpriteRenderer[] z; }
        class Mark { public float t, dur; public System.Action done; }
        /// A loose cap in the air. You can stand on it; so can he. mode 0 asleep, 1 looking at who is standing on it, 2 gone for a while.
        class Raft { public readonly DynSolid s = new DynSolid { oneway = true }; public float x, y, hx, hy, seed, k, dip, vdip, t, stood, amp; public int mode; public bool steed; public SpriteRenderer pic, shut, eyes; }
        class Kid { public SpriteRenderer r; public float x, k, lean, seed, bow, up; }
        class Gaze { public SpriteRenderer r; public Vector2 at; public float size, lid, seed; }
        readonly Pose p = new Pose(), q = new Pose(); readonly List<Song> rings = new List<Song>(); readonly List<Mark> marks = new List<Mark>(); readonly List<GameObject> mine = new List<GameObject>(); readonly List<Raft> rafts = new List<Raft>(); readonly List<Kid> kids = new List<Kid>(); readonly List<Gaze> gaze = new List<Gaze>();
        readonly float lo, hi, Top; float sink, moteT, ringX, ringT = -1, songT, tilt, tiltTo, piv = 3.75f, dream, dreamTo, blinkT, looking, caught, still_, hover, drift; bool under, over, aloft, ram, nod_, hushed, told; Vector2? censerAt, rope; Vector2 palmL = new Vector2(-.4f, 8.2f); readonly Material yarnMat; readonly LineRenderer line; Raft steed;
        readonly SpriteRenderer mound, fin, stem; readonly SpriteRenderer[] minis, zs; readonly SpriteMask mask; UnityEngine.Rendering.Universal.Light2D lamp;
        /// He has a second body for going underground: masked parts need paint of their own, or the batcher swaps their pictures, so the two never mix.
        class Skin { public Rig rig; public readonly Dictionary<string, SpriteRenderer> by = new Dictionary<string, SpriteRenderer>(); public readonly List<Transform> sprigs = new List<Transform>(); public LineRenderer tail, beard; public readonly LineRenderer[] wisps = new LineRenderer[2]; public readonly List<Material> own = new List<Material>(); public Skin(Rig r, bool cut) { rig = r; foreach (var q in r.root.GetComponentsInChildren<SpriteRenderer>(true)) { string k = q.name.Substring(A_.Length); int n = 1; while (!by.TryAdd(n == 1 ? k : k + n, q)) n++; q.sortingOrder = q.sortingOrder * 2 - (Art.Actor + 1); if (q.name.EndsWith(".sprig")) sprigs.Add(q.transform); if (!cut) continue; var m = new Material(q.sharedMaterial) { mainTexture = q.sprite.texture }; own.Add(m); q.sharedMaterial = m; q.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; } foreach (var f in new[] { "upper", "fore", "cuff", "hand" }) by[f].color = new Color(.74f, .7f, .84f); LineRenderer L(string n, float w, int order) { var l = Art.Thread(r.root, 1, order); l.sharedMaterial = new Material(Art.TexMat(A_ + n)); own.Add(l.sharedMaterial); l.textureMode = LineTextureMode.Stretch; l.widthMultiplier = w; l.numCapVertices = 0; l.positionCount = 16; l.useWorldSpace = false; if (cut) l.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; return l; } tail = L("tail", 1.1f, by["cap"].sortingOrder - 1); beard = L("beard", 1.05f, by["face"].sortingOrder - 1); wisps[0] = L("wisp", .5f, beard.sortingOrder); wisps[1] = L("wisp", .5f, beard.sortingOrder); } }
        readonly Skin whole, buried; Skin skin; const float Buried = .47f, Stem = .33f; bool hid = true;

        public SporecapElder(Game g, Marker m) : base(g, m, new BossCfg { id = "sporecap", music = "boss_mid", w = 200, h = 240, glints = 160, introTime = 2.9f, staged = true, meet = 6.4f, noPhysics = true, stagger = 60, staggerWindow = 2.6f, staggerTime = 1.6f, warn = new Color(.89f, .8f, 1) })
        {
            if (dead) return; speedMul *= 1.09f; lo = hi = cx; y = GY - h; float Y = GY - 200; while (lo > arena.x && !room.Blocked(lo - 4, Y, 4, 4)) lo -= 4; while (hi < arena.x + arena.w && !room.Blocked(hi, Y, 4, 4)) hi += 4; Top = CeilY(480);
            trigger = new Box(cx - 330, arena.y, 660, arena.h); p.droop = q.droop = .2f; p.crouch = q.crouch = .35f; sink = Stem;
            var tex = Art.Tex("boss/sporecap.song"); tex.wrapMode = TextureWrapMode.Repeat; yarnMat = Art.TexMat("boss/sporecap.song");
            SpriteRenderer Own(string n, int order, bool lit = true) { var r = Art.Put(g.actors, A_ + n, order, default, 1, 0, lit); r.enabled = false; mine.Add(r.gameObject); return r; }
            mound = Own("mound", Art.Actor + 9); fin = Own("tip", Art.Actor + 8); stem = Own("stem", Art.Actor); minis = new SpriteRenderer[12]; for (int i = 0; i < 12; i++) minis[i] = Own("mini", Sin(i / 12f * TAU) > 0 ? Art.Actor + 10 : Art.Actor - 1); zs = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) zs[i] = Own("zz", Art.Actor + 12);
            for (int i = 0; i < 22; i++) { float X = Lerp(lo + 26, hi - 26, (i + .5f + Rand(-.3f, .3f)) / 22); if (Abs(X - cx) < 70) continue; kids.Add(new Kid { r = Own("mini", i % 3 == 0 ? Art.Actor + 6 : Art.Actor - 1), x = X, k = Rand(.9f, 1.5f), seed = Rand(0, 9) }); }
            for (int i = 0; i < 15; i++) gaze.Add(new Gaze { r = Own("raft.glow", Art.Deco - 1, false), at = new Vector2(Lerp(lo + 60, hi - 60, (i + Rand(.2f, .8f)) / 15), Lerp(Top + 40, GY - 130, i * .618f % 1)), size = Rand(1.1f, 2.2f), seed = Rand(0, 9) }); foreach (var z in gaze) for (int n = 0; n < 12 && room.Blocked(z.at.x - 44, z.at.y - 30, 88, 60); n++) z.at.x += Sign((lo + hi) / 2 - z.at.x) * 24;   // eyes in the wood, not in the rock
            line = Art.Thread(g.actors, .15f, Art.Actor - 1); line.sharedMaterial = yarnMat; line.textureScale = new Vector2(1.1f, 1); line.positionCount = 9; line.enabled = false; mine.Add(line.gameObject); lamp = Art.Lamp(g.actors, new Color(.75f, .9f, 1), 0, 8); mine.Add(lamp.gameObject);
            if (rig == null) return; skin = whole = new Skin(rig, false); buried = new Skin(new Rig(body, A_.TrimEnd('.'), Art.Actor + 1), true); mask = Kit.Node("mask", buried.rig.root).gameObject.AddComponent<SpriteMask>(); mask.sprite = Art.Get("fx/white"); buried.rig.root.gameObject.SetActive(false); Lit(170, new Color(.6f, .96f, .88f), .8f, new Vector2(0, 5.4f));
        }
        public override void Gone() { foreach (var k in new[] { whole, buried }) if (k != null) foreach (var m in k.own) if (m) Kit.Kill(m); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var s in rings) Drop(s); rings.Clear(); foreach (var r in rafts) Scrap(r); rafts.Clear(); }
        void Drop(Song s) { if (s.l) Kit.Kill(s.l.gameObject); foreach (var z in s.z) if (z) Kit.Kill(z.gameObject); }

        // ================================================================= body, in units from the foot of the robe: -x is ahead, +y is up. Everything hangs on these few joints
        float GY => groundY; float Foot => y + h; const float LU = 1.8f, LF = 1.9f; static Vector2 Dir(float a) => new Vector2(-Cos(a * Mathf.Deg2Rad), -Sin(a * Mathf.Deg2Rad)); static float Ang(Vector2 d) => Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg;
        float Stoop => p.lean * 15 + p.bow * 18 + p.droop * 15 + p.crouch * 9 - p.rise * 24; Vector2 Hip => new Vector2(.45f - p.lean * .4f + p.rise * .1f, 3.05f - p.crouch * .8f - p.droop * .5f + p.rise * .4f); Vector2 OnTorso(float X, float Y) => Hip + Rot(new Vector2(X, Y), Stoop); Vector2 Nape => OnTorso(-1.05f, 2.0f);
        Vector2 Crown => Nape + new Vector2(-1.12f - p.lean * .3f + p.rise * .5f + p.droop * .1f, 1.42f + p.rise * .55f - p.droop * 1.5f - p.crouch * .25f - p.bow * .4f); float Nod => p.droop * 24 + p.bow * 14 - p.rise * 17 + p.lean * 4; float Tip => (9 + p.droop * 13 + p.bow * 8 - p.rise * 22 + p.lean * 5) * (1 - p.split * .75f); Vector2 OnHead(float X, float Y) => Crown + Rot(new Vector2(X, Y), Nod); Vector2 OnCap(float X, float Y) => Crown + Rot(new Vector2(X, Y), Tip);
        /// A point of the drawing in the room, whichever way up he is.
        Vector2 World(Vector2 v) { var l = new Vector2(-facing * v.x, v.y - sink * Deep - piv); l = Rot(l, tilt); return new Vector2(cx + l.x * 32, Foot - (l.y + piv) * 32); } const float Deep = 10.6f;
        Vector2 FaceW => World(OnHead(-.3f, -1.0f)); Vector2 TopW => World(OnCap(.3f, 1.9f)); float BrimX => World(OnCap(.3f, 0)).x; float In(float X, float pad) => Clamp(X, lo + pad, hi - pad); int Ahead => DirTo() * (over ? -1 : 1);
        float BaseEye => p.split > .3f || q.split > .3f ? 0 : phase >= 2 ? 1 : .62f; Shot Spore(float X, float Y, float VX, float VY, float grav, float r = 9, bool exact = false) => Fire(X, Y, VX, VY, new Opt { art = A_ + "spore", r = r, gravity = grav, life = 3.2f, color = "#dcfff4", noScale = exact });
        Box Bit(Vector2 v, float w, float h) { var c = World(v); return new Box(c.x - w / 2, c.y - h / 2, w, h); }
        protected override IEnumerable<Box> Shape()
        {   // robe, bent back, face, and the crown of the cap. The brim, the train and the arms are only cloth
            if (under || dead || mode is "dormant" or "intro") yield break; var hip = Hip; for (int i = 0; i < 3; i++) { float w = 78 - i * 12; yield return Bit(new Vector2(hip.x * (i + .5f) / 3 + .1f, hip.y * (i + .5f) / 3), w, hip.y * 32 / 3 + 2); }
            yield return Bit(OnTorso(.0f, .5f), 50, 44); yield return Bit(OnTorso(-.35f, 1.55f), 52, 50); yield return Bit(OnHead(-.2f, -.55f), 42, 40); yield return Bit(OnHead(-.3f, -1.4f), 30, 34); yield return Bit(OnCap(.3f, .1f), p.split > .3f ? 170 : 96, 30); yield return Bit(OnCap(.35f, 1.15f), p.split > .3f ? 74 : 40, 44);
        }
        /// Brushing past him is harmless. Being swept up by him is not.
        protected override bool Solid => ram && !under && mode == "fight" && !stunned;
        IEnumerator During(float sec, System.Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        static float Ez(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); } static bool At(float t, float dt, float when) => t >= when && t - dt < when;
        void Put(float X, float foot) { x = X - w / 2; y = foot - h; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; Fence(); p.Ease(q, U.Damp(13, dt), U.Damp(26, dt)); tilt = Mathf.LerpAngle(tilt, tiltTo, U.Damp(ram ? 30 : 11, dt)); if (Abs(Mathf.DeltaAngle(tilt, tiltTo)) < .05f) tilt = tiltTo; blinkT -= dt; dream = Mathf.MoveTowards(dream, mode == "fight" ? dreamTo : 0, dt * .8f);
            if (mode == "dying")
            {   // wide awake for one breath, then asleep for good
                if (Foot < GY) { vy = Min(vy + 500 * dt, 420); y = Min(GY - h, y + vy * dt); tiltTo = 0; } q.split = 0; if (dieT > .8f) { q.rise = 0; q.droop = 1; q.eye = 0; q.mouth = .25f; q.crouch = .6f; q.staff = 1.1f; q.arm = q.lift = 0; Hand(new Vector3(84, 3.2f, 0)); }
            }
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; if ((m.t += dt) >= m.dur) { marks.RemoveAt(i); if (mode == "fight") m.done?.Invoke(); } } if (ringT >= 0 && (ringT += dt) > 1.35f) ringT = -1;
            if ((moteT -= dt) <= 0 && mode != "dying" && !under) { moteT = mode == "dormant" ? .3f : .09f; var b = World(OnCap(.3f, -.4f)); fx.Spark(b.x + Rand(-95, 95), b.y, 1, look.mote, 26, dream > .5f ? -1.57f : 1.57f, 1.6f, .1f, 1.7f); }
            if (dream > .1f && Rnd() < .35f) { var c = g.cam.pos; fx.Spark(c.x * 32 + Rand(-520, 520), -c.y * 32 + Rand(-120, 300), 1, phase > 2 ? new Color(1, .6f, .75f) : look.mote, 34, -1.57f, .5f, .1f, 2.6f); }   // what falls here, falls up
            Heavy(dt); Sing(dt); foreach (var r in rafts.ToArray()) StepRaft(r, dt); if (mode != "dormant") Kids(dt);
        }
        /// In the dream Bead weighs less: higher off the ground, and slowly down again.
        void Heavy(float dt) { var m = bead.m; if (dream <= .01f || m.grounded || m.mode != BeadMotor.Mode.Normal || m.clinging || m.gliding || m.inWater) return; m.vy -= BeadMotor.Gravity * .36f * dream * dt * (m.vy > 0 ? 1.28f : 1); m.vy = Min(m.vy, Lerp(760, 330, dream)); }
        /// The gates are three tiles high and the corridor behind them is open: nobody leaves early.
        void Fence() { if (!g.arenaLock || dead) return; float a = arena.x, z = arena.x + arena.w; foreach (var m in room.markers) if (m.kind == "gate") { if (m.tx * 64 < room.PxW) a = Max(a, m.tx * 32 + 33); else z = Min(z, m.tx * 32 - 1); } bead.m.b.x = Clamp(bead.m.b.x, a, z - bead.m.b.w); }

        // ================================================================= the entrance: the biggest mushroom in the clearing
        /// It stands among the others and breathes with them. The little ones lean toward whoever comes in, and shrink when it is close.
        protected override void Idle(float dt) { under = true; q.eye = q.mouth = 0; q.droop = .2f; q.crouch = .35f; sink = Stem + Sin(age * 1.1f) * .006f; Hand(new Vector3(80, 3.1f, 6)); Kids(dt); if (Rnd() < .004f) Sfx("rustle", .2f, .6f); }
        void Kids(float dt)
        {
            foreach (var k in kids)
            {
                float d = bead.cx - k.x, near = Mathf.Clamp01(1 - Abs(d) / 300); float to = mode == "fight" ? 0 : -Sign(d) * near * 24; k.lean = Lerp(k.lean, to, U.Damp(3, dt)); k.up = Mathf.MoveTowards(k.up, dream * (70 + k.seed * 26 % 230), dt * 70); if (mode == "fight" && under && sink > .9f && Abs(cx - k.x) < 90) k.bow = 1; else if (mode == "fight") k.bow = Mathf.MoveTowards(k.bow, 0, dt * 2.5f);
            }
        }
        protected override void OnStart()
        {
            FacePlayer(); Wide(1.12f); if (Met) { hid = false; under = true; sink = Buried; Mood("#cbbcff", 1.05f, .6f, .12f); return; } Mood("#a79be0", .5f, 2.4f);
        }
        protected override void IntroUpdate(float dt, float t)
        {
            under = false; if (Met)
            {   // he has not forgotten: straight up, one stroke of the bell
                sink = Buried * (1 - Ez((t - .15f) / .8f)); if (At(t, dt, .15f)) { Sfx("rockBreak", .7f); fx.Dust(cx, GY, 20, look.dust, 300); } if (t < .95f) { q.droop = 0; q.eye = 1; } if (At(t, dt, 1)) { Wake(); q.eye = 1; } if (At(t, dt, 2.2f)) Rest(); if (sink < .01f) sink = 0; return;
            }
            float bx = bead.cx; g.cam.focusZoom = Lerp(.82f, 1, Ez((t - 2.2f) / 1.6f)); g.cam.focus = new Vector2(Lerp((cx + bx) / 2, cx * .7f + bx * .3f, Ez((t - 1.8f) / 1.4f)), GY - Lerp(120, 200, Ez((t - 2.2f) / 1.6f)));
            if (At(t, dt, .3f)) Sfx("bell", .45f, 1.5f);                                                                                     // far off, small
            for (int i = 0; i < kids.Count; i++) { var k = kids[i]; float when = .7f + 1.1f * (1 - Abs(k.x - cx) / (hi - lo) * 1.6f); if (At(t, dt, Max(.5f, when))) { k.bow = 1; if (i % 3 == 0) Sfx("tick", .25f, .7f); } }   // the little ones bow, from the edges inward, to the one in the middle
            if (t < 2.4f) sink = Lerp(Stem, .62f, Mathf.Pow(Mathf.Clamp01((t - 1.7f) / .28f), 2)); if (At(t, dt, 1.98f)) { hid = false; q.crouch = 0; Sfx("land", .9f, .5f); Shake(3, .1f); fx.Dust(cx, GY, 22, look.dust, 260); }    // it stops breathing, and goes down like a lid
            if (At(t, dt, 2.4f)) { Sfx("grow", .9f, .5f); Shake(3, .9f); } if (t >= 2.4f) { sink = .62f * (1 - Ez((t - 2.45f) / 1.75f)); if (sink < .004f) sink = 0; if (sink > 0 && Rnd() < .7f) fx.Dust(cx + Rand(-110, 110), GY, 1, look.dust, 200); if (sink > 0 && Rnd() < .2f) fx.Bits(cx + Rand(-80, 80), GY - 6, 2, look.dust, 300, -1.57f, 1.4f); }
            if (t < 4.2f) { q.droop = t < 2.6f ? .2f : .55f; q.eye = 0; } if (At(t, dt, 4.2f)) { q.droop = 0; Hand(); } if (At(t, dt, 4.45f)) { q.eye = .35f; Sfx("tick", .8f, .5f); }        // up, and up. Then the face comes out from under the brim
            if (At(t, dt, 4.95f)) { q.eye = 1; Wake(); Reveal(null, .3f); Mood("#cbbcff", 1.05f, .5f, .12f); foreach (var k in kids) k.bow = 0; } if (At(t, dt, 6.0f)) Rest();
        }
        void Wake() { Sfx("bell", 1.2f, .6f); q.rise = q.mouth = q.arm = q.lift = 1; q.staff = -.2f; Hand(new Vector3(-34, 3.6f, -20)); var f = FaceW; Verse(null, 620).ghost = true; Shake(6, .7f); g.cam.Punch(.6f); fx.Fluff(f.x, f.y - 90, 20, look.mote, 340, -1.57f, 2.6f); }

        void Rest() { q.crouch = q.rise = q.lean = q.bow = q.mouth = q.droop = q.open = q.shudder = q.arm = q.lift = 0; q.staff = .2f; q.eye = BaseEye; q.split = phase > 2 ? 1 : 0; censerAt = null; Hand(); if (phase > 2) Limp(); }
        /// Asleep on his feet, and something else holding him up.
        void Limp() { q.droop = .75f; q.crouch = .1f; q.eye = 0; q.mouth = .25f; q.staff = 1.15f; q.lift = .3f; Hand(new Vector3(98, 3.5f, 0)); }
        protected override void OnInterrupt() { under = noStagger = over = ram = nod_ = hushed = false; hittable = true; sink = 0; ringT = -1; marks.Clear(); tele = hover = drift = 0; looking = 0; rope = null; line.enabled = false; if (steed != null) { steed.steed = false; steed.mode = 3; steed = null; } if (phase > 1 && mode == "fight") Light(.4f); Rest(); }
        void Light(float sec) { if (phase > 2) Mood("#f09ac0", .62f, sec, .2f); else if (phase > 1) Mood("#9ce8f0", .92f, sec, .35f); else Mood("#cbbcff", 1.05f, sec, .12f); }
        protected override void OnPhase(int n) { speedMul *= 1.07f; Interrupt(n == 2 ? Dream() : Nightmare()); if (n == 2) Chain("hop"); else Chain("swoop"); }
        protected override void OnDeath() { OnInterrupt(); q.split = 0; aloft = false; piv = 3.75f; foreach (var s in rings) Drop(s); rings.Clear(); foreach (var e in g.ents) if (e is Bloom b) b.life = Min(b.life, .3f); foreach (var r in rafts) r.mode = 3; Mood("#ffd9e6", 1.05f, 1.4f); Hand(new Vector3(-50, 3.5f, -20)); q.eye = q.mouth = q.rise = q.arm = q.lift = 1; q.staff = -.2f; g.cam.focus = new Vector2(cx, GY - 150); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Elder sleeps on", "He rolls over, mutters something about rain, and starts to snore."); }
        protected override IEnumerator Staggered()
        {   // enough of a knock and he nods off on his feet
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); q.eye = 0; yield return Land(.3f); q.droop = q.open = 1; q.crouch = .3f; q.mouth = .3f; q.staff = .75f; blinkT = 1.8f; Hand(new Vector3(100, 3.0f, 0)); fx.Fluff(TopW.x, TopW.y + 50, 20, look.mote, 340); fx.Bits(cx, GY - 150, 12, Palette.Plum, 380); yield return cfg.staggerTime; stunned = false; Rest(); yield return .2f;
        }
        /// Wherever he was, back on his own feet.
        IEnumerator Land(float time = .4f)
        {
            ram = false; rope = null; line.enabled = false; tiltTo = Abs(Mathf.DeltaAngle(tilt, 0)) < .1f ? 0 : tilt > 180 ? 360 : 0; if (tiltTo == 360) { tilt -= 360; tiltTo = 0; } over = false; float a = Foot, X = In(cx, 100), x0 = cx; if (a < GY - 2) { yield return During(Max(.12f, time * Clamp((GY - a) / 200, .4f, 1.5f)), k => Put(Lerp(x0, X, k), Lerp(a, GY, k * k))); Squash(1.12f, .88f); fx.Dust(cx, GY, 10, look.dust, 160); Sfx("land", .7f, .7f); } aloft = false; piv = 3.75f; Put(cx, GY);
        }

        // ================================================================= the turns of the fight
        IEnumerator Dream()
        {   // one long note. The colour runs out of the wood, and whatever is loose lifts off the ground
            noStagger = true; hittable = false; yield return Land(); g.SlowMo(.35f, .4f); FacePlayer(); q.rise = q.eye = q.mouth = q.arm = q.lift = 1; q.staff = -.3f; Hand(new Vector3(-50, 3.6f, -20)); tele = 1; Sfx("bossRoar", .9f, .8f); Sfx("bell", 1.3f, .5f); Shake(5, 1.2f); g.cam.Punch(.8f); if (DistX() < 170) bead.Knock(DirTo() * 380, .15f); Verse(null, 520).ghost = true; Light(1.4f); Wide(1.22f);
            float mid = (lo + hi) / 2; var at = new[] { (-320f, 104f, 0f), (192, 104, 0), (-60, 188, 0), (-330, 300, 0), (330, 300, 0) }; foreach (var (dx, up, _) in at) if (up < 200) WarnFloor(mid + dx - 72, 144, 1.1f, 20); yield return .5f; dreamTo = 1; Verse(null, 520).ghost = true; Sfx("bell", 1, .67f); yield return .6f; Sfx("grow", 1.2f, .7f);
            foreach (var (dx, up, _) in at) { var r = Grow(mid + dx, GY + 60); r.hy = GY - up; r.hx = mid + dx; r.amp = 6; fx.Dust(r.x, GY, 10, look.dust, 240); fx.Bits(r.x, GY - 4, 8, look.dust, 380, -1.57f, 1.6f); } yield return .9f; Rest(); hittable = true; noStagger = false;
        }
        IEnumerator Nightmare()
        {   // he nods off in the middle of a word. A moment of nothing at all. Then the seams in the cap come undone
            noStagger = true; hittable = false; q.split = 0; yield return Land(); g.SlowMo(.4f, .3f); q.rise = .5f; q.mouth = 1; q.eye = .5f; q.staff = .2f; Hand(new Vector3(-20, 3.4f, -30)); Sfx("bell", .8f, .9f); yield return .35f; q.rise = 0; q.droop = 1; q.eye = 0; q.mouth = .25f; q.open = 1; q.staff = .7f; nod_ = true; Hand(new Vector3(98, 3.3f, 0)); Mood("#d98ab4", .2f, .9f); Sfx("rustle", .6f, .5f); yield return .85f;
            nod_ = false; Sfx("tick", 1.3f, .4f); q.shudder = .6f; yield return .3f; Sfx("whip", .7f, .5f); Sfx("rustle", 1.2f, 1.4f); q.split = 1; var t = TopW; fx.Bits(t.x, t.y + 70, 12, new Color(.56f, .88f, .82f), 300); Shake(4, .3f); foreach (var r in rafts) r.t = 1.2f; yield return .45f; q.shudder = 0; Sfx("bossRoar", 1, .55f); Shake(8, .8f); g.cam.Punch(1); fx.Ring(t.x, t.y + 60, 30, 340, .8f, new Color(1, .6f, .75f)); Light(.5f); Wide(1.22f);
            foreach (var r in rafts) r.amp = 46; Limp(); aloft = true; piv = 6.4f; yield return Fly(cx, GY - 150, .7f); hittable = true; noStagger = false;
        }

        // ================================================================= caps in the air
        Raft Grow(float X, float Y) { var r = new Raft { x = X, y = Y, hx = X, hy = Y, seed = Rand(0, 9) }; r.pic = Art.Put(g.actors, A_ + "raft", Art.Actor - 1); r.shut = Art.Put(r.pic.transform, A_ + "raft.shut", Art.Actor, new Vector2(0, -.26f)); r.eyes = Art.Put(r.pic.transform, A_ + "raft.glow", Art.Actor, new Vector2(0, -.26f), .8f, 0, false); r.s.box = new Box(X - 70, Y, 140, 12); room.dyn.Add(r.s); rafts.Add(r); return r; }
        void Scrap(Raft r) { room.dyn.Remove(r.s); if (r.pic) Kit.Kill(r.pic.gameObject); }
        bool On(Raft r) { var b = bead.m.b; return r.s.active && bead.m.grounded && Abs(b.y + b.h - r.y) < 4 && b.x < r.x + 70 && b.x + b.w > r.x - 70; }
        void Shift(Raft r, float X, float Y) { bool on = On(r); float dx = X - r.x, dy = Y - r.y; r.x = X; r.y = Y; r.s.box = new Box(X - 70, Y, 140, 12); if (!on) return; room.MoveX(ref bead.m.b, dx); if (dy > 0 || !room.Blocked(bead.m.b.x, bead.m.b.y + dy, bead.m.b.w, bead.m.b.h)) bead.m.b.y += dy; }
        void StepRaft(Raft r, float dt)
        {
            r.vdip += (-r.dip * 160 - r.vdip * 9) * dt; r.dip += r.vdip * dt; bool on = On(r); if (on && r.stood == 0) r.vdip += 46; r.stood = on ? r.stood + dt : 0; r.t -= dt; if (r.mode == 3) { r.s.active = false; r.k = Mathf.MoveTowards(r.k, 0, dt * 1.6f); r.y += 90 * dt; if (r.k <= 0) { Scrap(r); rafts.Remove(r); } return; } r.k = Mathf.MoveTowards(r.k, r.mode == 2 ? 0 : 1, dt * 2.4f); if (r.steed) return;
            float X = r.hx + Sin(age * .55f + r.seed) * r.amp, Y = r.hy + Sin(age * .9f + r.seed * 2) * 4; if (r.mode == 2) { r.s.active = false; r.y += 260 * dt; if (r.t <= 0) { r.mode = 0; r.s.active = true; r.y = GY + 60; } return; }
            Shift(r, r.x + (X - r.x) * Min(1, dt * 2.2f), r.y + Clamp((Y - r.y) * 2.4f, -260, 260) * dt); if (phase < 3 || mode != "fight") return;
            // in the nightmare they wake if you stay: it looks, it shivers, it lets go of you
            if (r.mode == 0 && r.stood > 1.3f) { r.mode = 1; r.t = .85f; Sfx("tick", 1, .6f); } if (r.mode == 1) { if (Rnd() < .5f) fx.Fluff(r.x + Rand(-70, 70), r.y + 20, 1, look.mote, 60, 1.57f, 1); if (r.t <= 0) { r.mode = 2; r.t = 2.4f; Sfx("rustle", 1, .6f); fx.Bits(r.x, r.y + 10, 10, Palette.Plum, 260); } }
        }
        Raft Nearest(float X, Raft not = null) { Raft b = null; foreach (var r in rafts) if (r != not && r.mode == 0 && !r.steed && r.hy > GY - 230 && (b == null || Abs(r.x - X) < Abs(b.x - X))) b = r; return b; }

        // ================================================================= the song
        /// A ring of it, growing. Harmless while dashing, or in the breath between the words.
        Song Verse(float? gap, float speed)
        {
            Hand(new Vector3(freeTo.x < -10 ? 8 : -26, 3.6f, freeTo.x < -10 ? 10 : -10));
            var f = FaceW; var s = new Song { x = f.x, y = f.y, speed = speed, v = speed * speedMul * Game.Pace, max = Hypot(Max(f.x - arena.x, arena.x + arena.w - f.x), Max(f.y - arena.y, GY - f.y)) + 60, gapA = gap ?? 0, gw = gap == null ? 0 : .25f, gaps = gap == null ? new float[0] : new[] { gap.Value } }; s.l = Art.Thread(g.actors, .24f, Art.Actor + 11); s.l.sharedMaterial = yarnMat; s.l.textureScale = new Vector2(1.1f, 1); s.l.positionCount = 161; s.z = new SpriteRenderer[14]; for (int i = 0; i < 14; i++) s.z[i] = Art.Put(g.actors, A_ + "zz", Art.Actor + 11, U.W(f.x, f.y), .6f); rings.Add(s);
            songT = .35f; Sfx("bell", 1.1f, rings.Count % 2 == 0 ? .8f : .67f); Shake(2); fx.Ring(f.x, f.y, 10, 90, .4f, look.mote); return s;
        }
        void Sing(float dt)
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var s = rings[i]; s.r += s.speed * speedMul * dt; if (s.r > s.max) { Drop(s); rings.RemoveAt(i); continue; } if (s.ghost || mode != "fight") continue; float dx = bead.cx - s.x, dy = bead.cy - s.y; if (Abs(Hypot(dx, dy) - s.r) > 15 || bead.invuln > 0 || bead.dead || bead.m.dashing) continue; if (s.gw > 0 && Abs(Mathf.DeltaAngle(Atan2(dy, dx) * Mathf.Rad2Deg, s.gapA * Mathf.Rad2Deg)) < s.gw * Mathf.Rad2Deg) continue; if (bead.Hurt(1, s.x)) fx.Spark(bead.cx, bead.cy, 10, look.mote, 260);
            }
        }
        float? GapTo(float X, float Y = -1) { var f = FaceW; return Atan2((Y < 0 ? GY - 14 : Y) - f.y, Clamp(X, arena.x + 40, arena.x + arena.w - 40) - f.x); }
        void Gather(Vector2 f, int n, float R) { for (int i = 0; i < n; i++) { float a = Rnd() * TAU, d = Rand(R * .55f, R); fx.Spark(f.x + Cos(a) * d, f.y + Sin(a) * d, 1, look.mote, d * 1.7f, a + PI, .1f, .13f, .65f); } }

        // ================================================================= how he gets about
        /// Down through whatever he stands on: the moss, or in the dream the ceiling.
        IEnumerator Under() { q.crouch = 1; q.droop = .3f; q.staff = .3f; q.eye = 0; Hand(new Vector3(60, 2.2f, 20)); Sfx("rustle", 1.2f, .7f); yield return .22f; under = true; yield return During(.36f, k => { sink = Ez(k); if (Rnd() < .6f) fx.Dust(cx + Rand(-80, 80), over ? Top : GY, 1, look.dust, 220, over ? 1.57f : -1.57f); }); sink = 1; q.crouch = q.droop = 0; }
        /// Along under the moss, a fold in the floor with a tassel on it. After Bead for so many seconds, or to a place.
        IEnumerator Along(float? to, float T, float speed)
        {
            float sp = speed * speedMul / 60; for (float t = 0; t < (to != null ? 3 : T / speedMul); t += 1 / 60f) { float want = Clamp(to ?? bead.cx, lo + 100, hi - 100), d = Clamp(want - cx, -sp, sp); x += d; if (Abs(d) > 1) facing = Sign(d); if (Rnd() < .5f) fx.Dust(cx + Rand(-60, 60), (over ? Top : GY) - 4, 1, look.dust, 160); if ((int)(t * 60) % 9 == 0) Sfx("rustle", .3f, .7f); if (to != null && Abs(want - cx) < 2) break; yield return null; }
        }
        /// Up in the middle of a ring of mushrooms. hit: he comes up like a tree through a road.
        IEnumerator Rise(bool hit, float warn)
        {
            ringX = cx; ringT = 0; facing = Ahead; float edge = over ? Top : GY, y0 = over ? Top : GY - 262; if (hit) { if (over) Warn(cx - 105, y0, 210, 262, warn); else WarnFloor(cx - 115, 230, warn, 26); } Sfx("grow", hit ? 1 : .6f); yield return warn; if (hit) { Zone(cx - 105, y0, 210, 262, .2f); Sfx("slam", 1.2f, .85f); Shake(9, .35f); g.cam.Kick(0, over ? 6 : -6); } fx.Dust(cx, edge, hit ? 22 : 10, look.dust, 400, over ? 1.57f : -1.57f, 2.4f); fx.Bits(cx, edge, hit ? 16 : 6, look.dust, 600, over ? 1.57f : -1.57f, 1.6f, .3f, 1);
            q.rise = q.arm = 1; q.eye = 1; Hand(new Vector3(-56, 3.6f, 0)); yield return During(hit ? .2f : .3f, k => sink = 1 - Ez(k)); sink = 0; under = false; Squash(.9f, 1.12f); yield return .12f; q.rise = q.arm = 0; q.eye = BaseEye; Hand();
        }
        /// Through the air to a place (centre, foot), leaning into it.
        IEnumerator Fly(float X, float foot, float time, float lift = 0) { X = In(X, 80); float x0 = cx, f0 = Foot, was = cx; yield return During(time, k => { float e = Ez(k); Put(Lerp(x0, X, e), Lerp(f0, foot, e) - Sin(k * PI) * lift); tiltTo = Clamp((cx - was) * -3.2f, -34, 34); was = cx; }); tiltTo = 0; }
        void Trail(System.Func<float, Vector2> path, float W, float life, int n = 5) { for (int i = 0; i < n; i++) { var a = path(i / (float)n); var b = path((i + 1) / (float)n); WarnLine(a.x, a.y, b.x, b.y, W, life); } }
        IEnumerator Open(float sec) { ram = false; q.open = 1; q.crouch = .6f; q.lean = .4f; q.staff = 1.2f; q.eye = .2f; q.droop = .5f; Hand(new Vector3(82, 3.2f, 0)); yield return sec; Rest(); yield return .15f; }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            bool P1 = phase == 1, P2 = phase == 2, P3 = phase >= 3, hides = bead.cx < lo || bead.cx > hi; minions.RemoveAll(m => m.dead);
            yield return new Attack("prowl", Prowl, P1 ? 2.4f : 1.4f, () => !P3); yield return new Attack("ride", Ride, 2.8f, () => P1 && !hides); yield return new Attack("ropes", Ropes, P1 ? 2.2f : 1.4f, () => !P3); yield return new Attack("vespers", Vespers, hides ? 9 : P1 ? 1.9f : 1.3f, () => !P3);
            yield return new Attack("hop", Hop, 2, () => P2); yield return new Attack("overhead", Overhead, 2.4f, () => P2); yield return new Attack("requiem", Requiem, 1.4f, () => P2); yield return new Attack("still", Still, 1.6f, () => phase >= 2);
            yield return new Attack("swoop", Swoop, 2.6f, () => P3); yield return new Attack("stamp", Stamp, 2.4f, () => P3); yield return new Attack("whirl", Whirl, 1.9f, () => P3); yield return new Attack("teeth", Teeth, hides ? 9 : 1.8f, () => P3);
        }

        // ---- on the ground
        IEnumerator Prowl()
        {   // under the moss after Bead, up through the floor, and the thimble straight after: low, high. Later over the top as well
            yield return Under(); yield return Along(null, 1.05f, 400 + 40 * phase); yield return Rise(true, .72f); yield return .1f; yield return Low(); yield return .16f; yield return High(); if (phase >= 2) { yield return .3f; yield return Smash(In(cx + facing * 215, 60)); } yield return Open(1);
        }
        float Front(float a, float W) => facing > 0 ? cx + a : cx - a - W;
        IEnumerator Low()
        {   // a low sweep through the moss: jump it
            FacePlayer(); float x1 = Front(40, 250); q.staff = -1.0f; q.lift = 1.05f; q.lean = -.6f; q.crouch = .4f; Hand(new Vector3(20, 3.4f, 10)); tele = .46f; Sfx("rustle", 1.2f); { float go = Clamp(DistX() - 190, 0, 130) * facing, a = cx; int f0 = facing; x1 = In(a + go, 90) + (f0 > 0 ? 40 : -290); Warn(x1, GY - 62, 250, 62, .46f); yield return During(.46f, k => x = In(a + go * Ez(k), 90) - w / 2); } q.staff = 1.95f; q.lift = 0; q.lean = .8f; q.crouch = .3f; Hand(new Vector3(150, 3.3f, 10)); Sfx("slash", 1.2f, .8f); censerAt = new Vector2(cx + facing * 120, GY - 30); yield return .07f; Zone(x1, GY - 62, 250, 62, .14f); g.Add(new Smear(g, cx + facing * 168, GY - 40, 8.4f, 2.1f, 0, facing)); fx.Dust(cx + facing * 200, GY, 9, look.dust, 220); Shake(4); int f = facing; yield return During(.14f, k => { x = In(cx + f * 5, 90) - w / 2; censerAt = new Vector2(cx + f * Lerp(170, 268, k), GY - 28); });
        }
        IEnumerator High()
        {   // the backhand comes up through the air: stay down
            FacePlayer(); float x2 = Front(30, 230); q.staff = 2.1f; q.lean = 1; q.crouch = .5f; censerAt = new Vector2(cx + facing * 262, GY - 30); tele = .42f; { float go = facing * 90, a = cx; x2 = In(a + go, 90) + (facing > 0 ? 30 : -260); Warn(x2, GY - 215, 230, 150, .42f); yield return During(.42f, k => x = In(a + go * Ez(k), 90) - w / 2); } q.staff = .35f; q.lift = .7f; q.lean = -.5f; q.crouch = 0; Hand(new Vector3(70, 3.3f, 0)); Sfx("slash", 1.2f); censerAt = new Vector2(cx + facing * 262, GY - 120); yield return .06f; Zone(x2, GY - 215, 230, 150, .14f); g.Add(new Smear(g, cx + facing * 176, GY - 136, 7, 3, -62, facing)); yield return .1f; censerAt = new Vector2(cx + facing * 190, GY - 250); yield return .08f; censerAt = null;
        }
        IEnumerator Smash(float ix)
        {   // over the cap, held a moment too long, and down: it leaves a cloud
            FacePlayer(); q.staff = -.6f; q.lift = 1.25f; q.rise = .7f; q.lean = -.7f; Hand(new Vector3(-24, 3.5f, -10)); tele = .7f; Sfx("charge", .8f); WarnCircle(ix, GY - 38, 82, .74f); yield return .68f; Thud(ix); yield return .06f; censerAt = new Vector2(ix, GY - 34); yield return .05f; Bang(ix); yield return .16f;
        }
        void Thud(float ix) { q.staff = 1.36f; q.lift = 0; q.rise = 0; q.lean = 1; q.crouch = 1; Hand(new Vector3(160, 3.2f, 0)); censerAt = new Vector2(ix, GY - 230); }
        void Bang(float ix) { Sfx("slam", 1.2f); Sfx("bell", .7f, 1.4f); Shake(7); g.cam.Kick(0, 5); g.HitStop(.05f); Zone(ix - 72, GY - 112, 144, 112, .16f); g.Add(new Bloom(g, this, ix, GY, 130, 84, 2 + phase * .3f)); fx.Fluff(ix, GY - 20, 16, look.mote, 340, -1.57f, 2.6f); fx.Dust(ix, GY, 12, look.dust, 260); }

        IEnumerator Vespers()
        {   // up again on the far side of the wood, where he can be heard: a verse, and then the roots
            float far = bead.cx > (lo + hi) / 2 ? lo + 150 : hi - 150; yield return Under(); yield return Along(far, 0, 820); yield return Rise(false, .35f); facing = Ahead; q.rise = .7f; q.eye = 0; q.mouth = 1; q.arm = 1; q.staff = .12f; q.lift = .35f; Hand(new Vector3(14, 3.4f, -60)); tele = .7f; Sfx("warn", .8f); var f = FaceW; Gather(f, 24, 210); WarnCircle(f.x, f.y, 60, .7f); yield return .7f;
            for (int k = 0; k < phase; k++) { Verse(GapTo(bead.cx + (k == 0 ? 0 : Pick(-1, 1) * 150), k == 0 ? bead.cy : -1), 300); q.mouth = .3f; yield return .5f; q.mouth = 1; } q.mouth = q.rise = q.arm = q.lift = 0; yield return .2f; yield return Roots();
        }
        IEnumerator Roots()
        {   // a running line of thorns, then the whole root-mass under wherever Bead has got to
            FacePlayer(); int f = facing; q.staff = -.1f; q.lift = 1.1f; q.rise = .8f; q.lean = -.4f; q.arm = 1; Hand(new Vector3(-52, 3.5f, -10)); tele = .5f; Sfx("charge"); yield return .5f; q.staff = .1f; Hand(new Vector3(38, 3.6f, -20)); q.crouch = 1; q.rise = q.arm = q.lift = 0; q.lean = .5f; yield return .06f; Sfx("slam", 1.1f); Shake(6); fx.Dust(cx + f * 104, GY, 12, look.dust, 240); fx.Ring(cx + f * 104, GY - 6, 10, 110, .35f, look.mote);
            float a0 = arena.x + 30, a1 = arena.x + arena.w - 30; var xs = new List<float>(); float end = bead.cx + f * 200; for (float X = cx + f * 90; f > 0 ? X < Min(end, a1) : X > Max(end, a0); X += f * 62) xs.Add(X); for (int i = 0; i < xs.Count; i++) { Prick(xs[i], .45f); if (i % 2 == 0) Sfx("rustle", .7f, 1.2f); yield return .07f; }
            float bx = Clamp(bead.cx, a0 + 60, a1 - 60); WarnFloor(bx - 75, 150, .62f, 30); for (int i = 0; i < 3; i++) { fx.Dust(bx, GY, 3, look.dust, 120); yield return .2f; } g.Add(new Thorn(g, bx, GY, 140, 165, .4f, true)); Sfx("slam", 1.2f); Shake(7); g.cam.Kick(0, -4); fx.Dust(bx, GY, 14, look.dust, 320); fx.Bits(bx, GY - 20, 10, look.dust, 460); if (phase >= 2) foreach (int s in new[] { -1, 1 }) foreach (float v in new[] { 110f, 190f }) Spore(bx, GY - 150, s * v, -260, 520, 8);
            q.open = 1; q.eye = .2f; q.droop = .4f; Hand(new Vector3(30, 2.9f, 30)); yield return .95f; Rest(); yield return .1f;   // the crozier is stuck fast
        }
        void Prick(float X, float wait_) { WarnFloor(X - 28, 56, wait_, 20); marks.Add(new Mark { dur = wait_ / speedMul, done = () => { g.Add(new Thorn(g, X, GY, 48, 92, .32f, false)); fx.Dust(X, GY, 2, look.dust, 160); } }); }

        // ---- on a loose cap
        void Puff(float X, float Y, float T) { WarnFloor(X - 42, 84, T, 22); float G = 2 * (GY - 14 - Y) / (T * T) * speedMul * speedMul; Fire(X, Y, 0, 0, new Opt { art = A_ + "puff", r = 13, gravity = G, life = 4, noScale = true, quiet = true, color = "#f4f0ff", onDie = Burst }); fx.Fluff(X, Y, 4, look.mote, 160, 1.57f, 1.4f, .2f, .5f); Sfx("spit", .8f, .8f); }
        void Burst(Shot s) { if (mode != "fight") return; Sfx("burst", .7f, 1.2f); fx.Fluff(s.cx, s.cy, 9, Palette.Plum.To(Color.white, .5f), 260); g.Add(new Bloom(g, this, s.cx, Min(s.cy + 20, GY), 92, 74, 1.7f + phase * .3f)); }
        IEnumerator Mount(float up) { steed = Grow(cx, GY + 40); steed.steed = true; steed.k = 0; Sfx("grow", .9f, .8f); q.crouch = .5f; q.lean = -.2f; Hand(new Vector3(20, 3.4f, -30)); fx.Dust(cx, GY, 14, look.dust, 240); aloft = true; float f0 = GY; yield return During(.6f, k => { float s = Lerp(GY + 40, GY - up, Ez(k)); Shift(steed, cx, s); Put(cx, Min(f0, s + 3)); }); q.crouch = .2f; }
        void Steer(float X, float foot) { float was = cx; Shift(steed, X, foot); Put(X, foot + 3); tiltTo = Clamp((X - was) * -1.3f, -9, 9); }
        IEnumerator Ride()
        {   // he has one of them carry him, over the whole clearing and back: drop, drop, wait, drop. In the middle it dips to the ground
            if (Abs(cx - (lo + hi) / 2) < 330) { yield return Under(); yield return Along(bead.cx > (lo + hi) / 2 ? lo + 130 : hi - 130, 0, 820); yield return Rise(false, .3f); } yield return Mount(170);
            for (int pass = 0; pass < 2; pass++)
            {
                int d = cx < (lo + hi) / 2 ? 1 : -1; float x0 = cx, x1 = d > 0 ? hi - 130 : lo + 130, len = Abs(x1 - x0), T = len / 400; facing = d; q.lean = .3f; q.staff = -.2f; q.lift = .4f; Hand(new Vector3(-14, 3.4f, -20)); float mx = Clamp(bead.cx + d * 60, Min(x0, x1) + 260, Max(x0, x1) - 260), mk = Abs(mx - x0) / len;
                if (pass == 0) { float next = 0; int n = 0; var beat = new[] { .12f, .3f, .66f, .84f, 9f }; yield return During(T, k => { Steer(Lerp(x0, x1, Ez(k)), GY - 170 - Sin(k * PI * 2) * 24); if (k >= beat[n]) { n++; Puff(cx, Foot + 30, .8f); } next = k; }); facing = DirTo(); yield return .25f; }
                else
                {   // the dip
                    System.Func<float, float> low = u => GY - 170 + 152 * Mathf.Exp(-Mathf.Pow((u - mk) * len / 150, 2)); Trail(u => { float e = Lerp(mk - 330 / len, mk + 330 / len, u); return new Vector2(Lerp(x0, x1, e), low(e) - 90); }, 150, .62f, 6); tele = .62f; Sfx("charge", .8f, .8f); q.lean = -.4f; yield return .62f; q.lean = .8f; ram = true; Sfx("whip", .8f, .6f); yield return During(T * .8f, k => { float e = Ez(k); Steer(Lerp(x0, x1, e), low(e)); if (Foot > GY - 60 && Rnd() < .6f) fx.Dust(cx, GY, 2, look.dust, 260); }); ram = false;
                }
            }
            // off it goes without him
            var s = steed; steed = null; s.steed = false; s.mode = 3; q.lean = 0; float a0 = cx, f0 = Foot, to = In(cx + DirTo() * Min(170, Max(0, DistX() - 190)), 120); FacePlayer(); int f = facing; q.staff = -.6f; q.lift = 1.25f; q.rise = .7f; float ix = In(to + f * 200, 60); WarnCircle(ix, GY - 38, 82, .66f); tele = .6f; tiltTo = 0; yield return During(.55f, k => Put(Lerp(a0, to, k), Lerp(f0, GY, k * k) - Sin(k * PI) * 50)); aloft = false; Thud(ix); yield return .06f; censerAt = new Vector2(ix, GY - 34); yield return .05f; Bang(ix); yield return .2f; yield return Open(1.15f);
        }
        IEnumerator Hop()
        {   // from cap to cap. Each one he lands on sheds what is on it, and dips. Hop, hop, wait, hop, and down on his own two feet
            yield return Land(); Raft on = null; aloft = true; int n = 3; for (int i = 0; i < n; i++)
            {
                var r = Nearest(i % 2 == 0 ? bead.cx : bead.cx + DirTo() * 300, on); if (r == null) break; on = r; float w0 = i == 2 ? .75f : .42f; facing = r.x > cx ? 1 : -1; q.crouch = 1; q.lean = -.2f; Hand(new Vector3(60, 3, 0)); tele = w0; Warn(r.x - 85, r.y - 120, 170, 120, w0 + .5f); Sfx("rustle", .8f, .8f); yield return w0;
                q.crouch = 0; q.rise = .4f; Hand(new Vector3(-40, 3.5f, 0)); Sfx("leap", .7f, .7f); float x0 = cx, f0 = Foot; yield return During(.5f, k => { Put(Lerp(x0, r.x, k), Lerp(f0, r.y + 3, k) - Sin(k * PI) * 80); tiltTo = Sin(k * PI) * -facing * 8; }); tiltTo = 0; q.rise = 0; q.crouch = .8f; Sfx("bell", .8f, 1 + i * .12f); r.vdip += 150; Zone(r.x - 80, r.y - 110, 160, 110, .14f); Shake(4); foreach (int s in new[] { -1, 1 }) Puff(r.x + s * 54, r.y + 50, 1); fx.Fluff(r.x, r.y, 10, look.mote, 260); float hold = .3f; for (float t = 0; t < hold; t += 1 / 60f * speedMul) { Put(r.x, r.y + 3 + r.dip); yield return null; }
            }
            FacePlayer(); float a0 = cx, b0 = Foot, to = In(bead.cx - DirTo() * 200, 120); q.crouch = 0; facing = bead.cx > to ? 1 : -1; int f = facing; q.staff = -.6f; q.lift = 1.25f; q.rise = .7f; float ix = In(to + f * 200, 60); WarnCircle(ix, GY - 38, 82, .8f); tele = .75f; yield return During(.72f, k => Put(Lerp(a0, to, k), Lerp(b0, GY, k * k) - Sin(k * PI) * 90)); aloft = false; Thud(ix); yield return .06f; censerAt = new Vector2(ix, GY - 34); yield return .05f; Bang(ix); yield return .2f; yield return Open(1.1f);
        }

        // ---- on the bell rope
        IEnumerator Ropes()
        {   // the rope comes down out of the dark and he goes up it. Across high, back low, a wait, and across again from the next one along
            int d = cx < (lo + hi) / 2 ? 1 : -1; float L = 172, edge = Min(485, (hi - lo) / 2 - 50); float X = d > 0 ? Max(lo + edge, cx + 120) : Min(hi - edge, cx - 120); X = Clamp(X, lo + edge, hi - edge);
            for (int i = 0; i < 2; i++)
            {
                rope = new Vector2(X, Top); line.enabled = true; ropeK = i == 0 ? 0 : ropeK; q.crouch = 0; q.rise = .3f; q.lean = q.droop = 0; q.staff = .5f; q.lift = .4f; q.eye = 1; Hand(new Vector3(-95, 3.7f, 90)); facing = d; Sfx("bell", .7f, .9f); yield return During(i == 0 ? .3f : .12f, k => ropeK = Max(ropeK, k)); aloft = true; piv = 0; float a0 = -d * .92f, x0 = cx, f0 = Foot; var top = Hung(a0, L); tiltTo = a0 * Mathf.Rad2Deg; yield return During(.5f, k => { float e = Ez(k); Put(Lerp(x0, top.x, e), Lerp(f0, top.y, e)); }); int swings = i == 0 ? 2 : phase > 1 ? 2 : 1;
                for (int k = 0; k < swings; k++)
                {   // high: lie low and let him go over. Low: be somewhere else
                    bool low = k == 1 || i == 1 && swings == 1; float l = low ? L + 26 : L - 34, from = a0; float hold = k == 0 && i == 1 ? .85f : .58f; tele = hold; facing = d; Sfx("charge", .7f, low ? .7f : 1); Trail(u => { float an = Lerp(from, -from, u); var f_ = Hung(an, l); return new Vector2(f_.x - Sin(an) * 105, f_.y - Cos(an) * 105); }, 170, hold, 7); yield return hold;
                    ram = true; Sfx("whip", .9f, .55f); Sfx("bell", .8f, low ? .6f : .8f); float T = .85f; yield return During(T, u => { float an = from * Mathf.Cos(u * PI); var h_ = Hung(an, l); Put(h_.x, h_.y); tiltTo = tilt = an * Mathf.Rad2Deg; if (low && Abs(an) < .4f) fx.Dust(cx, GY, 1, look.dust, 260); if (Rnd() < .5f) fx.Spark(cx, Foot, 1, look.mote, 60, 1.57f, 1, .12f, 1); }); ram = false; a0 = -a0; d = -d;
                }
                if (i == 0) { d = X < (lo + hi) / 2 ? 1 : -1; if (Sign(a0) != d) { float from = a0; ram = false; yield return During(.8f, u => { float an = from * Mathf.Cos(u * PI); var h_ = Hung(an, L - 34); Put(h_.x, h_.y); tiltTo = tilt = an * Mathf.Rad2Deg; }); a0 = -a0; } X = Clamp(X + d * 420, lo + edge, hi - edge); }
            }
            // lets go at the top of it
            rope = null; line.enabled = false; piv = 3.75f; Put(cx, Foot); tiltTo = 0; FacePlayer(); q.rise = .3f; float xx = cx, ff = Foot, tx = In(cx + Sign(cx - X) * 90, 110); WarnFloor(tx - 90, 180, .6f, 22); yield return During(.6f, k => Put(Lerp(xx, tx, k), Lerp(ff, GY, k * k))); aloft = false; Zone(tx - 80, GY - 50, 160, 50, .12f); Sfx("land", 1.2f, .6f); Shake(5); fx.Dust(tx, GY, 16, look.dust, 260); foreach (int s in new[] { -1, 1 }) Shockwave(tx + s * 60, s, 300, 30, new Opt { color = "#c8b8f4", life = 1.4f }); yield return .15f; yield return Open(1.15f);
        }
        float ropeK; /// Where his feet are when he hangs at angle a (radians, + to the right) on L px of rope.
        Vector2 Hung(float a, float L) { var r = rope ?? new Vector2(cx, Top); var hand = r + new Vector2(Sin(a), Cos(a)) * L; var l = Rot(new Vector2(-facing * palmL.x, palmL.y), a * Mathf.Rad2Deg); return new Vector2(hand.x - l.x * 32, hand.y + l.y * 32); }

        // ---- in the dream
        IEnumerator Overhead()
        {   // down through the floor, and out of the ceiling. It rains up there: drop, drop, wait, drop. One verse, straight down. Then he lets go, and falls the way a leaf does
            yield return Under(); yield return Along(null, .5f, 520); yield return .1f; over = true; Put(In(bead.cx, 130), Top + h); y = Top; Jumped(); tilt = tiltTo = 180; piv = 3.75f; yield return Along(null, .45f, 420); fx.Dust(cx, Top, 12, look.dust, 200, 1.57f); yield return Rise(true, .7f); aloft = true; facing = Ahead;
            q.staff = .1f; q.crouch = .5f; q.shudder = .6f; Hand(new Vector3(-30, 3.4f, -40)); int go = cx < (lo + hi) / 2 ? 1 : -1; var gaps = new[] { .42f, .42f, .85f, .5f }; for (int i = 0; i < gaps.Length; i++) { var f = TopW; Slow(f.x, f.y, In(bead.cx, 40), 1.05f); float x0 = cx, x2 = In(x0 + go * 150 * (gaps[i] + .25f) / .67f, 130); yield return During(gaps[i] + .25f, k => { x = Lerp(x0, x2, k) - w / 2; tilt = tiltTo = 180 + Sin(k * TAU) * 5; }); }
            q.shudder = q.crouch = 0; q.rise = .5f; q.mouth = 1; q.eye = 0; tele = .6f; var m = FaceW; WarnCircle(m.x, m.y, 60, .6f); Gather(m, 20, 200); yield return .6f; Verse(GapTo(bead.cx + Pick(-1, 1) * 120), 290); yield return .55f; q.mouth = q.rise = 0;
            // the leaf
            float X0 = cx, tx = In(bead.cx, 130); tiltTo = 0; over = false; q.eye = .4f; q.lift = 1; q.staff = -.3f; Hand(new Vector3(-60, 3.6f, 0)); float fa = Foot; WarnFloor(tx - 105, 210, 1.55f, 26); Sfx("hang", .8f, .6f); yield return During(1.5f, k => { float s = Sin(k * PI * 3) * (1 - k) * 130; Put(In(Lerp(X0, tx, Ez(k)) + s, 90), Lerp(fa, GY, k)); if (k > .25f) tiltTo = Cos(k * PI * 3) * 16 * (1 - k); ram = k > .8f; }); ram = false; tiltTo = 0; aloft = false; Zone(tx - 90, GY - 60, 180, 60, .14f); Sfx("slam", 1, .8f); Shake(6); fx.Dust(tx, GY, 18, look.dust, 300); foreach (int s in new[] { -1, 1 }) Shockwave(tx + s * 70, s, 300, 32, new Opt { color = "#a8efe0", life = 1.8f }); yield return .1f; yield return Open(1.2f);
        }
        /// A puffball that falls as slowly as everything else does here.
        void Slow(float X, float Y, float tx, float T) { WarnFloor(tx - 42, 84, T, 22); float t = T / speedMul, G = 700; var v = ArcVel(X, Y, tx, GY - 14, t, G); Fire(X, Y, v.x, v.y, new Opt { art = A_ + "puff", r = 13, gravity = G, life = 4, noScale = true, quiet = true, color = "#f4f0ff", onDie = Burst }); Sfx("spit", .9f, .7f); fx.Fluff(X, Y, 4, look.mote, 160); }
        IEnumerator Requiem()
        {   // from the cap in the middle of the wood: three verses, each with a breath in it, and puffballs between
            noStagger = true; yield return Under(); yield return Along((lo + hi) / 2 + 40, 0, 900); yield return Rise(false, .3f); yield return Mount(130); facing = Ahead; q.rise = q.eye = q.mouth = q.arm = q.lift = 1; q.staff = -.2f; Hand(new Vector3(-50, 3.6f, -10)); tele = 1; Sfx("charge", 1, .8f); Shake(3, 1); var f = FaceW; Gather(f, 30, 260); WarnCircle(f.x, f.y, 80, .9f); float c0 = cx, f0 = Foot - 3, clock = 0; void Sway() { clock += 1 / 60f; Steer(c0 + Sin(clock * 1.1f) * 170, f0 + Sin(clock * 2.2f) * 26); }
            yield return During(.9f, _ => { }); for (int k = 0; k < 3; k++) { facing = Ahead; Verse(GapTo(bead.cx + Pick(-1, 1) * Rand(60, 220)), 250); q.mouth = .4f; yield return During(.5f, _ => Sway()); if (k < 2) foreach (int d in new[] { -1, 1 }) { var t = TopW; Slow(t.x, t.y, In(bead.cx + d * Rand(110, 190), 40), 1.1f); } q.mouth = 1; yield return During(.8f, _ => Sway()); }
            noStagger = false; q.rise = q.eye = q.arm = q.lift = 0; q.mouth = .2f; q.droop = q.open = 1; q.staff = .7f; Hand(new Vector3(88, 3.3f, 0)); var s = steed; tiltTo = 0; yield return During(.7f, k => { Steer(cx, Lerp(f0, GY - 6, Ez(k))); }); steed = null; s.steed = false; s.mode = 3; aloft = false; Put(cx, GY); yield return 1.7f; Rest(); yield return .1f;   // the song leaves him hollow
        }

        // ---- keep still
        IEnumerator Still()
        {   // the bell stops. The whole wood has eyes. While they are shut, run; while they are open, do not so much as roll. He comes nearer each time
            noStagger = true; bool mare = phase > 2; if (mare) { yield return Fly(cx, GY - 30, .4f); yield return Land(.2f); } yield return Under(); Mood(mare ? "#c06a90" : "#6fb7b8", .22f, .5f, .15f); hushed = true; Sfx("bell", .5f, 1.7f); if (!told) { told = true; g.hud.Line("Sporecap Elder", "Keep still when it looks.", 2.6f); } foreach (var q_ in gaze) q_.lid = 0; yield return .9f; int n = mare ? 4 : 3;
            for (int i = 0; i < n; i++)
            {
                yield return Along(In(bead.cx + (i % 2 == 0 ? 1 : -1) * DirTo() * 260, 110), 0, i == 0 ? 460 : mare ? 560 : 420); yield return .2f; looking = .35f; Sfx("tick", 1.2f, .5f); yield return .4f; looking = 1; caught = .16f; Sfx("tick", 1.2f, .8f); float X = In(bead.cx, 60), hold = (mare ? .8f : 1f) + (i == n - 1 ? .35f : 0);
                if (i > 0) { yield return .2f; float after = hold - .2f + .62f; float bx = In(bead.cx, 60); Warn(bx - 60, GY - 200, 120, 200, after); marks.Add(new Mark { dur = after / speedMul, done = () => { g.Add(new Thorn(g, bx, GY, 110, 165, .35f, true)); Sfx("slam", .9f); Shake(5); fx.Dust(bx, GY, 12, look.dust, 300); } }); yield return hold - .2f; } else yield return hold;
                looking = 0; Sfx("tick", .8f, .4f); yield return .2f;
            }
            yield return .25f; hushed = false; Light(.5f); yield return Along(null, .7f, 420); yield return Rise(true, .75f); noStagger = false; yield return .1f; if (mare) { yield return Slump(1.7f); } else yield return Open(1.7f);
        }
        protected override void Think(float dt)
        {
            if (hover > 0) { x = Clamp(x + drift * 5.4f + Sin(age * 1.7f) * 1.1f, lo - 20, hi + 20 - w); y += Cos(age * 2.3f) * .8f; }
            if (looking >= 1 && !bead.dead) { caught -= dt; bool moves = Abs(bead.m.vx) > 46 || bead.m.vy < -80 || bead.m.dashing; if (moves && caught <= 0) { caught = .34f; float X = Clamp(bead.cx + bead.m.vx * .3f, arena.x + 40, arena.x + arena.w - 40); Prick(X, .48f); Sfx("warn", .7f, 1.3f); still_ = .4f; } } still_ -= dt;
        }

        // ---- the nightmare: the cap flies, and he hangs under it like a coat on a hook
        IEnumerator Aloft(float X, float up, float time) { aloft = true; piv = 6.4f; Limp(); q.split = 1; yield return Fly(X, GY - up, time); }
        IEnumerator Slump(float sec) { ram = false; hover = 0; yield return Land(.35f); nod_ = true; blinkT = sec; q.droop = 1; q.crouch = .7f; q.open = 1; int way = cx < (lo + hi) / 2 ? 1 : -1; yield return During(sec, k => x = In(cx + way * 1.5f, 90) - w / 2); nod_ = false; blinkT = 0; Rest(); yield return .1f; }   // it has to shut its eyes some time, and then it only drags him along
        IEnumerator Swoop()
        {   // from high on one side to high on the other, by way of the ground: hit, hit, wait, hit
            int d = cx < (lo + hi) / 2 ? 1 : -1; yield return Aloft(d > 0 ? lo + 120 : hi - 120, 210, .65f); for (int i = 0; i < 3; i++)
            {
                float x0 = cx, x1 = d > 0 ? hi - 120 : lo + 120, len = Abs(x1 - x0), mk = Clamp(Abs(bead.cx - x0) / len, .25f, .75f), hold = i == 2 ? 1 : .64f; facing = d; System.Func<float, float> low = u => GY - 210 + 200 * Mathf.Exp(-Mathf.Pow((u - mk) * len / 210, 2)); Trail(u => { float e = Lerp(mk - 400 / len, mk + 400 / len, u); e = Mathf.Clamp01(e); return new Vector2(Lerp(x0, x1, e), low(e) - 125); }, 220, hold, 9); tele = hold; Sfx("charge", .8f, .6f); if (i == 2) { blinkT = .4f; } float xs = cx; yield return During(hold, k => { x = xs - d * 34 * Sin(k * PI / 2) - w / 2; tiltTo = d * 12 * k; });
                ram = true; Sfx("whip", 1, .5f); float xa = cx, was = cx; yield return During(len / 860, k => { float e = .5f - Cos(k * PI) / 2; e = Lerp(k, e, .6f); Put(Lerp(xa, x1, e), low(e)); tiltTo = Clamp((cx - was) * -2.6f, -46, 46); was = cx; if (Foot > GY - 50) fx.Dust(cx, GY, 1, look.dust, 300); if (Rnd() < .3f) fx.Fluff(cx, Foot - 40, 1, new Color(1, .7f, .82f), 60); }); ram = false; tiltTo = 0; d = -d; yield return i == 0 ? .1f : .05f;
            }
            yield return Slump(1.25f);
        }
        IEnumerator Stamp()
        {   // over Bead's head, and down, like somebody putting a hat on a mouse. Down, down, wait, down
            yield return Aloft(cx, 230, .4f); for (int i = 0; i < 4; i++)
            {
                float x0 = cx, f0 = Foot, T = i == 0 ? .5f : .34f; float tx = In(bead.cx, 100); yield return During(T, k => { tx = In(bead.cx, 100); Put(Lerp(x0, tx, Ez(k)), Lerp(f0, GY - 236, Ez(k))); }); float hold = i == 2 ? .8f : .4f; WarnCircle(tx, GY - 60, 112, hold + .1f); WarnFloor(tx - 112, 224, hold + .1f, 20); tele = hold; q.crouch = -.2f; Sfx("rustle", .8f, .6f); if (i == 2) blinkT = .45f; yield return During(hold, k => Put(tx + Sin(k * 40) * 3 * k, GY - 236 - k * 16)); ram = true; float fa = Foot; Sfx("whip", .9f, .5f); yield return During(.13f, k => Put(tx, Lerp(fa, GY, k * k))); ram = false; q.crouch = 1; q.droop = 1; Squash(1.3f, .7f); Zone(tx - 112, GY - 120, 224, 120, .14f); Sfx("slam", 1.1f, .7f); Shake(7); g.cam.Kick(0, 5); fx.Dust(tx, GY, 18, look.dust, 340); fx.Fluff(tx, GY - 20, 12, look.mote, 300);
                foreach (float v in i == 3 ? new[] { -300f, -190, 190, 300 } : new[] { -230f, 230 }) Spore(tx + Sign(v) * 60, GY - 60, v, -330, 620, 9); yield return .2f; Limp();
            }
            yield return Slump(1.35f);
        }
        IEnumerator Whirl()
        {   // spinning like a dropped plate, right across everything you could be standing on: the floor is the place to be. Then back along the floor, as far as where you were
            int d = cx < (lo + hi) / 2 ? 1 : -1; yield return Aloft(d > 0 ? lo + 110 : hi - 110, 76, .6f); for (int i = 0; i < 2; i++)
            {
                bool low = i == 1; float foot = low ? GY - 6 : GY - 76, x0 = cx, x1 = d > 0 ? hi - 110 : lo + 110, hold = low ? .85f : .68f, f0 = Foot; if (low) x1 = d > 0 ? Clamp(bead.cx + 30, x0 + 200, x1 - 200) : Clamp(bead.cx - 30, x1 + 200, x0 - 200); float W = low ? 280 : 270; float cy_ = foot - 140; WarnLine(x0, cy_, x1, cy_, W, hold); tele = hold; Sfx("charge", .8f, .7f); q.droop = .2f; Hand(new Vector3(0, 3.7f, 0)); q.staff = 1.5f; q.lift = .9f; float a = 0; yield return During(hold, k => { Put(x0, Lerp(f0, foot, k)); a += k * .5f; facing = Mathf.Repeat(a, 2) < 1 ? 1 : -1; });
                ram = true; Sfx("whip", 1, .5f); float next = 0; int steps = 0; yield return During(Abs(x1 - x0) / 620, k => { Put(Lerp(x0, x1, k), foot + Sin(k * 20) * 4); a += .16f; facing = Mathf.Repeat(a, 2) < 1 ? 1 : -1; if (k > next) { next += .2f; Sfx("whip", .5f, .6f); if (!low && steps++ > 0) Slow(cx, Foot - 20, cx, .9f); } }); ram = false; d = -d; yield return .1f;
            }
            Limp(); FacePlayer(); yield return Slump(1.4f);
        }
        IEnumerator Teeth()
        {   // the wood shuts its mouth on Bead: every other place, then the places between, then the first again
            int side = cx < (lo + hi) / 2 ? 1 : -1; yield return Aloft(side > 0 ? lo + 130 : hi - 130, 200, .55f); hover = 1; drift = side; float at = bead.cx + 61, a0 = arena.x + 40, a1 = arena.x + arena.w - 40; for (int k = 0; k < 3; k++) { facing = DirTo(); tele = .7f; q.shudder = .5f; for (float X = at + (k % 2) * 61 - 122 * 12; X < a1; X += 122) if (X > a0) Prick(X, k == 2 ? 1 : .75f); Sfx("warn", .7f, .7f); yield return k == 1 ? 1.05f : .8f; Sfx("slam", .7f, 1.2f); Shake(3); if (k == 1 && Rnd() < .6f) { var t = TopW; Slow(t.x, t.y, In(bead.cx, 40), 1.2f); } }
            q.shudder = 0; hover = drift = 0; yield return .1f; Chain("stamp");
        }

        // ================================================================= what belongs to the place
        void DrawStage(float dt)
        {
            for (int i = 0; i < kids.Count; i++) { var k = kids[i]; bool on = mode != "dying" || k.up > 4; k.r.enabled = on; if (!on) continue; float bob = k.up > 1 ? Sin(age * .8f + k.seed) * 9 : 0, br = 1 + Sin(age * 1.1f + (k.up > 1 ? k.seed : 0)) * .04f, shy = mode == "dormant" ? Mathf.Clamp01(1.3f - Abs(bead.cx - k.x) / 70) * .35f : 0; k.r.transform.position = U.W(k.x + (k.up > 1 ? Sin(age * .4f + k.seed) * 14 : 0), GY + 1 - k.up - bob); k.r.transform.localScale = new Vector3(k.k / br, k.k * br * (1 - shy) * (1 - k.bow * .35f), 1); k.r.transform.localRotation = Quaternion.Euler(0, 0, k.lean + k.bow * (k.x < cx ? -34 : 34) + (k.up > 1 ? Sin(age * .7f + k.seed) * 18 : 0)); k.r.sortingOrder = i % 3 == 0 ? Art.Actor + 6 : Art.Actor - 1; }
            stem.enabled = hid; if (hid) { var c = World(Crown); stem.transform.position = U.W(c.x + facing * 6, GY + 3); stem.transform.localScale = new Vector3(1.05f, Max(.02f, (GY - c.y) / 32 + .25f) / 3, 1); }
            foreach (var r in rafts) { float s = Mathf.SmoothStep(0, 1, r.k), wob = r.mode == 1 ? Sin(age * 60) * 2.4f : 0, awake = phase > 2 && r.mode == 1 ? 1 : Mathf.Clamp01(r.t) * (r.mode == 0 ? 1 : 0); r.pic.transform.position = U.W(r.x + wob, r.y + r.dip); r.pic.transform.localScale = new Vector3(.94f, .94f, 1) * Max(.01f, s); r.pic.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * .8f + r.seed) * 1.6f + (r.mode == 2 ? (1 - r.k) * 50 : 0)); r.pic.color = Color.white.A(r.k); r.shut.enabled = awake < .2f; r.shut.color = Color.white.A(r.k); r.eyes.enabled = awake >= .2f; r.eyes.transform.localScale = new Vector3(.8f, .8f * Mathf.Clamp01(awake * 2), 1); }
            foreach (var q_ in gaze) { q_.lid = Mathf.MoveTowards(q_.lid, hushed ? looking >= 1 ? 1 : looking > 0 ? .3f : .07f : 0, dt * 9); q_.r.enabled = q_.lid > .02f; if (!q_.r.enabled) continue; var lk = new Vector2(bead.cx - q_.at.x, bead.cy - q_.at.y).normalized * 6 * looking; q_.r.transform.position = U.W(q_.at.x + lk.x, q_.at.y + lk.y); q_.r.transform.localScale = new Vector3(1, q_.lid, 1) * q_.size * (still_ > 0 ? 1.25f : 1); q_.r.color = (still_ > 0 ? new Color(1, .55f, .62f) : Color.white).A(looking > 0 ? 1 : .5f); }
            line.enabled = rope != null && !under; if (line.enabled) { var a = rope.Value; var e = Sim(rig.root.TransformPoint(palmL)); bool held = aloft; float L0 = 190 * ropeK; var b = held ? new Vector2(e.x, e.y) : new Vector2(a.x, a.y + L0); for (int i = 0; i < 9; i++) { float u = i / 8f; var c = Vector2.Lerp(a, b, u); c.x += Sin(u * PI) * Sin(age * 6) * (held ? 3 : 9); line.SetPosition(i, U.W(c.x, c.y)); } }
            float dark = mode != "fight" ? 0 : hushed ? .9f : phase > 2 ? 1.5f : 0; lamp.intensity = Mathf.Lerp(lamp.intensity, dark, U.Damp(5, dt)); lamp.color = phase > 2 ? new Color(1, .7f, .82f) : new Color(.7f, .95f, 1); var lt = hushed ? new Vector2(bead.cx, bead.cy) : TopW; lamp.transform.position = U.W(lt.x, lt.y + 60);
        }

        // ================================================================= the puppet
        bool wasHid, wasLoose; float cenA, cenV; Vector2 cenP, cenW, hangV; bool cenInit; Vector3 free = Beard, freeTo = Beard; static readonly Vector3 Beard = new Vector3(52, 2.0f, 40); Vector2 handAt = new Vector2(-3.5f, 3), tail1, tail2, tailV, chin1, chinV; bool hung;
        /// The hand that is not on the crook: where it points (0 ahead, 90 down, less than 0 up), how far it reaches, how the hand turns. With nothing said it goes back to his beard.
        void Hand(Vector3? v = null) => freeTo = v ?? Beard;
        Transform Bone(string n) => skin.by[n].transform; SpriteRenderer Pic(string n) => skin.by[n];
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        void Set(string n, Vector2 at, float deg, float kx = 1, float ky = 1) { var t = Bone(n); t.localPosition = at; t.localRotation = Quaternion.Euler(0, 0, deg); t.localScale = new Vector3(kx, ky, 1); }
        /// Two bones and a hand. The mouth of the sleeve falls from the elbow whatever the arm does.
        Vector2 Arm(string far, Vector2 s, Vector2 w, float turn, string hand)
        {
            var d = w - s; float m = Clamp(d.magnitude, .5f, LU + LF - .02f), be = Ang(d), A = Mathf.Acos(Clamp((LU * LU + m * m - LF * LF) / (2 * LU * m), -1, 1)) * Mathf.Rad2Deg; var el = s + Dir(be + A) * LU; var end = s + Dir(be) * m; float fa = Ang(end - el); Set("upper" + far, s, be + A - 90); Set("fore" + far, el, fa - 90); float hangs = Mathf.DeltaAngle(0, fa - 90); Set("cuff" + far, el + Dir(fa) * .12f, hangs * (Abs(hangs) > 90 ? .4f : .32f) + Sin(age * 1.7f + s.x) * 2 + vx * facing * .03f); Set(hand, end, turn); return end;
        }
        protected override void Draw(float dt)
        {
            if (rig == null) return; bool cut = sink > .01f; var now = cut ? buried : whole; if (now != skin) { skin.rig.root.gameObject.SetActive(false); skin = now; rig = skin.rig; rig.root.gameObject.SetActive(true); rig.Pose(0); } if (cut) flashT = 0;
            songT -= dt; bool P2 = phase >= 2; float br = Sin(age * (mode == "dormant" ? 1.2f : 1.8f)), step = Abs(Sin(rig.walk)) * rig.going; if (aloft) { rig.going = 0; step = 0; } rig.root.localPosition = new Vector3(0, -sink * Deep + step * .07f, 0); { var tq = Quaternion.Euler(0, 0, tilt); var pv = new Vector3(0, piv, 0); body.localRotation = tq; body.localPosition += pv - tq * pv; } var bob = new Vector2(0, br * .035f);
            float shud = p.shudder * Sin(age * 46) * 1.4f, st = Stoop + br * .7f, nod = Nod + Sin(age * .9f) * 1.3f + shud, tip = Tip + Sin(age * .9f + .5f) * 1.2f + shud * 1.4f; if (hid) { tip = 1 + Sin(age * .7f); nod = 0; } Vector2 hip = Hip, nape = Nape + bob, crown = Crown + bob * 1.6f; Vector2 T(float X, float Y) => hip + Rot(new Vector2(X, Y), st) + bob * .6f; float big = 1 + p.split * .3f; Vector2 C(float X, float Y) => crown + Rot(new Vector2(X * big, Y * big), tip);
            Set("robe", hip, -vx * facing * .012f + Sin(age * 1.1f) * .5f, 1 + p.crouch * .1f, (hip.y + .06f) / 3.1f); Set("torso", hip + bob * .3f, st); Set("shawl", hip + bob * .5f, st + Sin(age * 1.3f) * .8f);
            var nk = crown + Rot(new Vector2(.12f, -.35f), nod) - nape; Set("neck", nape - nk.normalized * .1f, Mathf.Atan2(-nk.x, nk.y) * Mathf.Rad2Deg, 1, Max(.5f, (nk.magnitude + .2f) / 1.4f));
            foreach (var n in new[] { "hood", "face", "scar", "eyes", "lids" }) Set(n, crown, nod); Set("eyes.glow", crown + Rot(new Vector2(0, -.74f), nod), nod); Set("mouth", crown + Rot(new Vector2(-.33f, -1.42f), nod), nod, .55f + p.mouth * .5f, Max(.05f, p.mouth * 1.05f + (songT > 0 ? .15f : 0)));
            float csx = big + p.crouch * .02f + p.rise * .02f, csy = big - br * .012f + p.rise * .05f - p.crouch * .04f; foreach (var n in new[] { "cap", "crack" }) Set(n, crown, tip, csx, csy); Set("gills", crown + Rot(new Vector2(0, -.36f), tip), tip, big, big + p.rise * .35f); Set("gills.glow", C(.3f, -.45f), tip, big, big);
            float eye = mode == "dormant" ? 0 : p.eye, blink = Mathf.Repeat(age, 4.3f) < .12f ? 0 : 1; bool shut = eye * blink < .3f; Pic("lids").enabled = shut; Pic("eyes").enabled = !shut; Pic("eyes.glow").color = Color.white.A(eye * blink * (tele > 0 ? .9f : .5f) * (.9f + br * .1f)); Pic("mouth").enabled = p.mouth > .06f;
            Pic("crack").enabled = P2; Pic("scar").enabled = P2; Pic("tear").enabled = Pic("tear.glow").enabled = false; float wk = p.split * (blinkT > 0 ? .08f : 1); foreach (var n in new[] { "seam", "wake", "wake.glow" }) Set(n, crown, tip, csx, csy); Pic("seam").enabled = p.split < .1f; Pic("wake").enabled = Pic("wake.glow").enabled = p.split > .06f; if (p.split > .06f) { Bone("wake").localScale = new Vector3(csx, csy * Lerp(.35f, 1, p.split), 1); Bone("wake.glow").localScale = new Vector3(csx, csy, 1); Pic("wake.glow").color = Color.white.A(Mathf.Clamp01(wk * (tele > 0 ? 1.2f : .95f))); }
            float gl = .25f + .1f * br + (P2 ? .15f : 0) + p.shudder * .4f + p.rise * .3f; Pic("gills.glow").color = Color.white.A(gl); var mn = C(2.9f, -.3f); Set("moon", mn, Sin(age * 1.6f) * 6 + cenA * 20, .8f, .8f); Set("moon.glow", mn + new Vector2(0, -.65f), 0, .8f, .8f); Pic("moon.glow").color = Color.white.A(gl * .9f);
            var grown = skin.sprigs; for (int i = 0; i < grown.Count; i++) { bool on = i < (phase >= 3 ? 5 : P2 ? 3 : 1); grown[i].GetComponent<SpriteRenderer>().enabled = on; float sway = Sin(age * 2.1f + i) * 4 + shud * 3; var at = i switch { 0 => C(2.2f, .34f), 1 => T(.0f, 2.36f), 2 => T(.86f, 1.5f), 3 => C(-1.7f, .22f), _ => T(1.02f, .82f) }; float a = i switch { 0 => tip - 14, 1 => st - 16, 2 => st - 48, 3 => tip + 18, _ => st - 66 }; grown[i].localPosition = at; grown[i].localRotation = Quaternion.Euler(0, 0, a + sway); grown[i].localScale = new Vector3(i % 2 == 0 ? .85f : -.7f, i % 2 == 0 ? .85f : .7f, 1); }
            // feet of root, shuffling under the hem
            for (int i = 0; i < 3; i++) { float ph = rig.walk + i * 2.1f, g = rig.going; string n = "root" + (i == 0 ? "" : (i + 1).ToString()); Set(n, new Vector2((i == 0 ? 1.0f : i == 1 ? -.35f : .5f) + Sin(ph) * .22f * g, .08f + Max(0, Cos(ph)) * .16f * g), 0, i == 0 ? -.9f : .95f, .95f); }
            // the crook, in the far hand. It stands on the floor unless he lifts it
            float s = p.staff, cs = Mathf.Cos(s), pl = Mathf.Clamp01(1 - p.lift * 1.4f) * Mathf.Clamp01((cs - .55f) * 5); var sh = T(-.92f, 1.72f); var want = sh + new Vector2(-2.75f - p.lean * .2f, -1.5f - p.crouch * .1f) + new Vector2(.5f, 2.35f) * p.lift + new Vector2(0, p.rise * .25f); if (s > 1) want += new Vector2(-.35f, .3f) * (s - 1); if (s < 0) want.x += -s * 1.1f; if (cs < .3f) want.y = Max(want.y, .45f - 4.5f * cs); { var d = want - sh; if (d.magnitude > LU + LF - .05f) want = sh + d.normalized * (LU + LF - .05f); } handAt = want;
            float deg = s * Mathf.Rad2Deg; var up = Rot(Vector2.up, deg); float slide = cs > .1f ? 2.96f - handAt.y / cs : 0; slide = Max(slide, 0) + Min(slide, 0) * pl; var grip = handAt + up * slide; Set("staff", grip, deg); Arm("", sh, handAt, deg * .8f, "hand"); Bone("hand").localRotation = Quaternion.Euler(0, 0, deg);
            free = Vector3.Lerp(free, freeTo, U.Damp(13, dt)); var sn = T(-.5f, 1.72f); var fv = free; bool idle = freeTo == Beard; if (idle) fv.y += Sin(age * 1.1f) * .12f; var fw = sn + Dir(fv.x) * fv.y; if (!aloft) fw.y = Max(fw.y, .8f); palmL = Arm("2", sn, fw, fv.x + fv.z - 90 + Sin(age * 1.7f) * 3, "palm");
            // what trails: the peak of the cap and the beard drag behind the head
            var root = C(.38f, 1.72f); var t0 = root + Rot(new Vector2(1.5f, .75f), tip * .6f); var t1 = root + Rot(new Vector2(2.7f, -.5f), tip * .3f) + new Vector2(0, -p.droop * .4f); Vector2 off = new Vector2(rig.root.position.x * -facing, 0); if (!hung || dt > .2f) { tail1 = t0 - off; tail2 = t1 - off; chin1 = crown + new Vector2(-.7f, -4.6f) - off; hung = true; }
            Vector2 Drag(ref Vector2 pos, ref Vector2 vel, Vector2 to, float k, float damp) { float h = Min(dt, .03f); vel += (to - off - pos) * k * h; vel *= Mathf.Exp(-damp * h); pos += vel * h; var o = pos + off - to; if (o.magnitude > 1.3f) pos = to - off + o.normalized * 1.3f; return pos + off; }
            var a1 = Vector2.Lerp(t0, t1, .1f); var e1 = Drag(ref tail2, ref tailV, t1, 60, 6); var lag = e1 - t1; Hang(skin.tail, root, root + Rot(new Vector2(.5f, .75f), tip), a1 + lag * .4f, e1 + new Vector2(0, Sin(age * 1.4f) * .06f)); Set("tassel", e1, -lag.x * 26 + Sin(age * 1.9f) * 5, .85f, .85f);
            var cn = crown + Rot(new Vector2(-.36f, -1.72f), nod); float len = Max(.6f, Min(3.3f, cn.y - .1f)); var b0 = cn + new Vector2(-.18f - p.lean * .3f, -len); var b1 = Drag(ref chin1, ref chinV, b0, 44, 5); b1.y = Max(b1.y, .06f); var bend = Rot(new Vector2(-.1f, -len * .34f), nod * .5f); Hang(skin.beard, cn, cn + bend, Vector2.Lerp(cn, b1, .66f) + new Vector2(.16f + Sin(age * 1.3f) * .05f, 0), b1);
            for (int i = 0; i < 2; i++) { var w0 = crown + Rot(new Vector2(i == 0 ? -.62f : .0f, -1.32f), nod); var w1 = w0 + new Vector2(i == 0 ? -.55f : .5f, -2.0f) + (b1 - b0) * .5f + new Vector2(Sin(age * 1.5f + i) * .08f, 0); w1.y = Max(w1.y, .1f); Hang(skin.wisps[i], w0, w0 + new Vector2(i == 0 ? -.42f : .34f, -.2f), w0 + new Vector2(i == 0 ? -.3f : .3f, -1.2f), w1); }
            if (hid != wasHid) { wasHid = hid; foreach (var sk in new[] { whole, buried }) { foreach (var kv in sk.by) kv.Value.forceRenderingOff = hid && !(kv.Key is "cap" or "gills" or "gills.glow" or "tassel" or "moon" or "moon.glow" || kv.Key.StartsWith("sprig")); sk.beard.forceRenderingOff = sk.wisps[0].forceRenderingOff = sk.wisps[1].forceRenderingOff = hid; } }
            bool loose = p.split > .3f; if (loose != wasLoose) { wasLoose = loose; foreach (var sk in new[] { whole, buried }) foreach (var n in new[] { "cap", "crack", "seam", "wake", "wake.glow", "moon" }) sk.by[n].sortingOrder += loose ? 30 : -30; }
            Censer(dt, grip + Rot(new Vector2(-1.18f, 3.5f), deg));
            // underground
            float edge = over ? Top : GY; int sgn = over ? -1 : 1; if (cut) { mask.transform.localScale = new Vector3(60, 16, 1); mask.transform.position = U.W(cx, edge - 254 * sgn); } bool heap = sink > .6f && mode != "dormant" && !(mode == "intro" && !Met); mound.enabled = fin.enabled = heap; if (heap) { float k = Mathf.Clamp01((sink - .6f) * 4); mound.transform.position = U.W(cx, edge + 2 * sgn); mound.transform.localScale = new Vector3(1.15f, k * (1.2f + Sin(age * 17) * .06f) * sgn, 1); fin.enabled = !over; fin.transform.position = U.W(cx - facing * 10, GY - 22 * k); fin.transform.localScale = new Vector3(facing < 0 ? .62f : -.62f, .62f * k, 1); fin.transform.localRotation = Quaternion.Euler(0, 0, facing * (6 + Sin(age * 15) * 7)); mound.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 13) * 1.1f); }
            for (int i = 0; i < 12; i++) { bool on = ringT >= 0; minis[i].enabled = on; if (!on) continue; float a = i / 12f * TAU, k = Mathf.Clamp01(ringT * 3.2f - i % 3 * .25f) * Mathf.Clamp01((1.35f - ringT) * 5); k *= 1 + Mathf.Clamp01(1 - ringT * 2) * Sin(ringT * 26) * .2f; minis[i].transform.position = U.W(ringX + Cos(a) * 114, (over ? Top : GY) + (1 + Sin(a) * 5) * sgn); minis[i].transform.localScale = new Vector3(1, sgn, 1) * (Max(0, k) * (1.35f + .35f * Sin(i * 2.7f))); minis[i].transform.localRotation = Quaternion.Euler(0, 0, -Cos(a) * 14 + Sin(age * 5 + i) * 4); }
            // sleep, drifting off him
            bool zz = !under && (stunned || nod_ || p.open > .5f && mode == "fight" && p.eye < .4f || mode == "dying" && dieT > 1.1f); for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(age * .5f + i / 3f, 1); zs[i].enabled = zz; if (!zz) continue; var f = FaceW; zs[i].transform.position = U.W(f.x + facing * (52 + u * 50) + Sin(u * 9) * 6, f.y + 14 - u * 92); zs[i].transform.localScale = Vector3.one * (.5f + u * .6f); zs[i].color = Color.white.A(Mathf.Sin(u * PI)); }
            foreach (var o in rings) DrawSong(o); DrawStage(dt);
        }
        static readonly Vector3[] hp = new Vector3[16];
        void Hang(LineRenderer l, Vector2 a, Vector2 b, Vector2 c, Vector2 d) { for (int i = 0; i < 16; i++) { float t = i / 15f, u = 1 - t; hp[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; } l.SetPositions(hp); }
        void Censer(float dt, Vector2 hangLocal)
        {   // a real pendulum, unless a swing is carrying it somewhere
            Vector2 hang = body.TransformPoint(hangLocal + (Vector2)rig.root.localPosition); const float R = 1.35f; if (!cenInit) { cenInit = true; cenP = hang; cenW = hang + Vector2.down * R; } dt = Max(dt, 1e-4f); var v = (hang - cenP) / dt; var ac = Vector2.ClampMagnitude((v - hangV) / dt, 38); if (dt > .002f) { hangV = v; cenP = hang; cenV += (-(44 + ac.y) * Mathf.Sin(cenA) - ac.x * Mathf.Cos(cenA)) / R * dt; cenV *= Mathf.Exp(-dt * 3.2f); cenA = Mathf.Clamp(cenA + cenV * dt, -1.1f, 1.1f); }
            Vector2 free = hang + new Vector2(Mathf.Sin(cenA), over ? Mathf.Cos(cenA) : -Mathf.Cos(cenA)) * R; float floor = over ? -9999 : -GY / 32 + (censerAt != null ? 1.1f : 1.8f) - sink * Deep; if (censerAt != null) { Vector2 to = U.W(censerAt.Value.x, censerAt.Value.y); to.y += .8f; to = hang + Vector2.ClampMagnitude(to - hang, 2.2f); cenW = Vector2.Lerp(cenW, to, U.Damp(30, dt)); cenA = Mathf.Clamp(Mathf.Atan2(cenW.x - hang.x, hang.y - cenW.y), -1.6f, 1.6f); cenV = 0; } else cenW = Vector2.Lerp(cenW, free, U.Damp(sink > 0 ? 200 : 26, dt)); if (cenW.y < floor) cenW.y = floor;
            Vector2 a = rig.root.InverseTransformPoint(hang), b = rig.root.InverseTransformPoint(cenW), d = b - a; float ang = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg; var ch = Bone("chain"); ch.localPosition = a; ch.localRotation = Quaternion.Euler(0, 0, ang); ch.localScale = new Vector3(1, Max(.2f, d.magnitude / 1.68f), 1); var ce = Bone("censer"); ce.localPosition = b; ce.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(ang * (censerAt != null ? 1 : .7f), -100, 100)); var gw = Bone("censer.glow"); gw.localPosition = b + (Vector2)(ce.localRotation * Vector3.down) * .9f; Pic("censer.glow").color = Color.white.A(.45f + .12f * Sin(age * 5) + (tele > 0 ? .25f : 0)); if (mode != "dying" && !under && Rnd() < dt * 9) { var w = (Vector2)cenW * new Vector2(32, -32); fx.Fluff(w.x, w.y + 20, 1, look.mote, 40, -1.57f, .8f, .22f, .9f); }
        }
        void DrawSong(Song s)
        {
            float al = Min(1, (s.max - s.r) / 300) * Mathf.Clamp01((s.r - 20) / 40) * (s.ghost ? .75f : 1), a0 = s.gapA + s.gw, span = TAU - s.gw * 2; for (int i = 0; i <= 160; i++) { float a = a0 + span * i / 160, r = s.r + Sin(a * 10 + s.r * .05f); s.l.SetPosition(i, U.W(s.x + Cos(a) * r, s.y + Sin(a) * r)); } s.l.startColor = s.l.endColor = Color.white.A(al); for (int i = 0; i < s.z.Length; i++) { float a = a0 + span * (i + .5f) / s.z.Length; var t = s.z[i].transform; float R = s.r - 20; t.position = U.W(s.x + Cos(a) * R, s.y + Sin(a) * R); t.localRotation = Quaternion.Euler(0, 0, Sin(age * 4 + i) * 12); t.localScale = Vector3.one * Min(.62f, s.r / 260); s.z[i].color = Color.white.A(al * .9f); }
        }

        /// A cloud of sleep: spores that hang where they were spilled.
        class Bloom : Ent
        {
            public float life; readonly float max; readonly Boss who; readonly SpriteRenderer a, c; readonly float seed;
            public Bloom(Game g, Boss who, float X, float floor, float W, float H, float life) : base(g, X - W / 2, floor - H, W, H, "bloom") { this.who = who; this.life = max = life; seed = Rnd() * 9; a = Art.Put(tr, A_ + "cloud", Art.Actor + 6, new Vector2(0, H / 64)); c = Art.Put(tr, A_ + "cloud", Art.Actor + 7, new Vector2(0, H / 64)); c.flipX = true; }
            public override bool Harmful => age > .18f && life > .25f && who.mode == "fight";
            public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 8, y + 10, w - 16, h - 10); }
            public override void Step(float dt) { if ((life -= dt) <= 0) dead = true; else if (Rnd() < dt * 7) g.fx.Spark(cx + Rand(-.45f, .45f) * w, cy + Rand(-.4f, .3f) * h, 1, g.look.mote, 40, -1.57f, 1, .1f, .9f); }
            public override void Render(float al, float dt) { base.Render(al, dt); float k = Min(1, age * 6), f = Mathf.Clamp01(life * 3), pop = 1 + Mathf.Clamp01(.3f - age) * .8f; for (int i = 0; i < 2; i++) { var r = i == 0 ? a : c; float u = age * (i == 0 ? 1.1f : 1.5f) + seed + i * 2; r.color = Color.white.A(k * f * (i == 0 ? .8f : .5f)); r.transform.localScale = new Vector3(w / 32 / 3.9f * (1 + Mathf.Sin(u) * .05f), h / 32 / 2.75f * (1 + Mathf.Cos(u * 1.2f) * .06f), 1) * k * pop * (i == 0 ? 1 : .84f) * (1 + (1 - f) * .25f); r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * .7f) * 5); } }
        }
        /// The wet brushstroke a swing leaves on the air.
        class Smear : Ent
        {
            readonly SpriteRenderer r; readonly Vector2 size; public Smear(Game g, float X, float Y, float W, float H, float deg, int f) : base(g, X, Y, 1, 1, "smear") { r = Art.Put(tr, A_ + "smear", Art.Actor + 13, default, 1, f < 0 ? deg : -deg, false); size = new Vector2(W / 8f * (f < 0 ? 1 : -1), H / 2.2f); r.transform.localScale = size; }
            public override void Step(float dt) { if (age > .2f) dead = true; } public override void Render(float al, float dt) { base.Render(al, dt); float k = age / .2f; r.color = Color.white.A(1 - k * k); r.transform.localScale = new Vector3(size.x * (.86f + .18f * k), size.y * (1 - k * .45f), 1); }
        }
        /// Roots with bead tips, up out of the floor and back.
        class Thorn : Ent
        {
            float life; readonly SpriteRenderer r; readonly bool big; readonly float size;
            public Thorn(Game g, float X, float floor, float W, float H, float life, bool big) : base(g, X - W / 2, floor - H, W, H, "thorn") { this.life = life; this.big = big; r = Art.Put(tr, A_ + (big ? "spikes" : "spike"), Art.Actor + 5); r.flipX = Rnd() < .5f; size = big ? 1 : Rand(.95f, 1.1f); }
            public override bool Harmful => life > .07f; public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 4, y + 8, w - 8, h - 8); } public override void Step(float dt) { if ((life -= dt) <= -.14f) dead = true; }
            public override void Render(float al, float dt) { base.Render(al, dt); float up = Mathf.Clamp01(age / .06f), k = up * Mathf.Clamp01((life + .14f) / .2f); r.transform.localScale = new Vector3(size * (.8f + .2f * k), k * size * (1 + Mathf.Clamp01(.16f - age) * .9f), 1); r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 50) * Mathf.Clamp01(.3f - age) * 6); }
        }
    }
}
