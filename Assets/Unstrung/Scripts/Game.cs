using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// Owns everything: the 120 Hz simulation, room flow, lighting, saving and what mode we are in.
    public class Game : MonoBehaviour
    {
        public enum Mode { Title, Play, Dead, Story } public Mode mode = Mode.Title; public static Game I;
        public Save save; public Stats stats; public Bead bead; public Room room; public Look look; public Fx fx; public Sound snd; public CameraRig cam; public Hud hud; public Cutscene scene; public Transform actors; public readonly List<Ent> ents = new List<Ent>();
        /// How fast creatures live. A little under 1, so that a rolling ball can read them.
        public static float Pace = .9f; public bool arenaLock, god; public string cutscene; public bool frozen => stop > 0;
        /// Bead cannot act: someone is talking, something is happening, or the screen is dark.
        public bool Locked => mode != Mode.Play || cutscene != null || busy || hud.Speaking || hud.Holding; public bool Safe => mode != Mode.Play || cutscene != null || busy || hud.Speaking || hud.Holding;
        readonly List<Ent> adding = new List<Ent>(); readonly Dictionary<string, string> src = new Dictionary<string, string>(); Scenery scenery; Transform world; Light2D sun;
        float acc, stop, slowT, slowK = 1, peekT, fade = 1, fadeTo = 1, fadeRate = 4, crossT, deadT, coachT; Action onBlack; bool busy; public int steps; string shownArea = "";

        void Awake()
        {
            I = this; Application.targetFrameRate = 120; QualitySettings.vSyncCount = 1; Save.NoDisk |= Application.isBatchMode; world = Kit.Node("world", transform); actors = Kit.Node("actors", world);
            Sound.MusicVol = PlayerPrefs.GetFloat("music", .7f); Sound.SfxVol = PlayerPrefs.GetFloat("sfx", .85f); CameraRig.Shake = PlayerPrefs.GetInt("shake", 1) == 1; GameInput.Rumble = PlayerPrefs.GetInt("rumble", 1) == 1;
            foreach (var a in Resources.LoadAll<TextAsset>("Rooms")) foreach (var kv in Room.LoadSources(a.text)) src[kv.Key] = kv.Value;
            DB.Minion("{\"id\":\"fray_pincushion\",\"name\":\"Pincushion\",\"area\":\"fray\",\"behavior\":\"shooter\",\"hp\":16,\"dmg\":1,\"glints\":5,\"size\":[48,36],\"weight\":60,\"kills\":6,\"journal\":\"Once held every pin in the workbox. Now it gives them back, one at a time, point first.\",\"params\":{\"arc\":true,\"count\":3,\"spread\":0.45,\"interval\":2.1,\"tele\":0.5,\"gravity\":1100,\"speed\":330,\"projArt\":\"needle\",\"projR\":6,\"sight\":420}}");
            save = new Save(); stats = new Stats(save); fx = new Fx(transform); snd = new Sound(transform); cam = new CameraRig(transform); hud = new Hud(this, gameObject); scene = new Cutscene(this); sun = Art.Lamp(transform, Color.white, 1, 0, default, true); bead = new Bead(this, transform); bead.m.Broke = Crumble; Refresh(); ToTitle(true);
        }

        // ================================================================= flow
        public void ToTitle(bool now = false)
        {
            void Go() { Settle(); Dev.Stop(this); mode = Mode.Title; echo = null; cutscene = null; save = new Save(); Refresh(); bead.Revive(); Load("fray_end"); bead.m.facing = 1; hud.Title(); snd.Music("title"); }
            if (now) { Go(); fade = 1; fadeTo = 0; fadeRate = 1; } else Black(Go);
        }
        /// Start a new thread, or pick one back up.
        public void Begin(int slot, bool fresh, bool brittle = false)
        {
            snd.Play("confirm"); Black(() =>
            {
                timers.Clear(); echo = null; cutscene = null; save = fresh ? new Save { slot = slot, brittle = brittle } : Save.Load(slot); shownArea = ""; Refresh(); if (fresh || save.hp <= 0) save.hp = save.maxHp; save.Write();
                if (fresh) { mode = Mode.Story; hud.Story("", DB.Story.Strings("intro"), "intro", null, () => Black(Wake)); snd.Music("title"); } else Wake();
            });
        }
        void Wake() { mode = Mode.Play; bead.Revive(); hud.Playing(); string at = save.bench != "" ? save.bench : save.room; Load(src.ContainsKey(at) ? at : Save.First); AtBench(); snd.Music(room.music); }
        void AtBench() { foreach (var e in ents) if (e is Spindle) { bead.Place(e.cx - 12, e.b.y + e.b.h - 24); cam.Snap(new Vector2(bead.cx, bead.cy), room); } bead.m.grounded = true; }
        void Black(Action a, float rate = 5) { if (busy) return; busy = true; onBlack = a; fadeTo = 1; fadeRate = rate; }
        /// The credits, from the title screen.
        public void Credits() => Black(() => { mode = Mode.Story; hud.Story("", new string[0], "moon", DB.Story.Strings("credits"), () => ToTitle()); snd.Music("credits"); });
        /// One of the three: A (Selene restrung), B (the thread bitten through), C (first light).
        public void Ending(string kind)
        {
            if (echo != null || cutscene == "ending") return; cutscene = "ending"; save.endings[kind] = 1; save.Set("ending_" + kind); save.Write(); int s = save.slot; var e = DB.Story["endings"][kind];
            After(3.2f, () => Black(() => { Settle(); mode = Mode.Story; cutscene = null; hud.Story(e.S("title"), e.Strings("pages"), kind, DB.Story.Strings("credits"), () => Black(() => { save.hp = save.maxHp; Wake(); })); snd.Music(kind == "A" ? "ending_a" : kind == "B" ? "ending_b" : "credits"); }, .8f));
        }

        /// Turn the page: paintings and a few lines, then back to exactly where Bead was.
        public void Tale(string art, string[] lines, Action done) => Black(() => { mode = Mode.Story; hud.Story("", lines, art, null, () => Black(() => { mode = Mode.Play; hud.Playing(); if (snd.Track != room.music) snd.Music(room.music); done?.Invoke(); }, 2.5f)); snd.Music("title"); }, 2.2f);
        /// The floor below a place. And: somewhere on solid ground that Bead can certainly reach.
        public Vector2 Under(float x, float y) { while (y < room.PxH - 40 && !room.Blocked(x - 2, y, 4, 4) && room.OnewayLanding(x - 2, 4, y, y + 8) == null) y += 4; return new Vector2(x, Mathf.Round(y / 32) * 32); }
        public Vector2 Footing()
        {
            foreach (var (sx, sy) in new[] { (bead.safe.x + 12, bead.safe.y + 24), (bead.cx, Under(bead.cx, bead.cy).y) }) { int d = sx < room.PxW / 2 ? 1 : -1; foreach (int off in new[] { 112, 84, -112, 56, -84, 28, -56, -28, 0, 168, -168, 224, -224 }) { float X = sx + d * off; if (X > 60 && X < room.PxW - 60 && !room.Blocked(X - 24, sy - 70, 48, 66) && (room.Blocked(X - 16, sy + 1, 32, 3) || room.OnewayLanding(X - 16, 32, sy - 1, sy + 3) != null)) return new Vector2(X, sy); } } return new Vector2(bead.safe.x + 12, bead.safe.y + 24);
        }

        // ---- things that happen a little later, in simulation time
        class Later { public float t; public Action act; public bool must; } readonly List<Later> timers = new List<Later>();
        /// `must`: a reward. It is handed over early rather than lost if the player leaves.
        public void After(float sec, Action act, bool must = false) => timers.Add(new Later { t = sec, act = act, must = must });
        void Timers(float dt) { if (hud.Holding || hud.Speaking) return; for (int i = 0; i < timers.Count; i++) { var l = timers[i]; if ((l.t -= dt) > 0) continue; timers.RemoveAt(i--); l.act(); } }
        void Settle() { if (mode == Mode.Play) { var l = timers.FindAll(t => t.must); timers.Clear(); foreach (var t in l) t.act(); if (echo == null) save.Write(); } timers.Clear(); }

        // ================================================================= rooms
        public void Load(string id, char door = ' ')
        {
            if (!src.ContainsKey(id)) { Debug.LogError("no such room: " + id); return; } foreach (var e in ents) e.Remove(); foreach (var e in adding) e.Remove(); ents.Clear(); adding.Clear(); scene.Stop(); cracks.Clear(); fx.Clear(); scenery?.Remove(); arenaLock = false; prompt = null; hud.Prompt(null); hud.Boss(null); cam.focus = null; cam.foe = null;
            room = new Room(src[id]); look = Look.For(room.look); Mend(id); scenery = new Scenery(room, look, world); Light(); if (echo == null) { if (!save.seen.Contains(id)) save.seen.Add(id); save.room = id; }
            Enter(door); foreach (var m in room.markers) if (mode != Mode.Title || m.kind is "deco" or "foe" or "spindle" or "lantern") Spawn(m); if (mode != Mode.Title) Toy.Scatter(this); if (save.tangleRoom == id && mode == Mode.Play) Add(new Tangle(this, save.tangleX, save.tangleY)); Flush();
            cam.SetZoom(room.zoom, true); cam.Snap(new Vector2(bead.cx, bead.cy), room); fx.Air(look.id, room.sky || room.open); for (int i = 0; i < 70; i++) fx.Motes(cam.cam.transform.position, look.key, .06f); crossT = .2f;
            if (mode == Mode.Play) { Announce(); Scenes.Enter(this, id); if (snd.Track != room.music && !(snd.Track == "victory" && DB.AreaOf(id) == room.look)) snd.Music(room.music); }
        }
        void Announce() { string a = room.look; if (echo != null || a == shownArea || !DB.Areas.TryGetValue(a, out var j)) return; shownArea = a; bool first = !save.Has("area_" + a); save.Set("area_" + a); hud.Area(j.S("name"), j.S("sub"), first); }
        void Enter(char door)
        {
            var b = bead.m.b; if (door != ' ' && room.doors.TryGetValue(door, out var d))
            {
                float vx = bead.m.vx, vy = bead.m.vy, floor = (d.y1 + 1) * 32 - b.h, mid = Mathf.Clamp(b.cx, 0, 1e9f); switch (d.edge)
                {
                    case "left": bead.Place(3, floor); bead.m.vx = Mathf.Max(vx, 120); bead.m.facing = 1; bead.m.vy = Mathf.Min(vy, 0); bead.m.grounded = true; break;
                    case "right": bead.Place(room.PxW - b.w - 3, floor); bead.m.vx = Mathf.Min(vx, -120); bead.m.facing = -1; bead.m.vy = Mathf.Min(vy, 0); bead.m.grounded = true; break;
                    case "top": bead.Place((d.x0 + d.x1 + 1) * 16 - b.w / 2, 2); bead.m.vx = vx * .5f; bead.m.vy = Mathf.Max(vy, 100); break;
                    default: bead.Place((d.x0 + d.x1 + 1) * 16 - b.w / 2, room.PxH - b.h - 4); bead.m.vx = vx; bead.m.vy = Mathf.Min(vy, -795); break;
                }
                bead.safe = SafeNear(bead.m.b.cx, bead.m.b.y, d);
            }
            else if (room.hasSpawn || room.doors.Count == 0) bead.Place(room.spawn.x * 32 + 4, room.spawn.y * 32 + 32 - b.h); else foreach (var q in room.doors.Values) { Enter(q.id); break; }
        }
        /// Somewhere solid close to a doorway, for when the first step goes wrong.
        Vector2 SafeNear(float x, float y, Door d)
        {
            var b = bead.m.b; if (d.edge is "left" or "right") return new Vector2(d.edge == "left" ? 14 : room.PxW - b.w - 14, (d.y1 + 1) * 32 - b.h); for (int r = 0; r < 14; r++) foreach (int s in new[] { 1, -1 }) { float X = x + r * 32 * s; if (X < 40 || X > room.PxW - 40) continue; int step = d.edge == "top" ? 1 : -1; for (int ty = d.edge == "top" ? 1 : room.h - 2; ty > 0 && ty < room.h - 1; ty += step) { int tx = Mathf.FloorToInt(X / 32); if (room.At(tx, ty) == ' ' && Room.Solid(room.At(tx, ty + 1)) || room.At(tx, ty) == ' ' && room.At(tx, ty + 1) == '=') return new Vector2(tx * 32 + 16 - b.w / 2, ty * 32 + 32 - b.h); } } return new Vector2(x - b.w / 2, y);
        }
        void Spawn(Marker m)
        {
            string key = m.Key(room.id); var j = m.j; Ent e = null; switch (m.kind)
            {
                case "foe": case "enemy": { if (save.fallen.Contains(key) || j.Has("ifFlag") && !save.Has(j.S("ifFlag")) || j.Has("unlessFlag") && save.Has(j.S("unlessFlag"))) break; var f = Foe.At(this, m.kind == "foe" ? "fray_" + m.args[0] : j.S("id"), m.tx, m.ty, j); if (f != null) f.key = key; e = f; break; }
                case "gnarlknot": case "boss": { if (j.Has("ifFlag") && !save.Has(j.S("ifFlag"))) break; string id = m.kind == "boss" ? j.S("id") : "gnarlknot"; var bo = Bosses.Make(this, id, m); e = bo; if (bo != null && bo.defeated && bo.dead && echo == null && Relic.Owed(save, bo.info)) Add(new Relic(this, id, Relic.Left(save, id, bo.info["reward"]), new Vector2(bo.cx, bo.cy), Under(bo.cx, bo.cy), false)); break; }
                case "pot": e = new Pot(this, m); break; case "spindle": e = new Spindle(this, m); break; case "lantern": e = new Lantern(this, m); break; case "lore": e = new Tablet(this, m); break; case "hint": e = new Hint(this, m); break; case "beadling": e = new Beadling(this, m); break; case "gate": e = new Gate(this, m); break; case "ambush": e = new Ambush(this, m); break; case "lever": e = new Lever(this, m); break; case "ferry": e = new Ferry(this, m); break; case "deco": e = new Deco(this, m); break; case "trigger": e = new Trigger(this, m); break; case "statue": e = new EchoStatue(this, m); break; case "pantheon": e = new Pantheon(this, m); break;
                case "item": { var p = new Pickup(this, m, j); e = p; if (j.Has("by") && !p.dead && Lock.Shut(save, "lk_" + key)) Add(new Lock(this, p, j.S("by"), "lk_" + key)); break; } case "lock": e = new Lock(this, m, "lk_" + key); break; case "shears": e = new Shears(this, m); break; case "check": case "finish": break; case "finale": e = new Vista(this, m); break;
                case "npc": e = new Npc(this, j.S("id"), m.tx, m.ty, j.I("facing")); break; case "mender": e = new Npc(this, "pip", m.tx, m.ty, -1); break; case "wisp": { var w = new string[m.args.Length - 1]; Array.Copy(m.args, 1, w, 0, w.Length); e = new Npc(this, "wisp", m.tx, m.ty, -1) { always = new Talk(w) { who = m.args[0] } }; break; }
                default: Debug.LogError($"room {room.id}: unknown marker {m.kind}"); break;
            }
            if (e == null) return; if (e.dead) { e.Remove(); return; } Add(e); if (room.g[m.tx, m.ty] == '*' && !room.found.Contains(new Vector2Int(m.tx, m.ty))) { hidden.Add(e); e.tr.gameObject.SetActive(false); }
        }
        readonly List<Ent> hidden = new List<Ent>();
        public Ent Add(Ent e) { adding.Add(e); e.Render(1, 0); return e; }
        void Flush() { if (adding.Count > 0) { ents.AddRange(adding); adding.Clear(); } for (int i = ents.Count - 1; i >= 0; i--) if (ents[i].dead) { ents[i].Remove(); ents.RemoveAt(i); } }

        /// The light of the room, and what a boss has made of it: `Mood` leans everything toward one colour and strength (exposure in stops), `mood` is how far it has got.
        Color moodC = Color.white; float moodI = 1, moodE, mood, moodTo, moodRate = 1;
        public void Mood(Color c, float strength, float seconds = 1, float exposure = 0) { if (mood < .02f) { moodC = c; moodI = strength; moodE = exposure; } else { float k = mood; moodC = Color.Lerp(look.sun, moodC, k); moodI = Mathf.Lerp(BaseI, moodI, k); (fromC, fromI, fromE, moodX) = (moodC, moodI, moodE * k, 0); moodC = c; moodI = strength; moodE = exposure; mood = 1; } moodTo = 1; moodRate = 1 / Mathf.Max(.02f, seconds); }
        public void Unmood(float seconds = 1) { moodTo = 0; moodRate = 1 / Mathf.Max(.02f, seconds); }
        Color fromC; float fromI, fromE, moodX = 1; float BaseI => room.dark ? .1f : look.sunI; Color BaseC => room.dark ? Color.Lerp(look.sun, new Color(.55f, .6f, 1), .5f) : look.sun;
        // the painted distance is not lit by the lamps, so when they go down a dark sheet comes between it and the room
        SpriteRenderer veil; void Veil(Color c, float dark)
        {
            if (dark < .01f) { if (veil) veil.enabled = false; return; } if (!veil) { var n = Kit.Node("veil", cam.cam.transform); veil = n.gameObject.AddComponent<SpriteRenderer>(); veil.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4); veil.sharedMaterial = Art.Unlit; veil.sortingOrder = Art.Guide - 4; n.localPosition = new Vector3(0, 0, 10); n.localScale = new Vector3(120, 80, 1); }
            veil.enabled = true; var v = c * .05f; v.a = Mathf.Pow(dark, .8f) * .94f; veil.color = v;
        }
        void Light(float dt = 0)
        {
            if (dt == 0) { mood = moodTo = 0; moodX = 1; } if (dt > 0 && mood == 0 && moodTo == 0) return; mood = Mathf.MoveTowards(mood, moodTo, dt * moodRate); moodX = Mathf.MoveTowards(moodX, 1, dt * moodRate); float e = Mathf.SmoothStep(0, 1, moodX), k = Mathf.SmoothStep(0, 1, mood); var c = e < 1 ? Color.Lerp(fromC, moodC, e) : moodC; float i = e < 1 ? Mathf.Lerp(fromI, moodI, e) : moodI, x = e < 1 ? Mathf.Lerp(fromE, moodE, e) : moodE;
            sun.color = Color.Lerp(BaseC, c, k); sun.intensity = Mathf.Lerp(BaseI, i, k); var bg = room.dark ? look.bg.X(.35f) : look.bg; cam.cam.backgroundColor = Color.Lerp(bg, bg * c * Mathf.Min(1, i), k); cam.Tint(Color.Lerp(Color.white, c, k * .35f), .08f + x * k); Veil(c, k * Mathf.Clamp01(1 - i));
        }

        // ---- walls that break, and walls that were never there
        readonly Dictionary<Vector2Int, int> cracks = new Dictionary<Vector2Int, int>(); static string Cell(string room, Vector2Int p) => $"{room}:{p.x},{p.y}";
        void Mend(string id) { hidden.Clear(); string pre = id + ":"; foreach (var s in save.broken) if (s.StartsWith(pre, StringComparison.Ordinal)) { var q = s.Substring(pre.Length).Split(','); var p = new Vector2Int(int.Parse(q[0]), int.Parse(q[1])); if (room.In(p.x, p.y)) foreach (var c in room.Flood(p)) if (room.g[p.x, p.y] == '*') room.found.Add(c); else if (c != p) room.g[c.x, c.y] = ' '; if (room.In(p.x, p.y) && room.g[p.x, p.y] != '*') room.g[p.x, p.y] = ' '; } }
        public void Redress() { scenery.Remove(); scenery = new Scenery(room, look, world); scenery.Update(cam.cam.transform.position, cam, 0); }
        void Crumble(List<Vector2Int> cells) { if (echo == null) save.broken.Add(Cell(room.id, cells[0])); foreach (var p in cells) { fx.Bits(p.x * 32 + 16, p.y * 32 + 16, 8, look.dust, 420); fx.Fluff(p.x * 32 + 16, p.y * 32 + 16, 5, Palette.Cotton, 260); } snd.Play("rockBreak", 1.2f); cam.AddTrauma(.4f); HitStop(.07f); Redress(); }
        /// Bonking a sewn patch: it holds once, then gives way with all its neighbours.
        public void HitPatch(Vector2Int at)
        {
            var cells = room.Flood(at); if (cells.Count == 0) return; var k = cells[0]; foreach (var c in cells) if (c.y < k.y || c.y == k.y && c.x < k.x) k = c; cracks.TryGetValue(k, out int n); cracks[k] = ++n;
            if (n < 2) { snd.Play("bonkRock"); cam.AddTrauma(.18f); HitStop(.04f); foreach (var p in cells) fx.Bits(p.x * 32 + 16, p.y * 32 + 16, 2, Palette.Red, 200); fx.Fluff(at.x * 32 + 16, at.y * 32 + 16, 5, Palette.Cotton, 160); return; } foreach (var p in cells) room.g[p.x, p.y] = ' '; Crumble(cells);
        }
        void Secrets()
        {
            if (!room.Has(new Box(bead.m.b.x + 4, bead.m.b.y + 4, bead.m.b.w - 8, bead.m.b.h - 8), '*', out var at) || room.found.Contains(at)) return; var cells = room.Flood(at); foreach (var c in cells) room.found.Add(c); if (echo == null) save.broken.Add(Cell(room.id, at)); snd.Play("secret"); Redress(); foreach (var c in cells) if (Kit.Hash(c.x, c.y, 9) < .5f) fx.Fluff(c.x * 32 + 16, c.y * 32 + 16, 2, look.dust, 90);
            for (int i = hidden.Count - 1; i >= 0; i--) { var e = hidden[i]; var p = new Vector2Int(Mathf.FloorToInt(e.cx / 32), Mathf.FloorToInt(e.cy / 32)); if (e.dead || !room.found.Contains(p) && !room.found.Contains(p + Vector2Int.up)) continue; if (e.tr) e.tr.gameObject.SetActive(true); hidden.RemoveAt(i); }
        }

        // ================================================================= things the world asks for
        /// Recount what Bead is made of, after anything is gained, tied or untied.
        public void Refresh() { stats = new Stats(save); save.maxHp = 5 + save.rings; save.maxSpin = 100 + save.bearings * 50; save.hp = Mathf.Min(save.hp, save.maxHp); save.spin = Mathf.Min(save.spin, save.maxSpin); bead.Refresh(); }
        public void HitStop(float t) => stop = Mathf.Max(stop, t); public void SlowMo(float k, float t) { slowK = k; slowT = t; } public const float ArenaZoom = 1.24f; public void SetArena(bool shut) { if (shut) bead.Unpin(); arenaLock = shut; cam.SetZoom(shut ? Mathf.Max(room.zoom, ArenaZoom) : room.zoom, false); if (!shut) cam.foe = null; }
        public bool FoeNear(float x, float y, float r) { foreach (var e in ents) if (e is Mob m && !m.dead && m.harmful && Mathf.Abs(e.cx - x) < r + e.b.w / 2 && Mathf.Abs(e.cy - y) < r + e.b.h / 2) return true; return false; }
        /// Back to the last safe floor: dark, then light, then Bead is wound up again from its loose end where everyone can see it, and only then can it move.
        public void PinReset() { if (busy) return; bead.Halt(); Black(() => { bead.Place(bead.safe.x, bead.safe.y); bead.Rewind(); cam.Snap(new Vector2(bead.cx, bead.cy), room); }, 6); } public bool Dark => busy || fade > .3f;
        public void Rewake() { save.fallen.Clear(); foreach (var e in ents) if (e is Foe f && f.key != null) e.dead = true; foreach (var m in room.markers) if (m.kind is "foe" or "enemy") Spawn(m); }
        public void Pounded(float x, float y) { var hit = new Box(x - 90, y - 60, 180, 76); for (int i = 0; i < ents.Count; i++) { var e = ents[i]; if (e.dead) continue; e.OnPound(x, y); if (e is Mob m && m.hittable && e.b.Hits(hit)) m.Hurt(Mathf.Round(bead.Bonk * 1.5f), e.cx < x ? -1 : 1, "pound"); } }
        public void OnDeath()
        {
            mode = Mode.Dead; deadT = 0; HitStop(.2f); SlowMo(.3f, .8f); hud.Boss(null); if (echo != null || Dev.On) return; snd.Music(null); save.deaths++; if (save.brittle) { save.lost = true; save.Write(); return; }
            if (save.glints > 0 || save.tangleRoom != "") { save.tangleRoom = room.id; save.tangleX = bead.cx; save.tangleY = bead.cy - 10; var s = bead.safe; if (room.Blocked(bead.cx - 18, bead.cy - 28, 36, 36) || bead.cy > room.PxH - 20) { save.tangleX = s.x + 12; save.tangleY = s.y - 8; } save.tangleGlints = save.glints; save.glints = 0; }
        }
        void AfterDeath()
        {
            if (echo != null) { mode = Mode.Play; bead.Revive(); LeaveEcho(); return; } if (Dev.On) { Dev.Again(this); return; } if (save.brittle) { Black(() => { mode = Mode.Story; hud.Story("Snapped", new[] { "A brittle thread only snaps once.", "Somewhere in the dark, a small bead has stopped rolling. The Moon goes on, a little paler, not knowing." }, "snapped", null, () => ToTitle()); }, 2); return; }
            Black(() => { mode = Mode.Play; timers.Clear(); cutscene = null; Refresh(); save.hp = save.maxHp; save.spin = 0; bool ran = bead.ranOut; bead.Revive(); if (ran) After(1.2f, () => hud.Toast("That was the last of your yarn. Watch how small you get.")); save.fallen.Clear(); hud.Playing(); Load(save.bench != "" ? save.bench : Save.First); AtBench(); save.Write(); if (save.deaths > 2 && save.deaths % 2 == 0) { var tips = DB.Story.Strings("tips"); hud.Toast(Hud.Keys(tips[save.deaths / 2 % tips.Length])); } else if (save.tangleGlints > 0) hud.Toast("Your Glints wait where you came undone."); }, 2.2f);
        }
        public void FerryTo(string to) { snd.Play("dash"); Black(() => { bead.m.Release(); Load(to); foreach (var e in ents) if (e is Ferry) { bead.Place(e.cx - 12, e.b.y + e.b.h - 24); cam.Snap(new Vector2(bead.cx, bead.cy), room); } bead.m.grounded = true; save.Write(); }, 2.5f); }

        // ---- the Hall of Echoes
        class EchoRun { public List<string> queue; public int? pantheon; public string back; public Vector2 at; } EchoRun echo; public bool InEcho => echo != null;
        public void StartEcho(List<string> queue, int? pantheon) { if (busy) return; save.Write(); echo = new EchoRun { queue = queue, pantheon = pantheon, back = room.id, at = new Vector2(bead.m.b.x, bead.m.b.y) }; Black(EchoArena, 2.5f); }
        void EchoArena()
        {
            const int W = 60, H = 22; var s = new StringBuilder("__echo Echo\nlook echoes\nmusic echoes\nkey K boss {\"id\":\"" + echo.queue[0] + "\",\"echo\":true}\ntiles\n"); for (int y = 0; y < H; y++) { for (int x = 0; x < W; x++) s.Append(x == 0 || x == W - 1 || y == 0 || y >= H - 2 ? '#' : y == H - 7 && (x >= 10 && x < 16 || x >= W - 16 && x < W - 10) || y == H - 11 && x >= 26 && x < 34 ? '=' : y == H - 3 && x == 6 ? '@' : y == H - 3 && x == W - 12 ? 'K' : ' '); s.Append('\n'); }
            src["__echo"] = s.ToString(); save.hp = save.maxHp; save.spin = save.maxSpin; Load("__echo"); bead.m.facing = 1; hud.Coats(1);
        }
        public void EchoWon() { if (echo == null) return; echo.queue.RemoveAt(0); After(2.6f, () => { if (echo == null) return; if (echo.queue.Count > 0) { Black(EchoArena, 1.8f); return; } if (echo.pantheon is int n) { save.Set("pantheon" + n + "_clear"); save.Set("pantheon_" + n); hud.Banner("Pantheon cleared", "The echoes fall quiet."); } LeaveEcho(); }, true); }
        void LeaveEcho() { var e = echo; Black(() => { echo = null; cutscene = null; save.hp = save.maxHp; hud.Playing(); Load(e.back); bead.Place(e.at.x, e.at.y); bead.m.grounded = true; cam.Snap(new Vector2(bead.cx, bead.cy), room); save.Write(); }, 2.5f); }

        // ================================================================= loop
        void Update() { if (!Hold) Frame(Mathf.Min(Time.unscaledDeltaTime, .05f)); }
        /// Playtests: stop the clock, or run it as fast as it will go.
        public static bool Hold { get => hold; set { hold = value; QualitySettings.vSyncCount = value ? 0 : 1; Application.targetFrameRate = value ? 20 : 120; } } static bool hold; public void Sim(float sec) { for (float t = 0; t < sec; t += 1 / 60f) { Frame(1 / 60f); fx.Simulate(1 / 60f); } }
        void Frame(float ud)
        {
            GameInput.Sample(); if (Dev.On && mode == Mode.Play && !busy && Dev.Tapped) hud.DevKey(); Dev.Tick(this); bool menu = hud.Blocking;
            if (mode == Mode.Play && !menu && !busy) scene.Update(ud); fade = Mathf.MoveTowards(fade, fadeTo, ud * fadeRate); if (busy && fade >= 1) { var a = onBlack; onBlack = null; busy = false; fadeTo = 0; acc = 0; a?.Invoke(); } hud.Fade(fade);
            if (!menu && mode == Mode.Play && !busy) { if (GameInput.Take(GameInput.B.Pause) || GameInput.Lost && !hud.Speaking && !hud.Holding && cutscene == null) hud.Pause(); else if (!hud.Speaking && !hud.Holding && cutscene == null) { if (GameInput.Take(GameInput.B.Map)) hud.Map(); else if (GameInput.Take(GameInput.B.Bag)) { var s = Resting; hud.Bag(s != null ? 1 : 0, s != null); } } menu = hud.Blocking; }
            hud.Update(ud); snd.Update(ud, menu && mode == Mode.Play || mode == Mode.Dead); snd.Roll(Floor, mode == Mode.Play && !menu && !Hold && !bead.dead && bead.m.grounded && !bead.m.inWater ? Mathf.Clamp01(Mathf.Abs(bead.m.vx) / BeadMotor.RunSpeed) : 0, ud); if (mode == Mode.Story) { fx.Update(0); return; }
            if (stop > 0) stop -= ud; if (slowT > 0) slowT -= ud; float scale = menu && mode != Mode.Title ? 0 : stop > 0 ? .02f : slowT > 0 ? slowK : 1; Time.timeScale = scale; float dt = scale == 0 ? 0 : ud * scale;
            if (!(busy && fade > .5f)) { acc += dt; int n = 0; while (acc >= U.DT && n++ < 10) { acc -= U.DT; Step(U.DT); } if (n >= 10) acc = 0; }
            float al = Mathf.Clamp01(acc / U.DT); var c = cam.cam.transform.position; foreach (var e in ents) if (e.tr) e.Render(al, dt); bead.Render(al, dt); fx.Update(dt); fx.Motes(c, look.key, dt);
            bool peek = mode == Mode.Play && !Locked && bead.m.grounded && Mathf.Abs(bead.m.vx) < 5 && GameInput.Y != 0 && GameInput.X == 0 && prompt == null; peekT = peek ? peekT + dt : 0; if (dt > 0 || menu) cam.Update(Mathf.Max(dt, 1e-4f), bead.Shown(al), bead.m.facing, new Vector2(bead.m.vx, bead.m.vy), peekT > .45f ? GameInput.Y : 0, room);
            Boxes.Draw(this); if (dt > 0) Light(dt);
            scenery.Update(cam.cam.transform.position, cam, dt); if (mode == Mode.Play && dt > 0) { Coach(dt); Scenes.Tick(this, dt); } if (mode == Mode.Dead && !busy) { deadT += ud; if (deadT > 1.7f) { deadT = -99; AfterDeath(); } }
        }
        Spindle Resting { get { foreach (var e in ents) if (e is Spindle s && s.resting) return s; return null; } }
        Ent prompt;
        void Step(float dt)
        {
            steps++; crossT -= dt; if (mode == Mode.Play) save.time += dt; Timers(dt); bead.Step(dt); for (int i = 0; i < ents.Count; i++) if (!ents[i].dead) ents[i].Tick(dt); if (mode == Mode.Play && !bead.dead) { Secrets(); Combat(); Interact(); Doors(); } Flush();
        }
        /// Anything on its way to hit Bead that a fresh swing meets first is caught on the thread.
        void Snags(Box a)
        {
            var near = new Box(bead.m.b.x - 44, bead.m.b.y - 44, bead.m.b.w + 88, bead.m.b.h + 88); for (int i = 0; i < ents.Count; i++)
            {
                var e = ents[i]; if (e.dead || !e.Harmful) continue; if (e is Shot s) { if (s.o.Area) continue; foreach (var h in s.HitBoxes()) if (h.Hits(a)) { bead.Snag(e, h, true); return; } }
                else if (e is Foe f) { if (!f.Striking) continue; foreach (var h in f.HitBoxes()) if (h.Hits(a) && h.Hits(near)) { bead.Snag(e, h, true); return; } } else if (e is Boss b) foreach (var h in b.hits) if (h.Hits(a) && h.Hits(near)) { bead.Snag(e, h, true); return; }
            }
        }
        public bool Busy => busy;
        void Combat()
        {
            var a = bead.AttackBox(); if (a != null && bead.Fresh) Snags(a.Value); if (a != null) { bool landed = false, spin = false, sunk = false; for (int i = 0; i < ents.Count; i++) { var e = ents[i]; if (e.dead || !e.Hittable || e.swungBy == bead.swing) continue; foreach (var h in e.Target()) if (h.Hits(a.Value)) { e.swungBy = bead.swing; if (e.OnBonk(bead.Dmg, bead.dir.x)) { landed = true; spin |= e is Mob; if (e.Harmful && bead.dir.y > 0) foreach (var q in e.HitBoxes()) sunk |= q.Hits(bead.Hurtbox);   // already inside it: no bounce
                        HitStop(bead.finisher ? .09f : .05f); cam.Kick(bead.dir.x * 2.5f, bead.dir.y * 2.5f); if (e is Mob m && !m.dead) { bead.Struck(m); if (stats["chill"]) m.chillT = 2.5f; } } break; } } if (landed) bead.Landed(spin, !sunk); }
            var hb = bead.Hurtbox; bool comet = bead.m.mode == BeadMotor.Mode.Comet, tuck = bead.m.tucked && bead.m.Ramming; for (int i = 0; i < ents.Count; i++)
            {
                var e = ents[i]; if (e.dead) continue; if (e.b.Hits(bead.m.b)) e.OnTouch(); if (e.dead) continue;
                if (e is Mob g && (comet || tuck) && g.hittable && g.ramT <= 0) { bool touch = false; foreach (var h in g.Target()) if (h.Hits(new Box(bead.m.b.x - 6, bead.m.b.y - 2, bead.m.b.w + 12, bead.m.b.h + 4))) { touch = true; break; } if (touch) { g.ramT = .3f; g.Hurt(bead.Bonk * (comet ? 2 : 1.6f), bead.m.vx > 0 ? 1 : -1, "comet"); bead.invuln = Mathf.Max(bead.invuln, .3f); HitStop(.07f); cam.AddTrauma(.25f); snd.Play("bonkWall"); fx.Spark(g.cx, g.cy, 10, Palette.Candle); if (tuck && !g.dead) { bead.m.vx *= -.45f; bead.m.vy = -260; bead.m.tucked = false; } continue; } }
                if (!e.Harmful || bead.invuln > 0) continue; if (bead.m.dashing && e is Mob { IsBoss: false } && save.Can("dashUp")) continue;   // a dash is quick, not safe: it slips past the bodies of small foes and nothing else
                foreach (var h in e.HitBoxes()) if (h.Hits(hb)) { if (!bead.Snag(e, h) && bead.Hurt(e.Damage, h.cx)) e.OnHitPlayer(); break; }
            }
        }
        void Interact()
        {
            prompt = null; if (!Locked && bead.m.grounded) foreach (var e in ents) if (!e.dead && e.Prompt != null && e.tr.gameObject.activeSelf) { prompt = e; break; }
            hud.Prompt(prompt); if (prompt != null && Mathf.Abs(bead.m.vx) < 240 && GameInput.Peek(GameInput.B.Up)) { GameInput.Take(GameInput.B.Up); prompt.Use(); } else GameInput.Take(GameInput.B.Up);
        }
        void Doors()
        {
            if (busy) return; var b = bead.m.b; string edge = b.cx < 0 ? "left" : b.cx > room.PxW ? "right" : b.cy > room.PxH ? "bottom" : b.cy < 0 ? "top" : null; if (edge == null) return; bool side = edge is "left" or "right"; Door best = null; float bd = 1e9f; if (crossT <= 0) foreach (var d in room.doors.Values) if (d.edge == edge && d.room != null && src.ContainsKey(d.room)) { float D = side ? Mathf.Abs((d.y0 + d.y1 + 1) * 16 - b.cy) : Mathf.Abs((d.x0 + d.x1 + 1) * 16 - b.cx); if (D < bd) { bd = D; best = d; } }
            if (best != null) { var to = best; Black(() => Load(to.room, to.to), 7); return; }
            if (edge == "bottom") { bead.invuln = 0; if (!bead.Hurt(1, bead.cx, true)) PinReset(); return; } if (side) { bead.m.b.x = Mathf.Clamp(b.x, -b.w / 2 + 1, room.PxW - b.w / 2 - 1); bead.m.vx = 0; } else if (!room.sky) { bead.m.b.y = -b.h / 2 + 1; bead.m.vy = Mathf.Max(0, bead.m.vy); }
        }

        /// One-time lessons, each given the first time its moment comes.
        void Coach(float dt)
        {
            if (Locked || echo != null || bead.dead) return; coachT -= dt; if (bead.blocked != "" && coachT <= 0) { coachT = 1.6f; fx.Text(bead.cx, bead.cy - 28, bead.blocked == "spin" ? "Not enough Spin" : "Roll to Buff!", Palette.Candle); }
            if (hud.Busy || arenaLock) return; bool hurt = save.hp < save.maxHp; void Tip(string id, string t, string d) { save.Set(id); hud.Banner(t, d, 6.5f); }
            if (!save.Has("tut_hurt")) { if (hurt) Tip("tut_hurt", "You lost a Coat", "Bead is a little glass bead with yarn wound round it, layer on layer. That blow tore a layer off.\nEach button on the ribbon is one Coat still on. When the glass is bare, that is the end."); }
            else if (!save.Has("tut_spin") && bead.winding) Tip("tut_spin", "Winding Spin", "Rolling at full speed puts twist into your yarn. That twist is your Spin, and the bobbin shows how much you have.\nWithout it, yarn is only fluff. Bonking foes adds more."); else if (!save.Has("tut_buff") && hurt && save.spin >= stats.mendCost) Tip("tut_buff", "Ready to Buff", Hud.Keys("There is twist enough to wind a new Coat. Roll at full speed and hold {focus}.\nYour loose yarn pulls down tight and the ground rubs it smooth. Keep rolling until it holds.")); else if (!save.Has("tut_buffed") && save.flags["buffs"] > 0) Tip("tut_buffed", "Buffed", "One more layer between the glass and the world.\nBetween fights you can roll back and forth and wind on as many as you can carry. A Spindle gives them all back.");
        }

        void OnApplicationFocus(bool on) { if (!on && !Application.isEditor && mode == Mode.Play && !hud.Blocking && !busy) hud.Pause(); }
        /// -mute on the command line: no sound at all, from before the first frame. For checking a build while somebody is in a meeting.
        public static readonly bool Mute = Array.IndexOf(Environment.GetCommandLineArgs(), "-mute") >= 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Hush() { if (Mute) { AudioListener.volume = 0; AudioListener.pause = true; } }
        /// `-shot file.png` on the command line: draw for a few seconds, save a picture, quit. For checking builds.
        System.Collections.IEnumerator Start() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-shot"); if (i < 0 || i + 1 >= a.Length) yield break; AudioListener.volume = 0; yield return new WaitForSecondsRealtime(5); for (float w = 0; fade > 0 && w < 60; w += Time.unscaledDeltaTime) yield return null; ScreenCapture.CaptureScreenshot(a[i + 1]); yield return new WaitForSecondsRealtime(1); Application.Quit(); }
        void OnApplicationQuit() { Settle(); Time.timeScale = 1; }

        readonly Dictionary<string, Room> plans = new Dictionary<string, Room>(); public Room Plan(string id) => plans.TryGetValue(id, out var r) ? r : plans[id] = new Room(src[id]); public IEnumerable<string> RoomIds => src.Keys; public bool HasRoom(string id) => src.ContainsKey(id);

        // ================================================================= for dev mode (Dev.cs)
        public void BeginDev() { if (busy) return; snd.Play("confirm"); Dev.Start(this); }
        /// Straight to a room with everything mended, whatever was going on.
        public void Jump(string id, Action then) { if (busy) return; Black(() => { timers.Clear(); echo = null; cutscene = null; stop = slowT = 0; mode = Mode.Play; save.fallen.Clear(); Refresh(); save.hp = save.maxHp; save.spin = save.maxSpin; bead.Revive(); hud.Playing(); cam.slow = 0; Load(id); then?.Invoke(); cam.Snap(new Vector2(bead.cx, bead.cy), room); save.Write(); }, 5); }
        /// A copy of a room with something in it swapped.
        public void AddRoom(string id, string of, string old, string now) { src[id] = src[of].Replace(old, now); plans.Remove(id); }

        // ================================================================= for the automated playtests
        /// What Bead is rolling on, for the ear.
        string Floor => look == null ? "cloth" : look.id switch { "town" or "archive" or "warrens" or "loom" => "wood", "mirror" or "kilns" => "glass", "frost" => "snow", "hollows" or "catacombs" or "bastion" or "cistern" or "bellfry" or "echoes" => "stone", _ => "cloth" };
        public void Warp(string id, char door = ' ') { Save.NoDisk = true; Scenes.Off = true; mode = Mode.Play; cutscene = null; hud.Playing(); bead.Revive(); Load(id, door); fade = fadeTo = 0; busy = false; onBlack = null; }
        /// Straight into a boss, in an echo arena.
        public void Lab(string boss) { Save.NoDisk = true; Scenes.Off = true; mode = Mode.Play; cutscene = null; hud.Playing(); bead.Revive(); echo = new EchoRun { queue = new List<string> { boss }, back = "echoes_entry", at = new Vector2(200, 200) }; EchoArena(); fade = fadeTo = 0; busy = false; onBlack = null; }
    }
}
