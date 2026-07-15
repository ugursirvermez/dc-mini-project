// Assets/_Project/Scripts/Runtime/StreamingTextRunner.cs
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace DC.Runtime {
    /// <summary>
    /// Platform-safe StreamingAssets text reader. Editor/Standalone read the file directly;
    /// Android (inside the APK, jar:// URL) and WebGL (http URL) fetch it asynchronously via
    /// UnityWebRequest and invoke the callback when done. Callers must tolerate a delayed
    /// callback (LocaleService refreshes labels via OnLocaleChanged; XApiClient just keeps
    /// queueing until the endpoint arrives).
    /// </summary>
    public class StreamingTextRunner : MonoBehaviour {
        public static void Load(string fileName, System.Action<string> onLoaded) {
            var path = Path.Combine(Application.streamingAssetsPath, fileName);
            if (!path.Contains("://")) {
                onLoaded(File.Exists(path) ? File.ReadAllText(path) : null);
                return;
            }
            var go = new GameObject("StreamingTextRunner");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<StreamingTextRunner>();
            runner.StartCoroutine(runner.Fetch(path, s => { onLoaded(s); Destroy(go); }));
        }

        IEnumerator Fetch(string url, System.Action<string> cb) {
            using (var req = UnityWebRequest.Get(url)) {
                yield return req.SendWebRequest();
                cb(req.result == UnityWebRequest.Result.Success ? req.downloadHandler.text : null);
            }
        }
    }
}
