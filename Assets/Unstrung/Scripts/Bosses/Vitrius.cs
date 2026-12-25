using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Glassblower, in his own workshop. He goes in at one furnace and comes out of another, swings along the ceiling chains, bounds about inside a bubble he has blown,
    /// and tips molten glass over the ends of the room. His chest is the last vessel, with the real bead kept molten in it; when it bursts he melts, and throws what is left of himself.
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

        public Vitrius(Game g, Marker m) : base(g, m, new BossCfg { id = "vitrius", music = "boss_vitrius", w = 150, h = 220, stagger = 75, staggerWindow = 2.6f, staggerTime = 1.6f, glints = 260, introTime = 1.9f, staged = true, meet = 6.6f, warn = Css("#ffce96") })
        {
            if (dead) return; trigger = new Box(cx - 420, arena.y, 840, arena.h); cx0 = arena.x + arena.w / 2; hotMat = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/vitrius.stream") }; hotMat.mainTexture.wrapMode = TextureWrapMode.Repeat;
            stream = Art.Thread(g.actors, .5f, Art.Actor + 12); arc = Art.Thread(g.actors, .5f, Art.Actor - 1); foreach (var l in new[] { stream, arc }) { l.sharedMaterial = hotMat; l.textureScale = new Vector2(.24f, 1); l.enabled = false; } stream.positionCount = 2; stream.numCapVertices = 6; arc.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .05f));
            if (rig != null) foreach (var q in rig.root.GetComponentsInChildren<SpriteRenderer>()) parts[q.name.Substring("boss/vitrius.".Length)] = q;
            splat = Art.Put(g.actors, "boss/vitrius.splat.flame", Art.Actor + 13, default, 1, 0, false); muzzle = Art.Put(g.actors, "boss/vitrius.splat.flame", Art.Actor + 13, default, 1, 0, false); splat.enabled = muzzle.enabled = false; lamp = Art.Lamp(body, Css("#ffae5a"), .8f, 11, new Vector2(-.1f, 3.9f)); Build();
        }
        /// Its parts by name, looked up once: asking the rig by name dozens of times a frame is slow.
        readonly Dictionary<string, SpriteRenderer> parts = new Dictionary<string, SpriteRenderer>(); Transform P(string n) => parts[n].transform;
        bool gone; public override void Gone() { gone = true; foreach (var q in new Component[] { stream, arc, splat, muzzle }) if (q) Kit.Kill(q.gameObject); foreach (var d in decals) if (d.r) Kit.Kill(d.r.gameObject); decals.Clear(); foreach (var q in stage) if (q) Kit.Kill(q); stage.Clear(); foreach (var p in patches) if (p.pic) Kit.Kill(p.pic.gameObject); patches.Clear(); }

        // ================================================================= body. "Art" space: tiles, feet at 0,0, y up, facing left.
        float F => speedMul / 60; float GY => groundY; float Base => y + h; float Turned => Mathf.DeltaAngle(0, body.localRotation.eulerAngles.z); float Drop => crouchC * .75f + kneelC * 1.44f; float Lo => arena.x; float Hi => arena.x + arena.w; float Rec(float t) => t * (phase >= 3 ? .78f : phase == 2 ? .9f : 1); float Front(float off, float W) => facing > 0 ? cx + off : cx - off - W;
        static readonly Vector2 Hip = new Vector2(0, 3.1f), Neck = new Vector2(-.1f, 5.7f), Mouth = new Vector2(-.79f, 6.28f), Fists = new Vector2(-1.95f, 5.05f), Core = new Vector2(-.05f, 4.58f), Butt = new Vector2(-2.25f, .22f); const float Skull = .9f, Pike = -1.28f;
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        Vector2 Torso(Vector2 p) => Rot(p - Hip, leanC) + Hip + Vector2.down * Drop; Vector2 Head(Vector2 p) => Torso(Rot(p - Neck, nodC) + Neck); new Vector2 Sim(Vector2 p) { var v = Rot(new Vector2(-facing * p.x, p.y - h / 64), Turned); return new Vector2(cx + v.x * 32, cy - v.y * 32); } void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        // the pipe: at his lips to blow, in both fists to swing, and otherwise stood on its butt beside him
        float Ang => Lerp(pipeC, Pike, carryC); Vector2 PivotArt => Vector2.Lerp(Vector2.Lerp(Head(Mouth), Torso(Fists), gobC), Butt, carryC); static Vector2 Dir(float a) => new Vector2(-Cos(a), -Sin(a)); Vector2 Pivot => Sim(PivotArt); Vector2 Tip => Sim(PivotArt + Dir(Ang) * Len / 32); float Len { get { float s = Sin(Ang), L = Lerp(lenC, 232, carryC); return s > .05f && hangC < .3f ? Min(L, Max(40, (PivotArt.y * 32 - 34 + GY - Base) / s)) : L; } } Vector2 CorePos => Sim(Torso(Core));
        float GobR => 8 + glowC * 4 + blow * 7 + gobC * 19 + Sin(age * 6) * .8f; float WorldAng(float a) => facing > 0 ? a : PI - a;
        protected override Box BodyBox() { float L = Drop * 32; return new Box(cx - 48, Base - 236 + L, 96, 236 - L); }
        protected override bool Solid => ram && !stunned;   // only what he does hurts, not brushing against him
        protected override IEnumerable<Box> Shape()
        {
            if (hidden || depth > .3f) yield break; if (dive) { for (int i = -1; i < 3; i++) yield return new Box(cx - Cos(diveA) * i * 46 - 30, cy - Sin(diveA) * i * 46 - 30, 60, 60); yield break; }
            if (orb) { float r = orbR, Y = Base - r + 14; yield return new Box(cx - r * .88f, Y - r * .5f, r * 1.76f, r); yield return new Box(cx - r * .55f, Y - r * .86f, r * 1.1f, r * 1.72f); yield break; }
            Box At(Vector2 p, float W, float H) { var q = Sim(p); return new Box(q.x - W / 2, q.y - H / 2, W, H); }
            yield return At(Head(new Vector2(-.42f, 6.72f)), 48, 58); yield return At(Torso(new Vector2(0, 5.25f)), 92, 42); yield return At(Torso(new Vector2(0, 4.25f)), 60, 40); yield return At(Torso(new Vector2(0, 3.2f)), 44, 36);
            for (int i = 0; i < 6; i += 3) for (int k = 0; k < 2; k++) { yield return At(Vector2.Lerp(joints[i + k], joints[i + k + 1], .3f), 24, 28); yield return At(Vector2.Lerp(joints[i + k], joints[i + k + 1], .8f), 22, 28); }
        }

        void Animate(float dt)
        {
            void E(ref float v, float to, float r) => v += (to - v) * U.Damp(r, dt); if (snap) pipeC = pipe; else E(ref pipeC, pipe, 7); carry = stunned || gob < .1f && pipe == Rest && beam == null && raise < .1f && !snap && !aloft && !orb && !walking && mode != "dying" ? 1 : 0; E(ref carryC, carry, carry > 0 ? 6 : 13); E(ref lenC, len, 8); E(ref gobC, gob, 7); E(ref raiseC, raise, 9); E(ref crouchC, crouch, 10); E(ref glowC, glow, 6); E(ref openC, open, 8); E(ref kneelC, stunned ? 1 : kneel, 9); E(ref leanC, stunned ? 9 : lean, 9); E(ref flareC, flare, 7); E(ref nodC, stunned ? 12 : nod, 8); E(ref airC, aloft ? 1 : 0, 10); E(ref hangC, hangTo, 11); feet = roll; feetRate = 60; orbSq = Mathf.MoveTowards(orbSq, 0, dt * 5); Workshop(dt);
            blow = Max(0, blow - dt * 3); puff = Max(0, puff - dt * 2); if (walking) { int was = Mathf.FloorToInt(stepPh / PI); stepPh += dt * 7 * speedMul * gait; if (Mathf.FloorToInt(stepPh / PI) != was && !aloft && !noPhysics) { Shake(2.5f, .12f); Sfx("land", .8f, .7f); fx.Dust(cx + Rand(-40, 40), GY, 5, look.dust, 120); } } else stepPh *= .9f;
            for (int i = decals.Count - 1; i >= 0; i--) { var d = decals[i]; d.t += dt * speedMul; if (d.t >= d.max || !d.r) { if (d.r) Kit.Kill(d.r.gameObject); decals.RemoveAt(i); } else d.tick(d, d.t / d.max); }
        }
        Decal Mark(string art, int order, float X, float Y, float life, bool lit, Action<Decal, float> tick) { if (gone) return null; var d = new Decal { r = Art.Put(g.actors, art, order, U.W(X, Y), 1, 0, lit), max = life, tick = tick }; decals.Add(d); tick(d, 0); return d; }
        Shot Shard(float X, float Y, float VX, float VY, Opt o) { o.art = "boss/vitrius.shard"; o.color = "#ff9040"; var s = Fire(X, Y, VX, VY, o); foreach (var q in s.tr.GetComponentsInChildren<SpriteRenderer>()) if (q.name == o.art) q.color = Color.white; s.tr.localScale = Vector3.one * 1.7f; return s; }
        void Pose0() { walking = false; raise = crouch = kneel = lean = open = gob = flare = nod = 0; pipe = Rest; len = Short; }

        protected override void Idle(float dt)
        {   // nobody there. The middle furnace is shut, and something behind the shutter is breathing on the coals
            hidden = true; depth = 1; float b = Sin(anim * 1.5f); kilns[1].to = .75f + .55f * b; kilns[0].to = kilns[2].to = .2f; if ((nextTick -= dt) < 0 && b > .8f) { nextTick = 3; if (DistX() < 900) { Sfx("rustle", .35f, .5f); for (int i = 0; i < 9; i++) fx.Spark(cx + Rand(-80, 80), GY - 40 - i * 26, 1, Hot, 150, 1.57f, 1.8f, .12f, .7f); } }
        }
        protected override void OnStart() { glow = 1; Wide(1.3f); Mood("#ffe0bd", .94f, 2); }
        int beat; bool Beat(int n, float t, float at) { if (beat != n || t < at) return false; beat++; return true; }
        protected override void IntroUpdate(float dt, float t)
        {
            var k = kilns[1]; int side = bead.cx < k.x ? -1 : 1; facing = side; if (Met)
            {   // no ceremony the second time
                if (Beat(0, t, .02f)) { k.openTo = 1; k.to = 1.4f; Sfx("gateOpen", 1, .8f); Shake(5); } if (Beat(1, t, .5f)) { At(k.x, GY); Jumped(); hidden = false; depth = .7f; Tongue(k.x, 1.2f, .6f); Sfx("explode", .8f, 1.1f); Reveal(); fx.Spark(k.x, GY - 120, 40, Hot, 800); raise = 1; pipe = -1.2f; flare = 1; lean = -6; nod = -10; }
                if (beat > 1) depth = Max(0, .7f - (t - .5f) * 3); if (t > 1.5f) { Pose0(); k.to = .4f; k.openTo = .35f; } return;
            }
            g.cam.focus = new Vector2(Lerp(k.x, bead.cx, t > 3 ? .3f : .08f), GY - 150); g.cam.focusZoom = Lerp(.72f, 1.02f, Mathf.Clamp01((t - 2.6f) / 1.2f));
            if (Beat(0, t, .35f)) { k.to = 1.5f; Sfx("lever", 1, .7f); Shake(4, .5f); Mood("#ffd2a0", .8f, .8f); } if (beat > 0 && beat < 2) k.openTo = Mathf.Clamp01((t - .5f) / 1.1f); if (Beat(1, t, 1.55f)) { hidden = false; depth = 1; Sfx("burst", .9f, .6f); kneel = .4f; }
            if (beat >= 2 && beat < 4) { k.openTo = 1; depth = 1 - Mathf.Clamp01((t - 1.9f) / 1.35f); kneel = 0; walking = depth is > 0 and < 1; gait = 1.05f; lean = 4; pipe = .35f; At(k.x + side * 60 * (1 - depth), GY); if (Rnd() < .5f) fx.Spark(cx + Rand(-60, 60), GY - Rand(30, 220), 1, Hot, 150, -1.57f, 1, .14f, .9f); }
            if (Beat(2, t, 3.3f)) { walking = false; k.to = .6f; Pose0(); pipe = -.5f; lean = -5; nod = -6; puff = 1; Sfx("grow", 1.1f, .6f); }
            if (beat == 3) { puff = 1; glow = 1; blow = .6f; float q = Mathf.Clamp01((t - 3.4f) / 1.35f); q = q * q * (3 - 2 * q); orbShow = Lerp(14, 400, q); var c = Tip; orbAt = new Vector2(c.x + facing * orbShow * .86f, Lerp(c.y, GY - 235, q)); pipe = -.5f + .18f * q; }
            if (Beat(3, t, 5.05f)) { raise = 1; lean = -8; Sfx("charge", .8f, 1.4f); } if (beat == 4) { orbAt += new Vector2(Sin(t * 40) * .8f, 0); }
            if (Beat(4, t, 5.35f)) { raise = 0; lean = 12; nod = 6; float r = orbShow; orbShow = 0; Reveal(); Sfx("glassHit", 1.6f); g.HitStop(.07f); g.hud.Flash(Css("#fff0d0").A(.45f), .3f); for (int i = 0; i < 64; i++) { float a = i / 64f * TAU; fx.Bits(orbAt.x + Cos(a) * r, orbAt.y + Sin(a) * r, 1, Glass, 520, a, .9f, .4f, 1.2f); } fx.Ring(orbAt.x, orbAt.y, r * .9f, r * 1.3f, .5f, Glass); Mood("#ffe0bd", .94f, 1); }
            if (t > 6) { Pose0(); k.to = .4f; k.openTo = .35f; g.cam.focus = null; }
        }
        public override void Step(float dt)
        {
            base.Step(dt); if (mode == "fight") return; if (mode is "fight" or "dying") { } else { } if (mode == "dying") { if (y + h < GY) y = Min(GY - h, y + 700 * dt); foreach (var p in pools) p.k = Max(0, p.k - dt * .7f); if (dieT > 1.5f) { float a_ = Mathf.Clamp01((2.15f - dieT) / .6f); foreach (var k in kilns) foreach (var q in new[] { k.mouth, k.shut, k.fire, k.front }) q.color = Color.white.A(a_); foreach (var q in hooks_) q.line.startColor = q.line.endColor = Color.white.A(a_); } flare = Min(1.6f, flare + dt); if (Rnd() < .6f) { var c = CorePos; fx.Bits(c.x + Rand(-50, 50), c.y + Rand(-50, 50), 1, Rnd() < .5f ? Glass : Hot, 340); fx.Spark(c.x, c.y, 2, White, 520); } } Animate(dt);
        }
        protected override void Think(float dt)
        {
            if (ramTip) { var q = Tip; hits.Add(new Box(q.x - 34, q.y - 34, 68, GY - q.y + 34)); } Animate(dt); if (hidden || dive) return; if (Rnd() < .06f + glowC * .16f) { var t = Tip; fx.Spark(t.x, t.y + 6, 1, Hot, 120, 1.57f, .6f, .16f, .5f); } if (Rnd() < .2f) fx.Spark(cx + Rand(-70, 70), Base - 180 + Drop * 32, 1, Hot, 90, -1.57f, .8f, .09f, .9f); if (broken && Rnd() < .3f) { var c = CorePos; fx.Spark(c.x + Rand(-34, 34), c.y + Rand(-30, 20), 1, White, 120, -1.57f, 1.5f, .12f, .5f); }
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
            if (orb && mode == "fight") Pop(); orb = dive = ram = ramTip = aloft = walking = false; if (hidden || depth > 0) { hidden = false; depth = 0; } roll = hangTo = 0; gait = 1; again = false; if (on != null) on.held = false; foreach (var q in hooks_) q.held = false; on = null; if (mode == "fight") foreach (var k in kilns) { k.openTo = .35f; k.to = .35f; } beam = null; snap = noStagger = false; Pose0(); tele = 0; if (orbit != null && orbit.vR == 0) { foreach (var it in orbit.items) it.Key.dead = true; orbit = null; } foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly && !(e is GlassBell)) z.dead = true; foreach (var d in decals) d.t = Max(d.t, d.max - .1f);
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("mace", Mace, 3); yield return new Attack("furnace", Kilns, phase > 1 ? 4 : 3.6f); yield return new Attack("chains", Swing_, phase > 1 ? 4 : 3.6f); yield return new Attack("bubble", Bubble, 2.8f);
            yield return new Attack("bell", Bell, 1.2f); yield return new Attack("beam", BeamSweep, phase > 2 ? 1 : 1.3f); yield return new Attack("rain", Rain, 1.1f); yield return new Attack("vessel", Vessel, 1.4f, () => phase >= 2);
            yield return new Attack("hurl", Hurl, 3.4f, () => phase >= 3); yield return new Attack("stoke", Stoke, 2.6f, () => phase >= 3); yield return new Attack("heart", HeartArc, 1.2f, () => phase >= 3);
        }
        IEnumerator Swing(float to, float T, bool drive = false) { float from = pipeC; snap = true; for (float t = 0; t <= T; t += F) { float k = Min(1, t / T); pipe = from + (to - from) * (drive ? k * k : k * k * (3 - 2 * k)); yield return null; } pipe = to; yield return null; snap = false; }

        IEnumerator Mace()
        {   // a gob of molten glass swung like a mace: a slam, a rising scoop that catches jumpers, and in phase 2 a held whirl
            gob = 1; pipe = -2.3f; len = Long; yield return Close(190); glow = 1; lean = -8; nod = 4; tele = .5f; Sfx("charge"); float sx0 = Front(70, 230); Warn(sx0, GY - 48, 230, 48, .5f); yield return .5f;
            crouch = 1; lean = 13; yield return Swing(.46f, .13f, true); Sfx("slam", 1.3f); Sfx("glassHit"); Shake(9, .35f); g.cam.Kick(0, 5); g.HitStop(.04f); Zone(sx0, GY - 48, 230, 48, .12f); Zone(sx0, GY - 26, 230, 26, .32f); Splash(sx0 + 115, 230, .4f); var tip = Tip; fx.Spark(tip.x, GY - 6, 24, Hot, 620, -1.57f, 2, .2f, .45f); fx.Dust(tip.x, GY, 10, look.dust, 260); yield return .1f;
            // over Bead's head, and up from the other side
            { int s_ = bead.cx < cx ? -1 : 1; float X = bead.cx + s_ * 170; if (X < L1 + 80 || X > R1 - 80) X = bead.cx - s_ * 170; pipe = .4f; int f_ = bead.cx < X ? -1 : 1; float ux0 = f_ > 0 ? X + 36 : X - 266; Warn(ux0, GY - 340, 230, 280, .62f); tele = .62f; crouch = 0; lean = 0; yield return Fly(X, 0, .4f, 190); facing = f_; } float ux = Front(36, 230); crouch = .8f; lean = 9; yield return .22f;
            crouch = 0; lean = -6; Sfx("whip", 1.3f); Zone(ux, GY - 340, 230, 280, .15f); yield return Swing(-1.75f, .17f);
            if (phase >= 2)
            {   // held overhead ... wait for it
                yield return .02f; float R = Long + 26; var pv = Pivot; WarnCircle(pv.x, pv.y, R, 1); tele = 1; puff = 1; Sfx("warn"); lean = -2; for (float t = 0; t < 1; t += F) { pipe = -1.75f + Sin(t * 30) * .04f; yield return null; }
                Sfx("whip", 1.4f, .85f); snap = true; const float T = .5f; Warn(Front(70, 200), GY - 40, 200, 40, T + .22f); for (float t = 0; t <= T; t += F) { pipe = -1.75f + TAU * t / T; pipeC = pipe; var q = Tip; float r = GobR + 6; hits.Add(new Box(q.x - r, q.y - r, r * 2, r * 2)); if (Rnd() < .6f) fx.Spark(q.x, q.y, 1, Hot, 200); yield return null; }
                pipe = pipeC = -1.75f; yield return .12f; crouch = 1; lean = 13; yield return Swing(.46f, .1f, true); Shake(8); Sfx("slam", 1.2f); float bx = Front(70, 200); Zone(bx, GY - 40, 200, 40, .12f); Splash(bx + 100, 200, .4f);
            }
            else { crouch = 1; lean = 13; yield return Swing(.46f, .25f); Sfx("land", 1.2f, .7f); Shake(3); }
            // the gob has set to the floor: he has to wrench it free
            if (phase > 1 && Rnd() < .4f) { Pose0(); Chain(Rnd() < .5f ? "chains" : "furnace"); yield break; } yield return Stuck(1); yield return .1f;
        }
        void Splash(float X, float W, float life) => Mark("boss/vitrius.splash.flame", Art.Actor + 9, X, GY + 2, life, false, (d, k) => { float up = Mathf.Clamp01(d.t / .07f) * Mathf.Clamp01((d.max - d.t) / .2f); d.r.transform.localScale = new Vector3(W / 32 / 7.3f, (.25f + .8f * up) * (1 + Sin(d.t * 40) * .06f), 1); d.r.color = Color.white.A(Mathf.Clamp01((d.max - d.t) / .12f)); });

        IEnumerator Bell()
        {
            { int s_ = bead.cx < cx0 ? 1 : -1; float X = In(bead.cx + s_ * 430); if (Abs(X - cx) > 60) yield return Fly(X, 0, .5f, 200); } FacePlayer(); pipe = -.75f; glow = 1; puff = 1; lean = -5; nod = -4; tele = .4f; Sfx("charge"); yield return .35f; float lo = Lo + 80, hi = Hi - 80; var xs = new List<float> { Clamp(bead.cx, lo, hi) }; if (phase >= 2) foreach (int d in new[] { -1, 1 }) { float X = Clamp(bead.cx + d * 210, lo, hi); if (Abs(X - xs[0]) > 140) xs.Add(X); }
            for (int i = 0; i < xs.Count; i++) { blow = puff = 1; lean = 5; Sfx("spit", 1.2f); var t = Tip; var q = (GlassBell)g.Add(new GlassBell(g, this, t.x, t.y, xs[i], .5f + i * .12f, .5f, 2.6f + (xs.Count - i) * .15f)); Warn(xs[i] - 56, GY - 96, 112, 96, q.DropIn * speedMul); fx.Ring(t.x, t.y, 4, 40, .25f, Hot); yield return .22f; }
            glow = .3f; lean = 0; nod = 0; pipe = Rest; yield return .25f; Chain(phase > 1 && Rnd() < .3f ? "beam" : Rnd() < .6f ? "chains" : "furnace");
        }

        bool again; IEnumerator BeamSweep()
        {
            { float X = In((again ? cx < cx0 : bead.cx < cx0) ? R1 : L1, 100); if (Abs(X - cx) > 60) yield return Fly(X, 0, Abs(X - cx) > 500 ? .62f : .48f, 210); } FacePlayer(); int v = false ? 2 : Rnd() < .5f ? 0 : 1; crouch = .6f; puff = 1; glow = 1; float Hp = Mouth.y * 32 - .45f * 32, up = -.85f, mid = Atan2(Hp - 95, 1150), low = Atan2(Hp, 300), a0 = v == 1 ? mid : up, a1 = v == 1 ? low : mid; pipe = a0; tele = .7f; Sfx("warn");
            beam = new Beam { ang = WorldAng(a0) }; var pv = new Vector2(cx - facing * Mouth.x * 32, GY - Hp); foreach (float a in v == 2 ? new[] { a0, low } : new[] { a0, a1 }) { var e = RayEnd(pv, WorldAng(a)); WarnLine(pv.x, pv.y, e.x, e.y, 22, .7f); } for (float t = 0; t < .7f; t += F) { beam.ang = WorldAng(pipeC); yield return null; }
            pipe = pipeC = a0; beam.ang = WorldAng(a0); beam.on = true; Sfx("laser", 1.2f); Shake(4); lean = -3; yield return Sweep(a0, a1, .9f); if (v == 2) { Sfx("warn"); yield return .3f; Sfx("laser", 1.2f, 1.1f); yield return Sweep(a1, low, phase >= 3 ? .65f : .8f); }
            yield return .12f; beam = null; if (phase > 1 && !again) { Pose0(); again = true; Chain(BeamSweep); yield break; } again = false; if (phase > 1 && Rnd() < .4f) { Pose0(); Chain("furnace"); yield break; } glow = .2f; crouch = .8f; lean = 9; nod = 10; pipe = .5f; open = 1; for (float t = 0, T = Rec(.95f); t < T; t += F) { if (Rnd() < .25f) { var q = Tip; fx.Fluff(q.x, q.y, 1, Palette.Bone, 70, -1.57f, .8f, .35f, .9f); } yield return null; } Pose0(); yield return .15f;   // the pipe has to cool
        }
        IEnumerator Sweep(float a0, float a1, float T) { snap = true; for (float t = 0; t <= T; t += F) { float k = Min(1, t / T); pipe = pipeC = a0 + (a1 - a0) * (k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k)); if (beam != null) beam.ang = WorldAng(pipe); if (Rnd() < .3f) Shake(2, .1f); yield return null; } snap = false; }

        IEnumerator Rain()
        {   // cullet: blown up through the roof, it comes down in ranks, and the second rank falls in the gaps of the first
            FacePlayer(); pipe = -1.4f; glow = 1; nod = -14; puff = 1; tele = .7f; Sfx("charge"); { float X = In(cx + DirTo() * Min(300, DistX())); yield return Fly(X, Min(190, GY - arena.y - 330), .46f, 40); } for (float q = 0; q < .22f; q += F) { puff = 1; yield return null; } var t = Tip; blow = 1; lean = -3; Sfx("burst", 1.3f); Shake(5); fx.Spark(t.x, t.y, 34, Hot, 1100, -1.57f, .6f, .2f, .6f); fx.Bits(t.x, t.y, 12, Glass, 700, -1.57f, .5f); { float b0 = Base; for (float q = 0; q < .2f; q += F) { float k = q / .2f; At(cx, b0 + (GY - b0) * k * k); yield return null; } Land(); }
            int waves = phase >= 2 ? 2 : 1; float S = phase >= 3 ? 124 : 140, anchor = bead.cx, a0 = Lo + 24, a1 = Hi - 24; bool stick = phase >= 3; for (int q = 0; q < waves; q++)
            {
                var xs = new List<float>(); for (float X = anchor - Mathf.Floor((anchor - a0) / S) * S; X <= a1; X += S) xs.Add(X); foreach (var X in xs) { float top = room.CeilingAbove(X, GY - 40); Warn(X - 12, top, 24, GY - top, .85f); Mark("boss/vitrius.shard", Art.Actor + 7, X, top, .85f, true, (d, k) => { d.r.transform.localScale = new Vector3(.35f + k * .75f, .7f + k * .2f, 1); d.r.transform.position = U.W(X + Sin(d.t * 60) * k * 1.5f, top + 6 + k * 18); d.r.transform.rotation = Quaternion.Euler(0, 0, -90); }); }
                if (q == 0 && phase > 1) { float X = In(cx < cx0 ? R1 : L1, 120); yield return Fly(X, 0, .62f, 180); if (.85f - .62f > 0) yield return .23f; } else yield return .85f; Sfx("drop"); foreach (var X in xs) Shard(X, room.CeilingAbove(X, GY - 40) + 22, 0, 650, new Opt { r = 9, gravity = 1800, life = 2, stick = stick, stickLife = 3.2f, pogo = stick ? "break" : "" }); anchor += S / 2; if (q < waves - 1) yield return .15f;
            }
            Pose0(); if (Rnd() < (phase > 1 ? .6f : .4f)) { Chain(Rnd() < .5f ? "mace" : "bubble"); yield break; } glow = .2f; open = 1; yield return Rec(.8f); open = 0;
        }

        IEnumerator Vessel()
        {   // spins the glass out into a ring round himself with two gaps; it turns as it spreads across the room
            { float X = In(cx + (cx < cx0 ? 1 : -1) * 260); yield return Fly(X, 0, .42f, 150); } FacePlayer(); pipe = -1.57f; raise = 1; glow = 1; puff = 1; nod = -6; tele = .95f; Sfx("charge"); var c = CorePos; float gap = Rand(0, TAU); var O = orbit = new Orbit { cx = c.x, cy = c.y - 10, R = 40, vr = 2.2f * DirTo() }; WarnCircle(c.x, c.y - 10, 122, .6f); const int n = 18;
            for (int i = 0; i < n; i++) { float a = i * TAU / n; if (Abs(Cos((a - gap) / 1f)) > Cos(.5f)) continue; var p = Shard(c.x, c.y, 0, 0, new Opt { r = 8, life = 9, ignoreWalls = true, noScale = true, pierce = true }); O.items.Add(new KeyValuePair<Shot, float>(p, a)); }
            for (float t = 0; t < .95f; t += F) { float k = Min(1, t / .8f); O.R = 40 + 90 * (k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k)); pipe = -1.57f + Sin(t * 24) * .25f; yield return null; }
            Sfx("burst"); Sfx("glassHit"); Shake(5); fx.Ring(c.x, c.y, 100, 260, .4f, Glass); O.vR = 210; O.vr = .55f * Sign(O.vr); raise = 0; nod = 0; pipe = Rest; blow = 1; yield return .3f; if (Rnd() < .6f) { Chain("mace"); yield break; }
            open = 1; crouch = .7f; for (float t = 0, T = Rec(1); t < T; t += F) { nod = 6 + Sin(t * 7) * 9; lean = Sin(t * 7 + 1) * 4; yield return null; } Pose0();   // dizzy from the spin
        }

        IEnumerator HeartArc()
        {   // straight from the bare heart: up off the floor on Bead's side, over the top, down the far side. Shelter: right under him
            if (Abs(cx - cx0) > 60) yield return Fly(cx0, 0, .5f, 200); FacePlayer(); int d = facing; raise = 1; pipe = .7f; flare = 1; nod = -10; tele = 1.1f; Sfx("charge", 1.3f); Sfx("warn"); const float D0 = 165; var c = Sim(Core); float tilt = Atan2(GY - c.y, D0), a0 = d > 0 ? tilt : PI - tilt, span = PI + 2 * tilt; var e0 = RayEnd(c, a0); WarnLine(c.x, c.y, e0.x, e0.y, 26, 1.1f);
            float far = c.x - d * D0; WarnFloor(cx - 90, 180, 1.1f + 2.3f, 10, Palette.Moon); beam = new Beam { ang = a0, core = true }; yield return 1.1f; beam.on = true; Sfx("laser", 1.4f, .8f); Shake(6, .4f); const float T = 2.3f; for (float t = 0; t <= T; t += F) { float k = t / T; if (beam != null) beam.ang = a0 - d * span * (k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k)); if (Rnd() < .4f) Shake(2.5f, .1f); yield return null; }
            beam = null; flare = raise = 0; kneel = 1; lean = 8; nod = 14; open = 1; pipe = .6f; Sfx("glassHit"); yield return Rec(1.6f); Pose0(); yield return .25f;   // spent
        }

        // ================================================================= his workshop: three furnaces, four chains, and later two pools of what he spilt
        class Kiln { public float x, s, heat = .25f, to = .25f, open, openTo; public SpriteRenderer mouth, fire, front, shut; public UnityEngine.Rendering.Universal.Light2D lamp; }
        class Hook { public float x, top, a, va, len; public bool held; public LineRenderer line; }
        class Pool { public float x, w, k; public SpriteRenderer pic; public UnityEngine.Rendering.Universal.Light2D lamp; }
        class Patch { public float x, w, t, tell, burn; public bool lit; public SpriteRenderer pic; }
        class Ladle { public float x, top, y, to, tip; public SpriteRenderer pic; public LineRenderer chain, pour; public bool pouring; }
        readonly List<Kiln> kilns = new List<Kiln>(); readonly List<Hook> hooks_ = new List<Hook>(); readonly List<Pool> pools = new List<Pool>(); readonly List<Patch> patches = new List<Patch>(); readonly List<Ladle> ladles = new List<Ladle>(); readonly List<GameObject> stage = new List<GameObject>(), shelves = new List<GameObject>(); readonly List<Vector2Int> shelfAt = new List<Vector2Int>(); readonly Dictionary<string, SpriteRenderer> orbs = new Dictionary<string, SpriteRenderer>();
        UnityEngine.Rendering.SortingGroup group; SpriteRenderer orbPic, orbCrack, divePic; Material linkMat; Hook on; bool hidden, ram, orb, dive, aloft, tinted; float depth, airC, hangC, gait = 1, orbR, orbTurn, diveA, diveSquash, nextTick, orbShow; int cracks; Vector2 orbAt; readonly List<Vector3> wake = new List<Vector3>(); LineRenderer wakeLine;

        T Keep<T>(T c) where T : Component { stage.Add(c.gameObject); return c; }
        void Build()
        {
            group = body.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>(); group.sortingOrder = Art.Actor + 5; linkMat = new Material(Art.Lit) { mainTexture = Art.Tex("boss/vitrius.links") }; linkMat.mainTexture.wrapMode = TextureWrapMode.Repeat;
            for (int i = 0; i < 3; i++)
            {
                var k = new Kiln { x = i == 1 ? (Abs(cx - cx0) < 130 ? cx : cx0) : Lo + arena.w * (i == 0 ? .235f : .765f), s = i == 1 ? 1.12f : .94f }; Vector2 at = U.W(k.x, GY - 4); k.mouth = Keep(Art.Put(g.actors, "boss/vitrius.mouth", Art.Back + 1, at, k.s)); k.fire = Keep(Art.Put(g.actors, "boss/vitrius.fire.flame", Art.Back + 2, at, k.s, 0, false)); k.front = Keep(Art.Put(g.actors, "boss/vitrius.fire.flame", Art.Back + 6, at, k.s, 0, false)); k.shut = Keep(Art.Put(g.actors, "boss/vitrius.shutter", Art.Back + 8, at, k.s)); k.shut.maskInteraction = SpriteMaskInteraction.None; k.lamp = Keep(Art.Lamp(g.actors, Css("#ff9a4a"), 0, 9, at + new Vector2(0, 3))); kilns.Add(k);
            }
            for (int i = 0; i < 4; i++) { float X = Lo + arena.w * (.5f + (i - 1.5f) * .215f), top = room.CeilingAbove(X, GY - 200); var q = new Hook { x = X, top = top, len = Max(100, GY - 112 - Grip.y * 32 - top) }; q.line = Rope(.62f, Art.Actor - 6); hooks_.Add(q); }
            orbPic = Keep(Art.Put(g.actors, "boss/vitrius.orb", Art.Actor + 16)); orbCrack = Keep(Art.Put(g.actors, "boss/vitrius.orbcrack", Art.Actor + 17, default, 1, 0, false)); divePic = Keep(Art.Put(g.actors, "boss/vitrius.dive.flame", Art.Actor + 8, default, 1, 0, false)); orbPic.enabled = orbCrack.enabled = divePic.enabled = false;
            wakeLine = Keep(Art.Thread(g.actors, .5f, Art.Actor + 7)); wakeLine.sharedMaterial = hotMat; wakeLine.textureScale = new Vector2(.24f, 1); wakeLine.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .05f)); wakeLine.enabled = false; hidden = true; depth = 1;
        }
        LineRenderer Rope(float width, int order) { var l = Keep(Art.Thread(g.actors, width, order)); l.sharedMaterial = linkMat; l.widthMultiplier = width; l.textureScale = new Vector2(.5f / (width * 2), 1); l.numCapVertices = l.numCornerVertices = 0; return l; }
        void Workshop(float dt)
        {
            foreach (var k in kilns)
            {
                k.heat += (k.to - k.heat) * U.Damp(7, dt); k.open += (k.openTo - k.open) * U.Damp(9, dt); float f = k.heat * (.5f + .5f * k.open), w = 1 + Sin(age * 9 + k.x) * .03f; k.fire.enabled = k.heat > .04f; k.front.enabled = k.open > .1f && k.heat > .3f; k.fire.transform.localScale = new Vector3(.98f * w, Mathf.Clamp(.2f + f * .85f, 0, 1.0f) * (1 + Sin(age * 13 + k.x) * .05f), 1) * k.s; k.front.transform.localScale = new Vector3(-.94f * w, Mathf.Clamp(f * .3f, 0, .55f) * (1 + Sin(age * 15 + k.x + 2) * .09f), 1) * k.s;
                k.shut.transform.localScale = new Vector3(1, Max(.06f, 1 - k.open * .94f), 1) * k.s; k.shut.transform.position = U.W(k.x, GY - 4 - k.open * .94f * 250 * k.s); k.lamp.intensity = f * 1.5f + Sin(age * 12 + k.x) * .05f;
                if (k.open > .5f && Rnd() < k.heat * .12f) fx.Spark(k.x + Rand(-60, 60), GY - Rand(20, 200), 1, Hot, 130, -1.57f, .8f, .1f, .9f);
            }
            foreach (var q in hooks_)
            {
                if (q.held) { var H = Sim(Grip); q.a = Atan2(H.x - q.x, H.y - q.top); q.va = 0; q.line.SetPosition(0, U.W(q.x, q.top)); q.line.SetPosition(1, U.W(H.x, H.y)); continue; }
                q.va += (-q.a * 16 - q.va * 2.2f) * dt; q.a += q.va * dt; q.line.SetPosition(0, U.W(q.x, q.top)); q.line.SetPosition(1, U.W(q.x + Sin(q.a) * q.len, q.top + Cos(q.a) * q.len));
            }
            foreach (var l in ladles)
            {
                l.y += (l.to - l.y) * U.Damp(5, dt); l.pic.transform.position = U.W(l.x, l.y); l.pic.transform.rotation = Quaternion.Euler(0, 0, l.tip * 62 * (l.x < cx0 ? -1 : 1)); l.chain.SetPosition(0, U.W(l.x, l.top)); l.chain.SetPosition(1, U.W(l.x, l.y + 4)); l.pour.enabled = l.pouring; float s = l.x < cx0 ? 1 : -1; if (l.pouring) { l.pour.widthMultiplier = .8f + Sin(age * 40) * .06f; l.pour.SetPosition(0, U.W(l.x + s * 34, l.y + 58)); l.pour.SetPosition(1, U.W(l.x + s * 44, GY - 4)); if (Rnd() < .7f) fx.Spark(l.x + s * 44, GY - 8, 2, Hot, 300, -1.57f, 2, .16f, .5f); }
            }
            foreach (var p in pools)
            {
                float k = Mathf.Clamp01(p.k); p.pic.enabled = k > .01f; p.pic.transform.position = U.W(p.x + p.w / 2, GY - 1); p.pic.transform.localScale = new Vector3(p.w / 320 * k, .85f + .15f * Sin(age * 2 + p.x), 1); p.lamp.intensity = k * (1 + Sin(age * 3 + p.x) * .12f); if (mode == "fight" && k > .7f)
                {
                    hits.Add(new Box(p.x + 6, GY - 12, p.w - 12, 16)); if (Rnd() < .08f) fx.Spark(p.x + Rand(10, p.w - 10), GY - 6, 1, Hot, 150, -1.57f, .8f, .14f, .8f);
                    if (bead.m.b.y + bead.m.b.h > GY - 10 && bead.cx > p.x - 2 && bead.cx < p.x + p.w + 2) { bead.Knock((cx0 > bead.cx ? 1 : -1) * 430, .3f); bead.m.vy = -620; Sfx("splash", .8f, .7f); }   // it throws you back out
                }
            }
            for (int i = patches.Count - 1; i >= 0; i--)
            {
                var p = patches[i]; p.t += dt * speedMul; float k = p.t / p.tell; if (p.t >= p.tell + p.burn || mode != "fight") { Kit.Kill(p.pic.gameObject); patches.RemoveAt(i); continue; }
                if (k < 1) p.pic.color = Color.white.A(.15f + .6f * k + .15f * Sin(p.t * (14 + 20 * k))); else { if (!p.lit) { p.lit = true; Splash(p.x + p.w / 2, p.w + 10, p.burn); Sfx("burst", .5f, .8f); } p.pic.color = Color.white; hits.Add(new Box(p.x + 4, GY - 44, p.w - 8, 46)); }
            }
        }
        float cx0; static readonly Vector2 Grip = new Vector2(.6f, 9.4f);
        void Heat(float X, float W, float tell, float burn) { Warn(X, GY - 44, W, 44, tell); patches.Add(new Patch { x = X, w = W, tell = tell, burn = burn, pic = Art.Put(g.actors, "boss/vitrius.pool.flame", Art.Actor - 3, U.W(X + W / 2, GY - 1), 1, 0, false) }); patches[patches.Count - 1].pic.transform.localScale = new Vector3(W / 320, .6f, 1); }
        /// A tongue of fire out of a furnace, over whoever steps through.
        void Tongue(float X, float s, float life = .45f) => Mark("boss/vitrius.fire.flame", Art.Actor + 14, X, GY, life, false, (d, k) => { float up = Mathf.Clamp01(d.t / .09f) * Mathf.Clamp01((1 - k) / .45f); d.r.transform.localScale = new Vector3((.8f + .35f * up) * s, up * 1.02f * s * (1 + Sin(d.t * 50) * .05f), 1); });
        Kiln Near(float X, Kiln not = null) { Kiln b = null; foreach (var k in kilns) if (k != not && (b == null || Abs(k.x - X) < Abs(b.x - X))) b = k; return b; }
        void At(float X, float B) { x = X - w / 2; y = B - h; }
        float PoolW => pools.Count > 0 ? pools[0].w : 0; float L1 => Lo + PoolW; float R1 => Hi - PoolW;
        float In(float X, float m = 90) => Clamp(X, L1 + m, R1 - m);

        // ================================================================= how he gets about
        IEnumerator Run(float X, float speed, float max = .9f)
        {
            X = Clamp(X, Lo + 80, Hi - 80); lean = 11; gait = speed / 210; float was = facing; for (float t = 0; t < max && Abs(X - cx) > speed * F; t += F) { facing = X > cx ? 1 : -1; x += facing * speed * F; walking = true; yield return null; } walking = false; gait = 1; lean = 0; FacePlayer();
        }
        /// An arc: to X, ending `high` px off the floor.
        IEnumerator Fly(float X, float high, float T, float up, bool turnTo = true)
        {
            X = Clamp(X, Lo + 80, Hi - 80); noPhysics = true; vx = vy = 0; aloft = true; float x0 = cx, b0 = Base, b1 = GY - high; if (turnTo && Abs(X - cx) > 30) facing = X > cx ? 1 : -1; Sfx("leap", .8f, .7f); if (b0 > GY - 8) { Squash(.86f, 1.16f); fx.Dust(cx, GY, 8, look.dust, 180); }
            for (float t = 0; t < T; t += F) { float k = Min(1, t / T); At(x0 + (X - x0) * k, Min(GY, b0 + (b1 - b0) * k - up * 4 * k * (1 - k))); yield return null; } At(X, b1); if (high <= 0) Land(); FacePlayer();
        }
        void Land() { At(cx, GY); noPhysics = aloft = false; vx = vy = 0; Squash(1.18f, .8f); fx.Dust(cx, GY, 12, look.dust, 200); Sfx("land", 1, .7f); Shake(3, .15f); }
        /// To within reach of Bead, however far that is.
        IEnumerator Close(float d) { float X = In(bead.cx - DirTo() * d); if (Abs(X - cx) > 420) yield return Fly(X, 0, .5f, 170); else if (Abs(X - cx) > 40) yield return Run(X, phase > 2 ? 780 : phase > 1 ? 680 : 600, .75f); FacePlayer(); }
        /// Straight down on somebody, pipe first.
        IEnumerator Pound(float X, float wait_, float up = 0)
        {
            X = In(X); float b0 = Base, x0 = cx; Warn(X - 100, GY - 150, 200, 150, wait_ + .14f); tele = wait_; pipe = -2.1f; gob = 1; glow = 1; len = Long; for (float t = 0; t < wait_; t += F) { float k = Min(1, t / wait_), e = 1 - (1 - k) * (1 - k); At(x0 + (X - x0) * e, b0 - up * e); yield return null; }
            snap = true; b0 = Base; for (float t = 0; t < .14f; t += F) { float k = t / .14f; pipe = -2.1f + 2.75f * k; At(X, b0 + (GY - b0) * k * k); yield return null; } snap = false; pipe = .5f; crouch = 1; lean = 12; Land(); Sfx("slam", 1.3f); Shake(10, .35f); g.HitStop(.04f); Zone(X - 100, GY - 150, 200, 150, .1f); Zone(X - 115, GY - 28, 230, 28, .35f); Splash(X, 260, .45f); fx.Spark(X, GY - 10, 26, Hot, 640, -1.57f, 2.4f, .2f, .5f);
            foreach (int d in phase > 1 ? new[] { -1, 1 } : new[] { DirTo() }) Shockwave(X + d * 110, d, 430, 32, new Opt { color = "#ff9040", life = phase > 1 ? 1.3f : .9f });
        }
        /// The gather has set hard to the floor and he has to wrench it free: the time to hit him.
        IEnumerator Stuck(float T) { open = 1; nod = 8; gob = 1; T = Rec(T); for (float t = 0; t < T; t += F) { lean = 12 + Sin(t * 26) * 2.4f; yield return null; } fx.Bits(Tip.x, GY - 8, 8, Glass, 300); Sfx("clink"); Pose0(); }
        IEnumerator Dizzy(float T) { open = 1; crouch = .7f; T = Rec(T); for (float t = 0; t < T; t += F) { nod = 6 + Sin(t * 7) * 9; lean = Sin(t * 7 + 1) * 4; yield return null; } Pose0(); }

        // ================================================================= in at one furnace and out of another
        IEnumerator Kilns()
        {
            int n = phase; for (int i = 0; i < n; i++)
            {
                var a = Near(cx); foreach (var k in kilns) k.openTo = 1; if (Abs(a.x - cx) > 330) yield return Fly(a.x, 0, .42f, 130); else yield return Run(a.x, 640, .6f); a.to = 1.3f; Sfx("burst", .9f, .7f); Tongue(a.x, .9f); hittable = false; for (float t = 0; t < .16f; t += F) { depth = t / .16f * .8f; yield return null; } hidden = true; fx.Spark(a.x, GY - 110, 22, Hot, 520); a.to = .5f; yield return i == 0 ? .22f : .12f;
                Kiln b = null; if (Rnd() < .65f) b = Near(bead.cx + bead.m.vx * .4f, a); else { var l = kilns.FindAll(k => k != a); b = l[Rnd() < .5f ? 0 : 1]; } b.to = 1.35f; float T = phase > 2 ? .5f : .6f; Warn(b.x - 105, GY - 240, 210, 240, T); tele = T; Sfx("charge", 1, 1.2f); for (float t = 0; t < T; t += F) { if (Rnd() < .5f) fx.Spark(b.x + Rand(-80, 80), GY - Rand(10, 200), 2, Hot, 260, -1.57f, 1.4f, .14f, .5f); yield return null; }
                At(b.x, GY); px = x; py = y; hidden = false; hittable = true; FacePlayer(); Tongue(b.x, 1.12f, .5f); Sfx("explode", .8f, 1.2f); Shake(7); Zone(b.x - 105, GY - 240, 210, 240, .16f); fx.Spark(b.x, GY - 120, 30, Hot, 760); depth = .5f; gob = 1; glow = 1; len = Long; pipe = -2; lean = -6; for (float t = 0; t < .1f; t += F) { depth = .5f * (1 - t / .1f); yield return null; } depth = 0; b.to = .5f;
                if (i < n - 1 || Rnd() < .5f) { float X = In(bead.cx + bead.m.vx * .15f); noPhysics = aloft = true; yield return Pound(X, .5f, 190); if (i < n - 1) { yield return .12f; Pose0(); } }
                else yield return Lance();
            }
            foreach (var k in kilns) { k.openTo = .35f; k.to = .35f; } yield return Stuck(1.05f);
        }
        /// Head down behind the pipe, the hot end a hand above the floor.
        IEnumerator Lance()
        {
            FacePlayer(); int d = facing; float far = d > 0 ? Min(Hi - 80, cx + 720) : Max(Lo + 80, cx - 720), a0 = Min(cx + d * 60, far + d * 230), a1 = Max(cx + d * 60, far + d * 230); a0 = Max(a0, Lo); a1 = Min(a1, Hi); crouch = 1; lean = 15; pipe = .46f; len = Long; gob = 1; Warn(Min(a0, a1), GY - 74, Abs(a1 - a0), 74, .5f); tele = .5f; Sfx("charge"); yield return .5f; Sfx("dash", 1.2f, .7f); walking = true; gait = 5; ramTip = true;
            while (Abs(far - cx) > 1300 * F) { x += d * 1300 * F; if (Rnd() < .8f) fx.Spark(Tip.x, GY - 8, 2, Hot, 360, -1.57f, 1.6f, .18f, .4f); yield return null; } ramTip = false; walking = false; gait = 1; Shake(6); Sfx("slam", 1, 1.1f); Splash(Tip.x, 150, .4f); FacePlayer(); facing = d;
        }
        bool ramTip;

        // ================================================================= along the chains
        IEnumerator SwingAcross(bool drip, int passes)
        {
            int d = cx < cx0 ? 1 : -1; const float Am = .96f; float T = phase > 2 ? .44f : phase > 1 ? .48f : .54f; gob = 1; glow = 1; len = 190; pipe = 1.05f; for (int q = 0; q < passes; q++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var k = hooks_[d > 0 ? i : 3 - i]; Vector2 Hand(float a) => new Vector2(k.x + Sin(a) * k.len, k.top + Cos(a) * k.len); Vector2 Mid(float a) { roll = a * Mathf.Rad2Deg * .8f; var v = Rot(new Vector2(-facing * Grip.x, Grip.y - h / 64), roll); var H = Hand(a); return new Vector2(H.x - v.x * 32, H.y + v.y * 32); }
                    facing = d; hangTo = 1; raise = 1; aloft = noPhysics = true; float x0 = cx, y0 = cy, r0 = roll; var m = Mid(-Am * d); float r1 = roll, gap = i == 0 && q == 0 ? Clamp((new Vector2(x0, y0) - m).magnitude / 900, .28f, .6f) : .14f, hop = i == 0 && q == 0 ? 60 : 16; if (i == 0 && q == 0) Sfx("leap", .9f, .7f);
                    if (drip) foreach (float o in phase > 1 ? new[] { -.5f, .5f } : new[] { .5f }) { float X = k.x + d * o * arena.w * .215f + Rand(-24, 24); if (X > L1 + 20 && X < R1 - 20) { float wait_ = gap + T * (o < 0 ? .12f : .85f); Warn(X - 26, GY - 200, 52, 200, wait_ + .2f); Drip(X, wait_); } }
                    for (float t = 0; t < gap; t += F) { float e = t / gap; roll = Mathf.LerpAngle(r0, r1, e); SetC(x0 + (m.x - x0) * e, y0 + (m.y - y0) * e - hop * 4 * e * (1 - e)); yield return null; }
                    k.held = true; on = k; Sfx("clink", .8f, .7f); ram = true; for (float t = 0; t < T; t += F) { float a = -Am * d * Cos(PI * Min(1, t / T)); m = Mid(a); SetC(m.x, m.y); nod = -8; if (Rnd() < .5f) { var p = Tip; fx.Spark(p.x, p.y, 1, Hot, 160, 1.57f, 1, .16f, .5f); } yield return null; }
                    k.held = false; k.va = d * .8f; on = null; if (q == passes - 1 && i >= 1 && Abs(bead.cx - cx - d * 60) < 190) break;
                }
                d = -d;
            }
            hangTo = 0; raise = 0; ram = false; roll = 0; nod = 0;
        }
        /// A drop off the end of the pipe, falling where the chalk said, and burning there a moment.
        void Drip(float X, float after) { int id_ = ++drips; g.After(after / speedMul, () => { if (dead || mode != "fight" || stunned) return; float Y = Max(arena.y + 60, GY - 260); Fire(X, Y, 0, 260, new Opt { art = "boss/vitrius.gob.flame", tint = Color.white, r = 13, gravity = 2400, life = 1, onDie = s => { if (s.life <= 0 || mode != "fight") return; Splash(X, 110, .8f); Zone(X - 46, GY - 24, 92, 24, .7f); fx.Spark(X, GY - 6, 8, Hot, 300, -1.57f, 2, .16f, .4f); } }); }); } int drips;
        IEnumerator Swing_()
        {
            foreach (var q in hooks_) q.va += Rand(-1f, 1f); yield return SwingAcross(true, phase > 1 ? 2 : 1); yield return Pound(bead.cx + bead.m.vx * .2f, phase > 2 ? .42f : .5f, 40); yield return Stuck(1.05f);
        }

        // ================================================================= the great bubble: he blows it round himself and goes bounding about in it
        IEnumerator Bubble()
        {
            FacePlayer(); const float R = 142; if (DistX() < 230) yield return Fly(In(cx - DirTo() * 260, 140), 0, .42f, 120, false); crouch = .55f; puff = 1; glow = 1; nod = 12; pipe = -.9f; len = 60; tele = .75f; Sfx("grow", 1, .7f); cracks = 0; orb = true; WarnCircle(cx, GY - R, R, .75f); for (float t = 0; t < .75f; t += F) { float k = t / .75f; orbR = Lerp(16, R, 1 - (1 - k) * (1 - k)); puff = 1; yield return null; } orbR = R; ram = true; noPhysics = true; nod = 0;
            int n = phase + 2; float lift = 16; for (int i = 0; i < n && cracks < 4; i++)
            {
                float X = Clamp(bead.cx + bead.m.vx * .22f, Lo + R, Hi - R), x0 = cx, T = phase > 2 ? .6f : phase > 1 ? .66f : .74f; if (Abs(X - x0) > 640) X = x0 + Sign(X - x0) * 640; facing = X > cx ? 1 : -1; Warn(X - 104, GY - 54, 208, 54, T); Sfx("leap", .8f, .6f); walking = true; gait = 2.2f; float up = i % 2 == 0 ? 200 : 260; if (GY - up - 2 * R < arena.y) up = GY - 2 * R - arena.y - 6;
                for (float t = 0; t < T; t += F) { float k = t / T; At(x0 + (X - x0) * k, GY - lift - up * 4 * k * (1 - k)); orbTurn -= (X - x0) / T * F / R * Mathf.Rad2Deg; yield return null; } At(X, GY - lift); Sfx("glassHit", .9f, .7f); Sfx("slam", .7f); Shake(7, .25f); orbSq = 1; Zone(X - 104, GY - 40, 208, 40, .1f); fx.Ring(X, GY - 6, 20, 150, .3f, Glass); fx.Dust(X, GY, 12, look.dust, 260);
                if (phase > 1) foreach (int d in new[] { -1, 1 }) Shard(X + d * 120, GY - 14, d * 360, 0, new Opt { r = 8, life = 1.5f }); yield return phase > 2 ? .06f : .12f;
            }
            Pop(); ram = false; walking = false; gait = 1; At(cx, GY); noPhysics = false; for (int i = 0; i < 9; i++) { float a = -PI + .3f + i / 8f * (PI - .6f); Shard(cx + Cos(a) * R, GY - R + Sin(a) * R, Cos(a) * 340, Sin(a) * 340, new Opt { r = 8, life = 2, gravity = 420 }); } yield return Dizzy(cracks >= 4 ? 1.9f : 1.25f);
        }
        float orbSq; void Pop() { if (!orb) return; orb = false; Sfx("glassHit", 1.4f); Sfx("burst"); Shake(6); fx.Bits(cx, Base - 118, 44, Glass, 620, -1.57f, TAU, .36f, .9f); fx.Ring(cx, Base - 118, 90, 230, .35f, Glass); }
        protected override void OnHurt(float dmg, string src) { if (!orb || !ram) return; cracks++; Sfx("iceCrack", .9f, 1.2f); fx.Bits(bead.cx, bead.cy, 8, Glass, 320); }

        // ================================================================= the bricks he stokes
        IEnumerator Stoke()
        {   // every other stretch of floor glows and then burns, and then the ones between, while he goes over on the chains
            FacePlayer(); crouch = 1; lean = 10; raise = 1; tele = .4f; Sfx("charge", 1.1f, .8f); yield return .35f; crouch = 0; Sfx("slam", .9f); Shake(6); int n = Mathf.Max(5, Mathf.RoundToInt((R1 - L1) / 150)); float W = (R1 - L1) / n; int odd = Rnd() < .5f ? 0 : 1; void Lay(int o) { for (int i = 0; i < n; i++) if (i % 2 == o) Heat(L1 + i * W + 4, W - 8, 1.15f, .75f); } Lay(odd); g.After(1.95f / speedMul, () => { if (mode == "fight" && !dead) Lay(1 - odd); });
            yield return SwingAcross(false, 1); yield return .1f; yield return Pound(bead.cx, .55f, 30); yield return Stuck(1.1f);
        }

        // ================================================================= what is left of him, thrown
        IEnumerator Hurl()
        {
            FacePlayer(); crouch = 1; kneel = .5f; flare = 1.4f; tele = .6f; Sfx("charge", 1.2f, .8f); for (float t = 0; t < .5f; t += F) { var c = CorePos; fx.Spark(c.x, c.y, 2, White, 360); yield return null; }
            noPhysics = true; float m = 64, top = Max(arena.y, room.CeilingAbove(cx0, GY - 200)) + m; SetC(cx, GY - 74); px = x; py = y; dive = true; wake.Clear(); Sfx("splash", 1.1f, .6f); fx.Bits(cx, cy, 24, Hot, 420); int side = bead.cx < cx ? -1 : 1, legs = 7; Vector2 To(int i)
            {   // wall, floor, ceiling, floor ... and every floor is where Bead is
                switch (i % 4) { case 0: { float X = side < 0 ? Lo + m : Hi - m; side = -side; return new Vector2(X, GY - Rand(170, 270)); } case 2: return new Vector2(Clamp(bead.cx + Rand(-200, 200), Lo + 380, Hi - 380), top); default: return new Vector2(Clamp(bead.cx + bead.m.vx * .12f, Lo + 70, Hi - 70), GY - 58); }
            }
            for (int i = 0; i < legs; i++)
            {
                var from = new Vector2(cx, cy); var to = To(i); if ((to - from).magnitude < 150) to.x = Clamp(to.x + (from.x < cx0 ? 260 : -260), Lo + m, Hi - m); var v = to - from; float L = v.magnitude, tell = i == 0 ? .55f : .42f; diveTo = Atan2(v.y, v.x); WarnLine(from.x, from.y, to.x, to.y, 64, tell); tele = tell; for (float t = 0; t < tell; t += F) { diveA = Mathf.LerpAngle(diveA * Mathf.Rad2Deg, diveTo * Mathf.Rad2Deg, .2f) * Mathf.Deg2Rad; diveSquash = Lerp(diveSquash, .35f, .16f); if (Rnd() < .3f) fx.Spark(cx, cy, 1, Hot, 120, 1.57f, 1, .16f, .6f); yield return null; }
                diveA = diveTo; diveSquash = -.18f; ram = true; Sfx("throw", 1.2f, .7f); float T = L / 1650; for (float t = 0; t < T; t += F) { var p = from + v * (t / T); SetC(p.x, p.y); yield return null; } SetC(to.x, to.y); ram = false; diveSquash = .7f; Sfx("splash", 1, .7f); Sfx("slam", .7f); Shake(7, .25f); Mark("boss/vitrius.splat.flame", Art.Actor + 6, to.x + Cos(diveA) * 40, to.y + Sin(diveA) * 40, .5f, false, (d, k) => { d.r.transform.localScale = Vector3.one * (.9f + k * .7f); d.r.color = Color.white.A(1 - k); }); fx.Bits(to.x, to.y, 14, Hot, 460, diveA + PI, 2.4f);
                if (to.y > GY - 80) { Splash(to.x, 210, .9f); Zone(to.x - 90, GY - 34, 180, 34, .8f); foreach (int d in new[] { -1, 1 }) Fire(to.x + d * 40, GY - 50, d * 230, -430, new Opt { art = "glob", color = "#ff9040", r = 10, gravity = 1100, life = 2 }); }
            }
            if (cy < GY - 100) { float y0 = cy; for (float t = 0; t < .3f; t += F) { SetC(cx, y0 + (GY - 60 - y0) * t * t / .09f); yield return null; } } float X1 = cx; dive = false; At(In(X1), GY); noPhysics = false; fx.Bits(cx, GY - 60, 30, Hot, 420); Sfx("glassHit"); kneel = 1; crouch = 1; lean = 14; nod = 16; open = 1; glow = .1f; yield return Rec(2.1f); Pose0(); yield return .15f;
        }
        float diveTo, roll, hangTo;

        // ================================================================= phases, first the pouring
        IEnumerator Pour()
        {   // up a chain; two ladles come down over the ends of the room and tip
            noStagger = true; hittable = false; Sfx("bossRoar", 1.1f); Shake(8, .7f); g.cam.Punch(1); g.hud.Flash(Css("#ff9646").A(.3f), .3f); Hook k = hooks_[cx < cx0 ? 1 : 2]; var grab = new Vector2(k.x, k.top + k.len); facing = bead.cx < k.x ? -1 : 1; float W = Mathf.Round(arena.w * .19f / 32) * 32;
            if (ladles.Count == 0) Wide(1.8f); if (ladles.Count == 0) foreach (float X in new[] { Lo + W * .42f, Hi - W * .42f }) { float top = room.CeilingAbove(X, GY - 260); ladles.Add(new Ladle { x = X, top = top, y = top - 130, to = GY - 250, pic = Keep(Art.Put(g.actors, "boss/vitrius.ladle", Art.Actor - 4)), chain = Rope(.4f, Art.Actor - 5), pour = Pouring() }); }
            if (pools.Count == 0) foreach (float X in new[] { Lo, Hi - W }) { Warn(X, GY - 30, W, 30, 1.75f); pools.Add(new Pool { x = X, w = W, pic = Keep(Art.Put(g.actors, "boss/vitrius.pool.flame", Art.Actor + 7, default, 1, 0, false)), lamp = Keep(Art.Lamp(g.actors, Css("#ff8a3a"), 0, 9, U.W(X + W / 2, GY - 30))) }); }
            raise = 1; hangTo = 1; noPhysics = aloft = true; float x0 = cx, y0 = cy; var v = new Vector2(-facing * Grip.x, Grip.y - h / 64); var to = new Vector2(grab.x - v.x * 32, grab.y + v.y * 32); for (float t = 0; t < .5f; t += F) { float e = t / .5f; SetC(x0 + (to.x - x0) * e, y0 + (to.y - y0) * e - 160 * e * (1 - e)); yield return null; } k.held = true;
            for (int i = 0; i < 2; i++) { for (float t = 0; t < .28f; t += F) { SetC(to.x, to.y + 26 * Sin(t / .28f * PI)); yield return null; } Sfx("clink", 1.2f, .6f); Shake(5, .2f); } Mood("#ffc08a", .88f, 1.2f); foreach (var l in ladles) l.tip = .001f; for (float t = 0; t < .35f; t += F) { foreach (var l in ladles) l.tip = t / .35f; yield return null; } foreach (var l in ladles) { l.tip = 1; l.pouring = true; } Sfx("splash", 1.2f, .5f); Shake(7, .8f);
            for (float t = 0; t < .85f; t += F) { foreach (var p in pools) p.k = Mathf.Clamp01(t / .7f) * .99f; if (bead.cx < Lo + W + 10 || bead.cx > Hi - W - 10) if (bead.m.b.y + bead.m.b.h > GY - 30 && t > .3f) bead.Knock((bead.cx < cx0 ? 1 : -1) * 460, .12f); yield return null; } foreach (var p in pools) p.k = 1; foreach (var l in ladles) { l.pouring = false; l.tip = .1f; l.to = l.top - 160; }
            // and a shelf of glass over each, to stand on
            if (shelves.Count == 0) { int n = Mathf.Min(4, Mathf.RoundToInt(W / 32) - 3); foreach (int X in new[] { Tile(Lo) + 1, Tile(Hi - 1) - n }) { Carve(X, FloorTy - 4, n, 1, '='); shelfAt.Add(new Vector2Int(X, n)); var s = Keep(Art.Put(g.actors, "boss/vitrius.shelf", Art.Actor - 2, U.W(X * 32 + n * 16, (FloorTy - 4) * 32))); s.transform.localScale = new Vector3((n * 32 + 14) / 160f, 1, 1); shelves.Add(s.gameObject); fx.Bits(X * 32 + n * 16, (FloorTy - 4) * 32, 14, Glass, 260); } Sfx("glassHit", .8f, 1.3f); }
            k.held = false; k.va = 1; Wide(1.3f); hangTo = raise = 0; hittable = true; noStagger = false; yield return Pound(bead.cx, .5f, 20); yield return .15f; Pose0(); Chain("bubble");
        }
        LineRenderer Pouring() { var l = Keep(Art.Thread(g.actors, .5f, Art.Actor - 3)); l.sharedMaterial = hotMat; l.textureScale = new Vector2(.24f, 1); l.enabled = false; l.numCapVertices = 5; return l; }
        void Shelves() { for (int i = 0; i < shelves.Count; i++) { var q = shelfAt[i]; Carve(q.x, FloorTy - 4, q.y, 1, ' '); fx.Bits(q.x * 32 + q.y * 16, (FloorTy - 4) * 32, 26, Glass, 420); if (shelves[i]) shelves[i].SetActive(false); } shelves.Clear(); shelfAt.Clear(); }

        // ================================================================= phases
        IEnumerator Burst()
        {   // the vessel goes
            noStagger = true; hittable = false; raise = .6f; flare = 1.3f; kneel = .6f; lean = 6; tele = .8f; Sfx("charge", 1.3f); Shake(5, .8f); for (float t = 0; t < .8f; t += F) { if (Rnd() < .5f) { var q = CorePos; fx.Spark(q.x, q.y, 3, White, 500); } yield return null; }
            broken = true; kneel = 0; raise = 1; lean = -9; nod = -16; Sfx("glassHit", 1.5f); Sfx("explode"); Sfx("bossRoar", 1.4f, .8f); Shake(13, 1); g.SlowMo(.3f, .4f); g.cam.Punch(1); g.hud.Flash(Css("#ffaa5a").A(.5f), .4f); var c = CorePos; fx.Bits(c.x, c.y, 40, Glass, 720, -1.57f, TAU, .4f, 1.1f); fx.Spark(c.x, c.y, 40, Hot, 900); fx.Ring(c.x, c.y, 20, 340, .6f, Hot); if (DistX() < 170) bead.Knock(DirTo() * 420, .15f);
            for (int i = 0; i < 6; i++) { float a = -PI + .25f + i / 5f * (PI - .5f); Shard(c.x, c.y - 20, Cos(a) * 620, Sin(a) * 620 - 80, new Opt { r = 11, gravity = 900, life = 3, stick = true, stickLife = 2.2f, pogo = "break", onStick = p => g.snd.Play("clink") }); }   // these stay a while
            Shelves(); Mood("#ffa06a", .76f, 1.2f); foreach (var k_ in kilns) { k_.openTo = 1; k_.to = 1; } yield return .7f; Pose0(); hittable = true; noStagger = false; yield return .1f; Chain("hurl");
        }
        protected override void OnPhase(int n) { if (n == 2) Interrupt(Pour()); if (n == 3) { speedMul *= 1.08f; Interrupt(Burst()); } }
        protected override void OnRecover() { hittable = true; }
        protected override void OnDeath() { OnInterrupt(); foreach (var k in kilns) { k.to = .1f; k.openTo = .2f; } noPhysics = true; if (orbit != null) { foreach (var it in orbit.items) it.Key.dead = true; orbit = null; } broken = true; raise = 1; pipe = -1.3f; flare = 1; lean = -8; nod = -18; g.cam.focus = new Vector2(cx, GY - 140); g.cam.focusZoom = .8f; }
        protected override void OnFinish()
        {
            g.cam.focus = null; var c = CorePos; fx.Bits(c.x, c.y, 60, Glass, 900, -1.57f, TAU, .4f, 1.6f); fx.Spark(c.x, c.y, 50, Hot, 900, 0, TAU, .2f, .8f); fx.Ring(c.x, c.y, 30, 520, 1.2f, Hot); Shake(14, 1.2f); Sfx("glassHit", 1.5f); Sfx("explode"); g.hud.Banner("The kiln goes quiet", "Shelves and shelves of copies, and not one of them lit.");
        }

        // ================================================================= the puppet
        void Shade()
        {   // far back in the fire he is small and dark, all but the eyes
            group.sortingOrder = depth > .02f ? Art.Back + 4 : Art.Actor + 5; if (depth <= 0) { if (tinted) { tinted = false; foreach (var q in parts.Values) q.color = Color.white.A(q.color.a); } return; }
            tinted = true; body.localScale *= Lerp(1, .66f, depth); body.localPosition += new Vector3(0, .55f * depth); foreach (var kv in parts) if (!kv.Key.Contains("eye")) { var c = Color.Lerp(Color.white, new Color(.13f, .05f, .06f), Mathf.Clamp01(depth * 1.3f)); c.a = kv.Value.color.a * (kv.Key.Contains("glow") ? 1 - depth * .7f : 1); kv.Value.color = c; }
        }
        /// The bubble, and himself when he is nothing but melt.
        void Extras(float dt)
        {
            rig.root.gameObject.SetActive(!hidden && !dive); var c = Mid_(); bool show = orbShow > 0; orbPic.enabled = orb || show; orbCrack.enabled = orb && cracks > 0; if (orb || show) { float r = (show ? orbShow : orbR) / 32 / 4.7f, sq = 1 - orbSq * .14f * Cos(orbSq * 9); Vector2 p = show ? (Vector2)U.W(orbAt.x, orbAt.y) : new Vector2(c.x, c.y - h / 64 + (orbR - 14) / 32); foreach (var q in new[] { orbPic, orbCrack }) { q.transform.position = p; q.transform.localScale = new Vector3(r / sq, r * sq, 1); } orbPic.transform.rotation = Quaternion.Euler(0, 0, Sin(age * 3) * 5); orbCrack.transform.rotation = Quaternion.Euler(0, 0, orbTurn); orbCrack.color = Color.white.A(Min(1, .35f + cracks * .2f)); }
            divePic.enabled = dive; if (dive) { float a = -diveA * Mathf.Rad2Deg + 180; bool flip = Cos(diveA) > 0; divePic.transform.position = c; divePic.transform.rotation = Quaternion.Euler(0, 0, a); float k = .92f; divePic.transform.localScale = new Vector3(k * (1 - diveSquash * .45f), (flip ? -1 : 1) * k * (1 + diveSquash * .3f), 1); if (dt > 0) { wake.Insert(0, new Vector3(c.x, c.y, 0)); if (wake.Count > 16) wake.RemoveAt(16); } } else if (wake.Count > 0 && dt > 0) wake.RemoveAt(wake.Count - 1);
            wakeLine.enabled = wake.Count > 2; if (wakeLine.enabled) { wakeLine.widthMultiplier = 1.5f; wakeLine.startColor = Color.white.A(.8f); wakeLine.endColor = Color.white.A(0); wakeLine.positionCount = wake.Count; wakeLine.SetPositions(wake.ToArray()); }
        }
        Vector2 Mid_() { var p = tr.localPosition; return new Vector2(p.x, p.y + h / 64); }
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
            if (rig == null) return; Extras(dt); if (hidden || dive) { stream.enabled = splat.enabled = muzzle.enabled = arc.enabled = false; lamp.intensity = hidden ? 0 : 1.6f; lamp.transform.localPosition = new Vector3(0, 3.4f); return; } bool asleep = mode == "dormant", dying = mode == "dying"; float br = Sin(age * 2.1f), sag = Drop;
            foreach (var n in OnTorso) { var t = P(n); t.localPosition = Torso(t.localPosition); t.localRotation *= Quaternion.Euler(0, 0, leanC); } foreach (var n in OnHead) { var t = P(n); t.localPosition = Head(Neck + ((Vector2)t.localPosition - Neck) * Skull + new Vector2(0, br * .03f)); t.localRotation *= Quaternion.Euler(0, 0, leanC + nodC); t.localScale *= Skull; }
            void S(string n, float X, float Y) { var t = P(n); t.localScale = new Vector3(t.localScale.x * X, t.localScale.y * Y, 1); } void On(string n, bool v) => parts[n].enabled = v; void A(string n, float a) => parts[n].color = Color.white.A(Mathf.Clamp01(a));
            var cape = P("cape"); cape.localPosition = Torso(cape.localPosition); cape.localRotation = Quaternion.Euler(0, 0, leanC * .7f + Sin(age * 1.7f) * 1.4f + (walking ? 7 + Sin(stepPh * 2) * 2 : 0) + crouchC * 5 - raiseC * 5); cape.localScale = new Vector3(1 + sag * .06f, Mathf.Clamp((cape.localPosition.y - .1f) / 5.6f, .62f, 1.12f), 1); var ap = P("apron"); ap.localScale = new Vector3(1, Mathf.Clamp((ap.localPosition.y - .4f) / 2.6f, .4f, 1), 1);
            float sw = walking ? 1 : 0; void Step_(string a, int at, float X, float hx, float ph) { float q = stepPh + ph; var ft = new Vector2(X - Cos(q) * (.6f + .14f * (gait - 1)) * sw, .13f + Max(0, Sin(q)) * (.34f + .22f * Min(3, gait - 1)) * sw); var up_ = at == 0 ? new Vector2(-1.15f, 1.35f) : new Vector2(1.25f, .75f); if (hangC > .01f) up_ = Vector2.Lerp(up_, (at == 0 ? new Vector2(-.7f, .35f) : new Vector2(.75f, .5f)) + new Vector2(Sin(age * 7 + at) * .15f, 0), hangC); ft = Vector2.Lerp(ft, up_, airC); Leg(a, at, Hip + new Vector2(hx, -.04f - sag), ft, Max(0, Sin(q)) * 16 * sw + airC * (at == 0 ? 12 : 34)); } Step_("b", 0, -1.32f - .4f * crouchC, -.36f, 0); Step_("", 3, 1.3f + .5f * kneelC + .15f * crouchC, .36f, PI);
            float heat = flareC + blow * .5f + (phase > 1 ? .4f : 0); S("melt.flame", 1, 1 + Sin(age * 2.6f) * .03f + heat * .22f); P("melt.flame").localRotation *= Quaternion.Euler(0, 0, Sin(age * 1.9f) * 1.4f); float hk = 1 + heat * .4f + (broken ? .25f : 0) - (asleep ? .15f : 0); S("heart.flame", hk, hk); S("heart.glow", hk, hk); A("heart.glow", asleep ? .5f : .75f + heat * .3f); if (beam != null && beam.core) S("heart.flame", 1.15f + Sin(age * 50) * .08f, 1.15f + Sin(age * 50) * .08f);
            On("glass", !broken); On("broken", broken); On("spines", !broken && phase < 2); On("embers", !broken && phase > 1); On("stumps", broken); On("crack1", phase > 1 || dying); On("crack2", phase > 2 || dying); foreach (var n in new[] { "spines", "embers", "stumps" }) P(n).localRotation *= Quaternion.Euler(0, 0, tele > 0 ? Sin(age * 46) * .9f : br * .5f); float pf = Mathf.Clamp01(Max(puff, blow)); S("mask", 1 + pf * .09f, 1 - pf * .02f);
            A("eyes.glow", asleep || stunned || dying ? 0 : openC > .5f ? .25f : tele > 0 ? 1 : .55f); if (asleep || openC > .5f && mode == "fight") foreach (var n in new[] { "eye1.flame", "eye2.flame" }) S(n, 1, asleep ? .12f : .45f);
            // the pipe and what is on the end of it
            var pv = PivotArt; var dir = Dir(Ang); float L = Len / 32, deg = Ang * Mathf.Rad2Deg, r = GobR / 32; var pt = P("pipe"); pt.localPosition = pv; pt.localRotation = Quaternion.Euler(0, 0, deg); pt.localScale = new Vector3(L / 7.4f, 1, 1); var bt = P("butt"); On("butt", gobC > .05f); bt.localPosition = pv; bt.localRotation = pt.localRotation; bt.localScale = new Vector3(gobC, 1, 1); var tip = pv + dir * L; var tf = P("tip.flame"); tf.localPosition = tip - dir * .8f; tf.localRotation = pt.localRotation; A("tip.flame", .35f + glowC * .65f);
            var gb = P("gob.flame"); gb.localPosition = tip + dir * r * .62f; gb.localRotation = Quaternion.Euler(0, 0, deg + Sin(age * 3) * 4); gb.localScale = new Vector3(r * (1 + Sin(age * 7) * .05f), r * (1 - Sin(age * 7) * .05f), 1) * 1.05f; var gg = P("gob.glow"); gg.localPosition = gb.localPosition; gg.localScale = Vector3.one * (r * .8f + .25f); A("gob.glow", .35f + glowC * .5f);
            // far hand carries the pipe; near hand joins it for the mace, goes up for the big works, otherwise hangs
            float g1 = Lerp(Lerp(2.1f, 1.35f + .45f * Cos(pipeC), gobC), stunned ? 4.3f : 3.8f, carryC); var far = pv + dir * g1; elbow += ((far.x > -2 && far.y > 5.4f ? -1 : 1) - elbow) * U.Damp(14, dt); Limb("b", Torso(new Vector2(-1.38f, 5.3f)), far, elbow, deg - 78); var hang = Torso(new Vector2(2.15f + br * .05f, 2.1f)) + Vector2.up * sag * .55f; var up = Vector2.Lerp(Torso(new Vector2(2.0f + Sin(age * 5) * .08f, 9.2f)), Grip, hangC); var near = Vector2.Lerp(Vector2.Lerp(hang, up, raiseC), pv + dir * .45f, gobC); near = Vector2.Lerp(near, Grip, hangC); if (orb && ram || orb && orbR > 60) { float k_ = Mathf.Clamp01(orbR / 142); body.localScale *= Lerp(1, .8f, k_); foreach (var n in new[] { "spines", "embers", "stumps" }) S(n, Lerp(1, .55f, k_), Lerp(1, .55f, k_)); S("cape", Lerp(1, .62f, k_), Lerp(1, .8f, k_)); S("hood", Lerp(1, .9f, k_), 1); body.localPosition += new Vector3(0, .35f * k_); } Limb("", Torso(new Vector2(1.42f, 5.4f)), near, Lerp(Lerp(1, -1, raiseC), 1, gobC * (1 - hangC)), hangC > .5f ? 0 : gobC > .5f ? deg - 82 : float.NaN);
            if (flashT > 0) foreach (var n in new[] { "heart.glow", "gob.glow", "eyes.glow" }) parts[n].sharedMaterial = Art.Unlit; lamp.intensity = (asleep ? .45f : .8f) + heat * .6f + (broken ? .3f : 0) + Sin(age * 11) * .05f; lamp.transform.localPosition = Torso(Core);
            // the arc a swing leaves, and the molten stream
            Shade(); Vector2 gs = Sim(gb.localPosition); if (snap && gobC > .4f && dt > 0) { trail.Insert(0, U.W(gs.x, gs.y)); if (trail.Count > 9) trail.RemoveAt(9); } else if (trail.Count > 0 && dt > 0) trail.RemoveAt(trail.Count - 1); arc.enabled = trail.Count > 1; if (arc.enabled) { arc.widthMultiplier = 1.7f; arc.startColor = Color.white.A(.75f); arc.endColor = Color.white.A(0); arc.positionCount = trail.Count; arc.SetPositions(trail.ToArray()); }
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
