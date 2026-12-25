using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Anything living in a room. Sim in pixels, y down; `tr` is its puppet, placed at the box's bottom centre.
    /// Names follow the original game's Entity, so its creature scripts carry over almost line for line.
    public abstract class Ent
    {
        public Game g; public Box b; public bool dead, grounded; public float vx, vy; public Transform tr; public float age, light; public int swungBy = -1; protected float px, py;
        public float x { get => b.x; set => b.x = value; } public float y { get => b.y; set => b.y = value; } public float w { get => b.w; set => b.w = value; } public float h { get => b.h; set => b.h = value; } public float cx => b.cx; public float cy => b.cy;
        protected Room room => g.room; protected Bead bead => g.bead; protected Save save => g.save; UnityEngine.Rendering.Universal.Light2D lamp;
        protected Ent(Game g, float x, float y, float w, float h, string name) { this.g = g; b = new Box(x, y, w, h); px = x; py = y; tr = Kit.Node(name, g.actors); }
        /// marker placement: centred on the tile, standing on its floor
        protected static float MX(Marker m, float w) => m.tx * U.T + 16 - w / 2; protected static float MY(Marker m, float h) => m.ty * U.T + 32 - h;

        /// Creatures and bosses think at 60 Hz, as they were written; everything else runs at the full 120.
        protected virtual bool Half => false; protected virtual float Rate => 1; float due;
        public void Tick(float dt) { if (Half) { if ((due += dt * Rate) < 1 / 60f - 1e-6f) return; due -= 1 / 60f; dt = 1 / 60f; } else dt *= Rate; px = b.x; py = b.y; age += dt; Step(dt); }
        /// Forget where it was, so a teleport is not drawn as a streak.
        public void Jumped() { px = b.x; py = b.y; }
        protected Vector2 Shown(float a) { if (Half) a = Mathf.Clamp01((due + a * U.DT * Rate) * 60); return new Vector2(Mathf.Lerp(px, b.x, a), Mathf.Lerp(py, b.y, a)); }
        public virtual void Step(float dt) { }
        public virtual void Render(float a, float dt) { var p = Shown(a); tr.localPosition = U.W(p.x + b.w / 2, p.y + b.h); }
        /// A pool of lamplight that also pushes back the dark. Radius in pixels.
        protected void Lit(float r, Color? c = null, float intensity = 1.1f, Vector2 at = default) { light = r; lamp = Art.Lamp(tr, c ?? g.look.lamp, intensity, r / U.T * 1.25f, at); }

        // ---- being hit
        public virtual bool Hittable => false; public virtual bool Harmful => false; public virtual int Damage => 1;
        public virtual IEnumerable<Box> HurtBoxes() { yield return b; }
        /// What a blow is really measured against.
        public virtual IEnumerable<Box> Target() => HurtBoxes();
        public virtual IEnumerable<Box> HitBoxes() { yield return b; }
        /// Bead's thread lands on this. dir is 0 for an upward or downward swing. Return false when the blow glances off.
        public virtual bool OnBonk(float dmg, int dir) => false;
        public virtual void OnHitPlayer() { } public virtual void OnTouch() { } public virtual void OnPound(float x, float y) { }

        // ---- being used
        public virtual string Prompt => null; public virtual void Use() { }
        protected bool Near() => !bead.dead && bead.m.grounded && Mathf.Abs(bead.cx - cx) < b.w / 2 + 26 && Mathf.Abs(bead.cy - cy) < b.h / 2 + 30;
        public virtual void Gone() { }
        public void Remove() { Gone(); if (tr) Kit.Kill(tr.gameObject); }

        // ---- moving about
        protected struct Hit3 { public bool hitX, floor, ceil; }
        protected Hit3 Physics(float dt, float gravity = 2000, float maxFall = 900)
        {
            if (gravity != 0) vy = Mathf.Min(vy + gravity * dt, maxFall); bool was = grounded, hx = room.MoveX(ref b, vx * dt, grounded ? 8 : 0); if (hx) vx = 0; int r = room.MoveY(ref b, vy * dt); grounded = r == 1;
            if (r != 0) vy = r == -1 ? Mathf.Max(0, vy) : 0; if (vy >= 0 && room.SnapSlope(ref b, was ? 10 : 0)) { grounded = true; vy = 0; } return new Hit3 { hitX = hx, floor = r == 1, ceil = r == -1 };
        }
        protected bool Fly(float dt) { bool hx = room.MoveX(ref b, vx * dt); int hy = room.MoveY(ref b, vy * dt, true); if (hx) vx *= -.3f; if (hy != 0) vy *= -.3f; return hx || hy != 0; }
        protected bool FloorAhead(int dir, float dist = 4) { float X = dir > 0 ? x + w + dist : x - dist; return room.Blocked(X - 1, y + h + 2, 2, 6) || room.OnewayLanding(X - 1, 2, y + h, y + h + 6) != null || room.SlopeSurface(X, y + h - 16, y + h + 16) != null; }
        protected bool WallAhead(int dir) => room.Blocked(dir > 0 ? x + w : x - 2, y + 2, 2, h - 6);
        protected float DistToPlayer() => Hypot(bead.cx - cx, bead.cy - cy); protected int DirToPlayer() => bead.cx < cx ? -1 : 1;
        protected bool CanSee(float range = 400) => !bead.dead && DistToPlayer() <= range && room.LineClear(cx, cy, bead.cx, bead.cy);

        // ---- the handful of maths names the creature scripts use
        public const float PI = Mathf.PI, TAU = Mathf.PI * 2; protected static float Hypot(float a, float b) => Mathf.Sqrt(a * a + b * b); protected static int Sign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0; protected static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        protected static float Sin(float a) => Mathf.Sin(a); protected static float Cos(float a) => Mathf.Cos(a); protected static float Abs(float a) => Mathf.Abs(a); protected static float Min(float a, float b) => Mathf.Min(a, b); protected static float Max(float a, float b) => Mathf.Max(a, b); protected static float Atan2(float y, float x) => Mathf.Atan2(y, x); protected static float Lerp(float a, float b, float t) => a + (b - a) * t;
        /// 0 to 1, like Math.random().
        protected static float Rnd() => UnityEngine.Random.value; protected static float Rand(float a, float b) => a + (b - a) * UnityEngine.Random.value; protected static T Pick<T>(params T[] a) => a[UnityEngine.Random.Range(0, a.Length)];
        /// "#rrggbb" or "rgba(r,g,b,a)".
        public static Color Css(string s) => Palette.Css(s);
    }

    /// Something that can be fought: enemies, bosses, and the Tangle.
    public abstract class Mob : Ent
    {
        protected Mob(Game g, float x, float y, float w, float h, string name) : base(g, x, y, w, h, name) { }
        protected override bool Half => true; protected override float Rate => Game.Pace; public bool hittable = true, harmful = true; public float ramT, burnT, chillT, hp, maxHp; public int facing = -1; public override bool Hittable => hittable; public override bool Harmful => harmful; public virtual bool IsBoss => false; public virtual float Weight => 1;
        /// src: bonk, spell, pound, comet, burn
        public abstract void Hurt(float dmg, int dir, string src);
        readonly Dictionary<object, float> lastHit = new Dictionary<object, float>(); public bool HitAgo(object by, float t) { if (lastHit.TryGetValue(by, out var a) && age - a < t) return false; lastHit[by] = age; return true; }

        // ---- throwing things
        public virtual Shot Fire(float X, float Y, float VX, float VY, Opt o = null) => (Shot)g.Add(new Shot(g, X, Y, VX, VY, o ?? new Opt()));
        protected Vector2 AimAt(float speed, float tx, float ty) { float dx = tx - cx, dy = ty - cy, d = Hypot(dx, dy); if (d == 0) d = 1; return new Vector2(dx / d * speed, dy / d * speed); }
    }
}
