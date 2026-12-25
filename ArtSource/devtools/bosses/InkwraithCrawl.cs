using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The other body of the ink: low, long-necked, eight legs. It lives on the inside edge of the room: `s` is how far round that edge it is
    /// (floor to the right, up the right-hand wall, back along the ceiling, down the left-hand wall). Every foot stands on a real place on it.
    public partial class Inkwraith
    {
        const float RS = .74f, Hug = 46, Bow = 70;   // drawn size; middle of the body above what it stands on; how round it takes the corners
        class Leg { public LineRenderer l; public SpriteRenderer tip; public Vector2 foot, from, to; public float t = 1, off; public bool far; }
        readonly List<Leg> legs = new List<Leg>(); Transform runT, headT; SpriteRenderer crawl, rMask, rMaskB, rLook, rBig, rCrown, rHalo; readonly Vector3[] lp = new Vector3[14];
        bool run, fly, falling, hang, veiled, swing; float s, sv, sLeft, sTop, ra, grow, crouch, sCrouch, stare, tapT, drip, dripWay; int rdir = 1; Vector2 rp, rv;
        float Skin => GY - (floodH > 0 ? floodH - 4 : 0); float EL => arena.x; float ER => arena.x + arena.w;
        float LenW => ER - EL - 2 * Bow; float LenH => Skin - top - 2 * Bow; const float LenQ = PI * Bow / 2; float Round => 2 * LenW + 2 * LenH + 4 * LenQ;
        float OnFloor(float X) => Clamp(X - EL - Bow, 0, LenW); float OnRight(float Y) => LenW + LenQ + Clamp(Skin - Bow - Y, 0, LenH); float OnCeil(float X) => LenW + 2 * LenQ + LenH + Clamp(ER - Bow - X, 0, LenW); float OnLeft(float Y) => 2 * LenW + 3 * LenQ + LenH + Clamp(Y - top - Bow, 0, LenH);
        static Vector2 Out(float a) => new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad));
        /// The surface at s: where a foot goes, which way is down for something standing there (0 floor, 90 right, 180 ceiling, 270 left), and where the body's middle would be.
        Vector2 Edge(float q, out float a, out Vector2 mid)
        {
            q = Mathf.Repeat(q, Round); float W = LenW, H = LenH, Q = LenQ; Vector2 p; float X0 = EL + Bow, X1 = ER - Bow, Y0 = top + Bow, Y1 = Skin - Bow;
            Vector2 Corner(float cx_, float cy_, float a_) { var o = Out(a_); float t = 9999; if (o.x > .01f) t = Min(t, (ER - cx_) / o.x); if (o.x < -.01f) t = Min(t, (EL - cx_) / o.x); if (o.y > .01f) t = Min(t, (Skin - cy_) / o.y); if (o.y < -.01f) t = Min(t, (top - cy_) / o.y); return new Vector2(cx_, cy_) + o * t; }
            Vector2 Mid(float cx_, float cy_, float a_) => new Vector2(cx_, cy_) + Out(a_) * (Bow - Hug);
            if (q < W) { a = 0; p = new Vector2(X0 + q, Skin); mid = p + new Vector2(0, -Hug); return p; } q -= W; if (q < Q) { a = 90 * q / Q; mid = Mid(X1, Y1, a); return Corner(X1, Y1, a); } q -= Q;
            if (q < H) { a = 90; p = new Vector2(ER, Y1 - q); mid = p + new Vector2(-Hug, 0); return p; } q -= H; if (q < Q) { a = 90 + 90 * q / Q; mid = Mid(X1, Y0, a); return Corner(X1, Y0, a); } q -= Q;
            if (q < W) { a = 180; p = new Vector2(X1 - q, top); mid = p + new Vector2(0, Hug); return p; } q -= W; if (q < Q) { a = 180 + 90 * q / Q; mid = Mid(X0, Y0, a); return Corner(X0, Y0, a); } q -= Q;
            if (q < H) { a = 270; p = new Vector2(EL, Y0 + q); mid = p + new Vector2(Hug, 0); return p; } q -= H; a = 270 + 90 * q / Q; mid = Mid(X0, Y1, a); return Corner(X0, Y1, a);
        }
        bool Up => run && Abs(Mathf.DeltaAngle(ra, 180)) < 20; bool Down => run && !fly && Abs(Mathf.DeltaAngle(ra, 0)) < 20;

        void BuildCrawl()
        {
            runT = Kit.Node("crawl", g.actors); for (int i = 0; i < 8; i++) { bool far = i >= 4; var l = Thread(g.actors, Art.Actor + (far ? 1 : 5)); l.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.45f, .62f), new Keyframe(1, .34f)); if (far) l.startColor = l.endColor = new Color(.6f, .58f, .75f); legs.Add(new Leg { l = l, tip = Art.Put(g.actors, A_ + "spike", Art.Actor + (far ? 1 : 6)), far = far, off = (far ? new[] { 84f, 26, -36, -92 } : new[] { 104f, 48, -14, -72 })[i % 4] }); }
            crawl = Art.Put(runT, A_ + "crawl", Art.Actor + 3); headT = Kit.Node("head", g.actors); rHalo = Art.Put(headT, A_ + "halo.glow", Art.Actor + 2, default, .3f, 0, false); rHalo.transform.localPosition = new Vector3(0, 1.6f, 0); rCrown = Art.Put(headT, A_ + "crown", Art.Actor + 7); rCrown.transform.localPosition = new Vector3(.24f, 1.02f, 0); rCrown.transform.localRotation = Rot(-10); rMask = Art.Put(headT, A_ + "mask", Art.Actor + 8); rMaskB = Art.Put(headT, A_ + "maskb", Art.Actor + 8); rLook = Art.Put(headT, A_ + "look.glow", Art.Actor + 9, default, 1, 0, false); rBig = Art.Put(headT, A_ + "big.glow", Art.Actor + 9, new Vector2(.24f, .16f), 1, 0, false); ShowCrawl(false);
        }
        void ShowCrawl(bool on) { if (runT.gameObject.activeSelf == on) return; runT.gameObject.SetActive(on); headT.gameObject.SetActive(on); foreach (var l in legs) { l.l.enabled = l.tip.enabled = on; } }
        void KillCrawl() { foreach (var l in legs) { if (l.l) Kit.Kill(l.l.gameObject); if (l.tip) Kit.Kill(l.tip.gameObject); } legs.Clear(); if (runT) Kit.Kill(runT.gameObject); if (headT) Kit.Kill(headT.gameObject); }
        void Plant() { foreach (var l in legs) { l.foot = l.to = l.from = Edge(s + rdir * l.off, out _, out _); l.t = 1; } }

        void StepCrawl(float dt)
        {
            sCrouch += (crouch - sCrouch) * (1 - Mathf.Exp(-dt * 16)); if (!run) return;
            if (falling)
            {   // knocked off: legs in the air, down it comes
                rv.y += 2600 * dt; rp += rv * dt; ra = Mathf.MoveTowardsAngle(ra, 0, 620 * dt); if (rp.y > Skin - Hug) { falling = fly = false; s = OnFloor(rp.x); Edge(s, out ra, out rp); rv = default; Plant(); Sfx("splash", 1.3f); Sfx("slam", .8f); Shake(6, .25f); Splat(rp.x, Skin, 16, 420); crestT = .5f; crestX = rp.x; }
            }
            else if (!fly)
            {
                float want = sLeft > 0 ? Min(sTop, Mathf.Sqrt(2 * 5200 * sLeft) + 40) * speedMul : 0; sv = Mathf.MoveTowards(sv, want, 5200 * dt); float d = Min(sv * dt, Max(sLeft, 0)); if (sLeft > 0) sLeft -= d; if (sLeft < 1) sLeft = 0; s = Mathf.Repeat(s + rdir * d, Round); Edge(s, out float a, out var m); ra = a; rp = m + Out(a) * sCrouch * 16;
                if (drip > 0 && Up && mode == "fight" && Abs(rp.x - dripWay) > drip) { dripWay = rp.x; DripAt(rp.x, .5f); }
            }
            x = rp.x - w / 2; y = rp.y - h / 2; facing = (Abs(Mathf.DeltaAngle(ra, 180)) < 90 ? -rdir : rdir);
        }
        IEnumerable<Box> CrawlBoxes()
        {
            var f = Out(ra); var al = new Vector2(f.y, -f.x) * rdir; foreach (float k in new[] { -70f, -34, 4, 42 }) { var p = rp + al * k; yield return new Box(p.x - 21, p.y - 21, 42, 42); } yield return new Box(headAt.x - 19, headAt.y - 32, 38, 64);
        }
        Vector2 headAt;

        // ---------------------------------------------------------------- words
        IEnumerator Go(float goal, float speed, int way = 0) { goal = Mathf.Repeat(goal, Round); float r = Mathf.Repeat(goal - s, Round), l = Round - r; rdir = way != 0 ? way : r < l ? 1 : -1; sLeft = rdir > 0 ? r : l; if (sLeft > Round - 30) sLeft = 0; sTop = speed; stare = 0; while (sLeft > 0 && run && !fly) yield return null; }
        /// Along the ceiling until it is over Bead (or tired of trying).
        IEnumerator Shadow(float speed, float sec = 1.7f, float aside = 0) { for (float t = 0; t < sec; t += 1 / 60f) { float to = OnCeil(In(bead.cx + aside, 120)), d = to - s; if (Abs(d) < 46) break; rdir = d > 0 ? 1 : -1; sLeft = Abs(d); sTop = speed; yield return null; } sLeft = Min(sLeft, 30); }
        /// Out of the tall shape and onto its legs, wherever it stands.
        IEnumerator Loose()
        {
            open = swing = false; if (run) yield break; if (!under) { Sfx("splash", .8f, 1.1f); float m0 = melt, s0 = stretch, l0 = lean; yield return During(.26f, k => { melt = Lerp(m0, 1, k); stretch = Lerp(s0, 0, k); lean = Lerp(l0, 0, k); armF = armB = 0; }); } else x = In(underX, w / 2) - w / 2;
            s = hang ? OnCeil(cx) : OnFloor(cx); rdir = hang == bead.cx < cx ? 1 : -1; under = false; run = true; hang = false; feet = 0; fly = falling = false; sv = sLeft = 0; crouch = 0; hittable = harmful = mode == "fight"; Edge(s, out ra, out rp); Plant(); Splat(rp.x, Up ? top + 6 : Skin - 4, 10, 300); Sfx("rustle", 1, .8f); yield return During(.16f, k => grow = k);
        }
        /// Off its legs and up (or, from the ceiling, down) to its full height.
        IEnumerator Tower()
        {
            if (!run) yield break; bool up = Up; Sfx("splash", 1, .9f); yield return During(.12f, k => grow = 1 - k); hang = up; feet = up ? 180 : 0; feetRate = 9999; x = In(rp.x, w / 2) - w / 2; y = up ? top : GY - h; run = false; melt = sMelt = 1; stretch = sStretch = lean = sLean = 0; Jumped(); FacePlayer(); Splat(cx, up ? top + 8 : Skin - 4, 14, 380); yield return During(.3f, k => { melt = 1 - k; stretch = Sin(k * PI) * .35f; }); melt = stretch = 0;
        }
        /// Tall, on the floor, about `off` px from Bead on the side it is on.
        IEnumerator Near(float off, float speed = 1000)
        {
            float X = In(bead.cx + (cx < bead.cx ? -off : off), 110); if (!run && !hang && !under && Abs(cx - X) < 130) yield break; yield return Loose(); if (!Down) { yield return Go(OnFloor(rp.x > arena.x + arena.w / 2 ? ER - 120 : EL + 120), speed); X = In(bead.cx + (rp.x < bead.cx ? -off : off), 110); } if ((X - rp.x) * (bead.cx - rp.x) > 0 && Abs(X - rp.x) > Abs(bead.cx - rp.x)) X = In(bead.cx + (rp.x < bead.cx ? -off : off), 110); yield return Go(OnFloor(X), speed); yield return Tower();
        }
        /// Straight at Bead and through, from wherever it hangs, down to the floor.
        IEnumerator Pounce(float wait_)
        {
            crouch = 1; tele = wait_; stare = 1; Sfx("charge", .8f, 1.3f); Vector2 a = rp, b_ = bead.cy > rp.y + 60 ? new Vector2(rp.x + (bead.cx - rp.x) * (Skin - Hug - rp.y) / (bead.cy - rp.y), Skin - Hug) : new Vector2(bead.cx, Skin - Hug); b_.x = In(b_.x, 80); WarnLine(a.x, a.y, b_.x, b_.y, 64, wait_); yield return wait_; Sfx("leap", 1, .7f); Sfx("whip", .8f, .7f); fly = true; crouch = 0; float T = Max(.14f, Hypot(b_.x - a.x, b_.y - a.y) / 1650), a0 = ra; rdir = b_.x > a.x ? 1 : -1; rv = (b_ - a) / T; yield return During(T, k => { rp = Vector2.Lerp(a, b_, k); ra = Mathf.LerpAngle(a0, 0, Ease(0, .8f, k)); });
            fly = false; rv = default; s = OnFloor(rp.x); Edge(s, out ra, out rp); Plant(); Sfx("slam", 1.1f); Shake(7, .25f); Splat(rp.x, Skin, 16, 440); fx.Dust(rp.x, Skin, 8, look.dust, 220); crestT = .4f; crestX = rp.x; sCrouch = 1.6f;
        }
        /// From the floor straight up to the ceiling, a little to one side.
        IEnumerator Spring(float X)
        {
            crouch = 1; yield return .12f; crouch = 0; Sfx("leap", .9f, 1.1f); X = In(X, 110); Vector2 a = rp, b_ = new Vector2(X, top + Hug); float a0 = ra; fly = true; rdir = X > a.x ? -1 : 1; rv = (b_ - a) / .3f; swing = false; yield return During(.3f, k => { rp = Vector2.Lerp(a, b_, Ease(0, 1, k)); ra = a0 + (rdir > 0 ? 180 : -180) * Ease(.1f, 1, k); }); fly = false; rv = default; s = OnCeil(X); Edge(s, out ra, out rp); Plant(); Sfx("land", .8f, .8f); Splat(rp.x, top + 6, 8, 240);
        }
        void Fall() { if (hang) { hang = false; feet = 0; run = true; grow = 1; ra = 180; rp = new Vector2(cx, top + Hug + 60); Plant(); } if (!run || Down && !fly) return; fly = falling = true; crouch = sLeft = sv = 0; rv = new Vector2(0, -120); }
        IEnumerator Landed() { Fall(); while (falling) yield return null; if (run) { grow = 0; run = false; x = In(rp.x, w / 2) - w / 2; y = GY - h; melt = sMelt = .8f; Jumped(); } }

        // ---------------------------------------------------------------- the drawing
        void DrawCrawl(float dt)
        {
            bool on = run && grow > .03f; ShowCrawl(on); if (!on) return; var f = Out(ra); var al = new Vector2(f.y, -f.x) * rdir; float gait = Min(1, sv / 500), z = RS * (.25f + .75f * grow); Vector2 p = rp - f * (Sin(anim * 26) * 3 * gait + Sin(anim * 2.3f) * 2);
            runT.position = U.W(p.x, p.y); runT.localRotation = Rot(ra + (fly ? 0 : Sin(anim * 13) * 2.5f * gait)); float sq = 1 + (fly ? .16f : 0) - sCrouch * .06f; runT.localScale = new Vector3((rdir > 0 ? -1 : 1) * z * sq, z * (1 - sCrouch * .1f) / (fly ? 1.1f : 1), 1); crawl.color = veiled ? new Color(.16f, .15f, .24f) : Color.white; crawl.sharedMaterial = flashT > 0 ? Art.Flash : Art.Lit;
            // the head does not turn over with the rest: the mask is always level, and always looking
            float side = bead.cx < p.x ? 1 : -1; var nk = p + al * (92 * (.5f + .5f * grow)) - f * (4 + stare * 12) + new Vector2(Sin(anim * 1.7f) * 2, 10 + Sin(anim * 2.2f) * 3); if (Down) nk.y -= 12; headAt = nk; headT.position = U.W(nk.x, nk.y); float tilt = stare > .5f ? Sin(anim * 1.3f) * 4 + 16 * side : Mathf.Clamp(-rdir * (Up ? -1 : 1) * gait * 8, -10, 10); headT.localRotation = Quaternion.Slerp(headT.localRotation, Rot(tilt), 1 - Mathf.Exp(-dt * 14)); headT.localScale = new Vector3(side, 1, 1) * (.66f * (.3f + .7f * grow));
            bool torn = phase > 2 || mode == "dying"; rMask.enabled = !torn; rMaskB.enabled = rBig.enabled = torn; rLook.enabled = !torn; rLook.color = Color.white.A(tele > 0 || stare > .5f ? 1 : .85f); var mk = veiled ? new Color(.3f, .3f, .42f) : Color.white; rMask.color = rMaskB.color = rCrown.color = mk; rHalo.color = Color.white.A(veiled ? .35f : tele > 0 ? .9f : .5f);
            foreach (var l in legs)
            {
                Vector2 hip = p + al * l.off * .5f + f * 4;
                if (fly) { var q = p + al * (l.off * 1.25f) + f * (44 + (l.far ? 10 : 0)) - rv * .035f; if (falling) q += new Vector2(Sin(anim * 24 + l.off) * 16, -30 + Cos(anim * 21 + l.off) * 14); l.foot = Vector2.Lerp(l.foot, q, 1 - Mathf.Exp(-dt * 26)); l.t = 1; }
                else
                {
                    float at = s + rdir * (l.off + Min(40, sv * .035f)); var q = Edge(at, out _, out _); float far = (q - l.foot).magnitude; if (far > 260) { l.foot = l.to = q; l.t = 1; }
                    if (l.t >= 1 && far > (gait > .1f ? 40 + (l.far ? 14 : 0) : 26)) { l.from = l.foot; l.to = Edge(at + rdir * 34 * gait, out _, out _); l.t = 0; }
                    if (l.t < 1) { l.t = Min(1, l.t + dt / (.13f / (1 + sv / 420))); float e = l.t * l.t * (3 - 2 * l.t); l.foot = Vector2.Lerp(l.from, l.to, e) - f * Sin(e * PI) * 24; if (l.t >= 1 && (tapT <= 0)) { tapT = .055f; Sfx("tick", .5f, .55f + Rnd() * .25f); if (Rnd() < .4f) fx.Bits(l.foot.x, l.foot.y, 1, Lilac, 120, -1.57f, 2, .1f); } }
                }
                var F = Vector2.Lerp(hip, l.foot, grow); var d = F - hip; var knee = (hip + F) / 2 - f * (62 + sCrouch * 16 + (l.far ? 10 : 0)) * grow + al * Mathf.Sign(l.off) * 16; var c = knee * 2 - (hip + F) / 2; var end = (F - c).normalized; var wrist = F - end * 30 * grow;
                for (int i = 0; i < lp.Length; i++) { float u = i / (lp.Length - 1f); var v = Vector2.Lerp(Vector2.Lerp(hip, c, u), Vector2.Lerp(c, wrist, u), u); lp[i] = U.W(v.x, v.y); } l.l.SetPositions(lp); l.l.widthMultiplier = .86f * grow; l.tip.transform.position = U.W(wrist.x, wrist.y); l.tip.transform.localRotation = Rot(Atan2(-end.y, end.x) * Mathf.Rad2Deg - 90); l.tip.transform.localScale = Vector3.one * .72f * grow; l.tip.color = l.far || veiled ? new Color(.6f, .58f, .75f) : Color.white;
            }
        }
    }
}
