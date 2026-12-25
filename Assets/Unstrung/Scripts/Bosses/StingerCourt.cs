using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Three wasps, one hanging throne, one shared life. A small herald rolls out a carpet and blows two great knights in; the middle throne stays empty, until the herald climbs up into it.
    /// The knights duel while the queen shoots from her seat; then she comes down herself; then her throne falls. Last act: she takes both their weapons and fights alone.
    /// Each of them runs its own script. The boss script is the conductor: it hands out solo turns and calls the formations.
    [BossId("stingercourt")]
    public class StingerCourt : Boss
    {
        const string A_ = "boss/stingercourt."; const float S = .94f; static readonly Color Gold = Palette.Css("#ffe6a0"), Amber = Palette.Css("#ffbe78"), Lime = Palette.Css("#e8ff8c"), Pale = Palette.Css("#fff1c8");

        class Knight
        {
            public int i; public string kind, name, pose = "sleep", line = "", last = ""; public Color sash, eye; public float x, y, px, py, vy, rot, prot, rest, tele, flash, wait, stagDmg, stagT, turnDmg, benchT, aim, draw, turn = 1, sq, vsq, flap, seatX, seatY; public int facing = -1, turnN; public string role = "bench"; public float size = 1, bowK = 1, dim = 1; public bool landed, stun, winded, inForm, whirl, stuck, armed = true, strike, linked; public float[] pz; public readonly Stack<IEnumerator> co = new Stack<IEnumerator>();
            public Transform node, flip, disc; public Rig rig; public readonly Dictionary<string, Transform> part = new Dictionary<string, Transform>(); public SpriteRenderer smear; public LineRenderer wake, cord; public readonly List<Vector3> path = new List<Vector3>(); public UnityEngine.Rendering.Universal.Light2D lamp;
            public bool Lance => kind == "lance"; public bool Bow => kind == "bow"; public bool Free => role == "active" && co.Count == 0 && rest <= 0 && !stun;
            public void Go(IEnumerator s) { co.Clear(); if (s != null) co.Push(s); wait = 0; }
        }
        class Form { public string name; public int left; } class Mark_ { public float x, t; } class Decal { public SpriteRenderer r; public float t, max; public Action<Decal, float> tick; } class Wheel_ { public float x, y, a; public bool spent; }
        readonly Knight[] K = { }; readonly List<Mark_> marks = new List<Mark_>(); readonly List<Decal> decals = new List<Decal>(); readonly Transform throne; readonly SpriteRenderer rim; float rimA; readonly SpriteRenderer[] cords = { }; Form form; string lastForm = ""; float formT = 6, heraldT = 4, tilt, tiltTo, vtilt; Wheel_ wheel; Knight lance, blades, bow;

        // lean, nod, near hand forward/up, far hand forward/up (from the waist), near weapon, far weapon (0 ahead, 90 down), near thigh, knee, far thigh, knee, abdomen, cape, wings
        static readonly Dictionary<string, Dictionary<string, float[]>> Poses = new Dictionary<string, Dictionary<string, float[]>> {
            { "lance", new Dictionary<string, float[]> {
                { "sleep", new float[] { 8, 30, .95f, .3f, .3f, .1f, -74, 0, 84, 84, 72, 76, 0, 4, 0 } }, { "sit", new float[] { -6, 0, .95f, .42f, .3f, .1f, -82, 0, 84, 84, 72, 76, 0, 4, 0 } }, { "hover", new float[] { 8, 0, .42f, .2f, .5f, .5f, -52, 0, 28, 58, 2, 46, 14, 14, 1 } }, { "salute", new float[] { -8, -8, 1.05f, .95f, .3f, .2f, -90, 0, 12, 24, -4, 20, 6, 8, 1 } },
                { "couch", new float[] { 30, -16, -.05f, .36f, .7f, .45f, 0, 0, 52, 96, -8, 70, 30, 26, 1 } }, { "run", new float[] { 56, -40, .35f, .4f, .85f, .42f, 0, 0, -66, 6, -80, 4, 58, 74, 1 } }, { "aimdown", new float[] { 12, 14, .42f, .95f, .4f, .4f, 90, 0, 70, 110, 50, 104, 30, 20, 1 } }, { "plunge", new float[] { 14, 24, .42f, .3f, .4f, .75f, 90, 0, -30, 60, -48, 50, 60, 150, 1 } },
                { "stuck", new float[] { 24, 22, .5f, .42f, .42f, .75f, 82, 0, 64, 104, 14, 88, 24, 8, .3f } }, { "up", new float[] { -16, -4, -.2f, 1.3f, .4f, .8f, -124, 0, 34, 70, -6, 40, 16, 12, 1 } }, { "sweep", new float[] { 28, -6, 1.1f, .3f, -.25f, .5f, 34, 0, 44, 60, -30, 30, 26, 44, 1 } },
                { "kneel", new float[] { 16, 30, .8f, .3f, .3f, .1f, -86, 0, 84, 92, -6, 82, 4, 2, 0 } }, { "arrow", new float[] { 74, -56, .35f, .4f, .85f, .42f, 0, 0, -74, 2, -84, 2, 64, 80, .5f } }, { "winded", new float[] { 30, 26, .55f, -.1f, .35f, -.2f, 64, 0, 40, 84, 12, 74, 6, 0, .4f } }, { "stun", new float[] { 26, 34, .5f, .05f, .25f, -.3f, 38, 0, 88, 134, 4, 92, 30, 2, 0 } }, { "fall", new float[] { 58, 30, .9f, -.1f, .3f, -.5f, -16, 0, 40, 110, 0, 80, 40, 40, 0 } } } },
            { "blades", new Dictionary<string, float[]> {
                { "sleep", new float[] { 10, 30, .55f, .2f, .9f, .22f, 66, 50, 88, 70, 78, 100, 0, 2, 0 } }, { "sit", new float[] { -4, 0, .55f, .26f, .95f, .32f, 62, 44, 88, 70, 78, 100, 0, 2, 0 } }, { "hover", new float[] { 14, -4, .5f, .15f, .95f, .35f, -30, -52, 34, 70, 0, 52, 16, 20, 1 } }, { "salute", new float[] { -6, -6, -.55f, 1.6f, .85f, 1.6f, -122, -56, 14, 26, -6, 22, 8, 10, 1 } },
                { "cross", new float[] { 26, -10, .7f, .6f, .5f, .6f, -34, -140, 60, 110, 30, 100, 26, 20, 1 } }, { "whirl", new float[] { 4, 4, 1.1f, .75f, -1.1f, .8f, 6, 176, 66, 124, 40, 116, 30, 74, .8f } }, { "up", new float[] { -14, -4, -.25f, 1.35f, .2f, 1.4f, -142, -116, 38, 72, -8, 40, 14, 10, 1 } },
                { "cutA", new float[] { 30, -10, 1.25f, .25f, .15f, 1.05f, 22, -120, 50, 60, -34, 30, 26, 46, 1 } }, { "cutB", new float[] { 30, -10, -.1f, 1.1f, 1.25f, .35f, -150, 16, 50, 60, -34, 30, 26, 46, 1 } }, { "thrown", new float[] { 28, -10, 1.3f, .6f, 1.2f, .8f, 0, 0, 40, 60, -20, 34, 24, 40, 1 } },
                { "kneel", new float[] { 18, 32, .5f, .1f, .8f, .2f, 74, 58, 84, 92, -6, 82, 4, 2, 0 } }, { "pull", new float[] { -16, -6, .95f, .75f, .9f, .85f, -96, -80, 58, 40, 20, 60, 20, 24, 1 } }, { "winded", new float[] { 30, 26, .5f, -.15f, .6f, -.1f, 58, 70, 40, 84, 12, 74, 6, 0, .4f } }, { "stun", new float[] { 28, 34, .6f, -.35f, .3f, -.4f, 12, 24, 88, 134, 4, 92, 30, 2, 0 } }, { "fall", new float[] { 58, 30, .8f, -.15f, 1, -.05f, -30, -44, 40, 110, 0, 80, 40, 40, 0 } } } },
            { "bow", new Dictionary<string, float[]> {
                { "sleep", new float[] { 8, 30, .3f, .2f, .7f, .35f, 0, -66, 0, 0, 0, 0, 0, 6, 0 } }, { "sit", new float[] { -6, 0, .35f, .25f, .7f, .5f, 0, -74, 0, 0, 0, 0, 0, 6, 0 } }, { "hover", new float[] { 6, 0, .4f, .3f, 1, .55f, 0, -24, 0, 0, 0, 0, 14, 8, 1 } }, { "salute", new float[] { -8, -8, .2f, .5f, .5f, 1.6f, 0, -84, 0, 0, 0, 0, 6, 2, 1 } },
                { "aim", new float[] { -4, -4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20, 14, 1 } }, { "loosed", new float[] { -10, -6, -.6f, .9f, 1.35f, .9f, 0, 0, 0, 0, 0, 0, 16, 20, 1 } }, { "horn", new float[] { -12, -16, .72f, 1.18f, .5f, 1.02f, 0, 0, 0, 0, 0, 0, 4, 0, .2f } }, { "wait", new float[] { 4, 4, .3f, .3f, .3f, .34f, 0, 0, 0, 0, 0, 0, 4, 2, 0 } }, { "bow", new float[] { 40, 24, .7f, .1f, -.4f, .3f, 0, 0, 0, 0, 0, 0, 4, 0, 0 } }, { "shove", new float[] { 26, -4, 1.1f, .5f, .9f, .6f, 0, 0, 0, 0, 0, 0, 4, 10, .4f } }, { "order", new float[] { -14, -10, 1.1f, 1.25f, -.6f, 1, 0, -20, 0, 0, 0, 0, 10, 8, 1 } }, { "evade", new float[] { -30, 10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, -10, -38, 1 } },
                { "winded", new float[] { 28, 26, .4f, -.1f, .8f, .05f, 0, 40, 0, 0, 0, 0, 6, 4, .4f } }, { "stun", new float[] { 24, 34, .5f, -.2f, .9f, 0, 0, 30, 0, 0, 0, 0, 30, 4, 0 } }, { "fall", new float[] { 52, 30, .4f, -.5f, .9f, -.3f, 0, 70, 0, 0, 0, 0, 40, 50, 0 } } } } };

        public StingerCourt(Game g, Marker m) : base(g, m, new BossCfg { id = "stingercourt", music = "boss_stingercourt", w = 44, h = 62, air = true, noPhysics = true, glints = 340, introTime = 1.9f, staged = true, meet = 7.7f, phases = new[] { .66f, .33f, .13f }, warn = new Color(1, .86f, .5f) })
        {
            if (dead) return; faceTurns = false; float mid = arena.cx + 96, seat = groundY - 296; fresh = !echo && !save.Has("met_" + id); midX = mid; throneY = throneTo = seat; trigger = new Box(mid - 420, groundY - 330, 840, 330); throne = Kit.Node("throne", g.actors); throne.position = U.W(mid, seat); var th = Art.Put(throne, A_ + "throne", Art.Prop - 3); th.color = new Color(.74f, .74f, .8f);
            cords = new SpriteRenderer[2]; for (int i = 0; i < 2; i++) { cords[i] = Art.Put(g.actors, A_ + "cord", Art.Prop - 4); cords[i].color = new Color(.74f, .74f, .8f); }
            rim = Art.Put(g.actors, A_ + "whirl", Art.Actor - 4, default, 1.7f, 0, false); rim.enabled = false;
            Knight Make(int i, string kind, string nm, string sash, string eye, float dx, float up)
            {
                var k = new Knight { i = i, kind = kind, name = nm, sash = Css(sash), eye = Css(eye), seatX = mid + dx, seatY = seat - up - 14, benchT = 3 - i, pz = (float[])Poses[kind]["sleep"].Clone() }; k.size = kind == "bow" ? .8f : 1.04f; k.x = k.px = k.seatX; k.y = k.py = k.seatY; k.node = Kit.Node(kind, tr); k.flip = Kit.Node("flip", k.node); k.rig = new Rig(k.flip, A_ + kind, Art.Actor - 2, S); Hang(k); k.lamp = Art.Lamp(k.node, k.eye, .35f, 4.5f, new Vector2(0, .6f));
                k.wake = Art.Thread(g.actors, 1, Art.Actor - 3); k.wake.sharedMaterial = Art.Unlit; k.wake.widthMultiplier = .9f; k.wake.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .1f)); k.wake.startColor = Color.Lerp(k.sash, Color.white, .45f).A(.5f); k.wake.endColor = k.sash.A(0); k.wake.positionCount = 0;
                if (kind == "bow") { k.cord = Art.Thread(k.node, .035f, Art.Actor + 2, Pale); k.cord.sharedMaterial = Art.Unlit; k.cord.positionCount = 3; } if (kind == "blades") { k.disc = Kit.Node("disc", k.node); k.disc.localPosition = new Vector3(0, .45f, 0); k.disc.localScale = new Vector3(1.12f, .4f, 1); k.smear = Art.Put(k.disc, A_ + "whirl", Art.Actor + 3, default, 1, 0, false); k.smear.enabled = false; } return k;
            }
            lance = Make(0, "lance", "Ser Aculeo", "#c25a30", "#ffb347", -143, 0); blades = Make(1, "blades", "Dame Vesk", "#7a55b8", "#ff7a4a", 143, 0); bow = Make(2, "bow", "Queen Hymn", "#3f9d92", "#e8ff88", 0, 8); K = new[] { lance, blades, bow }; Dress(); Centre();
        }
        public override void Gone() { foreach (var k in K) if (k.wake) Kit.Kill(k.wake.gameObject); foreach (var c in cords) if (c) Kit.Kill(c.gameObject); if (throne) Kit.Kill(throne.gameObject); if (rim) Kit.Kill(rim.gameObject); foreach (var d in decals) if (d.r) Kit.Kill(d.r.gameObject); decals.Clear(); foreach (var o in stage) if (o) Kit.Kill(o); stage.Clear(); if (dais != null) room.dyn.Remove(dais); if (!dead || mode == "dying") g.cam.focus = null; }

        // ================================================================= several bodies, one life
        float F => speedMul / 60; float GY => groundY; float Lo => arena.x; float Hi => arena.x + arena.w; static float Sgn(float v) => v < 0 ? -1 : 1; Vector2 P => new Vector2(bead.cx, bead.cy);
        static Box KBox(Knight k) => k.strike ? new Box(k.x - 46, k.y - 26, 92, 50) : new Box(k.x - 26 * k.size, k.y - 50 * k.size, 52 * k.size, 92 * k.size);
        IEnumerable<Knight> Active() { foreach (var k in K) if (k.role == "active") yield return k; } int Count_() { int n = 0; foreach (var k in Active()) n++; return n; }
        void Centre() { float X = 0, Y = 0; int n = 0; foreach (var k in K) if (k.role is "active" or "entering" or "herald") { X += k.x; Y += k.y; n++; } if (n == 0) foreach (var k in K) if (k.role != "away") { X += k.x; Y += k.y; n++; } x = X / n - w / 2; y = Y / n - h / 2; }
        public override IEnumerable<Box> HurtBoxes() { if (dead || mode != "fight") yield break; foreach (var k in K) if (k.role == "active") { yield return KBox(k); if (k.stuck) yield return new Box(k.x - 16, k.y, 32, GY - k.y); } }
        public override IEnumerable<Box> HitBoxes() { if (dead || mode != "fight") yield break; foreach (var k in K) if (k.role == "active" && (k.strike || k.whirl || k.pose is "plunge" or "run") && !k.stun && !k.winded && !k.stuck) { var q = KBox(k); yield return new Box(q.x + 6, q.y + 6, q.w - 12, q.h - 12); } foreach (var q in hits) yield return q; }
        protected override Box BodyBox() => b;
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || mode != "fight") return; Knight best = null; float bd = 1e9f; foreach (var k in Active()) { float d = Hypot(k.x - bead.cx, k.y - bead.cy); if (d < bd) { bd = d; best = k; } } if (best == null) foreach (var k in K) { float d = Hypot(k.x - bead.cx, k.y - bead.cy); if (d < bd) { bd = d; best = k; } } if (best == null || src == "pound" && bd > 120) return; dmg *= best.stun || best.winded || best.stuck ? 1.8f : 1.45f;   // a sword that is stuck is the time to strike
            best.flash = .1f; best.vsq += 2.6f; best.turnDmg += dmg; if (best.stagT > 0) best.stagDmg += dmg; else { best.stagDmg = dmg; best.stagT = 2.2f; } fx.Bits(best.x, best.y, 3, best.sash, 260); int was = phase; base.Hurt(dmg, dir, src);
            if (mode == "fight" && phase == was && best.stagDmg >= 60 && !best.stun && !(wheel != null && best.inForm)) { best.stagDmg = 0; EndForm(best); best.Go(Reel(best)); }
        }
        void StepKnight(Knight k, float dt)
        {
            if (k.wait > 0) { k.wait -= dt; return; }
            for (int guard = 0; guard < 40 && k.co.Count > 0; guard++) { var top = k.co.Peek(); bool more = top.MoveNext(); if (k.co.Count == 0 || k.co.Peek() != top) return; if (!more) { k.co.Pop(); continue; } switch (top.Current) { case IEnumerator sub: k.co.Push(sub); continue; case float f: k.wait += f / speedMul; return; default: return; } }
        }
        void Clamp_(Knight k) { k.x = Clamp(k.x, Lo + 24, Hi - 24); k.y = Clamp(k.y, arena.y + 60, GY - 30); float mid = arena.cx; for (int i = 0; i < 60 && room.Blocked(k.x - 20, k.y - 26, 40, 50); i++) k.x += k.x > mid ? -8 : 8; }
        float Wall(float y, int dir) { float X = arena.cx; while (X > Lo + 30 && X < Hi - 30 && !room.Blocked(X - 20, y - 20, 40, 36)) X += dir * 8; return X - dir * 8; }
        /// The side of Bead to come from: its own, unless another knight is already there or the wall is too near.
        int Flank(Knight k, float dist) { int s = (int)Sgn(k.x - bead.cx); if (phase < 3) foreach (var o in K) if (o != k && o.role is not ("bench" or "kneel") && !o.stun && !o.Bow && !k.Bow && Sgn(o.x - bead.cx) == s && (o.co.Count > 0 || o.i < k.i)) { s = -s; break; } float X = bead.cx + s * dist; if (X < Lo + 40 || X > Wall(Min(bead.cy - 20, GY - 60), 1) + 4) s = -s; return s; }
        void Face(Knight k) => k.facing = bead.cx < k.x ? -1 : 1;

        public override void Step(float dt)
        {
            foreach (var k in K) { k.px = k.x; k.py = k.y; k.prot = k.rot; } base.Step(dt); if (dead) return;
            foreach (var k in K)
            {
                k.flash -= dt; k.rest -= dt; if (k.tele > 0) k.tele -= dt; if (k.stagT > 0) k.stagT -= dt; k.vsq += (-k.sq * 300 - k.vsq * 17) * dt; k.sq += k.vsq * dt; bool quick = k.pose is "sweep" or "cutA" or "cutB" or "loosed" or "thrown" or "plunge" or "stuck"; var to = Poses[k.kind].TryGetValue(k.pose, out var q) ? q : k.pz; float e = Min(1, dt * (quick ? 30 : k.pose == "run" ? 20 : 11)); for (int i = 0; i < to.Length; i++) k.pz[i] += (to[i] - k.pz[i]) * e;
                if (k.role == "bench") { k.benchT += dt; float s = Min(1, dt * 6); k.x += (k.seatX - k.x) * s; k.y += (k.seatY - k.y) * s; if (k.co.Count == 0) { k.pose = mode == "dormant" ? "sleep" : k.pose == "salute" && mode == "intro" ? "salute" : "sit"; k.draw = 0; if (mode != "dormant") Face(k); } }
                if (mode == "dying") { k.vy += 1300 * dt; float fl = GY - 34; if (k.y < fl) { k.y = Min(fl, k.y + k.vy * dt); int rank = 0; foreach (var o in K) if (o != k) rank += k.x > o.x || k.x == o.x && k.i > o.i ? 1 : -1; k.x += rank * 75 * dt; Clamp_(k); k.y = Min(k.y, fl); k.rot = Mathf.Sin(age * 9 + k.i) * .25f; if (k.y >= fl) { k.rot = .2f * k.facing; k.vsq += 5; fx.Dust(k.x, GY, 9, look.dust, 170); Sfx("slam", .7f, 1.2f); } } k.pose = "fall"; }
                bool rush = k.strike || k.whirl || k.pose == "plunge"; if (rush) { k.path.Insert(0, U.W(k.x, k.y)); if (k.path.Count > 12) k.path.RemoveAt(12); } else if (k.path.Count > 0) k.path.RemoveAt(k.path.Count - 1);
            }
            throneV += ((throneTo - throneY) * 7 - throneV * 4.5f) * dt; if (fallen == 0) { float was = throneY; throneY += throneV * dt; foreach (var k in K) k.seatY += throneY - was; } vtilt += ((tiltTo - tilt) * 26 - vtilt * 2.2f) * dt; tilt += vtilt * dt; if (mode != "dying") Centre(); for (int i = decals.Count - 1; i >= 0; i--) { var d = decals[i]; d.t += dt; if (d.t >= d.max || !d.r) { if (d.r) Kit.Kill(d.r.gameObject); decals.RemoveAt(i); } else d.tick(d, d.t / d.max); }
        }
        protected override void Think(float dt)
        {
            Direct(dt); if (phase > 3) Carry(dt); foreach (var k in K) { StepKnight(k, dt); if (k.role == "active" && k.co.Count == 0 && !k.stun && phase < 4 && hittable) Drift(k); }
            for (int i = marks.Count - 1; i >= 0; i--) if ((marks[i].t -= dt) <= 0) { float X = marks[i].x, y0 = arena.y + 8; Arrow(X, y0, 0, 1150, 7, (GY - 14 - y0) / 1150, true, true); marks.RemoveAt(i); }
        }
        /// Between moves a knight hovers at the distance it likes, a wing's width from the others.
        void Drift(Knight k)
        {
            float side = k.Bow ? Sgn(k.x - bead.cx) : Flank(k, 200); float up = .5f + .5f * Sin(age * 1.1f + k.i * PI); var to = k.Lance ? new Vector2(bead.cx + side * (250 + 130 * up), bead.cy - 50 - 190 * up) : k.Bow ? new Vector2(bead.cx + side * (300 + 90 * up), GY - 320 + 70 * up) : new Vector2(bead.cx + side * (190 + 110 * up), bead.cy - 70 - 210 * up); to.y = Min(to.y, GY - 78) + Sin(age * 2.4f + k.i * 2) * 7; k.x += Clamp((to.x - k.x) * .05f, -6, 6) * speedMul; k.y += Clamp((to.y - k.y) * .05f, -5, 5) * speedMul;
            foreach (var o in K) if (o != k && o.role is not ("bench" or "kneel")) { float dx = k.x - o.x, dy = k.y - o.y, d = Hypot(dx, dy); if (d < 110) { float push = (110 - d) * .08f; k.x += (d > 1 ? dx / d : Sgn(k.i - o.i)) * push; k.y += (d > 1 ? dy / d : 0) * push * .5f; } } Clamp_(k); Face(k); k.pose = "hover"; k.draw = 0;
        }
        void Calm(Knight k) { k.pose = k.role == "bench" ? "sit" : "hover"; k.draw = k.rot = k.aim = 0; k.whirl = k.strike = k.stuck = k.stun = k.winded = k.linked = false; k.armed = true; k.line = ""; k.tele = 0; }
        /// The way east is a secret, a wall that only looks solid. While the court fights nobody slips out through it: it is solid then, and behind pins if Bead has already found it.
        void Seal()
        {
            int x0 = 999, x1 = -1, y0 = 999, y1 = -1; bool found = false; for (int ty = 0; ty < room.h; ty++) for (int tx = room.w / 2; tx < room.w; tx++) if (room.g[tx, ty] == '*') { x0 = Mathf.Min(x0, tx); x1 = Mathf.Max(x1, tx); y0 = Mathf.Min(y0, ty); y1 = Mathf.Max(y1, ty); found |= room.found.Contains(new Vector2Int(tx, ty)); }
            if (x1 < 0) return; seal = new DynSolid { box = new Box(x0 * 32, y0 * 32, (x1 - x0 + 1) * 32, (y1 - y0 + 1) * 32) }; room.dyn.Add(seal); if (found) g.Add(new Gate(g, new Marker { kind = "gate", tx = x0, ty = y0, j = J.Parse("{\"arena\":true,\"w\":1,\"h\":" + (y1 - y0 + 1) + "}") }));
        }
        DynSolid seal;

        // ================================================================= the audience
        readonly List<GameObject> stage = new List<GameObject>(); readonly SpriteRenderer[] banners = new SpriteRenderer[3], combs = new SpriteRenderer[2], combCords = new SpriteRenderer[4]; readonly float[] unfurl = new float[3], unfurlTo = new float[3]; SpriteRenderer roll, horn; LineRenderer carpet; UnityEngine.Rendering.Universal.Light2D spot;
        bool fresh; float midX, throneY, throneTo, throneV, carpetX, carpetTo, crown = 1, crownV, crownTo = 1, hornK, rollR = 1, combK = -1, spotTo; int fallen; DynSolid dais; bool At_(float t, float dt, float a) => t >= a && t - dt < a; const float Stand = 76;
        void Dress()
        {
            SpriteRenderer P(string art, int order, bool lit = true) { var r = Art.Put(g.actors, A_ + art, order, default, 1, 0, lit); stage.Add(r.gameObject); return r; }
            string[] who = { "lance", "blades", "bow" }; float[] dx = { -330, 330, 0 }; for (int i = 0; i < 3; i++) { banners[i] = P("banner_" + who[i], Art.Prop - 6); float X = midX + dx[i]; banners[i].transform.position = new Vector3(X / 32, -Max(Top(X) + 34, GY - 478) / 32); for (int j = -1; j < 2; j += 2) { var q = P("cord", Art.Prop - 7); q.transform.position = banners[i].transform.position + new Vector3(j * .95f, -.1f); q.transform.localScale = new Vector3(.42f, 1, 1); } banners[i].color = new Color(.86f, .86f, .92f); unfurl[i] = unfurlTo[i] = fresh ? .09f : 1; }
            carpet = Art.Thread(g.actors, 1, Art.Deco + 2); stage.Add(carpet.gameObject); carpet.sharedMaterial = Art.TexMat(A_ + "carpet"); if (carpet.sharedMaterial.mainTexture) carpet.sharedMaterial.mainTexture.wrapMode = TextureWrapMode.Repeat; carpet.widthMultiplier = .58f; carpet.textureScale = new Vector2(.33f, 1); carpet.numCapVertices = 0; carpet.positionCount = 2; roll = P("roll", Art.Actor - 6); horn = P("horn", Art.Actor + 1); horn.enabled = false;
            spot = Art.Lamp(g.actors, new Color(1, .93f, .7f), 0, 9); stage.Add(spot.gameObject); carpetX = carpetTo = midX + 60; if (!fresh) { carpetX = midX - 430; roll.enabled = false; return; }
            lance.role = blades.role = "away"; bow.role = "herald"; bow.x = bow.px = midX; bow.y = bow.py = GY - Stand; bow.pose = "wait"; bow.armed = false; crown = crownTo = 0; carpetTo = carpetX = midX - 34; rollR = 1;
        }
        /// Where the ceiling hangs over X.
        float Top(float X) { float Y = GY - 200; while (Y > arena.y && !room.Blocked(X - 4, Y - 16, 8, 16)) Y -= 16; return Y; }
        /// Nobody on the thrones, and one small servant below with a rolled-up carpet, looking at you.
        protected override void Idle(float dt) { if (!fresh) return; Face(bow); bow.pose = Abs(bead.cx - bow.x) < 520 ? "bow" : "wait"; }
        protected override void OnStart()
        {
            Seal(); Wide(1.1f); if (Met) { g.cam.focus = new Vector2(midX, groundY - 230); return; } fresh = false; Face(bow); carpetTo = Clamp(bead.cx + bow.facing * 30, Lo + 60, Hi - 60); g.cam.focus = new Vector2((midX + bead.cx) / 2, groundY - 210); g.cam.focusZoom = .84f;
        }
        void Blow(int i, float pitch, float vol = 1.2f) { bow.pose = "horn"; hornK = 1; Sfx("howl", vol, pitch); Sfx("bell", .5f, pitch * .8f); unfurlTo[i] = 1; for (int n = 0; n < 7; n++) fx.Dust(bow.x + bow.facing * 60, bow.y - 62, 1, Gold, 260, bow.facing > 0 ? -.5f : PI + .5f, .5f, .5f, .5f); fx.Ring(bow.x + bow.facing * 60, bow.y - 62, 6, 90, .5f, Gold); }
        void Arrive(Knight k, float t, float t0, float X)
        {   // out of the roof, and all of its weight on the floor
            float k_ = Mathf.Clamp01((t - t0) / .34f); if (k_ <= 0) return; if (k.role == "away") { k.role = "guest"; k.x = k.px = X; k.facing = X < midX ? 1 : -1; k.y = k.py = GY - 700; k.path.Clear(); Sfx("buzz", 1.1f, k.Lance ? .7f : 1); } if (k.y < GY - Stand) { k.y = Lerp(GY - 700, GY - Stand, k_ * k_); if (k.Lance) { k.pose = "plunge"; k.aim = PI / 2; } else { k.pose = "whirl"; k.whirl = true; } if (k_ < 1) return; } if (k_ >= 1 && k.landed == false) { k.landed = true; k.whirl = false; k.y = GY - Stand; k.pose = "salute"; k.tele = .4f; k.vsq += 7; Sfx("slam", 1.1f, k.Lance ? .8f : 1.1f); Shake(6, .25f); g.cam.Kick(0, 5); fx.Dust(X, GY, 14, look.dust, 300); fx.Bits(X, GY - 6, 10, k.sash, 300, -1.57f, 2); }
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool Now(float a) => At_(t, dt, a);
            if (Met)
            {   // the court is sitting. She lifts a hand and they are on you
                if (Now(.1f)) { bow.pose = "order"; bow.tele = .5f; Sfx("howl", 1, 1.35f); fx.Ring(bow.x, bow.y - 30, 6, 90, .45f, Gold); } if (Now(.45f)) { foreach (var k in new[] { lance, blades }) { k.role = "entering"; Sfx("buzz"); } g.cam.focus = null; } if (t > .45f) foreach (var k in new[] { lance, blades }) { float u = Ease(Mathf.Clamp01((t - .45f) / .8f)); k.pose = u < 1 ? "hover" : "salute"; k.x = Lerp(k.seatX, midX + (k.Lance ? -210 : 210), u); k.y = Lerp(k.seatY, GY - 170, u) - Sin(u * PI) * 40; Face(k); } if (Now(1.25f)) { Sfx("slash"); Shake(4, .2f); foreach (var k in new[] { lance, blades }) { k.tele = .4f; fx.Ring(k.x, k.y, 6, 80, .4f, Gold); } } if (t > 1.8f) Seated(); return;
            }
            // a servant, a carpet, two great knights ... and an empty throne in the middle
            if (Now(.3f)) { bow.pose = "shove"; Sfx("rustle", 1.4f, .8f); } if (t > .35f && t < 1.4f) { float u = Mathf.Clamp01((t - .35f) / .8f); carpetX = Lerp(midX - 34, carpetTo, 1 - (1 - u) * (1 - u)); rollR = Lerp(1, .12f, u); if (Rnd() < .5f) fx.Dust(carpetX, GY, 1, look.dust, 120); } if (Now(1.15f)) { rollR = 0; Sfx("land", .8f, 1.3f); fx.Dust(carpetX, GY, 6, look.dust, 160); bow.pose = "wait"; }
            if (Now(1.45f)) Blow(0, 1.25f); if (Now(2.05f)) bow.pose = "wait"; Arrive(lance, t, 1.85f, midX - 145);
            if (Now(2.6f)) { bow.facing = 1; Blow(1, 1.5f); } if (Now(3.2f)) bow.pose = "wait"; Arrive(blades, t, 3f, midX + 160); if (Now(2.5f)) { g.cam.focus = new Vector2(midX, groundY - 230); g.cam.focusZoom = .98f; }
            if (Now(3.75f)) { bow.facing = 1; Blow(2, 1.05f, 1.4f); Mood("#8f8a4a", .2f, .7f); spotTo = 4; } if (Now(4.4f)) { bow.pose = "wait"; hornK = 0; } if (Now(4.55f)) Sfx("tick", .8f, .7f); if (Now(4.85f)) { foreach (var k in new[] { lance, blades }) k.pose = "kneel"; Sfx("land", 1.2f, .6f); Sfx("clink", .5f, .6f); Shake(3, .15f); } if (t > 4.85f && t < 7) foreach (var k in new[] { lance, blades }) { k.y += (GY - 46 - k.y) * Min(1, dt * 12); k.facing = k.x < midX ? 1 : -1; }
            if (Now(5.2f)) { Sfx("buzz", .7f, 1.5f); bow.pose = "hover"; } if (t > 5.2f && t < 6) { float u = Ease(Mathf.Clamp01((t - 5.2f) / .75f)); bow.x = midX + Sin(u * PI) * 40; bow.y = Lerp(GY - Stand, bow.seatY, u) - Sin(u * PI) * 46; bow.facing = -1; } if (Now(6)) { bow.role = "bench"; bow.pose = "sit"; bow.x = bow.seatX; bow.y = bow.seatY; bow.vsq += 5; Sfx("land", .6f, 1.5f); }
            for (int i = 0; i < 4; i++) if (Now(6.05f + i * .08f)) { Sfx("tick", 1.1f, 1 + i * .14f); crownTo = (i + 1) / 4f; }
            if (Now(6.45f)) { bow.armed = true; bow.pose = "order"; bow.tele = .9f; Reveal(null, .6f); Mood("#ffe9a0", 1, .35f); spotTo = 0; g.cam.Punch(1); g.hud.Flash(Gold.A(.3f), .3f); foreach (var k in K) fx.Ring(k.x, k.y, 10, 170, .6f, Gold); fx.Ring(bow.x, bow.y, 20, 520, .9f, Gold); foreach (var k in new[] { lance, blades }) { k.pose = "salute"; k.tele = .7f; Sfx("slash"); } }
            if (t > 6.45f) foreach (var k in new[] { lance, blades }) k.y += (GY - 130 - k.y) * Min(1, dt * 5); if (Now(7)) g.cam.focus = null; if (t > 7.6f) Seated();
        }
        static float Ease(float k) => k * k * (3 - 2 * k);
        void Seated() { foreach (var k in new[] { lance, blades }) if (k.role != "active") { k.role = "active"; Calm(k); k.rest = k.i * .4f; } bow.role = "bench"; bow.armed = true; crownTo = 1; hornK = 0; spotTo = 0; unfurlTo[0] = unfurlTo[1] = unfurlTo[2] = 1; Unmood(.8f); }

        // ================================================================= what becomes of the hall
        int FloorL() { int t = Tile(midX); while (t > 1 && !Room.Solid(room.At(t - 1, FloorTy - 1))) t--; return t; } int FloorR() { int t = Tile(midX); while (t < room.w - 1 && !Room.Solid(room.At(t + 1, FloorTy - 1))) t++; return t; }
        int combL => Tile(midX) - 13; int combR => Tile(midX) + 9; int combY => FloorTy - 4;
        IEnumerator Descend()
        {   // she gets up. Her chair is drawn up out of the way and two floors of comb come down for the fight to go on over
            hittable = false; g.cam.focus = new Vector2(midX, GY - 230); g.cam.focusZoom = 1; foreach (var k in new[] { lance, blades }) k.Go(Fly(k, midX + (k.Lance ? -190 : 190), GY - 60, 900, .6f)); bow.pose = "order"; bow.tele = .6f; Sfx("howl", 1.2f, 1.2f); yield return .6f; foreach (var k in new[] { lance, blades }) { k.Go(null); k.pose = "kneel"; k.facing = k.x < midX ? 1 : -1; } Sfx("land", 1, .6f);
            Mood("#ffc070", .95f, .9f, .12f); bow.role = "active"; bow.turnDmg = bow.turnN = 0; crownV += 6; Sfx("bossRoar"); Shake(7, .5f); g.cam.Punch(1); fx.Ring(bow.x, bow.y, 20, 420, .8f, Gold); bow.pose = "salute"; for (int i = 0; i < 40; i++) { bow.y += (GY - 210 - bow.y) * .08f; bow.x += (midX - bow.x) * .1f; if (i == 12) { throneTo = GY - 296 - 150; Sfx("rustle", 1.3f, .7f); Combs(); } yield return null; }
            yield return .45f; for (int s = 0; s < 2; s++) { int tx = s == 0 ? combL : combR; Carve(tx, combY, 5, 1, '='); fx.Dust((tx + 2.5f) * 32, combY * 32 + 20, 10, Gold, 200); } Sfx("land", 1.2f, .7f); Shake(4, .2f); g.cam.focus = null; yield return .2f; hittable = true;
        }
        void Combs() { combK = 0; for (int s = 0; s < 2; s++) { SpriteRenderer P(string art, int o) { var r = Art.Put(g.actors, A_ + art, o); stage.Add(r.gameObject); return r; } combs[s] = P("comb", Art.Deco + 2); for (int j = 0; j < 2; j++) { combCords[s * 2 + j] = P("cord", Art.Deco - 3); combCords[s * 2 + j].transform.localScale = new Vector3(.6f, 1, 1); } int tx = s == 0 ? combL : combR; Warn(tx * 32, combY * 32 - 4, 160, 18, .9f, Gold); } }
        IEnumerator Fall()
        {   // both cords go. What was a throne is now a heap in the middle of the floor, and the ends of the hall are shut off with pins
            hittable = false; tiltTo = -11; Sfx("whip", 1.3f, .7f); fx.Fluff(midX + 150, throneY, 14, Gold, 240); g.cam.focus = new Vector2(midX, GY - 230); g.cam.focusZoom = 1.02f; int l = FloorL(), r = FloorR(); Warn(l * 32, GY - 26, 5 * 32, 26, 1.5f); Warn((r - 4) * 32, GY - 26, 5 * 32, 26, 1.5f); foreach (var k in K) k.Go(Fly(k, midX + (k.i == 0 ? -250 : k.i == 1 ? 250 : 0) + (k.Bow ? (bead.cx < midX ? 330 : -330) : 0), GY - (k.Bow ? 260 : 170), 900, .8f)); yield return .35f;
            WarnFloor(midX - 210, 420, .95f, 90); yield return .95f; Sfx("whip", 1.3f, .55f); tiltTo = 5; fallen = 1; float v = 0; while (throneY < GY - 78) { v += 2600 / 60f; throneY = Min(GY - 78, throneY + v / 60); yield return null; } fallen = 2; Zone(midX - 200, GY - 90, 400, 90, .12f); Sfx("slam", 1.5f, .7f); Sfx("rockBreak", 1.3f, .7f); Shake(13, .7f); g.cam.Punch(1); g.HitStop(.08f); g.SlowMo(.4f, .3f); fx.Dust(midX - 150, GY, 16, look.dust, 380); fx.Dust(midX + 150, GY, 16, look.dust, 380); fx.Bits(midX, GY - 60, 40, Gold, 520); dais = new DynSolid { oneway = true, box = new Box(midX - 178, GY - 88, 356, 14) }; room.dyn.Add(dais);
            Mood("#b892e8", .62f, 1.1f, .05f); Carve(l, FloorTy - 1, 5, 1, '^'); Carve(r - 4, FloorTy - 1, 5, 1, '^'); { float a_ = (l + 5) * 32 + 60, z_ = (r - 4) * 32 - 84; bead.safe = new Vector2(Clamp(bead.safe.x, a_, z_), GY - 24); } if (Pinned()) { bead.m.b.x = Clamp(bead.m.b.x, (l + 5) * 32 + 8, (r - 4) * 32 - 40); } Sfx("gateClose", 1.1f); foreach (var k in K) { k.Go(null); k.pose = "salute"; k.tele = .6f; Face(k); fx.Ring(k.x, k.y, 6, 110, .5f, k.eye); } yield return .7f; g.cam.focus = null; hittable = true;
        }
        bool Pinned() => bead.m.b.y + bead.m.b.h > GY - 40 && (bead.cx < (FloorL() + 5) * 32 || bead.cx > (FloorR() - 4) * 32);

        // ================================================================= the conductor
        void Direct(float dt)
        {
            if (phase > 3 || !hittable) return; int want = phase >= 2 ? 3 : 2; Knight Waiting() { Knight best = null; foreach (var k in K) if (k.role == "bench" && (phase > 1 || !k.Bow) && k.co.Count == 0 && (best == null || k.benchT > best.benchT)) best = k; return best; }
            if (phase < 2 && form == null) foreach (var k in K) if (k.role == "active" && k.co.Count == 0 && (k.turnDmg >= 140 || k.turnN >= 5)) { var n = Waiting(); if (n == null) break; k.role = "leaving"; k.Go(Leave(k)); n.role = "entering"; n.Go(Enter(n)); }   // who has taken a beating bows out for the one on the throne
            int fielded = 0; foreach (var k in K) if (k.role is "active" or "entering") fielded++; if (fielded < want) { var n = Waiting(); if (n != null) { n.role = "entering"; n.Go(Enter(n)); } }
            if (phase < 2 && bow.role == "bench" && form == null && (heraldT -= dt) <= 0 && bow.co.Count == 0) { heraldT = Rand(2.8f, 4); bow.Go(Rnd() < .6f ? Herald(bow) : Order(bow)); } if (form == null) formT -= dt;
        }
        bool Pending => formT <= 0 && form == null && Count_() >= 2; bool AllFree() { foreach (var k in Active()) if (k.co.Count > 0 || k.stun) return false; return true; } int Busy() { int n = 0; foreach (var k in Active()) if (k.co.Count > 0 && !k.stun) n++; return n; }
        protected override IEnumerable<Attack> Attacks()
        {
            Attack Solo(string n, Knight k, float w, Func<Knight, IEnumerator> f) => new Attack(n, () => Turn(n, k, f), n == k.last ? w * .15f : w, () => form == null && !Pending && k.Free && Busy() < 2);
            if (phase > 3) { yield return new Attack("spears", Spears, 1, () => turnNo % 3 == 0); yield return new Attack("crown", Crown, 1, () => turnNo % 3 == 1); yield return new Attack("downpour", Downpour, 1, () => turnNo % 3 == 2); yield break; }
            float D(Knight k) => Hypot(bead.cx - k.x, bead.cy - k.y); yield return Solo("charge", lance, 3, Charge); yield return Solo("dive", lance, 2.4f, Dive); yield return Solo("sweep", lance, D(lance) < 220 ? 2.5f : .5f, Sweep); yield return Solo("whirl", blades, 3, Whirl); yield return Solo("flurry", blades, D(blades) < 320 ? 2.6f : 1.2f, Flurry); yield return Solo("toss", blades, phase > 1 ? 2.2f : 1, Toss);
            yield return Solo("volley", bow, 3, Volley); yield return Solo("rain", bow, 2.2f, Rain); yield return Solo("evade", bow, D(bow) < 190 ? 3.5f : .3f, Evade);
            Attack Fm(string n, float w, int p, int need, Func<List<Knight>, IEnumerator[]> f) => new Attack(n, () => Formation(n, need, f), n == lastForm ? w * .2f : w, () => phase >= p && Pending && Count_() >= need && AllFree());
            yield return Fm("pincer", 1, 1, 2, Pincer); yield return Fm("fling", phase > 2 ? .7f : 1.2f, 1, 2, Fling); yield return Fm("kingshot", 2, 2, 3, KingShot); yield return Fm("crossfire", 1.4f, 2, 3, Crossfire); yield return Fm("judgment", 1.8f, 2, 3, Judgment); yield return Fm("wheel", 2.2f, 3, 3, RoyalWheel);
        }
        IEnumerator Turn(string n, Knight k, Func<Knight, IEnumerator> f)
        {
            if (k.role != "active") { k.role = "active"; Calm(k); } k.last = n; k.turnN++; IEnumerator Run_() { yield return f(k); Calm(k); k.rest = Rand(.25f, .55f) + (phase > 1 ? .3f : 0) + (phase > 2 ? .3f : 0); } k.Go(Run_()); yield return phase > 1 ? .7f : .78f;
        }
        IEnumerator Formation(string n, int need, Func<List<Knight>, IEnumerator[]> f)
        {
            var act = new List<Knight>(Active()); foreach (var k in K) if (act.Count < need && k.role != "active") { k.role = "active"; act.Add(k); } form = new Form { name = n }; lastForm = n; Sfx("bossRoar", .7f, 1.25f); foreach (var k in act) Calm(k); var parts = f(act); for (int i = 0; i < parts.Length; i++) if (parts[i] != null) { var k = act[i]; var it = parts[i]; form.left++; k.inForm = true; IEnumerator Run_() { yield return it; EndForm(k); Calm(k); k.rest = .4f; } k.Go(Run_()); } yield return .1f; while (form != null) yield return null;
        }
        void EndForm(Knight k) { if (!k.inForm) return; k.inForm = false; if (form != null && --form.left <= 0) { form = null; wheel = null; formT = phase > 2 ? 2.4f : phase > 1 ? 5.5f : 6.5f; } }
        void Reset_() { form = null; wheel = null; marks.Clear(); tension = 0; Sheathe(); foreach (var k in K) { k.bowK = 1; k.Go(null); k.inForm = false; if (k.role == "kneel") { k.pose = "kneel"; continue; } if (k.role == "entering") k.role = "active"; if (k.role == "leaving") { k.role = "bench"; k.benchT = 0; } Calm(k); k.rest = .3f; } }
        protected override void OnInterrupt() { Reset_(); formT = Max(formT, 2.5f); foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; }
        protected override void OnDeath() { Reset_(); foreach (var k in K) { k.vy = -340; k.role = "active"; Face(k); k.dim = 1; } g.cam.focus = new Vector2(bow.x, GY - 120); g.cam.focusZoom = .82f; } 
        protected override void OnFinish() { g.cam.focus = null; if (seal != null) seal.active = false; foreach (var k in K) { fx.Fluff(k.x, k.y, 14, Palette.Cotton, 320); fx.Bits(k.x, k.y, 14, k.sash, 380); k.rig.Scatter(g, k.x, k.y, 0); } }
        protected override IEnumerator Staggered() { Knight near = null; foreach (var k in Active()) if (near == null || Abs(k.x - bead.cx) < Abs(near.x - bead.cx)) near = k; near ??= lance; near.role = "active"; near.Go(Reel(near)); yield return 2.4f; }
        protected override void OnPhase(int n) { if (n == 3) speedMul *= 1.08f; if (n == 4) speedMul *= 1.1f; Interrupt(Rally(n)); }
        IEnumerator Rally(int n)
        {   // she stands up; then her throne comes down; then she has nobody left but herself
            Sfx("bossRoar"); Shake(7, .7f); g.SlowMo(.4f, .35f); formT = n == 2 ? 2.4f : 1; noStagger = true; yield return n == 2 ? Descend() : n == 3 ? Fall() : Alone(); noStagger = false;
        }
        float seatLine => K[0].seatY + 14;
        IEnumerator Enter(Knight k)
        {
            Sfx("buzz"); Calm(k); k.pose = "hover"; float side = bead.cx < arena.cx ? 1 : -1; foreach (var o in K) if (o != k && o.role is "active" or "entering" && o != k && Sgn(o.x - bead.cx) == side) { side = -side; break; } yield return Fly(k, bead.cx + side * Rand(220, 300), GY - 150, 760); Face(k); k.pose = "salute"; k.tele = .55f; Sfx("slash"); fx.Text(k.x, k.y - 118, k.name, Css("#f6e9c6"), 15); fx.Ring(k.x, k.y, 6, 70, .4f, Gold); yield return .6f; Calm(k); k.role = "active"; k.pose = "hover"; k.turnDmg = 0; k.turnN = 0; k.rest = .25f;
        }
        IEnumerator Leave(Knight k) { Calm(k); k.pose = "hover"; Sfx("buzz"); yield return Fly(k, k.seatX, k.seatY - 30, 700, 3); k.role = "bench"; k.benchT = 0; k.pose = "sit"; Face(k); }
        IEnumerator Fly(Knight k, float X, float Y, float sp, float maxT = 2)
        {
            X = Clamp(X, Lo + 30, Hi - 30); Y = Clamp(Y, arena.y + 60, GY - 30); for (float t = 0; t < maxT; t += 1 / 60f) { float dx = X - k.x, dy = Y - k.y, d = Hypot(dx, dy), s = sp * F * Min(1, .3f + d / 110); if (d <= s || d < 2) { k.x = X; k.y = Y; break; } k.x += dx / d * s; k.y += dy / d * s; if (Abs(k.x - bead.cx) > 24) Face(k); yield return null; } Clamp_(k);
        }

        // ================================================================= Ser Aculeo, the lance
        Box Tip(Knight k, float len = 126) { float c = Cos(k.aim) * k.facing, s = Sin(k.aim), X = k.x + c * (len - 20), Y = k.y - 4 + s * (len - 20); return new Box(X - 24, Y - 14, 48, 28); }
        IEnumerator Charge(Knight k)
        {
            int side = Flank(k, 300); float Lane() => Clamp(bead.cy - 6, arena.y + 100, GY - 32); yield return Fly(k, bead.cx + side * 300, Lane(), 680, 1.2f); side = (int)Sgn(k.x - bead.cx); k.facing = -side; k.aim = 0; k.pose = "couch"; k.tele = .6f; Sfx("charge"); for (float t = 0; t < .22f; t += F) { k.y += (Lane() - k.y) * .1f; k.x += side * .8f; yield return null; }
            float ex = Wall(k.y, k.facing); Warn(Min(k.x, ex), k.y - 26, Abs(ex - k.x), 52, .42f); for (float t = 0; t < .42f; t += F) { k.x += side * .7f; yield return null; } yield return Rush(k, ex, k.y, 900); Shake(3, .15f); k.pose = "winded"; k.winded = true; yield return .5f;
        }
        /// Two spent knights do not lie in one heap.
        void Apart(Knight k, float f = 1) { foreach (var o in K) if (o != k && o.role == "active" && Abs(o.x - k.x) < 104 && Abs(o.y - k.y) < 110) { float d = k.x - o.x; k.x += (Abs(d) > 1 ? Sgn(d) : Sgn(k.i - o.i)) * 3.2f * f; } Clamp_(k); }
        /// Straight along a shown line, weapon first.
        IEnumerator Rush(Knight k, float X, float Y, float speed)
        {
            float dx = X - k.x, dy = Y - k.y, d = Max(1, Hypot(dx, dy)), ux = dx / d, uy = dy / d; if (Abs(dx) > 4) k.facing = dx < 0 ? -1 : 1; if (k.Bow) { k.aim = Atan2(dy, Abs(dx)); Loose(k, 1100, 9, true); yield return .15f; yield break; }
            Sfx(k.Lance ? "thrust" : "slash"); if (k.Lance) { k.aim = Atan2(dy, Abs(dx)); k.pose = k.aim > .8f ? "plunge" : "run"; k.strike = Abs(uy) < .4f; } else { k.pose = "whirl"; k.whirl = true; } k.vsq += k.Lance ? -4 : 3;
            for (float m = 0; m < d; m += speed * F) { k.x += ux * speed * F; k.y += uy * speed * F; if (k.Lance) { hits.Add(Tip(k)); hits.Add(KBox(k)); } else hits.Add(new Box(k.x - 48, k.y - 48, 96, 92)); if (Rnd() < .6f) fx.Spark(k.x - ux * 40, k.y + Rand(-14, 14), 1, Gold, 220, Atan2(-uy, -ux), .4f, .12f, .3f); float ox = k.x; Clamp_(k); if (Abs(ox - k.x) > .01f) break; yield return null; } k.strike = k.whirl = false; k.rot = 0;
        }
        IEnumerator Dive(Knight k)
        {
            yield return Fly(k, bead.cx, Max(arena.y + 150, GY - 330), 720, 1.2f); k.aim = PI / 2; k.pose = "aimdown"; k.tele = .7f; Sfx("warn"); for (float t = 0; t < .3f; t += F) { k.x += (bead.cx - k.x) * .12f; k.y -= .6f; yield return null; } Clamp_(k); Warn(k.x - 26, k.y + 40, 52, GY - k.y - 40, .4f); WarnFloor(k.x - 42, 84, .4f, 36); for (float t = 0; t < .4f; t += F) { k.y -= .5f; yield return null; }
            k.pose = "plunge"; Sfx("thrust"); float low = GY - 80; for (int i = 0; i < 120 && k.y < low; i++) { k.y = Min(low, k.y + 1150 * F); hits.Add(Tip(k, Min(118, GY - k.y + 14))); hits.Add(new Box(k.x - 24, k.y - 40, 48, 78)); yield return null; }
            k.pose = "stuck"; k.stuck = true; k.vsq += 6; Sfx("slam"); Shake(6, .3f); fx.Dust(k.x, GY, 9, look.dust, 180); fx.Spark(k.x, GY - 6, 10, Gold, 380, -1.57f, 2.2f); fx.Bits(k.x, GY - 6, 8, Css("#8d7a33"), 280, -1.57f, 1.6f); Zone(k.x - 42, GY - 36, 84, 36, .14f); if (phase > 1) for (int s = -1; s < 2; s += 2) Shockwave(k.x, s, 400, 26, new Opt { color = "#f0d278" }); yield return .85f; k.stuck = false; Sfx("rustle"); k.pose = "hover"; k.aim = -.9f; yield return Fly(k, k.x, k.y - 80, 420, .4f);
        }
        IEnumerator Sweep(Knight k)
        {
            yield return Fly(k, bead.cx + Flank(k, 100) * 100, bead.cy - 40, 600, .8f); Face(k); k.pose = "up"; k.tele = .48f; Sfx("rustle"); float x0 = k.facing > 0 ? k.x + 14 : k.x - 146, y0 = Max(k.y - 88, arena.y), h0 = Min(GY, k.y + 66) - y0; Warn(x0, y0, 132, h0, .48f); yield return .48f; k.pose = "sweep"; Sfx("whip"); k.vsq -= 3; Zone(x0, y0, 132, h0, .14f); Cut(k, .92f, 8); yield return .5f; k.pose = "winded"; yield return .15f;
        }
        void Cut(Knight k, float size, float tip, bool up = false) { int f = k.facing; float X = k.x, Y = k.y; Decal_("cut", Art.Actor + 6, X, Y, .2f, false, (d, q) => { d.r.flipX = f > 0; d.r.transform.localScale = new Vector3(size * (.86f + .2f * q), size * (up ? -1 : 1) * (.9f + .1f * q), 1); d.r.transform.localRotation = Quaternion.Euler(0, 0, f * (up ? -1 : 1) * (tip - 24 + 40 * q)); d.r.color = Color.white.A(1 - q * q); }); }
        void Decal_(string art, int order, float X, float Y, float life, bool lit, Action<Decal, float> tick) { var d = new Decal { r = Art.Put(g.actors, art.Contains("/") ? art : A_ + art, order, U.W(X, Y), 1, 0, lit), max = life, tick = tick }; decals.Add(d); tick(d, 0); }

        // ================================================================= Dame Vesk, of two stings
        IEnumerator Whirl(Knight k)
        {
            if (Hypot(bead.cx - k.x, bead.cy - k.y) < 150) { k.pose = "hover"; yield return Fly(k, k.x + Sgn(k.x - bead.cx) * 150, k.y - 50, 620, .4f); }
            for (int i = 0; i < (phase > 2 ? 2 : 1); i++)
            {   // through where Bead stood, off the floor, and up again
                float wait = i > 0 ? .42f : .52f; Face(k); k.pose = "cross"; k.tele = wait; Sfx("charge"); float low = GY - 44, dx = bead.cx - k.x, dy = bead.cy - k.y, d = Max(1, Hypot(dx, dy)), ux = dx / d, uy = dy / d, L = 540, down = uy > .05f ? (low - k.y) / uy : 1e9f; var a = new Vector2(k.x, k.y); var mid = a + new Vector2(ux, uy) * Min(L, Max(0, down)); mid.y = Min(mid.y, low); var end = down < L ? mid + new Vector2(ux, -uy * .6f).normalized * (L - down) : mid; float hi = Wall(mid.y, ux < 0 ? -1 : 1); mid.x = ux < 0 ? Max(mid.x, hi) : Min(mid.x, hi); hi = Wall(end.y, ux < 0 ? -1 : 1); end.x = ux < 0 ? Max(end.x, hi) : Min(end.x, hi);
                WarnLine(a.x, a.y, mid.x, mid.y, 92, wait); if ((end - mid).magnitude > 30) WarnLine(mid.x, mid.y, end.x, end.y, 92, wait); yield return wait; yield return Rush(k, mid.x, mid.y, 660); if ((end - mid).magnitude > 30) { fx.Spark(k.x, GY - 4, 8, Amber, 300, -1.57f, 1.8f); Sfx("clink"); yield return Rush(k, end.x, end.y, 660); } k.pose = "winded"; k.winded = true; yield return i == 0 && phase > 2 ? .3f : .6f; k.winded = false;
            }
        }
        IEnumerator Flurry(Knight k)
        {
            yield return Fly(k, bead.cx + Flank(k, 86) * 86, Min(bead.cy - 24, GY - 60), 720, .9f); int n = phase > 1 ? 4 : 3; for (int i = 0; i < n; i++)
            {
                Face(k); k.pose = i % 2 == 0 ? "up" : "cutA"; if (i > 0) k.pose = i % 2 == 0 ? "cutB" : "cutA"; k.tele = .36f; Sfx("rustle"); float x0 = k.facing > 0 ? k.x + 8 : k.x - 132, y0 = k.y - 54, h0 = Min(GY, k.y + 62) - y0; k.pose = "up"; Warn(x0, y0, 124, h0, .36f); yield return .36f; k.pose = i % 2 == 0 ? "cutA" : "cutB"; Sfx("slash", 1, 1 + i * .05f); Zone(x0, y0, 124, h0, .13f); Cut(k, .8f, 0, i % 2 == 1); k.x += k.facing * 20; Clamp_(k); yield return .14f;
            } k.pose = "winded"; k.winded = true; yield return .7f;
        }
        IEnumerator Toss(Knight k)
        {
            yield return Fly(k, k.x, Min(k.y, GY - 120), 500, .4f); Face(k); k.pose = "up"; k.tele = .5f; Sfx("rustle"); float a = Atan2(bead.cy - k.y, bead.cx - k.x); foreach (var o in new[] { -.32f, .32f }) { float L = Sin(a + o) > .05f ? Min(330, (GY - 16 - k.y) / Sin(a + o)) : 330; WarnLine(k.x, k.y, k.x + Cos(a + o) * L, k.y + Sin(a + o) * L, 26, .5f); } yield return .5f; k.pose = "thrown"; k.armed = false; Sfx("throw"); var bl = new List<Shot>(); foreach (var o in new[] { -.32f, .32f }) bl.Add(Blade(k.x, k.y, a + o, 560, 13, 4, true));
            for (float t = 0; t < 2.6f; t += 1 / 60f) { bool any = false; foreach (var s in bl) { if (s.dead) continue; any = true; if (t > .6f) { float dx = k.x - s.cx, dy = k.y - s.cy, d = Max(1, Hypot(dx, dy)); s.vx += (dx / d * 720 - s.vx) * .06f; s.vy += (dy / d * 720 - s.vy) * .06f; if (d < 34) { s.dead = true; Sfx("clink"); fx.Spark(k.x, k.y, 5, Gold, 220); } } else { s.vx *= .985f; s.vy *= .985f; } if (s.cy > GY - 18 && s.vy > 0) { s.vy *= -.4f; fx.Spark(s.cx, GY - 4, 3, Gold, 200, -1.57f, 1.4f); } } if (!any) break; if (t > .3f) k.pose = "hover"; yield return null; } foreach (var s in bl) s.dead = true; k.armed = true; k.pose = "salute"; yield return .35f;
        }
        Shot Blade(float X, float Y, float a, float sp, float r, float life, bool ghost) { var s = Own(Fire(X, Y, Cos(a) * sp, Sin(a) * sp, new Opt { art = "shot/stingercourt_blade", color = "#c9b0ff", r = r, life = life, noScale = true, ignoreWalls = ghost }), r / 8f); var pic = s.tr.GetChild(0); spinning.Add((s, pic)); return s; }
        readonly List<(Shot s, Transform t)> spinning = new List<(Shot, Transform)>();
        static Shot Own(Shot s, float k) { foreach (var q in s.tr.GetComponentsInChildren<SpriteRenderer>()) if (q.name == s.o.art) { q.color = Color.white; q.transform.localScale = Vector3.one * k * .62f; } return s; }

        // ================================================================= Lady Hymn, the bow
        float BowAim(Knight k) => Atan2(bead.cy - k.y, Abs(bead.cx - k.x));
        Shot Arrow(float X, float Y, float VX, float VY, float r, float life, bool ghost, bool sticks)
        {
            return Own(Fire(X, Y, VX, VY, new Opt { art = "shot/stingercourt_arrow", color = "#dfe88a", r = r, life = life, noScale = true, ignoreWalls = ghost, pierce = r > 8, onDie = s => { if (!sticks || s.life > .05f) return; float q = s.cx - VX * .016f, z = Rand(-5, 5) - Atan2(VY, VX) * Mathf.Rad2Deg, z0 = z; fx.Dust(q, GY, 3, look.dust, 90); fx.Spark(q, GY - 4, 4, Lime, 220, -1.57f, 1.6f); Decal_("shot/stingercourt_arrow", Art.Actor - 1, q, GY - 8 - VY * .016f, .9f, true, (d, u) => { d.r.transform.localScale = Vector3.one * .62f; d.r.transform.localRotation = Quaternion.Euler(0, 0, z0 + Sin(d.t * 60) * 5 * Max(0, 1 - d.t * 5)); d.r.color = Color.white.A(Min(1, (1 - u) * 3)); }); } }), r > 8 ? 1.25f : 1);
        }
        void Loose(Knight k, float sp, float r = 7, bool ghost = false, float off = 0) { float a = k.aim + off, c = Cos(a) * k.facing, s = Sin(a); bool floor = s > .05f; Arrow(k.x + c * 34, k.y - 18 + s * 34, c * sp, s * sp, r, floor ? Max(.05f, (GY - 14 - k.y + 18 - s * 34) / (s * sp)) : ghost ? 2 : 4, ghost, floor); Sfx("throw"); k.draw = 0; k.pose = "loosed"; }
        float Reach(Knight k, float s, float L) => s > .05f ? Min(L, (GY - k.y + 18) / s) : L;
        IEnumerator Draw_(Knight k, float T, float lockAt, float reach, int n)
        {   // she follows Bead, then holds still: that is the moment to move
            Face(k); k.pose = "aim"; k.tele = T; Sfx("rustle"); bool shown = false; for (float t = 0; t < T; t += F) { k.draw = Min(1, t / (T * .7f)); if (t < lockAt) { Face(k); k.aim = BowAim(k); } else if (!shown) { shown = true; for (int i = 0; i < n; i++) { float a = k.aim + (i - (n - 1) / 2f) * .13f, c = Cos(a) * k.facing, s = Sin(a), L = Reach(k, s, reach); WarnLine(k.x, k.y - 18, k.x + c * L, k.y - 18 + s * L, 10, T - lockAt, Lime); } } yield return null; }
        }
        IEnumerator Volley(Knight k) { float side = Sgn(k.x - bead.cx); k.pose = "hover"; yield return Fly(k, bead.cx + side * 320, GY - 270, 620, 1); int n = phase > 2 ? 5 : 3; yield return Draw_(k, .72f, .34f, 620, n); for (int i = 0; i < n; i++) Loose(k, 640, 7, false, (i - (n - 1) / 2f) * .13f); k.x -= k.facing * 8; yield return .55f; }
        IEnumerator Rain(Knight k)
        {
            yield return Fly(k, Clamp(bead.cx + Sgn(k.x - bead.cx) * 200, Lo + 80, Hi - 80), GY - 330, 620, 1); Face(k); k.pose = "aim"; k.aim = -1.35f; k.tele = .5f; Sfx("rustle"); for (float t = 0; t < .5f; t += F) { k.draw = Min(1, t / .4f); yield return null; } Loose(k, 1000, 7, true); yield return .25f; Shower(phase > 1 ? 7 : 5, phase > 1 ? 96 : 120, .85f); yield return .75f;
        }
        void Shower(int n, float gap, float T) { float x0 = bead.cx + Rand(-30, 30), right = Wall(GY - 40, 1) + 20; Sfx("warn"); for (int i = 0; i < n; i++) { float off = (i - (n - 1) / 2f) * gap, X = x0 + off, t = T + Abs(off) / 1600; if (X < Lo + 14 || X > right) continue; float fall = (GY - arena.y - 30) / 1150; marks.Add(new Mark_ { x = X, t = t - fall * .5f }); Warn(X - 9, GY - 330, 18, 330, (t + fall * .5f) * speedMul, Lime); } }
        IEnumerator Evade(Knight k)
        {
            Face(k); k.pose = "aim"; k.aim = BowAim(k); k.draw = .4f; k.tele = .4f; Sfx("buzz"); yield return .38f; int away = -k.facing; float x0 = k.x, y0 = k.y, tx = Clamp(k.x + away * 240, Lo + 60, Hi - 60), ty = Max(GY - 320, k.y - 140); k.pose = "evade"; Sfx("leap", .8f, 1.3f); fx.Dust(k.x, k.y + 40, 6, look.dust, 130);
            for (int i = 1; i <= 20; i++) { float u = i / 20f, e = 1 - (1 - u) * (1 - u); k.x = x0 + (tx - x0) * e; k.y = y0 + (ty - y0) * e - Sin(u * PI) * 40; Clamp_(k); k.draw = u; Face(k); k.aim = BowAim(k); yield return null; } k.pose = "aim"; float al = Reach(k, Sin(k.aim), 620); WarnLine(k.x, k.y - 18, k.x + Cos(k.aim) * k.facing * al, k.y - 18 + Sin(k.aim) * al, 10, .36f, Lime); k.tele = .36f; yield return .36f; Loose(k, 700); yield return .5f;
        }
        IEnumerator Order(Knight k) { k.pose = "order"; k.tele = .6f; Sfx("rustle"); fx.Ring(k.x, k.y - 30, 6, 80, .4f, Lime); yield return .45f; k.pose = "aim"; k.aim = -1.35f; for (float t = 0; t < .35f; t += F) { k.draw = Min(1, t / .3f); yield return null; } Loose(k, 1000, 7, true); yield return .2f; Shower(4, 130, .9f); yield return .6f; k.pose = "sit"; k.aim = 0; }
        IEnumerator Herald(Knight k) { yield return Draw_(k, .75f, .34f, 800, 1); Loose(k, 720); yield return .4f; k.pose = "sit"; k.aim = 0; }

        // ================================================================= the last act: the smallest of them, with everything they had
        class Blade_ { public SpriteRenderer pic; public LineRenderer thread; public float x, y, a, k; public bool hot; } Blade_ spear; readonly Blade_[] sickles = new Blade_[4]; float orbit, orbitR = 74, orbitTo = 74, spearK; bool hold_; int turnNo;
        void Sheathe() { orbitTo = 74; hold_ = false; spearK = 0; if (spear != null) spear.hot = false; foreach (var q in sickles) if (q != null) q.hot = false; }
        IEnumerator Alone()
        {
            hittable = false; formT = 99; g.snd.Music(null); Vector2[] at = { new Vector2(midX - 285, GY - 46), new Vector2(midX + 285, GY - 46) }; foreach (var k in new[] { lance, blades }) { Calm(k); k.role = "kneel"; k.pose = "stun"; k.Go(null); } g.cam.focus = new Vector2(midX, GY - 200); g.cam.focusZoom = .96f; bow.Go(Fly(bow, midX, GY - 250, 700, .8f));
            Mood("#5a6a9a", .16f, .8f); spotTo = 1.3f; for (float t = 0; t < .55f; t += F) { foreach (var k in new[] { lance, blades }) { var q = at[k.i]; k.x += (q.x - k.x) * .12f; k.y += (q.y - k.y) * .12f; k.facing = k.i == 0 ? 1 : -1; } yield return null; } foreach (var k in new[] { lance, blades }) { k.x = at[k.i].x; k.y = at[k.i].y; k.pose = "kneel"; k.armed = false; k.vsq += 4; fx.Dust(k.x, GY, 6, look.dust, 160); } Sfx("land", 1.2f, .6f); yield return .25f;
            Arm_(); for (float t = 0; t < .7f; t += F) { float u = Ease(t / .7f); foreach (var q in sickles) q.k = u; spear.k = u; bow.pose = "order"; yield return null; } foreach (var q in sickles) q.k = 1; spear.k = 1; crownTo = 1.35f; Sfx("slash", 1.4f, .8f); Sfx("bossRoar", 1.2f, 1.3f); g.snd.Music(cfg.music); Shake(8, .5f); g.cam.Punch(1); fx.Ring(bow.x, bow.y, 20, 460, .8f, Gold); Mood("#e8c070", .42f, .6f); yield return .6f; g.cam.focus = null; hittable = true; bow.rest = 0; turnNo = 0; Calm(bow);
        }
        void Arm_()
        {
            LineRenderer T(Color c) { var l = Art.Thread(g.actors, .045f, Art.Actor - 1, c); l.positionCount = 8; stage.Add(l.gameObject); return l; } SpriteRenderer P(string art, int o) { var r = Art.Put(g.actors, A_ + art, o); stage.Add(r.gameObject); return r; }
            spear = new Blade_ { pic = P("lance_weapon", Art.Actor + 4), thread = T(lance.sash), x = lance.x, y = lance.y }; for (int i = 0; i < 4; i++) sickles[i] = new Blade_ { pic = P("blades_weapon", Art.Actor + 3), thread = T(blades.sash), x = blades.x, y = blades.y };
        }
        /// The needle hangs level at her side and four sickles go round her, all on her own thread.
        void Carry(float dt)
        {
            if (spear == null || mode == "dying") return; orbitR += (orbitTo - orbitR) * Min(1, dt * 5); orbit += dt * (orbitTo > 90 ? 6.4f : 2.6f) * speedMul; for (int i = 0; i < 4; i++) { var q = sickles[i]; float a = orbit + i * PI / 2; var to = new Vector2(bow.x + Cos(a) * orbitR, Min(GY - 18, bow.y - 10 + Sin(a) * orbitR)); float k = q.k >= 1 ? 1 : .06f; q.x += (to.x - q.x) * k; q.y += (to.y - q.y) * k; q.a = a; if (q.hot && mode == "fight") hits.Add(new Box(q.x - 24, q.y - 24, 48, 48)); }
            if (!hold_) { var to = new Vector2(bow.x + bow.facing * 6, bow.y + 44); float k = spear.k >= 1 ? .25f : .06f; spear.x += (to.x - spear.x) * k; spear.y += (to.y - spear.y) * k; spear.a = Mathf.LerpAngle(spear.a * 57.3f, bow.facing > 0 ? 0 : 180, .2f) / 57.3f; }
        }
        IEnumerator To(float X, float Y, float speed = 1150) { bow.pose = "evade"; Sfx("dash", .7f, 1.4f); fx.Ring(bow.x, bow.y, 6, 60, .25f, Lime); yield return Fly(bow, X, Y, speed, 1); Face(bow); bow.pose = "hover"; }
        float Inner(float X) => Clamp(X, (FloorL() + 5) * 32 + 40, (FloorR() - 4) * 32 - 40);
        IEnumerator Cast(float T)
        {   // the needle points, holds still, goes, and is hauled back on its thread
            hold_ = true; Face(bow); bow.pose = "order"; bow.tele = T; Sfx("rustle"); var from = new Vector2(bow.x, bow.y); var u = Vector2.left; Vector2 e = from; Fx.LineWarning ln = null; for (float t = 0; t < T; t += F) { if (t < T * .4f) { Face(bow); u = (P - from).normalized; e = Tipped(from, u); } else if (ln == null) ln = WarnLine(from.x, from.y, e.x, e.y, 34, T * .6f); float back = 30 * Mathf.Clamp01(t / T); spear.a = Atan2(u.y, u.x); spear.x += (from.x - u.x * back - spear.x) * .3f; spear.y += (from.y - u.y * back - spear.y) * .3f; yield return null; }
            bow.pose = "loosed"; bow.aim = 0; Sfx("thrust", 1.3f, 1.1f); spear.hot = true; float d = (e - from).magnitude; for (float m = 0; m < d; m += 1900 * F) { spear.x = from.x + u.x * m; spear.y = from.y + u.y * m; for (float q = Max(0, m - 120); q <= m; q += 28) hits.Add(new Box(from.x + u.x * q - 15, from.y + u.y * q - 15, 30, 30)); yield return null; } spear.x = e.x; spear.y = e.y; Sfx("clink", 1.2f, .7f); Shake(4, .15f); fx.Spark(e.x, e.y, 12, Gold, 420); fx.Dust(e.x, Min(GY, e.y), 5, look.dust, 160); yield return .08f; spear.hot = false; hold_ = false;
        }
        Vector2 Tipped(Vector2 o, Vector2 u) { var p = o; for (int i = 0; i < 160 && p.y < GY - 10 && p.y > arena.y && p.x > Lo && p.x < Hi && !room.Blocked(p.x - 3, p.y - 3, 6, 6); i++) p += u * 8; return p; }
        IEnumerator Spears()
        {   // left, right, and a breath, and then from straight above
            turnNo++; float s = bow.x < bead.cx ? -1 : 1; for (int i = 0; i < 2; i++) { yield return To(Inner(bead.cx + s * 270), GY - 190 - i * 50); yield return Cast(.55f); s = -s; } yield return .3f; yield return To(Clamp(bead.cx, Lo + 80, Hi - 80), GY - 330); yield return Cast(.8f); for (int d = -1; d < 2; d += 2) Shockwave(spear.x, d, 380, 26, new Opt { color = "#f0d278" }); yield return Spent(.95f);
        }
        IEnumerator Crown()
        {   // the sickles swing out wide and close again, twice. Be close to her, or be far
            turnNo++; yield return To(Clamp(bead.cx + Sgn(bow.x - bead.cx) * 40, Lo + 260, Hi - 300), GY - 150); bow.pose = "salute"; bow.tele = .7f; Sfx("charge"); for (int n = 0; n < 2; n++) { WarnCircle(bow.x, bow.y - 10, 215, .7f); for (float t = 0; t < .7f; t += F) { bow.x = Clamp(bow.x + Clamp(bead.cx - bow.x, -1, 1), Lo + 60, Hi - 60); yield return null; } foreach (var q in sickles) q.hot = true; orbitTo = 225; Sfx("swing", 1.3f, .7f); Sfx("slash"); for (float t = 0; t < 1.05f; t += F) { if (Rnd() < .5f) { var q = sickles[(int)(Rnd() * 3.99f)]; fx.Spark(q.x, q.y, 1, Pale, 120); } bow.x = Clamp(bow.x + Clamp((bead.cx - bow.x) * .02f, -1.4f, 1.4f), Lo + 60, Hi - 60); yield return null; } orbitTo = 74; yield return .4f; foreach (var q in sickles) q.hot = false; } yield return Spent(.9f);
        }
        IEnumerator Downpour()
        {   // she crosses the hall and it rains behind her, a column at a time; then she turns and comes down on her needle
            turnNo++; float s = bead.cx < midX ? -1 : 1, l = (FloorL() + 5) * 32, r = (FloorR() - 4) * 32; yield return To(s < 0 ? l + 40 : r - 40, GY - 340); bow.pose = "aim"; bow.aim = -1.35f; bow.draw = 1; bow.tele = .4f; Sfx("rustle"); yield return .35f; Loose(bow, 1000, 7, true); int n = 0; float fall = (GY - arena.y - 30) / 1150; Sfx("warn"); for (float X = s < 0 ? l + 20 : r - 20; X > l && X < r; X -= s * 74, n++) { if (n % 6 == 4) continue; float t = .75f + n * .085f; marks.Add(new Mark_ { x = X, t = t / speedMul - Min(t / speedMul - .02f, fall * .5f) }); Warn(X - 9, GY - 330, 18, 330, t + fall * .5f * speedMul, Lime); }
            float x0 = bow.x, x1 = s < 0 ? r - 60 : l + 60; bow.pose = "hover"; float T = .6f + n * .085f; for (float t = 0; t < T; t += F) { bow.x = Lerp(x0, x1, t / T); bow.y = GY - 340 + Sin(t * 5) * 12; bow.facing = s < 0 ? 1 : -1; yield return null; } yield return .15f; yield return To(Clamp(bead.cx + s * 60, Lo + 80, Hi - 80), GY - 300, 1300); yield return Cast(.62f); yield return Spent(1.1f);
        }
        IEnumerator Spent(float t) { bow.pose = "winded"; bow.winded = true; bow.draw = 0; float y0 = bow.y; for (float q = 0; q < t; q += F) { bow.y = Lerp(y0, GY - 74, Ease(Min(1, q / .35f))); yield return null; } bow.winded = false; bow.pose = "hover"; Calm(bow); }

        // ================================================================= formations
        void Ready(Knight k, float aim, float T) { k.tele = T; k.aim = aim; if (k.Lance) k.pose = aim > .8f ? "aimdown" : "couch"; else if (k.Bow) { k.pose = "aim"; k.draw = 1; } else k.pose = "cross"; }
        float Broad(Knight k) => k.Lance ? 52 : k.Bow ? 16 : 92;
        IEnumerator Breathe(Knight k, float t) { k.pose = "winded"; k.winded = true; float y0 = k.y, y1 = Max(k.y, GY - 66); for (float s = 0; s < t; s += F) { k.y = y0 + (y1 - y0) * Min(1, s / .4f); if (s < .6f) Apart(k); yield return null; } k.winded = false; }
        IEnumerator Lane(Knight k, float sx, float ex, float y, float T, float speed) { yield return Fly(k, sx, y, 950, 1.2f); sx = k.x; k.facing = ex < sx ? -1 : 1; float Y = k.Bow ? k.y - 18 : k.y; ex = k.Bow ? ex : Clamp(ex, Wall(y, -1), Wall(y, 1)); Ready(k, 0, T); WarnLine(sx, Y, ex, Y, Broad(k), T, k.Bow ? Lime : Amber); yield return T; yield return Rush(k, ex, k.y, speed); yield return Breathe(k, .95f); }
        /// Both sides of Bead at once: the low lane strikes first, the high lane after it.
        IEnumerator[] Pincer(List<Knight> act) { var r = new IEnumerator[act.Count]; int a = Rnd() < .5f ? 0 : 1, s = Rnd() < .5f ? -1 : 1; float c = Clamp(bead.cx, Lo + 260, Hi - 420); r[a] = Lane(act[a], Clamp(c + s * 390, Lo + 40, Hi - 40), Clamp(c - s * 430, Lo + 40, Hi - 40), GY - 34, .9f, 1000); r[1 - a] = Lane(act[1 - a], Clamp(c - s * 390, Lo + 40, Hi - 40), Clamp(c + s * 430, Lo + 40, Hi - 40), GY - 112, 1.7f, 1000); return r; }
        /// Vesk takes him by the hand, swings him round twice and lets go. Then she goes after whoever got out of his way. In the first act the queen adds the last word from her chair.
        IEnumerator[] Fling(List<Knight> act)
        {
            Knight a = lance, z = blades; var r = new IEnumerator[act.Count]; float s = bead.cx < arena.cx ? 1 : -1; var c = new Vector2(Clamp(bead.cx + s * 300, Lo + 160, Hi - 200), GY - 210); bool gone = false, held = false; for (int i = 0; i < act.Count; i++) r[i] = act[i] == a ? Thrown() : act[i] == z ? Thrower() : Third(act[i]); return r;
            IEnumerator Thrower()
            {
                yield return Fly(z, c.x, c.y, 1000, .7f); z.pose = "whirl"; z.whirl = true; Sfx("charge"); for (float t = 0; !held && t < 1; t += F) yield return null; Sfx("whip"); for (float t = 0; !gone && t < 2; t += F) yield return null; z.whirl = false; z.pose = "cross"; Face(z); yield return .2f; float ex = bead.cx, dx = ex - z.x, low = GY - 44; z.tele = .5f; Sfx("charge"); WarnLine(z.x, z.y, ex, low, 92, .5f); yield return .5f; yield return Rush(z, ex, low, 900); fx.Dust(z.x, GY, 6, look.dust, 160);
                if (phase < 2) { bow.Go(Herald(bow)); heraldT = 4; } yield return Breathe(z, 1.05f);
            }
            IEnumerator Thrown()
            {
                yield return Fly(a, c.x - s * 100, c.y, 1000, .75f); held = true; float ang = s > 0 ? PI : 0, T = .95f; a.tele = T; a.linked = true; Fx.LineWarning ln = null; var to = P; for (float t = 0; t < T; t += F) { float k = t / T; if (k < .45f) to = new Vector2(bead.cx, Min(bead.cy, GY - 40)); else ln ??= WarnLine(c.x, c.y, End(c, to).x, End(c, to).y, 56, T * .55f); ang += (.1f + .22f * k) * -s * speedMul; a.pose = "arrow"; a.x = c.x + Cos(ang) * 100; a.y = Min(GY - 34, c.y + Sin(ang) * 100); a.rot = 0; a.linked = false; a.facing = Sin(ang) * -s > 0 ? -1 : 1; a.aim = 0; hits.Add(new Box(a.x - 34, a.y - 34, 68, 68)); yield return null; }
                gone = true; a.x = c.x; a.y = c.y; Clamp_(a); var e = End(c, to); Sfx("throw", 1.4f, .7f); yield return Rush(a, e.x, e.y, 1500); a.pose = "stuck"; a.stuck = e.y > GY - 90; a.aim = 1; Sfx("slam"); Shake(6, .2f); fx.Dust(a.x, Min(GY, a.y + 60), 10, look.dust, 240); fx.Spark(a.x, a.y, 10, Gold, 380); yield return 1.15f; a.stuck = false; yield return Breathe(a, .4f);
            }
            IEnumerator Third(Knight k) { yield return Fly(k, Clamp(bead.cx - s * 330, Lo + 80, Hi - 80), GY - 270, 800, .9f); for (float t = 0; !gone && t < 3; t += F) { Drift(k); yield return null; } yield return .95f; yield return Draw_(k, .6f, .24f, 620, 1); Loose(k, 760); yield return .5f; }
        }
        /// Where a line from `o` through `to` runs into the hall's edge, for a body and not for a point.
        Vector2 End(Vector2 o, Vector2 to) { var u = (to - o).normalized; if (u == Vector2.zero) u = Vector2.left; var p = o; for (int i = 0; i < 200; i++) { var q = p + u * 12; if (q.y > GY - 46 || q.y < arena.y + 70 || q.x < Lo + 40 || q.x > Hi - 40 || room.Blocked(q.x - 18, q.y - 18, 36, 34)) break; p = q; } return p; }
        float tension;
        /// The queen shoots her own knight at Bead. Vesk hauls back the string; he lies along the bow with his lance out in front. In the third act he comes back off the wall.
        IEnumerator[] KingShot(List<Knight> act)
        {
            var r = new IEnumerator[act.Count]; float s = bead.cx < arena.cx ? 1 : -1; var at = new Vector2(Clamp(bead.cx + s * 430, Lo + 150, Wall(GY - 240, 1) - 130), GY - 230); int shots = 1, n = 0; float ang = 0; bool set = false; for (int i = 0; i < act.Count; i++) r[i] = act[i].Bow ? Bow_() : act[i].Lance ? Dart() : Puller(); return r;
            IEnumerator Bow_()
            {
                var k = bow; yield return Fly(k, at.x, at.y, 1000, .8f); at = new Vector2(k.x, k.y); Face(k); k.pose = "aim"; Sfx("grow"); fx.Ring(k.x, k.y, 10, 160, .5f, Gold); for (float t = 0; t < .5f; t += F) { k.bowK = Lerp(1, 2.1f, t / .5f); Face(k); k.aim = BowAim(k); k.draw = .1f; yield return null; } k.bowK = 2.1f; Sfx("charge", 1.3f, .7f); Sfx("rustle", 1.4f, .6f); const float T = 1.05f; k.tele = T; Fx.LineWarning ln = null; set = true;
                for (float t = 0; t < T; t += F) { tension = Mathf.Clamp01(t / (T * .6f)); if (t < T * .5f) { Face(k); k.aim = BowAim(k); } ang = k.facing > 0 ? k.aim : PI - k.aim; if (t >= T * .5f && ln == null) { var e = End(at, at + new Vector2(Cos(ang), Sin(ang)) * 400); ln = WarnLine(at.x, at.y, e.x, e.y, 66, T * .5f); Sfx("warn"); } k.draw = tension; yield return null; }
                n = 1; tension = 0; k.draw = 0; k.pose = "loosed"; k.vsq -= 4; Sfx("whip", 1.6f, .6f); Sfx("thrust", 1.4f, .7f); Shake(8, .3f); g.cam.Kick(Cos(ang) * 9, Sin(ang) * 9); fx.Ring(k.x, k.y, 20, 240, .35f, Gold); for (float t = 0; t < .5f; t += F) { k.bowK = Lerp(2.1f, 1, t / .5f); k.x -= Cos(ang) * 2; yield return null; } k.bowK = 1; if (phase > 2) { yield return .5f; yield return Draw_(k, .6f, .28f, 620, 3); for (int i = -1; i < 2; i++) Loose(k, 640, 7, false, i * .13f); } yield return Breathe(k, 1);
            }
            IEnumerator Dart()
            {
                var k = lance; yield return Fly(k, at.x + s * 60, at.y - 10, 1050, .8f); k.pose = "arrow"; for (float t = 0; n < shots && t < 4; t += F) { float back = 34 + tension * 84; if (set) { k.facing = Cos(ang) < 0 ? -1 : 1; k.aim = k.facing > 0 ? ang : PI - ang; k.aim = Mathf.DeltaAngle(0, k.aim * 57.29578f) / 57.29578f; } var u = set ? new Vector2(Cos(ang), Sin(ang)) : new Vector2(-s, 0); k.x += (at.x - u.x * back - k.x) * .3f; k.y += (at.y - u.y * back - k.y) * .3f; k.pose = "arrow"; k.x += tension > .9f ? Rand(-1.5f, 1.5f) : 0; yield return null; }
                var e = End(at, at + new Vector2(Cos(ang), Sin(ang)) * 400); yield return Rush(k, e.x, e.y, 1750); Bang(k); if (phase > 2) { yield return .12f; Face(k); var q = End(new Vector2(k.x, k.y), new Vector2(bead.cx, Min(bead.cy, GY - 50))); WarnLine(k.x, k.y, q.x, q.y, 56, .55f); k.pose = "couch"; k.tele = .55f; Sfx("charge"); yield return .55f; yield return Rush(k, q.x, q.y, 1300); Bang(k); }
                k.pose = "stuck"; k.stuck = k.y > GY - 100; k.winded = true; yield return 1.35f; k.stuck = false; yield return Breathe(k, .3f);
            }
            void Bang(Knight k) { Sfx("slam", 1.4f, .8f); Shake(10, .4f); g.cam.Kick(Cos(ang) * 8, 6); g.HitStop(.05f); fx.Spark(k.x, k.y, 22, Gold, 520); fx.Dust(k.x, Min(GY, k.y + 50), 12, look.dust, 300); fx.Bits(k.x, k.y, 14, Gold, 380); k.vsq += 7; }
            IEnumerator Puller()
            {
                var k = blades; k.armed = false; yield return Fly(k, at.x + s * 170, at.y, 1000, .8f); for (float t = 0; n < shots && t < 4; t += F) { float back = 132 + tension * 84; var u = set ? new Vector2(Cos(ang), Sin(ang)) : new Vector2(-s, 0); k.facing = u.x < 0 ? -1 : 1; k.pose = "pull"; k.x += (at.x - u.x * back - k.x) * .3f; k.y += (Min(GY - 60, at.y - u.y * back) - k.y) * .3f; Clamp_(k); yield return null; }
                k.vsq += 5; k.armed = true; k.pose = "winded"; yield return .55f; Face(k); yield return Whirl(k);
            }
        }
        /// Arrows fall in columns while a blade runs the floor through them.
        IEnumerator[] Crossfire(List<Knight> act)
        {
            var r = new IEnumerator[act.Count]; int run = Rnd() < .5f ? 0 : 1; float s = bead.cx < arena.cx ? 1 : -1, c = Clamp(bead.cx, Lo + 200, Hi - 300); for (int i = 0; i < act.Count; i++) { var k = act[i]; if (k.Bow) r[i] = Sky(k); else if (k.i == run) r[i] = Lane(k, Clamp(c + s * 460, Lo + 40, Hi - 40), Clamp(c - s * 460, Lo + 40, Hi - 40), GY - 34, 1.15f, 950); else r[i] = After(k); } return r;
            IEnumerator Sky(Knight k) { yield return Fly(k, Clamp(bead.cx - s * 120, Lo + 80, Hi - 80), GY - 340, 800, .9f); k.pose = "aim"; k.aim = -1.35f; k.tele = .5f; for (float t = 0; t < .4f; t += F) { k.draw = Min(1, t / .35f); yield return null; } Loose(k, 1000, 7, true); Shower(7, 120, 1); yield return 1.3f; }
            IEnumerator After(Knight k) { for (float t = 0; t < 2.1f; t += F) { Drift(k); yield return null; } yield return k.Lance ? Dive(k) : Whirl(k); }
        }
        /// A triangle round Bead: three lines cross where she stands, and are struck in turn.
        IEnumerator[] Judgment(List<Knight> act)
        {
            var c = new Vector2(Clamp(bead.cx, Lo + 270, Hi - 460), Clamp(bead.cy, arena.y + 200, GY - 40)); var u = Rnd() < .5f ? new[] { new Vector2(-.82f, -.57f), new Vector2(0, -1), new Vector2(.82f, -.57f) } : new[] { new Vector2(.82f, -.57f), new Vector2(0, -1), new Vector2(-.82f, -.57f) }; var order = new List<Knight>(act); for (int i = order.Count - 1; i > 0; i--) { int j = (int)(Rnd() * (i + 1)) % (i + 1); (order[i], order[j]) = (order[j], order[i]); } var r = new IEnumerator[act.Count]; for (int i = 0; i < act.Count; i++) { int n = order.IndexOf(act[i]) % 3; r[i] = One(act[i], u[n], n); } return r;
            IEnumerator One(Knight k, Vector2 d, int n)
            {
                float low = GY - (k.Lance ? 70 : 46), sx = c.x + d.x * 320, sy = Max(arena.y + 90, c.y + d.y * 300), t = (low - c.y) / Max(.1f, -d.y), ex = c.x - d.x * Max(0, t), T = .95f + n * .34f; yield return Fly(k, sx, sy, 950, 1.1f); if (Abs(ex - k.x) > 6) k.facing = ex < k.x ? -1 : 1; Ready(k, Atan2(low - k.y, Abs(ex - k.x)), T); float yy = k.Bow ? k.y - 18 : k.y; WarnLine(k.x, yy, ex, k.Bow ? GY : low + (k.Lance ? 40 : 0), Broad(k), T, k.Bow ? Lime : Amber); yield return T; yield return Rush(k, ex, low, 1050); if (k.Lance) { k.aim = 1.2f; k.pose = "stuck"; } if (!k.Bow) { Sfx("slam", .7f, 1.2f); Shake(3, .15f); fx.Dust(k.x, GY, 6, look.dust, 150); } yield return .3f; yield return Breathe(k, .8f - n * .15f);
            }
        }
        /// Linked at the hands they become one great pinwheel that hunts overhead and throws rings of blades. When it breaks, all three are spent.
        IEnumerator[] RoyalWheel(List<Knight> act)
        {
            var W = wheel = new Wheel_ { x = Clamp(bead.cx, Lo + 220, Hi - 420), y = GY - 240 }; var r = new IEnumerator[act.Count]; for (int i = 0; i < act.Count; i++) r[i] = Spoke(act[i], i); WarnCircle(W.x, W.y, 140, 1); return r;
            IEnumerator Spoke(Knight k, int i)
            {
                bool lead = i == 0; float At() => W.a + i * TAU / act.Count; if (lead) Sfx("charge", 1.2f, .8f); k.tele = 1; for (float t = 0; t < 1; t += F) { if (lead) W.a += .02f; k.x += (W.x + Cos(At()) * 96 - k.x) * .09f; k.y += (W.y + Sin(At()) * 96 - k.y) * .09f; k.pose = t > .6f ? "whirl" : "salute"; Spun(k, At()); yield return null; }
                float ring = .9f; bool shown = false; for (float t = 0; t < 4.2f; t += 1 / 60f)
                {
                    if (lead)
                    {
                        float step = (.05f + .04f * Min(1, t / .6f)) * speedMul; W.a += step; W.x = Clamp(W.x + Clamp(bead.cx - W.x, -3, 3) * speedMul, Lo + 150, Wall(GY - 200, 1) - 130); ring -= 1 / 60f; if (Rnd() < .4f) Sfx("swing", .3f, .7f);
                        if (ring < .38f && !shown) { shown = true; off = W.a; for (int j = 0; j < 10; j++) if (j % 5 != 0) { float q = off + j * TAU / 10; WarnLine(W.x + Cos(q) * 60, W.y + Sin(q) * 60, W.x + Cos(q) * 250, W.y + Sin(q) * 250, 14, .38f * speedMul); } }
                        if (ring <= 0) { ring = .95f; shown = false; Sfx("throw"); fx.Ring(W.x, W.y, 30, 130, .25f, Gold); for (int j = 0; j < 10; j++) if (j % 5 != 0) { float q = off + j * TAU / 10; Blade(W.x + Cos(q) * 40, W.y + Sin(q) * 40, q, 300, 11, 3, false); } }
                    }
                    k.x = W.x + Cos(At()) * 96; k.y = W.y + Sin(At()) * 96; k.pose = "whirl"; Spun(k, At()); hits.Add(new Box(k.x - 42, k.y - 42, 84, 84)); yield return null;
                }
                k.rot = 0; k.linked = false; W.spent = true; Face(k); float d = .4f + i * .45f; k.pose = "hover"; Clamp_(k); yield return d; Face(k); float tx = bead.cx, low = GY - (k.Lance ? 70 : 46); Ready(k, Atan2(low - k.y, Abs(tx - k.x)), .5f); WarnLine(k.x, k.Bow ? k.y - 18 : k.y, tx, k.Bow ? GY : low + (k.Lance ? 40 : 0), Broad(k), .5f, k.Bow ? Lime : Amber); yield return .5f; yield return Rush(k, tx, low, 1100);
                Sfx("slam"); Shake(5, .2f); k.stun = true; k.pose = "stun"; Say(k); for (float t = 0; t < .3f; t += 1 / 60f) { k.y += (GY - 40 - k.y) * .3f; Apart(k, 1.6f); yield return null; } k.y = GY - 40; fx.Dust(k.x, GY, 8, look.dust, 160); yield return 1.7f - i * .3f; k.stun = false;
            }
        }
        float off; void Spun(Knight k, float a) { k.facing = -1; k.linked = true; k.rot = a + PI / 2; } void Say(Knight k) { fx.Spark(k.x, k.y - 40, 10, Pale, 280); fx.Fluff(k.x, k.y, 6, Palette.Cotton, 200); }

        /// Struck hard in a short time, a knight drops out of the air and kneels: free hits.
        IEnumerator Reel(Knight k)
        {
            Calm(k); k.stun = true; k.pose = "stun"; Sfx("bossHit", 1.3f); Say(k); g.HitStop(.08f); Shake(5, .2f); float v = -120; for (float t = 0; t < 1.6f && k.y < GY - 40; t += 1 / 60f) { v += 1600 / 60f; k.y = Min(GY - 40, k.y + v / 60); k.rot = Sin(t * 20) * .25f; yield return null; } k.y = GY - 40; k.rot = 0; k.vsq += 5; fx.Dust(k.x, GY, 8, look.dust, 160); Sfx("land"); yield return 1.4f; k.stun = false; k.pose = "hover"; k.rest = .2f; k.turnN += 2; Sfx("buzz", .7f); yield return Fly(k, k.x, k.y - 110, 500, .5f);
        }

        // ================================================================= the puppets. Each part hangs from the one before it; tiles, waist at (0, -.2), y up, facing left.
        const float Up = .72f, Fo = .72f, Th = .95f, Sh = 1.42f; static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        static void Hang(Knight k)
        {   // the order in the rig is the order of drawing; names repeat, far side first
            var seen = new Dictionary<string, int>(); foreach (Transform t in k.rig.root) { string n = t.name.Substring(A_.Length); if (n.StartsWith(k.kind + "_")) n = n.Substring(k.kind.Length + 1); if (n == "wing2") n = "hind"; seen.TryGetValue(n, out var c); seen[n] = c + 1; k.part[n + (c > 0 ? c + 1 + "" : "")] = t; }
        }
        static void Put(Knight k, string n, Vector2 p, float r) { if (k.part.TryGetValue(n, out var t)) { t.localPosition = p; t.localRotation = Quaternion.Euler(0, 0, r); } }
        static void Size(Knight k, string n, float sx, float sy) { if (k.part.TryGetValue(n, out var t)) t.localScale = new Vector3(sx, sy, 1); } static void Show(Knight k, string n, bool on) { if (k.part.TryGetValue(n, out var t)) t.GetComponent<SpriteRenderer>().enabled = on; }
        float renderA; public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); } float ShownAt() { float b0 = b.x, p0 = px; px = 0; b.x = 1; float a = Shown(renderA).x; px = p0; b.x = b0; return a; }
        protected override void Draw(float dt)
        {
            if (K.Length == 0) return; float a = ShownAt(); float sway = Sin(age * .9f) * .5f + tilt; throne.position = new Vector3(midX / 32, -throneY / 32); if (fallen > 1) sway = 4; else if (fallen == 1) sway = tilt; throne.localRotation = Quaternion.Euler(0, 0, sway); Hall(dt); for (int i = 0; i < cords.Length; i++) { bool cut = tiltTo != 0 && i > 0 || fallen > 0; var t = cords[i].transform; var foot = throne.TransformPoint((i * 2 - 1) * 2.25f, .3f, 0); var top = new Vector3(throne.position.x + (i * 2 - 1) * 2.25f, U.W(0, arena.y - 30).y, 0); t.position = cut ? top : foot; t.localRotation = Quaternion.Euler(0, 0, cut ? 180 + Sin(age * 1.3f) * 3 : Mathf.Atan2(foot.x - top.x, top.y - foot.y) * Mathf.Rad2Deg); t.localScale = new Vector3(1, cut ? .55f : 1, 1); }
            rimA = Mathf.MoveTowards(rimA, wheel != null && !wheel.spent ? .6f : 0, dt * 1.6f); rim.enabled = rimA > .01f; if (rim.enabled) { if (wheel != null) rim.transform.position = U.W(wheel.x, wheel.y); rim.transform.localRotation = Quaternion.Euler(0, 0, -age * 520); rim.color = Color.white.A(rimA); }
            foreach (var k in K) Draw(k, Lerp(k.px, k.x, a), Lerp(k.py, k.y, a), Mathf.LerpAngle(k.prot * Mathf.Rad2Deg, k.rot * Mathf.Rad2Deg, a), dt); for (int i = spinning.Count - 1; i >= 0; i--) { var (s, t) = spinning[i]; if (s.dead || !t) spinning.RemoveAt(i); else t.localRotation = Quaternion.Euler(0, 0, s.age * -1100); }
        }
        void Draw(Knight k, float X, float Y, float R, float dt)
        {
            bool there = k.role != "away"; if (k.node.gameObject.activeSelf != there) k.node.gameObject.SetActive(there); if (!there) { k.wake.positionCount = 0; return; }
            if (k.role == "bench" && mode != "dying") { var s = throne.TransformPoint((k.seatX - throne.position.x * 32) / 32, (seatLine - k.seatY) / 32 , 0); if (tiltTo != 0) { X = s.x * 32; } }
            k.node.position = U.W(X, Y); k.turn = Mathf.MoveTowards(k.turn, -k.facing, dt * 12); float fl = Abs(k.turn) < .2f ? .2f * (k.turn < 0 ? -1 : 1) : k.turn; if (mode == "dying") k.node.position += new Vector3(U.Rand(-.05f, .05f), 0, 0); if (k.tele > 0 && k.pose is "couch" or "aimdown" or "cross" or "up") k.node.position += new Vector3(Sin(age * 70) * .025f, 0, 0);
            if (k.whirl) { float c = Mathf.Cos(age * 34); fl = Abs(c) < .25f ? .25f * (c < 0 ? -1 : 1) : c; } k.flip.localScale = new Vector3(fl * (1 + k.sq) * k.size, (1 - k.sq) * k.size, 1); k.flip.localRotation = Quaternion.Euler(0, 0, -R); k.rig.Paint(k.flash > 0 ? Art.Flash : null); if (k.role == "kneel" != k.dim < 1) { k.dim = k.role == "kneel" ? .5f : 1; k.rig.Tint(k.dim < 1 ? new Color(.52f, .5f, .62f) : Color.white); }
            var z = k.pz; float T = age + k.i * 2.3f, lean = z[0] + (k.pose == "hover" ? Sin(T * 2.2f) * 2 : 0), wing = z[14], hgt = Max(.3f, (GY - Y) / 32 / S / k.size - .2f); bool upright = !k.linked; if (!upright) hgt = 99; Vector2 W0 = new Vector2(0, -.2f + Sin(T * 3) * .02f); Vector2 Tor(float x, float y) => Rot(new Vector2(x, y), lean) + W0; float aimDeg = k.aim * Mathf.Rad2Deg; if (k.Lance && k.pose is "run" or "arrow") lean = z[0] + aimDeg * .8f;
            Put(k, "torso", W0, lean); float nod = z[1] + Sin(T * 1.7f) * 1.5f; var nape = Tor(-.06f, 1.64f); Put(k, "head", nape, lean + nod); Put(k, "eyes.glow", nape, lean + nod); Size(k, "head", 1.1f, 1.1f); Size(k, "eyes.glow", 1.1f, 1.1f); Vector2 Crest(float x, float y) => nape + Rot(new Vector2(x, y), lean + nod); float str = z[13] * .35f;
            if (k.Lance) Put(k, "plume", Crest(.02f, 1.42f), lean + nod - str * .6f + Sin(T * 2.6f) * 3); else if (k.Bow) { Put(k, "plume", Crest(.02f, .35f), lean + nod + Sin(T * 1.8f) * 1.5f); Size(k, "plume", crown, crown); Show(k, "plume", crown > .03f); } else { Put(k, "plume", Crest(.22f, .62f), lean + nod - 4 + Sin(T * 2) * 2); Put(k, "plume2", Crest(-.16f, .66f), lean + nod + 12 + Sin(T * 2 + 1) * 2); }
            // the lamp behind the mask
            var eye = k.part["eyes.glow"].GetComponent<SpriteRenderer>(); bool shut = mode is "dormant" or "dying"; eye.color = Color.white.A(shut ? 0 : k.stun ? .25f + .2f * Sin(T * 9) : k.winded ? .5f : k.tele > 0 ? 1 : .85f); if (k.flash > 0) eye.sharedMaterial = Art.Unlit; k.lamp.intensity = shut ? .06f : k.tele > 0 ? .85f : k.stun ? .12f : .35f;
            // what hangs behind: cape or gown, and the abdomen; both fold up when she is low
            float cp = z[13] + lean * .3f + Sin(T * 2) * 2.5f + (k.strike || k.pose == "plunge" ? Sin(T * 28) * 3 : 0), clen = k.Bow ? 3.3f : k.Lance ? 3.1f : 3.3f; var cAt = k.Bow ? W0 : Tor(.16f, 1.12f); float room_ = hgt + (k.Bow ? 0 : cAt.y - W0.y), drop = clen * Mathf.Cos(Mathf.Clamp(cp, -88, 180) * Mathf.Deg2Rad); if (k.role == "bench") { room_ = Min(room_, k.Bow ? 1.6f : 2.4f); } Put(k, "cape", cAt, cp); float cy_ = drop > room_ ? Max(.3f, room_ / drop) : 1; Size(k, "cape", 1 + (1 - cy_) * .22f, cy_);
            float by = z[12] + 24 + lean * .3f + Sin(T * 2.4f) * 2.5f; if (hgt < 2.35f) by = Max(by, Mathf.Acos(Mathf.Clamp01(hgt / 2.35f)) * Mathf.Rad2Deg); if (k.role == "bench") by = 62; Put(k, "belly", W0 + new Vector2(.08f, .02f), by); Size(k, "belly", .84f, .84f);
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "" : "2"; bool near = i == 1; float t1 = z[near ? 8 : 10], t2 = z[near ? 9 : 11]; if (k.pose == "hover") { t1 += Sin(T * 2.6f + i) * 4; t2 += Sin(T * 2.6f + i + 1) * 5; } if (k.role != "bench") for (int n = 0; n < 9; n++) { float kn = Th * Mathf.Cos(t1 * Mathf.Deg2Rad), ft = kn + Sh * Mathf.Cos((t1 - t2) * Mathf.Deg2Rad); if (ft <= hgt && kn <= hgt - .1f) break; t1 = Mathf.Lerp(t1, t1 < -40 ? -88 : 88, .16f); t2 = Mathf.Lerp(t2, t1 < -40 ? 0 : 150, .16f); } var hip = W0 + new Vector2(near ? -.04f : .08f, .04f); Put(k, "thigh" + s, hip, -t1); Put(k, "shin" + s, hip + Rot(Vector2.down * Th, -t1), -t1 + t2); }
            // arms: hands go to where the pose wants them
            Vector2 sn = Tor(.1f, .98f), sf = Tor(-.24f, 1); Vector2 hn = W0 + new Vector2(-z[2], z[3]), hf = W0 + new Vector2(-z[4], z[5]); float wn = z[6], wf = z[7];
            if (k.Lance) { if (k.pose is "run" or "arrow" or "couch" or "aimdown" or "plunge" or "stuck") { wn = k.pose == "stuck" ? 84 : aimDeg; var o = k.pose is "run" or "arrow" ? Rot(new Vector2(-.35f, 0), aimDeg) : default; if (k.pose is "run" or "arrow") hn = W0 + new Vector2(0, .36f) + o; } }
            if (k.Bow && k.pose is "aim" or "evade") { var dir = Rot(Vector2.left, aimDeg); hf = sf + dir * 1.38f; hn = hf - dir * (.95f + k.draw * .62f); wf = aimDeg; } else if (k.Bow && k.pose == "loosed") { var dir = Rot(Vector2.left, aimDeg); hf = sf + dir * 1.38f; hn = sn - dir * .7f + Vector2.up * .1f; wf = aimDeg; }
            Arm(k, "2", sn, ref hn); Arm(k, "", sf, ref hf);
            if (k.Bow) { Put(k, "weapon", hf, wf); Size(k, "weapon", k.bowK, k.bowK); Show(k, "weapon", k.armed && phase < 4); bool nock = k.draw > .02f && !shut && k.bowK < 1.05f && phase < 4; Show(k, "arrow", nock); Put(k, "arrow", hn, wf); var w = k.part["weapon"]; Vector3 T0 = w.TransformPoint(.98f, 1.62f, 0), T1 = w.TransformPoint(.98f, -1.62f, 0); k.cord.enabled = k.armed && phase < 4; if (k.bowK > 1.05f) { var u = k.flip.TransformDirection(Rot(Vector2.right, aimDeg)); k.cord.SetPosition(0, T0); k.cord.SetPosition(1, (T0 + T1) / 2 + u * (.4f + tension * 2.9f)); k.cord.widthMultiplier = .1f; } if (k.bowK > 1.05f) { k.cord.SetPosition(2, T1); } else { k.cord.widthMultiplier = .056f; k.cord.SetPosition(0, T0); k.cord.SetPosition(1, nock ? k.flip.TransformPoint(hn * S) : (T0 + T1) / 2); k.cord.SetPosition(2, T1); } }
            else { float len = k.Lance ? 4.08f : 2.94f; float Fit(Vector2 h, float r) { float dn = Mathf.Sin(r * Mathf.Deg2Rad), rm = hgt + (h.y - W0.y) + (k.pose is "stuck" or "plunge" ? .35f : -.05f); return dn < .03f || !upright ? 1 : Mathf.Clamp(rm / (len * dn), .42f, 1); } if (k.Lance) { Put(k, "weapon", hn, wn); Size(k, "weapon", Fit(hn, wn), 1); } else { Put(k, "weapon2", hn, wn); Size(k, "weapon2", Fit(hn, wn), 1); Put(k, "weapon", hf, wf); Size(k, "weapon", Fit(hf, wf), 1); Show(k, "weapon", k.armed); Show(k, "weapon2", k.armed); } }
            // organza: a blur in the air, folded flat when she sits or falls
            k.flap += dt * 46; for (int i = 0; i < 4; i++) { bool near = i > 1, hind = i % 2 == 0; float bt = Sin(k.flap + (hind ? 1 : 0) + (near ? 0 : .5f)) * 17 * wing, r0 = Mathf.Lerp(hind ? -62 : -50, hind ? 14 : 48, wing) + (near ? 0 : 9); Put(k, (hind ? "hind" : "wing") + (near ? "2" : ""), Tor(near ? .34f : .28f, .92f), r0 + bt + lean * .7f); }
            if (k.smear) { k.smear.enabled = k.whirl; k.smear.transform.localRotation = Quaternion.Euler(0, 0, -age * 1300); k.smear.color = Color.white.A(.8f); } k.wake.positionCount = k.path.Count < 2 ? 0 : k.path.Count; for (int i = 0; i < k.wake.positionCount; i++) k.wake.SetPosition(i, k.path[i]);
        }
        /// Carpet, banners, floors of comb, the horn, and in the last act what she carries.
        void Hall(float dt)
        {
            if (dt <= 0) return; float gy = -(GY + 1) / 32; carpet.SetPosition(0, new Vector3((fresh ? midX - 34 : midX + (carpetX < midX ? 120 : -120)) / 32, gy)); carpet.SetPosition(1, new Vector3(carpetX / 32, gy)); roll.enabled = rollR > .03f && (fresh || mode == "intro") && !Met; float rr = .3f + .62f * rollR; roll.transform.localScale = Vector3.one * rr; roll.transform.position = new Vector3(carpetX / 32, -GY / 32 + .78f * rr); roll.transform.localRotation = Quaternion.Euler(0, 0, carpetX * 1.4f);
            for (int i = 0; i < 3; i++) { unfurl[i] = Mathf.MoveTowards(unfurl[i], unfurlTo[i], dt * 3.2f); banners[i].transform.localScale = new Vector3(.86f, .86f * (unfurl[i] < 1 ? unfurl[i] : 1 + .012f * Sin(age * 1.7f + i)), 1); banners[i].transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 1.1f + i * 1.9f) * 1.2f); }
            crownV += ((crownTo - crown) * 320 - crownV * 15) * Mathf.Min(dt, .03f); crown = Mathf.Max(0, crown + crownV * Mathf.Min(dt, .03f)); spot.intensity += (spotTo - spot.intensity) * U.Damp(5, dt); spot.transform.position = phase > 3 ? U.W(bow.x, bow.y) : U.W(midX, throneY - 70);
            horn.enabled = hornK > .5f && bow.pose == "horn"; if (horn.enabled) { float f = bow.flip.localScale.x > 0 ? 1 : -1; horn.transform.position = bow.flip.TransformPoint(-.42f, 1.62f, 0); horn.transform.localScale = new Vector3(f, 1, 1) * (1 + .05f * Sin(age * 50)); horn.transform.localRotation = Quaternion.Euler(0, 0, f * -24); }
            if (combK >= 0) { combK = Mathf.Min(1, combK + dt * 1.15f); float e = 1 - (1 - combK) * (1 - combK) * (1 - combK); for (int s = 0; s < 2; s++) { float X = (s == 0 ? combL : combR) + 2.5f, Y = Mathf.Lerp(-arena.y / 32 + 4, -combY, e) + (combK < 1 ? 0 : Sin(age * 1.4f + s) * .015f); combs[s].transform.position = new Vector3(X, Y); for (int j = 0; j < 2; j++) combCords[s * 2 + j].transform.position = new Vector3(X + (j * 2 - 1) * 2.1f, Y - .2f); } }
            if (spear == null) return; void Pic(Blade_ q, float rot, float k, bool flipY, float along) { var t = q.pic.transform; t.localScale = new Vector3(k, flipY ? -k : k, 1); t.localRotation = Quaternion.Euler(0, 0, rot); t.position = (Vector3)U.W(q.x, q.y) + t.right * along; var h0 = bow.part["torso"].TransformPoint(0, .9f, 0); for (int i = 0; i < 8; i++) { float u = i / 7f; q.thread.SetPosition(i, Vector3.Lerp(h0, t.position, u) + Vector3.down * Sin(u * PI) * .25f); } bool on = mode != "dying"; q.pic.enabled = q.thread.enabled = on; }
            Pic(spear, 180 - spear.a * 57.29578f, .84f, Cos(spear.a) > 0, hold_ ? spear.hot ? 3.3f : 1.7f : -.4f); foreach (var q in sickles) Pic(q, -q.a * 57.29578f - 90, .52f + (q.hot ? .16f : 0), false, 0);
        }
        static void Arm(Knight k, string s, Vector2 sh, ref Vector2 to)
        {
            var d = to - sh; float L = Mathf.Clamp(d.magnitude, .12f, Up + Fo - .01f); if (d.sqrMagnitude < 1e-4f) d = Vector2.down; d = d.normalized * L; to = sh + d; float ang = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg, q = Mathf.Acos(Mathf.Clamp((Up * Up + L * L - Fo * Fo) / (2 * Up * L), -1, 1)) * Mathf.Rad2Deg, r1 = ang + q; var el = sh + Rot(Vector2.down * Up, r1); var e = to - el; Put(k, "upper" + s, sh, r1); Put(k, "fore" + s, el, Mathf.Atan2(e.x, -e.y) * Mathf.Rad2Deg);
        }
    }
}
