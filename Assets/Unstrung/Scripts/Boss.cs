using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The fixed facts of a boss. Name, epithet, health and reward come from Data/bosses.txt when left blank.
    public class BossCfg
    {
        public string id, music = "boss"; public float hp, w = 80, h = 80, gravity = -1, stagger, staggerWindow = 2.5f, staggerTime = 1.6f, introTime = 2; public int contact = 1, glints = 120; public bool air, noPhysics; public float[] phases = { .66f, .33f }; public Color warn = new Color(1, .82f, .55f);
        /// Puppet parts are drawn at this scale; the rig is `boss/<id>` unless named here.
        public string rig; public float scale = 1;
        /// The first meeting is staged: no roar, music or title until the boss calls Reveal(). `meet` = seconds of that entrance; after it has been seen once, introTime again.
        public bool staged; public float meet;
    }

    /// Ties many small boxes into a few big ones, wasting as little air as it can. The same boxes stay together from frame to frame, so that nothing flickers.
    public class Bundle
    {
        readonly List<Box> all = new List<Box>(), few = new List<Box>(); int[] of = new int[0]; int groups; float waste;
        static Box Both(Box a, Box b) { float x = Mathf.Min(a.x, b.x), y = Mathf.Min(a.y, b.y); return new Box(x, y, Mathf.Max(a.x + a.w, b.x + b.w) - x, Mathf.Max(a.y + a.h, b.y + b.h) - y); }
        float Tie() { few.Clear(); var on = new bool[groups]; for (int i = 0; i < groups; i++) few.Add(default); for (int i = 0; i < all.Count; i++) { int k = of[i]; few[k] = on[k] ? Both(few[k], all[i]) : all[i]; on[k] = true; } float s = 0; foreach (var q in few) s += q.w * q.h; return s; }
        public List<Box> Few(IEnumerable<Box> src, int most)
        {
            all.Clear(); foreach (var q in src) all.Add(q); int n = all.Count; if (n <= most) { few.Clear(); few.AddRange(all); of = new int[0]; return few; } if (of.Length == n && Tie() < waste * 1.3f) return few;
            of = new int[n]; for (int i = 0; i < n; i++) of[i] = i; var g = new List<Box>(all);
            while (g.Count > most) { int a = 0, b = 1; float best = 1e18f; for (int i = 0; i < g.Count; i++) for (int j = i + 1; j < g.Count; j++) { var u = Both(g[i], g[j]); float w = u.w * u.h - Mathf.Max(g[i].w * g[i].h, g[j].w * g[j].h); if (w < best) { best = w; a = i; b = j; } } g[a] = Both(g[a], g[b]); g.RemoveAt(b); for (int i = 0; i < n; i++) if (of[i] == b) of[i] = a; else if (of[i] > b) of[i]--; }
            groups = g.Count; waste = Tie(); return few;
        }
    }

    /// One thing a boss can do. Weight 0 or a false condition takes it out of the hat.
    public class Attack { public string name; public Func<IEnumerator> fn; public Func<bool> cond; public float w = 1; public Attack(string name, Func<IEnumerator> fn, float w = 1, Func<bool> cond = null) { this.name = name; this.fn = fn; this.w = w; this.cond = cond; } }

    /// Boss scripts are coroutines at 60 Hz: `yield return .5f` waits half a second, `yield return null` one frame,
    /// `yield return LeapTo(...)` runs another script to its end. `result` holds what that script reported.
    public abstract partial class Boss : Mob
    {
        public readonly BossCfg cfg; public readonly J info; public readonly bool echo, defeated; public string id => cfg.id; public string name_, title; public string mode = "dormant"; public int phase = 1; public float tele, anim, flashT, introT, dieT, groundY, gravity; public bool air, noPhysics, hitWall, stunned, dashing, airborne, noStagger; public string result = "";
        public readonly List<Box> hits = new List<Box>(); public readonly List<Foe> minions = new List<Foe>(); public Box arena; public Box? trigger; public Action<Boss> onWin;
        readonly Stack<IEnumerator> co = new Stack<IEnumerator>(); float wait, staggerDmg, staggerT; readonly List<string> history = new List<string>(); string last; readonly List<object> combo = new List<object>(); readonly List<object> warnings = new List<object>();
        /// The puppet: `rig` faces left like every drawing; `body` holds it and is mirrored, squashed and shaken by the base.
        public readonly Transform body; public Rig rig; protected float sx = 1, sy = 1, vsx, vsy, turn = 1; protected bool faceTurns = true;
        public override bool IsBoss => true; public override float Weight => 99; public override int Damage => Heavy && (hits.Count > 0 || rush) ? 2 : cfg.contact; bool rush; Vector2 wasAt;
        /// The great blows of the hard ones cost two Coats ("heavy" in bosses.txt names them). They are always chalked in red, and nothing else is.
        protected bool Heavy { get; private set; } HashSet<string> heavies; public static readonly Color Dire = Palette.Css("#ff3b30"); public float floorY => groundY;

        static float W(BossCfg c) => c.w; static float TopOf(BossCfg c, int ty) => c.air ? ty * 32 + 16 - c.h / 2 : (ty + 1) * 32 - c.h;
        protected Boss(Game g, Marker m, BossCfg c) : base(g, m.tx * 32 + 16 - W(c) / 2, TopOf(c, m.ty), c.w, c.h, c.id)
        {
            cfg = c; info = DB.Bosses.TryGetValue(c.id, out var i) ? i : J.Empty; echo = m.j.B("echo"); name_ = info.S("name", c.id); title = name_; air = c.air; gravity = c.gravity >= 0 ? c.gravity : air ? 0 : 2200; noPhysics = c.noPhysics; hittable = harmful = false; speedMul = echo ? 1.22f : 1; hp = maxHp = Mathf.Round((c.hp > 0 ? c.hp : info.F("hp", 200)) * (echo ? 1.45f : 1)); facing = -1;
            defeated = !echo && save.Has("boss_" + c.id); if (c.id == "selene" && save.Holds("voidThread") && !save.endings.Has("B")) defeated = false; body = Kit.Node("body", tr); if (defeated) { dead = true; return; }
            arena = new Box(32, 32, room.PxW - 64, room.PxH - 64); if (m.j.Has("arena")) arena = Area(m.j["arena"]); if (m.j.Has("trigger")) trigger = Area(m.j["trigger"]); groundY = FindGround(); string r = c.rig ?? "boss/" + c.id; if (Rig.Exists(r)) rig = new Rig(body, r, Art.Actor + 1, c.scale); px = x; py = y;
        }
        static Box Area(J j) => new Box(j.F("x"), j.F("y"), j.F("w"), j.F("h"));
        float FindGround() { float Y = Min(cy, room.PxH - 64); while (Y > 0 && room.Blocked(cx - 2, Y, 4, 2)) Y -= 16; for (; Y < room.PxH; Y += 2) if (room.Blocked(cx - 2, Y, 4, 2)) return Mathf.Floor((Y + 1) / 32) * 32; return room.PxH - 32; }

        // ================================================================= to override
        protected virtual IEnumerable<Attack> Attacks() { yield break; }
        protected virtual void Idle(float dt) { } protected virtual void OnStart() { } protected virtual void IntroUpdate(float dt, float t) { } protected virtual void Think(float dt) { } protected virtual void OnPhase(int p) { } protected virtual void OnHurt(float dmg, string src) { } protected virtual void OnDeath() { } protected virtual void OnFinish() { } protected virtual void OnInterrupt() { } protected virtual void OnRecover() { }
        /// true: the blow glances off (`dir` is 0 for swings from above or below).
        protected virtual bool Shielded(int dir) => false; protected virtual Box BodyBox() => b;
        /// Move the puppet's parts each frame. `dt` is real frame time.
        protected virtual void Draw(float dt) { }

        // ================================================================= life and death
        public override void Step(float dt)
        {
            if (mode is "intro" or "fight" or "dying") g.cam.foe = new Vector2(cx, cy); anim += dt; flashT -= dt; if (tele > 0) tele -= dt; hits.Clear(); if (staggerT > 0 && (staggerT -= dt) <= 0) staggerDmg = 0;
            switch (mode)
            {
                case "dormant": { var tr = trigger ?? new Box(arena.x + 64, arena.y, arena.w - 128, arena.h); Idle(dt); if (tr.Hits(bead.m.b) && !g.Locked) StartFight(); return; }
                case "intro": { float q = met ? dt * 1.6f : dt; introT += q; IntroUpdate(q, introT); if (framing && introT > introEnd * .72f) { framing = false; if (g.cam.focus == framed) g.cam.focus = null; } else if (framing && g.cam.focus == framed) g.cam.focus = framed = new Vector2(cx, cy); if (introT > introEnd) { mode = "fight"; hittable = harmful = true; g.cutscene = null; g.scene.Framed = false; if (framing && g.cam.focus == framed) g.cam.focus = null; } } PhysicsStep(dt); return;
                case "dying": dieT += dt; if (Rnd() < .5f) { float X = cx + Rand(-.5f, .5f) * w, Y = cy + Rand(-.5f, .5f) * h; g.fx.Fluff(X, Y, 2, Palette.Cotton, 220, 0, TAU, .4f); g.fx.Bits(X, Y, 2, Palette.Red, 260); } if (dieT > 2.2f) Finish(); return;
            }
            minions.RemoveAll(m => m.dead); Aside(dt); Run(dt); PhysicsStep(dt); Think(dt); var at = new Vector2(cx, cy); rush = (at - wasAt).magnitude > 420 * dt; wasAt = at;
        }
        void PhysicsStep(float dt)
        {
            if (noPhysics || air) return; vy = Min(vy + gravity * dt, 1400); bool hx = room.MoveX(ref b, vx * dt); hitWall = hx; if (hx) vx = 0; bool was = grounded; float v = vy; int r = room.MoveY(ref b, vy * dt, true); grounded = r == 1; if (r != 0) vy = 0; if (grounded && !was && v > 300) Squash(1.12f, .86f);
        }
        void Run(float dt)
        {
            if (wait > 0) { wait -= dt; return; } if (co.Count == 0) { var a = Choose(); if (a == null) return; co.Push(a); }
            for (int guard = 0; guard < 60 && co.Count > 0; guard++)
            {
                var top = co.Peek(); bool more = top.MoveNext(); if (co.Count == 0 || co.Peek() != top) return; if (!more) { co.Pop(); if (co.Count == 0) return; continue; }
                switch (top.Current) { case IEnumerator sub: co.Push(sub); continue; case float f: wait += f / speedMul; return; case int n: wait += n / speedMul; return; case double d: wait += (float)d / speedMul; return; default: return; }
            }
        }
        IEnumerator Choose()
        {
            Hasten(); if (combo.Count == 0) { var w = Woven(); if (w != null) return w; } var all = new List<Attack>(Attacks()); while (combo.Count > 0) { var c = combo[0]; combo.RemoveAt(0); if (c is Func<IEnumerator> f) return f(); var a = all.Find(q => q.name == (string)c); if (a != null && (a.cond == null || a.cond())) { Note(a.name); return a.fn(); } }
            var list = all.FindAll(a => a.w > 0 && (a.cond == null || a.cond())); if (list.Count == 0) return null; var pool = list.FindAll(a => a.name != last && !(history.Count >= 2 && a.name == history[history.Count - 2] && list.Count > 2)); if (pool.Count == 0) pool = list.FindAll(a => a.name != last); if (pool.Count == 0) pool = list;
            float total = 0; foreach (var a in pool) total += a.w; float r = Rnd() * total; foreach (var a in pool) if ((r -= a.w) <= 0) { Note(a.name); return a.fn(); } Note(pool[0].name); return pool[0].fn();
        }
        void Note(string n) { if (heavies == null) { heavies = new HashSet<string>(); foreach (var q in (info.S("heavy") ?? "").Split(' ')) if (q != "") heavies.Add(q); } Heavy = heavies.Contains(n); last = n; history.Add(n); if (history.Count > 4) history.RemoveAt(0); } protected string LastAttack => last;
        /// Queue follow-ups for right after this attack: names from Attacks(), or scripts.
        protected void Chain(params object[] steps) { foreach (var s in steps) combo.Add(s); } protected void Chain(Func<IEnumerator> s) => combo.Add(s);
        /// Drop everything and run this instead.
        public void Interrupt(IEnumerator script)
        {
            co.Clear(); side.Clear(); Heavy = false; if (script != null) co.Push(script); wait = 0; combo.Clear(); ClearWarnings(); stunned = dashing = airborne = false; if (!cfg.air) { noPhysics = cfg.noPhysics; gravity = cfg.gravity >= 0 ? cfg.gravity : 2200; } vx = 0; if (surface != "floor") { surface = "floor"; feet = 0; } OnInterrupt();
        }
        bool met, framing; Vector2? framed; float introEnd = 2;
        /// Every boss is weighed for the polish a wanderer usually has by then ("polish" in bosses.txt). Come with less and it gives way a little sooner, so
        /// that nobody has to file at it for five minutes; come with more and all of it is yours. Once per fight.
        void Temper() { int need = info.I("polish"); if (echo || tempered || g.save.polish >= need) return; tempered = true; hp = maxHp = Mathf.Round(maxHp * Mathf.Max(.6f, Mathf.Sqrt((5 + 4f * g.save.polish) / (5 + 4f * need)))); }
        bool tempered;
        public void StartFight()
        {
            Temper(); mode = "intro"; introT = 0; met = echo || save.Has("met_" + id); if (!echo) save.Set("met_" + id); g.SetArena(true); g.scene.Framed = true; if (!met) { framing = true; g.cam.focus = framed = new Vector2(cx, cy); g.cam.focusZoom = .86f; if (Scenes.Words.TryGetValue(id, out var say)) g.hud.Line(say.Item1, say.Item2, 2.4f + say.Item2.Length * .035f); } g.cutscene = "bossIntro"; g.hud.Boss(this); revealed = false; if (cfg.staged && !met) { if (cfg.meet > 0) introEnd = cfg.meet; g.snd.Music(null); } else { introEnd = cfg.introTime; Reveal(); } FacePlayer(); OnStart();
        }
        /// What there is of it to hit, and to be hurt by. Build it from Limb() and Lump() so that it moves with the drawing.
        protected virtual IEnumerable<Box> Shape() { yield return BodyBox(); }
        /// false: touching it does no harm just now (reeling, opened up, asleep).
        protected virtual bool Solid => true;
        public override IEnumerable<Box> HurtBoxes() => Shape();
        public override IEnumerable<Box> HitBoxes() { if (Solid) foreach (var q in touch.Few(Shape(), Most)) { float m = Min(12, Min(q.w, q.h) * .2f); yield return new Box(q.x + m, q.y + m, q.w - 2 * m, q.h - 2 * m); } foreach (var q in hits) yield return q; }
        /// The figure may be described by as many little boxes as it likes; what a needle meets is a few big ones.
        protected virtual int Most => 4; readonly Bundle target = new Bundle(), touch = new Bundle(); public override IEnumerable<Box> Target() => target.Few(HurtBoxes(), Most);
        /// Boxes of half-size r (px) strung along a drawn part, from a to b. Both are in the part's own units measured from its pivot, as drawn (facing left, y up; 1 unit = 32 px at scale 1).
        protected IEnumerable<Box> Limb(string part, float ax, float ay, float bx, float by, float r)
        {
            var t = rig?[part]; if (!t) yield break; var A = Sim(t.TransformPoint(new Vector3(ax, ay))); var B = Sim(t.TransformPoint(new Vector3(bx, by))); int n = Mathf.Max(1, Mathf.CeilToInt((B - A).magnitude / (r * 1.4f)));
            for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(A, B, i / (float)n); yield return new Box(p.x - r, p.y - r, 2 * r, 2 * r); }
        }
        /// One box of w x h px on a drawn part, centred on a point given in the part's own units.
        protected Box Lump(string part, float X, float Y, float W, float H) { var t = rig?[part]; if (!t) return new Box(-9999, -9999, 1, 1); var p = Sim(t.TransformPoint(new Vector3(X, Y))); return new Box(p.x - W / 2, p.y - H / 2, W, H); }
        protected static Vector2 Sim(Vector3 world) => new Vector2(world.x * 32, -world.y * 32);
        public override bool OnBonk(float dmg, int dir)
        {
            if (!hittable) return false; if (Shielded(dir)) { g.snd.Play("clink"); g.fx.Spark(bead.cx + bead.m.facing * 30, bead.cy, 6, Palette.Steel); return false; } Hurt(dmg, dir, "bonk"); return true;
        }
        /// What it takes to knock it off its feet: a long unbroken run of blows, however sharp the needle is. Each time it is harder, and for a while after one it cannot be done at all.
        float Poise => Max(cfg.stagger * 1.3f, (5 + 4f * g.save.polish) * 8.5f) * (1 + .45f * reels); int reels; float poised;
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || mode != "fight") return; if (g.stats["desperate"] && save.hp == 1 && src != "bonk") dmg *= 1.75f; hp -= dmg; flashT = .09f; Sfx("bossHit"); vsx += 2.2f; vsy -= 2.6f; g.fx.Fluff(Clamp(bead.cx, x, x + w), Clamp(bead.cy, y, y + h), 3, Palette.Cotton, 220); OnHurt(dmg, src);
            if (cfg.stagger > 0 && !stunned && hp > 0 && !noStagger) { if (age < poised) staggerDmg = 0; else { staggerDmg += dmg; staggerT = cfg.staggerWindow; if (staggerDmg >= Poise) { staggerDmg = 0; reels++; poised = age + 15; Interrupt(Staggered()); } } }
            while (phase - 1 < cfg.phases.Length && hp / maxHp <= cfg.phases[phase - 1]) { phase++; OnPhase(phase); } if (hp <= 0) BeginDeath();
        }
        public void BeginDeath()
        {
            if (mode == "dying") return; mode = "dying"; dieT = 0; hittable = harmful = false; co.Clear(); side.Clear(); combo.Clear(); ClearWarnings(); stunned = false; foreach (var m in minions) if (!m.dead) m.Die(); foreach (var e in g.ents) if (e is Shot s && !s.friendly) s.dead = true;
            g.HitStop(.4f); g.SlowMo(.4f, 1.1f); g.hud.Flash(Palette.Bone.A(.7f), .6f); g.cam.AddTrauma(.9f); g.cam.Punch(1); g.fx.Unravel(cx, cy, cfg.warn); g.snd.Play("bossDie"); g.snd.Music(null); g.hud.Boss(null); OnDeath();
        }
        void Finish()
        {
            var gift = echo ? null : Relic.PowerIn(info["reward"]); if (gift != null && save.Can(gift.S("id"))) gift = null; dead = true; Unstage(); if (gift == null) g.SetArena(false); rig?.Scatter(g, cx, cy, 0); g.fx.Fluff(cx, cy, 34, Palette.Cotton, 460, 0, TAU, .7f, 1.4f); g.fx.Bits(cx, cy, 30, Palette.Red, 480, 0, TAU, .35f, 1.3f); g.fx.Ring(cx, cy, 20, 260, 1, Palette.Bone);
            if (echo) { save.echoes[id] = 1; OnFinish(); g.EchoWon(); return; } save.Set("boss_" + id); if (key != null) save.Set(key); g.snd.Music("victory"); Glint.Burst(g, cx, cy, Mathf.RoundToInt(cfg.glints * g.stats.glintMul)); string area = room.look; g.After(6.5f, () => { if (g.room.look == area && g.snd.Track == "victory") g.snd.Music(room.music); });
            float at = 1.2f; var rw = info["reward"]; if (gift != null) { save.Set("left_" + id); var ft = g.Footing(); g.Add(new Relic(g, id, rw, new Vector2(cx, cy), ft, true)); } else if (rw != null) foreach (var one in rw.List ?? new List<J> { rw }) { var r = one; g.After(at, () => Items.Grant(g, r), true); at += 5.2f; } OnFinish(); save.Write();
        }
        public string key;

        // ================================================================= words for scripts
        public void FacePlayer() => facing = bead.cx < cx ? -1 : 1; protected float DistX() => Abs(bead.cx - cx); protected int DirTo() => bead.cx < cx ? -1 : 1; protected void Sfx(string n, float vol = 1, float pitch = 1) => g.snd.Play(Voice(n), vol, pitch);
        /// Each has its own roar, and sounds like what it is made of.
        string Voice(string n) { string v = n == "bossRoar" ? "roar_" + id : n == "bossHit" ? "hit_" + Stuff : n; return v != n && g.snd.Has(v) ? v : n; }
        string Stuff => id switch { "brassbeetle" or "gearwright" or "choir" or "carillon" or "sentinel" => "metal", "glassmoths" or "vitrius" or "prismwarden" or "reflection" or "selene" => "glass", "gnash" or "brinematron" or "stingercourt" or "hoarder" => "shell", "ossuaryknight" or "mossmother" or "gullet" or "rimehorn" => "bone", "inkwraith" => "ink", "petalmaw" or "sporecap" => "plant", "wickwidow" => "wood", _ => "cloth" };
        protected Fx fx => g.fx; protected Look look => g.look;
        /// m: the original's shake strength in pixels, 2 (a nudge) to 12 (an earthquake).
        protected void Shake(float m = 5, float t = .3f) => g.cam.AddTrauma(Mathf.Clamp(m * .05f + t * .15f, .08f, .8f)); public void Squash(float x, float y) { vsx += (x - 1) * 22; vsy += (y - 1) * 22; }
        public override Shot Fire(float X, float Y, float VX, float VY, Opt o = null) { o = o ?? new Opt(); if (o.r < 0) o.r = 9; if (o.life < 0) o.life = 5; float k = o.noScale ? 1 : Mathf.Sqrt(speedMul); return (Shot)g.Add(new Shot(g, X, Y, VX * k, VY * k, o)); }
        protected Shot FireAt(float X, float Y, float speed, Opt o = null) { float a = Atan2(bead.cy - Y, bead.cx - X) + (o?.offset ?? 0); return Fire(X, Y, Cos(a) * speed, Sin(a) * speed, o); }
        protected void FireRing(float X, float Y, int n, float speed, Opt o = null) { for (int i = 0; i < n; i++) { float a = (o?.a0 ?? 0) + i * TAU / n; Fire(X, Y, Cos(a) * speed, Sin(a) * speed, o?.Copy()); } }
        /// A patch of danger, top-left corner and size, for `life` seconds.
        protected Shot Zone(float X, float Y, float W, float H, float life = .2f, Opt o = null) { o = o ?? new Opt { art = "none" }; if (o.art == "orb") o.art = "none"; if (Heavy) o.dmg = 2; o.life = life; o.r = 0; o.boxW = W; o.boxH = H; return (Shot)g.Add(new Shot(g, X + W / 2, Y + H / 2, 0, 0, o)); }
        /// A ripple of cloth running along the floor.
        protected Shot Shockwave(float X, int dir, float speed = 420, float H = 34, Opt o = null) { o = o ?? new Opt(); if (o.life < 0) o.life = 3; o.r = H / 2; o.art = "wave"; if (o.color == null && o.tint == null) o.color = "#f0e8d6"; return (Shot)g.Add(new Shot(g, X, groundY - H / 2, dir * speed, 0, o)); }
        protected Foe Summon(string foe, int tx, int ty, J extra = null, float hpMul = 1) { var e = Foe.At(g, foe, tx, ty, extra, hpMul); if (e == null) return null; e.bounty = 0; minions.Add(e); g.Add(e); g.fx.Ring(e.cx, e.cy, 4, 40, .4f, Palette.Bone); return e; }
        protected Vector2 ArcVel(float x0, float y0, float x1, float y1, float time, float grav) => new Vector2((x1 - x0) / time, (y1 - y0 - .5f * grav * time * time) / time);
        /// A tug toward x (or a shove, if x is behind Bead).
        protected void Yank(float towardX, float strength = 520, float lift = -260) { if (g.stats["noKnock"]) return; bead.Knock((towardX < bead.cx ? -1 : 1) * strength, .22f); bead.m.vy = Min(bead.m.vy, lift); }

        Color Tint(Color? c) { if (!Heavy) return c ?? cfg.warn; if (!save.Has("hint_heavy") && !echo) { save.Set("hint_heavy"); g.hud.Hint("A red seam means a great blow. It costs two Coats."); } return Color.Lerp(c ?? Dire, Dire, .8f); }
        // ---- telegraphs: where the hit will land, and when. Life is in the same seconds as a yield.
        protected Fx.Warning Warn(float X, float Y, float W, float H, float life = .6f, Color? c = null) { var q = g.fx.Warn(new Box(X, Y, W, H), life / speedMul / Game.Pace, Tint(c)); warnings.Add(q); Chalk(); return q; }
        protected Fx.Warning WarnFloor(float X, float W, float life = .6f, float H = 14, Color? c = null) => Warn(X, groundY - H, W, H, life, c);
        protected Fx.LineWarning WarnLine(float x1, float y1, float x2, float y2, float W = 10, float life = .6f, Color? c = null) { var q = g.fx.WarnLine(x1, y1, x2, y2, W, life / speedMul / Game.Pace, Tint(c)); warnings.Add(q); Chalk(); return q; }
        protected Fx.CircleWarning WarnCircle(float X, float Y, float R, float life = .6f, Color? c = null) { var q = g.fx.WarnCircle(X, Y, R, life / speedMul / Game.Pace, Tint(c)); warnings.Add(q); Chalk(); return q; }
        float chalked = -9; void Chalk() { if (anim - chalked < .12f || !g.snd.Has("chalk")) return; chalked = anim; g.snd.Play("chalk", .8f); }
        protected void ClearWarnings() { foreach (var q in warnings) { if (q is Fx.Warning a) a.dead = true; else if (q is Fx.LineWarning l) l.dead = true; else if (q is Fx.CircleWarning c) c.dead = true; } warnings.Clear(); }

        // ---- getting about. Positions are top-left corners unless they say centre.
        protected IEnumerator MoveTo(float X, float Y, float speed) { while (true) { float dx = X - x, dy = Y - y, d = Hypot(dx, dy), s = speed * speedMul / 60; if (d <= s) { x = X; y = Y; vx = vy = 0; yield break; } x += dx / d * s; y += dy / d * s; yield return null; } }
        /// A leap that lands with its centre at tx after `time`, rising `height` above where it began.
        protected IEnumerator LeapTo(float tx, float height = 200, float time = .8f)
        {
            tx = Clamp(tx, arena.x + w / 2, arena.x + arena.w - w / 2); bool pn = noPhysics; float pg = gravity; gravity = 0; noPhysics = true; float x0 = cx, y0 = y, T = time / speedMul, v0 = -4 * height / T, t = 0; Squash(.86f, 1.16f); while (true) { t += 1 / 60f; float k = Min(1, t / T); x = x0 + (tx - x0) * k - w / 2; y = Min(y0 + v0 * t - v0 / T * t * t, groundY - h); if (k >= 1) break; yield return null; }
            y = groundY - h; noPhysics = pn; gravity = pg != 0 ? pg : cfg.gravity >= 0 ? cfg.gravity : 2200; vx = vy = 0; Squash(1.18f, .8f); g.fx.Dust(cx, groundY, 10, g.look.dust, 160);
        }
        /// result: "wall" or "dist"
        protected IEnumerator DashTo(int dir, float speed, float maxDist = 2000) { float moved = 0; while (true) { float ox = x; x += dir * speed * speedMul / 60; if (x < arena.x || x + w > arena.x + arena.w) { x = Clamp(x, arena.x, arena.x + arena.w - w); result = "wall"; yield break; } moved += Abs(x - ox); if (moved >= maxDist) { result = "dist"; yield break; } yield return null; } }
        protected IEnumerator Lunge(int dir, float dist, float time = .3f) { float x0 = x, T = time / speedMul, lo = arena.x, hi = arena.x + arena.w - w; for (float t = 0; ; t += 1 / 60f) { float k = Min(1, t / T), nxt = x0 + dir * dist * (1 - (1 - k) * (1 - k)); x = Clamp(nxt, lo, hi); if (nxt != x) { result = "wall"; yield break; } if (k >= 1) { result = "dist"; yield break; } yield return null; } }
        /// ease: "inout", "out" (fast start) or "in" (fast end, a dive)
        protected IEnumerator GlideTo(float X, float Y, float time = .6f, string ease = "inout") { float x0 = x, y0 = y, T = time / speedMul; bool prev = noPhysics; noPhysics = true; for (float t = 0; ; t += 1 / 60f) { float k = Min(1, t / T), e = ease == "out" ? 1 - (1 - k) * (1 - k) : ease == "in" ? k * k : k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); x = x0 + (X - x0) * e; y = y0 + (Y - y0) * e; if (k >= 1) break; yield return null; } noPhysics = prev; }
        /// Hit hard enough in a short time, a boss reels and is open for a moment.
        protected virtual IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit"); Shake(6); g.fx.Spark(cx, y + h * .3f, 14, Palette.Candle, 360); Squash(1.25f, .75f); if (cfg.air) { float y0 = y, y1 = groundY - h; for (float t = 0; t < .4f; t += 1 / 60f) { y = y0 + (y1 - y0) * (t / .4f) * (t / .4f); yield return null; } } yield return Max(.85f, cfg.staggerTime * .7f); stunned = false; OnRecover(); yield return .25f;
        }

        // ================================================================= the puppet
        public override void Render(float a, float dt)
        {
            var p = Shown(a); tr.localPosition = U.W(p.x + w / 2, p.y + h); if (dt <= 0) dt = 1e-5f; dt = Mathf.Min(dt, .04f); vsx += ((1 - sx) * 300 - vsx * 17) * dt; vsy += ((1 - sy) * 300 - vsy * 17) * dt; sx += vsx * dt; sy += vsy * dt; turn = Mathf.MoveTowards(turn, -facing, dt * 10); float flat = !faceTurns ? 1 : Mathf.Abs(turn) < .2f ? .2f * (turn < 0 ? -1 : 1) : turn; body.localScale = new Vector3(Mathf.Clamp(sx, .6f, 1.5f) * flat, Mathf.Clamp(sy, .6f, 1.5f), 1); body.localPosition = mode == "dying" ? new Vector3(U.Rand(-.1f, .1f), U.Rand(-.1f, .1f), 0) : Vector3.zero; Stand(dt);
            if (rig != null) { rig.walk += Mathf.Abs(p.x - drawnX) * .05f; rig.going = Mathf.Lerp(rig.going, Mathf.Abs(p.x - drawnX) > .3f ? 1 : 0, U.Damp(10, dt)); drawnX = p.x; rig.tele = tele; rig.shut = stunned || mode == "dying"; rig.look = Vector2.Lerp(rig.look, new Vector2(Mathf.Clamp((bead.cx - cx) / 160, -1, 1) * (flat > 0 ? 1 : -1), Mathf.Clamp((cy - bead.cy) / 160, -1, 1)), U.Damp(6, dt)); rig.Pose(dt); rig.Paint(flashT > 0 ? Art.Flash : null); } Draw(dt);
        }
        float drawnX;
    }

    /// Finds the class for a boss id: the one whose [BossId] says so.
    [AttributeUsage(AttributeTargets.Class)] public class BossId : Attribute { public readonly string id; public BossId(string id) { this.id = id; } }
    public static class Bosses
    {
        static Dictionary<string, Type> all; public static Dictionary<string, Type> All { get { if (all == null) { all = new Dictionary<string, Type>(); foreach (var t in typeof(Bosses).Assembly.GetTypes()) { var a = (BossId)Attribute.GetCustomAttribute(t, typeof(BossId)); if (a != null) all[a.id] = t; } } return all; } }
        public static Boss Make(Game g, string id, Marker m) { if (!All.TryGetValue(id, out var t)) { Debug.LogWarning("no such boss yet: " + id); return null; } return (Boss)Activator.CreateInstance(t, g, m); }
    }
}
