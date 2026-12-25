using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Softest Voice: an ancient mushroom-priest, bent double under a wide cap, one hand on his crook and the other in his beard. He sings the wood to
    /// sleep, swings a thimble bell from it, calls roots up through the moss, and wakes beneath you.
    [BossId("sporecap")]
    public class SporecapElder : Boss
    {
        const float Brim = 110; const string A_ = "boss/sporecap.";
        class Pose { public float crouch, rise, lean, bow, staff = .2f, mouth, eye, droop, open, shudder, split, arm, lift; public void Ease(Pose t, float k, float f) { float slow = k; void E(ref float v, float to) => v += (to - v) * k; E(ref crouch, t.crouch); E(ref rise, t.rise); k = f; E(ref lean, t.lean); E(ref staff, t.staff); E(ref lift, t.lift); k = slow; E(ref bow, t.bow); E(ref mouth, t.mouth); E(ref eye, t.eye); E(ref droop, t.droop); E(ref open, t.open); E(ref shudder, t.shudder); E(ref split, t.split); E(ref arm, t.arm); } }
        class Song { public float x, y, r = 30, speed, max, gapA, gapW; public LineRenderer l; public SpriteRenderer[] z; }
        class Mark { public float t, dur; public System.Action done; }
        readonly Pose p = new Pose(), q = new Pose(); readonly List<Song> songs = new List<Song>(); readonly List<Mark> marks = new List<Mark>(); readonly List<GameObject> mine = new List<GameObject>();
        readonly float lo, hi; float sink, moteT, ringX, ringT = -1, songT; bool under; Vector2? censerAt; readonly Material yarnMat;
        readonly SpriteRenderer mound, fin; readonly SpriteRenderer[] minis, zs; readonly SpriteMask mask;
        /// He has a second body for going underground: masked parts need paint of their own, or the batcher swaps their pictures, so the two never mix.
        class Skin { public Rig rig; public readonly Dictionary<string, SpriteRenderer> by = new Dictionary<string, SpriteRenderer>(); public readonly List<Transform> sprigs = new List<Transform>(); public LineRenderer tail, beard; public readonly LineRenderer[] wisps = new LineRenderer[2]; public readonly List<Material> own = new List<Material>(); public Skin(Rig r, bool cut) { rig = r; foreach (var q in r.root.GetComponentsInChildren<SpriteRenderer>(true)) { string k = q.name.Substring(A_.Length); int n = 1; while (!by.TryAdd(n == 1 ? k : k + n, q)) n++; q.sortingOrder = q.sortingOrder * 2 - (Art.Actor + 1); if (q.name.EndsWith(".sprig")) sprigs.Add(q.transform); if (!cut) continue; var m = new Material(q.sharedMaterial) { mainTexture = q.sprite.texture }; own.Add(m); q.sharedMaterial = m; q.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; } foreach (var f in new[] { "upper", "fore", "cuff", "hand" }) by[f].color = new Color(.74f, .7f, .84f); LineRenderer L(string n, float w, int order) { var l = Art.Thread(r.root, 1, order); l.sharedMaterial = new Material(Art.TexMat(A_ + n)); own.Add(l.sharedMaterial); l.textureMode = LineTextureMode.Stretch; l.widthMultiplier = w; l.numCapVertices = 0; l.positionCount = 16; l.useWorldSpace = false; if (cut) l.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; return l; } tail = L("tail", 1.1f, by["cap"].sortingOrder - 1); beard = L("beard", 1.05f, by["face"].sortingOrder - 1); wisps[0] = L("wisp", .5f, beard.sortingOrder); wisps[1] = L("wisp", .5f, beard.sortingOrder); } }
        readonly Skin whole, buried; Skin skin;

        public SporecapElder(Game g, Marker m) : base(g, m, new BossCfg { id = "sporecap", music = "boss_mid", w = 200, h = 240, glints = 160, introTime = 2.8f, stagger = 60, staggerWindow = 2.6f, staggerTime = 1.6f, warn = new Color(.89f, .8f, 1) })
        {
            if (dead) return; lo = hi = cx; float Y = GY - 200; while (lo > arena.x && !room.Blocked(lo - 4, Y, 4, 4)) lo -= 4; while (hi < arena.x + arena.w && !room.Blocked(hi, Y, 4, 4)) hi += 4;
            trigger = new Box(cx - 330, arena.y, 660, arena.h); p.droop = q.droop = .7f; p.crouch = q.crouch = .35f;
            var tex = Art.Tex("boss/sporecap.song"); tex.wrapMode = TextureWrapMode.Repeat; yarnMat = Art.TexMat("boss/sporecap.song");
            SpriteRenderer Own(string n, int order) { var r = Art.Put(g.actors, A_ + n, order); r.enabled = false; mine.Add(r.gameObject); return r; }
            mound = Own("mound", Art.Actor + 9); fin = Own("tip", Art.Actor + 8); minis = new SpriteRenderer[12]; for (int i = 0; i < 12; i++) minis[i] = Own("mini", Sin(i / 12f * TAU) > 0 ? Art.Actor + 10 : Art.Actor - 1); zs = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) zs[i] = Own("zz", Art.Actor + 12);
            if (rig == null) return; skin = whole = new Skin(rig, false); buried = new Skin(new Rig(body, A_.TrimEnd('.'), Art.Actor + 1), true); mask = Kit.Node("mask", buried.rig.root).gameObject.AddComponent<SpriteMask>(); mask.sprite = Art.Get("fx/white"); buried.rig.root.gameObject.SetActive(false); Lit(170, new Color(.6f, .96f, .88f), .8f, new Vector2(0, 5.4f));
        }
        public override void Gone() { foreach (var k in new[] { whole, buried }) if (k != null) foreach (var m in k.own) if (m) Kit.Kill(m); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var s in songs) Drop(s); songs.Clear(); }
        void Drop(Song s) { if (s.l) Kit.Kill(s.l.gameObject); foreach (var z in s.z) if (z) Kit.Kill(z.gameObject); }

        // ================================================================= body, in units from the foot of the robe: -x is ahead, +y is up. Everything hangs on these few joints
        float GY => groundY; const float LU = 1.8f, LF = 1.9f; static Vector2 Dir(float a) => new Vector2(-Cos(a * Mathf.Deg2Rad), -Sin(a * Mathf.Deg2Rad)); static float Ang(Vector2 d) => Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg;
        float Stoop => p.lean * 15 + p.bow * 18 + p.droop * 15 + p.crouch * 9 - p.rise * 24; Vector2 Hip => new Vector2(.45f - p.lean * .4f + p.rise * .1f, 3.05f - p.crouch * .8f - p.droop * .5f + p.rise * .4f); Vector2 OnTorso(float X, float Y) => Hip + Rot(new Vector2(X, Y), Stoop); Vector2 Nape => OnTorso(-1.05f, 2.0f);
        Vector2 Crown => Nape + new Vector2(-1.12f - p.lean * .3f + p.rise * .5f + p.droop * .1f, 1.42f + p.rise * .55f - p.droop * 1.5f - p.crouch * .25f - p.bow * .4f); float Nod => p.droop * 24 + p.bow * 14 - p.rise * 17 + p.lean * 4; float Tip => 9 + p.droop * 13 + p.bow * 8 - p.rise * 22 + p.lean * 5; Vector2 OnHead(float X, float Y) => Crown + Rot(new Vector2(X, Y), Nod); Vector2 OnCap(float X, float Y) => Crown + Rot(new Vector2(X, Y), Tip);
        Vector2 World(Vector2 v) => new Vector2(cx - facing * v.x * 32, GY + sink * Deep * 32 - v.y * 32); const float Deep = 10.6f;
        Vector2 FaceW => World(OnHead(-.3f, -1.0f)); Vector2 TopW => World(OnCap(.3f, 1.9f)); float BrimX => World(OnCap(.3f, 0)).x; float In(float X, float pad) => Clamp(X, lo + pad, hi - pad);
        float BaseEye => phase >= 3 ? 1 : .62f; Shot Spore(float X, float Y, float VX, float VY, float grav, float r = 9, bool exact = false) => Fire(X, Y, VX, VY, new Opt { art = A_ + "spore", r = r, gravity = grav, life = 2.2f, color = "#dcfff4", noScale = exact });
        Box Bit(Vector2 v, float w, float h) { var c = World(v); return new Box(c.x - w / 2, c.y - h / 2, w, h); }
        protected override IEnumerable<Box> Shape()
        {   // robe, bent back, face, and the crown of the cap. The brim, the train and the arms are only cloth
            if (under || dead) yield break; float H = Hip.y * 32; var hip = Hip; for (int i = 0; i < 3; i++) { float w = 78 - i * 12, hh = H / 3; yield return new Box(cx - facing * (hip.x * (i + .5f) / 3 + .1f) * 32 - w / 2, GY - (i + 1) * hh, w, hh); }
            yield return Bit(OnTorso(.0f, .5f), 50, 44); yield return Bit(OnTorso(-.35f, 1.55f), 52, 50); yield return Bit(OnHead(-.2f, -.55f), 42, 40); yield return Bit(OnHead(-.3f, -1.4f), 30, 34); yield return Bit(OnCap(.3f, .1f), 96, 30); yield return Bit(OnCap(.35f, 1.15f), 40, 40);
        }
        protected override bool Solid => !under && mode == "fight" && !stunned && p.open < .5f;

        public override void Step(float dt)
        {
            base.Step(dt); p.Ease(q, U.Damp(13, dt), U.Damp(26, dt)); if (dead) return;
            if (mode == "dying") { if (dieT > .8f) { q.rise = 0; q.droop = 1; q.eye = 0; q.mouth = .25f; q.crouch = .6f; q.staff = 1.1f; q.arm = q.lift = 0; Hand(new Vector3(84, 3.2f, 0)); } }   // wide awake for one breath, then asleep for good
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; if ((m.t += dt) >= m.dur) { marks.RemoveAt(i); if (mode == "fight") m.done?.Invoke(); } } if (ringT >= 0 && (ringT += dt) > 1.35f) ringT = -1;
            if ((moteT -= dt) <= 0 && mode != "dying" && !under) { moteT = mode == "dormant" ? .2f : .09f; fx.Spark(BrimX + Rand(-95, 95), GY - Crown.y * 32 + 14, 1, look.mote, 26, 1.57f, 1.6f, .1f, 1.7f); }
        }
        protected override void Idle(float dt) { q.eye = q.mouth = 0; q.droop = .7f; q.crouch = .35f; Hand(new Vector3(80, 3.1f, 6)); }
        protected override void OnStart() => FacePlayer();
        protected override void IntroUpdate(float dt, float t)
        {
            q.droop = t < 1 ? .7f : 0; q.crouch = t < 1 ? .35f : 0; if (t > .9f && t - dt <= .9f) Hand(); q.eye = t < .8f ? 0 : t < 1.6f ? .3f : 1; if (t > .7f && t - dt <= .7f) { Sfx("rustle", 1.2f, .7f); fx.Dust(cx, GY, 14, look.dust, 160); }
            if (t > 1.6f && t - dt <= 1.6f) { Sfx("bell", 1.3f, .7f); Shake(8, .8f); g.cam.Punch(1); q.rise = q.mouth = q.arm = q.lift = 1; q.staff = -.2f; Hand(new Vector3(-34, 3.6f, -20)); var f = FaceW; fx.Ring(f.x, f.y, 20, 300, .8f, look.mote.A(.6f)); fx.Fluff(TopW.x, TopW.y + 40, 24, look.mote, 380, -1.57f, 2.6f); } if (t > 1.6f && Rnd() < .5f) fx.Spark(FaceW.x + facing * 14, FaceW.y + 60, 1, look.mote, 200, facing > 0 ? -.3f : -2.8f, 1.2f, .12f, .7f); if (t > 2.4f) { q.rise = q.mouth = q.arm = q.lift = 0; q.staff = .2f; q.eye = BaseEye; Hand(); }
        }
        void Rest() { q.crouch = q.rise = q.lean = q.bow = q.mouth = q.droop = q.open = q.shudder = q.arm = q.lift = 0; q.staff = .2f; q.eye = BaseEye; censerAt = null; Hand(); }
        protected override void OnInterrupt() { under = noStagger = false; sink = 0; ringT = -1; marks.Clear(); tele = 0; Rest(); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(Stir(n)); Chain(n >= 3 ? "requiem" : "lullaby"); }
        protected override void OnDeath() { OnInterrupt(); foreach (var s in songs) Drop(s); songs.Clear(); foreach (var e in g.ents) if (e is Bloom b) b.life = Min(b.life, .3f); Hand(new Vector3(-50, 3.5f, -20)); q.eye = q.mouth = q.rise = q.arm = q.lift = 1; q.staff = -.2f; g.cam.focus = new Vector2(cx, GY - 150); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Elder sleeps on", "He rolls over, mutters something about rain, and starts to snore."); }
        protected override IEnumerator Staggered()
        {   // enough of a knock and he nods off on his feet
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); q.droop = q.open = 1; q.crouch = .3f; q.eye = 0; q.mouth = .3f; q.staff = .75f; Hand(new Vector3(100, 3.0f, 0)); fx.Fluff(TopW.x, TopW.y + 50, 20, look.mote, 340); fx.Bits(cx, GY - 150, 12, Palette.Plum, 380); yield return cfg.staggerTime; stunned = false; Rest(); yield return .3f;
        }
        IEnumerator Stir(int n)
        {
            noStagger = true; q.rise = q.eye = q.mouth = q.shudder = q.arm = q.lift = 1; q.staff = -.35f; Hand(new Vector3(-40, 3.6f, -20)); tele = .9f; Sfx("bossRoar", 1.2f, .75f); Shake(9, 1); g.SlowMo(.3f, .4f); g.cam.Punch(1); yield return .5f; if (n >= 3) q.split = 1; var top = World(OnCap(.1f, .9f)); float X = top.x, Y = top.y; Sfx(n >= 3 ? "burst" : "phase", 1.4f); fx.Bits(X, Y, 34, n >= 3 ? new Color(.35f, .25f, .7f) : Palette.Plum, 560, -1.57f, 4, .3f, 1.3f); fx.Fluff(X, Y, n >= 3 ? 44 : 22, Palette.Cotton, 460, -1.57f, 4, .45f, 1.4f); fx.Spark(X, Y, 30, look.mote, 520, -1.57f, TAU, .16f, .8f); fx.Ring(X, Y, 30, 330, .8f, look.mote);
            if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .7f; Rest(); noStagger = false; yield return .2f;
        }

        protected override void Think(float dt)
        {
            if (under && Rnd() < .5f) fx.Dust(cx + Rand(-60, 60), GY - 4, 1, look.dust, 160);
            for (int i = songs.Count - 1; i >= 0; i--)
            {   // the song: harmless while dashing, or in the breath between the words
                var s = songs[i]; s.r += s.speed * speedMul * dt; if (s.r > s.max) { Drop(s); songs.RemoveAt(i); continue; } float dx = bead.cx - s.x, dy = bead.cy - s.y; if (Abs(Hypot(dx, dy) - s.r) > 15 || bead.invuln > 0 || bead.dead || bead.m.dashing) continue; if (s.gapW > 0 && Abs(Mathf.DeltaAngle(Atan2(dy, dx) * Mathf.Rad2Deg, s.gapA * Mathf.Rad2Deg)) < s.gapW * Mathf.Rad2Deg / 2) continue; if (bead.Hurt(1, s.x)) fx.Spark(bead.cx, bead.cy, 10, look.mote, 260);
            }
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase >= 2, P3 = phase >= 3, hides = bead.cx < lo || bead.cx > hi; minions.RemoveAll(m => m.dead);
            yield return new Attack("swing", Swing, d < 330 ? 4 : .15f); yield return new Attack("lullaby", Lullaby, 1.8f); yield return new Attack("mortar", () => Mortar(), d > 260 ? 2.2f : .9f); yield return new Attack("roots", Roots, hides ? 9 : 1.8f); yield return new Attack("shower", Shower, 1.4f);
            yield return new Attack("burrow", () => Burrow(null), d > 360 ? 2.6f : 1, () => P2); yield return new Attack("sporelings", Sporelings, minions.Count < 2 ? 1.1f : 0, () => P2); yield return new Attack("requiem", Requiem, .9f, () => P3); yield return new Attack("approach", Approach, d > 420 ? P2 ? .8f : 1.8f : 0);
        }
        IEnumerator Approach() { FacePlayer(); q.lean = .4f; for (float t = 0; t < 1.5f && DistX() > 250; t += 1 / 60f) { vx = facing * (120 + phase * 22); if ((int)(t * 60) % 24 == 0) { Sfx("rustle", .5f, .7f); fx.Dust(cx - facing * 40, GY, 3, look.dust, 90); } if (hitWall) break; yield return null; } vx = 0; q.lean = 0; if (DistX() < 340) Chain("swing"); }

        IEnumerator Swing()
        {
            FacePlayer(); float Front(float a, float W) => facing > 0 ? cx + a : cx - a - W; float x1 = Front(40, 250);   // a low sweep through the moss: jump it
            q.staff = -1.0f; q.lift = 1.05f; q.lean = -.6f; q.crouch = .4f; Hand(new Vector3(20, 3.4f, 10)); tele = .52f; Sfx("rustle", 1.2f); Warn(x1, GY - 62, 250, 62, .52f); yield return .52f; q.staff = 1.95f; q.lift = 0; q.lean = .8f; q.crouch = .3f; Hand(new Vector3(150, 3.3f, 10)); Sfx("slash", 1.2f, .8f); censerAt = new Vector2(cx + facing * 120, GY - 30); yield return .07f; Zone(x1, GY - 62, 250, 62, .14f); g.Add(new Smear(g, cx + facing * 168, GY - 40, 8.4f, 2.1f, 0, facing)); fx.Dust(cx + facing * 200, GY, 9, look.dust, 220); Shake(4); for (float t = 0; t < .14f; t += 1 / 60f * speedMul) { censerAt = new Vector2(cx + facing * Lerp(170, 268, t / .14f), GY - 28); yield return null; }
            yield return Rand(.05f, .3f); FacePlayer(); float x2 = Front(30, 230);   // the backhand comes up through the air: stay down
            q.staff = 2.1f; q.lean = 1; q.crouch = .5f; censerAt = new Vector2(cx + facing * 262, GY - 30); tele = .4f; Warn(x2, GY - 215, 230, 150, .4f); yield return .4f; q.staff = .35f; q.lift = .7f; q.lean = -.5f; q.crouch = 0; Hand(new Vector3(70, 3.3f, 0)); Sfx("slash", 1.2f); censerAt = new Vector2(cx + facing * 262, GY - 120); yield return .06f; Zone(x2, GY - 215, 230, 150, .14f); g.Add(new Smear(g, cx + facing * 176, GY - 136, 7, 3, -62, facing)); yield return .1f; censerAt = new Vector2(cx + facing * 190, GY - 250); yield return .08f; censerAt = null;
            if (phase >= 2)
            {   // over the cap, held a moment too long, and down: it leaves a cloud
                yield return .1f; FacePlayer(); q.staff = -.6f; q.lift = 1.25f; q.rise = .7f; q.lean = -.7f; Hand(new Vector3(-24, 3.5f, -10)); tele = .75f; Sfx("charge", .8f); float ix = In(cx + facing * 215, 60); WarnCircle(ix, GY - 38, 82, .78f); yield return .72f; q.staff = 1.36f; q.lift = 0; q.rise = 0; q.lean = 1; q.crouch = 1; Hand(new Vector3(160, 3.2f, 0)); censerAt = new Vector2(ix, GY - 230); yield return .06f; censerAt = new Vector2(ix, GY - 34); yield return .05f; Sfx("slam", 1.3f); Sfx("bell", .7f, 1.4f); Shake(8); g.cam.Kick(0, 5); g.HitStop(.05f); Zone(ix - 72, GY - 112, 144, 112, .16f); g.Add(new Bloom(g, this, ix, GY, 130, 84, 2.2f + phase * .3f)); fx.Fluff(ix, GY - 20, 16, look.mote, 340, -1.57f, 2.6f); fx.Dust(ix, GY, 12, look.dust, 260); yield return .16f;
            }
            else censerAt = null;
            q.open = 1; q.lift = 0; q.crouch = .6f; q.lean = .5f; q.staff = 1.36f; q.eye = .3f; Hand(new Vector3(82, 3.2f, 0)); yield return .85f - phase * .08f; Rest(); yield return .2f;   // the censer drags in the moss
        }

        IEnumerator Lullaby()
        {
            FacePlayer(); q.rise = .7f; q.eye = 0; q.mouth = 1; q.arm = 1; q.staff = .12f; q.lift = .35f; Hand(new Vector3(14, 3.4f, -60)); tele = .9f; Sfx("warn", .8f); var f = FaceW; Gather(f, 24, 210); WarnCircle(f.x, f.y, 60, .9f); yield return .9f; int verses = phase >= 2 ? 2 : 1;
            for (int k = 0; k < verses; k++) { Sing(k == 1 && phase >= 3 ? GapTo(bead.cx + Rand(-220, 220)) : null, 270 + phase * 20); if (k < verses - 1) { q.mouth = .3f; tele = .4f; yield return .48f; q.mouth = 1; } }
            yield return .5f; q.mouth = q.rise = q.arm = q.lift = 0; q.droop = .7f; q.open = 1; q.staff = .3f; Hand(new Vector3(84, 3.1f, 6)); yield return .9f; Rest(); if (phase >= 2 && Rnd() < .4f) Chain("mortar"); yield return .15f;   // his own song nearly has him
        }
        void Gather(Vector2 f, int n, float R) { for (int i = 0; i < n; i++) { float a = Rnd() * TAU, d = Rand(R * .55f, R); fx.Spark(f.x + Cos(a) * d, f.y + Sin(a) * d, 1, look.mote, d * 1.7f, a + PI, .1f, .13f, .65f); } }
        void Sing(float? gap, float speed)
        {   // the hand throws each verse
            Hand(new Vector3(freeTo.x < -10 ? 8 : -26, 3.6f, freeTo.x < -10 ? 10 : -10));
            var f = FaceW; var s = new Song { x = f.x, y = f.y, speed = speed, max = Hypot(Max(f.x - arena.x, arena.x + arena.w - f.x), Max(f.y - arena.y, GY - f.y)) + 60, gapA = gap ?? 0, gapW = gap == null ? 0 : .46f }; s.l = Art.Thread(g.actors, .24f, Art.Actor + 11); s.l.sharedMaterial = yarnMat; s.l.textureScale = new Vector2(1.1f, 1); s.l.positionCount = 161; s.z = new SpriteRenderer[14]; for (int i = 0; i < 14; i++) s.z[i] = Art.Put(g.actors, A_ + "zz", Art.Actor + 11, U.W(f.x, f.y), .6f); songs.Add(s);
            songT = .35f; Sfx("bell", 1.2f, songs.Count % 2 == 0 ? .8f : .67f); Shake(3); fx.Ring(f.x, f.y, 10, 90, .4f, look.mote);
        }
        float? GapTo(float X) { var f = FaceW; return Atan2(GY - 14 - f.y, Clamp(X, arena.x + 40, arena.x + arena.w - 40) - f.x); }

        void Lob(float X, float T, float delay)
        {
            WarnFloor(X - 44, 88, delay + T, 22);
        }
        void Throw(float X, float T) { const float G = 1200; var t = TopW; var v = ArcVel(t.x, t.y, X, GY - 14, T, G); Fire(t.x, t.y, v.x, v.y, new Opt { art = A_ + "puff", r = 13, gravity = G, life = 3, noScale = true, quiet = true, color = "#f4f0ff", onDie = Burst }); fx.Fluff(t.x, t.y, 4, look.mote, 200, -1.57f, 1.4f, .2f, .5f); Squash(1.03f, .95f); }
        void Burst(Shot s) { if (mode != "fight") return; Sfx("burst", .8f, 1.2f); fx.Fluff(s.cx, s.cy, 9, Palette.Plum.To(Color.white, .5f), 260); g.Add(new Bloom(g, this, s.cx, Min(s.cy + 20, GY), 92, 74, 1.9f + phase * .4f)); }
        IEnumerator Mortar()
        {   // ripe puffballs shaken out of the cap; each leaves a cloud where it lands
            FacePlayer(); q.staff = .1f; q.crouch = .8f; q.shudder = .7f; q.arm = .5f; Hand(new Vector3(-13, 3.3f, -90)); tele = .5f; Sfx("rustle", 1.3f); int n = 2 + phase; const float T = .9f; float px = bead.cx; var xs = new List<float> { In(px, 40) };
            for (int i = 1; xs.Count < n && i < 12; i++) { float X = In(px + (i % 2 == 1 ? 1 : -1) * Mathf.Ceil(i / 2f) * Rand(160, 200), 40); if (xs.TrueForAll(o => Abs(o - X) > 120)) xs.Add(X); } foreach (var X in xs) Lob(X, T, .5f); yield return .5f;
            q.staff = .2f; q.crouch = q.shudder = 0; q.rise = .6f; Hand(new Vector3(-44, 3.6f, -10)); Sfx("spit", 1.2f, .8f); foreach (var X in xs) { Throw(X, T); yield return .06f; } yield return .25f; q.rise = q.arm = 0; Hand(new Vector3(80, 3.0f, 0)); q.droop = .4f; yield return .45f; q.open = 1; yield return .45f; Rest();
        }

        IEnumerator Roots()
        {   // a running line of thorns, then the whole root-mass under wherever Bead has got to
            FacePlayer(); int f = facing; q.staff = -.1f; q.lift = 1.1f; q.rise = .8f; q.lean = -.4f; q.arm = 1; Hand(new Vector3(-52, 3.5f, -10)); tele = .55f; Sfx("charge"); yield return .55f; q.staff = .1f; Hand(new Vector3(38, 3.6f, -20)); q.crouch = 1; q.rise = q.arm = q.lift = 0; q.lean = .5f; yield return .06f; Sfx("slam", 1.2f); Shake(6); fx.Dust(cx + f * 104, GY, 12, look.dust, 240); fx.Ring(cx + f * 104, GY - 6, 10, 110, .35f, look.mote);
            float a0 = arena.x + 30, a1 = arena.x + arena.w - 30; var lines = new List<List<float>>(); int n = 0; foreach (int d in phase >= 3 ? new[] { f, -f } : new[] { f }) { var xs = new List<float>(); float end = d == f ? bead.cx + d * 200 : cx + d * 560; for (float X = cx + d * 90; d > 0 ? X < Min(end, a1) : X > Max(end, a0); X += d * 62) xs.Add(X); lines.Add(xs); n = Mathf.Max(n, xs.Count); }
            for (int i = 0; i < n; i++) { foreach (var xs in lines) if (i < xs.Count) { float X = xs[i]; WarnFloor(X - 28, 56, .38f, 20); marks.Add(new Mark { dur = .38f / speedMul, done = () => { g.Add(new Thorn(g, X, GY, 48, 92, .32f, false)); fx.Dust(X, GY, 2, look.dust, 160); } }); } if (i % 2 == 0) Sfx("rustle", .7f, 1.2f); yield return .085f; }
            float bx = Clamp(bead.cx, a0 + 60, a1 - 60); WarnFloor(bx - 75, 150, .62f, 30); for (int i = 0; i < 3; i++) { fx.Dust(bx, GY, 3, look.dust, 120); yield return .2f; } g.Add(new Thorn(g, bx, GY, 140, 165, .4f, true)); Sfx("slam", 1.3f); Shake(8); g.cam.Kick(0, -4); fx.Dust(bx, GY, 14, look.dust, 320); fx.Bits(bx, GY - 20, 10, look.dust, 460); if (phase >= 2) foreach (int s in new[] { -1, 1 }) foreach (float v in new[] { 160f, 260f }) Spore(bx, GY - 150, s * v, -320, 1200, 8);
            q.open = 1; q.eye = .2f; q.droop = .4f; Hand(new Vector3(30, 2.9f, 30)); yield return .8f; Rest(); yield return .15f;   // the crozier is stuck fast
        }

        IEnumerator Shower()
        {   // he shakes the gills out: spores rain in lanes. Under his brim it is dry
            FacePlayer(); q.rise = q.shudder = q.arm = 1; q.staff = .1f; q.eye = .1f; q.lift = .3f; Hand(new Vector3(-40, 3.6f, -10)); tele = 1; Sfx("rustle", 1.4f, .8f); float bx = BrimX, gap = Abs(bead.cx - bx) > Brim + 290 ? In(bead.cx + Rand(-120, 120), 60) : -9999; var lanes = new List<Vector2>();
            for (float X = lo + 24; X < hi - 16; X += 64) { if (Abs(X - bx) < Brim + 16 || Abs(X - gap) < 58) continue; float c = room.CeilingAbove(X, GY - 60); lanes.Add(new Vector2(X, c)); Warn(X - 18, c, 36, GY - c, 1); }
            for (int i = 0; i < 5; i++) { fx.Fluff(TopW.x + Rand(-60, 60), TopW.y + 40, 5, look.mote, 420, -1.57f, .8f, .22f, .8f); yield return .2f; } Sfx("burst"); for (int k = 0; k < 3; k++) { foreach (var l in lanes) Spore(l.x, l.y + 12, 0, 460, 700, 10); yield return .12f; }
            q.shudder = 0; yield return .5f; q.rise = q.arm = q.lift = 0; Hand(new Vector3(86, 3.2f, 0)); q.droop = .75f; q.open = 1; q.eye = 0; q.staff = .5f; yield return 1.05f; Rest(); yield return .15f;   // spent: the cap sags
        }

        static float Ez(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        IEnumerator Burrow(float? to)
        {   // the Fairy Ring: down into the bed, along under the moss, and up in the middle of a ring of mushrooms
            FacePlayer(); q.crouch = 1; q.droop = .3f; q.staff = .3f; q.eye = 0; Hand(new Vector3(60, 2.2f, 20)); tele = .45f; Sfx("rustle", 1.3f, .7f); yield return .45f; under = true; Sfx("rockBreak", .7f); for (float t = 0; t < .45f; t += 1 / 60f) { sink = Ez(t / .45f); if (Rnd() < .6f) fx.Dust(cx + Rand(-80, 80), GY, 1, look.dust, 220); yield return null; } sink = 1; q.crouch = q.droop = 0;
            float T = to != null ? 1 : 1.25f - .12f * phase, sp = (360 + 40 * phase) * speedMul / 60; for (float t = 0; t < T; t += 1 / 60f) { float want = Clamp(to ?? bead.cx, lo + 100, hi - 100); x += Clamp(want - cx, -sp, sp); if ((int)(t * 60) % 9 == 0) Sfx("rustle", .3f, .7f); yield return null; }
            float ex = ringX = cx; ringT = 0; FacePlayer(); WarnFloor(ex - 120, 240, .72f, 26); Sfx("grow"); yield return .72f; Zone(ex - 115, GY - 275, 230, 275, .22f); Sfx("slam", 1.4f, .85f); Shake(11, .4f); g.cam.Kick(0, -7); fx.Dust(ex, GY, 24, look.dust, 420, -1.57f, 2.4f); fx.Bits(ex, GY - 10, 18, look.dust, 620, -1.57f, 1.6f, .3f, 1); fx.Fluff(ex, GY - 30, 14, look.mote, 460, -1.57f, 1.6f);
            q.rise = q.arm = 1; q.eye = 1; Hand(new Vector3(-56, 3.6f, 0)); for (float t = 0; t < .22f; t += 1 / 60f) { sink = 1 - Ez(t / .22f); yield return null; } sink = 0; under = false; Squash(.9f, 1.12f);
            if (phase >= 3 && to == null) { var s = TopW; Sfx("burst"); foreach (float d in new[] { -260f, -170, -80, 80, 170, 260 }) { float X = In(ex + d, 30); WarnFloor(X - 22, 44, .9f, 16); var v = ArcVel(s.x, s.y, X, GY - 10, .9f, 1200); Spore(s.x, s.y, v.x, v.y, 1200, 9, true); } }
            yield return .2f; q.rise = q.arm = 0; Hand(new Vector3(76, 3.1f, 0)); q.open = 1; q.droop = .6f; yield return to != null ? .3f : .95f; Rest(); if (to == null && DistX() < 300 && Rnd() < .5f) Chain("swing");
        }

        IEnumerator Sporelings()
        {   // two of the children climb out of bed
            tele = .6f; q.shudder = q.arm = 1; q.rise = .4f; Hand(new Vector3(36, 3.5f, -50)); Sfx("rustle"); int ty = Mathf.FloorToInt((GY - 1) / 32); foreach (int s in new[] { -1, 1 }) { float X = In(cx + s * 180, 40); WarnFloor(X - 26, 52, .6f, 18); marks.Add(new Mark { dur = .6f / speedMul, done = () => { var m = Summon("hushwood_drowsecap", Mathf.FloorToInt(X / 32), ty, J.Parse("{\"params\":{\"speed\":95}}"), .6f); if (m != null) m.facing = bead.cx < m.cx ? -1 : 1; Sfx("grow", .7f, 1.4f); fx.Dust(X, GY, 6, look.dust, 180); } }); } yield return .6f; q.shudder = q.rise = q.arm = 0; Hand(new Vector3(6, 3.4f, -60)); q.open = .4f; yield return .8f; Hand(); q.open = 0;
        }

        IEnumerator Requiem()
        {   // from the middle of the bed: three verses, each with a breath in it, and puffballs between
            noStagger = true; float mid = Clamp((lo + hi) / 2, lo + 150, hi - 150); if (Abs(cx - mid) > 120) yield return Burrow(mid); FacePlayer(); q.rise = q.eye = q.mouth = q.arm = q.lift = 1; q.staff = -.2f; Hand(new Vector3(-50, 3.6f, -10)); tele = 1; Sfx("charge", 1.2f, .8f); Shake(4, 1); yield return .1f; var f = FaceW; Gather(f, 30, 260); WarnCircle(f.x, f.y, 80, .9f); yield return .9f;
            for (int k = 0; k < 3; k++) { Sing(GapTo(bead.cx + Pick(-1, 1) * Rand(60, 260)), 250); q.mouth = .4f; yield return .45f; if (k < 2) { foreach (int d in new[] { -1, 1 }) { float X = In(bead.cx + d * Rand(110, 190), 40); Lob(X, .9f, 0); Throw(X, .9f); } Sfx("spit", 1, .8f); } q.mouth = 1; yield return .75f; }
            yield return .6f; noStagger = false; q.rise = q.eye = q.arm = q.lift = 0; q.mouth = .2f; q.droop = q.open = 1; q.staff = .7f; Hand(new Vector3(88, 3.3f, 0)); yield return 2; Rest(); yield return .2f;   // the song leaves him hollow
        }

        // ================================================================= the puppet
        float cenA, cenV; Vector2 cenP, cenW, hangV; bool cenInit; Vector3 free = Beard, freeTo = Beard; static readonly Vector3 Beard = new Vector3(52, 2.0f, 40); Vector2 handAt = new Vector2(-3.5f, 3), tail1, tail2, tailV, chin1, chinV; bool hung;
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
            songT -= dt; bool P2 = phase >= 2; float br = Sin(age * (mode == "dormant" ? 1.2f : 1.8f)), step = Abs(Sin(rig.walk)) * rig.going; rig.root.localPosition = new Vector3(0, -sink * Deep + step * .07f, 0); var bob = new Vector2(0, br * .035f);
            float shud = p.shudder * Sin(age * 46) * 1.4f, st = Stoop + br * .7f, nod = Nod + Sin(age * .9f) * 1.3f + shud, tip = Tip + Sin(age * .9f + .5f) * 1.2f + shud * 1.4f; Vector2 hip = Hip, nape = Nape + bob, crown = Crown + bob * 1.6f; Vector2 T(float X, float Y) => hip + Rot(new Vector2(X, Y), st) + bob * .6f; Vector2 C(float X, float Y) => crown + Rot(new Vector2(X, Y), tip);
            Set("robe", hip, -vx * facing * .012f + Sin(age * 1.1f) * .5f, 1 + p.crouch * .1f, (hip.y + .06f) / 3.1f); Set("torso", hip + bob * .3f, st); Set("shawl", hip + bob * .5f, st + Sin(age * 1.3f) * .8f);
            var nk = crown + Rot(new Vector2(.12f, -.35f), nod) - nape; Set("neck", nape - nk.normalized * .1f, Mathf.Atan2(-nk.x, nk.y) * Mathf.Rad2Deg, 1, Max(.5f, (nk.magnitude + .2f) / 1.4f));
            foreach (var n in new[] { "hood", "face", "scar", "eyes", "lids" }) Set(n, crown, nod); Set("eyes.glow", crown + Rot(new Vector2(0, -.74f), nod), nod); Set("mouth", crown + Rot(new Vector2(-.33f, -1.42f), nod), nod, .55f + p.mouth * .5f, Max(.05f, p.mouth * 1.05f + (songT > 0 ? .15f : 0)));
            float csx = 1 + p.crouch * .02f + p.rise * .02f, csy = 1 - br * .012f + p.rise * .05f - p.crouch * .04f; foreach (var n in new[] { "cap", "crack" }) Set(n, crown, tip, csx, csy); Set("gills", crown + Rot(new Vector2(0, -.36f), tip), tip, 1, 1 + p.rise * .35f); Set("gills.glow", C(.3f, -.45f), tip);
            float eye = mode == "dormant" ? 0 : p.eye, blink = Mathf.Repeat(age, 4.3f) < .12f ? 0 : 1; bool shut = eye * blink < .3f; Pic("lids").enabled = shut; Pic("eyes").enabled = !shut; Pic("eyes.glow").color = Color.white.A(eye * blink * (tele > 0 ? .9f : .5f) * (.9f + br * .1f)); Pic("mouth").enabled = p.mouth > .06f;
            Pic("crack").enabled = P2; Pic("scar").enabled = P2; bool torn = p.split > .04f; Pic("tear").enabled = Pic("tear.glow").enabled = torn; Set("tear", C(.14f, .85f), tip + 3, .9f * p.split * (1 + Sin(age * 3) * .02f), .9f * p.split); Set("tear.glow", C(.1f, .9f), 0, .8f, .8f); Pic("tear.glow").color = Color.white.A(p.split * (.4f + .1f * Sin(age * 5)));
            float gl = .25f + .1f * br + (P2 ? .15f : 0) + p.shudder * .4f + p.rise * .3f; Pic("gills.glow").color = Color.white.A(gl); var mn = C(2.9f, -.3f); Set("moon", mn, Sin(age * 1.6f) * 6 + cenA * 20, .8f, .8f); Set("moon.glow", mn + new Vector2(0, -.65f), 0, .8f, .8f); Pic("moon.glow").color = Color.white.A(gl * .9f);
            var grown = skin.sprigs; for (int i = 0; i < grown.Count; i++) { bool on = i < (phase >= 3 ? 5 : P2 ? 3 : 1); grown[i].GetComponent<SpriteRenderer>().enabled = on; float sway = Sin(age * 2.1f + i) * 4 + shud * 3; var at = i switch { 0 => C(2.2f, .34f), 1 => T(.0f, 2.36f), 2 => T(.86f, 1.5f), 3 => C(-1.7f, .22f), _ => T(1.02f, .82f) }; float a = i switch { 0 => tip - 14, 1 => st - 16, 2 => st - 48, 3 => tip + 18, _ => st - 66 }; grown[i].localPosition = at; grown[i].localRotation = Quaternion.Euler(0, 0, a + sway); grown[i].localScale = new Vector3(i % 2 == 0 ? .85f : -.7f, i % 2 == 0 ? .85f : .7f, 1); }
            // feet of root, shuffling under the hem
            for (int i = 0; i < 3; i++) { float ph = rig.walk + i * 2.1f, g = rig.going; string n = "root" + (i == 0 ? "" : (i + 1).ToString()); Set(n, new Vector2((i == 0 ? 1.0f : i == 1 ? -.35f : .5f) + Sin(ph) * .22f * g, .08f + Max(0, Cos(ph)) * .16f * g), 0, i == 0 ? -.9f : .95f, .95f); }
            // the crook, in the far hand. It stands on the floor unless he lifts it
            float s = p.staff, cs = Mathf.Cos(s), pl = Mathf.Clamp01(1 - p.lift * 1.4f) * Mathf.Clamp01((cs - .55f) * 5); var sh = T(-.92f, 1.72f); var want = sh + new Vector2(-2.75f - p.lean * .2f, -1.5f - p.crouch * .1f) + new Vector2(.5f, 2.35f) * p.lift + new Vector2(0, p.rise * .25f); if (s > 1) want += new Vector2(-.35f, .3f) * (s - 1); if (s < 0) want.x += -s * 1.1f; if (cs < .3f) want.y = Max(want.y, .45f - 4.5f * cs); { var d = want - sh; if (d.magnitude > LU + LF - .05f) want = sh + d.normalized * (LU + LF - .05f); } handAt = want;
            float deg = s * Mathf.Rad2Deg; var up = Rot(Vector2.up, deg); float slide = cs > .1f ? 2.96f - handAt.y / cs : 0; slide = Max(slide, 0) + Min(slide, 0) * pl; var grip = handAt + up * slide; Set("staff", grip, deg); Arm("", sh, handAt, deg * .8f, "hand"); Bone("hand").localRotation = Quaternion.Euler(0, 0, deg);
            free = Vector3.Lerp(free, freeTo, U.Damp(13, dt)); var sn = T(-.5f, 1.72f); var fv = free; bool idle = freeTo == Beard; if (idle) fv.y += Sin(age * 1.1f) * .12f; var fw = sn + Dir(fv.x) * fv.y; fw.y = Max(fw.y, .8f); Arm("2", sn, fw, fv.x + fv.z - 90 + Sin(age * 1.7f) * 3, "palm");
            // what trails: the peak of the cap and the beard drag behind the head
            var root = C(.38f, 1.72f); var t0 = root + Rot(new Vector2(1.5f, .75f), tip * .6f); var t1 = root + Rot(new Vector2(2.7f, -.5f), tip * .3f) + new Vector2(0, -p.droop * .4f); Vector2 off = new Vector2(rig.root.position.x * -facing, 0); if (!hung || dt > .2f) { tail1 = t0 - off; tail2 = t1 - off; chin1 = crown + new Vector2(-.7f, -4.6f) - off; hung = true; }
            Vector2 Drag(ref Vector2 pos, ref Vector2 vel, Vector2 to, float k, float damp) { float h = Min(dt, .03f); vel += (to - off - pos) * k * h; vel *= Mathf.Exp(-damp * h); pos += vel * h; var o = pos + off - to; if (o.magnitude > 1.3f) pos = to - off + o.normalized * 1.3f; return pos + off; }
            var a1 = Vector2.Lerp(t0, t1, .1f); var e1 = Drag(ref tail2, ref tailV, t1, 60, 6); var lag = e1 - t1; Hang(skin.tail, root, root + Rot(new Vector2(.5f, .75f), tip), a1 + lag * .4f, e1 + new Vector2(0, Sin(age * 1.4f) * .06f)); Set("tassel", e1, -lag.x * 26 + Sin(age * 1.9f) * 5, .85f, .85f);
            var cn = crown + Rot(new Vector2(-.36f, -1.72f), nod); float len = Max(.6f, Min(3.3f, cn.y - .1f)); var b0 = cn + new Vector2(-.18f - p.lean * .3f, -len); var b1 = Drag(ref chin1, ref chinV, b0, 44, 5); b1.y = Max(b1.y, .06f); var bend = Rot(new Vector2(-.1f, -len * .34f), nod * .5f); Hang(skin.beard, cn, cn + bend, Vector2.Lerp(cn, b1, .66f) + new Vector2(.16f + Sin(age * 1.3f) * .05f, 0), b1);
            for (int i = 0; i < 2; i++) { var w0 = crown + Rot(new Vector2(i == 0 ? -.62f : .0f, -1.32f), nod); var w1 = w0 + new Vector2(i == 0 ? -.55f : .5f, -2.0f) + (b1 - b0) * .5f + new Vector2(Sin(age * 1.5f + i) * .08f, 0); w1.y = Max(w1.y, .1f); Hang(skin.wisps[i], w0, w0 + new Vector2(i == 0 ? -.42f : .34f, -.2f), w0 + new Vector2(i == 0 ? -.3f : .3f, -1.2f), w1); }
            Censer(dt, grip + Rot(new Vector2(-1.18f, 3.5f), deg));
            // underground
            if (cut) { mask.transform.localScale = new Vector3(60, 16, 1); mask.transform.position = U.W(cx, GY - 254); } bool heap = sink > .6f; mound.enabled = fin.enabled = heap; if (heap) { float k = Mathf.Clamp01((sink - .6f) * 4); mound.transform.position = U.W(cx, GY + 2); mound.transform.localScale = new Vector3(1.15f, k * (1.2f + Sin(age * 17) * .06f), 1); fin.transform.position = U.W(cx - facing * 10, GY - 22 * k); fin.transform.localScale = new Vector3(facing < 0 ? .62f : -.62f, .62f * k, 1); fin.transform.localRotation = Quaternion.Euler(0, 0, facing * (6 + Sin(age * 15) * 7)); mound.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 13) * 1.1f); }
            for (int i = 0; i < 12; i++) { bool on = ringT >= 0; minis[i].enabled = on; if (!on) continue; float a = i / 12f * TAU, k = Mathf.Clamp01(ringT * 3.2f - i % 3 * .25f) * Mathf.Clamp01((1.35f - ringT) * 5); k *= 1 + Mathf.Clamp01(1 - ringT * 2) * Sin(ringT * 26) * .2f; minis[i].transform.position = U.W(ringX + Cos(a) * 114, GY + 1 + Sin(a) * 5); minis[i].transform.localScale = Vector3.one * Max(0, k) * (1.35f + .35f * Sin(i * 2.7f)); minis[i].transform.localRotation = Quaternion.Euler(0, 0, -Cos(a) * 14 + Sin(age * 5 + i) * 4); }
            // sleep, drifting off him
            bool zz = !under && (mode == "dormant" || stunned || p.open > .5f && mode == "fight" && p.eye < .4f || mode == "dying" && dieT > 1.1f); for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(age * .5f + i / 3f, 1); zs[i].enabled = zz; if (!zz) continue; var f = FaceW; zs[i].transform.position = U.W(f.x + facing * (52 + u * 50) + Sin(u * 9) * 6, f.y + 14 - u * 92); zs[i].transform.localScale = Vector3.one * (.5f + u * .6f); zs[i].color = Color.white.A(Mathf.Sin(u * PI)); }
            foreach (var o in songs) DrawSong(o);
        }
        static readonly Vector3[] hp = new Vector3[16];
        void Hang(LineRenderer l, Vector2 a, Vector2 b, Vector2 c, Vector2 d) { for (int i = 0; i < 16; i++) { float t = i / 15f, u = 1 - t; hp[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; } l.SetPositions(hp); }
        void Censer(float dt, Vector2 hangLocal)
        {   // a real pendulum, unless a swing is carrying it somewhere
            Vector2 hang = body.TransformPoint(hangLocal + (Vector2)rig.root.localPosition); const float R = 1.35f; if (!cenInit) { cenInit = true; cenP = hang; cenW = hang + Vector2.down * R; } dt = Max(dt, 1e-4f); var v = (hang - cenP) / dt; var ac = Vector2.ClampMagnitude((v - hangV) / dt, 38); if (dt > .002f) { hangV = v; cenP = hang; cenV += (-(44 + ac.y) * Mathf.Sin(cenA) - ac.x * Mathf.Cos(cenA)) / R * dt; cenV *= Mathf.Exp(-dt * 3.2f); cenA = Mathf.Clamp(cenA + cenV * dt, -1.1f, 1.1f); }
            Vector2 free = hang + new Vector2(Mathf.Sin(cenA), -Mathf.Cos(cenA)) * R; float floor = -GY / 32 + (censerAt != null ? 1.1f : 1.8f) - sink * Deep; if (censerAt != null) { Vector2 to = U.W(censerAt.Value.x, censerAt.Value.y); to.y += .8f; to = hang + Vector2.ClampMagnitude(to - hang, 2.2f); cenW = Vector2.Lerp(cenW, to, U.Damp(30, dt)); cenA = Mathf.Clamp(Mathf.Atan2(cenW.x - hang.x, hang.y - cenW.y), -1.6f, 1.6f); cenV = 0; } else cenW = Vector2.Lerp(cenW, free, U.Damp(sink > 0 ? 200 : 26, dt)); if (cenW.y < floor) cenW.y = floor;
            Vector2 a = rig.root.InverseTransformPoint(hang), b = rig.root.InverseTransformPoint(cenW), d = b - a; float ang = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg; var ch = Bone("chain"); ch.localPosition = a; ch.localRotation = Quaternion.Euler(0, 0, ang); ch.localScale = new Vector3(1, Max(.2f, d.magnitude / 1.68f), 1); var ce = Bone("censer"); ce.localPosition = b; ce.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(ang * (censerAt != null ? 1 : .7f), -100, 100)); var gw = Bone("censer.glow"); gw.localPosition = b + (Vector2)(ce.localRotation * Vector3.down) * .9f; Pic("censer.glow").color = Color.white.A(.45f + .12f * Sin(age * 5) + (tele > 0 ? .25f : 0)); if (mode != "dying" && !under && Rnd() < dt * 9) { var w = (Vector2)cenW * new Vector2(32, -32); fx.Fluff(w.x, w.y + 20, 1, look.mote, 40, -1.57f, .8f, .22f, .9f); }
        }
        void DrawSong(Song s)
        {
            float al = Min(1, (s.max - s.r) / 300) * Mathf.Clamp01((s.r - 20) / 40), a0 = s.gapA + s.gapW / 2, span = TAU - s.gapW; for (int i = 0; i <= 160; i++) { float a = a0 + span * i / 160, r = s.r + Sin(a * 10 + s.r * .05f); s.l.SetPosition(i, U.W(s.x + Cos(a) * r, s.y + Sin(a) * r)); } s.l.startColor = s.l.endColor = Color.white.A(al); for (int i = 0; i < s.z.Length; i++) { float a = a0 + span * (i + .5f) / s.z.Length; var t = s.z[i].transform; float R = s.r - 20; t.position = U.W(s.x + Cos(a) * R, s.y + Sin(a) * R); t.localRotation = Quaternion.Euler(0, 0, Sin(age * 4 + i) * 12); t.localScale = Vector3.one * Min(.62f, s.r / 260); s.z[i].color = Color.white.A(al * .9f); }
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
