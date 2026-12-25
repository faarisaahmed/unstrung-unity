using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What the Knots on Bead's string do. Each one changes a habit rather than a number: where to stand, when to wait, what to do after a blow.
    public partial class Bead
    {
        // ================================================================= the bookkeeping they share
        float edge = 1; bool answered, bonked; Room knotRoom; Save knotSave; int seenN; bool wasDash; Vector2 dashFrom; int dashWay = 1;
        /// How much harder this swing lands, settled the moment it is thrown.
        float KnotEdge()
        {
            float e = 1; if (K["running"]) { if (clock - runAt > 3) { run = 0; runDir = default; } if (Turned) e += .15f * Mathf.Min(run + 1, 4); }
            if (hitched && K["hitch"]) e *= 2.5f; if (woven == 2 && K["weave"]) e *= 1.6f; if (K["brittle"]) e *= 1.5f; return Mathf.Min(e, 3.2f);
        }
        bool Turned => runDir != default && dir != runDir;
        Mob Nearest(float X, float Y, float r, Func<Mob, bool> also = null)
        {
            Mob best = null; foreach (var e in g.ents) if (e is Mob q && !q.dead && q.hittable && (also == null || also(q))) { float d = Vector2.Distance(new Vector2(X, Y), Close(q, X, Y)); if (d < r) { r = d; best = q; } } return best;
        }
        static Vector2 Close(Mob q, float X, float Y) => new Vector2(Mathf.Clamp(X, q.x, q.x + q.w), Mathf.Clamp(Y, q.y, q.y + q.h));
        static bool Touches(Mob q, Box b) { foreach (var h in q.Target()) if (h.Hits(b)) return true; return false; }
        static bool Crosses(Mob q, Vector2 a, Vector2 b) { int n = Mathf.Max(1, (int)(Vector2.Distance(a, b) / 14)); foreach (var h in q.Target()) for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); if (p.x > h.x && p.x < h.x + h.w && p.y > h.y && p.y < h.y + h.h) return true; } return false; }
        void Prick(Mob q, float dmg) { if (!q.dead) q.Hurt(Mathf.Max(1, Mathf.Round(dmg)), q.cx < cx ? -1 : 1, "knot"); }
        /// Nothing left near to fight, so nothing left to lose.
        bool Calm => !g.arenaLock && !g.FoeNear(cx, cy, 600);
        bool Fighting => !g.Busy && !locked && Nearest(cx, cy, 1200) != null;

        /// White thread, strung between two points for a while: Tripline, Cat's Cradle, and the lash of an Overfull Spool.
        class Strand { public Vector2 a, b; public float t, life; public bool cuts, catches; public LineRenderer l; public readonly HashSet<Mob> cut = new HashSet<Mob>(); }
        readonly List<Strand> strands = new List<Strand>();
        LineRenderer White(float width, int order) { var l = Art.Thread(root.parent, width, order); l.sharedMaterial = Art.TexMat("thread/white"); return l; }
        Strand String(Vector2 a, Vector2 b, float life, bool red = false) { var s = new Strand { a = a, b = b, life = life, l = red ? Art.Thread(root.parent, .06f, Art.Hero - 3) : White(.055f, Art.Hero - 3) }; s.l.positionCount = 9; strands.Add(s); return s; }
        void Snip(Strand s) { strands.Remove(s); if (s.l) Kit.Kill(s.l.gameObject); }
        void Strands(float dt)
        {
            for (int i = strands.Count - 1; i >= 0; i--)
            {
                var s = strands[i]; s.t += dt; if (s.t > s.life) { Snip(s); continue; }
                if (s.cuts) foreach (var e in g.ents) if (e is Mob q && !q.dead && q.hittable && !s.cut.Contains(q) && Crosses(q, s.a, s.b)) { s.cut.Add(q); var at = Close(q, (s.a.x + s.b.x) / 2, (s.a.y + s.b.y) / 2); Prick(q, Bonk * .9f); g.fx.Slash(at.x, at.y, Mathf.Atan2(s.b.y - s.a.y, s.b.x - s.a.x), 90, Palette.Bone, .16f); g.snd.Play("slash", .7f, 1.3f); }
                if (s.catches && s.t > .12f) foreach (var e in g.ents) if (e is Shot q && !q.dead && q.harmful && !q.stuck && !q.o.Area && Near(q.Rect(), s.a, s.b)) { q.Die(true); g.snd.Play("parry", .6f, 1.3f); g.fx.Ring(q.cx, q.cy, 4, 34, .22f, Palette.Bone); Snip(s); break; }
            }
        }
        static bool Near(Box h, Vector2 a, Vector2 b) { for (int i = 0; i <= 8; i++) { var p = Vector2.Lerp(a, b, i / 8f); if (p.x > h.x - 7 && p.x < h.x + h.w + 7 && p.y > h.y - 7 && p.y < h.y + h.h + 7) return true; } return false; }

        // ================================================================= Running Stitch, Tailor's Shears, Slip Knot, Basting Stitch
        int run; float runAt = -9; Vector2Int runDir; Mob cutFoe; int cutSide; float cutT; Mob noosed; float nooseT; Mob basted; float basteT; readonly object basteId = new object();
        /// The swing has landed on this foe.
        public void Struck(Mob q)
        {
            bonked = true;
            if (K["shears"])
            {
                int side = cx < q.cx ? -1 : 1; if (q == cutFoe && side != cutSide && cutT > 0) { cutFoe = null; Prick(q, Bonk * 2); var p = Close(q, cx, cy); g.fx.Slash(p.x, p.y, .7f, 170, Palette.Bone, .24f); g.fx.Slash(p.x, p.y, -.7f, 170, Palette.Bone, .24f, true); g.fx.Spark(p.x, p.y, 12, Palette.Steel, 420); g.snd.Play("slash", 1.2f, .8f); g.HitStop(.07f); }
                else if (q != cutFoe || side != cutSide) { cutFoe = q; cutSide = side; cutT = 3; } else cutT = 3;
            }
            if (K["noose"])
            {
                if (noosed == q && nooseT > .7f) { float k = Mathf.Clamp01((nooseT - .7f) / 3.3f); noosed = null; Prick(q, Bonk * Mathf.Lerp(.6f, 3, k)); var p = Close(q, cx, cy); g.fx.Ring(q.cx, q.cy, 40 + 50 * k, 6, .2f, Palette.Red); g.fx.Bits(p.x, p.y, 5 + (int)(8 * k), Palette.Red, 300); g.snd.Play("whip", .7f + k * .5f, 1.1f - k * .3f); if (k > .8f) { g.HitStop(.08f); g.cam.AddTrauma(.2f); } }
                else if (noosed == null && finisher && !q.dead) { noosed = q; nooseT = 0; }
            }
            if (K["baste"])
            {
                if (basted == q && basteT > 0 && dir.y <= 0) { basted = null; Prick(q, Bonk * 1.4f); g.fx.Bits(q.cx, q.y + q.h, 8, Palette.Bone, 280); g.snd.Play("whip", .6f, 1.4f); }
                else if (dir.y > 0 && !q.dead && q.HitAgo(basteId, 4)) { basted = q; basteT = q.IsBoss ? 2 : 1.3f; if (q is Foe f) { f.vx = 0; f.vy = f.air ? 240 : 0; f.stunT = Mathf.Max(f.stunT, 1.3f); } g.snd.Play("clink", .7f, 1.3f); }
            }
            if (heated > .8f && K["ember"]) { heated = 0; burning = q; burnN = 6; burnT = .3f; q.burnT = 0; g.snd.Play("burst", .5f, 1.2f); g.fx.Ring(q.cx, q.cy, 6, 60, .3f, Palette.Candle); g.fx.Spark(q.cx, q.cy, 14, Palette.Candle, 260); }
        }
        /// Once for every swing that found a foe.
        void Sewn()
        {
            if (K["running"]) { run = Turned ? Mathf.Min(run + 1, 4) : 0; runDir = dir; runAt = clock; }
            if (hitched) { hitched = false; g.snd.Play("hook", .8f, .8f); g.fx.Ring(cx + dir.x * 40, cy + dir.y * 40, 60, 8, .2f, Palette.Bone); g.fx.Spark(cx + dir.x * 40, cy + dir.y * 40, 14, Palette.Bone, 460); g.cam.AddTrauma(.2f); } woven = 1;
            if (K["brittle"]) { if (clock - snapAt > 2) snapN = 0; snapAt = clock; if (++snapN >= 8) { snapN = 0; snapT = 1.2f; atkCd = 1.2f; g.snd.Play("whip", 1, .7f); g.fx.Bits(cx, cy, 14, Palette.Red, 320); g.fx.Text(cx, cy - 34, "Snap!", Palette.Red); } }
            if (tackN > 0 && --tackN == 0) { S.spin = Mathf.Min(S.maxSpin, S.spin + 12); g.snd.Play("mend", .8f, 1.2f); g.fx.Ring(cx, cy, 6, 50, .3f, Palette.Bone); }
            if (hangN > 0 && --hangN == 0) { hangCd = 12; g.snd.Play("mend"); g.fx.Ring(cx, cy, 6, 60, .35f, Palette.Candle); g.fx.Text(cx, cy - 34, "Held on", Palette.Candle); }
            if (K["crown"] && ++lint >= 10) { lint = 0; g.Add(new LintBall(g, cx, m.b.y - 6, m.facing, Bonk * 3)); g.snd.Play("rustle", 1, .8f); g.fx.Fluff(cx, m.b.y, 8, Palette.Cotton, 160); }
            Spill(9);
        }

        // ================================================================= Double Hitch, A Stitch in Time (both paid by a Snag)
        bool hitched; static float lag, paceWas; float lagCd;
        void KnotSnag()
        {
            if (K["hitch"]) hitched = true; if (K["intime"] && lagCd <= 0) { if (lag <= 0) paceWas = Game.Pace; lag = 1.4f; lagCd = 7; Game.Pace = paceWas * .45f; g.snd.Play("cometCharge", .6f, .6f); g.fx.Ring(cx, cy, 10, 420, .7f, Palette.Moon); }
        }
        void Unlag() { if (lag > 0) Game.Pace = paceWas; lag = 0; }

        // ================================================================= Second Verse, Offcuts, Over and Under
        int woven; readonly List<(float t, Vector2 at, int f, string k, float mul)> verses = new List<(float, Vector2, int, string, float)>();
        float Verse(string k) { float mul = K["weave"] && woven == 1 ? 1.4f : 1; woven = 2; if (K["verse"]) { verses.Add((1, new Vector2(cx, cy), m.facing, k, mul * .6f)); g.fx.Ring(cx, cy, 50, 8, .3f, Palette.Moon); } return mul; }
        Action<Mob> Offcut() { if (!K["offcuts"]) return null; bool done = false; return q => { if (done) return; done = true; g.Add(new Scrap(g, "offcut", q.cx, q.cy, U.Rand(-60, 60), -260, 5, () => { S.spin = Mathf.Min(S.maxSpin, S.spin + 16); g.snd.Play("glint", .8f, .8f); g.fx.Spark(cx, cy, 8, Palette.Red, 220); })); }; }

        // ================================================================= Hair's Breadth, Overfull Spool
        readonly HashSet<Ent> grazed = new HashSet<Ent>(); float nearT, nearCd, over;
        void Graze(float dt)
        {
            nearCd -= dt; if (nearT > 0) { if ((nearT -= dt) <= 0 && clock - hurtT > .3f) { S.spin = Mathf.Min(S.maxSpin, S.spin + 8); g.snd.Play("rustle", .6f, 1.6f); g.fx.Ring(cx, cy, 14, 34, .22f, Palette.Moon); g.fx.Fluff(cx, cy, 4, Palette.Moon, 120, 0, 6.28f, .16f, .35f); } return; }
            if (nearCd > 0 || invuln > 0) return; var h = Hurtbox; var wide = new Box(h.x - 22, h.y - 22, h.w + 44, h.h + 44);
            foreach (var e in g.ents)
            {
                if (e.dead || !e.Harmful) continue; bool shot = e is Shot; if (shot && (grazed.Contains(e) || ((Shot)e).stuck) || e is Foe f && !f.Striking) continue; bool by = false, on = false; IEnumerable<Box> hit = e is Boss b ? b.hits : shot || e is Foe ? e.HitBoxes() : null; if (hit == null) continue;
                foreach (var q in hit) { by |= q.Hits(wide); on |= q.Hits(h); } if (!by || on) continue; if (shot) { if (grazed.Count > 200) grazed.Clear(); grazed.Add(e); } nearT = .16f; nearCd = shot ? .4f : 1.5f; return;
            }
        }
        /// Spin there is no room for.
        void Spill(float n)
        {
            if (!K["overfull"] || S.spin < S.maxSpin) return; over = Mathf.Min(over + n, 40); if (over < 40) return; var q = Nearest(cx, cy, 240); if (q == null) return; over = 0; var p = Close(q, cx, cy); String(new Vector2(cx, cy), p, .16f, true); Prick(q, Bonk); g.fx.Spark(p.x, p.y, 8, Palette.Red, 300); g.snd.Play("whip", .6f, 1.3f);
        }

        // ================================================================= what a hurt sets off
        int tackN; float tackT; int tackCoats; int hangN; float hangT, hangCd, patchCd; Scrap button; int streak;
        /// How many Coats really go, now.
        int Paid(int dmg, bool pins) { if (!K["hang"] || pins || hangN > 0 || hangCd > 0) return dmg; hangN = 6; hangT = 7; return dmg - 1; }
        void KnotHurt(float fromX, bool pins)
        {
            int away = cx < fromX ? -1 : 1; if (loose > .06f) { g.fx.Bits(cx, cy + 10, 8, Palette.Red, 220, 1.57f, 2); g.snd.Play("slash", .5f, 1.5f); } loose = 0; if (K["streak"] && streak > 2) g.fx.Text(cx, cy - 46, "Streak cut", Palette.Bone); streak = 0; rollT = 0; run = 0; heated = 0; lint = Mathf.Max(0, lint - 3); if (S.hp <= 0) return;
            if (K["patch"] && !pins && patchCd <= 0) { patchCd = 20; g.Add(new Scrap(g, "patch", cx, cy - 8, -away * 230, -430, 3.6f, () => { if (S.hp < S.maxHp) S.hp++; g.hud.Coats(1); g.snd.Play("mend"); g.fx.Ring(cx, cy, 6, 60, .4f, Palette.Candle); })); }
            if (K["popped"] && (button == null || button.dead)) { button = new Scrap(g, "button", cx, cy - 8, away * 260, -360, 8, null); g.Add(button); }
        }
        /// Throw something at a foe, or along `a` if there is none; clear of the floor, and level when level will do.
        void Send(float X, float Y, Mob at, float a, float v, Opt o)
        {
            for (int i = 0; i < 8 && g.room.Blocked(X - o.r, Y - o.r, o.r * 2, o.r * 2 + 2); i++) Y -= 3; if (at != null) { var p = Close(at, X, Y); a = Mathf.Atan2(p.y - Y, at.cx - X); } g.Add(new Shot(g, X, Y, Mathf.Cos(a) * v, Mathf.Sin(a) * v, o));
        }
        /// A button struck: off it goes at whoever is that way.
        public void Flick(Scrap s)
        {
            float a = Mathf.Atan2(dir.y, dir.x), v = 980; var q = Nearest(s.cx, s.cy, 900, f => (f.cx - s.cx) * dir.x + (f.cy - s.cy) * dir.y > 0); Send(s.cx, s.cy, dir.y > 0 ? null : q, a, v, new Opt { friendly = true, dmg = Mathf.Round(Bonk * 4), art = "knotfx/button", r = 10, life = 1.6f, bounce = 2 }); g.snd.Play("bonkWall", .8f, 1.3f); g.fx.Ring(s.cx, s.cy, 4, 50, .22f, Palette.Bone); g.HitStop(.05f);
        }
        /// A foe is beaten. Unbroken Thread counts them.
        public void Felled() { if (!K["streak"]) return; streak++; if (streak == 5 || streak == 10) g.fx.Text(cx, cy - 40, streak + " unbroken", Palette.Gold); }
        void Coats(float dt)
        {
            hangCd -= dt; patchCd -= dt;
            if (tackN > 0) { if (Calm) tackN = 0; else if (Fighting && (tackT -= dt) <= 0) { tackN = 0; int lose = Mathf.Min(tackCoats, S.hp - 1); if (lose > 0) { S.hp -= lose; g.hud.Coats(-1); g.snd.Play("rustle", 1, .7f); g.fx.Bits(cx, cy, 8, Palette.Bone, 200); } } if (tackN == 0) tackCoats = 0; }
            if (hangN > 0) { if (!K["hang"] || Calm) { hangN = 0; hangCd = 12; } else if (Fighting && (hangT -= dt) <= 0) { hangN = 0; hangCd = 12; S.hp--; g.hud.Coats(-1); flash = 1; g.snd.Play("hurt", .7f); g.fx.Bits(cx, cy, 10, Palette.Red, 260); if (S.hp <= 0) { S.hp = 0; Die(); } } }
        }

        // ================================================================= Kiss It Better, Tacked Coat
        bool kissed; bool Kiss => K["kiss"] && !kissed && S.hp == 1; float BuffCost => Kiss ? 0 : K.mendCost;
        int Buffed() { if (Kiss) { kissed = true; g.fx.Text(cx, cy - 34, "There, there", Palette.Candle); return 3; } if (K["tack"]) { tackN = Mathf.Min(8, tackN + 4); tackT = 8; tackCoats += K.mendAmount; } return K.mendAmount; }

        // ================================================================= moving about: Loose End, Gathering Speed, Ember, Itchy Feet, Fishing Weight, Elastic, Tripline
        float loose, rollT, heated, burnT; int rollWay, burnN; Mob burning; float snapT, snapAt; int snapN, lint; float springT; bool springing, sprung; Vector2 tug; float tugT;
        float Haste => K["gather"] ? 1 + .3f * Mathf.Clamp01(rollT / 2.5f) : 1;
        void KnotDash(float v)
        {
            sprung = springing; springing = false; dashFrom = new Vector2(cx, cy); dashWay = v > 0 ? 1 : -1; if (sprung) { g.snd.Play("whip", .8f, 1.3f); String(dashFrom, dashFrom + new Vector2(dashWay * 128, 0), .22f, true); }
            if (K["stray"]) { if (strays.Count >= 3) Lose(strays[0]); var s = new Stray { b = new Box(cx - 7, cy - 7, 14, 14), pic = Art.Put(root.parent, "knotfx/bead", Art.Hero - 2) }; strays.Add(s); }
        }
        /// Elastic: a second press right after a dash springs back the way it came. No safer than any other dash.
        void Spring(ref MoveInput i, float dt)
        {
            springT -= dt; if (!K["elastic"]) return; if (i.dashP && (m.dashing || sinceDash < .3f) && !sprung) springT = .25f; if (springT <= 0 || m.dashing || sprung || m.mode != BeadMotor.Mode.Normal) return;
            springT = 0; springing = true; m.dashCd = 0; m.airDashes = Mathf.Max(1, m.airDashes); m.clinging = false; m.facing = -dashWay; i.x = -dashWay; i.dashP = i.dash = true;
        }
        void KnotLand(float v)
        {
            if (!K["noKnock"] || v < 640) return; g.Add(new Shot(g, cx, m.b.y + m.b.h, 0, 0, new Opt { friendly = true, dmg = Mathf.Round(Bonk * .9f), art = "none", life = .1f, r = 0, boxW = 170, boxH = 46, boxY = -40 })); g.fx.Ring(cx, m.b.y + m.b.h, 8, 90, .3f, Palette.Steel); g.fx.Dust(cx, m.b.y + m.b.h, 12, g.look.top, 240); g.cam.AddTrauma(.22f); g.snd.Play("pound", .5f, 1.2f);
        }
        void Charms(float dt)
        {
            if (knotSave != S) { knotSave = S; knotRoom = null; seenN = S.seen.Count; kissed = false; } if (knotRoom != g.room) { bool first = knotRoom != null && S.seen.Count > seenN; seenN = S.seen.Count; Untie(); knotRoom = g.room; if (first && K["newground"]) { S.spin = S.maxSpin; if (!Full) { S.hp++; g.hud.Coats(1); } g.snd.Play("mend", .7f, 1.3f); g.fx.Ring(cx, cy, 6, 70, .5f, Palette.Moon); } }
            loose = K["loose"] ? Mathf.Min(.35f, loose + dt * .35f / 22) : 0; K.reach = 1 + loose; K.glintMul = K["streak"] ? 1 + .15f * Mathf.Min(streak, 10) : 1;
            int way = m.vx > 0 ? 1 : -1; bool going = Mathf.Abs(m.vx) > BeadMotor.RunSpeed * .6f && !m.dashing; if (going && way == rollWay) rollT += dt; else if (!m.dashing) { rollT = Mathf.Max(0, rollT - dt * 6); if (going && rollT <= 0) rollWay = way; } if (K["gather"] && rollT > 1.4f && U.Chance(26)) g.fx.Fluff(cx - way * 8, cy + 4, 1, Palette.Moon, 60, way > 0 ? Mathf.PI : 0, .5f, .24f, .35f);
            if (K["ember"]) { heated = Rolling ? Mathf.Min(1.2f, heated + dt) : heated > .8f ? heated : Mathf.Max(0, heated - dt * 2); if (heated > .8f && U.Chance(34)) g.fx.Spark(cx + U.Rand(-9, 9), cy + 4, 1, Palette.Candle, 70, -1.57f, .8f, .12f, .4f); }
            if (burnN > 0 && (burnT -= dt) <= 0) { burnT = .4f; burnN--; if (burning == null || burning.dead) burnN = 0; else { if (burning.hittable) burning.Hurt(Mathf.Max(1, Mathf.Round(Bonk * .3f)), 0, "burn"); g.fx.Spark(U.Rand(burning.x, burning.x + burning.w), U.Rand(burning.y, burning.y + burning.h), 8, Palette.Candle, 90, -1.57f, .8f, .16f, .5f); } }
            if (K["noKnock"] && !m.grounded && m.vy > 60 && !m.gliding && !m.inWater && !m.clinging && m.mode == BeadMotor.Mode.Normal) m.vy = Mathf.Min(m.vy + 1100 * dt, 780);
            if (wasDash && !m.dashing && K["trip"]) { var to = new Vector2(cx, cy); if (Vector2.Distance(dashFrom, to) > 50) String(dashFrom, to, 1.3f).cuts = true; } wasDash = m.dashing;
            if (lag > 0) { lag -= dt; if (U.Chance(5)) g.fx.Ring(cx, cy, 30, 200, .5f, Palette.Moon.A(.5f)); if (lag <= 0) { lag = 1e-3f; Unlag(); } } lagCd -= dt; snapT -= dt; cutT -= dt; if (cutT <= 0 || cutFoe != null && cutFoe.dead) cutFoe = null; nooseT += dt; if (noosed != null && (noosed.dead || nooseT > 9)) noosed = null; basteT -= dt; if (basteT <= 0 || basted != null && basted.dead) basted = null;
            if (atkT > .1f && !answered) { answered = true; if (!bonked && !terrainHit && K["cradle"]) Cradle(); }
            for (int i = verses.Count - 1; i >= 0; i--) { var v = verses[i]; v.t -= dt; if (v.t <= 0) { verses.RemoveAt(i); Sing(v.k, v.at, v.f, v.mul); g.fx.Ring(v.at.x, v.at.y, 6, 60, .3f, Palette.Moon); } else { verses[i] = v; if (U.Chance(50)) { float a = U.Rand(0, 6.28f); g.fx.Spark(v.at.x + Mathf.Cos(a) * 40 * v.t, v.at.y + Mathf.Sin(a) * 40 * v.t, 1, Palette.Moon, 40, a + 1.57f, 0, .1f, .25f); } } }
            if (K["breadth"]) Graze(dt); Coats(dt); if (dead) return; Strands(dt); Strayed(dt); Hoop(dt); Other(dt);
            if (K["egg"] && (egg == null || egg.dead) && !g.Busy) { egg = new Egg(g, cx - m.facing * 20, cy); g.Add(egg); }
            if ((tugT -= dt) <= 0) { tugT = .4f; tug = default; if (K["compass"]) { float best = 900; foreach (var e in g.ents) if (!e.dead && e is Pickup or Beadling) { var d = new Vector2(e.cx - cx, e.cy - cy); if (d.magnitude < best && d.magnitude > 40) { best = d.magnitude; tug = d.normalized; } } if (tug != default) { var tip = rope[N - 1]; g.fx.Spark(tip.x * U.T, -tip.y * U.T, 2, Palette.Candle, 90, Mathf.Atan2(tug.y, tug.x), .4f, .1f, .4f); } } }
        }
        /// Everything that hangs in the air belongs to the room it was hung in.
        void Untie()
        {
            while (strands.Count > 0) Snip(strands[0]); while (strays.Count > 0) Lose(strays[0]); verses.Clear(); past.Clear(); grazed.Clear(); noosed = cutFoe = basted = burning = null; burnN = 0; over = 0; hoopK = 0; egg = null; button = null; nearT = 0; springT = 0; springing = sprung = wasDash = false; snapT = 0; Unlag(); if (otherPic) otherPic.gameObject.SetActive(false); if (otherArm) otherArm.enabled = false;
        }

        // ================================================================= Cat's Cradle
        void Cradle()
        {
            float slant = U.Rand(-.35f, .35f); var d = new Vector2(dir.x, dir.y); var n = new Vector2(-d.y, d.x); var c = new Vector2(cx, cy) + d * 62; var along = (n + d * slant).normalized * 38; var s = String(c - along, c + along, 5); s.catches = true; g.snd.Play("rustle", .4f, 1.5f); var up = strands.FindAll(q => q.catches); if (up.Count < 3) return;
            var a = (up[0].a + up[0].b) / 2; var b = (up[1].a + up[1].b) / 2; var e = (up[2].a + up[2].b) / 2; var ends = new[] { (up[0].a, up[1].a), (up[1].a, up[2].a), (up[2].a, up[0].a), (up[0].b, up[1].b), (up[1].b, up[2].b), (up[2].b, up[0].b), (a, b), (b, e), (e, a) };
            foreach (var t in g.ents) if (t is Mob q && !q.dead && q.hittable) { bool hit = false; foreach (var (u, v) in ends) if (Crosses(q, u, v)) { hit = true; break; } if (hit) { Prick(q, Bonk * 3); g.HitStop(.06f); } } foreach (var q in up) Snip(q); for (int i = 0; i < 6; i++) String(ends[i].Item1, ends[i].Item2, .2f); var mid = (a + b + e) / 3; g.fx.Ring(mid.x, mid.y, 90, 8, .25f, Palette.Bone); g.fx.Spark(mid.x, mid.y, 14, Palette.Bone, 420); g.snd.Play("whip", 1.1f, .9f); g.cam.AddTrauma(.15f);
        }

        // ================================================================= Stray Beads
        class Stray { public Box b; public float vy; public bool home; public SpriteRenderer pic; public readonly HashSet<Mob> cut = new HashSet<Mob>(); } readonly List<Stray> strays = new List<Stray>(); void Lose(Stray s) { strays.Remove(s); if (s.pic) Kit.Kill(s.pic.gameObject); }
        void Strayed(float dt)
        {
            if (strays.Count > 0 && atkT >= 0 && atkT < .05f && dir.y < 0) { bool any = false; foreach (var s in strays) if (!s.home) { s.home = any = true; } if (any) g.snd.Play("whip", .7f, 1.2f); }
            for (int i = strays.Count - 1; i >= 0; i--)
            {
                var s = strays[i]; if (!s.home) { s.vy = Mathf.Min(s.vy + 1500 * dt, 700); if (g.room.MoveY(ref s.b, s.vy * dt) != 0) s.vy *= -.35f; if (s.b.y > g.room.PxH) Lose(s); continue; }
                var to = new Vector2(cx - s.b.cx, cy - s.b.cy); float d = to.magnitude; if (d < 22) { g.fx.Spark(cx, cy, 3, Palette.Candle, 160); g.snd.Play("clink", .4f, 1.4f); Lose(s); continue; } to *= Mathf.Min(d, 1050 * dt) / d; s.b.x += to.x; s.b.y += to.y; if (U.Chance(60)) g.fx.Fluff(s.b.cx, s.b.cy, 1, Palette.Red.A(.6f), 20, 0, 6, .2f, .2f);
                foreach (var e in g.ents) if (e is Mob q && !q.dead && q.hittable && !s.cut.Contains(q) && Touches(q, s.b)) { s.cut.Add(q); Prick(q, Bonk * .9f); g.fx.Spark(s.b.cx, s.b.cy, 8, Palette.Candle, 300); }
            }
        }

        // ================================================================= Embroidery Hoop
        float hoopK, hoopCd, stillT; SpriteRenderer hoop;
        void Hoop(float dt)
        {
            hoopCd -= dt; bool still = K["hoop"] && m.grounded && Mathf.Abs(m.vx) < 20 && atkT < 0 && !locked && stun <= 0; stillT = still ? stillT + dt : 0; bool open = stillT > .4f && hoopCd <= 0; hoopK = Mathf.MoveTowards(hoopK, open ? 1 : 0, dt * 7); if (hoopK < .8f) return; var h = new Box(cx + m.facing * 34 - 14, cy - 32, 28, 58);
            foreach (var e in g.ents) if (e is Shot s && !s.dead && s.harmful && !s.stuck && !s.o.Area && s.Rect().Hits(h))
            {
                float v = Mathf.Max(520, Mathf.Sqrt(s.vx * s.vx + s.vy * s.vy) * 1.2f), a = Mathf.Atan2(-s.vy, -s.vx); var q = Nearest(cx, cy, 1100); Send(s.cx, s.cy, q, a, v, new Opt { friendly = true, dmg = Mathf.Round(Bonk * 2.5f), art = "shard", r = 10, life = 2.2f, color = "#ffe9c0" }); s.Die(true);
                hoopCd = 3; stillT = 0; g.snd.Play("parry"); g.fx.Ring(h.cx, h.cy, 10, 60, .28f, Palette.Bone); g.fx.Spark(h.cx, h.cy, 12, Palette.Bone, 380); return;
            }
        }

        // ================================================================= The Other End: a dark ball on the far end of the thread, half a second behind
        struct Past { public Vector2 p; public int f, sw; public bool big; public Vector2Int d; public Box box; } readonly Queue<Past> past = new Queue<Past>(); Past other; int otherSw; float otherT = 9; Transform otherPic; LineRenderer otherArm; Egg egg;
        void Other(float dt)
        {
            if (!K["other"]) { if (otherPic && otherPic.gameObject.activeSelf) { otherPic.gameObject.SetActive(false); otherArm.enabled = false; } past.Clear(); return; }
            var a = AttackBox(); past.Enqueue(new Past { p = new Vector2(cx, cy), f = m.facing, sw = a != null ? swing : 0, big = finisher, d = dir, box = a ?? default }); otherT += dt; if (past.Count * dt < .5f) return; other = past.Dequeue(); if (other.sw == 0 || other.sw == otherSw) return; otherSw = other.sw; otherT = 0; var q = other.box;
            g.Add(new Shot(g, q.cx, q.cy, 0, 0, new Opt { friendly = true, dmg = Mathf.Round(Bonk * (other.big ? .8f : .5f)), art = "none", life = .08f, r = 0, boxW = q.w, boxH = q.h }));
        }
        void DrawOther()
        {
            if (!K["other"] || dead) { if (otherPic) { otherPic.gameObject.SetActive(false); otherArm.enabled = false; } return; } if (past.Count == 0) return; var dark = new Color(.3f, .16f, .5f, .85f);
            if (!otherPic) { otherPic = Kit.Node("otherend", root.parent); Art.Put(otherPic, "bead/wound", Art.Hero - 6).color = dark; for (int i = 0; i < 2; i++) Art.Put(otherPic, "fx/soft", Art.Hero - 5, new Vector2(.08f + (i * 2 - 1) * .1f, .02f), .09f, 0, false).color = Palette.Moon; otherArm = White(.09f, Art.Hero - 6); otherArm.positionCount = 12; otherArm.startColor = otherArm.endColor = dark; }
            bool far = Vector2.Distance(other.p, new Vector2(cx, cy)) > 10 || otherT < .2f; if (otherPic.gameObject.activeSelf != far) otherPic.gameObject.SetActive(far); var c = U.W(other.p.x, other.p.y); otherPic.position = c; otherPic.localScale = new Vector3(other.f, 1, 1) * .95f; otherArm.enabled = far && otherT < .2f; if (!otherArm.enabled) return;
            float k = otherT / .2f, aim = Mathf.Atan2(-other.d.y, other.d.x), way = other.d.x != 0 ? other.d.x : other.f; for (int i = 0; i < 12; i++) { float s = i / 11f, an = aim + way * Mathf.Lerp(2.3f, -.3f, Mathf.Clamp01(k * 1.6f - s * .25f)); otherArm.SetPosition(i, c + new Vector3(Mathf.Cos(an), Mathf.Sin(an), 0) * (.3f + s * 1.6f * Mathf.Sin(Mathf.Clamp01(k + .15f) * Mathf.PI * .9f + .2f))); }
        }

        // ================================================================= how it all looks
        LineRenderer halo, nooseL, basteL, cutL, hangL; SpriteRenderer crownPic, hangPic; readonly List<LineRenderer> pips = new List<LineRenderer>();
        void KnotDraw(Vector3 c, float dt)
        {
            float T = Time.time; int o = Art.Hero;
            // stitches overhead count the run; a loop of white around the ball is a hitch waiting; blue is a weave waiting
            int show = K["running"] && !dead && clock - runAt < 3 ? run : 0; while (pips.Count < 4) { var l = White(.05f, o + 7); l.positionCount = 2; l.enabled = false; pips.Add(l); } for (int i = 0; i < 4; i++) { pips[i].enabled = i < show; if (i >= show) continue; var at = c + new Vector3((i - (show - 1) / 2f) * .24f, .78f, 0); pips[i].SetPosition(0, at + new Vector3(-.07f, -.04f, 0)); pips[i].SetPosition(1, at + new Vector3(.07f, .04f, 0)); }
            bool h = hitched && K["hitch"], w = woven == 2 && K["weave"]; if (halo || h || w) { if (!halo) { halo = White(.045f, o + 6); halo.positionCount = 40; } halo.enabled = (h || w) && !dead; if (halo.enabled) { halo.startColor = halo.endColor = h ? Palette.Bone : new Color(.55f, .78f, 1); for (int i = 0; i < 40; i++) { float a = i / 39f * 6.283f * (h ? 2 : 1) + T * 3; halo.SetPosition(i, c + new Vector3(Mathf.Cos(a) * (.58f + (h ? Mathf.Sin(a * .5f) * .08f : 0)), Mathf.Sin(a) * (.5f + Mathf.Sin(a * 3 + T * 5) * .03f), 0)); } } }
            if (nooseL || noosed != null)
            {
                if (!nooseL) { nooseL = White(.07f, o - 3); nooseL.positionCount = 34; } nooseL.enabled = noosed != null; if (noosed != null) { float k = Mathf.Clamp01((nooseT - .7f) / 3.3f), rx = Mathf.Clamp(noosed.w * .5f, 16, 70) / 32 * (1.25f - k * .3f), ry = rx * .32f; nooseL.startColor = nooseL.endColor = Color.Lerp(Color.white, new Color(1, .35f, .3f), k); var q = U.W(noosed.cx, noosed.cy) + new Vector3(Mathf.Sin(T * 40) * .02f * k, 0, 0); for (int i = 0; i < 28; i++) { float a = i / 27f * 6.283f; nooseL.SetPosition(i, q + new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, 0)); } for (int i = 28; i < 34; i++) { float s = (i - 27) / 6f; nooseL.SetPosition(i, q + new Vector3(rx + Mathf.Sin(s * 5 + T * 4) * .08f, -s * .8f, 0)); } }
            }
            if (basteL || basted != null) { if (!basteL) { basteL = White(.06f, o - 3); basteL.positionCount = 11; } basteL.enabled = basted != null; if (basted != null) { float W = Mathf.Min(basted.w, 150); for (int i = 0; i < 11; i++) basteL.SetPosition(i, U.W(basted.cx + (i / 10f - .5f) * (W + 16), basted.y + basted.h + (i % 2 == 0 ? 5 : -16))); } }
            if (cutL || cutFoe != null) { if (!cutL) { cutL = White(.06f, o - 3); cutL.positionCount = 2; } cutL.enabled = cutFoe != null; if (cutFoe != null) { float e = Mathf.Min(26, cutFoe.h * .4f); cutL.startColor = cutL.endColor = Color.white.A(Mathf.Clamp01(cutT * 2)); float X = Mathf.Clamp(cutFoe.cx + cutSide * cutFoe.w * .3f, cutFoe.x, cutFoe.x + cutFoe.w); cutL.SetPosition(0, U.W(X - e, cutFoe.cy - e * cutSide)); cutL.SetPosition(1, U.W(X + e, cutFoe.cy + e * cutSide)); } }
            // a Coat that hangs, whether it is about to fall off or about to be sewn on
            int left = hangN > 0 ? hangN : tackN; if (hangPic || left > 0) { if (!hangPic) { hangPic = Art.Put(root.parent, "knotfx/patch", o + 7, default, .8f); hangL = White(.04f, o + 6); hangL.positionCount = 2; } bool on = left > 0 && !dead; hangPic.enabled = hangL.enabled = on; if (on) { float late = hangN > 0 ? hangT : tackT, a = Mathf.Sin(T * (late < 2.5f ? 16 : 5)) * .5f, L = .35f + .06f * left; var from = c + new Vector3(-faceSide * .3f, -.05f, 0); var at = from + new Vector3(Mathf.Sin(a) * L, -Mathf.Cos(a) * L, 0); at.y = Mathf.Max(at.y, c.y - .55f); hangPic.transform.position = at; hangPic.transform.rotation = Quaternion.Euler(0, 0, a * 57); hangPic.color = late < 2.5f && Mathf.Repeat(T * 7, 1) < .4f ? new Color(1, .5f, .5f) : Color.white; hangL.SetPosition(0, from); hangL.SetPosition(1, at + new Vector3(0, .12f, 0)); } }
            if (crownPic || lint > 0) { if (!crownPic) crownPic = Art.Put(squash, "knotfx/lint", o + 5); crownPic.enabled = K["crown"] && lint > 0; float k = .25f + lint * .045f; crownPic.transform.localPosition = new Vector3(0, R * 1.95f + k * .25f, 0); crownPic.transform.localScale = new Vector3(k * 1.25f, k, 1); }
            if (hoop || hoopK > 0) { if (!hoop) hoop = Art.Put(root.parent, "knotfx/hoop", o + 6); hoop.enabled = hoopK > .02f && !dead; hoop.transform.position = c + new Vector3(m.facing * 34 / 32f, .05f, 0); hoop.transform.localScale = new Vector3(.45f, 1, 1) * hoopK; }
            foreach (var s in strays) if (s.pic) { s.pic.transform.position = U.W(s.b.cx, s.b.cy); s.pic.transform.rotation = Quaternion.Euler(0, 0, s.home ? T * 900 : 0); }
            foreach (var s in strands) { float k = s.t / s.life, sag = s.life > 1 ? .05f : 0, a = s.life > 1 ? Mathf.Clamp01((1 - k) * 4) : 1 - k; s.l.startColor = s.l.endColor = Color.white.A(a); var u = U.W(s.a.x, s.a.y); var v = U.W(s.b.x, s.b.y); var n = Vector3.Cross(v - u, Vector3.forward).normalized; for (int i = 0; i < 9; i++) { float f = i / 8f; s.l.SetPosition(i, Vector3.Lerp(u, v, f) + n * Mathf.Sin(f * Mathf.PI * 2 + s.t * 30) * .12f * Mathf.Exp(-s.t * 9) + Vector3.down * Mathf.Sin(f * Mathf.PI) * sag); } }
            if (K["brittle"] && !dead) { tail.enabled = snapT <= 0; tipKnot.gameObject.SetActive(snapT <= 0); if (snapN >= 6 && clock - snapAt < 2 && U.Chance(24)) g.fx.Bits(cx, cy, 1, Palette.Red, 90, 0, 6.28f, .12f, .4f); }
            DrawOther();
        }
    }

    /// A small thing knocked off Bead or a foe: a patch or a scrap of thread to fetch, a button to hit.
    public class Scrap : Ent
    {
        readonly string kind; readonly Action got; readonly SpriteRenderer pic, halo; readonly float life; float roll; bool Button => kind == "button";
        public Scrap(Game g, string kind, float X, float Y, float VX, float VY, float life, Action got) : base(g, X - 9, Y - 9, 18, 18, kind) { this.kind = kind; this.got = got; this.life = life; vx = VX; vy = VY; halo = Art.Put(tr, "fx/soft", Art.Actor + 6, new Vector2(0, .28f), 1.1f, 0, false); halo.color = (Button ? Palette.Bone : Palette.Candle).A(.3f); pic = Art.Put(tr, "knotfx/" + kind, Art.Actor + 7, new Vector2(0, .28f)); }
        public override bool Hittable => Button && age > .15f;
        public override IEnumerable<Box> HurtBoxes() { yield return new Box(x - 9, y - 9, w + 18, h + 18); }
        public override bool OnBonk(float dmg, int dir) { if (dead) return false; dead = true; bead.Flick(this); return true; }
        public override void Step(float dt)
        {
            if (age > life) { dead = true; g.fx.Bits(cx, cy, 5, Palette.Bone, 140); return; } float vx0 = vx, vy0 = vy; var r = Physics(dt, 1300, 700); if (r.hitX) vx = -vx0 * .6f; if (r.floor && vy0 > 90) { vy = -vy0 * .5f; grounded = false; } if (grounded) vx *= 1 - (Button ? 1.1f : 3) * dt; roll -= vx * dt * 3.2f; if (y > room.PxH + 40) dead = true;
            if (got != null && age > .35f && !bead.dead && b.Hits(bead.m.b)) { dead = true; got(); }
        }
        public override void Render(float a, float dt) { base.Render(a, dt); pic.transform.localRotation = Quaternion.Euler(0, 0, Button ? roll : Mathf.Sin(age * 7) * 12); pic.enabled = life - age > 1.2f || Mathf.Repeat(age * 8, 1) < .6f; halo.transform.localScale = Vector3.one * (1.1f + Mathf.Sin(age * 6) * .15f); }
    }

    /// The Darning Egg: a stone egg on a string. It goes where Bead's turning and dashing throws it, and shots break on it.
    public class Egg : Ent
    {
        const float L = 58; readonly SpriteRenderer pic; readonly LineRenderer l; float cd, roll; public Egg(Game g, float X, float Y) : base(g, X - 10, Y - 10, 20, 20, "egg") { pic = Art.Put(tr, "knotfx/egg", Art.Hero - 4, new Vector2(0, .31f)); l = Art.Thread(tr, .05f, Art.Hero - 5); l.positionCount = 8; }
        public override void Step(float dt)
        {
            if (!g.stats["egg"] || bead.dead) { dead = true; return; } cd -= dt; float dx = bead.cx - cx, dy = bead.cy - cy, d = Mathf.Max(1, Hypot(dx, dy)); if (d > 260) { x = bead.cx - w / 2; y = bead.cy - h / 2; vx = vy = 0; Jumped(); return; }
            vy += 1400 * dt; if (d > L) { float k = (d - L) * 190 * dt; vx += dx / d * k; vy += dy / d * k; } vx *= 1 - (grounded ? d > L ? 3 : 9 : 1) * dt; vy *= 1 - dt; vx = Clamp(vx, -760, 760); vy = Clamp(vy, -760, 760); float vx0 = vx, vy0 = vy; if (room.MoveX(ref b, vx * dt, 10)) vx = -vx0 * .3f; int r = room.MoveY(ref b, vy * dt); grounded = r == 1; if (r != 0) vy = Abs(vy0) > 120 ? -vy0 * .3f : 0; if (vy >= 0 && room.SnapSlope(ref b, 6)) { grounded = true; vy = 0; } roll -= vx * dt * 2.6f;
            if (Hypot(vx, vy) > 260) foreach (var e in g.ents) if (e is Mob q && !q.dead && q.hittable) foreach (var t in q.Target()) if (t.Hits(b)) { if (q.HitAgo(this, .7f)) { q.Hurt(Mathf.Round(bead.Bonk * .7f), vx > 0 ? 1 : -1, "knot"); vx *= -.5f; g.fx.Spark(cx, cy, 8, Palette.Steel, 280); g.snd.Play("bonkRock", .7f); } break; }
            if (cd <= 0) foreach (var e in g.ents) if (e is Shot s && !s.dead && s.harmful && !s.stuck && !s.o.Area && s.Rect().Hits(b)) { s.Die(true); cd = 1; g.snd.Play("clink", .9f, .8f); g.fx.Ring(cx, cy, 6, 36, .22f, Palette.Steel); break; }
        }
        public override void Render(float a, float dt) { base.Render(a, dt); pic.transform.localRotation = Quaternion.Euler(0, 0, roll); pic.color = cd > 0 ? new Color(.62f, .64f, .72f) : Color.white; var p = pic.transform.position; var q = bead.Shown(a); var c = U.W(q.x, q.y); float slack = Mathf.Clamp01(1 - Vector3.Distance(p, c) * 32 / L); for (int i = 0; i < 8; i++) { float f = i / 7f; l.SetPosition(i, Vector3.Lerp(p, c, f) + Vector3.down * Mathf.Sin(f * PI) * slack * .4f); } }
    }

    /// What tumbles off the Crown of Lint.
    public class LintBall : Ent
    {
        readonly SpriteRenderer pic; readonly float dmg; readonly HashSet<Mob> met = new HashSet<Mob>(); float roll; public LintBall(Game g, float X, float Y, int f, float dmg) : base(g, X - 15, Y - 26, 30, 30, "lint") { this.dmg = Mathf.Round(dmg); vx = f * 400; vy = -210; pic = Art.Put(tr, "knotfx/lint", Art.Actor + 7, new Vector2(0, .47f)); }
        public override void Step(float dt)
        {
            float vy0 = vy, vx0 = vx; var r = Physics(dt, 1300, 700); if (r.floor && vy0 > 90) { vy = -vy0 * .45f; grounded = false; } roll -= vx0 * dt * 3.6f; if (U.Chance(20)) g.fx.Fluff(cx, y + h, 1, Palette.Cotton, 50); foreach (var e in g.ents) if (e is Mob q && !q.dead && q.hittable && !met.Contains(q)) foreach (var t in q.Target()) if (t.Hits(b)) { met.Add(q); q.Hurt(dmg, vx0 > 0 ? 1 : -1, "knot"); g.fx.Fluff(cx, cy, 8, Palette.Cotton, 220); g.cam.AddTrauma(.1f); break; }
            if (r.hitX || age > 2.4f || y > room.PxH + 40) { dead = true; g.fx.Fluff(cx, cy, 14, Palette.Cotton, 220); }
        }
        public override void Render(float a, float dt) { base.Render(a, dt); pic.transform.localRotation = Quaternion.Euler(0, 0, roll); pic.transform.localScale = Vector3.one * (.85f + Mathf.Min(age, 2) * .14f); }
    }
}
