// Assets/_Project/Scripts/Runtime/Stations/StationUiBase.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DC.Runtime {
    /// <summary>
    /// Shared helpers for station panels: wire child Buttons by name, and group mutually
    /// exclusive choices (locale, comfort, display name) so the picked one stays visibly
    /// highlighted — the panel always shows what is currently selected.
    /// </summary>
    public abstract class StationUiBase : MonoBehaviour {
        static readonly Color SelectedColor = new Color(0.24f, 0.62f, 0.38f, 1f);   // green

        readonly Dictionary<string, List<Button>> choiceGroups = new Dictionary<string, List<Button>>();
        readonly Dictionary<Button, Color> baseColors = new Dictionary<Button, Color>();

        protected void Wire(string buttonName, UnityAction onClick) {
            var b = FindButton(buttonName);
            if (b == null) return;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => { UiSfx.Click(); onClick?.Invoke(); });
        }

        /// <summary>Wire a button into a mutually-exclusive group; clicking highlights it.</summary>
        protected void WireChoice(string buttonName, string group, UnityAction onClick,
                                  bool selectedByDefault = false) {
            var b = FindButton(buttonName);
            if (b == null) return;
            if (!choiceGroups.TryGetValue(group, out var list))
                choiceGroups[group] = list = new List<Button>();
            if (!list.Contains(b)) list.Add(b);
            if (b.targetGraphic is Image img && !baseColors.ContainsKey(b))
                baseColors[b] = img.color;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => { UiSfx.Click(); Select(group, b); onClick?.Invoke(); });
            if (selectedByDefault) Select(group, b);
        }

        void Select(string group, Button chosen) {
            if (!choiceGroups.TryGetValue(group, out var list)) return;
            foreach (var b in list) {
                if (b.targetGraphic is Image img)
                    img.color = b == chosen ? SelectedColor
                              : (baseColors.TryGetValue(b, out var c) ? c : img.color);
            }
        }

        protected Button FindButton(string buttonName) {
            foreach (var b in GetComponentsInChildren<Button>(true))
                if (b.name == buttonName) return b;
            return null;
        }

        protected Toggle FindToggle(string toggleName) {
            foreach (var t in GetComponentsInChildren<Toggle>(true))
                if (t.name == toggleName) return t;
            return null;
        }
    }
}
