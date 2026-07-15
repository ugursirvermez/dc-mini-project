// Assets/_Project/Scripts/Runtime/SimpleJson.cs
// Minimal JSON serialiser sufficient for xAPI statements.
// Handles Dictionary<string, object>, List<object>, primitives, and DateTime.
// For anything beyond xAPI statements, use Newtonsoft.Json.
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DC.Runtime {
    public static class SimpleJson {
        public static string Serialize(object obj) {
            var sb = new StringBuilder();
            Write(sb, obj);
            return sb.ToString();
        }

        static void Write(StringBuilder sb, object v) {
            switch (v) {
                case null: sb.Append("null"); return;
                case string s: sb.Append('"'); WriteEscaped(sb, s); sb.Append('"'); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); return;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); return;
                case float f: sb.Append(f.ToString("R", CultureInfo.InvariantCulture)); return;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); return;
                case System.DateTime dt: sb.Append('"').Append(dt.ToString("o", CultureInfo.InvariantCulture)).Append('"'); return;
                case IDictionary<string, object> dict:
                    sb.Append('{');
                    bool first = true;
                    foreach (var kv in dict) {
                        if (!first) sb.Append(',');
                        sb.Append('"'); WriteEscaped(sb, kv.Key); sb.Append("\":");
                        Write(sb, kv.Value);
                        first = false;
                    }
                    sb.Append('}');
                    return;
                case IDictionary<string, string> sdict:
                    sb.Append('{');
                    bool sfirst = true;
                    foreach (var kv in sdict) {
                        if (!sfirst) sb.Append(',');
                        sb.Append('"'); WriteEscaped(sb, kv.Key); sb.Append("\":\"");
                        WriteEscaped(sb, kv.Value); sb.Append('"');
                        sfirst = false;
                    }
                    sb.Append('}');
                    return;
                case System.Collections.IEnumerable arr:
                    sb.Append('[');
                    bool afirst = true;
                    foreach (var item in arr) {
                        if (!afirst) sb.Append(',');
                        Write(sb, item);
                        afirst = false;
                    }
                    sb.Append(']');
                    return;
                default:
                    sb.Append('"'); WriteEscaped(sb, v.ToString()); sb.Append('"');
                    return;
            }
        }

        static void WriteEscaped(StringBuilder sb, string s) {
            foreach (var c in s) {
                switch (c) {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.AppendFormat("\\u{0:X4}", (int)c);
                        else sb.Append(c);
                        break;
                }
            }
        }

        /// <summary>Minimal deserialiser for LRS_endpoints.json only.</summary>
        public static object Deserialize(string s) {
            int i = 0;
            return Parse(s, ref i);
        }

        static object Parse(string s, ref int i) {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            var c = s[i];
            if (c == '{') return ParseObj(s, ref i);
            if (c == '[') return ParseArr(s, ref i);
            if (c == '"') return ParseStr(s, ref i);
            if (c == 't' || c == 'f') return ParseBool(s, ref i);
            if (c == 'n') { i += 4; return null; }
            return ParseNum(s, ref i);
        }
        static Dictionary<string, object> ParseObj(string s, ref int i) {
            var d = new Dictionary<string, object>();
            i++; SkipWs(s, ref i);
            while (s[i] != '}') {
                var k = ParseStr(s, ref i);
                SkipWs(s, ref i); i++; // ':'
                var v = Parse(s, ref i);
                d[k] = v;
                SkipWs(s, ref i);
                if (s[i] == ',') { i++; SkipWs(s, ref i); }
            }
            i++;
            return d;
        }
        static List<object> ParseArr(string s, ref int i) {
            var l = new List<object>();
            i++; SkipWs(s, ref i);
            while (s[i] != ']') {
                l.Add(Parse(s, ref i));
                SkipWs(s, ref i);
                if (s[i] == ',') { i++; SkipWs(s, ref i); }
            }
            i++;
            return l;
        }
        static string ParseStr(string s, ref int i) {
            i++; var sb = new StringBuilder();
            while (s[i] != '"') {
                if (s[i] == '\\') { i++; sb.Append(s[i]); i++; continue; }
                sb.Append(s[i]); i++;
            }
            i++;
            return sb.ToString();
        }
        static bool ParseBool(string s, ref int i) {
            if (s[i] == 't') { i += 4; return true; }
            i += 5; return false;
        }
        static double ParseNum(string s, ref int i) {
            int start = i;
            while (i < s.Length && "-+0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
        }
        static void SkipWs(string s, ref int i) {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }
}
