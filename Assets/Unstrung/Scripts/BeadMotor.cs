using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    public struct MoveInput { public int x, y; public bool jump, jumpP, dash, dashP, abilityP; }

    /// What Bead has learned, and the Knots that bend it.
    public class Powers { public bool sap, dash, glide, magnet, shell, pound, comet, dbljump, shrink, hook; public int hops = 1, turns; public float speed = 1, dashCd = 1, glideMul = 1, hookMul = 1, pogo = 1; }

    /// Bead's movement. Ported from the original stepBead, then tightened: heavier fall, apex hang,
    /// quicker turns, a dash you can jump out of, and Tuck: hold Down while rolling to keep your
    /// momentum, build speed down slopes, launch off ramps and flatten whatever you roll into.
    public class BeadMotor
    {
        public const float RunSpeed = 228, GroundAcc = 1500, TurnAcc = 2500, GroundDec = 1800, AirAcc = 1400, AirDec = 760;
        public const float Gravity = 1780, FallMul = 1.28f, MaxFall = 760, JumpVel = 700, JumpCut = .45f, Coyote = .11f, Buffer = .14f;
        public const float DashSpeed = 640, DashTime = .215f, DashCd = .5f, PogoVel = 612;
        public const float TuckMax = 455, RamSpeed = 310;
        const float WallSlide = 140, WallVX = 258, WallVY = 688, WallLock = .16f, HopVel = 645, GlideFall = 88, Updraft = 410, PoundSpeed = 1150, CometSpeed = 900, SmallRun = 165, SmallJump = 515, HookRange = 208, HookSpeed = 820, HookJump = 725, MagnetSpeed = 185, SwimGravity = 480, SwimFall = 130, SwimStroke = 375;
        public const float CometCharge = .5f;

        public enum Mode { Normal, Dash, Pound, Charge, Comet, Hook, Hang, Magnet } public Mode mode = Mode.Normal; public Powers can = new Powers();
        public Box b = new Box(0, 0, 24, 24);
        public float vx, vy;
        public int turns, facing = 1, slope, dashDir = 1, airDashes = 1, airJumps, wall, cometDir = 1; public Vector2Int magnetTo;
        public bool grounded, wasGrounded, jumping, tucked, clinging, gliding, lifted, small, inWater, onIce; public Vector2Int hook = new Vector2Int(-1, -1);
        public float dashT, dashCd, coyote, jumpBuf, dropT, lockX, cometT; int cometWall;
        public event Action<string, float> On; void Tell(string e, float v = 0) => On?.Invoke(e, v);
        /// Cells of cracked floor or crystal that just gave way.
        public Action<List<Vector2Int>> Broke;

        public bool dashing { get => mode == Mode.Dash; set { if (value) mode = Mode.Dash; else if (mode == Mode.Dash) mode = Mode.Normal; } }
        public bool Ramming => mode == Mode.Comet || tucked && Mathf.Abs(vx) > RamSpeed; public Vector2 HookAt => new Vector2(hook.x * 32 + 16, hook.y * 32 + 16);
        /// The thread as a pendulum: how much is let out, how much there is room for, and how long since the last hard landing.
        public float line; float lineMax, slowT; public bool Swinging => mode == Mode.Hang;
        void ResetAir() { airDashes = 1; airJumps = can.dbljump ? can.hops : 0; }
        public void Release() { if (mode != Mode.Normal) { mode = Mode.Normal; hook = new Vector2Int(-1, -1); } }

        public void Step(MoveInput i, Room room, float dt)
        {
            dashCd -= dt; coyote -= dt; jumpBuf -= dt; dropT -= dt; lockX -= dt;
            if (i.jumpP) jumpBuf = Buffer;
            wasGrounded = grounded; char here = room.AtPx(b.cx, b.cy); inWater = here == '~' || here == '!' && can.shell;
            switch (mode)
            {
                case Mode.Dash: StepDash(i, room, dt); return; case Mode.Pound: StepPound(room, dt); return; case Mode.Charge: StepCharge(i, room, dt); return; case Mode.Comet: StepComet(i, room, dt); return;
                case Mode.Hook: StepHook(i, room, dt); return; case Mode.Hang: StepHang(i, room, dt); return; case Mode.Magnet: StepMagnet(i, room, dt); return;
            }
            if (i.x != 0 && lockX <= 0) facing = i.x;
            wall = WallDir(room); bool ice = wall != 0 && WallIs(room, wall, 'I'), cling = can.sap && !small && wall != 0 && !ice && !grounded && !inWater;

            bool wasTucked = tucked;
            tucked = !small && !inWater && i.y > 0 && (grounded ? Mathf.Abs(vx) > (wasTucked ? 46 : 100) : wasTucked);
            if (tucked && !wasTucked) Tell("tuck");
            float top = (small ? SmallRun : RunSpeed) * can.speed * (inWater ? .72f : 1);
            if (tucked)
            {
                // a tucked ball: almost no friction, gravity does the work
                if (grounded && slope != 0) vx -= slope * 1000 * dt;
                else if (grounded) vx = U.Approach(vx, 0, (Mathf.Abs(vx) > RunSpeed ? 60 : 110) * dt);
                vx = Mathf.Clamp(vx, -TuckMax, TuckMax);
            }
            else if (lockX <= 0)
            {
                if (grounded && slope != 0 && i.x != 0) top *= i.x == -slope ? 1.24f : .95f;   // a ball is quicker downhill
                float target = i.x * top, acc;
                if (grounded) acc = (i.x == 0 ? GroundDec : Mathf.Sign(vx) != i.x && vx != 0 ? TurnAcc : GroundAcc) * (onIce ? .16f : 1);
                else acc = i.x == 0 ? AirDec : AirAcc;
                if (i.x != 0 && Mathf.Sign(vx) == i.x && Mathf.Abs(vx) > top) acc = grounded ? 640 : 190; // keep earned speed
                vx = U.Approach(vx, target, acc * dt);
            }

            if (jumpBuf > 0) Jump(i, room, cling);
            if (jumping && (!i.jump || vy >= 0)) { if (vy < 0) vy *= JumpCut; jumping = false; }
            Fall(i, room, dt, cling, here == 'W');

            if (i.abilityP && Ability(room)) return;
            if (i.dashP && !small)
            {
                if (can.comet && i.y > 0 && (grounded || clinging)) { mode = Mode.Charge; cometT = 0; vx = 0; tucked = false; cometDir = clinging ? -wall : facing; cometWall = clinging ? wall : 0; Tell("charge"); return; }
                if (can.dash && dashCd <= 0 && (grounded || airDashes > 0 || inWater)) { StartDash(clinging ? -wall : i.x != 0 ? i.x : facing); return; }
            }
            if (can.magnet && !small && !grounded)
            {
                if (wall != 0 && WallIs(room, wall, 'M') && (i.x == wall || i.y < 0)) { Stick(new Vector2Int(wall, 0)); return; }
                if (vy <= 60 && Above(room)) { Stick(Vector2Int.down); return; }
            }
            Integrate(room, dt);
        }

        // ================================================================= jumping and falling
        void Jump(MoveInput i, Room room, bool cling)
        {
            if (grounded || coyote > 0)
            {
                jumpBuf = 0;
                if (i.y > 0 && !tucked && OnOneway(room)) { dropT = .22f; grounded = false; coyote = 0; }
                else { vy = -(small ? SmallJump : JumpVel); jumping = true; grounded = false; coyote = 0; Tell("jump"); }
            }
            else if (inWater) { char up = room.AtPx(b.cx, b.y - 6); bool surface = !(up == '~' || up == '!' && can.shell); vy = -(surface ? JumpVel * .87f : SwimStroke); jumping = surface; jumpBuf = 0; Tell("swim"); }
            else if (cling) { vx = -wall * WallVX; vy = -WallVY; facing = -wall; lockX = WallLock; jumping = true; jumpBuf = 0; ResetAir(); Tell("walljump", -wall); }
            else if (can.dbljump && airJumps > 0 && !small) { vy = -HopVel; airJumps--; jumping = true; jumpBuf = 0; Tell("hop"); }
        }
        void Fall(MoveInput i, Room room, float dt, bool cling, bool draft)
        {
            bool was = clinging; gliding = clinging = lifted = false; if (inWater) { vy = Mathf.Min(vy + SwimGravity * dt, SwimFall); return; }
            float grav = Gravity, max = MaxFall; if (vy > 0) grav *= FallMul; else if (vy > -95 && i.jump) grav *= .62f;   // hang at the top of a held jump
            vy += grav * dt;
            if (can.glide && !small && i.jump && !grounded && (vy > 0 || draft && !jumping)) { gliding = true; max = GlideFall * can.glideMul; }
            lifted = gliding && draft; if (lifted) vy = U.Approach(vy, -Updraft, 4200 * dt);
            else if (cling && vy > 0 && i.x == wall) { clinging = true; gliding = false; max = WallSlide; ResetAir(); if (!was) Tell("cling", wall); }
            if (vy > max) vy = max >= MaxFall ? max : U.Approach(vy, max, 5000 * dt);
        }
        bool OnOneway(Room room)
        {
            if (room.Blocked(b.x, b.y + 1, b.w, b.h)) return false; if (room.Has(new Box(b.x, b.y + b.h + 1, b.w, 1), '=', out _)) return true;
            foreach (var d in room.dyn) if (d.active && d.oneway && b.x < d.box.x + d.box.w && b.x + b.w > d.box.x && Mathf.Abs(d.box.y - b.y - b.h) < 2) return true; return false;
        }
        int WallDir(Room room) => room.Blocked(b.x - 1.5f, b.y + 3, 1, b.h - 6) ? -1 : room.Blocked(b.x + b.w + .5f, b.y + 3, 1, b.h - 6) ? 1 : 0;
        bool WallIs(Room room, int d, char c) => room.Has(new Box(d < 0 ? b.x - 2 : b.x + b.w + 1, b.y + 4, 1, b.h - 8), c, out _); bool Above(Room room) => room.Has(new Box(b.x + 2, b.y - 2, b.w - 4, 1), 'M', out _);

        // ================================================================= powers
        bool Ability(Room room)
        {
            if (!grounded && !inWater)
            {
                if (can.hook && !small && FindHook(room, new Vector2Int(-1, -1), out var h)) { Throw(room, h); return true; }
                if (can.pound && !small) { mode = Mode.Pound; vx = 0; vy = PoundSpeed; tucked = false; Tell("poundStart"); return true; }
            }
            else if (can.shrink && Resize(room, !small)) Tell(small ? "shrink" : "grow"); return false;
        }
        public bool FindHook(Room room, Vector2Int not, out Vector2Int found)
        {
            // while swinging, reach is measured from the hook in hand, not from wherever the swing has got to
            float X = mode == Mode.Hang ? HookAt.x : b.cx, Y = mode == Mode.Hang ? HookAt.y + 16 : b.cy;
            float r = HookRange * can.hookMul, best = 1e9f; found = default; int x0 = Mathf.FloorToInt((X - r) / 32), x1 = Mathf.FloorToInt((X + r) / 32), y0 = Mathf.FloorToInt((Y - r) / 32), y1 = Mathf.FloorToInt((Y + r) / 32);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                if (room.At(x, y) != 'O' || x == not.x && y == not.y) continue; float hx = x * 32 + 16, hy = y * 32 + 16, d = Mathf.Sqrt((hx - X) * (hx - X) + (hy - Y) * (hy - Y)); if (d > r || !room.LineClear(X, Y, hx, hy)) continue;
                if (Mathf.Sign(hx - X) == facing) d -= 40; if (hy < Y) d -= 30; if (d < best) { best = d; found = new Vector2Int(x, y); }
            }
            return best < 1e9f;
        }
        public bool Resize(Room room, bool to)
        {
            if (to == small) return true; float w = to ? 12 : 24, nx = b.cx - w / 2, ny = b.y + b.h - w;
            foreach (float off in new[] { 0f, -6, 6, -12, 12 }) if (to || !room.Blocked(nx + off, ny, w, w)) { b = new Box(nx + (to ? 0 : off), ny, w, w); small = to; tucked = false; return true; }
            return false;
        }
        void StartDash(int d) { mode = Mode.Dash; dashT = DashTime; dashDir = facing = d; if (!grounded && !inWater) airDashes--; dashCd = DashTime + DashCd * can.dashCd; vy = 0; jumping = tucked = false; Tell("dash", d); }
        void Stick(Vector2Int to) { mode = Mode.Magnet; magnetTo = to; vx = vy = 0; tucked = jumping = false; ResetAir(); Tell("magnet"); }
        void Shatter(Room room, Box at, char c, out bool any)
        {
            any = false; while (room.Has(at, c, out var p)) { any = true; var cells = room.Flood(p); foreach (var q in cells) room.g[q.x, q.y] = ' '; if (cells.Count == 0) break; Broke?.Invoke(cells); }
        }

        void StepPound(Room room, float dt)
        {
            vx = 0; vy = PoundSpeed; int r = room.MoveY(ref b, vy * dt); if (r != 1 && !room.SnapSlope(ref b, 0)) return;
            Shatter(room, new Box(b.x, b.y + b.h + 1, b.w, 4), 'G', out bool fell); if (fell) return; // straight on through
            mode = Mode.Normal; vy = 0; grounded = true; coyote = Coyote; ResetAir(); Tell("pound");
        }
        void StepCharge(MoveInput i, Room room, float dt)
        {
            vx = vy = 0; cometT += dt; if (i.jumpP) { mode = Mode.Normal; jumpBuf = 0; return; }
            if (!i.dash) { if (cometT < CometCharge) { mode = Mode.Normal; return; } mode = Mode.Comet; turns = can.turns; if (i.x != 0 && cometWall == 0) cometDir = i.x; facing = cometDir; grounded = false; Tell("comet", cometDir); return; }
            if (cometWall == 0) { if (i.x != 0) cometDir = facing = i.x; room.MoveY(ref b, 1); }
        }
        void StepComet(MoveInput i, Room room, float dt)
        {
            vx = cometDir * CometSpeed; vy = 0; if (i.jumpP || i.dashP) { mode = Mode.Normal; vx = cometDir * RunSpeed; jumpBuf = 0; Tell("cometEnd"); return; }
            if (!room.MoveX(ref b, vx * dt)) return; Shatter(room, new Box(cometDir > 0 ? b.x + b.w + 1 : b.x - 3, b.y, 2, b.h), 'C', out bool through); if (through) return;
            if (turns > 0) { turns--; cometDir = facing = -cometDir; Tell("ricochet", cometDir); return; }
            mode = Mode.Normal; vx = -cometDir * 220; vy = -260; Tell("cometHit");
        }
        void Throw(Room room, Vector2Int h)
        {
            hook = h; mode = Mode.Hook; tucked = gliding = clinging = false; float hx = HookAt.x, hy = HookAt.y; slowT = 0;
            // let out as much thread as the space underneath allows, and no more: never into the floor, never into spikes
            float free = 0; while (free < 124 && !room.Blocked(hx - 11, hy + free, 22, 4) && room.AtPx(hx, hy + free + 10) != '^' && !Room.Liquid(room.AtPx(hx, hy + free + 10))) free += 4; lineMax = Mathf.Max(20, free - 18); line = Mathf.Min(76, lineMax); Tell("hook");
        }
        /// The thread goes taut and hauls the ball in, keeping whatever it was already doing sideways.
        void StepHook(MoveInput i, Room room, float dt)
        {
            Vector2 h = HookAt, p = new Vector2(b.cx, b.cy), to = h - p; float d = Mathf.Max(1, to.magnitude); var n = to / d; var side = new Vector2(-n.y, n.x); float tv = Mathf.Clamp(vx * side.x + vy * side.y, -430, 430);
            if (i.jumpP) { Release(); jumpBuf = 0; vx = Mathf.Clamp(n.x * HookSpeed * .5f + side.x * tv, -430, 430); vy = Mathf.Min(n.y * HookSpeed * .6f, -250); jumping = true; ResetAir(); Tell("jump"); return; }   // let go early and be slung
            if (d <= line + HookSpeed * dt) { float tang = tv + n.x * 270 * side.x; vx = side.x * tang; vy = side.y * tang; mode = Mode.Hang; ResetAir(); Tell("hang", tang); return; }
            tv = Mathf.Clamp(tv + tv * HookSpeed / d * dt * .6f, -430, 430); var v = n * HookSpeed + side * tv; float ox = b.x, oy = b.y; bool caught = room.MoveX(ref b, v.x * dt); caught |= room.MoveY(ref b, v.y * dt, true) != 0;
            if (caught) { slowT += dt; if (slowT > .06f) { b.x = ox + n.x * HookSpeed * dt; b.y = oy + n.y * HookSpeed * dt; } v = n * HookSpeed; } vx = v.x; vy = v.y;   // snagged on a corner: the thread wins
        }
        /// A weight on a string. Left and Right push the swing, Up and Down take thread in and let it out, Jump lets go and keeps the speed.
        void StepHang(MoveInput i, Room room, float dt)
        {
            if (i.x != 0) facing = i.x; Vector2 h = HookAt;
            if (i.jumpP)
            {
                float below = Mathf.Max(0, b.cy - h.y - 16), sx = vx; Release(); jumpBuf = 0; if (i.y > 0) { vy = Mathf.Max(vy, 50); return; }
                vy = -Mathf.Sqrt(HookJump * HookJump + 2 * Gravity * below); vx = i.x == 0 ? sx : Mathf.Sign(sx) == i.x ? i.x * Mathf.Clamp(Mathf.Abs(sx), RunSpeed, 440) : i.x * RunSpeed; jumping = true; Tell("jump"); return;
            }
            if (i.abilityP && FindHook(room, hook, out var next)) { Throw(room, next); return; }
            if (i.dashP && can.dash) { Release(); StartDash(i.x != 0 ? i.x : facing); return; }
            if (i.y != 0) line = Mathf.Clamp(line + i.y * 170 * dt, 18, lineMax);
            vy += 1240 * dt; if (b.cy > h.y) vx += i.x * 600 * dt; float drag = i.x == 0 ? 1.1f : .45f; vx *= 1 - drag * dt; vy *= 1 - drag * dt; float sp = Mathf.Sqrt(vx * vx + vy * vy); if (sp > 540) { vx *= 540 / sp; vy *= 540 / sp; }
            if (room.MoveX(ref b, vx * dt)) { if (Mathf.Abs(vx) > 200) Tell("thud", Mathf.Abs(vx)); vx *= -.45f; } if (room.MoveY(ref b, vy * dt, true) != 0) vy *= -.3f;
            var off = new Vector2(b.cx, b.cy) - h; float L = off.magnitude; if (L <= line || L < .01f) return; var n = off / L; float pull = Mathf.Min(L - line, 900 * dt); room.MoveX(ref b, -n.x * pull); room.MoveY(ref b, -n.y * pull, true); float outward = vx * n.x + vy * n.y; if (outward > 0) { vx -= n.x * outward; vy -= n.y * outward; }
        }
        void StepMagnet(MoveInput i, Room room, float dt)
        {
            var side = magnetTo; float s = MagnetSpeed * dt;
            if (i.jumpP)
            {
                mode = Mode.Normal; jumpBuf = 0; if (side.x == 0) { vy = 80; vx = i.x * RunSpeed; } else { vx = -side.x * WallVX; vy = -WallVY; facing = -side.x; lockX = WallLock; jumping = true; } Tell("jump"); return;
            }
            if (side.x == 0)
            {
                if (i.x != 0) facing = i.x; float ox = b.x; bool hit = room.MoveX(ref b, i.x * s); if (!room.Has(new Box(b.x + 4, b.y - 2, b.w - 8, 1), 'M', out _)) b.x = ox;
                if (hit && i.x != 0 && WallIs(room, i.x, 'M')) magnetTo = new Vector2Int(i.x, 0); if (i.y > 0) { mode = Mode.Normal; vy = 60; vx = 0; return; }
            }
            else
            {
                facing = -side.x; float oy = b.y; int r = room.MoveY(ref b, i.y * s); if (!WallIs(room, side.x, 'M')) b.y = oy;
                if (r == -1 && Above(room)) magnetTo = Vector2Int.down; if (r == 1) { mode = Mode.Normal; grounded = true; } if (i.x == -side.x) { mode = Mode.Normal; vx = i.x * 120; vy = 0; return; }
            }
            vx = vy = 0; ResetAir();
        }
        /// How fast the ball should appear to roll while stuck to copper.
        public float MagnetRoll(MoveInput i) => mode != Mode.Magnet ? 0 : magnetTo.x == 0 ? -i.x * MagnetSpeed : i.y * magnetTo.x * MagnetSpeed;

        // ================================================================= the world pushing back
        void Integrate(Room room, float dt)
        {
            float pvy = vy, pvx = vx; int pslope = slope;
            if (room.MoveX(ref b, vx * dt, grounded ? 10 : 0)) { bool hard = Mathf.Abs(vx) > 295; if (hard) Tell("wall", Mathf.Abs(vx)); if (hard && tucked) { vx *= -.4f; lockX = .1f; if (grounded) vy = -150; } else vx = 0; }
            int res = room.MoveY(ref b, vy * dt, dropT > 0, vy < 0 ? 8 : 0);
            bool gr = res == 1;
            if (gr) vy = 0; else if (res == -1) { vy = Mathf.Max(vy, 0); jumping = false; }
            slope = 0;
            if (vy >= 0)
            {
                if (room.SnapSlope(ref b, wasGrounded && !jumping ? 14 : 0)) { gr = true; vy = 0; slope = room.SlopeDir(b.x + b.w / 2, b.y + b.h + 1); }
            }
            // a fast tucked roll off the top of a ramp launches instead of sticking
            bool offRamp = wasGrounded && pslope != 0 && slope == 0 && Mathf.Sign(pvx) == pslope && Mathf.Abs(pvx) > 255 && tucked;
            if (offRamp) { vy = -Mathf.Abs(pvx) * 1.05f; gr = false; Tell("launch"); b.y -= 2; }
            else if (!gr && wasGrounded && vy >= 0 && !jumping && dropT <= 0 && !inWater)
                for (int d = 1; d <= 10; d++) if (room.Blocked(b.x, b.y + d, b.w, b.h)) { b.y += d - 1; gr = true; vy = 0; break; }
            grounded = gr;
            if (gr) { coyote = Coyote; ResetAir(); onIce = room.AtPx(b.cx, b.y + b.h + 1) == 'I'; if (!wasGrounded) { Tell("land", pvy); Rebound(pvy); } }
        }
        /// Wool has some give in it: a long drop bounces once, and landing on a slope turns the fall into roll.
        void Rebound(float fell)
        {
            if (fell < 330) return; if (slope != 0) { vx -= slope * fell * (tucked ? .5f : .22f); vx = Mathf.Clamp(vx, -TuckMax, TuckMax); return; }
            if (fell > 640 && jumpBuf <= 0) { vy = -fell * (tucked ? .28f : .16f); coyote = .2f; }
        }

        void StepDash(MoveInput i, Room room, float dt)
        {
            dashT -= dt; vy = 0; vx = dashDir * DashSpeed;
            if (jumpBuf > 0 && (grounded || coyote > 0))
            {   // dash-jump: carries the speed into the air
                mode = Mode.Normal; vx = dashDir * RunSpeed * 1.35f; vy = -JumpVel; jumping = true; grounded = false; jumpBuf = 0; coyote = 0;
                Tell("jump", 1); Integrate(room, dt); return;
            }
            bool hit = room.MoveX(ref b, vx * dt, grounded ? 10 : 0);
            if (grounded && !room.SnapSlope(ref b, 12))
            {
                bool ok = false;
                for (int d = 0; d <= 10; d++) if (room.Blocked(b.x, b.y + d + 1, b.w, b.h) || room.OnewayLanding(b.x, b.w, b.y + b.h + d, b.y + b.h + d + 1) != null) { b.y += d; ok = true; break; }
                grounded = ok; if (ok) coyote = Coyote;
            }
            if (hit || dashT <= 0) { mode = Mode.Normal; vx = hit ? 0 : dashDir * RunSpeed * 1.1f; }
        }

        public void Pogo() { if (mode != Mode.Normal && mode != Mode.Dash) return; vy = -PogoVel * can.pogo; jumping = false; ResetAir(); dashCd = Mathf.Min(dashCd, 0); tucked = false; mode = Mode.Normal; }
        public void Place(float x, float y) { b.x = x; b.y = y; vx = vy = 0; Release(); tucked = jumping = grounded = clinging = gliding = false; dashCd = 0; }
    }
}
