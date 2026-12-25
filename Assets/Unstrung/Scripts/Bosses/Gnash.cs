using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// Queen of the Warrens. The hive is her body: she digs it, breeds it, reaps whatever crawls into it, and when it is threatened she takes to the air.
    /// She swallowed a great bead to keep it from thieves; it is still shining in there.
    /// At first there are only her young, sitting on a heap. She is under the heap. She will drop everything to catch an egg, which is how to get at her;
    /// and when she cannot stand any more they pick her up on threads and carry her.
    [BossId("gnash")]
    public class Gnash : Boss
    {
        static readonly Color Lime = Palette.Css("#d8ff5a"), Honey = Palette.Css("#ffcf54"), Velvet = Palette.Css("#743c69"); const string A_ = "boss/gnash.";
        const string DroneJ = "{\"id\":\"gnash_drone\",\"name\":\"Brood Drone\",\"hp\":22,\"dmg\":1,\"size\":[30,26],\"behavior\":\"swarm\",\"params\":{\"speed\":150,\"accel\":520,\"sight\":2000},\"weight\":1.2}", LarvaJ = "{\"id\":\"gnash_larva\",\"name\":\"Brood Larva\",\"hp\":20,\"dmg\":1,\"size\":[34,22],\"behavior\":\"hopper\",\"params\":{\"interval\":1.1,\"vx\":170,\"vy\":520},\"weight\":1}";
        // the pose eases toward its targets. Arms: degrees below straight ahead, upper arm then blade; the folded blade lies at -188, back under the chest.
        const int Rear = 0, Mand = 1, Swell = 2, Throat = 3, Fly = 4, Crouch = 5, Reach = 6, Tail = 7, Open = 8, N1 = 9, N2 = 10, F1 = 11, F2 = 12, Count = 13; readonly float[] now = new float[Count], want = new float[Count];
        static readonly Vector2 Fold = new Vector2(14, -188), Raise = new Vector2(-64, -128), High = new Vector2(-92, -104), Swept = new Vector2(24, 13), Stuck = new Vector2(27, 9), Limp = new Vector2(52, 8), Plunge = new Vector2(40, 66);
        float sink, walk, ox, shiver, wake, strikeT; bool flying, frenzy; int airN; float moundX = -1, moundK; readonly List<Egg> eggs = new List<Egg>(); readonly SpriteRenderer mound, fissure; readonly SortingGroup order; readonly UnityEngine.Rendering.Universal.Light2D lamp;

        public Gnash(Game g, Marker m) : base(g, m, new BossCfg { id = "gnash", music = "boss_keeper", w = 190, h = 124, glints = 300, introTime = 2, staged = true, meet = 7.4f, stagger = 80, staggerWindow = 2.4f, staggerTime = 1.4f, scale = .95f, warn = new Color(1, .82f, .4f) })
        {
            if (dead) return; ox = x; DB.Minion(DroneJ); DB.Minion(LarvaJ); trigger = new Box(cx - 430, arena.y, 860, arena.h); Rest(); want[Crouch] = 1.5f; for (int i = 0; i < Count; i++) now[i] = want[i];
            mound = Art.Put(g.actors, A_ + "mound", Art.Actor + 3); fissure = Art.Put(g.actors, A_ + "fissure.glow", Art.Actor + 4, default, 1, 0, false); mound.enabled = fissure.enabled = false; if (rig == null) return; order = rig.root.GetComponent<SortingGroup>(); lamp = Art.Lamp(body, Honey, .8f, 7.5f, new Vector2(2.3f, 2.4f));
            string[] names = { "wingB", "wing2B", "fem0", "tib0", "fem1", "tib1", "armB", "bladeB", "sting", "belly", "rip", "belly.glow", "wing2", "wing", "thorax", "ruff", "ant1", "ant2", "throat", "jawL", "jawU", "head", "eyes.glow", "eyes", "hot", "fem2", "tib2", "fem3", "tib3", "arm", "blade" };
            for (int i = 0; i < names.Length && i < rig.root.childCount; i++) { var t = rig.root.GetChild(i); part[names[i]] = t; pic[names[i]] = t.GetComponent<SpriteRenderer>(); } Nest(); far = new[] { "wingB", "wing2B", "fem0", "tib0", "fem1", "tib1", "armB", "bladeB" };
        }
        public override void Gone() { foreach (var k in kids) k.Kill(); kids.Clear(); foreach (var k in bearers) k.Kill(); bearers.Clear(); foreach (var l in ropes) if (l) Kit.Kill(l.gameObject); ropes.Clear(); foreach (var r in heap) if (r) Kit.Kill(r.gameObject); heap.Clear(); foreach (var q in peeps) if (q.r) Kit.Kill(q.r.gameObject); peeps.Clear(); foreach (var q in combs) { Kit.Kill(q.r.gameObject); Kit.Kill(q.a.gameObject); Kit.Kill(q.b.gameObject); room.dyn.Remove(q.solid); } combs.Clear(); if (gloom) Kit.Kill(gloom.gameObject); if (shade) Kit.Kill(shade.gameObject); if (mound) Kit.Kill(mound.gameObject); if (fissure) Kit.Kill(fissure.gameObject); foreach (var s in smears) if (s.r) Kit.Kill(s.r.gameObject); smears.Clear(); }

        // ================================================================= body
        float GY => groundY; float F => speedMul / 60; float Lo => arena.x; float Hi => arena.x + arena.w; float FlyY => Max(arena.y + 80, GY - h - 200); float ClampX(float X) => Clamp(X, Lo + 40, Hi - w - 40); float Front(float W, float gap) => facing > 0 ? cx + gap : cx - gap - W;
        Vector2 Mouth => new Vector2(cx + facing * (118 - now[Rear] * 16 + now[Reach] * 26), y + h - 66 - now[Rear] * 44 + now[Crouch] * 14); Vector2 Belly => new Vector2(cx - facing * 78, y + h - 84); Vector2 Tip => new Vector2(Clamp(cx - facing * 178, Lo + 30, Hi - 30), y + h - 92 - now[Swell] * 10);
        void Near(Vector2 v) { want[N1] = v.x; want[N2] = v.y; } void Far_(Vector2 v) { want[F1] = v.x; want[F2] = v.y; } void Both(Vector2 v) { Near(v); Far_(v); }
        void Rest() { for (int i = 0; i < N1; i++) want[i] = 0; want[Mand] = .15f; Both(Fold); }
        void Dirt(float X, int n, float sp = 190) { fx.Dust(X, GY, (n + 1) / 2, look.dust, sp, -1.57f, 2.2f, .5f); fx.Bits(X, GY - 4, n + n / 2, Palette.Css("#8d7a33"), sp * 1.6f, -1.57f, 1.8f, .2f, .6f); }
        void Ichor(Vector2 p, int n, float sp = 200, float ang = -1.57f, float spread = TAU) => fx.Bits(p.x, p.y, n, Lime, sp, ang, spread, .18f, .5f);
        protected override Box BodyBox() => sink > .5f ? new Box(-9999, -9999, 1, 1) : new Box(x + 14, y + 10 + sink * h, w - 28, h - 10 - sink * h * .9f);
        public override IEnumerable<Box> HitBoxes() { if (dead || mode != "fight") yield break; if (!stunned && sink <= .5f && !holding) yield return feet != 0 ? new Box(cx - 46, cy - 56, 92, 112) : new Box(cx - 58, y + 30, 116, h - 34); foreach (var q in hits) yield return q; }   // touching her hurts at the chest, not at the lace or under the chin
        public override IEnumerable<Box> HurtBoxes()
        {
            if (feet != 0 && !dead) { yield return new Box(cx - 62, cy - 100, 124, 200); yield break; } var q = BodyBox(); yield return q; if (dead || sink > .5f) yield break; var m = Mouth; float a = cx + facing * 40, b1 = m.x + facing * 14; yield return new Box(Min(a, b1), m.y - 74, Abs(b1 - a), 100); yield return new Box(facing > 0 ? cx - 168 : cx + 60, y + 14, 108, 88);
        }
        // ================================================================= the young
        /// A larva or a drone that is only there to be looked at.
        class Kid { public Rig rig; public Transform root; public float x, y, hop, ph, size = 1, a = 1; public int face = -1; public bool gone; public void Kill() { if (root) Kit.Kill(root.gameObject); } }
        readonly List<Kid> kids = new List<Kid>(), bearers = new List<Kid>(); readonly List<SpriteRenderer> heap = new List<SpriteRenderer>(); readonly List<Vector2> heapAt = new List<Vector2>(); readonly List<LineRenderer> ropes = new List<LineRenderer>();
        class Peep { public SpriteRenderer r; public float x, y, k, ph, size; } readonly List<Peep> peeps = new List<Peep>(); float watch;
        class Comb { public SpriteRenderer r; public LineRenderer a, b; public DynSolid solid; public float x, y, w, drop; } readonly List<Comb> combs = new List<Comb>(); SpriteRenderer gloom, shade; float gloomK, gloomTo, shadeK, crumbT; bool leaning;
        Kid Child(string id, int ord, float X, float Y, float size) { var k = new Kid { root = Kit.Node("kid", g.actors), x = X, y = Y, ph = Rand(0, 6), size = size }; k.rig = new Rig(k.root, id, ord, 1); return k; }
        void Nest()
        {
            sink = 1; moundX = cx; moundK = 1; hittable = false; for (int i = 0; i < 6; i++) { float dx = (i - 2.5f) * 25, up = 34 - Abs(i - 2.5f) * 9 + (i % 2) * 6; heapAt.Add(new Vector2(dx, up)); var r = Art.Put(g.actors, A_ + "egg", Art.Actor + 4, U.W(cx + dx, GY - up), .62f, (i - 2.5f) * -9); heap.Add(r); }
            foreach (var (dx, f) in new[] { (-96f, -1), (104f, 1), (-134f, 1), (146f, -1) }) kids.Add(Child("foe/gnash_larva", Art.Actor + 5, cx + dx, GY, 1)); for (int i = 0; i < 4; i++) kids[i].face = i % 2 == 0 ? -1 : 1;
            for (int i = 0; i < 34; i++) { float X = arena.x + 60 + (arena.w - 120) * ((i * 13 % 34 + .5f) / 34), Y = GY - 110 - (i * 7 % 11) * 34; peeps.Add(new Peep { x = X, y = Y, ph = i * 1.7f, size = .5f + (i * 5 % 7) * .06f, r = Art.Put(g.actors, A_ + "peek.glow", Art.Guide - 2, U.W(X, Y), .6f, 0, false) }); } gloom = Art.Put(g.actors, "fx/white", Art.Guide - 5, default, 1, 0, false); gloom.enabled = false; shade = Art.Put(g.actors, A_ + "shade", Art.Prop - 1); shade.enabled = false; Young(0);
        }
        void Young(float dt)
        {
            foreach (var k in kids) { k.ph += dt; if (k.gone) k.a = Max(0, k.a - dt * 2.5f); float up = k.hop > 0 ? Sin(Min(1, k.hop) * PI) * 26 : 0; if (k.hop > 0) k.hop = k.hop - dt * 3.4f; k.root.position = U.W(k.x, k.y - up); k.root.localScale = new Vector3(-k.face * k.size, k.size * (1 + Sin(k.ph * 5) * .04f), 1); k.root.gameObject.SetActive(k.a > .02f); k.rig.shut = Sin(k.ph * 1.3f) > .97f; k.rig.Pose(dt); foreach (var r in k.root.GetComponentsInChildren<SpriteRenderer>()) r.color = r.color.A(k.a); }
            for (int i = 0; i < heap.Count; i++) if (heap[i] && mode is "dormant" or "intro") { float b = Sin(age * 2 + i * 1.3f) * .02f; heap[i].transform.localScale = new Vector3(.62f + b, .62f - b, 1); }
            int open_ = 0; foreach (var q in peeps) { bool on = open_++ < watch; q.ph += dt; q.k = Mathf.MoveTowards(q.k, on ? 1 : 0, dt * (on ? 1.8f : .7f)); q.r.enabled = q.k > .02f; if (!q.r.enabled) continue; float dx = Mathf.Clamp((bead.cx - q.x) / 300, -1, 1), lid = Sin(q.ph * 1.1f) > .985f ? .1f : 1; q.r.transform.position = U.W(q.x + dx * 6, q.y); q.r.transform.localScale = new Vector3(q.size, q.size * lid * q.k, 1); q.r.color = Color.white.A(q.k * .85f); }
            gloomK = Mathf.MoveTowards(gloomK, gloomTo, dt * .7f); gloom.enabled = gloomK > .01f; if (gloom.enabled) { var p = g.cam.cam.transform.position; gloom.transform.position = new Vector3(p.x, p.y, 0); gloom.transform.localScale = new Vector3(60, 40, 1); gloom.color = new Color(.07f, .035f, .09f, gloomK); }
            foreach (var q in combs) { q.drop = Mathf.MoveTowards(q.drop, 1, dt * 1.6f); float e = 1 - (1 - q.drop) * (1 - q.drop), Y = Lerp(arena.y - 160, q.y, e) + Sin(age * 1.1f + q.x) * 2; q.solid.active = q.drop >= 1; q.r.transform.position = U.W(q.x, Y); int i = 0; foreach (var l in new[] { q.a, q.b }) { float X = q.x + (i++ == 0 ? -.415f : .415f) * q.w; l.positionCount = 2; l.SetPosition(0, U.W(X, Y)); l.SetPosition(1, U.W(X, arena.y - 60)); } }
            Where(dt);
            // those who carry her
            float bx = cx, by = y; for (int i = 0; i < bearers.Count; i++)
            {
                var k = bearers[i]; float u = i - (bearers.Count - 1) / 2f; k.ph += dt; float tx = bx + u * 58, ty = Max(arena.y + 24, by - 128 + Abs(u) * 16 + Sin(k.ph * 6) * 5); if (slack) ty = Max(arena.y + 24, FlyY - 128 + Abs(u) * 16 + Sin(k.ph * 15) * 8); if (k.gone) { ty = arena.y - 120; tx += u * 90; } float d = U.Damp(slack ? 5 : 11, dt); k.x += (tx - k.x) * d; k.y += (ty - k.y) * d; k.root.position = U.W(k.x, k.y); k.face = bead.cx < k.x ? -1 : 1; k.root.localScale = new Vector3(-k.face, 1, 1); k.rig.look = rig.look; k.rig.Pose(dt); var l = ropes[i]; l.enabled = carried && !k.gone; if (!l.enabled) continue;
                Vector2 at = new Vector2(bx + facing * -10 + u * 40, by + 34 - (2.5f - Abs(u)) * 7), top = new Vector2(k.x, k.y + 8); float L = Hypot(top.x - at.x, top.y - at.y), sag = slack ? 46 : Max(0, 14 - L * .05f); l.positionCount = 7; for (int j = 0; j < 7; j++) { float v = j / 6f; l.SetPosition(j, U.W(Lerp(top.x, at.x, v) + (slack ? Sin(v * 9 + i) * 8 : 0), Lerp(top.y, at.y, v) + Sin(v * PI) * sag)); }
            }
        }

        /// Above the floor she throws a shadow on it. Out of the picture the lens leans over to take her in, and if that is not enough, crumbs of comb come down at the edge she is behind.
        void Where(float dt)
        {
            float up = GY - y - h; bool high = mode == "fight" && sink < .3f && (up > 24 || feet != 0); shadeK = Mathf.MoveTowards(shadeK, high ? 1 : 0, dt * 5); shade.enabled = shadeK > .02f; if (shade.enabled) { float k = Mathf.Clamp01(up / 420); shade.transform.position = U.W(Clamp(cx, Lo + 30, Hi - 30), GY - 9); shade.transform.localScale = new Vector3(1.6f - k * .4f, 1.25f, 1); shade.color = Color.white.A(shadeK * (1 - k * .2f)); }
            if (mode != "fight") { if (leaning) { leaning = false; if (mode != "dying") g.cam.focus = null; } return; } float dx = cx - bead.cx, full = 27.5f; bool far = Abs(dx) > 430 && sink < .5f && !out_ && hittable; if (far && (g.cam.focus == null || leaning)) { leaning = true; float baseHalf = CameraRig.ViewH / 2 * g.cam.cam.aspect * Game.ArenaZoom, need = Abs(dx) / 64 + 4.5f; g.cam.focusZoom = Clamp(need / baseHalf, 1, 1.32f); g.cam.focus = new Vector2(bead.cx + Clamp(dx / 2, -(baseHalf * g.cam.focusZoom - 3.5f) * 32, (baseHalf * g.cam.focusZoom - 3.5f) * 32), Min(bead.cy, GY - 150) - 20); } else if (leaning) { leaning = false; g.cam.focus = null; }
            float edge = g.cam.HalfW * 32, mid = g.cam.pos.x * 32; crumbT -= dt; bool climbing = crawl || feet != 0; if ((Abs(cx - mid) > edge - 20 || climbing) && sink < .5f && crumbT < 0) { crumbT = .07f; float X = Abs(cx - mid) > edge - 20 ? mid + (cx > mid ? edge - Rand(6, 60) : -edge + Rand(6, 60)) : cx + Rand(-50, 50), Y = Abs(cx - mid) > edge - 20 ? GY - Rand(180, 420) : cy; bool off = Abs(cx - mid) > edge - 20; fx.Bits(X, Y, off ? 4 : 2, Palette.Css("#f0dc86"), 120, 1.57f, .7f, off ? .6f : .3f, 1.2f); if (Rnd() < (off ? .8f : .35f)) fx.Dust(X, GY, off ? 4 : 2, look.dust, 150); if (off && Rnd() < .3f) Shake(1.5f, .1f); if (Rnd() < .12f) Sfx("rustle", .3f, 1.3f); }
        }

        // ================================================================= waking
        /// Nobody home but the children: four of them round a heap of eggs, all a little pleased to have a visitor.
        protected override void Idle(float dt)
        {
            sink = 1; moundX = cx; want[Crouch] = 1.5f; Ease(dt); foreach (var k in kids) { if (Abs(bead.cx - k.x) < 700) k.face = bead.cx < k.x ? -1 : 1; if (k.hop <= 0 && Rnd() < dt * .7f) k.hop = 1; }
        }
        float homeX; int ds; bool up_;
        protected override void OnStart() { homeX = cx; ds = bead.cx < cx ? -1 : 1; sink = 1; moundX = cx; facing = ds; }
        void OutOf(float n) { up_ = true; moundX = -1; Sfx("rockBreak", .8f, .8f); Shake(5, .5f); Dirt(cx - 60, 14, 300); Dirt(cx + 60, 14, 300); for (int i = 0; i < heap.Count; i++) if (heap[i]) heap[i].sortingOrder = Art.Actor + 3; }
        void Carry(float k)
        {   // the eggs go with her, into the net under her
            for (int i = 0; i < heap.Count; i++) if (heap[i]) { var b = Belly; float e = k * k * (3 - 2 * k), X = Lerp(homeX + heapAt[i].x, b.x, e), Y = Lerp(GY - heapAt[i].y, b.y, e) - Sin(e * PI) * 60; heap[i].transform.position = U.W(X, Y); if (k > .8f) { float q = 1 - (k - .8f) / .2f; heap[i].transform.localScale = Vector3.one * .62f * q; } if (k >= 1) heap[i].enabled = false; }
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float a) => t > a && t - dt <= a; void Roar_() { want[Crouch] = 0; want[Rear] = 1; want[Swell] = 1; want[Fly] = .8f; want[Mand] = .7f + Sin(t * 34) * .3f; Near(High); Far_(Raise); }
            if (Met)
            {
                if (At(.05f)) foreach (var k in kids) { k.hop = 1; k.face = k.x < cx ? -1 : 1; } if (t > .15f) foreach (var k in kids) { k.x += k.face * 330 * dt; if (k.hop <= 0) k.hop = 1; k.gone = t > .7f; } if (At(.35f)) OutOf(1); if (up_) { sink = Max(0, 1 - (t - .35f) / .4f); wake = Mathf.MoveTowards(wake, 1, dt * 4); Carry(Mathf.Clamp01((t - .35f) / .6f)); }
                if (t > .8f && t < 1.6f) Roar_(); else if (t >= 1.6f) Rest(); if (At(.95f)) { Sfx("screech", .6f, .8f); Shake(5, .4f); var m = Mouth; fx.Ring(m.x, m.y, 30, 300, .7f, Lime); } return;
            }
            // the children come and have a look
            for (int i = 0; i < kids.Count; i++)
            {
                var k = kids[i]; float at = 1 + i * .28f, near = bead.cx - ds * (44 + i * 42); if (t < at) { k.face = bead.cx < k.x ? -1 : 1; if (t - dt <= at - .5f && t > at - .5f) { k.hop = 1; Sfx("tick", .4f, 1.5f + i * .13f); } }
                else if (t < 3.9f) { float d = near - k.x; if (Abs(d) > 5) { k.face = d < 0 ? -1 : 1; k.x += Clamp(d, -250 * dt, 250 * dt); if (k.hop <= 0) k.hop = 1; } else { k.face = bead.cx < k.x ? -1 : 1; if (k.hop <= 0 && Rnd() < dt * 1.4f) k.hop = 1; } }
                else if (t < 4.75f) { if (t - dt <= 3.9f) k.hop = 0; k.face = homeX < k.x ? -1 : 1; }   // they have heard something
                else { float d = homeX + (i - 1.5f) * 34 - ds * 30 - k.x; k.face = d < 0 ? -1 : 1; k.x += Clamp(d, -520 * dt, 520 * dt); if (Abs(d) > 5) { if (k.hop <= 0) k.hop = 1; } else { k.face = ds; if (t > 6.5f) k.gone = true; } }
            }
            if (t > .8f && t < 4.8f) bead.m.facing = kids[0].x < bead.cx ? -1 : 1; if (At(3.1f) && bead.m.grounded) { bead.m.vy = -320; bead.Impulse(.78f, 1.25f); Sfx("jump"); kids[0].hop = 1; }
            if (At(3.9f)) { Sfx("rustle", .6f, .5f); Shake(1.5f, .4f); } if (At(4.6f)) { Sfx("rustle", .9f, .45f); Shake(3, .5f); fissure.enabled = true; watch = 9; } if (t > 4.6f && !up_ && Rnd() < .3f) Dirt(homeX + Rand(-90, 90), 1, 120); if (up_ || t < 4.6f) fissure.enabled = false;
            // and the heap gets up
            if (t > 5.3f && !up_) OutOf(1); if (up_) { float k = Mathf.Clamp01((t - 5.3f) / .75f); sink = 1 - (1 - (1 - k) * (1 - k)); wake = Mathf.MoveTowards(wake, t > 5.9f ? 1 : 0, dt * 4); Carry(Mathf.Clamp01((t - 5.3f) / .9f)); if (t < 6.25f) { want[Crouch] = .9f; want[Rear] = -.3f; want[Swell] = .6f; Near(Raise); } else if (t < 7.1f) Roar_(); else Rest(); }
            if (t > 6.35f && !Revealed) { Reveal(); Shake(6, .6f); g.cam.Punch(1); var m = Mouth; fx.Ring(m.x, m.y, 30, 380, .8f, Lime); Mood("#fff3c8", 1, .8f); }
            bool wide = t > 5.2f; g.cam.focus = new Vector2(Lerp(bead.cx, homeX, wide ? .6f : t < 1.2f ? .55f : .25f), GY - (wide ? 170 : 100)); g.cam.focusZoom = wide ? .86f : .62f; if (t > 7.2f) { g.cam.focus = null; watch = 0; }
        }
        protected override void OnInterrupt()
        {
            foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly && !(z is Pool)) z.dead = true; moundX = -1; sink = 0; flying = false; noStagger = false; tele = 0; hittable = harmful = mode == "fight"; holding = false; drift = 0; if (ball != null) { if (!ball.dead) ball.Pop(); ball = null; } x = Clamp(x, Lo + 4, Hi - w - 4); fissure.enabled = false; Rest(); if (carried) { flying = noPhysics = noStagger = true; slack = false; if (mode != "fight") noPhysics = false; }
        }
        public override void Hurt(float dmg, int dir, string src) { if (want[Open] >= 1) dmg *= 1.6f; base.Hurt(dmg, dir, src); if (hittable && mode == "fight") Last(hp / maxHp); }
        void Last(float left) { if (!carried && !down && phase >= 3 && mode == "fight" && left <= .16f) { down = true; Interrupt(Faint()); } }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(Roar(n)); }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.5f); Sfx("screech", .8f, 1.3f); g.SlowMo(.3f, .35f); Shake(8); var b0 = Belly; Ichor(b0, 16, 380); fx.Bits(cx, cy, 16, Velvet, 420); want[Crouch] = want[Open] = 1; want[Mand] = .7f; Near(Limp); Far_(Stuck); shiver = .4f; for (float t = 0; t < 1.2f && !grounded; t += 1 / 60f) yield return null; yield return cfg.staggerTime; stunned = false; Rest(); yield return .25f;
        }
        IEnumerator Roar(int n)
        {
            noStagger = true; hittable = false; for (float t = 0; t < 1.2f && !grounded; t += 1 / 60f) yield return null; FacePlayer(); want[Rear] = want[Mand] = want[Swell] = 1; want[Fly] = .7f; Both(High); tele = .7f; yield return .35f; Sfx("screech", .7f, .8f); Sfx("bossRoar", .9f); if (n == 2) Dig(); else Hive(); Shake(8, .7f); g.cam.Punch(1); g.SlowMo(.25f, .45f); shiver = .9f; var m = Mouth; fx.Ring(m.x, m.y, 20, 340, .7f, Lime); cracked = n - 1;
            fx.Bits(m.x - facing * 40, m.y - 60, 18, Palette.Bone, 460); if (n > 2) { frenzy = true; Sfx("burst", 1.4f, .7f); g.hud.Flash(Honey.A(.35f), .5f); var a = Belly; fx.Spark(a.x, a.y, 30, Honey, 520); fx.Bits(a.x, a.y, 26, Velvet, 520, -1.57f, TAU, .3f, 1); fx.Fluff(a.x, a.y, 14, Palette.Cotton, 360); fx.Ring(a.x, a.y, 20, 260, .6f, Honey); }
            yield return .6f; if (n == 2) for (int i = 0; i < 2; i++) { Drone(); yield return .2f; } Rest(); yield return .5f; hittable = true; noStagger = false; Chain(n > 2 ? "takeoff" : "cradle");
        }
        int cracked;
        protected override void OnDeath() { soft = carried; OnInterrupt(); flying = noPhysics = false; gloomTo = 0; foreach (var e in eggs.ToArray()) e.Pop(); Mourn(); want[Crouch] = 1.4f; want[Open] = 1; want[Mand] = .5f; Both(Limp); cracked = 2; g.cam.focus = new Vector2(cx, cy); g.cam.focusZoom = .85f; }
        protected override void OnFinish() { g.cam.focus = null; foreach (var q in combs) { q.solid.active = false; fx.Scrap(q.r, 0); q.r.enabled = q.a.enabled = q.b.enabled = false; } g.hud.Banner("The Broodmother lies still", "The eggs at the back are warm. Leave them be."); }

        float fallV;
        void Ease(float dt)
        {
            for (int i = 0; i < Count; i++) now[i] += (want[i] - now[i]) * U.Damp(i >= N1 ? strikeT > 0 ? 48 : 11 : i == Mand || i == Reach || i == Tail ? 22 : 12, dt); if (shiver > 0) shiver -= dt; if (strikeT > 0) strikeT -= dt; float d = Hypot(x - ox, y - oy); ox = x; oy = y; if (feet == 0 && !crawl) d = Abs(d) < 60 && flying ? 0 : d; if (d < 60) walk += d * .055f; moundK += ((moundX >= 0 ? 1 : 0) - moundK) * U.Damp(14, dt);
            eggs.RemoveAll(e => e.dead); if (mode == "dying") { if (y < GY - h - 1) { fallV = soft ? Min(fallV + 300 * dt, 150) : Min(fallV + 1500 * dt, 1200); vy = 0; y = Min(y + fallV * dt, GY - h); if (y >= GY - h) { grounded = true; if (soft) { Shake(2); Dirt(cx, 6); Sfx("land"); } else { Shake(9); Dirt(cx, 16); Sfx("slam", 1.2f, .8f); } } } Gather(dt); g.cam.focus = new Vector2(cx, cy); }
        }
        protected override void Think(float dt)
        {
            for (int i = timers_.Count - 1; i >= 0; i--) { var q = timers_[i]; q.t -= dt; timers_[i] = q; if (q.t <= 0) { timers_.RemoveAt(i); q.f(); } } if (drift != 0 && grounded && !stunned) { if (drift < 0 && x < Lo + 70 || drift > 0 && x + w > Hi - 70) drift = 0; vx = drift * speedMul; } if (sink > .3f) return; if (Rnd() < dt * (frenzy ? 5 : 1.6f)) { var m = Mouth; fx.Bits(m.x, m.y + 10, 1, Lime, 30, 1.57f, .4f, .15f, .7f); } if (frenzy && Rnd() < dt * 9) { var a = Belly; fx.Spark(a.x + Rand(-46, 46), a.y + 12, 1, Honey, 70, 1.57f, 1, .13f, .8f); }
        }
        public override void Step(float dt) { base.Step(dt); if (dead) return; if (mode != "dormant") Ease(dt); if (gloom) Young(dt); }

        class Smear { public SpriteRenderer r; public float t, max; } readonly List<Smear> smears = new List<Smear>();
        /// The torn-paper trail of a blade, centred at X, Y, W by H pixels.
        void Trail(string art, float X, float Y, float W, float H, float life = .2f) { var r = Art.Put(g.actors, A_ + art, Art.Actor + 6, U.W(X, Y), 1, 0, false); var b = r.sprite.bounds.size; r.transform.localScale = new Vector3(W / 32 / b.x * -facing, H / 32 / b.y, 1); smears.Add(new Smear { r = r, max = life }); }
        // ================================================================= the brood
        /// A stocking toe with somebody in it. Bonk it before it hatches.
        class Egg : Mob
        {
            readonly Gnash q; float hatch, flash; bool landed; readonly float whole; readonly SpriteRenderer pic, crack;
            public Egg(Gnash q, float X, float Y, Vector2 v) : base(q.g, X - 17, Y - 22, 34, 44, "egg") { this.q = q; vx = v.x; vy = v.y; harmful = false; hp = maxHp = Mathf.Round(16 * (q.echo ? 1.4f : 1)); hatch = whole = q.phase > 2 ? 4.2f : 5.2f; pic = Art.Put(tr, A_ + "egg", Art.Actor + 2, new Vector2(0, -.06f)); crack = Art.Put(tr, A_ + "eggcrack", Art.Actor + 3, new Vector2(0, -.06f)); crack.enabled = false; q.eggs.Add(this); }
            public override float Weight => 3; public override void Step(float dt)
            {
                flash -= dt; var r = Physics(dt, 1500, 1100); if (r.hitX) vx = 0; if (r.floor && !landed) { landed = true; vx = 0; g.snd.Play("drop"); g.fx.Bits(cx, y + h, 6, Honey, 180, -1.57f, 2.4f); } if ((hatch -= dt) <= 0) Hatch();
            }
            public override bool OnBonk(float dmg, int dir) { Hurt(dmg, dir, "bonk"); return true; }
            public override void Hurt(float dmg, int dir, string src) { if (dead) return; hp -= dmg; flash = .1f; g.snd.Play("hit"); g.fx.Bits(cx, cy, 5, Honey, 220); if (hp <= 0) Pop(); }
            public void Pop() { if (dead) return; dead = true; g.snd.Play("potBreak"); g.fx.Bits(cx, cy, 14, Honey, 320); g.fx.Fluff(cx, cy, 8, Palette.Cotton, 240); g.fx.Pop(cx, cy, 90, Palette.Bone); }
            void Hatch()
            {
                dead = true; g.snd.Play("burst", .8f); g.fx.Bits(cx, cy, 14, Honey, 300, -1.57f, 2.6f); g.fx.Fluff(cx, cy, 5, Palette.Cotton, 200); if (q.dead || q.mode != "fight" || q.minions.FindAll(m => !m.dead && m.def.id == "gnash_larva").Count >= 4) return;
                var e = q.Summon("gnash_larva", Mathf.FloorToInt(cx / 32), Mathf.RoundToInt((y + h) / 32) - 1); if (e != null) { e.x = cx - e.w / 2; e.facing = bead.cx < e.cx ? -1 : 1; e.t = .6f; e.Jumped(); }
            }
            public override void Render(float a, float dt) { base.Render(a, dt); float u = Mathf.Clamp01(1 - hatch / whole), beat = Sin(age * (5 + u * 16)) * (.03f + u * .06f); pic.transform.localScale = crack.transform.localScale = new Vector3(1 + beat, 1 - beat, 1); tr.localRotation = Quaternion.Euler(0, 0, landed ? u > .6f ? Sin(age * 44) * u * 5 : 0 : -age * 500 * Sign(vx)); crack.enabled = u > .5f; crack.color = Color.white.A((u - .5f) * 2); pic.sharedMaterial = flash > 0 ? Art.Flash : Art.Lit; }
        }
        void Lay(float X, float T) { var p = Tip; X = Clamp(X, Lo + 60, Hi - 60); WarnFloor(X - 20, 40, T * speedMul, 50); g.Add(new Egg(this, p.x, p.y, ArcVel(p.x, p.y, X, GY - 22, T, 1500))); Sfx("throw"); Ichor(p, 6, 160); }
        void Drone() { var p = Tip; Sfx("buzz"); var e = Summon("gnash_drone", (int)(p.x / 32), (int)(p.y / 32)); if (e != null) { e.vx = -facing * 200; e.vy = -220; } Ichor(p, 8, 200); }
        int Brooding => eggs.Count + minions.FindAll(m => m.def.id == "gnash_larva").Count;

        /// Bile that landed: it lies there and stings for a second.
        class Pool : Shot
        {
            readonly Transform t; readonly SpriteRenderer s; readonly float whole; public Pool(Game g, float X, float Y, float life) : base(g, X, Y - 6, 0, 0, new Opt { art = "none", life = life, r = 0, boxW = 68, boxH = 12 }) { whole = life; s = Art.Put(tr, A_ + "pool", Art.Actor + 7, new Vector2(0, -.2f), .1f); t = s.transform; }
            public override void Render(float a, float dt) { base.Render(a, dt); float up = Mathf.Clamp01(age / .11f), end = Mathf.Clamp01(life / .25f); t.localScale = new Vector3(.76f * up, (.8f + Sin(age * 11) * .08f) * up * end, 1); s.color = Color.white.A(end); if (U.Chance(14)) g.fx.Bits(cx + Rand(-26, 26), cy, 1, Lime, 90, -1.57f, .5f, .12f, .5f); }
        }
        void Acid(float X, float Y, float VX, float VY, float grav) { var s = Fire(X, Y, VX, VY, new Opt { gravity = grav, art = A_ + "acid", r = 11, color = "#f2ffc4", noScale = true, onDie = p => { if (mode != "fight" || p.cy < GY - 60 || p.cy > GY + 20 || Pit(p.cx)) return; g.Add(new Pool(g, p.cx, GY, 1.05f)); Sfx("splash", .5f, 1.2f); Ichor(new Vector2(p.cx, GY - 6), 6, 220, -1.57f, 2.4f); } }); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            if (carried) { yield return new Attack("swing", () => Go(Swing()), 3); yield return new Attack("letgo", () => Go(LetGo()), 2.6f); yield return new Attack("strafe", () => Go(Strafe()), 1.1f); yield break; } float d = DistX(); bool behind = (bead.cx - cx) * facing < -30 && d < 290; int p = phase;
            if (p > 2)
            {
                yield return new Attack("strafe", () => Go(Strafe()), 3, () => flying); yield return new Attack("dive", () => Go(Dive()), 3, () => flying); yield return new Attack("bombs", () => Go(Bombs()), 1.6f, () => flying && Brooding < 3 && airN < 3); yield return new Attack("land", () => Go(Crash()), airN >= 3 ? 100 : 0, () => flying && airN > 0);
                yield return new Attack("takeoff", Takeoff, 4, () => !flying); yield return new Attack("cradle", () => Go(Cradle()), 1.6f, () => !flying); yield return new Attack("pounce", () => Go(Pounce()), 2, () => !flying && WallNear); yield return new Attack("reap", () => Go(Reap()), d < 260 ? 2 : 0, () => !flying); yield return new Attack("sting", () => Go(Sting()), behind ? 3 : 0, () => !flying); yield break;
            }
            yield return new Attack("reap", () => Go(Reap()), behind ? 1 : d < 260 ? 4 : .2f); yield return new Attack("sting", () => Go(Sting()), behind ? 5 : 0); yield return new Attack("burrow", () => Go(Burrow()), 2.2f); yield return new Attack("mortar", () => Go(Mortar()), d > 220 ? 2.2f : .9f); yield return new Attack("brood", () => Go(Brood()), p > 1 ? 1.6f : 1.2f, () => Brooding < 3); yield return new Attack("skitter", Skitter, d > 320 ? 2 : 0); yield return new Attack("vault", () => Go(Vault()), p > 1 ? 2.2f : 1.3f); yield return new Attack("pounce", () => Go(Pounce()), d > 200 ? 5 : 4, () => WallNear); yield return new Attack("cradle", () => Go(Cradle()), p > 1 ? 1.7f : 0);
        }
        IEnumerator Skitter() { FacePlayer(); Near(Raise); want[Crouch] = .4f; Sfx("rustle", 1.2f, 1.2f); for (float t = 0; t < .7f && DistX() > 210 && !hitWall; t += 1 / 60f) { vx = facing * 380 * speedMul; if (Rnd() < .3f) Dirt(cx - facing * 60, 1, 100); yield return null; } vx = 0; want[Crouch] = 0; Chain("reap"); }

        IEnumerator Reap()
        {   // low blade (jump it), a snap of the jaws at head height (stay down), and from phase 2 both blades held high, then brought down
            FacePlayer(); int f = facing; Near(Raise); want[Crouch] = .5f; want[Reach] = -.5f; tele = .5f; Sfx("rustle"); float x1 = Front(236, 26); Warn(x1, GY - 52, 236, 52, .5f); yield return Wind(.5f, 64);
            strikeT = .3f; Near(Swept); want[Reach] = 1.2f; want[Crouch] = .9f; Sfx("slash", 1.2f, .85f); Zone(x1, GY - 52, 236, 52, .12f); Trail("sweep", cx + f * 146, GY - 28, 246, 56); fx.Spark(cx + f * 240, GY - 8, 8, Palette.Bone, 420, f > 0 ? -.5f : PI + .5f, 1); Dirt(cx + f * 150, 5); yield return .22f;
            FacePlayer(); f = facing; Near(Fold); want[Rear] = .5f; want[Mand] = 1; want[Crouch] = 0; want[Reach] = -.9f; tele = .42f; Sfx("screech", .9f, 1.1f); float x2 = Front(170, 60) + f * 80; Warn(x2, GY - 150, 170, 110, .42f); yield return Wind(.42f, 56);
            want[Rear] = -.15f; want[Reach] = 3.4f; Sfx("slash"); yield return Lunge(f, 80, .12f); want[Mand] = 0; Zone(Front(170, 60), GY - 150, 170, 110, .12f); Sfx("clink", 1, .7f); Shake(3); var m = Mouth; fx.Spark(m.x + f * 50, m.y, 9, Palette.Bone, 420); yield return .1f;
            if (phase > 1)
            {
                Both(Raise); for (int j = 0; j < 9; j++) { vx = -f * 400 * speedMul; yield return null; } vx = 0; FacePlayer(); f = facing; Both(High); want[Rear] = 1; want[Mand] = .5f; want[Reach] = -.4f; want[Fly] = .5f; tele = .8f; Sfx("charge"); float x3 = Front(250, 20); Warn(x3, GY - 130, 250, 130, .8f); yield return Wind(.8f, 90);
                strikeT = .3f; Both(Stuck); want[Rear] = -.3f; want[Crouch] = 1; want[Reach] = 1.2f; want[Fly] = 0; Sfx("slam", 1.2f); Shake(9, .3f); g.HitStop(.05f); g.cam.Kick(0, 6); Zone(x3, GY - 130, 250, 130, .14f); Trail("arc", cx + f * 162, GY - 76, 256, 152, .24f); Dirt(x3 + 125, 14, 260);
            }
            else yield return .1f;
            strikeT = .1f; Both(Stuck); want[Rear] = 0; want[Mand] = .3f; want[Crouch] = want[Open] = 1; want[Reach] = .8f; shiver = .3f; yield return .85f - (phase - 1) * .08f; Rest(); yield return .2f;   // the blades are in the floor
        }

        IEnumerator Sting()
        {   // for whoever hides behind her: the needle comes down out of the brood sac and leaves a puddle
            int f = facing; want[Tail] = 1; want[Swell] = .6f; want[Crouch] = .3f; tele = .5f; Sfx("rustle", 1, 1.3f); float x0 = f > 0 ? cx - 262 : cx + 62; Warn(x0, GY - 84, 200, 84, .5f); yield return .5f; want[Tail] = -1; want[Swell] = 0; Sfx("thrust", 1.3f, .9f); Zone(x0, GY - 84, 200, 84, .13f); yield return .06f; Shake(5); float tx = Clamp(cx - f * 198, Lo + 34, Hi - 34); Dirt(tx, 7); Ichor(new Vector2(tx, GY - 10), 8, 260, -1.57f, 2); g.Add(new Pool(g, tx, GY, .9f)); want[Open] = 1; yield return .6f; Rest(); yield return .2f;
        }

        IEnumerator Mortar()
        {   // the throat fills, globs arc onto marked floor and burn there; from phase 2 a second volley, aimed again
            for (int v = 0, vs = phase > 1 ? 2 : 1; v < vs; v++)
            {
                FacePlayer(); drift = -facing * 190; want[Rear] = .8f; want[Mand] = 1; want[Throat] = 1; tele = .55f; Sfx("charge", .8f, .7f); int n = phase > 1 ? 5 : 4; const float T = .95f, G = 1300; float px = bead.cx + Rand(-30, 30); var xs = new float[n]; for (int i = 0; i < n; i++) { xs[i] = Clamp(px + (i - (n - 1) / 2f) * 140, Lo + 30, Hi - 30); WarnFloor(xs[i] - 34, 68, .55f + .05f * i + T * speedMul, 20); } yield return .55f;
                want[Rear] = .2f; Shake(3, .2f); foreach (var X in xs) { var m = Mouth; var a = ArcVel(m.x, m.y, X, GY - 10, T, G); Acid(m.x, m.y, a.x, a.y, G); Sfx("spit", .8f, Rand(.9f, 1.1f)); Ichor(m, 3, 260, Atan2(a.y, a.x), 1); want[Reach] = want[Reach] > 0 ? 0 : .5f; yield return .05f; } want[Reach] = want[Throat] = 0; yield return .55f; drift = 0; yield return .1f;
            }
            want[Rear] = 0; want[Mand] = .4f; want[Crouch] = .7f; want[Open] = 1; shiver = .5f; yield return .7f; Rest(); if (phase == 1 && DistX() > 260 && Rnd() < .6f) Chain("skitter");   // coughing
        }

        IEnumerator Burrow()
        {   // down into the hive; a heap with her crown in it hunts you, the floor cracks, and she comes up blades first
            FacePlayer(); want[Rear] = 1; want[Mand] = .8f; Both(High); tele = .5f; Sfx("screech", 1, .9f); yield return Wind(.5f, 60); strikeT = .3f; want[Rear] = -.4f; want[Crouch] = 1; Both(Stuck); Sfx("rockBreak", 1.2f); Shake(5, .4f); for (int f = 0; f <= 24; f++) { sink = f / 24f; if (f % 3 == 0) Dirt(cx + Rand(-90, 90), 3); yield return null; }
            hittable = harmful = false; moundX = cx; float hunt = phase > 1 ? 1.05f : 1.3f, sp = (phase > 1 ? 360 : 300) * speedMul; float rum = 0; for (float t = 0; t < hunt; t += 1 / 60f) { moundX = Clamp(moundX + Clamp(bead.cx - moundX, -sp / 60, sp / 60), Lo + w / 2, Hi - w / 2); if (Rnd() < .35f) Dirt(moundX + Rand(-40, 40), 1); if ((rum -= 1 / 60f) < 0) { rum = .22f; Sfx("rustle", .8f, .6f); Shake(2, .1f); } x = moundX - w / 2; yield return null; }
            float ex = OffPit(moundX); moundX = ex; Sfx("warn"); Shake(3, .5f); Warn(ex - 72, GY - 250, 144, 250, .55f); fissure.enabled = true; x = ex - w / 2; FacePlayer(); Both(High); want[Rear] = 1.3f; want[Mand] = 1; want[Crouch] = 0; yield return .55f;
            Sfx("burst", 1.3f, .8f); Sfx("screech"); Shake(10, .45f); g.cam.Kick(0, -8); Zone(ex - 72, GY - 250, 144, 250, .3f); Dirt(ex, 22, 420); fx.Bits(ex, GY, 14, Palette.Bone, 460, -1.57f, 1.6f); fissure.enabled = false; moundX = -1; for (int f = 0; f <= 10; f++) { sink = 1 - f / 10f; if (f > 2) hits.Add(BodyBox()); yield return null; }
            sink = 0; hittable = harmful = true; Squash(.9f, 1.12f); yield return .1f; Rest(); if (phase > 1) { yield return .25f; Chain(DistX() < 240 ? "reap" : "mortar"); yield break; } want[Open] = want[Crouch] = .8f; shiver = .6f; yield return .95f; Rest(); yield return .1f;
        }

        IEnumerator Brood()
        {
            FacePlayer(); drift = -facing * 230; want[Swell] = 1; want[Rear] = .3f; want[Tail] = .5f; tele = .55f; Sfx("rustle", 1, .8f); yield return .55f; int n = phase > 1 ? 3 : 2; for (int i = 0; i < n; i++) { Lay(bead.cx + (i - (n - 1) / 2f) * 200 + Rand(-40, 40), .9f); want[Swell] = .2f; want[Tail] = .9f; yield return .22f; want[Swell] = 1; want[Tail] = .5f; yield return .1f; }
            if (phase > 1) for (int i = minions.FindAll(m => m.def.id == "gnash_drone").Count; i < 2; i++) { Drone(); yield return .2f; } drift = 0; Rest(); want[Open] = .6f; yield return .8f; Rest(); if (phase == 1) Chain("pounce");
        }

        IEnumerator Vault()
        {   // up into the hive roof; her shadow hunts you; she folds and drops, blades down
            FacePlayer(); want[Fly] = 1; want[Crouch] = .6f; tele = .5f; Sfx("buzz", 1.4f, .7f); yield return .45f; noPhysics = flying = true; want[Crouch] = 0; Dirt(cx, 12); yield return GlideTo(ClampX(x), FlyY, .7f); noPhysics = true; const float T = 1.3f; var sh = Warn(cx - 110, GY - 70, 220, 70, T + .68f); for (float t = 0; t < T; t += F) { float to = ClampX(bead.cx - w / 2), sp = 340 * F; x += Clamp(to - x, -sp, sp); FacePlayer(); sh.box.x = cx - 110; if ((int)(t * 4) != (int)((t - F) * 4)) Sfx("buzz", .6f, .7f); yield return null; }
            want[Fly] = 0; want[Rear] = -.7f; Both(Plunge); want[Mand] = 1; tele = .4f; Sfx("screech", 1, 1.1f); yield return .4f; yield return GlideTo(x, GY - h, .26f, "in"); noPhysics = flying = false; vy = 0; Sfx("slam", 1.4f, .8f); Shake(11, .4f); g.HitStop(.05f); g.cam.Kick(0, 7); strikeT = .3f; Both(Stuck); want[Crouch] = 1.2f; want[Open] = 1; want[Rear] = -.3f; want[Reach] = .8f; Squash(1.2f, .8f); Zone(cx - 110, GY - 70, 220, 70, .14f); Dirt(cx - 70, 12, 300); Dirt(cx + 70, 12, 300);
            for (int i = 0; i < 4; i++) { float X = Clamp(bead.cx + (i - 1.5f) * 170 + Rand(-30, 30), Lo + 40, Hi - 40), y0 = room.CeilingAbove(X, GY - 60) + 16; WarnFloor(X - 22, 44, speedMul, 26); var s = Fire(X, y0, 0, 0, new Opt { gravity = 2 * (GY - 10 - y0), art = A_ + "clod", r = 11, noScale = true, life = 2, color = "#fff6d8" }); fx.Dust(X, y0, 3, look.dust, 90, 1.57f, 1); }   // clods of comb shaken loose
            shiver = .8f; yield return 1.1f; Rest(); yield return .2f;   // her face is in the floor
        }

        // ---- phase 3: the nuptial flight
        IEnumerator Takeoff() { FacePlayer(); want[Fly] = 1; want[Crouch] = .8f; tele = .45f; Sfx("buzz", 1.4f, .7f); yield return .45f; noPhysics = flying = true; airN = 0; want[Crouch] = 0; want[Rear] = .4f; Dirt(cx, 14, 260); yield return GlideTo(ClampX(x), FlyY, .6f, "out"); noPhysics = true; want[Rear] = 0; }
        IEnumerator Strafe()
        {   // one pass along the roof, laying bile on marked spots with gaps between
            airN++; int s = bead.cx < arena.cx ? 1 : -1; float x0 = s > 0 ? Lo + 60 : Hi - w - 60, x1 = s > 0 ? Hi - w - 60 : Lo + 60; facing = x0 < x ? -1 : 1; yield return GlideTo(x0, FlyY, Max(.5f, Abs(x - x0) / 1000)); noPhysics = true; facing = s; want[Throat] = want[Mand] = 1; want[Rear] = -.5f; tele = .5f; Sfx("charge", .9f, .7f); const float sp = 460; float dist = Abs(x1 - x0), y0 = y + h - 40, fall = Mathf.Sqrt(2 * (GY - 11 - y0) / 1500);
            float Drop(int i) => 70 + i * 140; for (int i = 0; Drop(i) < dist; i++) { float X = x0 + w / 2 + s * Drop(i) + s * 60; WarnFloor(X - 34, 68, .5f + Drop(i) / sp + fall * speedMul, 20); } yield return .5f; int k = 0; for (float t = 0; ; t += F) { float moved = Min(dist, t * sp); x = x0 + s * moved; while (Drop(k) < dist && moved >= Drop(k)) { Acid(x0 + w / 2 + s * (Drop(k) + 60), y0, 0, 0, 1500); Sfx("spit", .7f, Rand(.9f, 1.1f)); k++; } if (moved >= dist) break; yield return null; }
            want[Throat] = want[Rear] = 0; want[Mand] = .15f; yield return .12f;
        }
        IEnumerator Dive()
        {   // down a shown line, jaws first; she skids, lies open a moment, and climbs
            airN++; FacePlayer(); want[Mand] = 1; Both(Raise); want[Rear] = .5f; tele = .6f; Sfx("screech"); float Aim() => Clamp(bead.cx, Lo + w / 2 + 40, Hi - w / 2 - 40); float tx = Aim(), y1 = GY - 40; var l = WarnLine(cx, cy, tx, y1, 90, .65f); for (float t = 0; t < .65f; t += F) { if (t < .42f) tx = Aim(); facing = tx < cx ? -1 : 1; x = ClampX(x - facing * 95 * F); y -= 34 * F; l.a = new Vector2(cx, cy); l.b = new Vector2(tx, y1); yield return null; }
            Sfx("leap", 1.2f, .7f); want[Fly] = .35f; want[Rear] = -.6f; Both(Plunge); var it = GlideTo(tx - w / 2, GY - h, Max(.25f, Hypot(tx - cx, GY - cy) / 1150), "in"); while (it.MoveNext()) { var m = Mouth; hits.Add(new Box(facing > 0 ? m.x - 20 : m.x - 70, m.y - 34, 90, 64)); yield return null; } noPhysics = true;
            Sfx("slam", 1.2f); Shake(8, .3f); g.cam.Kick(facing * 5, 5); strikeT = .3f; Both(Stuck); want[Mand] = .2f; want[Crouch] = want[Open] = 1; want[Rear] = -.2f; want[Reach] = .8f; want[Fly] = 0; Zone(cx - 100, GY - 60, 200, 60, .14f); Dirt(cx, 14, 280); for (float t = 0; t < .25f; t += 1 / 60f) { x = ClampX(x + facing * 5 * (1 - t / .25f)); yield return null; } yield return .75f; Rest(); want[Fly] = 1; Sfx("buzz", 1.2f, .7f); yield return .25f; yield return GlideTo(ClampX(x), FlyY, .55f, "out"); noPhysics = true;
        }
        IEnumerator Bombs() { airN++; FacePlayer(); want[Swell] = 1; want[Tail] = -.6f; tele = .5f; Sfx("rustle"); yield return .5f; for (int i = 0; i < 2; i++) { Lay(bead.cx + (i > 0 ? 1 : -1) * Rand(80, 200), .8f); want[Swell] = .2f; yield return .15f; want[Swell] = 1; yield return .15f; } want[Swell] = want[Tail] = 0; yield return .12f; }
        IEnumerator Crash()
        {   // three passes and she is spent
            noStagger = true; want[Fly] = .2f; want[Rear] = -.4f; Both(Limp); Sfx("screech", 1, .7f); tele = .4f; Warn(x - 10, GY - 60, w + 20, 60, .72f); yield return .35f; yield return GlideTo(x, GY - h, .4f, "in"); noPhysics = flying = false; vy = 0; airN = 0; Zone(x - 6, GY - 56, w + 12, 56, .1f); Sfx("slam", 1.4f, .8f); Shake(10, .4f); g.cam.Kick(0, 6); Dirt(cx - 60, 12, 280); Dirt(cx + 60, 12, 280); Ichor(Belly, 14, 360); noStagger = false; want[Fly] = 0; want[Crouch] = 1.3f; want[Open] = 1; Squash(1.2f, .8f); shiver = 1.6f; yield return 1.7f; Rest(); yield return .25f;
        }

        // ================================================================= from one thing to the next
        IEnumerator Go(IEnumerator f) { yield return f; if (mode != "fight") yield break; if (flying) yield return Sweep(); else yield return Scuttle(); }
        IEnumerator Wind(float secs, float back)
        {
            float x0 = x, T = secs / speedMul; int f = facing; for (float t = 0; t < T; t += 1 / 60f) { float k = t / T; x = Clamp(x0 - f * back * Sin(PI * Mathf.Pow(k, .8f)), Lo + 4, Hi - w - 4); if (Rnd() < .2f) Dirt(cx - f * 50, 1, 80); yield return null; } x = x0;
        }
        IEnumerator Scuttle()
        {
            float d = cx < bead.cx ? -1 : 1, gap = Abs(bead.cx - cx) > 340 ? Rand(230, 270) : Rand(410, 470), to = bead.cx + d * gap; if (to < Lo + 110 || to > Hi - 110) to = bead.cx + d * 215; to = Clamp(to, Lo + 105, Hi - 105); FacePlayer(); Sfx("rustle", .5f, 1.3f); for (float t = 0; t < .75f && Abs(to - cx) > 14 && !hitWall; t += 1 / 60f) { vx = Clamp((to - cx) * 9, -520, 520) * speedMul; if (Rnd() < .25f) Dirt(cx - Sign(vx) * 60, 1, 90); yield return null; } vx = 0;
        }
        IEnumerator Sweep()
        {
            if (carried) { yield return GlideTo(ClampX(bead.cx + (cx < bead.cx ? 1 : -1) * Rand(120, 260) - w / 2), FlyY + Rand(-30, 20), .42f); noPhysics = true; yield break; }
            int s = cx < bead.cx ? 1 : -1; float X = ClampX(bead.cx + s * Rand(170, 330) - w / 2); facing = s; yield return GlideTo(X, FlyY + Rand(-46, 24), .45f); noPhysics = true; FacePlayer();
        }

        // ================================================================= up the wall
        float oy, drift; bool crawl;
        /// The wall behind her, if it is near enough to Bead for both of them to be in the picture.
        bool WallNear { get { float d = cx < bead.cx ? bead.cx - Lo : Hi - bead.cx; return d > 290 && d < 770; } }
        IEnumerator Pounce()
        {   // she runs up the nearer wall, looks down at you, and comes across the room
            int n = phase > 1 ? 2 : 1; for (int i = 0; i < n; i++)
            {
                bool left = cx < bead.cx; if (i > 0 && !WallNear) break; facing = left ? -1 : 1; want[Crouch] = .4f; tele = .3f; Sfx("rustle", .9f, 1.2f); yield return .22f; crawl = true; surface = "floor"; feetRate = 14; yield return Crawl(left ? "left" : "right", Rand(200, 250), 1000, CeilY()); crawl = false;
                want[Crouch] = .9f; Both(Raise); want[Mand] = .8f; tele = .6f; Sfx("screech", .55f, 1.15f); float Aim() => Clamp(bead.cx, Lo + 110, Hi - 110); float tx = Aim(); var z = Warn(tx - 112, GY - 74, 224, 74, .62f + .42f * speedMul); for (float t = 0; t < .62f; t += F) { y += Sin(t * 10) * 1.6f; if (t < .34f) tx = Aim(); z.box.x = tx - 112; yield return null; }
                feet = 0; surface = "floor"; facing = tx < cx ? -1 : 1; Sfx("leap", 1, .7f); want[Fly] = .8f; want[Crouch] = 0; want[Rear] = -.5f; Both(Plunge); fx.Dust(cx, cy, 8, look.dust, 180); float x0 = x, y0 = y, x1 = ClampX(tx - w / 2), T = .42f; for (float t = 0; t < T; t += 1 / 60f) { float k = Min(1, t / T); x = Lerp(x0, x1, k); y = Lerp(y0, GY - h, k * k) - Sin(k * PI) * 34; yield return null; }
                x = x1; y = GY - h; vy = 0; noPhysics = false; Sfx("slam", 1.1f, .9f); Shake(7, .3f); g.cam.Kick(facing * 4, 5); strikeT = .3f; Both(Stuck); want[Fly] = 0; want[Rear] = -.2f; want[Crouch] = want[Open] = 1; want[Reach] = .8f; Zone(cx - 112, GY - 74, 224, 74, .12f); Dirt(cx - 70, 9, 260); Dirt(cx + 70, 9, 260); if (i < n - 1) { yield return .3f; Rest(); }
            }
            shiver = .4f; yield return phase > 1 ? 1.05f : 1.15f; Rest(); if (phase == 1 && Rnd() < .5f) { yield return .1f; Chain("skitter"); yield break; } yield return .15f;
        }

        // ================================================================= the egg
        bool holding, told; Ball ball;
        /// The best of the eggs. Hit it and it goes up, and she comes running.
        class Ball : Mob
        {
            readonly Gnash q; readonly SpriteRenderer pic; readonly UnityEngine.Rendering.Universal.Light2D lamp; float flash; public bool tossed, landed, held;
            public Ball(Gnash q, float X, float Y, Vector2 v) : base(q.g, X - 27, Y - 32, 54, 64, "egg") { this.q = q; vx = v.x; vy = v.y; harmful = false; hp = maxHp = 999; pic = Art.Put(tr, A_ + "egg", Art.Actor + 5, new Vector2(0, -.08f), 1.25f); lamp = Art.Lamp(tr, Honey, 1.1f, 5, new Vector2(0, 1)); }
            public override float Weight => 9; public override bool OnBonk(float dmg, int dir) { Toss(dir); return true; } public override void Hurt(float dmg, int dir, string src) { if (!dead) Toss(dir); }
            void Toss(int dir) { if (tossed || landed || held) return; tossed = true; flash = .1f; float mid = q.arena.cx; vx = Clamp(dir * 170f, -170, 170); if (Abs(cx + vx * 1.3f - mid) > q.arena.w / 2 - 170) vx = -vx; vy = -760; g.snd.Play("hit"); g.fx.Bits(cx, cy, 14, Honey, 340); g.fx.Ring(cx, cy, 10, 110, .4f, Honey); g.HitStop(.05f); }
            public float T => (vy + Mathf.Sqrt(vy * vy + 2 * 1050 * Max(0, q.GY - y - h))) / 1050; public float LandX => cx + vx * T;
            public override void Step(float dt) { flash -= dt; if (held) return; float grav = tossed ? 1050 : 520; vy = Min(vy + grav * dt, 900); x += vx * dt; y += vy * dt; if (y + h >= q.GY) { y = q.GY - h; vx = vy = 0; landed = true; } }
            public void Pop() { if (dead) return; dead = true; g.snd.Play("potBreak"); g.fx.Bits(cx, cy, 20, Honey, 360); g.fx.Fluff(cx, cy, 8, Palette.Cotton, 240); }
            public override void Render(float a, float dt) { base.Render(a, dt); float b = Sin(age * 6) * .03f; pic.transform.localScale = new Vector3(1.25f * (1 + b), 1.25f * (1 - b), 1); tr.localRotation = Quaternion.Euler(0, 0, held || landed ? Sin(age * 3) * 4 : tossed ? -age * 260 * (vx < 0 ? -1 : 1) : Sin(age * 3) * 8); pic.sharedMaterial = flash > 0 ? Art.Flash : Art.Lit; }
        }
        IEnumerator Cradle()
        {   // one big egg, thrown at you slowly. Let it land and it hatches three; hit it back up and she drops everything to catch it
            FacePlayer(); want[Swell] = 1.6f; want[Rear] = .5f; want[Tail] = 1; tele = .7f; Sfx("rustle", 1, .6f); if (!told) { told = true; g.hud.Line("", "Hit the big egg. She will come and catch it.", 2.6f); } yield return Wind(.7f, 80);
            var p = Tip; float X = Clamp(OffPit(bead.cx), Lo + 120, Hi - 120), y0 = p.y - 30; const float T = 1.75f; float vy0 = (GY - 32 - y0 - .5f * 520 * T * T) / T; var b = ball = new Ball(this, p.x, y0, new Vector2((X - p.x) / T, vy0)); g.Add(b); WarnFloor(X - 46, 92, T * speedMul, 40); want[Swell] = -.3f; want[Tail] = -1; Sfx("throw", 1, .8f); Ichor(p, 10, 200); yield return .2f; Rest();
            // she keeps you busy while it falls
            FacePlayer(); int f = facing; bool swung = false; for (float t = 0; t < 2.6f && !b.landed && !b.tossed && !b.dead; t += 1 / 60f) { if (t < .9f && DistX() > 260 && !hitWall) { FacePlayer(); vx = facing * 260 * speedMul; } else if (t < 1 && DistX() < 270 && !hitWall) { FacePlayer(); vx = -facing * 300 * speedMul; } else { FacePlayer(); vx = Sin(t * 4) * 170; } want[Mand] = .5f + Sin(t * 12) * .3f; yield return null; } vx = 0;
            if (b.tossed && !b.dead)
            {   // everything else can wait
                harmful = false; holding = true; ClearWarnings(); Sfx("screech", .5f, 1.5f); want[Mand] = .9f; want[Rear] = .3f; want[Fly] = .7f; yield return .1f; for (float t = 0; t < 3 && !b.dead; t += 1 / 60f) { float to = Clamp(b.LandX, Lo + w / 2 + 10, Hi - w / 2 - 10) - facing * 92, dx = to - cx; if (Abs(b.LandX - cx) > 130) facing = b.LandX < cx ? -1 : 1; vx = 0; x = Clamp(x + Clamp(dx, -13, 13), Lo + 4, Hi - w - 4); if (Rnd() < .4f) Dirt(cx - facing * 60, 1, 120); if (b.y + b.h > GY - 74 && b.vy > 0) break; yield return null; }
                if (!b.dead) { b.held = true; b.vx = b.vy = 0; want[Fly] = 0; want[Rear] = -.2f; want[Crouch] = 1; want[Mand] = .1f; want[Open] = 1; want[Reach] = .6f; Both(new Vector2(34, -26)); stunned = true; Sfx("land", 1, 1.1f); Shake(3, .2f); Dirt(cx, 10); fx.Ring(b.cx, b.cy, 60, 14, .3f, Honey); float bx = b.x, by = b.y; for (float t = 0; t < 2.4f; t += 1 / 60f) { float k = Min(1, t / .25f); b.x = Lerp(bx, cx + facing * 104 - b.w / 2, k); b.y = Lerp(by, GY - 74 + Sin(t * 3) * 2, k); if (t > .4f && Rnd() < .03f) fx.Spark(b.cx + Rand(-30, 30), b.cy, 1, Honey, 60); yield return null; }
                    for (float t = 0; t < .35f; t += 1 / 60f) { float k = t / .35f; b.x = Lerp(cx + facing * 104 - b.w / 2, Belly.x - b.w / 2, k); b.y = Lerp(GY - 74, Belly.y - b.h / 2, k) - Sin(k * PI) * 60; yield return null; } b.dead = true; Sfx("drop"); want[Swell] = 1; stunned = false; }
                holding = false; harmful = true; Rest(); yield return .3f;
            }
            else if (!b.dead)
            {
                yield return .3f; if (!b.dead) { b.Pop(); for (int i = 0; i < 3 && minions.FindAll(m => !m.dead && m.def.id == "gnash_larva").Count < 4; i++) { var e = Summon("gnash_larva", Mathf.FloorToInt(b.cx / 32) + i - 1, FloorTy - 1); if (e != null) { e.facing = i == 0 ? -1 : 1; e.vx = (i - 1) * 160; e.t = .8f; } } } ball = null; yield return .1f; Chain(DistX() < 260 ? "reap" : "pounce"); yield break;
            }
            ball = null;
        }

        // ================================================================= the hive
        readonly List<int> pits = new List<int>(); bool Pit(float X) { foreach (int p in pits) if (X > p * 32 - 4 && X < (p + 3) * 32 + 4) return true; return false; }
        float OffPit(float X) { foreach (int p in pits) { float c = (p + 1.5f) * 32; if (Abs(X - c) < 104) return Clamp(c + (X < c ? -104 : 104), Lo + w / 2, Hi - w / 2); } return X; }
        /// Her floor gives way in two places. The hive under it is awake.
        void Dig()
        {
            if (pits.Count > 0) return; gloomTo = .3f; Mood("#ffdca0", .96f, 1.1f); Wide(1.1f); watch = 12; int mid = Tile(arena.cx); foreach (int d in new[] { -9, 6 }) { int tx = mid + d; pits.Add(tx); Warn(tx * 32, GY - 26, 96, 26, .5f); } timers_.Add((.55f, () => { foreach (int tx in pits) { Carve(tx, FloorTy, 3, 3, ' '); Carve(tx, FloorTy + 2, 3, 1, '^'); fx.Dust((tx + 1.5f) * 32, GY, 14, look.dust, 260); } Sfx("rockBreak", 1, .8f); Shake(7, .4f); }));
        }
        readonly List<(float t, System.Action f)> timers_ = new List<(float, System.Action)>();
        /// The old ledges come down and three slabs of comb are let down out of the roof, low enough to reach her from.
        void Hive()
        {
            if (combs.Count > 0) return; gloomTo = .55f; Mood("#ffc98a", .94f, 1.1f); Wide(1.16f); watch = 24; for (int ty = Tile(arena.y); ty < FloorTy; ty++) for (int tx = Tile(Lo); tx <= Tile(Hi - 1); tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=') { int n = 0; while (room.In(tx + n, ty) && room.g[tx + n, ty] == '=') n++; Carve(tx, ty, n, 1, ' '); fx.Bits((tx + n / 2f) * 32, ty * 32, 14, Palette.Css("#8d7a33"), 260); tx += n; }
            foreach (float u in new[] { -.31f, 0, .31f }) { float X = arena.cx + u * arena.w, Y = GY - (u == 0 ? 176 : 132); var q = new Comb { x = X, y = Y, w = 192, r = Art.Put(g.actors, A_ + "comb", Art.Deco + 3), a = Art.Thread(g.actors, .06f, Art.Deco + 2, Palette.Css("#e9c25a")), b = Art.Thread(g.actors, .06f, Art.Deco + 2, Palette.Css("#e9c25a")), solid = new DynSolid { oneway = true, active = false, box = new Box(X - 96, Y, 192, 10) } }; room.dyn.Add(q.solid); combs.Add(q); }
        }

        // ================================================================= they carry her
        bool carried, slack, down, soft, out_; float lean;
        IEnumerator Faint()
        {
            noStagger = true; hittable = harmful = false; Dig(); Hive(); cracked = 2; frenzy = true; Sfx("bossHit", 1); Shake(6, .4f); g.SlowMo(.35f, .4f); g.snd.Music(null); fallV = 0; for (float t = 0; t < 1.4f && y < GY - h - 1; t += 1 / 60f) { noPhysics = true; fallV = Min(fallV + 1500 / 60f, 1100); y = Min(y + fallV / 60, GY - h); yield return null; } fallV = 0; y = GY - h; noPhysics = false; vy = 0; Dirt(cx, 16, 280); Sfx("slam", .9f, .8f); Shake(6, .3f); out_ = true; want[Crouch] = 1.5f; want[Open] = 1; want[Mand] = .4f; want[Rear] = want[Swell] = want[Fly] = 0; Both(Limp); g.cam.focus = new Vector2(Lerp(cx, bead.cx, .3f), GY - 150); g.cam.focusZoom = .8f; yield return 1.3f;
            // nothing. Then all of the eyes, and the drones
            watch = 34; gloomTo = .7f; Mood("#e6b2c4", .94f, 1); Sfx("rustle", .6f, 1.4f); yield return .55f; for (int i = 0; i < 6; i++) { var k = Child("foe/gnash_drone", Art.Actor + 3, cx + (i - 2.5f) * 260, arena.y - 40 - i % 2 * 60, 1); bearers.Add(k); ropes.Add(Art.Thread(g.actors, .055f, Art.Actor + 2, Palette.Css("#f3e3bc"))); Sfx("buzz", .3f, 1.2f + i * .05f); yield return .07f; }
            yield return .55f; carried = true; foreach (var k in bearers) fx.Spark(k.x, k.y + 10, 3, Honey, 100); Sfx("clink", .8f, 1.2f); yield return .3f; g.snd.Music(cfg.music); flying = noPhysics = true; want[Crouch] = .3f; Dirt(cx, 12, 220); g.cam.focus = null; yield return GlideTo(ClampX(x), FlyY, .95f, "inout"); noPhysics = true; out_ = false; Sfx("bossRoar", .7f, 1.3f); fx.Ring(cx, cy, 20, 300, .7f, Honey); want[Mand] = 1; yield return .35f; Hang(); speedMul *= 1.1f; hittable = harmful = true; Chain("swing");
        }
        void Hang() { Rest(); want[Crouch] = .35f; want[Mand] = .5f; Near(Limp); Far_(new Vector2(74, 40)); }
        IEnumerator Swing()
        {   // to and fro on the threads, through wherever you are, blades hanging
            float bot = GY - h - 6; int s = cx < bead.cx ? 1 : -1; for (int i = 0; i < 3; i++)
            {
                const float W_ = 330, H_ = 205; float mid = Clamp(bead.cx, Lo + W_ + 100, Hi - W_ - 100), xs = mid - s * W_; yield return GlideTo(xs - w / 2, bot - H_, Max(.32f, Abs(cx - xs) / 900)); noPhysics = true; facing = s; mid = Clamp(bead.cx, Lo + W_ + 100, Hi - W_ - 100); mid = Clamp(mid, xs + s * W_ - 60, xs + s * W_ + 60); Vector2 On(float k) => new Vector2(mid + s * W_ * (2 * k - 1), bot + h / 2 - H_ * (2 * k - 1) * (2 * k - 1)); float x0 = x, y0 = y; tele = .6f; want[Mand] = 1; Near(Plunge); Far_(Plunge); Sfx("charge", .7f, .8f); for (int j = 0; j < 7; j++) { var c = On((j + .5f) / 7); WarnCircle(c.x, c.y, 64, .62f + .1f * j); }
                for (float t = 0; t < .62f; t += F) { lean = Mathf.Lerp(lean, -s * 14, .1f); var c = On(0); float k = Min(1, t / .3f); x = Lerp(x0, c.x - w / 2, k); y = Lerp(y0, c.y - h / 2, k); yield return null; }
                Sfx("dash", 1, .7f); const float T = .82f; for (float t = 0; t < T; t += F) { float k = (1 - Cos(PI * Min(1, t / T))) / 2; var c = On(k); x = c.x - w / 2; y = c.y - h / 2; lean = s * Lerp(-20, 20, k); hits.Add(new Box(cx - 62, cy - 44, 124, 106)); if (Abs(k - .5f) < .14f && Rnd() < .6f) Dirt(cx, 1, 200); yield return null; } s = -s;
            }
            Hang(); yield return .15f; Chain("letgo");
        }
        IEnumerator LetGo()
        {   // over you, and they let go
            Hang(); want[Fly] = .3f; for (float t = 0; t < .7f; t += F) { float to = ClampX(OffPit(bead.cx) - w / 2); x += Clamp(to - x, -460 * F, 460 * F); y = Lerp(y, FlyY, .08f); lean = Mathf.Lerp(lean, 0, .1f); FacePlayer(); yield return null; }
            var z = Warn(cx - 112, GY - 84, 224, 84, .6f); tele = .6f; Sfx("warn", .8f, .8f); for (float t = 0; t < .6f; t += F) { y = FlyY - Sin(Min(1, t / .5f) * PI / 2) * 24; yield return null; } slack = true; want[Fly] = 0; want[Rear] = -.5f; Both(Plunge); Sfx("dash", .9f, .6f); yield return GlideTo(x, GY - h, .24f, "in"); noPhysics = flying = false; vy = 0; Sfx("slam", 1.2f, .75f); Shake(9, .35f); g.cam.Kick(0, 6); Zone(cx - 112, GY - 84, 224, 84, .12f); Dirt(cx - 70, 12, 280); Dirt(cx + 70, 12, 280); Squash(1.2f, .8f); strikeT = .2f; Both(Limp); want[Crouch] = 1.4f; want[Open] = 1; want[Rear] = 0; want[Mand] = .3f; lean = 0; stunned = true; yield return 1.65f;
            stunned = false; slack = false; Sfx("clink", .7f, 1.2f); yield return .25f; flying = noPhysics = true; Hang(); yield return GlideTo(ClampX(x), FlyY, .55f, "out"); noPhysics = true;
        }
        /// They let her down slowly, and the little ones come and sit with her.
        void Mourn() { slack = false; foreach (var k in kids) k.Kill(); kids.Clear(); for (int i = 0; i < 5; i++) kids.Add(Child("foe/gnash_larva", Art.Actor + 5, i % 2 == 0 ? Lo + 30 - i * 26 : Hi - 30 + i * 26, GY, i == 0 ? .8f : 1)); }
        void Gather(float dt) { if (mode != "dying") return; watch = Max(0, watch - dt * 14); for (int i = 0; i < kids.Count; i++) { var k = kids[i]; float to = cx + (i - 2) * 46 + facing * 40, d = to - k.x; if (Abs(d) > 6) { k.x += Clamp(d, -620 * dt, 620 * dt); k.face = d < 0 ? -1 : 1; if (k.hop <= 0) k.hop = 1; } else k.face = cx < k.x ? -1 : 1; } if (y >= GY - h - 1) foreach (var k in bearers) k.gone = true; }

        // ================================================================= the puppet
        readonly Dictionary<string, Transform> part = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> pic = new Dictionary<string, SpriteRenderer>(); readonly string[] far = { }; int shown; float flap;
        static readonly string[] HeadParts = { "ant1", "ant2", "throat", "jawL", "jawU", "head", "eyes.glow", "eyes", "hot" }, BellyParts = { "sting", "belly", "rip", "belly.glow" }, Upper = { "wingB", "wing2B", "sting", "belly", "rip", "belly.glow", "wing2", "wing", "thorax", "ruff", "ant1", "ant2", "throat", "jawL", "jawU", "head", "eyes.glow", "eyes", "hot" };
        static readonly Vector2 Neck = new Vector2(-1.75f, 3.05f), Hips = new Vector2(1, 1.8f), Waist = new Vector2(.35f, 2.9f); static readonly Vector2[] Hip = { new Vector2(.1f, 1.9f), new Vector2(-.6f, 1.9f), new Vector2(1.1f, 1.8f), new Vector2(-.1f, 1.8f) }, Foot = { new Vector2(1.5f, .06f), new Vector2(-2.1f, .06f), new Vector2(2.5f, 0), new Vector2(-1.35f, 0) };
        static Vector2 Spun(Vector2 p, Vector2 c, float deg) { float r = deg * Mathf.Deg2Rad, s = Mathf.Sin(r), k = Mathf.Cos(r); p -= c; return new Vector2(c.x + p.x * k - p.y * s, c.y + p.x * s + p.y * k); }
        void Spin(string[] names, Vector2 pivot, float deg, Vector2 by) { var q = Quaternion.Euler(0, 0, deg); foreach (var n in names) { var t = part[n]; t.localPosition = Spun(t.localPosition, pivot, deg) + by; t.localRotation = q * t.localRotation; } }
        void Turn(string n, float deg) => part[n].localRotation *= Quaternion.Euler(0, 0, deg);
        void Arm(string arm, string blade, Vector2 sh, float a1, float a2, float k) { var t = part[arm]; t.localPosition = sh; t.localRotation = Quaternion.Euler(0, 0, a1); float r = a1 * Mathf.Deg2Rad, L = 1.87f * k; var b = part[blade]; var el = sh + new Vector2(-Mathf.Cos(r) * L, -Mathf.Sin(r) * L); b.localPosition = el; if (!flying && sink <= 0 && a2 > -20 && a2 < 80) a2 = Min(a2, Mathf.Asin(Mathf.Clamp((el.y + .1f) / (4.8f * k), -.2f, 1)) * Mathf.Rad2Deg - 2); b.localRotation = Quaternion.Euler(0, 0, a2); }
        void Leg(int i, Vector2 hip, Vector2 foot, float k)
        {
            float a = 1.48f * k, b = 2.52f * k; var d = foot - hip; float D = Mathf.Clamp(d.magnitude, b - a + .05f, a + b - .02f), dir = Mathf.Atan2(d.y, d.x), bend = Mathf.Acos(Mathf.Clamp((a * a + D * D - b * b) / (2 * a * D), -1, 1)) * (d.x > 0 ? 1 : -1), h1 = dir + bend; var knee = hip + new Vector2(Mathf.Cos(h1), Mathf.Sin(h1)) * a; var e = foot - knee; var f = part["fem" + i]; f.localPosition = hip; f.localRotation = Quaternion.Euler(0, 0, h1 * Mathf.Rad2Deg); var t = part["tib" + i]; t.localPosition = knee; t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg);
        }
        protected override void Draw(float dt)
        {
            if (rig == null || part.Count < 31) return; bool asleep = mode == "dormant", air = flying || mode == "dying" && !grounded; float br = Sin(age * (asleep ? 1.5f : 2.4f)), fly = now[Fly], open = now[Open]; flap += dt * (4 + 40 * fly);
            rig.root.localPosition = new Vector3(shiver > 0 ? Sin(anim * 80) * .06f : 0, (sink >= 1 ? -40 : -sink * 7.4f) + (flying ? Sin(anim * 5) * .16f : 0), 0); leanK = Mathf.Lerp(leanK, carried && flying ? lean : 0, U.Damp(16, dt)); if (Abs(leanK) > .05f || leanWas) { var lq = Quaternion.Euler(0, 0, -leanK * (facing > 0 ? -1 : 1) * -1); var lm = new Vector3(0, 4.4f, 0); rig.root.localRotation = lq; rig.root.localPosition += lm - lq * lm; leanWas = Abs(leanK) > .05f; } int ord = sink > .02f ? Art.Fill - 1 : Art.Actor + 1; if (order.sortingOrder != ord) { order.sortingOrder = ord; SortingGroup.UpdateAllSortingGroups(); }
            // the abdomen, from the waist
            float sw = 1 + now[Swell] * .09f + br * .012f, tail = now[Tail]; foreach (var n in BellyParts) { var t = part[n]; if (n == "sting") { t.localPosition += new Vector3((sw - 1) * 4.6f + Max(0, -tail) * -.2f, 0, 0); continue; } t.localScale *= sw; } Turn("sting", tail > 0 ? tail * 16 : tail * 12); Spin(BellyParts, Waist, br * .8f + fly * -6 + (tail > 0 ? tail * 17 : tail * 14) - open * 5, new Vector2(0, -open * .12f));
            // wings: a mantle at rest, a blur in the air
            float fl = Sin(flap); void Wing(string n, float up, float amp) { Turn(n, up * fly + fl * (1.2f + amp * fly) - now[Crouch] * 5 * (1 - fly)); var t = part[n]; t.localScale = Vector3.Scale(t.localScale, new Vector3(1, 1 - fly * .25f + fly * Cos(flap) * .12f, 1)); } Wing("wing", 42, 20); Wing("wing2", 26, 24); Wing("wingB", 58, 20); Wing("wing2B", 48, 24);
            // the head: neck, jaws, antennae
            float look_ = asleep ? 0 : rig.look.y * 5 * (1 - Abs(now[Rear]) * .5f), hd = -now[Rear] * 13 + now[Crouch] * 9 + open * 5 + (asleep ? 1 : 0) - look_ + Sin(age * 1.7f) * 1.5f; Turn("jawU", -now[Mand] * 30 + 6); Turn("jawL", now[Mand] * 28 - 4); Turn("ant1", -now[Rear] * 8 + open * 24); Turn("ant2", -now[Rear] * 8 + open * 18); Spin(HeadParts, Neck, hd, new Vector2(-now[Reach] * .42f, -Abs(now[Reach]) * .05f - open * .1f)); part["ruff"].localPosition += new Vector3(-now[Reach] * .24f, 0, 0);
            // everything above the hips tips together
            float tip = -now[Rear] * 13 + now[Crouch] * 2.5f + (flying ? -4 : 0); var by = new Vector2(-now[Reach] * .3f, -now[Crouch] * .42f + br * .035f); Spin(Upper, Hips, tip, by); part["thorax"].localScale *= 1 + br * .01f;
            float low = part["jawL"].localPosition.y - .78f; if (low < .04f && !flying && sink <= 0) foreach (var n in HeadParts) part[n].localPosition += new Vector3(0, .04f - low, 0);
            Arm("arm", "blade", Spun(new Vector2(-.95f, 2.05f), Hips, tip) + by, now[N1] + br * 1.2f, now[N2] + br, 1); Arm("armB", "bladeB", Spun(new Vector2(-1.15f, 2.2f), Hips, tip) + by, now[F1] - br * 1.2f, now[F2] - br, .92f);
            for (int i = 0; i < 4; i++) { var hp_ = Spun(Hip[i], Hips, tip * .6f) + by; float ph = walk * 2 + i * 2.2f + (i > 1 ? PI : 0), go = crawl ? 1 : rig.going * (air ? 0 : 1); var ft = air || sink > 0 ? hp_ + new Vector2((i % 2 == 0 ? .9f : -.6f) + Sin(anim * 7 + i) * .12f, -1.75f + Sin(anim * 9 + i * 2) * .14f) : Foot[i] + new Vector2(Cos(ph) * .42f * go + (i % 2 == 0 ? .25f : -.25f) * now[Crouch], Max(0, Sin(ph)) * .4f * go); Leg(i, hp_, ft, i < 2 ? .9f : 1); }
            for (int i = smears.Count - 1; i >= 0; i--) { var s = smears[i]; s.t += dt; float k = s.t / s.max; if (k >= 1) { Kit.Kill(s.r.gameObject); smears.RemoveAt(i); } else s.r.color = Color.white.A(Mathf.Clamp01((1 - k) * 1.8f)); }
            // light and wear
            if (shown != cracked) { shown = cracked; pic["head"].sprite = Art.Get(A_ + (cracked > 1 ? "head3" : "head2")); } float lit = asleep || out_ || mode == "dying" ? 0 : mode == "intro" ? wake : stunned ? .25f : 1; bool hot = cracked > 1 || tele > 0 && lit > .5f; pic["eyes"].color = Color.white.A(hot ? 0 : lit); pic["hot"].color = Color.white.A(hot ? lit : 0); pic["eyes.glow"].color = (hot ? new Color(1, .7f, .35f) : Color.white).A(lit * (tele > 0 ? 1 : .55f)); pic["throat"].color = Color.white.A(now[Throat] * (.8f + .2f * Sin(anim * 24)));
            pic["rip"].enabled = cracked > 1; float glow_ = (asleep ? .35f : .6f) + now[Swell] * .5f + (frenzy ? .3f : 0) + br * .06f; if (mode == "dying") glow_ = 1.2f; pic["belly.glow"].color = Color.white.A(Mathf.Clamp01(glow_)); lamp.intensity = sink > .4f ? 0 : .3f + glow_ * .7f; foreach (var n in far) pic[n].color = new Color(.56f, .5f, .62f, 1);
            // the hunting heap
            bool on = moundK > .02f; mound.enabled = on && !Pit(moundAt); if (on) { float k = moundK, sh = fissure.enabled ? Sin(anim * 70) * .07f : Sin(anim * 26) * .02f; if (moundX >= 0) moundAt = Lerp(moundAt <= 0 ? moundX : moundAt, moundX, U.Damp(40, dt)); mound.transform.position = U.W(moundAt, GY + 3) + new Vector3(sh, 0, 0); mound.transform.localScale = new Vector3(.78f + (1 - k) * .3f, k * (fissure.enabled ? .92f : .74f) + sh, 1); } else moundAt = 0; if (fissure.enabled) { fissure.transform.position = U.W(moundX, GY - 2); fissure.color = Color.white.A(.75f + .25f * Sin(anim * 30)); }
        }
        float moundAt, leanK; bool leanWas;
    }
}
