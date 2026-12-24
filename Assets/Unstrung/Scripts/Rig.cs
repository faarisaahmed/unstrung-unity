using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// A jointed paper-puppet built from rigs.txt. Every rig is drawn facing left; the owner mirrors it.
    public class Rig
    {
        class Part { public string m; public float a, s, ph, k, r, x, y, up; public bool f; public Transform t; public SpriteRenderer sr; public Material own; }
        static Dictionary<string, J> all; static Dictionary<string, J> All { get { if (all == null) { all = new Dictionary<string, J>(); foreach (var l in Resources.Load<TextAsset>("Art/rigs").text.Split('\n')) { int i = l.IndexOf(' '); if (i > 0) all[l.Substring(0, i)] = J.Parse(l.Substring(i + 1)); } } return all; } }
        public static void Reset() => all = null; public static bool Exists(string id) => All.ContainsKey(id); public static J Raw(string id) => All.TryGetValue(id, out var j) ? j : null;

        public readonly Transform root; readonly List<Part> parts = new List<Part>(); Material mat; float t, blink; public float Time => t;
        // what the owner says is happening
        public float walk, going = 1, roll, tele, strike, rate = 1; public bool shut; public Vector2 look; float cock, swing;
        /// World speed in px/s, y down. Whatever hangs or sticks out trails behind it, whips when it changes, and takes a moment to settle.
        public Vector2 vel; float bend, vbend, lift, vlift;

        public Rig(Transform parent, string id, int order, float scale = 1, bool group = true)
        {
            root = Kit.Node(id, parent); root.localScale = Vector3.one * scale; t = U.Rand(0, 20); blink = U.Rand(1, 4); if (group) { var g = root.gameObject.AddComponent<SortingGroup>(); g.sortingOrder = order; order = 0; }
            var j = Raw(id); if (j == null) { Debug.LogWarning("no rig: " + id); return; }
            foreach (var p in j.List)
            {
                string art = p.S("art"); if (!Art.Has(art)) { Debug.LogWarning("rig " + id + " wants missing art " + art); continue; }
                var q = new Part { m = p.S("m", "none"), a = p.F("a"), s = p.F("s"), ph = p.F("ph"), k = p.F("k", 1), r = p.F("r"), x = p.F("x"), y = p.F("y"), f = p.F("f") != 0 };
                bool glows = art.EndsWith(".glow") || art.Contains(".flame") || art.EndsWith(".spark") || art.EndsWith(".halo"); q.sr = Art.Put(root, art, order + parts.Count, new Vector2(q.x, q.y), q.k, q.r, !glows); q.own = q.sr.sharedMaterial; q.t = q.sr.transform; { var sp = q.sr.sprite; float py = sp ? sp.pivot.y / sp.rect.height : .5f; q.up = Mathf.Clamp((.5f - py) * 2.4f, -1, 1); } if (q.f) q.t.localScale = new Vector3(-q.k, q.k, 1); parts.Add(q);
            }
        }
        readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>();
        public Transform this[string name] { get { if (named.TryGetValue(name, out var had)) return had; foreach (var p in parts) if (p.sr.name.EndsWith("." + name)) return named[name] = p.t; return named[name] = null; } }
        public SpriteRenderer Sprite(string name) => this[name]?.GetComponent<SpriteRenderer>();
        /// null puts every part back on its own paint.
        public void Paint(Material m) { if (mat == m) return; mat = m; foreach (var p in parts) p.sr.sharedMaterial = m ? m : p.own; }
        public void Tint(Color c) { foreach (var p in parts) p.sr.color = c; }

        public void Pose(float dt)
        {
            t += dt * rate; blink -= dt; if (blink < -.12f) blink = U.Rand(1.2f, 4.5f); cock = Mathf.Lerp(cock, tele > 0 ? 1 : 0, U.Damp(tele > 0 ? 11 : 22, dt)); swing = Mathf.Lerp(swing, strike > 0 ? 1 : 0, U.Damp(strike > 0 ? 34 : 8, dt));
            if (dt > 0) { var l = root.InverseTransformVector(new Vector3(vel.x, -vel.y)) * root.lossyScale.y; float d = Mathf.Min(dt, .02f); vbend += ((Mathf.Clamp(l.x * .075f, -30, 30) - bend) * 190 - vbend * 9) * d; bend = Mathf.Clamp(bend + vbend * d, -52, 52); vlift += ((Mathf.Clamp(l.y * .0002f, -.09f, .09f) - lift) * 260 - vlift * 13) * d; lift = Mathf.Clamp(lift + vlift * d, -.12f, .12f); }
            foreach (var p in parts)
            {
                float x = p.x, y = p.y, r = p.r, sx = 1, sy = 1; switch (p.m)
                {
                    case "leg": { float w = walk + p.ph; r += Mathf.Sin(w) * p.a * going; y += Mathf.Max(0, Mathf.Cos(w)) * .035f * going; break; }
                    case "flap": r += Mathf.Sin(t * (p.s > 0 ? p.s : 14) + p.ph) * p.a + bend * p.up * .35f; break; case "sway": r += bend * p.up * Mathf.Clamp(p.a * .12f, .22f, 1) + Mathf.Sin(t * (p.s > 0 ? p.s : 1.5f) + p.ph) * p.a; break;
                    case "spin": r += t * p.a; break; case "roll": r += roll; break; case "bob": y += Mathf.Sin(t * (p.s > 0 ? p.s : 4) + p.ph) * p.a; break;
                    case "look": x += look.x * p.a + bend * .0011f; y += look.y * p.a - lift * .5f; break; case "eye": x += look.x * p.a; y += look.y * p.a; if (shut || blink < 0) sy = .12f; break;
                    case "arm": r += -p.a * cock * (1 - swing) + p.a * swing; break; case "jaw": r += p.a * Mathf.Max(cock * .8f, swing); break;
                    case "pulse": { float k = 1 + Mathf.Sin(t * (p.s > 0 ? p.s : 3) + p.ph) * p.a; sx = sy = k; break; }
                    case "wind": { float k = p.a * cock * (1 - swing), v = p.a * swing; sx = 1 + k - v * .7f; sy = 1 - k + v; break; }
                }
                p.t.localPosition = new Vector3(x, y, 0); p.t.localRotation = Quaternion.Euler(0, 0, r); p.t.localScale = new Vector3(p.k * sx * (p.f ? -1 : 1), p.k * sy, 1);
            }
        }
        /// Everything it is made of comes apart and falls.
        public void Scatter(Game g, float px, float py, float push)
        {
            foreach (var p in parts) if (p.m != "eye" && p.sr && p.sr.sprite && p.sr.bounds.size.magnitude > .12f && p.own != Art.Unlit) g.fx.Scrap(p.sr, push);
        }
    }
}
