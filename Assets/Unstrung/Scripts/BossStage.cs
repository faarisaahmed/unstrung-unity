using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What a boss can do with the place it fights in: hang from the ceiling, run up walls, turn the lights down, pull the floor out, make an entrance.
    public abstract partial class Boss
    {
        // ---------------------------------------------------------------- the entrance
        bool revealed;
        /// Has Bead been here before? (Then the entrance is short.)
        protected bool Met => met;
        /// Now: the roar, the name, the music. A staged boss calls it from IntroUpdate at the moment it wants to be seen.
        protected void Reveal(string music = null, float trauma = .45f) { if (revealed) return; revealed = true; g.hud.BossTitle(name_, info.S("epithet")); g.snd.Music(music ?? cfg.music); if (cfg.staged) Sfx("bossRoar"); else g.snd.Play("bossRoar"); g.cam.AddTrauma(trauma); }
        protected bool Revealed => revealed;
        /// Another piece of music for another part of the fight; nothing happens if it has not been written.
        protected void Theme(string id) { if (Resources.Load<AudioClip>("Audio/Music/" + id)) g.snd.Music(id); }

        // ---------------------------------------------------------------- walls and ceilings
        /// Which way its feet point, in degrees: 0 the floor, 90 the right-hand wall, 180 the ceiling, 270 the left-hand wall. The whole puppet turns about the middle of its box, and Limb()/Lump() boxes turn with it.
        public float feet; float feetA; protected float feetRate = 9;
        void Stand(float dt)
        {
            if (mode is "intro" or "fight" or "dying") Scenery.Ask(id, met);   // the painted backdrop, for those who have one
            feetA = Mathf.LerpAngle(feetA, feet, U.Damp(feetRate, dt)); if (Mathf.Abs(Mathf.DeltaAngle(feetA, 0)) < .05f) { if (feetA != 0) { feetA = 0; body.localRotation = Quaternion.identity; } return; }
            var q = Quaternion.Euler(0, 0, feetA); var mid = new Vector3(0, h / 64, 0); body.localRotation = q; body.localPosition += mid - q * mid;
        }
        /// The highest line it can hang from: the real ceiling, or `most` px above the floor if that is lower.
        protected float CeilY(float most = 9999) => Max(room.CeilingAbove(cx, groundY - 40), Max(arena.y, groundY - most));
        /// Where its centre goes on each surface. at = px from the left end of a floor or ceiling, or up from the floor on a wall.
        protected Vector2 Perch(string side, float at, float ceil) => side switch { "left" => new Vector2(arena.x + h / 2, groundY - at), "right" => new Vector2(arena.x + arena.w - h / 2, groundY - at), "ceil" => new Vector2(Clamp(at, arena.x + h / 2, arena.x + arena.w - h / 2), ceil + h / 2), _ => new Vector2(Clamp(at, arena.x + w / 2, arena.x + arena.w - w / 2), groundY - h / 2) };
        protected static float FeetOn(string side) => side switch { "left" => 270, "right" => 90, "ceil" => 180, _ => 0 };
        protected string surface = "floor";
        /// Runs round the inside of the arena at `speed` px/s to a place on another surface, the short way unless told which (-1 = by the left wall, 1 = by the right). Gravity is off until it stands on the floor again.
        protected IEnumerator Crawl(string side, float at, float speed, float ceil, int way = 0)
        {
            noPhysics = true; vx = vy = 0; var order = new[] { "floor", "right", "ceil", "left" }; int i = Array.IndexOf(order, surface), j = Array.IndexOf(order, side), step = ((j - i) + 4) % 4; int d = step == 0 ? 0 : step == 1 ? 1 : step == 3 ? -1 : way != 0 ? way : cx > arena.x + arena.w / 2 ? 1 : -1; int n = step == 2 ? 2 : step == 0 ? 0 : 1; if (way != 0 && step is 1 or 3 && d != way) { d = way; n = 3; }
            for (int k = 0; k < n; k++) { string next = order[(Array.IndexOf(order, surface) + d + 4) % 4]; yield return Foot(Corner(surface, next, ceil), speed); surface = next; feet = FeetOn(next); }
            yield return Foot(Perch(side, at, ceil), speed); if (surface == "floor") { feet = 0; noPhysics = cfg.noPhysics; y = groundY - h; vy = 0; }
        }
        Vector2 Corner(string a, string b, float ceil) { bool right = a == "right" || b == "right", up = a == "ceil" || b == "ceil"; return new Vector2(right ? arena.x + arena.w - h / 2 : arena.x + h / 2, up ? ceil + h / 2 : groundY - h / 2); }
        IEnumerator Foot(Vector2 to, float speed)
        {
            while (true) { float dx = to.x - cx, dy = to.y - cy, d = Hypot(dx, dy), s = speed * speedMul / 60; float along = surface == "floor" ? dx : surface == "ceil" ? -dx : surface == "right" ? -dy : dy; if (Abs(along) > 2) facing = along > 0 ? 1 : -1; if (d <= s) { x = to.x - w / 2; y = to.y - h / 2; yield break; } x += dx / d * s; y += dy / d * s; yield return null; }
        }
        /// Lets go: falls feet first (turning over in the air) to the floor below its middle, or to X. result = "down".
        protected IEnumerator Drop(float X = -1, float time = .42f)
        {
            noPhysics = true; feet = 0; surface = "floor"; float x0 = x, x1 = X < 0 ? x : Clamp(X, arena.x + w / 2, arena.x + arena.w - w / 2) - w / 2, y0 = y, T = time / speedMul; x1 = Clamp(x1, arena.x, arena.x + arena.w - w); for (float t = 1 / 60f; ; t += 1 / 60f) { float k = Min(1, t / T); x = x0 + (x1 - x0) * k; y = y0 + (groundY - h - y0) * k * k; if (k >= 1) break; yield return null; }
            noPhysics = cfg.noPhysics; vx = vy = 0; Squash(1.2f, .78f); g.fx.Dust(cx, groundY, 12, look.dust, 180); result = "down";
        }

        // ---------------------------------------------------------------- the light, the lens, the ground
        /// Leans the whole room toward a colour. strength 1 is the room's own daylight, .1 near dark (lamps and glowing parts still show).
        protected void Mood(string css, float strength, float seconds = 1, float exposure = 0) => g.Mood(Palette.Css(css), strength, seconds, exposure);
        protected void Unmood(float seconds = 1) => g.Unmood(seconds);
        /// Steps the camera back for a big scene: 1 = as usual in a fight, 1.35 = about a third more of the room. Never past the room's edges.
        protected void Wide(float k = 1.3f) => g.cam.SetZoom(Mathf.Min(Game.ArenaZoom * k, Mathf.Min(room.h / CameraRig.ViewH, room.w / (CameraRig.ViewH * g.cam.cam.aspect))), false);
        readonly Dictionary<Vector2Int, char> was = new Dictionary<Vector2Int, char>(); float redress = -1;
        /// Changes a block of the room's cells ('#' solid, '=' ledge, '^' pins, ' ' nothing). It is all put back when the fight ends. Chalk it first!
        protected void Carve(int tx, int ty, int tw, int th, char c)
        {
            bool any = false; for (int X = tx; X < tx + tw; X++) for (int Y = ty; Y < ty + th; Y++) { var p = new Vector2Int(X, Y); if (!room.In(X, Y) || room.g[X, Y] == c) continue; if (!was.ContainsKey(p)) was[p] = room.g[X, Y]; char o = room.g[X, Y]; room.g[X, Y] = c; any = true; if (Room.Solid(o) && !Room.Solid(c)) { g.fx.Bits(X * 32 + 16, Y * 32 + 16, 3, look.dust, 260); if ((X + Y) % 2 == 0) g.fx.Fluff(X * 32 + 16, Y * 32 + 16, 1, Palette.Cotton, 160); } }
            if (any) g.Redress();
        }
        protected int FloorTy => Mathf.RoundToInt(groundY / 32); protected static int Tile(float px) => Mathf.FloorToInt(px / 32);
        /// Everything as it was: cells, light, lens, feet. Runs by itself when the boss is beaten.
        protected void Unstage()
        {
            if (was.Count > 0) { foreach (var kv in was) room.g[kv.Key.x, kv.Key.y] = kv.Value; was.Clear(); g.Redress(); var bb = bead.m.b; for (int i = 0; i < 40 && room.Blocked(bead.m.b.x, bead.m.b.y, bead.m.b.w, bead.m.b.h); i++) bead.m.b.y -= 8; } Unmood(1.6f); feet = 0; surface = "floor";
        }
    }
}
