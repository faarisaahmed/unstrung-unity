using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Lint King, Sovereign of Fluff: a thin, threadbare king lost inside an enormous mantle of everything ever swept under
    /// the rug, and crowned with a thimble. He never walks: he rides a cloud of his own lint, whirls on his tails and kicks off the pillars of his hall.
    /// Four acts: the hall; the carpet pulled away and the drift under it; all of it gathered up into a storm; and the small, quick, furious man who was inside.
    /// Skeleton: two-bone arms and legs; the mantle is a painting on a soft mesh.
    [BossId("lintking")]
    public class LintKing : Boss
    {
        const string A_ = "boss/lintking."; static readonly Color Lint = Palette.Css("#a79cb6"), Wine = Palette.Css("#a03350"), Gilt = Palette.Css("#ffe08a"), Silver = Palette.Css("#dfe3f4");
        static readonly string Page = DB.Minion("{\"id\":\"lk_courtier\",\"name\":\"Lint Courtier\",\"hp\":18,\"dmg\":1,\"size\":[30,28],\"behavior\":\"hopper\",\"params\":{\"interval\":1.0,\"vx\":200,\"vy\":560,\"sight\":900},\"weight\":1,\"journal\":\"A pinch of the Lint King, plucked from his own robes and told to be loyal. It is very loyal. It is also mostly hair.\",\"kills\":10}");
        /// Hands are pixels forward of and above his feet; `ang` is the needle, tip up; `bx, by` the empty hand.
        class Pose { public float hx = 74, hy = 84, ang = 16, bx = 66, by = 128, lean, sq, puff, head, mouth, brow, open, fan, spin; public void Ease(Pose t, float k, float slow) { void E(ref float v, float to, float q) => v += (to - v) * q; E(ref hx, t.hx, k); E(ref hy, t.hy, k); E(ref ang, t.ang, k); E(ref bx, t.bx, k); E(ref by, t.by, k); E(ref lean, t.lean, k); E(ref head, t.head, k); E(ref mouth, t.mouth, k); E(ref sq, t.sq, slow); E(ref puff, t.puff, slow); E(ref brow, t.brow, slow); E(ref open, t.open, slow); E(ref fan, t.fan, slow); E(ref spin, t.spin, slow); } }
        readonly Pose p = new Pose(), q = new Pose(); float rate = 12, mass = 1, massT = 1, rollAng, rollV, wake, barkT, fray, wild, sweep; bool curl, floating, spinning, snag, crownOn = true;
        class Hat { public float x, y, vx, vy, rot, vr; public bool landed, held, light; } Hat hat; float fumble = -1;
        class Mark { public SpriteRenderer r; public float t, life; public Vector3 s; } readonly List<Mark> marks = new List<Mark>();
        readonly Dictionary<string, SpriteRenderer> by = new Dictionary<string, SpriteRenderer>(); readonly SpriteRenderer hatPic, shade; readonly SpriteRenderer[] stars, junk; readonly List<GameObject> mine = new List<GameObject>();

        public LintKing(Game g, Marker m) : base(g, m, new BossCfg { id = "lintking", music = "boss_optional", w = 84, h = 176, stagger = 72, staggerWindow = 2.4f, staggerTime = 1.5f, glints = 220, introTime = 1.7f, staged = true, meet = 7.8f, phases = new[] { .74f, .48f, .25f }, warn = new Color(1, .93f, .78f) })
        {
            if (dead) return; Flat(); trigger = new Box(cx - 420, arena.y, 840, arena.h); p.hy = q.hy = 26; p.ang = q.ang = -8;
            SpriteRenderer Own(string n, int order, float k = 1) { var r = Art.Put(g.actors, n, order, default, k); r.enabled = false; mine.Add(r.gameObject); return r; }
            hatPic = Own(A_ + "crown", Art.Actor + 4, .95f); shade = Own(A_ + "shadow", Art.Actor - 2); stars = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) stars[i] = Own("shot/lintking_star", Art.Actor + 9, .8f); junk = new SpriteRenderer[7]; for (int i = 0; i < 7; i++) junk[i] = Own(i == 6 ? "shot/lintking_thimble" : i == 5 ? "shot/lintking_star" : "shot/lintking_btn" + i % 4, Art.Actor + 7, i == 6 ? .6f : .8f);
            if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) { string n = r.name.Substring(A_.Length); if (!by.TryAdd(n, r)) by[n + "_"] = r; r.sortingOrder *= 10; } Hall(); mantle = new Cloth(this, "mantle", 20, 14); torn = new Cloth(this, "mantle2", 20, 14); wing = new Cloth(this, "wing", 16, 14); Funnel();
        }
        /// The fight happens on the level floor: the dune at the end of the room is out of bounds for him.
        void Flat()
        {
            int row = Mathf.RoundToInt(groundY / 32) - 1, a = Mathf.FloorToInt(cx / 32), b = a; bool Ok(int t) { char c = room.At(t, row); return t > 0 && t < room.w - 1 && !Room.Solid(c) && c != '/' && c != '\\' && !Room.Solid(room.At(t, row - 1)) && Room.Solid(room.At(t, row + 1)) && !room.markers.Exists(k => k.kind == "gate" && k.tx == t); }
            while (Ok(a - 1)) a--; while (Ok(b + 1)) b++; arena = new Box(a * 32, arena.y, (b - a + 1) * 32, groundY - arena.y);
        }
        public override void Gone() { foreach (var e in extras) if (e.t) Kit.Kill(e.t.gameObject); extras.Clear(); foreach (var c in clouds) { if (c.r) Kit.Kill(c.r.gameObject); room.dyn.Remove(c.s); } clouds.Clear(); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var m in marks) if (m.r) Kit.Kill(m.r.gameObject); mantle?.Kill(); torn?.Kill(); wing?.Kill(); if (front) Kit.Kill(front); if (back) Kit.Kill(back); }

        // ================================================================= body
        float GY => groundY; float By => y + h; float Lo => arena.x; float Hi => arena.x + arena.w; float F => speedMul / 60; float R => 62 * mass; float BodyY => By - (curl ? R : 108 - p.sq * 26); float Sky => Max(arena.y + 24, GY - 405); float In(float X, float pad) => Clamp(X, Lo + pad, Hi - pad);
        static bool Roll(float chance) => Rnd() < chance; float Fwd(float d) => cx + facing * d; Vector2 Head => rig == null ? new Vector2(cx, By - 190) : Sim(by["mask"].transform.TransformPoint(new Vector3(-.1f, .8f)));
        /// One royal utterance at a time, in chalk with an ink shadow so it can be read against the sky.
        void Bark(string s, float size = 15)
        {
            if (words == null) { words = new TextMesh[5]; var font = Resources.Load<Font>("Fonts/IMFeENrm28P"); for (int i = 0; i < 5; i++) { var t = Kit.Node("bark", g.actors); mine.Add(t.gameObject); var m = t.gameObject.AddComponent<TextMesh>(); m.font = font; m.fontSize = 72; m.anchor = TextAnchor.MiddleCenter; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Front + (i == 4 ? 1 : 0); words[i] = m; } }
            foreach (var m in words) { m.text = s; m.characterSize = size * .0078f; } barkT = 1.25f;
        }
        TextMesh[] words; void Say(float dt)
        {
            if (words == null) return; float a = Mathf.Clamp01(barkT * 3.2f), k = 1.25f - barkT; var at = U.W(Fwd(10), By - (curl ? 165 : gone ? 190 : (small ? 172 : 262) - Mathf.Clamp(p.sq, 0, 1) * 34 + p.spin * 88) - k * 14); for (int i = 0; i < 5; i++) { var m = words[i]; m.gameObject.SetActive(barkT > 0); m.transform.position = at + (i < 4 ? new Vector3(i % 2 * .09f - .045f, i / 2 * .09f - .06f, 0) : Vector3.zero); m.transform.localScale = Vector3.one * (k < .1f ? .6f + k * 4.6f : 1.06f - Mathf.Min(.06f, (k - .1f) * .6f)); m.color = (i == 4 ? Palette.Css("#fff3d6") : Palette.Css("#1a0a14")).A(a); }
        }
        void Fuzz(float X, float Y, int n, float sp = 300, float ang = -1.57f, float spread = TAU) { fx.Fluff(X, Y, n, Lint, sp, ang, spread, .42f, .9f); fx.Bits(X, Y, n / 3, Pick(Lint, Wine, Palette.Css("#7f93bd"), Palette.Css("#d6c890")), sp, ang, spread, .16f, .8f); }
        void Trail(string art, float X, float Y, float k, float life, bool lit = false) { var r = Art.Put(g.actors, art, Art.Actor + 8, U.W(X, Y), k, 0, lit); if (facing > 0) r.flipX = true; marks.Add(new Mark { r = r, life = life, s = r.transform.localScale }); }
        /// Head, body and legs; not the arms, the mantle or the air under him. The crown counts while he wears it.
        protected override IEnumerable<Box> Shape()
        {
            if (rig == null || by.Count == 0) { yield return b; yield break; } if (curl) { float k = R; yield return Lump("ball", 0, 0, k * 1.36f, k * 1.36f); yield return Lump("ball", 0, 0, k * 1.8f, k * .8f); yield return Lump("ball", 0, 0, k * .8f, k * 1.8f); yield break; }
            if (gone) yield break; float u = small ? 1.12f : 1; foreach (var q in Limb("torso", 0, .1f, -.04f, 1.45f, 15 * u)) yield return q; foreach (var q in Limb("mask", -.32f, .1f, .02f, 1.2f, 15 * u)) yield return q; foreach (var n in Legs) foreach (var q in Limb(n, n[0] == 't' ? 0 : -.15f, 0, -1.2f, 0, 8)) yield return q; if (crownOn) yield return Lump("crown", 0, .72f, 32, 52);
        }
        static readonly string[] Legs = { "thigh", "shin", "thigh2", "shin2" };
        protected override bool Solid => !soft && !gone && !stunned && p.open < .5f && fumble < 0 && mode == "fight";
        public override void Hurt(float dmg, int dir, string src) { bool soft = p.open > .5f || fumble >= 0; if (soft && mode == "fight") fx.Fluff(cx, BodyY, 8, Lint, 320); base.Hurt(dmg, dir, src); }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; rate += (12 - rate) * U.Damp(5, dt); p.Ease(q, U.Damp(rate, dt), U.Damp(11, dt)); mass += (massT - mass) * U.Damp(4, dt); barkT -= dt; fray = Mathf.MoveTowards(fray, phase > 1 ? 1 : 0, dt); wild = Mathf.MoveTowards(wild, small || mode == "dying" ? 1 : 0, dt * 2);
            if (curl) rollAng += rollV * dt / Max(30, R); if (mode == "fight") x = Clamp(x, Lo, Hi - w); Fall(dt);
        }
        void Fall(float dt)
        {   // the crown, when it is not on his head
            var c = hat; if (c == null || c.landed || c.held) return; c.vy += (c.light ? 900 : 1600) * dt; c.x += c.vx * dt; c.y += c.vy * dt; c.rot += c.vr * dt; if (c.x < Lo + 24 || c.x > Hi - 24) { c.vx *= -.6f; c.x = In(c.x, 24); } if (c.y < GY - 4) return; c.y = GY - 4; Sfx("clink", 1, .9f); fx.Spark(c.x, c.y, 5, Silver, 260); if (Abs(c.vy) > 240) { c.vy *= -.4f; c.vx *= .6f; c.vr *= -.5f; } else { c.landed = true; c.rot = .42f; c.vx = 0; }
        }
        void Doff() { hat = new Hat { x = Fwd(8), y = By - 206, vx = (cx < arena.x + arena.w / 2 ? 1 : -1) * Rand(380, 560), vy = -640, vr = 9 }; crownOn = false; Sfx("clink", 1.3f); fx.Spark(hat.x, hat.y, 10, Silver, 420); }

        // ================================================================= his hall
        class Extra { public Transform t; public Rig rig; public float x, home, y, vy, bow, k = 1; public int side; } readonly List<Extra> extras = new List<Extra>();
        class Cloud { public SpriteRenderer r; public DynSolid s; public float x, y, k, to; } readonly List<Cloud> clouds = new List<Cloud>();
        readonly List<SpriteRenderer> piles = new List<SpriteRenderer>(); bool wide; SpriteRenderer heapPic, ridePic, roll, glove, sleeve, lids; LineRenderer rug, driftA, driftB; UnityEngine.Rendering.Universal.Light2D ember, gleam; Cap cap;
        float heapK = 1, heapTo = 1, rideK, rugA, rugB, rugWave, rugLift, rollK, driftK, driftTo, emberK, pawK, lidK, twirlA, sunkX; bool ride, twirl, gone = true, soft, small, bagged; int host = -1; float S => small ? .64f : 1;
        void Hall()
        {
            SpriteRenderer Own(string n, int order, Vector2 at, bool lit = true) { var r = Art.Put(g.actors, A_ + n, order, at, 1, 0, lit); mine.Add(r.gameObject); return r; }
            Own("pillar", Art.Prop - 3, U.W(Lo - 6, GY + 4)); Own("pillar2", Art.Prop - 3, U.W(Hi + 6, GY + 4)); heapPic = Own("heap", Art.Actor + 1, U.W(cx, GY + 4)); lids = Own("slit", Art.Actor + 2, U.W(cx, GY - 60)); lids.enabled = false; ridePic = Own("cloud", Art.Actor - 1, U.W(cx, GY)); ridePic.enabled = false; roll = Own("rugroll", Art.Prop + 1, default); sleeve = Own("farm", Art.Actor + 5, default); glove = Own("hand2", Art.Actor + 6, default); sleeve.enabled = glove.enabled = false;
            LineRenderer Band(string art, float scale, float wide, int order, int n) { var l = Art.Thread(g.actors, 1, order); l.sharedMaterial = new Material(Art.TexMat(A_ + art)); l.sharedMaterial.mainTexture.wrapMode = TextureWrapMode.Repeat; l.textureMode = LineTextureMode.Tile; l.textureScale = new Vector2(scale, 1); l.widthMultiplier = wide; l.numCapVertices = 0; l.numCornerVertices = 2; l.positionCount = n; l.enabled = false; mine.Add(l.gameObject); return l; }
            rug = Band("carpet", 150 / 512f, 96 / 150f, Art.Prop, 60); driftA = Band("drift", 150 / 768f, 190 / 150f, Art.Actor - 3, 60); driftB = Band("drift", 150 / 768f, 190 / 150f, Art.Hero + 5, 60); for (int i = 0; i < 9; i++) { var r = Own("heap", Art.Actor - 4, default); r.color = new Color(.86f, .84f, .92f); piles.Add(r); } rugA = rugB = cx; rollK = 1;
            ember = Art.Lamp(g.actors, Palette.Css("#ff9a55"), 0, 7); gleam = Art.Lamp(g.actors, Palette.Css("#ffe7a0"), 0, 4); mine.Add(ember.gameObject); mine.Add(gleam.gameObject);
        }
        /// Everything here that is only scenery, once a frame.
        void Scenery(float dt)
        {
            if (!wide && mode == "fight") { wide = true; base.Wide(1.32f); }
            heapK += (heapTo - heapK) * U.Damp(9, dt); heapPic.enabled = heapK > .03f; if (heapPic.enabled) { float br = Sin(age * 1.5f) * .025f; heapPic.transform.position = U.W(gone && phase > 1 ? sunkX : cx, GY + (phase > 1 ? 10 : 4)); heapPic.transform.localScale = new Vector3(heapK * (1 - br), heapK * (1 + br * 1.6f), 1); }
            lids.enabled = lidK > .02f; if (lids.enabled) { lids.transform.position = U.W(cx + 6 * facing, GY - 84 * heapK); lids.transform.localScale = new Vector3(-facing * .9f, .9f * lidK, 1); }
            rideK = Mathf.MoveTowards(rideK, ride ? 1 : 0, dt * 6); ridePic.enabled = rideK > .02f; if (ridePic.enabled) { ridePic.transform.position = U.W(cx + Sin(age * 3) * 2, By - 3); ridePic.transform.localScale = new Vector3(.62f * rideK * (facing < 0 ? 1 : -1) * (1 + Sin(age * 6) * .03f), .72f * rideK * (1 + Sin(age * 6 + 1) * .05f), 1); ridePic.transform.localRotation = Quaternion.Euler(0, 0, -drag * 6 * facing); }
            float len = Abs(rugB - rugA); rug.enabled = len > 12; if (rug.enabled) for (int i = 0; i < 60; i++) { float u = i / 59f, X = Lerp(Min(rugA, rugB), Max(rugA, rugB), u), hump = rugWave > 0 ? Mathf.Exp(-Mathf.Pow((X - Lerp(rugA, rugB, 1 - rugWave)) / 46, 2)) * 34 : 0; rug.SetPosition(i, U.W(X, GY - 2 - hump - rugLift * (1 + Sin(u * 14 + age * 11) * .25f))); }
            roll.enabled = rollK > .05f; if (roll.enabled) { float rr = 34 * rollK; roll.transform.position = U.W(rugB, GY - rr + 4 - rugLift); roll.transform.localScale = Vector3.one * rollK; roll.transform.localRotation = Quaternion.Euler(0, 0, -rugB / Max(12, rr) * Mathf.Rad2Deg); }
            driftK += (driftTo - driftK) * U.Damp(2.6f, dt); driftA.enabled = driftB.enabled = driftK > .02f; if (driftA.enabled) for (int i = 0; i < 60; i++) { float X = Lerp(Lo - 26, Hi + 26, i / 59f), w1 = Abs(Sin(X * .021f)) * 15 + Abs(Sin(X * .047f + 1)) * 7, w2 = Abs(Sin(X * .027f + 2)) * 9 + Sin(X * .06f + age) * 1.5f; driftA.SetPosition(i, U.W(X, GY + 34 - (24 + w1) * driftK)); driftB.SetPosition(i, U.W(X, GY + 36 - (12 + w2) * driftK)); }
            for (int i = 0; i < piles.Count; i++) { var r = piles[i]; r.enabled = driftK > .04f; float X = Lerp(Lo + 20, Hi - 20, (i + .5f) / piles.Count) + Sin(i * 7.3f) * 34, z = (.3f + .17f * Abs(Sin(i * 2.7f))) * driftK, near = Mathf.Clamp01(1 - Abs(X - (gone ? sunkX : -999)) / 90); r.transform.position = U.W(X, GY + 8 - near * 8); r.transform.localScale = new Vector3((i % 2 == 0 ? 1 : -1) * z * 1.15f, z * (1 + near * .3f), 1); }
            foreach (var c in clouds) { c.k = Mathf.MoveTowards(c.k, c.to, dt * 2.2f); c.s.active = c.k > .6f; c.r.enabled = c.k > .02f; c.r.transform.position = U.W(c.x, c.y - 4 + Sin(age * 1.4f + c.x) * 2); c.r.transform.localScale = new Vector3(.9f * c.k, .85f * c.k, 1); }
            var want = pawK > .02f; sleeve.enabled = glove.enabled = want; if (want) { var root = new Vector2(cx - 34 * facing, GY - 96 * heapK); var hd = new Vector2(paw.x, paw.y); hd = Vector2.Lerp(root + new Vector2(0, 26), hd, pawK); var d = U.W(root.x, root.y) - U.W(hd.x, hd.y); float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; sleeve.transform.position = U.W(root.x, root.y); sleeve.transform.rotation = Quaternion.Euler(0, 0, a); sleeve.transform.localScale = new Vector3(d.magnitude / 1.75f, 1.05f, 1); glove.transform.position = U.W(hd.x, hd.y); glove.transform.rotation = Quaternion.Euler(0, 0, a - 20 + Sin(age * 9) * 12); }
            foreach (var e in extras) { e.t.position = U.W(e.x, GY - e.y); e.t.localRotation = Quaternion.Euler(0, 0, e.bow * 34 * e.side); e.t.localScale = new Vector3(-e.side * e.k, e.k, 1); e.rig.Pose(dt); }
            emberK = Mathf.MoveTowards(emberK, small && mode != "dying" ? 1 : 0, dt); ember.intensity = emberK * (1.7f + Sin(age * 7) * .2f); ember.transform.position = U.W(cx, By - 62); gleam.intensity = hat != null && small ? 1.5f + Sin(age * 3) * .2f : 0; if (hat != null) gleam.transform.position = U.W(hat.x, hat.y - 30);
        }
        Vector2 paw;
        protected override void Idle(float dt)
        {   // a hill of sweepings in an empty hall, with a thimble on top. It breathes
            gone = true; q.hy = 26; q.ang = -8; if (hat == null && extras.Count == 0) { hat = new Hat { x = cx + 16, y = GY - 102, rot = .5f, held = true }; crownOn = false; } if (hat != null) hat.y = GY - 102 - Sin(age * 1.5f) * 4; if (Roll(.011f)) fx.Text(cx + 30, GY - 150, "z", Palette.Css("#fff3d6"), 16); if (Roll(.03f)) { float X = Rand(Lo, Hi); fx.Fluff(X, GY - 3, 1, Lint, 60, X < cx ? 0 : PI, .3f, .2f, 1.6f); }
        }
        protected override void OnStart()
        {
            FacePlayer(); host = facing; if (Met) { extras.Clear(); rugA = Lo; rugB = Hi; rollK = 0; return; }
            rugA = rugB = cx + host * 70; g.cam.focus = new Vector2((cx + bead.cx) / 2, GY - 120); g.cam.focusZoom = .92f;
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; float K(float a, float b) { float v = Mathf.Clamp01((t - a) / (b - a)); return v * v * (3 - 2 * v); }
            if (Met) { if (t - dt <= 0) { lidK = 1; Fuzz(cx, GY - 40, 10, 260); } if (At(.35f)) { Rise(); Bark(Pick("YOU AGAIN!", "NOT YOU!"), 18); } if (t > .35f) Hover(t - .35f, .9f); if (At(1.25f)) { Rest(); ride = false; noPhysics = false; q.ang = 0; q.hx = 96; q.hy = 116; q.lean = .3f; } return; }
            // the carpet unrolls itself as far as Bead's feet
            float reach = Clamp(bead.cx - host * 26, Lo + 20, Hi - 20); if (t < 1.7f) { rugB = Lerp(cx + host * 70, reach, K(.35f, 1.6f)); rollK = Lerp(1.25f, .5f, K(.35f, 1.6f)); if (Roll(.3f) && t > .4f) fx.Dust(rugB, GY, 1, look.dust, 90); } if (At(.35f)) Sfx("rustle", 1.2f, .7f); if (At(.9f)) Sfx("rustle", .8f, .8f); if (At(1.55f)) { Sfx("land", .7f, 1.2f); bead.Impulse(1.2f, .8f); }
            // his court lines up along it and bows
            for (int i = 0; i < 6; i++)
            {
                if (At(1.4f + i * .1f)) { var e = new Extra { t = Kit.Node("page", g.actors), side = host, x = cx + host * 60, k = 0 }; e.rig = new Rig(e.t, "foe/lk_courtier", Art.Actor + 3 + i); e.home = Lerp(cx + host * 116, reach - host * 46, (i + .5f) / 6); e.vy = 330; extras.Add(e); Sfx("rustle", .5f, 1.3f + i * .07f); }
            }
            for (int i = 0; i < extras.Count; i++)
            {
                var e = extras[i]; float sk = 3.25f + (extras.Count - 1 - i == 0 ? 0 : 0) + i * .17f; bool last = i == extras.Count - 1; if (last) sk = 4.35f; if (t < 3.2f) { e.k = Mathf.MoveTowards(e.k, 1, dt * 5); e.x += (e.home - e.x) * U.Damp(7, dt); if (e.y > 0 || e.vy > 0) { e.y += e.vy * dt; e.vy -= 1500 * dt; if (e.y < 0) { e.y = 0; e.vy = Abs(e.x - e.home) > 24 ? 210 : 0; } } float b0 = 2.45f + i * .05f; e.bow = t > b0 ? K(b0, b0 + .2f) * (1 - K(b0 + .55f, b0 + .7f)) : 0; }
                else if (t < sk) { e.bow = -.35f + Sin(age * 30 + i) * .1f; e.x += Sin(age * 40 + i) * .7f; if (last && t > 3.6f) e.x = Lerp(e.x, e.home + Sin(age * 34) * 3, .3f); }   // digging its heels in
                else if (e.k > 0) { float u = Mathf.Clamp01((t - sk) / .28f); if (t - dt < sk) { Sfx("whip", .4f, 1.3f + i * .06f); fx.Text(e.x, GY - 50, last ? "nooo" : "eep", Palette.Css("#fff3d6"), 13); } e.x = Lerp(e.x, cx, u * u); e.y = Sin(u * PI) * 60 + u * 40; e.bow = -u * 6; e.k = u >= 1 ? 0 : 1 - u * .5f; if (u >= 1) { Sfx("drop", .7f, .8f + i * .06f); heapTo = heapK = heapK + .05f; Fuzz(cx + host * 60, GY - 70, 5, 160); } }
            }
            if (At(2.35f)) Sfx("bell", .6f, 1.4f); if (At(3.1f)) { Sfx("howl", .9f, .6f); q.sq = 0; } if (t > 3.1f && t < 4.7f) { heapTo = 1.12f + K(3.1f, 4.6f) * .2f; for (int i = 0; i < 2; i++) if (Roll(.7f)) { int s = Pick(-1, 1); float X = cx + s * Rand(180, 620); fx.Fluff(X, GY - Rand(2, 60), 1, Lint, 560, s > 0 ? PI : 0, .15f, .25f, .6f); } g.cam.AddTrauma(.008f); }
            if (t < 5.5f && hat != null) hat.y = GY - 102 * heapK;
            // a hand feels about for the crown, and puts it on the right way up
            if (At(4.95f)) { Sfx("rustle", .7f, 1.1f); heapTo = 1.2f; } if (t > 4.95f && t < 6.15f) { pawK = K(4.95f, 5.2f) * (1 - K(6.0f, 6.15f)); float gx = cx + (t < 5.45f ? -46 + Sin(t * 16) * 12 : 16), gy = GY - 138 - (t < 5.45f ? Abs(Sin(t * 16)) * 14 : 10 + K(5.5f, 5.7f) * 26); paw += (new Vector2(gx, gy) - paw) * U.Damp(paw == default ? 999 : 18, dt); if (t > 5.5f && hat != null) { hat.x = Lerp(cx + 16, cx + 2 * facing, K(5.5f, 5.9f)); hat.y = GY - 102 * heapK - Sin(K(5.5f, 5.95f) * PI) * 34; hat.rot = Lerp(.5f, -.12f, K(5.5f, 5.9f)); } } else pawK = 0; if (At(5.2f) || At(5.38f)) Sfx("land", .4f, 1.5f); if (At(5.95f)) Sfx("clink", .9f, 1.2f);
            if (At(6.2f)) { Sfx("tick", 1, .6f); } if (t > 6.2f && t < 6.6f) lidK = K(6.2f, 6.32f);
            if (At(6.6f)) { Reveal(); Rise(); Bark("WHO DARES WAKE THE KING?", 17); foreach (var e in extras) Kit.Kill(e.t.gameObject); extras.Clear(); g.cam.focus = new Vector2(cx + host * 90, GY - 190); g.cam.focusZoom = .84f; } if (t > 6.6f) { rugB = Lerp(reach, host < 0 ? Lo : Hi, K(6.6f, 7.1f)); rugA = Lerp(cx + host * 70, host < 0 ? Hi : Lo, K(6.6f, 7.1f)); rollK = .5f * (1 - K(6.6f, 7.1f)); Hover(t - 6.6f, .95f); }
            if (At(7.55f)) { Rest(); ride = false; noPhysics = false; q.ang = 0; q.hx = 96; q.hy = 116; q.lean = .3f; Sfx("clink", 1, 1.2f); g.cam.focus = null; }
        }
        /// The heap bursts and there he is, standing on his own cloud with every tail in the air.
        void Rise() { gone = false; heapTo = 0; heapK = .3f; lidK = 0; hat = null; crownOn = true; pawK = 0; Shake(7, .8f); g.cam.Punch(1); fx.Ring(cx, GY - 100, 30, 340, .8f, Gilt); Fuzz(cx, GY - 60, 40, 560); Raise(); q.fan = q.mouth = 1; q.head = .8f; q.sq = -.1f; q.bx = 92; q.by = 160; p.fan = .2f; ride = true; noPhysics = true; }
        void Hover(float t, float T) { float k = Mathf.Clamp01(t / .3f); noPhysics = true; vy = 0; y = GY - h - (1 - (1 - k) * (1 - k)) * 74 - Sin(t * 7) * 4; if (t > T - .02f) { y = GY - h; Squash(1.15f, .85f); } }

        void Raise() { q.hx = 46; q.hy = 196; q.ang = 76; rate = 22; }
        void Rest() { q.hx = 74; q.hy = 84; q.ang = 16; q.bx = 66; q.by = 128; q.lean = q.sq = q.puff = q.head = q.mouth = q.brow = q.open = q.fan = q.spin = 0; if (small) q.brow = .7f; }
        protected override void OnInterrupt()
        {
            curl = floating = spinning = snag = noStagger = ride = twirl = gone = soft = bagged = false; if (phase > 1) heapTo = 0; rollV = 0; tele = 0; if (mode == "fight") hittable = harmful = true; Rest(); hiding = false; if (hat != null && hat.held) { if (small) { hat.held = false; hat.landed = false; hat.vy = -300; hat.vx = Rand(-160, 160); } else { hat = null; crownOn = true; } } fumble = -1;
        }
        protected override void OnPhase(int n) { Interrupt(n == 2 ? Rage() : n == 3 ? Gather() : Bared()); if (n == 2) Chain("swim"); if (n == 3) Chain("storm"); }
        protected override void OnHurt(float dmg, string src) { if (fumble >= 0) fumble += dmg; }
        protected override IEnumerator Staggered()
        {   // flat on his back
            stunned = true; Sfx("bossHit", 1.5f); Sfx("land", 1.2f, .7f); g.SlowMo(.3f, .3f); Shake(8); Fuzz(cx, BodyY, 26, 420); q.sq = 1.35f; q.lean = -1.5f; q.open = 1; q.head = .9f; q.brow = 1; q.mouth = .5f; q.hx = 84; q.hy = 24; q.ang = -5; q.by = 118; q.bx = 78; yield return cfg.staggerTime; stunned = false; Rest(); Squash(.9f, 1.12f); yield return .25f;
        }
        IEnumerator Rage()
        {   // the carpet goes, and Bead with it; all he ever swept under it comes up
            noStagger = true; hittable = false; soft = true; ClearWarnings(); int s = bead.cx < arena.x + arena.w / 2 ? 1 : -1; Sfx("bossRoar", 1.3f); Bark("HOW DARE YOU!", 20); fray = 1; fx.Bits(cx, BodyY, 34, Wine, 520, -1.57f, TAU, .36f, 1.2f); yield return Fly(s > 0 ? Hi - 70 : Lo + 70, GY - 60, .55f, 60);
            facing = -s; q.bx = 60; q.by = 24; q.sq = .8f; q.lean = 1.4f; q.mouth = 1; Sfx("rustle", 1.3f, .7f); rugA = s > 0 ? Lo : Hi; rugB = s > 0 ? Hi : Lo; yield return .4f; Sfx("whip", 1.4f, .6f); Shake(6, .5f); q.lean = -1.6f; q.sq = 0; q.by = 170; q.bx = -20; rate = 20; bead.m.vy = Min(bead.m.vy, bead.m.grounded ? -330 : 0); bead.Impulse(1.3f, .75f); float a0 = rugA;
            for (float t = 0; t < .85f; t += 1 / 60f) { float k = t / .85f; rugWave = Max(.01f, 1 - k * 1.3f); rugA = Lerp(a0, rugB, k * k); rollK = k * 1.3f; if (t < .5f && bead.m.b.y + bead.m.b.h > GY - 70 && !bead.dead) room.MoveX(ref bead.m.b, s * 230 / 60f); if (Roll(.6f)) fx.Dust(rugA + s * Rand(0, 80), GY, 2, look.dust, 160); yield return null; }
            rugWave = 0; rugA = rugB; Bark("LOOK WHAT YOU MADE ME DO!", 16); driftTo = 1; Mood("#c2a6cf", .84f, 1.4f); Sfx("howl", .8f, .7f); Sfx("phase"); for (float t = 0; t < .75f; t += 1 / 60f) { rugLift = t * t * 1200; for (int i = 0; i < 2; i++) fx.Fluff(Rand(Lo, Hi), GY - 4, 1, Lint, 260, -1.57f, .8f, .4f, 1.2f); yield return null; } rollK = 0; rugLift = 0; rugA = rugB = 0; Rest(); soft = noStagger = false; hittable = true; yield return Down(.25f);
        }
        IEnumerator Gather()
        {   // the whole court, the whole drift, all of it back on his shoulders
            noStagger = true; hittable = false; soft = true; Sfx("bossRoar", 1.3f, .9f); Bark("COURT! TO ME!", 20); yield return Fly(arena.x + arena.w / 2, GY - 170, .6f, 40); Raise(); q.fan = q.mouth = 1; q.head = .8f; tele = 1.4f; Sfx("howl", 1.3f, .7f); driftTo = 0; Mood("#a184c4", .72f, 1.6f); Shake(5, 1.4f); foreach (var m in minions) if (!m.dead) { fx.Text(m.cx, m.cy - 30, "nooo", Palette.Css("#fff3d6"), 13); m.Die(); }
            massT = 1.34f; twirl = true; for (float t = 0; t < 1.5f; t += 1 / 60f) { y = GY - 170 - h - t * 24 + Sin(t * 9) * 3; for (int i = 0; i < 2; i++) { float X = Rand(Lo, Hi); fx.Fluff(X, GY - Rand(0, 30), 1, Lint, 700, Atan2(BodyY - GY, cx - X), .2f, .36f, .8f); } if (t > .5f && clouds.Count == 0) foreach (var (u, up) in new[] { (.27f, 226f), (.73f, 226f) }) { var c = new Cloud { x = Lo + arena.w * u, y = GY - up, to = 1, s = new DynSolid { oneway = true, active = false } }; c.s.box = new Box(c.x - 74, c.y, 148, 10); c.r = Art.Put(g.actors, A_ + "cloud", Art.Prop + 2, U.W(c.x, c.y), .1f); room.dyn.Add(c.s); clouds.Add(c); fx.Ring(c.x, c.y, 10, 110, .5f, Lint); Sfx("rustle", 1, .8f); } yield return null; }
            twirl = false; Sfx("phase", 1.2f); fx.Ring(cx, BodyY, 30, 380, .8f, Gilt); Fuzz(cx, BodyY, 24, 520); Rest(); soft = noStagger = false; hittable = true; yield return Down(.3f);
        }
        IEnumerator Bared()
        {   // it all flies off at once. There is hardly anybody there
            noStagger = true; hittable = false; soft = true; Sfx("bossRoar", 1.4f, 1.1f); Bark("ENOUGH! I SHALL—", 20); yield return Fly(arena.x + arena.w / 2, GY - 70, .4f, 30); ride = false; q.spin = 1; q.hx = 100; q.hy = 130; q.bx = 30; q.by = 205; q.mouth = 1; Sfx("howl", 1.4f); for (float t = 0; t < .9f; t += 1 / 60f) { massT = 1.34f + t * .7f; g.cam.AddTrauma(.02f); y = GY - h - 20 * (1 - t); if (Roll(.8f)) fx.Fluff(cx + Rand(-120, 120), GY - Rand(0, 260), 1, Lint, 500, Rand(0, TAU), 1, .4f, .8f); yield return null; }
            g.HitStop(.12f); g.SlowMo(.3f, .5f); g.hud.Flash(Palette.Bone.A(.5f), .4f); Sfx("burst", 1.6f, .7f); Sfx("explode", .8f, .8f); Shake(12, .7f); for (int i = 0; i < 4; i++) Fuzz(cx + Rand(-60, 60), GY - 60 - i * 50, 34, 760); fx.Ring(cx, GY - 110, 30, 460, .9f, Lint); q.spin = p.spin = 0; massT = mass = 1; float mid = cx; Shrink(); x = mid - w / 2; y = GY - h; noPhysics = false; floating = false; Doff(); hat.vx = (bead.cx < cx ? 1 : -1) * 300; cap = new Cap(this); g.Add(cap); foreach (var c in clouds) c.to = 0; base.Wide(1.18f); Mood("#a89edc", .84f, .8f); g.snd.Music(null);
            q.hx = 60; q.hy = 90; q.ang = -40; q.bx = 60; q.by = 130; q.head = -.6f; q.open = .4f; yield return .75f; facing = -facing; yield return .35f; facing = -facing; FacePlayer(); q.head = .3f; Bark("…", 18); yield return .5f; Rest(); q.brow = 0; q.mouth = 1; q.lean = -.6f; Raise(); Bark("DON'T LOOK AT ME!", 19); Sfx("screech", 1.2f, 1.25f); g.snd.Music(cfg.music); Shake(6, .4f); fx.Ring(cx, By - 60, 14, 220, .5f, Palette.Candle); g.hud.Line("", "The thimble is too big for him now. Knock it at him.", 3); yield return .6f; Rest(); soft = noStagger = false; hittable = true;
        }
        void Shrink() { small = true; float mid = cx, foot = By; b.w = 50; b.h = 110; x = mid - b.w / 2; y = foot - b.h; }

        protected override void OnDeath() { OnInterrupt(); hittable = harmful = false; driftTo = 0; rugA = rugB = 0; rollK = 0; foreach (var c in clouds) c.to = 0; if (cap != null) cap.dead = true; q.head = 1; q.open = q.mouth = q.brow = q.fan = 1; q.lean = -1; q.sq = .5f; q.hx = 70; q.hy = 170; q.ang = 60; q.by = 190; q.bx = 50; if (crownOn) Doff(); foreach (var n in new[] { "ball", "slit", "wing", "eyes.glow" }) by[n].sprite = null; foreach (var m in marks) m.t = m.life; g.cam.focus = new Vector2(cx, By - 90); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; Fuzz(cx, By - 70, 60, 620); g.hud.Banner("The King is swept away", "Long live whatever settles next."); }

        protected override void Think(float dt)
        {
            foreach (var m in minions) if (!m.dead && m.age > 14) m.Die(); { int o = bead.cx < Lo - 14 ? 1 : bead.cx > Hi + 14 ? -1 : 0; if (o != 0 && !bead.dead) { room.MoveX(ref bead.m.b, o * 170 * dt); if (Roll(.6f)) fx.Fluff(bead.cx - o * Rand(40, 160), bead.cy - Rand(-10, 60), 1, Lint, 420, o > 0 ? 0 : PI, .2f, .26f, .6f); } }
            if (curl && Abs(rollV) > 10 && By > GY - 6 && !gone) { if (Roll(.6f)) fx.Dust(cx + Rand(-30, 30), GY, 1, look.dust, 160); if (Roll(.5f)) fx.Bits(cx + Rand(-30, 30), GY - 6, 1, Lint, 260, rollV > 0 ? -2.6f : -.5f, 1); } if (Roll(phase > 1 ? .1f : .04f)) fx.Fluff(cx + Rand(-60, 60), BodyY + Rand(-50, 50), 1, Lint, 40, -1.57f, 2, .16f, 1.5f); if (small) { if (Roll(.15f)) fx.Spark(cx, By - 66, 1, Palette.Candle, 70, -1.57f, 2, .1f, .7f); if (Roll(.5f)) fx.Fluff(Rand(Lo, Hi), GY - Rand(260, 460), 1, Lint, 26, 1.57f, 1, .2f, 3.2f); } else if (phase > 2 && Roll(.6f)) { float X = Rand(Lo, Hi); fx.Fluff(X, GY - Rand(20, 420), 1, Lint, 420, 0, .3f, .16f, 1); } if (ride && Roll(.4f)) fx.Fluff(cx + Rand(-50, 50), By + 10, 1, Lint, 60, 1.57f, 1.4f, .26f, .7f);
        }

        // ================================================================= what he throws
        /// A royal button. Bonk it back and it flies home and hurts.
        class Button : Shot
        {
            readonly LintKing k; bool back; public Button(LintKing k, float x, float y, Vector2 v, float grav, float life, int bounce, float r = 12) : base(k.g, x, y, v.x, v.y, new Opt { gravity = grav, life = life, bounce = bounce, r = r, parry = true, art = "shot/lintking_btn" + Random.Range(0, 4), color = "#ffffff", noScale = true }) { this.k = k; }
            public override void Step(float dt) { base.Step(dt); if (dead || !friendly) return; if (!back) { back = true; damage = 34; o.gravity = 0; o.bounce = 0; o.ignoreWalls = true; life = 1.4f; } float a = Atan2(k.BodyY - cy, k.cx - cx); vx = Cos(a) * 980; vy = Sin(a) * 980; g.fx.Spark(cx, cy, 1, Gilt, 60); }
            public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount > 0) tr.GetChild(0).localRotation = Quaternion.Euler(0, 0, -age * 520 * (vx < 0 ? -1 : 1)); if (!friendly && Rnd() < dt * 7) g.fx.Spark(cx + 6, cy - 6, 1, Color.white, 20, 0, TAU, .12f, .2f); }
        }
        /// A clot of dust: rushes out, hangs, thins away. In a sneeze, some of them open their eyes.
        class Puff : Shot
        {
            readonly SpriteRenderer[] rs; readonly float size, turn = Rand(-60, 60), full; readonly Transform eyes; public Puff(LintKing k, float x, float y, float vx, float vy, float r, float life, float accel, bool page) : base(k.g, x, y, vx, vy, new Opt { art = "shot/lintking_puff", r = r, pierce = true, ignoreWalls = true, accel = accel, life = life, color = "#ffffff", noScale = true })
            {
                full = life; rs = tr.GetComponentsInChildren<SpriteRenderer>(); foreach (var s in rs) if (s.name == "fx/soft") s.enabled = false; size = 1; if (!page) return; eyes = Art.Put(tr, "shot/lintking_gaze", Art.Actor + 10, new Vector2(0, .05f), r / 34, 0, false).transform; eyes.gameObject.SetActive(false);
                o.onDie = _ => { if (k.mode == "fight" && k.minions.FindAll(m => !m.dead).Count < 3) k.Page1(k.In(cx, 30), k.bead.cx < cx ? -1 : 1); };
            }
            public override void Step(float dt) { base.Step(dt); if (life < .2f) harmful = false; }
            public override void Render(float a, float dt) { base.Render(a, dt); float k = Mathf.Clamp01(age * 5) * (.94f + Sin(age * 7) * .05f), fade = eyes ? 1 : Mathf.Clamp01(life / .24f); var pic = tr.GetChild(0); pic.localRotation = Quaternion.Euler(0, 0, age * turn); pic.localScale = Vector3.one * (.45f + .55f * k) * (eyes && life < .3f ? .6f + life * 1.3f : .7f + .3f * fade); foreach (var s in rs) s.color = Color.white.A(fade); if (eyes) eyes.gameObject.SetActive(age > full * .45f); }
        }
        void Page1(float X, int f, float up = 0) { var m = Summon(Page, Mathf.FloorToInt(X / 32), Mathf.FloorToInt((GY - 1) / 32)); if (m == null) return; m.facing = f; if (up != 0) m.vy = up; Fuzz(X, GY - 14, 6, 200); }
        int Court => minions.FindAll(m => !m.dead).Count;

        // ================================================================= getting about: he does not walk
        float Px(int s) => s < 0 ? Lo + 46 : Hi - 46; float Len => small ? 150 : 215; static readonly string[] Hid = { "mask", "eye1", "eye2", "eyes.glow", "wild" };
        /// To a place in the air (X, and B for his feet), on his cloud or in one leap.
        IEnumerator Fly(float X, float B, float T, float arc = 0, bool cloud = true)
        {
            noPhysics = true; ride = cloud; floating = !cloud; X = In(X, w / 2 + 2); float x0 = cx, b0 = By; if (Abs(X - x0) > 40) facing = X < x0 ? -1 : 1; q.lean = 1.2f; q.fan = .4f; q.head = -.1f; Sfx(cloud ? "rustle" : "leap", .7f, small ? 1.3f : .9f);
            for (float t = 0; t < T; t += F) { float k = Min(1, t / T), e = k * k * (3 - 2 * k); x = x0 + (X - x0) * e - w / 2; y = b0 + (B - b0) * e - 4 * arc * k * (1 - k) - h; if (Roll(.5f)) fx.Fluff(cx - facing * 40, By - Rand(0, 80), 1, Lint, 90, facing > 0 ? PI : 0, 1, .3f, .8f); yield return null; } x = X - w / 2; y = B - h; q.lean = q.fan = 0;
        }
        IEnumerator Down(float T = .24f) { float b0 = By; noPhysics = true; for (float t = 0; t < T; t += F) { float k = t / T; y = b0 + (GY - b0) * k * k - h; yield return null; } y = GY - h; vy = 0; noPhysics = ride = floating = false; Squash(1.14f, .86f); Sfx("land", .9f, small ? 1.3f : .9f); fx.Dust(cx, GY, 8, look.dust, 180); }
        /// Hangs at a pillar by one hand, looking in.
        IEnumerator Perch_(int s, float up, float T) { yield return Fly(Px(s), GY - up, T, 46, !small); ride = false; floating = true; facing = -s; q.lean = -1.2f; q.sq = .5f; q.bx = -40; q.by = 170; Sfx("land", .7f, 1.2f); fx.Dust(cx + s * 24, By - 60, 4, look.dust, 120); }
        /// The whole length of him in one straight line, through the place where Bead is. Only the needle hurts.
        IEnumerator Arrow(float warn, float speed)
        {
            FacePlayer(); int f = facing; var A = new Vector2(cx, By); var to = new Vector2(bead.cx, Min(GY, bead.cy + 14)); float run = to.x - A.x; if (Abs(run) < 70) run = f * 70; Vector2 E; if (to.y > GY - 36) E = new Vector2(In(to.x + f * 110, w / 2 + 2), GY); else { float ex = f > 0 ? Hi - w / 2 - 2 : Lo + w / 2 + 2, k0 = (ex - A.x) / run; E = new Vector2(ex, Clamp(A.y + (to.y - A.y) * k0, GY - 330, GY)); }
            if ((E.x - A.x) * f < 60) E.x = In(A.x + f * 60, w / 2 + 2); var v = E - A; float dist = Max(60, v.magnitude), deg = Atan2(v.y, Abs(v.x)) * Mathf.Rad2Deg, H = 44 * S; v /= dist; var tip = E + v * Len - new Vector2(0, H); if (tip.y > GY - 8) tip.y = GY - 8; WarnLine(A.x + v.x * 20, A.y - H + v.y * 20, tip.x, tip.y, 40, warn);
            tele = warn; q.hx = -10; q.hy = 60; q.ang = -deg; q.lean = -1.8f; q.sq = .6f; q.head = .5f; q.fan = .3f; rate = 18; Sfx("charge", .9f, small ? 1.3f : 1); for (float t = 0; t < warn; t += F) { x = A.x - f * 14 * Sin(PI * t / warn) - w / 2; yield return null; }
            Sfx("dash", 1.2f, small ? 1.25f : .95f); Sfx("thrust", 1); rate = 50; q.hx = 88; q.hy = 44; q.ang = -deg; q.lean = 2.1f; q.sq = .5f; q.head = -.2f; q.fan = 0; q.bx = -40; q.by = 110; soft = true; g.cam.Kick(f * 5, 0); float T = dist / speed;
            for (float t = 0; t < T; t += F) { float k = Min(1, t / T); x = A.x + (E.x - A.x) * k - w / 2; y = A.y + (E.y - A.y) * k - h; for (int i = 0; i < 6; i++) { float r = 20 + (Len - 20) * i / 5f; hits.Add(new Box(cx + v.x * r - 17, By - H + v.y * r - 17, 34, 34)); } fx.Spark(cx + v.x * Len, By - H + v.y * Len, 1, Silver, 260, f > 0 ? PI : 0, .8f); if (Roll(.6f)) fx.Fluff(cx - f * 50, By - 60, 1, Lint, 160, f > 0 ? PI : 0, .8f, .3f, .7f); yield return null; }
            x = E.x - w / 2; y = E.y - h; soft = false; result = E.y >= GY - 1 ? "floor" : "wall"; if (result == "floor") { noPhysics = floating = ride = false; vy = 0; }
        }
        IEnumerator Stuck(float t)
        {   // the needle is in the floor
            if (By < GY - 4) yield return Down(); snag = true; rate = 24; q.hx = 86; q.hy = 60; q.ang = -21; q.lean = 1; q.sq = .55f; q.open = 1; q.brow = .8f; q.bx = 98; q.by = 72; q.head = -.4f; Sfx("clink", 1.3f, .8f); Shake(4, .2f); fx.Bits(Fwd(236 * S), GY - 4, 10, look.dust, 320, -1.57f, 1.6f); yield return t; snag = false; Rest(); yield return .08f;
        }
        IEnumerator Dizzy(float t, string say = null) { if (say != null) Bark(say, 15); q.open = 1; q.sq = 1.1f; q.lean = -1; q.brow = 1; q.mouth = .4f; q.head = .6f; q.hx = 84; q.hy = 24; q.ang = -5; q.bx = 60; q.by = 150; yield return t; Rest(); yield return .06f; }

        // ================================================================= moves
        protected override bool Shielded(int dir) => hiding; bool hiding;
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); int p_ = phase; if (small) { yield return new Attack("dart", () => On(Dart), 3); yield return new Attack("pogo", () => On(Pogo), 2.4f); yield return new Attack("flurry", () => On(Flurry), d < 420 ? 2.4f : 1.2f); yield return new Attack("hide", () => On(Hide), 2.2f, () => hat != null && hat.landed); yield break; }
            yield return new Attack("cross", () => On(Cross), 3); yield return new Attack("whip", () => On(Whip), d < 480 ? 2.6f : 1.6f); yield return new Attack("sweep", () => On(Sweep), 2.4f);
            if (p_ < 3) { yield return new Attack("sneeze", () => On(Sneeze), 1.7f); yield return new Attack("roll", () => On(Rolling), 1.8f); yield return new Attack("court", () => On(Shed), 1, () => Court < (p_ > 1 ? 2 : 1)); }
            if (p_ == 2) { yield return new Attack("swim", () => On(Swim), 2.3f); yield return new Attack("balloon", () => On(Balloon), 1.8f); }
            if (p_ > 2) { yield return new Attack("storm", () => On(Storm), 2.8f); yield return new Attack("avalanche", () => On(Avalanche), 2.8f); yield return new Attack("rain", () => On(Rain), 1.7f); }
        }

        /// Before every move he shifts: on his cloud, low enough to be hit, round Bead; the small one jumps to a pillar and clings there a moment.
        IEnumerator On(System.Func<IEnumerator> move)
        {
            if (small) { if (move != Hide) { yield return Perch_(Roll(.5f) ? -1 : 1, Rand(150, 220), .38f); float b0 = By; for (float t = 0; t < .5f; t += F) { y = b0 + t * 90 - h; FacePlayer(); yield return null; } } }
            else if (By > GY - 100) { int s = bead.cx < arena.x + arena.w / 2 ? 1 : -1; if (Roll(.3f)) s = -s; yield return Fly(In(bead.cx + s * Rand(150, 250), 70), GY - 62, .42f, 14); FacePlayer(); float x0 = cx; for (float t = 0; t < .5f; t += F) { x = In(x0 + facing * 46 * Sin(t / .5f * PI), 60) - w / 2; y = GY - 62 - Sin(t * 12) * 7 - h; yield return null; } }
            yield return move();
        }

        IEnumerator Cross()
        {   // a thrust, then up to a pillar and through the whole hall in one line; from the second act twice, off both pillars
            if (Roll(.35f)) Bark(Pick("En garde!", "Have at thee!", "A lesson in manners!")); if (DistX() < 380) { if (By < GY - 6) yield return Down(.16f); yield return Thrust(); } int s = cx < bead.cx ? -1 : 1, n = phase > 1 ? 2 : 1; for (int i = 0; i < n; i++) { yield return Perch_(s, i % 2 == 0 ? 170 : 230, i == 0 ? .46f : .36f); yield return Arrow(i == 0 ? .62f : .5f, 1180); s = facing; if (i < n - 1) yield return .06f; } yield return Stuck(1.1f);
        }
        IEnumerator Thrust()
        {
            FacePlayer(); int f = facing; float Y = Clamp(bead.cy, GY - 110, GY - 22), H = GY - Y, low = 1 - H / 150, x0 = cx, go = Min(120, f > 0 ? Hi - w / 2 - cx : cx - Lo - w / 2); tele = .5f; q.hx = -6; q.hy = H + 10; q.ang = 0; q.lean = -1.1f; q.sq = .1f + low * .42f; q.head = .5f; q.by = 176; q.bx = 66; rate = 20; float xa = x0 + f * 53, z = xa + f * (Reach + go); Warn(Min(xa, z), Y - 17, Abs(z - xa), 34, .5f); for (float t = 0; t < .5f; t += F) { x = Clamp(x0 - f * 44 * Sin(PI * Mathf.Pow(t / .5f, .8f)) - w / 2, Lo, Hi - w); yield return null; }
            Sfx("thrust", 1.2f); rate = 46; q.hx = 103; q.hy = H; q.lean = 1.7f; q.sq = .1f + low * .72f; q.head = -.1f; q.bx = -20; q.by = 116; for (float t = 0; t < .14f; t += F) { float k = t / .14f; x = x0 + f * go * (1 - (1 - k) * (1 - k)) - w / 2; xa = cx + f * 53; hits.Add(new Box(f > 0 ? xa : xa - Reach, Y - 15, Reach, 30)); yield return null; } Trail("shot/lintking_lance", Fwd(53 + Reach / 2), Y, Reach / 200, .15f); g.cam.Kick(f * 3, 0); yield return .16f;
        }
        const float Reach = 215;

        IEnumerator Whip()
        {   // whirls on his tails: once along the floor (jump), once a tail's length above it (stay down)
            FacePlayer(); if (DistX() > 300) yield return Fly(bead.cx - facing * 250, GY - 16, .36f, 26); if (Roll(.3f)) Bark(Pick("Mind the tails!", "Round we go!")); int n = phase > 1 ? 3 : 2; bool lowFirst = Roll(.6f);
            for (int i = 0; i < n; i++)
            {
                FacePlayer(); int f = facing; bool low = i % 2 == 0 == lowFirst; float X0 = cx, X1 = In(cx + f * Max(420, DistX() + 210), w / 2 + 2), foot = low ? GY : GY - 92, warn = i == 0 ? .62f : .52f, top = low ? GY - 92 : GY - 250, hh = low ? 92 : 170; Warn(Min(X0, X1) - 112, top, Abs(X1 - X0) + 224, hh, warn, low ? cfg.warn : Lint); tele = warn; q.sq = low ? 1.1f : 0; q.lean = -.8f; q.fan = .7f; Sfx("rustle", 1, low ? .8f : 1.2f); noPhysics = true; ride = !low; float b0 = By;
                for (float t = 0; t < warn; t += F) { float k = t / warn; y = Lerp(b0, foot, Min(1, k * 1.6f)) - h; x = X0 - f * 30 * Sin(PI * k) - w / 2; yield return null; }
                twirl = soft = true; q.lean = 0; q.fan = 1; q.hx = 96; q.hy = low ? 40 : 90; q.ang = 0; Sfx("whip", 1.2f, low ? .7f : 1); Sfx("slash"); float T = Abs(X1 - X0) / 760, tr = 0; for (float t = 0; t < T; t += F) { float k = t / T; x = X0 + (X1 - X0) * k - w / 2; hits.Add(new Box(cx - 112, top + 4, 224, hh - 8)); if ((tr -= F) <= 0) { tr = .07f; Trail("shot/lintking_lance", cx, low ? GY - 40 : GY - 160, .42f, .16f); if (low) fx.Dust(cx, GY, 3, look.dust, 260); } yield return null; } x = X1 - w / 2; twirl = soft = false; q.fan = .2f; Squash(.9f, 1.1f);
            }
            if (By < GY - 4) yield return Down(.2f); yield return Dizzy(.85f);
        }

        IEnumerator Sweep()
        {   // over the hall on his cloud, buttons falling behind him; then he comes down in person
            int s = cx < bead.cx ? -1 : 1; if (Roll(.4f)) Bark(Pick("A royal gift!", "For you, peasant!", "Catch!")); yield return Fly(Px(s), GY - 235, .5f, 0); int passes = phase > 1 ? 2 : 1;
            for (int p_ = 0; p_ < passes; p_++) { float x0 = cx, x1 = Px(-s), T = 1.25f, drop = .12f; facing = -s; q.lean = .9f; q.fan = .5f; q.bx = 20; q.by = 50; for (float t = 0; t < T; t += F) { float k = t / T; x = x0 + (x1 - x0) * k - w / 2; y = GY - 235 + Sin(k * PI * 2) * 26 - h; if ((drop -= F) <= 0 && k < .94f) { drop = phase > 1 ? .24f : .27f; float X = In(cx + facing * 30, 20), up = GY - 12 - (By + 6), T1 = (-40 + Mathf.Sqrt(1600 + 2 * 900 * up)) / 900; WarnFloor(X - 20, 40, T1, 26); g.Add(new Button(this, X, By + 6, new Vector2(0, 40), 900, T1 + .5f, 0, 11)); Sfx("throw", .5f); } yield return null; } s = -s; }
            yield return Kneel(.55f, .5f);
        }
        /// Follows Bead overhead for `hunt`, hangs for `hang`, and drops point first.
        IEnumerator Kneel(float hunt, float hang)
        {
            const float sw = 150; q.lean = .3f; q.fan = .2f; q.hy = 186; q.hx = 62; q.ang = -80; q.bx = 40; q.by = 190; var mark = Warn(cx - sw / 2, GY - 60, sw, 60, hunt + hang + .2f); for (float t = 0; t < hunt; t += F) { float sp = 520 * F; x = In(cx + Clamp(bead.cx - cx, -sp, sp), sw / 2) - w / 2; y += Sin(t * 9) * .8f; mark.box.x = cx - sw / 2; FacePlayer(); yield return null; }
            tele = hang; Bark("KNEEL!", 20); Sfx("warn", .8f); float b0 = By; for (float t = 0; t < hang; t += F) { y = b0 - 26 * Sin(t / hang * PI / 2) - h; yield return null; } ride = false; floating = true; Sfx("drop", 1.3f); yield return GlideTo(x, GY - h, .2f, "in"); noPhysics = floating = false; vy = 0; Sfx("slam", 1.5f, .8f); Shake(11, .4f); g.cam.Kick(0, 8); g.HitStop(.05f); Zone(cx - sw / 2, GY - 70, sw, 70, .14f); fx.Dust(cx, GY, 22, look.dust, 380); Fuzz(cx, GY - 20, 20, 460, -1.57f, 2.6f); Squash(1.3f, .7f);
            snag = true; q.open = 1; q.sq = 1; q.lean = 1; q.brow = 1; q.head = -1; q.hx = 44; q.hy = 150; q.ang = -86; q.bx = 72; q.by = 60; yield return 1.15f; snag = false; Rest(); yield return .06f;
        }

        IEnumerator Sneeze()
        {   // the king has a cold. It blows him clean across his own hall
            int times = phase > 1 ? 2 : 1; for (int s = 0; s < times; s++)
            {
                FacePlayer(); if (DistX() < 150 || By < GY - 6) { int away = bead.cx < arena.x + arena.w / 2 ? 1 : -1; yield return Fly(In(bead.cx + away * 330, 60), GY - 8, .34f, 60); yield return Down(.06f); FacePlayer(); }
                int f = facing; float x0 = cx + f * 26, T = s > 0 ? .75f : .95f; Warn(f > 0 ? x0 : x0 - 600, GY - 140, 600, 140, T + .16f); tele = T; float xs = cx; for (int k = 0; k < 3; k++) { q.head = (k + 1) / 2.2f; q.fan = .22f * (k + 1); q.sq = .1f * k; q.lean = -.55f * (k + 1); q.hx = 60; q.hy = 60; q.ang = -4; q.mouth = .2f + .2f * k; q.brow = .3f * (k + 1); q.by = 176 + k * 8; q.bx = 26; Squash(.97f, 1.04f); Bark(k < 2 ? "ah…" : "AH—", 14 + k * 3); Sfx("rustle", .9f, 1 + k * .15f); for (float t = 0; t < T / 3; t += F) { x = Clamp(x - f * 46 * F, Lo, Hi - w); yield return null; } }
                yield return .14f; rate = 44; q.head = -1.4f; q.fan = 0; q.sq = .75f; q.lean = 2.9f; q.mouth = 1; q.brow = 0; q.by = 60; q.bx = -30; q.hx = 26; q.hy = 40; q.ang = -4; Bark("CHOO!", 26); Sfx("burst", 1.5f); Sfx("spit", 1.3f, .7f); Shake(9, .35f); g.cam.Kick(-f * 7, 0); Squash(1.15f, .86f); float mx = Fwd(62);
                for (int row = 0; row < 2; row++) for (int i = 0; i < 4; i++) { float d = 150 + i * 125 + row * 40, yy = GY - (row == 0 ? 36 : 100); bool page = phase > 1 && row == 0 && i == 3 && s == 0 && Court < 2; g.Add(new Puff(this, mx, yy + Rand(-4, 4), f * d * 2.24f, 0, 32 + i % 2 * 5, 1.4f + i * .08f, -2.2f, page)); }
                Fuzz(mx, GY - 74, 24, 620, f > 0 ? 0 : PI, .8f); q.lean = 2.2f; q.fan = 1; soft = true; noPhysics = floating = true; float b0 = By, c0 = cx, c1 = Px(-f), T1 = .3f + Abs(c1 - c0) / 1500; for (float t = 0; t < T1; t += F) { float k = t / T1; x = c0 + (c1 - c0) * k - w / 2; y = GY - 130 * k - 60 * Sin(k * PI) - h; yield return null; } Sfx("slam", 1); Shake(6, .25f); Squash(.7f, 1.25f); fx.Dust(cx - f * 40, By - 60, 8, look.dust, 220); if (s < times - 1) { yield return .16f; yield return Down(.2f); soft = false; q.head = q.mouth = 0; q.lean = .4f; yield return .08f; continue; }
                q.open = 1; q.sq = .8f; q.lean = -1.4f; yield return .22f; yield return Down(.34f); soft = false; yield return Dizzy(1.1f, "…'scuse me.");
            }
        }

        IEnumerator Rolling()
        {   // curls up, gathers the floor, runs up the far end, hangs over you and drops
            if (By < GY - 6) yield return Down(); FacePlayer(); int d = facing; q.sq = 1.4f; q.lean = 1.2f; q.head = -1; q.fan = .6f; rate = 18; tele = .7f; Sfx("rustle", 1.3f, .8f); if (Roll(.5f)) Bark("Sweep them UP!"); float edge = d > 0 ? Hi : Lo; Warn(Min(cx, edge), GY - 150, Abs(edge - cx), 150, .7f); yield return .2f; curl = true; Fuzz(cx, By - 60, 16, 320); Squash(1.2f, .8f); Sfx("charge"); rollV = d * 260; yield return .5f;
            Sfx("dash", 1.2f, .8f); float sp = (520 + phase * 60) * speedMul, m0 = massT, D = Max(1, Abs(edge - cx)); rollV = d * sp; for (float t = 0; t < 4; t += 1 / 60f) { x = Clamp(x + d * sp / 60, Lo, Hi - w); massT = mass = Min(1.22f, m0 + .24f * Mathf.Clamp01(1 - Abs(edge - cx) / D)); if (x <= Lo || x >= Hi - w) break; if ((int)(t * 6) != (int)((t - 1 / 60f) * 6)) Sfx("rustle", .5f, .6f); yield return null; }
            Shake(7, .3f); Sfx("slam", 1.2f); Fuzz(cx + d * 60, GY - 60, 14, 340); Squash(.75f, 1.2f); noPhysics = true; float ty = Sky + R * 2 - h; rollV = d * 400; yield return GlideTo(Clamp(x - d * 60, Lo, Hi - w), ty, .5f, "out"); noPhysics = true;
            float sw = R * 2 + 10, tx = In(bead.cx, sw / 2), hang = .6f; var mark = Warn(tx - sw / 2, GY - 40, sw, 40, hang + .5f); float hx0 = x; for (float t = 0; t < hang; t += F) { tx = In(bead.cx, sw / 2); mark.box.x = tx - sw / 2; x = Lerp(hx0, tx - w / 2, Mathf.SmoothStep(0, 1, t / hang)); y = ty + Sin(t * 9) * 3; yield return null; }
            tele = .5f; float x1 = tx - w / 2; for (float t = 0; t < .5f; t += F) { x = Lerp(x, x1, .25f) + Sin(t * 70) * 2; yield return null; } Sfx("leap", 1.2f, .8f); rollV = -d * 600; yield return GlideTo(Clamp(x1, Lo, Hi - w), GY - h, .32f, "in"); noPhysics = false; vy = 0; rollV = 0; Sfx("slam", 1.6f, .85f); Shake(12, .4f); g.cam.Kick(0, 7); g.HitStop(.05f); Zone(tx - sw / 2, GY - 70, sw, 70, .14f); fx.Dust(cx, GY, 18, look.dust, 340);
            curl = false; rollAng = 0; massT = Max(1, mass - .12f); Fuzz(cx, By - 60, 34, 480); Squash(1.25f, .72f); if (phase > 1) foreach (int s in new[] { -1, 1 }) if (Court < 3) Page1(In(cx + s * 115, 30), s); q.open = 1; q.fan = 0; q.sq = 1.3f; q.lean = -1; q.brow = 1; q.mouth = .4f; q.head = .6f; q.hx = 84; q.hy = 24; q.ang = -5; q.bx = 60; q.by = 170; yield return 1.25f - phase * .1f; Rest(); yield return .1f;   // dizzy
        }

        IEnumerator Shed()
        {   // plucks his court out of himself while he floats by
            int s = cx < arena.x + arena.w / 2 ? 1 : -1; Bark("ATTEND ME!", 18); Sfx("bell"); int n = Mathf.Clamp((phase > 1 ? 3 : 2) - Court, 1, 2); yield return Fly(In(cx + s * 160, 80), GY - 190, .5f, 0); for (int i = 0; i < n; i++) { q.bx = 24; q.by = 84; q.sq = .3f; tele = .45f; WarnFloor(In(cx + s * 120, 30) - 22, 44, .5f, 24); yield return Fly(In(cx + s * 120, 60), GY - 200 + i * 20, .5f, 0); rate = 30; q.bx = 108; q.by = 146; q.sq = 0; Fuzz(cx, BodyY, 14, 320); Sfx("whip", .6f, 1.3f); Page1(In(cx, 30), DirTo(), -100); yield return .14f; } FacePlayer(); yield return Kneel(.4f, .5f);
        }
        IEnumerator Balloon()
        {
            if (By < GY - 6) yield return Down(); FacePlayer(); q.puff = .3f; q.sq = .8f; q.lean = .5f; q.mouth = 1; q.head = .5f; q.fan = .4f; q.bx = 92; q.by = 150; q.hx = 60; q.hy = 190; q.ang = 60; tele = .7f; Sfx("charge", 1, .8f); Bark("Behold your KING!", 16); for (int i = 0; i < 3; i++) { Squash(.92f, 1.08f); q.puff = .3f + i * .25f; Sfx("spit", .5f, .6f + i * .15f); yield return .233f; } q.puff = 1.1f; q.fan = 0; q.mouth = 0; q.sq = -.1f; q.lean = -.2f; q.head = .3f; q.brow = 0; noPhysics = floating = true; q.hx = 60; q.hy = 96; q.ang = -34; q.by = 214; q.bx = 10; float ty = Max(arena.y + 180, GY - 118) - h; yield return GlideTo(x, ty, .55f, "out"); noPhysics = true;
            const float sw = 172; float dur = 1.5f, drop = 0; var mark = Warn(cx - sw / 2, GY - 60, sw, 60, dur + .45f); for (float t = 0; t < dur; t += F)
            {
                float sp = 300 * F; x = Clamp(x + Clamp(bead.cx - cx, -sp, sp), Lo, Hi - w); y = ty + Sin(t * 3) * 6; mark.box.x = cx - sw / 2; FacePlayer(); if ((drop += F) > .5f) { drop = 0; g.Add(new Button(this, cx + Rand(-50, 50), By - 10, new Vector2(Rand(-60, 60), 80), 900, 2, 0, 11)); Sfx("throw", .6f); } yield return null;
            }
            tele = .45f; rate = 26; q.puff = .75f; q.sq = .7f; q.lean = .5f; q.head = -.7f; q.hy = 186; q.ang = -88; q.hx = 62; q.bx = 40; q.by = 190; q.brow = 0; q.mouth = 1; Bark("KNEEL!", 20); Sfx("warn", .8f); yield return .45f; Sfx("drop", 1.3f); yield return GlideTo(x, GY - h, .2f, "in"); noPhysics = floating = false; vy = 0; Sfx("slam", 1.7f, .8f); Shake(13, .45f); g.cam.Kick(0, 9); g.HitStop(.06f); Zone(cx - sw / 2, GY - 80, sw, 80, .14f); fx.Dust(cx - 50, GY, 14, look.dust, 380); fx.Dust(cx + 50, GY, 14, look.dust, 380); Fuzz(cx, GY - 20, 26, 480, -1.57f, 2.6f); Squash(1.35f, .65f);
            Rest(); q.open = 1; q.sq = 1; q.lean = 1; q.brow = 1; q.head = -1; q.hx = 44; q.hy = 150; q.ang = -86; q.bx = 72; q.by = 60; Bark("pffffbbbt", 16); Sfx("buzz", 1.2f, .7f); for (float t = 0; t < .6f; t += F) { fx.Fluff(Fwd(-70), BodyY + 20, 1, Lint, 380, facing > 0 ? PI : 0, .6f, .3f, .5f); if ((int)(t * 12) % 2 == 0) Squash(1.02f, .98f); yield return null; } yield return .7f; Rest(); yield return .06f;
        }


        IEnumerator Swim()
        {   // under the drift, the crown like a fin; twice, three times up through it point first
            FacePlayer(); q.sq = -.1f; q.fan = .6f; q.lean = -.5f; yield return Fly(cx - facing * 40, GY - 90, .26f, 0, false); soft = true; Sfx("drop"); yield return GlideTo(x, GY - h, .14f, "in"); noPhysics = true; Fuzz(cx, GY - 10, 26, 460, -1.57f, 2); Sfx("burst", .8f, .8f); int n = phase > 2 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                gone = true; hittable = harmful = false; floating = ride = false; crownOn = false; hat = new Hat { held = true, x = cx, y = GY - 20 }; sunkX = cx; heapK = .1f; heapTo = .36f; float hunt = i == 0 ? 1.05f : .75f; for (float t = 0; t < hunt; t += F) { float sp = 390 * F, v = Clamp(bead.cx - sunkX, -sp, sp); sunkX = In(sunkX + v, 66); if (Abs(v) > .5f) facing = v < 0 ? -1 : 1; x = sunkX - w / 2; y = GY - h; hat.x = sunkX; hat.y = GY - 34 - Sin(t * 14) * 3; hat.rot = -facing * .2f + Sin(t * 14) * .1f; if (Roll(.7f)) fx.Fluff(sunkX - facing * Rand(10, 60), GY - 12, 1, Lint, 240, -1.57f, 1.4f, .3f, .7f); if ((int)(t * 7) != (int)((t - F) * 7)) Sfx("rustle", .5f, .7f); yield return null; }
                Sfx("warn"); Warn(sunkX - 60, GY - 250, 120, 250, .55f); for (float t = 0; t < .55f; t += F) { hat.x = sunkX + Sin(t * 70) * 3; hat.y = GY - 34 + t * 40; heapTo = .36f + t * .3f; yield return null; } gone = false; crownOn = true; hat = null; heapTo = 0; heapK = .1f; hittable = harmful = true; FacePlayer(); p.hx = q.hx = 34; p.hy = q.hy = 206; p.ang = q.ang = 84; q.fan = .8f; q.sq = -.2f; q.lean = -.3f; q.head = .9f; twirl = floating = true; Sfx("burst", 1.3f, .9f); Sfx("slash", 1.2f); Shake(8, .3f); Fuzz(cx, GY - 20, 30, 620, -1.57f, 1.2f); fx.Bits(cx, GY - 10, 12, Gilt, 460, -1.57f, 1.4f);
                for (float t = 0; t < .24f; t += F) { float k = t / .24f; y = GY - 190 * (1 - (1 - k) * (1 - k)) - h; if (t < .16f) hits.Add(new Box(sunkX - 56, GY - 250, 112, 250)); yield return null; } twirl = false; if (i < n - 1) { int s = bead.cx < arena.x + arena.w / 2 ? 1 : -1; soft = true; yield return Fly(In(bead.cx + s * 260, 70), GY, .42f, 40, false); Fuzz(cx, GY - 10, 20, 420, -1.57f, 2); Sfx("burst", .6f, .8f); } else { soft = false; int s = cx < arena.x + arena.w / 2 ? 1 : -1; yield return Fly(In(cx + s * 190, 70), GY - 40, .4f, 30); yield return Down(.18f); }
            }
            yield return Dizzy(1.15f);
        }

        IEnumerator Storm()
        {   // the whirlwind goes from wall to wall. The clouds hang above it
            int s = cx < arena.x + arena.w / 2 ? -1 : 1; yield return Fly(Px(s), GY - 6, .45f, 30); ride = false; facing = -s; int d = -s; q.sq = .7f; q.lean = -1.4f; q.mouth = 1; tele = .9f; Sfx("charge", 1.1f, .8f); Bark(Pick("I SHALL SWEEP YOU AWAY!", "OFF MY FLOOR!"), 16); float up = 0; void Lane(float t) => Warn(Lo, GY - 132 - up, arena.w, 132, t); Lane(.95f); yield return .3f; q.spin = 1; q.sq = q.lean = 0; q.hx = 100; q.hy = 130; q.ang = 8; q.bx = 30; q.by = 205; spinning = soft = true; noPhysics = true; yield return .65f; int passes = 2;
            for (int i = 0; i < passes; i++) { Sfx("howl", 1.2f); float x0 = cx, x1 = Px(d < 0 ? -1 : 1), T = Abs(x1 - x0) / 520; for (float t = 0; t < T; t += F) { x = x0 + (x1 - x0) * (t / T) - w / 2; y = GY - up - h; hits.Add(new Box(cx - 64, GY - 130 - up, 128, 130)); float dx = cx - bead.cx; if (Abs(dx) < 420 && !bead.dead && bead.cy > GY - 150 && i == 0) room.MoveX(ref bead.m.b, Sign(dx) * 60 / 60f); g.cam.AddTrauma(.012f); if (Roll(.7f)) fx.Dust(cx + Rand(-60, 60), GY, 1, look.dust, 300); if (Roll(.5f)) fx.Bits(cx + Rand(-80, 80), GY - Rand(0, 160), 1, Pick(Lint, Wine, Gilt), 360); yield return null; } d = -d; facing = d; if (i < passes - 1) { up = 128; Lane(.7f); Shake(4, .2f); for (float t = 0; t < .7f; t += F) { y = GY - up * Mathf.SmoothStep(0, 1, t / .5f) - h; x += Sin(t * 30) * 1.2f; yield return null; } } }
            spinning = soft = false; q.spin = 0; noPhysics = false; Sfx("land", 1.3f, .8f); Fuzz(cx, BodyY, 26, 460); yield return Down(.26f); Shake(5, .3f); yield return Dizzy(1.4f, "…which way…");
        }

        IEnumerator Avalanche()
        {   // rolls himself up with everything he has and goes once round the room: floor, wall, roof, wall
            FacePlayer(); int d = cx < arena.x + arena.w / 2 ? 1 : -1; if (By < GY - 6) yield return Down(); facing = d; q.sq = 1.4f; q.lean = 1.2f; q.head = -1; q.fan = .6f; rate = 18; tele = .8f; Bark("THE WHOLE ROOM! MINE!", 17); Sfx("rustle", 1.3f, .7f); float Top = Max(arena.y + 8, GY - 480), wide = 200; void Flat_(float t) => Warn(Lo, GY - 170, arena.w, 170, t); void Side(int s, float t) => Warn(s > 0 ? Hi - wide : Lo, Top, wide, GY - Top, t); Flat_(.8f); yield return .25f; curl = true; noPhysics = true; Fuzz(cx, By - 60, 20, 340); Squash(1.2f, .8f); Sfx("charge", 1, .8f); rollV = d * 300; yield return .55f;
            const float sp = 640; float m0 = mass; rollV = d * sp; var c = new Vector2(cx, 0); void At(float X, float Y) { float r = 62 * mass; x = Clamp(X, Lo + r, Hi - r) - w / 2; y = Clamp(Y, Top + r, GY - r) + r - h; } float rum = 0; bool chalked1 = false;
            for (int leg = 0; leg < 5; leg++)
            {
                chalked1 = false; float r0 = 62 * mass, from = leg == 0 ? cx : leg == 2 ? (d > 0 ? Hi : Lo) : leg == 4 ? (d > 0 ? Lo : Hi) : leg == 1 ? GY : Top, to = leg == 0 ? (d > 0 ? Hi : Lo) : leg == 1 ? Top : leg == 2 ? (d > 0 ? Lo : Hi) : leg == 3 ? GY : arena.x + arena.w / 2; float len = Max(1, Abs(to - from) - (leg == 4 ? r0 : leg == 0 ? r0 : 2 * r0)), sg = Sign(to - from), a = from + (leg == 0 ? 0 : sg * r0); int side = leg == 1 || leg == 0 ? d : -d;
                for (float g_ = 0; g_ < len; g_ += sp * F) { massT = mass = Min(1.86f, mass + .13f * F); float v = a + sg * g_; if (leg == 0 || leg == 4) At(v, GY); else if (leg == 2) At(v, Top); else At(side > 0 ? Hi : Lo, v); if (!chalked1 && len - g_ < sp * .62f) { chalked1 = true; if (leg == 0) Side(d, .62f); else if (leg == 2) Side(-d, .62f); else if (leg == 3) Flat_(.62f); } if ((rum -= F) < 0) { rum = .14f; Sfx("rustle", .6f, .55f); g.cam.AddTrauma(.05f); } if (Roll(.8f)) fx.Fluff(cx + Rand(-60, 60), By - 62 * mass + Rand(-60, 60), 1, Lint, 200, 0, TAU, .34f, .9f); if (leg == 2 && Roll(.5f)) fx.Bits(cx, Top + 10, 2, look.dust, 200, 1.57f, 1.2f); yield return null; }
                Shake(leg == 4 ? 5 : 8, .3f); Sfx("slam", 1.1f, .9f); g.cam.Kick(leg == 0 ? d * 6 : 0, leg == 3 ? 6 : 0);
            }
            curl = false; rollAng = rollV = 0; massT = 1.3f; noPhysics = false; y = GY - h; vy = 0; Fuzz(cx, GY - 90, 44, 620); Squash(1.3f, .7f); yield return Dizzy(1.5f, "…too much dust.");
        }

        IEnumerator Rain()
        {   // thimbles from the sky, every other lane, while he rides over it
            Bark("BY ROYAL DECREE!", 20); Sfx("bell", 1.2f); yield return Fly(arena.x + arena.w / 2, GY - 250, .5f, 0); Raise(); q.fan = q.mouth = 1; q.head = .8f; q.lean = -.4f; q.by = 200; q.bx = 70; tele = .5f; float y0 = Max(arena.y + 26, GY - 560), G = 1500, fall = (-300 + Mathf.Sqrt(90000 + 2 * G * (GY - 24 - y0))) / G; var lanes = new List<float>(); for (float X = Lo + 50; X < Hi - 30; X += 100) lanes.Add(X); float sway = 0;
            for (int v = 0; v < 3; v++) { for (int i = v % 2; i < lanes.Count; i += 2) Warn(lanes[i] - 20, y0, 40, GY - y0, .6f + fall); Sfx("warn"); q.hy = 176; for (float t = 0; t < 1.24f; t += F) { sway += F; x = arena.x + arena.w / 2 + Sin(sway * 1.7f) * 260 - w / 2; y = GY - 250 + Sin(sway * 3.4f) * 24 - h; FacePlayer(); if (t >= .6f && t - F < .6f) { q.hy = 206; Sfx("drop", 1.1f); Shake(3, .2f); for (int i = v % 2; i < lanes.Count; i += 2) Fire(lanes[i], y0, 0, 300, new Opt { gravity = G, art = "shot/lintking_thimble", r = 20, life = 2, noScale = true, color = "#ffffff", onDie = s => { if (Abs(s.cx - bead.cx) < 500) fx.Dust(s.cx, GY, 3, look.dust, 160); } }); } yield return null; } }
            Rest(); yield return Kneel(.5f, .5f);
        }

        // ================================================================= the last act: he is small, and very quick
        IEnumerator Dart()
        {   // pillar, pillar, a breath, pillar: a straight line every time
            int s = cx < bead.cx ? -1 : 1; for (int i = 0; i < 3; i++) { yield return Perch_(s, i == 1 ? 240 : 170, .34f); if (i == 2) { q.head = .8f; yield return .3f; } yield return Arrow(i == 2 ? .55f : .48f, 1420); s = facing; } yield return Stuck(1.05f);
        }
        IEnumerator Pogo()
        {   // on the point of his needle
            if (Roll(.5f)) Bark(Pick("STOP. LAUGHING.", "HOLD STILL!"), 15); for (int i = 0; i < 5; i++) { float X = In(bead.cx + (i % 2 == 0 ? 0 : bead.m.vx * .3f), 40), T = i == 3 ? .8f : .58f; WarnFloor(X - 38, 76, T, 40); q.hx = 14; q.hy = 96; q.ang = -88; q.sq = .3f; q.bx = 14; q.by = 116; q.lean = .1f; yield return Fly(X, GY, T, i == 3 ? 260 : 185, false); q.sq = .9f; Zone(X - 36, GY - 44, 72, 44, .1f); Sfx("clink", 1, .9f + i * .08f); Sfx("land"); Shake(4, .15f); fx.Dust(X, GY, 6, look.dust, 240); fx.Spark(X, GY - 4, 6, Silver, 300, -1.57f, 2); Squash(1.2f, .8f); } noPhysics = floating = false; y = GY - h; vy = 0; yield return Stuck(1f);
        }
        IEnumerator Flurry()
        {   // runs in: low, low, high, low
            if (By < GY - 4) { int s = cx < bead.cx ? -1 : 1; yield return Fly(In(bead.cx + s * 210, 40), GY, .36f, 40, false); yield return Down(.04f); } FacePlayer(); q.lean = 1.6f; q.head = .3f; for (float t = 0; t < .7f && DistX() > 170; t += F) { FacePlayer(); x = Clamp(x + facing * 520 * F, Lo, Hi - w); if (Roll(.4f)) fx.Dust(Fwd(-30), GY, 1, look.dust, 160); yield return null; }
            for (int i = 0; i < 4; i++) { FacePlayer(); int f = facing; bool up = i == 2; float Y = GY - (up ? 84 : 22), x0 = cx, go = 74, a = x0 + f * 22, z = a + f * (Len + go); Warn(Min(a, z), Y - 17, Abs(z - a), 34, .46f); tele = .46f; rate = 24; q.hx = -10; q.hy = (GY - Y) / S; q.ang = 0; q.lean = -1.2f; q.sq = up ? 0 : .6f; q.bx = 50; q.by = 170; for (float t = 0; t < .46f; t += F) { x = Clamp(x0 - f * 34 * Sin(PI * t / .46f) - w / 2, Lo, Hi - w); yield return null; } rate = 50; q.hx = 100; q.lean = 1.7f; Sfx("thrust", 1, 1.15f + i * .05f); for (float t = 0; t < .1f; t += F) { x = Clamp(x0 + f * go * t / .1f - w / 2, Lo, Hi - w); hits.Add(new Box(f > 0 ? cx + 22 : cx - 22 - Len, Y - 15, Len, 30)); yield return null; } fx.Spark(cx + f * (Len + 20), Y, 5, Silver, 380, f > 0 ? 0 : PI, .8f); yield return .05f; }
            yield return Stuck(.95f);
        }
        IEnumerator Hide()
        {   // gets in under his crown and spins across the room with it. Nothing goes through steel; the wall takes it off him
            var c = hat; if (c == null || !c.landed) { yield return .1f; yield break; } Bark("MINE!", 20); Sfx("screech", 1, 1.2f); FacePlayer(); facing = c.x < cx ? -1 : 1; yield return .2f; soft = true; yield return Fly(c.x, GY, .3f + Abs(c.x - cx) / 1600, 120, false); hat.held = bagged = hiding = true; soft = false; noPhysics = floating = false; y = GY - h; vy = 0; Sfx("clink", 1.4f, .7f); Shake(4, .2f); q.sq = 1; q.lean = 0; float a = 0; void Wear(float wob) { a += wob * F; hat.x = cx; hat.y = By - 8; hat.rot = Sin(a) * .14f; }
            int d = bead.cx < cx ? -1 : 1; for (int i = 0; i < 2; i++)
            {
                float edge = d > 0 ? Hi - 46 : Lo + 46; Warn(Min(cx, edge) - 44, GY - 100, Abs(edge - cx) + 88, 100, .6f); tele = .6f; Sfx("warn"); for (float t = 0; t < .6f; t += F) { Wear(20 + t * 60); y = GY - h; x += Sin(t * 60) * 1.2f; yield return null; } twirl = true; Sfx("dash", 1.1f, .8f); while (Abs(edge - cx) > 8) { x += d * Min(660 * F, Abs(edge - cx)); Wear(60); hits.Add(new Box(cx - 40, GY - 98, 80, 98)); if (Roll(.6f)) fx.Spark(cx, GY - 3, 1, Gilt, 300, d > 0 ? -2.6f : -.5f, .8f); yield return null; } Sfx("clink", 1.5f, .6f); Sfx("bonkWall", 1); Shake(8, .3f); fx.Spark(cx + d * 40, GY - 50, 12, Silver, 420); twirl = false; d = -d;
            }
            hiding = bagged = false; hat = null; Doff(); hat.x = cx; hat.y = GY - 110; hat.vx = d * 260; yield return Dizzy(1.5f);
        }
        /// Bead has knocked the crown at him, and it fits right over his head.
        float wary; IEnumerator Bagged()
        {
            wary = age + 11.5f; stunned = bagged = true; hat.held = true; Sfx("clink", 1.6f, .7f); Sfx("bossHit", 1.2f); g.HitStop(.08f); g.SlowMo(.4f, .3f); Shake(7, .3f); if (By < GY - 4) { noPhysics = true; yield return Down(.2f); } Bark("WHO PUT OUT THE LIGHT?!", 16); float v = 0; for (float t = 0; t < 2.3f; t += F) { v += (Sin(t * 5) * 150 - v) * .1f; x = Clamp(x + v * F, Lo, Hi - w); if (Abs(v) > 20) facing = v < 0 ? -1 : 1; q.hx = 60 + Sin(t * 13) * 30; q.hy = 110 + Sin(t * 11) * 50; q.bx = 60 + Sin(t * 12 + 2) * 30; q.by = 120 + Sin(t * 14) * 50; q.sq = .3f; q.open = 1; hat.x = cx; hat.y = By - 30 + Sin(t * 16) * 3; hat.rot = Sin(t * 9) * .2f; if (Roll(.06f)) Sfx("clink", .4f, 1.3f); yield return null; }
            stunned = bagged = false; hat = null; Doff(); hat.x = cx; hat.y = By - 90; Sfx("whip"); Rest(); yield return .2f;
        }
        /// The crown where it lies: a thing to hit.
        class Cap : Mob
        {
            readonly LintKing k; float cool; bool flying; public Cap(LintKing k) : base(k.g, k.cx - 32, k.GY - 74, 64, 74, "cap") { this.k = k; harmful = false; hp = maxHp = 999; }
            public override float Weight => 9; public override bool OnBonk(float dmg, int dir) { Send(dir); return true; } public override void Hurt(float dmg, int dir, string src) { if (!dead) Send(dir); }
            void Send(int dir) { var c = k.hat; if (c == null || c.held || cool > 0) return; if (dir == 0) dir = bead.m.facing; cool = .3f; c.landed = false; c.vx = dir * 700; c.vy = -330; c.vr = dir * 13; flying = c.light = true; g.snd.Play("clink", 1.3f, .8f); g.fx.Spark(c.x, c.y - 30, 12, Gilt, 420); g.HitStop(.04f); }
            public override void Step(float dt)
            {
                cool -= dt; var c = k.hat; if (k.dead) { dead = true; return; } if (c == null) { x = -9999; return; } x = c.x - w / 2; y = c.y - h + 6; hittable = !c.held; if (!flying) return; if (c.landed) { flying = c.light = false; return; } if (k.mode != "fight" || k.bagged || k.stunned || !k.hittable) return; foreach (var q in k.Shape()) if (q.Hits(new Box(x - 6, y - 6, w + 12, h + 12))) { if (k.age < k.wary) { c.vx *= -.4f; c.vy = -260; flying = c.light = false; g.snd.Play("clink", 1, .6f); k.Bark("NOT TWICE!", 15); return; } flying = c.light = false; k.Interrupt(k.Bagged()); return; }
            }
        }

        // ================================================================= the whirlwind: rings of combed lint that really go round
        const int Rings = 7, Seg = 14; Mesh ringF, ringB; GameObject front, back; readonly Vector3[] vf = new Vector3[Rings * (Seg + 1) * 2], vb = new Vector3[Rings * (Seg + 1) * 2]; readonly Vector2[] uf = new Vector2[Rings * (Seg + 1) * 2], ub = new Vector2[Rings * (Seg + 1) * 2]; readonly Color[] cf = new Color[Rings * (Seg + 1) * 2], cb = new Color[Rings * (Seg + 1) * 2];
        void Funnel()
        {
            Art.Tex(A_ + "swirl").wrapMode = TextureWrapMode.Repeat; int[] Tri(params int[] o) { var l = new List<int>(); for (int i = 0; i < Rings; i++) for (int s = 0; s < Seg; s++) foreach (int k in o) l.Add((i * (Seg + 1) + s) * 2 + k); return l.ToArray(); }
            Mesh M(int[] t) { var m = new Mesh(); m.MarkDynamic(); m.vertices = vf; m.uv = uf; m.colors = cf; m.triangles = t; return m; } ringF = M(Tri(0, 2, 1, 2, 3, 1)); ringB = M(Tri(0, 1, 2, 2, 1, 3)); var mat = Art.TexMat(A_ + "swirl"); front = Art.Mesh(g.actors, ringF, mat, Art.Actor + 6, "lk front").gameObject; back = Art.Mesh(g.actors, ringB, mat, Art.Actor, "lk back").gameObject; front.SetActive(false); back.SetActive(false);
        }
        float Wide(float u) => 38 + u * 66; float Sway(float u) => Sin(age * 5 + u * 4) * 13 * u; float High(float u) => 14 + u * 150;
        void Whirl()
        {
            bool on = p.spin > .06f; front.SetActive(on); back.SetActive(on); for (int i = 0; i < junk.Length; i++) { junk[i].enabled = on; if (!on) continue; float u = (i + .5f) / junk.Length, a = age * (7 + i * .4f) + i * 2.1f; junk[i].transform.position = U.W(cx + Sway(u) + Cos(a) * (Wide(u) + 20) * p.spin, By - High(u) * p.spin + Sin(a) * 14); junk[i].transform.rotation = Quaternion.Euler(0, 0, a * 90); junk[i].sortingOrder = Sin(a) > 0 ? Art.Actor + 7 : Art.Actor - 1; }
            if (!on) return; float k = p.spin; for (int i = 0; i < Rings; i++) { float u = i / (Rings - 1f), W = Wide(u) * (.4f + .6f * k), Y = By - High(u) * k, X = cx + Sway(u), hh = 25 + u * 7, dip = 7 + u * 12, spd = age * (3.1f - u); for (int s = 0; s <= Seg; s++) { float f = s / (float)Seg, a = f * PI, c = Cos(a), n = Sin(a); int v = (i * (Seg + 1) + s) * 2; float wob = Sin(age * 11 + i * 1.7f) * 3; vf[v] = U.W(X - c * W, Y + n * dip - hh + wob); vf[v + 1] = U.W(X - c * W, Y + n * dip + hh + wob); vb[v] = U.W(X + c * W, Y - n * dip - hh); vb[v + 1] = U.W(X + c * W, Y - n * dip + hh); float uu = f * (.5f + u * .5f) + spd + i * .37f; uf[v] = new Vector2(uu, 1); uf[v + 1] = new Vector2(uu, 0); ub[v] = new Vector2(uu + .5f, 1); ub[v + 1] = new Vector2(uu + .5f, 0); float sh = .72f + .28f * n - f * .12f; cf[v] = cf[v + 1] = new Color(sh, sh, sh, Mathf.Clamp01(k * 1.6f)); cb[v] = cb[v + 1] = new Color(.42f, .38f, .5f, Mathf.Clamp01(k * 1.6f)); } }
            ringF.vertices = vf; ringF.uv = uf; ringF.colors = cf; ringF.RecalculateBounds(); ringB.vertices = vb; ringB.uv = ub; ringB.colors = cb; ringB.RecalculateBounds();
        }

        // ================================================================= the puppet
        /// A painting on a soft sheet: whoever draws it says where each point of the cloth goes. Points are in units from its pivot, as drawn.
        class Cloth
        {
            readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] rest, now; readonly Material paint, flash;
            public Cloth(LintKing k, string name, int nx, int ny)
            {
                var sp = k.by[name].sprite; float ppu = sp.pixelsPerUnit, W = sp.rect.width / ppu, H = sp.rect.height / ppu, X = sp.pivot.x / ppu, Y = sp.pivot.y / ppu; rest = new Vector3[(nx + 1) * (ny + 1)]; now = new Vector3[rest.Length]; var uv = new Vector2[rest.Length]; var col = new Color[rest.Length]; var tri = new List<int>();
                for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { int v = j * (nx + 1) + i; uv[v] = new Vector2(i / (float)nx, j / (float)ny); rest[v] = new Vector3(uv[v].x * W - X, uv[v].y * H - Y); col[v] = Color.white; if (i < nx && j < ny) tri.AddRange(new[] { v, v + nx + 1, v + 1, v + 1, v + nx + 1, v + nx + 2 }); }
                mesh = new Mesh(); mesh.MarkDynamic(); mesh.vertices = rest; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri.ToArray(); paint = Art.TexMat(A_ + name); flash = new Material(Art.Flash) { mainTexture = paint.mainTexture }; r = Art.Mesh(k.rig.root, mesh, paint, k.by[name].sortingOrder, "cloth"); k.by[name].enabled = false;
            }
            public void Show(bool on, bool lit) { if (r.enabled != on) r.enabled = on; r.sharedMaterial = lit ? flash : paint; }
            public void Bend(System.Func<Vector3, Vector3> f) { for (int i = 0; i < rest.Length; i++) now[i] = f(rest[i]); mesh.vertices = now; mesh.RecalculateBounds(); }
            public void Kill() { if (r) Kit.Kill(r.gameObject); Object.Destroy(mesh); Object.Destroy(flash); }
        }
        readonly Cloth mantle, torn, wing; float drag, rise, spread, px_, py_; Vector2 clasp;
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        void Set(string n, Vector2 at, float rot, float k = 1) { var t = by[n].transform; t.localPosition = at; t.localRotation = Quaternion.Euler(0, 0, rot); t.localScale = new Vector3(k, k, 1); }
        /// Lay a limb (drawn pointing left from its joint, `len` long) from a to b.
        float Bone(string n, Vector2 a, Vector2 b, float len) { var d = b - a; float r = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 180; var t = by[n].transform; t.localPosition = a; t.localRotation = Quaternion.Euler(0, 0, r); t.localScale = new Vector3(Mathf.Clamp(d.magnitude / len, .7f, 1.4f), 1, 1); return r; }
        /// Where the elbow or knee goes. side > 0 bends it counter-clockwise of the line from a to c.
        static Vector2 Joint(Vector2 a, Vector2 c, float l1, float l2, float side) { var d = c - a; float D = d.magnitude, st = Mathf.Max(1, D / (l1 + l2) * 1.002f); l1 *= st; l2 *= st; D = Mathf.Max(D, Mathf.Abs(l1 - l2) + .05f); float w = Mathf.Acos(Mathf.Clamp((D * D + l1 * l1 - l2 * l2) / (2 * D * l1), -1, 1)) * Mathf.Rad2Deg; return a + Rot(d.normalized * l1, w * side); }
        static readonly (string, float, float)[] Eyes = { ("eye1", -.47f, .74f), ("eye2", .01f, .81f) };
        void Show(string n, bool on) => by[n].enabled = on;
        protected override void Draw(float dt)
        {
            if (rig == null || by.Count == 0) return; Scenery(dt); float sleep = 0; if (gone && mode == "fight") sleep = 0; bool rag = fray >= 1 || phase > 1, bare = small, air = floating || p.spin > .3f, lit = flashT > 0, dying = mode == "dying"; float br = Sin(age * (sleep > .5f ? 1.5f : 2.2f));
            foreach (var kv in by) kv.Value.enabled = !curl; foreach (var n in new[] { "mantle", "mantle2", "wing" }) Show(n, false); Show("ball", curl); Show("slit", curl); Show("crown", crownOn); if (bare) { Show("flap", false); Show("pad", false); } Show("wild", !curl && (small || dying)); if (bare) { Show("collar", false); if (bagged) foreach (var n in Hid) Show(n, false); } foreach (var n in new[] { "hole", "heart", "heart.glow" }) Show(n, !curl && (bare || dying)); mantle.Show(!curl && !rag && !bare, lit); torn.Show(!curl && rag && !bare, lit);
            var root = rig.root; root.localPosition = new Vector3(0, p.spin * 2.75f, 0); root.localRotation = Quaternion.Euler(0, 0, p.spin > .2f ? Sin(age * 9) * 7 * p.spin : 0); twirlA = Mathf.MoveTowards(twirlA, twirl ? 1 : 0, dt * 7); root.localScale = gone ? new Vector3(1e-4f, 1e-4f, 1) : new Vector3(Lerp(1, Cos(age * 21), Max(twirlA, Mathf.Clamp01(p.spin * 1.5f - .3f))) * S, S, 1); if (gone) foreach (var kv in by) kv.Value.enabled = false;
            // how fast he goes, forward and up, in units: the mantle lags behind it
            float vx_ = (cx - px_) / 32 / dt * facing, vy_ = -(By - py_) / 32 / dt; px_ = cx; py_ = By; if (Abs(vx_) > 60) vx_ = 0; if (Abs(vy_) > 60) vy_ = 0; drag += (Mathf.Clamp(vx_ / 14, -1, 1.2f) - drag) * U.Damp(7, dt); rise += (Mathf.Clamp(vy_ / 16, -1.2f, 1) - rise) * U.Damp(6, dt);
            if (curl) { wing.Show(false, lit); float k = mass; Set("ball", new Vector2(0, 1.94f * k), rollAng * Mathf.Rad2Deg * (facing < 0 ? -1 : 1), k); Set("slit", new Vector2(-.5f * k, 2.2f * k), Sin(age * 20) * 4, k * .95f); Set("crown", new Vector2(Sin(age * 14) * .14f, 3.75f * k), Sin(age * 20) * 13); }
            else
            {
                float lean = p.lean, sq = p.sq, shk = tele > 0 ? Sin(age * 46) * .02f : 0, step = rig.going, w = rig.walk * 1.1f; Vector2 P2(float X, float Y) => new Vector2(X, Y);
                // hips, back, neck
                var hip = P2(.1f - lean * .34f, 2.5f - sq * 1.02f + br * .02f + step * Abs(Sin(w)) * .1f); hip = Vector2.Lerp(hip, P2(.75f, .62f), sleep); float back = Lerp(3 + lean * 13 + br * .5f, 30 + br * 1.5f, sleep); Vector2 On(float X, float Y) => hip + Rot(new Vector2(X, Y), back);
                var neck = On(-.06f, 1.84f); clasp = On(.02f, 1.42f); float head = Lerp(back * .35f - p.head * 19 + (stunned ? Sin(age * 5) * 5 : Sin(age * 1.7f) * 1.2f), 58 + br * 2, sleep); Vector2 Up(float X, float Y) => neck + Rot(new Vector2(X, Y), head);
                Set("torso", hip, back); Set("hole", hip, back); Set("heart", On(0, .83f), age * 20, 1 + Sin(age * 7) * .1f); Set("heart.glow", On(0, .83f), 0, 1 + Sin(age * 7) * .14f);
                Set("mask", neck, head); var gaze = rig.look * .04f; float shut = sleep > .4f || p.head > 1.2f && !stunned ? 1 : p.open > .5f || stunned ? .55f : 0, pan = p.brow > .8f && shut < .1f ? 1.25f : 1; foreach (var (n, X, Y) in Eyes) { Set(n, Up(X, Y) + gaze, head); by[n].transform.localScale = new Vector3(pan, pan * Lerp(1, .16f, shut), 1); } Set("eyes.glow", Up(-.3f, .74f), 0, .8f); by["eyes.glow"].color = Color.white.A((sleep > .5f ? 0 : tele > 0 ? 1 : .5f) * (1 - shut * .8f));
                Set("crown", Up(.06f, 1.36f - sleep * .1f), head - 13 - p.open * 6 + Sin(age * 2) * 1.6f + (tele > 0 ? Sin(age * 30) * 1.5f : 0) - sleep * 8); Set("wild", Up(.02f, 1.2f), head + Sin(age * 3) * 3);
                Set("collar", clasp + P2(.05f, -.05f), back * .8f - p.open * 10 + Sin(age * 1.3f) * 1.2f + drag * 5, .8f + .2f * Mathf.Sqrt(mass)); Set("flap", On(.36f, 1.36f), back * .4f + Sin(age * 1.6f + 1) * 3 + drag * 24 - p.open * 14); { var fl = by["flap"].transform; fl.localScale = new Vector3(1, Mathf.Clamp(fl.localPosition.y / 3.05f, .4f, 1), 1); } Set("pad", On(.24f, 1.32f), back * .5f + Sin(age * 1.8f) * 1.6f + drag * 8);
                // legs: feet stay where a fencer would put them
                float fwd = Mathf.Max(0, lean), bk = Mathf.Max(0, -lean); var f1 = P2(-.78f - fwd * .62f - bk * .1f - Mathf.Clamp01(sq) * .25f, .42f); var f2 = P2(.8f + fwd * .55f + bk * .3f + Mathf.Clamp01(sq) * .35f, .42f); float s1 = 0, s2 = 0; f1 += P2(Sin(w) * .55f * step, Mathf.Max(0, Cos(w)) * .4f * step); f2 += P2(-Sin(w) * .55f * step, Mathf.Max(0, -Cos(w)) * .4f * step); if (air) { float dang = Sin(age * 5); f1 = hip + P2(-.5f + dang * .16f, -2.35f); f2 = hip + P2(.42f - dang * .2f, -2.25f + dang * .1f); s1 = 34; s2 = 40; }
                f1 = Vector2.Lerp(f1, P2(-1.2f, .42f), sleep); f2 = Vector2.Lerp(f2, P2(-.55f, .42f), sleep); var h1 = hip + P2(-.13f, .02f); var h2 = hip + P2(.15f, 0); var k1 = Joint(h1, f1, 1.3f, 1.35f, -1); var k2 = Joint(h2, f2, 1.3f, 1.35f, air ? 1 : -1); if (!air) { k1.y = Mathf.Max(k1.y, .26f); k2.y = Mathf.Max(k2.y, .26f); } Bone("thigh", h1, k1, 1.28f); Bone("shin", k1, f1, 1.34f); Bone("thigh2", h2, k2, 1.28f); Bone("shin2", k2, f2, 1.34f); Set("shoe", f1, s1 - Mathf.Max(0, Sin(w)) * 16 * step); Set("shoe2", f2, s2 - Mathf.Max(0, -Sin(w)) * 16 * step);
                // arms: the hands go where the pose says
                var H = P2(-p.hx / 32 + shk, p.hy / 32); var S1 = On(.26f, 1.2f); var e1 = Joint(S1, H, 1.36f, 1.86f, p.hx < 20 ? -1 : 1); Bone("uarm", S1, e1, 1.36f); float fa = Bone("farm", e1, Vector2.Lerp(e1, H, .82f), 1.5f); Set("hand", H, fa); Set("needle", H, -p.ang + (snag ? Sin(age * 44) * 1.6f * p.open : 0));
                var B2 = P2(-p.bx / 32 - shk, p.by / 32 + br * .03f); var S2 = On(-.4f, 1.2f); var e2 = Joint(S2, B2, 1.36f, 1.7f, 1); Bone("uarm2", S2, e2, 1.36f); float fb = Bone("farm2", e2, Vector2.Lerp(e2, B2, .9f), 1.5f); Set("hand2", B2, fb + 14 + Sin(age * 2.1f) * 4 - (p.lean > .9f ? 30 : 0));
                // the mantle: swings, lags, lies along the floor, fills like a sail
                float fan = p.fan * 20 + p.puff * 52, m = Mathf.Sqrt(mass) * (1 - sleep * .1f), floor = air || By < GY - 8 ? -50 : .06f, t0 = age * (tele > 0 ? 2.4f : 1.5f), dr = drag, ri = rise; var C = clasp; float open = p.open, puff = p.puff;
                Vector3 Hang(Vector3 v, float side)
                {
                    float d = Mathf.Sqrt(v.x * v.x + v.y * v.y), k = Mathf.Min(1.2f, d / 6), a = side * (fan * (.35f + k * .65f)) + (Sin(t0 - d * .75f) * 4.5f + Sin(t0 * 1.7f - d * 1.3f + 2) * 2) * k - side * ri * 26 * k + (side > 0 ? open * 7 * k : 0); var q = Rot(new Vector2(v.x * (1 + Mathf.Max(0, dr) * .12f), v.y * (1 - Mathf.Clamp01(dr) * .42f)), a) * (m * (1 + puff * .06f)); if (puff > .2f) q.y += puff * k * .5f; q += C;
                    if (q.y < floor + 1.2f) { float u = (q.y - floor) / .28f, soft = u > 12 ? q.y : floor + .28f * Mathf.Log(1 + Mathf.Exp(u)); q.x += side * (soft - q.y) * .32f; q.y = soft; } return new Vector3(q.x, q.y, 0);
                }
                (rag ? torn : mantle).Bend(v => Hang(v, 1)); float want = Mathf.Clamp01(Mathf.Max(Mathf.Max(p.fan * .95f, p.open), p.puff)); spread += (want - spread) * U.Damp(9, dt); wing.Show(spread > .04f && !bare, lit); if (spread > .04f) { float s = spread; wing.Bend(v => Hang(new Vector3(v.x * (.12f + .88f * s) * .92f, v.y * .92f - (1 - s) * Mathf.Abs(v.x) * .3f, 0), -1)); }
            }
            Say(dt); Whirl(); hatPic.enabled = hat != null; if (hat != null) { hatPic.transform.position = U.W(hat.x, hat.y); hatPic.transform.rotation = Quaternion.Euler(0, 0, -hat.rot * Mathf.Rad2Deg); hatPic.sortingOrder = bagged ? Art.Actor + 8 : hat.held ? Art.Actor + 3 : Art.Actor + 2; if (hat.landed && Rnd() < dt * 5) fx.Spark(hat.x + Rand(-20, 20), hat.y - Rand(6, 40), 1, Gilt, 20, -1.57f, 1, .14f, .6f); }
            float up_ = Max(0, GY - By); shade.enabled = mode != "dying" && !gone; shade.transform.position = U.W(cx, GY + 1); shade.transform.localScale = new Vector3(1.7f, 1, 1) * Mathf.Lerp(curl ? .85f : 1.05f, .55f, up_ / 400); shade.color = Color.white.A(Mathf.Lerp(.9f, .5f, up_ / 400));
            bool dizzy = mode == "fight" && (stunned || p.open > .8f); for (int i = 0; i < 3; i++) { stars[i].enabled = dizzy; if (!dizzy) continue; float a = age * 5 + i * TAU / 3; var hd = Head; stars[i].transform.position = U.W(hd.x + Cos(a) * 44, hd.y - 26 + Sin(a) * 10); stars[i].transform.rotation = Quaternion.Euler(0, 0, a * 40); stars[i].sortingOrder = Sin(a) > 0 ? Art.Actor + 9 : Art.Actor; }
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t += dt; float f = m.t / m.life; if (f >= 1) { Kit.Kill(m.r.gameObject); marks.RemoveAt(i); continue; } m.r.color = Color.white.A(1 - f * f); m.r.transform.localScale = new Vector3(m.s.x * (1 + f * .06f), m.s.y * (1 - f * .5f), 1); }
        }
    }
}
