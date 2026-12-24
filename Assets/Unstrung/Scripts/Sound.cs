using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Music: the original scores played by recorded orchestral instruments (ArtSource/music). Effects: the original synth. Music = one static gain layer.
    public class Sound
    {
        public static float MusicVol = .7f, SfxVol = .85f;
        readonly AudioSource[] pool = new AudioSource[14]; readonly AudioSource[] mus = new AudioSource[2]; int at, cur; string track; float duck = 1; readonly float[] fade = new float[2];
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly Dictionary<string, float> last = new Dictionary<string, float>();
        // loop start (s) and loop length (s): the second pass of each render carries the first one's tails, so the jump is seamless
        static readonly Dictionary<string, Vector2> loops = new Dictionary<string, Vector2>();
        static readonly Dictionary<string, float> gain = new Dictionary<string, float> {
            {"swing",.34f},{"hit",.62f},{"land",.34f},{"jump",.22f},{"dash",.42f},{"hurt",.7f},{"glint",.24f},{"clink",.42f},{"rustle",.4f},{"blip",.16f},{"talk",.14f},{"tick",.2f},{"slam",.85f},{"bossRoar",.9f},{"bossDie",.95f},{"enemyDie",.6f},{"mend",.6f},{"potBreak",.55f},{"parry",.55f},{"thrust",.6f},{"whip",.6f},{"screech",.5f},{"menuOpen",.3f},{"menuClose",.3f},{"confirm",.4f},{"charge",.4f},{"mendStart",.3f} };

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
            if (!clips.TryGetValue(name, out var c)) clips[name] = c = Resources.Load<AudioClip>("Audio/Sfx/" + name); if (!c) { Debug.LogWarning("no sfx " + name); return; }
            var s = pool[at++ % pool.Length]; s.pitch = pitch * U.Rand(1 - vary, 1 + vary); s.volume = SfxVol * vol * (gain.TryGetValue(name, out var g) ? g : .5f); s.clip = c; s.Play();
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
