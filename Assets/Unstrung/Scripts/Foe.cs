using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Any ordinary enemy: numbers from the data, a mind from FoeMinds.cs, a puppet from rigs.txt.
    public partial class Foe : Mob
    {
        public readonly FoeDef def; readonly J extra; public string state = "idle"; public float t, anim, animSpeed = 1, stunT, flash, roll, rot, alpha = 1; public bool air, buried, dormant, shut, flipY; public Vector2 home; public System.Action<Foe> onDeath; public string key; public int bounty;
        public readonly Rig rig; readonly Transform squash; Box? extraHit; float sx = 1, sy = 1, vsx, vsy, struck, turn = 1; bool wasGrounded = true; readonly List<Foe> kids = new List<Foe>(); LineRenderer line; Material fade; SpriteRenderer back, foot; float seen;
        public override bool IsBoss => false; public override float Weight => def.weight; public override int Damage => Mathf.Max(1, Mathf.RoundToInt(def.dmg));
        static readonly HashSet<string> Fliers = new HashSet<string> { "flyer", "swarm", "swooper", "flyshooter", "orbiter", "phaser", "dasher", "bomber", "swimmer", "hazard" };

        public static Foe At(Game g, string id, int tx, int ty, J extra = null, float hpMul = 1) { if (!DB.Foes.TryGetValue(id, out var d)) { Debug.LogError("no such enemy: " + id); return null; } return new Foe(g, d, tx, ty, extra, hpMul); }
        Foe(Game g, FoeDef d, int tx, int ty, J extra, float hpMul) : base(g, tx * 32 + 16 - d.w / 2, Fliers.Contains(d.behavior) ? ty * 32 + 16 - d.h / 2 : (ty + 1) * 32 - d.h, d.w, d.h, d.id)
        {
            def = d; this.extra = extra ?? J.Empty; air = Fliers.Contains(d.behavior); hp = maxHp = Mathf.Round(d.hp * hpMul); bounty = Mathf.RoundToInt(d.glints); int f = this.extra.I("facing"); facing = f != 0 ? f : Rnd() < .5f ? -1 : 1; anim = Rnd() * 10; home = new Vector2(x, y);
            squash = Kit.Node("squash", tr); rig = new Rig(squash, "foe/" + (Rig.Exists("foe/" + d.id) ? d.id : d.p.S("rig", "fray_lintmite")), d.behavior == "burrower" ? Art.Fill - 1 : Art.Actor, d.w * d.h < 800 ? 1.14f : 1.04f); if (d.behavior != "burrower" && d.behavior != "hazard") { back = Art.Put(tr, "fx/soft", Art.Actor - 1, default, 1, 0, false); foot = Art.Put(tr, "fx/soft", Art.Actor - 1, default, 1, 0, false); back.color = foot.color = Color.clear; } if (d.light > 0) Lit(d.light, null, .9f); Init(); turn = -facing;
        }
        float P(string k, float d) => extra["params"]?.Has(k) == true ? extra["params"].F(k) : def.p.F(k, d);
        void Be(string s) { state = s; t = 0; }
        /// In the middle of a lunge, a charge or a blow, and coming this way.
        public bool Striking => !dead && stunT <= 0 && Harmful && (extraHit != null || vx * (bead.cx - cx) > 0 && Abs(vx) > 150 || vy * (bead.cy - cy) > 0 && Abs(vy) > 220 && air);

        public override void Step(float dt)
        {
            if (chillT > 0) { chillT -= dt; dt *= .55f; if (U.Chance(3)) g.fx.Fluff(cx, cy, 1, Palette.Moon, 40, 0, TAU, .18f); }
            if (burnT > 0) { float was = burnT; burnT -= dt; if ((int)(was * 2) != (int)(burnT * 2)) Hurt(2, 0, "burn"); if (Rnd() < .3f) g.fx.Spark(cx + Rand(-.5f, .5f) * w, cy, 1, Palette.Candle, 60, -1.57f, .4f, .12f, .4f); }
            if (dead) return; flash -= dt; ramT -= dt; struck -= dt; anim += dt * animSpeed;
            if (stunT > 0) { Tumble(dt); if (!dead) Spikes(); return; } if (loose) { Physics(dt); vx *= 1 - 3 * dt; if (grounded) { loose = false; nx = 0; ny = -1; Be("idle"); } if (y > room.PxH + 50) dead = true; Spikes(); return; }
            t += dt; Mind(dt); if (!dead) { Jostle(dt); Spikes(); if (dead) return; } if (!air && grounded && !wasGrounded) { vsx += 7; vsy -= 7; } wasGrounded = grounded; if (y > room.PxH + 50) dead = true; if (x < 0) { x = 0; if (vx < 0) { vx = -vx * .4f; facing = 1; } } else if (x > room.PxW - w) { x = room.PxW - w; if (vx > 0) { vx = -vx * .4f; facing = -1; } } if (air && y < -60) y = -60;
        }

        // ================================================================= being thrown about
        bool loose; float crashT; bool Moves => def.weight < 50 && !buried && def.behavior != "hazard" && def.behavior != "orbiter";
        /// Send it flying. Light things go a long way.
        public void Throw(float VX, float VY, float stun)
        {
            if (!Moves) return; float m = Mathf.Sqrt(Mathf.Max(1, def.weight)); vx = VX / m; vy = VY / m; stunT = Mathf.Max(stunT, stun / m); if (!air && VY < 0) grounded = false; if (def.behavior == "wallcrawler") loose = true; if (def.behavior == "dropper" && flipY) { flipY = false; Be("fall"); } if (def.behavior == "swooper") { flipY = false; if (state != "return") Be("return"); }
        }
        /// Knocked silly: it sails, hits things, bounces off them and bowls over its friends.
        void Tumble(float dt)
        {
            stunT -= dt; crashT -= dt; float vx0 = vx, vy0 = vy; bool hit;
            if (air) { float ox = x, oy = y; hit = room.MoveX(ref b, vx * dt); if (hit) vx = -vx0 * .5f; int r = room.MoveY(ref b, vy * dt, true); if (r != 0) vy = -vy0 * .5f; vx *= 1 - 3.2f * dt; vy *= 1 - 3.2f * dt; if (def.behavior == "swimmer" && !Room.Liquid(room.AtPx(cx, cy))) { x = ox; y = oy; vx *= -.4f; vy *= -.4f; } }
            else { var r = Physics(dt, 1900); hit = r.hitX; if (hit) vx = -vx0 * .45f; if (grounded) { if (vy0 > 210) { vy = -vy0 * .34f; grounded = false; g.fx.Dust(cx, y + h, 3, g.look.dust, 90); } vx *= 1 - 6.5f * dt; } tumble -= vx * dt / (h * .5f) * (grounded ? .25f : .55f); if (stunT <= 0 && !grounded && y < room.PxH) stunT = .02f; }
            if (hit && Abs(vx0) > 250 && crashT <= 0) { crashT = .4f; vsx -= 9; vsy += 6; g.snd.Play("bonkWall", .4f); g.fx.Dust(cx + Sign(vx0) * w / 2, cy, 5, g.look.dust, 120); Hurt(3, 0, "crash"); if (dead) return; }
            if (Abs(vx0) > 170) foreach (var e in g.ents) if (e is Foe f && f != this && !f.dead && f.Moves && f.hittable && f.stunT <= 0 && f.b.Hits(b)) { f.Throw(vx0 * .8f, -130, .24f); f.Hurt(2, 0, "crash"); vx *= .35f; g.snd.Play("land", .8f); g.fx.Fluff((cx + f.cx) / 2, (cy + f.cy) / 2, 4, Palette.Cotton, 160); break; }
            if (y > room.PxH + 50) dead = true; x = Clamp(x, 0, room.PxW - w);
        }
        float tumble;
        /// Two bodies cannot stand in the same place.
        void Jostle(float dt)
        {
            if (air || !grounded || !Moves || def.behavior == "wallcrawler") return; foreach (var e in g.ents) if (e is Foe f && f != this && !f.dead && !f.air && f.grounded && f.Moves && f.def.behavior != "wallcrawler" && f.b.Hits(b)) { float push = (cx < f.cx || cx == f.cx && GetHashCode() < f.GetHashCode() ? -1 : 1) * 46 * dt; if (FloorAhead(push > 0 ? 1 : -1, 2)) room.MoveX(ref b, push); }
        }
        /// Pins do not care who lands on them. Walkers who can see them turn back and fliers steer off; anything thrown, dropped, lured or charging goes in.
        bool OnPins(float grow = 0) { var q = new Box(x + 4 - grow, y + 5, w - 8 + grow * 2, h - 5); for (int ty = Mathf.FloorToInt(q.y / 32); ty <= Mathf.FloorToInt((q.y + q.h) / 32); ty++) for (int tx = Mathf.FloorToInt(q.x / 32); tx <= Mathf.FloorToInt((q.x + q.w) / 32); tx++) if (room.At(tx, ty) == '^' && q.Hits(new Box(tx * 32 + 5, ty * 32 + 7, 22, 21))) return true; return false; }
        void Spikes()
        {
            if (dead || buried || def.behavior is "hazard" or "orbiter" || !OnPins()) return; bool calm = stunT <= 0 && !loose && state is not ("attack" or "fall" or "rush" or "air"); if (calm && (air || def.behavior == "wallcrawler")) { x = px; y = py; if (OnPins()) { if (age < .3f) return; } else { vx *= -.6f; vy = -Abs(vy) * .6f - 20; if (def.behavior == "wallcrawler") cw = -cw; return; } }
            g.fx.Bits(cx, y + h, 9, Palette.Cotton, 340, -1.57f, 1.2f); g.fx.Spark(cx, y + h - 4, 8, Palette.Steel, 260); g.snd.Play("clink", 1.2f, .7f); vy = -200; Die(vx > 0 ? 1 : vx < 0 ? -1 : 0);
        }

        // ================================================================= taking a beating
        public override IEnumerable<Box> HurtBoxes() { yield return buried ? new Box(x, y + h * .2f, w, h * .8f) : Drawn(); }
        SpriteRenderer[] body;
        /// The box, grown towards whatever is drawn outside it (hats, horns, shoulders), so that the thread lands where the eye says it lands. What hurts Bead stays the smaller box.
        Box Drawn()
        {
            if (body == null) { var l = new List<SpriteRenderer>(); foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>()) if (!r.name.Contains("glow") && !r.name.Contains("wing") && !r.name.Contains("flame")) l.Add(r); body = l.ToArray(); }
            float l0 = x, r0 = x + w, t0 = y, b0 = y + h; foreach (var r in body) { if (!r || !r.enabled) continue; var q = r.bounds; l0 = Mathf.Min(l0, q.min.x * 32); r0 = Mathf.Max(r0, q.max.x * 32); t0 = Mathf.Min(t0, -q.max.y * 32); b0 = Mathf.Max(b0, -q.min.y * 32); }
            float Grow(float d) => Mathf.Min(d * .7f, 18); float gl = Grow(x - l0), gt = Grow(y - t0); return new Box(x - gl, y - gt, w + gl + Grow(r0 - x - w), h + gt + Grow(b0 - y - h));
        }
        public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 3, y + 3, w - 6, h - 6); if (extraHit != null) yield return extraHit.Value; }
        public override bool OnBonk(float dmg, int dir)
        {
            if (Guarded(dir)) { g.snd.Play("clink"); g.fx.Spark(cx + facing * w / 2, cy, 8, Palette.Steel); return false; } Hurt(dmg, dir != 0 ? dir : bead.cx < cx ? 1 : -1, "bonk"); return true;
        }
        public override void Hurt(float dmg, int dir, string src)
        {
            if (dead) return; if (shut && src != "pound" && src != "burn") { g.snd.Play("clink"); g.fx.Spark(cx, cy, 4, Palette.Steel); return; }
            hp -= dmg; flash = .1f; g.snd.Play("hit", src == "burn" ? .4f : 1); if (src != "burn") { g.fx.Fluff(cx, cy, 4, Palette.Cotton, 200, dir > 0 ? -.4f : -2.7f, 1.6f); g.fx.Bits(cx, cy, 3, Palette.Cotton, 260); vsx += 5; vsy -= 6; }
            if (src is not ("burn" or "crash")) { bool big = src is "comet" or "pound" || src == "bonk" && bead.finisher; Throw(dir * (src == "spell" ? 200 : big ? 600 : 400), src == "bonk" && bead.dir.y < 0 ? -430 : src == "bonk" && bead.dir.y > 0 && air ? 260 : air ? -90 : big ? -330 : -235, big ? .34f : .2f); } if (hp <= 0) Die(dir);
        }
        public void Die(int dir = 0)
        {
            if (dead) return; dead = true; bead.Felled(); save.kills[def.id]++; if (key != null) save.fallen.Add(key); g.snd.Play("enemyDie"); rig.Scatter(g, cx, cy, dir); g.fx.Fluff(cx, cy, 9, Palette.Cotton, 240); g.fx.Bits(cx, cy, 6, Palette.Cotton, 300); g.fx.Pop(cx, cy, 90, Palette.Bone); g.cam.AddTrauma(.12f); Glint.Burst(g, cx, cy, Mathf.RoundToInt(bounty * g.stats.glintMul)); onDeath?.Invoke(this);
        }
        public override void Gone() { if (fade) Kit.Kill(fade); }

        // ================================================================= the puppet
        public override void Render(float a, float dt)
        {
            var p = Shown(a); bool crawl = def.behavior == "wallcrawler"; Vector2 at = air || crawl ? new Vector2(p.x + w / 2, p.y + h / 2) : new Vector2(p.x + w / 2, flipY ? p.y : p.y + h); if (crawl) { at -= new Vector2(nx * w / 2, ny * h / 2); } if (buried) at.y += h * 1.1f * (1 - emerge); tr.localPosition = U.W(at.x, at.y);
            if (dt <= 0) dt = 1e-5f; vsx += ((1 - sx) * 420 - vsx * 19) * dt; vsy += ((1 - sy) * 420 - vsy * 19) * dt; sx += vsx * dt; sy += vsy * dt; turn = Mathf.MoveTowards(turn, -facing, dt * 12); float flat = Mathf.Abs(turn) < .25f ? .25f * (turn < 0 ? -1 : 1) : turn;
            squash.localScale = new Vector3(Mathf.Clamp(sx, .6f, 1.5f) * flat, Mathf.Clamp(sy, .6f, 1.5f) * (flipY ? -1 : 1), 1); if (stunT <= 0) tumble = Mathf.Lerp(tumble, 0, U.Damp(14, dt)); float lean = (air && !crawl ? Mathf.Clamp(-vx * .05f, -16, 16) : 0) + Mathf.Clamp(tumble * Mathf.Rad2Deg, -75, 75); squash.localRotation = Quaternion.Euler(0, 0, crawl ? -rot * Mathf.Rad2Deg : lean);
            rig.vel = new Vector2(vx, vy); rig.walk += (crawl ? 60 : Mathf.Abs(vx)) * dt * .16f; rig.going = Mathf.Lerp(rig.going, grounded && Mathf.Abs(vx) > 12 || crawl ? 1 : 0, U.Damp(12, dt)); rig.rate = air ? Mathf.Lerp(rig.rate, .5f + animSpeed * .5f, U.Damp(8, dt)) : 1; rig.roll = roll * Mathf.Rad2Deg * (turn < 0 ? 1 : -1); rig.tele = state == "tele" || state == "fade" ? 1 : 0; rig.strike = state == "attack" || state == "fall" || state == "rush" || struck > 0 ? 1 : 0; rig.shut = stunT > 0 || dormant || shut || flipY && state == "idle"; float dx = bead.cx - cx, dy = bead.cy - cy; rig.look = Vector2.Lerp(rig.look, new Vector2(Mathf.Clamp(dx / 120, -1, 1) * (turn > 0 ? 1 : -1), Mathf.Clamp(-dy / 120, -1, 1)), U.Damp(8, dt)); rig.Pose(dt);
            rig.Paint(flash > 0 ? Art.Flash : null); rig.Tint(chillT > 0 ? new Color(.7f, .85f, 1, alpha) : new Color(1, 1, 1, alpha)); Backlight(dt); Extra();
        }
        /// The colour of the air behind it, a little brighter, so that it stands clear of the scenery; and its shadow on the floor. Things pretending to be furniture get neither.
        void Backlight(float dt)
        {
            if (!back) return; seen = Mathf.MoveTowards(seen, dormant || buried ? 0 : 1, dt * 3); float d = back.sprite.bounds.size.x, big = Mathf.Max(w, h) / 32; bool mid = air || def.behavior == "wallcrawler"; var c = Color.Lerp(g.look.dust, Color.white, .25f); c.a = .26f * seen * alpha; back.color = c; back.transform.localScale = Vector3.one * ((big * 1.9f + .9f) / d); back.transform.localPosition = new Vector3(0, mid ? 0 : flipY ? -h / 64 : h / 64, 0);
            foot.color = new Color(.03f, .02f, .07f, grounded && !mid && !flipY ? .5f * seen * alpha : 0); foot.transform.localPosition = new Vector3(0, .02f, 0); foot.transform.localScale = new Vector3(w / 32 * 1.7f / d, .34f / d, 1);
        }
        /// Lances and whips, drawn from the body to the point that hurts.
        void Extra()
        {
            bool on = extraHit != null && (def.behavior == "lancer" || def.behavior == "lasher"); if (!on) { if (line) line.enabled = false; return; } if (!line) line = Art.Thread(tr, def.behavior == "lancer" ? .1f : .14f, Art.Actor + 1, Color.Lerp(Color.white, g.look.dust, .5f)); line.enabled = true; var e = extraHit.Value;
            if (def.behavior == "lancer") { line.positionCount = 2; line.SetPosition(0, U.W(cx, cy)); line.SetPosition(1, U.W(facing > 0 ? e.x + e.w : e.x, cy)); return; } var pts = Kit.Curve(U.W(cx, y + 6), U.W((cx + e.cx) / 2, y - 34), U.W(e.cx, e.cy), 12); line.positionCount = pts.Count; line.SetPositions(pts.ToArray());
        }
    }
}
