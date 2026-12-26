using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// name -> number, in a shape JsonUtility can store.
    [Serializable] public class Tally
    {
        [SerializeField] List<string> k = new List<string>(); [SerializeField] List<int> v = new List<int>(); [NonSerialized] Dictionary<string, int> at;
        Dictionary<string, int> At { get { if (at == null || at.Count != k.Count) { at = new Dictionary<string, int>(); for (int i = 0; i < k.Count; i++) at[k[i]] = i; } return at; } }
        public int this[string n] { get => At.TryGetValue(n, out var i) ? v[i] : 0; set { if (At.TryGetValue(n, out var i)) v[i] = value; else { k.Add(n); v.Add(value); at[n] = k.Count - 1; } } }
        public bool Has(string n) => this[n] != 0; public IEnumerable<string> Keys { get { for (int i = 0; i < k.Count; i++) if (v[i] != 0) yield return k[i]; } }
        public int Count { get { int n = 0; foreach (var x in v) if (x != 0) n++; return n; } } public int CountOf(string prefix) { int n = 0; foreach (var x in Keys) if (x.StartsWith(prefix, StringComparison.Ordinal)) n++; return n; }
    }

    [Serializable] public class Save
    {
        public int slot, hp = 5, maxHp = 5, glints, deaths, notches = 3, rings, bearings, marbles, polish, beadlings, greatBeads; public float spin, maxSpin = 100, time; public bool brittle, lost;
        public string room = First, bench = "", bonus = ""; public const string First = "fray_cradle";
        public Tally flags = new Tally(), abilities = new Tally(), items = new Tally(), kills = new Tally(), lore = new Tally(), maps = new Tally(), techniques = new Tally(), echoes = new Tally(), endings = new Tally();
        public List<string> seen = new List<string>(), broken = new List<string>(), knots = new List<string>(), worn = new List<string>(), fallen = new List<string>(), ferryIds = new List<string>(), ferryRooms = new List<string>();
        public List<Vector2> pins = new List<Vector2>(); public string tangleRoom = ""; public float tangleX, tangleY; public int tangleGlints;
        public bool Has(string f) => flags[f] != 0; public void Set(string f, int n = 1) => flags[f] = n; public bool Can(string a) => abilities[a] != 0; public bool Holds(string i) => items[i] != 0;
        public string Ferry(string id) { int i = ferryIds.IndexOf(id); return i < 0 ? null : ferryRooms[i]; }

        // ---------------------------------------------------------------- three threads, kept in PlayerPrefs
        static string Key(int s) => "unstrung_thread_" + s; public static bool NoDisk;
        public void Write() { if (NoDisk) return; PlayerPrefs.SetString(Key(slot), JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public static bool Exists(int s) => PlayerPrefs.HasKey(Key(s)); public static void Cut(int s) { PlayerPrefs.DeleteKey(Key(s)); PlayerPrefs.Save(); }
        public static Save Load(int s) { try { var v = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key(s))) ?? new Save(); v.slot = s; return v; } catch (Exception e) { Debug.LogWarning("save unreadable, starting fresh: " + e.Message); return new Save { slot = s }; } }

        /// How much of the thread is rewoven. Like its inspirations, it goes a little past a hundred.
        public int Percent() => Mathf.RoundToInt(abilities.Count * 34 / 22f + rings + bearings + marbles / 2 + knots.Count + notches - 3 + polish + techniques.Count + flags.CountOf("boss_") * .5f + echoes.Count * .25f + (endings.Has("A") ? 1 : 0));
    }
}
