using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Frozen Stag, Keeper of the Reliquary: it froze its bead so that nothing would ever change, and has stood over it since.
    /// Wherever it sets a hoof the cold takes root: ice splits the floor, falls from the vault, and at last grows into a forest in a snowstorm.
    [BossId("rimehorn")]
    public class Rimehorn : Boss
    {
        static readonly Color Rime = new Color(.85f, .96f, 1), Cold = new Color(.56f, .92f, 1), Warm = new Color(1, .8f, .45f);

        // ================================================================= pose: every channel eases toward its target
        class Ch { public float v, t, k = 1; public static implicit operator float(Ch c) => c.v; }
        readonly Ch neck = new Ch { k = 1.3f }, nod = new Ch { k = 1.3f }, rear = new Ch(), crouch = new Ch(), paw = new Ch { k = 2 }, jaw = new Ch(), kick = new Ch { k = 1.7f }, knee = new Ch(), open = new Ch(), lie = new Ch { v = 1, t = 1, k = .5f }, skid = new Ch { k = 1.6f }, grow = new Ch { k = .35f }, look_ = new Ch { k = .4f }; readonly Ch[] all; float snap;
        void Pose(float n, float d, float r = 0, float c = 0, float j = 0) { neck.t = n; nod.t = d; rear.t = r; crouch.t = c; jaw.t = j; } void Stand() => Pose(0, 0); void Strike(float t = .16f) => snap = t;
        // the skeleton, in drawing units: y up, facing left, floor at 0
        static readonly Vector2 Hip = new Vector2(2.25f, 4.375f), Neck = new Vector2(-2.1875f, 5.469f), Head = new Vector2(-4, 8.125f), MouthAt = new Vector2(-6.3f, 6.25f), EyeAt = new Vector2(-4.67f, 7.93f), CrownAt = new Vector2(-4.48f, 11.6f), FaceAt = new Vector2(-4.83f, 7.5f);
        static readonly Vector2[] Joint = { new Vector2(2.11f, 4.34f), new Vector2(2.58f, 4.375f), new Vector2(-1.95f, 4.28f), new Vector2(-2.34f, 4.375f) }; static readonly float[] FootX = { 2.34f, 2.97f, -1.84f, -2.58f }, Beat = { 0, .7f, 3.4f, 4.1f }, Trot = { 0, PI, PI * 1.25f, PI * .25f };
        float rB, rN, rH, drop, gait, gaitK, stride = 1; bool gallop; readonly Vector2[] foot = new Vector2[4];
        static Vector2 Rot(float deg, Vector2 v) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        Vector2 OnBody(Vector2 p) => new Vector2(Hip.x, Hip.y - drop) + Rot(rB, p - Hip); Vector2 OnNeck(Vector2 p) => OnBody(Neck) + Rot(rN, p - Neck); Vector2 OnHead(Vector2 p) => OnNeck(Head) + Rot(rH, p - Head);
        Vector2 Sim(Vector2 p) => new Vector2(cx - facing * p.x * 32, y + h - p.y * 32); Vector2 Mouth => Sim(OnHead(MouthAt)); Vector2 Eye => Sim(OnHead(EyeAt)); Vector2 Crown => Sim(OnHead(CrownAt));

        // ================================================================= what the cold does to the room
        class Ice { public float x, w, h, tc, te, life, age; public bool up, tree, dead; public SpriteRenderer sr; } readonly List<Ice> ices = new List<Ice>();
        class Crack { public float x0, len, t0, speed, end; public int dir; public LineRenderer a, b; public float[] jag; } readonly List<Crack> cracks = new List<Crack>();
        class Icicle { public float x, y, t, max; public SpriteRenderer sr; } readonly List<Icicle> icicles = new List<Icicle>(); class Pic { public Shot s; public Transform t; public bool turns; } readonly List<Pic> pics = new List<Pic>();
        float clock, lastCrack, W0, W1, breathT = -1, breathA, breathOut, blizT, white, whiteHold, fade = 1; bool blizzard, rooted; readonly SpriteRenderer[] gust = new SpriteRenderer[2]; SpriteRenderer fog, eyes, mound; static Material line;

        public Rimehorn(Game g, Marker m) : base(g, m, new BossCfg { id = "rimehorn", music = "boss_keeper", w = 220, h = 210, stagger = 80, staggerWindow = 2.4f, staggerTime = 1.6f, glints = 340, introTime = 3.1f, warn = new Color(.78f, .95f, 1) })
        {
            all = new[] { neck, nod, rear, crouch, paw, jaw, kick, knee, open, lie, skid, grow, look_ }; W0 = arena.x; W1 = arena.x + arena.w; if (dead) return; trigger = new Box(cx - 330, arena.y, 660, arena.h); Lit(300, Warm, .9f, new Vector2(facing * -4, 9)); if (rig == null) return; if (!line) line = new Material(Art.Unlit) { mainTexture = Texture2D.whiteTexture };
            for (int i = 0; i < 2; i++) { gust[i] = Art.Put(g.actors, "shot/rimehorn_breath" + i, Art.Actor + 14, default, 1, 0, false); gust[i].enabled = false; } fog = Art.Put(g.actors, "fx/white", Art.Actor + 12, default, 1, 0, false); fog.enabled = false; eyes = Art.Put(g.actors, "boss/rimehorn.eye.glow", Art.Actor + 13, default, 1, 0, false); eyes.enabled = false; mound = Art.Put(g.actors, "shot/rimehorn_spike", Art.Actor + 6); mound.enabled = false; Bind(); FindWalls(); Skeleton(1);
        }
        public override void Gone() { foreach (var s in new[] { gust[0], gust[1], fog, eyes, mound }) if (s) Kit.Kill(s.gameObject); foreach (var i in ices) if (i.sr) Kit.Kill(i.sr.gameObject); foreach (var i in icicles) if (i.sr) Kit.Kill(i.sr.gameObject); foreach (var c in cracks) { Kit.Kill(c.a.gameObject); Kit.Kill(c.b.gameObject); } foreach (var a in arcs) Kit.Kill(a.sr.gameObject); arcs.Clear(); ices.Clear(); icicles.Clear(); cracks.Clear(); }
        void FindWalls() { float Y = groundY - 60; W0 = cx; while (W0 > arena.x && !room.Blocked(W0 - 4, Y, 4, 4)) W0 -= 4; W1 = cx; while (W1 < arena.x + arena.w && !room.Blocked(W1, Y, 4, 4)) W1 += 4; }
        float Lo => W0 + 100; float Hi => W1 - w - 100; float F => 1 / 60f; float Front(float W, float off = 0) => facing > 0 ? x + w - 40 + off : x + 40 - W - off;

        // ================================================================= life
        protected override void Idle(float dt) { lie.t = 1; neck.t = 1.5f; nod.t = -1.1f + Sin(age * .9f) * .05f; crouch.t = Sin(age * .9f) * .1f; }
        protected override void OnStart() { FindWalls(); }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float q) => t >= q && t - dt < q; if (t < .5f) { neck.t = .7f; nod.t = 0; }
            if (At(.5f)) { lie.k = 1; lie.t = 0; Stand(); neck.t = .4f; Sfx("iceCrack", 1.3f); Sfx("rustle", 1.5f, .7f); Shake(5, .5f); FacePlayer(); for (int i = -4; i < 5; i++) { fx.Fluff(cx + i * 34, groundY - 20, 6, Rime, 260, -1.57f, 1.4f, .5f, 1.1f); fx.Bits(cx + i * 30, groundY - 90, 3, Rime, 320, -1.57f, 2); } }
            if (At(1.3f)) { Pose(-.55f, -.3f, 1, 0, 1); } if (At(1.55f)) { Shake(10, 1.2f); Sfx("bossRoar", 1.3f, .85f); g.cam.Punch(1); fx.Ring(Mouth.x, Mouth.y, 30, 420, .9f, Rime); }
            if (t > 1.55f && t < 2.2f && Rnd() < .5f) Puffed(3); if (At(2.3f)) { Strike(); Pose(.3f, 0, 0, .6f); } if (At(2.4f)) { Sfx("slam", 1.4f); Shake(9, .4f); Kick(cx + facing * 70, 1, 12); Kick(cx + facing * 70, -1, 12); } if (At(2.75f)) Stand();
        }
        void Puffed(int n) { var m = Mouth; float a = facing > 0 ? 0 : PI; fx.Dust(m.x, m.y, n, Rime, 160, a, .9f, .8f, .8f); }
        void Kick(float X, int dir, int n) { float a = dir > 0 ? -.5f : PI + .5f; fx.Fluff(X, groundY - 4, n, Rime, 240, a, 1.2f, .32f, .6f); fx.Dust(X, groundY - 4, n / 2, Rime, 200, a, 1.2f, .8f); }
        void Chips(float X, float Y, int n, float sp = 300, float a = -1.57f, float spread = TAU) { fx.Bits(X, Y, n, Rime, sp, a, spread, .26f, .7f); fx.Spark(X, Y, n / 2, Cold, sp * 1.3f, a, spread); }

        protected override void OnInterrupt()
        {
            breathT = -1; fade = 1; rooted = false; whiteHold = 0; gallop = false; gaitK = 0; noStagger = false; if (mode == "fight") hittable = harmful = true; tele = 0; Stand(); paw.t = kick.t = open.t = knee.t = skid.t = lie.t = 0; y = Min(y, groundY - h); foreach (var i in ices) if (!i.up) i.dead = true; foreach (var i in icicles) if (i.t > .05f) i.t = -9;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; knee.t = 1; Pose(1, -.2f, 0, .3f, .5f); Sfx("bossHit", 1.4f); Sfx("crystalBreak"); g.SlowMo(.3f, .35f); Shake(8, .4f); Chips(cx + facing * 60, y + 40, 26, 380); fx.Fluff(cx + facing * 70, y + 60, 14, Palette.Cotton, 300); yield return .25f; Shake(5, .2f); Kick(cx + facing * 80, 1, 8); Kick(cx + facing * 80, -1, 8); yield return cfg.staggerTime - .25f; stunned = false; knee.t = 0; Stand(); Sfx("rustle"); yield return .3f;
        }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? ForestWakes() : Whiteout()); Chain(n == 2 ? "crown" : "forest"); }
        IEnumerator ForestWakes()
        {   // the crown grows: ice bursts out of every tine and the bead inside it wakes
            noStagger = true; hittable = false; FacePlayer(); Pose(-.4f, -.4f, 1, 0, 1); tele = 1; Sfx("iceCrack", 1.2f); yield return .4f; Sfx("bossRoar", 1.4f, .9f); Sfx("grow", 1.2f); Shake(12, 1.2f); g.SlowMo(.3f, .4f); g.cam.Punch(1); fx.Ring(Mouth.x, Mouth.y, 30, 460, 1, Rime); grow.t = 1; var c = Crown; Chips(c.x, c.y, 40, 420); fx.Ring(c.x, c.y, 20, 240, .8f, Warm); yield return .9f; Stand(); noStagger = false; hittable = true; yield return .3f;
        }
        IEnumerator Whiteout()
        {   // its coat splits, the cold in it shows, and the storm comes indoors
            noStagger = true; hittable = false; FacePlayer(); Pose(-.5f, -.5f, 1, 0, 1); tele = 1; yield return .45f; torn = true; Sfx("howl", 1.4f); Sfx("bossRoar", 1.3f, .75f); Shake(14, 1.5f); g.hud.Flash(new Color(.94f, .98f, 1, .8f), 1); g.SlowMo(.3f, .4f); g.cam.Punch(1); fx.Bits(cx, y + 40, 40, Palette.Plum, 480, -1.57f, TAU, .32f, 1.2f); Chips(cx, y + 50, 30, 460); grow.t = 1; blizzard = true; blizT = 1.5f; speedMul *= 1.08f; yield return .9f; Stand(); noStagger = false; hittable = true; yield return .3f;
        }
        bool torn; protected override void OnDeath() { OnInterrupt(); blizzard = false; foreach (var i in ices) i.dead = true; foreach (var i in icicles) i.t = -9; Pose(-.6f, -.4f, .7f, 0, 1); g.cam.focus = new Vector2(cx, groundY - 190); g.cam.focusZoom = .85f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The long winter lets go", "Somewhere up the mountain, the ice starts to drip."); }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; clock += dt; if (mode == "dying" && dieT > .55f) { knee.t = 0; lie.k = .8f; lie.t = 1; Pose(1.45f, -.9f, 0, .3f, .4f); }
            snap -= dt; foreach (var c in all) c.v += (c.t - c.v) * U.Damp(11 * c.k * (snap > 0 ? 2.8f : 1), dt); look_.t = mode == "fight" && !stunned ? Clamp((bead.cy - (groundY - 230)) / 230, -.6f, .8f) * 9 : 0; Skeleton(dt); Weather(dt);
        }
        void Skeleton(float dt)
        {
            float br = Sin(age * 1.7f) * .05f; gaitK = Mathf.MoveTowards(gaitK, gallop ? 1 : 0, dt * 7); float gs = Sin(gait) * gaitK; drop = (crouch * 26 + knee * 40 + lie * 88) / 32 + br + rear * .25f + kick * .1f - gaitK * (stride > 1 ? .35f : .1f) * Abs(Sin(gait * .5f)); rB = -rear * 33 + knee * 13 + crouch * 3 + kick * 15 - skid * 7 + gs * (stride > 1 ? 7 : 1); rN = rB + neck * 36 + look_ * (1 - lie) - gs * 5; rH = rN - neck * 12 + nod * 30 + br * 20;
            for (int i = 0; i < 4; i++)
            {
                var j = OnBody(Joint[i]); bool hind = i < 2; var f = new Vector2(FootX[i], 0); float s = i % 2 == 0 ? 1 : -1; if (gaitK > 0) { float a = gait + (stride > 1 ? Beat[i] : Trot[i]), A = stride > 1 ? 2.3f : .9f; f = Vector2.Lerp(f, new Vector2(f.x + Cos(a) * A, Max(0, Sin(a)) * A * .62f), gaitK); }
                if (hind) { if (kick > .02f) { float q = kick; f = Vector2.Lerp(Vector2.Lerp(f, new Vector2(1.9f, 1.7f + s * .2f), Mathf.Clamp01(q / .4f)), new Vector2(6.7f + s * .1f, 3 + s * .35f), Mathf.Clamp01((q - .4f) / .6f)); } f.x -= skid * .9f; }
                else { f = Vector2.Lerp(f, j + new Vector2(-1.7f + s * .35f, -1.9f - s * .3f + Sin(age * 13 + i * 2) * .22f * rear), Mathf.SmoothStep(0, 1, rear * 1.5f)); if (i == 2) f += new Vector2(paw * -.9f + (paw > .3f ? .3f : 0), paw * 1.1f); f.x -= skid * 1.5f; }
                foot[i] = f;
            }
        }

        // ================================================================= weather and hazards
        protected override void Think(float dt)
        {
            if (gait > 0 && !gallop && gaitK <= 0) gait = 0; if (fade >= 1) x = Clamp(x, Lo - 0, Hi + 0); if (blizzard) { blizT += dt; float v; if (whiteHold > 0) { whiteHold -= dt; v = 1.15f; } else { float T = 7 / speedMul, u = blizT % T; v = .75f * (u < .8f ? u / .8f : u < 1.8f ? 1 : u < 3 ? 1 - (u - 1.8f) / 1.2f : 0); } white += (v * .82f - white) * Min(1, dt * 6); }
            if (breathT < 0 && fade > .5f && Rnd() < dt * 5) Puffed(1); if (phase > 1 && Rnd() < dt * 7) { var c = Crown; fx.Spark(c.x + Rand(-110, 110), c.y + Rand(-60, 90), 1, Cold, 40, 1.57f, 1, .1f, .9f); }
        }
        void Weather(float dt)
        {
            if (!blizzard) white = Max(0, white - dt); int erupted = 0; bool on = mode == "fight";
            for (int n = ices.Count - 1; n >= 0; n--)
            {
                var i = ices[n]; if (i.up) i.age += dt; else if (!i.dead && clock >= i.te) { i.up = true; if (on) { Zone(i.x - i.w / 2, groundY - i.h, i.w, i.h, i.life); Chips(i.x, groundY - 8, 4, 260, -1.57f, 1.6f); erupted++; } else i.dead = true; } if (i.dead || i.up && i.age > i.life + .16f) { if (i.up && !i.dead) Chips(i.x, groundY - i.h * .4f, i.tree ? 9 : 3, 200); Kit.Kill(i.sr.gameObject); ices.RemoveAt(n); continue; }
                float k = i.up ? Mathf.Clamp01(i.age / .07f) * (1 + .12f * Max(0, 1 - i.age / .16f)) * Mathf.Clamp01((i.life + .16f - i.age) / .14f) : clock < i.tc ? 0 : .05f + .1f * Mathf.Clamp01((clock - i.tc) / Max(.05f, i.te - i.tc)); float sx = i.tree ? i.w / 32 / 3.1f : i.w / 32 / 1.75f, sy = i.tree ? i.h / 32 / 9.6f : i.h / 32 / 3.35f; i.sr.enabled = k > 0; i.sr.transform.localPosition = U.W(i.x + (i.up ? 0 : Sin(clock * 70 + i.x) * 1.5f), groundY + 2); i.sr.transform.localScale = new Vector3(sx * (i.up ? 1 : .75f) * (((int)i.x & 1) == 0 ? 1 : -1), sy * k, 1);
            }
            if (erupted > 0 && clock - lastCrack > .09f) { Sfx(erupted > 2 ? "iceCrack" : "crystalBreak", .8f); lastCrack = clock; }
            for (int n = icicles.Count - 1; n >= 0; n--)
            {
                var i = icicles[n]; i.t -= dt; float k = Mathf.Clamp01((i.max - i.t) / Min(.6f, i.max)); i.sr.transform.localPosition = U.W(i.x + (i.t < .4f ? Sin(clock * 80) * 2 : 0), i.y + 24); i.sr.transform.localScale = new Vector3(.75f, .85f * k, 1); if (i.t > 0) continue;
                if (on && i.t > -5) { var s = Fire(i.x, i.y + 26, 0, 120, new Opt { art = "none", gravity = 1900, r = 10, noScale = true, life = 3, color = "#d8f6ff", onDie = Shatter }); Hang(s, "shot/rimehorn_icicle", .85f, false); } Kit.Kill(i.sr.gameObject); icicles.RemoveAt(n);
            }
            cracks.RemoveAll(c => { if (clock < c.end && on) return false; Kit.Kill(c.a.gameObject); Kit.Kill(c.b.gameObject); return true; }); pics.RemoveAll(p => p.s.dead); arcs.RemoveAll(a => { a.t += dt; float k = a.t / .2f; if (k >= 1) { Kit.Kill(a.sr.gameObject); return true; } a.sr.transform.localScale = new Vector3(a.size * (1 - k * .55f), a.size * (.8f + k * .3f), 1); a.sr.color = Color.white.A(Mathf.Clamp01((1 - k) * 2.2f)); return false; });
        }
        class Arc { public SpriteRenderer sr; public float t, size, a; } readonly List<Arc> arcs = new List<Arc>(); void Swipe(float X, float Y, float a, float size) => arcs.Add(new Arc { sr = Art.Put(g.actors, "shot/rimehorn_arc", Art.Actor + 15, U.W(X, Y), size * .8f, -a * Mathf.Rad2Deg, false), size = size, a = a });
        void Hang(Shot s, string art, float scale, bool turns) { var r = Art.Put(s.tr, art, Art.Actor + 14, default, scale); pics.Add(new Pic { s = s, t = r.transform, turns = turns }); if (turns) r.transform.localRotation = Quaternion.Euler(0, 0, 180 - s.rot * Mathf.Rad2Deg); }
        void Shatter(Shot p) { Chips(p.cx, p.cy, 9, 260); Sfx("glassHit", .5f); if (phase > 1 && mode == "fight" && p.cy > groundY - 60) foreach (int s in new[] { -1, 1 }) Splinter(p.cx, p.cy - 8, s * 190, -300, 1500, 6, 1.2f, true); }
        void Splinter(float X, float Y, float VX, float VY, float grav, float r, float life, bool raw) => Hang(Fire(X, Y, VX, VY, new Opt { art = "none", gravity = grav, r = r, life = life, noScale = raw, color = "#cdefff" }), "shot/rimehorn_shard", r / 9f, true);
        /// One spike of ice: a bud shows from `tc`, it bursts at clock time `te`.
        bool SpikeAt(float X, float te, float H = 92, float W = 46, float life = .34f, bool tree = false, float tc = -1)
        {
            if (X < W0 + 16 || X > W1 - 16) return false; ices.Add(new Ice { x = X, te = te, tc = tc < 0 ? te - .4f : tc, h = H, w = W, life = life, tree = tree, sr = Art.Put(g.actors, tree ? "shot/rimehorn_tree" : "shot/rimehorn_spike", Art.Actor + 13) }); ices[ices.Count - 1].sr.enabled = false; Warn(X - W / 2, groundY - H, W, H, (te - clock + .02f) * speedMul); return true;
        }
        /// A crack running along the floor; ice bursts out of it a moment behind its tip.
        void SpikeWave(float x0, int dir, int n, float spacing, float speed, float delay, int from = 1, float wait_ = 0)
        {
            float last = x0; for (int i = from; i <= n; i++) { float X = x0 + dir * i * spacing, tc = clock + wait_ + Abs(X - x0) / speed; if (!SpikeAt(X, tc + delay, 86 + i * 37 % 4 * 8, 46, .34f, false, tc)) break; last = X; }
            float len = Abs(last - x0); LineRenderer L(float W, Color c, int o) { var l = Kit.Node("crack", g.actors).gameObject.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.sharedMaterial = line; l.widthMultiplier = W; l.widthCurve = new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.8f, 1), new Keyframe(1, .1f)); l.startColor = l.endColor = c; l.sortingOrder = o; l.positionCount = 0; return l; }
            var jag = new float[Mathf.CeilToInt(len / 16) + 2]; for (int i = 0; i < jag.Length; i++) jag[i] = Rand(-5, 6); cracks.Add(new Crack { x0 = x0, dir = dir, len = len, t0 = clock + wait_, speed = speed, end = clock + wait_ + len / speed + delay + .35f, jag = jag, a = L(.26f, new Color(.05f, .1f, .25f), Art.Actor + 7), b = L(.12f, new Color(.75f, .98f, 1), Art.Actor + 8) });
        }
        void FormIcicle(float X, float delay = 0)
        {
            X = Clamp(X, W0 + 24, W1 - 24); float tt = .85f + delay, Y = room.CeilingAbove(X, groundY - 90), fall = Mathf.Sqrt(2 * Max(10, groundY - Y - 30) / 1900); icicles.Add(new Icicle { x = X, y = Y, t = tt, max = tt, sr = Art.Put(g.actors, "shot/rimehorn_icicle", Art.Actor + 13) }); Warn(X - 18, Y + 10, 36, groundY - Y - 10, (tt + fall) * speedMul);
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("gore", Gore, d < 320 ? 4 : .3f); yield return new Attack("rift", Rift, d > 260 ? 2.4f : 1.2f); yield return new Attack("icefall", Icefall, 1.8f); yield return new Attack("breath", Breath, d < 520 ? 2.2f : 1); yield return new Attack("charge", () => Charge(false), d > 300 ? 2.6f : 1.2f); yield return new Attack("prowl", Prowl, d > 420 ? 1.6f : 0);
            yield return new Attack("buck", Buck, 5, () => phase > 1 && DirTo() != facing && d < 230); yield return new Attack("crown", CrownVolley, 2.2f, () => phase > 1); yield return new Attack("forest", Forest, 2.2f, () => phase > 2); yield return new Attack("stalk", Stalk, 1.6f, () => phase > 2);
        }
        /// A breather after a move: it pants, head low. This is when to hit it.
        IEnumerator Open(float t) { open.t = 1; Pose(1.35f, -.7f, 0, .5f, .45f); yield return t; open.t = 0; Stand(); }
        IEnumerator Prowl()
        {   // comes on at a heavy walk, jaw working, straight into the string
            FacePlayer(); int f = facing; neck.t = .5f; gallop = true; stride = 1; float was = gait; for (float t = 0; t < 1.5f && DistX() > 250; t += F) { float s = 170 * speedMul / 60; x = Clamp(x + f * s, Lo, Hi); gait += s / 32 * PI / 1.8f; if ((int)(gait / PI) != (int)(was / PI)) { Shake(2, .05f); Sfx("land", .7f, .7f); Kick(cx + f * 70, f, 2); } was = gait; yield return null; } gallop = false; neck.t = 0; if (DistX() < 330) Chain("gore"); yield return .1f;
        }
        IEnumerator Gore()
        {   // 1: antlers to the floor, a low hook. Jump it
            FacePlayer(); Pose(2.05f, .75f, 0, .9f); tele = .5f; Sfx("charge"); Kick(cx + facing * 120, facing, 6); float r1 = Front(240, 40), top = groundY - 72; Warn(r1, top, 240, 72, .5f); yield return .5f;
            Strike(.1f); crouch.t = .6f; neck.t = 1.9f; Sfx("slash", 1.3f); Zone(r1, top, 240, 72, .16f); Swipe(cx + facing * 330, groundY - 60, facing > 0 ? 0 : PI, .8f); Kick(cx + facing * 250, facing, 8); yield return Lunge(facing, 40, .1f); Pose(.5f, -.2f); yield return .1f;
            // 2: rears, and drives both forehooves down
            FacePlayer(); Pose(-.3f, 0, 1); tele = .42f; Sfx("rustle", 1.2f); float hx = cx + facing * 100; Warn(hx - 80, groundY - 110, 160, 110, .52f); yield return .46f; Strike(); Pose(.5f, 0, 0, .7f); yield return .06f;
            Sfx("slam", 1.3f); Shake(9); g.HitStop(.05f); g.cam.Kick(0, 5); Zone(hx - 80, groundY - 110, 160, 110, .12f); foreach (int s in new[] { -1, 1 }) { Kick(hx + s * 30, s, 9); SpikeAt(hx + s * 105, clock + .36f, 70, 40, .3f); } fx.Ring(hx, groundY - 6, 10, 130, .35f, Rime);
            if (phase > 1)
            {
                if (DirTo() != facing)
                {   // you went under it: hind hooves
                    yield return HindKick();
                }
                else
                {   // still in front of it: a toss, up and over. Stay on the floor
                    Pose(2.1f, .6f, 0, .8f); tele = .7f; Sfx("charge"); float tx = Front(200, 20); Warn(tx, groundY - 330, 200, 260, .7f); yield return .7f; Strike(.2f); Pose(-.6f, -.6f, .45f); Sfx("slash", 1.3f); Shake(5, .2f); Zone(tx, groundY - 330, 200, 260, .14f); Swipe(tx + 100, groundY - 330, -1.57f + facing * .35f, 1.25f); Chips(tx + 100, groundY - 220, 14, 320, -1.57f, 1.2f); yield return .22f;
                }
            }
            yield return Open(1 - phase * .1f); yield return .15f;
        }
        IEnumerator HindKick()
        {
            kick.t = .4f; Pose(.9f, -.4f, 0, .2f); tele = .42f; Sfx("rustle"); float kx = facing > 0 ? x - 150 : x + w - 10; Warn(kx, groundY - 145, 160, 125, .42f); yield return .42f; Strike(); kick.t = 1; Sfx("slam", 1.2f, 1.2f); Shake(6, .2f); Zone(kx, groundY - 145, 160, 125, .13f); Swipe(kx + 80 - facing * 70, groundY - 80, facing > 0 ? PI : 0, .75f); yield return .3f; kick.t = 0;
        }
        /// Bead has slipped behind it and means to stay there.
        IEnumerator Buck() { yield return HindKick(); yield return Open(.6f); }
        IEnumerator Rift()
        {   // a stamp splits the floor and the crack runs for you
            FacePlayer(); Pose(-.4f, -.2f, 1, 0, .4f); tele = .6f; Sfx("charge"); yield return .6f; Strike(); Pose(.6f, 0, 0, .7f); yield return .08f; Sfx("slam", 1.4f); Sfx("iceCrack"); Shake(9, .4f); g.cam.Kick(0, 5); float x0 = cx + facing * 110; Kick(x0, 1, 9); Kick(x0, -1, 9); SpikeWave(x0, facing, 22, 62, 560, .4f);
            if (phase > 1)
            {   // and more come in from the walls to meet it
                yield return .55f; Pose(-.1f, 0, .75f); yield return .28f; Strike(); Pose(.6f, 0, 0, .7f); yield return .06f; Sfx("slam", 1.2f); Shake(6); SpikeWave(facing > 0 ? W1 - 30 : W0 + 30, -facing, 9, 62, 480, .42f, 0); if (phase > 2) SpikeWave(facing > 0 ? W0 + 30 : W1 - 30, facing, 5, 62, 480, .42f, 0);
            }
            yield return Open(1); yield return .2f;
        }
        IEnumerator Icefall()
        {   // a bellow at the vault. There is one gap to stand in
            FacePlayer(); Pose(-.7f, -.7f, .5f, 0, 1); tele = .55f; Sfx("charge"); yield return .45f; Sfx("bossRoar", .9f, 1.1f); Shake(5, 1); fx.Ring(Mouth.x, Mouth.y, 20, 260, .6f, Rime); Puffed(8); float lo = W0 + 30, hi = W1 - 30, gap = Clamp(bead.cx + Pick(-1, 1) * Rand(90, 170), lo + 90, hi - 90);
            for (int q = 0; q < (phase > 2 ? 2 : 1); q++) { fx.Ring(gap, groundY - 20, 70, 24, 1, Warm); for (float X = lo + Rand(0, 30); X < hi; X += phase > 1 ? 84 : 96) if (Abs(X - gap) >= 87) FormIcicle(X, Abs(X - gap) / 2400); yield return 1.25f; gap = Clamp(gap + Pick(-1, 1) * Rand(200, 280), lo + 90, hi - 90); }
            yield return Open(.8f);
        }
        float AimAt() { var m = Mouth; return Clamp(Atan2(bead.cy - m.y, Max(20, (bead.cx - m.x) * facing)), -.8f, .9f); }
        float Reach(Vector2 m, float a) => Sin(a) < .05f ? 440 : Min(440, (groundY + 14 - m.y) / Sin(a));
        IEnumerator Breath()
        {   // it breathes in, and the line that follows you locks
            FacePlayer(); tele = .75f; Sfx("rustle"); const float L = 440; float ang = AimAt(); void Point() { neck.t = Clamp(ang * .5f, -.4f, .6f); nod.t = Clamp(ang * 1.2f - .6f, -1.5f, .8f); } Pose(-.2f, -.3f, 0, 0, .4f); var ln = WarnLine(Mouth.x, Mouth.y, Mouth.x, Mouth.y, 130, .85f);
            for (float t = 0; t < .85f / speedMul; t += F) { if (t < .55f) { ang = AimAt(); Point(); } var m = Mouth; ln.a = m; { float q = Reach(m, ang); ln.b = new Vector2(m.x + Cos(ang) * q * facing, m.y + Sin(ang) * q); } if (Rnd() < .7f) { float a = Rnd() * TAU, d = Rand(60, 130); fx.Spark(m.x + Cos(a) * d, m.y + Sin(a) * d, 1, Rime, d * 3.4f, a + PI, .1f, .1f, .28f); } yield return null; }
            breathT = 0; breathA = ang; breathOut = 0; jaw.t = 1.2f; crouch.t = .4f; Sfx("freezeBreath", 1.4f); Shake(4, 1.2f); float dur = phase > 1 ? 1.4f : 1.05f;
            for (float t = 0; t < dur; t += F)
            {
                breathT = t; if (phase > 1) { breathA += Clamp(AimAt() - breathA, -.5f / 60, .5f / 60); ang = breathA; Point(); } var m = Mouth; float dx = Cos(breathA) * facing, dy = Sin(breathA); if (t > .05f) for (float d = 50; d <= L - 20; d += 50) { float q = 10 + d * .17f; hits.Add(new Box(m.x + dx * d - q, m.y + dy * d - q, q * 2, q * 2)); }
                if (Rnd() < .5f) fx.Fluff(m.x + dx * 60, m.y + dy * 60, 1, Rime, 620, Atan2(dy, dx), .4f, .3f, .6f); if (dy > .05f && Rnd() < .35f) { float X = m.x + dx * ((groundY - m.y) / dy); if (Abs(X - m.x) < L) { Chips(X, groundY - 4, 3, 180, -1.57f, 1.6f); fx.Fluff(X, groundY - 8, 3, Rime, 330, -1.57f, 2.9f, .5f, .6f); } } yield return null;
            }
            breathOut = .18f; breathT = -1; jaw.t = 0; yield return Open(.9f);
        }
        Box AntlerBox() { float x0 = cx + facing * 50; return new Box(facing > 0 ? x0 : x0 - 255, groundY - 184, 255, 176); }
        IEnumerator Charge(bool fromStalk)
        {   // paws the ice, then runs you down. If a wall comes first, its antlers stay in it
            FacePlayer(); int f = facing; float lo = f < 0 ? W0 + 205 : Lo, hi = f > 0 ? W1 - w - 205 : Hi, want = bead.cx + f * 220 - w / 2, stop = Clamp(want, lo, hi); bool toWall = stop != want || Abs(stop - (f > 0 ? hi : lo)) < 60; float end = toWall ? (f > 0 ? hi : lo) : stop; if ((end - x) * f < 0) end = Clamp(x, Lo, Hi); Pose(1.75f, .5f, 0, .35f); tele = .75f; Sfx("charge"); float x0 = f > 0 ? x + w - 40 : x + 40, x1 = f > 0 ? end + w + 195 : end - 195; Warn(Min(x0, x1), groundY - 184, Abs(x1 - x0), 184, .78f);
            for (int i = 0; i < 3; i++) { paw.t = 1; yield return .13f; paw.t = 0; Kick(cx + f * 20, -f, 6); Sfx("rustle", .7f, .8f); yield return .13f; }
            Sfx("bossRoar", .7f, 1.2f); float sp = (760 + phase * 60) * speedMul; gallop = true; stride = 2.3f; gait = .1f; gaitK = .6f; float beat = 0; while (true) { x += f * sp / 60; gait += .3f; hits.Add(AntlerBox()); if (Rnd() < .7f) Kick(cx - f * 70, -f, 3); if ((beat -= F) < 0) { beat = .17f; Sfx("land", 1.2f, .6f); Shake(3, .05f); } if ((x - end) * f >= 0) { x = end; break; } yield return null; }
            gallop = false;
            if (toWall)
            {
                gaitK = .3f; Strike(); Pose(1.85f, .55f, 0, .6f); Sfx("slam", 1.5f); Sfx("crystalBreak", 1.2f); Shake(13, .5f); g.HitStop(.06f); g.cam.Kick(f * 9, 0); Squash(.88f, 1.08f); float wx = f > 0 ? W1 : W0; Chips(wx, groundY - 90, 30, 460); fx.Fluff(wx, groundY - 110, 12, Rime, 300); int n = 2 + phase; for (int i = 0; i < n; i++) FormIcicle(i == 0 ? bead.cx : cx - f * (200 + i * 170) + Rand(-30, 30), i * .12f);
                yield return .5f; open.t = 1; for (int i = 0; i < 3; i++) { neck.t = 1.7f; yield return .16f; neck.t = 2; Chips(wx, groundY - 90, 3, 160); yield return .2f; } Sfx("crystalBreak"); open.t = 0; Pose(-.3f, 0, .2f); Chips(wx, groundY - 100, 16, 300); yield return .35f; Stand(); yield break;
            }
            // hooves dig in and a fan of ice goes on without it
            skid.t = 1; Strike(); Pose(.2f, -.2f, 0, .8f); Sfx("slam"); Shake(7); for (float t = 0; t < .2f; t += F) { x = Clamp(x + f * 300 * (1 - t / .2f) / 60, Min(lo, end), Max(hi, end)); Kick(cx + f * 90, f, 3); yield return null; }
            for (int i = 0; i < 5; i++) { float a = -.08f - i * .16f; Splinter(cx + f * 130, groundY - 20, f * Cos(a) * 560, Sin(a) * 560, 900, 7, 1.4f, false); } Sfx("shard"); yield return .2f; skid.t = 0; crouch.t = 0;
            if (phase > 1 && !fromStalk) { Pose(-.3f, 0, .85f); FacePlayer(); yield return .25f; rear.t = 0; if (DistX() < 320) { Chain("gore"); yield break; } } yield return Open(.9f);
        }
        IEnumerator CrownVolley()
        {   // it shakes its crown and the splinters go up. Where they come down they stand a while: they will bear a Bonk
            FacePlayer(); Pose(-.6f, -.4f, .55f); tele = .65f; Sfx("rustle", 1.3f); float off = Rand(-30, 30); yield return .4f;
            for (int v = 0; v < (phase > 2 ? 2 : 1); v++)
            {
                const float G = 1300, T = 1.05f; const int n = 9; var xs = new float[n]; for (int i = 0; i < n; i++) { xs[i] = Clamp(bead.cx + off + (i - (n - 1) / 2f) * 104, W0 + 24, W1 - 24); Warn(xs[i] - 22, groundY - 54, 44, 54, .35f + T * speedMul); } Pose(-.9f, -.8f, .6f); Sfx("charge", .8f, 1.4f); Shake(3); yield return .35f;
                Strike(); Pose(.9f, .5f, .2f); Sfx("crystalBreak", 1.3f); Shake(5); var tip = Crown; foreach (float X in xs) { var q = ArcVel(tip.x, tip.y, X, groundY - 14, T, G); Transform pic = null; var s = Fire(tip.x, tip.y, q.x, q.y, new Opt { art = "none", gravity = G, r = 10, noScale = true, life = 3, stick = true, stickLife = 1.1f, pogo = "yes", color = "#e6f8ff", onStick = b => { if (pic) { pics.RemoveAll(p => p.t == pic); pic.gameObject.GetComponent<SpriteRenderer>().sprite = Art.Get("shot/rimehorn_crystal"); pic.localRotation = Quaternion.identity; pic.localPosition = new Vector3(0, -.32f, 0); pic.localScale = Vector3.one * .95f; } Chips(b.cx, b.cy, 5, 200, -1.57f, 1.4f); }, onDie = b => Chips(b.cx, b.cy - 8, 6, 200) }); Hang(s, "shot/rimehorn_shard", 1.05f, true); pic = pics[pics.Count - 1].t; }
                Chips(tip.x, tip.y, 24, 380); fx.Ring(tip.x, tip.y, 10, 150, .4f, Cold); off += 52; yield return .75f; Pose(-.5f, -.3f, .5f);
            }
            Stand(); yield return Open(.8f);
        }
        IEnumerator Forest()
        {   // antlers driven into the floor: a forest comes up in alternate ranks. Step across each beat
            FacePlayer(); noStagger = true; Pose(-.6f, -.4f, 1, 0, .6f); tele = .8f; Sfx("charge"); yield return .6f; Strike(.25f); Pose(2.1f, .95f, 0, 1.1f); yield return .12f; Sfx("slam", 1.5f); Sfx("iceCrack", 1.3f); Shake(12, .6f); g.HitStop(.06f); g.cam.Kick(0, 7); rooted = true; noStagger = false; Chips(cx + facing * 260, groundY - 8, 26, 420, -1.57f, 1.8f); Kick(cx + facing * 260, 1, 9); Kick(cx + facing * 260, -1, 9); const float step = 150;
            for (int r = 0; r < 4; r++) { float gap = r > 0 ? .9f : 1.05f, te = clock + gap / speedMul; for (float X = W0 + 40 + r % 2 * step / 2; X < W1 - 20; X += step) if (Abs(X - cx) >= w / 2 + 60) SpikeAt(X, te, 300, 84, .5f, true, clock); Sfx("warn"); crouch.t = .75f; yield return gap * .8f; crouch.t = 1.1f; yield return gap * .2f; Shake(6); Sfx("grow", .7f, 1.3f); }
            yield return .4f; rooted = false; Pose(-.3f, 0, .25f); Sfx("crystalBreak", 1.3f); Chips(cx + facing * 250, groundY - 10, 18, 340, -1.57f, 1.4f); yield return .3f; yield return Open(1.4f);
        }
        IEnumerator Stalk()
        {   // gone into the snow; two eyes at the far end of the hall
            noStagger = true; FacePlayer(); Pose(-.5f, -.5f, .3f, 0, 1); tele = .5f; Sfx("howl", 1.3f); fx.Ring(Mouth.x, Mouth.y, 20, 300, .7f, Rime); yield return .4f; whiteHold = 3.4f; for (float t = 0; t < .6f; t += F) { fade = Min(.99f, 1 - t / .6f); yield return null; } fade = 0; hittable = harmful = false; Stand(); int side = bead.cx > (W0 + W1) / 2 ? -1 : 1; x = side < 0 ? Lo : Hi; facing = -side; Jumped(); turn = side; yield return .5f; Sfx("screech", .8f, .7f); for (float t = 0; t < .35f; t += F) { fade = .4f * t / .35f; yield return null; }
            harmful = hittable = true; noStagger = false; whiteHold = Max(whiteHold, 1.6f); Pose(1.2f, 0); yield return Charge(true); for (; fade < 1; fade = Min(1, fade + .1f)) yield return null; whiteHold = 0;
        }

        // ================================================================= boxes: the torso hurts to touch, but Bead can roll under the belly
        Box BoxOf(float x0, float y0, float x1, float y1) { var a = Sim(OnBody(new Vector2(x0, y0))); float l = a.x, r = a.x, t = a.y, u = a.y; for (int i = 1; i < 4; i++) { var p = Sim(OnBody(new Vector2(i % 2 == 0 ? x0 : x1, i < 2 ? y0 : y1))); l = Min(l, p.x); r = Max(r, p.x); t = Min(t, p.y); u = Max(u, p.y); } return new Box(l, t, r - l, u - t); }
        protected override Box BodyBox() => BoxOf(-3, 3.5f, 3, 5.7f); Box LegBox() => new Box(cx - 80, groundY - 130, 160, 128); Box HeadBox() { var p = Sim(OnHead(FaceAt)); return new Box(p.x - 50, p.y - 44, 100, 88); }
        public override IEnumerable<Box> HurtBoxes() { if (!hittable) yield break; yield return BodyBox(); yield return HeadBox(); yield return LegBox(); }
        public override IEnumerable<Box> HitBoxes() { if (stunned) yield break; yield return BodyBox(); if (gallop && stride > 1) yield return LegBox(); foreach (var q in hits) yield return q; }

        // ================================================================= the puppet
        class Bit { public Transform t; public SpriteRenderer sr; public Vector2 at; public int bone; public float ph; } readonly List<Bit> bits = new List<Bit>(); Bit body_, drape, drape2, tail, ruff, ear, jaw_, tinn, tinf, antn, antf, bead_, bglow, eye, crack, crackh, drift, snow; readonly Transform[] up = new Transform[4], low = new Transform[4]; UnityEngine.Rendering.SortingGroup group; float vx_, sway, ox;
        void Bind()
        {
            foreach (Transform q in rig.root) { var sr = q.GetComponent<SpriteRenderer>(); if (sr) sr.sortingOrder += 13; }
            group = rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); var j = Rig.Raw("boss/rimehorn"); Bit B(string n, int bone) { var t = rig[n]; if (!t) return new Bit { t = Kit.Node("gone", rig.root) }; Vector2 at = default; foreach (var p in j.List) if (p.S("art") == "boss/rimehorn." + n) at = new Vector2(p.F("x"), p.F("y")); var b = new Bit { t = t, sr = t.GetComponent<SpriteRenderer>(), at = at, bone = bone }; bits.Add(b); return b; }
            tail = B("tail", 0); body_ = B("body", 0); crack = B("crack.glow", 0); drape = B("drape", 0); drape2 = B("drape2", 0); snow = B("snow", 0); B("neck", 1); ruff = B("ruff", 1); bglow = B("bead.glow", 2); tinf = B("tinf", 2); antf = B("antf", 2); bead_ = B("bead", 2); ear = B("ear", 2); jaw_ = B("jaw", 2); tinn = B("tinn", 2); antn = B("antn", 2); B("skull", 2); crackh = B("crackh.glow", 2); eye = B("eye.glow", 2); drift = B("drift", 3); string[] U_ = { "hu", "huf", "fu", "fuf" }, L_ = { "hl", "hlf", "fl", "flf" }; for (int i = 0; i < 4; i++) { up[i] = rig[U_[i]]; low[i] = rig[L_[i]]; }
        }
        protected override void Draw(float dt)
        {
            if (rig == null || bits.Count == 0) return; vx_ = Mathf.Lerp(vx_, (x - ox) / Max(dt, .001f), U.Damp(6, dt)); ox = x; sway = Mathf.Lerp(sway, Clamp(vx_ * facing * .03f, -22, 22), U.Damp(7, dt)); bool sleep = mode == "dormant"; float shake = tele > 0 ? Sin(age * 46) * .5f : 0;
            foreach (var b in bits)
            {
                var p = b.bone == 0 ? OnBody(b.at) : b.bone == 1 ? OnNeck(b.at) : b.bone == 2 ? OnHead(b.at) : b.at; float r = b.bone == 0 ? rB : b.bone == 1 ? rN : b.bone == 2 ? rH : 0; if (b == tail) r += Sin(age * 2.1f) * 7 - sway * 1.6f + rear * 20; else if (b == ruff) r += Sin(age * 1.6f) * 2 - (rN - rB) * .55f - rB * .5f + sway * .8f; else if (b == drape || b == drape2) r += Sin(age * 1.9f) * 1.2f + sway * .25f; else if (b == jaw_) r += Max(0, jaw) * 24 + (open > .5f ? Sin(age * 9) * 4 : 0); else if (b == ear) r += (open > .5f || stunned ? 24 : tele > 0 ? -14 : 0) + Sin(age * 3) * 3; else if (b == antn || b == tinn) r += shake; else if (b == antf || b == tinf) r -= shake;
                b.t.localPosition = p; b.t.localRotation = Quaternion.Euler(0, 0, r);
            }
            for (int i = 0; i < 4; i++)
            {
                var j = OnBody(Joint[i]); float a = i < 2 ? 2.4375f : 2.25f, c = i < 2 ? 2.375f : 2.25f; Vector2 d = foot[i] - j; float D = Clamp(d.magnitude, .3f, a + c - .01f), t0 = Atan2(d.x, -d.y) + (i < 2 ? 1 : -1) * Mathf.Acos(Clamp((a * a + D * D - c * c) / (2 * a * D), -1, 1)); float fold = i < 2 ? lie : Max(knee, lie), sg = i < 2 ? 1 : -1; t0 = Lerp(t0, sg * (lie > knee ? 1.2f : 1.02f) + (i % 2) * .12f, fold); var k = j + new Vector2(Sin(t0), -Cos(t0)) * a; var e = foot[i] - k; float t1 = Lerp(Atan2(e.x, -e.y), -sg * (1.62f + (i % 2) * .05f), fold); up[i].localPosition = j; up[i].localRotation = Quaternion.Euler(0, 0, t0 * Mathf.Rad2Deg); low[i].localPosition = k; low[i].localRotation = Quaternion.Euler(0, 0, t1 * Mathf.Rad2Deg);
            }
            if (group) group.sortingOrder = Art.Actor + (blizzard ? 13 : 1);   // the storm goes behind it
            // what the phases have done to it
            float gk = Mathf.Clamp01(grow), beat = .85f + .15f * Sin(age * 3.2f); foreach (var q in new[] { tinn, tinf }) { q.sr.enabled = gk > .02f; q.t.localScale = Vector3.one * (gk < 1 ? gk * (1 + .25f * Sin(gk * 3.1f)) : 1); } bglow.t.localScale = Vector3.one * (.9f + .1f * Sin(age * 2.3f)); drape.sr.enabled = !torn; drape2.sr.enabled = torn; crack.sr.enabled = crackh.sr.enabled = torn; drift.sr.enabled = sleep || mode == "intro" && introT < .5f; snow.sr.enabled = !torn; rootK = Mathf.MoveTowards(rootK, rooted && mode == "fight" ? 1 : 0, dt * 9);
            float al = Mathf.Clamp01(fade), lit = sleep ? 0 : mode == "intro" ? Mathf.Clamp01(introT * 1.6f - .5f) : mode == "dying" ? Mathf.Clamp01(1.4f - dieT * .8f) : stunned ? .35f : open > .5f ? .6f : 1; foreach (var b in bits) b.sr.color = Color.white.A(al); for (int i = 0; i < 4; i++) { var tint = i % 2 == 0 ? Color.white : new Color(.8f, .8f, .92f); up[i].GetComponent<SpriteRenderer>().color = tint.A(al); low[i].GetComponent<SpriteRenderer>().color = tint.A(al); }
            eye.sr.color = Color.white.A(lit * al * (tele > 0 ? .8f + .2f * Sin(age * 40) : 1)); crack.sr.color = crackh.sr.color = Color.white.A(al * beat); bglow.sr.color = Color.white.A(al * (sleep ? .35f : .45f + gk * .5f)); if (eyes) { eyes.enabled = fade < .95f && mode == "fight"; if (eyes.enabled) { var e = Eye; eyes.transform.position = U.W(e.x, e.y); eyes.transform.localScale = new Vector3(-facing, 1, 1) * (1.15f + .12f * Sin(age * 17)); eyes.transform.localRotation = Quaternion.Euler(0, 0, rH * -facing); eyes.color = Color.white.A(1 - al); } }
            // breath, storm, cracks, shots
            if (breathOut > 0) breathOut -= dt; for (int i = 0; i < 2; i++) { bool on = gust[i] && (breathT >= 0 || breathOut > 0) && (int)(age * 15) % 2 == i; gust[i].enabled = on; if (!on) continue; var m = Mouth; float len = breathT >= 0 ? Mathf.Clamp01(.25f + breathT * 7) : 1; var tr_ = gust[i].transform; tr_.position = U.W(m.x, m.y); tr_.localRotation = Quaternion.Euler(0, 0, Atan2(-Sin(breathA), Cos(breathA) * facing) * Mathf.Rad2Deg - 180); tr_.localScale = new Vector3(len * Reach(m, breathA) / 440, len * .8f * ((int)(age * 7) % 2 == 0 ? 1 : -1), 1); gust[i].color = Color.white.A(breathT >= 0 ? .95f : breathOut * 5); }
            if (fog) { fog.enabled = white > .01f && mode != "dormant"; if (fog.enabled) { var c = g.cam.cam.transform.position; fog.transform.position = new Vector3(c.x, c.y, 0); fog.transform.localScale = new Vector3(44, 28, 1); fog.color = new Color(.5f, .67f, .8f, Mathf.Clamp01(white)); } if (blizzard && dt > 0) { var c = g.cam.cam.transform.position; float X = c.x * 32, Y = -c.y * 32; int n = Rnd() < .4f + white ? 2 : 1; for (int i = 0; i < n; i++) fx.Spark(X - 500 + Rand(0, 260), Y + Rand(-300, 230), 1, new Color(.8f, .9f, 1, .8f), 1250, .12f, .1f, .09f, .95f); } }
            foreach (var c in cracks) { float L = Clamp((clock - c.t0) * c.speed, 0, c.len); int n = L <= 0 ? 0 : Mathf.CeilToInt(L / 16) + 1; foreach (var l in new[] { c.a, c.b }) { l.positionCount = n; for (int i = 0; i < n; i++) l.SetPosition(i, U.W(c.x0 + c.dir * Min(L, i * 16), groundY + 1 + c.jag[Mathf.Min(i, c.jag.Length - 1)])); var q = l.startColor; q.a = Mathf.Clamp01((c.end - clock) * 4); l.startColor = l.endColor = q; } }
            foreach (var p in pics) if (p.turns && p.t) p.t.localRotation = Quaternion.Euler(0, 0, 180 - p.s.rot * Mathf.Rad2Deg);
            if (mound) { mound.enabled = rootK > .01f; if (mound.enabled) { mound.transform.position = U.W(cx + facing * 262, groundY + 8); mound.transform.localScale = new Vector3(1.9f, .42f * rootK, 1); } }
        }
        float rootK;
    }
}
