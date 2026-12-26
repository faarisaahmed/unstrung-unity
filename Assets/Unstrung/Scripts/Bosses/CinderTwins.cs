using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Ash and Ember: two halves of one fire, and of one pair of shears. Each twin runs its own script; the boss script conducts them.
    /// At first there is only Ember. The shadow she throws on the wall is not hers.
    /// Ash cuts from close and low, Ember burns from far and high, and what opens one of them is always the end of something they did together.
    [BossId("cindertwins")]
    public class CinderTwins : Boss
    {
        static readonly Color Hot = Palette.Css("#ffb347"), Pale = Palette.Css("#fff1c8"), Grey = Palette.Css("#a8a2b0"), Orange = Palette.Css("#ff9648"), Safe = Palette.Css("#beebff"); const float S = .95f, WheelR = 60; const string Art_ = "boss/cindertwins.";

        // Ash: lean, drop, front foot, back foot, front lift, back lift, fist forward, fist up (from the shoulder), blade (0 ahead, 90 up, 180 behind), cape, nod, free arm
        static readonly Dictionary<string, float[]> AshPose = new Dictionary<string, float[]> {
            { "idle", new[] { 5, .16f, .42f, -.5f, 0, 0, -.35f, -1.15f, 204, 0, 0, 14 } }, { "crouch", new[] { 24, .8f, .95f, -.85f, 0, 0, -.75f, -.7f, 178, 16, -10, 60 } }, { "dash", new[] { 78, 1.2f, 1.25f, -1.3f, .1f, .12f, -.7f, -.35f, 182, 42, -46, -70 } }, { "windup", new[] { -12, .34f, .6f, -.62f, 0, 0, -.45f, .95f, 142, -6, 4, 62 } },
            { "slash1", new[] { 34, 1.05f, 1.15f, -.95f, 0, 0, 1.2f, -1.25f, 1, 30, -14, -60 } }, { "slash2", new[] { -10, .05f, .5f, -.45f, 0, .1f, .75f, .95f, 82, 20, -10, -40 } }, { "thrust", new[] { 40, .95f, 1.35f, -1.35f, 0, 0, 1.45f, -.62f, 0, 40, -24, -80 } }, { "aim", new[] { 18, .55f, .4f, -.35f, .95f, .6f, .12f, .7f, -80, 26, 14, 70 } },
            { "dive", new[] { 26, .35f, .1f, -.7f, .9f, 1.1f, .2f, .2f, -80, 60, 6, -120 } }, { "stuck", new[] { 34, .95f, .7f, -.9f, 0, 0, .95f, .75f, -84, 4, 18, 78 } }, { "skid", new[] { -20, .72f, 1.2f, -.35f, 0, 0, -.4f, -.95f, 198, -14, 8, 78 } }, { "tumble", new[] { 46, .45f, .35f, -.1f, 1.1f, .95f, -.3f, -.9f, 200, 30, 20, 60 } },
            { "throw", new[] { -14, .4f, .7f, -.7f, 0, 0, -.4f, -1.1f, 202, 0, 0, 172 } }, { "thrown", new[] { 24, .5f, .95f, -.7f, 0, 0, -.5f, -1f, 196, 20, -8, 84 } }, { "fall", new[] { 34, 1.02f, .75f, -.8f, 0, 0, .85f, .5f, -84, 0, 34, 20 } }, { "catch", new[] { 26, .8f, .8f, -.7f, 0, 0, -.5f, -1, 196, 8, -4, 88 } }, { "sleep", new float[] { 14, 1.02f, .8f, -.6f, 0, 0, .8f, .62f, -88, -4, 30, 40 } } };
        // Ember: lean, sink, front sleeve, back sleeve (0 hanging, 90 out, 180 up), nod, sun, eyes open, lift
        static readonly Dictionary<string, float[]> EmberPose = new Dictionary<string, float[]> {
            { "idle", new float[] { 2, 0, 34, 34, 0, 0, 0, .05f } }, { "cast", new float[] { 9, 0, 98, 26, -2, 0, 1, .1f } }, { "raise", new float[] { -5, 0, 148, 148, -9, 0, 1, .2f } }, { "catch", new float[] { 14, .16f, 78, -52, 8, 0, 1, 0 } }, { "tired", new float[] { 20, .24f, 14, 10, 24, 0, 0, 0 } }, { "tumble", new float[] { 8, .1f, 60, 60, 10, 0, 0, 0 } },
            { "cling", new float[] { 3, 0, 58, 104, 0, 0, 1, 0 } }, { "fall", new float[] { 26, .3f, 9, 8, 28, 0, 0, 0 } }, { "sun", new float[] { 0, 0, 122, 122, -4, 1, 1, 0 } }, { "sleep", new float[] { 12, .2f, 24, 22, 22, 0, 0, 0 } } };

        class Twin
        {
            public bool ash; public float x, y, w, h, vy, px, py, rot, prot, flash, tele, hover, hoverC, wait, open, turn = 1, sq, vsq, bladeTo = float.NaN, shade, shadeTo, size = 1, sizeTo = 1, outK; public float seen = -1; public bool Ghost => shade > .4f || shadeTo > .4f; public int facing = -1; public bool air, hidden, trailOn; public string pose = "idle"; public float[] pz; public readonly Stack<IEnumerator> co = new Stack<IEnumerator>();
            public Transform node, flip; public Rig rig; public readonly Dictionary<string, Transform> part = new Dictionary<string, Transform>(); public UnityEngine.Rendering.Universal.Light2D lamp; public LineRenderer wake; public readonly List<Vector3> path = new List<Vector3>();
            public float cx { get => x + w / 2; set => x = value - w / 2; } public float cy { get => y + h / 2; set => y = value - h / 2; }
            public Box Body => ash && pose == "dash" ? new Box(x - 4, y + h - 46, w + 8, 46) : new Box(x + 6, y + 12, w - 12, h - 12);
            public void Go(IEnumerator s) { co.Clear(); if (s != null) co.Push(s); wait = 0; } public void Say(string p, float t = 0) { pose = p; if (t > 0) tele = t; }
        }
        class Wheel { public float x, y, vx, ang, px, py, pang; } class Mark_ { public float x, t; } class Decal { public SpriteRenderer r; public float t, max; public Action<Decal, float> tick; }
        readonly Twin ash, ember; readonly Twin[] twins = { }; Wheel wheel; readonly List<Mark_> marks = new List<Mark_>(); readonly List<Decal> decals = new List<Decal>(); readonly SpriteRenderer disc, fringe; readonly LineRenderer lane; readonly Material laneMat, wakeMat; float laneT, laneMax, dim = 1; readonly SpriteRenderer[] held = { };

        public CinderTwins(Game g, Marker m) : base(g, m, new BossCfg { id = "cindertwins", music = "boss_cindertwins", w = 60, h = 60, glints = 220, staged = true, meet = 7, introTime = 1.8f, phases = new[] { .68f, .4f, .2f }, noPhysics = true, warn = Css("#ffc482") })
        {
            if (dead) return; faceTurns = false; float mid = cx; trigger = new Box(mid - 420, arena.y, 840, arena.h); Material Strip_(string a) { var q = new Material(Art.Unlit) { mainTexture = Art.Tex(Art_ + a) }; q.mainTexture.wrapMode = TextureWrapMode.Repeat; return q; } laneMat = Strip_("lane"); wakeMat = Strip_("wake");
            Twin Make(bool a, float X)
            {
                var t = new Twin { ash = a, w = a ? 50 : 62, h = a ? 138 : 148, facing = a ? -1 : 1, pose = "sleep", turn = a ? 1 : -1 }; t.x = t.px = X - t.w / 2; t.y = t.py = groundY - t.h; t.pz = (float[])(a ? AshPose : EmberPose)["sleep"].Clone(); t.node = Kit.Node(a ? "ash" : "ember", tr); t.flip = Kit.Node("flip", t.node); t.rig = new Rig(t.flip, Art_ + (a ? "ash" : "ember"), Art.Actor + (a ? 3 : 1), S);
                foreach (var r in t.rig.root.GetComponentsInChildren<SpriteRenderer>()) t.part[r.name.Substring(Art_.Length + (a ? 4 : 6))] = r.transform; t.lamp = Art.Lamp(t.node, Css(a ? "#ff9a4a" : "#ffb45a"), a ? .4f : .9f, a ? 5 : 8, new Vector2(0, 3)); t.wake = Art.Thread(g.actors, 1, Art.Actor); t.wake.sharedMaterial = wakeMat; t.wake.textureScale = new Vector2(.31f, 1); t.wake.widthMultiplier = 1.7f; t.wake.widthCurve = new AnimationCurve(new Keyframe(0, .9f), new Keyframe(1, .15f)); t.wake.endColor = Color.white.A(0); t.wake.positionCount = 0; return t;
            }
            ash = Make(true, mid + 34); ember = Make(false, mid); ember.facing = ash.facing = -1; ember.turn = ash.turn = 1; ash.shade = ash.shadeTo = 1; ash.size = ash.sizeTo = 1.75f; Furnace();  twins = new[] { ash, ember }; disc = Art.Put(g.actors, Art_ + "wheel", Art.Actor + 5); fringe = Art.Put(g.actors, Art_ + "fringe.flame", Art.Actor + 4, default, 1, 0, false); disc.enabled = fringe.enabled = false;
            lane = Art.Thread(g.actors, 1, Art.Actor + 9); lane.sharedMaterial = laneMat; lane.textureScale = new Vector2(.2f, 1); lane.positionCount = 2; lane.numCapVertices = 0; lane.enabled = false;
            held = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) { held[i] = Art.Put(ash.part["arm2"], Art_ + "match", 40, new Vector2(0, -1.35f), .8f, -90 + (i - 1) * 24, false); held[i].enabled = false; }
        }
        public override void Gone() { foreach (var o in stage) if (o) Kit.Kill(o); stage.Clear(); flakes.Clear(); g.cam.focus = null;  foreach (var t in twins) if (t.wake) Kit.Kill(t.wake.gameObject); foreach (var q in new Component[] { disc, fringe, lane }) if (q) Kit.Kill(q.gameObject); foreach (var d in decals) if (d.r) Kit.Kill(d.r.gameObject); decals.Clear(); }

        // ================================================================= two bodies
        float F => speedMul / 60; float GY => groundY; float Lo => arena.x + mar; float Hi => arena.x + arena.w - mar; float Mid => arena.x + arena.w / 2; float Rec(float t) => t * (phase >= 3 ? .8f : phase == 2 ? .88f : 1); void Face(Twin t) => t.facing = bead.cx < t.cx ? -1 : 1;
        public override IEnumerable<Box> HurtBoxes() { if (wheel != null) { yield return WheelBox; yield break; } foreach (var t in twins) if (Here(t)) { yield return t.Body; yield return On(t, "mask", 50, 54); yield return On(t, t.ash ? "torso" : "collar", 58, 50); } }
        static Box On(Twin t, string n, float W, float H) { var p = Sim(t.part[n].position); return new Box(p.x - W / 2, p.y - H / 2 - (n == "torso" ? 14 : 0), W, H); }
        public override IEnumerable<Box> HitBoxes() { if (wheel != null) yield return WheelBox; foreach (var q in hits) yield return q; }
        Box WheelBox => new Box(wheel.x - WheelR * .85f, wheel.y - WheelR * .85f, WheelR * 1.7f, WheelR * 1.7f); protected override Box BodyBox() => b;
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || mode != "fight") return; Twin best = null; float bd = 1e9f; foreach (var t in twins) if (Here(t)) { float d = Hypot(t.cx - bead.cx, t.cy - bead.cy); if (d < bd) { bd = d; best = t; } }
            if (src == "pound" && wheel == null && bd > 110) return; if (best != null) { best.flash = .1f; best.vsq += 2.6f; if (best.open > .5f) dmg *= 1.4f; } dmg *= widow ? 1.85f : 1.25f; base.Hurt(dmg, dir, src);
        }
        void StepTwin(Twin t, float dt)
        {
            if (t.wait > 0) { t.wait -= dt; return; }
            for (int guard = 0; guard < 40 && t.co.Count > 0; guard++) { var top = t.co.Peek(); if (!top.MoveNext()) { if (t.co.Count > 0 && t.co.Peek() == top) t.co.Pop(); continue; } switch (top.Current) { case IEnumerator sub: t.co.Push(sub); continue; case float f: t.wait += f / speedMul; return; case int n: t.wait += n / speedMul; return; default: return; } }
        }
        void Body(Twin t, float dt)
        {
            t.flash -= dt; if (t.tele > 0) t.tele -= dt; t.shade = U.Approach(t.shade, t.shadeTo, dt * 5); t.size += (t.sizeTo - t.size) * U.Damp(9, dt); t.hoverC += (t.hover - t.hoverC) * Min(1, dt * 6); var to = (t.ash ? AshPose : EmberPose).TryGetValue(t.pose, out var q) ? q : t.pz; float k = Min(1, dt * (t.pose is "slash1" or "slash2" or "thrust" or "thrown" or "stuck" ? 28 : t.pose is "dash" or "dive" ? 18 : 11));
            for (int i = 0; i < to.Length; i++) { float v = t.ash && i == 8 && !float.IsNaN(t.bladeTo) ? t.bladeTo : to[i]; t.pz[i] += (v - t.pz[i]) * k; } t.vsq += (-t.sq * 300 - t.vsq * 17) * dt; t.sq += t.vsq * dt;
            if (!t.air) { t.vy = Min(t.vy + 2400 * dt, 1400); t.y += t.vy * dt; float floor = GY - t.h - t.hoverC; if (t.y >= floor) { if (t.vy > 300) t.vsq += 4; t.y = floor; t.vy = 0; } }
            t.x = Clamp(t.x, Lo, Hi - t.w); if (t.y < arena.y && !t.hidden) t.y = arena.y; if (t.trailOn && !t.hidden) { t.path.Insert(0, U.W(t.cx, t.pose == "dash" ? t.y + t.h - 34 : t.cy)); if (t.path.Count > 13) t.path.RemoveAt(13); } else if (t.path.Count > 0) t.path.RemoveAt(t.path.Count - 1);
        }
        public override void Step(float dt)
        {
            foreach (var t in twins) { t.px = t.x; t.py = t.y; t.prot = t.rot; } if (wheel != null) { wheel.px = wheel.x; wheel.py = wheel.y; wheel.pang = wheel.ang; } base.Step(dt); if (stage.Count > 0) Works(dt); if (dead) return; if (mode != "fight") foreach (var t in twins) Body(t, dt);
            if (mode == "dying") { dim = Max(0, dim - dt * .5f); float m = (ash.cx + ember.cx) / 2, near = Abs(ash.cx - ember.cx); if (widow) { ash.cx += (ember.cx + Sign(ash.cx - ember.cx + .01f) * 66 - ash.cx) * Min(1, dt * 2.6f); ash.facing = Sign(ember.cx - ash.cx); } else if (near < 260) foreach (var t in twins) t.cx += (m + (t == ash ? -1 : 1) * ash.facing * 64 - t.cx) * Min(1, dt * 5); foreach (var t in twins) { t.pose = "fall"; t.shadeTo = 0; t.sizeTo = 1; if (Rnd() < .5f * dim) { fx.Spark(t.cx + Rand(-24, 24), t.cy, 1, Hot, 160, -1.57f, 1.4f, .14f, .7f); fx.Fluff(t.cx, t.cy, 1, Grey, 120); } } }
            if (wheel != null) { x = wheel.x - w / 2; y = wheel.y - h / 2; } else if (widow) { x = ash.cx - w / 2; y = Min(GY - h, ash.cy - h / 2); } else if (ash.Ghost && mode != "fight") { x = ember.cx - w / 2; y = GY - h; } else { x = (ash.cx + ember.cx) / 2 - w / 2; y = Min(GY - h, (ash.cy + ember.cy) / 2 - h / 2); } laneT -= dt; for (int i = decals.Count - 1; i >= 0; i--) { var d = decals[i]; d.t += dt; if (d.t >= d.max || !d.r) { if (d.r) Kit.Kill(d.r.gameObject); decals.RemoveAt(i); } else d.tick(d, d.t / d.max); }
        }
        // ================================================================= the furnace: its two mouths, the slag they let in, the ash that falls when nobody feeds it
        readonly List<GameObject> stage = new List<GameObject>(); readonly List<(SpriteRenderer body, SpriteRenderer fire, SpriteRenderer lid, UnityEngine.Rendering.Universal.Light2D lamp, float x)> mouths = new List<(SpriteRenderer, SpriteRenderer, SpriteRenderer, UnityEngine.Rendering.Universal.Light2D, float)>(); readonly List<SpriteRenderer> flakes = new List<SpriteRenderer>(); SpriteRenderer band, hoop, hoopBand; UnityEngine.Rendering.Universal.Light2D hoopLamp;
        float mar, marTo, openK, openTo, coldK, coldTo, ashfall, ashTo, hoopA; bool widow; int slag; Vector2? hoopAt; bool Here(Twin t) => !t.hidden && !t.Ghost && !(widow && t == ember);
        void Furnace()
        {
            SpriteRenderer P(string n, int order, bool lit = true) { var r = Art.Put(g.actors, Art_ + n, order, default, 1, 0, lit); stage.Add(r.gameObject); return r; }
            foreach (float X in new[] { arena.x + 84, arena.x + arena.w - 84 }) { var l = Art.Lamp(g.actors, Css("#ff8a3a"), 0, 9); stage.Add(l.gameObject); var m = (P("mouth", Art.Back + 10), P("maw.flame", Art.Back + 11, false), P("lid", Art.Back + 12), l, X); m.Item1.transform.position = m.Item2.transform.position = m.Item3.transform.position = U.W(X, GY + 4); l.transform.position = U.W(X, GY - 60); mouths.Add(m); }
            hoop = P("hoop.flame", Art.Actor + 6, false); hoopBand = P("band", Art.Actor + 7); hoop.enabled = hoopBand.enabled = false; hoopLamp = Art.Lamp(g.actors, Css("#ffb45a"), 0, 10); stage.Add(hoopLamp.gameObject); for (int i = 0; i < 44; i++) { var f = P("flake", i % 3 == 0 ? Art.Actor + 8 : Art.Back + 14); f.enabled = false; flakes.Add(f); }
        }
        void Works(float dt)
        {
            if (Art_ == null || mouths.Count == 0) return; mar = U.Approach(mar, marTo, 300 * dt); openK = U.Approach(openK, openTo, dt * 2.2f); coldK = U.Approach(coldK, coldTo, dt * .8f); ashfall = U.Approach(ashfall, ashTo, dt * .5f); foreach (var t in twins) if (t == ember && widow) t.outK = U.Approach(t.outK, 1, dt * .9f);
            foreach (var (body, fire, lid, lamp, X) in mouths) { float hot = openK * (1 - coldK), drop = openK * openK; fire.transform.localScale = new Vector3(Mathf.FloorToInt(age * 9 + X) % 2 == 0 ? 1 : -1, Max(.02f, hot * (.92f + .08f * Sin(age * 13 + X))), 1); fire.enabled = hot > .03f; lid.transform.position = U.W(X, GY + 4 + (coldK > .5f ? 0 : drop * 150)); lid.transform.rotation = Quaternion.Euler(0, 0, drop * (X < Mid ? 7 : -7)); lid.enabled = drop < .98f; lid.color = Color.white.A(Mathf.Clamp01(4 - drop * 4)); body.color = Color.Lerp(Color.white, new Color(.5f, .52f, .62f), coldK); lamp.intensity = hot * (1.3f + .12f * Sin(age * 11 + X)); if (hot > .5f && Rnd() < .2f) fx.Spark(X + Rand(-50, 50), GY - 20, 1, Hot, 200, -1.57f, .8f, .12f, .8f); }
            Laters(dt); Burn(dt); if (slag > 0 && coldK < .5f && Rnd() < .25f) { bool l = Rnd() < .5f; float W = slag * 32; fx.Spark(l ? arena.x + Rand(6, W - 6) : arena.x + arena.w - Rand(6, W - 6), GY + 6, 1, Hot, 220, -1.57f, .5f, .13f, .6f); }
            var cam = g.cam.cam.transform.position; for (int i = 0; i < flakes.Count; i++) { var f = flakes[i]; bool on = i < ashfall * flakes.Count; if (f.enabled != on) f.enabled = on; if (!on) continue; float k = .6f + i % 4 * .16f, lx = Mathf.Repeat(i * 7.31f + Sin(age * .7f + i) * .8f - cam.x * .3f, 40) - 20, ly = Mathf.Repeat(i * 3.77f - age * (1 + k), 24) - 12; f.transform.position = new Vector3(cam.x + lx, cam.y + ly, 0); f.transform.rotation = Quaternion.Euler(0, 0, age * 40 * k + i * 50); f.transform.localScale = Vector3.one * (.4f + .5f * k); f.color = Color.white.A(.75f); }
            bool hp_ = hoopAt.HasValue; if (hoop.enabled != hp_) hoop.enabled = hoopBand.enabled = hp_; if (hp_) { var p = U.W(hoopAt.Value.x, hoopAt.Value.y); hoop.transform.position = hoopBand.transform.position = hoopLamp.transform.position = p; hoop.transform.rotation = Quaternion.Euler(0, 0, hoopA * .8f); hoopBand.transform.rotation = Quaternion.Euler(0, 0, hoopA); hoop.transform.localScale = Vector3.one * (.74f + .03f * Sin(age * 25)); hoopBand.transform.localScale = Vector3.one * .82f; } hoopLamp.intensity = hp_ ? 1.5f : 0;
        }
        /// The slag burns by this and not by its cells: whoever touches it is put back on cold floor well inside, pays at most once a second, and nothing at all can touch them for the first second there.
        float cool = 9; bool put;
        void Burn(float dt)
        {
            cool += dt; var q = bead.m.b; int n = Mathf.Max(slag, slagTo); if (mode == "fight") { float a_ = arena.x + n * 32 + 80, z_ = arena.x + arena.w - n * 32 - 80 - q.w; if (bead.safe.x < a_ || bead.safe.x > z_) bead.safe = new Vector2(Clamp(bead.safe.x, a_, z_), GY - q.h); }
            if (g.Busy) { put = true; return; } if (put) { put = false; cool = 0; if (mode == "fight") bead.invuln = Max(bead.invuln, 1.1f); } if (bead.invuln > invulnWas + .4f) cool = 0; invulnWas = bead.invuln;
            if (slag == 0 || mode != "fight" || bead.dead || bead.m.can.shell || q.y + q.h < GY - 14) return; float l = arena.x + slag * 32, r = arena.x + arena.w - slag * 32; if (q.x + 5 >= l && q.x + q.w - 5 <= r) return; if (cool < 1.05f) g.PinReset(); else bead.Hurt(1, bead.cx, true);
        }
        float invulnWas; int slagTo;
        /// The light each part of the fight is played in.
        void Light(float sec = 1) { if (widow) Mood("#7d92d8", .56f, sec, .08f); else if (phase >= 3) Mood("#ff8a6a", .84f, sec, .05f); else if (phase == 2) Mood("#ffb68a", .95f, sec, .05f); else Mood("#ffffff", 1, sec); }
        /// The lids drop and slag runs in at both ends, n cells wide: what is left between is where they fight.
        IEnumerator Slag(int n)
        {
            slagTo = n; float W = n * 32; Warn(arena.x, GY - 30, W, 34, 1.3f); Warn(arena.x + arena.w - W, GY - 30, W, 34, 1.3f); Sfx("warn"); marTo = W + 10; yield return .5f; openTo = 1; Sfx("slam"); Sfx("gateOpen"); Shake(7, .4f); foreach (var m in mouths) fx.Spark(m.x, GY - 60, 26, Hot, 460, -1.57f, 2.4f, .18f, .7f); yield return .8f;
            int a = Tile(arena.x + 1), b_ = Tile(arena.x + arena.w - 1), from = slag; slag = n; for (int i = from; i < n; i++) { if (room.At(a + i, FloorTy) == '#') { Carve(a + i, FloorTy, 1, 1, '!'); Pool(a + i); } if (room.At(b_ - i, FloorTy) == '#') { Carve(b_ - i, FloorTy, 1, 1, '!'); Pool(b_ - i); } if (i % 2 > 0) yield return .06f; } Sfx("burst", 1.1f, .7f); Shake(4, .3f);
        }
        readonly List<SpriteRenderer> pools = new List<SpriteRenderer>(); void Pool(int tx_) { var r = Art.Put(g.actors, Art_ + "slag" + (1 + tx_ % 2) + ".flame", Art.FrontGrass + 1, U.W(tx_ * 32 + 16, GY + 2), 1, 0, false); stage.Add(r.gameObject); pools.Add(r); }
        void Cool() { foreach (var r in pools) if (r) Kit.Kill(r.gameObject); pools.Clear(); if (slag == 0) return; int a = Tile(arena.x + 1), b_ = Tile(arena.x + arena.w - 1); for (int i = 0; i < slag; i++) { if (room.At(a + i, FloorTy) == '!') Carve(a + i, FloorTy, 1, 1, '#'); if (room.At(b_ - i, FloorTy) == '!') Carve(b_ - i, FloorTy, 1, 1, '#'); } fx.Fluff(arena.x + slag * 16, GY, 14, Grey, 200); fx.Fluff(arena.x + arena.w - slag * 16, GY, 14, Grey, 200); slag = slagTo = 0; marTo = 0; }

        // ================================================================= the entrance
        bool lit_; protected override void Idle(float dt)
        {   // one candle in a dark hall. Look at what her shadow is looking at
            if (!lit_) { lit_ = true; dim = .5f; Mood("#ffb070", .5f, .3f); } ember.pose = "sleep"; ash.pose = "idle"; ash.size = ash.sizeTo = 1.75f; ash.cx = ember.cx + 30; int f = bead.cx < ash.cx ? -1 : 1; ember.facing = -1; if (Met || Abs(bead.cx - ash.cx) < 620) ash.facing = f; if (Rnd() < .05f) fx.Spark(ember.cx, GY - 150, 1, Hot, 60, -1.57f, .8f, .1f, 1.1f);
        }
        protected override void OnStart() { dim = .6f; if (!Met) { g.cam.focus = new Vector2((ember.cx + bead.cx) / 2, GY - 150); g.cam.focusZoom = .84f; } }
        float walkX; int walkTo;
        protected override void IntroUpdate(float dt, float t)
        {
            bool At_(float q) => t >= q && t - dt < q; var a = ash; var e = ember; if (Met)
            {   // no games this time: it comes off the wall beside Bead
                if (t <= dt) { walkTo = bead.cx < e.cx ? -1 : 1; a.cx = Clamp(bead.cx - walkTo * 180, Lo + 40, Hi - 40); if (Abs(a.cx - e.cx) < 120) a.cx = Clamp(bead.cx + walkTo * 220, Lo + 40, Hi - 40); Face(a); Face(e); e.pose = "raise"; dim = 1; a.pose = "windup"; a.sizeTo = 1; Light(.5f); Sfx("charge"); } if (At_(.7f)) { a.shadeTo = 0; Sfx("slash"); a.pose = "slash1"; fx.Slash(a.cx + a.facing * 90, GY - 70, a.facing > 0 ? 0 : PI, 175, Hot); Shake(5, .3f); fx.Spark(a.cx, a.cy, 20, Hot, 420); } if (At_(1.3f)) { a.pose = e.pose = "idle"; } return;
            }
            // she wakes and lifts a light. The shadow does not lift anything
            if (At_(.3f)) { e.pose = "idle"; Sfx("tick"); } if (t < 4.6f) dim = U.Approach(dim, .8f, dt * .4f); if (At_(1)) { e.pose = "cast"; e.tele = .5f; Sfx("charge", .7f); fx.Spark(e.cx - 60, GY - 110, 10, Hot, 240); }
            if (At_(1.9f)) { a.pose = "windup"; Sfx("clink", 1.1f, .6f); } if (At_(2.6f)) { a.pose = "idle"; walkX = a.cx; walkTo = bead.cx < e.cx ? -1 : 1; a.facing = walkTo; g.cam.focus = new Vector2(bead.cx + walkTo * 20, GY - 150); }
            if (t is > 2.7f and < 4.1f)
            {   // it leaves her, along the wall, over Bead, to the other side
                float k = (t - 2.7f) / 1.4f, to = Clamp(bead.cx + walkTo * 190, Lo + 60, Hi - 60); k = k * k * (3 - 2 * k); a.cx = Lerp(walkX, to, k); a.sizeTo = Lerp(1.75f, 1.25f, k); a.pose = (int)(t * 5) % 2 == 0 ? "idle" : "windup"; a.pose = "idle"; a.pz[2] = .5f + .55f * Sin(t * 13); a.pz[3] = -.5f + .55f * Sin(t * 13 + PI); a.pz[4] = Max(0, Cos(t * 13)) * .3f; a.pz[5] = Max(0, -Cos(t * 13)) * .3f; if (At_(2.95f) || At_(3.43f) || At_(3.9f)) Sfx("land", .7f, .7f);
            }
            if (At_(4.1f)) { Face(a); a.pose = "idle"; } if (At_(4.5f)) { e.pose = "raise"; dim = .04f; Mood("#3a3040", .05f, .16f); Sfx("rustle", 1.2f, .7f); a.pose = "crouch"; a.sizeTo = 1; }   // she puts herself out
            if (At_(5.35f)) { a.pose = "windup"; a.tele = .3f; Sfx("clink", 1.2f, .8f); }
            if (At_(5.65f))
            {   // and he strikes
                a.shadeTo = 0; a.shade = .3f; a.pose = "slash1"; dim = 1; Light(.18f); Reveal(null, .5f); Sfx("slash", 1.3f); Sfx("burst", 1.3f); Shake(9, .6f); g.cam.Punch(1); g.hud.Flash(Orange.A(.35f), .25f); fx.Slash(a.cx + a.facing * 100, GY - 80, a.facing > 0 ? 0 : PI, 200, Hot); fx.Spark(a.cx + a.facing * 60, a.cy, 30, Hot, 520); fx.Ring(e.cx, e.y, 20, 300, .7f, Hot); fx.Spark(e.cx, e.y, 26, Hot, 460, -1.57f, 2.4f, .18f, .6f); g.cam.focus = new Vector2((a.cx + e.cx) / 2, GY - 170); g.cam.focusZoom = .95f;
            }
            if (At_(6.3f)) { a.pose = "windup"; a.tele = .3f; e.tele = .3f; } if (At_(6.8f)) { a.pose = e.pose = "idle"; g.cam.focus = null; }
        }
        protected override void Think(float dt)
        {
            if (g.cam.focus != null) g.cam.focus = null; if (stunned) { ash.pose = "fall"; ember.pose = "tired"; } foreach (var t in twins) { StepTwin(t, dt); Body(t, dt); } if (!widow && !ember.hidden && ember.pose is "raise" or "cling") ember.x = Clamp(ember.x + Cos(age * 1.7f) * 95 * dt, Lo, Hi - ember.w);
            for (int i = marks.Count - 1; i >= 0; i--) if ((marks[i].t -= dt) <= 0) { Glob(marks[i].x, arena.y + 20, 0, 300, 10, 1400, 2); marks.RemoveAt(i); }
            if (wheel != null) { wheel.ang += wheel.vx / WheelR * dt; if (Rnd() < .8f) fx.Spark(wheel.x + Rand(-WheelR, WheelR), wheel.y + Rand(-WheelR, WheelR), 1, Rnd() < .6f ? Hot : Grey, 160, -1.57f, 1.4f, .16f, .5f); }
            if (ember.pose == "sun" && ember.pz[5] > .5f) hits.Add(new Box(ember.cx - 52, ember.cy - 52, 104, 104)); foreach (var t in twins) if (Here(t) && Rnd() < .25f) fx.Spark(t.cx + Rand(-12, 12), t.y + (t.ash ? 10 : -14), 1, t.ash && Rnd() < .5f ? Grey : Hot, 90, -1.57f, .7f, .09f, .7f);
        }
        void Rest() { hoopAt = null; foreach (var t in twins) { t.Go(null); t.shadeTo = 0; t.sizeTo = 1; if (widow && t == ember) { t.pose = "fall"; continue; } t.hidden = t.air = t.trailOn = false; t.hover = t.rot = t.prot = t.open = t.tele = 0; t.pose = "idle"; t.bladeTo = float.NaN; } laneT = 0; marks.Clear(); later.Clear(); }
        protected override void OnInterrupt() { if (wheel != null) Split(); Rest(); foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; foreach (var d in decals) d.t = Max(d.t, d.max - .1f); }
        protected override void OnRecover() => Rest();
        protected override void OnDeath() { if (wheel != null) Split(); Rest(); ashTo = 1; Mood("#a8aac0", .5f, 2); ash.facing = Sign(ember.cx - ash.cx); if (ash.facing == 0) ash.facing = 1; ember.facing = -ash.facing; }
        protected override void OnFinish() { foreach (var t in twins) t.rig.Scatter(g, t.cx, t.cy, 0); }
        void Split() { float X = Clamp(wheel.x, Lo + 96, Hi - 96); wheel = null; ash.hidden = ember.hidden = false; ash.cx = X - 58; ember.cx = X + 58; foreach (var t in twins) { t.x = Clamp(t.x, Lo, Hi - t.w); t.y = GY - t.h; t.px = t.x; t.py = t.y; t.vsq += 5; } }

        // ================================================================= what they throw
        Shot Own(Shot s, float k) { foreach (var q in s.tr.GetComponentsInChildren<SpriteRenderer>()) if (q.name == s.o.art) q.color = Color.white; s.tr.localScale = Vector3.one * k; return s; }
        Shot Glob(float X, float Y, float VX, float VY, float r, float grav = 0, float life = 4) => Own(Fire(X, Y, VX, VY, new Opt { art = Art_ + "glob", color = "#ff8a30", r = r, gravity = grav, life = life, noScale = grav > 0, onDie = p => { if (grav > 0) { fx.Spark(p.cx, p.cy, 10, Hot, 300, -1.57f, 2.2f, .15f, .4f); fx.Dust(p.cx, p.cy, 3, look.dust, 100); } } }), 1.45f);
        void Lob(Vector2 from, float X, float T, float grav) { var v = ArcVel(from.x, from.y, X, GY - 12, T, grav); Glob(from.x, from.y, v.x, v.y, 11, grav, 3); }
        void Mark(string art, int order, float X, float Y, float life, bool lit, Action<Decal, float> tick) { var d = new Decal { r = Art.Put(g.actors, Art_ + art, order, U.W(X, Y), 1, 0, lit), max = life, tick = tick }; decals.Add(d); tick(d, 0); }
        void Pillar(float X, float life)
        {
            Zone(X - 22, GY - 230, 44, 230, life); float ph = Rand(0, 9); fx.Spark(X, GY - 8, 6, Hot, 420, -1.57f, 1, .16f, .4f); Mark("pillar.flame", Art.Actor + 7, X, GY + 3, life + .16f, false, (d, k) => { float up = Mathf.Clamp01(d.t / .09f), end = Mathf.Clamp01((d.max - d.t) / .2f), fl = Sin(d.t * 26 + ph); d.r.flipX = Mathf.FloorToInt(d.t * 11 + ph) % 2 == 0; d.r.transform.localScale = new Vector3((.95f + .07f * fl) * (.3f + .7f * end), (.15f + .85f * up) * (1 + .03f * fl) * (.75f + .25f * end), 1); d.r.color = Color.white.A(Mathf.Clamp01(end * 1.6f)); });
        }
        void Ring(Vector2 o, float gap, int n, float speed, float r) { for (int i = 2; i < n - 1; i++) { float a = gap + i * TAU / n; Glob(o.x, o.y, Cos(a) * speed, Sin(a) * speed, r, 0, 5); } Sfx("burst"); fx.Ring(o.x, o.y, 20, 120, .35f, Hot); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = Abs(ash.cx - bead.cx); if (widow) { int q_ = turn % 5; yield return new Attack("stride", Stride, q_ is 0 or 2 ? 1 : 0); yield return new Attack("hoop", Hoop, q_ == 1 ? 1 : 0); yield return new Attack("lone", Lone, q_ == 3 ? 1 : 0); yield return new Attack("pyre", Pyre, q_ == 4 ? 1 : 0); yield break; }
            yield return new Attack("shadow", Shadowplay, 2.4f, () => phase >= 2); yield return new Attack("herd", Herd, 2.6f); yield return new Attack("pincer", Pincer, 2.6f); yield return new Attack("crossfire", Crossfire, 2); yield return new Attack("waltz", Waltz, d < 280 ? 3.2f : .5f);
            yield return new Attack("catapult", Catapult, 2.2f, () => phase >= 2); yield return new Attack("wheel", FireWheel, 1.8f, () => phase >= 2); yield return new Attack("sunrise", Sunrise, 1, () => phase >= 3);
        }
        IEnumerator Join() { while (ash.co.Count > 0 || ember.co.Count > 0) yield return null; }
        IEnumerator Open(Twin t, float s) { t.open = 1; yield return s; t.open = 0; }
        IEnumerator Leap(Twin t, float tx, float height, float T)
        {
            tx = Clamp(tx, Lo + t.w / 2 + 4, Hi - t.w / 2 - 4); t.air = true; t.pose = "tumble"; float x0 = t.cx, y0 = t.y, y1 = GY - t.h, dur = T / speedMul, spin = Sign(tx - x0); if (spin == 0) spin = t.facing;
            for (float s = 0; s < dur; s += 1 / 60f) { float k = s / dur; t.cx = x0 + (tx - x0) * k; t.y = y0 + (y1 - y0) * k - Sin(k * PI) * height; t.rot = k * TAU * spin; yield return null; } t.cx = tx; t.y = y1; t.rot = t.prot = 0; t.air = false; t.vy = 0; t.vsq += 4; t.pose = "idle"; fx.Dust(t.cx, GY, 7, look.dust, 140);
        }
        /// Tumble to a point in the air and stay there.
        IEnumerator Flip(Twin t, float X, float Y, float T)
        {
            t.air = true; t.pose = "tumble"; float x0 = t.cx, y0 = t.cy, dur = T / speedMul, d = Sign(X - x0); if (d == 0) d = t.facing; for (float s = 0; s < dur; s += 1 / 60f) { float q = s / dur, k = q * q * (3 - 2 * q); t.cx = x0 + (X - x0) * k; t.cy = y0 + (Y - y0) * k - Sin(k * PI) * 50; t.rot = k * TAU * d; yield return null; } t.cx = X; t.cy = Y; t.rot = t.prot = 0;
        }
        IEnumerator Dash(Twin t, int dir, float speed, float dist, bool hit)
        {
            t.pose = "dash"; t.facing = dir; t.trailOn = true; float moved = 0; for (int i = 0; i < 300; i++) { float step = speed * F; t.x += dir * step; moved += step; if (hit) hits.Add(t.Body); fx.Spark(t.cx - dir * 40, GY - 4, 1, Hot, 300, dir > 0 ? PI + .4f : -.4f, .8f, .14f, .35f); if (t.x <= Lo || t.x + t.w >= Hi) { t.x = Clamp(t.x, Lo, Hi - t.w); break; } if (moved >= dist) break; yield return null; } t.trailOn = false; t.pose = "skid"; fx.Dust(t.cx + dir * 20, GY, 6, look.dust, 160);
        }
        IEnumerator Fade(Twin t, float X, float sz = 1, float sp = 1000)
        {   // into the wall, along it as a shadow, and wait there
            t.shadeTo = 1; t.sizeTo = sz; t.pose = "crouch"; Sfx("rustle", .9f, .8f); fx.Fluff(t.cx, t.cy, 8, Grey, 220); yield return .14f; X = Clamp(X, Lo + 40, Hi - 40); t.facing = X < t.cx ? -1 : 1; float x0 = t.cx, T = Max(.12f, Abs(X - x0) / sp); t.air = false; for (float q = 0; q < T; q += 1 / 60f) { float k = q / T; t.cx = Lerp(x0, X, k * k * (3 - 2 * k)); t.pz[2] = .5f + .7f * Sin(q * 26); t.pz[3] = -.5f - .7f * Sin(q * 26); yield return null; } t.cx = X; t.y = GY - t.h; Face(t); t.pose = "idle";
        }
        IEnumerator Away(Twin t, float dist = 360, int side = 0)
        {
            int s = side != 0 ? side : t.cx < bead.cx ? -1 : 1; float tx = bead.cx + s * dist; if (tx < Lo + 50 || tx > Hi - 50) tx = bead.cx - s * dist; tx = Clamp(tx, Lo + 50, Hi - 50); if (Abs(tx - t.cx) > 60) yield return Leap(t, tx, 110, .5f); Face(t);
        }

        /// She drops coals round Bead while he is busy: first a mark on the floor, then the coal.
        void Coals(int n, float T = .95f) { var from = Bowl(ember); for (int i = 0; i < n; i++) { float X = Clamp(bead.cx + (i - (n - 1) / 2f) * 170, Lo + 30, Hi - 30); WarnFloor(X - 30, 60, T * speedMul, 18); Lob(from, X, T, 1000); } Sfx("throw"); fx.Spark(from.x, from.y, 8, Hot, 260); }
        /// Fire that comes up where Bead is going: chalk first, T seconds, then n pillars. There is room to stand between them.
        void Follow(int n, float gap = 112, float T = .5f, bool again = true)
        {
            if (again && phase >= 2) later.Add((.42f / speedMul, () => Follow(2, 120, .5f, false)));
            float X0 = Clamp(bead.cx + bead.m.vx * T, Lo + 40, Hi - 40); for (int i = 0; i < n; i++) { float X = X0 + (i - (n - 1) / 2f) * gap; if (X < Lo + 16 || X > Hi - 16) continue; Warn(X - 24, GY - 190, 48, 190, T); later.Add((T / speedMul, () => { Pillar(X, .34f); })); } later.Add((T / speedMul, () => Sfx("burst", .5f, 1.2f)));
        }
        readonly List<(float t, Action fn)> later = new List<(float, Action)>(); void Laters(float dt) { if (mode != "fight") { later.Clear(); return; } for (int i = 0; i < later.Count; i++) { var q = later[i]; q.t -= dt; if (q.t > 0) { later[i] = q; continue; } later.RemoveAt(i--); q.fn(); } }
        /// No breath between this one and the next.
        bool On_(string a, float k) { if (Rnd() > k + phase * .1f) return false; Chain(a); return true; }

        IEnumerator Herd()
        {   // Ember raises a rippling wall of fire that leaves one pocket of floor. Ash flips up over the pocket and drops into it as the fire dies.
            int rounds = phase >= 2 ? 2 : 1; const float PW = 130; ember.Say("raise", .5f); Face(ember); Sfx("charge"); ash.Go(Away(ash, 260)); yield return .4f; float pocket = Clamp(bead.cx, Lo + 90, Hi - 90);
            for (int r = 0; r < rounds; r++)
            {
                var xs = new List<float>(); for (float X = Lo + 30; X < Hi - 20; X += 84) if (Abs(X - pocket) > PW / 2 + 22) xs.Add(X); float ex = ember.cx; float Dly(float X) => Abs(X - ex) / 3000; ember.Say("raise", .7f); if (r > 0) Coals(1, 1.1f); foreach (var X in xs) Warn(X - 22, GY - 230, 44, 230, .7f + Dly(X)); WarnFloor(pocket - PW / 2, PW, .7f, 8, Safe); yield return .7f;
                xs.Sort((p, q) => Dly(p).CompareTo(Dly(q))); float t0 = 0; Sfx("burst", 1.2f); Shake(4, .3f); foreach (var X in xs) { float wt = Dly(X) - t0; if (wt > 1 / 60f) { yield return wt; t0 = Dly(X); } Pillar(X, .8f - t0); }
                if (r == rounds - 1) { ash.Go(PerchDive(pocket, .7f)); yield return .3f; Follow(3, 120); yield return .32f; } else yield return .62f; pocket = Clamp(pocket + Pick(-1, 1) * Rand(200, 300), Lo + 90, Hi - 90);
            }
            ember.pose = "idle"; yield return Join(); if (On_("waltz", .25f)) yield break; ember.pose = "tired"; yield return Open(ember, Rec(.5f)); ember.pose = "idle";
        }
        IEnumerator PerchDive(float X, float hold)
        {
            var a = ash; a.tele = .3f; Sfx("leap"); yield return Flip(a, Clamp(X - (a.cx < X ? 60 : -60), Lo + 40, Hi - 40), Max(arena.y + 70, GY - 330), .4f); Face(a); float ty = GY - a.h / 2; if (Abs(X - a.cx) > 4) a.facing = Sign(X - a.cx); a.bladeTo = -Atan2(ty - a.cy, Abs(X - a.cx)) * Mathf.Rad2Deg; a.Say("aim", hold);
            WarnLine(a.cx, a.cy, X, ty, 40, hold); WarnFloor(X - 50, 100, hold + .1f, 40); Sfx("warn"); yield return hold; yield return DiveTo(X, ty);
        }
        IEnumerator DiveTo(float tx, float ty)
        {
            var a = ash; Sfx("dash"); float dx = tx - a.cx, dy = ty - a.cy, d = Max(1, Hypot(dx, dy)); a.pose = "dive"; a.trailOn = true; for (int i = 0; i < 120; i++) { float s = 1150 * F; a.x += dx / d * s; a.y += dy / d * s; hits.Add(a.Body); if (a.y + a.h >= GY) break; a.x = Clamp(a.x, Lo, Hi - a.w); yield return null; }
            Land(6, 50, 40); yield return Open(a, Rec(.75f)); a.pose = "idle";   // the blade is buried in the floor
        }
        void Land(float shake, float half, float H) { var a = ash; a.y = GY - a.h; a.air = a.trailOn = false; a.rot = a.prot = 0; a.vy = 0; a.vsq += 5; a.bladeTo = float.NaN; a.pose = "stuck"; Shake(shake); g.cam.Kick(0, shake * .7f); Sfx("slam", 1.1f); Zone(a.cx - half, GY - H, half * 2, H, .12f); fx.Spark(a.cx + a.facing * 24, GY - 4, 20, Hot, 520, -1.57f, 2.4f, .18f, .5f); fx.Dust(a.cx, GY, 10, look.dust, 240); }

        IEnumerator Pincer()
        {   // either side of Bead: a cut along the floor to jump, then a lane of fire at jump height to stay under. In phase 2 the order may flip.
            var a = ash; var e = ember; int side = a.cx < bead.cx ? -1 : 1; a.Go(Away(a, 330, side)); e.Go(Away(e, 380, -side)); yield return Join(); Face(a); Face(e); side = -a.facing; if (e.facing == a.facing) { e.Go(Leap(e, a.cx < Lo + arena.w / 2 ? Hi - 90 : Lo + 90, 130, .5f)); yield return Join(); Face(e); }
            bool flip = phase >= 2 && Rnd() < .5f; float L = Abs(bead.cx - a.cx) + 260, lowT = flip ? 1.25f : .55f, highT = flip ? .6f : 1.5f, lo = Max(Lo, side < 0 ? a.cx : a.cx - L - a.w), hi = Min(Hi, side < 0 ? a.cx + L + a.w : a.cx); const float LH = 52; float ly = GY - 132, dir = e.facing, l0 = dir < 0 ? Lo : e.cx, l1 = dir < 0 ? e.cx : Hi;
            a.Say("crouch", lowT); e.Say("cast", highT); Sfx("charge"); Warn(lo, GY - 46, hi - lo, 46, lowT); Warn(l0, ly, l1 - l0, LH, highT, Orange);
            IEnumerator Low() { yield return lowT; Sfx("dash", 1.2f); Follow(3); yield return Dash(a, -side, 1100, L, true); }
            IEnumerator High() { yield return highT; Sfx("burst", 1.2f); Shake(3); Zone(l0, ly, l1 - l0, LH, .5f); laneT = laneMax = .5f; if (flip) Follow(2, 150, .6f); lane.SetPosition(0, U.W(e.cx + dir * 34, ly + LH / 2)); lane.SetPosition(1, U.W(dir < 0 ? Lo - 8 : Hi + 8, ly + LH / 2)); yield return .55f; }
            a.Go(Low()); e.Go(High()); yield return Join(); a.pose = "skid"; e.pose = "idle"; if (On_("waltz", .2f)) { yield return .1f; yield break; } yield return Open(a, Rec(.8f)); a.pose = "idle";
        }

        IEnumerator Crossfire()
        {   // Ember high on one side, lobbing coals onto marked floor; Ash low on the other, flicking lit matches down a locked line
            var a = ash; var e = ember; int side = a.cx < bead.cx ? -1 : 1; float Pos(int s, float d) { float X = bead.cx + s * d; if (X < Lo + 60 || X > Hi - 60) X = bead.cx - s * d; return Clamp(X, Lo + 60, Hi - 60); } float ax = Pos(side, 360), ex = Pos(-side, 380); if (Abs(ax - ex) < 300) ex = Clamp(ax + (ax < bead.cx ? 1 : -1) * 700, Lo + 60, Hi - 60);
            a.Go(Leap(a, ax, 120, .5f)); e.Go(Flip(e, ex, GY - 300, .6f)); yield return Join(); a.pose = "idle"; e.pose = "cling"; Face(a); Face(e);
            for (int v = 0, n = phase >= 2 ? 3 : 2; v < n; v++)
            {
                Face(a); Face(e); e.Say("cast", .45f); Sfx("charge"); var xs = new float[3]; for (int i = 0; i < 3; i++) { xs[i] = Clamp(bead.cx + (i - 1) * 150, Lo + 30, Hi - 30); WarnFloor(xs[i] - 28, 56, .45f + speedMul, 18); } yield return .45f;
                Sfx("throw"); var from = Bowl(e); foreach (var X in xs) Lob(from, X, 1, 900); fx.Spark(from.x, from.y, 8, Hot, 260); e.pose = "cling"; yield return .35f;
                Face(a); a.Say("throw", .42f); Sfx("warn"); float oy = a.y + 42, ang = Atan2(bead.cy - oy, bead.cx - a.cx); var end = RayEnd(a.cx, oy, ang); WarnLine(a.cx, oy, end.x, end.y, 26, .42f); yield return .42f;
                Sfx("slash"); a.pose = "thrown"; foreach (float o in new[] { -.12f, 0, .12f }) Own(Fire(a.cx + a.facing * 30, oy, Cos(ang + o) * 720, Sin(ang + o) * 720, new Opt { art = Art_ + "match", color = "#ff8a30", r = 7, life = 2.5f }), 2.6f); yield return .12f; Follow(3); yield return .1f; a.pose = "idle"; yield return .23f;
            }
            yield return Leap(e, e.cx, 20, .4f); if (On_("pincer", .2f)) yield break; e.pose = "tired"; yield return Open(e, Rec(.8f)); e.pose = "idle";   // her heat gives out
        }
        Vector2 RayEnd(float ox, float oy, float a) { float dx = Cos(a), dy = Sin(a), t = 4000; if (dx > 1e-5f) t = Min(t, (Hi - ox) / dx); else if (dx < -1e-5f) t = Min(t, (Lo - ox) / dx); if (dy > 1e-5f) t = Min(t, (GY - oy) / dy); else if (dy < -1e-5f) t = Min(t, (arena.y - oy) / dy); t = Max(0, t); return new Vector2(ox + dx * t, oy + dy * t); }

        IEnumerator Waltz()
        {   // Ash alone: a low scythe, a rising cut for whoever jumped it, and a lunge that is held a beat too long
            var a = ash; var e = ember; Face(a); if (Abs(a.cx - bead.cx) > 200) { Sfx("dash"); yield return Dash(a, a.facing, 900, Max(0, Abs(bead.cx - a.cx) - 150), false); } Face(a); if (Abs(a.cx - e.cx) < 170) { float X = a.cx - a.facing * 240; if (X < Lo + 40 || X > Hi - 40) X = Clamp(bead.cx + a.facing * 340, Lo + 40, Hi - 40); e.Go(Leap(e, X, 130, .5f)); } int f = a.facing; float Front(float off, float W) => f > 0 ? a.cx + off : a.cx - off - W;
            a.Say("windup", .45f); Sfx("charge"); float x1 = Front(0, 190); Warn(x1, GY - 44, 190, 44, .45f); yield return .45f; a.pose = "slash1"; Sfx("slash"); a.vsq += 2; Zone(x1, GY - 44, 190, 44, .12f); fx.Slash(a.cx + f * 110, GY - 30, f > 0 ? 0 : PI, 175, Hot); fx.Spark(a.cx + f * 170, GY - 6, 8, Hot, 340, f > 0 ? -.6f : PI + .6f, 1); yield return .2f;
            float x2 = Front(0, 160); Warn(x2, GY - 260, 160, 200, .36f); a.tele = .36f; yield return .36f; a.pose = "slash2"; Sfx("slash", 1, 1.15f); a.vsq -= 3; Zone(x2, GY - 260, 160, 200, .12f); fx.Slash(a.cx + f * 78, GY - 170, -PI / 2, 190, Hot, .18f, f < 0);
            if (phase >= 1) { int s = Sign(bead.cx - a.cx); if (s == 0) s = 1; float back = Clamp(bead.cx + s * 140, Lo + 30, Hi - 30); WarnFloor(back - 30, 60, .8f * speedMul, 18); Face(e); e.pose = "cast"; Lob(Bowl(e), back, .8f, 1000); Sfx("throw"); }
            yield return .2f; Face(a); a.Say("crouch", .7f); Sfx("warn"); const float LL = 270, Reach = 150; int dir = a.facing; WarnLine(a.cx, GY - 34, a.cx + dir * (LL + Reach), GY - 34, 46, .7f); yield return .7f;
            a.pose = "thrust"; Sfx("thrust", 1.2f); Follow(3); a.trailOn = true; float x0 = a.x; for (float t = 0; t < .2f; t += 1 / 60f) { a.x = Clamp(x0 + dir * LL * Min(1, t / .14f), Lo, Hi - a.w); hits.Add(new Box(dir > 0 ? a.cx : a.cx - Reach, GY - 58, Reach, 48)); yield return null; }
            a.trailOn = false; e.pose = "idle"; yield return .12f; a.pose = "stuck"; Sfx("clink"); fx.Spark(a.cx + dir * 34, GY - 4, 8, Hot, 300, -1.57f, 1.6f); yield return Open(a, Rec(.9f)); a.pose = "idle";
        }

        IEnumerator Catapult()
        {   // she cups her hands and hurls him into the roof, looses a gapped ring while he is gone, and he comes down like a meteor
            var a = ash; var e = ember; e.Say("catch", .6f); e.facing = a.cx < e.cx ? -1 : 1; int side = Sign(a.cx - e.cx); if (side == 0) side = 1; float dist = Abs(a.cx - (e.cx + side * 62)); if (dist > 20) { Sfx("dash"); yield return Dash(a, a.cx > e.cx + side * 62 ? -1 : 1, 900, dist, false); } a.pose = "catch"; a.facing = -side; yield return .3f;
            Sfx("leap"); Sfx("burst"); e.pose = "raise"; a.air = a.trailOn = true; a.pose = "tumble"; fx.Spark(e.cx, e.y, 20, Hot, 460, -1.57f, 1, .18f, .5f); IEnumerator Up(float T) { for (float s = 0; s < T; s += 1 / 60f) { a.y -= 1500 * F; a.rot += .5f; if (a.y <= arena.y + 2) break; yield return null; } a.hidden = true; a.trailOn = false; a.rot = a.prot = 0; }
            yield return Up(.45f); e.Go(EmberRing(phase >= 3 ? 2 : 1)); int falls = phase >= 3 ? 2 : 1;
            for (int k = 0; k < falls; k++)
            {
                float tx = Clamp(bead.cx, Lo + 40, Hi - 40); Warn(tx - 40, arena.y, 80, GY - arena.y, .8f); WarnFloor(tx - 60, 120, .85f, 50); Sfx("warn"); yield return .8f; a.hidden = false; a.cx = tx; a.y = arena.y; a.px = a.x; a.py = a.y; a.path.Clear(); a.pose = "dive"; a.pz = (float[])AshPose["dive"].Clone(); a.bladeTo = -88; a.pz[8] = -88; a.trailOn = true; Face(a);
                for (int i = 0; i < 90; i++) { a.y += 1600 * F; hits.Add(a.Body); if (a.y + a.h >= GY) break; yield return null; }
                Land(9, 60, 50); Follow(4, 116); Sfx("explode"); fx.Ring(a.cx, GY - 10, 20, 200, .4f, Hot); foreach (int d in new[] { -1, 1 }) Shockwave(a.cx + d * 14, d, 380, 30, new Opt { life = .55f, color = "#ff9a4a" });
                if (k < falls - 1) { yield return .35f; Sfx("leap"); a.air = a.trailOn = true; a.pose = "tumble"; yield return Up(.35f); }
            }
            yield return Join(); yield return Open(a, Rec(.9f)); a.pose = e.pose = "idle";
        }
        IEnumerator EmberRing(int rings)
        {
            var e = ember; e.hover = 40; e.Say("raise", .5f); Sfx("charge"); WarnCircle(e.cx, e.cy - 86, 70, .5f); yield return .5f; float a0 = Atan2(bead.cy - (e.cy - 46), bead.cx - e.cx); for (int r = 0; r < rings; r++) { Ring(new Vector2(e.cx, e.cy - 46), a0 + (r > 0 ? .9f * Pick(-1, 1) : 0) - TAU / 28, 14, 220, 9); yield return .6f; } e.hover = 0; e.pose = "idle";
        }

        IEnumerator FireWheel()
        {   // locked together into one burning wheel that runs the floor wall to wall and shakes coals from the roof. Phase 3: the last pass bounds, go under.
            var a = ash; var e = ember; float meet = Clamp(bead.cx < Lo + arena.w / 2 ? Hi - 140 : Lo + 140, Lo + 60, Hi - 60); a.Go(Leap(a, meet - 40, 120, .55f)); e.Go(Leap(e, meet + 40, 120, .55f)); yield return Join(); a.facing = 1; e.facing = -1; a.pose = e.pose = "catch"; Sfx("charge"); yield return .3f;
            a.hidden = e.hidden = true; var W = wheel = new Wheel { x = meet, px = meet, y = GY - WheelR, py = GY - WheelR }; int dir = Sign(bead.cx - meet); if (dir == 0) dir = 1; fx.Ring(W.x, W.y, 20, 160, .4f, Hot); fx.Spark(W.x, W.y, 24, Hot, 420); Sfx("burst"); void Lane(bool bound) { float l = dir > 0 ? W.x : Lo, r = dir > 0 ? Hi : W.x; if (!bound) { Warn(l, GY - WheelR * 2, r - l, WheelR * 2, .6f); return; } float x0 = W.x, end = dir > 0 ? Hi - WheelR : Lo + WheelR; Vector2 P(float k) => new Vector2(x0 + (end - x0) * k, GY - WheelR - Abs(Sin(k * TAU)) * 190); for (int i = 0; i < 12; i++) { var p = P(i / 12f); var q = P((i + 1) / 12f); WarnLine(p.x, p.y, q.x, q.y, WheelR * 1.7f, .6f); } }
            Lane(false); Sfx("warn"); for (float s = 0; s < .6f / speedMul; s += 1 / 60f) { W.vx = -dir * 30; W.ang -= dir * .05f; yield return null; } const int Passes = 2; float sp = 640 + phase * 50; Sfx("dash", 1.3f);
            for (int n = 0; n < Passes; n++)
            {
                bool bound = phase >= 3 && n == Passes - 1; float x0 = W.x, span = Max(200, dir > 0 ? Hi - WheelR - x0 : x0 - Lo - WheelR); bool up = false; for (int i = 0; i < 400; i++) { W.vx = dir * sp * speedMul; W.x += W.vx / 60; float hop = bound ? Abs(Sin(Abs(W.x - x0) / span * TAU)) : 0; W.y = GY - WheelR - hop * 190; if (bound && up && hop < .16f) { Shake(5); Sfx("land", 1.3f, .7f); fx.Dust(W.x, GY, 8, look.dust, 200); } up = hop >= .16f; if (W.x - WheelR <= Lo || W.x + WheelR >= Hi) { W.x = Clamp(W.x, Lo + WheelR, Hi - WheelR); break; } yield return null; }
                W.y = GY - WheelR; Shake(8); g.cam.Kick(dir * 6, 0); Sfx("slam", 1.2f); fx.Spark(W.x + dir * WheelR, W.y, 20, Hot, 420); for (int k = 0; k < 3; k++) { float X = Clamp(W.x - dir * (200 + k * 170), Lo + 30, Hi - 30), T = (1 + k * .1f) / speedMul; Warn(X - 14, arena.y + 20, 28, GY - arena.y - 20, T * speedMul); marks.Add(new Mark_ { x = X, t = Max(0, T - Fall()) }); }
                dir = -dir; if (n < Passes - 1) { Lane(phase >= 3); W.vx = 0; yield return .6f; }
            }
            Split(); Sfx("burst"); a.pose = "fall"; e.pose = "tired"; a.open = e.open = 1; yield return Rec(1.1f); a.open = e.open = 0; a.pose = e.pose = "idle"; a.Go(Leap(a, a.cx - 140, 90, .45f)); e.Go(Leap(e, e.cx + 140, 90, .45f)); yield return Join();
        }
        float Fall() { float d = GY - arena.y - 30; return (-300 + Mathf.Sqrt(90000 + 2800 * d)) / 1400; }

        IEnumerator Sunrise()
        {   // she climbs to the top of the furnace as a sun and pours out rings while he hunts the floor; then she gutters and falls
            var a = ash; var e = ember; e.tele = .8f; Sfx("charge"); Sfx("bossRoar"); a.Go(Away(a, 320)); yield return Flip(e, Lo + arena.w / 2, GY - 252, .8f); e.pose = "sun"; Shake(6, .6f); g.hud.Flash(Orange.A(.25f), .3f); fx.Ring(e.cx, e.cy, 40, 420, .8f, Hot);
            for (int r = 0; r < 3; r++) { if (r > 0) a.Go(Hunt()); WarnCircle(e.cx, e.cy, 100, .7f); e.tele = .7f; yield return .7f; Ring(new Vector2(e.cx, e.cy), Atan2(bead.cy - e.cy, bead.cx - e.cx) + Rand(-.5f, .5f) - TAU / 32, 16, 200, 10); yield return .9f; }
            yield return Join(); if (Abs(a.cx - e.cx) < 150) a.Go(Leap(a, e.cx + (bead.cx < e.cx ? 260 : -260), 110, .5f)); e.pose = "tumble"; Sfx("drop"); float y0 = e.y; for (float t = 0; t < .45f; t += 1 / 60f) { float k = t / .45f; e.y = y0 + (GY - e.h - y0) * k * k; yield return null; } e.air = false; e.y = GY - e.h; e.pose = "tired"; e.vsq += 7; Shake(7); Sfx("slam"); fx.Dust(e.cx, GY, 16, look.dust, 280); fx.Fluff(e.cx, e.cy, 10, Grey, 240); yield return Open(e, Rec(1.6f)); e.pose = "idle";
        }
        IEnumerator Hunt() { var a = ash; Face(a); a.Say("crouch", .45f); int dir = a.facing; float L = Abs(bead.cx - a.cx) + 200, l = Max(Lo, dir > 0 ? a.cx : a.cx - L), r = Min(Hi, dir > 0 ? a.cx + L : a.cx); Warn(l, GY - 46, r - l, 46, .45f); yield return .45f; Sfx("dash"); yield return Dash(a, dir, 1000, L, true); yield return .2f; a.pose = "idle"; }

        IEnumerator Shadowplay()
        {   // she holds the light, and he is as big as the light makes him: a cut along the floor, one over it, a wait, and the blade comes straight down. Then her arm drops and he falls out of the wall
            var a = ash; var e = ember; int side = bead.cx < Mid ? 1 : -1; e.Go(Flip(e, Clamp(bead.cx + side * 400, Lo + 80, Hi - 80), GY - 290, .6f)); a.Go(Fade(a, bead.cx - side * 260, 2.3f)); yield return Join(); e.pose = "cling"; Face(e); e.tele = 1; Mood("#ff9a70", .42f, .4f); Sfx("charge"); yield return .15f; const float Big_ = 430;
            for (int r = 0, n = phase >= 3 ? 2 : 1; r < n; r++)
            {
                if (r > 0) { yield return Fade(a, bead.cx + Pick(-1, 1) * 260, 2.3f, 1300); }
                Face(a); int f = a.facing; float l = f > 0 ? a.cx - 40 : a.cx - Big_; float wd = Big_ + 40; float x0 = Max(arena.x, l), x1 = Min(arena.x + arena.w, l + wd); a.Say("windup", .62f); Warn(x0, GY - 66, x1 - x0, 66, .62f); Sfx("warn"); yield return .62f; a.pose = "slash1"; Sfx("slash", 1.3f, .7f); Shake(5, .2f); Zone(x0, GY - 66, x1 - x0, 66, .13f); fx.Slash(a.cx + f * 200, GY - 40, f > 0 ? 0 : PI, 380, Hot); fx.Spark(a.cx + f * 300, GY - 6, 14, Hot, 420, -1.57f, 2.2f); yield return .22f;
                Warn(x0, GY - 330, x1 - x0, 236, .5f); a.tele = .5f; yield return .5f; a.pose = "slash2"; Sfx("slash", 1.3f, .85f); Shake(4, .15f); Zone(x0, GY - 330, x1 - x0, 236, .13f); Coals(phase); fx.Slash(a.cx + f * 190, GY - 220, -PI / 2, 380, Hot, .18f, f < 0); yield return .5f;
                float X = Clamp(bead.cx, Lo + 60, Hi - 60); a.cx = Clamp(X - f * 210, Lo + 30, Hi - 30); Face(a); a.Say("windup", .7f); Warn(X - 64, arena.y, 128, GY - arena.y, .7f); Sfx("charge", 1.2f); yield return .7f; a.pose = "slash1"; a.pz[8] = 80; Sfx("slam", 1.3f); Sfx("slash", 1.2f, .6f); Shake(9, .3f); g.cam.Kick(0, 7); Zone(X - 64, arena.y, 128, GY - arena.y, .14f); Follow(4, 116); fx.Slash(X, GY - 130, PI / 2, 420, Hot); fx.Spark(X, GY - 6, 24, Hot, 560, -1.57f, 2.4f); fx.Dust(X, GY, 14, look.dust, 260); yield return .3f;
            }
            // his own size again, and nothing to stand on
            Light(.5f); a.sizeTo = 1; a.shadeTo = 0; a.air = true; a.pose = "tumble"; a.y = GY - a.h - 130; Sfx("drop"); e.Go(Leap(e, e.cx, 20, .45f)); float y0 = a.y; for (float t = 0; t < .3f; t += 1 / 60f) { a.y = Lerp(y0, GY - a.h, t * t / .09f); yield return null; } a.air = false; a.y = GY - a.h; a.vsq += 6; Sfx("land", 1.2f); Shake(4); a.pose = "stuck"; e.pose = "tired"; a.open = e.open = 1; yield return Join(); a.open = e.open = 1; e.pose = "tired"; yield return Rec(1.35f); a.open = e.open = 0; a.pose = e.pose = "idle";
        }

        // ================================================================= the last act: he goes second
        int turn;
        IEnumerator Lone()
        {   // out of one side of the dark, out of the other, a wait, and out of the top of it
            turn++; var a = ash; int side = Pick(-1, 1); for (int r = 0; r < 2; r++)
            {
                float X = bead.cx + side * 290; if (X < Lo + 50 || X > Hi - 50) { side = -side; X = bead.cx + side * 290; } yield return Fade(a, X, 1, 1500); a.shadeTo = 0; Face(a); int d = a.facing; float L = Abs(bead.cx - a.cx) + 220, T = r == 0 ? .5f : .42f, l = d > 0 ? a.cx : Max(Lo, a.cx - L), rr = d > 0 ? Min(Hi, a.cx + L) : a.cx; a.Say("crouch", T); Sfx("clink", 1, 1.2f); Warn(l, GY - 50, rr - l, 50, T); yield return T; Sfx("dash", 1.2f); yield return Dash(a, d, 1250, L, true); side = -side; yield return .08f; if (r == 1 && turn % 2 > 0) { a.Say("throw", .35f); Face(a); float oy = a.y + 42, an = Atan2(bead.cy - oy, bead.cx - a.cx); var end = RayEnd(a.cx, oy, an); WarnLine(a.cx, oy, end.x, end.y, 26, .38f); yield return .38f; a.pose = "thrown"; Sfx("slash"); foreach (float o in new[] { -.16f, 0, .16f }) Own(Fire(a.cx + a.facing * 30, oy, Cos(an + o) * 720, Sin(an + o) * 720, new Opt { art = Art_ + "match", color = "#ff8a30", r = 7, life = 2.5f }), 2.6f); yield return .15f; }
            }
            yield return Fade(a, bead.cx + side * 60, 1, 1200); yield return .3f; a.shadeTo = 0; yield return PerchDive(Clamp(bead.cx, Lo + 50, Hi - 50), .55f); if (phase >= 4) yield return Open(a, .35f); a.pose = "idle";
        }
        /// Gone into the dark in one place, there in another: a furnace mouth, a wall, the roof.
        IEnumerator Slip(float X, float feet)
        {
            var a = ash; a.shadeTo = 1; a.pose = "crouch"; a.air = true; a.trailOn = false; fx.Fluff(a.cx, a.cy, 7, Grey, 240); Sfx("rustle", .8f, .9f); float x0 = a.x; for (float t = 0; t < .13f; t += 1 / 60f) { a.x = Clamp(a.x - a.facing * 5, Lo, Hi - a.w); yield return null; }
            a.hidden = true; yield return .05f; a.cx = Clamp(X, Lo + 26, Hi - 26); a.y = feet - a.h; a.px = a.x; a.py = a.y; a.rot = a.prot = 0; a.path.Clear(); a.hidden = false; a.shade = 1; a.shadeTo = 0; a.air = feet < GY - 2; a.vy = 0; Face(a); fx.Fluff(a.cx, a.cy, 6, Grey, 200); fx.Spark(a.cx, a.cy, 8, Hot, 260);
        }
        /// Drawing back while the chalk is on the floor.
        IEnumerator Coil(string pose, float T, float back = 46) { var a = ash; a.Say(pose, T); float d = -a.facing * back; for (float t = 0; t < T / speedMul; t += 1 / 60f) { a.x = Clamp(a.x + d / T * F, Lo, Hi - a.w); yield return null; } }
        IEnumerator Stride()
        {   // out of one furnace mouth and into the other, off the walls, out of the roof. He is never where he struck from
            turn++; var a = ash; var seq = Pick(new[] { 0, 0, 2, 1, 3 }, new[] { 1, 0, 3, 0, 2 }, new[] { 0, 1, 2, 0, 3 }); int side = bead.cx < Mid ? 1 : -1; float left = arena.x + 84, right = arena.x + arena.w - 84;
            for (int i = 0; i < seq.Length; i++)
            {
                float T = i == 3 ? .7f : .46f; side = -side; float X = side < 0 ? left : right;
                switch (seq[i])
                {
                    case 0:   // low, out of the mouth of a furnace: jump it
                        if (Abs(bead.cx - X) < 150) { side = -side; X = side < 0 ? left : right; } yield return Slip(X, GY); { int d = -side; a.facing = d; float L = Min(Abs(bead.cx - X) + 330, Hi - Lo - 120), l = d > 0 ? X : X - L; Warn(l, GY - 50, L, 50, T); Sfx("clink", 1, 1.2f); yield return Coil("crouch", T, 30); Sfx("dash", 1.2f); yield return Dash(a, d, 1500, L, true); } break;
                    case 1:   // off the wall, straight at Bead
                        yield return Slip(side < 0 ? Lo + 30 : Hi - 30, GY - 210); { a.pose = "aim"; float tx = Clamp(bead.cx, Lo + 50, Hi - 50), ty = GY - a.h / 2; if (Abs(tx - a.cx) > 640) tx = a.cx + Sign(tx - a.cx) * 640; a.bladeTo = -Atan2(ty - a.cy, Abs(tx - a.cx)) * Mathf.Rad2Deg; WarnLine(a.cx, a.cy, tx, ty, 46, T); WarnFloor(tx - 50, 100, T + .1f, 40); Sfx("warn"); a.Say("aim", T); yield return T; yield return Plunge(tx, ty, 1500); } break;
                    case 2:   // across the room at the height of a jump: stay down
                        yield return Slip(side < 0 ? Lo + 30 : Hi - 30, GY - 104); { int d = -side; a.facing = d; float l = Lo, W = Hi - Lo; Warn(l, GY - 164, W, 64, T + .04f); Sfx("warn"); yield return Coil("crouch", T + .04f, 8); Sfx("dash", 1.3f, 1.2f); yield return Dash(a, d, 1650, W, true); } break;
                    default:   // out of the roof
                        { float tx = Clamp(bead.cx + bead.m.vx * .18f, Lo + 50, Hi - 50); yield return Slip(tx, Max(arena.y + 150, GY - 400)); Warn(tx - 38, a.y + 40, 76, GY - a.y - 40, T + .06f); WarnFloor(tx - 60, 120, T + .16f, 46); a.bladeTo = -88; a.Say("aim", T); Sfx("warn"); yield return T + .06f; yield return Plunge(tx, GY - a.h / 2, 1700); foreach (int d in new[] { -1, 1 }) Shockwave(a.cx + d * 14, d, 400, 30, new Opt { life = .5f, color = "#ff9a4a" }); } break;
                }
                if (seq[i] != 2) Follow(3); yield return i == 2 ? .2f : .06f;
            }
            a.pose = "stuck"; yield return Open(a, 1.15f); a.pose = "idle";
        }
        IEnumerator Plunge(float tx, float ty, float sp)
        {
            var a = ash; Sfx("dash"); float dx = tx - a.cx, dy = ty - a.cy, d = Max(1, Hypot(dx, dy)); a.pose = "dive"; a.trailOn = true; a.air = true; for (int i = 0; i < 90; i++) { float q = sp * F; a.x += dx / d * q; a.y += dy / d * q; hits.Add(a.Body); if (a.y + a.h >= GY) break; a.x = Clamp(a.x, Lo, Hi - a.w); yield return null; } Land(6, 50, 40);
        }
        IEnumerator Hoop()
        {   // her ring, alight. He throws it down the hall, runs along the wall beside it as a shadow, and is there to catch it: low, low, then in great hops with him behind it
            turn++; var a = ash; int side = bead.cx < Mid ? 1 : -1; yield return Fade(a, side > 0 ? Hi - 80 : Lo + 80, 1, 1900); a.shadeTo = 0; int d = -side; for (int r = 0; r < 3; r++)
            {
                a.facing = d; float x0 = a.cx + d * 50, x1 = d > 0 ? Hi - 50 : Lo + 50, hop = r == 2 ? 150 : 0, T = r == 0 ? .62f : .55f; Sfx("charge");
                Vector2 P(float X) { float k = Mathf.Clamp01((X - x0) / (x1 - x0)); return new Vector2(X, GY - 46 - Abs(Sin(k * PI * 2.5f)) * hop); }
                if (hop < 1) Warn(Min(x0, x1), GY - 90, Abs(x1 - x0), 90, T); else for (int i = 0; i < 14; i++) { var p = P(Lerp(x0, x1, i / 14f)); var q = P(Lerp(x0, x1, (i + 1) / 14f)); WarnLine(p.x, p.y, q.x, q.y, 80, T); }
                a.Say("throw", T); for (float t = 0; t < T / speedMul; t += 1 / 60f) { if (r > 0) { hoopA += d * 5; hoopAt = P(x0); } a.x = Clamp(a.x - d * 40 * F, Lo, Hi - a.w); yield return null; } a.pose = "thrown"; Sfx("throw", 1.2f, .7f); if (r == 0) hoopA = 0; float X_ = x0; bool gone = false;
                for (int i = 0; i < 300 && (x1 - X_) * d > 0; i++)
                {
                    if (i == 30 && r < 2) Follow(3); if (!gone && i == 8) { gone = true; if (r < 2) a.Go(Fade(a, d > 0 ? Hi - 80 : Lo + 80, 1, 1250)); } X_ += d * 1080 * F; hoopA -= d * 15; var p = P(X_); hoopAt = p; hits.Add(new Box(p.x - 34, p.y - 36, 68, 74)); if (Rnd() < .7f) fx.Spark(p.x, p.y + 30, 1, Hot, 240, d > 0 ? PI + .5f : -.5f, .8f, .15f, .4f); yield return null;
                }
                fx.Spark(x1, GY - 46, 18, Hot, 420); Sfx("clink", 1.2f); Shake(4, .2f); while (a.co.Count > 0) yield return null; a.shadeTo = 0; a.vsq += 3; if (r < 2) a.pose = "catch"; d = -d; if (r < 2) yield return .08f;
            }
            hoopAt = null; yield return PerchDive(Clamp(bead.cx, Lo + 50, Hi - 50), .5f); a.pose = "idle";
        }
        IEnumerator Pyre()
        {   // the blade in the floor, and what is left of her fire runs out from it both ways. Then out of the floor, and down again somewhere else
            turn++; var a = ash; float from = bead.cx < Mid ? 1 : -1; for (int w_ = 0; w_ < 3; w_++)
            {
                float at = Clamp(Mid + from * (w_ == 0 ? 130 : w_ == 1 ? -260 : 40), Lo + 90, Hi - 90), T = w_ == 0 ? .8f : .7f; var xs = new List<float>(); for (int k = 0; k < 12; k++) foreach (int d in new[] { -1, 1 }) { float X = at + d * (85 + k * 150); if (X > Lo + 16 && X < Hi - 16) xs.Add(X); }
                Sfx("charge", 1.1f); foreach (float X in xs) Warn(X - 24, GY - 230, 48, 230, T + Abs(X - at) / 2600); WarnFloor(at - 60, 120, T, 50); yield return Slip(at, Max(arena.y + 170, GY - 330)); a.bladeTo = -88; a.Say("aim", T); yield return Max(.05f, T - .18f * speedMul - .16f); yield return Plunge(at, GY - a.h / 2, 2000); Land(8, 60, 50); Sfx("burst", 1.2f);
                xs.Sort((p, q) => Abs(p - at).CompareTo(Abs(q - at))); float t0 = 0; foreach (float X in xs) { float wt = Abs(X - at) / 2600 - t0; if (wt > 1 / 60f) { yield return wt; t0 += wt; } Pillar(X, .4f); } yield return .1f;
            }
            a.pose = "stuck"; yield return Open(a, 1.8f); a.pose = "idle";
        }

        // ================================================================= phases
        IEnumerator Apart() { float mid = Mid; if (Abs(ash.cx - ember.cx) < 130 || ash.cx < arena.x + 340 || ash.cx > arena.x + arena.w - 340 || ember.cx < arena.x + 340 || ember.cx > arena.x + arena.w - 340) { int s_ = ash.cx < ember.cx ? -1 : 1; ash.Go(Leap(ash, mid + s_ * 200, 130, .45f)); ember.Go(Leap(ember, mid - s_ * 200, 150, .5f)); yield return Join(); } }
        void Pose2() { foreach (var t in twins) { Face(t); t.Say(t.ash ? "windup" : "raise", .9f); } }
        IEnumerator Kindle()
        {   // the furnace opens at both ends, and she sets his blade alight
            hittable = false; Sfx("bossRoar"); Shake(6, .7f); yield return Apart(); Pose2(); Light(1.2f); foreach (var t in twins) fx.Spark(t.cx, t.cy, 18, Hot, 420); yield return Slag(4); Sfx("burst", 1.3f); g.cam.Punch(1); fx.Ring(ash.cx, ash.y, 20, 260, .6f, Pale); fx.Spark(ash.cx, ash.y, 26, Pale, 480); foreach (var t in twins) t.pose = "idle"; hittable = true; yield return .3f; Chain("shadow");
        }
        IEnumerator Rise() { hittable = false; g.hud.Flash(Orange.A(.35f), .35f); yield return Apart(); Pose2(); Light(1); Sfx("bossRoar"); Sfx("glassHit"); Shake(8, .8f); foreach (var t in twins) fx.Bits(t.cx, t.y + 24, 12, Palette.Bone, 340); yield return Slag(8); foreach (var t in twins) t.pose = "idle"; hittable = true; Chain("sunrise"); }
        IEnumerator Widow()
        {   // she goes out. The hall was only ever warm because of her
            hittable = false; var a = ash; var e = ember; foreach (var q in g.ents) if (q is Shot z && !z.friendly) z.dead = true; e.air = false; e.y = Min(e.y, GY - e.h); a.Go(Leap(a, e.cx + (a.cx < e.cx ? -70 : 70), 60, .4f)); widow = true; e.pose = "tired"; g.SlowMo(.4f, .4f); Sfx("glassHit"); Sfx("shrink", 1.2f, .7f); fx.Fluff(e.cx, e.y + 20, 24, Grey, 200); fx.Spark(e.cx, e.y, 20, Hot, 380); Mood("#5a6284", .1f, 1.3f); g.snd.Music(null); yield return Join(); a.facing = Sign(e.cx - a.cx); e.pose = "fall"; a.pose = "sleep"; coldTo = 1; ashTo = 1; yield return .5f; Cool(); Sfx("rustle", .8f, .6f); yield return 1.1f;
            // he takes the other half of the shears off her, and gets up
            rung = true; a.pose = "windup"; a.tele = .8f; Sfx("clink", 1.4f, .6f); yield return .45f; Theme("boss_cindertwins_2"); Sfx("bossRoar", 1.2f, .8f); Shake(9, .6f); g.cam.Punch(1); Light(.8f); fx.Ring(a.cx, a.cy, 20, 340, .7f, Hot); fx.Spark(a.cx, a.cy, 34, Hot, 560); yield return .45f; a.pose = "idle"; hittable = true; turn = 0;
        }
        bool rung;
        protected override void OnPhase(int p) { if (p == 2) Interrupt(Kindle()); if (p == 3) { speedMul *= 1.06f; Interrupt(Rise()); } if (p == 4) { speedMul *= 1.05f; Interrupt(Widow()); } }

        // ================================================================= the puppets. Tiles, feet at 0,0, y up, facing left.
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        Vector2 Bowl(Twin e) { float a = e.pz[2] * Mathf.Deg2Rad; return new Vector2(e.cx + e.facing * (12 + 48 * Mathf.Sin(a)), e.y + e.h - 100 + 48 * Mathf.Cos(a) - 14); }
        static void Limb(Vector2 a, ref Vector2 to, float l1, float l2, int side, out float r1, out float r2, out Vector2 joint)
        {
            var d = to - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .05f, l1 + l2 - .01f); if (d.sqrMagnitude < 1e-4f) d = Vector2.down; d = d.normalized * L; to = a + d; float ang = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg, q = Mathf.Acos(Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2 * l1 * L), -1, 1)) * Mathf.Rad2Deg; r1 = ang + side * q; joint = a + Rot(Vector2.down * l1, r1); var e = to - joint; r2 = Mathf.Atan2(e.x, -e.y) * Mathf.Rad2Deg;
        }
        static void Put(Twin t, string n, Vector2 p, float r) { var q = t.part[n]; q.localPosition = p; q.localRotation = Quaternion.Euler(0, 0, r); } static void Show(Twin t, string n, bool on) => t.part[n].GetComponent<Renderer>().enabled = on;

        protected override void Draw(float dt)
        {
            if (twins.Length == 0) return; float b0 = b.x, p0 = px; px = 0; b.x = 1; float a = shownAt; px = p0; b.x = b0;
            foreach (var t in twins)
            {
                float X = Lerp(t.px, t.x, a), Y = Lerp(t.py, t.y, a), R = Lerp(t.prot, t.rot, a); t.node.gameObject.SetActive(!t.hidden); t.node.position = U.W(X + t.w / 2, Y + t.h); t.node.localScale = Vector3.one * t.size; t.turn = Mathf.MoveTowards(t.turn, -t.facing, dt * 12); float fl = Abs(t.turn) < .2f ? .2f * (t.turn < 0 ? -1 : 1) : t.turn; if (mode == "dying") t.node.position += new Vector3(U.Rand(-.06f, .06f), 0, 0);
                t.flip.localScale = new Vector3(fl * (1 + t.sq), 1 - t.sq, 1); float mid = t.h / 64, z = -R * Mathf.Rad2Deg; var c = Rot(new Vector2(0, mid), z); t.flip.localPosition = new Vector3(-c.x, mid - c.y, 0); t.flip.localRotation = Quaternion.Euler(0, 0, z); if (t.hidden) { DrawWake(t); continue; }
                t.rig.tele = t.tele; t.rig.shut = mode is "dormant" or "dying" || t.open > .5f; var see = new Vector2(Clamp((bead.cx - t.cx) / 160, -1, 1) * (fl > 0 ? 1 : -1), Clamp((t.cy - bead.cy) / 160, -1, 1)); t.rig.look = Vector2.Lerp(t.rig.look, see, U.Damp(6, dt)); t.rig.Pose(dt); t.rig.Paint(t.flash > 0 ? Art.Flash : null); Tone(t); if (t.ash) DrawAsh(t); else DrawEmber(t, dt); DrawWake(t);
            }
            disc.enabled = fringe.enabled = wheel != null; if (wheel != null) { var p = U.W(Lerp(wheel.px, wheel.x, a), Lerp(wheel.py, wheel.y, a)); float r = -Lerp(wheel.pang, wheel.ang, a) * Mathf.Rad2Deg; disc.transform.position = fringe.transform.position = p; disc.transform.localRotation = Quaternion.Euler(0, 0, r); fringe.transform.localRotation = Quaternion.Euler(0, 0, r * .8f); if (Abs(wheel.vx) > 60) fringe.flipX = wheel.vx > 0; fringe.transform.localScale = Vector3.one * (.86f + .05f * Sin(age * 23)); disc.sharedMaterial = flashT > 0 ? Art.Flash : Art.Lit; }
            lane.enabled = laneT > 0; if (lane.enabled) { float k = Min(1, (laneMax - laneT) * 12) * Mathf.Clamp01(laneT / .14f); lane.widthMultiplier = 2.5f * k * (1 + .06f * Sin(age * 50)); laneMat.mainTextureOffset = new Vector2(-age * 3.2f, 0); } wakeMat.mainTextureOffset = new Vector2(age * 1.5f, 0);
        }
        /// A shadow is the same puppet with the light taken off it, behind everything. A candle that has gone out is only grey.
        void Tone(Twin t)
        {
            float key = t.shade * 100 + t.outK; if (key == t.seen) return; t.seen = key; var c = Color.Lerp(Color.white, new Color(.05f, .03f, .06f, 1), t.shade); if (t.outK > 0) c = Color.Lerp(c, new Color(.36f, .34f, .42f), t.outK); t.rig.Tint(c); var sg = t.rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); if (sg) sg.sortingOrder = t.shade > .5f ? Art.Back + 13 : t.outK > .5f ? Art.Actor - 2 : Art.Actor + (t.ash ? 3 : 1);
        }
        /// How far between two sim steps this frame falls, read off the base's own interpolation.
        float shownAt => Shown(renderA).x; float renderA; public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); }
        void DrawWake(Twin t) { t.wake.positionCount = t.path.Count < 2 ? 0 : t.path.Count; for (int i = 0; i < t.wake.positionCount; i++) t.wake.SetPosition(i, t.path[i]); }

        void DrawAsh(Twin t)
        {
            var z = t.pz; float T = age, br = Sin(T * 2.6f) * .03f, lean = z[0], drop = z[1] + br; Vector2 H0 = new Vector2(0, 1.94f), hip = new Vector2(0, 1.94f - drop), neck = new Vector2(0, 3.56f); Vector2 Tor(Vector2 p) => Rot(p - H0, lean) + hip; float nod = z[10] + (t.open > .5f ? Sin(T * 5) * 5 : 0); Vector2 Head(Vector2 p) => Tor(Rot(p - neck, nod) + neck);
            for (int i = 1; i < 3; i++) { bool near = i == 2; var h = hip + new Vector2(near ? -.07f : .1f, 0); var foot = new Vector2(near ? -z[2] : -z[3], near ? z[4] : z[5]); var to = foot; Limb(h, ref to, 1.06f, 1.1f, -1, out _, out var r, out _); to = foot + Vector2.up * .42f * Max(0, Mathf.Sin(r * Mathf.Deg2Rad)); Limb(h, ref to, 1.06f, 1.1f, -1, out var r1, out var r2, out var knee); if (!t.air && knee.y < .2f) { r1 = -Mathf.Acos(Mathf.Clamp01((h.y - .2f) / 1.06f)) * Mathf.Rad2Deg; knee = h + Rot(Vector2.down * 1.06f, r1); r2 = foot.x > knee.x ? 104 : -40; } Put(t, "thigh" + i, h, r1); Put(t, "shin" + i, knee, r2); }
            foreach (var n in new[] { "torso", "mantle" }) Put(t, n, Tor(n == "torso" ? H0 : new Vector2(0, 3.375f)), lean); foreach (var n in new[] { "hood", "mask", "crack", "eye.glow", "eye.flame", "smoke" }) { var q = t.part[n]; Put(t, n, Head(q.localPosition), lean + nod + (n == "smoke" ? q.localEulerAngles.z - lean * .6f : 0)); }
            var cp = Tor(new Vector2(.12f, 3.41f)); float cr = z[9] + lean * .25f + Sin(T * 1.9f) * 2 + (t.trailOn ? Sin(T * 26) * 4 : 0), reach = 3.36f * Mathf.Cos((cr + 12) * Mathf.Deg2Rad); Put(t, "cape", cp, cr); t.part["cape"].localScale = new Vector3(1, t.air ? 1 : Mathf.Clamp((cp.y - .03f) / Max(.4f, reach), .45f, 1), 1); Put(t, "arm2", Tor(new Vector2(.21f, 3.17f)), -z[11]);
            var sh = Tor(new Vector2(-.19f, 3.16f)); var fist = sh + new Vector2(-z[6], z[7] + br); Limb(sh, ref fist, .74f, .8f, 1, out var u, out var f, out var el); Put(t, "upper", sh, u); Put(t, "fore", el, f); float bl = z[8] + (t.tele > 0 ? Sin(T * 44) * 1.2f : 0), dn = -Mathf.Sin(bl * Mathf.Deg2Rad), len = t.air || dn < .03f ? 1 : Mathf.Clamp((fist.y + .12f) / (4.22f * dn), .3f, 1); foreach (var n in new[] { "blade", "burn.flame" }) { Put(t, n, fist, -bl); t.part[n].localScale = new Vector3(len, 1, 1); }
            bool lit = phase > 1 && mode != "dormant" && t.shade < .5f; Show(t, "burn.flame", lit && dim > .1f); t.part["burn.flame"].localScale = new Vector3(len, (Mathf.Cos(bl * Mathf.Deg2Rad) < -.1f ? -1 : 1) * (.8f + .2f * Sin(T * 17) + (t.tele > 0 ? .3f : 0)) * dim, 1); Show(t, "crack", phase > 2); if (band == null) { band = Art.Put(t.part["blade"], Art_ + "band", -1, new Vector2(-.1f, 0), .42f); } if (band.enabled != (rung && !hoopAt.HasValue)) band.enabled = !band.enabled; var eye = t.part["eye.glow"].GetComponent<SpriteRenderer>(); eye.color = Color.white.A((mode == "dormant" ? .15f : t.open > .5f ? .3f : t.tele > 0 ? 1 : .7f) * dim * (1 - t.shade * .72f)); t.part["eye.flame"].GetComponent<SpriteRenderer>().color = Color.white; if (t.flash > 0) eye.sharedMaterial = Art.Unlit; t.lamp.intensity = (widow ? 1.5f : lit ? .75f : .4f) * dim * (1 - t.shade * .9f); if (widow) t.lamp.pointLightOuterRadius = 10; foreach (var h in held) h.enabled = t.pose == "throw";
        }
        void DrawEmber(Twin t, float dt)
        {
            var z = t.pz; float T = age, lift = z[7] + (mode == "dormant" || t.open > .5f ? 0 : Sin(T * 2.4f) * .05f + .04f), k = 1 - z[1], lean = z[0], sun = z[5], fire = dim * (1 - t.outK) * (t.open > .5f ? .55f : 1) * (t.tele > 0 ? 1.25f : 1) * (phase > 1 ? 1.2f : 1) * (1 + sun * .35f); Vector2 W0 = new Vector2(0, 2.8f), waist = Rot(new Vector2(0, 2.8f * k), lean * .3f) + Vector2.up * lift, neck = new Vector2(-.06f, 3.56f); Vector2 Up(Vector2 p) => Rot(p - W0, lean) + waist; float nod = z[4] + (t.open > .5f ? Sin(T * 5) * 4 : 0); Vector2 Head(Vector2 p) => Up(Rot(p - neck, nod) + neck);
            Put(t, "robe", Vector2.up * lift, lean * .3f + Sin(T * 1.7f) * 1.2f); t.part["robe"].localScale = new Vector3(1 + z[1] * .45f, k, 1); foreach (var n in new[] { "hemback.flame", "hem.flame" }) { bool bk = n[3] == 'b'; Put(t, n, Vector2.up * (lift + .02f), 0); t.part[n].localScale = new Vector3((1 + z[1] * .45f) * (Mathf.FloorToInt(T * 9 + (bk ? .5f : 0)) % 2 == 0 ? 1 : -1), Max(.05f, (.85f + .2f * Sin(T * (bk ? 13 : 16))) * fire * (t.air || t.hoverC > 8 ? 1.4f : 1)), 1); }
            foreach (var n in new[] { "collar", "wax" }) Put(t, n, Up(new Vector2(0, 3.475f)), lean); foreach (var n in new[] { "veil", "mask", "eyes", "crack", "crown" }) Put(t, n, Head(neck), lean + nod); Put(t, "halo", Head(new Vector2(-.125f, 3.5f)), lean + nod * .5f); t.part["halo"].localScale = Vector3.one * (1 + sun * .15f + (t.tele > 0 ? .04f * Sin(T * 30) : 0)); Show(t, "eyes", z[6] > .5f && t.open < .5f); Show(t, "halo", !rung); foreach (var n in new[] { "hem.flame", "hemback.flame", "bowl1.flame", "bowl2.flame", "c1.flame", "c2.flame", "c3.flame", "c4.flame", "c5.flame" }) Show(t, n, fire > .03f); Show(t, "crack", phase > 2);
            for (int i = 1; i < 6; i++) { string n = "c" + i + ".flame"; var q = t.part[n]; Put(t, n, Head(q.localPosition), q.localEulerAngles.z + (lean + nod) * .4f + Sin(T * 7 + i) * 5); float s = (i == 1 ? 1.2f : i > 3 ? 1 : .85f) * (.55f + .45f * fire); q.localScale = new Vector3(s, Max(.05f, s * (.9f + .16f * Sin(T * 15 + i * 2)) * fire), 1); }
            Hand("sleeve", "bowl1", new Vector2(-.3625f, 3.2875f), -z[2]); Hand("bsleeve", "bowl2", new Vector2(.325f, 3.2875f), z[3]); void Hand(string sl, string bw, Vector2 at, float r) { var s = Up(at); r += Sin(T * 2.1f + at.x * 4) * 2; Put(t, sl, s, r); var h = s + Rot(Vector2.down * 1.66f, r); if (!t.air) h.y = Max(h.y, .42f); Put(t, bw, h, -r * .08f); Put(t, bw + ".flame", h + Vector2.up * .02f, Sin(T * 6 + at.x) * 5); t.part[bw + ".flame"].localScale = new Vector3(.6f + .4f * fire, Max(.05f, fire * (.95f + .14f * Sin(T * 17 + at.x * 9))), 1); }
            Show(t, "corona.flame", sun > .03f); Put(t, "corona.flame", new Vector2(0, 2.5f), T * 14); t.part["corona.flame"].localScale = Vector3.one * sun * (.95f + .04f * Sin(T * 9)); t.lamp.intensity = (.85f * fire + sun * .8f) + Sin(T * 13) * .04f; t.lamp.pointLightOuterRadius = 8 + sun * 7;
        }
    }
}
