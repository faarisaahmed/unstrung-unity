using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// The Treadle Colossus: a gaunt tinkerer grown into his sewing machine. He never leaves the spot; everything he does is sewing. His long
    /// hands stitch and clamp and pinch, his wire snaps taut, the bobbin in his ribs spins out pins, his floor feeds you to the needle.
    [BossId("gearwright")]
    public class Gearwright : Boss
    {
        class Foot
        {
            public int side; public float x, y, ang, squash = 1, shadow, glint, punch, punchTo; public bool home = true, rest = true, harm; public Vector2 elbow, at; public float shownAng;
            public SpriteRenderer pic, glow, pin, sleeve, sleeve2, bar1, bar2, fore, elb, cap, chute, dark; public IEnumerable<SpriteRenderer> All { get { yield return pic; yield return pin; yield return sleeve; yield return sleeve2; yield return bar1; yield return bar2; yield return fore; yield return elb; yield return cap; yield return chute; } }
        }
        class Snare { public float x1, y1, x2, y2, k, live; }
        const float FW = 108, FH = 94, Reach = 330; static readonly Color Hot = new Color(1, .66f, .34f), Pale = new Color(1, .81f, .58f), Ember = new Color(1, .5f, .3f);
        readonly float mx, G, L0, L1, baseSpeed; readonly Foot[] feet = new Foot[2]; Snare snare; int count, hatchSide = 1; float dt60 = 1 / 60f;
        // pose, and what it eases toward
        float slump = 1, slumpTo = 1, core, coreTo, flare, hatch, hatchTo, lit, look, vent, sink, lever, leverTo, needle, needleTo, feed, feedTo, feedPh, jaw, jawTo, tilt, tiltTo, wheel, spin, kick; bool needleHarm, needleScript, coreHit, awake; Vector2? gaze;
        int torn, faceS = -1; float headAng, turnS = 1; Vector2 hp;
        readonly Dictionary<string, SpriteRenderer> p = new Dictionary<string, SpriteRenderer>(); readonly Transform torsoN, headN, front; readonly SortingGroup frontG; readonly LineRenderer[] wires = new LineRenderer[3]; readonly LineRenderer taut, halo; readonly List<(SpriteRenderer slot, SpriteRenderer teeth, float x)> slots = new List<(SpriteRenderer, SpriteRenderer, float)>(); readonly UnityEngine.Rendering.Universal.Light2D eyeLamp, coreLamp; readonly Vector3[] wp = new Vector3[10];
        static readonly string[] Head = { "pins", "cushion", "lever", "maw", "jaw", "face", "wound", "lensoff", "lens", "lens3", "shatter", "eye.glow", "brow", "loupe" }, Body_ = { "coat", "spine", "gA", "gB", "gC", "heart.glow", "bobbin", "ribL", "ribR", "stubs", "hunch", "apron2", "apron" };
        readonly SpriteRenderer[] neck = new SpriteRenderer[8]; readonly LineRenderer cable; readonly SpriteRenderer pitman;

        public Gearwright(Game g, Marker m) : base(g, m, new BossCfg { id = "gearwright", music = "boss_mid", w = 240, h = 330, air = true, noPhysics = true, glints = 150, introTime = 2.8f, stagger = 70, staggerWindow = 2.6f, staggerTime = 1.9f, warn = new Color(1, .81f, .59f) })
        {
            if (dead) return; faceTurns = false; float X = m.tx * 32 + 16, probe = groundY - 144; float l = X, r = X; while (l > 32 && !room.Blocked(l - 4, probe, 4, 4)) l -= 4; while (r < room.PxW - 32 && !room.Blocked(r, probe, 4, 4)) r += 4; G = groundY; arena = new Box(l, 32, r - l, G - 32); L0 = l; L1 = r; mx = (l + r) / 2; baseSpeed = speedMul; b = new Box(mx - 120, G - 330, 240, 330); Jumped(); trigger = new Box(mx - 440, 0, 880, room.PxH);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; var f = feet[i] = new Foot { side = s, x = mx + s * Reach, y = G - FH / 2 }; f.elbow = new Vector2(f.x, f.y - 150); f.at = new Vector2(f.x, f.y); SpriteRenderer Q(string n, int o, bool lamp = true) { var q = Art.Put(g.actors, "boss/gearwright." + n, o, default, 1, 0, lamp); if (s > 0 && n is "cap" or "foot" or "chute") q.flipX = s > 0; return q; }
                f.bar2 = Q("bar", -7); f.bar1 = Q("bar", -6); f.fore = Q("bar", -5); f.chute = Q("chute", -9); f.sleeve = Q("sleeve", -5); f.sleeve2 = Q("sleeve", -4); f.cap = Q("cap", -3); f.elb = Q("elbow", -3); f.pic = Q("foot", 3); f.pin = Q("pinbar", 4); f.glow = Q("foot.glow", 5, false); f.dark = Art.Put(g.actors, "fx/soft", 1, default, 1, 0, false); f.dark.color = Color.clear;
            }
            var wm = Art.TexMat("boss/gearwright.wire"); wm.mainTexture.wrapMode = TextureWrapMode.Repeat; for (int i = 0; i < 3; i++) { wires[i] = Art.Thread(g.actors, .05f, -11); wires[i].sharedMaterial = wm; wires[i].positionCount = 10; } taut = Art.Thread(g.actors, .1f, 2); taut.sharedMaterial = wm; taut.positionCount = 10; taut.enabled = false; halo = Art.Thread(g.actors, .3f, 1); halo.sharedMaterial = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/gearwright.band") }; halo.textureMode = LineTextureMode.Stretch; halo.positionCount = 10; halo.enabled = false;
            int n = Mathf.Max(5, Mathf.RoundToInt((L1 - L0) / 230)); for (int i = 0; i < n; i++) { float sx = L0 + (i + .5f) * (L1 - L0) / n; slots.Add((Art.Put(g.actors, "boss/gearwright.slot", -12, U.W(sx, G)), Art.Put(g.actors, "boss/gearwright.teeth", -13, U.W(sx, G)), sx)); }
            hp = Rest(); if (rig == null) return; rig.root.GetComponent<SortingGroup>().sortingOrder = -25; torsoN = Kit.Node("torsoN", rig.root); // the head and its needle hang out over the walkway; the rest stands behind the floor
            front = Kit.Node("front", body); frontG = front.gameObject.AddComponent<SortingGroup>(); frontG.sortingOrder = 2; cable = Art.Thread(front, .34f, 0, Palette.Ink); cable.positionCount = 12; for (int i = 0; i < neck.Length; i++) neck[i] = Art.Put(front, "boss/gearwright.vert", 1 + i, default, 1 - i * .045f); headN = Kit.Node("headN", front); pitman = Art.Put(rig.root, "boss/gearwright.bar", 2); foreach (var a in Body_) { p[a] = rig.Sprite(a); p[a].transform.SetParent(torsoN, false); } foreach (var a in Head) { p[a] = rig.Sprite(a); p[a].transform.SetParent(headN, false); } foreach (var a in new[] { "wheel", "wshade", "spool", "treadle", "frame", "nbar", "ntip" }) { p[a] = rig.Sprite(a); if (a[0] == 'n') p[a].transform.SetParent(front, false); } SortingGroup.UpdateAllSortingGroups();
            eyeLamp = Art.Lamp(headN, new Color(1, .72f, .38f), 0, 9, new Vector2(-.65f, .27f)); coreLamp = Art.Lamp(torsoN, new Color(1, .5f, .22f), 0, 8, new Vector2(0, 6.94f));
        }
        public override void Gone()
        {
            foreach (var f in feet) if (f != null) { foreach (var r in f.All) if (r) Kit.Kill(r.gameObject); if (f.glow) Kit.Kill(f.glow.gameObject); if (f.dark) Kit.Kill(f.dark.gameObject); } foreach (var w in wires) if (w) Kit.Kill(w.gameObject); if (taut) Kit.Kill(taut.gameObject); if (halo) { Kit.Kill(halo.sharedMaterial); Kit.Kill(halo.gameObject); } foreach (var s in slots) { if (s.slot) Kit.Kill(s.slot.gameObject); if (s.teeth) Kit.Kill(s.teeth.gameObject); }
        }

        // ================================================================= where everything is
        static float Ease(float k) { k = Mathf.Clamp01(k); return k < .5f ? 2 * k * k : 1 - (2 - 2 * k) * (2 - 2 * k) / 2; } static float To(float v, float to, float rate, float dt) => v + (to - v) * Mathf.Min(1, rate * dt);
        float Drop => Ease(slump) * 112 + Min(0, slump) * 90 + sink; Vector2 HeadPos => hp; Vector2 Nape => new Vector2(mx + tilt * -5, G - 306 + Drop); Vector2 CoreAt(float sl) => new Vector2(mx, G - 222 + Ease(sl) * 112 + sink); Vector2 CorePos => new Vector2(mx, G - 222 + Drop); Vector2 Hatch(int s) => new Vector2(mx + s * 88, G - 362 + Drop);
        /// Where the head wants to be: out in front on its long neck, reared back before a blow, thrown forward with it, hung low when it is spent, or over the needle.
        Vector2 Rest()
        {
            var n = Nape; if (needleScript || needleTo > .1f || needle > .15f) return new Vector2(mx, n.y - 22); if (slump > .6f) return n + new Vector2(faceS * 128, 64 + Sin(anim * 1.3f) * 4); if (mode == "fight" && tele > 0) return n + new Vector2(faceS * 74, -64); if (jaw > .45f) return n + new Vector2(faceS * 158, 16); float far = gaze != null ? 146 : 126; return n + new Vector2(faceS * far, -14 + Sin(anim * 1.6f) * 4);
        }
        float NTop => HeadPos.y + 42; float NTip => Lerp(NTop + 40, G + 6, Ease(needle)); Box FootBox(Foot f, float inset) { bool r = Abs(Sin(f.ang)) > .7f; float W = (r ? FH : FW) - inset * 2, H = (r ? FW : FH * f.squash) - inset * 2; return new Box(f.x - W / 2, f.y - H / 2, W, H); } Box CoreBox => new Box(CorePos.x - 44, CorePos.y - 44, 88, 88);

        protected override bool Solid => false;   // only a moving foot, the needle and the wire hurt; he himself can be climbed about on
        protected override IEnumerable<Box> Shape()
        {
            if (mode != "fight") yield break; foreach (var f in feet) { yield return FootBox(f, 2); var d = new Vector2(-Sin(f.ang), Cos(f.ang)); var w0 = new Vector2(f.x, f.y) - d * 56; for (int i = 0; i < 6; i++) { var q = Vector2.Lerp(f.elbow, w0, i / 5f); yield return new Box(q.x - 10, q.y - 10, 20, 20); } }
            yield return new Box(hp.x - 34, hp.y - 38, 68, 80); var n = Nape; for (int i = 1; i < 4; i++) { var q = NeckAt(i / 4f); yield return new Box(q.x - 13, q.y - 13, 26, 26); } var c = CorePos; yield return new Box(c.x - 52, c.y - 46, 104, 92); yield return new Box(mx - 82, n.y - 6, 164, 30);
        }
        protected override void Think(float dt) { foreach (var f in feet) if (f.harm) hits.Add(FootBox(f, 10)); if (needleHarm) hits.Add(new Box(HeadPos.x - 13, NTop, 26, NTip - NTop)); }
        Vector2 Skull => hp + new Vector2(-faceS * 24, -4); Vector2 NeckAt(float t) { Vector2 a = Nape, d = Skull, b_ = a + new Vector2(-faceS * 26, -92), c = d + new Vector2(-faceS * 52, -46); float u = 1 - t; return a * (u * u * u) + b_ * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t); }
        public override bool OnBonk(float dmg, int dir)
        {
            if (!hittable) return false; var ab = bead.AttackBox(); coreHit = ab != null && core > .6f && CoreBox.Hits(ab.Value); if (ab != null && !coreHit) foreach (var f in feet) if (FootBox(f, 2).Hits(ab.Value)) { fx.Spark(bead.cx + bead.m.facing * 28, bead.cy, 6, Palette.Candle, 300); break; }
            bool ok = base.OnBonk(dmg, dir); coreHit = false; return ok;
        }
        public override void Hurt(float dmg, int dir, string src) { if (coreHit && src == "bonk") { dmg = Mathf.Round(dmg * 1.5f); fx.Spark(CorePos.x, CorePos.y, 14, Hot, 420); fx.Bits(CorePos.x, CorePos.y, 4, Hot, 300); flare = Max(flare, .15f); } base.Hurt(dmg, dir, src); }

        // ================================================================= waking, breaking, dying
        void Steam(float t) => vent = Max(vent, t);
        protected override void IntroUpdate(float dt, float t)
        {
            if (t > .35f) slumpTo = 0; if (t > .9f && !awake) { awake = true; Sfx("slam", 1.2f, .7f); Sfx("lever", 1.2f, .6f); Shake(8, .6f); Steam(1.4f); jawTo = 1; g.cam.Punch(1); fx.Ring(HeadPos.x, HeadPos.y, 30, 360, .8f, Hot); } if (t > .9f) lit = Min(1, lit + dt * 3); if (t > 1.2f) foreach (var f in feet) f.rest = false; if (t > 1.5f && t < 1.6f) { leverTo = 1; needleTo = .25f; } if (t > 1.9f) { leverTo = needleTo = jawTo = 0; }
        }
        protected override void OnInterrupt()
        {
            foreach (var f in feet) { f.home = true; f.harm = f.rest = false; f.shadow = f.punchTo = 0; } foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; snare = null; needleHarm = needleScript = noStagger = false; needleTo = feedTo = hatchTo = leverTo = jawTo = tiltTo = coreTo = slumpTo = tele = 0; gaze = null;
        }
        protected override void OnPhase(int n) { speedMul = baseSpeed * (1 + .08f * (n - 1)); Interrupt(n == 2 ? Unwire() : Tear()); if (n == 3) Chain("feeddogs"); }
        IEnumerator Unwire()
        {   // rears up; the lamp glass cracks and the wire on its spool snaps
            noStagger = true; hittable = false; slumpTo = -.3f; leverTo = -1; jawTo = 1; Sfx("bossRoar", 1.4f, .8f); Shake(10, .9f); g.SlowMo(.3f, .4f); g.cam.Punch(1); Steam(2); tele = .9f; yield return .55f;
            torn = 1; leverTo = 1; Sfx("glassHit", 1.4f); Sfx("whip", 1.2f); Sfx("phase"); var h = HeadPos; fx.Bits(h.x, h.y - 14, 24, Palette.Bone, 480, -1.57f, TAU, .26f, 1); fx.Spark(h.x + 30, h.y - 120, 18, Hot, 600); fx.Ring(h.x, h.y - 14, 20, 300, .6f, Hot); Shake(9); yield return .6f;
            slumpTo = leverTo = jawTo = 0; noStagger = false; hittable = true; yield return .3f;
        }
        IEnumerator Tear()
        {   // the chest plate tears off: gears and embers underneath
            noStagger = true; hittable = false; slumpTo = -.35f; coreTo = jawTo = 1; Sfx("bossRoar", 1.5f, .7f); Shake(12, 1.2f); g.cam.Punch(1); g.SlowMo(.3f, .5f); Steam(2.5f); tele = 1; yield return .6f;
            torn = 2; Sfx("explode", 1.5f); Sfx("phase"); var c = CorePos; if (rig != null) { fx.Scrap(p["ribR"], 2); foreach (var f in feet) fx.Spark(c.x + f.side * 90, c.y, 14, Hot, 700); } fx.Bits(c.x, c.y, 34, Palette.Ink.To(Palette.Steel, .35f), 620, -1.57f, TAU, .4f, 1.3f); fx.Ring(c.x, c.y, 30, 360, .7f, Hot); Shake(12, .8f); g.HitStop(.12f); yield return .6f;
            slumpTo = coreTo = jawTo = 0; noStagger = false; hittable = true; yield return .2f;
        }
        protected override IEnumerator Staggered()
        {   // it slumps, the lamp guttering, the heart swung open
            stunned = true; Sfx("bossHit", 1.4f); Sfx("slam", 1, .7f); g.SlowMo(.3f, .35f); Shake(8, .4f); Steam(cfg.staggerTime); slumpTo = 1.05f; coreTo = 1; jawTo = .8f; tiltTo = 5; foreach (var f in feet) { f.home = f.rest = true; } fx.Spark(HeadPos.x, HeadPos.y, 20, Hot, 420); yield return cfg.staggerTime; stunned = false; slumpTo = coreTo = jawTo = tiltTo = 0; foreach (var f in feet) f.rest = false; count = 0; Sfx("charge"); yield return .6f;
        }
        protected override void OnDeath() { OnInterrupt(); slumpTo = coreTo = jawTo = 1; tiltTo = -7; foreach (var f in feet) f.rest = true; Steam(3); g.cam.focus = new Vector2(mx, G - 170); g.cam.focusZoom = .92f; }
        protected override void OnFinish() { g.cam.focus = null; foreach (var f in feet) foreach (var r in f.All) if (r) fx.Scrap(r, f.side * .8f); g.hud.Banner("The last stitch is dropped", "The pedal goes round twice more on its own, then stops."); }

        // ================================================================= every step
        public override void Step(float dt) { dt60 = dt; base.Step(dt); if (!dead) Animate(dt); }
        void Animate(float dt)
        {
            bool fight = mode == "fight"; slump = To(slump, slumpTo, mode == "dying" ? 1.2f : 3.6f, dt); core = To(core, coreTo, 6, dt); hatch = To(hatch, hatchTo, 7, dt); lever = To(lever, leverTo, 14, dt); jaw = To(jaw, jawTo, 10, dt); tilt = To(tilt, tiltTo, 5, dt); feed = To(feed, feedTo, 2.5f, dt); feedPh += dt * feed * 3; flare = Max(0, flare - dt); vent = Max(0, vent - dt); kick = To(kick, 0, 9, dt); if (!needleScript) needle = To(needle, needleTo, 6, dt);
            wheel += dt * (mode == "dormant" ? 0 : mode == "dying" ? 12 : 34 + feed * 130 + (tele > 0 ? 60 : 0)); spin += dt * (60 + core * 340); { float dx = (gaze?.x ?? bead.cx) - mx; if (Abs(dx) > 34) faceS = dx < 0 ? -1 : 1; hp = Vector2.Lerp(hp, Rest(), Min(1, (slump > .6f ? 4 : tele > 0 ? 6 : 9) * dt)); } look = To(look, mode == "dormant" ? 0 : Clamp((bead.cx - mx) / 500, -1, 1), 2, dt); if (mode == "dying") { sink += dt * 70 * Min(1, dieT); lit = Max(0, lit - dt * .5f); if (Rnd() < .3f) fx.Spark(CorePos.x + Rand(-120, 120), CorePos.y + Rand(-160, 60), 3, Hot, 300); } else if (stunned) lit = Rnd() < .25f ? .25f : .6f; else if (fight) lit = To(lit, 1, 4, dt);
            foreach (var f in feet)
            {
                f.glint = Max(0, f.glint - dt); f.squash = To(f.squash, 1, 6, dt); f.punch = To(f.punch, f.punchTo, 26, dt); if (!f.home) continue; float hx = mx + f.side * Reach, hy = f.rest ? G - FH / 2 : G - 236 + Sin(anim * 1.8f + f.side) * 7; float oy = f.y; f.x = To(f.x, hx, 3.5f, dt); f.y = To(f.y, hy, f.rest ? 7 : 3.5f, dt); f.ang = To(f.ang, 0, 6, dt); f.shadow = To(f.shadow, 0, 6, dt);
            }
            var sn = snare; if (sn != null && sn.live > 0 && fight) { sn.live -= dt; float dx = sn.x2 - sn.x1, dy = sn.y2 - sn.y1; int n = Mathf.CeilToInt(Hypot(dx, dy) / 16); for (int i = 0; i <= n; i++) hits.Add(new Box(sn.x1 + dx * i / n - 8, sn.y1 + dy * i / n - 8, 16, 16)); }
            // the feed dogs carry Bead along the floor toward the needle
            if (fight && feed > .5f && bead.m.grounded && bead.m.b.y + 24 >= G - 3 && Abs(bead.cx - mx) > 24 && !bead.dead) room.MoveX(ref bead.m.b, Sign(mx - bead.cx) * 118 * feed * dt);
            if (vent > 0) foreach (var f in feet) if (Rnd() < .35f) { var q = Hatch(f.side); fx.Dust(q.x, q.y, 1, Palette.Bone, 190, -1.57f + f.side * .3f, .5f, .8f, .9f); }
            if (fight && phase > 1 && Rnd() < .08f) { int s = Pick(-1, 1); fx.Dust(mx + s * 60, G - 200 + Drop, 1, Palette.Bone, 90, -1.57f + s, .6f, .6f, .8f); } if (torn > 1 && fight && Rnd() < .25f) fx.Spark(CorePos.x + Rand(-80, 80), CorePos.y + Rand(-60, 40), 1, Hot, 200, -1.57f, 1.2f, .1f, .6f);
        }

        // ================================================================= choosing
        /// Every few moves it runs too hot and has to slump and vent.
        protected override IEnumerable<Attack> Attacks()
        {
            bool due = count >= (phase > 1 ? 4 : 3); Attack N(string n, Func<IEnumerator> fn, float w) => new Attack(n, () => { count++; return fn(); }, w); float d = DistX();
            yield return N("lockstitch", Lockstitch, due ? 0 : 3); yield return N("clamp", Clamp_, due ? 0 : 2.6f); yield return N("snare", SnareAttack, due ? 0 : 2.2f); yield return N("buttons", Buttons, due ? 0 : 2); yield return N("bobbin", Bobbin, due || phase < 2 ? 0 : 2.4f); yield return N("pinch", Pinch, due || phase < 2 ? 0 : d < 500 ? 2.4f : 1.4f); yield return N("feeddogs", FeedDogs, due || phase < 3 ? 0 : 1.6f); yield return new Attack("overheat", () => Overheat(phase > 1 ? 2 : 2.4f), due ? 1 : 0);
        }
        Shot Pin(float X, float Y, float VX, float VY, float grav, float r, float life, bool still = false) { var s = Fire(X, Y, VX, VY, new Opt { art = "needle", color = "#ffe9bd", r = r, gravity = grav, life = life, noScale = still }); s.tr.localScale = Vector3.one * (r < 8 ? 1.6f : 1.35f); return s; }
        IEnumerator Move(Foot f, float X, float Y, float dur) { float x0 = f.x, y0 = f.y, T = dur / speedMul; for (float t = 0; t < T;) { t += dt60; float k = Ease(t / T); f.x = Lerp(x0, X, k); f.y = Lerp(y0, Y, k); yield return null; } }
        IEnumerator Both(float xl, float yl, float xr, float yr, float dur, Action each = null) { var a = feet[0]; var c = feet[1]; Vector2 p0 = new Vector2(a.x, a.y), q0 = new Vector2(c.x, c.y); float T = dur / speedMul; for (float t = 0; t < T;) { t += dt60; float k = Ease(t / T); a.x = Lerp(p0.x, xl, k); a.y = Lerp(p0.y, yl, k); c.x = Lerp(q0.x, xr, k); c.y = Lerp(q0.y, yr, k); each?.Invoke(); yield return null; } }
        void Impact(float X, float W, bool big) { Zone(X - W / 2, G - 40, W, 40, .1f); Sfx("slam", big ? 1.3f : .8f, big ? .85f : 1.1f); Shake(big ? 11 : 6, big ? .4f : .2f); g.cam.Kick(0, big ? 5 : 2.5f); fx.Dust(X - W * .4f, G, big ? 8 : 4, look_, 240, -2.4f, 1, .7f); fx.Dust(X + W * .4f, G, big ? 8 : 4, look_, 240, -.7f, 1, .7f); fx.Spark(X, G - 4, big ? 18 : 9, Hot, 520, -1.57f, 2.4f); if (big) fx.Ring(X, G - 10, 10, 150, .35f, Palette.Bone); }
        Color look_ => g.look.dust;

        // ================================================================= 1. Lockstitch: a dashed seam across the floor. Stand in the gaps; the last knot is heavy
        IEnumerator Lockstitch()
        {
            int ph = phase, dir = bead.cx < mx ? -1 : 1; var f = feet[dir < 0 ? 1 : 0]; f.home = false; float lo = L0 + FW / 2 + 12, hi = L1 - FW / 2 - 12, sp = ph > 2 ? 200 : 215, W = FW + 12; var xs = new List<float>(); for (float X = dir > 0 ? lo : hi; X >= lo - 1 && X <= hi + 1; X += dir * sp) xs.Add(X);
            var pats = new[] { new[] { .34f }, new[] { .26f, .26f, .52f }, new[] { .3f, .46f } }; var pat = pats[UnityEngine.Random.Range(0, ph > 1 ? 3 : 2)]; var beats = new List<float>(); for (int i = 0; i < xs.Count; i++) beats.Add(pat[i % pat.Length]); beats[beats.Count - 1] = .9f;
            Sfx("charge"); tele = .9f; tiltTo = -dir * 3; yield return Move(f, xs[0], G - 190, .45f); leverTo = -1; float T = .5f; for (int i = 0; i < xs.Count; i++) { T += beats[i]; WarnFloor(xs[i] - W / 2, W, T, 24); } yield return .5f; yield return Stitch(f, xs, beats, W, true); leverTo = 0;
            if (ph > 1)
            {   // backstitch: back along the seam, into the gaps it left
                var back = new List<float>(); var bb = new List<float>(); for (int i = xs.Count - 2; i >= 0; i--) { back.Add((xs[i] + xs[i + 1]) / 2); bb.Add(ph > 2 ? .27f : .31f); } yield return .15f; Sfx("charge", 1, 1.2f); leverTo = -1; tele = .5f; float T2 = .55f; for (int i = 0; i < back.Count; i++) { T2 += bb[i]; WarnFloor(back[i] - W / 2, W, T2, 24, Ember); } yield return .55f; yield return Stitch(f, back, bb, W, false); leverTo = 0;
            }
            f.glint = .2f; gaze = null; tiltTo = 0; yield return ph > 1 ? .55f : .8f;   // the knot holds: the foot is caught in its own seam
            f.home = true; if (ph > 1 && Rnd() < .4f) Chain("clamp"); else yield return .3f;
        }
        IEnumerator Stitch(Foot f, List<float> xs, List<float> beats, float W, bool heavyLast)
        {
            for (int i = 0; i < xs.Count; i++)
            {
                float bt = beats[i] / speedMul; bool last = heavyLast && i == xs.Count - 1; float up = last ? G - 280 : G - 175, drop = last ? .16f : Min(.12f, bt * .4f), x0 = f.x, y0 = f.y;
                for (float t = 0; t < bt - drop;) { t += dt60; float k = Min(1, t / (bt - drop)); f.x = Lerp(x0, xs[i], Ease(k * 1.4f)); f.y = Lerp(y0, up, Ease(k * 2)); f.punchTo = -1; gaze = new Vector2(f.x, f.y); tiltTo = Clamp((mx - f.x) / 200, -4, 4); if (last && k > .5f) { f.glint = .12f; tele = .1f; jawTo = .8f; f.x += Sin(t * 90) * 1.2f; } yield return null; }
                f.harm = true; f.punchTo = 1; float y1 = f.y; for (float t = 0; t < drop;) { t += dt60; float k = Min(1, t / drop); f.y = Lerp(y1, G - FH / 2, k * k); yield return null; } f.x = xs[i]; f.y = G - FH / 2; f.harm = false; f.squash = .8f; leverTo = leverTo > 0 ? -1 : 1; Sfx("tick", 1.4f, .8f); Impact(f.x, last ? W + 40 : W, last); if (last) { jawTo = 0; foreach (int s in new[] { -1, 1 }) Pin(f.x + s * 40, G - 30, s * 230, -520, 1500, 6, 1.2f); }
            }
        }

        // ================================================================= 2. Clamp: a foot hunts Bead by its shadow, then spits pins to either side
        IEnumerator Clamp_()
        {
            int n = phase; var f = feet[bead.cx < mx ? 0 : 1]; for (int i = 0; i < n; i++) { yield return ClampOnce(f, i == n - 1); f = feet[f.side < 0 ? 1 : 0]; } gaze = null; if (phase > 1 && Rnd() < .35f) Chain("snare");
        }
        IEnumerator ClampOnce(Foot f, bool last)
        {
            int ph = phase; f.home = false; Sfx("charge"); float T = (ph > 2 ? .62f : .78f) / speedMul, hy = G - 400, W = FW + 16; tele = T; f.punchTo = -1; var q = WarnFloor(f.x - W / 2, W, T * speedMul + .3f, 22);
            for (float t = 0; t < T;) { t += dt60; f.x = To(f.x, Clamp(bead.cx, L0 + FW / 2, L1 - FW / 2), 5, dt60); f.y = To(f.y, hy, 6, dt60); f.shadow = Min(1, t / T); q.box.x = f.x - W / 2; gaze = new Vector2(f.x, G - 80); tiltTo = Clamp((mx - f.x) / 160, -5, 5); yield return null; }
            f.glint = .3f; tele = .3f; Sfx("warn"); jawTo = .7f; yield return .24f; f.harm = true; f.punchTo = 0; for (float v = 400; f.y + FH / 2 < G;) { v += 6000 * dt60; f.y = Min(G - FH / 2, f.y + v * dt60); yield return null; } f.harm = false; f.shadow = 0; f.squash = .76f; jawTo = 0; Impact(f.x, W, true); g.HitStop(.04f);
            // the needle in the foot punches: pins lobbed to marked spots, near then far
            int punches = last ? (ph > 1 ? 3 : 2) : 1; var ds = new[] { 150f, 270f, 210f }; const float T2 = .55f, GR = 1500; for (int k = 0; k < punches; k++)
            {
                var tgt = new[] { Clamp(f.x - ds[k], L0 + 20, L1 - 20), Clamp(f.x + ds[k], L0 + 20, L1 - 20) }; foreach (var X in tgt) Warn(X - 24, G - 18, 48, 18, (.13f + T2) * speedMul, Hot); f.glint = .15f; Sfx("thrust"); f.punchTo = -1.4f; for (int j = 0; j < 8; j++) { if (j == 4) f.punchTo = 1.2f; f.y = G - FH / 2 + (j % 2 > 0 ? 2 : -2); yield return null; } f.y = G - FH / 2; f.squash = .9f; fx.Spark(f.x, G - 60, 8, Hot, 420, -1.57f, 2);
                foreach (var X in tgt) { var v = ArcVel(f.x, G - 60, X, G - 8, T2, GR); Pin(f.x, G - 60, v.x, v.y, GR, 7, 1.4f, true); } yield return .3f;
            }
            f.punchTo = 0; tiltTo = 0; yield return last ? .85f : .25f; f.home = true;
        }

        // ================================================================= 3. Snare: the wire pinned to both walls. Low: jump. High: stay down. Slanted: where it's low, jump
        IEnumerator SnareAttack()
        {
            int ph = phase; var a = feet[0]; var c = feet[1]; a.home = c.home = false; float xl = L0 + 50, xr = L1 - 50, LO = G - 30, HI = G - 86, TOP = G - 150, FLOOR = G - 12, so = FH * .42f; var low = new Vector2(LO, LO); var high = new Vector2(HI, HI); Vector2 Slant() => Pick(new Vector2(FLOOR, TOP), new Vector2(TOP, FLOOR)); Vector2 Flat() => Pick(low, high);
            var seq = ph == 1 ? Pick(new[] { low, high }, new[] { high, low }, new[] { low, low }) : ph == 2 ? new[] { Flat(), Slant(), Flat() } : new[] { Flat(), Slant(), Flat(), Slant() };
            for (int i = 0; i < seq.Length; i++)
            {
                float yl = seq[i].x, yr = seq[i].y; var sn = snare = new Snare { x1 = a.x, y1 = a.y + so, x2 = c.x, y2 = c.y + so, k = i == 0 ? 0 : .3f }; leverTo = -.4f; yield return Both(xl, yl - so, xr, yr - so, i == 0 ? .6f : .32f, () => { sn.x1 = a.x; sn.y1 = a.y + so; sn.x2 = c.x; sn.y2 = c.y + so; }); sn.x1 = xl; sn.y1 = yl; sn.x2 = xr; sn.y2 = yr;
                float tw = ph > 2 ? .62f : .78f; WarnLine(xl, yl, xr, yr, 22, tw, Ember); leverTo = -1; Sfx("charge"); tele = tw; slumpTo = -.12f; jawTo = .3f; for (float t = 0; t < tw / speedMul; t += dt60) { sn.k = t / (tw / speedMul); a.glint = c.glint = .06f; yield return null; }
                leverTo = 1; slumpTo = .1f; jawTo = 1; sn.k = 1; sn.live = .2f; Sfx("whip", 1.3f); Sfx("slash"); Shake(5, .2f); for (int j = 0; j < 9; j++) fx.Spark(Lerp(xl, xr, j / 8f), Lerp(yl, yr, j / 8f), 3, Hot, 300); yield return .3f; sn.k = .3f; leverTo = 0; jawTo = 0; yield return .12f;
            }
            snare = null; slumpTo = .25f; a.home = c.home = a.rest = c.rest = true; yield return .75f; slumpTo = 0; a.rest = c.rest = false; if (ph > 2 && Rnd() < .45f) Chain("pinch"); else yield return .3f;
        }

        // ================================================================= 4. Buttons: a row lands together, then rolls at Bead in step. Jump each, or bounce along the tops
        IEnumerator Buttons()
        {
            int ph = phase, from0 = bead.cx < mx ? 1 : -1; hatchSide = from0; hatchTo = 1; tele = .55f; tiltTo = from0 * 5; gaze = Hatch(from0); Sfx("charge"); yield return .55f;
            for (int q = 0; q < (ph > 1 ? 2 : 1); q++)
            {
                int from = q == 0 ? from0 : -from0; if (q > 0) { hatchTo = 0; yield return .25f; hatchSide = from; hatchTo = 1; tiltTo = from * 5; tele = .35f; yield return .35f; }
                int n = ph > 2 ? 5 : 4; float gap = q == 0 ? (ph > 1 ? 150 : 175) : 230, wall = from > 0 ? L1 - 50 : L0 + 50; var xs = new List<float>(); for (int j = 0; j < n; j++) { float X = wall - from * j * gap; if (Abs(X - bead.cx) > 130 && X > L0 + 30 && X < L1 - 30) xs.Add(X); }
                const float T = .9f, GR = 1300, r = 17; var h = Hatch(from); foreach (var X in xs) { WarnFloor(X - r - 4, r * 2 + 8, T * speedMul, 18); g.Add(new RollButton(g, h.x, h.y, (X - h.x) / T, (G - r - h.y) / T - .5f * GR * T) { floor = G, lo = L0, hi = L1, roll = 240 + 25 * ph, dir = -from }); }
                kick = 1; jawTo = .6f; tiltTo = -from * 3; Sfx("throw", 1.3f, .8f); Sfx("spit"); Shake(5); fx.Dust(h.x, h.y, 10, Palette.Bone, 260, -1.57f, 1.2f, .8f, .8f); fx.Spark(h.x, h.y, 12, Hot, 460, -1.57f, 1.2f); yield return .5f; jawTo = 0;
            }
            hatchTo = 0; tiltTo = 0; gaze = null; yield return 1.1f;
        }

        // ================================================================= 5. Bobbin (phase 2): the heart opens and spins out pins in turning arms. Walk with the gap
        IEnumerator Bobbin()
        {
            int ph = phase; slumpTo = .35f; coreTo = 1; Sfx("charge", 1.3f, .7f); tele = .8f; WarnCircle(mx, CoreAt(.35f).y, 70, .8f, Hot); foreach (var f in feet) f.rest = true; yield return .8f; int arms = ph > 2 ? 4 : 3, n = Mathf.RoundToInt(2.6f / .11f); var c = CorePos; float a0 = Atan2(bead.cy - c.y, bead.cx - c.x) + PI / arms, turn = Pick(-1, 1) * 1.15f; jawTo = .4f;
            for (int i = 0; i < n; i++)
            {
                if (ph > 2 && i == n / 2) { flare = .45f; Sfx("warn"); tele = .5f; WarnCircle(c.x, c.y, 70, .5f, Ember); yield return .5f; turn = -turn; } c = CorePos; for (int k = 0; k < arms; k++) { float a = a0 + k * TAU / arms; if (Sin(a) > -.3f) Pin(c.x + Cos(a) * 40, c.y + Sin(a) * 40, Cos(a) * 280, Sin(a) * 280, 0, 9, 3.2f); } if (i % 3 == 0) Sfx("laser", .6f, 1.2f); flare = .08f; a0 += turn * .11f; yield return .11f;
            }
            jawTo = 0; yield return .35f; yield return Overheat(1.6f);
        }
        IEnumerator Overheat(float dur)
        {   // slumps forward, venting: head low, and from phase 2 the heart hangs open
            count = 0; slumpTo = 1; coreTo = phase > 1 ? 1 : 0; jawTo = .55f; Steam(dur); Sfx("burst"); foreach (var f in feet) f.home = f.rest = true; yield return dur; slumpTo = coreTo = jawTo = 0; foreach (var f in feet) f.rest = false; Sfx("charge"); yield return .7f;
        }

        // ================================================================= 6. Pinch (phase 2): both feet scissor in from the walls at Bead's height
        IEnumerator Pinch()
        {
            int ph = phase; var a = feet[0]; var c = feet[1]; a.home = c.home = false; bool low = bead.m.grounded; int reps = ph > 2 ? 2 : 1;
            for (int r = 0; r < reps; r++)
            {
                float fy = low ? G - 50 : G - 152; Sfx("lever"); yield return Both(L0 + FH / 2 + 4, fy, L1 - FH / 2 - 4, fy, r == 0 ? .6f : .4f, () => { a.ang = To(a.ang, -PI / 2, 9, dt60); c.ang = To(c.ang, PI / 2, 9, dt60); }); a.ang = -PI / 2; c.ang = PI / 2; Sfx("charge"); float tw = .55f; Warn(L0, fy - 48, L1 - L0, 96, tw); tele = tw; jawTo = .4f; slumpTo = -.15f; a.punchTo = c.punchTo = -1;
                for (float t = 0; t < tw / speedMul;) { t += dt60; a.glint = c.glint = .1f; a.y = fy + Sin(t * 80) * 1.4f; c.y = fy - Sin(t * 80) * 1.4f; yield return null; }
                float meet = Clamp(bead.cx, L0 + 150, L1 - 150), sp = 1050 * speedMul; Sfx("slash", 1.3f); a.harm = c.harm = true; a.punchTo = c.punchTo = 1; jawTo = 1; slumpTo = .1f; while (a.x < meet - FH / 2 || c.x > meet + FH / 2) { a.x = Min(meet - FH / 2, a.x + sp * dt60); c.x = Max(meet + FH / 2, c.x - sp * dt60); if (Rnd() < .6f) { fx.Dust(a.x - 40, fy, 1, look_, 60); fx.Dust(c.x + 40, fy, 1, look_, 60); } yield return null; }
                a.harm = c.harm = false; Sfx("slam", 1.4f); Shake(12, .4f); g.HitStop(.06f); fx.Ring(meet, fy, 10, 170, .4f, Palette.Bone); fx.Spark(meet, fy, 26, Hot, 620); Zone(meet - 30, fy - 50, 60, 100, .1f); a.squash = c.squash = .8f; for (int i = 0; i < 5; i++) { float q = -PI / 2 + (i - 2) * .32f; Pin(meet, fy - 30, Cos(q) * 330, Sin(q) * 420, 1100, 6, 2.4f); }
                jawTo = 0; if (r < reps - 1) { yield return .3f; low = !low; }
            }
            slumpTo = .3f; yield return .85f; slumpTo = a.punchTo = c.punchTo = 0; a.home = c.home = true; yield return .35f;   // locked together: hit them
        }

        // ================================================================= 7. Feed dogs (phase 3): the floor itself drags Bead to a hammering needle. Run out, jump the buttons. It jams
        IEnumerator FeedDogs()
        {
            noStagger = true; slumpTo = .2f; jawTo = 1; Sfx("bossRoar", 1.3f, .75f); Shake(8, .8f); Steam(1.2f); feedTo = 1; tele = .9f; foreach (var f in feet) f.home = f.rest = true; const float dur = 5.2f; Warn(mx - 40, G - 262, 80, 262, .9f + dur * speedMul, Ember); yield return .9f;
            needleScript = true; float t = 0, ham = 0, btn = .6f; int bd = Pick(-1, 1); const float per = .36f;
            while (t < dur)
            {
                t += dt60; ham += dt60 * speedMul; float u = ham % per / per; needle = u < .45f ? 1 - Ease(u / .45f) * .85f : .15f + Ease((u - .45f) / .55f) * .85f; bool down = needle > .8f; if (down && !needleHarm) { Sfx("thrust", .9f); Sfx("tick", 1.4f, .7f); Shake(3, .1f); fx.Spark(HeadPos.x, G - 4, 7, Hot, 460, -1.57f, 2.4f); leverTo = 1; } if (!down) leverTo = -1; needleHarm = down;
                if ((btn -= dt60) <= 0) { btn = 1.15f; g.Add(new RollButton(g, HeadPos.x + bd * 50, G - 17, bd * 250, 0) { floor = G, lo = L0, hi = L1, roll = 260, dir = bd, rolling = true }); Sfx("throw"); bd = -bd; } yield return null;
            }
            needle = 1; needleHarm = false; feedTo = leverTo = 0; Sfx("explode", 1.3f); Shake(10, .6f); Steam(2.6f); fx.Spark(HeadPos.x, G - 6, 26, Hot, 600, -1.57f, 2.6f); fx.Bits(HeadPos.x, G - 6, 12, Palette.Steel, 420, -1.57f, 2.2f); slumpTo = .8f; coreTo = 1; noStagger = false; count = 0; yield return 2.6f;   // jammed: the big opening
            needleScript = false; needleTo = slumpTo = coreTo = jawTo = 0; foreach (var f in feet) f.rest = false; Sfx("charge"); yield return .7f;
        }

        // ================================================================= the puppet
        static void Span(SpriteRenderer r, Vector2 a, Vector2 b, float len, float thick) { var d = b - a; r.transform.position = U.W(a.x, a.y); r.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); r.transform.localScale = new Vector3(Mathf.Max(.02f, d.magnitude / len), thick, 1); }
        // a part switched on again forgets its sorting group, so tell Unity to look once more
        bool regroup; void On(string n, bool on) { var r = p[n]; if (r.enabled == on) return; r.enabled = on; regroup |= on; } void Alpha(string n, float a) { On(n, a > .01f); p[n].color = Color.white.A(a); }
        void Wire(LineRenderer l, Vector2 a, Vector2 b, float sag, float wob = 0) { for (int i = 0; i < 10; i++) { float t = i / 9f, s = 4 * t * (1 - t); wp[i] = U.W(Lerp(a.x, b.x, t) + Sin(anim * 3 + t * 5) * wob * t, Lerp(a.y, b.y, t) + sag * s); } l.SetPositions(wp); }
        void Around(Transform t, Vector2 pivot, float deg, Vector2 shift) { var q = Quaternion.Euler(0, 0, deg); t.localRotation = q; t.localPosition = (Vector3)shift + (Vector3)pivot - q * (Vector3)pivot; }
        protected override void Draw(float dt)
        {
            if (rig == null) return; float br = Sin(anim * 1.7f), shake = tele > 0 && mode == "fight" ? Sin(anim * 75) * .012f : 0, nod = Max(0, slump); if (mode == "dormant") br *= .25f; bool spent = stunned || mode == "dying", asleep = mode == "dormant";
            // the body rides up and down on its spine through the brass collar of the stand, and leans into what it does
            Around(torsoN, new Vector2(0, 4.2f), tilt * 1.3f - faceS * nod * 3, new Vector2(shake, -Drop / 32 + br * .05f)); if (mode == "dying" && frontG.sortingOrder != -24) frontG.sortingOrder = -24;
            float wa = -wheel * Mathf.Deg2Rad, tr_ = Mathf.Sin(wa) * 6; p["wheel"].transform.localRotation = Quaternion.Euler(0, 0, -wheel); p["treadle"].transform.localRotation = Quaternion.Euler(0, 0, tr_); var hub = new Vector2(mx + 59, G - 160); var pin = hub + new Vector2(Mathf.Cos(wa), -Mathf.Sin(wa)) * 48; Span(pitman, pin, new Vector2(mx + 40, G - 14 - tr_ * .7f), 128, .28f); 
            On("ribR", torn < 2); foreach (var n in new[] { "gA", "gB", "gC", "stubs" }) On(n, torn > 1); On("shatter", torn > 0); On("wound", torn > 1); p["gA"].transform.localRotation = Quaternion.Euler(0, 0, spin); p["gB"].transform.localRotation = Quaternion.Euler(0, 0, -spin * 1.2f); p["gC"].transform.localRotation = Quaternion.Euler(0, 0, spin * 1.5f);
            // the ribs swing back from the breastbone and bare the bobbin
            foreach (var n in new[] { "ribL", "ribR" }) { var t = p[n].transform; t.localScale = new Vector3(Lerp(1, .34f, core), 1 + core * .05f, 1); t.localRotation = Quaternion.Euler(0, 0, (n == "ribL" ? -1 : 1) * core * 9); }
            p["bobbin"].transform.localRotation = Quaternion.Euler(0, 0, -spin); p["bobbin"].transform.localScale = Vector3.one * (.94f + .1f * core + flare * .3f); p["bobbin"].color = Color.Lerp(new Color(.62f, .5f, .6f), Color.white, asleep ? 0 : .35f + core); Alpha("heart.glow", asleep ? 0 : Mathf.Clamp01(.2f + (torn > 1 ? .2f : 0) + core * (.5f + .1f * Sin(anim * 12)) + flare * 1.5f)); eyeLamp.intensity = lit * (.8f + (tele > 0 ? .4f : 0)); coreLamp.intensity = core * 1.1f + flare * 2 + (torn > 1 ? .5f : 0);
            // neck and head
            for (int i = 0; i < 12; i++) { var q = NeckAt(i / 11f); cable.SetPosition(i, U.W(q.x, q.y)); } for (int i = 0; i < neck.Length; i++) { float t = (i + .35f) / neck.Length; Vector2 q = NeckAt(t), v = NeckAt(t + .03f) - q; var t_ = neck[i].transform; t_.position = U.W(q.x, q.y); t_.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-v.y, v.x) * Mathf.Rad2Deg - 90); }
            bool sewing = needleScript || needle > .15f || needleTo > .1f; var to = gaze ?? new Vector2(bead.cx, bead.cy); float down = Mathf.Atan2(to.y - hp.y, Mathf.Abs(to.x - hp.x) + 60) * Mathf.Rad2Deg, ha = sewing ? -4 : nod > .6f ? 34 : tele > 0 && mode == "fight" ? -16 : Mathf.Clamp(down - 26, -14, 30); if (spent) ha = 40 + Sin(anim * 5) * 3; headAng = Lerp(headAng, ha + jaw * -8, U.Damp(8, dt)); turnS = Mathf.MoveTowards(turnS, -faceS, dt * 9); float flat = Mathf.Abs(turnS) < .25f ? .25f * (turnS < 0 ? -1 : 1) : turnS;
            var sk = Skull; headN.position = U.W(sk.x, sk.y) + new Vector3(shake, br * .03f); headN.localRotation = Quaternion.Euler(0, 0, headAng * Mathf.Sign(flat)); headN.localScale = new Vector3(flat, 1, 1) * 1.14f;
            float flick = lit * (.9f + .1f * Sin(anim * 23)); On("lens3", torn > 1 && lit > .01f); if (torn > 1) p["lens3"].color = Color.white.A(flick); Alpha("lens", torn > 1 ? 0 : flick); Alpha("eye.glow", flick * (tele > 0 ? .95f : .5f)); p["eye.glow"].color = (torn > 1 ? new Color(1, .5f, .35f) : Color.white).A(p["eye.glow"].color.a); float sz = tele > 0 ? 1.12f : 1; p["eye.glow"].transform.localScale = Vector3.one * sz;
            brow = Lerp(brow, asleep ? 30 : spent ? 20 : nod > .6f ? 14 : tele > 0 ? 10 : 0, U.Damp(12, dt)); Around(p["brow"].transform, new Vector2(.16f, .81f), brow, Vector2.zero); Around(p["jaw"].transform, new Vector2(.2f, -.52f), jaw * 36 - 11 + (needleScript ? 14 + Sin(anim * 40) * 3 : 0), Vector2.zero); Around(p["lever"].transform, new Vector2(-.31f, 1.02f), -lever * 26 + Sin(anim * 3.2f) * 2, Vector2.zero); Around(p["loupe"].transform, new Vector2(.03f, .86f), tele > 0 ? 26 : Sin(anim * .8f) * 3, Vector2.zero); Around(p["pins"].transform, new Vector2(.4f, .3f), Sin(anim * 1.9f) * 1.6f + (tele > 0 ? -7 : 0), Vector2.zero);
            // the needle in its mouth
            float tip = NTip, top = NTop - 30, X = (hp.x - mx) / 32; bool harm = needleHarm || needle > .9f; On("ntip", needle > .02f); p["ntip"].transform.localPosition = new Vector3(X, (G - tip) / 32); p["ntip"].transform.localRotation = Quaternion.identity; float L = Max(0, tip - 78 - top); On("nbar", L > 1 && needle > .02f); p["nbar"].transform.localPosition = new Vector3(X, (G - tip + 78) / 32); p["nbar"].transform.localScale = new Vector3(1, L / 100, 1); p["ntip"].color = p["nbar"].color = harm ? new Color(1, .86f, .7f) : Color.white;
            if (regroup) { regroup = false; SortingGroup.UpdateAllSortingGroups(); }
            foreach (var f in feet) DrawFoot(f, dt);
            // wire: spool to the eye of the lever to the elbows, until it snaps
            var eye = p["lever"].transform.TransformPoint(new Vector3(-.22f, 2.7f)); var le = Sim(eye); var sp = new Vector2(mx - 66, G - 112); if (torn == 0) Wire(wires[0], sp, le, 26 - Abs(lever) * 18); else Wire(wires[0], sp, new Vector2(sp.x - 42, sp.y + 84), 18, 16); if (torn == 0) for (int i = 0; i < 2; i++) Wire(wires[i + 1], le, feet[i].elbow, 26 - lever * 14); else { Wire(wires[1], le, new Vector2(le.x + 34, le.y + 78), 14, 18); Wire(wires[2], feet[1].elbow, new Vector2(feet[1].elbow.x - 24, feet[1].elbow.y + 74), 10, 14); }
            var sn = snare; taut.enabled = halo.enabled = sn != null; if (sn != null) { bool live = sn.live > 0; Wire(taut, new Vector2(sn.x1, sn.y1), new Vector2(sn.x2, sn.y2), (1 - sn.k) * 60 + (live ? Sin(age * 160) * 4 : 0)); taut.widthMultiplier = live ? .3f : .2f; taut.startColor = taut.endColor = live ? Color.white : Color.Lerp(Color.white, new Color(1, .72f, .5f), sn.k); halo.SetPositions(wp); halo.widthMultiplier = live ? 1.5f : .7f; halo.startColor = halo.endColor = (live ? new Color(1, .8f, .5f) : Hot).A(live ? 1 : sn.k * sn.k * .5f); }
            foreach (var s in slots) { int d = mx > s.x ? 1 : -1; if (Abs(mx - s.x) < 5) d = 1; s.teeth.enabled = feed > .03f; s.teeth.transform.position = U.W(s.x + (feedPh * 30 * d % 12.5f), G + 1); s.teeth.transform.localScale = new Vector3(-d * .96f, feed * 1.1f, 1); }
            if (mode == "dying") foreach (var r in p.Values) if (!r.enabled) r.sprite = null;
        }
        float brow;
        void DrawFoot(Foot f, float dt)
        {
            float k = dt > 0 ? U.Damp(70, dt) : 1; f.at = Vector2.Lerp(f.at, new Vector2(f.x, f.y), k); f.shownAng = Lerp(f.shownAng, f.ang, k); var jit = mode == "dying" ? new Vector2(Rand(-3, 3), Rand(-3, 3)) : Vector2.zero; float a = f.shownAng, sq = f.squash; var d = new Vector2(-Sin(a), Cos(a)); var at = f.at + d * (1 - sq) * 40 + jit; at.y = Min(at.y, G + 2 - 72 * Abs(Sin(a)));   // on its side its toes still stand on the floor
            var J = Sim(torsoN.TransformPoint(new Vector3(f.side * 2.95f, 8.58f))) + jit; var wrist = at - d * 57 * sq;
            // the elbow stands up above shoulder and hand like a spider's knee, and lags a little
            float ey = f.rest && f.home ? Min(wrist.y - 96, J.y + 40) : Min(J.y - 34, wrist.y - 74) - Abs(wrist.x - J.x) * .04f; var want = new Vector2(Lerp(J.x, wrist.x, .66f) + f.side * 26, ey); want.x = Clamp(want.x, L0 + 26, L1 - 26); f.elbow = Vector2.Lerp(f.elbow, want, dt > 0 ? U.Damp(18, dt) : 1); var E = f.elbow; var s = E - J; float L = Max(1, s.magnitude); var nrm = new Vector2(-s.y, s.x) / L * 7; var s2 = wrist - E; float L2 = Max(1, s2.magnitude);
            Span(f.bar2, J + nrm, E + nrm, 128, .24f); Span(f.bar1, J, E, 128, .46f); Span(f.sleeve, J, J + s * Min(.8f, 104 / L), 112, .82f); Span(f.fore, E, wrist, 128, .42f); Span(f.sleeve2, E, E + s2 * Min(.6f, 78 / L2), 112, .7f); f.elb.transform.position = U.W(E.x, E.y); f.elb.transform.localScale = Vector3.one * .82f; f.elb.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(s.y, s.x) * Mathf.Rad2Deg);
            f.cap.transform.position = U.W(J.x, J.y); f.cap.transform.localScale = Vector3.one * .86f; f.cap.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(s.y, s.x) * Mathf.Rad2Deg); bool mine = f.side == hatchSide; float hk = mine ? hatch : 0, kk = mine ? kick : 0; var c = Sim(torsoN.TransformPoint(new Vector3(f.side * 1.95f, 9.15f))); f.chute.transform.position = U.W(c.x, c.y + kk * 12); f.chute.transform.rotation = Quaternion.Euler(0, 0, -f.side * (30 - hk * 10) + tilt * .5f + (hk > .5f && tele > 0 ? Sin(anim * 60) * 1.5f : 0)); f.chute.enabled = hk > .06f; f.chute.transform.localScale = new Vector3(1 + kk * .22f, 1.1f - kk * .26f, 1) * Mathf.Max(.05f, hk);
            var rot = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg); f.pic.transform.position = f.glow.transform.position = U.W(at.x, at.y); f.pic.transform.rotation = f.glow.transform.rotation = f.pin.transform.rotation = rot; f.pic.transform.localScale = new Vector3(1 + (1 - sq) * .4f, sq, 1); float q = 12 + f.punch * 16; f.pin.transform.position = U.W(at.x + d.x * (q + 22), at.y + d.y * (q + 22)); f.glow.enabled = f.glint > 0 || lit > .3f; f.glow.color = Color.white.A(f.glint > 0 ? .85f : .12f); f.dark.enabled = f.shadow > .02f; f.dark.transform.position = U.W(f.x, G - 2); f.dark.transform.localScale = new Vector3(1.6f + f.shadow * 1.8f, .4f, 1); f.dark.color = new Color(0, 0, .03f, .75f * f.shadow);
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
