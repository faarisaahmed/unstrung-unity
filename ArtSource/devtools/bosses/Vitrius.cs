using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Glassblower. A tall hooded wedge of a man who works the room like a gather of glass: every breath through his pipe shapes a bell,
    /// a blade or a storm of shards, and his own chest is the last vessel, with the real bead kept molten inside it. Between works he leans on the pipe like a pike.
    [BossId("vitrius")]
    public class Vitrius : Boss
    {
        const float Rest = -.12f, Short = 150, Long = 215; static readonly Color Hot = Palette.Css("#ffb347"), Glass = Palette.Css("#cfeee4"), White = Palette.Css("#fff1c8");
        // pose: what it is, easing toward what is asked. Pipe angle 0 is straight ahead, + down; lengths in sim px, lean in degrees (+ forward)
        float pipe = Rest, pipeC = Rest, len = Short, lenC = Short, gob, gobC, raise, raiseC, crouch, crouchC, kneel, kneelC, lean, leanC, open, openC, glow, glowC, flare, flareC, blow, puff, carry, carryC, stepPh, nod, nodC, elbow = 1; bool walking, snap, broken;
        class Beam { public float ang; public bool on, core; public Vector2 o, e; } Beam beam;
        class Orbit { public float cx, cy, R, vR, ang, vr; public readonly List<KeyValuePair<Shot, float>> items = new List<KeyValuePair<Shot, float>>(); } Orbit orbit;
        class Decal { public SpriteRenderer r; public float t, max; public Action<Decal, float> tick; } readonly List<Decal> decals = new List<Decal>();
        readonly LineRenderer stream, arc; readonly SpriteRenderer splat, muzzle; readonly UnityEngine.Rendering.Universal.Light2D lamp; readonly List<Vector3> trail = new List<Vector3>(); readonly Material hotMat; readonly Vector2[] joints = new Vector2[6];

        public Vitrius(Game g, Marker m) : base(g, m, new BossCfg { id = "vitrius", music = "boss_keeper", w = 150, h = 220, stagger = 75, staggerWindow = 2.6f, staggerTime = 1.6f, glints = 260, introTime = 2.6f, warn = Css("#ffce96") })
        {
            if (dead) return; trigger = new Box(cx - 420, arena.y, 840, arena.h); hotMat = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/vitrius.stream") }; hotMat.mainTexture.wrapMode = TextureWrapMode.Repeat;
            stream = Art.Thread(g.actors, .5f, Art.Actor + 12); arc = Art.Thread(g.actors, .5f, Art.Actor - 1); foreach (var l in new[] { stream, arc }) { l.sharedMaterial = hotMat; l.textureScale = new Vector2(.24f, 1); l.enabled = false; } stream.positionCount = 2; stream.numCapVertices = 6; arc.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .05f));
            if (rig != null) foreach (var q in rig.root.GetComponentsInChildren<SpriteRenderer>()) parts[q.name.Substring("boss/vitrius.".Length)] = q;
            splat = Art.Put(g.actors, "boss/vitrius.splat.flame", Art.Actor + 13, default, 1, 0, false); muzzle = Art.Put(g.actors, "boss/vitrius.splat.flame", Art.Actor + 13, default, 1, 0, false); splat.enabled = muzzle.enabled = false; lamp = Art.Lamp(body, Css("#ffae5a"), .8f, 9, new Vector2(-.1f, 3.9f));
        }
        /// Its parts by name, looked up once: asking the rig by name dozens of times a frame is slow.
        readonly Dictionary<string, SpriteRenderer> parts = new Dictionary<string, SpriteRenderer>(); Transform P(string n) => parts[n].transform;
        public override void Gone() { foreach (var q in new Component[] { stream, arc, splat, muzzle }) if (q) Kit.Kill(q.gameObject); foreach (var d in decals) if (d.r) Kit.Kill(d.r.gameObject); decals.Clear(); }

        // ================================================================= body. "Art" space: tiles, feet at 0,0, y up, facing left.
        float F => speedMul / 60; float GY => groundY; float Drop => crouchC * .75f + kneelC * 1.44f; float Lo => arena.x; float Hi => arena.x + arena.w; float Rec(float t) => t * (phase >= 3 ? .78f : phase == 2 ? .9f : 1); float Front(float off, float W) => facing > 0 ? cx + off : cx - off - W;
        static readonly Vector2 Hip = new Vector2(0, 3.1f), Neck = new Vector2(-.1f, 5.7f), Mouth = new Vector2(-.79f, 6.28f), Fists = new Vector2(-1.95f, 5.05f), Core = new Vector2(-.05f, 4.58f), Butt = new Vector2(-2.25f, .22f); const float Skull = .9f, Pike = -1.28f;
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        Vector2 Torso(Vector2 p) => Rot(p - Hip, leanC) + Hip + Vector2.down * Drop; Vector2 Head(Vector2 p) => Torso(Rot(p - Neck, nodC) + Neck); Vector2 Sim(Vector2 p) => new Vector2(cx - facing * p.x * 32, GY - p.y * 32);
        // the pipe: at his lips to blow, in both fists to swing, and otherwise stood on its butt beside him
        float Ang => Lerp(pipeC, Pike, carryC); Vector2 PivotArt => Vector2.Lerp(Vector2.Lerp(Head(Mouth), Torso(Fists), gobC), Butt, carryC); static Vector2 Dir(float a) => new Vector2(-Cos(a), -Sin(a)); Vector2 Pivot => Sim(PivotArt); Vector2 Tip => Sim(PivotArt + Dir(Ang) * Len / 32); float Len { get { float s = Sin(Ang), L = Lerp(lenC, 232, carryC); return s > .05f ? Min(L, Max(40, (PivotArt.y * 32 - 34) / s)) : L; } } Vector2 CorePos => Sim(Torso(Core));
        float GobR => 8 + glowC * 4 + blow * 7 + gobC * 19 + Sin(age * 6) * .8f; float WorldAng(float a) => facing > 0 ? a : PI - a;
        protected override Box BodyBox() { float L = Drop * 32; return new Box(cx - 48, GY - 236 + L, 96, 236 - L); }
        protected override bool Solid => !stunned && openC < .4f && !(beam != null && beam.core);   // the only shelter from the heart is between his feet, so they are safe then
        protected override IEnumerable<Box> Shape()
        {
            Box At(Vector2 p, float W, float H) { var q = Sim(p); return new Box(q.x - W / 2, q.y - H / 2, W, H); }
            yield return At(Head(new Vector2(-.42f, 6.72f)), 48, 58); yield return At(Torso(new Vector2(0, 5.25f)), 92, 42); yield return At(Torso(new Vector2(0, 4.25f)), 60, 40); yield return At(Torso(new Vector2(0, 3.2f)), 44, 36);
            for (int i = 0; i < 6; i += 3) for (int k = 0; k < 2; k++) { yield return At(Vector2.Lerp(joints[i + k], joints[i + k + 1], .3f), 24, 28); yield return At(Vector2.Lerp(joints[i + k], joints[i + k + 1], .8f), 22, 28); }
        }

        void Animate(float dt)
        {
            void E(ref float v, float to, float r) => v += (to - v) * U.Damp(r, dt); if (snap) pipeC = pipe; else E(ref pipeC, pipe, 7); carry = stunned || gob < .1f && pipe == Rest && beam == null && raise < .1f && !snap && mode != "dying" ? 1 : 0; E(ref carryC, carry, carry > 0 ? 6 : 13); E(ref lenC, len, 8); E(ref gobC, gob, 7); E(ref raiseC, raise, 9); E(ref crouchC, crouch, 10); E(ref glowC, glow, 6); E(ref openC, open, 8); E(ref kneelC, stunned ? 1 : kneel, 9); E(ref leanC, stunned ? 9 : lean, 9); E(ref flareC, flare, 7); E(ref nodC, stunned ? 12 : nod, 8);
            blow = Max(0, blow - dt * 3); puff = Max(0, puff - dt * 2); if (walking) { int was = Mathf.FloorToInt(stepPh / PI); stepPh += dt * 7 * speedMul; if (Mathf.FloorToInt(stepPh / PI) != was) { Shake(2.5f, .12f); Sfx("land", .8f, .7f); fx.Dust(cx + Rand(-40, 40), GY, 5, look.dust, 120); } } else stepPh *= .9f;
            for (int i = decals.Count - 1; i >= 0; i--) { var d = decals[i]; d.t += dt * speedMul; if (d.t >= d.max || !d.r) { if (d.r) Kit.Kill(d.r.gameObject); decals.RemoveAt(i); } else d.tick(d, d.t / d.max); }
        }
        Decal Mark(string art, int order, float X, float Y, float life, bool lit, Action<Decal, float> tick) { var d = new Decal { r = Art.Put(g.actors, art, order, U.W(X, Y), 1, 0, lit), max = life, tick = tick }; decals.Add(d); tick(d, 0); return d; }
        Shot Shard(float X, float Y, float VX, float VY, Opt o) { o.art = "boss/vitrius.shard"; o.color = "#ff9040"; var s = Fire(X, Y, VX, VY, o); foreach (var q in s.tr.GetComponentsInChildren<SpriteRenderer>()) if (q.name == o.art) q.color = Color.white; s.tr.localScale = Vector3.one * 1.7f; return s; }
        void Pose0() { walking = false; raise = crouch = kneel = lean = open = gob = flare = nod = 0; pipe = Rest; len = Short; }

        protected override void Idle(float dt) { kneel = .95f; lean = 9; nod = 18; pipe = Rest; glow = .5f + .3f * Sin(anim * 1.7f); if (Sin(anim * 1.3f) > .97f) blow = .6f; }
        protected override void OnStart() { glow = 1; }
        protected override void IntroUpdate(float dt, float t)
        {
            if (t < .5f) return; if (t < 1.9f) { kneel = lean = nod = 0; raise = 1; pipe = -1.2f; flare = .8f; puff = 1; lean = -5; nod = -8; if (t - dt < .6f && t >= .6f) { Shake(9, .9f); Sfx("glassHit"); Sfx("bossRoar", 1.3f, .8f); g.cam.Punch(1); var c = CorePos; fx.Ring(c.x, c.y, 30, 380, .8f, Hot); } if (t > .6f && t < 1.3f) { var c = Tip; fx.Spark(c.x, c.y, 2, Hot, 420); } }
            else { raise = lean = nod = flare = 0; pipe = Rest; }
        }
        public override void Step(float dt)
        {
            base.Step(dt); if (mode == "fight") return; if (mode == "dying") { flare = Min(1.6f, flare + dt); if (Rnd() < .6f) { var c = CorePos; fx.Bits(c.x + Rand(-50, 50), c.y + Rand(-50, 50), 1, Rnd() < .5f ? Glass : Hot, 340); fx.Spark(c.x, c.y, 2, White, 520); } } if (mode != "intro" || introT < 9) Animate(dt);
        }
        protected override void Think(float dt)
        {
            Animate(dt); if (Rnd() < .06f + glowC * .16f) { var t = Tip; fx.Spark(t.x, t.y + 6, 1, Hot, 120, 1.57f, .6f, .16f, .5f); } if (Rnd() < .2f) fx.Spark(cx + Rand(-70, 70), GY - 180 + Drop * 32, 1, Hot, 90, -1.57f, .8f, .09f, .9f); if (broken && Rnd() < .3f) { var c = CorePos; fx.Spark(c.x + Rand(-34, 34), c.y + Rand(-30, 20), 1, White, 120, -1.57f, 1.5f, .12f, .5f); }
            if (beam != null)
            {   // from the pipe, or in phase 3 from the bare heart
                beam.o = beam.core ? CorePos : Tip; beam.e = RayEnd(beam.o, beam.ang); if (beam.on)
                {
                    var hb = bead.m.b; if (SegHits(beam.o, beam.e, new Box(hb.x - 8, hb.y - 8, hb.w + 16, hb.h + 16))) hits.Add(hb); foreach (var e in g.ents) if (e is GlassBell q && !q.dead && q.Standing && SegHits(beam.o, beam.e, q.Rect())) { q.Shatter(); break; }
                    if (Rnd() < .8f) fx.Spark(beam.e.x, beam.e.y, 2, Rnd() < .5f ? Hot : White, 380, beam.ang + PI, 2, .15f, .4f);
                }
            }
            if (orbit != null)
            {
                var O = orbit; O.ang += O.vr * dt; O.R += O.vR * dt; bool any = false; foreach (var it in O.items)
                {
                    var p = it.Key; if (p.dead) continue; float a = it.Value + O.ang, X = O.cx + Cos(a) * O.R, Y = O.cy + Sin(a) * O.R; if (O.vR > 0 && (Y > GY - 6 || X < Lo - 20 || X > Hi + 20 || Y < arena.y - 20)) { p.dead = true; continue; }
                    any = true; p.vx = -Sin(a) * O.vr * O.R + Cos(a) * O.vR; p.vy = Cos(a) * O.vr * O.R + Sin(a) * O.vR; p.x = X - p.r - p.vx * dt; p.y = Y - p.r - p.vy * dt;   // the shot adds its own step
                }
                if (!any) orbit = null;
            }
        }
        Vector2 RayEnd(Vector2 o, float a) { float dx = Cos(a), dy = Sin(a), t = 4000; if (dx > 1e-5f) t = Min(t, (Hi - o.x) / dx); else if (dx < -1e-5f) t = Min(t, (Lo - o.x) / dx); if (dy > 1e-5f) t = Min(t, (GY - o.y) / dy); else if (dy < -1e-5f) t = Min(t, (arena.y - o.y) / dy); t = Max(0, t); return new Vector2(o.x + dx * t, o.y + dy * t); }
        static bool SegHits(Vector2 a, Vector2 b, Box r)
        {
            float t0 = 0, t1 = 1, dx = b.x - a.x, dy = b.y - a.y; bool Clip(float p, float q) { if (p == 0) return q >= 0; float t = q / p; if (p < 0) { if (t > t1) return false; if (t > t0) t0 = t; } else { if (t < t0) return false; if (t < t1) t1 = t; } return true; }
            return Clip(-dx, a.x - r.x) && Clip(dx, r.x + r.w - a.x) && Clip(-dy, a.y - r.y) && Clip(dy, r.y + r.h - a.y);
        }
        protected override void OnInterrupt()
        {
            beam = null; snap = noStagger = false; Pose0(); tele = 0; if (orbit != null && orbit.vR == 0) { foreach (var it in orbit.items) it.Key.dead = true; orbit = null; } foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly && !(e is GlassBell)) z.dead = true; foreach (var d in decals) d.t = Max(d.t, d.max - .1f);
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("mace", Mace, d < 300 ? 4 : .3f); yield return new Attack("bell", Bell, 2.2f); yield return new Attack("beam", BeamSweep, d > 220 ? 2.4f : 1); yield return new Attack("rain", Rain, 1.8f);
            yield return new Attack("vessel", Vessel, 2.2f, () => phase >= 2); yield return new Attack("heart", HeartArc, 1.5f, () => phase >= 3); yield return new Attack("stride", Stride, d > 520 ? 1.8f : d < 110 ? 1.4f : 0);
        }
        IEnumerator Stride()
        {   // only to reposition: into mace range, or out of a corner
            float mid = Lo + arena.w / 2; bool close = DistX() < 110; float want = Clamp(close ? (bead.cx < mid ? bead.cx + 260 : bead.cx - 260) : bead.cx - DirTo() * 200, Lo + w / 2 + 8, Hi - w / 2 - 8), sp = phase >= 3 ? 170 : 130;
            lean = 5; for (float t = 0; t < 1.6f && Abs(want - cx) >= 10; t += 1 / 60f) { facing = want > cx ? 1 : -1; vx = facing * sp * speedMul; walking = true; yield return null; } vx = 0; walking = false; lean = 0; FacePlayer(); if (!close && DistX() < 300) Chain("mace"); yield return Rec(.2f);
        }
        IEnumerator Swing(float to, float T, bool drive = false) { float from = pipeC; snap = true; for (float t = 0; t <= T; t += F) { float k = Min(1, t / T); pipe = from + (to - from) * (drive ? k * k : k * k * (3 - 2 * k)); yield return null; } pipe = to; yield return null; snap = false; }

        IEnumerator Mace()
        {   // a gob of molten glass swung like a mace: a slam, a rising scoop that catches jumpers, and in phase 2 a held whirl
            FacePlayer(); len = Long; gob = 1; glow = 1; pipe = -2.3f; lean = -8; nod = 4; tele = .55f; Sfx("charge"); float sx0 = Front(70, 230); Warn(sx0, GY - 48, 230, 48, .62f); yield return .62f;
            crouch = 1; lean = 13; yield return Swing(.46f, .13f, true); Sfx("slam", 1.3f); Sfx("glassHit"); Shake(9, .35f); g.cam.Kick(0, 5); g.HitStop(.04f); Zone(sx0, GY - 48, 230, 48, .12f); Zone(sx0, GY - 26, 230, 26, .32f); Splash(sx0 + 115, 230, .4f); var tip = Tip; fx.Spark(tip.x, GY - 6, 24, Hot, 620, -1.57f, 2, .2f, .45f); fx.Dust(tip.x, GY, 10, look.dust, 260); yield return .22f;
            FacePlayer(); float ux = Front(36, 230); Warn(ux, GY - 340, 230, 280, .55f); tele = .55f; crouch = .8f; lean = 9; yield return .55f;
            crouch = 0; lean = -6; Sfx("whip", 1.3f); Zone(ux, GY - 340, 230, 280, .15f); yield return Swing(-1.75f, .17f);
            if (phase >= 2)
            {   // held overhead ... wait for it
                yield return .02f; float R = Long + 26; var pv = Pivot; WarnCircle(pv.x, pv.y, R, 1); tele = 1; puff = 1; Sfx("warn"); lean = -2; for (float t = 0; t < 1; t += F) { pipe = -1.75f + Sin(t * 30) * .04f; yield return null; }
                Sfx("whip", 1.4f, .85f); snap = true; const float T = .5f; Warn(Front(70, 200), GY - 40, 200, 40, T + .22f); for (float t = 0; t <= T; t += F) { pipe = -1.75f + TAU * t / T; pipeC = pipe; var q = Tip; float r = GobR + 6; hits.Add(new Box(q.x - r, q.y - r, r * 2, r * 2)); if (Rnd() < .6f) fx.Spark(q.x, q.y, 1, Hot, 200); yield return null; }
                pipe = pipeC = -1.75f; yield return .12f; crouch = 1; lean = 13; yield return Swing(.46f, .1f, true); Shake(8); Sfx("slam", 1.2f); float bx = Front(70, 200); Zone(bx, GY - 40, 200, 40, .12f); Splash(bx + 100, 200, .4f);
            }
            else { crouch = 1; lean = 13; yield return Swing(.46f, .25f); Sfx("land", 1.2f, .7f); Shake(3); }
            // the gob has set to the floor: he has to wrench it free
            open = 1; nod = 8; for (float t = 0, T = Rec(1); t < T; t += F) { lean = 12 + Sin(t * 26) * 2.4f; yield return null; } fx.Bits(Tip.x, GY - 8, 8, Glass, 300); Sfx("clink"); Pose0(); yield return .2f; if (phase >= 3 && DistX() > 300 && Rnd() < .5f) Chain("rain");
        }
        void Splash(float X, float W, float life) => Mark("boss/vitrius.splash.flame", Art.Actor + 9, X, GY + 2, life, false, (d, k) => { float up = Mathf.Clamp01(d.t / .07f) * Mathf.Clamp01((d.max - d.t) / .2f); d.r.transform.localScale = new Vector3(W / 32 / 7.3f, (.25f + .8f * up) * (1 + Sin(d.t * 40) * .06f), 1); d.r.color = Color.white.A(Mathf.Clamp01((d.max - d.t) / .12f)); });

        IEnumerator Bell()
        {
            FacePlayer(); pipe = -.75f; glow = 1; puff = 1; lean = -5; nod = -4; tele = .5f; Sfx("charge"); yield return .45f; float lo = Lo + 80, hi = Hi - 80; var xs = new List<float> { Clamp(bead.cx, lo, hi) }; if (phase >= 2) foreach (int d in new[] { -1, 1 }) { float X = Clamp(bead.cx + d * 210, lo, hi); if (Abs(X - xs[0]) > 140) xs.Add(X); }
            for (int i = 0; i < xs.Count; i++) { blow = puff = 1; lean = 5; Sfx("spit", 1.2f); var t = Tip; var q = (GlassBell)g.Add(new GlassBell(g, this, t.x, t.y, xs[i], .5f + i * .12f, .5f, 2.6f + (xs.Count - i) * .15f)); Warn(xs[i] - 56, GY - 96, 112, 96, q.DropIn * speedMul); fx.Ring(t.x, t.y, 4, 40, .25f, Hot); yield return .22f; }
            glow = .3f; lean = 0; nod = 0; pipe = Rest; yield return 1f; if (phase >= 2 && Rnd() < .7f) { Chain("beam"); yield return .1f; yield break; }
            open = 1; crouch = .7f; nod = 10; pipe = .5f; yield return Rec(.8f); Pose0();   // catching his breath
        }

        IEnumerator BeamSweep()
        {
            FacePlayer(); int v = phase > 1 ? 2 : Rnd() < .5f ? 0 : 1; crouch = .6f; puff = 1; glow = 1; float Hp = Mouth.y * 32 - .45f * 32, up = -.85f, mid = Atan2(Hp - 95, 1150), low = Atan2(Hp, 300), a0 = v == 1 ? mid : up, a1 = v == 1 ? low : mid; pipe = a0; tele = .7f; Sfx("warn");
            beam = new Beam { ang = WorldAng(a0) }; var pv = new Vector2(cx - facing * Mouth.x * 32, GY - Hp); foreach (float a in v == 2 ? new[] { a0, low } : new[] { a0, a1 }) { var e = RayEnd(pv, WorldAng(a)); WarnLine(pv.x, pv.y, e.x, e.y, 22, .7f); } for (float t = 0; t < .7f; t += F) { beam.ang = WorldAng(pipeC); yield return null; }
            pipe = pipeC = a0; beam.ang = WorldAng(a0); beam.on = true; Sfx("laser", 1.2f); Shake(4); lean = -3; yield return Sweep(a0, a1, .9f); if (v == 2) { Sfx("warn"); yield return .3f; Sfx("laser", 1.2f, 1.1f); yield return Sweep(a1, low, phase >= 3 ? .65f : .8f); }
            yield return .12f; beam = null; glow = .2f; crouch = .8f; lean = 9; nod = 10; pipe = .5f; open = 1; for (float t = 0, T = Rec(.95f); t < T; t += F) { if (Rnd() < .25f) { var q = Tip; fx.Fluff(q.x, q.y, 1, Palette.Bone, 70, -1.57f, .8f, .35f, .9f); } yield return null; } Pose0(); yield return .15f;   // the pipe has to cool
        }
        IEnumerator Sweep(float a0, float a1, float T) { snap = true; for (float t = 0; t <= T; t += F) { float k = Min(1, t / T); pipe = pipeC = a0 + (a1 - a0) * (k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k)); if (beam != null) beam.ang = WorldAng(pipe); if (Rnd() < .3f) Shake(2, .1f); yield return null; } snap = false; }

        IEnumerator Rain()
        {   // cullet: blown up through the roof, it comes down in ranks, and the second rank falls in the gaps of the first
            FacePlayer(); pipe = -1.4f; glow = 1; crouch = .5f; nod = -14; puff = 1; tele = .6f; Sfx("charge"); yield return .6f; var t = Tip; blow = 1; crouch = 0; lean = -3; Sfx("burst", 1.3f); Shake(5); fx.Spark(t.x, t.y, 34, Hot, 1100, -1.57f, .6f, .2f, .6f); fx.Bits(t.x, t.y, 12, Glass, 700, -1.57f, .5f);
            int waves = phase >= 2 ? 2 : 1; float S = phase >= 3 ? 124 : 140, anchor = bead.cx, a0 = Lo + 24, a1 = Hi - 24; bool stick = phase >= 3; for (int q = 0; q < waves; q++)
            {
                var xs = new List<float>(); for (float X = anchor - Mathf.Floor((anchor - a0) / S) * S; X <= a1; X += S) xs.Add(X); foreach (var X in xs) { float top = room.CeilingAbove(X, GY - 40); Warn(X - 12, top, 24, GY - top, .85f); Mark("boss/vitrius.shard", Art.Actor + 7, X, top, .85f, true, (d, k) => { d.r.transform.localScale = new Vector3(.35f + k * .75f, .7f + k * .2f, 1); d.r.transform.position = U.W(X + Sin(d.t * 60) * k * 1.5f, top + 6 + k * 18); d.r.transform.rotation = Quaternion.Euler(0, 0, -90); }); }
                yield return .85f; Sfx("drop"); foreach (var X in xs) Shard(X, room.CeilingAbove(X, GY - 40) + 22, 0, 650, new Opt { r = 9, gravity = 1800, life = 2, stick = stick, stickLife = 3.2f, pogo = stick ? "break" : "" }); anchor += S / 2; if (q < waves - 1) yield return .15f;
            }
            Pose0(); glow = .2f; open = 1; yield return Rec(.75f); open = 0; if (phase >= 2 && DistX() < 260) Chain("mace");
        }

        IEnumerator Vessel()
        {   // spins the glass out into a ring round himself with two gaps; it turns as it spreads across the room
            FacePlayer(); pipe = -1.57f; raise = 1; glow = 1; puff = 1; nod = -6; tele = .95f; Sfx("charge"); var c = CorePos; float gap = Rand(0, TAU); var O = orbit = new Orbit { cx = c.x, cy = c.y - 10, R = 40, vr = 2.2f * DirTo() }; WarnCircle(c.x, c.y - 10, 122, .6f); const int n = 18;
            for (int i = 0; i < n; i++) { float a = i * TAU / n; if (Abs(Cos((a - gap) / 1f)) > Cos(.5f)) continue; var p = Shard(c.x, c.y, 0, 0, new Opt { r = 8, life = 9, ignoreWalls = true, noScale = true, pierce = true }); O.items.Add(new KeyValuePair<Shot, float>(p, a)); }
            for (float t = 0; t < .95f; t += F) { float k = Min(1, t / .8f); O.R = 40 + 90 * (k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k)); pipe = -1.57f + Sin(t * 24) * .25f; yield return null; }
            Sfx("burst"); Sfx("glassHit"); Shake(5); fx.Ring(c.x, c.y, 100, 260, .4f, Glass); O.vR = 210; O.vr = .55f * Sign(O.vr); raise = 0; nod = 0; pipe = Rest; blow = 1; yield return .8f;
            open = 1; crouch = .7f; for (float t = 0, T = Rec(1); t < T; t += F) { nod = 6 + Sin(t * 7) * 9; lean = Sin(t * 7 + 1) * 4; yield return null; } Pose0(); yield return .2f;   // dizzy from the spin
        }

        IEnumerator HeartArc()
        {   // straight from the bare heart: up off the floor on Bead's side, over the top, down the far side. Shelter: right under him
            FacePlayer(); int d = facing; raise = 1; pipe = .7f; flare = 1; nod = -10; tele = 1.1f; Sfx("charge", 1.3f); Sfx("warn"); const float D0 = 165; var c = Sim(Core); float tilt = Atan2(GY - c.y, D0), a0 = d > 0 ? tilt : PI - tilt, span = PI + 2 * tilt; var e0 = RayEnd(c, a0); WarnLine(c.x, c.y, e0.x, e0.y, 26, 1.1f);
            float far = c.x - d * D0; WarnFloor(cx - 90, 180, 1.1f + 2.3f, 10, Palette.Moon); beam = new Beam { ang = a0, core = true }; yield return 1.1f; beam.on = true; Sfx("laser", 1.4f, .8f); Shake(6, .4f); const float T = 2.3f; for (float t = 0; t <= T; t += F) { float k = t / T; if (beam != null) beam.ang = a0 - d * span * (k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k)); if (Rnd() < .4f) Shake(2.5f, .1f); yield return null; }
            beam = null; flare = raise = 0; kneel = 1; lean = 8; nod = 14; open = 1; pipe = .6f; Sfx("glassHit"); yield return Rec(1.6f); Pose0(); yield return .25f;   // spent
        }

        // ================================================================= phases
        IEnumerator Reheat()
        {
            noStagger = true; hittable = false; raise = 1; pipe = -1.3f; flare = 1; puff = glow = 1; lean = -6; nod = -12; Sfx("bossRoar", 1.3f); Shake(8, .9f); tele = .9f; g.cam.Punch(1); g.hud.Flash(Css("#ff9646").A(.3f), .3f); var c = CorePos; fx.Ring(c.x, c.y, 20, 300, .6f, Hot); fx.Spark(c.x, c.y, 30, Hot, 700); if (DistX() < 150) bead.Knock(DirTo() * 380, .15f); yield return .9f; Pose0(); hittable = true; noStagger = false; yield return .2f; Chain("bell");
        }
        IEnumerator Burst()
        {   // the vessel goes
            noStagger = true; hittable = false; raise = .6f; flare = 1.3f; kneel = .6f; lean = 6; tele = .8f; Sfx("charge", 1.3f); Shake(5, .8f); for (float t = 0; t < .8f; t += F) { if (Rnd() < .5f) { var q = CorePos; fx.Spark(q.x, q.y, 3, White, 500); } yield return null; }
            broken = true; kneel = 0; raise = 1; lean = -9; nod = -16; Sfx("glassHit", 1.5f); Sfx("explode"); Sfx("bossRoar", 1.4f, .8f); Shake(13, 1); g.SlowMo(.3f, .4f); g.cam.Punch(1); g.hud.Flash(Css("#ffaa5a").A(.5f), .4f); var c = CorePos; fx.Bits(c.x, c.y, 40, Glass, 720, -1.57f, TAU, .4f, 1.1f); fx.Spark(c.x, c.y, 40, Hot, 900); fx.Ring(c.x, c.y, 20, 340, .6f, Hot); if (DistX() < 170) bead.Knock(DirTo() * 420, .15f);
            for (int i = 0; i < 9; i++) { float a = -PI + .25f + i / 8f * (PI - .5f); Shard(c.x, c.y - 20, Cos(a) * 620, Sin(a) * 620 - 80, new Opt { r = 11, gravity = 900, life = 3, stick = true, stickLife = 6, pogo = "break", onStick = p => g.snd.Play("clink") }); }   // these stay a while
            yield return .8f; Pose0(); hittable = true; noStagger = false; yield return .3f; Chain("heart");
        }
        protected override void OnPhase(int n) { if (n == 2) Interrupt(Reheat()); if (n == 3) { speedMul *= 1.08f; Interrupt(Burst()); } }
        protected override void OnRecover() { hittable = true; }
        protected override void OnDeath() { OnInterrupt(); if (orbit != null) { foreach (var it in orbit.items) it.Key.dead = true; orbit = null; } broken = true; raise = 1; pipe = -1.3f; flare = 1; lean = -8; nod = -18; g.cam.focus = new Vector2(cx, GY - 140); g.cam.focusZoom = .8f; }
        protected override void OnFinish()
        {
            g.cam.focus = null; var c = CorePos; fx.Bits(c.x, c.y, 60, Glass, 900, -1.57f, TAU, .4f, 1.6f); fx.Spark(c.x, c.y, 50, Hot, 900, 0, TAU, .2f, .8f); fx.Ring(c.x, c.y, 30, 520, 1.2f, Hot); Shake(14, 1.2f); Sfx("glassHit", 1.5f); Sfx("explode"); g.hud.Banner("The kiln goes quiet", "Shelves and shelves of copies, and not one of them lit.");
        }

        // ================================================================= the puppet
        static readonly string[] OnTorso = { "vessel", "melt.flame", "heart.glow", "heart.flame", "glass", "broken", "apron", "spines", "embers", "stumps", "mantle" }, OnHead = { "hood", "mask", "crack1", "crack2", "eyes.glow", "eye1.flame", "eye2.flame", "brim" };
        /// A leg: hip to ankle, the knee always forward.
        void Leg(string a, int at, Vector2 H, Vector2 foot, float tilt)
        {
            const float A = 1.61f, B = 1.53f; var ank = foot + new Vector2(.02f, .2f); var v = ank - H; float d = Mathf.Clamp(v.magnitude, .5f, A + B - .02f), t = Atan2(v.y, v.x) - Mathf.Acos(Mathf.Clamp((A * A + d * d - B * B) / (2 * A * d), -1, 1)); var K = H + new Vector2(Cos(t), Sin(t)) * A; var f = ank - K; var th = P(a + "thigh"); var sh = P(a + "shin"); var ft = P(a + "foot"); th.localPosition = H; th.localRotation = Quaternion.Euler(0, 0, t * Mathf.Rad2Deg + 90); sh.localPosition = K; sh.localRotation = Quaternion.Euler(0, 0, Atan2(f.y, f.x) * Mathf.Rad2Deg + 90); ft.localPosition = foot; ft.localRotation = Quaternion.Euler(0, 0, tilt); joints[at] = H; joints[at + 1] = K; joints[at + 2] = ank;
        }
        void Limb(string a, Vector2 S, Vector2 H, float side, float grip)
        {   // shoulder to fist, elbow to the given side
            const float A = 2.15f, B = 2.45f; var v = H - S; float d = Max(.4f, v.magnitude), k = Max(1, d / (A + B - .05f)), l1 = A * k, l2 = B * k, c = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1), t = Atan2(v.y, v.x) + side * Mathf.Acos(c); var E = S + new Vector2(Cos(t), Sin(t)) * l1; var f = H - E; var u = P(a + "upper"); var o = P(a + "fore"); var m = P(a + "mitt");
            u.localPosition = S; u.localRotation = Quaternion.Euler(0, 0, t * Mathf.Rad2Deg + 90); u.localScale = new Vector3(1, k, 1); o.localPosition = E; float fa = Atan2(f.y, f.x) * Mathf.Rad2Deg; o.localRotation = Quaternion.Euler(0, 0, fa + 90); o.localScale = new Vector3(1, k, 1); m.localPosition = H; m.localRotation = Quaternion.Euler(0, 0, float.IsNaN(grip) ? fa + 90 : grip); m.localScale = Vector3.one * .84f;
        }
        protected override void Draw(float dt)
        {
            if (rig == null) return; bool asleep = mode == "dormant", dying = mode == "dying"; float br = Sin(age * 2.1f), sag = Drop;
            foreach (var n in OnTorso) { var t = P(n); t.localPosition = Torso(t.localPosition); t.localRotation *= Quaternion.Euler(0, 0, leanC); } foreach (var n in OnHead) { var t = P(n); t.localPosition = Head(Neck + ((Vector2)t.localPosition - Neck) * Skull + new Vector2(0, br * .03f)); t.localRotation *= Quaternion.Euler(0, 0, leanC + nodC); t.localScale *= Skull; }
            void S(string n, float X, float Y) { var t = P(n); t.localScale = new Vector3(t.localScale.x * X, t.localScale.y * Y, 1); } void On(string n, bool v) => parts[n].enabled = v; void A(string n, float a) => parts[n].color = Color.white.A(Mathf.Clamp01(a));
            var cape = P("cape"); cape.localPosition = Torso(cape.localPosition); cape.localRotation = Quaternion.Euler(0, 0, leanC * .7f + Sin(age * 1.7f) * 1.4f + (walking ? 7 + Sin(stepPh * 2) * 2 : 0) + crouchC * 5 - raiseC * 5); cape.localScale = new Vector3(1 + sag * .06f, Mathf.Clamp((cape.localPosition.y - .1f) / 5.6f, .62f, 1.12f), 1); var ap = P("apron"); ap.localScale = new Vector3(1, Mathf.Clamp((ap.localPosition.y - .4f) / 2.6f, .4f, 1), 1);
            float sw = walking ? 1 : 0; void Step_(string a, int at, float X, float hx, float ph) { float q = stepPh + ph; Leg(a, at, Hip + new Vector2(hx, -.04f - sag), new Vector2(X - Cos(q) * .6f * sw, .13f + Max(0, Sin(q)) * .34f * sw), Max(0, Sin(q)) * 16 * sw); } Step_("b", 0, -1.32f - .4f * crouchC, -.36f, 0); Step_("", 3, 1.3f + .5f * kneelC + .15f * crouchC, .36f, PI);
            float heat = flareC + blow * .5f + (phase > 1 ? .4f : 0); S("melt.flame", 1, 1 + Sin(age * 2.6f) * .03f + heat * .22f); P("melt.flame").localRotation *= Quaternion.Euler(0, 0, Sin(age * 1.9f) * 1.4f); float hk = 1 + heat * .4f + (broken ? .25f : 0) - (asleep ? .15f : 0); S("heart.flame", hk, hk); S("heart.glow", hk, hk); A("heart.glow", asleep ? .5f : .75f + heat * .3f); if (beam != null && beam.core) S("heart.flame", 1.15f + Sin(age * 50) * .08f, 1.15f + Sin(age * 50) * .08f);
            On("glass", !broken); On("broken", broken); On("spines", !broken && phase < 2); On("embers", !broken && phase > 1); On("stumps", broken); On("crack1", phase > 1 || dying); On("crack2", phase > 2 || dying); foreach (var n in new[] { "spines", "embers", "stumps" }) P(n).localRotation *= Quaternion.Euler(0, 0, tele > 0 ? Sin(age * 46) * .9f : br * .5f); float pf = Mathf.Clamp01(Max(puff, blow)); S("mask", 1 + pf * .09f, 1 - pf * .02f);
            A("eyes.glow", asleep || stunned || dying ? 0 : openC > .5f ? .25f : tele > 0 ? 1 : .55f); if (asleep || openC > .5f && mode == "fight") foreach (var n in new[] { "eye1.flame", "eye2.flame" }) S(n, 1, asleep ? .12f : .45f);
            // the pipe and what is on the end of it
            var pv = PivotArt; var dir = Dir(Ang); float L = Len / 32, deg = Ang * Mathf.Rad2Deg, r = GobR / 32; var pt = P("pipe"); pt.localPosition = pv; pt.localRotation = Quaternion.Euler(0, 0, deg); pt.localScale = new Vector3(L / 7.4f, 1, 1); var bt = P("butt"); On("butt", gobC > .05f); bt.localPosition = pv; bt.localRotation = pt.localRotation; bt.localScale = new Vector3(gobC, 1, 1); var tip = pv + dir * L; var tf = P("tip.flame"); tf.localPosition = tip - dir * .8f; tf.localRotation = pt.localRotation; A("tip.flame", .35f + glowC * .65f);
            var gb = P("gob.flame"); gb.localPosition = tip + dir * r * .62f; gb.localRotation = Quaternion.Euler(0, 0, deg + Sin(age * 3) * 4); gb.localScale = new Vector3(r * (1 + Sin(age * 7) * .05f), r * (1 - Sin(age * 7) * .05f), 1) * 1.05f; var gg = P("gob.glow"); gg.localPosition = gb.localPosition; gg.localScale = Vector3.one * (r * .8f + .25f); A("gob.glow", .35f + glowC * .5f);
            // far hand carries the pipe; near hand joins it for the mace, goes up for the big works, otherwise hangs
            float g1 = Lerp(Lerp(2.1f, 1.35f + .45f * Cos(pipeC), gobC), stunned ? 4.3f : 3.8f, carryC); var far = pv + dir * g1; elbow += ((far.x > -2 && far.y > 5.4f ? -1 : 1) - elbow) * U.Damp(14, dt); Limb("b", Torso(new Vector2(-1.38f, 5.3f)), far, elbow, deg - 78); var hang = Torso(new Vector2(2.15f + br * .05f, 2.1f)) + Vector2.up * sag * .55f; var up = Torso(new Vector2(2.0f + Sin(age * 5) * .08f, 9.2f)); var near = Vector2.Lerp(Vector2.Lerp(hang, up, raiseC), pv + dir * .45f, gobC); Limb("", Torso(new Vector2(1.42f, 5.4f)), near, Lerp(Lerp(1, -1, raiseC), 1, gobC), gobC > .5f ? deg - 82 : float.NaN);
            if (flashT > 0) foreach (var n in new[] { "heart.glow", "gob.glow", "eyes.glow" }) parts[n].sharedMaterial = Art.Unlit; lamp.intensity = (asleep ? .45f : .8f) + heat * .6f + (broken ? .3f : 0) + Sin(age * 11) * .05f; lamp.transform.localPosition = Torso(Core);
            // the arc a swing leaves, and the molten stream
            Vector2 gs = Sim(gb.localPosition); if (snap && gobC > .4f && dt > 0) { trail.Insert(0, U.W(gs.x, gs.y)); if (trail.Count > 9) trail.RemoveAt(9); } else if (trail.Count > 0 && dt > 0) trail.RemoveAt(trail.Count - 1); arc.enabled = trail.Count > 1; if (arc.enabled) { arc.widthMultiplier = 1.7f; arc.startColor = Color.white.A(.75f); arc.endColor = Color.white.A(0); arc.positionCount = trail.Count; arc.SetPositions(trail.ToArray()); }
            bool b_ = beam != null && beam.o != default; stream.enabled = b_; splat.enabled = muzzle.enabled = b_ && beam.on; if (b_) { float wob = Sin(age * 50) * .06f, big = beam.core ? 1.4f : 1; stream.widthMultiplier = beam.on ? (.85f + wob) * big : .16f; stream.startColor = stream.endColor = Color.white.A(beam.on ? 1 : .3f + .4f * Abs(Sin(age * 14))); stream.SetPosition(0, U.W(beam.o.x, beam.o.y)); stream.SetPosition(1, U.W(beam.e.x, beam.e.y)); hotMat.mainTextureOffset = new Vector2(-age * 5 % 1, 0); splat.transform.position = U.W(beam.e.x, beam.e.y); splat.transform.rotation = Quaternion.Euler(0, 0, age * 700); splat.transform.localScale = Vector3.one * (.85f + wob * 3) * big; muzzle.transform.position = U.W(beam.o.x, beam.o.y); muzzle.transform.rotation = Quaternion.Euler(0, 0, -age * 500); muzzle.transform.localScale = Vector3.one * (.45f + wob) * big; }
        }

        /// Blown off the pipe: it rises, hangs above its mark, drops over it, then stands as a hot obstacle (pogo off its crown) until it cracks and bursts upward.
        class GlassBell : Shot
        {
            readonly Vitrius boss; readonly float x0, y0, tx, hy, tRise, tHang, stand; const float W = 112, H = 96, Fall = .22f; string state = "rise"; float t, size = .25f; readonly SpriteRenderer pic, hot, crack; public float DropIn => (tRise + tHang + Fall); public bool Standing => state == "stand";
            public GlassBell(Game g, Vitrius b, float x0, float y0, float tx, float rise, float hang, float stand) : base(g, x0, y0, 0, 0, new Opt { art = "none", life = 99, r = 0, boxW = W - 10, boxH = H - 6, boxY = -(H / 2) + 6, pogo = "yes", ignoreWalls = true, pierce = true })
            {
                boss = b; this.x0 = x0; this.y0 = y0; this.tx = tx; tRise = rise; tHang = hang; this.stand = stand; hy = Max(b.arena.y + H, b.GY - 300); harmful = hittable = false; pic = Art.Put(tr, "boss/vitrius.bell", Art.Actor + 8); hot = Art.Put(tr, "boss/vitrius.bellhot.glow", Art.Actor + 9, default, 1, 0, false); crack = Art.Put(tr, "boss/vitrius.bellcrack", Art.Actor + 10); crack.enabled = false; Render(1, 0);
            }
            public override void Step(float dt)
            {
                if (dead) return; if (boss.dead || boss.mode != "fight") { dead = true; return; } t += dt; float X = cx, Y = cy;
                switch (state)
                {
                    case "rise": { float k = Min(1, t / tRise); k = k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); X = Lerp(x0, tx, k); Y = Lerp(y0, hy, k) - Sin(k * PI) * 60; size = .25f + .75f * k; if (t >= tRise) { state = "hang"; t = 0; } break; }
                    case "hang": X = tx + Sin(age * 22) * 1.5f; Y = hy; if (t >= tHang) { state = "fall"; t = 0; harmful = true; } break;
                    case "fall": { float k = Min(1, t / Fall); X = tx; Y = Lerp(hy, boss.GY - H / 2, k * k); if (k >= 1) { state = "stand"; t = 0; hittable = true; g.snd.Play("glassHit"); g.snd.Play("slam", .8f); g.cam.AddTrauma(.25f); g.fx.Bits(X, boss.GY - 6, 12, Glass, 320, -1.57f, 2.6f); g.fx.Dust(X, boss.GY, 10, g.look.dust, 200); g.fx.Ring(X, boss.GY - 6, 8, 80, .3f, Hot); } break; }
                    default: if (t >= stand) { Shatter(); return; } break;
                }
                x = X; y = Y;
            }
            public void Shatter()
            {
                if (dead) return; dead = true; float X = cx, Y = boss.GY - H * .55f; g.snd.Play("glassHit", 1.2f); g.snd.Play("burst"); g.fx.Bits(X, Y, 26, Glass, 460, -1.57f, TAU, .32f, .8f); g.fx.Ring(X, Y, 10, 100, .3f, Hot);
                const int n = 7; for (int i = 0; i < n; i++) { float a = -PI + .22f + i / (n - 1f) * (PI - .44f); boss.Shard(X + Cos(a) * 30, Y + Sin(a) * 30, Cos(a) * 300, Sin(a) * 300, new Opt { r = 8, life = 2.2f, gravity = 260 }); }   // upward only: the floor beside it stays safe
                if (boss.phase >= 2) foreach (int d in new[] { -1, 1 }) boss.Shard(X + d * W / 2, boss.GY - 14, d * 330, 0, new Opt { r = 7, life = 2.4f });   // ... until phase 2: jump them
            }
            public override bool OnBonk(float dmg, int dir) { if (!Standing) return false; g.snd.Play("clink"); g.fx.Spark(cx, cy - 30, 6, Palette.Steel); if (bead.dir.y <= 0) t = Max(t, stand - .35f); return true; }
            public override void Render(float a, float dt)
            {
                var p = Shown(a); bool going = Standing && stand - t < .7f; float s = size, pulse = 1 + Sin(age * 9) * (Standing ? 0 : .03f), sq = Standing ? 1 + Mathf.Exp(-t * 9) * Cos(t * 34) * .14f : 1; tr.localPosition = U.W(p.x + (going ? Sin(age * 70) * 1.5f : 0), p.y + H / 2 * s); foreach (var q in new[] { pic, hot, crack }) q.transform.localScale = new Vector3(s * pulse * sq, s / pulse / sq, 1);
                hot.color = Color.white.A(Standing ? Max(going ? .5f + .4f * Sin(age * 40) : .22f, 1 - t / .8f) : 1); crack.enabled = going;
            }
        }
    }
}
