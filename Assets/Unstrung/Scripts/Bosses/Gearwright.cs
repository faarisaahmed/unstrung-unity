using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// The Treadle Colossus: a gaunt tinkerer grown into his sewing machine, and the machine into the wall. First he is the wall: he runs about behind
    /// its iron shutters and leans out wherever he likes. Then he tears himself out of it and walks on his hands, along the floor and along the ceiling.
    /// At the last he has lost an arm; he swings by the other, and the lost one goes on sewing without him.
    [BossId("gearwright")]
    public class Gearwright : Boss
    {
        class Foot
        {
            public int side; public float x, y, ang, squash = 1, shadow, glint, punch, punchTo; public bool home = true, rest, harm, up, loose; public Vector2 elbow, at; public float shownAng;
            public SpriteRenderer pic, glow, pin, sleeve, sleeve2, bar1, bar2, fore, elb, cap, chute, dark; public SortingGroup armG, handG; public IEnumerable<SpriteRenderer> All { get { yield return pic; yield return pin; yield return sleeve; yield return sleeve2; yield return bar1; yield return bar2; yield return fore; yield return elb; yield return cap; yield return chute; } }
        }
        class Snare { public float x1, y1, x2, y2, k, live; }
        /// One shutter of the wall: where it belongs, how far it has been pushed aside, and its fall.
        class Shutter { public SpriteRenderer r, back; public float x, off, jit, vy, y, ang, va; public bool hole, down; }
        class Prop_ { public SpriteRenderer r; public int tx, ty; public float k = 1; public bool up; }
        const float S = 1.22f, FW = 122, FH = 106, HS = 1.13f; const int SX = 115; static readonly Color Hot = new Color(1, .66f, .34f), Pale = new Color(1, .81f, .58f), Ember = new Color(1, .5f, .3f);
        readonly float G, L0, L1, Top, HoleY, PW, baseSpeed; readonly Foot[] hand = new Foot[2]; readonly List<Shutter> wall = new List<Shutter>(); readonly List<Prop_> props = new List<Prop_>(); readonly List<(SpriteRenderer r, float at)> stitches = new List<(SpriteRenderer, float)>(); readonly List<SpriteRenderer> wreck = new List<SpriteRenderer>(); Snare snare; int count, hatchSide = 1; float dt60 = 1 / 60f;
        // where he is: mx along the room, rise above the floor. Hung: swinging by hand 0 from gx on the ceiling, at angle phi, on an arm hl long
        float mx, rise, riseTo, mxRate = 2.5f, gx, phi, hl = 250, hr = 7; float? mxTo; bool hung, inside = true, headOut, wallUp = true; Vector2 vo; Vector2? peek, biteAt; float door, doorTo, doorHalf = 215, doorRate = 13;
        // pose, and what it eases toward
        float slump, slumpTo, core, coreTo, flare, hatch, hatchTo, lit, vent, sink, lever, leverTo, needle, needleTo, feed, feedTo, feedPh, belt = 1, jaw, jawTo, tilt, tiltTo, wheel, spin, kick; bool needleHarm, needleScript, coreHit, headHit, scrape; Vector2? gaze;
        int torn, faceS = -1; float headAng, turnS = 1; Vector2 hp;
        // the long seam
        bool ramp; int rs = 1; Vector2 rampE; float bigX, bigY, hotA, hotB, hotK; bool bigOn, hot; readonly SpriteRenderer bigTip, bigBar; readonly List<DynSolid> treads = new List<DynSolid>(); bool riding; Foot held; int pulls;
        readonly Dictionary<string, SpriteRenderer> p = new Dictionary<string, SpriteRenderer>(); readonly Transform torsoN, headN, front; readonly SortingGroup frontG; readonly LineRenderer[] wires = new LineRenderer[3]; readonly LineRenderer taut, halo; readonly List<(SpriteRenderer slot, SpriteRenderer teeth, float x)> slots = new List<(SpriteRenderer, SpriteRenderer, float)>(); readonly UnityEngine.Rendering.Universal.Light2D eyeLamp, coreLamp; readonly Vector3[] wp = new Vector3[10];
        static readonly string[] Head = { "pins", "cushion", "lever", "maw", "jaw", "face", "wound", "lensoff", "lens", "lens3", "shatter", "eye.glow", "brow", "loupe" }, Body_ = { "coat", "spine", "gA", "gB", "gC", "heart.glow", "bobbin", "ribL", "ribR", "stubs", "hunch", "apron2", "apron" };
        readonly SpriteRenderer[] neck = new SpriteRenderer[8]; readonly LineRenderer cable; readonly SpriteRenderer pitman;

        public Gearwright(Game g, Marker m) : base(g, m, new BossCfg { id = "gearwright", music = "boss_gearwright", w = 240, h = 330, air = true, noPhysics = true, glints = 150, scale = S, staged = true, meet = 6.6f, introTime = 2, stagger = 70, staggerWindow = 2.6f, staggerTime = 1.9f, warn = new Color(1, .81f, .59f) })
        {
            if (dead) return; faceTurns = false; float X = m.tx * 32 + 16, probe = groundY - 144; float l = X, r = X; while (l > 32 && !room.Blocked(l - 4, probe, 4, 4)) l -= 4; while (r < room.PxW - 32 && !room.Blocked(r, probe, 4, 4)) r += 4; G = groundY; arena = new Box(l, 32, r - l, G - 32); L0 = l; L1 = r; Top = Max(room.CeilingAbove(X, G - 60), G - 672); mx = (l + r) / 2; baseSpeed = speedMul *= 1.08f; b = new Box(mx - 120, G - 330, 240, 330); Jumped(); trigger = new Box(L0 + 250, 0, L1 - L0 - 500, room.PxH);
            int n = Mathf.Max(5, Mathf.RoundToInt((L1 - L0) / 228)); PW = (L1 - L0) / n; float wk = PW / 200; HoleY = G - 250 * wk; for (int i = 0; i < n; i++) { float sx = L0 + (i + .5f) * PW; var sh = new Shutter { x = sx, hole = i % 2 == 0, back = Art.Put(g.actors, "boss/gearwright.inside", -28, U.W(sx, G), wk * 1.005f), r = Art.Put(g.actors, i % 2 == 0 ? "boss/gearwright.wallA" : "boss/gearwright.wallB", -24, U.W(sx, G), wk) }; sh.back.color = Dim_; wall.Add(sh); slots.Add((Art.Put(g.actors, "boss/gearwright.slot", -12, U.W(sx, G)), Art.Put(g.actors, "boss/gearwright.teeth", -13, U.W(sx, G)), sx)); }
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; var f = hand[i] = new Foot { side = s, x = mx + s * 80, y = G - 260 }; f.elbow = new Vector2(f.x, f.y - 90); f.at = new Vector2(f.x, f.y); f.armG = Group("arm", -4); f.handG = Group("hand", 3); SpriteRenderer Q(string q_, int o, bool lamp = true) { var q = Art.Put((o > 0 ? f.handG : f.armG).transform, "boss/gearwright." + q_, o, default, 1, 0, lamp); if (s > 0 && q_ is "cap" or "foot" or "chute") q.flipX = s > 0; return q; }
                f.bar2 = Q("bar", -7); f.bar1 = Q("bar", -6); f.fore = Q("bar", -5); f.chute = Q("chute", -9); f.sleeve = Q("sleeve", -5); f.sleeve2 = Q("sleeve", -4); f.cap = Q("cap", -3); f.elb = Q("elbow", -3); f.pic = Q("foot", 3); f.pin = Q("pinbar", 4); f.glow = Q("foot.glow", 5, false); f.dark = Art.Put(g.actors, "fx/soft", 1, default, 1, 0, false); f.dark.color = Color.clear;
            }
            var wm = Art.TexMat("boss/gearwright.wire"); wm.mainTexture.wrapMode = TextureWrapMode.Repeat; for (int i = 0; i < 3; i++) { wires[i] = Art.Thread(g.actors, .05f, -11); wires[i].sharedMaterial = wm; wires[i].positionCount = 10; wires[i].enabled = false; } taut = Art.Thread(g.actors, .1f, 2); taut.sharedMaterial = wm; taut.positionCount = 10; taut.enabled = false; halo = Art.Thread(g.actors, .3f, 1); halo.sharedMaterial = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/gearwright.band") }; halo.textureMode = LineTextureMode.Stretch; halo.positionCount = 10; halo.enabled = false;
            bigBar = Art.Put(g.actors, "boss/gearwright.nbar", 5); bigTip = Art.Put(g.actors, "boss/gearwright.ntip", 6); bigBar.enabled = bigTip.enabled = false; hp = new Vector2(mx, HoleY); if (rig == null) return; rig.root.GetComponent<SortingGroup>().sortingOrder = -26; torsoN = Kit.Node("torsoN", rig.root); // the head and its needle hang out over the walkway; the rest stands behind the floor
            front = Kit.Node("front", body); frontG = front.gameObject.AddComponent<SortingGroup>(); frontG.sortingOrder = -25; cable = Art.Thread(front, .34f, 0, Palette.Ink); cable.positionCount = 12; for (int i = 0; i < neck.Length; i++) neck[i] = Art.Put(front, "boss/gearwright.vert", 1 + i, default, (1 - i * .045f) * S); headN = Kit.Node("headN", front); pitman = Art.Put(rig.root, "boss/gearwright.bar", 2); foreach (var a in Body_) { p[a] = rig.Sprite(a); p[a].transform.SetParent(torsoN, false); } foreach (var a in Head) { p[a] = rig.Sprite(a); p[a].transform.SetParent(headN, false); } foreach (var a in Legs) p[a] = rig.Sprite(a); foreach (var a in new[] { "nbar", "ntip" }) { p[a] = rig.Sprite(a); p[a].transform.SetParent(front, false); } foreach (var f in hand) Behind(f, true); SortingGroup.UpdateAllSortingGroups();
            eyeLamp = Art.Lamp(headN, new Color(1, .72f, .38f), 0, 9, new Vector2(-.65f, .27f)); coreLamp = Art.Lamp(torsoN, new Color(1, .5f, .22f), 0, 8, new Vector2(0, 6.94f)); leak = Art.Lamp(g.actors, new Color(1, .55f, .25f), 0, 7);
        }
        static readonly Color Dim_ = new Color(.62f, .6f, .66f); static readonly string[] Legs = { "wheel", "wshade", "spool", "treadle", "frame" }; readonly UnityEngine.Rendering.Universal.Light2D leak; SortingGroup Group(string n, int o) { var q = Kit.Node(n, g.actors).gameObject.AddComponent<SortingGroup>(); q.sortingOrder = o; return q; }
        void Behind(Foot f, bool on) { f.armG.sortingOrder = on ? -25 : -4; f.handG.sortingOrder = on ? -25 : 3; }
        public override void Gone()
        {
            foreach (var f in hand) if (f != null) { if (f.armG) Kit.Kill(f.armG.gameObject); if (f.handG) Kit.Kill(f.handG.gameObject); if (f.dark) Kit.Kill(f.dark.gameObject); } foreach (var w in wires) if (w) Kit.Kill(w.gameObject); if (taut) Kit.Kill(taut.gameObject); if (halo) { Kit.Kill(halo.sharedMaterial); Kit.Kill(halo.gameObject); } foreach (var s in slots) { if (s.slot) Kit.Kill(s.slot.gameObject); if (s.teeth) Kit.Kill(s.teeth.gameObject); }
            foreach (var w in wall) { if (w.r) Kit.Kill(w.r.gameObject); if (w.back) Kit.Kill(w.back.gameObject); } foreach (var q in props) if (q.r) Kit.Kill(q.r.gameObject); foreach (var q in wreck) if (q) Kit.Kill(q.gameObject); foreach (var q in stitches) if (q.r) Kit.Kill(q.r.gameObject); foreach (var q in new[] { bigTip, bigBar }) if (q) Kit.Kill(q.gameObject); if (leak) Kit.Kill(leak.gameObject); Step_(false); wall.Clear(); props.Clear(); wreck.Clear(); stitches.Clear();
        }

        // ================================================================= where everything is
        static float Ease(float k) { k = Mathf.Clamp01(k); return k < .5f ? 2 * k * k : 1 - (2 - 2 * k) * (2 - 2 * k) / 2; } static float To(float v, float to, float rate, float dt) => v + (to - v) * Mathf.Min(1, rate * dt); static float Follow(float v, float to, float rate, float most, float dt) => v + Clamp((to - v) * Mathf.Min(1, rate * dt), -most * dt, most * dt);
        float Stay(float X, float pad = 240) => Clamp(X, L0 + pad, L1 - pad); bool Walking => torn > 0; float Drop_ => (Ease(slump) * 112 + Min(0, slump) * 90) * S + sink - rise; Vector2 HeadPos => hp; Vector2 Nape => new Vector2(mx + vo.x + tilt * -5, G + vo.y - 306 * S + Drop_); Vector2 CorePos => new Vector2(mx, G - 222 * S + Drop_); Vector2 Hatch(int s) => new Vector2(mx + s * 88 * S, G - 362 * S + Drop_); Vector2 Shoulder(int s) => new Vector2(mx + s * SX, G - 335 + Drop_); bool Shut => inside && !headOut;
        /// Where the head wants to be: at a porthole, out in front on its long neck, reared back before a blow, thrown forward with it, hung low when it is spent, or over the needle.
        Vector2 Rest()
        {
            if (Shut) return peek ?? new Vector2(mx, HoleY); if (biteAt != null) return biteAt.Value; var n = Nape; if (ramp) return Shoulder(-rs) + new Vector2(-rs * (34 + Sin(anim * 2) * 6), -48 + Sin(anim * 1.6f) * 5); if (needleScript || needleTo > .1f || needle > .15f) return new Vector2(mx, n.y - 22); if (slump > .6f) return n + new Vector2(faceS * 140, 78 + Sin(anim * 1.3f) * 4); if (mode == "fight" && tele > 0) return n + new Vector2(faceS * 84, -64); if (jaw > .45f) return n + new Vector2(faceS * 176, 24); float far = gaze != null ? 160 : 140; return n + new Vector2(faceS * far, (Walking ? 30 : -6) + Sin(anim * 1.6f) * 5);
        }
        float NTop => HeadPos.y + 42 * S; float NTip => Lerp(NTop + 40, G + 6, Ease(needle)); Box FootBox(Foot f, float inset) { bool r = Abs(Sin(f.ang)) > .7f; float W = (r ? FH : FW) - inset * 2, H = (r ? FW : FH * f.squash) - inset * 2; return new Box(f.x - W / 2, f.y - H / 2, W, H); } Box CoreBox => new Box(CorePos.x - 52, CorePos.y - 52, 104, 104);

        protected override bool Solid => false;   // only what moves to strike hurts; he himself can be climbed about on
        protected override IEnumerable<Box> Shape()
        {
            if (mode != "fight" || Shut) yield break; if (!headOut) foreach (var f in hand) { yield return FootBox(f, 2); var d = new Vector2(-Sin(f.ang), Cos(f.ang)); var w0 = new Vector2(f.x, f.y) - d * 60; int n_ = f.loose ? 2 : 6; for (int i = 0; i < n_; i++) { var q = Vector2.Lerp(f.elbow, w0, i / 5f); yield return new Box(q.x - 11, q.y - 11, 22, 22); } }
            yield return new Box(hp.x - 40, hp.y - 44, 80, 94); for (int i = 1; i < 4; i++) { var q = NeckAt(i / 4f); yield return new Box(q.x - 15, q.y - 15, 30, 30); } if (headOut) yield break; var n = Nape; var c = CorePos; yield return new Box(c.x - 62, c.y - 56, 124, 112); yield return new Box(mx - 98, n.y - 6, 196, 36);
        }
        Box Tail => new Box(mx + Sin(phi) * 60 - 46, Min(G - 92, G - 118 * S - rise - 66), 92, 92);
        protected override void Think(float dt)
        {
            foreach (var f in hand) if (f.harm) hits.Add(FootBox(f, 10)); if (needleHarm) hits.Add(new Box(HeadPos.x - 14, NTop, 28, NTip - NTop)); if (headHit) hits.Add(new Box(hp.x - 40, hp.y - 44, 80, 90)); if (scrape) hits.Add(Tail);
            if (hot && mode == "fight" && hotB > hotA && bead.m.b.y + bead.m.b.h > G - 9 && bead.cx > hotA && bead.cx < hotB) { bead.Hurt(1, bead.cx + rs); if (bead.m.vy > -300) { bead.m.vy = -640; fx.Spark(bead.cx, G - 6, 10, Hot, 360, -1.57f, 1.6f); } }
        }
        Vector2 Skull => hp + new Vector2(-faceS * 29, -5); Vector2 NeckAt(float t) { Vector2 a = Nape, d = Skull, b_ = a + new Vector2(-faceS * 32, biteAt != null ? -30 : -106), c = d + new Vector2(-faceS * 63, -56); float u = 1 - t; return a * (u * u * u) + b_ * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t); }
        public override bool OnBonk(float dmg, int dir)
        {
            if (!hittable) return false; var ab = bead.AttackBox(); if (held != null) { pulls++; held.squash = .78f; Sfx("clink", 1.2f, .8f + pulls * .15f); fx.Spark(held.x, held.y, 10, Palette.Candle, 380); Shake(3, .1f); }
            coreHit = ab != null && core > .6f && CoreBox.Hits(ab.Value); if (ab != null && !coreHit) foreach (var f in hand) if (FootBox(f, 2).Hits(ab.Value)) { fx.Spark(bead.cx + bead.m.facing * 28, bead.cy, 6, Palette.Candle, 300); break; }
            bool ok = base.OnBonk(dmg, dir); coreHit = false; return ok;
        }
        public override void Hurt(float dmg, int dir, string src) { if (coreHit && src == "bonk") { dmg = Mathf.Round(dmg * 1.5f); fx.Spark(CorePos.x, CorePos.y, 14, Hot, 420); fx.Bits(CorePos.x, CorePos.y, 4, Hot, 300); flare = Max(flare, .15f); } base.Hurt(dmg, dir, src); }

        // ================================================================= waking, breaking, dying
        void Steam(float t) => vent = Max(vent, t); static bool At(float t, float dt, float when) => t >= when && t - dt < when; Shutter Hole(float X) { Shutter best = null; foreach (var w in wall) if (w.hole && (best == null || Abs(w.x - X) < Abs(best.x - X))) best = w; return best; }
        float blink; Shutter peep;
        /// Asleep, he is a wall. But a wall with a small light in it, that goes out and comes on again in the next window whenever Bead walks on.
        protected override void Idle(float dt)
        {
            var w = Hole(bead.cx); if (w != peep) { peep = w; blink = .55f; if (w != null) { foreach (var q in wall) if (Abs(q.x - w.x) < PW * 1.1f) q.jit = .5f; Sfx("tick", .5f, .55f); } } if ((blink -= dt) > 0) { lit = Max(0, lit - dt * 6); return; }
            if (peep != null) { peek = new Vector2(peep.x, HoleY); mx = Stay(peep.x, 120); if (lit < .05f) hp = peek.Value; } lit = Min(.75f, lit + dt * 3);
        }
        float x0i, shade = 1, shaded = 1;
        protected override void OnStart()
        {
            Wide(1.2f); Mood("#e8e4ff", 1.3f, 1.2f); inside = true; doorTo = door = 0; lit = 0; float d = bead.cx < (L0 + L1) / 2 ? 1 : -1; x0i = Stay(bead.cx + d * 130, 250); if (Met) { mx = x0i; peek = null; foreach (var w in wall) w.jit = 1; Sfx("slam", .8f, .7f); return; }
            peep = Hole(bead.cx); peek = new Vector2(peep.x, HoleY); hp = peek.Value; g.cam.focusZoom = .8f; g.cam.focus = new Vector2((bead.cx + peep.x) / 2, G - 150);
        }
        protected override void IntroUpdate(float dt, float t)
        {
            var a = hand[0]; var c = hand[1]; if (Met)
            {
                if (At(t, dt, .45f)) Burst(); if (At(t, dt, .7f)) { jawTo = 1; Steam(1.2f); fx.Ring(HeadPos.x, HeadPos.y, 30, 360, .8f, Hot); } if (At(t, dt, 1.5f)) jawTo = 0; return;
            }
            if (At(t, dt, .9f)) { lit = 1; Sfx("lever", .7f, 1.3f); } if (t > .9f && t < 2) lit = t is > 1.35f and < 1.45f ? .1f : 1; if (At(t, dt, 2)) { lit = 0; Sfx("tick", .8f, .5f); }          // one lens, in the window over Bead's head. It blinks. It goes out
            if (At(t, dt, 2.5f)) { peek = null; mx = x0i; hp = new Vector2(mx, HoleY); doorHalf = 24; doorTo = 1; doorRate = 20; Sfx("slam", 1.1f, .8f); Shake(5, .2f); fx.Dust(mx, G - 200, 8, look.dust, 160, 0, TAU); g.cam.focus = new Vector2((bead.cx + mx) / 2, G - 180); g.cam.focusZoom = .86f; }   // a crack of firelight down the wall
            shade = Ease((t - 3.3f) / 1.1f); for (int i = 0; i < 2; i++) { var f = hand[i]; float at = 2.95f + i * .42f; if (t < at) { f.home = false; f.x = mx + f.side * 8; f.y = G - 270 - i * 60; f.ang = f.shownAng = -f.side * PI / 2; f.at = new Vector2(f.x, f.y); continue; } if (At(t, dt, at)) { Behind(f, false); Sfx("clink", 1.3f, .5f); Sfx("bonkWall", 1, .7f); Shake(4, .15f); fx.Spark(mx + f.side * 40, f.y, 10, Hot, 300); } if (t < 5.1f) { f.x = mx + f.side * (doorHalf * door + 20); f.ang = -f.side * PI / 2; } }   // and a hand on either side of it
            if (t > 3.75f && t < 4.7f) { if (At(t, dt, 3.75f)) Sfx("gateOpen", 1.3f, .6f); doorHalf = Lerp(24, 215, Ease((t - 3.75f) / .9f)); door = 1; Shake(1.5f, .05f); if (Rnd() < .3f) fx.Dust(mx + Pick(-1, 1) * doorHalf, G - Rand(20, 400), 2, look.dust, 120); core = coreTo = .2f; }
            if (At(t, dt, 4.55f)) { inside = false; Sfx("rustle", 1, .5f); hpRate = 3.4f; float d = bead.cx < mx ? 1 : -1; biteAt = new Vector2(bead.cx + d * 74, G - 128); lit = 1; g.cam.focusZoom = .74f; g.cam.focus = new Vector2(bead.cx + d * 60, G - 130); }                    // the face comes down to look
            if (At(t, dt, 5.45f)) { biteAt = null; hpRate = 9; Reveal(null, .8f); jawTo = 1; coreTo = 0; foreach (var f in hand) f.home = true; Steam(1.6f); Shake(9, .8f); g.cam.Punch(1); fx.Ring(HeadPos.x, HeadPos.y, 30, 420, .8f, Hot); g.cam.focus = new Vector2((bead.cx + mx) / 2, G - 230); g.cam.focusZoom = 1; if (Abs(bead.cx - mx) < 400) bead.Knock(bead.cx < mx ? -230 : 230, .2f); }
            if (At(t, dt, 6.3f)) { jawTo = 0; g.cam.focus = null; doorRate = 13; }
        }
        float hpRate = 9; void Burst() { inside = headOut = false; peek = null; doorHalf = 215; doorTo = 1; door = .6f; doorRate = 13; lit = 1; Steam(.6f); foreach (var f in hand) { Behind(f, false); f.home = true; f.x = mx + f.side * 120; f.y = G - 260; } Sfx("gateOpen", 1, 1.3f); Sfx("slam", 1, .8f); Shake(7, .3f); fx.Dust(mx - 190, G - 100, 6, look.dust, 260); fx.Dust(mx + 190, G - 100, 6, look.dust, 260); }
        protected override void OnInterrupt()
        {
            foreach (var f in hand) { if (f.up) { f.up = false; f.ang = 0; } f.home = true; f.harm = f.rest = false; f.shadow = f.punchTo = 0; Behind(f, false); } foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; snare = null; needleHarm = needleScript = noStagger = headHit = scrape = headOut = calm = swinging = false; needleTo = hatchTo = leverTo = jawTo = tiltTo = coreTo = slumpTo = tele = 0; gaze = biteAt = peek = null; mxTo = null; held = null; hopT = 1; hopping = false;
            if (hung) { hung = false; phi = 0; hand[0].ang = 0; } if (ramp) { ramp = false; Step_(false); } bigOn = false; Cool(); if (inside && mode == "fight") { inside = false; } if (wallUp) { doorTo = 1; doorHalf = 215; } riseTo = torn == 1 ? 90 : 0; riseRate = 5; feedTo = torn > 1 && mode == "fight" ? 1 : 0; foreach (var q in props) q.up = torn > 0;
        }
        protected override void OnPhase(int n) { speedMul = baseSpeed * (1 + .06f * (n - 1)); Interrupt(n == 2 ? Walkout() : Tear()); if (n == 2) Chain("stride", "seam"); else Chain("pendulum", "hammer"); }
        IEnumerator Walkout()
        {   // he goes back in and shuts the wall. Nothing. Then light in every seam of it, and it all comes down, and he walks out on his hands
            noStagger = true; hittable = false; yield return Duck(); lit = 0; Sfx("gateClose", 1.2f, .7f); Mood("#a8b0ff", .5f, .35f); yield return .4f; float w = L1 - L0; foreach (float q in new[] { .32f, .64f }) { int tx = Mathf.RoundToInt((L0 + w * q) / 32); props.Add(new Prop_ { tx = tx, ty = FloorTy - 3, r = Art.Put(g.actors, "boss/gearwright.ledge", -13, U.W(tx * 32 + 80, G - 96)), k = 0 }); Warn(tx * 32, G - 96, 160, 96, 1.1f, Pale); } foreach (var q in props) q.r.enabled = false;
            Sfx("charge", 1.2f, .6f); tele = 1.1f; for (float t = 0; t < 1.1f; t += 1 / 60f) { foreach (var q in wall) q.jit = .3f + t * .7f; leakTo = t * 2.4f; coreTo = 1; if (Rnd() < .5f) fx.Dust(Rand(L0, L1), G - Rand(20, 500), 1, look.dust, 90); if (Rnd() < .12f) { Sfx("bonkWall", .8f, Rand(.5f, .9f)); Shake(3, .1f); } yield return null; }
            wallUp = false; leakTo = 0; lit = 1; Sfx("explode", 1.5f, .8f); Sfx("phase"); g.HitStop(.1f); Shake(12, 1); g.cam.Punch(1); foreach (var q in wall) { q.down = true; q.vy = -Rand(40, 160) - Max(0, 260 - Abs(q.x - mx)) * .5f; q.va = Rand(-26, 26); fx.Dust(q.x, G, 5, look.dust, 260); } Mood("#ffd2a4", 1.5f, .8f, .1f); Wide(1.3f); yield return .34f; torn = 1; inside = false; Leave(); foreach (var f in hand) { Behind(f, false); f.home = false; f.x = mx + f.side * 90; f.y = G - 260; } riseTo = 90; riseRate = 6; SortingGroup.UpdateAllSortingGroups();
            for (int i = 0; i < 2; i++) { var f = hand[i]; yield return Arc(f, mx + f.side * 230, G - FH / 2, 190, .34f); f.squash = .74f; Impact(f.x, FW + 40, true, false); } foreach (var q in props) q.up = true; jawTo = 1; coreTo = 0; Sfx("bossRoar", 1.5f, .85f); Shake(10, .9f); fx.Ring(HeadPos.x, HeadPos.y, 30, 420, .8f, Hot); Steam(1.4f); yield return .7f; jawTo = 0; foreach (var f in hand) f.home = true; noStagger = false; hittable = true; yield return .15f;
        }
        /// The iron legs, the wheel and the spool stay where they were; the wheel goes on turning.
        void Leave() { if (rig == null) return; var o = new Vector2(mx, G); foreach (var n in Legs) { var r = p[n]; if (!r.sprite || n == "wshade") { On(n, false); continue; } var q = Art.Put(g.actors, "boss/gearwright." + n, n == "wheel" ? -28 : -27, default, S); q.transform.position = r.transform.position; q.color = new Color(.62f, .6f, .72f); wreck.Add(q); On(n, false); } pitman.enabled = false; }
        IEnumerator Tear()
        {   // an arm comes off at the shoulder, and the chest with it. The lamps go. The floor starts to run, and does not stop
            noStagger = true; hittable = false; slumpTo = -.35f; coreTo = jawTo = 1; Sfx("bossRoar", 1.5f, .7f); Shake(12, 1.2f); g.cam.Punch(1); g.SlowMo(.3f, .5f); Steam(2.5f); tele = 1; var f = hand[1]; f.home = false; for (float t = 0; t < .6f; t += 1 / 60f) { f.x += Sin(t * 80) * 2; f.y = To(f.y, G - 230, 5, dt60); f.x = To(f.x, mx + 330, 4, dt60); yield return null; }
            torn = 2; Sfx("explode", 1.5f); Sfx("phase"); f.loose = true; var c = CorePos; if (rig != null) { fx.Scrap(p["ribR"], 2); fx.Scrap(f.sleeve, 2); fx.Scrap(f.bar1, 1); foreach (int s in new[] { -1, 1 }) fx.Spark(c.x + s * 90, c.y, 14, Hot, 700); } fx.Bits(c.x, c.y, 34, Palette.Ink.To(Palette.Steel, .35f), 620, -1.57f, TAU, .4f, 1.3f); fx.Ring(c.x, c.y, 30, 360, .7f, Hot); Shake(12, .8f); g.HitStop(.12f); Mood("#ff9478", .86f, 1); feedTo = 1; belt = bead.cx < mx ? 1 : -1; Sfx("lever", 1.2f, .5f);
            yield return Arc(f, Stay(mx + (mx > (L0 + L1) / 2 ? -420 : 420), 80), G - FH / 2, 120, .5f); f.squash = .7f; Impact(f.x, FW, true, false); yield return .35f; slumpTo = coreTo = jawTo = 0; f.home = true; hopT = 1.6f; noStagger = false; hittable = true; yield return Hung(); yield return .1f;
        }
        protected override IEnumerator Staggered()
        {   // it slumps, the lamp guttering, the heart swung open
            stunned = calm = true; Sfx("bossHit", 1.4f); Sfx("slam", 1, .7f); g.SlowMo(.3f, .35f); Shake(8, .4f); Steam(cfg.staggerTime); riseRate = 9; riseTo = 0; slumpTo = 1.05f; coreTo = 1; jawTo = .8f; tiltTo = 5; foreach (var f in hand) f.rest = true; fx.Spark(HeadPos.x, HeadPos.y, 20, Hot, 420); yield return cfg.staggerTime; stunned = calm = false; slumpTo = coreTo = jawTo = tiltTo = 0; riseTo = torn == 1 ? 90 : 0; riseRate = 5; foreach (var f in hand) f.rest = false; count = 0; Sfx("charge"); yield return .6f;
        }
        protected override void OnDeath() { bool h = hung; OnInterrupt(); if (h) riseRate = 9; calm = true; riseTo = 0; slumpTo = coreTo = jawTo = 1; tiltTo = -7; foreach (var f in hand) f.rest = true; Steam(3); g.cam.focus = new Vector2(mx, G - 170); g.cam.focusZoom = .92f; }
        protected override void OnFinish() { g.cam.focus = null; foreach (var f in hand) foreach (var r in f.All) if (r && r.enabled) fx.Scrap(r, f.side * .8f); g.hud.Banner("The last stitch is dropped", "The pedal goes round twice more on its own, then stops."); }

        // ================================================================= every step
        float riseRate = 5, leakTo, leakI, hlTo = 250, gxTo, hopT = 1, hopX, hopX0; bool calm, swinging, hopping;
        public override void Step(float dt) { dt60 = dt; base.Step(dt); if (!dead) Animate(dt); }
        void Animate(float dt)
        {
            bool fight = mode == "fight"; slump = To(slump, slumpTo, mode == "dying" ? 1.2f : 3.6f, dt); core = To(core, coreTo, 6, dt); hatch = To(hatch, hatchTo, 7, dt); lever = To(lever, leverTo, 14, dt); jaw = To(jaw, jawTo, 10, dt); tilt = To(tilt, tiltTo, 5, dt); feed = To(feed, feedTo, 2.5f, dt); feedPh += dt * feed * 2 * belt; flare = Max(0, flare - dt); vent = Max(0, vent - dt); kick = To(kick, 0, 9, dt); leakI = To(leakI, leakTo, 8, dt); if (!needleScript) needle = To(needle, needleTo, 6, dt);
            door = To(door, doorTo, doorRate, dt); if (mxTo is float go) mx = Follow(mx, go, mxRate, 620, dt);
            if (hung)
            {   // the pendulum: he hangs from one hand by the shoulder
                hr = Min(40, hr + dt * 60); gx = Follow(gx, gxTo, 6, 900, dt); hl = To(hl, hlTo, 6, dt); if (!swinging) phi = To(phi, Sin(anim * 1.7f) * .13f, 4, dt); var j = new Vector2(gx + Sin(phi) * hl, Top + 60 + Cos(phi) * hl); mx = To(mx, j.x + SX, hr, dt); rise = To(rise, G - 335 - j.y, hr, dt); var h0 = hand[0]; h0.x = gx; h0.y = Top + FH / 2; h0.ang = To(h0.ang, PI, 14, dt);
            }
            else rise = To(rise, riseTo + (Walking && fight && riseTo > 50 ? Sin(anim * 2.1f) * 7 : 0), riseRate, dt);
            wheel += dt * (mode == "dormant" ? 0 : mode == "dying" ? 12 : 34 + (tele > 0 ? 60 : 0)); spin += dt * (60 + core * 340); { float dx = (gaze?.x ?? bead.cx) - mx; if (Abs(dx) > 34) faceS = dx < 0 ? -1 : 1; if (ramp) faceS = -rs; hp = Vector2.Lerp(hp, Rest(), Min(1, (biteAt != null && headHit ? 34 : slump > .6f ? 4 : hung && swinging ? 24 : tele > 0 ? 6 : hpRate) * dt)); } if (mode == "dying") { sink += dt * 70 * Min(1, dieT); lit = Max(0, lit - dt * .5f); if (Rnd() < .3f) fx.Spark(CorePos.x + Rand(-120, 120), CorePos.y + Rand(-160, 60), 3, Hot, 300); } else if (stunned) lit = Rnd() < .25f ? .25f : .6f; else if (fight && wallUp && !Shut || fight && !wallUp && hittable) lit = To(lit, 1, 4, dt);
            Wall(dt); foreach (var f in hand)
            {
                f.glint = Max(0, f.glint - dt); f.squash = To(f.squash, 1, 6, dt); f.punch = To(f.punch, f.punchTo, 26, dt); if (!f.home || hung && f.side < 0) continue; if (f.loose) { Hop(f, dt); continue; }
                float hx, hy; if (Walking) { hx = Clamp(mx + f.side * (f.rest ? 250 : 190), L0 + 62, L1 - 62); hy = G - FH / 2; } else { hx = Clamp(mx + f.side * 310, L0 + 66, L1 - 66); hy = f.rest ? G - FH / 2 : G - 246 + Sin(anim * 1.8f + f.side) * 8; } f.x = To(f.x, hx, Walking ? 5 : 3.5f, dt); f.y = To(f.y, hy, f.rest || Walking ? 8 : 3.5f, dt); f.ang = To(f.ang, 0, 8, dt); f.shadow = To(f.shadow, 0, 6, dt);
            }
            var sn = snare; if (sn != null && sn.live > 0 && fight) { sn.live -= dt; float dx = sn.x2 - sn.x1, dy = sn.y2 - sn.y1; int n = Mathf.CeilToInt(Hypot(dx, dy) / 16); for (int i = 0; i <= n; i++) hits.Add(new Box(sn.x1 + dx * i / n - 8, sn.y1 + dy * i / n - 8, 16, 16)); }
            if (fight && feed > .5f && bead.m.grounded && bead.m.b.y + 24 >= G - 3 && !bead.dead) room.MoveX(ref bead.m.b, belt * 64 * feed * dt);   // the feed dogs carry Bead along
            if (held != null && !bead.dead) { var m = bead.m; m.Release(); m.b.x = held.x - 12; m.b.y = held.y + 16; m.vx = m.vy = 0; m.grounded = false; }
            Ride(); foreach (var q in props) { if (q.up != q.k > 0) { if (q.up) { bool clear = !new Box(q.tx * 32 - 4, q.ty * 32 - 22, 168, 24).Hits(bead.m.b); if (clear) { q.k = .01f; Carve(q.tx, q.ty, 5, 1, '='); Sfx("land", .8f, .6f); fx.Dust(q.tx * 32 + 80, G, 8, look.dust, 180); } } else { q.k = 0; Carve(q.tx, q.ty, 5, 1, ' '); Sfx("slam", .7f, 1.2f); fx.Dust(q.tx * 32 + 80, G, 8, look.dust, 180); } } if (q.k > 0) q.k = Min(1, q.k + dt * 7); }
            if (hot) { hotK = Min(1, hotK + dt * 6); if (Rnd() < .5f) fx.Spark(Rand(hotA, hotB), G - 6, 1, Hot, 130, -1.57f, 1, .1f, .4f); }
            if (vent > 0 && !Shut) foreach (int s in new[] { -1, 1 }) if (Rnd() < .35f) { var q = Hatch(s); fx.Dust(q.x, q.y, 1, Palette.Bone, 190, -1.57f + s * .3f, .5f, .8f, .9f); }
            if (torn > 1 && fight && Rnd() < .3f) { var q = CorePos; fx.Spark(q.x + Rand(-80, 80), q.y + Rand(-60, 40), 1, Hot, 200, -1.57f, 1.2f, .1f, .6f); if (hand[1].loose) fx.Spark(hand[1].elbow.x, hand[1].elbow.y, 1, Hot, 200, -1.57f, 2, .1f, .4f); }
            b = new Box(mx - 120, G - 330 - rise + Max(0, slump) * 60, 240, 330);
        }
        /// The shutters: pushed aside by whatever part of him is out, rattled by him running behind them, and in the end thrown down.
        void Wall(float dt)
        {
            float half = doorHalf * door; foreach (var w in wall)
            {
                if (w.down) { w.vy += 900 * dt; w.y += w.vy * dt; w.ang += w.va * dt; w.va += Sign(w.va) * 40 * dt; float al = Mathf.MoveTowards(w.back.color.a, 0, dt * 2.4f); w.back.color = Dim_.A(al); if (w.r.enabled && w.y > 640) { w.r.enabled = false; if (Abs(w.x - bead.cx) < 500) Shake(4, .15f); Sfx("slam", .6f, .6f); fx.Dust(w.x, G, 6, look.dust, 240); } }
                else { float to = half < 2 ? 0 : w.x < mx ? Min(0, mx - half - (w.x + PW / 2)) : Max(0, mx + half - (w.x - PW / 2)); w.off = To(w.off, to, 18, dt); w.jit = Max(0, w.jit - dt * 2.2f); }
            }
        }
        /// The hand he lost: it waits, it gathers itself, it comes down where Bead was going.
        void Hop(Foot f, float dt)
        {
            float W = FW + 10; if (calm || mode != "fight" || needleScript) { hopping = false; f.harm = false; hopT = .9f; f.y = To(f.y, G - FH / 2, 9, dt); f.x = Clamp(f.x + Sin(anim * 31) * .6f, L0 + 62, L1 - 62); f.ang = To(f.ang, 0, 8, dt); return; }
            hopT -= dt * speedMul; if (!hopping) { f.y = To(f.y, G - FH / 2, 10, dt); f.ang = Sin(anim * 9) * .05f; if (hopT < .25f) f.squash = .84f; if (hopT <= 0) { hopping = true; hopT = .8f; hopX0 = f.x; hopX = Clamp(f.x + Clamp(bead.cx + bead.m.vx * .2f - f.x, -430, 430), L0 + W / 2, L1 - W / 2); WarnFloor(hopX - W / 2, W, .8f, 22); Sfx("leap", .8f, .7f); } return; }
            float k = 1 - hopT / .8f; if (k < .82f) { float u = k / .82f; f.x = Lerp(hopX0, hopX, Ease(u * 1.15f)); f.y = G - FH / 2 - 210 * Sin(Min(1, u * 1.1f) * PI / 2); f.punchTo = -1; f.ang = Sin(u * PI) * .3f * Sign(hopX - hopX0); hopY = f.y; return; }
            f.ang = 0; f.harm = true; f.punchTo = 1; float v = Min(1, (k - .82f) / .18f); f.x = hopX; f.y = Lerp(hopY, G - FH / 2, v * v); if (v >= 1) { f.harm = false; hopping = false; hopT = 1.05f; f.squash = .76f; Impact(hopX, W, false); }
        }
        float hopY;

        // ---- the arm as a road
        readonly Vector2[] road = new Vector2[5]; float? Road(float X) { for (int i = 0; i < 4; i++) { var a = road[i]; var c = road[i + 1]; if (X >= Min(a.x, c.x) && X <= Max(a.x, c.x)) return Lerp(a.y, c.y, Abs(c.x - a.x) < 1 ? 0 : (X - a.x) / (c.x - a.x)); } return null; }
        /// Lays steps along the arm that is down, from the back of the hand to the shoulder (or takes them up).
        void Step_(bool on)
        {
            foreach (var t in treads) room?.dyn.Remove(t); treads.Clear(); riding = false; if (!on) return; var f = hand[rs > 0 ? 0 : 1]; var J = new Vector2(mx - rs * SX, G - 335 - riseTo); road[0] = new Vector2(f.x - rs * 58, G - 97); road[1] = new Vector2(f.x + rs * 14, G - 118); road[2] = rampE + new Vector2(0, -13); road[3] = J + new Vector2(0, -16); road[4] = J + new Vector2(rs * 74, -22); float lo = Min(road[0].x, road[4].x), hi = Max(road[0].x, road[4].x);
            for (float X = lo; X < hi; X += 24) if (Road(X + 12) is float y) { var t = new DynSolid { box = new Box(X, y, 24, 8), oneway = true }; treads.Add(t); room.dyn.Add(t); }
        }
        void Ride()
        {
            if (treads.Count == 0) { riding = false; return; } var m = bead.m; float bot = m.b.y + m.b.h; if (Road(bead.cx) is not float y) { riding = false; return; }
            if (riding && m.vy >= 0 && m.dropT <= 0 && Abs(bot - y) < 24 && !room.Blocked(m.b.x, y - m.b.h, m.b.w, m.b.h - 1)) { m.b.y = y - m.b.h; m.vy = 0; m.grounded = true; m.coyote = BeadMotor.Coyote; }
            riding = m.grounded && Abs(m.b.y + m.b.h - y) < 20 && m.vy >= 0;
        }
        void Cool() { hot = false; hotA = hotB = 0; foreach (var q in stitches) if (q.r) Kit.Kill(q.r.gameObject); stitches.Clear(); }

        // ================================================================= choosing
        /// Every few moves it runs too hot and has to slump and vent.
        protected override IEnumerable<Attack> Attacks()
        {
            bool P1 = phase < 2, P2 = phase == 2, P3 = phase > 2, due = count >= 4 && !P3; Attack N(string n, Func<IEnumerator> fn, float w) => new Attack(n, () => { count++; return fn(); }, due ? 0 : w);
            yield return N("lockstitch", Lockstitch, P2 ? 0 : P1 ? 2.6f : 1.6f); yield return N("clamp", Clamp_, P1 ? 2.4f : 0); yield return N("cuckoo", Cuckoo, P1 ? 2.8f : 0); yield return N("pluck", Pluck, P1 ? 2 : P2 ? 1.5f : 0); yield return N("snare", SnareAttack, P1 ? 1.8f : P2 ? 1.6f : 0); yield return N("buttons", Buttons, P1 ? 1.6f : 0);
            yield return N("stride", Stride, P2 ? 2.6f : 0); yield return N("swing", Swing, P2 ? 2.6f : 0); yield return N("bobbin", Bobbin, P2 ? 1.8f : P3 ? 1.8f : 0); yield return N("pinch", Pinch, P2 ? 1.8f : 0); yield return N("seam", Seam, P2 ? 2.2f : P3 ? 1.8f : 0); yield return N("pendulum", Pendulum, P3 ? 2.6f : 0); yield return N("hammer", Hammer, P3 ? 2.2f : 0); yield return new Attack("overheat", () => Overheat(phase > 1 ? 1.8f : 2.1f), due ? 1 : 0);
        }
        Shot Pin(float X, float Y, float VX, float VY, float grav, float r, float life, bool still = false) { var s = Fire(X, Y, VX, VY, new Opt { art = "needle", color = "#ffe9bd", r = r, gravity = grav, life = life, noScale = still }); s.tr.localScale = Vector3.one * (r < 8 ? 1.6f : 1.35f); return s; }
        IEnumerator Move(Foot f, float X, float Y, float dur) { float x0 = f.x, y0 = f.y, T = dur / speedMul; for (float t = 0; t < T;) { t += dt60; float k = Ease(t / T); f.x = Lerp(x0, X, k); f.y = Lerp(y0, Y, k); yield return null; } }
        IEnumerator Arc(Foot f, float X, float Y, float lift, float dur) { float x0 = f.x, y0 = f.y, a0 = f.ang, T = dur / speedMul; f.home = false; for (float t = 0; t < T;) { t += dt60; float k = Min(1, t / T); f.x = Lerp(x0, X, Ease(k)); f.y = Lerp(y0, Y, k * k) - lift * Sin(k * PI); f.ang = Lerp(a0, 0, k); yield return null; } f.x = X; f.y = Y; f.ang = 0; }
        IEnumerator Both(float xl, float yl, float xr, float yr, float dur, Action each = null) { var a = hand[0]; var c = hand[1]; Vector2 p0 = new Vector2(a.x, a.y), q0 = new Vector2(c.x, c.y); float T = dur / speedMul; for (float t = 0; t < T;) { t += dt60; float k = Ease(t / T); a.x = Lerp(p0.x, xl, k); a.y = Lerp(p0.y, yl, k); c.x = Lerp(q0.x, xr, k); c.y = Lerp(q0.y, yr, k); each?.Invoke(); yield return null; } }
        IEnumerator For(float sec, Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += dt60) { fn(t / T); yield return null; } fn(1); }
        void Impact(float X, float W, bool big, bool harm = true) { if (harm) Zone(X - W / 2, G - 40, W, 40, .1f); Sfx("slam", big ? 1.3f : .8f, big ? .85f : 1.1f); Shake(big ? 9 : 5, big ? .35f : .2f); g.cam.Kick(0, big ? 5 : 2.5f); fx.Dust(X - W * .4f, G, big ? 8 : 4, look_, 240, -2.4f, 1, .7f); fx.Dust(X + W * .4f, G, big ? 8 : 4, look_, 240, -.7f, 1, .7f); fx.Spark(X, G - 4, big ? 18 : 9, Hot, 520, -1.57f, 2.4f); if (big) fx.Ring(X, G - 10, 10, 150, .35f, Palette.Bone); }
        Color look_ => g.look.dust; float MidX => (L0 + L1) / 2;

        // ================================================================= getting about
        /// Behind the wall: hands in, shutters to.
        IEnumerator Duck()
        {
            if (inside) yield break; foreach (var f in hand) f.home = false; gaze = null; mxTo = null; yield return Both(mx - 70, G - 270, mx + 70, G - 270, .24f); foreach (var f in hand) Behind(f, true); inside = true; headOut = false; peek = null; doorTo = 0; Sfx("gateClose", .8f, 1.4f); Shake(3, .1f); yield return .15f;
        }
        /// ...and along it, making the plates jump as he passes.
        IEnumerator Run_(float X, float speed = 1500)
        {
            float x0 = mx, D = Abs(X - mx), T = Max(.26f, D / speed) / speedMul, tick = 0; for (float t = 0; t < T; t += dt60) { mx = Lerp(x0, X, Ease(t / T)); foreach (var f in hand) { f.x = mx + f.side * 60; f.y = G - 270; } foreach (var w in wall) if (Abs(w.x - mx) < PW * .7f) w.jit = 1; lit = .8f; if ((tick -= dt60) <= 0) { tick = .11f; Sfx("bonkWall", .6f, Rand(.7f, 1)); Shake(2.5f, .08f); fx.Dust(mx, G, 2, look_, 140); fx.Dust(mx, G - Rand(150, 420), 1, look_, 90); } yield return null; } mx = X;
        }
        /// To where the next move wants him: behind the wall while there is one, on his hands after that.
        IEnumerator Shift(float X)
        {
            X = Stay(X); if (Walking) { yield return Scuttle(X); yield break; } if (!inside && Abs(X - mx) < 150) yield break; yield return Duck(); yield return Run_(X); Burst(); yield return .3f;
        }
        IEnumerator Scuttle(float X, bool up = false, int least = 2, float per = .155f)
        {   // hand over hand: the leading one reaches, the other catches up
            float x0 = mx; int d = X > mx ? 1 : -1, n = Mathf.Max(least, Mathf.CeilToInt(Abs(X - mx) / 215) * 2); n += n % 2; if (Abs(X - mx) < 40) yield break; mxRate = 7; foreach (var f in hand) f.home = false; float half = up ? 150 : 180, Y = up ? Top + FH / 2 : G - FH / 2; for (int i = 0; i < n; i++) { var f = hand[(i % 2 == 0) == (d > 0) ? 1 : 0]; float goal = Lerp(x0, X, (i / 2 + 1) / (n / 2f)); mxTo = Lerp(x0, X, (i + 1f) / n); float fxX = Clamp(goal + f.side * half, L0 + 60, L1 - 60); if (up) yield return Move(f, fxX, Y, per); else { yield return Arc(f, fxX, Y, 70, per); f.squash = .86f; } Sfx(up ? "clink" : "land", .9f, .6f); Shake(2.5f, .08f); if (up) { fx.Spark(f.x, Top + 6, 6, Hot, 260, 1.57f, 2); } else fx.Dust(f.x, G, 4, look_, 160); } mxTo = X;
        }
        IEnumerator Climb()
        {
            var a = hand[0]; var c = hand[1]; a.home = c.home = false; riseRate = 7; riseTo = 20; tele = .35f; Sfx("charge", .8f, .8f); yield return .32f; a.up = c.up = true; riseTo = 120; Sfx("leap", 1.2f, .7f); yield return Both(mx - 150, Top + FH / 2, mx + 150, Top + FH / 2, .36f, () => { a.ang = To(a.ang, PI, 13, dt60); c.ang = To(c.ang, PI, 13, dt60); }); a.ang = c.ang = PI; Sfx("slam", 1, 1.3f); Shake(5, .2f); fx.Spark(a.x, Top + 6, 8, Hot, 300, 1.57f, 2); fx.Spark(c.x, Top + 6, 8, Hot, 300, 1.57f, 2); riseTo = 165; yield return .16f;
        }
        IEnumerator Crash(float open_)
        {   // lets go of the ceiling over Bead
            var a = hand[0]; var c = hand[1]; yield return Scuttle(Stay(bead.cx, 200), true, 2, .17f); mxTo = null; float X = mx; Sfx("warn"); Warn(X - 140, G - 150, 280, 150, .62f); tele = .62f; coreTo = .5f; yield return For(.62f, k => { a.x += Sin(k * 90) * 1.2f; c.x -= Sin(k * 90) * 1.2f; }); a.up = c.up = false; Sfx("whip", 1, .6f); float r0 = rise, y0 = a.y; riseTo = 0; slumpTo = .9f; riseRate = 60; yield return For(.17f, k => { rise = riseTo = Lerp(r0, 0, k * k); a.y = c.y = Lerp(y0, G - FH / 2, k * k); a.x = X - 150 - 90 * k; c.x = X + 150 + 90 * k; a.ang = c.ang = PI * (1 - k); }); riseTo = 0; slump = .5f; a.ang = c.ang = 0; Zone(X - 140, G - 150, 280, 150, .14f); Impact(X, 300, true, false); Shake(12, .5f); g.HitStop(.05f); Shockwave(X - 150, -1, 400); Shockwave(X + 150, 1, 400); Steam(open_); slumpTo = 1; coreTo = 1; jawTo = .6f; count = 0; yield return open_; slumpTo = coreTo = jawTo = 0; Stand_(); yield return .4f;
        }
        void Stand_() { foreach (var f in hand) f.home = true; mxTo = null; riseRate = 5; riseTo = torn == 1 ? 90 : 0; }

        // ================================================================= in the wall
        /// Lockstitch: a dashed seam across the floor, and he runs along behind it. Stand in the gaps; the last knot is heavy. At the end his lost hand does it alone.
        IEnumerator Lockstitch()
        {
            int ph = phase; bool lone = ph > 2; if (lone) { yield return Hung(); gxTo = bead.cx < MidX ? L1 - 420 : L0 + 260; } else yield return Shift(bead.cx < MidX ? L1 - 260 : L0 + 260); int dir = bead.cx < mx ? 1 : -1; if (lone) dir = hand[1].x < MidX ? 1 : -1; var f = lone ? hand[1] : hand[dir < 0 ? 1 : 0]; f.home = false; float lo = L0 + FW / 2 + 12, hi = L1 - FW / 2 - 12, sp = lone ? 205 : 222, W = FW + 8; var xs = new List<float>(); for (float X = dir > 0 ? lo : hi; X >= lo - 1 && X <= hi + 1; X += dir * sp) xs.Add(X);
            var pat = Pick(new[] { .32f }, new[] { .25f, .25f, .5f }); var beats = new List<float>(); for (int i = 0; i < xs.Count; i++) beats.Add(pat[i % pat.Length]); beats[beats.Count - 1] = .85f;
            Sfx("charge"); tele = .8f; tiltTo = -dir * 3; mxRate = 1.6f; yield return Move(f, xs[0], G - 190, .4f); leverTo = -1; float T = .45f; for (int i = 0; i < xs.Count; i++) { T += beats[i]; WarnFloor(xs[i] - W / 2, W, T, 24); } yield return .45f; yield return Stitch(f, xs, beats, W, true); leverTo = 0;
            if (lone)
            {   // backstitch: back along the seam, into the gaps it left
                var back = new List<float>(); var bb = new List<float>(); for (int i = xs.Count - 2; i >= 0; i--) { back.Add((xs[i] + xs[i + 1]) / 2); bb.Add(.29f); } yield return .15f; Sfx("charge", 1, 1.2f); tele = .5f; float T2 = .55f; for (int i = 0; i < back.Count; i++) { T2 += bb[i]; WarnFloor(back[i] - W / 2, W, T2, 24, Ember); } yield return .55f; yield return Stitch(f, back, bb, W, false);
            }
            f.glint = .2f; gaze = null; mxTo = null; tiltTo = 0; yield return .7f; f.home = true;   // the knot holds: the hand is caught in its own seam
        }
        IEnumerator Stitch(Foot f, List<float> xs, List<float> beats, float W, bool heavyLast)
        {
            for (int i = 0; i < xs.Count; i++)
            {
                float bt = beats[i] / speedMul; bool last = heavyLast && i == xs.Count - 1; float up = last ? G - 290 : G - 178, drop = last ? .16f : Min(.12f, bt * .4f), x0 = f.x, y0 = f.y; if (!hung) mxTo = Stay(Lerp(xs[i], MidX, .25f));
                for (float t = 0; t < bt - drop;) { t += dt60; float k = Min(1, t / (bt - drop)); f.x = Lerp(x0, xs[i], Ease(k * 1.4f)); f.y = Lerp(y0, up, Ease(k * 2)); f.punchTo = -1; gaze = new Vector2(f.x, f.y); tiltTo = Clamp((mx - f.x) / 200, -4, 4); if (last && k > .5f) { f.glint = .12f; tele = .1f; jawTo = .8f; f.x += Sin(t * 90) * 1.2f; } yield return null; }
                f.harm = true; f.punchTo = 1; float y1 = f.y; for (float t = 0; t < drop;) { t += dt60; float k = Min(1, t / drop); f.y = Lerp(y1, G - FH / 2, k * k); yield return null; } f.x = xs[i]; f.y = G - FH / 2; f.harm = false; f.squash = .8f; leverTo = leverTo > 0 ? -1 : 1; Sfx("tick", 1.4f, .8f); Impact(f.x, last ? W + 40 : W, last); if (last) { jawTo = 0; foreach (int s in new[] { -1, 1 }) Pin(f.x + s * 40, G - 30, s * 230, -520, 1500, 6, 1.2f); }
            }
        }

        /// Clamp: one hand, the other hand, he waits, and then the heavy one, which spits pins to either side.
        IEnumerator Clamp_()
        {
            yield return Shift(bead.cx + (bead.cx < MidX ? 170 : -170)); var f = hand[bead.cx < mx ? 0 : 1]; mxRate = 2.4f; yield return ClampOnce(f, false, .72f); f = hand[1 - Array.IndexOf(hand, f)]; yield return ClampOnce(f, false, .5f); f = hand[1 - Array.IndexOf(hand, f)]; yield return ClampOnce(f, true, .95f); gaze = null; mxTo = null;
        }
        IEnumerator ClampOnce(Foot f, bool last, float T)
        {
            f.home = false; Sfx("charge"); T /= speedMul; float hy = G - 330, W = FW + 14; tele = T; f.punchTo = -1; var q = WarnFloor(f.x - W / 2, W, T * speedMul + .28f, 22);
            for (float t = 0; t < T;) { t += dt60; f.x = To(f.x, Clamp(bead.cx, L0 + FW / 2, L1 - FW / 2), 6, dt60); f.y = To(f.y, hy, 7, dt60); f.shadow = Min(1, t / T); q.box.x = f.x - W / 2; mxTo = Stay(f.x - f.side * 190); gaze = new Vector2(f.x, G - 80); tiltTo = Clamp((mx - f.x) / 160, -5, 5); yield return null; }
            f.glint = .3f; tele = .3f; Sfx("warn"); jawTo = .7f; yield return .22f; f.harm = true; f.punchTo = 0; for (float v = 400; f.y + FH / 2 < G;) { v += 6000 * dt60; f.y = Min(G - FH / 2, f.y + v * dt60); yield return null; } f.harm = false; f.shadow = 0; f.squash = .76f; jawTo = 0; Impact(f.x, W, true); g.HitStop(.03f);
            if (!last) { yield return .12f; f.home = true; yield break; } var ds = new[] { 150f, 270f, 210f }; const float T2 = .55f, GR = 1500; for (int k = 0; k < 2; k++)
            {   // the needle in the hand punches: pins lobbed to marked spots, near then far
                var tgt = new[] { Clamp(f.x - ds[k], L0 + 20, L1 - 20), Clamp(f.x + ds[k], L0 + 20, L1 - 20) }; foreach (var X in tgt) Warn(X - 24, G - 18, 48, 18, (.13f + T2) * speedMul, Hot); f.glint = .15f; Sfx("thrust"); f.punchTo = -1.4f; for (int j = 0; j < 8; j++) { if (j == 4) f.punchTo = 1.2f; f.y = G - FH / 2 + (j % 2 > 0 ? 2 : -2); yield return null; } f.y = G - FH / 2; f.squash = .9f; fx.Spark(f.x, G - 60, 8, Hot, 420, -1.57f, 2);
                foreach (var X in tgt) { var v = ArcVel(f.x, G - 60, X, G - 8, T2, GR); Pin(f.x, G - 60, v.x, v.y, GR, 7, 1.4f, true); } yield return .3f;
            }
            f.punchTo = 0; tiltTo = 0; yield return .8f; f.home = true;
        }

        /// Cuckoo: the wall is shut. A pair of shutters jumps open, the head comes out on its long neck and bites the floor. Again, somewhere else. Then he waits for you.
        IEnumerator Cuckoo()
        {
            yield return Duck(); int n = 4; for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1; float beat = last ? .95f : i == 0 ? .62f : .46f; int d = bead.cx < L0 + 330 ? 1 : bead.cx > L1 - 330 ? -1 : i % 2 == 0 ? Sign(mx - bead.cx) : -Sign(mx - bead.cx); if (d == 0) d = 1; yield return Run_(Stay(bead.cx + d * 165, 130), 1900); float tx = Clamp(bead.cx + bead.m.vx * .12f, mx - 250, mx + 250); int fc = tx < mx ? -1 : 1; doorHalf = 104; doorTo = 1; headOut = true; frontG.sortingOrder = 2; gaze = new Vector2(tx, G); biteAt = new Vector2(mx + fc * 34, G - 250); lit = 1; Sfx("gateOpen", .8f, 1.5f); Sfx("tick", 1.4f, .7f); Shake(3, .1f); fx.Dust(mx, G - 260, 5, look_, 160, 0, TAU);
                Warn(tx - 62, G - 116, 124, 116, beat); tele = beat; jawTo = last ? 1 : .6f; yield return For(beat, k => { biteAt = new Vector2(mx + fc * Lerp(34, -10, k) + (last ? Sin(k * 70) * 2 : 0), G - 250 - 34 * k); }); headHit = true; Sfx("whip", 1, .8f); biteAt = new Vector2(tx, G - 46); yield return .12f; jawTo = 0; Sfx("slam", 1.2f); Sfx("clink", 1, .6f); Shake(last ? 9 : 6, .25f); fx.Spark(tx, G - 6, 16, Hot, 480, -1.57f, 2.4f); fx.Dust(tx, G, 8, look_, 220); yield return .06f; headHit = false;
                if (last) { jawTo = .2f; core = 0; for (float t = 0; t < 1.25f / speedMul; t += dt60) { biteAt = new Vector2(tx + Sin(t * 34) * 3, G - 48 + Sin(t * 21) * 2); if (Rnd() < .1f) fx.Spark(tx, G - 8, 2, Hot, 200, -1.57f, 2); yield return null; } } else yield return .24f;   // the last time its teeth are stuck in the floor
                biteAt = new Vector2(mx, HoleY); yield return .16f; headOut = false; biteAt = null; doorTo = 0; Sfx("gateClose", .7f, 1.5f); yield return .1f;
            }
            gaze = null; yield return Run_(Stay(mx + (mx < MidX ? 330 : -330))); Burst(); yield return .35f;
        }

        /// Snare: the wire pinned to both walls, and he slides along it. Low: jump. High: stay down. Slanted: where it's low, jump.
        IEnumerator SnareAttack()
        {
            int ph = phase; float go = bead.cx < MidX ? L1 - 330 : L0 + 330; if (!Walking) yield return Shift(L0 + L1 - go); var a = hand[0]; var c = hand[1]; a.home = c.home = false; riseTo = Walking ? 130 : 0; mxRate = .9f; mxTo = go; float xl = L0 + 52, xr = L1 - 52, LO = G - 30, HI = G - 86, TOP = G - 150, FLOOR = G - 12, so = FH * .42f; var low = new Vector2(LO, LO); var high = new Vector2(HI, HI); Vector2 Slant() => Pick(new Vector2(FLOOR, TOP), new Vector2(TOP, FLOOR)); Vector2 Flat() => Pick(low, high);
            var seq = ph == 1 ? Pick(new[] { low, high, low }, new[] { high, low, low }, new[] { low, low, high }) : new[] { Flat(), Slant(), Flat(), Slant() };
            for (int i = 0; i < seq.Length; i++)
            {
                float yl = seq[i].x, yr = seq[i].y; var sn = snare = new Snare { x1 = a.x, y1 = a.y + so, x2 = c.x, y2 = c.y + so, k = i == 0 ? 0 : .3f }; leverTo = -.4f; yield return Both(xl, yl - so, xr, yr - so, i == 0 ? .5f : .28f, () => { sn.x1 = a.x; sn.y1 = a.y + so; sn.x2 = c.x; sn.y2 = c.y + so; }); sn.x1 = xl; sn.y1 = yl; sn.x2 = xr; sn.y2 = yr;
                float tw = i == seq.Length - 1 ? .9f : .66f; WarnLine(xl, yl, xr, yr, 22, tw, Ember); leverTo = -1; Sfx("charge"); tele = tw; slumpTo = -.12f; jawTo = .3f; for (float t = 0; t < tw / speedMul; t += dt60) { sn.k = t / (tw / speedMul); a.glint = c.glint = .06f; yield return null; }
                leverTo = 1; slumpTo = .1f; jawTo = 1; sn.k = 1; sn.live = .2f; Sfx("whip", 1.3f); Sfx("slash"); Shake(5, .2f); for (int j = 0; j < 9; j++) fx.Spark(Lerp(xl, xr, j / 8f), Lerp(yl, yr, j / 8f), 3, Hot, 300); yield return .3f; sn.k = .3f; leverTo = 0; jawTo = 0; yield return .1f;
            }
            snare = null; mxTo = null; slumpTo = .3f; riseTo = 0; a.home = c.home = a.rest = c.rest = true; yield return .75f; slumpTo = 0; a.rest = c.rest = false; Stand_(); yield return .2f;
        }

        /// Buttons: a row lands together, then rolls at Bead in step. Jump each, or bounce along the tops. He crosses the wall and throws the next from the other side.
        IEnumerator Buttons()
        {
            for (int q = 0; q < 2; q++)
            {
                int from = bead.cx < MidX ? 1 : -1; if (q > 0) from = mx > MidX ? -1 : 1; yield return Shift(from > 0 ? L1 - 270 : L0 + 270); hatchSide = from; hatchTo = 1; tele = .5f; tiltTo = from * 5; gaze = Hatch(from); Sfx("charge"); yield return .5f; int n = q == 0 ? 4 : 3; float gap = q == 0 ? 175 : 235, wall_ = from > 0 ? L1 - 50 : L0 + 50; var xs = new List<float>(); for (int j = 0; j < n; j++) { float X = wall_ - from * j * gap; if (Abs(X - bead.cx) > 130 && X > L0 + 30 && X < L1 - 30) xs.Add(X); }
                const float T = .9f, GR = 1300, r = 17; var h = Hatch(from); foreach (var X in xs) { WarnFloor(X - r - 4, r * 2 + 8, T * speedMul, 18); g.Add(new RollButton(g, h.x, h.y, (X - h.x) / T, (G - r - h.y) / T - .5f * GR * T) { floor = G, lo = L0, hi = L1, roll = 265, dir = -from }); }
                kick = 1; jawTo = .6f; tiltTo = -from * 3; Sfx("throw", 1.3f, .8f); Sfx("spit"); Shake(5); fx.Dust(h.x, h.y, 10, Palette.Bone, 260, -1.57f, 1.2f, .8f, .8f); fx.Spark(h.x, h.y, 12, Hot, 460, -1.57f, 1.2f); yield return .45f; jawTo = hatchTo = 0;
            }
            tiltTo = 0; gaze = null; yield return .5f;
        }

        /// Pluck: a hand comes down open and closes. If it has Bead, it carries it up to the needle in his mouth; three good knocks and the fingers let go.
        IEnumerator Pluck()
        {
            yield return Shift(bead.cx + (bead.cx < MidX ? 230 : -230)); var f = hand[bead.cx < mx ? 0 : 1]; f.home = false; mxRate = 2; Sfx("rustle", 1, .7f); float T = .8f / speedMul; tele = T; f.punchTo = -1.6f; var q = Warn(f.x - 58, G - 104, 116, 104, T * speedMul + .16f, Hot); for (float t = 0; t < T;) { t += dt60; f.x = To(f.x, Clamp(bead.cx, L0 + 62, L1 - 62), 7, dt60); f.y = To(f.y, G - 230, 8, dt60); f.shadow = Min(1, t / T); q.box.x = f.x - 58; mxTo = Stay(f.x - f.side * 200); gaze = new Vector2(f.x, G - 60); yield return null; }
            f.glint = .25f; yield return .1f; Sfx("whip", 1, .7f); float y0 = f.y; yield return For(.1f, k => f.y = Lerp(y0, G - FH / 2, k * k)); f.squash = .8f; f.shadow = 0; Sfx("clink", 1.4f, .6f); Shake(5, .15f); fx.Dust(f.x, G, 8, look_, 200); mxTo = null; bool got = !bead.dead && Abs(bead.cx - f.x) < 62 && bead.m.b.y + 24 > G - 108 && !bead.m.dashing;
            if (got)
            {
                held = f; pulls = 0; noStagger = true; Sfx("hook", 1.2f, .7f); jawTo = 1; needleScript = false; float hx = mx + f.side * 96; gaze = null; Sfx("charge", 1, .7f); float up = 0; needle = 0; while (up < 2.3f && pulls < 3 && !bead.dead) { up += dt60 * speedMul; float k = Ease(up / .8f); f.x = To(f.x, hx, 4.5f, dt60) + Sin(up * 40) * .6f; f.y = To(f.y, G - 268, 4.5f, dt60); biteAt = new Vector2(mx + f.side * 88, G - 392 - Max(0, up - .8f) * 22); needleTo = up > .8f ? .22f : 0; tele = .1f; if (up > 1.7f) f.glint = .1f; yield return null; }
                bool free = pulls >= 3; if (!free && !bead.dead) { Sfx("thrust", 1.3f); biteAt = new Vector2(f.x, f.y - 74); headHit = false; yield return For(.12f, _ => { }); held = null; bead.invuln = 0; bead.Hurt(1, f.x); bead.Knock(-f.side * 420, .25f); Shake(8, .3f); jawTo = 0; needleTo = 0; biteAt = null; noStagger = false; yield return .5f; }
                else { held = null; bead.m.vy = -420; bead.m.airDashes = 1; bead.invuln = Max(bead.invuln, .5f); Sfx("parry", 1.2f); fx.Ring(f.x, f.y, 10, 130, .35f, Palette.Bone); fx.Spark(f.x, f.y, 22, Palette.Candle, 480); g.HitStop(.07f); needleTo = 0; biteAt = null; noStagger = false; jawTo = .8f; slumpTo = 1; coreTo = 1; riseTo = 0; f.home = true; foreach (var h in hand) h.rest = true; Sfx("bossHit"); yield return 1.7f; slumpTo = coreTo = jawTo = 0; foreach (var h in hand) h.rest = false; }   // fingers knocked open, and he reels
            }
            else { for (int i = 0; i < 40; i++) { f.punchTo = i % 10 < 5 ? 1 : -.5f; f.squash = Min(f.squash, .93f); yield return null; } yield return .35f; }   // a handful of nothing
            f.punchTo = 0; gaze = null; Stand_(); yield return .2f;
        }

        IEnumerator Overheat(float dur)
        {   // slumps forward, venting: head low, and from phase 2 the heart hangs open
            count = 0; slumpTo = 1; riseTo = 0; coreTo = phase > 1 ? 1 : 0; jawTo = .55f; Steam(dur); Sfx("burst"); foreach (var f in hand) f.home = f.rest = true; yield return dur; slumpTo = coreTo = jawTo = 0; foreach (var f in hand) f.rest = false; Stand_(); Sfx("charge"); yield return .35f;
        }

        // ================================================================= on his hands
        /// Stride: he walks over Bead. One hand, the other, one, the other; he waits; then both.
        IEnumerator Stride()
        {
            int d = bead.cx < mx ? -1 : 1; if (d < 0 && mx < L0 + 420) d = 1; else if (d > 0 && mx > L1 - 420) d = -1; mxRate = 5; float W = FW + 8; for (int i = 0; i < 6; i++)
            {
                bool lead = i % 2 == 0; var f = hand[lead == (d > 0) ? 1 : 0]; var o = hand[1 - Array.IndexOf(hand, f)]; float X = lead ? o.x + d * 430 : o.x - d * 165; if (Abs(X - bead.cx) < 110) X = bead.cx; X = Clamp(X, L0 + 64, L1 - 64); if (lead && Abs(X - o.x) < 180) break; float beat = i == 0 ? .56f : .4f; WarnFloor(X - W / 2, W, beat, 22); tele = .2f; riseTo = 118; mxTo = Stay((X + o.x) / 2, 180); f.home = false; f.punchTo = -1; float x0 = f.x, y0 = f.y, T = beat / speedMul, fall = .11f; for (float t = 0; t < T - fall;) { t += dt60; float k = Min(1, t / (T - fall)); f.x = Lerp(x0, X, Ease(k * 1.15f)); f.y = Lerp(y0, G - 215, Ease(k * 1.7f)); f.ang = Sin(k * PI) * -.25f * d; yield return null; }
                f.ang = 0; f.harm = true; f.punchTo = 1; float y1 = f.y; yield return For(fall * speedMul, k => f.y = Lerp(y1, G - FH / 2, k * k)); f.harm = false; f.squash = .8f; riseTo = 74; Impact(X, W, false);
            }
            // both: over his head, a breath, and down on either side of where Bead is
            var a = hand[0]; var c = hand[1]; a.home = c.home = false; jawTo = 1; riseTo = 60; tele = .8f; Sfx("charge", 1.2f, .7f); mxRate = 6; float B = 0; var q = WarnFloor(mx - 170, 340, .85f, 30); for (float t = 0, T = .62f / speedMul; t < T; t += dt60) { mxTo = Stay(bead.cx, 200); q.box.x = mx - 170; a.x = To(a.x, mx - 96, 8, dt60); c.x = To(c.x, mx + 96, 8, dt60); a.y = To(a.y, G - 440, 8, dt60); c.y = To(c.y, G - 440, 8, dt60); yield return null; }
            mxTo = null; B = mx; a.glint = c.glint = .3f; yield return .23f; a.harm = c.harm = true; Sfx("whip", 1, .6f); yield return For(.11f, k => { a.y = c.y = Lerp(G - 440, G - FH / 2, k * k); a.x = B - 96; c.x = B + 96; }); a.harm = c.harm = false; a.squash = c.squash = .74f; jawTo = .4f; Impact(B, 340, true); g.HitStop(.05f); Shockwave(B - 180, -1, 400); Shockwave(B + 180, 1, 400); riseTo = 0; riseRate = 9; slumpTo = .75f; coreTo = 1; Steam(1.2f); count = Mathf.Max(0, count - 1); yield return 1.25f; slumpTo = coreTo = jawTo = 0; Stand_(); yield return .25f;
        }

        /// Swing: up to the ceiling and hand over hand along it, shaking pins loose with every grip, until he is over Bead. Then he lets go.
        IEnumerator Swing()
        {
            yield return Climb(); float X = bead.cx < MidX ? L1 - 300 : L0 + 300; if (Abs(X - mx) < 300) X = L0 + L1 - X; float x0 = mx; int d = X > mx ? 1 : -1, n = 6; mxRate = 6; for (int i = 0; i < n; i++)
            {
                var f = hand[(i % 2 == 0) == (d > 0) ? 1 : 0]; float goal = Lerp(x0, X, (i / 2 + 1) / (n / 2f)); mxTo = Lerp(x0, X, (i + 1f) / n); tiltTo = -d * 5; yield return Move(f, Clamp(goal + f.side * 150, L0 + 60, L1 - 60), Top + FH / 2, .25f); tiltTo = d * 4; Sfx("clink", 1.2f, .6f); Shake(4, .12f); fx.Spark(f.x, Top + 8, 8, Hot, 280, 1.57f, 2); float y = G - 300, T = Mathf.Sqrt(2 * 300 / 1300f); foreach (float o in i % 2 == 0 ? new[] { -96f, 96 } : new[] { 0f, d * 200 }) { float px_ = mx + o; if (px_ < L0 + 20 || px_ > L1 - 20) continue; WarnFloor(px_ - 20, 40, T * speedMul, 16, Hot); Pin(px_, y, 0, 0, 1300, 10, 1.3f, true).tr.localScale = Vector3.one * 1.9f; } yield return .1f;
            }
            tiltTo = 0; yield return Crash(1.35f);
        }

        /// Bobbin: hung from the ceiling, the heart opens and spins out pins in turning arms. Walk with the gap.
        IEnumerator Bobbin()
        {
            bool lone = phase > 2; if (lone) { yield return Hung(); gxTo = MidX - SX; hlTo = 235; yield return .4f; } else { yield return Climb(); yield return Scuttle(MidX, true, 2, .18f); } coreTo = 1; Sfx("charge", 1.3f, .7f); tele = .75f; WarnCircle(MidX, CorePos.y, 80, .75f, Hot); yield return .75f; int arms = lone ? 4 : 3, n = 22; float a0 = Atan2(bead.cy - CorePos.y, bead.cx - CorePos.x) + PI / arms, turn = Pick(-1, 1) * (lone ? 1.05f : 1.15f); jawTo = .4f;
            for (int i = 0; i < n; i++)
            {
                if (lone && i == n / 2) { flare = .45f; Sfx("warn"); tele = .5f; WarnCircle(CorePos.x, CorePos.y, 80, .5f, Ember); yield return .5f; turn = -turn; } var c = CorePos; for (int k = 0; k < arms; k++) { float a = a0 + k * TAU / arms; if (Sin(a) > -.3f) Pin(c.x + Cos(a) * 44, c.y + Sin(a) * 44, Cos(a) * 290, Sin(a) * 290, 0, 9, 3.4f); } if (i % 3 == 0) Sfx("laser", .6f, 1.2f); flare = .08f; a0 += turn * .115f; tiltTo = Sin(i * .5f) * 5; yield return .115f;
            }
            jawTo = tiltTo = 0; yield return .25f; if (lone) yield return Fall_(1.5f); else yield return Crash(1.5f);
        }

        /// Pinch: both hands scissor in from the walls, at Bead's height, and then at the other.
        IEnumerator Pinch()
        {
            var a = hand[0]; var c = hand[1]; a.home = c.home = false; riseTo = 120; bool low = bead.m.grounded && bead.cy > G - 80; mxTo = MidX; mxRate = 2; for (int r = 0; r < 2; r++)
            {
                float fy = low ? G - 52 : G - 156; Sfx("lever"); yield return Both(L0 + FH / 2 + 4, fy, L1 - FH / 2 - 4, fy, r == 0 ? .5f : .34f, () => { a.ang = To(a.ang, -PI / 2, 9, dt60); c.ang = To(c.ang, PI / 2, 9, dt60); }); a.ang = -PI / 2; c.ang = PI / 2; Sfx("charge"); float tw = r == 0 ? .58f : .72f; Warn(L0, fy - 50, L1 - L0, 100, tw); tele = tw; jawTo = .4f; a.punchTo = c.punchTo = -1; mxTo = Stay(bead.cx, 260); mxRate = 5;
                for (float t = 0; t < tw / speedMul;) { t += dt60; a.glint = c.glint = .1f; a.y = fy + Sin(t * 80) * 1.4f; c.y = fy - Sin(t * 80) * 1.4f; yield return null; }
                float meet = Clamp(bead.cx, L0 + 150, L1 - 150), sp = 1080 * speedMul; Sfx("slash", 1.3f); a.harm = c.harm = true; a.punchTo = c.punchTo = 1; jawTo = 1; while (a.x < meet - FH / 2 || c.x > meet + FH / 2) { a.x = Min(meet - FH / 2, a.x + sp * dt60); c.x = Max(meet + FH / 2, c.x - sp * dt60); if (Rnd() < .6f) { fx.Dust(a.x - 40, fy, 1, look_, 60); fx.Dust(c.x + 40, fy, 1, look_, 60); } yield return null; }
                a.harm = c.harm = false; Sfx("slam", 1.4f); Shake(10, .4f); g.HitStop(.05f); fx.Ring(meet, fy, 10, 170, .4f, Palette.Bone); fx.Spark(meet, fy, 26, Hot, 620); Zone(meet - 30, fy - 50, 60, 100, .1f); a.squash = c.squash = .8f; for (int i = 0; i < 5; i++) { float q = -PI / 2 + (i - 2) * .32f; Pin(meet, fy - 30, Cos(q) * 330, Sin(q) * 420, 1100, 6, 2.4f); }
                jawTo = 0; if (r == 0) { yield return .22f; low = !low; }
            }
            mxTo = null; riseTo = 0; slumpTo = .5f; coreTo = 1; yield return 1; slumpTo = coreTo = a.punchTo = c.punchTo = 0; Stand_(); yield return .3f;   // locked together: hit them
        }

        /// The long seam. He goes to one end, lays an arm down across the room, and with the other drives a needle as tall as the wall from the far end toward it, closing the floor behind it with red-hot wire.
        /// There is nowhere left to be but on him: up the hand, up the arm, to the shoulder, where the head is.
        IEnumerator Seam()
        {
            int s = torn > 1 ? 1 : bead.cx < MidX ? 1 : -1; rs = s; float per = torn > 1 ? .33f : .37f, X = s > 0 ? L1 - 235 : L0 + 235; if (torn > 1) { yield return Hung(); gxTo = X - SX; yield return .45f; yield return Unhang(X); } else yield return Scuttle(X); noStagger = true; mxTo = X; var r = hand[s > 0 ? 0 : 1]; var q = hand[s > 0 ? 1 : 0]; r.home = q.home = false; hopping = false; q.harm = false; feedTo = 0; foreach (var pr in props) pr.up = false;
            float Xh = X - s * 500, W = FW + 30; riseTo = -30; Sfx("charge", 1.2f, .6f); WarnFloor(Xh - W / 2, W, .72f, 26); tele = .7f; yield return For(.56f, k => { r.x = Lerp(r.x, Xh, k * .3f); r.y = To(r.y, G - 330, 8, dt60); }); r.harm = true; float y0 = r.y; yield return For(.14f, k => { r.x = Lerp(r.x, Xh, k); r.y = Lerp(y0, G - FH / 2, k * k); }); r.x = Xh; r.harm = false; r.squash = .72f; Impact(Xh, W, true); rampE = new Vector2(X - s * 252, G - 236); ramp = true;
            bigOn = true; bigX = s > 0 ? L0 + 66 : L1 - 66; bigY = G - 170; float qx = q.x, qy = q.y; yield return For(.45f, k => { q.x = Lerp(qx, bigX, Ease(k)); q.y = Lerp(qy, bigY - 262, Ease(k)); }); Step_(true); Sfx("gateOpen", .8f, .7f);
            // the needle comes, one stitch after another
            var xs = new List<float>(); for (float x_ = bigX; s > 0 ? x_ < Xh - 92 : x_ > Xh + 92; x_ += s * 84) xs.Add(x_); float T0 = .9f; for (int i = 0; i < xs.Count; i++) WarnFloor(xs[i] - 38, 76, T0 + per * i, 24, i == 0 ? Pale : Ember); tele = T0; hotA = hotB = s > 0 ? L0 : L1; for (int i = 0; i < xs.Count; i++)
            {
                float x1 = bigX, y1 = bigY, dur = i == 0 ? T0 - .1f : per - .1f; yield return For(dur, k => { bigX = Lerp(x1, xs[i], Ease(k * 1.6f)); bigY = Lerp(y1, G - 170 - (i == 0 ? Sin(k * 60) * 2 : 0), Ease(k * 2)); }); float y2 = bigY; needleTip = true; yield return For(.1f, k => bigY = Lerp(y2, G + 8, k * k)); needleTip = false; Zone(xs[i] - 30, G - 160, 60, 160, .09f); Sfx("thrust", 1.1f, .8f); Sfx("tick", 1.2f, .7f); Shake(4, .12f); fx.Spark(xs[i], G - 4, 10, Hot, 460, -1.57f, 2.2f); Sew(xs[i]); hot = true; if (s > 0) hotB = xs[i] - 40; else hotA = xs[i] + 40; leverTo = i % 2 == 0 ? 1 : -1;
            }
            // ...and pulls the wire tight under everything that is left
            float e0 = s > 0 ? hotB : L0, e1 = s > 0 ? L1 : hotA; WarnFloor(e0, e1 - e0, .95f, 26, Ember); Sfx("charge", 1.2f, .8f); { float x1 = bigX, y1 = bigY; yield return For(.95f, k => { bigX = Lerp(x1, X - s * 330, Ease(k * 1.3f)); bigY = Lerp(y1, G - 330, Ease(k * 1.3f)); }); } Sfx("whip", 1.3f, .7f); for (float x_ = s > 0 ? L0 + 47 : L1 - 47; x_ > L0 && x_ < L1; x_ += s * 95) Sew(x_, 60); hotA = L0; hotB = L1; hot = true;
            for (int k = 0; k < 2; k++)
            {   // it feels about for whatever is walking on its sleeve
                yield return .35f; float bx = bead.cx; if (Road(bx) is not float sy || bead.cy > sy + 20) { yield return .55f; continue; } Warn(bx - 34, sy - 130, 68, 130, .7f, Pale); float x1 = bigX, y1 = bigY; yield return For(.6f, u => { bigX = Lerp(x1, bx, Ease(u * 1.4f)); bigY = Lerp(y1, sy - 150, Ease(u * 1.4f)); }); float y2 = bigY; yield return For(.1f, u => bigY = Lerp(y2, sy + 4, u * u)); Zone(bx - 30, sy - 128, 60, 124, .1f); Sfx("thrust", 1.2f); Shake(5, .2f); fx.Spark(bx, sy, 12, Hot, 420, -1.57f, 2.4f); yield return .16f; y2 = bigY; yield return For(.2f, u => bigY = Lerp(y2, sy - 170, u));
            }
            jawTo = .7f; Steam(1.6f); coreTo = 1; { float y1 = bigY; yield return For(1.5f, k => bigY = Lerp(y1, G - 380, k)); } Sfx("rustle"); Cool(); Sfx("splash", .7f, 1.4f); fx.Dust(MidX, G, 10, Palette.Bone, 200); Step_(false); ramp = false; bigOn = false; coreTo = jawTo = leverTo = 0; noStagger = false; count = 0; Stand_(); foreach (var pr in props) { Warn(pr.tx * 32, G - 96, 160, 96, 1, Pale); pr.up = true; } feedTo = torn > 1 ? 1 : 0; yield return .35f;
        }
        bool needleTip; void Sew(float X, float gap = 30) { foreach (var q in stitches) if (Abs(q.at - X) < gap) return; var r = Art.Put(g.actors, "boss/gearwright.stitch", 6, U.W(X, G + 2), 1.02f, 0, false); stitches.Add((r, X)); }

        // ================================================================= by one hand
        IEnumerator Hung()
        {
            if (hung) yield break; var h = hand[0]; h.home = false; mxTo = null; Sfx("leap", 1, .8f); gx = Clamp(mx - SX, L0 + 70, L1 - 330); float x0 = h.x, y0 = h.y; yield return For(.34f, k => { h.x = Lerp(x0, gx, Ease(k)); h.y = Lerp(y0, Top + FH / 2, Ease(k)); h.ang = PI * Ease(k); }); h.up = true; Sfx("slam", 1, 1.3f); Shake(4, .15f); fx.Spark(gx, Top + 8, 10, Hot, 300, 1.57f, 2); gxTo = gx; hl = G - 335 - rise - Top - 60; hlTo = 250; hr = 9; phi = 0; swinging = false; hung = true; yield return .3f;
        }
        IEnumerator Unhang(float X)
        {
            var h = hand[0]; hung = false; h.up = false; phi = 0; swinging = false; riseRate = 60; float r0 = rise, x0 = h.x, y0 = h.y, m0 = mx; yield return For(.2f, k => { rise = riseTo = Lerp(r0, 0, k * k); mx = Lerp(m0, X, k); h.x = Lerp(x0, X - 235, k); h.y = Lerp(y0, G - FH / 2, k * k); h.ang = PI * (1 - k); }); h.ang = 0; riseRate = 6; Impact(mx, 200, true, false); h.home = true; yield return .15f;
        }
        /// Down in a heap, open. The lost hand waits for him.
        IEnumerator Fall_(float open_) { calm = true; float X = mx; Warn(X - 110, G - 120, 220, 120, .5f); yield return .5f; slumpTo = 1; yield return Unhang(X); slump = .6f; Zone(X - 110, G - 120, 220, 120, .1f); foreach (var h in hand) h.rest = true; coreTo = 1; jawTo = .7f; tiltTo = 5; Steam(open_); Shake(10, .4f); yield return open_; foreach (var h in hand) h.rest = false; slumpTo = coreTo = jawTo = tiltTo = 0; calm = false; belt = -belt; Sfx("lever", 1, .6f); yield return .3f; }

        /// Pendulum: he swings by his one hand and drags what is left of himself along the floor. Jump: there, and back; he shifts his grip; and once more.
        IEnumerator Pendulum()
        {
            yield return Hung(); int d = bead.cx < mx ? 1 : -1; float Side(int q) => Min(1.05f, (float)Math.Asin(Clamp(((q > 0 ? L1 - gx - SX : gx + SX - L0) - 95) / 430, .1f, .98f))); for (int i = 0; i < 3; i++)
            {
                if (i != 1) { gxTo = Clamp(bead.cx - SX, L0 + 250, L1 - 480); hlTo = 300; if (i == 2) { hlTo = 330; Sfx("clink", 1.2f, .6f); yield return .42f; } float C = gxTo + SX, w0 = i == 0 ? .8f : .62f, f0 = phi; Warn(C - 300, G - 96, 600, 96, w0); tele = w0; Sfx("charge", 1, .7f + i * .1f); swinging = true; yield return For(w0, k => { phi = Lerp(f0, d * Side(d), Ease(k)); hlTo = Lerp(300, 452, k); }); }
                else { Warn(gx + SX - 300, G - 96, 600, 96, .38f); yield return .26f; }
                Sfx("whip", 1.3f, .5f); Sfx("rustle", 1.2f, .5f); yield return For(.92f, k => { float c = Cos(PI * k); phi = d * Side(c > 0 ? d : -d) * c; scrape = Abs(phi) < .7f; if (scrape && Rnd() < .8f) { fx.Spark(Tail.cx, G - 4, 3, Hot, 380, -1.57f, 2); fx.Dust(Tail.cx, G, 1, look_, 140); } if (Abs(phi) < .1f) Shake(5, .1f); }); scrape = false; d = -d;
            }
            float p0 = phi; yield return For(.4f, k => { phi = Lerp(p0, 0, Ease(k)); hlTo = Lerp(452, 330, k); }); swinging = false; yield return Fall_(1.5f);
        }

        /// Hammer: down on the floor, the needle going in his mouth, after Bead. Run, and jump what he spits. Then it jams.
        IEnumerator Hammer()
        {
            yield return Hung(); gxTo = Clamp(mx - SX + Sign(mx - bead.cx) * 160, L0 + 120, L1 - 360); yield return .35f; yield return Unhang(mx); noStagger = true; slumpTo = .15f; jawTo = 1; Sfx("bossRoar", 1.2f, .8f); Shake(7, .6f); tele = .85f; const float dur = 4.6f; var q = Warn(mx - 40, G - 262, 80, 262, .85f + dur * speedMul, Ember); yield return For(.85f, _ => q.box.x = mx - 40);
            needleScript = true; mxRate = 6; float t = 0, ham = 0, btn = .8f; const float per = .36f; int bd = 1; var h = hand[0]; h.home = false; float hop = 0, hx0 = h.x, hx1 = h.x; while (t < dur)
            {
                t += dt60; ham += dt60 * speedMul; float u = ham % per / per; needle = u < .45f ? 1 - Ease(u / .45f) * .85f : .15f + Ease((u - .45f) / .55f) * .85f; bool down = needle > .8f; if (down && !needleHarm) { Sfx("thrust", .9f); Sfx("tick", 1.4f, .7f); Shake(3, .1f); fx.Spark(HeadPos.x, G - 4, 7, Hot, 460, -1.57f, 2.4f); leverTo = 1; } if (!down) { leverTo = -1; mx = Clamp(mx + Clamp(bead.cx - mx, -1, 1) * (225 + t * 14) * speedMul * dt60, L0 + 110, L1 - 110); } needleHarm = down; q.box.x = mx - 40; tiltTo = Sin(ham * 17) * 3;
                if ((hop -= dt60) <= 0) { hop = .34f; hx0 = h.x; hx1 = Clamp(mx - 215, L0 + 62, L1 - 62); } { float k = 1 - hop / .34f; h.x = Lerp(hx0, hx1, Ease(k)); h.y = G - FH / 2 - 46 * Sin(k * PI); }
                if ((btn -= dt60) <= 0) { btn = 1.3f; bd = bead.cx < mx ? -1 : 1; g.Add(new RollButton(g, HeadPos.x + bd * 50, G - 17, bd * 250, 0) { floor = G, lo = L0, hi = L1, roll = 300, dir = bd, rolling = true }); Sfx("throw"); } yield return null;
            }
            needle = 1; needleHarm = false; leverTo = tiltTo = 0; calm = true; h.home = h.rest = true; Sfx("explode", 1.3f); Shake(10, .6f); Steam(2.4f); fx.Spark(HeadPos.x, G - 6, 26, Hot, 600, -1.57f, 2.6f); fx.Bits(HeadPos.x, G - 6, 12, Palette.Steel, 420, -1.57f, 2.2f); slumpTo = .8f; coreTo = 1; noStagger = false; yield return 2.2f;   // jammed: the big opening
            needleScript = calm = false; needleTo = slumpTo = coreTo = jawTo = 0; h.rest = false; belt = -belt; Sfx("lever", 1, .6f); yield return .3f;
        }

        // ================================================================= the puppet
        static void Span(SpriteRenderer r, Vector2 a, Vector2 b, float len, float thick) { var d = b - a; r.transform.position = U.W(a.x, a.y); r.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); r.transform.localScale = new Vector3(Mathf.Max(.02f, d.magnitude / len), thick, 1); }
        // a part switched on again forgets its sorting group, so tell Unity to look once more
        bool regroup; void On(string n, bool on) { var r = p[n]; if (r.enabled == on) return; r.enabled = on; regroup |= on; } void Alpha(string n, float a) { On(n, a > .01f); p[n].color = Color.white.A(a); }
        void Wire(LineRenderer l, Vector2 a, Vector2 b, float sag, float wob = 0) { for (int i = 0; i < 10; i++) { float t = i / 9f, s = 4 * t * (1 - t); wp[i] = U.W(Lerp(a.x, b.x, t) + Sin(anim * 3 + t * 5) * wob * t, Lerp(a.y, b.y, t) + sag * s); } l.SetPositions(wp); }
        void Around(Transform t, Vector2 pivot, float deg, Vector2 shift) { var q = Quaternion.Euler(0, 0, deg); t.localRotation = q; t.localPosition = (Vector3)shift + (Vector3)pivot - q * (Vector3)pivot; }
        protected override void Draw(float dt)
        {
            if (rig == null) return; { float ix = tr.localPosition.x * 32 - cx, iy = -tr.localPosition.y * 32 - (b.y + b.h); vo = new Vector2(ix, iy); tr.localPosition = U.W(cx + ix, G); hp += vo; } Set(); float br = Sin(anim * 1.7f), shake = tele > 0 && mode == "fight" ? Sin(anim * 75) * .012f : 0, nod = Max(0, slump); if (mode == "dormant") br *= .25f; bool spent = stunned || mode == "dying", asleep = mode == "dormant";
            // the body rides up and down on its spine through the brass collar of the stand, and leans into what it does
            float X0 = mx + vo.x; { var piv = hung ? new Vector2(-2.95f, 8.58f) : new Vector2(0, 4.2f); Around(torsoN, piv, tilt * 1.3f - faceS * nod * 3 + phi * Mathf.Rad2Deg * .55f, new Vector2(shake, -(Drop_ + vo.y) / 32 / S + br * .05f)); } if (mode == "dying" && frontG.sortingOrder != -24) frontG.sortingOrder = -24;
            foreach (var w in wall) { float jx = w.jit > 0 ? Sin(anim * 70 + w.x) * 3.4f * w.jit : 0, sc = PW / 200; w.r.transform.position = U.W(w.x + w.off + jx, G + w.y); w.r.transform.rotation = Quaternion.Euler(0, 0, w.ang + jx * .12f); w.r.sortingOrder = Abs(w.off) > 6 || w.down ? -23 : -24; } leak.transform.position = U.W(MidX, G - 200); leak.intensity = leakI; leak.pointLightOuterRadius = 7 + leakI * 8;
            foreach (var q in props) { q.r.enabled = q.k > .02f; q.r.transform.position = U.W(q.tx * 32 + 80, G - 98 * q.k); q.r.transform.localScale = new Vector3(.86f, Mathf.Max(.02f, q.k), 1); } foreach (var q in wreck) if (q && q.name.EndsWith("wheel")) q.transform.localRotation = Quaternion.Euler(0, 0, -wheel);
            foreach (var q in stitches) q.r.color = Color.white.A(.75f + .25f * Sin(anim * 11 + q.at)); bigTip.enabled = bigBar.enabled = bigOn; if (bigOn) { var q = hand[rs > 0 ? 1 : 0]; q.x = bigX; q.y = bigY - 262; bigTip.transform.position = U.W(bigX, bigY); bigBar.transform.position = U.W(bigX, bigY - 78); bigBar.transform.localScale = new Vector3(1.1f, (bigY - 78 - (q.y - 120)) / 100, 1); bigTip.transform.localScale = new Vector3(1.1f, 1, 1); bigTip.color = bigBar.color = hot || needleTip ? new Color(1, .84f, .68f) : Color.white; }
            float wa = -wheel * Mathf.Deg2Rad, tr_ = Mathf.Sin(wa) * 6; p["wheel"].transform.localRotation = Quaternion.Euler(0, 0, -wheel); p["treadle"].transform.localRotation = Quaternion.Euler(0, 0, tr_); if (pitman.enabled) { var hub = new Vector2(X0 + 59 * S, G - 160 * S); var pin = hub + new Vector2(Mathf.Cos(wa), -Mathf.Sin(wa)) * 48 * S; Span(pitman, pin, new Vector2(X0 + 40 * S, G - 14 * S - tr_ * .7f), 128 * S, .28f); } 
            bool open3 = torn > 1; On("ribR", !open3); foreach (var n in new[] { "gA", "gB", "gC", "stubs" }) On(n, torn > 1); On("shatter", torn > 0); On("wound", torn > 1); p["gA"].transform.localRotation = Quaternion.Euler(0, 0, spin); p["gB"].transform.localRotation = Quaternion.Euler(0, 0, -spin * 1.2f); p["gC"].transform.localRotation = Quaternion.Euler(0, 0, spin * 1.5f);
            // the ribs swing back from the breastbone and bare the bobbin
            foreach (var n in new[] { "ribL", "ribR" }) { var t = p[n].transform; t.localScale = new Vector3(Lerp(1, .34f, core), 1 + core * .05f, 1); t.localRotation = Quaternion.Euler(0, 0, (n == "ribL" ? -1 : 1) * core * 9); }
            p["bobbin"].transform.localRotation = Quaternion.Euler(0, 0, -spin); p["bobbin"].transform.localScale = Vector3.one * (.94f + .1f * core + flare * .3f); p["bobbin"].color = Color.Lerp(new Color(.62f, .5f, .6f), Color.white, asleep ? 0 : .35f + core); Alpha("heart.glow", asleep ? 0 : Mathf.Clamp01(.2f + (torn > 1 ? .2f : 0) + core * (.5f + .1f * Sin(anim * 12)) + flare * 1.5f)); eyeLamp.intensity = lit * (.8f + (tele > 0 ? .4f : 0)); coreLamp.intensity = core * 1.1f + flare * 2 + (torn > 1 ? .5f : 0);
            // neck and head
            for (int i = 0; i < 12; i++) { var q = NeckAt(i / 11f); cable.SetPosition(i, U.W(q.x, q.y)); } cable.enabled = !Shut; for (int i = 0; i < neck.Length; i++) { float t = (i + .35f) / neck.Length; Vector2 q = NeckAt(t), v = NeckAt(t + .03f) - q; var t_ = neck[i].transform; neck[i].enabled = !Shut; t_.localScale = Vector3.one * (1 - i * .045f) * S * Mathf.Clamp((Skull - Nape).magnitude / 130, 1, 1.6f); t_.position = U.W(q.x, q.y); t_.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-v.y, v.x) * Mathf.Rad2Deg - 90); }
            bool sewing = needleScript || needle > .15f || needleTo > .1f; var to = gaze ?? new Vector2(bead.cx, bead.cy); float down = Mathf.Atan2(to.y - hp.y, Mathf.Abs(to.x - hp.x) + 60) * Mathf.Rad2Deg, ha = sewing ? -4 : biteAt != null && headHit ? 46 : hung && swinging ? 24 : nod > .6f ? 34 : tele > 0 && mode == "fight" ? -16 : Mathf.Clamp(down - 26, -14, 30); if (spent) ha = 40 + Sin(anim * 5) * 3; headAng = Lerp(headAng, ha + jaw * -8, U.Damp(8, dt)); turnS = Mathf.MoveTowards(turnS, -faceS, dt * 9); float flat = Mathf.Abs(turnS) < .25f ? .25f * (turnS < 0 ? -1 : 1) : turnS;
            var sk = Skull; if (Shut) ha = headAng = 0; headN.position = U.W(sk.x, sk.y) + new Vector3(shake, br * .03f); headN.localRotation = Quaternion.Euler(0, 0, headAng * Mathf.Sign(flat)); headN.localScale = new Vector3(flat, 1, 1) * 1.14f * S;
            float flick = lit * (.9f + .1f * Sin(anim * 23)); On("lens3", torn > 1 && lit > .01f); if (torn > 1) p["lens3"].color = Color.white.A(flick); Alpha("lens", torn > 1 ? 0 : flick); Alpha("eye.glow", flick * (tele > 0 ? .95f : .5f)); p["eye.glow"].color = (torn > 1 ? new Color(1, .5f, .35f) : Color.white).A(p["eye.glow"].color.a); float sz = tele > 0 ? 1.12f : 1; p["eye.glow"].transform.localScale = Vector3.one * sz;
            brow = Lerp(brow, asleep ? 30 : spent ? 20 : nod > .6f ? 14 : tele > 0 ? 10 : 0, U.Damp(12, dt)); Around(p["brow"].transform, new Vector2(.16f, .81f), brow, Vector2.zero); Around(p["jaw"].transform, new Vector2(.2f, -.52f), jaw * 36 - 11 + (needleScript ? 14 + Sin(anim * 40) * 3 : 0), Vector2.zero); Around(p["lever"].transform, new Vector2(-.31f, 1.02f), -lever * 26 + Sin(anim * 3.2f) * 2, Vector2.zero); Around(p["loupe"].transform, new Vector2(.03f, .86f), tele > 0 ? 26 : Sin(anim * .8f) * 3, Vector2.zero); Around(p["pins"].transform, new Vector2(.4f, .3f), Sin(anim * 1.9f) * 1.6f + (tele > 0 ? -7 : 0), Vector2.zero);
            // the needle in its mouth
            float tip = NTip, top = NTop - 30, X = (hp.x - X0) / 32; bool harm = needleHarm || needle > .9f; On("ntip", needle > .02f); p["ntip"].transform.localPosition = new Vector3(X, (G - tip) / 32); p["ntip"].transform.localRotation = Quaternion.identity; float L = Max(0, tip - 78 - top); On("nbar", L > 1 && needle > .02f); p["nbar"].transform.localPosition = new Vector3(X, (G - tip + 78) / 32); p["nbar"].transform.localScale = new Vector3(1, L / 100, 1); p["ntip"].color = p["nbar"].color = harm ? new Color(1, .86f, .7f) : Color.white;
            if (regroup) { regroup = false; SortingGroup.UpdateAllSortingGroups(); }
            foreach (var f in hand) DrawFoot(f, dt); { int want = Shut ? -25 : mode == "dying" ? -24 : 2; if (frontG.sortingOrder != want) frontG.sortingOrder = want; }
            // wire: spool to the eye of the lever to the elbows, until it snaps
            bool strung = torn == 0 && !Shut && !headOut && mode != "intro"; foreach (var w in wires) w.enabled = strung; if (strung) { var eye = p["lever"].transform.TransformPoint(new Vector3(-.22f, 2.7f)); var le = Sim(eye); Wire(wires[0], new Vector2(X0 - 66 * S, G - 112 * S), le, 26 - Abs(lever) * 18); for (int i = 0; i < 2; i++) Wire(wires[i + 1], le, hand[i].elbow, 26 - lever * 14); }
            var sn = snare; taut.enabled = halo.enabled = sn != null; if (sn != null) { bool live = sn.live > 0; Wire(taut, new Vector2(sn.x1, sn.y1), new Vector2(sn.x2, sn.y2), (1 - sn.k) * 60 + (live ? Sin(age * 160) * 4 : 0)); taut.widthMultiplier = live ? .3f : .2f; taut.startColor = taut.endColor = live ? Color.white : Color.Lerp(Color.white, new Color(1, .72f, .5f), sn.k); halo.SetPositions(wp); halo.widthMultiplier = live ? 1.5f : .7f; halo.startColor = halo.endColor = (live ? new Color(1, .8f, .5f) : Hot).A(live ? 1 : sn.k * sn.k * .5f); }
            foreach (var s in slots) { float d = belt; s.teeth.enabled = feed > .03f; s.teeth.transform.position = U.W(s.x + (feedPh * 30 % 12.5f), G + 1); s.teeth.transform.localScale = new Vector3(-d * .96f, feed * 1.1f, 1); }
            if (mode == "dying") foreach (var r in p.Values) if (!r.enabled) r.sprite = null; hp -= vo; vo = default;
        }
        float brow; void Set() { headN.gameObject.SetActive(!(Shut && lit < .06f)); if (mode != "intro") shade = 1; bool vis = !(Shut || headOut) || mode == "intro" && !Met; foreach (var f in hand) if (f.armG.gameObject.activeSelf != vis) { f.armG.gameObject.SetActive(vis); f.handG.gameObject.SetActive(vis); regroup = true; } if (shaded != shade) { shaded = shade; rig.Tint(Color.Lerp(new Color(.1f, .05f, .08f), Color.white, shade)); } }
        void DrawFoot(Foot f, float dt)
        {
            float k = dt > 0 ? U.Damp(70, dt) : 1; f.at = Vector2.Lerp(f.at, new Vector2(f.x, f.y), k); f.shownAng = Lerp(f.shownAng, f.ang, k); var jit = mode == "dying" ? new Vector2(Rand(-3, 3), Rand(-3, 3)) : Vector2.zero; float a = f.shownAng, sq = f.squash; var d = new Vector2(-Sin(a), Cos(a)); var at = f.at + d * (1 - sq) * 40 + jit; at.y = Min(at.y, G + 2 - 80 * Abs(Sin(a)));   // on its side its toes still stand on the floor
            var J = Sim(torsoN.TransformPoint(new Vector3(f.side * 2.95f, 8.58f))) + jit; var wrist = at - d * 64 * sq; bool mineR = ramp && f == hand[rs > 0 ? 0 : 1]; Vector2 want;
            // the elbow stands up above shoulder and hand like a spider's knee, and lags a little
            if (mineR) want = rampE; else if (f.loose) want = wrist + new Vector2(Sin(anim * 5) * 14 - (f.x - f.at.x) * .5f, -92 + Sin(anim * 7) * 5); else if (f.up || at.y < J.y - 60) want = Vector2.Lerp(J, wrist, .52f) + new Vector2(f.side * 52, 0);
            else { float ey = f.rest && f.home ? Min(wrist.y - 96, J.y + 40) : Min(J.y - 34, wrist.y - 74) - Abs(wrist.x - J.x) * .04f; want = new Vector2(Lerp(J.x, wrist.x, .66f) + f.side * 26, ey); } if (Shut) want = new Vector2(f.x, f.y - 80); want.x = Clamp(want.x, L0 + 26, L1 - 26); f.elbow = Vector2.Lerp(f.elbow, want, dt > 0 ? U.Damp(18, dt) : 1); var E = f.elbow; var s = E - J; float L = Max(1, s.magnitude); var nrm = new Vector2(-s.y, s.x) / L * 8; var s2 = wrist - E; float L2 = Max(1, s2.magnitude);
            if (f.loose) { f.bar1.enabled = f.bar2.enabled = f.sleeve.enabled = false; } else { Span(f.bar2, J + nrm, E + nrm, 128, .28f); Span(f.bar1, J, E, 128, .54f); Span(f.sleeve, J, J + s * Min(.8f, 124 / L), 112, .96f); } Span(f.fore, E, wrist, 128, .48f); Span(f.sleeve2, E, E + s2 * Min(.6f, 92 / L2), 112, .82f); f.elb.transform.position = U.W(E.x, E.y); f.elb.transform.localScale = Vector3.one * .95f; f.elb.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(s.y, s.x) * Mathf.Rad2Deg);
            f.cap.transform.position = U.W(J.x, J.y); f.cap.transform.localScale = Vector3.one * 1.02f; f.cap.enabled = !f.loose; f.cap.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(s.y, s.x) * Mathf.Rad2Deg); bool mine = f.side == hatchSide; float hk = mine ? hatch : 0, kk = mine ? kick : 0; var c = Sim(torsoN.TransformPoint(new Vector3(f.side * 1.95f, 9.15f))); f.chute.transform.position = U.W(c.x, c.y + kk * 12); f.chute.transform.rotation = Quaternion.Euler(0, 0, -f.side * (30 - hk * 10) + tilt * .5f + (hk > .5f && tele > 0 ? Sin(anim * 60) * 1.5f : 0)); f.chute.enabled = hk > .06f; f.chute.transform.localScale = new Vector3(1 + kk * .22f, 1.1f - kk * .26f, 1) * Mathf.Max(.05f, hk) * S;
            var rot = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg); f.pic.transform.position = f.glow.transform.position = U.W(at.x, at.y); f.pic.transform.rotation = f.glow.transform.rotation = f.pin.transform.rotation = rot; f.pic.transform.localScale = new Vector3(1 + (1 - sq) * .4f, sq, 1) * HS; f.glow.transform.localScale = f.pin.transform.localScale = Vector3.one * HS; float q = 12 + f.punch * 16; f.pin.transform.position = U.W(at.x + d.x * (q + 22), at.y + d.y * (q + 22)); f.glow.enabled = !Shut && (f.glint > 0 || lit > .3f); f.glow.color = Color.white.A(f.glint > 0 ? .85f : .12f); f.dark.enabled = f.shadow > .02f; f.dark.transform.position = U.W(f.x, G - 2); f.dark.transform.localScale = new Vector3(1.6f + f.shadow * 1.8f, .4f, 1); f.dark.color = new Color(0, 0, .03f, .75f * f.shadow);
            var m = flashT > 0 ? Art.Flash : Art.Lit; foreach (var r in f.All) if (r.sharedMaterial != m) r.sharedMaterial = m;
        }

        /// A brass coat button, flung in an arc, that lands and rolls along the floor.
        class RollButton : Shot
        {
            public float floor, lo, hi, roll; public int dir = 1; public bool rolling; float turn = U.Rand(0, 360); readonly Transform face;
            public RollButton(Game g, float x, float y, float vx, float vy) : base(g, x, y, vx, vy, new Opt { art = "none", r = 17, life = 7, pierce = true, pogo = "yes", ignoreWalls = true, color = "#e0a848" }) { face = Art.Put(tr, "boss/gearwright.button", Art.Actor + 7, default, .92f).transform; }
            public override void Step(float dt)
            {
                if ((life -= dt) <= 0) { Die(true); return; } x += vx * dt; if (!rolling) { vy += 1300 * dt; y += vy * dt; turn -= dt * 460 * Sign(vx); if (y + h >= floor) { y = floor - h; rolling = true; vy = 0; vx = dir * roll; g.snd.Play("bonkWall", .4f); g.fx.Dust(cx, floor, 4, g.look.dust, 150); } }
                else { turn -= vx * dt / r * Mathf.Rad2Deg; if (U.Chance(9)) g.fx.Spark(cx - Sign(vx) * 10, floor - 2, 1, Palette.Candle, 160, -1.57f, 1.4f, .09f, .3f); }
                if (x < lo || x + w > hi) { x = Clamp(x, lo, hi - w); if (rolling) Die(true); else vx = -vx; }
            }
            public override void Render(float a, float dt) { base.Render(a, dt); if (face) face.localRotation = Quaternion.Euler(0, 0, turn); }
        }
    }
}
