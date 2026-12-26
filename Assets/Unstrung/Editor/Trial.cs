using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Unstrung;

/// Playtests that run as fast as the machine allows, called while the game is in play mode.
public static class Trial
{
    static Game G => Game.I; static readonly List<string> log = new List<string>(); static bool hooked;
    static void Hook() { log.Clear(); if (hooked) return; hooked = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Log) return; var at = st.Split('\n').FirstOrDefault(l => l.Contains("Unstrung") && l.Contains(".cs")) ?? ""; string s = (t == LogType.Warning ? "W " : "E ") + m.Split('\n')[0] + (t == LogType.Warning ? "" : "  @" + at.Trim()); if (!log.Contains(s) && log.Count < 40) log.Add(s); }; }
    static string Log() => log.Count == 0 ? "clean" : string.Join("\n", log);
    static void Ready() { Hook(); Save.NoDisk = true; GameInput.Driven = true; GameInput.Drive.Clear(); AudioListener.volume = 0; Game.Hold = true; (typeof(Game).GetField("timers", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(G) as System.Collections.IList)?.Clear(); }

    const string Dlls = "ArtSource/devtools/work/dll/"; static readonly Dictionary<string, string> loaded = new Dictionary<string, string>();
    /// Load bosses from a private build, without recompiling the project. Remembered, so a restarted game picks them up again by itself.
    public static string Dll(string path) { var got = new List<string>(); foreach (var t in Assembly.Load(File.ReadAllBytes(path)).GetTypes()) { var b = (BossId)Attribute.GetCustomAttribute(t, typeof(BossId)); if (b == null) continue; Bosses.All[b.id] = t; loaded[b.id] = path; File.WriteAllText(Dlls + b.id + ".txt", path); got.Add(b.id); } return "loaded " + string.Join(" ", got); }
    static void Need(string id) { string f = Dlls + id + ".txt"; if (!File.Exists(f)) return; string p = File.ReadAllText(f); if (File.Exists(p) && (!loaded.TryGetValue(id, out var q) || q != p)) Dll(p); }
    /// Pick up art drawn since the game started: every sprite whose name starts with one of these.
    public static string Fresh(string prefixes)
    {
        const string A = "Assets/Unstrung/Resources/Art/"; int n = 0; AssetDatabase.StartAssetEditing(); try { foreach (var p in prefixes.Split(' ')) { string dir = Path.GetDirectoryName(A + p); if (!Directory.Exists(dir)) continue; foreach (var f in Directory.GetFiles(dir, Path.GetFileName(p) + "*.png")) { AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate); n++; } } AssetDatabase.ImportAsset(A + "art.txt", ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset(A + "rigs.txt", ImportAssetOptions.ForceUpdate); } finally { AssetDatabase.StopAssetEditing(); }
        Art.Reset(); Rig.Reset(); return n + " sprites";
    }

    /// Load every room of an area, let it live for a moment, and report anything that complained.
    public static string Rooms(string area, float sec = 1)
    {
        Ready(); G.god = true; var sb = new StringBuilder(); int n = 0; var w = System.Diagnostics.Stopwatch.StartNew();
        foreach (var id in G.RoomIds.Where(i => DB.AreaOf(i) == area).ToList()) { log.Clear(); n++; try { G.Warp(id); G.Sim(sec); } catch (Exception e) { log.Add("X " + e.GetType().Name + " " + e.Message + " @" + e.StackTrace.Split('\n').FirstOrDefault(l => l.Contains(".cs"))); } if (log.Count > 0) sb.Append(id + ":\n  " + string.Join("\n  ", log) + "\n"); }
        return $"{area}: {n} rooms in {w.ElapsedMilliseconds} ms\n{sb}";
    }

    // ================================================================= pictures
    static RenderTexture rt; const int W = 1600, H = 900;
    static Texture2D Shoot(int w = W, int h = H) { if (!rt) rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups(); var c = G.cam.cam; c.aspect = W / (float)H; c.targetTexture = rt; c.Render(); c.targetTexture = null; var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, small); var old = RenderTexture.active; RenderTexture.active = small; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(small); return t; }
    /// What the camera sees this instant.
    public static string Snap(string path) { Sheet(new List<Texture2D> { Shoot() }, path, 1); return Log(); }
    static void Sheet(List<Texture2D> l, string path, int cols) { int w = l[0].width, h = l[0].height, rows = (l.Count + cols - 1) / cols; var s = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false); for (int i = 0; i < l.Count; i++) { s.SetPixels(i % cols * w, (rows - 1 - i / cols) * h, w, h, l[i].GetPixels()); UnityEngine.Object.DestroyImmediate(l[i]); } Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, s.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(s); }
    /// Rooms side by side: "room" or "room:tx,ty" to put Bead somewhere.
    /// Drive Bead from a script ("0:Right;.5:;.8:Right+Jump") and take a picture every dt seconds, cropped round Bead (or, with crop 0, the whole view).
    public static string Film(string room, int tx, int ty, string script, float start, float dt, int n, string path, int cols = 6, int crop = 110, string before = "")
    {
        try
        {
            Ready(); G.god = before != "mortal"; if (G.room.id != room) G.Warp(room); if (before != "all") { } else { foreach (var a in "sap dash dashUp glide magnet shell pound comet dbljump shrink hook shard howl unravel stitch glideUp stitchUp dbljumpUp cometUp howlUp shardUp".Split((char)32)) G.save.abilities[a] = 1; G.Refresh(); }
            G.bead.Place(tx * 32 + 4, ty * 32 + 8); G.bead.Refill(); G.cam.Snap(new Vector2(G.bead.cx, G.bead.cy), G.room); GameInput.Driven = true; GameInput.Drive.Clear(); G.Sim(.15f); var steps = script.Split(';').Select(q => q.Split(':')).Select(q => (t: float.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture), k: q[1])).ToList(); var l = new List<Texture2D>(); var log = new System.Text.StringBuilder(); float now = 0, next = start; int at = 0, first = (int)(start / (1 / 60f));
            for (int i = 0; l.Count < n && i < 3000; i++) { while (at < steps.Count && steps[at].t <= now + 1e-4f) { GameInput.Drive.Clear(); foreach (var k in steps[at].k.Split('+')) if (k != "") GameInput.Drive.Add((GameInput.B)Enum.Parse(typeof(GameInput.B), k)); at++; } G.Sim(1 / 120f); now += 1 / 60f; if (now + 1e-4f < next) continue; next += dt; var p = Shoot(); var m = G.bead.m; log.Append($"{now:0.00} hp{G.save.hp} yarn{G.bead.Yarn:0}{(G.Dark ? " DARK" : "")}{(G.bead.Waking ? " WAKING" : "")}{(G.bead.dead ? " DEAD" : "")} {m.mode} x{m.b.cx:0} y{m.b.cy:0} v{m.vx:0},{m.vy:0}{(m.grounded ? " g" : "")}\n"); if (crop > 0) { var v = G.cam.cam.WorldToViewportPoint(new Vector3(G.bead.cx / 32, -G.bead.cy / 32, 0)); int c = crop, X = Mathf.Clamp((int)(v.x * p.width), c, p.width - c), Y = Mathf.Clamp((int)(v.y * p.height), c, p.height - c); var q = new Texture2D(c * 2, c * 2, TextureFormat.RGB24, false); q.SetPixels(p.GetPixels(X - c, Y - c, c * 2, c * 2)); q.Apply(); UnityEngine.Object.DestroyImmediate(p); p = q; } l.Add(p); }
            GameInput.Drive.Clear(); Sheet(l, path, cols); return log + Log();
        }
        catch (Exception e) { GameInput.Drive.Clear(); return "X " + (e.InnerException ?? e) + "\n" + Log(); }
    }
    /// Beat a keeper where it lives, walk to what it leaves, sit through the memory, and see that everything promised was given.
    public static string Gift(string ids)
    {
        Ready(); var o = new System.Text.StringBuilder(); foreach (var id in ids.Split(' ')) try
        {
            var info = DB.Bosses[id]; var gift = Relic.PowerIn(info["reward"]); G.save = new Save(); foreach (var a in "sap dash dashUp dbljump glide shell magnet hook unravel".Split(' ')) if (a != gift.S("id")) G.save.abilities[a] = 1; G.Refresh(); G.god = true; G.Warp(Home(id)); G.Sim(.2f); var bo = G.ents.OfType<Boss>().First(); var want = bo.arena; { float px = bo.arena.x + bo.arena.w * .3f; G.bead.Place(px, G.room.Blocked(px, G.bead.m.b.y, 24, 24) ? bo.b.y + bo.b.h - 26 : G.bead.m.b.y); } G.Sim(.3f); if (!bo.dead) bo.StartFight(); float t = 0; while (G.cutscene != null && t < 12) { G.Sim(.05f); t += .05f; }
            for (int i = 0; i < 400 && !bo.dead; i++) { bo.Hurt(60, 1, "thread"); G.Sim(.1f); } bool locked = G.arenaLock; Relic r = null; for (int i = 0; i < 80 && r == null; i++) { G.Sim(.05f); r = G.ents.OfType<Relic>().FirstOrDefault(); } if (r == null) { o.Append($"{id}: NO RELIC (dead {bo.dead})\n"); continue; } G.Sim(2.2f); bool stuck = G.room.Blocked(r.b.x + 10, r.b.y + 10, r.b.w - 20, r.b.h - 14); float gone = Mathf.Abs(r.cx - G.bead.cx); G.bead.Place(r.cx - 12, r.b.y + r.b.h - 25); string card = ""; bool tale = false, shown = false;
            for (int i = 0; i < 900 && !(r.dead && G.mode == Game.Mode.Play && !G.hud.Card); i++) { GameInput.Drive.Clear(); if (i % 20 == 0) GameInput.Drive.Add(GameInput.B.Confirm); tale |= G.mode == Game.Mode.Story; shown |= G.hud.Card; G.Sim(1 / 30f); } GameInput.Drive.Clear(); G.Sim(3); var miss = (info["reward"].List).Where(q => q.S("item") == "greatBead" && !G.save.items.Has("greatBead_" + q.S("id"))).Select(q => "great bead").ToList(); if (!G.save.Can(gift.S("id"))) miss.Add(gift.S("id"));
            o.Append($"{id}: {(miss.Count == 0 && !G.arenaLock && !stuck && shown ? "ok" : "PROBLEM")}  gives {gift.S("id")}{(miss.Count > 0 ? " MISSING " + string.Join(",", miss) : "")}  gates shut {locked} then {G.arenaLock}, memory {tale}, card {shown}, relic {gone:0} px away{(stuck ? " IN A WALL" : "")}\n");
        } catch (Exception e) { o.Append(id + ": X " + e.Message + " " + e.StackTrace.Split('\n')[0] + "\n"); } return o + Log();
    }
    /// A simple runner against the Shears: right, jump at walls and gaps, dash at the top. `slack` = seconds lost now and then.
    public static string Chase(float slack, int seed)
    {
        Ready(); G.god = false; G.save = new Save { maxHp = 5, hp = 5 }; G.save.abilities["dash"]++; G.save.Set("sc_shears"); G.Refresh(); G.Warp("fray_tangle", '1'); var b = G.bead; var R = G.room; var rnd = new System.Random(seed); float now = 0, idle = 0, min = 1e9f, hold = 0; int hits = 0, hp = G.save.hp, deaths = 0; var where = new List<int>(); Shears sh = null;
        bool Solid(float x, float y) => R.Blocked(x - 1, y - 1, 2, 2); bool Ground(float x) { for (float y = b.cy; y < b.cy + 150; y += 16) if (Solid(x, y)) return true; return false; }
        for (int i = 0; i < 60 * 100; i++)
        {
            GameInput.Drive.Clear(); var m = b.m; if (sh == null || sh.dead) sh = G.ents.OfType<Shears>().FirstOrDefault(); if (sh == null || sh.Mode != "wait" && sh.Mode != "run") break; if (sh.Mode == "run") min = Mathf.Min(min, b.cx - sh.Tip); if (idle > 0) idle -= 1 / 60f; else
            {
                GameInput.Drive.Add(GameInput.B.Right); bool wall = Solid(b.cx + 34, b.cy) || Solid(b.cx + 34, b.cy - 30) && Solid(b.cx + 34, b.cy + 8), gap = !Ground(b.cx + 20);
                if (m.grounded) { if (hold <= 0 && (wall || gap)) hold = .5f; else if (hold <= 0 && slack > 0 && rnd.NextDouble() < .006) idle = slack; } if (hold > 0) { hold -= 1 / 60f; if (!m.grounded || hold > .3f) GameInput.Drive.Add(GameInput.B.Jump); if (m.grounded && hold < .3f) hold = 0; } if (!m.grounded && m.vy > 40 && !Ground(b.cx + 6) && !Ground(b.cx + 60)) GameInput.Drive.Add(GameInput.B.Dash);
            }
            G.Sim(1 / 120f); now += 1 / 60f; if (b.dead) { deaths++; where.Add(-(int)(b.cx / 32)); break; } if (G.save.hp < hp) { hits++; where.Add((int)(b.cx / 32)); } hp = G.save.hp;
        }
        GameInput.Drive.Clear(); return $"slack {slack} seed {seed}: {(sh == null || sh.Mode == "run" || sh.Mode == "wait" ? "NOT done" : "done")} in {now:0.0}s at tile {b.cx / 32:0}/{R.PxW / 32}, hits {hits} [{string.Join(",", where)}], closest {min:0} px, hp {G.save.hp}. " + Log();
    }
    /// Leave every spiked room of an area alone for a while: which enemies end up on the pins with nobody near them?
    public static string Pins(string areas, float sec)
    {
        Ready(); G.god = true; var src = (Dictionary<string, string>)typeof(Game).GetField("src", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(G); var o = new System.Text.StringBuilder(); int rooms = 0, foes = 0, lost = 0;
        foreach (var id in G.RoomIds.Where(i => areas.Split(' ').Contains(DB.AreaOf(i))).ToList()) { int at = src[id].IndexOf("\ntiles"); if (at < 0 || src[id].IndexOf('^', at) < 0) continue; G.save.fallen.Clear(); G.Warp(id); G.bead.dead = true; rooms++; var all = G.ents.OfType<Foe>().Select(f => (f, f.x, f.y)).ToList(); foes += all.Count; G.Sim(sec); foreach (var (f, x, y) in all) if (f.dead) { lost++; o.Append($"{id}: {f.def.id} ({f.def.behavior}) from {x / 32:0},{y / 32:0} died at {f.x / 32:0},{f.y / 32:0} hp {f.hp}\n"); } G.bead.dead = false; }
        G.save.fallen.Clear(); return $"{rooms} rooms, {foes} enemies, {lost} lost\n{o}" + Log();
    }
    /// Stand an enemy beside a pit of pins and hit it in: does it die, and how far does an ordinary hit send it?
    public static string Shove(string ids)
    {
        Ready(); G.god = true; var o = new System.Text.StringBuilder(); foreach (var id in ids.Split(' '))
        {
            G.Warp("fray_cradle"); G.Sim(.7f); G.bead.Place(200, 500); foreach (var e in G.ents) if (e is Foe) e.dead = true; for (int x = 34; x < 38; x++) G.room.g[x, 14] = '^'; var f = Foe.At(G, id, 32, 14); G.Add(f); G.Sim(.05f); float x0 = f.x, far = 0, up = 0, y0 = f.y; f.Hurt(1, 1, "bonk"); for (int i = 0; i < 60 && !f.dead; i++) { G.Sim(1 / 60f); far = Mathf.Max(far, f.x - x0); up = Mathf.Max(up, y0 - f.y); } o.Append($"{id} w{f.def.weight} went {far:0}px up {up:0} {(f.dead ? "DIED hp " + f.hp : "alive")}\n");
        }
        G.save.fallen.Clear(); return o + Log();
    }
    /// Faces("room room", path): each room's foes as they are met, Bead standing a little way off, after a few seconds of life.
    public static string Faces(string rooms, string path, int cols = 2, float sec = 1.4f)
    {
        Ready(); G.god = true; var l = new List<Texture2D>(); foreach (var r in rooms.Split(' ')) { var q = r.Split(':'); G.Warp(q[0]); G.Sim(.1f); var f = G.ents.OfType<Foe>().Where(e => !e.dead && !(e is Boss)).ToList(); if (f.Count == 0) continue; var best = q.Length > 1 ? f.FirstOrDefault(e => e.def.id.Contains(q[1])) ?? f[0] : f.OrderByDescending(a => f.Count(b => Mathf.Abs(a.cx - b.cx) < 420 && Mathf.Abs(a.cy - b.cy) < 220)).First();
            for (int k = 3; k < 9; k++) { int tx = (int)((best.cx + (k % 2 == 0 ? 1 : -1) * k * 32) / 32), ty = (int)(best.cy / 32); for (int d = 0; d < 7; d++) if (G.room.At(tx, ty + d) == ' ' && Room.Solid(G.room.At(tx, ty + d + 1))) { G.bead.Place(tx * 32 + 4, (ty + d) * 32 + 8); k = 99; break; } } G.cam.Snap(new Vector2(G.bead.cx, G.bead.cy), G.room); G.Sim(sec); l.Add(Shoot(960, 540)); } Sheet(l, path, cols); return Log();
    }
    public static string Look(string rooms, string path, int cols = 2) { Ready(); G.god = true; var l = new List<Texture2D>(); foreach (var r in rooms.Split(' ')) { var q = r.Split(':'); G.Warp(q[0]); if (q.Length > 1) { var p = q[1].Split(','); G.bead.Place(int.Parse(p[0]) * 32 + 4, int.Parse(p[1]) * 32 + 8); G.cam.Snap(new Vector2(G.bead.cx, G.bead.cy), G.room); } G.Sim(1.2f); l.Add(Shoot(960, 540)); } Sheet(l, path, cols); return Log(); }

    // ================================================================= bosses
    static Boss boss; static string Home(string id) => G.RoomIds.FirstOrDefault(r => G.Plan(r).markers.Any(m => m.kind == "boss" && m.j.S("id") == id || m.kind == id));
    public static int Polish;
    static void Enter(string id, int phase, float dx, string room, string abilities = "sap dash dbljump glide")
    {
        Ready(); Need(id); G.god = true; G.save = new Save(); G.save.polish = Polish; G.save.Set("trio_ready"); G.save.Set("met_" + id); foreach (var a in abilities.Split(' ')) G.save.abilities[a] = 1; G.Refresh(); string at = room == "echo" ? null : room != "" ? room : Home(id); if (at == null) G.Lab(id); else G.Warp(at); G.Sim(.1f); boss = G.ents.OfType<Boss>().FirstOrDefault(b => b.id == id); if (boss == null) throw new Exception("boss did not appear in " + (at ?? "echo"));
        G.bead.Place(Mathf.Clamp(boss.cx + dx, boss.arena.x + 40, boss.arena.x + boss.arena.w - 60), boss.floorY - 24); G.bead.m.grounded = true; if (boss.mode == "dormant") boss.StartFight(); for (int i = 0; i < 90 && boss.mode == "intro"; i++) G.Sim(.1f); for (int p = 1; p < phase && p - 1 < boss.cfg.phases.Length; p++) { float goal = boss.maxHp * boss.cfg.phases[p - 1]; for (int n = 0; n < 200 && boss.hp > goal && boss.mode == "fight"; n++) { boss.Hurt(Mathf.Max(1, boss.hp - goal + 1), 1, "spell"); if (boss.hp > goal) G.Sim(.1f); } for (int i = 0; i < 60; i++) G.Sim(.1f); if (boss.hp > goal) throw new Exception("could not reach phase " + (p + 1)); } if (boss.mode != "fight") throw new Exception("boss is in mode " + boss.mode);
    }
    static List<Attack> Moves() => ((IEnumerable<Attack>)boss.GetType().GetMethod("Attacks", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(boss, null)).ToList();
    /// One attack, drawn at the given seconds after it starts. attack "" shows the boss asleep, "intro" its entrance, "stagger", "die".
    public static string Strip(string id, string attack, string times, string path, int phase = 1, float dx = -260, string room = "", int cols = 3)
    {
        try
        {
            bool again = attack == "met"; if (again) attack = "intro"; if (attack is "" or "intro") { Ready(); Need(id); G.god = true; G.save = new Save(); G.save.Set("trio_ready"); if (again) G.save.Set("met_" + id); G.Refresh(); G.Warp(room != "" ? room : Home(id)); G.Sim(.1f); boss = G.ents.OfType<Boss>().First(b => b.id == id); G.bead.Place(Mathf.Clamp(boss.cx + dx, 60, G.room.PxW - 60), boss.floorY - 24); if (attack == "intro") boss.StartFight(); }
            else { Enter(id, phase, dx, room); if (attack == "die") boss.BeginDeath(); else if (attack[0] == '@') boss.Interrupt((System.Collections.IEnumerator)boss.GetType().GetMethod(attack.Substring(1), BindingFlags.NonPublic | BindingFlags.Instance).Invoke(boss, null)); else if (attack[0] == '#') boss.Show(int.Parse(attack.Substring(1))); else if (attack == "stagger") boss.Interrupt((System.Collections.IEnumerator)boss.GetType().GetMethod("Staggered", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(boss, null)); else { var m = Moves(); var a = m.Find(q => q.name == attack); if (a == null) return "no attack " + attack + ". Has: " + string.Join(" ", m.Select(q => q.name)); boss.Interrupt(a.fn()); } }
            var l = new List<Texture2D>(); float now = 0; foreach (var s in times.Split(',')) { float t = float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); G.Sim(t - now); now = t; l.Add(Shoot(800, 450)); } Sheet(l, path, cols); return Log();
        }
        catch (Exception e) { return "X " + (e.InnerException ?? e) + "\n" + Log(); }
    }
    /// A long fight against a Bead that runs about and swings but cannot be hurt. Reports the mix of attacks, stuck scripts, escapes and errors.
    public static string Soak(string id, float sec = 45, int phase = 1, string room = "", bool god = true)
    {
        try
        {
            Enter(id, phase, -300, room); G.god = god; var mix = new SortedDictionary<string, int>(); var last = typeof(Boss).GetField("history", BindingFlags.NonPublic | BindingFlags.Instance); int seen = -1; float still = 0, longest = 0, t = 0, outT = 0, hits = 0; string cur = "", stuck = ""; object prev = null; var rnd = new System.Random(5); var a = boss.arena; float minHp = boss.maxHp; int coats = G.save.hp;
            for (; t < sec && !boss.dead; t += .1f)
            {
                if (rnd.NextDouble() < .25) { GameInput.Drive.Clear(); bool toward = rnd.NextDouble() < .62; if (rnd.NextDouble() < .85) GameInput.Drive.Add(boss.cx > G.bead.cx == toward ? GameInput.B.Right : GameInput.B.Left); if (rnd.NextDouble() < .3) GameInput.Drive.Add(GameInput.B.Jump); if (rnd.NextDouble() < .12) GameInput.Drive.Add(GameInput.B.Dash); } if (Mathf.Abs(boss.cx - G.bead.cx) < boss.w / 2 + 90) { if (!GameInput.Drive.Remove(GameInput.B.Attack)) GameInput.Drive.Add(GameInput.B.Attack); }
                if (god) boss.hp = Mathf.Max(boss.hp, boss.maxHp * (phase - 1 < boss.cfg.phases.Length ? boss.cfg.phases[phase - 1] : 0) + 30); G.Sim(.1f); var h = (List<string>)last.GetValue(boss); string key = string.Join(",", h); if (h.Count > 0 && key != (string)prev) { prev = key; cur = h[h.Count - 1]; mix[cur] = mix.TryGetValue(cur, out var n) ? n + 1 : 1; still = 0; } else still += .1f; if (still > longest) { longest = still; stuck = cur; }
                if (boss.cx < a.x - 40 || boss.cx > a.x + a.w + 40 || boss.cy < a.y - 700 || boss.cy > a.y + a.h + 80) outT += .1f; minHp = Mathf.Min(minHp, boss.hp); if (!god && G.save.hp < coats) { hits += coats - G.save.hp; G.save.hp = coats; }
            }
            GameInput.Drive.Clear(); return $"{id} p{phase}: {t:0}s {(boss.dead ? "dead " : "")}mode {boss.mode} | " + string.Join(" ", mix.Select(k => k.Key + ":" + k.Value)) + $" | longest {longest:0.0}s ({stuck}) | outside {outT:0.0}s | hits taken {hits} | ents {G.ents.Count}\n" + Log();
        }
        catch (Exception e) { return "X " + (e.InnerException ?? e) + "\n" + Log(); }
    }
    /// How a fight moves: how much of it is off the floor, how much of the arena it uses, how fast it goes, and how it hurts. With a path: a sheet of what it looks like, one picture every `every` seconds.
    public static string Drama(string id, int phase = 1, float sec = 40, string path = "", float every = 1.5f)
    {
        try
        {
            Enter(id, phase, -300, ""); G.god = true; var rnd = new System.Random(5); var a = boss.arena; var last = typeof(Boss).GetField("history", BindingFlags.NonPublic | BindingFlags.Instance); var seen = new HashSet<string>(); var cells = new Dictionary<int, int>(); var l = new List<Texture2D>(); int n = 0, up = 0, high = 0, still = 0, shots = 0, zones = 0, sides = 0; float far = 0, px = boss.cx, py = boss.cy, next = .5f, top = 0; bool left = boss.cx < G.bead.cx;
            for (float t = 0; t < sec && !boss.dead; t += .05f)
            {
                if (rnd.NextDouble() < .13) { GameInput.Drive.Clear(); bool toward = rnd.NextDouble() < .62; if (rnd.NextDouble() < .85) GameInput.Drive.Add(boss.cx > G.bead.cx == toward ? GameInput.B.Right : GameInput.B.Left); if (rnd.NextDouble() < .3) GameInput.Drive.Add(GameInput.B.Jump); }
                boss.hp = Mathf.Max(boss.hp, boss.maxHp * (phase - 1 < boss.cfg.phases.Length ? boss.cfg.phases[phase - 1] : 0) + 30); G.Sim(.05f); n++; var h = (List<string>)last.GetValue(boss); if (h.Count > 0) seen.Add(h[h.Count - 1]);
                float lift = boss.floorY - (boss.b.y + boss.b.h); if (lift > 40) up++; if (lift > 170) high++; float v = Vector2.Distance(new Vector2(px, py), new Vector2(boss.cx, boss.cy)); far += v; top = Mathf.Max(top, v / .05f); if (v < 1.2f) still++; px = boss.cx; py = boss.cy;
                int cx = Mathf.Clamp((int)((boss.cx - a.x) / a.w * 6), 0, 5), cy = Mathf.Clamp((int)((boss.floorY - boss.cy) / 130), 0, 3), key = cy * 6 + cx; cells[key] = cells.TryGetValue(key, out var c) ? c + 1 : 1; if (left != boss.cx < G.bead.cx) { left = !left; sides++; }
                foreach (var e in G.ents) if (e is Shot s && !s.friendly && !s.dead) { shots++; break; } if (boss.hits.Count > 0) zones++;
                if (path != "" && t >= next && l.Count < 24) { next += every; l.Add(Shoot(640, 360)); }
            }
            GameInput.Drive.Clear(); if (path != "") Sheet(l, path, 4); int used = cells.Count(k => k.Value > n * .012f); float most = cells.Values.Max() / (float)n;
            return $"{id,-14} p{phase}  off floor {100 * up / n,3}%  high {100 * high / n,3}%  still {100 * still / n,3}%  avg {far / sec,4:0} top {top,5:0} px/s  arena cells {used,2}/24 (most in one {most * 100,3:0}%)  swaps sides {sides,2}  shots {100 * shots / n,3}%  strikes {100 * zones / n,3}%  moves {seen.Count}: {string.Join(" ", seen)}";
        }
        catch (Exception e) { return "X " + id + " " + (e.InnerException ?? e).Message; }
    }
}

/// Test only: walks a boss round the arena by its Crawl().
public static class Chainer { public static System.Collections.IEnumerator Go(Boss b, MethodInfo crawl, float ceil) { foreach (var (side, at, speed) in new[] { ("right", 260f, 700f), ("ceil", 900f, 700f), ("ceil", 420f, 900f), ("left", 240f, 700f), ("floor", 700f, 700f) }) yield return (System.Collections.IEnumerator)crawl.Invoke(b, new object[] { side, at, speed, ceil, 0 }); while (true) yield return .5f; } }
