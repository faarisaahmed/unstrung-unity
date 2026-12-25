using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// A Blot That Learned to Hate: a bottle of ink that spilled over a shelf of stories and drank them all.
    /// It comes in as Bead's own shadow, and then it stops doing what Bead does. It has two bodies: this tall one, which reaches, topples, hangs head down
    /// from the ceiling and wells up through the floor, and one with eight legs that runs round the walls (InkwraithCrawl.cs). It puts the lamps out, and at the last drowns the room. The body is one painted picture on a soft mesh, bent along a spine every frame.
    [BossId("inkwraith")]
    public partial class Inkwraith : Boss
    {
        const string A_ = "boss/inkwraith."; const float Tall = 8.8f; const int NX = 8, NY = 26; static readonly Color Ink = new Color(.05f, .04f, .1f), Lilac = new Color(.62f, .57f, .93f), Pale = new Color(.85f, .79f, 1), Pink = new Color(1, .56f, .84f);
        class Limb { public LineRenderer l; public SpriteRenderer tip, pool; public float x, t, tele, h, seed; public int dir; public bool rose; }
        class Drip { public SpriteRenderer r; public float x, t, dur; }
        // the shape it is in: what the script asks for, and (s..) what is shown
        float melt, stretch, lean, size = 1, armF, armB, sMelt, sStretch, sLean, sSize = 1, sF, sB, floodH, seep, dripT, maskX, maskY, top; bool open, noArms; Vector2 maskAt;
        class Lash { public float y, x0, reach, k, coil; public int dir; } Lash lash; float underX, bub; bool under;
        readonly List<Limb> limbs = new List<Limb>(); readonly List<Drip> drips = new List<Drip>(); readonly Vector2[] spine = new Vector2[NY + 1]; readonly float[] bend = new float[NY + 1];
        readonly Mesh mesh; readonly MeshRenderer skin; readonly Material wet, shock, limbMat; readonly Vector3[] rest, verts; readonly LineRenderer[] arms = new LineRenderer[2]; readonly SpriteRenderer[] hands = new SpriteRenderer[2]; readonly LineRenderer spout; float spoutT; readonly SpriteRenderer ripple, crest, sea, veil;
        static readonly Vector3[] EyeAt = { new Vector3(-.2f, 5.7f, .75f), new Vector3(.3f, 6.3f, .6f), new Vector3(-.4f, 4.2f, .7f), new Vector3(.42f, 3.75f, .9f), new Vector3(1.15f, 2.85f, 1), new Vector3(-.62f, 2.75f, .95f), new Vector3(.14f, 2.3f, .7f), new Vector3(2.1f, 1.45f, .85f), new Vector3(-1.25f, 1.15f, .7f), new Vector3(1.75f, 3.55f, .6f), new Vector3(1.75f, 8.15f, .5f) }; readonly SpriteRenderer[] eyes = new SpriteRenderer[11]; readonly float[] lids = new float[11];

        public Inkwraith(Game g, Marker m) : base(g, m, new BossCfg { id = "inkwraith", music = "boss_inkwraith", w = 150, h = 180, glints = 280, introTime = 1.9f, staged = true, meet = 8.4f, noPhysics = true, stagger = 70, staggerWindow = 2.4f, staggerTime = 1.6f, warn = new Color(.85f, .78f, 1) })
        {
            if (dead) return; y = groundY - h; top = Max(arena.y, room.CeilingAbove(cx, groundY - 60)); trigger = new Box(cx - 560, arena.y, 900, arena.h); shadeX = cx; melt = sMelt = .75f; lamp = Art.Lamp(g.actors, new Color(.66f, .58f, 1), .1f, 9);
            wet = new Material(Art.Lit) { mainTexture = Art.Tex(A_ + "body") }; shock = new Material(Art.Flash) { mainTexture = wet.mainTexture }; limbMat = new Material(Art.Lit) { mainTexture = Art.Tex(A_ + "limb") }; if (rig == null) return;
            var body_ = Pic("body"); body_.enabled = false; var bb = body_.sprite.bounds; int n = (NX + 1) * (NY + 1); rest = new Vector3[n]; verts = new Vector3[n]; var uv = new Vector2[n]; var col = new Color[n]; var nor = new Vector3[n]; var tri = new List<int>();
            for (int j = 0, i = 0; j <= NY; j++) for (int k = 0; k <= NX; k++, i++) { float u = k / (float)NX, v = j / (float)NY; rest[i] = verts[i] = new Vector3(Lerp(bb.min.x, bb.max.x, u), Lerp(bb.min.y, bb.max.y, v), 0); uv[i] = new Vector2(u, v); col[i] = Color.white; nor[i] = Vector3.back; if (j < NY && k < NX) tri.AddRange(new[] { i, i + NX + 1, i + 1, i + 1, i + NX + 1, i + NX + 2 }); }
            mesh = new Mesh { vertices = verts, uv = uv, colors = col, normals = nor, triangles = tri.ToArray() }; mesh.MarkDynamic(); skin = Art.Mesh(rig.root, mesh, wet, body_.sortingOrder, "skin");
            for (int i = 0; i < 2; i++) { arms[i] = Thread(rig.root, i == 0 ? 30 : 1); arms[i].widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.3f, .66f), new Keyframe(1, .46f)); sleeves[i] = new Sleeve(this, i == 0 ? 29 : 0); hands[i] = Art.Put(rig.root, A_ + "hand", i == 0 ? 31 : 1); } for (int i = 0; i < eyes.Length; i++) { eyes[i] = Art.Put(rig.root, A_ + "eye.glow", body_.sortingOrder, default, 0, 0, false); eyes[i].transform.localPosition += Vector3.back * .01f; eyes[i].sortingOrder = body_.sortingOrder + 1; }
            spout = Thread(g.actors, Art.Actor); spout.enabled = false; ripple = Put("ripple", Art.Actor + 8); crest = Put("splash", Art.Actor + 7); sea = Put("flood", Art.Actor - 1); veil = Put("flood", Art.FrontGrass + 1); foreach (var s in new[] { sea, veil }) { s.drawMode = SpriteDrawMode.Tiled; s.sharedMaterial = Art.Unlit; } shade = Put("shade", Art.Actor - 1); blot = Put("pool", Art.Actor + 1); BuildCrawl(); for (int i = 0; i < 26; i++) { var e = Art.Put(g.actors, A_ + "eye.glow", Art.Actor - 6, default, 1, 0, false); e.enabled = false; watch.Add(new Watcher { r = e }); }
        }
        SpriteRenderer Put(string n, int order) { var r = Art.Put(g.actors, A_ + n, order); r.enabled = false; return r; }
        LineRenderer Thread(Transform t, int order) { var l = Art.Thread(t, 1, order); l.sharedMaterial = limbMat; l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; l.numCapVertices = 0; l.numCornerVertices = 2; l.widthMultiplier = 1.375f; l.positionCount = 14; return l; }
        class Watcher { public SpriteRenderer r; public Vector2 at; public float size, lid, seed; public bool open; } readonly List<Watcher> watch = new List<Watcher>(); readonly SpriteRenderer shade, blot; float shadeX, shadeUp, eyesUp; bool deep, staring; UnityEngine.Rendering.Universal.Light2D lamp;
        public override void Gone() { Wipe(); KillCrawl(); if (lamp) Kit.Kill(lamp.gameObject); foreach (var q in watch) if (q.r) Kit.Kill(q.r.gameObject); watch.Clear(); foreach (var r in new[] { ripple, crest, sea, veil, shade, blot }) if (r) Kit.Kill(r.gameObject); if (spout) Kit.Kill(spout.gameObject); foreach (var q in sleeves) q?.Kill(); foreach (var o in new Object[] { mesh, wet, shock, limbMat }) if (o) Kit.Kill(o); }
        void Wipe() { foreach (var l in limbs) Drop(l); foreach (var d in drips) Kit.Kill(d.r.gameObject); limbs.Clear(); drips.Clear(); } void Drop(Limb l) { Kit.Kill(l.l.gameObject); Kit.Kill(l.tip.gameObject); Kit.Kill(l.pool.gameObject); }

        // ================================================================= body
        float GY => groundY; float BodyH => 176 * (1 - melt * .9f) * (1 + stretch * .6f) * size; float In(float X, float pad) => Clamp(X, arena.x + pad, arena.x + arena.w - pad);
        IEnumerator During(float sec, System.Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        IEnumerator Ooze(float X, float speed) { X = In(X, w / 2 + 10); for (int i = 0; i < 400 && Abs(cx - X) > 3; i++) { float s = Sign(X - cx) * Min(Abs(X - cx), speed * speedMul / 60); x += s; if (Rnd() < .2f) Splat(cx, GY - 4, 1, 120); yield return null; } }
        void Splat(float X, float Y, int n = 6, float sp = 200) { fx.Bits(X, Y, n, Ink, sp, -1.57f, 2.4f); fx.Bits(X, Y, (n + 1) / 2, Lilac, sp * .9f, -1.57f, 2.2f, .12f); }
        /// The ink itself, wherever it has poured: the falls of the gown, the long back, the face. Not the arms, the sleeves or the crown.
        protected override IEnumerable<Box> Shape()
        {
            if (rig == null || under || !hittable && melt > .6f) yield break; if (run) { if (mode is "fight" or "dying") foreach (var q in CrawlBoxes()) yield return q; yield break; } if (sMelt > .4f && !hang) yield return new Box(cx - 76, GY - 30, 152, 30); if (mode == "dormant") yield break;
            foreach (var q in Along(.08f, .5f, .02f, 4.2f, 16)) yield return q; foreach (var q in Along(-1.5f, .75f, -.4f, 3.2f, 13)) yield return q; foreach (var q in Along(2.3f, .85f, .6f, 3.6f, 17)) yield return q; foreach (var q in Along(.02f, 4.4f, 0, 7, 16)) yield return q; yield return new Box(maskAt.x - 21, maskAt.y - 38, 42, 80);
        }
        IEnumerable<Box> Along(float ax, float ay, float bx, float by, float r) { int n = Mathf.CeilToInt((by - ay) * 32 / (r * 1.5f)); for (int i = 0; i <= n; i++) { float u = i / (float)n; var p = Sim(rig.root.TransformPoint(Map(Lerp(ax, bx, u), Lerp(ay, by, u)))); yield return new Box(p.x - r, Min(p.y, GY - r) - r, 2 * r, 2 * r); } }
        protected override bool Solid => !open && !stunned && mode == "fight" && (run ? !falling && (fly || sv > 260) : swing);

        public override void Step(float dt)
        {
            base.Step(dt); Fence(); if (dead) return; float k = 1 - Mathf.Exp(-dt * 20); void E(ref float v, float to) => v += (to - v) * k; E(ref sMelt, mode == "dying" ? Min(.85f, dieT * .4f) : melt); E(ref sStretch, stretch); E(ref sLean, lean); E(ref sSize, size); float ka = 1 - Mathf.Exp(-dt * 12); sF += (armF - sF) * ka; sB += (armB - sB) * ka; spoutT -= dt;
            float tx = Clamp((bead.cx - cx) / 300, -1, 1) * -facing * -8, ty = Sin(anim * 1.4f) * 3; maskX += (tx - maskX) * Min(1, dt * 3); maskY += (ty - maskY) * Min(1, dt * 3); tapT -= dt; floodH = Mathf.MoveTowards(floodH, deep && mode == "fight" ? 34 : 0, dt * 60); if (mode == "dormant") return; StepCrawl(dt); if (!run) y = hang ? top : GY - h; if (mode == "dying" && run && !fly) Fall(); if (mode == "dying" && run && !falling) { run = false; y = GY - h; sMelt = .7f; }
        }
        /// The gates are three tiles high and open above: without this Bead can hop over one, through the door and out of the fight.
        void Fence() { if (!g.arenaLock || dead) return; float lo = arena.x, hi = arena.x + arena.w; foreach (var m in room.markers) if (m.kind == "gate") { if (m.tx * 64 < room.PxW) lo = Max(lo, m.tx * 32 + 33); else hi = Min(hi, m.tx * 32 - 1); } bead.m.b.x = Clamp(bead.m.b.x, lo, hi - bead.m.b.w); }
        /// Asleep, it is Bead's shadow. Nearly.
        protected override void Idle(float dt)
        {
            under = true; hittable = harmful = false; bool near = bead.cx > arena.x + 220; float lag = near ? 2.2f : 9; shadeX += (bead.cx + (near ? Sin(anim * .8f) * 26 : 0) - shadeX) * Min(1, dt * lag); if (Rnd() < .012f) Splat(shadeX + Rand(-20, 20), GY - 3, 1, 70);
        }
        float lamps = 1; void Dim(float to, float sec = .12f) { lamps = to; Mood(to > .4f ? "#8f9be0" : "#5a62b8", to, sec, to < .2f ? -.25f : 0); }
        static bool At(float t, float dt, float when) => t >= when && t - dt < when;
        protected override void OnStart() { under = true; x = shadeX - w / 2; y = GY - h; Wide(1.12f); if (Met) { under = false; run = true; grow = 1; s = OnCeil(In(bead.cx + 210, 160)); rdir = 1; Edge(s, out ra, out rp); Plant(); Dim(.9f, .5f); stare = 1; } else Dim(.6f, 1.2f); }
        protected override void IntroUpdate(float dt, float t)
        {
            if (Met) { if (At(t, dt, .7f)) { Sfx("leap", 1, .7f); stare = 0; Fall(); } return; }
            float bx = bead.cx, to = In(bx + 230, 200);
            if (t < 1.5f) { shadeX = Lerp(bx, to, Ease(.35f, 1.4f, t)); if (Rnd() < .06f) Sfx("rustle", .25f, .7f); }                      // Bead stands still. The shadow walks on
            else if (t < 2.7f) { shadeUp = Ease(1.5f, 2.6f, t); if (At(t, dt, 1.5f)) Sfx("grow", .6f, .6f); }                               // it gets up
            if (At(t, dt, 3f)) { eyesUp = 1; Sfx("blip", .5f, .5f); } if (At(t, dt, 3.55f)) { eyesUp = 2; Sfx("blip", .5f, .42f); }          // one eye, then the other
            if (!run && !under == false) { x = shadeX - w / 2; y = GY - h - 30 * shadeUp; }
            if (At(t, dt, 4.1f)) { under = false; shadeUp = 0; eyesUp = 0; run = true; veiled = true; s = OnFloor(shadeX); rdir = 1; Edge(s, out ra, out rp); Plant(); Sfx("rustle", 1.2f, .6f); Sfx("screech", .5f, .6f); Splat(shadeX, GY, 12, 320); }
            if (run && t < 5) grow = Ease(4.1f, 4.55f, t); if (At(t, dt, 4.6f)) { rdir = 1; sLeft = Mathf.Repeat(OnCeil(In(bx + 60, 160)) - s, Round); sTop = 2600; }   // eight legs, and gone up the wall
            for (int i = 0; i < 4; i++) if (At(t, dt, 4.75f + i * .28f)) { Dim(new[] { .42f, .26f, .15f, .08f }[i]); Sfx("lever", .7f, .7f - i * .08f); Shake(2, .08f); }                       // the lamps, one after another
            if (t > 4.7f) g.cam.focusZoom = 1; if (t > 4.7f) g.cam.focus = t < 6.1f ? null : new Vector2(bx, t < 7.8f ? top + 235 : GY - 150);
            if (At(t, dt, 6f)) DripFx(bx - 34); if (At(t, dt, 6.55f)) DripFx(bx + 22);
            if (At(t, dt, 6.5f)) { stare = 1; sLeft = Min(sLeft, 60); }
            if (At(t, dt, 7.1f)) { veiled = false; Reveal(null, .8f); Sfx("screech", 1.2f); g.cam.Punch(1); fx.Ring(headAt.x, headAt.y, 20, 320, .7f, Pale); Dim(.9f, .25f); }
            if (At(t, dt, 7.7f)) { stare = 0; Fall(); rv = new Vector2(bx > arena.x + arena.w / 2 ? -330 : 330, 60); }
        }
        void DripFx(float X) { fx.Bits(X, GY - 30, 5, Ink, 160, -1.57f, 2); fx.Bits(X, GY - 28, 3, Lilac, 150, -1.57f, 2, .1f); Sfx("drop", .9f, .8f); }
        protected override void Think(float dt)
        {
            bool on = mode == "fight";
            for (int i = limbs.Count - 1; i >= 0; i--)
            {
                var l = limbs[i]; l.t += dt; if (l.t > l.tele && !l.rose) { l.rose = true; Sfx("whip", .8f, .9f); Splat(l.x, GY, 6, 260); Shake(2, .1f); } if (on && l.t > l.tele && l.t < l.tele + .45f) hits.Add(new Box(l.x - 24, GY - l.h, 48, l.h)); if (l.t > l.tele + .8f) { Drop(l); limbs.RemoveAt(i); }
            }
            for (int i = drips.Count - 1; i >= 0; i--) { var d = drips[i]; d.t += dt; if (d.t < d.dur) continue; if (on) Fire(d.x, top + 12, 0, 900, new Opt { gravity = 1500, art = "shot/inkwraith_drop", r = 11, life = 3, tint = Pale, onDie = s => { fx.Bits(s.cx, s.cy, 4, Ink, 160, -1.57f, 2); fx.Bits(s.cx, s.cy, 2, Lilac, 150, -1.57f, 2, .1f); } }); Kit.Kill(d.r.gameObject); drips.RemoveAt(i); }
            if (lash != null && lash.k > .05f) { float x1 = lash.x0 + lash.dir * lash.reach * lash.k; hits.Add(new Box(Min(lash.x0, x1), lash.y - 16, Abs(x1 - lash.x0), 32)); }
            if (on && floodH > 20 && bead.m.b.y + bead.m.b.h > GY - floodH + 6) { bead.Hurt(1, cx); if (bead.m.vy > -300) { bead.m.vy = -760; Splat(bead.cx, GY - floodH, 8, 300); } }   // it throws Bead back out
            if (on && deep && (dripT -= dt) <= 0) { dripT = 2.6f; DripAt(In(bead.cx + Rand(-120, 120), 30), .8f); }   // the ceiling weeps
        }
        protected override void OnInterrupt() { if (under) { under = false; x = In(underX, w / 2) - w / 2; } drip = stare = crouch = 0; swing = staring = veiled = false; if (phase > 1 && mode == "fight") Dim(phase > 2 ? .34f : .42f, .4f); lash = null; open = noArms = false; lean = stretch = 0; size = 1; seep = bub = 0; melt = Min(melt, .6f); armF = armB = 0; spoutT = tele = 0; noStagger = false; hittable = harmful = mode == "fight"; for (int i = limbs.Count - 1; i >= 0; i--) if (limbs[i].t < limbs[i].tele) { Drop(limbs[i]); limbs.RemoveAt(i); } for (int i = drips.Count - 1; i >= 0; i--) { Kit.Kill(drips[i].r.gameObject); drips.RemoveAt(i); } }
        protected override void OnDeath() { OnInterrupt(); deep = false; if (hang || Up || fly) Fall(); Wipe(); hittable = harmful = false; Splat(cx, GY - 120, 24, 520); g.cam.focus = new Vector2(cx, GY - 120); g.cam.focusZoom = .85f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The ink runs clear", "Whole sentences float to the top and drift off."); Splat(cx, GY - 40, 30, 560); fx.Bits(cx, GY - 60, 24, Palette.Bone, 420); }
        protected override IEnumerator Staggered()
        {   // splashed apart: the mask bobs loose on the pool
            stunned = true; yield return Landed(); Sfx("splash", 1.3f); Sfx("bossHit"); g.SlowMo(.3f, .25f); Shake(7, .3f); Splat(cx, GY - 60, 20, 420); fx.Bits(maskAt.x, maskAt.y, 6, Palette.Bone, 320); yield return During(.25f, k => melt = k * .72f); melt = .72f; yield return cfg.staggerTime; stunned = false; yield return During(.3f, k => melt = .72f * (1 - k)); melt = 0; yield return .2f;
        }
        protected override void OnPhase(int n) { Interrupt(n == 2 ? Dark() : Drown()); if (n == 2) Chain("eyes"); else Chain("reach"); }
        IEnumerator Roar(float up) { Sfx("bossRoar"); Shake(7, .7f); tele = .9f; Splat(cx, GY - 80, 18, 420); float m0 = melt; yield return During(.45f, k => { stretch = k * up; armF = armB = 1; melt = m0 * (1 - k); }); melt = 0; Sfx("screech"); Sfx("phase"); Shake(10, .8f); g.cam.Punch(1); fx.Ring(cx, GY - 260, 20, 340, .7f, phase > 2 ? Pink : Pale); }
        IEnumerator Dark()
        {   // it puts the lamps out, one, two, three. Then the room opens its eyes
            noStagger = true; hittable = false; yield return Landed(); g.SlowMo(.3f, .35f); yield return Roar(.6f); foreach (float to in new[] { .8f, .62f, .42f }) { Dim(to); Sfx("lever", 1, .7f); Sfx("pound", .7f); Shake(5, .2f); yield return .34f; } Scatter(); staring = true; yield return .3f; yield return During(.35f, k => { stretch = .6f * (1 - k); armF = armB = 1 - k; }); hittable = true; noStagger = false;
        }
        static readonly (int x, int y, int w)[] Rafts = { (4, 14, 5), (23, 14, 5), (37, 14, 5), (55, 14, 5), (21, 10, 4), (39, 10, 4) };
        IEnumerator Drown()
        {   // the mask breaks, and there is one more behind it. Shelves come up; then everything below them is ink, for good
            noStagger = true; hittable = false; yield return Landed(); g.SlowMo(.3f, .35f); yield return Roar(.95f); Sfx("glassHit", 1.4f, .7f); fx.Bits(maskAt.x, maskAt.y, 18, Palette.Bone, 460); Dim(.34f, .6f); if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .3f;
            foreach (var q in Rafts) { Carve(q.x, q.y, q.w, 1, '='); Splat(q.x * 32 + q.w * 16, q.y * 32, 10, 300); fx.Dust(q.x * 32 + q.w * 16, q.y * 32 + 10, 6, look.dust, 160); Sfx("land", .6f, .7f); yield return .08f; } Warn(arena.x, GY - 44, arena.w, 44, 2, new Color(.6f, .48f, .95f)); Sfx("warn", 1.2f); Wide(1.2f); yield return During(2, k => { seep = k; if (Rnd() < .6f) Splat(Rand(arena.x, arena.x + arena.w), GY - 3, 1, 180); }); Sfx("splash", 1.5f, .6f); Shake(8, .8f); deep = true; seep = 0; yield return During(.5f, k => { stretch = .95f * (1 - k); armF = armB = 1 - k; }); hittable = true; noStagger = false;
        }
        /// Eyes on the back wall: pairs of them, wherever it is dark. They only look.
        void Scatter() { for (int i = 0; i < watch.Count; i += 2) { var c = new Vector2(Rand(arena.x + 60, arena.x + arena.w - 60), Rand(top + 60, GY - 150)); float z = Rand(.4f, .8f), sd = Rand(0, 9), tilt = Rand(-5, 5); for (int k = 0; k < 2; k++) { var q = watch[i + k]; q.at = c + new Vector2((k * 2 - 1) * 17 * z, (k * 2 - 1) * tilt); q.size = z * (k == 0 ? .86f : 1); q.seed = sd; } } }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            bool P2 = phase > 1, P3 = phase > 2; minions.RemoveAll(m => m.dead);
            yield return new Attack("skitter", Skitter, 3); yield return new Attack("lap", Lap, 2.4f); yield return new Attack("hang", Hang, 2.2f); yield return new Attack("sink", Undertow, 2);
            yield return new Attack("grasp", Grasp, 1.8f, () => !P3); yield return new Attack("crash", Crash, 1.8f, () => !P3); yield return new Attack("tendrils", Tendrils, 1.5f, () => !P3);
            yield return new Attack("eyes", Eyes, 1.8f, () => P2); yield return new Attack("rain", Rain, 1.2f, () => P2 && !P3); yield return new Attack("split", Split, minions.Count < 2 ? 1 : 0, () => P2 && !P3); yield return new Attack("reach", Reaching, 2, () => P3);
        }

        // ---- on eight legs
        IEnumerator Skitter()
        {   // up the wall, along the ceiling until it is over Bead. It stops. It looks. Then straight down. Later it goes back up and does it again, a beat late
            yield return Loose(); drip = phase > 1 ? 180 : 0; dripWay = -999; if (!Up) { int way = rp.x > arena.x + arena.w / 2 ? 1 : -1; yield return Go(OnCeil(way > 0 ? ER - 90 : EL + 90), 1150 + phase * 80, way); } yield return Shadow(900 + phase * 90); drip = 0; int n = phase > 1 ? 2 : 1;
            for (int i = 0; i < n; i++) { stare = 1; tele = .3f; yield return i == 0 ? .3f : .55f; yield return Pounce(.45f); stare = 0; if (i < n - 1) { yield return .22f; yield return Spring(rp.x + (bead.cx > rp.x ? 230 : -230)); yield return Shadow(1000, .7f); } }
            open = true; crouch = 1; yield return 1.05f; open = false; crouch = 0; yield return .1f;
        }
        IEnumerator Lap()
        {   // once round the room, along the floor both times: jump, then look up, then jump again. From the second phase it stops short the second time, and gets up
            yield return Loose(); int way = rp.x > arena.x + arena.w / 2 ? 1 : -1; float wall = way > 0 ? OnRight(Skin - 170) : OnLeft(Skin - 170); if (Up) way = -way; yield return Go(wall, 1500); bool right = rp.x > arena.x + arena.w / 2; float sp = 1040 + phase * 60;
            stare = 1; crouch = 1; tele = .7f; Sfx("screech", .7f, 1.2f); Warn(arena.x, Skin - 70, arena.w, 70, .7f); yield return .7f; stare = crouch = 0; int d = right ? -1 : 1; drip = 0; yield return Go(right ? OnLeft(Skin - 200) : OnRight(Skin - 200), sp, d); drip = 190; dripWay = -999; yield return Go(right ? OnRight(Skin - 170) : OnLeft(Skin - 170), sp + 420, d); drip = 0;
            stare = 1; crouch = 1; tele = .45f; if (phase == 1) { Warn(arena.x, Skin - 70, arena.w, 70, .5f); yield return .5f; stare = crouch = 0; yield return Go(right ? OnFloor(EL + 200) : OnFloor(ER - 200), sp, d); open = true; crouch = 1; yield return .9f; open = false; crouch = 0; }
            else { float to = In(bead.cx + (right ? 230 : -230), 120), x0 = right ? to : EL, W = right ? ER - to : to - EL; Warn(x0, Skin - 70, Max(40, W), 70, .5f); yield return .5f; stare = crouch = 0; yield return Go(OnFloor(to), sp, d); yield return Tower(); if (deep) yield return Reaching(); else yield return Topple(); }
        }
        IEnumerator Eyes()
        {   // all dark. Eyes open everywhere, and most of them are only eyes. The ones that stay open are the ones that come
            yield return Loose(); noStagger = true; float back = phase > 2 ? .34f : .42f; if (!Up) yield return Go(OnCeil(rp.x), 1500, rp.x > arena.x + arena.w / 2 ? 1 : -1); Dim(.05f, .3f); veiled = true; Sfx("lever", 1, .6f); staring = false; yield return .45f; int n = phase + 1;
            for (int i = 0; i < n; i++)
            {
                float side = Rnd() < .5f ? -1 : 1, X = In(bead.cx + side * Rand(180, 330), 130); if (Abs(X - bead.cx) < 120) X = In(bead.cx - side * 260, 130); s = OnCeil(X); sLeft = sv = 0; Edge(s, out ra, out rp); Plant(); grow = 1; run = true; float bx = bead.cx; int k = 0;
                for (int j = 0; j < watch.Count; j++) watch[j].open = false; foreach (float off in new[] { -470f, -300, -130, 60, 210, 390, 540 }) { float fxX = bx + off + Rand(-24, 24); if (fxX < arena.x + 50 || fxX > arena.x + arena.w - 50 || Abs(fxX - X) < 110) continue; for (int e = 0; e < 2; e++) { var q = watch[k++]; q.at = new Vector2(fxX + (e * 2 - 1) * 15, top + 110 + Sin(off) * 34); q.size = .8f; q.seed = off; q.open = true; } }
                stare = 1; Sfx("tick", 1.2f, .5f); yield return i == 0 ? .6f : .42f; foreach (var q in watch) q.open = false; Sfx("tick", 1, .8f); yield return .12f; yield return Pounce(.5f); yield return .28f; if (i < n - 1) { yield return During(.14f, q => grow = 1 - q); yield return .16f; }
            }
            veiled = false; stare = 0; Dim(back, .3f); if (phase > 1) { Scatter(); staring = true; } noStagger = false; open = true; crouch = 1; yield return 1.3f; open = false; crouch = 0;
        }
        IEnumerator Hang()
        {   // it lets itself down from the ceiling, head first, and swings like the weight in a clock: one side, the other, wait, and once more
            yield return Loose(); if (!Up) { int way = rp.x > arena.x + arena.w / 2 ? 1 : -1; yield return Go(OnCeil(way > 0 ? ER - 90 : EL + 90), 1250, way); } yield return Shadow(1000, 1.6f); s = OnCeil(In(rp.x, 200)); yield return Tower(); int d = DirTo(); int n = phase > 1 ? 4 : 3;
            for (int i = 0; i < n; i++)
            {
                facing = -d; float zx = d > 0 ? cx - 40 : cx - 330, hold = i == 2 ? .85f : .55f; tele = hold; Sfx("charge", .8f, .8f + i * .06f); Warn(zx, GY - 200, 370, 200 - (deep ? 34 : 0), hold); yield return During(hold, k => { stretch = -.2f * k; lean = -.2f * k; armF = armB = k; });
                Sfx("whip", 1.2f, .6f); swing = true; yield return During(.2f, k => { stretch = Lerp(-.2f, 1, k); size = 1 + .24f * k; lean = Lerp(-.2f, .3f, k); }); Shake(5, .2f); Splat(cx + d * 250, Skin, 10, 340); yield return .1f; swing = false; yield return During(.24f, k => { stretch = 1 - k; lean = .3f * (1 - k); size = 1.24f - .24f * k; armF = armB = 1 - k; }); d = -d;
            }
            Sfx("hang", 1, .6f); yield return During(.3f, k => { stretch = k; size = 1 + .2f * k; }); open = true; for (float t = 0; t < 1.3f; t += 1 / 60f) { lean = Sin(t * 3) * .06f; yield return null; } open = false; yield return During(.2f, k => { stretch = 1 - k; size = 1.2f - .2f * k; lean = 0; }); yield return Loose();
        }

        // ---- at its full height
        IEnumerator Reach(int dir, float Y, float reach, float gap, float wait_, float out_, float hold)
        {
            float x0 = cx + dir * gap; lash = new Lash { y = Y, dir = dir, x0 = x0, reach = reach }; Warn(dir > 0 ? x0 : x0 - reach, Y - 16, reach, 32, wait_); tele = wait_; Sfx("rustle"); bool high = Y < GY - 50; yield return During(wait_, k => { lash.coil = k; if (!deep) { stretch = high ? k * .3f : -k * .12f; lean = -k * .14f; } });
            Sfx("whip", 1.2f, .85f); if (!deep) lean = .16f; yield return During(out_, k => lash.k = k); Shake(3, .15f); fx.Bits(x0 + dir * reach, Y, 5, Lilac, 300); yield return hold; yield return During(.22f, k => lash.k = 1 - k); lash = null; if (!deep) stretch = lean = 0;
        }
        IEnumerator Grasp()
        {   // a claw along the floor: jump. From the second phase another at head height: stay down. Then the other hand, over the top
            yield return Near(270); FacePlayer(); yield return Reach(facing, GY - 18, 470, 40, .5f, .14f, .16f); yield return .12f; if (phase > 1) { FacePlayer(); yield return Reach(facing, GY - 92, 470, 40, .5f, .14f, .16f); yield return .12f; }
            FacePlayer(); int f = facing; armB = armF = 1; stretch = .3f; tele = .6f; Sfx("charge"); float zx = f > 0 ? cx + 40 : cx - 230; Warn(zx, GY - 210, 190, 210, .6f); yield return .6f; armB = armF = -1; stretch = -.16f; lean = .3f; Sfx("slam", 1.2f); Shake(7, .3f); Zone(zx, GY - 210, 190, 210, .14f); Splat(zx + 95, GY, 14, 360); fx.Dust(zx + 95, GY, 8, look.dust, 200); yield return .14f; open = true; yield return .75f; open = false; armF = armB = 0; stretch = lean = 0; yield return .25f;
        }

        IEnumerator Undertow()
        {   // it sinks; two eyes in a ripple hunt Bead; the floor bubbles; it wells up there
            yield return Loose(); if (!Down) { Fall(); while (falling) yield return null; } tele = .5f; Sfx("splash", 1, .8f); harmful = false; yield return During(.3f, k => grow = 1 - k); run = false; melt = sMelt = 1; x = In(rp.x, w / 2) - w / 2; y = GY - h; int times = phase > 1 ? 2 : 1;
            for (int i = 0; i < times; i++)
            {
                hittable = harmful = false; under = true; underX = cx; bub = 0; float sp = 360 * speedMul / 60; yield return During(i > 0 ? .7f : 1.1f, _ => { underX = In(underX + Clamp(bead.cx - underX, -sp, sp), 60); if (Rnd() < .25f) Splat(underX, GY - 3, 1, 110); });
                Sfx("warn"); Warn(underX - 58, GY - 240, 116, 240, .55f); yield return During(.55f, k => { bub = k; if (Rnd() < .5f) Splat(underX + Rand(-46, 46), GY - 3, 1, 150 + 160 * k); }); x = In(underX, w / 2) - w / 2; Jumped(); under = false; bub = 0; FacePlayer(); Sfx("burst", 1.2f, .8f); Shake(8, .3f); Zone(cx - 58, GY - 240, 116, 240, .25f); Splat(cx, GY, 18, 460); crestT = .5f; crestX = cx; hittable = harmful = swing = true;
                if (phase > 2) for (int k = -2; k <= 2; k++) Fire(cx, GY - 160, k * 120, -Rand(520, 640), new Opt { gravity = 1300, art = "shot/inkwraith_drop", r = 10, life = 3, tint = Pale }); armF = armB = 1; yield return During(.3f, k => { melt = 1 - k; stretch = Sin(k * PI) * .8f; }); melt = stretch = 0; armF = armB = 0; swing = false;
                if (i < times - 1) { yield return .35f; Sfx("splash", 1, .8f); harmful = false; yield return During(.4f, k => melt = k); }
            }
            open = true; stretch = -.12f; yield return .8f; open = false; stretch = 0;
        }
        float crestT, crestX;

        IEnumerator Tendrils()
        {   // hands under the floor. First three that follow Bead, later a thicket in turns: stand where the next ones are not
            yield return Near(380); tele = .45f; Sfx("rustle"); yield return During(.45f, k => { melt = k * .35f; armF = armB = -.5f * k; }); melt = .35f;
            if (phase < 2) for (int i = 0; i < 3; i++) { Grow(bead.cx, .6f); yield return .55f; }
            else { float at = bead.cx + Rand(-30, 30); int waves = phase > 2 ? 3 : 2; for (int k = 0; k < waves; k++) { for (int i = -5 + k % 2; i <= 5; i += 2) { float X = at + i * 120; if (X > arena.x + 24 && X < arena.x + arena.w - 24) Grow(X, .75f); } Sfx("warn", .6f); yield return .85f; } }
            armF = armB = 0; yield return During(.3f, k => melt = .35f * (1 - k)); melt = 0; open = true; yield return .65f; open = false;
        }
        void Grow(float X, float wait_) { X = In(X, 24); var l = new Limb { x = X, tele = wait_ / speedMul, h = 200 + Rand(0, 40), dir = Rnd() < .5f ? -1 : 1, seed = Rand(0, 9), l = Thread(g.actors, Art.Actor + 8), tip = Art.Put(g.actors, A_ + "spike", Art.Actor + 9), pool = Art.Put(g.actors, A_ + "pool", Art.Actor + 7) }; l.l.widthCurve = new AnimationCurve(new Keyframe(0, 1.1f), new Keyframe(.5f, .72f), new Keyframe(1, .42f)); l.l.enabled = l.tip.enabled = false; l.pool.transform.localScale = Vector3.zero; l.pool.transform.position = U.W(X, GY - 1); limbs.Add(l); Warn(X - 24, GY - l.h, 48, l.h, wait_); }

        IEnumerator Crash()
        {   // it rears up and topples over like a breaker; the wave rolls on. Then it lies there
            yield return Near(240); yield return Topple();
        }
        IEnumerator Topple()
        {
            FacePlayer(); int f = facing; tele = .7f; Sfx("charge", 1.2f, .8f); float zx = f > 0 ? cx : cx - 280; Warn(zx, GY - 150, 280, 150, .7f); armF = armB = 1; yield return During(.7f, k => { stretch = k * .7f; lean = -k * .2f; });
            Sfx("splash", 1.5f, .7f); swing = true; yield return During(.12f, k => { stretch = .7f - k * .4f; lean = k; }); armF = armB = -1; Zone(zx, GY - 150, 280, 150, .16f); Sfx("slam", 1.2f, .8f); Shake(9, .35f); Shockwave(Clamp(cx + f * 280, arena.x + 10, arena.x + arena.w - 10), f, 380 + phase * 40, 50, new Opt { color = "#9d92ee" }); Splat(cx + f * 160, GY, 20, 460); fx.Bits(cx + f * 250, GY - 10, 10, Lilac, 420, f > 0 ? -.9f : -2.2f, 1); yield return .16f;
            swing = false; open = true; yield return During(.25f, k => { melt = k * .3f; stretch = .3f - k * .15f; }); yield return .95f; open = false; armF = armB = 0; yield return During(.35f, k => { melt = .3f * (1 - k); lean = 1 - k; stretch = .15f * (1 - k); }); melt = lean = stretch = 0; yield return .2f;
        }

        IEnumerator Rain()
        {   // it spits itself at the ceiling. Look up: where it gathers, it falls
            yield return Near(420); tele = .5f; Sfx("charge", .8f); yield return During(.5f, k => { stretch = k * .6f; lean = -k * .12f; armF = armB = 1; }); Sfx("splash", 1.3f); spoutT = .45f; Splat(cx, GY - 330, 12, 420); Shake(4, .3f); yield return .3f; Splat(cx, top + 10, 16, 320); lean = 0; yield return During(.3f, k => stretch = .6f * (1 - k)); stretch = 0; armF = armB = 0;
            for (int k = 0; k < 2 + phase; k++) { float at = bead.cx + (k % 2) * 50; for (int i = -4; i <= 4; i++) { float X = at + i * 100; if (X > arena.x + 16 && X < arena.x + arena.w - 16) DripAt(X, .7f); } Sfx("drop", .7f); yield return .8f; } open = true; yield return .9f; open = false;
        }
        void DripAt(float X, float wait_) { drips.Add(new Drip { x = X, dur = wait_ / speedMul, r = Art.Put(g.actors, A_ + "gather", Art.Actor + 6, U.W(X, top), 0) }); Warn(X - 10, top, 20, GY - top, wait_ + .3f, new Color(.6f, .48f, .95f)); }   // the chalk stays until it lands

        IEnumerator Split()
        {   // it tears two pieces off itself, and they get up
            yield return Near(400); tele = .6f; Sfx("splash", 1, 1.2f); yield return During(.6f, k => { stretch = Sin(k * PI * 3) * .2f; size = 1 + k * .1f; armF = armB = k; }); float y0 = GY - BodyH; foreach (int s in new[] { -1, 1 }) { float tx = In(cx + s * Rand(200, 300), 40); WarnFloor(tx - 30, 60, .75f, 24); var v = ArcVel(cx + s * 40, y0, tx, GY - 14, .75f, 1400); Fire(cx + s * 40, y0, v.x, v.y, new Opt { gravity = 1400, art = "shot/inkwraith_gob", r = 14, life = 3, noScale = true, tint = Pale, onDie = Hatch }); }
            Sfx("burst"); Splat(cx, y0, 12, 380); yield return During(.4f, k => { size = Lerp(1.1f, .88f, k); stretch = 0; armF = armB = 0; }); open = true; yield return .7f; open = false; yield return During(.2f, k => size = Lerp(.88f, 1, k));
        }
        void Hatch(Shot s) { if (mode != "fight") return; Splat(s.cx, s.cy, 8); Sfx("splash", .7f, 1.4f); if (minions.Count < 4) Summon("archive_blotling", Mathf.FloorToInt(In(s.cx, 20) / 32), Mathf.FloorToInt((GY - 1) / 32), null, .55f); }

        IEnumerator Reaching()
        {   // out of the black water beside Bead's shelf: an arm for the shelf, a mouthful for the next one, an arm again
            yield return Near(300, 1200); yield return During(.3f, k => stretch = k * .5f); for (int i = 0; i < 3; i++) { facing = DirTo(); if (i == 1) { float tx = bead.cx, ty = bead.cy; WarnCircle(tx, ty, 34, .7f); var v = ArcVel(cx, GY - BodyH, tx, ty, .7f, 1300); Fire(cx, GY - BodyH, v.x, v.y, new Opt { gravity = 1300, art = "shot/inkwraith_gob", r = 13, life = 2, noScale = true, tint = Pale }); Sfx("spit"); yield return .5f; } else { yield return Reach(facing, Clamp(bead.cy, arena.y + 60, Skin - 20), 560, 50, .55f, .16f, .18f); yield return .15f; } }
            open = true; armF = armB = -.6f; yield return During(.4f, k => { stretch = .5f * (1 - k); melt = k * .2f; }); yield return 1.2f; open = false; armF = armB = 0; melt = stretch = 0;
        }

        // ================================================================= the puppet
        static Quaternion Rot(float a) => Quaternion.Euler(0, 0, a); static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        /// A point of the painted picture (units, foot at 0,0) in the shape the ink has right now.
        Vector2 Map(float X, float Y) { if (Y <= 0) return new Vector2(X * Wide(0), Y); float f = Min(Y / Tall, 1.12f) * NY; int i = Mathf.Min((int)f, NY - 1); f -= i; var c = Vector2.LerpUnclamped(spine[i], spine[i + 1], f); float a = Mathf.LerpUnclamped(bend[i], bend[i + 1], f); var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (X * Wide(Y / Tall)); p.y = Max(p.y, .02f); return p; }
        float Wide(float v) => (1 + sMelt * .45f - Clamp(sStretch, -.3f, 1) * .16f) * sSize * (1 + Sin(anim * 2.6f - v * 7) * .025f); float Turn(float Y) => bend[Mathf.Clamp((int)(Y / Tall * NY), 0, NY)] * Mathf.Rad2Deg;
        // the rig finds a part by comparing names, which is slow every frame: remember them
        readonly Dictionary<string, Transform> parts_ = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> pics_ = new Dictionary<string, SpriteRenderer>();
        Transform Part(string n) { if (!parts_.TryGetValue(n, out var t)) parts_[n] = t = rig[n]; return t; } SpriteRenderer Pic(string n) { if (!pics_.TryGetValue(n, out var r)) pics_[n] = r = rig.Sprite(n); return r; }
        protected override void Draw(float dt)
        {
            if (rig == null || !mesh) return; var root = rig.root; bool gone = under || run; DrawCrawl(dt); DrawShade(dt); if (lamp) { if (run) lamp.transform.position = U.W(headAt.x, headAt.y + 20); else if (gone) lamp.transform.position = U.W(underX, GY - 30); else lamp.transform.position = U.W(cx, hang ? top + 170 : GY - 190); lamp.intensity = Mathf.Lerp(lamp.intensity, mode == "dormant" || under && mode == "intro" ? .1f : veiled ? .25f : 1 + (1 - lamps) * 1.7f, U.Damp(8, dt)); } if (root.gameObject.activeSelf == gone) root.gameObject.SetActive(!gone); Puddles(dt); if (gone) return; Pic("body").enabled = false; skin.sharedMaterial = flashT > 0 ? shock : wet;
            float ds = Tall * Max(.03f, 1 - sMelt * .95f) * (1 + sStretch * (sStretch > 0 ? .33f : .5f)) * sSize / NY; Vector2 at = default; for (int i = 0; i <= NY; i++) { float v = i / (float)NY; bend[i] = sLean * (sLean > 0 ? 2.45f : 1.86f) * Ease(0, sLean > .5f ? .6f : .7f, v) + (Lerp(-.13f, .3f, Ease(.1f, .95f, v)) - .06f * Sin(v * 9)) * (1 - sMelt) * (1 - .5f * Mathf.Clamp01(sStretch)) + Sin(anim * 1.9f - v * 3) * .06f * v; spine[i] = at; at += new Vector2(-Mathf.Sin(bend[i]), Mathf.Cos(bend[i])) * ds; }
            for (int i = 0; i < rest.Length; i++) verts[i] = Map(rest[i].x, rest[i].y); mesh.vertices = verts; mesh.RecalculateBounds();
            // what floats on it
            bool torn = phase > 2 || mode == "dying"; float hs = 1 - sMelt * .95f, loose = stunned ? 1 : 0, bob = Sin(anim * 3) * .07f * (sMelt + .2f), ma = Turn(7.6f) * .8f + (stunned ? 30 + Sin(anim * 4) * 7 : sMelt * 58) + Sin(anim * 1.4f) * 1.5f; Vector2 mp = Map(-.27f, 7.89f) + new Vector2(.04f - maskX / 32 * .5f - loose * 1.2f, maskY / 32 + bob); mp.y = Max(mp.y, .8f + bob); var mr = Rot(ma); float mk = 1 + Clamp(sStretch, -.2f, 1) * .16f;
            foreach (var n in new[] { "mask", "maskb", "look.glow" }) { var t = Part(n); t.localPosition = mp; t.localRotation = mr; t.localScale = new Vector3(mk, mk, 1); } var big = Part("big.glow"); big.localPosition = mp + (Vector2)(mr * new Vector3(.24f, .16f, 0) * mk); big.localRotation = mr; float wink = stunned ? .35f : Sin(anim * .9f) > .985f ? .1f : 1; big.localScale = new Vector3(1, wink, 1) * (tele > 0 ? 1.12f : 1); Pic("mask").enabled = !torn; Pic("maskb").enabled = Pic("big.glow").enabled = torn;
            var look = Pic("look.glow"); look.color = Color.white.A(mode == "dormant" ? .12f : stunned ? .3f : tele > 0 ? 1 : .8f + Sin(anim * 6) * .1f); look.enabled = !torn; maskAt = root.TransformPoint(mp) is var wp ? new Vector2(wp.x * 32, -wp.y * 32) : default;
            float ca = Turn(8.4f) - 7 + sMelt * 30 + Sin(anim * 1.7f) * 1.5f; ca = Min(ca, 96); Vector2 cp = Map(.02f, 8.75f); cp.y = Max(cp.y, .5f + Mathf.Clamp01(sLean) * .6f); cp.x += sMelt * 1.7f; Part("crown").localPosition = cp; Part("crown").localRotation = Rot(ca); Part("label").localPosition = cp + (Vector2)(Rot(ca) * new Vector3(.68f, .06f, 0)); Pic("label").enabled = cp.y > 1.9f; Part("label").localScale = new Vector3(body.localScale.x < 0 ? -1 : 1, 1, 1);
            Part("pool").localScale = new Vector3((1 + sMelt * .3f) * sSize + Sin(anim * 2) * .02f, 1 + sMelt * .5f, 1); { var hp_ = Map(0, 6.5f); hp_.y = Max(hp_.y, 3.4f); Part("halo.glow").localPosition = hp_; } Pic("halo.glow").color = (phase > 2 ? Pink : Color.white).A((mode == "dormant" ? .25f : tele > 0 ? 1 : .7f) * (1 - sMelt * .6f));
            for (int i = 0; i < eyes.Length; i++) { bool want = mode != "dormant" && (phase > 2 || phase > 1 && i % 2 == 0) && sMelt < .6f && Sin(anim * .7f + i * 9.1f) < .96f; lids[i] = Mathf.MoveTowards(lids[i], want ? stunned ? .3f : 1 : 0, dt * 7); var e = eyes[i].transform; e.localPosition = Map(EyeAt[i].x, EyeAt[i].y); e.localRotation = Rot(Turn(EyeAt[i].y) + Sin(i * 5) * 16); e.localScale = new Vector3(1, lids[i], 1) * EyeAt[i].z; eyes[i].enabled = lids[i] > .05f; }
            Arm(0, sF); Arm(1, sB);
        }
        /// A wet, tattered sheet hanging off an arm between elbow and wrist. It lags, and lies down where it meets the floor.
        class Sleeve
        {
            const int NX = 12, NY = 6; readonly Inkwraith k; readonly Mesh m = new Mesh(); readonly MeshRenderer r; readonly Material wet, shock; readonly Vector3[] v = new Vector3[(NX + 1) * (NY + 1)]; float lag, px;
            public Sleeve(Inkwraith k, int order)
            {
                this.k = k; var uv = new Vector2[v.Length]; var col = new Color[v.Length]; var tri = new List<int>(); for (int j = 0, i = 0; j <= NY; j++) for (int x = 0; x <= NX; x++, i++) { uv[i] = new Vector2(x / (float)NX, 1 - j / (float)NY); col[i] = Color.white; if (j < NY && x < NX) tri.AddRange(new[] { i, i + 1, i + NX + 1, i + 1, i + NX + 2, i + NX + 1 }); }
                m.MarkDynamic(); m.vertices = v; m.uv = uv; m.colors = col; m.triangles = tri.ToArray(); wet = Art.TexMat(A_ + "sleeve"); shock = new Material(Art.Flash) { mainTexture = wet.mainTexture }; r = Art.Mesh(k.rig.root, m, wet, order, "sleeve");
            }
            public void Hide() => r.enabled = false; public void Kill() { if (r) Kit.Kill(r.gameObject); Object.Destroy(m); Object.Destroy(shock); }
            public void Hang(Vector3[] arm, float len, int order)
            {
                r.enabled = true; r.sortingOrder = order; r.sharedMaterial = k.flashT > 0 ? shock : wet; float X = arm[arm.Length - 1].x; lag = Mathf.Lerp(lag, Mathf.Clamp((X - px) * 9, -2.4f, 2.4f), .12f); px = X; float t0 = k.anim;
                for (int x = 0, i = 0; x <= NX; x++) { float a = Mathf.Lerp(.06f, .86f, x / (float)NX) * (arm.Length - 1); int n = Mathf.Min((int)a, arm.Length - 2); var p = Vector3.Lerp(arm[n], arm[n + 1], a - n); var tn = (arm[n + 1] - arm[n]).normalized; float up = tn.y * tn.y; for (int j = 0; j <= NY; j++) { float d = j / (float)NY, L = 3.1f * len; var q = new Vector3(p.x + d * (.3f + up * 1.9f * len - lag * d) + Sin(t0 * 1.9f - d * 2.4f + x * .35f) * .16f * d, p.y + .05f - d * L * (1 - up * .45f), 0); if (q.y < .5f) { float u = q.y / .2f, soft = u > 10 ? q.y : .2f * Mathf.Log(1 + Mathf.Exp(u)); q.x += (soft - q.y) * .4f; q.y = soft + .02f; } i = j * (NX + 1) + x; v[i] = q; } }
                m.vertices = v; m.RecalculateBounds();
            }
        }
        readonly Sleeve[] sleeves = new Sleeve[2]; readonly Vector3[] loc = new Vector3[14], pts = new Vector3[14];
        void Arm(int i, float a)
        {   // shoulder, a loose elbow, and a hand of pen nibs
            var l = arms[i]; var hd = hands[i]; float sd = i == 0 ? -1 : 1, thin = Mathf.Clamp01((1 - sMelt) * 2.4f); l.enabled = hd.enabled = thin > .05f; if (!l.enabled) { sleeves[i].Hide(); return; } if (i == 0) { bool behind = sLean > .45f; l.sortingOrder = behind ? 1 : 30; hd.sortingOrder = behind ? 1 : 31; } Vector2 S = Map(sd < 0 ? -1.35f : 1.55f, 6.78f), up = Map(sd * 1.9f, 8.8f) + new Vector2(sd * .6f - .4f, .9f), H = (sd < 0 ? new Vector2(-2.9f, 3.7f) : new Vector2(3.1f, 2.5f)) + new Vector2(Sin(anim * 1.1f + i * 2) * .15f, Sin(anim * 1.6f + i * 2) * .22f), E = new Vector2(sd * 3.5f, 7.1f); H.y = Lerp(H.y, .45f, sMelt); E.y = Lerp(E.y, .9f, sMelt);
            if (a >= 0) { H = Vector2.Lerp(H, up, a); E = Vector2.Lerp(E, new Vector2(up.x + sd * 2.1f, (S.y + up.y) / 2 - .6f), a); } else { H = Vector2.Lerp(H, new Vector2(-5.5f - i * .3f - Max(0, sLean - .35f) * 4, .75f + i * .9f), -a); E = Vector2.Lerp(E, new Vector2(-3.6f, Max(S.y, 2.2f) + 1.2f), -a); }
            float ang; if (i == 0 && lash != null)
            {   // drawn back, then flung straight out as far as the chalk goes
                float py = (GY - lash.y) / 32, gap = Abs(lash.x0 - cx) / 32, L = lash.reach / 32; Vector2 back = new Vector2(1.2f - lash.coil * .8f, py + .7f), far = new Vector2(-gap - L * lash.k + 1.65f, py); H = lash.k > 0 ? new Vector2(Min(-1, far.x), py) : Vector2.Lerp(H, new Vector2(-2.4f + back.x, py + .25f), Ease(0, .7f, lash.coil)); E = lash.k > 0 ? new Vector2(Lerp(S.x, H.x, .35f), py + (1 - lash.k) * 1.6f + .25f) : new Vector2(S.x - 1.9f, Lerp(S.y, py, .5f) + 1.4f); ang = lash.k > 0 ? 0 : -14 * lash.coil;
            }
            else { var d = (H - E).normalized; ang = Atan2(d.y, d.x) * Mathf.Rad2Deg - 180; }
            bool flung = i == 0 && lash != null && lash.k > 0;   // down to the lane first, then straight along it: the arm is where the chalk was
            for (int k = 0; k < pts.Length; k++) { float t = k / (pts.Length - 1f); Vector2 c = Vector2.Lerp(Vector2.Lerp(S, E, t), Vector2.Lerp(E, H, t), t); if (flung) { float gx = -Abs(lash.x0 - cx) / 32 - .2f; var j = new Vector2(Max(gx, H.x), H.y); if (t < .5f) { float u = t * 2; var m = new Vector2(S.x - .3f, Lerp(S.y, H.y, .75f)); c = Vector2.Lerp(Vector2.Lerp(S, m, u), Vector2.Lerp(m, j, u), u); } else c = Vector2.Lerp(j, H, t * 2 - 1); } c.y += Sin(anim * 5 - k * .7f) * .07f * t * (1 - t) * 4; loc[k] = c; pts[k] = rig.root.TransformPoint(c); } l.SetPositions(pts); l.widthMultiplier = 1.375f * thin * (lash != null && i == 0 ? .88f : 1); hd.transform.localPosition = H; hd.transform.localRotation = Rot(ang); hd.transform.localScale = Vector3.one * (.6f + .4f * thin); sleeves[i].Hang(loc, thin * (flung ? .5f : 1), l.sortingOrder - 1);
        }
        void DrawShade(float dt)
        {
            bool dor = under && mode is "dormant" or "intro"; blot.enabled = under && dor && !Met; shade.enabled = blot.enabled && shadeUp > .02f; float wob = Sin(anim * 1.7f); if (blot.enabled) { blot.transform.position = U.W(shadeX, GY - 1); blot.transform.localScale = new Vector3(.16f + .012f * wob + .1f * shadeUp, .34f + .3f * shadeUp, 1); blot.color = Color.white.A(.85f); }
            if (shade.enabled) { shade.transform.position = U.W(shadeX, GY - 2); shade.transform.localScale = new Vector3(.8f + .75f * shadeUp + .02f * wob, 1.8f * shadeUp * (1 + .03f * wob), 1); }
            for (int i = 0; i < watch.Count; i++)
            {
                var q = watch[i]; bool two = shade.enabled && i < eyesUp && i < 2; if (two) { q.at = new Vector2(shadeX - 34 + i * 46, GY - 88 * shadeUp); q.size = i == 0 ? 1 : 1.2f; } bool want = two || mode == "fight" && (staring ? Sin(anim * .45f + q.seed * 7) < .75f && Sin(anim * 1.3f + q.seed * 3) < .96f : q.open); q.lid = Mathf.MoveTowards(q.lid, want ? 1 : 0, dt * (staring ? 5 : 14)); q.r.enabled = q.lid > .04f; if (!q.r.enabled) continue;
                var look = new Vector2(bead.cx - q.at.x, bead.cy - q.at.y).normalized * 3; q.r.transform.position = U.W(q.at.x + look.x, q.at.y + look.y); q.r.transform.localScale = new Vector3(1, q.lid, 1) * q.size; q.r.sortingOrder = two ? Art.Actor : Art.Actor - 6; q.r.color = Color.white.A(staring ? .55f : 1);
            }
        }
        void Puddles(float dt)
        {
            ripple.enabled = under && mode == "fight"; if (under) { ripple.transform.position = U.W(underX, GY - 4 + (bub > 0 ? Sin(anim * 50) * 2 * bub : 0)); ripple.transform.localScale = 1.3f * new Vector3((bead.cx < underX ? 1 : -1) * (1 - bub * .12f + Sin(anim * 9) * .04f), 1 + bub * .9f + Sin(anim * 13) * .08f, 1); }
            crestT -= dt; crest.enabled = crestT > 0; if (crest.enabled) { float k = 1 - crestT / .5f; crest.transform.position = U.W(crestX, GY + 2); crest.transform.localScale = new Vector3(.82f + k * .22f, 1.75f * Mathf.Sin(Mathf.Clamp01(k * 1.15f + .12f) * PI) + .02f, 1); }
            foreach (var l in limbs)
            {
                float k = Mathf.Clamp01(l.t / l.tele), r = l.t - l.tele, up = r < 0 ? 0 : Mathf.Clamp01(r / .09f) * (1 - Ease(.45f, .8f, r)); l.pool.transform.localScale = new Vector3(.12f + .17f * Ease(0, 1, k) + (r < 0 ? Sin(l.t * 40) * .012f * k : 0), .3f + .3f * k, 1) * (r > .45f ? 1 - Ease(.45f, .8f, r) : 1); l.l.enabled = l.tip.enabled = up > .02f; if (!l.l.enabled) continue; float hgt = (l.h - 40) * up; Vector2 P(float u) => new Vector2(l.x + Sin(u * 4.4f + l.seed + l.t * 7) * 11 * u * l.dir, GY - hgt * u); for (int i = 0; i < pts.Length; i++) { var q = P(i / (pts.Length - 1f)); pts[i] = U.W(q.x, q.y); } l.l.SetPositions(pts); l.l.widthMultiplier = 1.5f; var a = P(.93f); var b_ = P(1); l.tip.transform.position = U.W(b_.x, b_.y); l.tip.transform.localRotation = Rot(-Atan2(b_.x - a.x, a.y - b_.y) * Mathf.Rad2Deg); l.tip.transform.localScale = Vector3.one * (.6f + .4f * up);
            }
            foreach (var d in drips) { float k = Mathf.Clamp01(d.t / d.dur); d.r.transform.localScale = new Vector3(.5f + .3f * k, .25f + .75f * k * k + Sin(anim * 30) * .04f * k, 1); }
            spout.enabled = spoutT > 0; if (spout.enabled) { float k = 1 - spoutT / .45f, a = GY - BodyH - 60, y1 = Lerp(a, top, Mathf.Clamp01(k * 4)), y0 = Lerp(a, top, Ease(.5f, 1, k)); for (int i = 0; i < pts.Length; i++) { float u = i / (pts.Length - 1f); pts[i] = U.W(cx + Sin(u * 9 - anim * 26) * 7, Lerp(y0, y1, u)); } spout.SetPositions(pts); spout.widthMultiplier = 1.5f; }
            float fh = Max(floodH, seep * 7); sea.enabled = veil.enabled = fh > .5f; if (sea.enabled) for (int i = 0; i < 2; i++) { var s = i == 0 ? sea : veil; s.size = new Vector2(arena.w / 32 + 8, 260 / 128f); s.transform.position = U.W(arena.x + arena.w / 2 + Sin(anim * (i == 0 ? .9f : -1.2f)) * 40, GY - fh + Sin(anim * 2.2f + i * 2) * 2.5f - (i == 0 ? 7 : 0)); s.transform.localScale = new Vector3(1, Clamp((fh / 32 + .12f) / 1.56f, .06f, 1), 1); s.color = i == 0 ? Color.white : Color.white.A(.86f); }
        }
    }
}
