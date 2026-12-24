using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Unstrung
{
    /// A tiny read-only JSON value. Missing keys give null, and every accessor has a default.
    public class J
    {
        public readonly object v; J(object v) { this.v = v; }
        public Dictionary<string, J> Map => v as Dictionary<string, J>; public List<J> List => v as List<J>;
        public J this[string k] => Map != null && Map.TryGetValue(k, out var j) && j.v != null ? j : null;
        public bool Has(string k) => this[k] != null; public int Count => List?.Count ?? Map?.Count ?? 0;
        public string S(string k, string d = "") { var j = this[k]; return j == null ? d : j.Str; }
        public float F(string k, float d = 0) => this[k]?.v is double x ? (float)x : d;
        public int I(string k, int d = 0) => this[k]?.v is double x ? (int)System.Math.Round(x) : d;
        public bool B(string k, bool d = false) { var j = this[k]; return j == null ? d : j.v is bool b ? b : j.v is double x ? x != 0 : true; }
        public string Str => v is string s ? s : v is double d ? d.ToString(CultureInfo.InvariantCulture) : v?.ToString() ?? ""; public float Num => v is double d ? (float)d : 0;
        /// A string, or an array of them, as an array.
        public string[] Strings(string k) { var j = this[k]; if (j == null) return new string[0]; if (j.List == null) return new[] { j.Str }; var o = new string[j.Count]; for (int i = 0; i < o.Length; i++) o[i] = j.List[i].Str; return o; }
        public static readonly J Empty = new J(new Dictionary<string, J>());

        // ---------------------------------------------------------------- reading
        public static J Parse(string s) { int i = 0; var j = Value(s, ref i); return j; }
        public static List<J> Lines(string text) { var l = new List<J>(); foreach (var s in text.Split('\n')) if (s.Length > 1) l.Add(Parse(s)); return l; }
        static void Skip(string s, ref int i) { while (i < s.Length && s[i] <= ' ') i++; }
        static J Value(string s, ref int i)
        {
            Skip(s, ref i); char c = s[i];
            if (c == '{')
            {
                var m = new Dictionary<string, J>(); i++; Skip(s, ref i); if (s[i] == '}') { i++; return new J(m); }
                while (true) { Skip(s, ref i); var k = Text(s, ref i); Skip(s, ref i); i++; m[k] = Value(s, ref i); Skip(s, ref i); if (s[i++] == '}') return new J(m); }
            }
            if (c == '[')
            {
                var l = new List<J>(); i++; Skip(s, ref i); if (s[i] == ']') { i++; return new J(l); }
                while (true) { l.Add(Value(s, ref i)); Skip(s, ref i); if (s[i++] == ']') return new J(l); }
            }
            if (c == '"') return new J(Text(s, ref i));
            if (c == 't') { i += 4; return new J(true); } if (c == 'f') { i += 5; return new J(false); } if (c == 'n') { i += 4; return new J(null); }
            int a = i; while (i < s.Length && "+-.eE0123456789".IndexOf(s[i]) >= 0) i++; if (a == i) throw new System.FormatException("bad JSON at " + i + ": " + s.Substring(a, System.Math.Min(30, s.Length - a)));
            return new J(double.Parse(s.Substring(a, i - a), CultureInfo.InvariantCulture));
        }
        static string Text(string s, ref int i)
        {
            var b = new StringBuilder(); i++;
            while (s[i] != '"') { char c = s[i++]; if (c == '\\') { c = s[i++]; if (c == 'n') c = '\n'; else if (c == 't') c = '\t'; else if (c == 'u') { c = (char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber); i += 4; } } b.Append(c); }
            i++; return b.ToString();
        }
    }
}
