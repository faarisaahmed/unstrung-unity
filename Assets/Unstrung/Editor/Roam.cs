using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Unstrung;

/// A clumsy robot player, for testing, let loose in every room of an area: it chases foes, jumps, dashes and swings, and writes down what went wrong.
public static class Roam
{
    static Game G => Game.I; static readonly List<string> log = new List<string>(); static bool hooked;
    class Tally { public int seen, killed, hurt, idle, lost; public float path; }
    public static string Area(string area, float sec = 14, string outFile = null)
    {
        if (!hooked) { hooked = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Log || t == LogType.Warning) return; var at = st.Split('\n').FirstOrDefault(l => l.Contains("Unstrung") && l.Contains(".cs")) ?? ""; string s = m.Split('\n')[0] + "  @" + at.Trim(); if (!log.Contains(s) && log.Count < 40) log.Add(s); }; }
        Save.NoDisk = true; GameInput.Driven = true; AudioListener.volume = 0; Game.Hold = true; G.god = false; var sb = new StringBuilder(); var tally = new SortedDictionary<string, Tally>(); int n = 0, falls = 0, deaths = 0, doors = 0; var w = System.Diagnostics.Stopwatch.StartNew(); var rnd = new System.Random(3);
        foreach (var id in G.RoomIds.Where(i => DB.AreaOf(i) == area).ToList())
        {
            log.Clear(); n++; string where = "";
            try
            {
                G.save = new Save(); foreach (var a in "sap dash dbljump glide lantern pound hook shrink".Split(' ')) G.save.abilities[a] = 1; G.save.maxHp = G.save.hp = 9; G.Refresh(); G.Warp(id); G.Sim(.3f);
                var foes = G.ents.OfType<Foe>().ToList(); var at = foes.ToDictionary(f => f, f => new Vector2(f.cx, f.cy)); var far = foes.ToDictionary(f => f, f => 0f); foreach (var f in foes) T(f).seen++; Foe prey = null; float change = 0, inside = 0, worst = 0;
                for (float t = 0; t < sec; t += .1f)
                {
                    if (G.room.id != id) { doors++; G.save.hp = 9; G.Warp(id); G.Sim(.2f); foes = G.ents.OfType<Foe>().ToList(); at = foes.ToDictionary(f => f, f => new Vector2(f.cx, f.cy)); far = foes.ToDictionary(f => f, f => 0f); prey = null; }
                    if (G.mode.ToString().ToLower() != "play") { G.Sim(.1f); continue; }
                    change -= .1f; if (change <= 0 || prey != null && prey.dead) { var alive = foes.Where(f => !f.dead).ToList(); prey = alive.Count > 0 ? alive[rnd.Next(alive.Count)] : null; change = 5; if (prey != null) { float px = Mathf.Clamp(prey.cx + (rnd.Next(2) == 0 ? -110 : 110), 40, G.room.PxW - 60); if (Free(px, prey.cy)) G.bead.Place(px - 12, prey.cy - 12); } }
                    GameInput.Drive.Clear(); if (prey != null) { float dx = prey.cx - G.bead.cx; GameInput.Drive.Add(dx > 0 == rnd.NextDouble() < .8 ? GameInput.B.Right : GameInput.B.Left); if (prey.cy < G.bead.cy - 30) { if (rnd.NextDouble() < .6) GameInput.Drive.Add(GameInput.B.Jump); if (Mathf.Abs(dx) < 50) GameInput.Drive.Add(GameInput.B.Up); } if (Mathf.Abs(dx) < 120 && ((int)(t * 10) & 1) == 0) GameInput.Drive.Add(GameInput.B.Attack); }
                    else GameInput.Drive.Add(rnd.NextDouble() < .7 ? GameInput.B.Right : GameInput.B.Left); if (rnd.NextDouble() < .2) GameInput.Drive.Add(GameInput.B.Jump); if (rnd.NextDouble() < .05) GameInput.Drive.Add(GameInput.B.Dash);
                    int hp = G.save.hp; G.Sim(.1f); if (G.save.hp < hp) { if (G.save.hp <= 0) deaths++; if (prey != null) T(prey).hurt++; G.save.hp = 9; }
                    if (G.room.id != id) continue; var b = G.bead; if (float.IsNaN(b.cx) || b.cx < -80 || b.cx > G.room.PxW + 80 || b.cy > G.room.PxH + 200) { falls++; where = $"Bead at {b.cx:0},{b.cy:0} of {G.room.PxW}x{G.room.PxH}"; G.Warp(id); }
                    inside = Free(b.cx, b.cy) ? 0 : inside + .1f; if (inside > worst) { worst = inside; if (worst > 1) where = $"Bead in a wall {worst:0.0}s at {b.cx / 32:0},{b.cy / 32:0}"; }
                    foreach (var f in foes) if (!f.dead) { far[f] = Mathf.Max(far[f], Vector2.Distance(at[f], new Vector2(f.cx, f.cy))); if (float.IsNaN(f.cx) || f.cx < -200 || f.cx > G.room.PxW + 200 || f.cy > G.room.PxH + 200 || f.cy < -600) { T(f).lost++; f.dead = true; if (where == "") where = f.def.id + " left the room"; } }
                }
                foreach (var f in foes) { var q = T(f); q.path = Mathf.Max(q.path, far[f]); if (f.dead) q.killed++; }
            }
            catch (Exception e) { log.Add("X " + e.GetType().Name + " " + e.Message + " @" + e.StackTrace.Split('\n').FirstOrDefault(l => l.Contains(".cs"))); }
            if (log.Count > 0 || where != "") sb.Append(id + ": " + where + "\n" + string.Concat(log.Select(l => "    " + l + "\n")));
        }
        GameInput.Drive.Clear(); foreach (var k in tally) sb.Append($"  {k.Key,-28} seen {k.Value.seen,2}  killed {k.Value.killed,2}  hurt Bead {k.Value.hurt,2}  went {k.Value.path,4:0}px{(k.Value.lost > 0 ? "  LOST " + k.Value.lost : "")}{(k.Value.killed == 0 ? "  never killed" : "")}\n");
        string r = $"{area}: {n} rooms, {doors} doors taken, {deaths} deaths, {falls} falls out, {w.ElapsedMilliseconds / 1000}s\n{sb}"; if (outFile != null) File.WriteAllText(outFile, r); return r;
        Tally T(Foe f) { if (!tally.TryGetValue(f.def.id, out var q)) tally[f.def.id] = q = new Tally(); return q; }
    }
    /// Every kind of foe, met where it lives: stand next to it, swing at it, and see whether it can be beaten.
    public static string Duels(string only = "", float sec = 40)
    {
        Save.NoDisk = true; GameInput.Driven = true; AudioListener.volume = 0; Game.Hold = true; G.god = true; var sb = new StringBuilder(); int ok = 0; var done = new HashSet<string>();
        foreach (var id in G.RoomIds.ToList())
        {
            foreach (var m in G.Plan(id).markers.Where(m => m.kind == "enemy").Select(m => m.j.S("id")).Distinct().ToList())
            {
                if (!done.Add(m) || only != "" && !m.StartsWith(only)) continue; Foe f = null; string end = "";
                try
                {
                    G.save = new Save(); foreach (var a in "sap dash dbljump glide lantern pound hook shrink".Split(' ')) G.save.abilities[a] = 1; G.Refresh(); G.Warp(id); G.Sim(.3f); f = G.ents.OfType<Foe>().FirstOrDefault(q => q.def.id == m && !q.dead); if (f == null) { sb.Append(m + ": not there in " + id + "\n"); continue; }
                    float t = 0, hp0 = f.hp; int side = 0, blocked = 0; for (; t < sec && !f.dead && G.room.id == id; t += .45f)
                    {
                        side++; bool put = false; for (int k = 0; k < 4 && !put; k++) { int q = (side + k) % 4; float x = f.cx + (q == 0 ? -(f.w / 2 + 34) : q == 1 ? f.w / 2 + 34 : 0), y = q < 2 ? f.b.y + f.h - 14 : q == 2 ? f.b.y + f.h + 34 : f.b.y - 34; if (!Free(x, y) || !Free(x - 11, y) || !Free(x + 11, y)) continue; put = true; G.bead.Place(x - 12, y - 12); GameInput.Drive.Clear(); G.Sim(.05f); GameInput.Drive.Add(q == 2 ? GameInput.B.Up : q == 3 ? GameInput.B.Down : q == 0 ? GameInput.B.Right : GameInput.B.Left); G.Sim(.03f); GameInput.Drive.Add(GameInput.B.Attack); G.Sim(.32f); GameInput.Drive.Clear(); }
                        if (!put) { blocked++; G.Sim(.4f); } G.Sim(.05f);
                    }
                    if (f.dead) { ok++; continue; } end = G.room.id != id ? "left the room" : $"hp {f.hp:0} of {hp0:0}, state {f.state}, no room to swing {blocked}x";
                }
                catch (Exception e) { end = "X " + e.Message + " " + e.StackTrace.Split('\n').FirstOrDefault(l => l.Contains(".cs")); }
                sb.Append($"{m} ({id}): {end}\n");
            }
        }
        G.god = false; return $"{ok} of {done.Count(d => only == "" || d.StartsWith(only))} beaten\n{sb}";
    }
    static bool Free(float x, float y) => !Room.Solid(G.room.At(Mathf.FloorToInt(x / 32), Mathf.FloorToInt(y / 32)));
}
// robot playtests
