using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Bead's own image, stepped out of the glass: the same body (it runs on Bead's real motor), the same moves, used the way a good player
    /// uses them. It keeps its spacing, short-hops, waits for a missed swing and punishes it, rides pogos off your head, mends by rolling, and
    /// copies whatever you did last. In its last phase an echo peels off it and does everything again, half a second later.
    /// In the glass it is Bead, red and all, but half a second late. That is how to know it: later on there are three mirrors, and the late image is the real one.
    /// Then the room turns over, and at the very end the black glass comes off and there are two Beads.
    [BossId("reflection")]
    public class Reflection : Boss
    {
        const string A = "boss/reflection."; const float R = .5f, Delay = .5f; static readonly Color Cyan = Palette.Css("#5fd8dc"), Pale = Palette.Css("#d8f6ff"), Night = Palette.Css("#2b2b58");
        /// Everything needed to draw it, or its echo, at one moment.
        struct Shot_ { public float t, x, y, vx, vy, atk, sweep, sx, sy, rev; public int face, dir; public bool air, glide, curl, live; public Box? box; }
        readonly BeadMotor mot; MoveInput inp; string ctl = ""; int cometDir = 1; float stunT, spinUp; readonly List<(float t, Action fn)> timers = new List<(float, Action)>();
        int atkDir, swingN; float atkT = -1; bool hold, pogoed;                                   // its Bonk: 0 sideways, 1 up, 2 down
        string lastAct = ""; int sawSwing; float swingAt = -9; bool answered = true, sawJump, sawDash; Vector2Int sawDir;       // what Bead has been up to
        bool buffing, broken, echoOn, hurry; int buffs, cracks; float buffK, echoA, clock, home; readonly List<Shot_> tape = new List<Shot_>();
        readonly Twin me; Twin echoTwin; readonly SpriteRenderer frame, sheen, oval; readonly LineRenderer ring, axis; readonly UnityEngine.Rendering.Universal.Light2D lamp; float ovalT = 9, ovalL = 1, cue, lift = .74f, peek, axisK; int mood; bool dancing, woke;

        public Reflection(Game g, Marker m) : base(g, m, new BossCfg { id = "reflection", music = "boss_reflection", w = 24, h = 24, glints = 220, introTime = 2, staged = true, meet = 7, stagger = 55, staggerWindow = 2, staggerTime = 1.1f, noPhysics = true, warn = new Color(.59f, .92f, .96f) })
        {
            if (dead) return; faceTurns = false; home = cx; axisX = arena.cx; trigger = new Box(arena.x + 64, arena.y, arena.w - 128, groundY - arena.y - 6);   /* not while Bead is still coming up the shaft */ y = groundY - h; mot = new BeadMotor(); mot.Place(x, y); mot.grounded = true; mot.facing = -1; var c = mot.can; c.sap = c.dash = c.glide = c.dbljump = true; c.speed = 1.08f; mot.On += Moved; bead.m.On += Saw; sawSwing = bead.swing;
            var at = U.W(cx, groundY); frame = Art.Put(g.actors, A + "mirror", Art.Prop, at); sheen = Art.Put(g.actors, A + "sheen", Art.Actor + 4, at, 1, 0, false); oval = Art.Put(g.actors, A + "oval", Art.Actor + 6, at, 1, 0, false); oval.enabled = false;
            ring = Art.Thread(g.actors, .07f, Art.Actor + 5); axis = Art.Thread(g.actors, .05f, Art.Prop + 1); var mat = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/reflection.thread") }; ring.sharedMaterial = axis.sharedMaterial = mat; ring.enabled = axis.enabled = false; lamp = Art.Lamp(tr, Cyan, .3f, 4.5f, Vector2.up * R); if (rig != null) me = new Twin(rig, g.actors, Art.Actor, false) { red = true }; glasses.Add(new Glass_ { x = home, frame = frame, sheen = sheen });
        }
        public override void Gone()
        {
            if (mot == null) return; bead.m.On -= Saw; mot.On -= Moved; me?.Kill(false); echoTwin?.Kill(true); if (oval) Kit.Kill(oval.gameObject); foreach (var q in glasses) { q.img?.Kill(true); if (q.frame) Kit.Kill(q.frame.gameObject); if (q.sheen) Kit.Kill(q.sheen.gameObject); } foreach (var q in bars) { if (q.r) Kit.Kill(q.r.gameObject); room.dyn.Remove(q.solid); } if (veil) Kit.Kill(veil.gameObject); foreach (var l in new[] { ring, axis }) if (l) Kit.Kill(l.gameObject);
        }

        // ================================================================= the body: Bead's own motor, with a script for hands
        void Neutral() { inp.x = inp.y = 0; inp.jump = inp.dash = false; } void Jump(bool held = true) { inp.jumpP = true; inp.jump = held; } void Dash() => inp.dashP = inp.dash = true; void Face() => mot.facing = DirTo(); void After(float t, Action fn) => timers.Add((t / speedMul, fn));
        float L0 => arena.x; float L1 => arena.x + arena.w; float Rec(float t) => t * (red ? .5f : phase >= 3 ? .52f : phase == 2 ? .58f : .76f); int To(float dead = 8) { float d = bead.cx - cx; return Abs(d) > dead ? d > 0 ? 1 : -1 : 0; } bool NearWall(float m) => x - L0 < m || L1 - x - w < m; bool Low => mot.grounded && y + h > groundY - 6;
        void Body(float dt)
        {
            if (stunT > 0) { stunT -= dt; inp.x = 0; }
            if (ctl == "glass") { mot.vx = mot.vy = 0; mot.b.x = arena.cx - w / 2; mot.b.y = groundY - h; mot.grounded = true; }
            else if (ctl == "comet")
            {
                mot.vy = 0; mot.vx = cometDir * 1000; bool hit = room.MoveX(ref mot.b, cometDir * 1000 * speedMul * dt); if (mot.b.x <= L0 || mot.b.x + w >= L1) hit = true; fx.Fluff(cx, cy, 1, Night, 60, cometDir > 0 ? PI : 0, 1, .6f, .3f); fx.Spark(cx, cy, 1, Cyan, 260, cometDir > 0 ? PI : 0, .9f);
                if (hit) { ctl = ""; mot.vx = -cometDir * 220; mot.vy = -260; mot.grounded = false; Sfx("bonkWall"); Shake(5, .2f); Squash(.6f, 1.4f); Glass(mot.b.cx + cometDir * 12, cy, 10, 240); }
            }
            else if (ctl == "pound") { mot.vx = 0; mot.vy = 1350; if (room.MoveY(ref mot.b, 1350 * dt, true) == 1 || mot.b.y + h >= groundY) { mot.b.y = Min(mot.b.y, groundY - h); ctl = ""; mot.vy = 0; mot.grounded = true; Landed(); } }
            else mot.Step(inp, room, dt);
            inp.jumpP = inp.dashP = inp.abilityP = false; if (mot.b.x < L0) { mot.b.x = L0; mot.vx = Max(0, mot.vx); } if (mot.b.x + w > L1) { mot.b.x = L1 - w; mot.vx = Min(0, mot.vx); } if (mot.b.y < arena.y) { mot.b.y = arena.y; mot.vy = Max(0, mot.vy); } if (mot.b.y > groundY + 40) { mot.b.y = groundY - h; mot.vy = 0; }
            b = mot.b; vx = mot.vx; vy = mot.vy; grounded = mot.grounded; facing = mot.facing;
        }
        void Moved(string e, float v)
        {
            float X = mot.b.cx, Y = mot.b.y + h; switch (e)
            {
                case "jump": Sfx("jump", .8f, .8f); Squash(.74f, 1.32f); fx.Dust(X, Y, 4, look.top); break; case "hop": Sfx("dbljump", .8f, .8f); Squash(.7f, 1.35f); fx.Ring(X, Y, 4, 32, .3f, Cyan); break; case "walljump": Sfx("jump", .8f, .8f); Squash(1.25f, .8f); break; case "cling": Squash(.8f, 1.12f); break;
                case "dash": Sfx("dash", 1, .85f); Squash(1.45f, .72f); fx.Ring(X - v * 12, cy, 6, 30, .22f, Cyan); break; case "land": if (v > 380) { Squash(1.35f, .7f); fx.Dust(X, Y, 5, look.dust, 110); } break;
            }
        }
        void Glass(float X, float Y, int n, float sp) { fx.Bits(X, Y, n, Pale, sp, -1.57f, TAU, .2f, .7f); fx.Spark(X, Y, n / 2, Cyan, sp * 1.3f); }

        // ---- its Bonk
        void Bonk(int dir) { atkT = 0; atkDir = dir; hold = dir == 2; swingN++; Sfx("swing", 1, .82f); Squash(dir == 0 ? 1.22f : .86f, dir == 0 ? .84f : 1.2f); if (echoOn && dir != 2) { var q = Box_(dir); Warn(q.x, q.y, q.w, q.h, Delay * speedMul); } }
        Box Box_(int dir) => dir == 1 ? new Box(cx - 20, y - 44, 40, 50) : dir == 2 ? new Box(cx - 19, y + h - 6, 38, 46) : mot.facing > 0 ? new Box(x + w - 4, y - 6, 46, h + 12) : new Box(x - 42, y - 6, 46, h + 12);
        Box? AtkBox() => atkT < 0 || !hold && atkT > .13f ? (Box?)null : Box_(atkDir);
        public override IEnumerable<Box> HurtBoxes() { if (ctl == "glass") { foreach (var q in glasses) if (!q.broke && q.show > .5f) yield return new Box(q.x - 40, groundY - 150, 80, 150); yield break; } yield return new Box(cx - 15, cy - 15, 30, 30); }
        public override IEnumerable<Box> HitBoxes() { if (!stunned && ctl != "glass") yield return new Box(cx - 10, cy - 10, 20, 20); foreach (var q in hits) yield return q; }
        public override bool OnBonk(float dmg, int dir)
        {
            if (!hittable) return false; if (ctl == "glass") { Pick(bead.cx + (bead.dir.y == 0 ? bead.m.facing * 26 : 0)); return true; } var mine = AtkBox(); var theirs = bead.AttackBox(); answered = true;
            if (mine != null && theirs != null && mine.Value.Hits(theirs.Value))
            {   // two Bonks meeting ring off each other
                var p = mine.Value; var q = theirs.Value; float X = (Max(p.x, q.x) + Min(p.x + p.w, q.x + q.w)) / 2, Y = (Max(p.y, q.y) + Min(p.y + p.h, q.y + q.h)) / 2; Sfx("parry"); g.HitStop(.08f); fx.Spark(X, Y, 14, Color.white, 460); fx.Ring(X, Y, 4, 44, .22f, Color.white); fx.Pop(X, Y, 70, Pale, .12f); bead.m.vx = -bead.m.facing * 320; mot.vx = -mot.facing * 320; atkT = -1; hold = false; return false;
            }
            Hurt(dmg, dir, "bonk"); if (dir != 0 && !stunned && ctl == "") { mot.vx = dir * 260; stunT = .08f; } return true;
        }
        public override void Hurt(float dmg, int dir, string src) { if (ctl == "glass") { foreach (var e in g.ents) if (e is Shot s && s.friendly && !s.dead) foreach (var q in glasses) if (Abs(q.x - s.cx) < 62) { Pick(q.x); return; } return; } if (buffing) broken = true; base.Hurt(dmg, dir, src); if (mode == "fight") Glass(cx, cy, 5, 220); if (mode == "fight" && !red && phase >= 3 && hp / maxHp <= .16f) Interrupt(Shed()); }

        // ================================================================= what it sees
        void Saw(string e, float v) { switch (e) { case "jump": case "hop": sawJump = true; lastAct = "jump"; break; case "walljump": sawJump = true; lastAct = "wall"; break; case "dash": sawDash = true; lastAct = "dash"; break; case "poundStart": lastAct = "pound"; break; case "comet": lastAct = "comet"; break; } }
        bool Whiffed() { float d = clock - swingAt; return !answered && d > .12f && d < .6f && DistX() < 190 && Abs(bead.cy - cy) < 90; }
        protected override void Think(float dt)
        {
            Body(dt); for (int i = 0; i < timers.Count; i++) { var q = timers[i]; q.t -= dt; timers[i] = q; if (q.t > 0) continue; timers.RemoveAt(i--); q.fn(); }
            if (bead.swing != sawSwing) { sawSwing = bead.swing; lastAct = bead.dir.y > 0 ? "pogo" : "bonk"; swingAt = clock; answered = false; } foreach (var e in g.ents) if (e is Shot s && s.friendly && s.age < .04f && !s.o.Area) lastAct = "shard";
            if (atkT >= 0)
            {
                atkT += dt; var q = AtkBox(); if (q != null) { hits.Add(q.Value); if (hold && q.Value.Hits(bead.Hurtbox)) { mot.Pogo(); hold = false; atkT = .2f; pogoed = true; Squash(.8f, 1.2f); Sfx("clink", .7f); } if (hold && mot.grounded) { hold = false; atkT = .13f; } } if (!hold && atkT > .27f) atkT = -1;
            }
            if (ctl == "comet") hits.Add(new Box(x - 4, y - 2, w + 8, h + 4)); if (mot.dashing) fx.Fluff(cx, cy, 1, Night.A(.6f), 10, 0, 6, .55f, .22f); if (phase >= 2 && Rnd() < .15f) fx.Bits(cx + Rand(-10, 10), cy + Rand(-10, 10), 1, Pale, 60, 1.57f, 1, .12f, .6f);
            // the tape it leaves behind, played back late
            if (ctl != "glass") tape.Add(Now(true)); while (tape.Count > 0 && tape[0].t < clock - Delay - .2f) tape.RemoveAt(0); if (Echo(out var E) && echoA > .6f) { hits.Add(new Box(E.x - 9, E.y - 21, 18, 18)); if (E.box != null) hits.Add(E.box.Value); } sawJump = sawDash = false;
        }
        Shot_ Now(bool live) => new Shot_ { t = clock, x = cx, y = y + h, vx = mot.vx, vy = mot.vy, face = mot.facing, atk = atkT < 0 ? -1 : hold ? Min(atkT, .1f) : atkT, dir = atkDir, sweep = (swingN % 2 == 0 ? -1 : 1) * (atkDir == 1 ? mot.facing : atkDir == 0 ? mot.facing : -mot.facing), sx = sx, sy = sy, air = !mot.grounded, glide = mot.gliding, curl = mot.dashing || ctl != "", rev = spinUp, live = live, box = AtkBox() };
        bool Echo(out Shot_ s) { s = default; if (echoA < .05f || tape.Count == 0) return false; float want = clock - Delay; int i = 0; while (i + 1 < tape.Count && tape[i + 1].t <= want) i++; s = tape[i]; return s.t <= want + .02f; }
        public override void Step(float dt)
        {
            clock += dt; cue -= dt; ovalT += dt; seen.Add(new Look_ { t = clock, x = bead.cx, up = Max(0, groundY - bead.m.b.y - bead.m.b.h), vx = bead.m.vx, vy = bead.m.vy, face = bead.m.facing, air = !bead.m.grounded, swing = bead.swing }); if (seen.Count > 80) seen.RemoveAt(0); base.Step(dt); if (dead) return; Mirrors(dt); echoA = Mathf.MoveTowards(echoA, echoOn ? 1 : 0, dt * 3); if (mode == "dying") { Neutral(); mot.vx *= .94f; mot.vy = (groundY - 96 - (y + h)) * 3; mot.grounded = false; Body(dt); if (Rnd() < .3f) Glass(cx, cy, 2, 160 + dieT * 120); }
        }

        // ================================================================= waking
        /// Asleep it is only Bead's reflection. It does what Bead does, half a second late.
        protected override void Idle(float dt) { InGlass(Late(.5f)); mood = 0; }
        void InGlass(Look_ q) { mot.facing = q.face; float w0 = Clamp((q.x - home) * .16f, -44, 44); mot.vx = q.vx * (Abs(w0) < 44 ? .3f : 0); mot.vy = q.vy * .5f; mot.grounded = !q.air; peek = w0; lift = .74f + Min(120, q.up * .6f) / 32; }
        float walk; bool own;
        protected override void OnStart() { if (Met) return; walk = home + (bead.cx < home ? -1 : 1) * 108; if (walk < L0 + 40) walk = home + 108; if (walk > L1 - 40) walk = home - 108; }
        protected override void IntroUpdate(float dt, float t)
        {
            Neutral(); if (Met) { if (t < .6f) { InGlass(Late(.5f)); return; } if (mood == 0) { mood = 1; me.red = false; lift = .74f; mot.vy = 0; mot.grounded = true; mot.facing = DirTo(); Sfx("glassHit"); Shake(3); fx.Ring(cx + peek, groundY - 40, 60, 10, .3f, Pale); } if (t > .95f && !woke) Out(); After_(dt, t, 1.2f); return; }
            bool At(float a) => t > a && t - dt <= a; int s = walk < home ? 1 : -1; void Hop() { if (!bead.m.grounded) return; bead.m.vy = -345; bead.Impulse(.76f, 1.3f); Sfx("jump"); }
            // Bead has a look at itself: a hop, a turn, a hop. The first two come back late. The third does not come back
            if (t < 1.7f) { float dx = Clamp(walk - bead.cx, -265 * dt, 265 * dt); bead.m.vx = Abs(dx) > .5f ? dx / dt : 0; if (Abs(dx) > .5f) { room.MoveX(ref bead.m.b, dx); bead.m.facing = dx > 0 ? 1 : -1; } else bead.m.facing = s; } if (At(1.9f)) Hop(); if (At(2.95f)) { bead.m.facing = -s; bead.Impulse(1.1f, .9f); Sfx("tick", .5f); } if (At(3.75f)) { bead.m.facing = s; bead.Impulse(1.1f, .9f); Sfx("tick", .5f); } if (At(4.55f)) Hop();
            if (t < 4.6f) InGlass(Late(.5f)); else if (!woke) { mot.vx = mot.vy = 0; mot.grounded = true; mot.facing = -s; lift = .74f; if (t > 5.05f) peek = Lerp(peek, -s * 44, .09f); }
            if (At(5.35f)) { me.red = false; Sfx("tick", 1.2f, .6f); Mood("#c9a6e0", .7f, .6f); } if (At(5.6f)) { mood = 1; Sfx("tick", 1.2f, .5f); } foreach (float q in new[] { 5.75f, 6.05f }) if (At(q)) { Sfx("glassHit", .8f, .8f); g.cam.Kick(-s * 2, 0); Squash(1.25f, .8f); fx.Ring(home + peek, groundY - 40, 4, 40, .25f, Pale); Glass(home + peek - s * 20, groundY - 44, 3, 90); }
            if (t > 6.3f && !woke) { Out(); Reveal(); Mood("#efd8f4", .95f, 1.5f); } After_(dt, t, 6.75f); bool near = t < 6.3f; g.cam.focus = new Vector2(Lerp(home, bead.cx, .4f), groundY - (near ? 105 : 150)); g.cam.focusZoom = near ? .6f : .84f; if (t > 6.9f) g.cam.focus = null;
        }
        void Out() { woke = true; mood = 1; me.red = false; glasses[0].broke = true; glasses[0].front = false; Sfx("crystalBreak"); Sfx("phase"); Shake(9, .5f); g.cam.Punch(.6f); fx.Ring(cx, groundY - 40, 8, 190, .5f, Pale); Glass(cx, groundY - 50, 34, 460); mot.facing = DirTo(); inp.x = DirTo(); Jump(); }
        void After_(float dt, float t, float until) { if (woke) { float k = Min(1, dt * 9); lift -= lift * k; peek -= peek * k; if (t < until) { inp.x = DirTo(); inp.jump = true; } Body(dt); } }

        // ================================================================= the mirrors, and what Bead did a moment ago
        struct Look_ { public float t, x, up, vx, vy; public int face, swing; public bool air; } readonly List<Look_> seen = new List<Look_>();
        Look_ Late(float by) { if (seen.Count == 0) return new Look_ { x = bead.cx, face = bead.m.facing }; float want = clock - by; int i = seen.Count - 1; while (i > 0 && seen[i].t > want) i--; return seen[i]; }
        class Glass_ { public float x, y, vy, show, crack; public bool broke, front = true, glare, landed = true; public SpriteRenderer frame, sheen; public Twin img; public Look_ look; }
        readonly List<Glass_> glasses = new List<Glass_>(); class Bar { public SpriteRenderer r; public DynSolid solid; public float x, w, from, to, k; } readonly List<Bar> bars = new List<Bar>(); SpriteRenderer veil; float veilK, veilTo; int real = -1, picked = -1, tried; float big; bool asking, red; float axisX;
        void Mirrors(float dt)
        {
            foreach (var q in glasses)
            {
                if (!q.landed) { q.vy += 1900 * dt; q.y += q.vy * dt; if (q.y >= 0) { q.y = 0; if (q.vy > 260) { q.vy *= -.22f; Sfx("glassHit", .9f, .7f); Shake(5, .25f); fx.Dust(q.x, groundY, 14, look.dust, 220); } else { q.vy = 0; q.landed = true; } } }
                bool on = ctl == "glass" && (asking && !q.broke || q.glare); q.show = Mathf.MoveTowards(q.show, on ? 1 : 0, dt * 5); q.crack -= dt;
            }
            foreach (var q in bars) { q.k = Min(1, q.k + dt * 1.15f); q.solid.active = q.k >= 1 && mode != "dying"; }
        }
        /// Two more mirrors, let down from above, and its own is whole again.
        void Hang() { if (glasses.Count > 1) return; Mend(glasses[0]); foreach (float X in new[] { home - 290, home - 580 }) { var at = U.W(X, groundY); var q = new Glass_ { x = Clamp(X, L0 + 90, L1 - 90), y = -640 - glasses.Count * 160, landed = false, front = false, frame = Art.Put(g.actors, A + "mirror", Art.Prop, at), sheen = Art.Put(g.actors, A + "sheen", Art.Prop + 3, at, 1, 0, false) }; glasses.Add(q); } }
        void Mend(Glass_ q) { if (q.broke) { q.broke = false; fx.Ring(q.x, groundY - 100, 150, 12, .45f, Pale); } }
        void Smash(Glass_ q, int n = 26) { q.broke = true; Sfx("crystalBreak"); Glass(q.x, groundY - 90, n, 420); }
        /// A blow on one of the mirrors while it is in there.
        void Pick(float X) { if (picked >= 0 || !asking) return; float best = 90; for (int i = 0; i < glasses.Count; i++) { float d = Abs(glasses[i].x - X); if (!glasses[i].broke && d < best) { best = d; picked = i; } } }
        /// To the nearest whole mirror and into it.
        IEnumerator Into()
        {
            yield return Ground(); foreach (var q in glasses) if (q.broke) Mend(q); Glass_ to = null; foreach (var q in glasses) if (to == null || Abs(q.x - cx) < Abs(to.x - cx)) to = q; for (float t = 0; t < 1.3f && Abs(to.x - cx) > 16; t += 1 / 60f) { inp.x = to.x > cx ? 1 : -1; if (Abs(to.x - cx) > 150 && mot.dashCd <= 0) { mot.facing = (int)inp.x; Dash(); } yield return null; }
            Neutral(); mot.vx = 0; ripple = to; Sfx("phase", .8f, 1.3f); fx.Ring(to.x, groundY - 40, 10, 90, .4f, Pale); fx.Ring(to.x, groundY - 40, 4, 50, .3f, Cyan); ctl = "glass"; tape.Clear(); yield return .25f;
        }
        Glass_ ripple;
        void OutOf(Glass_ q) { ctl = ""; asking = false; q.glare = false; mot.b.x = Clamp(q.x - w / 2, L0, L1 - w); mot.b.y = groundY - h; mot.grounded = true; mot.vx = mot.vy = 0; Face(); b = mot.b; px = x; py = y; tape.Clear(); }

        // ---- Which One: it goes into the glass. All three mirrors show Bead, and one of them is late. Hop, look, and hit that one
        IEnumerator Which()
        {
            noStagger = true; yield return Into(); noStagger = true; int before = real; do real = UnityEngine.Random.Range(0, glasses.Count); while (real == before && glasses.Count > 1); picked = -1; asking = true; if (tried++ < 2) fx.Text(arena.cx, groundY - 218, "One of them is late.", Pale, 16); float T = phase >= 3 ? 3.3f : tried < 2 ? 4.2f : 3.5f, spit = 1.7f; int from = 0; yield return .12f; if (bead.m.grounded) { bead.m.vy = -400; bead.Impulse(.76f, 1.3f); } fx.Ring(bead.cx, groundY - 8, 6, 70, .3f, Pale); Shake(3, .2f); Sfx("glassHit", .7f, .7f);
            for (float t = 0; t < T && asking; t += 1 / 60f)
            {
                if (t > spit && picked < 0 && t < T - .7f)
                {   // a splinter out of one of them, whichever
                    spit = t + (phase >= 3 ? .95f : 1.2f); var m = glasses[from++ % glasses.Count]; var o = new Vector2(m.x, groundY - 92); float a = Atan2(bead.cy - o.y, bead.cx - o.x); WarnLine(o.x, o.y, o.x + Cos(a) * 900, o.y + Sin(a) * 900, 18, .5f); Sfx("tick", .9f, .6f); After(.5f, () => { if (ctl == "glass" && mode == "fight") { Fire(o.x, o.y, Cos(a) * 620, Sin(a) * 620, new Opt { art = "shot/reflection_shard", r = 9, life = 1.6f, parry = true, parryDmg = 12, color = "#5fd8dc" }).tr.localScale = Vector3.one * 1.35f; Glass(o.x, o.y, 6, 200); Sfx("glassHit", .6f, 1.2f); } });
                }
                if (picked >= 0)
                {
                    var q = glasses[picked]; if (picked == real)
                    {   // out it falls
                        Smash(q, 40); g.HitStop(.1f); g.SlowMo(.45f, .3f); Shake(8, .4f); OutOf(q); mot.vx = (bead.cx < q.x ? 1 : -1) * 150; mot.vy = -300; mot.grounded = false; stunned = true; noStagger = true; hp -= 0; yield return 2.3f; stunned = false; noStagger = false; yield return Rec(.2f); yield break;
                    }
                    picked = -1; q.broke = true; Sfx("glassHit"); Glass(q.x, groundY - 90, 14, 260); WarnCircle(q.x, groundY - 60, 92, .5f); float X = q.x; yield return .5f; Sfx("crystalBreak"); Shake(5, .2f); Glass(X, groundY - 60, 26, 420); fx.Ring(X, groundY - 60, 14, 92, .25f, Pale); for (int i = 0; i < 6; i++) { hits.Add(new Box(X - 70, groundY - 130, 140, 130)); yield return null; } picked = -1; t += .5f;
                }
                yield return null;
            }
            // not found: out it comes
            var r = glasses[real]; asking = false; r.glare = true; Sfx("tick", 1.2f, .5f); yield return .3f; OutOf(r); fx.Ring(r.x, groundY - 40, 6, 80, .3f, Pale); Sfx("phase", .8f, 1.1f); noStagger = false; yield return Rush(DirTo(), .42f); yield return .18f; if (DistX() < 260) yield return Rush(DirTo(), .36f); Neutral(); yield return Rec(.8f);
        }
        // ---- Through: in at one mirror and out of another
        IEnumerator Through()
        {
            for (int n = 0; n < 2; n++) { yield return Into(); Glass_ to = null; float best = -1; foreach (var q in glasses) { float d = Abs(q.x - bead.cx); if (q != ripple && d > 60 && (best < 0 || d < best)) { best = d; to = q; } } to ??= glasses[0]; to.glare = true; Sfx("tick", 1.2f, .6f); yield return .3f; OutOf(to); fx.Ring(to.x, groundY - 40, 6, 80, .3f, Pale); Sfx("phase", .8f, 1.1f); yield return Rush(DirTo(), .42f); yield return .2f; }
            Neutral(); yield return Rec(.6f);
        }

        // ================================================================= the last act: the glass comes off. Underneath it is Bead
        IEnumerator Shed()
        {
            noStagger = true; hittable = false; red = true; echoOn = false; Neutral(); yield return Ground(.8f); mot.vx = 0; Sfx("glassHit", 1, .7f); Shake(4, .4f); for (float t = 0; t < .8f; t += 1 / 60f) { if (Rnd() < .5f) Glass(cx, cy, 2, 140); Squash(1 + Rand(-.05f, .05f), 1 + Rand(-.05f, .05f)); yield return null; }
            Sfx("crystalBreak"); g.hud.Flash(Pale.A(.4f), .3f); Glass(cx, cy, 46, 480); foreach (var q in glasses) { if (!q.broke) Smash(q, 16); } me.red = me.tell = true; mood = 0; cracks = 0; veilTo = .86f; Mood("#ece4ff", 1, 1); g.snd.Play("shrink", .7f); Face(); mot.can.speed = 1.26f; speedMul *= 1.06f; yield return .9f; hittable = true; echoOn = true; tape.Clear(); if (echoTwin != null) echoTwin.red = echoTwin.tell = true; noStagger = false; Chain("late");
        }
        // ---- Late: it stands where a mirror would put it and does all that Bead does, half a second behind. A swing comes back as a splinter. The line between them closes in
        IEnumerator Behind()
        {
            yield return Ground(); int away = cx > bead.cx ? 1 : -1; if (away > 0 ? bead.cx > L1 - 330 : bead.cx < L0 + 330) away = -away; for (float t = 0; t < 1 && (cx - bead.cx) * away < 300 && !(away > 0 ? cx > L1 - 30 : cx < L0 + 30); t += 1 / 60f) { inp.x = away; if (mot.dashCd <= 0) { mot.facing = away; Dash(); } yield return null; } Neutral(); Ripple(); dancing = true; axisX = (bead.cx + cx) / 2; int sw = Late(.45f).swing; bool air = false; float need = 0; for (float t = 0; t < 6; t += 1 / 60f)
            {
                var q = Late(.45f); axisX += Clamp(bead.cx - axisX, -1, 1) * 34f / 60; float X = Clamp(2 * axisX - q.x, L0 + 16, L1 - 16), d = X - cx; inp.x = Abs(d) > 12 ? d > 0 ? 1 : -1 : 0; if (Abs(d) > 170 && mot.dashCd <= 0) { mot.facing = (int)inp.x; Dash(); } if (inp.x == 0) mot.facing = -q.face; if (q.air && !air && q.vy < -60) Jump(); air = q.air; inp.jump = q.vy < 0; if (t > .5f && Abs(bead.cx - axisX) < 34) break;
                need -= 1 / 60f; if (q.swing != sw) { sw = q.swing; if (need <= 0) { need = .7f; Bonk(0); float a = Atan2(bead.cy - cy, bead.cx - cx), x0 = cx, y0 = cy; WarnLine(x0, y0, x0 + Cos(a) * 640, y0 + Sin(a) * 640, 20, .42f); After(.42f, () => { if (mode != "fight") return; Sfx("shard", 1, .85f); Fire(x0, y0, Cos(a) * 640, Sin(a) * 640, new Opt { art = "shot/reflection_shard", r = 9, life = 2.5f, parry = true, parryDmg = 28, color = "#5fd8dc" }).tr.localScale = Vector3.one * 1.35f; }); } }
                yield return null;
            }
            dancing = false; Neutral(); Sfx("glassHit"); Glass(axisX, groundY - 80, 16, 260); yield return .1f; yield return Rush(DirTo(), .42f); Neutral(); yield return .9f;
        }

        // ================================================================= choosing: between attacks it plays neutral like a person would
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool two = phase >= 2; if (red) yield return new Attack("late", () => Play(Behind()), 3); if (two && !red) { yield return new Attack("which", () => Play(Which()), .9f); yield return new Attack("through", () => Play(Through()), 2.4f); }
            yield return new Attack("string", () => Play(String()), d < 320 ? 3 : 1.2f); yield return new Attack("pogo", () => Play(PogoHunt()), 2.3f); yield return new Attack("shard", () => Play(ShardToss()), d > 220 ? 2.4f : .8f); yield return new Attack("wall", () => Play(WallDance()), 1.5f); yield return new Attack("pound", () => Play(LeadHeart()), 1.6f); yield return new Attack("comet", () => Play(CometRoll()), 1.5f);
            yield return new Attack("copy", () => Play(Copycat()), 1.8f, () => lastAct != ""); yield return new Attack("mirror", () => Play(MirrorDance()), 1.2f, () => phase >= 2 && !red); yield return new Attack("buff", () => Play(Buff()), 2.2f, () => two && !red && buffs < 1 && hp < maxHp * .62f);
        }
        IEnumerator Play(IEnumerator move) { hurry = false; yield return move; Neutral(); if (!hurry) yield return Footsies(); }
        /// Onto the arena floor, dropping through a bar if it stands on one.
        IEnumerator Ground(float max = 1.6f) { for (float t = 0; t < max && !Low; t += 1 / 60f) { inp.jump = false; inp.x = 0; inp.y = 0; if (mot.grounded) { inp.y = 1; inp.jumpP = true; } yield return null; } inp.y = 0; }
        void Signal(float t) { cue = ovalL = t / speedMul; ovalT = 0; tele = t; Sfx("charge", .9f, 1.15f); fx.Spark(cx + mot.facing * 5, cy - 2, 4, Pale, 160); }
        IEnumerator Footsies()
        {
            float T = Rand(.12f, .38f) * (red ? .3f : phase >= 3 ? .6f : 1), want = Rand(150, 230);
            for (float t = 0; t < T; t += 1 / 60f)
            {
                if (Whiffed() && (phase >= 2 || Rnd() < .02f)) { Neutral(); answered = true; yield return String(.35f); yield break; }
                float ad = DistX(); int d = DirTo(); inp.x = ad < want - 50 ? -d : ad > want + 60 ? d : 0; if (inp.x == 0) mot.facing = d; if (mot.grounded && Rnd() < .025f) Jump(false); if (ad < 90 && mot.grounded && NearWall(70)) { Jump(); inp.x = d; } yield return null;
            }
            Neutral();
        }

        // ---- Bonk String: a dash in and two quick swings; cracked, it holds back a third
        IEnumerator String(float wind = .38f)
        {
            yield return Ground(); for (float t = 0; t < .7f && DistX() > 230; t += 1 / 60f) { inp.x = DirTo(); yield return null; }
            Neutral(); Face(); int d = DirTo(); yield return Rush(d, wind); yield return .15f; inp.x = 0; if (DirTo() == d) Bonk(0); else yield return Turned();
            if (phase >= 2)
            {
                yield return .12f; Face(); if (bead.cy < cy - 34) { Signal(.36f); Warn(cx - 22, cy - 160, 44, 150, .5f); yield return .36f; Jump(); yield return .1f; Bonk(1); } else if (DistX() < 220) yield return Rush(DirTo(), .36f);
                if (phase >= 3 && Rnd() < .5f) { yield return .2f; hurry = true; Chain("pogo"); yield break; }
            }
            Neutral(); yield return Rec(.5f);
        }
        /// The chalk covers all of the ground it takes; it never turns once it has gone.
        IEnumerator Rush(int d, float wind)
        {
            float L = Clamp(DistX() + 50, 120, 250); var q = WarnLine(cx, cy, Clamp(cx + d * L, L0, L1), cy, 36, wind + .14f); Signal(wind); Squash(1.35f, .7f); mot.vx = 0; float x0 = cx; for (float t = 0; t < wind / speedMul; t += 1 / 60f) { if (!mot.grounded) { mot.vy = Min(mot.vy, 40); q.a.y = q.b.y = cy; } yield return null; }
            mot.facing = d; inp.x = d; Dash(); yield return null; inp.x = 0; for (int i = 0; i < 16; i++) { if ((bead.cx - cx) * d < 58 || (cx - x0) * d > L - 60 || !mot.dashing && i > 2) break; yield return null; } if (mot.dashing) mot.dashing = false; mot.vx = d * 90; mot.facing = d; Bonk(0);
        }
        IEnumerator Turned() { yield return .1f; Face(); Signal(.36f); var q = Box_(0); Warn(q.x, q.y, q.w, q.h, .46f); yield return .36f; Bonk(0); }

        // ---- Pogo Hunt: over your head, a breath on the wind, then straight down; it rides the bounce into the next
        IEnumerator DiveAt()
        {
            Signal(.4f); inp.jump = true; var q = Warn(cx - 21, cy, 42, Max(10, groundY - cy), .4f); for (float t = 0; t < .4f / speedMul; t += 1 / 60f) { inp.x = t < .26f / speedMul ? To(10) : 0; if (inp.x == 0) mot.vx *= .8f; mot.vy = Min(mot.vy, 60); q.box = new Box(cx - 21, cy, 42, Max(10, groundY - cy)); yield return null; }
            inp.jump = false; inp.x = 0; mot.vx = 0; mot.vy = Max(mot.vy, 420); pogoed = false; if (echoOn) Warn(cx - 21, cy, 42, Max(10, groundY - cy), Delay * speedMul + .2f); Bonk(2); for (float t = 0; t < 1.5f && atkT >= 0 && hold; t += 1 / 60f) yield return null;
        }
        IEnumerator PogoHunt()
        {
            yield return Ground(); Neutral(); Face(); Signal(.35f); Squash(1.3f, .7f); yield return .35f; inp.x = DirTo(); Jump(); yield return null;
            for (int c = 0; c < (phase >= 2 ? 3 : 2); c++)
            {
                for (float t = 0; t < 1.3f; t += 1 / 60f) { float dx = Abs(bead.cx - cx); inp.x = To(); inp.jump = mot.vy < 0; if (mot.vy > -60 && dx < 60 && bead.cy > cy + 10) break; if (mot.grounded && t > .1f) break; if (mot.vy > 120 && mot.airJumps > 0 && dx > 90 && t > .2f) Jump(); yield return null; }
                if (mot.grounded) break; yield return DiveAt(); if (!pogoed) break; inp.jump = true; yield return .12f;
            }
            Neutral(); yield return Ground(.8f); yield return Rec(.45f);
        }

        // ---- Lead Heart: up, a hang, and down like a stone
        IEnumerator LeadHeart()
        {
            yield return Ground(); Neutral(); Face(); Signal(.35f); Squash(1.3f, .7f); yield return .35f; inp.x = DirTo(); Jump(); yield return null; for (float t = 0; t < 1; t += 1 / 60f) { inp.x = To(10); if (mot.vy > -80 && t > .15f) break; yield return null; }
            inp.jump = true; inp.x = 0; mot.vx = 0; Signal(.45f); float fall = Max(0, groundY - y - h) / 1350; Warn(cx - 18, cy, 36, Max(10, groundY - cy), .45f + fall); foreach (int s in new[] { -1, 1 }) WarnFloor(s > 0 ? cx : Max(L0, cx - 270), s > 0 ? Min(270, L1 - cx) : Min(270, cx - L0), .45f + fall + .15f, 24);
            for (float t = 0; t < .45f / speedMul; t += 1 / 60f) { mot.vx = 0; mot.vy = Min(mot.vy, 0); spinUp = 900; yield return null; }
            spinUp = 0; Neutral(); Sfx("poundStart"); ctl = "pound"; Squash(.7f, 1.35f); for (float t = 0; t < 2 && ctl != ""; t += 1 / 60f) yield return null; ctl = ""; yield return Rec(.6f);
        }
        void Landed()
        {
            float X = cx, sp = 380 + phase * 30; Sfx("pound"); Shake(7, .25f); g.cam.Kick(0, 4); Squash(1.55f, .55f); Glass(X, groundY, 14, 320); fx.Ring(X, groundY, 8, 90, .3f, Pale); fx.Dust(X, groundY, 10, look.dust, 220); void Waves() { foreach (int s in new[] { -1, 1 }) Shockwave(X + s * 10, s, sp, 24, new Opt { color = "#5fd8dc", life = 250 / sp }); }
            Waves(); if (echoOn) { foreach (int s in new[] { -1, 1 }) WarnFloor(s > 0 ? X : X - 270, 270, Delay * speedMul, 24); After(Delay * speedMul, () => { if (mode == "fight") { Sfx("pound", .7f); Waves(); } }); }
        }

        // ---- Shard Toss: Bonk it back
        IEnumerator ShardToss()
        {
            yield return Ground(); Neutral(); Face(); int d = DirTo(); Signal(.42f); Squash(.8f, 1.25f); WarnLine(cx, cy, Clamp(cx + d * 700, L0, L1), cy, 20, .42f); yield return .42f; Throw(d > 0 ? 0 : PI);
            if (phase >= 2)
            {
                yield return .2f; Jump(); inp.x = 0; yield return null; for (float t = 0; t < .8f && mot.vy < -60; t += 1 / 60f) yield return null; Face(); inp.jump = true; Signal(.36f); float a = Atan2(bead.cy - cy, bead.cx - cx); var q = WarnLine(cx, cy, cx, cy, 20, .36f);
                for (float t = 0; t < .36f / speedMul; t += 1 / 60f) { mot.vx = 0; mot.vy = Min(mot.vy, 30); q.a = new Vector2(cx, cy); q.b = q.a + new Vector2(Cos(a), Sin(a)) * Reach(a); yield return null; } Throw(a); inp.jump = false;
            }
            yield return Ground(.9f); yield return Rec(.6f);
        }
        /// How far a throw flies before it meets a wall, the floor or the ceiling.
        float Reach(float a) { float d = 20; while (d < 700 && !room.Blocked(cx + Cos(a) * d - 2, cy + Sin(a) * d - 2, 4, 4)) d += 8; return d; }
        void Throw(float a)
        {
            float X = cx + Cos(a) * 14, Y = cy + Sin(a) * 14; void Go() { Sfx("shard", 1, .85f); Fire(X, Y, Cos(a) * 640, Sin(a) * 640, new Opt { art = "shot/reflection_shard", r = 9, life = 2.5f, parry = true, parryDmg = 28, color = "#5fd8dc" }).tr.localScale = Vector3.one * 1.35f; }
            Go(); Squash(1.4f, .7f); mot.vx -= Cos(a) * 120; if (echoOn) { float far = Reach(a); WarnLine(X, Y, X + Cos(a) * far, Y + Sin(a) * far, 20, Delay * speedMul); After(Delay * speedMul, () => { if (mode == "fight") Go(); }); }
        }

        // ---- Wall Dance: up the nearer wall, and off it at you
        IEnumerator WallDance()
        {
            yield return Ground(); Neutral(); int s = cx - L0 < L1 - cx ? -1 : 1; for (float t = 0; t < 2.5f; t += 1 / 60f) { inp.x = s; float far = s < 0 ? x - L0 : L1 - x - w; if (far > 200 && mot.dashCd <= 0 && mot.grounded && DirTo() != s) Dash(); if (mot.wall == s || far < 6) break; yield return null; }
            Jump(); yield return null; for (int n = 0; n < 1; n++) { for (float t = 0; t < .6f; t += 1 / 60f) { inp.x = s; inp.jump = mot.vy < 0; if (mot.clinging) break; yield return null; } if (!mot.clinging) break; Jump(); inp.x = -s; yield return .1f; inp.x = s; }
            for (float t = 0; t < .6f && !mot.clinging && !mot.grounded; t += 1 / 60f) { inp.x = s; inp.jump = mot.vy < 0; yield return null; } Signal(.35f); for (float t = 0; t < .35f / speedMul; t += 1 / 60f) { inp.x = s; mot.vy = Min(mot.vy, 40); yield return null; }
            // off the wall and across on the wind, through any bar in the way, until it is over you or level with you
            Jump(); inp.x = -s; yield return .12f; int struck = swingN;
            for (float t = 0; t < 1.7f; t += 1 / 60f) { float dx = Abs(bead.cx - cx); inp.x = To(); inp.jump = mot.vy < 0 || dx > 60; mot.dropT = .1f; if (Low && t > .1f || dx < 60 && bead.cy > cy + 40 && mot.vy > -60) break; if (Abs(bead.cy - cy) < 34 && dx < 230 && mot.airDashes > 0) { yield return Rush(DirTo(), .36f); break; } yield return null; }
            if (swingN == struck) { if (!Low && DistX() < 90) yield return DiveAt(); else { yield return Ground(); if (DistX() < 330) yield return Rush(DirTo(), .38f); } } Neutral(); yield return Ground(.8f); yield return Rec(.5f);
        }

        // ---- Comet Roll: wall to wall
        IEnumerator CometRoll()
        {
            yield return Ground(); Neutral(); int runs = phase >= 3 ? 2 : 1;
            for (int n = 0; n < runs; n++)
            {
                cometDir = n == 0 ? DirTo() : -cometDir; mot.facing = cometDir; mot.vx = 0; float ch = n > 0 ? .45f : .55f, X1 = cometDir > 0 ? L1 : L0; Warn(Min(cx, X1), y - 6, Abs(X1 - cx), h + 12, ch + .25f); Signal(ch); Sfx("cometCharge"); for (float t = 0; t < ch / speedMul; t += 1 / 60f) { spinUp = cometDir * (300 + 1500 * t); float a = Rand(0, TAU); if (Rnd() < .5f) fx.Spark(cx + Cos(a) * 46, cy + Sin(a) * 46, 1, Cyan, 260, a + PI, 0, .12f, .2f); yield return null; }
                spinUp = 0; Sfx("comet"); Shake(4, .2f); Squash(1.5f, .65f); fx.Ring(cx, cy, 8, 80, .3f, Cyan); if (echoOn) { float X0 = cx; Warn(Min(X0, X1), y - 6, Abs(X1 - X0), h + 12, (Delay + .3f) * speedMul); } ctl = "comet"; for (float t = 0; t < 3 && ctl != ""; t += 1 / 60f) yield return null; ctl = "";
                if (phase >= 2 && n == runs - 1) { mot.grounded = true; Jump(); inp.x = -cometDir; yield return null; for (float t = 0; t < .5f && mot.vy < -40; t += 1 / 60f) { inp.x = To(); inp.jump = true; yield return null; } yield return DiveAt(); }
                Neutral(); yield return Ground(.8f);
            }
            yield return Rec(.6f);
        }

        // ---- Mirror Dance: for a breath it is only a reflection again, across a line down the middle of the room
        IEnumerator MirrorDance()
        {
            Neutral(); Ripple(); dancing = true; float mid = axisX = arena.cx; for (float t = 0; t < 1.7f; t += 1 / 60f)
            {
                float d = 2 * mid - bead.cx - cx; inp.x = Abs(d) > 14 ? d > 0 ? 1 : -1 : 0; if (inp.x == 0) mot.facing = -bead.m.facing; if (sawJump) inp.jumpP = true; inp.jump = bead.m.vy < 0 || bead.m.gliding; if (sawDash) { inp.x = -bead.m.dashDir; Dash(); } yield return null;
            }
            dancing = false; Neutral(); yield return String();
        }
        void Ripple() { Sfx("phase", .7f, 1.2f); fx.Ring(cx, cy, 60, 4, .4f, Color.white); ovalT = 0; ovalL = .5f; }

        // ---- Copycat: whatever you did last
        IEnumerator Copycat()
        {
            string act = lastAct; Neutral(); Ripple(); yield return .25f;
            switch (act) { case "dash": yield return String(); break; case "jump": case "pogo": yield return PogoHunt(); break; case "wall": yield return WallDance(); break; case "pound": yield return LeadHeart(); break; case "comet": yield return CometRoll(); break; case "shard": yield return ShardToss(); break; default: yield return RunBonk(); break; }
        }
        IEnumerator RunBonk()
        {
            yield return Ground(); for (float t = 0; t < 1.4f && DistX() > 76; t += 1 / 60f) { inp.x = DirTo(); yield return null; } Neutral(); Face(); mot.vx = 0; int d = DirTo(); Signal(.36f); Squash(1.25f, .8f); Warn(d > 0 ? cx + 8 : cx - 98, y - 6, 90, h + 12, .55f); yield return .36f;
            mot.facing = d; inp.x = d; Bonk(0); yield return .14f; inp.x = 0; mot.vx = 0; Bonk(0); yield return Rec(.5f);
        }

        // ---- Buff: it mends the way Bead does, by rolling. A ring of thread closes round it; hit it to break the ring
        IEnumerator Buff()
        {
            yield return Ground(); Neutral(); buffing = true; broken = false; buffK = 0; Sfx("mendStart"); int d = -DirTo(); float x0 = cx; const float T = 1.4f; for (float t = 0; t < T && !broken; t += speedMul / 60) { if ((cx - x0) * d > 70 || NearWall(20)) d = cx > x0 ? -1 : 1; inp.x = d; buffK = t / T; yield return null; }
            Neutral(); buffing = false; buffK = 0; if (broken) { broken = false; Sfx("glassHit"); stunT = .7f; Glass(cx, cy, 12, 260); Squash(1.3f, .7f); yield return .8f; yield break; }
            buffs++; hp = Min(maxHp * (phase >= 3 ? .33f : phase == 2 ? .66f : 1), hp + maxHp * .05f); Sfx("mend"); fx.Ring(cx, cy, 6, 60, .45f, Pale); fx.Pop(cx, cy, 80, Pale, .2f); yield return Rec(.3f);
        }

        // ================================================================= turning points
        protected override void OnPhase(int n) => Interrupt(n == 2 ? Crack() : Split());
        /// The room goes over to its side: cold light, and three whole mirrors.
        IEnumerator Crack() { noStagger = true; hittable = false; Neutral(); cracks = 1; Sfx("glassHit"); Sfx("bossRoar", .8f, 1.3f); Shake(6, .5f); Glass(cx, cy, 20, 340); fx.Ring(cx, cy, 4, 130, .6f, Pale); Squash(1.4f, .7f); mot.can.speed = 1.14f; yield return .35f; veilTo = .22f; Mood("#a6c4ff", .94f, 1); Wide(1.1f); Hang(); yield return 1.25f; hittable = true; noStagger = false; Chain("which"); }
        /// The room turns over. What was low is high, what was high is low, and all of it is glass.
        IEnumerator Split()
        {
            noStagger = true; hittable = false; Hang(); Neutral(); cracks = 2; Sfx("crystalBreak"); Sfx("bossRoar", 1, 1.3f); Shake(8, .8f); g.hud.Flash(Pale.A(.3f), .3f); g.cam.Punch(.8f); Glass(cx, cy, 30, 460); fx.Ring(cx, cy, 4, 180, .8f, Pale); Squash(1.5f, .6f); mot.can.speed = 1.2f; speedMul *= 1.08f; veilTo = .5f; Mood("#a9baff", .96f, 1.1f); Wide(1.16f); TurnOver(); yield return 1.2f; echoOn = true; tape.Clear(); if (echoTwin == null && rig != null) echoTwin = new Twin(new Rig(g.actors, "boss/reflection", Art.Actor), g.actors, Art.Actor - 1, true); yield return .4f; hittable = true; noStagger = false; Chain("string");
        }
        void TurnOver()
        {
            if (bars.Count > 0) return; var old = new List<(int x, int y, int n)>(); int lo = 0, hi = 9999; for (int ty = Tile(arena.y); ty < FloorTy; ty++) for (int tx = Tile(L0); tx <= Tile(L1 - 1); tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=') { int n = 0; while (room.In(tx + n, ty) && room.g[tx + n, ty] == '=') n++; old.Add((tx, ty, n)); lo = (int)Max(lo, ty); hi = (int)Min(hi, ty); tx += n; }
            foreach (var (tx, ty, n) in old) { Carve(tx, ty, n, 1, ' '); Glass((tx + n / 2f) * 32, ty * 32, 12, 200); float to = (lo + hi - ty) * 32; var q = new Bar { x = tx * 32, w = n * 32, from = ty * 32, to = to, solid = new DynSolid { oneway = true, active = false, box = new Box(tx * 32, to, n * 32, 10) }, r = Art.Put(g.actors, A + "bar", Art.Deco + 3, U.W(tx * 32, ty * 32)) }; q.r.transform.localScale = new Vector3(n / 7f, 1, 1); room.dyn.Add(q.solid); bars.Add(q); }
        }
        protected override void OnInterrupt() { Neutral(); inp.jumpP = inp.dashP = false; atkT = -1; hold = buffing = broken = dancing = hurry = false; buffK = spinUp = 0; if (ctl == "glass" && ripple != null) OutOf(ripple); asking = false; picked = -1; foreach (var q in glasses) q.glare = false; ctl = ""; cue = 0; ovalT = 9; noStagger = false; if (mot != null && mot.mode != BeadMotor.Mode.Normal) mot.Release(); }
        protected override IEnumerator Staggered() { stunned = true; mot.vx = -DirTo() * 260; mot.vy = Min(mot.vy, -280); mot.grounded = false; Sfx("bossHit"); Shake(5, .25f); Glass(cx, cy, 14, 300); Squash(1.3f, .7f); yield return cfg.staggerTime; stunned = false; OnRecover(); yield return .2f; }
        protected override void OnDeath() { OnInterrupt(); timers.Clear(); echoOn = false; hits.Clear(); mood = 0; cracks = 3; me.red = false; mot.vx = -DirTo() * 160; mot.vy = -320; mot.grounded = false; Glass(cx, cy, 30, 420); }
        protected override void OnFinish() { Sfx("crystalBreak"); Glass(cx, cy, 40, 520); foreach (var q in glasses) if (q.frame) { Glass(q.x, groundY - 90, 24, 380); fx.Scrap(q.frame, 0); } foreach (var q in bars) Glass(q.x + q.w / 2, q.to, 10, 200); }

        // ================================================================= the pictures
        protected override void Draw(float dt)
        {
            if (me == null) return; body.localPosition += new Vector3(peek / 32, lift, 0); bool asleep = mode == "dormant"; Panes(dt); int md = stunned || stunT > .15f ? 2 : mood; var aim = new Vector2(bead.cx - cx, cy - bead.cy); float ang = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg; bool ready = cue > 0 && mode == "fight";
            var s = Now(true); var foot = body.position; bool here = ctl != "glass"; me.On(here); lamp.enabled = here; if (here) me.Show(s, foot, new Vector2(body.localScale.x, body.localScale.y), dt, ready, ang, md, cracks, !woke || me.red ? 0 : cracks == 0 ? 4 : cracks == 1 ? 6 : 8, stunned ? 1 : mode == "dying" ? 2 : 0, g.frozen, buffing, 1);
            if (echoTwin != null) { bool on = Echo(out var e); echoTwin.On(on); if (on) { echoTwin.rig.Pose(dt); var f = U.W(e.x, e.y); echoTwin.rig.root.position = f; echoTwin.rig.root.localScale = new Vector3(Mathf.Clamp(e.sx, .6f, 1.5f), Mathf.Clamp(e.sy, .6f, 1.5f), 1); echoTwin.Show(e, f, echoTwin.rig.root.localScale, dt, false, 0, 1, 0, 0, 0, g.frozen, false, .62f * echoA); } }
            lamp.intensity = asleep ? .15f : ready ? .8f : .3f; var c = U.W(Shown(1).x + w / 2, Shown(1).y + h / 2); oval.enabled = ovalT < ovalL; if (oval.enabled) { float k = ovalT / ovalL; oval.transform.position = body.position + Vector3.up * R; oval.transform.localScale = Vector3.one * Mathf.Lerp(1.9f, .82f, k * k); oval.color = Color.white.A(Mathf.Clamp01(k * 4) * .85f); }
            ring.enabled = buffing; if (buffing) { int n = 26; ring.positionCount = n; for (int i = 0; i < n; i++) { float a = 1.57f - i / (n - 1f) * TAU * Mathf.Max(.04f, buffK); ring.SetPosition(i, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a) , 0) * .82f); } }
            axisK = Mathf.MoveTowards(axisK, dancing ? 1 : 0, dt * 4); axis.enabled = axisK > .01f; if (axis.enabled) { axis.positionCount = 2; float X = axisX; axis.SetPosition(0, U.W(X, 192)); axis.SetPosition(1, U.W(X, Mathf.Lerp(192, groundY, axisK))); axis.startColor = axis.endColor = Color.white.A(axisK * .8f); }
        }

        /// What stands in each mirror. In all of them it is Bead; in one it is Bead a moment ago.
        void Panes(float dt)
        {
            if (mode == "dying") veilTo = 0; veilK = Mathf.MoveTowards(veilK, veilTo, dt * .7f); if (veilK > .01f && !veil) veil = Art.Put(g.actors, "fx/white", Art.Guide - 4, Vector2.zero, 1, 0, false); if (veil) { var cp = g.cam.cam.transform.position; veil.transform.position = new Vector3(cp.x, cp.y, 0); veil.transform.localScale = new Vector3(60, 40, 1); veil.color = new Color(.05f, .06f, .2f, veilK); }
            for (int i = 0; i < glasses.Count; i++)
            {
                var q = glasses[i]; string want = A + (q.broke ? "mirror2" : "mirror"); if (q.frame.sprite.name != want) q.frame.sprite = Art.Get(want); q.frame.color = Color.Lerp(q.frame.color, woke && phase < 2 ? new Color(.72f, .6f, .74f) : Color.white, U.Damp(1.5f, dt)); q.sheen.color = Color.white.A(q.broke ? 0 : q.front ? 1 : .34f); q.sheen.sortingOrder = q.front ? Art.Actor + 4 : Art.Prop + 3; var at = U.W(q.x, groundY + q.y); q.frame.transform.position = q.sheen.transform.position = at;
                if (q.show > .02f && q.img == null) q.img = new Twin(new Rig(g.actors, "boss/reflection", Art.Prop + 2), g.actors, Art.Prop + 2, false); if (q.img == null) continue; bool on = q.show > .02f; q.img.On(on); if (!on) continue; q.img.red = !q.glare; var e = q.glare ? new Look_ { x = bead.cx, face = bead.cx < q.x ? -1 : 1, swing = 0 } : Late(i == real ? .6f : 0);
                float off = asking ? Clamp((e.x - bead.cx) * .3f + Clamp((bead.cx - q.x) * .06f, -18, 18), -44, 44) : Clamp((e.x - q.x) * .16f, -40, 40); var foot = U.W(q.x + off, groundY - 24 - Min(105, e.up * (asking ? 1.05f : .6f))); q.img.rig.Pose(dt); q.img.rig.root.position = foot; big = Mathf.MoveTowards(big, asking ? 1 : 0, dt * 2); float zz = q.show * (1 + .6f * big); var z = new Vector2(zz, zz); q.img.rig.root.localScale = new Vector3(z.x, z.y, 1); q.img.Show(new Shot_ { x = q.x, y = 0, vx = Abs(off) < 40 ? e.vx * .3f : 0, vy = e.vy * .5f, atk = -1, sx = 1, sy = 1, face = e.face, air = e.air }, foot, z, dt, false, 0, q.glare ? 1 : 0, 0, 0, 0, g.frozen, false, 1);
            }
            foreach (var q in bars) { float k = q.k < 1 ? q.k * q.k * (3 - 2 * q.k) : 1; q.r.transform.position = U.W(q.x, Mathf.Lerp(q.from, q.to, k)); q.r.color = Color.white.A(mode == "dying" ? Mathf.Clamp01(1.5f - dieT) : 1); }
        }

        /// The ball, its splinters, and its thread: the loose end that trails, billows, and is thrown. Shared by the thing itself and its echo.
        class Twin
        {
            public readonly Rig rig; readonly Transform[] sp = new Transform[8], eye = new Transform[2], slit = new Transform[2]; readonly SpriteRenderer[] eyeR = new SpriteRenderer[2], slitR = new SpriteRenderer[2]; readonly Transform ball, shade, crack1, crack2, aura, knot; readonly SpriteRenderer auraR; readonly LineRenderer tail; readonly LineRenderer[] chute = new LineRenderer[4]; readonly Mesh mesh = new Mesh(); readonly MeshRenderer smear; readonly bool ghost; public bool red, tell; bool worn; static Material wool; float Rr => red ? .43f : R;
            const int N = 10, WN = 24, SM = 20; readonly Vector3[] rope = new Vector3[N], ropeV = new Vector3[N], whip = new Vector3[WN], smV = new Vector3[SM * WN]; readonly Color[] smC = new Color[SM * WN]; readonly float[] ang = new float[8], dist = new float[8]; float spin, lookX, lookY, tilt, blinkT = 2, chuteK, halo; bool swinging, placed; readonly SpriteRenderer knotR;
            static Material silk, smoke; static Material Silk => silk && silk.mainTexture ? silk : silk = new Material(Art.Lit) { mainTexture = Art.Tex("boss/reflection.thread") }; static Material Smoke => smoke && smoke.mainTexture ? smoke : smoke = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/reflection.smear") };
            public Twin(Rig r, Transform parent, int order, bool ghost)
            {
                rig = r; this.ghost = ghost; int a = 0, e = 0, l = 0; foreach (Transform t in r.root) { string n = t.name; if (n.Contains(".sp") && a < 8) { ang[a] = a * 45; sp[a++] = t; } else if (n.EndsWith("eye.glow") && e < 2) { eyeR[e] = t.GetComponent<SpriteRenderer>(); eye[e++] = t; } else if (n.EndsWith(".slit") && l < 2) { slitR[l] = t.GetComponent<SpriteRenderer>(); slit[l++] = t; } }
                ball = r["ball"]; shade = r["shade"]; crack1 = r["crack1.glow"]; crack2 = r["crack2.glow"]; aura = r["aura.glow"]; auraR = aura.GetComponent<SpriteRenderer>(); LineRenderer T(float w) { var q = Art.Thread(parent, w, order); if (!wool) wool = q.sharedMaterial; q.sharedMaterial = Silk; return q; } tail = T(.1f); tail.positionCount = N; for (int i = 0; i < 4; i++) { chute[i] = T(.06f); chute[i].enabled = false; } knotR = Art.Put(parent, A + "knot", order); knot = knotR.transform;
                var tri = new List<int>(); for (int k = 0; k < SM - 1; k++) for (int i = 0; i < WN - 1; i++) { int q = k * WN + i; tri.AddRange(new[] { q, q + 1, q + WN, q + 1, q + WN + 1, q + WN }); } var uv = new Vector2[SM * WN]; for (int q = 0; q < uv.Length; q++) uv[q] = new Vector2(q / WN / (SM - 1f), (q % WN) / (WN - 1f)); mesh.MarkDynamic(); mesh.vertices = smV; mesh.colors = smC; mesh.uv = uv; mesh.triangles = tri.ToArray(); smear = Art.Mesh(parent, mesh, Smoke, order - 1, "smear"); smear.enabled = false; if (ghost) foreach (var q in chute) q.startColor = q.endColor = Color.white.A(.5f);
            }
            public void Kill(bool all) { foreach (var o in new Component[] { tail, knot, smear, chute[0], chute[1], chute[2], chute[3] }) if (o) Kit.Kill(o.gameObject); if (all && rig.root) Kit.Kill(rig.root.gameObject); UnityEngine.Object.DestroyImmediate(mesh); }
            public void On(bool on) { if (rig.root.gameObject.activeSelf == on) return; rig.root.gameObject.SetActive(on); tail.enabled = knotR.enabled = on; if (!on) { smear.enabled = false; placed = false; foreach (var l in chute) l.enabled = false; } }

            /// mood: 0 calm as Bead, 1 a glare, 2 shut. fate: 1 reeling, 2 coming apart.
            public void Show(Shot_ s, Vector3 foot, Vector2 scale, float dt, bool ready, float aim, int mood, int cracks, int splinters, int fate, bool frozen, bool mending, float alpha)
            {
                if (dt <= 0) dt = 1e-5f; dt = Mathf.Min(dt, .05f); if (worn != red) Wear(); if (red) { cracks = -1; splinters = 0; if (mood == 1) mood = 0; } var mid = new Vector3(0, Rr, 0); float roll = s.rev != 0 ? s.rev : s.vx * (s.curl ? .7f : 1); if (!frozen) spin -= roll / 32 / R * dt * Mathf.Rad2Deg; bool hit = s.atk >= 0; if (hit && !frozen) spin -= s.sweep * dt * (s.atk < .1f ? 1100 : 250); ball.localPosition = shade.localPosition = crack1.localPosition = crack2.localPosition = aura.localPosition = mid; ball.localRotation = Quaternion.Euler(0, 0, spin); tilt = Mathf.Lerp(tilt, Mathf.Clamp(-s.vx / 24, -14, 14), U.Damp(14, dt)); float faceR = s.curl ? spin : tilt; crack1.gameObject.SetActive(cracks > 0); crack2.gameObject.SetActive(cracks > 1);
                halo = Mathf.Lerp(halo, ready || mending ? 1 : 0, U.Damp(12, dt)); if (!ghost) auraR.color = Color.white.A(cracks < 0 ? 0 : .32f + halo * .68f); aura.localScale = Vector3.one * (.8f + halo * .3f);
                // the face slides across the ball to look where it is going, just as Bead's does
                lookX = Mathf.Lerp(lookX, s.face * .125f, U.Damp(17, dt)); lookY = Mathf.Lerp(lookY, Mathf.Clamp(-s.vy / 9000, -.06f, .06f), U.Damp(10, dt)); if ((blinkT -= dt) < -.1f) blinkT = U.Rand(1.8f, 5); bool shut = mood == 2 || mending || blinkT < 0 && !ready; string want = red ? shut ? "bead/lid" : "bead/eye" : A + (shut ? "lid.glow" : mood == 1 ? "mad.glow" : "eye.glow"); var turn = Quaternion.Euler(0, 0, faceR);
                for (int i = 0; i < 2; i++) { float side = i * 2 - 1, far = -side * Mathf.Sign(lookX) > 0 ? .86f : 1; var at = new Vector3(lookX * (red ? .68f : 1) + side * (red ? .1f : .148f) * (far < 1 ? .93f : 1), (red ? 0 : -.03f) + lookY, 0); var z = Art.Get(want); if (eyeR[i].sprite != z) eyeR[i].sprite = z; eye[i].localPosition = mid + turn * at; eye[i].localRotation = turn; float open = hit ? .85f : ready ? 1.12f : fate == 2 ? 1.15f : 1; eye[i].localScale = red ? new Vector3(far, open, 1) : new Vector3(side * far * .86f, .86f * open, 1); slitR[i].enabled = !shut && !red; slit[i].localPosition = mid + turn * (at + new Vector3(lookX * .3f, lookY * .7f - (mood == 1 ? .03f : .008f), 0)); slit[i].localRotation = turn; float pk = mood == 1 ? ready ? .55f : .8f : 1.5f; slit[i].localScale = new Vector3(pk, mood == 1 ? .86f : 1.15f, 1); }
                // splinters: a crown at rest, spears when it means it, streaming behind when it goes
                float back = Mathf.Atan2(s.vy, -s.vx) * Mathf.Rad2Deg; bool fast = s.curl || Mathf.Abs(s.vx) + Mathf.Abs(s.vy) > 520; for (int i = 0; i < 8; i++) { bool on = i < splinters; if (sp[i].gameObject.activeSelf != on) sp[i].gameObject.SetActive(on); if (!on) continue; float u = splinters > 1 ? i / (splinters - 1f) - .5f : 0, a, d; if (fate == 1) { a = -90 + u * 150; d = .5f; } else if (fate == 2) { a = i * 45 + 20; d = dist[i] + dt * .5f; } else if (ready) { a = aim + u * 84; d = .5f + .05f * Mathf.Sin(Time.time * 50 + i); } else if (fast) { a = back + u * 80; d = .46f; } else { a = 90 + u * (splinters < 5 ? 150 : 235) + Mathf.Sin(Time.time * 1.7f + i) * 5 + tilt * 1.5f; d = .47f + .03f * Mathf.Sin(Time.time * 2.3f + i * 1.7f); }
                    ang[i] = Mathf.LerpAngle(ang[i], a, U.Damp(ready || fast ? 20 : 9, dt)); dist[i] = Mathf.Lerp(dist[i], d, U.Damp(16, dt)); float q = ang[i] * Mathf.Deg2Rad; sp[i].localPosition = mid + new Vector3(Mathf.Cos(q), Mathf.Sin(q), 0) * dist[i]; sp[i].localRotation = Quaternion.Euler(0, 0, ang[i] - 90); sp[i].localScale = Vector3.one * (cracks > 1 ? 1.15f : 1f); }
                if (ghost) { rig.Tint(new Color(.72f, 1, 1, alpha)); aura.gameObject.SetActive(false); tail.startColor = tail.endColor = knotR.color = Color.white.A(alpha); }
                var c = foot + new Vector3(0, R * scale.y, 0); if (!placed) { placed = true; for (int i = 0; i < N; i++) { rope[i] = c - new Vector3(s.face * (.4f + i * .09f), .2f, 0); ropeV[i] = Vector3.zero; } } if (hit) Swing(s, c, foot.y, Mathf.Min(1, s.atk / .27f), alpha); else Trail(s, c, foot.y, dt); Chute(s, c, dt);
            }
            void Wear() { worn = red; ball.GetComponent<SpriteRenderer>().sprite = Art.Get(red ? "bead/wound" : A + "ball"); shade.GetComponent<SpriteRenderer>().sprite = Art.Get(red ? "bead/shade" : A + "shade"); knotR.sprite = Art.Get(red && !tell ? "thread/knot" : A + "knot"); tail.sharedMaterial = red && !tell ? wool : Silk; foreach (var q in chute) q.sharedMaterial = red && !tell ? wool : Silk; }
            // where the thread is, f of the way through a swing: the path Bead's own takes
            static Vector3 WhipAt(in Shot_ q, Vector3 c, float floor, float s, float f)
            {
                float aim = q.dir == 1 ? 1.5708f : q.dir == 2 ? -1.5708f : q.face > 0 ? 0 : Mathf.PI, k = Mathf.Clamp01((f - s * .1f) / .3f); k = 1 - (1 - k) * (1 - k) * (1 - k); float drop = Mathf.Clamp01((f - .4f) / .6f), a = aim + q.sweep * (Mathf.Lerp(2.5f, -.12f, k) - drop * (.35f + s * .6f)), len = 1.5f * (f < .26f ? Mathf.Lerp(.5f, 1, Mathf.Sin(f / .26f * Mathf.PI / 2)) : f < .5f ? 1 : Mathf.Lerp(1, .42f, Mathf.SmoothStep(0, 1, (f - .5f) / .5f))), r = R * .7f + s * len, slack = Mathf.Sin(s * 7 - f * 16) * .16f * s * (.35f + drop * 1.1f) * (1 - Mathf.Exp(-Mathf.Abs(f - .3f) * 9));
                var p = c + new Vector3(Mathf.Cos(a) * r - Mathf.Sin(a) * slack, Mathf.Sin(a) * r + Mathf.Cos(a) * slack, 0); if (!q.air) p.y = Mathf.Max(p.y, floor + .09f); return p;
            }
            void Swing(in Shot_ s, Vector3 c, float floor, float f, float alpha)
            {
                swinging = true; for (int i = 0; i < WN; i++) whip[i] = WhipAt(s, c, floor, i / (WN - 1f), f); tail.widthMultiplier = .2f; tail.positionCount = WN; tail.SetPositions(whip); Knot(whip[WN - 1], whip[WN - 1] - whip[WN - 3], .85f); smear.enabled = f < .62f; if (!smear.enabled) return; float gone = (1 - Mathf.Clamp01((f - .3f) / .32f)) * alpha;
                for (int k = 0; k < SM; k++) for (int i = 0; i < WN; i++) { float u = i / (WN - 1f), v = k / (SM - 1f); smV[k * WN + i] = WhipAt(s, c, floor, u, Mathf.Max(0, f - k * .0105f)); smC[k * WN + i] = Color.white.A(Mathf.SmoothStep(0, 1, (u - .25f) / .4f) * Mathf.Clamp01((1 - v) * 2.5f) * gone); } mesh.vertices = smV; mesh.colors = smC; mesh.RecalculateBounds();
            }
            void Knot(Vector3 at, Vector3 along, float size) { knot.position = at; knot.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg); knot.localScale = Vector3.one * size; }
            void Trail(in Shot_ s, Vector3 c, float ground, float dt)
            {
                if (swinging) { swinging = false; smear.enabled = false; tail.positionCount = N; for (int i = 0; i < N; i++) { rope[i] = whip[i * (WN - 1) / (N - 1)]; ropeV[i] = Vector3.zero; } } tail.widthMultiplier = .16f; var top = c + new Vector3(-Mathf.Clamp(lookX * 9, -1, 1) * R * .8f, -.12f, 0); if ((rope[0] - top).sqrMagnitude > 9) for (int i = 0; i < N; i++) rope[i] = top; int n = Mathf.Max(1, Mathf.CeilToInt(dt / .009f)); float h = dt / n, floor = s.air ? -1e9f : ground + .05f;
                for (int q = 0; q < n; q++) { rope[0] = Vector3.Lerp(rope[0], top, 1f / (n - q)); for (int i = 1; i < N; i++) { float t = Time.time * 2.6f + i * .55f; ropeV[i] += new Vector3(Mathf.Sin(t) * 1.2f - s.face * 2.6f, Mathf.Cos(t * .8f) * 1.2f - 4.5f - (i == N - 1 ? 5 : 0), 0) * h; ropeV[i] *= 1 - 4.4f * h; var old = rope[i]; rope[i] += ropeV[i] * h; var d = rope[i] - rope[i - 1]; float L = d.magnitude; if (L > 1e-5f) rope[i] = rope[i - 1] + d / L * Mathf.Lerp(L, .115f, .92f); if (rope[i].y < floor) rope[i].y = floor; ropeV[i] = Vector3.ClampMagnitude((rope[i] - old) / h, 26); } } tail.SetPositions(rope); Knot(rope[N - 1], rope[N - 1] - rope[N - 3], .62f);
            }
            void Chute(in Shot_ s, Vector3 c, float dt)
            {
                chuteK = Mathf.MoveTowards(chuteK, s.glide ? 1 : 0, dt * (s.glide ? 7 : 16)); bool on = chuteK > .02f; foreach (var l in chute) l.enabled = on; if (!on) return; float k = 1 - (1 - chuteK) * (1 - chuteK), sway = Mathf.Sin(Time.time * 5) * .06f - s.vx / 1500; Vector3 Rim(float t) { float a = Mathf.Lerp(Mathf.PI * .97f, Mathf.PI * .03f, t); return c + new Vector3(Mathf.Cos(a) * 1.05f * k + sway, .4f + (.6f + Mathf.Sin(a) * .66f) * k + Mathf.Sin(t * 9 + Time.time * 9) * .03f, 0); }
                chute[0].positionCount = 20; for (int i = 0; i < 20; i++) chute[0].SetPosition(i, Rim(i / 19f)); chute[0].widthMultiplier = .17f; for (int n = 1; n < 4; n++) { chute[n].positionCount = 2; chute[n].SetPosition(0, c + Vector3.up * .3f); chute[n].SetPosition(1, Rim((n - 1) * .5f)); chute[n].widthMultiplier = .07f; }
            }
        }
    }
}
