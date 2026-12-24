using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Things dropped down the back of the sewing box: buttons, marbles, thimbles, acorns. They roll, bounce, stack up in dips,
    /// get shoved by whoever walks into them, and go off like cannonballs when Bonked.
    public class Toy : Ent
    {
        class Kind { public string art; public float r, mass, bounce, drag; public string snd; }
        static readonly Kind Button = new Kind { art = "button", r = 9, mass = .7f, bounce = .45f, drag = 1.1f, snd = "clink" }, Marble = new Kind { art = "marble", r = 8, mass = 1, bounce = .62f, drag = .25f, snd = "clink" }, Spool = new Kind { art = "spool", r = 11, mass = 1.2f, bounce = .3f, drag = .9f, snd = "bonkWall" }, Acorn = new Kind { art = "acorn", r = 8, mass = .6f, bounce = .4f, drag = 1.6f, snd = "bonkWall" }, Thimble = new Kind { art = "thimble", r = 10, mass = 1.3f, bounce = .34f, drag = 1.3f, snd = "clink" }, Fluff = new Kind { art = "fluff", r = 11, mass = .25f, bounce = .3f, drag = 2.6f, snd = "rustle" }, Bell = new Kind { art = "bell", r = 9, mass = 1, bounce = .5f, drag = .5f, snd = "clink" }, Cog = new Kind { art = "cog", r = 11, mass = 1.6f, bounce = .3f, drag = .5f, snd = "bonkWall" }, Ice = new Kind { art = "ice", r = 9, mass = .9f, bounce = .3f, drag = .12f, snd = "clink" }, Ember = new Kind { art = "ember", r = 9, mass = 1, bounce = .3f, drag = 1.4f, snd = "bonkRock" };
        static Kind[] For(string area) => area switch
        {
            "fray" => new[] { Button, Fluff, Spool, Thimble }, "hollows" => new[] { Acorn, Acorn, Button, Marble }, "gardens" => new[] { Marble, Acorn, Button }, "warrens" => new[] { Acorn, Thimble, Spool }, "kilns" => new[] { Ember, Marble, Ember }, "frost" => new[] { Ice, Ice, Bell }, "dunes" => new[] { Fluff, Button, Button },
            "archive" => new[] { Spool, Button, Marble }, "bastion" => new[] { Cog, Cog, Thimble }, "bellfry" => new[] { Bell, Bell, Spool }, "catacombs" => new[] { Button, Bell, Thimble }, "cistern" => new[] { Marble, Thimble, Cog }, "hushwood" => new[] { Acorn, Fluff, Marble }, "loom" => new[] { Spool, Spool, Button }, "mirror" => new[] { Marble, Marble, Button }, "cradle" => new[] { Marble, Bell, Ice }, _ => new[] { Button, Marble }
        };

        readonly Kind k; readonly Transform body; float roll, rollV, hitT; bool asleep;
        Toy(Game g, Kind k, float x, float y) : base(g, x - k.r, y - k.r * 2, k.r * 2, k.r * 2, "toy") { this.k = k; body = Art.Put(tr, "toy/" + k.art, Art.Prop + 3, new Vector2(0, k.r / U.T)).transform; roll = U.Rand(0, 360); }
        public override bool Hittable => true;
        /// Bonked: away it goes. Bead's swing carries on through.
        public override bool OnBonk(float dmg, int dir)
        {
            float p = Mathf.Lerp(1.25f, .8f, k.mass / 1.6f) * (bead.finisher ? 1.45f : 1); if (dir != 0) { vx = dir * 470 * p; vy = -230 * p; } else if (bead.dir.y < 0) { vy = -620 * p; vx += U.Rand(-60, 60); } else { vx += (cx < bead.cx ? -1 : 1) * 260 * p; vy = -160; }
            asleep = false; g.snd.Play(k.snd, .8f, U.Rand(.9f, 1.2f)); g.fx.Spark(cx, cy, 4, Palette.Bone, 220); return dir == 0 && bead.dir.y > 0;
        }
        public override void OnPound(float x, float y) { float d = cx - x; if (Mathf.Abs(d) > 190 || Mathf.Abs(cy - y) > 90) return; vy = -420 * (1 - Mathf.Abs(d) / 240) / Mathf.Sqrt(k.mass); vx += Mathf.Sign(d) * 170; asleep = false; }
        public override void Step(float dt)
        {
            if (hitT > 0) hitT -= dt; Push(dt); if (asleep) return; bool wet = Room.Liquid(room.AtPx(cx, cy)); float v0 = vx, f0 = vy;
            vy = Mathf.Min(vy + (wet ? k.mass > .9f ? 300 : -500 : 1900) * dt, 900); if (wet) { vx *= 1 - 3 * dt; vy *= 1 - 3 * dt; }
            if (room.MoveX(ref b, vx * dt, grounded ? 6 : 0)) { vx = -v0 * k.bounce; if (Mathf.Abs(v0) > 160) Knock(Mathf.Abs(v0)); }
            int r = room.MoveY(ref b, vy * dt); bool slope = false; if (r == 0 && vy >= 0 && room.SnapSlope(ref b, grounded ? 8 : 0)) { r = 1; slope = true; }
            if (r != 0) { if (Mathf.Abs(f0) > 130) { vy = -f0 * k.bounce; vx *= .86f; Knock(Mathf.Abs(f0)); } else vy = 0; } grounded = r == 1;
            if (grounded) { int s = slope ? room.SlopeDir(cx, y + h + 1) : 0; if (s != 0) vx -= s * 900 * dt; else { vx *= 1 - k.drag * dt; vx = U.Approach(vx, 0, 26 * k.drag * dt); } rollV = vx / k.r * Mathf.Rad2Deg; } else rollV = Mathf.Lerp(rollV, vx / k.r * Mathf.Rad2Deg, .6f * dt);
            roll -= rollV * dt; if (y > room.PxH + 60) { dead = true; return; } x = Clamp(x, 0, room.PxW - w); asleep = grounded && vx == 0 && vy == 0 && !slope;
            if (vx * vx + vy * vy > 230 * 230 && hitT <= 0) foreach (var e in g.ents) if (e is Mob m && !m.dead && m.hittable && m.b.Hits(b)) { hitT = .25f; float sp = Hypot(vx, vy); m.Hurt(Mathf.Round(Mathf.Min(10, sp / 75) * Mathf.Clamp(k.mass, .3f, 1.3f)), vx > 0 ? 1 : -1, "crash"); if (m is Foe f && !f.dead) f.Throw(vx * .6f * k.mass, -140, .2f); vx *= -.35f; vy = -170; g.snd.Play(k.snd); g.fx.Spark(cx, cy, 5, Palette.Bone, 200); break; }
        }
        void Knock(float v) { if (v < 150 || age < .5f || Mathf.Abs(cx - bead.cx) > 700) return; g.snd.Play(k.snd, Mathf.Min(.5f, v / 1500), 1.35f - k.mass * .3f); if (v > 420) g.fx.Dust(cx, y + h, 3, g.look.dust, 70); }
        /// Shouldered aside by anything that walks, and by each other.
        void Push(float dt)
        {
            var q = bead.m.b; if (!bead.dead && q.Hits(b)) { float d = cx - q.cx, side = d >= 0 ? 1 : -1, need = Mathf.Abs(bead.m.vx) > 40 && Mathf.Sign(bead.m.vx) == side ? Mathf.Abs(bead.m.vx) * (bead.m.tucked || bead.m.dashing ? 1.35f : 1.08f) + 24 : 70; if (vx * side < need) { if (Mathf.Abs(vx) < 60 && need > 200) g.snd.Play(k.snd, .3f, 1.2f); vx = Mathf.Lerp(vx, side * need, .5f / Mathf.Max(.5f, k.mass)); } if (bead.m.vy > 200 && cy > q.cy) vy = Mathf.Min(vy, -90); else if (need > 260 && grounded) vy = -U.Rand(60, 170); asleep = false; }
            foreach (var e in g.ents)
            {
                if (e == this || e.dead || !(e is Toy || e is Foe) || !e.b.Hits(b)) continue; float d = cx - e.cx, side = d > 0 || d == 0 && GetHashCode() > e.GetHashCode() ? 1 : -1; if (e is Toy t) { float rel = t.vx - vx; if (rel * side > 0) { float j = rel * (1 + Mathf.Min(k.bounce, t.k.bounce)) / (k.mass + t.k.mass); vx += j * t.k.mass; t.vx -= j * k.mass; t.asleep = false; } vx += side * 60 * dt * 8; asleep = false; } else if (e is Foe f && !f.air && f.harmful && Mathf.Abs(vx) < 150) { vx = Mathf.Lerp(vx, side * 60 + f.vx * .9f, .3f); asleep = false; }
            }
        }
        public override void Render(float a, float dt) { base.Render(a, dt); body.localRotation = Quaternion.Euler(0, 0, roll); }

        /// A few to a room, always in the same places, never by a doorway, a boss, a pin or somebody's feet.
        public static void Scatter(Game g)
        {
            var room = g.room; if (!Art.Has("toy/button") || room.id.StartsWith("__") || room.markers.Exists(m => m.kind is "boss" or "gnarlknot" or "pantheon" or "finale")) return; var kinds = For(DB.AreaOf(room.id)); var spots = new List<Vector2Int>();
            for (int y = 2; y < room.h - 1; y++) for (int x = 4; x < room.w - 4; x++) { if (room.g[x, y] != ' ' || !Room.Solid(room.At(x, y + 1)) || room.At(x - 1, y) != ' ' || room.At(x + 1, y) != ' ' || !Room.Solid(room.At(x - 1, y + 1)) || !Room.Solid(room.At(x + 1, y + 1)) || room.g[x, y - 1] != ' ') continue; if (room.markers.Exists(m => Mathf.Abs(m.tx - x) < 3 && Mathf.Abs(m.ty - y) < 3)) continue; spots.Add(new Vector2Int(x, y)); }
            int seed = 17; foreach (char c in room.id) seed = seed * 31 + c; var rnd = new System.Random(seed); int n = Mathf.Min(spots.Count / 9, Mathf.Clamp(room.w * room.h / 420, 1, 7)); for (int i = 0; i < n; i++) { var p = spots[rnd.Next(spots.Count)]; g.Add(new Toy(g, kinds[rnd.Next(kinds.Length)], p.x * 32 + 16 + rnd.Next(-8, 9), p.y * 32 + 32)); }
        }
    }
}
