using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Music: the original scores played by recorded orchestral instruments (ArtSource/music). Effects: recordings of real things (ArtSource/sfx). Music = one static gain layer.
    public class Sound
    {
        public static float MusicVol = .7f, SfxVol = .85f;
        readonly AudioSource[] pool = new AudioSource[14]; readonly AudioSource[] mus = new AudioSource[2]; int at, cur; string track; float duck = 1; readonly float[] fade = new float[2];
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        // loop start (s) and loop length (s): the second pass of each render carries the first one's tails, so the jump is seamless
        static readonly Dictionary<string, Vector2> loops = new Dictionary<string, Vector2>();
        static readonly Dictionary<string, float> gain = new Dictionary<string, float> {
            {"swing",.34f},{"hit",.62f},{"land",.34f},{"jump",.22f},{"dash",.42f},{"hurt",.7f},{"glint",.24f},{"clink",.42f},{"rustle",.4f},{"blip",.16f},{"talk",.14f},{"tick",.2f},{"slam",.85f},{"bossRoar",.9f},{"bossDie",.95f},{"enemyDie",.6f},{"mend",.6f},{"potBreak",.55f},{"parry",.55f},{"thrust",.6f},{"whip",.6f},{"screech",.5f},{"menuOpen",.3f},{"menuClose",.3f},{"confirm",.4f},{"charge",.4f},{"mendStart",.3f} };

        // these ring in the key of the music (D, A, E), so they are never bent out of tune
        static readonly HashSet<string> tuned = new HashSet<string> { "glint", "itemGet", "abilityGet", "mend", "beadling", "secret", "rest", "unlock" };

        public Sound(Transform parent)
        {
            var t = Kit.Node("sound", parent); for (int i = 0; i < pool.Length; i++) { pool[i] = t.gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            for (int i = 0; i < 2; i++) { mus[i] = t.gameObject.AddComponent<AudioSource>(); mus[i].playOnAwake = false; mus[i].priority = 0; }
            var meta = Resources.Load<TextAsset>("Audio/loops"); if (meta) foreach (var l in meta.text.Split('\n')) { var p = l.Split(' '); if (p.Length == 3) loops[p[0]] = new Vector2(F(p[1]), F(p[2])); }
        }
        static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        public void Play(string name, float vol = 1, float pitch = 1, float vary = .07f)
        {
            if (last.TryGetValue(name, out var t0) && Time.unscaledTime - t0 < .03f) return; last[name] = Time.unscaledTime;
            var set = Takes(name); if (set.Count == 0) { Debug.LogWarning("no sfx " + name); return; } int n = set.Count == 1 ? 0 : Random.Range(0, set.Count); if (set.Count > 1 && took.TryGetValue(name, out int was) && was == n) n = (n + 1) % set.Count; took[name] = n; var c = set[n];
            var s = pool[at++ % pool.Length]; if (tuned.Contains(name)) vary = 0; s.pitch = pitch * U.Rand(1 - vary, 1 + vary); s.volume = SfxVol * vol * (gain.TryGetValue(name, out var g) ? g : name.StartsWith("roar_") ? .9f : name.StartsWith("hit_") ? .62f : .5f); s.clip = c; s.Play();
        }
        readonly Dictionary<string, List<AudioClip>> takes = new Dictionary<string, List<AudioClip>>(); readonly Dictionary<string, int> took = new Dictionary<string, int>();
        /// name, name_2, name_3 ...: several recordings of the same thing, never the same one twice running.
        List<AudioClip> Takes(string name)
        {
            if (takes.TryGetValue(name, out var l)) return l; takes[name] = l = new List<AudioClip>(); for (int i = 1; i < 9; i++) { var c = Resources.Load<AudioClip>("Audio/Sfx/" + name + (i == 1 ? "" : "_" + i)); if (!c) break; l.Add(c); } return l;
        }
        public bool Has(string name) => Takes(name).Count > 0;
        AudioSource roll; string rolling; float rollV;
        /// The sound of a ball of yarn on this floor. speed 0..1; call every frame.
        public void Roll(string floor, float speed, float dt)
        {
            if (!roll) { roll = pool[0].gameObject.AddComponent<AudioSource>(); roll.loop = true; roll.playOnAwake = false; } string want = "roll_" + floor; if (speed > .04f && rolling != want && Has(want)) { rolling = want; roll.clip = Takes(want)[0]; roll.Play(); }
            rollV = Mathf.MoveTowards(rollV, speed, dt * 6); roll.volume = SfxVol * .3f * rollV * duck; roll.pitch = .72f + .42f * rollV; if (rollV <= 0 && roll.isPlaying) { roll.Stop(); rolling = null; }
        }
        public string Track => track;
        public void Music(string id, float at0 = 0)
        {
            if (id == track) return; track = id; cur ^= 1; if (string.IsNullOrEmpty(id)) { mus[cur].Stop(); return; }
            var clip = Resources.Load<AudioClip>("Audio/Music/" + id); if (!clip) { Debug.LogWarning("no music " + id); mus[cur].Stop(); return; } mus[cur].clip = clip; mus[cur].time = at0; fade[cur] = at0 > 0 || id.StartsWith("boss") ? 1 : 0; mus[cur].Play();
        }
        public void Update(float dt, bool muffled)
        {
            duck = Mathf.MoveTowards(duck, muffled ? .45f : 1, dt * 2.5f);
            for (int i = 0; i < 2; i++)
            {
                fade[i] = Mathf.MoveTowards(fade[i], i == cur && !string.IsNullOrEmpty(track) ? 1 : 0, dt * (i == cur ? .8f : 1.1f)); mus[i].volume = fade[i] * duck * MusicVol * .8f; if (fade[i] <= 0 && i != cur && mus[i].isPlaying) mus[i].Stop();
                if (mus[i].isPlaying && mus[i].clip && loops.TryGetValue(mus[i].clip.name, out var l)) { int end = (int)((l.x + l.y * 2) * mus[i].clip.frequency), len = Mathf.RoundToInt(l.y * mus[i].clip.frequency); if (mus[i].timeSamples >= end) mus[i].timeSamples -= len; }
            }
        }
    }
}
