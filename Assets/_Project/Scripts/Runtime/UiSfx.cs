// Assets/_Project/Scripts/Runtime/UiSfx.cs
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Tiny global UI sound service. Clips ship in Resources/Audio (Pixabay Content License,
    /// fetched by Tools/fetch_assets.py --only audio). Click on every button press; chime on
    /// successes (kiosk check, mark success, badge).
    /// </summary>
    public static class UiSfx {
        static AudioSource src;
        static AudioClip click, chime;

        static void Ensure() {
            if (src != null) return;
            var go = new GameObject("UiSfx");
            Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            click = Resources.Load<AudioClip>("Audio/ui_click");
            chime = Resources.Load<AudioClip>("Audio/success_chime");
        }

        public static void Click() { Ensure(); if (click != null) src.PlayOneShot(click, 0.6f); }
        public static void Chime() { Ensure(); if (chime != null) src.PlayOneShot(chime, 0.85f); }
    }
}
