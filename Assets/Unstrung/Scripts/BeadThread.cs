using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What only a ball of thread can do: come loose as it is hurt, catch a blow on the whip (Snag),
    /// and leave a needle behind to be reeled back to along its own thread (Backstitch).
    public partial class Bead
    {
        /// Set by a scene: roll this way (part of full speed), whatever the player holds. `asleep` keeps the eyes shut.
        public float auto; public bool asleep;
        public void Halt() { m.vx = 0; m.tucked = false; buffing = false; focusT = chargeT = 0; if (reeling) Unpin(); }

        // ================================================================= Snag
        float clock, swungAt = -9, snagT = -9; bool fresh;
        /// A swing thrown just as a blow lands catches it. Only a first swing counts: flailing catches nothing.
        public bool Fresh => fresh && atkT >= 0 && atkT <= .13f && !dead;
        public bool Snag(Ent e, Box h, bool sure = false)
        {
            if (clock - snagT < .05f) return true; if (!Fresh) return false; if (!sure && (dir.x != 0 ? (h.cx - cx) * dir.x < -10 && !h.Hits(Hurtbox) : (h.cy - cy) * dir.y < -10)) return false;
            snagT = clock; fresh = false; invuln = Mathf.Max(invuln, .45f); S.spin = Mathf.Min(S.maxSpin, S.spin + 20); S.flags["snags"]++; KnotSnag(); atkCd = .06f; if (m.mode == BeadMotor.Mode.Normal) { m.vx = -(dir.x != 0 ? dir.x : 0) * 130; m.lockX = .06f; if (!m.grounded) m.vy = Mathf.Min(m.vy, -190); }
            float X = Mathf.Lerp(cx, Mathf.Clamp(cx, h.x, h.x + h.w), .5f) + dir.x * 22, Y = cy + dir.y * 22; g.HitStop(.13f); g.SlowMo(.35f, .28f); g.cam.Punch(.8f); g.cam.AddTrauma(.3f); g.snd.Play("parry", 1.4f); g.snd.Play("whip", .8f); g.fx.Ring(X, Y, 6, 96, .35f, Palette.Candle); g.fx.Spark(X, Y, 18, Palette.Candle, 460); g.fx.Bits(X, Y, 5, Palette.Red, 260); g.fx.Text(cx, cy - 34, "Snag!", Palette.Candle); Impulse(1.35f, .72f);
            float dmg = Bonk * 1.4f; int d = dir.x != 0 ? dir.x : e.cx < cx ? -1 : 1; if (e is Foe f) { f.Throw(d * 520, -210, .9f); f.Hurt(dmg, d, "snag"); } else { if (e is Shot s && !s.o.Area) s.Die(true); foreach (var q in g.ents) if (q is Boss b && !b.dead) { b.Hurt(dmg, d, "snag"); break; } } return true;
        }

        // ================================================================= Backstitch
        readonly List<Vector2> crumbs = new List<Vector2>(); readonly List<Vector2> route = new List<Vector2>(); bool crossing; float crossT; float slack, stitchCd; int reelAt; bool pinned, reeling; SpriteRenderer needle; LineRenderer lay; readonly object reelId = new object(); public bool Reeling => reeling; public bool Pinned => pinned; bool pinSmall;
        public void Unpin() { if (pinned) spent = Mathf.Min(MaxYarn - 4, spent + slack * StitchCost); pinned = reeling = crossing = false; crossT = 0; route.Clear(); crumbs.Clear(); slack = 0; if (needle) needle.enabled = false; if (lay) lay.enabled = false; }
        /// Leave the needle, or come back to it. Bead returns the very way it went, so it never passes through anything it could not have.
        void Backstitch()
        {
            if (!S.Can("stitch")) return; if (!pinned) { if (stitchCd > 0) return; pinned = true; slack = 0; crumbs.Clear(); crumbs.Add(new Vector2(m.b.x, m.b.y)); pinSmall = m.small; if (!needle) { needle = Art.Put(root.parent, "fx/needlepin", Art.Hero - 4); lay = Art.Thread(root.parent, .07f, Art.Hero - 5); } needle.enabled = lay.enabled = true; g.snd.Play("clink", 1, 1.2f); g.fx.Ring(cx, cy, 4, 30, .25f, Palette.Steel); g.fx.Spark(cx, cy + 10, 5, Palette.Steel); return; }
            if (slack < 40) { Unpin(); g.snd.Play("clink", .5f, .8f); return; } reeling = true; route.Clear(); if (S.Can("stitchUp") && !crossing) { route.Add(new Vector2(m.b.x, m.b.y)); for (int q = crumbs.Count - 1; q >= 0; q--) route.Add(crumbs[q]); } reelAt = crumbs.Count - 1; m.Release(); m.tucked = false; stun = 0; g.snd.Play("whip", 1.3f, 1.15f); g.snd.Play("dash", 1, 1.2f); Impulse(1.5f, .66f); S.flags["stitched"]++;
        }
        /// True while the thread has hold of Bead and nothing else should move it.
        bool Stitching(float dt)
        {
            stitchCd -= dt; if (!pinned) return false; if (dead || m.small != pinSmall) { Unpin(); return false; }
            if (!reeling)
            {
                if (crossing && (crossT -= dt) <= 0) { slack = 0; Unpin(); return false; }
                var at = new Vector2(m.b.x, m.b.y); float d = Vector2.Distance(at, crumbs[crumbs.Count - 1]); int n = crumbs.Count; if (d > 6) { if (n > 3 && Vector2.Distance(at, crumbs[n - 3]) < 9) { slack -= Vector2.Distance(crumbs[n - 1], crumbs[n - 2]) + Vector2.Distance(crumbs[n - 2], crumbs[n - 3]); crumbs.RemoveRange(n - 2, 2); } else { crumbs.Add(at); slack += d; } } return false;   // going back the same way winds it in again
            }
            float go = 1180 * dt; slack = Mathf.Max(0, slack - go); var p = new Vector2(m.b.x, m.b.y); while (go > 0 && reelAt >= 0) { float d = Vector2.Distance(p, crumbs[reelAt]); if (d <= go) { go -= d; p = crumbs[reelAt--]; } else { p = Vector2.MoveTowards(p, crumbs[reelAt], go); go = 0; } } float dx = p.x - m.b.x; if (Mathf.Abs(dx) > .5f) m.facing = dx > 0 ? 1 : -1; m.b.x = p.x; m.b.y = p.y; m.vx = m.vy = 0; m.grounded = false; invuln = Mathf.Max(invuln, .16f); if (reelAt + 1 < crumbs.Count) crumbs.RemoveRange(Mathf.Max(1, reelAt + 1), crumbs.Count - Mathf.Max(1, reelAt + 1));
            if (U.Chance(140)) g.fx.Fluff(cx, cy, 1, Palette.Red.A(.7f), 30, 0, 6, .5f, .25f); var sweepBox = new Box(m.b.x - 12, m.b.y - 12, m.b.w + 24, m.b.h + 24); for (int i = 0; i < g.ents.Count; i++) if (g.ents[i] is Mob e && !e.dead && e.hittable) foreach (var hb in e.Target()) if (hb.Hits(sweepBox)) { if (e.HitAgo(reelId, .5f)) { e.Hurt(Mathf.Round(Bonk * 1.7f), dx > 0 ? 1 : -1, "stitch"); S.spin = Mathf.Min(S.maxSpin, S.spin + 6); g.HitStop(.045f); g.cam.AddTrauma(.16f); g.snd.Play("slash", .9f, 1.2f); g.fx.Slash(e.cx, e.cy, Mathf.Atan2(0, dx), 120, Palette.Red, .18f); } break; }
            if (reelAt < 0) { slack = 0; var there = crossing ? null : route.ToArray(); Unpin(); stitchCd = .7f; if (there != null) Cross(there); m.vy = -270; m.airDashes = 1; g.snd.Play("hang"); g.fx.Ring(cx, cy, 6, 54, .3f, Palette.Red); g.fx.Bits(cx, cy, 6, Palette.Red, 220); Impulse(.72f, 1.32f); g.cam.AddTrauma(.15f); } return true;
        }
        /// Cross Stitch: home again, but the other end is still where Bead was. For a moment it can go straight back out along the same thread.
        void Cross(Vector2[] there)
        {
            float far = 0; for (int i = 1; i < there.Length; i++) far += Vector2.Distance(there[i], there[i - 1]); if (there.Length < 2 || Yarn - far * StitchCost < 16) return;
            pinned = crossing = true; crossT = 2.2f; crumbs.AddRange(there); slack = far; pinSmall = m.small; needle.enabled = lay.enabled = true; g.fx.Ring(there[0].x + 12, there[0].y + 12, 4, 44, .3f, Palette.Candle); g.snd.Play("clink", 1, 1.4f);
        }
        readonly List<Vector3> laid = new List<Vector3>();
        void DrawStitch(Vector3 c)
        {
            if (!pinned || !needle) return; var a = U.W(crumbs[0].x + 12, crumbs[0].y + 12); needle.transform.position = a + new Vector3(0, .12f + Mathf.Sin(Time.time * 6) * .02f, 0); needle.transform.localRotation = Quaternion.Euler(0, 0, 14 + (reeling ? Mathf.Sin(Time.time * 60) * 6 : 0)); needle.color = (YarnK < .28f || crossing && crossT < .8f) && !reeling && Mathf.Repeat(Time.time * 6, 1) < .4f ? Color.white.A(.4f) : Color.white;
            laid.Clear(); laid.Add(a); int step = Mathf.Max(1, crumbs.Count / 40); for (int i = step; i < crumbs.Count - 1; i += step) { var q = (crumbs[Mathf.Max(0, i - step)] + crumbs[i] * 2 + crumbs[Mathf.Min(crumbs.Count - 1, i + step)]) / 4; laid.Add(U.W(q.x + 12, q.y + 15 + Mathf.Sin(i * .7f + Time.time * 3) * 1.5f)); } laid.Add(c); lay.positionCount = laid.Count; for (int i = 0; i < laid.Count; i++) lay.SetPosition(i, laid[i]); lay.widthMultiplier = reeling ? .17f : .11f;
        }

        // ================================================================= coming loose
        float fray; readonly List<Transform> loops = new List<Transform>();
        /// Every Coat lost lets the winding slip: the ball shrinks a little, loops spring out of it, and the loose end grows.
        void Loosen(float dt)
        {
            if (loops.Count == 0) for (int i = 0; i < 4; i++) { var t = Art.Put(turn, "bead/curl", Art.Hero - 1, default, .9f).transform; float a = new[] { 2.5f, 5.6f, 3.9f, .7f }[i]; t.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R * .82f; t.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90); t.localScale = Vector3.zero; loops.Add(t); }
            float want = S.maxHp <= 1 ? 0 : Mathf.Clamp01(1 - (S.hp - 1f) / (S.maxHp - 1)); fray = Mathf.Lerp(fray, want, U.Damp(5, dt)); for (int i = 0; i < 4; i++) { float k = Mathf.Clamp01((fray - .18f - i * .2f) * 6), w = 1 + Mathf.Sin(Time.time * 5 + i * 2) * .06f; loops[i].localScale = new Vector3((i % 2 == 0 ? 1 : -1) * k * w, k * w * (1.05f + i * .12f), 1); }
        }
        float Loose => (1 - fray * .13f) * Mathf.Lerp(.56f, 1, Mathf.Sqrt(YarnK));
    }
}
