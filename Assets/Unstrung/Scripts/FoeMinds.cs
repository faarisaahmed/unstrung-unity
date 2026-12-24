using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The twenty-nine ways an enemy can think. "tele" is always a readable wind-up before anything dangerous.
    public partial class Foe
    {
        float nx, ny = -1, cw, emerge = 1, ang, jit, jx, jy, lashA; Vector2 tgt, org; bool aggro;

        void Init()
        {
            switch (def.behavior)
            {
                case "critter": harmful = false; break; case "swooper": flipY = true; break; case "wallcrawler": cw = Rnd() < .5f ? 1 : -1; facing = (int)cw; break; case "burrower": buried = true; hittable = harmful = false; emerge = 0; break;
                case "dropper": flipY = true; y -= 32 - h; home.y = y; break; case "orbiter": ang = Rnd() * TAU; break; case "mimic": harmful = false; dormant = true; animSpeed = 0; break; case "hazard": hittable = false; break;
            }
            px = x; py = y;
        }
        bool Guarded(int dir) => def.behavior == "guard" && (def.p.B("shield") || extra["params"]?.B("shield") == true) && state != "attack" && state != "rest" && Sign(bead.cx - cx) == facing && dir != 0 && Shove() || def.behavior == "sentinel" && shut;
        bool Shove() { bead.m.vx = -bead.m.facing * 260; return true; }

        void Patrol(float dt, float speed) { if (grounded && (WallAhead(facing) || PinsAhead(facing) || !def.p.B("noLedge") && !FloorAhead(facing, 2))) facing = -facing; vx = facing * speed; Physics(dt); }
        bool PinsAhead(int dir) { float X = dir > 0 ? x + w + 6 : x - 6; return room.AtPx(X, y + h - 6) == '^' || room.AtPx(X, y + h + 10) == '^'; }
        bool PinsWithin(int dir, float far) { for (float d = 6; d < far; d += 16) { float X = dir > 0 ? x + w + d : x - d; for (float Y = y + h - 8; Y < y + h + 100; Y += 24) { char c = room.AtPx(X, Y); if (c == '^') return true; if (Room.Solid(c) || c == '=') break; } } return false; }
        /// Look before leaping: follow the hop through the air to see what is under it.
        bool LandsOnPins() { float X = cx, Y = y + h - 4, v = vy; for (int i = 0; i < 90; i++) { X += vx / 30; v += 2000 / 30f; Y += v / 30; char c = room.AtPx(X, Y); if (c == '^') return true; if (v > 0 && (Room.Solid(c) || c == '=')) return room.AtPx(X, Y - 32) == '^'; } return false; }
        void Face() => facing = DirToPlayer(); bool Level(float tol = 70) => Abs(bead.cy - cy) < tol;
        void Toward(float speed, float acc, float tx, float ty, float dt) { var v = AimAt(speed, tx, ty); vx += Clamp(v.x - vx, -acc * dt, acc * dt); vy += Clamp(v.y - vy, -acc * dt, acc * dt); }
        Shot Spit(float VX, float VY, Opt o = null, float oy = 0)
        {
            o = o ?? new Opt(); if (o.r < 0) o.r = P("projR", 7); if (o.life < 0) o.life = 4; if (o.color == null) o.color = def.p.S("color", "#ff8a7a"); if (o.art == "orb") o.art = def.p.S("projArt", "orb"); if (o.gravity == 0) o.gravity = P("projGravity", 0); struck = .16f; return Fire(cx, cy + oy, VX, VY, o);
        }
        void Fan(int n, float spread, float speed) { for (int i = 0; i < n; i++) { float a = Atan2(bead.cy - cy, bead.cx - cx) + (i - (n - 1) / 2f) * spread; Spit(Cos(a) * speed, Sin(a) * speed); } }
        Vector2 Lob(float tx, float ty, float grav, float speed = 420) { float dx = tx - cx, dy = ty - cy, T = Clamp(Abs(dx) / speed, .55f, 1.4f); return new Vector2(dx / T, dy / T - .5f * grav * T); }

        void Mind(float dt)
        {
            float d; switch (def.behavior)
            {
                default: animSpeed = 1; Patrol(dt, P("speed", 50)); break;
                case "critter": d = DistToPlayer(); if (d < 120) { facing = -DirToPlayer(); Patrol(dt, P("speed", 40) * 2.5f); } else Patrol(dt, t % 4 < 2 ? P("speed", 40) : 0); roll += vx * dt / (w / 2); break;
                case "charger":
                    if (state == "idle") { Patrol(dt, P("speed", 45)); if (t > .4f && grounded && Level() && CanSee(P("sight", 320))) { Face(); Be("tele"); vx = 0; } }
                    else if (state == "tele") { vx = 0; Physics(dt); animSpeed = 3; if (t > P("tele", .45f)) { Be("attack"); g.snd.Play("charge"); } }
                    else if (state == "attack") { vx = facing * P("chargeSpeed", 380); var r = Physics(dt); if (U.Chance(40)) g.fx.Dust(cx - facing * w / 2, y + h, 1, g.look.dust); if (r.hitX || !FloorAhead(facing, 2) && grounded || t > 1.8f) { Be("rest"); vx = 0; if (r.hitX) { g.cam.AddTrauma(.2f); vsx -= 8; vsy += 6; } } }
                    else { animSpeed = .3f; vx = 0; Physics(dt); if (t > .9f) Be("idle"); } break;
                case "hopper": Hop(dt); break;
                case "mimic":
                    if (dormant) { Physics(dt); if (DistToPlayer() < P("wake", 90)) { dormant = false; Be("tele"); g.snd.Play("screech"); } break; } harmful = true; animSpeed = 2; if (state == "tele" && !hopping) { if (t > .35f) { Be("idle"); hopping = true; } Physics(dt); break; } Hop(dt); break;
                case "leaper":
                    if (grounded)
                    {
                        vx *= .6f; if (state == "idle" && t > P("interval", 1.6f)) { bool near = CanSee(P("sight", 300)); Face(); Be(near ? "tele" : "hop"); }
                        if (state == "hop") { vx = facing * P("vx", 140); vy = -P("vy", 560); grounded = false; Be("air"); } else if (state == "tele" && t > .45f) { vx = Clamp((bead.cx - cx) * 1.6f, -420, 420); vy = -P("leap", 760); grounded = false; Be("air"); g.snd.Play("leap"); }
                    }
                    Physics(dt); if (state == "air" && grounded) Be("idle"); break;
                case "flyer":
                    { float s = P("sight", 360); if (CanSee(s) || aggro && DistToPlayer() < s * 1.5f) { aggro = true; Toward(P("speed", 110), P("accel", 320), bead.cx, bead.cy - 6, dt); Face(); } else { vx *= .95f; vy = Sin(anim * 2) * P("bob", 18); if (Abs(x - home.x) > 60) vx += Sign(home.x - x) * 20; } Fly(dt); break; }
                case "swarm":
                    animSpeed = 2; jit -= dt; if (jit <= 0) { jx = Rand(-80, 80); jy = Rand(-60, 60); jit = .4f + Rnd() * .4f; } { bool near = CanSee(P("sight", 380)); Toward(P("speed", 170), P("accel", 600), (near ? bead.cx : home.x + 16) + jx, (near ? bead.cy : home.y + 16) + jy, dt); Face(); Fly(dt); } break;
                case "swooper":
                    if (state == "idle") { flipY = true; animSpeed = .2f; vx = vy = 0; if (Abs(bead.cx - cx) < P("range", 220) && bead.cy > cy && CanSee(P("sight", 280))) { Be("tele"); Face(); g.snd.Play("screech"); } }
                    else if (state == "tele") { flipY = false; animSpeed = 3; if (t > .35f) { tgt = new Vector2(bead.cx, bead.cy); org = new Vector2(x, y); Be("attack"); } }
                    else if (state == "attack") { float k = t / .9f; if (k >= 1) { Be("return"); break; } float ex = tgt.x + (tgt.x - org.x - w / 2) * .8f; x = org.x + (ex - org.x) * k; y = org.y + Sin(k * PI) * (tgt.y - org.y + 20); }
                    else { var v = AimAt(160, home.x + w / 2, home.y + h / 2); x += v.x * dt; y += v.y * dt; if (Hypot(x - home.x, y - home.y) < 6) { x = home.x; y = home.y; Be("idle"); } } break;
                case "shooter":
                    Physics(dt); vx *= .8f; if (state == "idle") { animSpeed = .5f; if (t > P("interval", 2.2f) && CanSee(P("sight", 460))) { Face(); Be("tele"); } }
                    else if (t > P("tele", .45f)) { g.snd.Play("spit"); int n = (int)P("count", 1); float sp = P("speed", 260), gr = P("gravity", 900), spread = P("spread", .25f); if (def.p.B("arc")) for (int i = 0; i < n; i++) { var v = Lob(bead.cx + (i - (n - 1) / 2f) * spread * 200, bead.cy, gr, sp); Spit(v.x, v.y, new Opt { gravity = gr }, 4 - h / 2); } else Fan(n, spread, sp); Be("idle"); } break;
                case "flyshooter":
                    {
                        d = DistToPlayer(); bool see = CanSee(P("sight", 420)); if (see || aggro) { aggro = true; float keep = P("keep", 210); int want = d > keep + 30 ? 1 : d < keep - 30 ? -1 : 0; var v = AimAt(P("speed", 100) * want, bead.cx, bead.cy - 80); vx += (v.x - vx) * Min(1, dt * 3); vy += (v.y + Sin(anim * 3) * 30 - vy) * Min(1, dt * 3); Face(); } else { vx *= .95f; vy = Sin(anim * 2) * 15; }
                        Fly(dt); if (state == "idle" && t > P("interval", 2.4f) && see) Be("tele"); if (state == "tele" && t > .4f) { g.snd.Play("spit"); Fan((int)P("count", 1), P("spread", .3f), P("projSpeed", 250)); Be("idle"); } break;
                    }
                case "wallcrawler": Crawl(dt); break;
                case "burrower":
                    if (state == "idle") { emerge = 0; hittable = harmful = false; float dx = bead.cx - cx; if (Abs(dx) < P("sight", 230) && Abs(bead.cy - cy) < 120 && t > .8f) { vx = Sign(dx) * P("speed", 140); if (Abs(dx) < 20 || t > 2.5f) { Be("tele"); vx = 0; } } else vx = 0; if (vx != 0 && (WallAhead(Sign(vx)) || !FloorAhead(Sign(vx), 2))) vx = 0; Physics(dt); if (vx != 0 && Rnd() < .3f) g.fx.Dust(cx, y + h, 1, g.look.dust, 80); }
                    else if (state == "tele") { if (Rnd() < .6f) g.fx.Bits(cx + Rand(-.5f, .5f) * w, y + h, 1, g.look.dust, 200, -1.57f, .8f); if (t > .5f) { Be("attack"); g.snd.Play("burst"); g.fx.Dust(cx, y + h, 8, g.look.dust, 180); } }
                    else if (state == "attack") { hittable = harmful = true; emerge = Min(1, t / .15f); Face(); if (t > P("up", 1.2f)) Be("down"); } else { emerge = Max(0, 1 - t / .25f); if (t > .25f) Be("idle"); } break;
                case "dropper":
                    if (state == "idle") { animSpeed = .3f; if (Abs(bead.cx - cx) < P("range", 50) && bead.cy > cy && CanSee()) Be("tele"); } else if (state == "tele") { x += Sin(t * 60) * .8f; if (t > .3f) { Be("fall"); flipY = false; g.snd.Play("drop"); } }
                    else if (state == "fall") { Physics(dt); if (grounded) { Be("walk"); Face(); g.cam.AddTrauma(.14f); g.fx.Dust(cx, y + h, 6, g.look.dust); } } else { animSpeed = 1; Patrol(dt, P("speed", 50)); } break;
                case "guard":
                    extraHit = null; { float reach = P("reach", 46); if (state == "idle") { animSpeed = 1; if (CanSee(P("sight", 230)) && Level(80)) { Face(); if (Abs(bead.cx - cx) < reach + 60) { Be("tele"); vx = 0; } else vx = WallAhead(facing) || !FloorAhead(facing, 2) ? 0 : facing * P("speed", 55) * 1.6f; if (PinsAhead(facing)) vx = 0; Physics(dt); } else Patrol(dt, P("speed", 55)); }
                    else if (state == "tele") { vx = 0; Physics(dt); animSpeed = 0; if (t > P("tele", .42f)) { Be("attack"); g.snd.Play("slash"); g.fx.Slash(cx + facing * (w / 2 + reach / 2), cy, facing > 0 ? 0 : PI, reach * 1.5f, Palette.Bone, .15f); } }
                    else if (state == "attack") { vx = t < .15f && FloorAhead(facing, 2) ? facing * P("lunge", 280) : 0; Physics(dt); extraHit = facing > 0 ? new Box(x + w - 4, y + 2, reach, h - 6) : new Box(x - reach + 4, y + 2, reach, h - 6); if (t > .3f) Be("rest"); } else { vx = 0; Physics(dt); if (t > .6f) Be("idle"); } } break;
                case "lancer":
                    extraHit = null; { float reach = P("reach", 110); if (state == "idle") { Patrol(dt, P("speed", 40)); if (CanSee(P("sight", 260)) && Level(50) && Abs(bead.cx - cx) < reach + 40) { Face(); Be("tele"); } } else if (state == "tele") { vx = 0; Physics(dt); if (t > P("tele", .55f)) { Be("attack"); g.snd.Play("thrust"); } }
                    else if (state == "attack") { float L = reach * Min(1, t / .08f); extraHit = facing > 0 ? new Box(x + w, cy - 5, L, 10) : new Box(x - L, cy - 5, L, 10); if (t > .35f) Be("rest"); } else if (t > .7f) Be("idle"); } break;
                case "bomber":
                    if (CanSee(P("sight", 420)) || aggro) { aggro = true; var v = AimAt(P("speed", 110), bead.cx + Sin(anim) * 60, bead.cy - P("height", 150)); vx += (v.x - vx) * Min(1, dt * 2); vy += (v.y - vy) * Min(1, dt * 2); Face(); if (t > P("interval", 2.2f) && Abs(bead.cx - cx) < 80) { Be("idle"); g.snd.Play("drop"); Spit(vx * .3f, 60, new Opt { gravity = 900, art = "glob", r = 8, life = 3, onDie = s => Explode(g, s.cx, s.cy, 50) }); } } else { vx *= .95f; vy = Sin(anim * 2) * 15; } Fly(dt); break;
                case "exploder":
                    if (state == "idle") { Patrol(dt, P("speed", 50)); if (CanSee(P("sight", 260))) Be("rush"); } else if (state == "rush") { Face(); animSpeed = 3; vx = facing * P("rush", 230); Physics(dt); if (DistToPlayer() < 50 || t > 3) Be("tele"); }
                    else { vx *= .8f; Physics(dt); flash = Sin(t * 40) > 0 ? .05f : 0; sx = sy = 1 + t * .4f; if (t > P("fuse", .7f)) { Explode(g, cx, cy, P("radius", 64)); Die(); } } break;
                case "spawner":
                    Physics(dt); vx *= .8f; kids.RemoveAll(k => k.dead); if (state == "idle" && t > P("interval", 4) && kids.Count < P("max", 3) && CanSee(P("sight", 500))) Be("tele"); if (state == "tele" && t > .6f) { Be("idle"); struck = .2f; var k = At(g, def.p.S("child"), Mathf.FloorToInt(cx / 32), Mathf.FloorToInt((y - 4) / 32)); if (k != null) { k.bounty = 0; kids.Add(k); g.Add(k); g.fx.Ring(cx, cy, 6, 30, .3f, Palette.Bone); } } break;
                case "spinner": Physics(dt); vx *= .8f; ang += P("rate", 1.6f) * dt; animSpeed = 2; if (t > P("interval", .3f) && CanSee(P("sight", 500))) { t = 0; int n = (int)P("arms", 4); for (int i = 0; i < n; i++) { float a = ang + i * TAU / n, s = P("speed", 190); Spit(Cos(a) * s, Sin(a) * s, new Opt { life = 2.5f }); } } break;
                case "orbiter": ang += P("speed", 2.2f) * dt; x = home.x + Cos(ang) * P("radius", 64); y = home.y + Sin(ang) * P("radius", 64); facing = Cos(ang + PI / 2) > 0 ? 1 : -1; animSpeed = 2; break;
                case "phaser":
                    if (state == "idle") { alpha = 1; hittable = harmful = true; vx *= .9f; vy = Sin(anim * 2) * 20; Fly(dt); if (t > P("interval", 2.4f) && CanSee(P("sight", 420))) { Be("fade"); g.snd.Play("phase"); } }
                    else if (state == "fade") { alpha = Max(0, 1 - t / .3f); hittable = harmful = false; if (t > .4f) { x = Clamp(bead.cx + Pick(-1, 1) * 140 - w / 2, 0, room.PxW - w); y = Clamp(bead.cy - 60 - h / 2, 0, room.PxH - h); if (room.Blocked(x, y, w, h)) { x = home.x; y = home.y; } Jumped(); Be("appear"); } }
                    else if (state == "appear") { alpha = Min(1, t / .4f); Face(); if (t > .5f) { var v = AimAt(P("dash", 420), bead.cx, bead.cy); vx = v.x; vy = v.y; Be("attack"); hittable = harmful = true; } } else { Fly(dt); if (t > .5f) Be("idle"); } break;
                case "swimmer": Swim(dt); break;
                case "roller":
                    { if (CanSee(P("sight", 350))) Face(); float s = P("speed", 210); if (grounded && PinsWithin(facing, 74)) { facing = -facing; vx *= 1 - 9 * dt; } vx += (facing * s - vx) * Min(1, dt * 2.5f); var r = Physics(dt); if (r.hitX) { facing = -facing; vx = facing * s * .6f; g.snd.Play("bonkWall", .3f); } roll += vx * dt / (w / 2); if (grounded && t > 1.5f && bead.cy < cy - 40 && Abs(bead.cx - cx) < 150) { vy = -P("hop", 520); t = 0; } break; }
                case "sentinel":
                    Physics(dt); vx *= .8f; if (state == "idle") { shut = true; animSpeed = 0; if (t > P("closed", 2.4f) && CanSee(P("sight", 480))) Be("tele"); } else if (state == "tele") { shut = false; animSpeed = 2; if (t > .4f) { Face(); Fan((int)P("count", 3), P("spread", .35f), P("speed", 230)); g.snd.Play("spit"); Be("open"); } } else if (t > P("open", 1.8f)) Be("idle"); break;
                case "lasher":
                    extraHit = null; Physics(dt); vx *= .8f; { float range = P("range", 120); if (state == "idle") { if (DistToPlayer() < range && t > .6f) { Face(); Be("tele"); g.snd.Play("rustle"); } } else if (state == "tele") { if (t > P("tele", .5f)) { Be("attack"); lashA = Atan2(bead.cy - (y + 6), bead.cx - cx); g.snd.Play("whip"); } }
                    else if (state == "attack") { float L = range * Min(1, t / .1f); extraHit = new Box(cx + Cos(lashA) * L - 14, y + 6 + Sin(lashA) * L - 14, 28, 28); if (t > .35f) Be("rest"); } else if (t > .8f) Be("idle"); } break;
                case "thrower":
                    Patrol(dt, state == "idle" ? 30 : 0); if (state == "idle" && t > P("interval", 2.3f) && CanSee(P("sight", 480))) { Face(); Be("tele"); } if (state == "tele" && t > .45f) { g.snd.Play("throw"); int n = (int)P("count", 1); float gr = P("gravity", 1000); for (int i = 0; i < n; i++) { var v = Lob(bead.cx + (i - (n - 1) / 2f) * 50, bead.cy, gr, P("speed", 400)); Spit(v.x, v.y, new Opt { gravity = gr, art = def.p.S("projArt", "glob"), r = 7 }); } Be("idle"); } break;
                case "stalker":
                    { float s = P("sight", 380); if (CanSee(s) || aggro && DistToPlayer() < s * 1.3f) { aggro = true; Face(); vx += (facing * P("speed", 150) - vx) * Min(1, dt * 6); if (grounded && (WallAhead(facing) || bead.cy < cy - 50 && Abs(bead.cx - cx) < 140 || !FloorAhead(facing, 2)) && t > .5f) { vy = -P("jump", 720); t = 0; grounded = false; } Physics(dt); animSpeed = 2; } else { Patrol(dt, P("speed", 150) * .3f); animSpeed = .6f; } break; }
                case "dasher":
                    if (state == "idle") { vx *= .92f; vy = vy * .92f + Sin(anim * 3) * 6; Fly(dt); if (t > P("interval", 2) && CanSee(P("sight", 420))) { Face(); Be("tele"); g.snd.Play("buzz"); } } else if (state == "tele") { animSpeed = 4; x += Sin(t * 70) * 1.2f; if (t > .5f) { var v = AimAt(P("speed", 520), bead.cx, bead.cy); vx = v.x; vy = v.y; Be("attack"); } } else if (Fly(dt) || t > .45f) { Be("idle"); animSpeed = 1; } break;
                case "hazard": animSpeed = 1; roll += dt * 4; break;
            }
        }
        bool hopping;
        void Hop(float dt)
        {
            animSpeed = 1; if (grounded) { vx *= .7f; if (state != "tele" && t > P("interval", 1.3f) - .3f) Be("tele"); if (state == "tele" && t > .3f) { if (CanSee(P("sight", 420))) Face(); else if (WallAhead(facing)) facing = -facing; vx = facing * P("vx", 170) * (.7f + Rnd() * .5f); vy = -P("vy", 620) * (.85f + Rnd() * .3f); if (LandsOnPins()) { vx = -vx; facing = -facing; if (LandsOnPins()) vx = 0; } grounded = false; Be("air"); vsx -= 6; vsy += 7; } }
            Physics(dt); if (state == "air" && grounded) Be("idle");
        }
        void Crawl(float dt)
        {
            float tx = -ny * cw, ty = nx * cw, step = P("speed", 55) * dt, hw = w / 2; bool B(float X, float Y) => room.Blocked(X - 1, Y - 1, 2, 2);
            if (tx < 0 && x < 4 || tx > 0 && x > room.PxW - w - 4 || ty < 0 && y < 4 || ty > 0 && y > room.PxH - h - 4) { cw = -cw; tx = -tx; ty = -ty; }   // never climbs out through a doorway
            if (B(cx + tx * (hw + 2), cy + ty * (hw + 2))) { nx = -tx; ny = -ty; }
            else
            {
                x += tx * step; y += ty * step; float s1 = cx - nx * (hw + 3), s2 = cy - ny * (hw + 3); if (!B(s1, s2) && !B(s1 - tx * (hw - 2), s2 - ty * (hw - 2)))
                { x += -nx * (hw + 1) + tx * 2; y += -ny * (hw + 1) + ty * 2; nx = tx; ny = ty; for (int i = 0; i < 20 && !B(cx - nx * (hw + 1), cy - ny * (hw + 1)); i++) { x -= nx; y -= ny; } }
            }
            float to = Atan2(ny, nx) + PI / 2; rot = Mathf.LerpAngle(rot * Mathf.Rad2Deg, to * Mathf.Rad2Deg, .25f) * Mathf.Deg2Rad; facing = (int)cw; animSpeed = 1;
        }
        void Swim(float dt)
        {
            bool Wet(float X, float Y) => Room.Liquid(room.AtPx(X, Y)); if (state == "idle") { vx = facing * P("speed", 90); vy = Sin(anim * 2) * 30; if (!Wet(cx + facing * (w / 2 + 6), cy) || WallAhead(facing)) facing = -facing; if (CanSee(P("sight", 260)) && Wet(bead.cx, bead.cy) && t > 1) { Be("tele"); Face(); } }
            else if (state == "tele") { vx *= .8f; vy *= .8f; if (t > .4f) { var v = AimAt(P("lunge", 360), bead.cx, bead.cy); vx = v.x; vy = v.y; Be("attack"); } } else if (t > .6f) Be("idle");
            float ox = x, oy = y; Fly(dt); if (!Wet(cx, cy)) { x = ox; y = oy; vy = -vy; vx = -vx; facing = vx != 0 ? Sign(vx) : -facing; } animSpeed = state == "attack" ? 3 : 1;
        }
        public static void Explode(Game g, float x, float y, float r)
        {
            g.snd.Play("explode"); g.cam.AddTrauma(.4f); g.fx.Pop(x, y, r * 3, Palette.Candle, .22f); g.fx.Spark(x, y, 20, Palette.Candle, 420, 0, TAU, .2f, .5f); g.fx.Fluff(x, y, 14, Palette.Cotton, 260, 0, TAU, .5f); g.fx.Ring(x, y, 8, r, .3f, Palette.Candle); g.Add(new Shot(g, x, y, 0, 0, new Opt { life = .15f, r = 0, boxW = r * 2, boxH = r * 2, art = "none" }));
        }
    }
}
