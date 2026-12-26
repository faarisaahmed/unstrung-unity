using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// How a projectile or a passing patch of danger behaves.
    public class Opt
    {
        public bool friendly, pierce, ignoreWalls, parry, stick, noScale, quiet; public float dmg = 1, life = -1, r = -1, gravity, homing, accel, parryDmg = -1, stickLife = -1, offset, a0; public int bounce, multi = 1;
        /// orb shard needle glob flame feather wave beam howl unravel none, or any sprite name
        public string art = "orb"; public string color; public Color? tint;
        /// An area instead of a ball: w, h, and an offset from the centre. boxY is the top edge (NaN: centred).
        public float boxW, boxH, boxX, boxY = float.NaN; public bool Area => boxW > 0; public Func<Vector2> follow;
        /// "" no; "yes" a downward Bonk bounces off it; "break" and it shatters too
        public string pogo = ""; public float arm, sway, swayRate = 5, swayAt; public Func<float, Vector2> path; public Action<Shot> onDie, onStick, onHit; public Action<Mob> onSting;
        public Opt Copy() => (Opt)MemberwiseClone();
    }

    public class Shot : Ent
    {
        public readonly Opt o; public readonly float r; public float life, damage, rot; public bool friendly, harmful, stuck, hittable; int bounces; readonly Dictionary<Mob, Vector2> hits = new Dictionary<Mob, Vector2>(); readonly Color tint; Transform pic; SpriteRenderer sr, glow, core; LineRenderer trail; readonly List<Vector3> path = new List<Vector3>(); float max;
        public Shot(Game g, float x, float y, float vx, float vy, Opt o) : base(g, x - R(o), y - R(o), R(o) * 2, R(o) * 2, "shot")
        {
            this.o = o; r = R(o); this.vx = vx; this.vy = vy; life = max = o.life < 0 ? 3 : o.life; friendly = o.friendly; harmful = !friendly; damage = o.dmg; rot = Mathf.Atan2(vy, vx); hittable = !friendly && (o.parry || o.pogo != ""); tint = o.tint ?? (string.IsNullOrEmpty(o.color) ? Palette.Danger : Css(o.color)); Draw();
        }
        static float R(Opt o) => o.r < 0 ? 8 : o.r; protected override float Rate => friendly ? 1 : Game.Pace;
        public Box Rect()
        {
            if (o.Area) { var f = o.follow?.Invoke() ?? new Vector2(cx, cy); return new Box(f.x - o.boxW / 2 + o.boxX, f.y + (float.IsNaN(o.boxY) ? -o.boxH / 2 : o.boxY), o.boxW, o.boxH); }
            return new Box(x + r * .2f, y + r * .2f, w - r * .4f, h - r * .4f);
        }
        public override bool Hittable => hittable; public override bool Harmful => harmful && age >= o.arm; public Sprite Picture => sr ? sr.sprite : null; public Color Tint => sr ? sr.color : tint; public override int Damage => Mathf.Max(1, Mathf.RoundToInt(damage)); public override IEnumerable<Box> HurtBoxes() { yield return Rect(); } public override IEnumerable<Box> HitBoxes() { yield return Rect(); }

        public override void Step(float dt)
        {
            life -= dt; if (life <= 0) { Die(false); return; }
            if (o.path != null) { var q = o.path(age); vx = (q.x - cx) / Mathf.Max(dt, 1e-4f); vy = (q.y - cy) / Mathf.Max(dt, 1e-4f); x = q.x - r; y = q.y - r; rot = Atan2(vy, vx); }
            else if (o.follow == null)
            {
                if (!stuck) vy += o.gravity * dt;
                if (o.homing > 0 && !friendly) { float a = Atan2(bead.cy - cy, bead.cx - cx), sp = Hypot(vx, vy), cur = Atan2(vy, vx), d = Mathf.DeltaAngle(cur * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad, na = cur + Clamp(d, -o.homing * dt, o.homing * dt); vx = Cos(na) * sp; vy = Sin(na) * sp; }
                if (o.accel != 0) { vx *= 1 + o.accel * dt; vy *= 1 + o.accel * dt; }
                if (o.sway > 0) { float sp = Hypot(vx, vy), c_ = Cos(age * o.swayRate + o.swayAt) * o.sway * o.swayRate * dt; if (sp > 1) { x -= vy / sp * c_; y += vx / sp * c_; } }
                if (o.ignoreWalls) { x += vx * dt; y += vy * dt; }
                else if (r > 0)
                {
                    bool hx = room.MoveX(ref b, vx * dt); int hy = room.MoveY(ref b, vy * dt, true);
                    if ((hx || hy != 0) && o.stick && !stuck) { stuck = true; vx = vy = 0; life = max = o.stickLife < 0 ? life : o.stickLife; o.onStick?.Invoke(this); }
                    else if (stuck) { }
                    else if (hx || hy != 0) { if (o.bounce > 0 && ++bounces <= o.bounce) { if (hx) vx *= -.8f; if (hy != 0) vy *= -.7f; } else { Die(true); return; } }
                }
                else { x += vx * dt; y += vy * dt; }
                if (vx != 0 || vy != 0) rot = Atan2(vy, vx);
            }
            if (friendly) Sting();
        }
        void Sting()
        {
            var box = Rect(); foreach (var e in g.ents)
            {
                if (!(e is Mob m) || m.dead || !m.hittable) continue; bool touch = false; foreach (var hb in m.Target()) if (hb.Hits(box)) { touch = true; break; } if (!touch) continue; hits.TryGetValue(m, out var n); if (n.x >= o.multi || n.x > 0 && age - n.y < .12f) continue;
                hits[m] = new Vector2(n.x + 1, age); int d = Sign(vx); m.Hurt(damage, d != 0 ? d : m.cx < cx ? -1 : 1, "spell"); o.onSting?.Invoke(m); g.fx.Spark(m.cx, m.cy, 5, Palette.Candle, 260); if (!o.pierce && !o.Area) { Die(true); return; }
            }
        }
        public override bool OnBonk(float dmg, int dir)
        {
            if (friendly) return false; if (o.pogo != "" && bead.dir.y > 0) { if (o.pogo == "break") Die(true); g.snd.Play("clink"); g.fx.Spark(cx, cy, 6, Palette.Steel); return true; }
            if (!o.parry) return false; hittable = harmful = false; friendly = true; vx *= -1.2f; vy = -vy; if (o.parryDmg >= 0) damage = o.parryDmg; g.snd.Play("parry"); g.fx.Spark(cx, cy, 12, Palette.Candle); g.fx.Ring(cx, cy, 4, 40, .25f, Palette.Bone); g.HitStop(.07f); g.cam.AddTrauma(.2f); return true;
        }
        public override void OnHitPlayer() { o.onHit?.Invoke(this); if (!o.pierce && !o.Area && !stuck) Die(true); }
        public void Die(bool impact) { if (dead) return; dead = true; if (impact && !o.quiet) { g.fx.Bits(cx, cy, 4, tint, 200); g.fx.Spark(cx, cy, 4, tint, 200); } o.onDie?.Invoke(this); }

        // ================================================================= the drawing
        void Draw()
        {
            pic = Kit.Node("pic", tr); int ord = Art.Actor + 8; string a = o.art; if (a == "none") return; float d = Mathf.Max(r, 5) / U.T;
            void Halo(float s, float al) { glow = Art.Put(pic, "fx/soft", ord - 2, default, s, 0, false); glow.color = tint.A(al); }
            if (a == "wave") { sr = Art.Put(pic, "shot/wave", ord, new Vector2(0, -d), r * 2 / U.T / 1.1f); sr.color = Color.Lerp(tint, Color.white, .35f).A(1); return; }
            if (a == "beam") { glow = Art.Put(pic, "fx/white", ord, default, 1, 0, false); sr = Art.Put(pic, "fx/white", ord + 1, default, 1, 0, false); core = Art.Put(pic, "fx/white", ord + 2, default, 1, 0, false); glow.color = tint.A(.35f); sr.color = tint.A(.95f); core.color = Color.Lerp(tint, Color.white, .85f); return; }
            if (a is "howl" or "unravel") { sr = null; for (int i = 0; i < (a == "howl" ? 7 : 14); i++) { var l = Art.Thread(tr, a == "howl" ? .07f : .06f, Art.FxO); l.positionCount = 12; strands.Add(l); } return; }
            if (a == "shard") { Halo(d * 2.6f, .35f); sr = Art.Put(pic, friendly ? "fx/shard" : "shot/shard", ord, default, d * (friendly ? 1.7f : 2.2f), 0, false); if (!friendly) sr.color = Color.Lerp(tint, Color.white, .25f); if (friendly) { trail = Art.Thread(tr, .1f, ord - 1); path.Add(default); } return; }
            string art = Art.Has(a) ? a : "shot/" + (a is "needle" or "glob" or "flame" or "feather" ? a : "orb"); if (!Art.Has(art)) art = "fx/mote";
            Halo(d * (a == "flame" ? 3 : 2), a == "flame" ? .4f : .22f); sr = Art.Put(pic, art, ord, default, 1, 0, a != "flame"); float natural = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y); sr.transform.localScale = Vector3.one * (d * (a is "needle" or "feather" ? 4.4f : 2.7f) / natural); if (o.color != null || o.tint != null) sr.color = Color.Lerp(tint, Color.white, .15f).A(1);
        }
        readonly List<LineRenderer> strands = new List<LineRenderer>();
        public override void Render(float a, float dt)
        {
            var p = Shown(a); tr.localPosition = U.W(p.x + b.w / 2, p.y + b.h / 2); if (dt <= 0 && age > 0) return; float k = age / Mathf.Max(.01f, max);
            if (strands.Count > 0) { Strands(k); return; }
            if (o.art == "beam") { var q = Rect(); float grow = Mathf.Min(1, age * 9), fl = .8f + .2f * Mathf.Sin(age * 60), W = q.w / U.T, H = q.h / U.T; bool wide = W > H; pic.position = U.W(q.cx, q.cy); void S(SpriteRenderer s, float f) => s.transform.localScale = wide ? new Vector3(W, H * f * grow * fl, 1) : new Vector3(W * f * grow * fl, H, 1); S(glow, 1.35f); S(sr, .95f); S(core, .5f); return; }
            if (!sr) return; if (o.Area && o.art != "none") { var q = Rect(); pic.position = U.W(q.cx, q.cy); }
            if (o.art == "wave") { sr.flipX = vx < 0; pic.localScale = new Vector3(1, 1 + Mathf.Sin(age * 22) * .08f, 1); return; }
            if (o.art == "glob" || o.art == "orb") { pic.localScale = new Vector3(1 + Mathf.Sin(age * 18) * .07f, 1 - Mathf.Sin(age * 18) * .07f, 1); pic.localRotation = Quaternion.Euler(0, 0, o.art == "orb" ? age * 260 : -rot * Mathf.Rad2Deg); } else pic.localRotation = Quaternion.Euler(0, 0, -rot * Mathf.Rad2Deg);
            if (stuck && life < .5f) pic.localPosition = Vector3.right * Mathf.Sin(age * 60) * .03f; if (o.art == "flame" && U.Chance(20)) g.fx.Spark(cx, cy, 1, tint, 60, -1.57f, 1, .1f, .4f);
            if (trail) { path.Insert(0, tr.position); if (path.Count > 10) path.RemoveAt(10); if (age < .02f) for (int i = 0; i < path.Count; i++) path[i] = tr.position; trail.positionCount = path.Count; trail.SetPositions(path.ToArray()); }
        }
        /// Bead's own thread, let loose: a column of it for the Howl, a bursting ring for the Unravel.
        void Strands(float k)
        {
            var q = Rect(); var c = o.follow?.Invoke() ?? new Vector2(cx, cy); bool howl = o.art == "howl"; float ease = 1 - (1 - k) * (1 - k), fade = Mathf.Clamp01((1 - k) * 2.2f); for (int i = 0; i < strands.Count; i++)
            {
                var l = strands[i]; l.startColor = l.endColor = Color.white.A(fade); float u = i / (float)strands.Count; for (int n = 0; n < 12; n++)
                {
                    float s = n / 11f; if (howl) { float X = q.cx + (u + .07f - .5f) * q.w * (.55f + s * .5f) + Mathf.Sin(s * 7 - age * 34 + i * 2) * 9 * s; l.SetPosition(n, U.W(X, c.y - s * q.h * Mathf.Min(1, ease * 1.7f))); }
                    else { float an = u * TAU + ease * 3.2f + s * 1.1f, L = s * ease; l.SetPosition(n, U.W(c.x + Mathf.Cos(an) * L * q.w * .55f, q.cy + Mathf.Sin(an) * L * q.h * .55f)); }
                }
            }
        }
    }
}
