// Assets/_Project/Scripts/Runtime/Localization/LocaleService.cs
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Reads StreamingAssets/string_table.csv shipped with the app, exposes localised
    /// strings by key. Small, no Unity Localization dependency at Phase-1 (dependency-lite).
    /// </summary>
    public static class LocaleService {
        static Dictionary<string, Dictionary<string, string>> table;
        public static string CurrentCode { get; private set; } = "en-US";
        public static System.Action OnLocaleChanged;

        public static void Initialise() {
            if (table != null) return;
            table = new Dictionary<string, Dictionary<string, string>>();
            // Platform-safe read: sync on Editor/Standalone, async on Android/WebGL.
            StreamingTextRunner.Load("string_table.csv", raw => {
                if (raw == null) {
                    Debug.LogWarning("[Locale] string_table.csv could not be read from StreamingAssets.");
                    return;
                }
                ParseCsv(raw);
                // Always start in English; the learner switches to Turkish in Onboarding.
                CurrentCode = "en-US";
                // Labels that resolved before the table loaded show raw keys — refresh them all.
                OnLocaleChanged?.Invoke();
            });
        }

        public static void SetLocale(string code) {
            CurrentCode = code;
            PlayerPrefs.SetString("dc.locale", code);
            OnLocaleChanged?.Invoke();
        }

        public static string Get(string key) {
            if (table == null) Initialise();   // lazy — callers may run before HubBootstrap
            if (string.IsNullOrEmpty(key) || table == null) return key;
            if (table.TryGetValue(key, out var row) &&
                row.TryGetValue(CurrentCode, out var value)) return value;
            if (table != null && table.TryGetValue(key, out var r2) &&
                r2.TryGetValue("en-US", out var enFallback)) return enFallback;
            return key;
        }

        static void ParseCsv(string csv) {
            var lines = csv.Split('\n');
            if (lines.Length < 2) return;
            var headers = SplitCsvLine(lines[0]);
            for (int r = 1; r < lines.Length; r++) {
                var line = lines[r].Trim();
                if (string.IsNullOrEmpty(line)) continue;
                var cells = SplitCsvLine(line);
                if (cells.Length < 3) continue;
                var key = cells[0];
                var row = new Dictionary<string, string>();
                for (int c = 1; c < cells.Length && c < headers.Length; c++) {
                    row[headers[c]] = cells[c];
                }
                table[key] = row;
            }
        }

        static string[] SplitCsvLine(string line) {
            var cells = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++) {
                var c = line[i];
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (c == ',' && !inQuotes) { cells.Add(sb.ToString()); sb.Clear(); continue; }
                sb.Append(c);
            }
            cells.Add(sb.ToString());
            return cells.ToArray();
        }
    }
}
