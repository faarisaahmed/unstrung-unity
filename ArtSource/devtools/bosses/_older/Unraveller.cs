using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Unraveller, End of Every Thread. It does not weave; it snips, unpicks and undoes. The blades of its shears are the Void Thread, which is not there,
    /// and so can cut anything. As it is beaten its hoop snaps, its mask breaks, and at last it takes the floor apart.
    [BossId("unraveller")]
    public class Unraveller : Boss
    {
        const float DEG = 57.29578f; const string N = "boss/unraveller."; static readonly Color Pale = new Color(.94f, .8f, 1), Vio = new Color(.82f, .48f, 1), Ink = new Color(.02f, .01f, .04f), Lilac = new Color(.98f, .92f, 1);

        // ================================================================= poses. Forward is +x, angles run downward: arm, reach, blade, how far the shears are open, dip, the other hand (0 hangs, 1 forward, 1.3 overhead), hunch, lean
        readonly struct Pose { public readonly float arm, reach, blade, open, dip, armB, hunch, lean; public Pose(float arm = .75f, float reach = .35f, float blade = .1f, float open = .06f, float dip = 0, float armB = 0, float hunch = 0, float lean = 0) { this.arm = arm; this.reach = reach; this.blade = blade; this.open = open; this.dip = dip; this.armB = armB; this.hunch = hunch; this.lean = lean; }
            public static Pose Mix(Pose a, Pose b, float k) { float L(float x, float y) => x + (y - x) * k; return new Pose(L(a.arm, b.arm), L(a.reach, b.reach), L(a.blade, b.blade), L(a.open, b.open), L(a.dip, b.dip), L(a.armB, b.armB), L(a.hunch, b.hunch), L(a.lean, b.lean)); } }
        static readonly Dictionary<string, Pose> Poses = new Dictionary<string, Pose> {
            ["rest"] = new Pose(.75f), ["sleep"] = new Pose(-.4f, .3f, 1.5f, 0, 26, .55f, .95f, .12f),
            ["lowWind"] = new Pose(.75f, .2f, -.12f, 1, 46, .2f, .2f, -.12f), ["low"] = new Pose(.5f, 1, .22f, 0, 52, .1f, .25f, .3f), ["highWind"] = new Pose(-.9f, .3f, -.75f, 1, 0, .3f, 0, -.22f), ["high"] = new Pose(-.25f, 1, -.18f, 0, 0, 0, 0, .14f),
            ["overhead"] = new Pose(-1.1f, .9f, -2f, 1, -8, .6f, 0, -.34f), ["chop"] = new Pose(.35f, 1, .55f, 0, 30, .1f, .2f, .4f), ["stuck"] = new Pose(.15f, .8f, 1.1f, .05f, 40, .3f, .7f, .3f),
            ["midWind"] = new Pose(-.35f, .15f, -.12f, 1, 0, .3f, 0, -.16f), ["mid"] = new Pose(.1f, 1, .05f, 0, 0, .1f, .1f, .24f), ["plungeWind"] = new Pose(1.7f, .5f, 1.57f, .9f, 0, .6f, .3f), ["plunge"] = new Pose(1.65f, 1, 1.57f, 0, 0, 1.3f), ["planted"] = new Pose(1.2f, .4f, 1.5f, .04f, 34, .35f, .85f, .22f),
            ["rip"] = new Pose(-1.35f, 1, -1.57f, 0, 0, .2f, 0, -.16f), ["needle"] = new Pose(.55f, .3f, .22f, .25f, 0, 1, 0, -.1f), ["throw"] = new Pose(.7f, .2f, .22f, .1f, 0, 1.28f, 0, -.28f), ["cast"] = new Pose(.8f, .2f, .25f, .1f, 6, 1, .1f, .32f), ["limp"] = new Pose(1.1f, .5f, -.03f, .4f, 58, .12f, 1, .34f), ["reap"] = new Pose(-.3f, .9f, -.55f, 1, 0, 1.3f, 0, -.1f), ["raise"] = new Pose(-.95f, .9f, -1.35f, 1, 0, 1.3f, 0, -.18f) };

        // ================================================================= the puppet, which its hollow copies wear too
        // Points are forward-facing game pixels from its feet, y down. The parts are named by their place in the rig (see art-41-unraveller.js)
        class Puppet
        {
            const int COUNT = 28; const float ARM = 98, HEAD = .9f; static readonly int[] Order = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 14, 13, 15, 21, 24, 25, 26, 27, 27, 27, 28, 29, 22, 23, 30, 31, 32, 34, 33 };
            public readonly Rig rig; readonly Transform[] part = new Transform[COUNT]; readonly SpriteRenderer[] ink = new SpriteRenderer[COUNT]; public Pose P = Poses["rest"], T = Poses["rest"]; public string pose = "rest"; string hand = "hand"; bool cut, ready; public Color tint = Color.white;
            public float solid = 1, eye = 1, gap = 10, brk, spin, snap, heat, age, dying, lookX, lookY; public int broken = 1; public bool plucks, stuck, hit; public float plantX = 240; public Vector2 HandB, Eye, Hem, Head, Shoulder, Elbow, HandF; public readonly Vector2[] back = new Vector2[10];
            readonly Strip coat; readonly Ribbon[] legs; float elF = 1, elB = 1; Vector2 org; bool stood;
            public Puppet(Rig r)
            {
                rig = r; if (r == null || r.root.childCount < COUNT) return; for (int k = 0; k < COUNT; k++) { part[k] = r.root.GetChild(k); ink[k] = part[k].GetComponent<SpriteRenderer>(); ink[k].sortingOrder = Order[k]; } age = U.Rand(0, 9);
                coat = new Strip(r.root, N + "coat1", 10, 20); legs = new[] { new Ribbon(r.root, "back0", 9, -34, -1.1f), new Ribbon(r.root, "back1", 10, 24, .95f), new Ribbon(r.root, "back0", 11, 4, .2f), new Ribbon(r.root, "rib2", 16, -22, -.55f), new Ribbon(r.root, "rib1", 17, 12, .55f), new Ribbon(r.root, "rib3", 18, -6, -.14f), new Ribbon(r.root, "rib0", 19, 24, 1) }; ready = true;
            }
            public void To(string p) { pose = p; T = Poses[p]; } public void Snap() { P = Pose.Mix(P, new Pose(P.arm, P.reach, P.blade, 0, P.dip, P.armB, P.hunch, P.lean), 1); snap = 1; }
            public void Step(float dt, float rate = 14) => P = Pose.Mix(P, T, 1 - Mathf.Exp(-dt * rate));
            void Put(int k, Vector2 q, float deg, float sx = 1, float sy = 1) { var t = part[k]; t.localPosition = new Vector3(-q.x / 32, -q.y / 32, 0); t.localRotation = Quaternion.Euler(0, 0, deg); t.localScale = new Vector3(sx, sy, 1); }
            void Show(int k, bool on, float a = 1) { var r = ink[k]; if (r.enabled != on) r.enabled = on; if (on) r.color = new Color(tint.r, tint.g, tint.b, tint.a * a); }
            static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            /// Two long bones from s to h. The elbow goes to whichever side points the forearm nearest to `want`, and swings over rather than jumping.
            Vector2 Bones(int up, int fore, Vector2 s, Vector2 h, float want, ref float side, float dt, out float aim)
            {
                var d = h - s; float len = Mathf.Max(12, d.magnitude), L = Mathf.Max(ARM, len / 2 + .5f), an = Mathf.Atan2(d.y, d.x), b = Mathf.Acos(Mathf.Clamp01(len / 2 / L)); float Fit(float q) { var f = h - (s + Dir(an + b * q) * L); return Mathf.Cos(Mathf.Atan2(f.y, f.x) - want); }
                float to = Fit(1) + (side > 0 ? .12f : -.12f) > Fit(-1) ? 1 : -1; side += (to - side) * U.Damp(16, dt); var e = s + Dir(an + b * side) * L; e.y = Mathf.Min(e.y, Mathf.Max(gap - 12, s.y)); var u = e - s; var v = h - e; aim = Mathf.Atan2(v.y, v.x); Put(up, s, Mathf.Atan2(u.y, u.x) * DEG + 180, u.magnitude / ARM, -1); Put(fore, e, aim * DEG + 180, v.magnitude / ARM, -1); return e;
            }

            public void Draw(float dt)
            {
                if (!ready) return; age += dt; float t = age, fallen = Mathf.Clamp01(dying * dying * 1.1f), lean = P.lean * .35f + fallen * .22f, br = Mathf.Sin(t * 1.6f) * 3 * (1 - fallen), c = Mathf.Cos(lean), s = Mathf.Sin(lean), hu = P.hunch + fallen * .5f; snap = Mathf.MoveTowards(snap, 0, dt * 5); heat += ((plucks || pose is "raise" or "overhead" or "plungeWind" or "midWind" or "lowWind" or "highWind" ? 1 : 0) - heat) * U.Damp(9, dt); spin += dt * (6 + heat * 150) * (1 - fallen);
                // everything leans from the feet; forward is +x
                Vector2 B(float X, float Y) { Y += 20; return new Vector2(X * c - Y * s, X * s + Y * c - 20 + P.dip + br + fallen * 50); } Vector2 Up(Vector2 q, float r) { q.y = Mathf.Min(q.y, gap - r); return q; }
                // the back: from the shoulders over the hump and down to the waist
                var waist = B(-14, -132); waist.y += br * -.6f; var top = B(18 + hu * 22, -256 + hu * 34); var mid = B(-27 - hu * 4, -200 + hu * 16 - br); var ctl = 2 * mid - (top + waist) / 2; for (int i = 0; i < back.Length; i++) { float u = i / (back.Length - 1f) * 1.16f, v = 1 - u; back[i] = Up(top * (v * v) + ctl * (2 * u * v) + waist * (u * u), 14); } coat.Copy(back); coat.Wear(N + "coat" + Mathf.Clamp(broken, 1, 3), hit); coat.Draw(tint); Hem = waist; Show(12, broken > 2, (.5f + .3f * Mathf.Sin(t * 3)) * (1 - fallen)); Put(12, back[5], 0);
                // the head hangs from the front of it
                float nod = lean * 28 + hu * 19 + lookY * 7 - heat * 4 + fallen * 22, nr = nod / DEG; var neck = Up(B(47 + lookX * 4, -249) + new Vector2(hu * 14, hu * 46), 34); Vector2 H(float X, float Y) => neck + new Vector2(X * Mathf.Cos(nr) - Y * Mathf.Sin(nr), X * Mathf.Sin(nr) + Y * Mathf.Cos(nr)) * HEAD; Put(13, neck, nod, HEAD, HEAD); Show(13, true); Head = H(-4, -20);
                var m = H(9 + lookX * 1.5f, -20 + lookY * 2); float face = nod; if (fallen > 0) { m += new Vector2(fallen * 30, fallen * 60); m.y = Mathf.Min(gap - 18, m.y); face += fallen * 62; } for (int k = 14; k <= 19; k++) Put(k, m, face, HEAD, HEAD); part[14].localRotation = Quaternion.Euler(0, 0, face + Mathf.Sin(t * 9) * 4); float puls = .75f + .25f * Mathf.Sin(t * 7); Show(14, broken > 2); Show(15, broken > 2, eye * puls); Show(16, broken == 1); Show(17, broken == 2); Show(18, broken > 2); Show(19, eye > .02f, eye * (.55f + heat * .45f)); Show(20, eye > .02f, eye);
                float fr = face / DEG; var sl = new Vector2(lookX * 1.8f, -9 + lookY * 6) * HEAD; Eye = m + new Vector2(sl.x * Mathf.Cos(fr) - sl.y * Mathf.Sin(fr), sl.x * Mathf.Sin(fr) + sl.y * Mathf.Cos(fr)); Put(20, Eye, face, HEAD * (1 + heat * .3f), HEAD * (1 + heat * .5f));
                // the hoop, a little way behind and touching nothing
                var ho = B(-32, -264) + new Vector2(-hu * 4, hu * 14 - fallen * 50); float drop = Mathf.Max(0, Mathf.Min(gap - 74 - ho.y, fallen * 260)), wob = Mathf.Sin(t * 1.1f) * 3 + Mathf.Sin(spin / DEG) * 5 * heat, o = brk * (1 + .1f * Mathf.Sin(t * 1.7f)); var hd = ho + new Vector2(0, drop);
                Put(0, ho, 0, 1 + heat * .12f, 1 + heat * .12f); Show(0, eye > .02f && fallen < 1, eye * (.5f + heat * .4f) * (1 - fallen)); Put(1, ho, spin * .3f); Show(1, broken > 2, (.55f + .2f * Mathf.Sin(t * 5)) * (1 - fallen)); Show(2, broken == 1); Put(2, hd, wob - spin * .25f); Show(3, broken == 2); Show(4, broken == 2); Put(3, hd + new Vector2(o * 9, o * 3), wob + o * 7); Put(4, hd + new Vector2(-o * 14, o * 16), -wob - o * 13);
                for (int i = 0; i < 4; i++) { Show(5 + i, broken > 2); float a = i * 90 + spin * .5f + t * 9, q = 7 + 5 * Mathf.Sin(t * 1.3f + i * 2) + brk * 6; Put(5 + i, ho + new Vector2(-Mathf.Cos(a / DEG) * q, -Mathf.Sin(a / DEG) * q + drop * (.8f + .1f * i)), a + i * 47); }
                // the far arm, all fingers
                float bk = Mathf.Min(1, P.armB), ov = Mathf.Clamp((P.armB - 1) / .3f, 0, 1.2f), fl = plucks ? Mathf.Sin(t * 24) * 7 : 0; var sb = B(-20 + hu * 16, -238 + hu * 22); HandB = Up(B(Mathf.Lerp(Mathf.Lerp(-78, 122, bk), 50, ov), Mathf.Lerp(Mathf.Lerp(-70, -190, bk), -360, ov) + fl) + new Vector2(Mathf.Sin(t * 1.3f) * 3, Mathf.Sin(t * 1.9f) * 3), 30); Bones(9, 10, sb, HandB, bk > .5f ? -.3f : 1.9f, ref elB, dt, out float ab); Put(11, HandB, ab * DEG + 180, 1, -1); string want = plucks || pose is "throw" ? "pluck" : "hand"; if (want != hand) { hand = want; ink[11].sprite = Art.Get(N + want); }
                // the near arm, and the shears it has instead of a hand
                float ea = P.arm + .55f, rl = 50 + 50 * P.reach; HandF = B(38, -200) + Dir(ea) * 55 + Dir(P.arm) * rl; var bd = Dir(P.blade); if (stuck) HandF = new Vector2(plantX, gap + 4) - bd * 142; else if ((P.dip > 40 || fallen > 0) && HandF.y > gap - 42 + fallen * 24) HandF.y = gap - 42 + fallen * 24; Shoulder = Up(B(16 + hu * 20, -238 + hu * 30), 20); Elbow = Bones(22, 21, Shoulder, HandF, P.blade, ref elF, dt, out float af);
                float turn = Mathf.DeltaAngle(P.blade * DEG, af * DEG), grip = P.blade * DEG + Mathf.Clamp(turn, -70, 70) * .5f; Put(27, HandF, grip + 180, 1, -1); var pv = HandF + bd * 22; float op = P.open * .42f * (1 + (heat > .5f ? Mathf.Sin(t * 40) * .03f : 0)); Put(23, pv, (P.blade - op) * DEG + 180); Put(25, pv, (P.blade + op) * DEG + 180, 1, -1); Put(24, pv, P.blade * DEG + 180, 1, 1 + P.open * 1.8f); Put(26, pv, 0); if (stuck != cut) { cut = stuck; ink[23].sprite = Art.Get(N + (cut ? "stub2" : "blade2")); ink[25].sprite = Art.Get(N + (cut ? "stub1" : "blade1")); }
                Show(24, !stuck, Mathf.Clamp01(.12f + snap + heat * .35f) * eye); Show(9, true); Show(10, true); Show(11, true); for (int k = 21; k < COUNT; k++) if (k != 24) Show(k, true);
                // what is left of the coat below the belt: it stands on these, and they drag behind it
                var pr = rig.root.position; var at = new Vector2(pr.x * 32, -pr.y * 32); float fwd = rig.root.parent.lossyScale.x > 0 ? -1 : 1; var jump = at - org; if (!stood || jump.magnitude > 110) foreach (var q in legs) q.Shift(jump, stood); org = at; foreach (var q in legs) q.Draw(B(q.x * .62f - 14, -142), at, fwd, gap - 4, heat, t, dt, tint, hit); stood = true;
                // it comes and goes edge-on, through a slit
                float w = Mathf.Clamp01(solid); rig.root.localScale = new Vector3(Mathf.Max(.02f, w), 1 + (1 - w) * .16f, 1); bool seen = w > .03f; if (!seen) foreach (var q in ink) q.enabled = false; if (dying > .9f) foreach (var q in ink) if (!q.enabled) q.sprite = null;   // what cannot be seen does not fall to pieces
                coat.On = seen; foreach (var q in legs) q.On = seen;
            }
        }
        /// Painted cloth bent along a line of points (forward-facing pixels, like the rest of the puppet).
        class Strip
        {
            public readonly Vector2[] p; public readonly float len; readonly float wid; readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] v; readonly Color[] col; string art; bool flash; static readonly Dictionary<string, Material> flat = new Dictionary<string, Material>();
            public Strip(Transform on, string art, int n, int order)
            {
                p = new Vector2[n]; v = new Vector3[n * 3]; col = new Color[n * 3]; this.art = art; var uv = new Vector2[n * 3]; var tri = new int[(n - 1) * 12]; var sp = Art.Get(art); len = sp.rect.height / sp.pixelsPerUnit * 32; wid = sp.rect.width / sp.pixelsPerUnit; for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) uv[i * 3 + k] = new Vector2(k * .5f, 1 - i / (n - 1f));
                for (int i = 0, q = 0; i < n - 1; i++) for (int k = 0; k < 2; k++) { int a = i * 3 + k; tri[q++] = a; tri[q++] = a + 1; tri[q++] = a + 3; tri[q++] = a + 1; tri[q++] = a + 4; tri[q++] = a + 3; } mesh = new Mesh { name = art }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; r = Art.Mesh(on, mesh, Art.TexMat(art), order, "cloth");
            }
            public bool On { set { if (r.enabled != value) r.enabled = value; } } public void Copy(Vector2[] q) => Array.Copy(q, p, p.Length);
            static Material Flat(string a) { if (flat.TryGetValue(a, out var m) && m && m.mainTexture) return m; return flat[a] = new Material(Art.Flash) { mainTexture = Art.Tex(a) }; }
            public void Wear(string a, bool hit) { if (a == art && hit == flash) return; art = a; flash = hit; r.sharedMaterial = hit ? Flat(a) : Art.TexMat(a); } public void Hit(bool hit) => Wear(art, hit);
            public void Draw(Color c) { int n = p.Length; for (int i = 0; i < n; i++) { var d = (p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized; var m = new Vector3(-p[i].x / 32, -p[i].y / 32, 0); var s = new Vector3(d.y, -d.x) * wid * .5f; v[i * 3] = m - s; v[i * 3 + 1] = m; v[i * 3 + 2] = m + s; col[i * 3] = col[i * 3 + 1] = col[i * 3 + 2] = c; } mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds(); }
        }
        /// One of the strips it walks on. Each point makes for its place on a splayed leg, the ends latest.
        class Ribbon
        {
            const int NP = 12; readonly Strip s; readonly Vector2[] w = new Vector2[NP]; public readonly float x, side; bool set;
            public Ribbon(Transform on, string art, int order, float x, float side) { s = new Strip(on, N + art, NP, order); this.x = x; this.side = side; }
            public bool On { set => s.On = value; } public void Shift(Vector2 d, bool was) { if (was) for (int i = 0; i < NP; i++) w[i] += d; }
            public void Draw(Vector2 root, Vector2 at, float fwd, float floor, float heat, float t, float dt, Color c, bool hit)
            {
                float st = s.len / (NP - 1), air = Mathf.Clamp01((floor - 20) / 120), wave = .1f + heat * .1f + air * .1f, sd = side < 0 ? -1 : 1; var q = root; for (int i = 0; i < NP; i++)
                {
                    if (i > 0) { float u = i / (NP - 1f), an = side * (.5f + u * .55f) * (1 - air * .45f) + Mathf.Sin(t * (1.8f + heat * 2) - u * 4 + x) * wave * u; var n = q + new Vector2(Mathf.Sin(an), Mathf.Cos(an)) * st; if (n.y > floor) { float dy = Mathf.Clamp(floor - q.y, -st, st); n = q + new Vector2(sd * Mathf.Sqrt(Mathf.Max(0, st * st - dy * dy)), dy); } q = n; }
                    var to = at + new Vector2(q.x * fwd, q.y); if (!set || i == 0) w[i] = to; else { w[i] += (to - w[i]) * U.Damp(Mathf.Lerp(34, 8, i / (NP - 1f)), dt); var d = w[i] - w[i - 1]; if (d.magnitude > st * 1.35f) w[i] = w[i - 1] + d.normalized * st * 1.35f; w[i].y = Mathf.Min(w[i].y, at.y + floor); }
                    s.p[i] = new Vector2((w[i].x - at.x) * fwd, w[i].y - at.y);
                }
                set = true; s.Hit(hit); s.Draw(c);
            }
        }
        /// A thread with nothing on the end of it.
        class Tail { public LineRenderer l, core; public Vector2[] p; public Vector3[] w; public float seg, ph; public Vector2 pull; }

        readonly Puppet doll; readonly float G; readonly List<Vector2> past = new List<Vector2>(); readonly List<Tail> tails = new List<Tail>(); readonly List<GameObject> stage = new List<GameObject>(); readonly List<KeyValuePair<Transform, float>> ghosts = new List<KeyValuePair<Transform, float>>(); readonly List<Rip> rips = new List<Rip>(); readonly List<Stitch> seams = new List<Stitch>(); readonly List<Copy> copies = new List<Copy>(); readonly List<Shot> hooks = new List<Shot>(); readonly List<LineRenderer> lines = new List<LineRenderer>();
        class Rip { public SpriteRenderer pic; public float t, life; } class Stitch { public SpriteRenderer pic; public float at, t; public bool pop; public Vector2 v; }
        SpriteRenderer night, slit, gash, sky; LineRenderer pocket, tether; float dark, darkTo = .3f, tetherT, sinceEnd = 9, gashT, dim = .5f; bool caught, harmless, planted; Material yarn, soft;

        public Unraveller(Game g, Marker m) : base(g, m, new BossCfg { id = "unraveller", music = "boss_unraveller", w = 120, h = 240, air = true, glints = 500, introTime = 3, stagger = 85, staggerWindow = 2.6f, staggerTime = 1.5f })
        {
            if (dead) return; noPhysics = true; G = groundY; SetC(cx, FloorCY); Jumped(); trigger = new Box(cx - 400, arena.y, 800, arena.h); doll = new Puppet(rig); doll.To("sleep"); doll.P = doll.T; doll.eye = 0;
            yarn = Art.TexMat(N + "yarn"); if (yarn.mainTexture) yarn.mainTexture.wrapMode = TextureWrapMode.Repeat; soft = new Material(Art.Unlit) { mainTexture = Art.Tex(N + "soft") };
            night = Art.Put(g.actors, N + "dark", Art.Actor - 1, default, 1, 0, false); night.color = Color.clear; slit = Art.Put(g.actors, N + "edge.glow", Art.Actor + 9, default, 1, 90, false); slit.enabled = false; gash = Art.Put(g.actors, N + "gash", Art.Hero - 1); gash.enabled = false; stage.Add(night.gameObject); stage.Add(slit.gameObject); stage.Add(gash.gameObject);
            if (Art.Has(g.look.id + "/sky")) { sky = Art.Put(g.actors, g.look.id + "/sky", Art.Sky + 1, default, 1.95f, 0, false); stage.Add(sky.gameObject); }   // the painted sky is only as wide as the usual frame
            pocket = Line(.12f, Art.Actor + 4, 2, Palette.Candle, soft); tether = Line(.1f, Art.Actor + 8, 10, Color.white); pocket.enabled = tether.enabled = false;
            // the Void Thread runs through the eye of its face; the others are only passing
            Trail(16, 17, new Color(.05f, .02f, .09f), Art.Actor + 2, new Vector2(-1, -.35f), true); foreach (var (c, v) in new[] { (new Color(.85f, .54f, .78f), new Vector2(-.9f, .1f)), (new Color(.9f, .86f, .94f), new Vector2(-1, .3f)), (new Color(.42f, .28f, .6f), new Vector2(-.7f, .5f)) }) Trail(13, 15, c, Art.Actor, v, false);
        }
        LineRenderer Line(float w, int order, int pts, Color c, Material mat = null) { var l = Art.Thread(g.actors, w, order, c); if (mat) { l.sharedMaterial = mat; l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; } l.positionCount = pts; stage.Add(l.gameObject); return l; }
        void Trail(int n, float seg, Color c, int order, Vector2 pull, bool voids) { var t = new Tail { seg = seg, p = new Vector2[n], w = new Vector3[n], pull = pull, ph = Rand(0, 6), l = Line(voids ? .16f : .1f, order, n, voids ? Vio : c, voids ? soft : yarn) }; t.l.widthCurve = AnimationCurve.Linear(0, 1, 1, .25f); if (voids) { t.l.widthMultiplier = .3f; t.core = Line(.1f, order + 1, n, c, null); t.core.sharedMaterial = Art.Unlit; t.core.widthMultiplier = .085f; t.core.widthCurve = t.l.widthCurve; } for (int i = 0; i < n; i++) t.p[i] = new Vector2(cx - facing * i * seg * pull.x * -1, cy - 60); tails.Add(t); }
        public override void Gone() { foreach (var o in stage) if (o) Kit.Kill(o); Clear(); if (!dead || mode == "dying") g.cam.focus = null; }
        void Clear() { foreach (var r in rips) if (r.pic) Kit.Kill(r.pic.gameObject); rips.Clear(); foreach (var s in seams) if (s.pic) Kit.Kill(s.pic.gameObject); seams.Clear(); foreach (var q in ghosts) if (q.Key) Kit.Kill(q.Key.gameObject); ghosts.Clear(); foreach (var l in lines) if (l) Kit.Kill(l.gameObject); lines.Clear(); foreach (var h in hooks) h.dead = true; hooks.Clear(); }

        // ================================================================= where things are
        static T Pick<T>(T[] a) => a[Mathf.Min(a.Length - 1, (int)(Rnd() * a.Length))];
        float F => speedMul / 60; float FloorCY => G - h / 2 - 10; float L0 => arena.x; float L1 => arena.x + arena.w; void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; } Vector2 Held(float X, float Y) => new Vector2(Clamp(X, L0 + 110, L1 - 110), Clamp(Y, arena.y + h / 2 + 90, FloorCY)); Box Room_ => new Box(arena.x, arena.y, arena.w, G - arena.y);
        IEnumerator Glide(float X, float Y, float T, string e = "inout") { var c = Held(X, Y); yield return GlideTo(c.x - w / 2, c.y - h / 2, T, e); } IEnumerator Settle() { if (Abs(cy - FloorCY) > 4) yield return Glide(cx, FloorCY, .3f); } float Front(float W, float off = 24) => facing > 0 ? cx + off : cx - off - W;
        void Take(string p) { if (doll.stuck && p is not ("stuck" or "planted")) Free(); doll.To(p); } void Snap(string p) { Take(p); doll.P = Pose.Mix(doll.P, doll.T, .55f); doll.Snap(); Squash(1.1f, .94f); }
        Vector2 At(Vector2 q) => new Vector2(cx + facing * q.x, y + h + q.y); Vector2 HandB => At(doll.HandB);
        void Plant(float X, string p) { doll.plantX = X; doll.stuck = planted = true; doll.To(p); gashT = 1; gash.transform.position = U.W(cx + facing * X, G - 1); fx.Bits(cx + facing * X, G - 6, 12, Vio, 300, -1.57f, 1.6f); } void Free() { doll.stuck = planted = false; }
        static Vector2 RayEnd(Vector2 p, float a, Box A) { float dx = Mathf.Cos(a), dy = Mathf.Sin(a), t = 1e5f; if (Mathf.Abs(dx) > 1e-6f) t = Mathf.Min(t, ((dx > 0 ? A.x + A.w : A.x) - p.x) / dx); if (Mathf.Abs(dy) > 1e-6f) t = Mathf.Min(t, ((dy > 0 ? A.y + A.h : A.y) - p.y) / dy); return p + new Vector2(dx, dy) * Mathf.Max(0, t); }
        Cut Slice(Vector2 a, Vector2 b_, float warn, float live = .22f, float W = 14, string sfx = "slash") => (Cut)g.Add(new Cut(this, a, b_, warn, live, W, sfx)); Cut Through(Vector2 p, float a, float warn, float W) => Slice(RayEnd(p, a + PI, Room_), RayEnd(p, a, Room_), warn, .22f, W);
        /// Two bright slits crossing where the blades met.
        void Snipped(float X, float Y, float W, float H, float ang) { Sfx("slash", 1.2f); Shake(4, .15f); float L = Max(W, H); foreach (float d in new[] { .13f, -.13f }) { float a = facing > 0 ? ang + d : PI - ang - d; var v = new Vector2(Cos(a), Sin(a)) * L * .56f; var m = new Vector2(X + W / 2, Y + H / 2); g.Add(new Cut(this, m - v, m + v)); } fx.Bits(X + W / 2, Y + H / 2, 8, Pale, 260); fx.Spark(cx + facing * 250, Y + H / 2, 8, Pale, 320); }

        protected override Box BodyBox() { float d = doll?.P.dip ?? 0; return new Box(cx - 36, y - 24 + d, 72, h - 4 - d); }
        Box Round(Vector2 q, float W, float H) { q = At(q); return new Box(q.x - W / 2, q.y - H / 2, W, H); }
        /// Head and back: what there is to run into. Between the strips it stands on there is only air.
        IEnumerable<Box> Core() { yield return Round(doll.Head, 46, 62); for (int i = 1; i < 9; i += 2) yield return Round(doll.back[i], 46, 44); }
        protected override IEnumerable<Box> Shape()
        {
            if (doll == null || rig == null) { yield return BodyBox(); yield break; } foreach (var q in Core()) yield return q; var w = At(doll.Hem); float foot = y + h - 6; if (foot - w.y > 20) yield return new Box(w.x - 30, w.y, 60, foot - w.y);
            yield return Round((doll.Shoulder + doll.Elbow) / 2, 30, 34); yield return Round(doll.Elbow, 28, 28); yield return Round((doll.Elbow + doll.HandF) / 2, 26, 26); if (planted || stunned || doll.pose == "limp") yield return Round(doll.HandF, 44, 40);
        }
        public override IEnumerable<Box> HitBoxes() { if (!harmless && !stunned && doll != null && rig != null && doll.solid > .6f && mode == "fight" && doll.pose != "limp") foreach (var q in Core()) yield return new Box(q.x + 6, q.y + 6, q.w - 12, q.h - 12); foreach (var q in hits) yield return q; }

        // ================================================================= life
        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(8, dt); if (stunned && doll.pose != "limp") { Free(); doll.To("limp"); } doll.Step(dt, mode == "dormant" ? 4 : 15); doll.gap = Mathf.Max(0, G - (y + h)); doll.brk += ((phase > 1 ? 1 : 0) - doll.brk) * U.Damp(3, dt); dark += ((mode is "fight" or "intro" ? darkTo : 0) - dark) * Min(1, dt * 1.6f); gashT = planted ? 1 : Max(0, gashT - dt * 1.8f); if (mode != "dormant") { dim = Mathf.MoveTowards(dim, 1, dt * 1.1f); }
            doll.lookX += (Clamp((bead.cx - cx) * facing / 200, -1, 1) - doll.lookX) * k; doll.lookY += (Clamp((bead.cy - (cy - 130)) / 260, -.6f, 1) - doll.lookY) * k; float want = mode == "dormant" ? 0 : stunned || mode == "dying" ? .25f : 1; doll.eye += (want - doll.eye) * U.Damp(want > .5f ? 7 : 4, dt); if (tetherT > 0) tetherT -= dt;
            for (int i = rips.Count - 1; i >= 0; i--) { var r = rips[i]; if ((r.t += dt) > r.life + .3f) { Kit.Kill(r.pic.gameObject); rips.RemoveAt(i); } } for (int i = seams.Count - 1; i >= 0; i--) { var s = seams[i]; s.t += dt; if (s.pop) { s.at -= dt; s.v.y += 900 * dt; s.pic.transform.position += new Vector3(s.v.x, -s.v.y, 0) * dt / 32; s.pic.transform.Rotate(0, 0, s.v.x * dt * 3); if (s.at < 0) { Kit.Kill(s.pic.gameObject); seams.RemoveAt(i); } } }
            for (int i = ghosts.Count - 1; i >= 0; i--) { var q = ghosts[i]; float l = q.Value - dt; if (l <= 0) { Kit.Kill(q.Key.gameObject); ghosts.RemoveAt(i); } else { ghosts[i] = new KeyValuePair<Transform, float>(q.Key, l); foreach (var r in q.Key.GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(.85f, .65f, 1, .55f * Min(1, l * 2.5f)); } }
            if (mode == "fight") { past.Add(new Vector2(cx, cy)); if (past.Count > 420) past.RemoveAt(0); if (Rnd() < .06f + phase * .05f) fx.Fluff(cx + Rand(-50, 50), y + h - 30, 1, Rnd() < .6f ? Vio : Pale, 90, -1.57f, 1, .16f, 1); }
            if (mode == "dying") { doll.dying = Mathf.Clamp01(dieT / 1.5f); SetC(cx, Min(cy + 420 * dt, G - h / 2)); if (Rnd() < .5f) fx.Bits(cx + Rand(-70, 70), G - Rand(10, 120), 1, Pick(new[] { Vio, Pale, Palette.Bone }), 240, -1.57f, .8f, .2f, 1.2f); g.cam.focus = new Vector2(cx, G - 170); g.cam.focusZoom = .85f; }
            if (mode is "intro" or "fight") Frame();
        }
        void Frame() { float hw = 32 * (g.cam.HalfW - 3.2f), bx = bead.cx; g.cam.focus = new Vector2(Clamp((bx + cx) / 2, bx - hw, bx + hw), Clamp(Min(G - 214, (cy - 170 + bead.cy) / 2), bead.cy - 262, bead.cy + 180)); g.cam.focusZoom = 1.15f; }
        protected override void Idle(float dt) { FacePlayer(); }
        protected override void OnStart() { FacePlayer(); Sfx("rustle"); }
        bool cue1, cue2;
        protected override void IntroUpdate(float dt, float t)
        {
            if (t > .7f && !cue1) { cue1 = true; Take("raise"); Sfx("charge"); Shake(5, .8f); fx.Bits(cx + facing * 160, G - 6, 14, Vio, 320, -1.57f, 1.4f); } if (t > 2 && !cue2) { cue2 = true; Snap("high"); g.hud.Flash(new Color(.1f, 0, .2f, .7f), .5f); fx.Ring(cx, cy - 60, 20, 420, .9f, Vio); Sfx("slash", 1.4f); Sfx("phase"); Shake(8); g.cam.Punch(1); } if (t > 2.6f && doll.pose == "high") Take("rest");
        }
        protected override void OnInterrupt() { doll.solid = 1; caught = false; tetherT = 0; if (mode == "fight") hittable = true; harmless = noStagger = false; Free(); doll.plucks = false; doll.To("rest"); pocket.enabled = false; Clear(); }
        protected override void OnRecover() => Take("rest");
        protected override void OnDeath() { OnInterrupt(); hittable = false; doll.To("limp"); foreach (var c in copies) c.Vanish(); foreach (var e in g.ents) if (e is Cut c) c.End(); darkTo = 0; }

        // ================================================================= choosing
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); copies.RemoveAll(c => c.dead); yield return new Attack("snip", Snip, d < 380 ? 3.2f : 1); yield return new Attack("unpick", Unpick, d > 300 ? 2.4f : 1); yield return new Attack("blink", BlinkCut, 2, () => LastAttack != null); yield return new Attack("sever", Sever, 2, () => LastAttack != null);
            yield return new Attack("unthread", Unthread, d > 260 ? 2.4f : 1.2f, () => phase > 1); yield return new Attack("copies", Copies, 1.8f, () => phase > 1 && copies.Count == 0); yield return new Attack("rewind", Rewind, 1.6f, () => phase > 1 && past.Count > 240); yield return new Attack("end", EndOfThreads, 2.2f, () => phase > 2 && sinceEnd > 5);
        }
        IEnumerator Blink(float X, float Y)
        {
            Sfx("phase"); fx.Bits(cx, cy, 12, Pale, 260); hittable = false; Free(); for (float t = 0; t < .17f; t += F) { doll.solid = 1 - t / .17f; yield return null; } doll.solid = 0; var c = Held(X, Y); SetC(c.x, c.y); Jumped(); FacePlayer(); foreach (var q in tails) for (int i = 0; i < q.p.Length; i++) q.p[i] = c + new Vector2(0, -60 + i * 3);
            yield return .12f; fx.Ring(cx, cy, 90, 12, .3f, Vio); for (float t = 0; t < .17f; t += F) { doll.solid = t / .17f; yield return null; } doll.solid = 1; hittable = true;
        }
        /// Caught in the floor, or coming apart: it stands open.
        IEnumerator Open(float T, string p = "stuck") { if (p == "stuck") Plant(236, p); else Take(p); yield return T; Take("rest"); }

        // ----------------------------------------------------------------- low, high, and later a third cut it holds back
        IEnumerator Snip()
        {
            sinceEnd++; FacePlayer(); yield return Settle(); if (DistX() > 310 || DistX() < 120) { yield return Glide(bead.cx - DirTo() * 215, FloorCY, .35f, "out"); FacePlayer(); }
            Take("lowWind"); tele = .5f; Sfx("rustle"); float X = Front(330); Warn(X, G - 60, 330, 60, .5f); yield return .5f; Snap("low"); Zone(X, G - 60, 330, 60, .12f); Snipped(X, G - 60, 330, 60, 0); yield return .24f;
            FacePlayer(); Take("highWind"); tele = .42f; Sfx("rustle", .8f, 1.2f); X = Front(350); Warn(X, G - 300, 350, 226, .44f); yield return .44f; Snap("high"); Zone(X, G - 300, 350, 226, .12f); Snipped(X, G - 290, 350, 180, -.18f);
            if (phase > 1) { yield return .22f; FacePlayer(); Take("overhead"); tele = .8f; Sfx("charge"); float hold = phase > 2 ? .7f : .8f; X = Front(350, 0); Warn(X, G - 300, 350, 300, hold); yield return hold; Snap("chop"); Sfx("slam"); Shake(8); Zone(X, G - 300, 350, 300, .14f); Snipped(X, G - 260, 350, 260, .85f); fx.Bits(cx + facing * 300, G - 6, 12, Pale, 300, -1.57f, 1.2f); yield return .1f; }
            else yield return .12f; if (phase > 2 && DirTo() != facing && Rnd() < .6f) { yield return .25f; Chain("blink"); yield break; } yield return Open(.95f - phase * .08f); yield return .15f;
        }

        // ----------------------------------------------------------------- the seams of the room pop, stitch by stitch: hop the low one, stay under the high one
        IEnumerator Unpick()
        {
            sinceEnd++; yield return Settle(); if (DistX() < 260) yield return Glide(cx - DirTo() * 220, FloorCY, .4f, "out"); FacePlayer(); Take("needle"); doll.plucks = true; tele = .6f; Sfx("rustle"); const float SEG = 64, span = 1024; float speed = phase > 2 ? 980 : 820, px_ = bead.cx, c = Clamp(px_, L0 + span / 2, L1 - span / 2), A = c - span / 2, B = c + span / 2; int away = facing;
            float low = .9f, gap = phase > 2 ? .62f : .75f, dLow = away > 0 ? B - px_ : px_ - A, dHigh = away > 0 ? px_ - A : B - px_; float high = Max(.65f, low + (dLow - dHigh) / speed + gap);
            var ev = new List<(float t, Box r, int k, Stitch s)>(); void Seam(float Y, float H, float from, int dir, float start) { for (int k = 0; k < span / SEG; k++) { float X = dir > 0 ? from + k * SEG : from - (k + 1) * SEG, tt = start + k * SEG / speed; Add(new Box(X, Y, SEG, H), tt, k, 0); } } void Add(Box r, float tt, int k, float rot) { Warn(r.x, r.y, r.w, r.h, tt); var s = new Stitch { pic = Art.Put(g.actors, N + "seam", Art.Actor + 6, U.W(r.cx, r.cy), 1, rot), at = 1 }; s.pic.color = Color.white.A(0); seams.Add(s); ev.Add((tt, r, k, s)); }
            Seam(G - 28, 28, away > 0 ? B : A, -away, low); Seam(G - 180, 36, away > 0 ? A : B, away, high); if (phase > 2) Seam(G - 28, 28, away > 0 ? A : B, away, high + .6f); if (phase > 1) { float end = 0; foreach (var e in ev) end = Max(end, e.t); float X = Clamp(px_, L0 + 40, L1 - 40); for (int k = 0; k < 6; k++) Add(new Box(X - 24, G - 384 + k * 64, 48, 64), end + .45f + k * .05f, k, 90); }
            ev.Sort((a, b_) => a.t.CompareTo(b_.t)); float t = 0; int i = 0; while (i < ev.Count) { while (i < ev.Count && ev[i].t <= t) { var e = ev[i++]; Zone(e.r.x, e.r.y, e.r.w, e.r.h, .1f); e.s.pop = true; e.s.at = .55f; e.s.v = new Vector2(Rand(-120, 120), Rand(-380, -200)); fx.Bits(e.r.cx, e.r.cy, 3, Rnd() < .5f ? Pale : Vio, 200); if (e.k % 3 == 0) Sfx("tick", 1, 1 + e.k * .04f); } t += F; yield return null; }
            doll.plucks = false; yield return .25f; yield return Open(.7f, "limp");
        }

        // ----------------------------------------------------------------- gone, and back behind you, already cutting
        IEnumerator BlinkCut()
        {
            sinceEnd++; int reps = phase, side = 0; for (int r = 0; r < reps; r++)
            {
                side = r == 0 ? -(bead.m.facing != 0 ? bead.m.facing : 1) : -side; if (phase > 2 && r == reps - 1) { yield return Blink(bead.cx, Min(bead.cy - 330, G - 366)); yield return Drop(.55f, false); break; }
                bool low = bead.cy > G - 90; float X = bead.cx + side * 205; if (X < L0 + 70 || X > L1 - 70) { side = -side; X = bead.cx + side * 205; } yield return Blink(X, low ? FloorCY : bead.cy + 35); FacePlayer(); Take(low ? "lowWind" : "midWind"); tele = .5f; Sfx("charge", .8f, 1.2f); float Y = low ? G - 60 : y + h - 155 - 48, H = low ? 60 : 96, wind = phase > 2 ? .44f : .52f; X = Front(330); Warn(X, Y, 330, H, wind); yield return wind; Snap(low ? "low" : "mid"); Zone(X, Y, 330, H, .14f); Snipped(X, Y, 330, H, 0); yield return .35f;
            }
            if (!planted) { yield return Settle(); yield return Open(.7f); }
        }

        // ----------------------------------------------------------------- it hangs over Bead, follows, and drops shears first
        IEnumerator Sever() { sinceEnd++; yield return Blink(bead.cx, G - 334); yield return Drop(1.15f, true); }
        IEnumerator Drop(float wait_, bool track)
        {
            const float W = 130; Take("plungeWind"); tele = wait_; Sfx("charge"); float top = y + h * .6f; var col = Warn(cx - W / 2, top, W, G - top, wait_); for (float t = 0; t < wait_; t += F) { if (track && t < .75f) { float v = (380 + phase * 30) * F; x += Clamp(Clamp(bead.cx, L0 + 70, L1 - 70) - cx, -v, v); col.box.x = cx - W / 2; } yield return null; }
            Snap("plunge"); Sfx("slash", 1.3f); float y0 = y, y1 = G - 146 - h; const float T = .2f; for (float t = 0; ; t += F) { float k = Min(1, t / T); y = y0 + (y1 - y0) * k * k; float hy = y + h * .5f; hits.Add(new Box(cx - W / 2 + 16, hy, W - 32, G - hy)); if (k >= 1) break; yield return null; }
            Zone(cx - W / 2 - 16, G - 80, W + 32, 80, .14f); Sfx("slam", 1.3f); Shake(11, .4f); g.HitStop(.05f); fx.Ring(cx, G - 10, 20, 170, .4f, Vio); fx.Bits(cx, G - 6, 20, Pale, 380, -1.57f, 1.4f); if (phase > 1 && track) foreach (int s in new[] { -1, 1 }) Shockwave(cx + s * 60, s, 560, 30, new Opt { color = "#e0b0ff", life = .5f }); harmless = true;
            int away = cx - facing * 116 < L0 + 70 || cx - facing * 116 > L1 - 70 ? 1 : -1; if (away > 0) facing = -facing; float at = cx; Plant(0, "planted"); { float x0 = cx, y2 = y, T2 = .3f; for (float t = 0; ; t += F) { float k = Min(1, t / T2), e = 1 - (1 - k) * (1 - k); SetC(x0 - facing * 116 * e, y2 + h / 2 + (FloorCY - h / 2 - y2) * e); doll.plantX = (at - cx) * facing; if (k >= 1) break; yield return null; } } yield return (phase > 2 ? .95f : 1.1f) - (track ? 0 : .35f);
            if (phase > 1 && track) { tele = .5f; Sfx("rustle"); float X = at - W / 2; Warn(X, G - 340, W, 340, .5f); for (float t = 0; t < .5f; t += F) { x += Sin(t * 90) * 1.4f; yield return null; } harmless = false; Snap("rip"); Zone(X, G - 340, W, 340, .14f); Snipped(X, G - 340, W, 340, -1.57f); fx.Bits(at, G - 6, 16, Vio, 460, -1.57f, .8f); yield return .35f; Take("rest"); }
            else { Take("rest"); yield return .2f; harmless = false; }
        }

        // ----------------------------------------------------------------- a hook on a loose end. If it catches, it pulls the Spin out of Bead and reels Bead in
        IEnumerator Unthread()
        {
            sinceEnd++; yield return Settle(); if (DistX() < 280) yield return Glide(cx - DirTo() * 240, FloorCY, .35f, "out"); FacePlayer(); Take("throw"); tele = .7f; Sfx("charge"); int n = phase > 2 ? 3 : 1; const float spread = .38f, RANGE = 760; float aim = 0; var marks = new List<Fx.LineWarning>(); for (int i = 0; i < n; i++) marks.Add(WarnLine(cx, cy, cx, cy, 26, .75f));
            for (float t = 0; t < .75f; t += F) { var o = HandB; if (t < .48f) { aim = Atan2(bead.cy - o.y, bead.cx - o.x); FacePlayer(); } for (int i = 0; i < n; i++) { float a = aim + (i - (n - 1) / 2f) * spread; var e = RayEnd(o, a, Room_); if ((e - o).magnitude > RANGE) e = o + (e - o).normalized * RANGE; marks[i].a = o; marks[i].b = e; } yield return null; }
            caught = false; var from = HandB; Take("cast"); Sfx("throw"); Sfx("hook", .8f); for (int i = 0; i < n; i++) { float a = aim + (i - (n - 1) / 2f) * spread; var s = Fire(from.x, from.y, Cos(a) * 1000, Sin(a) * 1000, new Opt { art = "shot/unraveller_hook", tint = Vio, r = 11, life = RANGE / 1000, ignoreWalls = true, noScale = true, onHit = _ => caught = true }); hooks.Add(s); lines.Add(Art.Thread(g.actors, .07f, Art.Actor + 7, Pale)); }
            for (float t = 0; t < .85f && !caught && hooks.Exists(q => !q.dead); t += F) yield return null; foreach (var q in hooks) q.dead = true;
            if (caught) { caught = false; float steal = Min(save.spin, 30); save.spin -= steal; tetherT = .5f; Sfx("tangleHit"); if (steal > 0) fx.Text(bead.cx, bead.cy - 34, "-spin", Vio); Take("needle"); Yank(cx, 720, -200); yield return .3f; Chain("snip"); yield break; }
            yield return Open(.95f, "limp");
        }

        // ----------------------------------------------------------------- hollow copies take their places. Each cuts once, and the real one last
        IEnumerator Copies()
        {
            sinceEnd++; yield return Settle(); Take("raise"); tele = .5f; Sfx("phase"); Sfx("bell", .7f, .6f); yield return .5f; int n = phase > 2 ? 3 : 2, real = Mathf.FloorToInt(Rnd() * (n + .999f)), k = 0; var spots = new List<Vector2>(); for (int i = 0; i <= n; i++) { float a = PI + (float)i / n * PI; spots.Add(Held(bead.cx + Cos(a) * 330, bead.cy + Sin(a) * 170 - (i == 0 || i == n ? 0 : 60))); }
            for (int i = 0; i <= n; i++) if (i != real) { var c = new Copy(this, spots[i], .4f * k, k % 2 == 1); copies.Add(c); g.Add(c); k++; } yield return Blink(spots[real].x, spots[real].y); yield return .4f * k; FacePlayer(); Take("midWind"); tele = .5f; Sfx("charge"); yield return .5f; float aim = Atan2(bead.cy - cy, bead.cx - cx); Through(new Vector2(cx, cy), aim, .5f, 16); yield return .5f; Snap("mid"); yield return .4f; yield return Settle(); yield return Open(.7f, "limp");
        }

        // ----------------------------------------------------------------- it goes back the way it came, and the way back is a cut
        IEnumerator Rewind()
        {
            sinceEnd++; var pts = new List<Vector2>(); foreach (float s in new[] { 1.1f, 2.2f, 3.3f, 4.4f }) { int i = past.Count - 1 - Mathf.RoundToInt(s * 60); if (i >= 0 && (pts.Count == 0 ? (past[i] - new Vector2(cx, cy)) : past[i] - pts[pts.Count - 1]).magnitude > 60) pts.Add(past[i]); } if (pts.Count < 2) { pts.Clear(); for (int i = 0; i < 3; i++) pts.Add(Held(bead.cx + (i % 2 == 0 ? 300 : -300) * DirTo(), G - (i == 1 ? 330 : 130))); }
            const float warn = .8f, step = .22f; Take("raise"); tele = .75f; Sfx("phase", 1, .7f); Sfx("charge"); var prev = new Vector2(cx, cy); for (int i = 0; i < pts.Count; i++) { Ghost(pts[i], 1.4f + i * step); if ((pts[i] - prev).magnitude > 30) Slice(prev, pts[i], warn + i * step, .22f, 22); prev = pts[i]; } yield return warn; Take("mid"); hittable = false;
            for (int i = 0; i < pts.Count; i++) { SetC(pts[i].x, pts[i].y); Jumped(); FacePlayer(); fx.Ring(cx, cy, 70, 12, .25f, Vio); Sfx("phase", 1, 1.2f); FireRing(cx, cy, phase > 2 ? 8 : 6, 200, new Opt { art = "shot/unraveller_end", tint = Vio, r = 9, life = 2.6f, ignoreWalls = true, parry = true, a0 = i * .5f }); yield return step; } hittable = true; past.Clear(); yield return .3f; yield return Blink(cx, FloorCY); yield return Open(.6f, "limp");
        }
        void Ghost(Vector2 p, float life) { var n = Kit.Node("ghost", g.actors); Art.Put(n, N + "hoop", Art.Actor - 1, U.W(p.x - facing * 32, p.y - 144)); Art.Put(n, N + "mask", Art.Actor - 1, U.W(p.x + facing * 56, p.y - 148)); foreach (var r in n.GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(.85f, .65f, 1, .5f); ghosts.Add(new KeyValuePair<Transform, float>(n, life)); }

        // ----------------------------------------------------------------- the end of every thread: the floor itself, but for a pocket that moves. The platforms always hold
        IEnumerator EndOfThreads()
        {
            noStagger = true; sinceEnd = 0; yield return Blink(Clamp(bead.cx, L0 + 420, L1 - 420), G - 296); Take("reap"); doll.plucks = true; darkTo = .62f; Sfx("bossRoar"); Shake(8, 1); tele = .9f; yield return .8f; const float S = 192; int n = Mathf.CeilToInt(arena.w / S), safe = -1;
            for (int wave = 0; wave < 3; wave++)
            {
                int at = Mathf.Clamp(Mathf.FloorToInt((bead.cx - L0) / S), 0, n - 1); safe = Mathf.Clamp(at + (wave == 0 ? Pick(new[] { -1, 0 }) : Pick(new[] { -3, -2, 1, 2 })), 0, n - 2); float warn = wave == 0 ? 1.35f : 1.2f; var segs = new List<Vector2>(); for (int i = 0; i < n; i++) if (i != safe && i != safe + 1) { float X = L0 + i * S; segs.Add(new Vector2(X, Min(S, L1 - X))); } foreach (var s in segs) Warn(s.x, G - 44, s.y, 44, warn);
                pocket.enabled = true; pocket.SetPosition(0, U.W(L0 + safe * S + 8, G - 3)); pocket.SetPosition(1, U.W(Min(L1, L0 + (safe + 2) * S) - 8, G - 3)); Sfx("rustle", 1.2f, .8f); doll.To("reap"); tele = warn; yield return warn; Sfx("unravel", 1.3f); Shake(7, .4f); foreach (var s in segs) { var p = Art.Put(g.actors, N + "rip", Art.Actor + 5, U.W(s.x + s.y / 2, G), 1); p.transform.localScale = new Vector3(s.y / 194, 0, 1); rips.Add(new Rip { pic = p, life = 1.45f / speedMul }); Zone(s.x + 3, G - 40, s.y - 6, 40, 1.45f / speedMul); fx.Bits(s.x + s.y / 2, G - 10, 5, Vio, 360, -1.57f, 1.2f); } doll.Snap();
                yield return .35f; var eye = At(doll.Eye); float a0 = PI / 2 + Rand(-.2f, .2f) + (wave % 2 == 1 ? .26f : 0); for (int i = -2; i <= 2; i++) Slice(eye, RayEnd(eye, a0 + i * .52f, Room_), .8f, .24f, 15, i == 0 ? "slash" : null); yield return 1.1f; pocket.enabled = false; yield return .35f;
            }
            noStagger = false; doll.plucks = false; darkTo = .5f; yield return Blink(Clamp(bead.cx + Rand(-220, 220), L0 + 90, L1 - 90), FloorCY); Sfx("tangleFree"); Take("limp"); for (float t = 0; t < 2.2f; t += F) { if (Rnd() < .25f) fx.Bits(cx + Rand(-50, 50), G - Rand(10, 90), 1, Pale, 160, -1.57f, 1, .18f, 1); yield return null; } Take("rest"); yield return .25f;
        }

        // ================================================================= phases
        protected override void OnPhase(int p) { Interrupt(Shift(p)); if (p > 2) Chain("end"); }
        IEnumerator Shift(int n)
        {
            harmless = noStagger = true; foreach (var c in copies) c.Vanish(); foreach (var e in g.ents) if (e is Cut c) c.End(); yield return Settle(); Take("raise"); tele = 1; Sfx("bossRoar"); Shake(9, .6f); yield return .5f; g.HitStop(.2f); g.hud.Flash(new Color(.12f, 0, .2f, .8f), .7f); Shake(14, 1); Sfx("screech"); Sfx(n > 2 ? "glassHit" : "crystalBreak", 1.3f); g.cam.Punch(1); fx.Ring(cx, cy - 60, 20, 600, 1.1f, Vio); doll.broken = n; doll.brk = 2.4f; doll.Snap(); doll.To("overhead");
            fx.Bits(cx + facing * 10, cy - 140, 24, n > 2 ? Palette.Bone : new Color(.93f, .85f, .67f), 460, -1.57f, 3, .28f, 1.2f); fx.Fluff(cx, cy - 140, 12, Vio, 320); if (Abs(bead.cx - cx) < 170) bead.Knock(DirTo() * 420, .15f); darkTo = n > 2 ? .5f : .4f; speedMul *= n > 2 ? 1.08f : 1.06f; yield return .8f; Take("rest"); harmless = noStagger = false; yield return .25f;
        }

        // ================================================================= drawing
        readonly Vector3[] p10 = new Vector3[10];
        protected override void Draw(float dt)
        {
            if (doll == null || rig == null) return; doll.tint = new Color(dim, dim * .98f, Min(1, dim * 1.04f)); doll.hit = flashT > 0; doll.Draw(dt); float t = age; var feet = new Vector2(tr.position.x * 32, -tr.position.y * 32);
            for (int j = 0; j < tails.Count; j++) { var q = tails[j]; bool on = doll.solid > .5f && dim > .8f && doll.dying < .3f; if (q.l.enabled != on) { q.l.enabled = on; if (q.core) q.core.enabled = on; } var a = feet + new Vector2(doll.Eye.x * facing, doll.Eye.y); if (j > 0) a = feet + new Vector2(doll.Hem.x * facing - facing * (18 + j * 12), doll.Hem.y + j * 8); q.p[0] = a; for (int i = 1; i < q.p.Length; i++) { float wv = Sin(t * 2.4f - i * .55f + q.ph) * .55f; var d = new Vector2(q.pull.x * facing, q.pull.y + wv).normalized * q.seg; q.p[i] += (q.p[i - 1] + d - q.p[i]) * U.Damp(13, dt); var v = q.p[i] - q.p[i - 1]; if (v.magnitude > q.seg * 1.5f) q.p[i] = q.p[i - 1] + v.normalized * q.seg * 1.5f; if (q.p[i].y > G - 4) q.p[i].y = G - 4; } for (int i = 0; i < q.p.Length; i++) q.w[i] = U.W(q.p[i].x, q.p[i].y); q.l.SetPositions(q.w); if (q.core) q.core.SetPositions(q.w); }
            if (sky) { var cp = g.cam.cam.transform.position; sky.transform.position = new Vector3(cp.x, cp.y, 0); } night.color = Color.white.A(dark * .75f); night.transform.position = U.W(bead.cx, bead.cy); float k = doll.solid; slit.enabled = k < .98f && mode != "dying"; if (slit.enabled) { float s = Sin(k * PI); slit.transform.position = U.W(cx, G > y + h + 20 ? y + h : y + h - 6); slit.transform.localScale = new Vector3(1.7f, .25f + s * .9f, 1); slit.color = Color.white.A(k < .05f ? .25f : .9f * (1 - k) + .1f); }
            gash.enabled = gashT > .01f; gash.color = Color.white.A(gashT); gash.transform.localScale = new Vector3(.8f, .8f * Min(1, gashT * 1.4f), 1); if (pocket.enabled) { pocket.widthMultiplier = .34f + .1f * Sin(t * 8); pocket.startColor = pocket.endColor = Palette.Candle.A(.9f); }
            foreach (var r in rips) { float u = r.t < .15f ? r.t / .15f : r.t > r.life ? Max(0, 1 - (r.t - r.life) / .3f) : 1; var s = r.pic.transform.localScale; s.y = u * (1 + .09f * Sin(t * 11 + r.pic.transform.position.x)); r.pic.transform.localScale = s; r.pic.color = Color.white.A(Min(1, u * 1.5f)); }
            foreach (var s in seams) s.pic.color = Color.white.A(s.pop ? Mathf.Clamp01(s.at * 3) : Min(.9f, s.t * 4));
            bool tied = tetherT > 0; tether.enabled = tied; if (tied) Sag(tether, new Vector2(bead.cx, bead.cy), HandB, t); for (int i = 0; i < lines.Count; i++) { bool on = i < hooks.Count && !hooks[i].dead; lines[i].enabled = on; if (on) Sag(lines[i], HandB, new Vector2(hooks[i].cx, hooks[i].cy), t); } if (lines.Count > 0 && !hooks.Exists(q => !q.dead)) { foreach (var l in lines) Kit.Kill(l.gameObject); lines.Clear(); hooks.Clear(); }
        }
        void Sag(LineRenderer l, Vector2 a, Vector2 b_, float t) { l.positionCount = 10; for (int i = 0; i < 10; i++) { float u = i / 9f; var q = Vector2.Lerp(a, b_, u); p10[i] = U.W(q.x + Sin(t * 30 + u * 9) * 5 * Sin(u * PI), q.y + 4 * u * (1 - u) * 18); } l.SetPositions(p10); }

        // ================================================================= a cut through the world: first chalk, then a slit with nothing in it
        class Cut : Ent
        {
            readonly Unraveller o; readonly Vector2 A, B; readonly float warn, live, W; readonly string sfx; readonly LineRenderer halo, core, rim; readonly Fx.LineWarning chalk; bool on; float end = -1; static readonly AnimationCurve Lens = new AnimationCurve(new Keyframe(0, .1f), new Keyframe(.12f, .9f), new Keyframe(.5f, 1), new Keyframe(.88f, .9f), new Keyframe(1, .1f));
            public Cut(Unraveller o, Vector2 a, Vector2 b_, float warn, float live, float W, string sfx) : base(o.g, a.x, a.y, 1, 1, "cut")
            {
                this.o = o; A = a; B = b_; this.warn = warn / o.speedMul; this.live = live; this.W = W; this.sfx = sfx; LineRenderer L(int order, Material m) { var l = Art.Thread(tr, .1f, order); l.sharedMaterial = m; l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; l.positionCount = 5; for (int i = 0; i < 5; i++) { var q = Vector2.Lerp(a, b_, i / 4f); l.SetPosition(i, U.W(q.x, q.y)); } l.widthCurve = Lens; l.enabled = false; return l; }
                halo = L(Art.Actor + 10, o.soft); rim = L(Art.Actor + 11, Art.Unlit); core = L(Art.Actor + 12, Art.Unlit); chalk = o.WarnLine(a.x, a.y, b_.x, b_.y, W + 4, warn);
            }
            /// Only the light of it, where the shears have just closed.
            public Cut(Unraveller o, Vector2 a, Vector2 b_) : this(o, a, b_, 0, .07f, 11, null) { show = true; chalk.dead = true; }
            readonly bool show; public void End() { if (end < 0) end = age; chalk.dead = true; } public override bool Harmful => on && end < 0 && !show;
            public override IEnumerable<Box> HitBoxes() { var hb = bead.Hurtbox; var q = new Vector2(bead.cx, bead.cy); var d = B - A; var c = A + d * Mathf.Clamp01(Vector2.Dot(q - A, d) / Max(1, d.sqrMagnitude)); if ((q - c).magnitude < W * .5f + Min(hb.w, hb.h) * .45f) yield return hb; }
            public override void Step(float dt) { if ((o.dead || o.mode != "fight") && end < 0) End(); if (end >= 0) { if (age > end + .25f) dead = true; return; } if (!on && age >= warn) { on = true; chalk.dead = true; if (sfx != null) { g.snd.Play(sfx, 1.2f); g.cam.AddTrauma(.18f); } if (!show) { var m = Vector2.Lerp(A, B, .6f); g.fx.Spark(m.x, m.y, 8, Pale, 420); } } if (age >= warn + live) End(); }
            public override void Render(float a, float dt) { halo.enabled = rim.enabled = core.enabled = on; if (!on) return; float f = end < 0 ? 1 : Mathf.Clamp01(1 - (age - end) / .25f), k = Mathf.Clamp01((age - warn) / .06f) * f * W / 32; halo.widthMultiplier = k * 5.5f; rim.widthMultiplier = k * 1.7f; core.widthMultiplier = k * 1.15f; halo.startColor = halo.endColor = Vio.A(.6f * f); rim.startColor = rim.endColor = Lilac; core.startColor = core.endColor = Ink; }
        }

        // ================================================================= a hollow copy: it cuts once, a lunge or a slit, then comes apart. One Bonk unmakes it
        class Copy : Mob
        {
            readonly Unraveller o; readonly Puppet doll; readonly bool slash; readonly Transform body; float t, aim; string state = "wait"; Fx.LineWarning mark; Vector2 v; const float DASH = 440;
            public Copy(Unraveller o, Vector2 at, float delay, bool slash) : base(o.g, at.x - 60, at.y - 120, 120, 240, "copy") { this.o = o; this.slash = slash; t = -delay; hittable = harmful = false; hp = maxHp = 1; body = Kit.Node("body", tr); doll = new Puppet(new Rig(body, "boss/unraveller", Art.Actor)) { solid = 0, broken = o.doll.broken, tint = new Color(.8f, .62f, 1, .62f) }; }
            void Go(string s) { state = s; t = 0; }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight") { Vanish(); return; } t += dt; doll.Step(dt); doll.gap = Mathf.Max(0, o.G - (y + h)); if (t < 0) return; if (state is "wait" or "tele") facing = DirToPlayer();
                switch (state)
                {
                    case "wait": doll.solid = Min(1, t / .3f); hittable = t > .2f; if (t > .5f) { Go("tele"); doll.To("midWind"); g.snd.Play("charge", .7f, 1.3f); if (!slash) mark = o.WarnLine(cx, cy, cx, cy, 74, .7f * o.speedMul); } break;
                    case "tele": if (t < .42f) aim = Atan2(bead.cy - cy, bead.cx - cx); if (mark != null) { mark.a = new Vector2(cx, cy); mark.b = new Vector2(Clamp(cx + Cos(aim) * DASH, o.L0 + 40, o.L1 - 40), Min(cy + Sin(aim) * DASH, o.G - 40)); } if (t > .7f) { facing = Cos(aim) < 0 ? -1 : 1; Go("act"); doll.To("mid"); doll.Snap(); if (slash) o.Through(new Vector2(cx, cy), aim, .45f, 14); else { g.snd.Play("dash"); g.snd.Play("slash", .8f, 1.2f); } } break;
                    case "act": harmful = !slash && t < .42f; if (harmful) { x = Clamp(x + Cos(aim) * DASH / .42f * dt, o.L0, o.L1 - w); y = Min(y + Sin(aim) * DASH / .42f * dt, o.G - h + 60); } if (t > (slash ? .85f : .6f)) { harmful = false; Go("fade"); } break;
                    case "fade": hittable = false; doll.solid = Max(0, 1 - t / .3f); if (t > .3f) dead = true; break;
                }
            }
            public void Vanish() { if (dead) return; dead = true; if (mark != null) mark.dead = true; g.fx.Bits(cx, cy, 16, Pale, 320); g.fx.Ring(cx, cy, 10, 70, .4f, Vio); } public override bool OnBonk(float dmg, int dir) { if (!hittable) return false; g.snd.Play("tangleFree"); Vanish(); return true; } public override void Hurt(float dmg, int dir, string src) { if (hittable) Vanish(); }
            public override IEnumerable<Box> HurtBoxes() { yield return new Box(x + 20, y - 10, w - 40, h - 10); } public override IEnumerable<Box> HitBoxes() { yield return new Box(cx - 40, cy - 45, 80, 90); }
            public override void Render(float a, float dt) { base.Render(a, dt); body.localScale = new Vector3(-facing, 1, 1); body.localPosition = new Vector3(0, Mathf.Max(0, y + h + 8 - o.G) / 32, 0); doll.Draw(dt); }
        }
    }
}
