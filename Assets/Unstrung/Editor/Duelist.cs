using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Unstrung;

/// A robot that really fights: ten times a second it tries nine moves in its head against what it can see coming, takes the best, and swings when something is in reach.
public static class Duelist
{
    static Game G => Game.I; static readonly BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static readonly MethodInfo clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance), enter = typeof(Trial).GetMethod("Enter", BindingFlags.NonPublic | BindingFlags.Static); static readonly FieldInfo warnsF = typeof(Boss).GetField("warnings", Any), bossF = typeof(Trial).GetField("boss", BindingFlags.NonPublic | BindingFlags.Static), histF = typeof(Boss).GetField("history", Any);
    static string lastMove = ""; static float low; static readonly List<string> recent = new List<string>(); public static string Trace = "";
    struct Peril { public Box b; public float vx, vy, g, from, to; }
    static float Seg(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1, d.sqrMagnitude)); return (p - a - d * k).magnitude; }
    public static string Fight(string id, float sec = 120, int phase = 1, string abilities = "sap dash dbljump glide", int polish = 0)
    {
        Trial.Polish = polish; try { enter.Invoke(null, new object[] { id, phase, -300f, "", abilities }); } catch (Exception e) { return id + ": X " + (e.InnerException ?? e).Message; } finally { Trial.Polish = 0; }
        var boss = (Boss)bossF.GetValue(null); var bead = G.bead; G.god = false; if (polish > 0) { G.save.polish = polish; G.Refresh(); } int coats = 99; G.save.hp = G.save.maxHp = coats; var seen = new Dictionary<object, float>(); var was = new Dictionary<Ent, Vector2>(); var by = new SortedDictionary<string, int>(); var home = G.room; bool left = false; float t = 0, inReach = 0, above = 0, outOfReach = 0, beamWas = 99; int hits = 0, last = coats, swings = 0; var phaseAt = new List<string>(); float downT = 0, downNow = 0, downMax = 0; int reeled = 0; bool wasStun = false; var openF = boss.GetType().GetField("open", Any); if (openF?.FieldType != typeof(float)) openF = null; float hp0 = boss.hp; int moves = 0; float began = 0; Trace = ""; low = 999; recent.Clear(); const float dt = .1f; bool jumpHeld = false; int ph = phase;
        for (; t < sec && !boss.dead && boss.mode == "fight" && !left; t += dt)
        {
            // what can hurt, and where it is going
            var peril = new List<Peril>(); foreach (var e in G.ents)
            {
                if (e.dead || !e.Harmful) continue; Vector2 v = e is Shot s ? new Vector2(s.o.follow != null ? 0 : s.vx, s.o.follow != null ? 0 : s.vy) : was.TryGetValue(e, out var w0) ? (new Vector2(e.cx, e.cy) - w0) / dt : Vector2.zero; was[e] = new Vector2(e.cx, e.cy); float gr = e is Shot q && !q.stuck ? q.o.gravity : 0;
                foreach (var h in e.HitBoxes()) peril.Add(new Peril { b = h, vx = v.x, vy = v.y, g = gr, from = 0, to = e is Shot z ? z.life : 9 });
            }
            var lines = new List<(Vector2 a, Vector2 b, float w)>(); var rings = new List<Fx.CircleWarning>(); foreach (var o in (System.Collections.IEnumerable)warnsF.GetValue(boss)) { if (!seen.ContainsKey(o)) seen[o] = t; float age = t - seen[o]; if (o is Fx.Warning w && !w.dead && age < w.max + .25f) peril.Add(new Peril { b = w.box, from = Mathf.Max(0, w.max - age - .08f), to = w.max - age + .3f }); else if (o is Fx.LineWarning l && !l.dead && age < 1.2f) lines.Add((l.a, l.b, l.w)); else if (o is Fx.CircleWarning c && !c.dead && age < 1.2f) rings.Add(c); }
            // a beam already burning, and which way it is sweeping
            var bf = boss.GetType().GetField("beam", Any); var bm = bf?.GetValue(boss); Vector2 bo = default; float ba = 0, bv = 0, blen = 0; bool lit = false; if (bm != null) { var T = bm.GetType(); if (T.GetField("o") != null && T.GetField("e") != null && T.GetField("ang") != null && T.GetField("on") != null) { lit = (bool)T.GetField("on").GetValue(bm); bo = (Vector2)T.GetField("o").GetValue(bm); var be = (Vector2)T.GetField("e").GetValue(bm); blen = 3000; ba = Mathf.Atan2(be.y - bo.y, be.x - bo.x); bv = beamWas < 90 ? Mathf.DeltaAngle(beamWas * Mathf.Rad2Deg, ba * Mathf.Rad2Deg) * Mathf.Deg2Rad / dt : 0; beamWas = ba; } } else beamWas = 99;
            // rings of sound: where they are, how fast they grow and where the gaps lie
            var hoops = new List<(float x, float y, float r, float v, float th, float gw, float[] gaps)>(); if (boss.GetType().GetField("rings", Any)?.GetValue(boss) is System.Collections.IEnumerable rl) foreach (var o in rl) { var T = o.GetType(); object F(string n) => T.GetField(n)?.GetValue(o); if (F("gaps") is float[] gp && F("gw") is float gw && F("ghost") is bool gh && !gh && !(F("hum") is bool hm && hm)) hoops.Add(((float)F("x"), (float)F("y"), (float)F("r"), (float)F("v"), (float)F("th"), gw, gp)); }
            // what can be struck
            Box? prey = null; float near = 1e9f; foreach (var e in G.ents) if (e is Mob m && !m.dead && m.hittable) foreach (var h in m.Target()) { float dx = Mathf.Max(0, Mathf.Abs(h.cx - bead.cx) - h.w / 2), dy = Mathf.Max(0, Mathf.Abs(h.cy - bead.cy) - h.h / 2), d = dx + dy * 1.4f + (m == boss ? 0 : 90); if (d < near) { near = d; prey = h; } }
            float best = -1e9f; int bx = 0, bk = 0; for (int dir = -1; dir <= 1; dir++) for (int k = 0; k < 3; k++)
            {
                if (k == 2 && (dir == 0 || bead.m.dashCd > 0)) continue; var m = (BeadMotor)clone.Invoke(bead.m, null); foreach (var f in typeof(BeadMotor).GetFields(Any)) if (typeof(Delegate).IsAssignableFrom(f.FieldType)) f.SetValue(m, null); float score = 0; int n = 0;
                for (float q = 0; q < .6f; q += 1 / 60f, n++)
                {
                    m.Step(new MoveInput { x = dir, jump = k == 1 && q < .35f, jumpP = k == 1 && n == 0 && !jumpHeld, dash = k == 2 && n == 0, dashP = k == 2 && n == 0 }, G.room, 1 / 60f); var hb = new Box(m.b.x + 1, m.b.y + 1, m.b.w - 2, m.b.h - 2);
                    if (bead.invuln - q > .1f) continue; bool hit = false; foreach (var p in peril) if (q >= p.from && q <= p.to && new Box(p.b.x + p.vx * q, p.b.y + p.vy * q + p.g * q * q / 2, p.b.w, p.b.h).Hits(hb)) { hit = true; break; }
                    if (!hit && q > .2f) { var c = new Vector2(m.b.cx, m.b.cy); foreach (var l in lines) if (Seg(c, l.a, l.b) < l.w / 2 + 14) { hit = true; break; } foreach (var r in rings) if ((c - new Vector2(r.x, r.y)).magnitude < r.r + 12) { hit = true; break; } }
                    if (!hit && lit) { float an = ba + bv * q; if (Seg(new Vector2(m.b.cx, m.b.cy), bo, bo + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * blen) < 28) hit = true; }
                    if (!hit) foreach (var o in hoops) { float dx = m.b.cx - o.x, dy = m.b.cy - o.y; if (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - o.r - o.v * q) > o.th / 2 + 12) continue; float an = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg; if (!o.gaps.Any(z => Mathf.Abs(Mathf.DeltaAngle(an, z * Mathf.Rad2Deg)) < o.gw * Mathf.Rad2Deg)) { hit = true; break; } }
                    if (hit) { score -= 1000 - q * 900; break; }
                }
                if (prey is Box y) { float gapX = Mathf.Max(0, Mathf.Abs(y.cx - m.b.cx) - y.w / 2), gapY = Mathf.Max(0, Mathf.Abs(y.cy - m.b.cy) - y.h / 2); score -= Mathf.Abs(gapX - 34) * .5f + gapY * .8f; } if (k == 2) score -= 12; if (k == 1) score -= 4; if (score > best) { best = score; bx = dir; bk = k; }
            }
            // First Light: go with the small one, and hop when it hops
            if (boss.GetType().GetField("calmA", Any)?.GetValue(boss) is float ca && ca > 0) { float dx = (float)boss.GetType().GetField("calmX", Any).GetValue(boss) - bead.cx; bx = Mathf.Abs(dx) < 16 ? 0 : dx > 0 ? 1 : -1; bk = bead.m.grounded ? ((float)boss.GetType().GetField("guideHop", Any).GetValue(boss) > 4 ? 1 : 0) : bk == 1 && jumpHeld ? 1 : 0; }
            // a player who sees the strand run short stops spending
            if (bead.Yarn < 24) { if (bk == 2) bk = 0; if (bk == 1 && !bead.m.grounded && bead.m.vy > 0) bk = 0; }
            var D = GameInput.Drive; bool wasAtk = D.Contains(GameInput.B.Attack); D.Clear(); if (bx != 0) D.Add(bx > 0 ? GameInput.B.Right : GameInput.B.Left); jumpHeld = bk == 1; if (bk == 1) D.Add(GameInput.B.Jump); if (bk == 2) D.Add(GameInput.B.Dash);
            bool reach = false; if (prey is Box Y) { var b = bead.m.b; Box Side(int s) => new Box(s > 0 ? b.x + b.w - 4 : b.x - 50, b.y - 8, 54, b.h + 14); int face = Y.cx > b.cx ? 1 : -1; if (Side(face).Hits(Y)) { reach = true; if (bead.m.facing != face) { D.Remove(GameInput.B.Left); D.Remove(GameInput.B.Right); D.Add(face > 0 ? GameInput.B.Right : GameInput.B.Left); } } else if (new Box(b.x - 14, b.y - 50, b.w + 28, 56).Hits(Y)) { reach = true; D.Add(GameInput.B.Up); } else if (!bead.m.grounded && new Box(b.x - 14, b.y + b.h - 6, b.w + 28, 52).Hits(Y)) { reach = true; D.Add(GameInput.B.Down); } }
            if (reach && !wasAtk) { D.Add(GameInput.B.Attack); swings++; } outOfReach = reach ? 0 : outOfReach + dt; if (reach) { inReach += dt; if (bead.cy < boss.cy) above += dt; } G.Sim(dt); { float y = bead.Yarn; low = Mathf.Min(low, y); recent.Add($"{t:0.0}:{y:0}{(bead.m.grounded ? "g" : "a")}{(bead.m.gliding ? "L" : "")}{(bead.m.dashing ? "D" : "")}{bead.m.mode.ToString()[0]}"); if (recent.Count > 60) recent.RemoveAt(0); if (bead.ranOut) { G.save.hp = 1; return $"{id}: UNDONE at {t:0}s  " + string.Join(" ", recent); } } if (G.room != home) left = true;
            { bool st = boss.stunned, dn = st || openF != null && (float)openF.GetValue(boss) > 0; if (st && !wasStun) reeled++; wasStun = st; if (dn) { downT += dt; downNow += dt; downMax = Mathf.Max(downMax, downNow); } else downNow = 0; }
            { var h = (List<string>)histF.GetValue(boss); string k = h.Count > 0 ? h[h.Count - 1] : ""; if (k != lastMove || h.Count != moves) { lastMove = k; moves = h.Count; began = t; } if (G.save.hp < last) Trace += $"{k}+{t - began:0.0}s x{bead.cx - boss.cx:0} y{boss.floorY - bead.cy:0} v{bead.m.vy:0}; "; }
            if (G.save.hp < last) { hits += last - G.save.hp; var h = (List<string>)histF.GetValue(boss); string a = h.Count > 0 ? h[h.Count - 1] : "?"; by[a] = (by.TryGetValue(a, out var n) ? n : 0) + last - G.save.hp; G.save.hp = coats; } last = G.save.hp;
            int now = 1 + boss.cfg.phases.Count(f => boss.hp <= boss.maxHp * f); if (now > ph) { ph = now; phaseAt.Add($"p{now}@{t:0}s"); }
        }
        GameInput.Drive.Clear(); G.god = true; return $"{id,-14} {(left ? "ESCAPED " : "")}{(boss.dead || boss.mode == "dying" ? "WON " : "    ")}{t,4:0}s  hp {Mathf.Max(0, boss.hp):0}/{boss.maxHp:0}  hits {hits,3} = {hits / Mathf.Max(1, t) * 60:0.0}/min  {string.Join(" ", phaseAt)}  in reach {inReach / Mathf.Max(1, t) * 100:0}% (above it {above / Mathf.Max(1, t) * 100:0}%)  down {downT / Mathf.Max(1, t) * 100:0}% (longest {downMax:0.0}s, staggered {reeled}x)  yarn {low:0}  from: {string.Join(" ", by.Select(k => k.Key + ":" + k.Value))}";
    }
}
