using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using Unstrung;

/// Can Bead get from every door of a room to every other? Searched with the real movement code, all powers learned, weak walls open.
public static class Reach
{
    static readonly MethodInfo clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance);
    static BeadMotor Copy(BeadMotor m) => (BeadMotor)clone.Invoke(m, null);
    public static string Area(string area, string outFile, int budget = 9000)
    {
        var sb = new StringBuilder(); var w = System.Diagnostics.Stopwatch.StartNew(); int pairs = 0, bad = 0; var G = Game.I; Game.Hold = true;
        foreach (var id in G.RoomIds.Where(i => DB.AreaOf(i) == area).ToList())
        {
            var plan = new Room((string)((Dictionary<string, string>)typeof(Game).GetField("src", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(G))[id]); for (int y = 0; y < plan.h; y++) for (int x = 0; x < plan.w; x++) if (plan.g[x, y] is 'B' or 'C' or 'G') plan.g[x, y] = ' ';
            var doors = plan.doors.Values.Where(d => d.room != null && d.edge != null).ToList(); if (doors.Count < 2) continue;
            foreach (var from in doors) { var got = Search(plan, from, doors, budget); foreach (var d in doors) if (d != from) { pairs++; if (!got.Contains(d.id)) { bad++; sb.Append($"  {id}: {from.id}({from.edge}) -> {d.id}({d.edge}) not found\n"); } } }
        }
        string r = $"{area}: {pairs - bad} of {pairs} ways found, {w.ElapsedMilliseconds / 1000f:0.0}s\n{sb}"; File.WriteAllText(outFile, r); return r;
    }
    static string how = "";
    /// Is a lock really shut to somebody who has everything except what it asks for?
    public static string Shut(string budget = "9000")
    {
        var sb = new StringBuilder(); src = (Dictionary<string, string>)typeof(Game).GetField("src", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Game.I); foreach (var id in Game.I.RoomIds.Where(i => src[i].Contains(" lock {")).ToList())
        {
            var plan = new Room(src[id]); for (int y = 0; y < plan.h; y++) for (int x = 0; x < plan.w; x++) if (plan.g[x, y] is 'B' or 'C' or 'G') plan.g[x, y] = ' '; var doors = plan.doors.Values.Where(d => d.room != null && d.edge != null).ToList(); var lk = plan.markers.First(m => m.kind == "lock"); plan.dyn.Add(new DynSolid { box = new Box(lk.tx * 32, lk.ty * 32, lk.j.F("w", 1) * 32, lk.j.F("h", 3) * 32) });
            foreach (var from in doors) { var got = new HashSet<char> { from.id }; how = ""; Explore(plan, from, doors, all, got, new List<Marker>(), new HashSet<Marker>(), int.Parse(budget)); sb.Append($"{id} from {from.id}: reaches {string.Join("", got)}  {how}\n"); }
        }
        return sb.ToString();
    }
    class Node { public BeadMotor m; }
    static readonly Powers all = new Powers { sap = true, dash = true, glide = true, magnet = true, shell = true, dbljump = true, shrink = true, hook = true };
    static HashSet<char> Search(Room room, Door from, List<Door> doors, int budget) { var got = new HashSet<char> { from.id }; Explore(room, from, doors, all, got, new List<Marker>(), new HashSet<Marker>(), budget); return got; }
    /// Random play from one doorway, using the real movement code, until every door and every wanted marker has been touched or the budget is spent.
    static void Explore(Room room, Door from, List<Door> doors, Powers can, HashSet<char> got, List<Marker> want, HashSet<Marker> touched, int budget)
    {
        var rnd = new System.Random(7); float R() => (float)rnd.NextDouble(); var m0 = new BeadMotor { can = can }; if (from == null) { m0.b.x = room.spawn.x * 32 + 4; m0.b.y = room.spawn.y * 32 + 8; m0.grounded = true; }
        else { float floor = (from.y1 + 1) * 32 - 24; switch (from.edge)
        {
            case "left": m0.b.x = 3; m0.b.y = floor; m0.vx = 120; m0.grounded = true; break; case "right": m0.b.x = room.PxW - 27; m0.b.y = floor; m0.vx = -120; m0.grounded = true; break;
            case "top": m0.b.x = (from.x0 + from.x1 + 1) * 16 - 12; m0.b.y = 2; m0.vy = 100; break; default: m0.b.x = (from.x0 + from.x1 + 1) * 16 - 12; m0.b.y = room.PxH - 28; m0.vy = -795; break;
        } }
        m0.airJumps = can.dbljump ? 1 : 0; var nodes = new List<Node> { new Node { m = m0 } }; var seen = new HashSet<long>();
        for (int n = 0; n < budget; n++)
        {
            var dl = doors.Where(o => !got.Contains(o.id)).ToList(); var ml = want.Where(o => !touched.Contains(o)).ToList(); if (dl.Count + ml.Count == 0) return;
            Node s; float q = R(); if (q < .45f) s = nodes[rnd.Next(nodes.Count)]; else if (q < .75f) s = nodes[Mathf.Max(0, nodes.Count - 1 - rnd.Next(12))]; else { int g = rnd.Next(dl.Count + ml.Count); float X = g < dl.Count ? (dl[g].x0 + dl[g].x1 + 1) * 16 : ml[g - dl.Count].tx * 32 + 16, Y = g < dl.Count ? (dl[g].y0 + dl[g].y1 + 1) * 16 : ml[g - dl.Count].ty * 32 + 16, best = 1e9f; s = nodes[0]; for (int k = 0; k < 40; k++) { var c = nodes[rnd.Next(nodes.Count)]; float D = Mathf.Abs(c.m.b.cx - X) + Mathf.Abs(c.m.b.cy - Y); if (D < best) { best = D; s = c; } } }
            var m = Copy(s.m); int dir = rnd.Next(5) switch { 0 => 0, 1 or 2 => 1, _ => -1 }, dir2 = R() < .25f ? -dir : dir, down = R() < .1f ? 1 : R() < .06f ? -1 : 0; float len = Mathf.Lerp(.15f, 1.2f, R()), hold = R() < .6f ? 9 : Mathf.Lerp(.05f, .4f, R()), hop = R() < .4f ? Mathf.Lerp(.15f, .7f, R()) : 99, dash = R() < .3f ? Mathf.Lerp(0, .6f, R()) : 99, abil = R() < (s.m.mode == BeadMotor.Mode.Hang ? .6f : can.hook ? .3f : .12f) ? Mathf.Lerp(0, .5f, R() * R()) : 99; bool jump = R() < .72f, was = false; float turn = len * R();
            for (float t = 0; t < len; t += 1 / 60f)
            {
                bool j = jump && t < hold && !(t > hop - .04f && t < hop) || t >= hop; bool Now(float at) => t >= at && t < at + 1 / 60f; m.Step(new MoveInput { x = t < turn ? dir : dir2, y = down, jump = j, jumpP = j && !was, dashP = Now(dash), dash = Now(dash), abilityP = Now(abil) }, room, 1 / 60f); was = j;
                var b = m.b; if (b.cx < 0 || b.cx > room.PxW || b.cy < 0 || b.cy > room.PxH)
                {
                    string e = b.cx < 0 ? "left" : b.cx > room.PxW ? "right" : b.cy > room.PxH ? "bottom" : "top"; bool side = e is "left" or "right"; Door hit = null; float bd = 1e9f; foreach (var d in doors) if (d.edge == e) { float D = side ? Mathf.Abs((d.y0 + d.y1 + 1) * 16 - b.cy) : Mathf.Abs((d.x0 + d.x1 + 1) * 16 - b.cx); if (D < bd) { bd = D; hit = d; } } if (hit != null && got.Add(hit.id)) how = $"{room.id}:{hit.id} from ({s.m.b.x:0},{s.m.b.y:0}) {s.m.mode} v{s.m.vx:0},{s.m.vy:0} to ({b.x:0},{b.y:0}) {m.mode} v{m.vx:0},{m.vy:0} dyn {room.dyn.Count}"; break;
                }
                foreach (var k in ml) if (Mathf.Abs(k.tx * 32 + 16 - b.cx) < 40 && Mathf.Abs(k.ty * 32 + 16 - b.cy) < 44) touched.Add(k);
                char c = room.AtPx(b.cx, b.cy + b.h / 2 - 4); bool acid = c == '!' && !can.shell; if (c == '^' || acid) { if (m.small) break; if (m.vy >= 0 || m.grounded) { m.Release(); m.vy = -BeadMotor.PogoVel; m.airDashes = 1; m.airJumps = can.dbljump ? 1 : 0; m.jumping = false; m.grounded = false; } if (acid && room.AtPx(b.cx, b.cy) == '!') break; }
                if (m.mode == BeadMotor.Mode.Dash || m.mode == BeadMotor.Mode.Hook) continue; long key = (long)(b.cx / 16) * 100000 + (long)(b.cy / 16) * 10 + (m.grounded ? 1 : m.clinging ? 2 : m.airJumps > 0 ? 3 : 4) + (m.small ? 5 : 0); if (seen.Add(key)) nodes.Add(new Node { m = Copy(m) });
            }
        }
    }

    // ================================================================= the whole journey
    static readonly HashSet<string> have = new HashSet<string>(), flags = new HashSet<string>(), rooms = new HashSet<string>(); static int beads; static readonly List<string> diary = new List<string>(); class Leg { public string room; public char door; public HashSet<char> got = new HashSet<char>(); public HashSet<Marker> touched = new HashSet<Marker>(); public string tried = null; public Room plan; public bool done; } static readonly Dictionary<string, Leg> legs = new Dictionary<string, Leg>(); static readonly HashSet<string> taken = new HashSet<string>(); static Dictionary<string, string> src;
    /// Start with nothing in the first room; go wherever Bead can really go; pick up what is really in reach; repeat. Call until it says "finished". Bosses count as beaten when reached.
    public static string World(bool fresh, float sec, int budget)
    {
        if (fresh) { have.Clear(); flags.Clear(); rooms.Clear(); legs.Clear(); taken.Clear(); diary.Clear(); beads = 0; Game.Hold = true; src = (Dictionary<string, string>)typeof(Game).GetField("src", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Game.I); legs["fray_cradle:@"] = new Leg { room = "fray_cradle", door = '@' }; }
        if (budget < 0) { budget = -budget; foreach (var l in legs.Values) l.tried = null; }   // look again, harder, at everything unfinished
        var w = System.Diagnostics.Stopwatch.StartNew(); bool moved = true; while (moved)
        {
            moved = false; foreach (var leg in legs.Values.ToList())
            {
                if (leg.done) continue; string now = string.Join(",", have.OrderBy(x => x)) + "|" + beads + "|" + string.Join(",", flags.Where(f => src[leg.room].Contains("\"" + f + "\"")).OrderBy(x => x)); if (leg.tried == now) continue; if (w.ElapsedMilliseconds > sec * 1000) return $"... {rooms.Count} rooms, {legs.Count(l => l.Value.done)} of {legs.Count} doorways done, {have.Count} powers and keys, {beads} beads";
                leg.tried = now; moved = true; rooms.Add(leg.room); var plan = new Room(src[leg.room]); var can = new Powers { sap = have.Contains("sap"), dash = have.Contains("dash"), glide = have.Contains("glide"), magnet = have.Contains("magnet"), shell = have.Contains("shell"), dbljump = have.Contains("dbljump"), shrink = have.Contains("shrink"), hook = have.Contains("hook") };
                for (int y = 0; y < plan.h; y++) for (int x = 0; x < plan.w; x++) if (plan.g[x, y] == 'B' || plan.g[x, y] == 'G' && have.Contains("pound") || plan.g[x, y] == 'C' && have.Contains("comet")) plan.g[x, y] = ' ';
                foreach (var m in plan.markers) if (m.kind == "gate" && m.args.Length == 0 && !m.j.B("arena")) { var j = m.j; bool open = j.Has("flag") && flags.Contains(j.S("flag")) || j.Has("item") && have.Contains(j.S("item")) || j.Has("beads") && beads >= j.I("beads") || j.Has("ability") && have.Contains(j.S("ability")); if (!open) plan.dyn.Add(new DynSolid { box = new Box(m.tx * 32, m.ty * 32, j.F("w", 1) * 32, j.F("h", 3) * 32) }); }
                foreach (var m in plan.markers) if (m.kind == "lock" && !have.Contains(m.j.S("by"))) plan.dyn.Add(new DynSolid { box = new Box(m.tx * 32, m.ty * 32, m.j.F("w", 1) * 32, m.j.F("h", 3) * 32) });
                var doors = plan.doors.Values.Where(d => d.room != null && d.edge != null).ToList(); var want = plan.markers.Where(m => m.kind is "item" or "boss" or "gnarlknot" or "dash" or "finish" or "lever" or "npc" or "beadling" or "spindle" or "lore" or "ferry").ToList(); var hadM = new HashSet<string>(leg.touched.Select(m => m.Key(""))); var touched = new HashSet<Marker>(want.Where(m => hadM.Contains(m.Key("")))); doors.TryFindOut(leg.door, out var from);
                Explore(plan, from, doors, can, leg.got, want, touched, budget); leg.touched = touched; leg.plan = plan; leg.done = doors.All(d => leg.got.Contains(d.id) || d.id == leg.door) && touched.Count == want.Count;
                foreach (var d in doors) if (leg.got.Contains(d.id) && src.ContainsKey(d.room)) { string k = d.room + ":" + d.to; if (!legs.ContainsKey(k)) legs[k] = new Leg { room = d.room, door = d.to }; }
                foreach (var m in touched) if (!(m.kind == "item" && m.j.Has("by") && !have.Contains(m.j.S("by"))) && taken.Add(m.Key(leg.room))) Gain(m, leg.room);
            }
        }
        var all = src.Keys.Where(k => !k.StartsWith("__") && !k.StartsWith("test_")).ToList(); var miss = all.Where(k => !rooms.Contains(k)).ToList(); var notes = new List<string>(); foreach (var g in legs.Values.GroupBy(l => l.room)) { var plan = g.First().plan; if (plan == null) continue; var gotM = new HashSet<string>(g.SelectMany(l => l.touched).Select(m => m.Key(""))); foreach (var m in plan.markers.Where(m => m.kind is "item" or "boss" or "lever" or "npc" or "beadling" or "spindle" or "lore" or "ferry")) if (!gotM.Contains(m.Key(""))) notes.Add($"{g.Key}: {m.kind} {m.j.S("id")}{m.j.S("item")} at {m.tx},{m.ty} never reached"); }
        return $"finished: {rooms.Count} of {all.Count} rooms, {beads} great beads\n" + string.Join("\n", diary) + "\nrooms never entered: " + string.Join(" ", miss) + "\n" + string.Join("\n", notes);
    }
    static void TryFindOut(this List<Door> l, char id, out Door d) => d = l.Find(q => q.id == id);
    static void Gain(Marker m, string room)
    {
        void Get(J r) { string it = r.S("item"), id = r.S("id"); if (it == "ability" || it == "key") { if (have.Add(id)) diary.Add($"  + {id} ({room})"); } else if (it == "greatBead") { beads++; diary.Add($"  + GREAT BEAD {beads} ({room})"); } }
        switch (m.kind)
        {
            case "item": Get(m.j); break; case "dash": have.Add("dash"); diary.Add($"  + dash ({room})"); break; case "lever": flags.Add(m.j.S("flag")); diary.Add($"  lever {m.j.S("flag")} ({room})"); break;
            case "finish": have.Add("stitch"); diary.Add($"  + stitch ({room})"); break; case "npc": if (m.j.S("id") == "bobbin" && have.Add("lantern")) diary.Add($"  + lantern ({room})"); break;
            case "gnarlknot": case "boss": { string id = m.kind == "boss" ? m.j.S("id") : "gnarlknot"; flags.Add("boss_" + id); if (id == "firstbead") break; diary.Add($"  beat {id} ({room})"); var rw = DB.Bosses.TryGetValue(id, out var i) ? i["reward"] : null; if (rw != null) foreach (var r in rw.List ?? new List<J> { rw }) Get(r); break; }
        }
    }
}
