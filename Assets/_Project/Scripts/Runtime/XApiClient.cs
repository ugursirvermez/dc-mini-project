// Assets/_Project/Scripts/Runtime/XApiClient.cs
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Thin xAPI client. Batches statements, retries on network failure,
    /// persists queued statements to PlayerPrefs between sessions.
    /// See Docs/05_XAPI_CONTRACT.md for the schema.
    /// </summary>
    public class XApiClient : MonoBehaviour {
        public static XApiClient Instance { get; private set; }

        [SerializeField] XApiExtensionSO extensions;
        [SerializeField] float flushIntervalSeconds = 2f;
        [SerializeField] int maxRetries = 3;

        readonly Queue<string> queue = new Queue<string>();
        LrsEndpoint endpoint;

        const string PLAYER_PREFS_QUEUE = "dc.xapi.queue";
        const string DEFAULT_NAMESPACE = "https://dc-mini-project.io/xapi/extensions/";

        void Awake() {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadEndpoint();
            LoadQueueFromPrefs();
            StartCoroutine(FlushLoop());
        }

        /// <summary>Public API — emit a statement. Fire-and-forget.</summary>
        public static void Emit(string verbId, string objectId,
                                Dictionary<string, object> ctxExtensions = null) {
            if (Instance == null) return;
            var statement = Instance.BuildStatement(verbId, objectId, ctxExtensions);
            if (statement == null) return;
            Instance.queue.Enqueue(statement);
            Instance.SaveQueueToPrefs();
        }

        string BuildStatement(string verbId, string objectId,
                              Dictionary<string, object> ctxExtensions) {
            // Validate extension keys against the whitelist.
            if (ctxExtensions != null && extensions != null) {
                foreach (var k in ctxExtensions.Keys) {
                    if (System.Array.IndexOf(extensions.allowedKeys, k) < 0) {
                        Debug.LogError($"[XApi] Extension key '{k}' not in whitelist. Refusing to emit.");
                        return null;
                    }
                }
            }

            var actor = new Dictionary<string, object> {
                {"objectType", "Agent"},
                {"name", GetLearnerAlias()},
                {"account", new Dictionary<string, object> {
                    {"homePage", "https://dc-mini-project.io"},
                    {"name", GetAnonymousUuid()}
                }}
            };
            var verb = new Dictionary<string, object> {
                {"id", $"https://dc-mini-project.io/xapi/verbs/{verbId}"},
                {"display", new Dictionary<string, string> { {"en-US", verbId.Replace('-', ' ')} }}
            };
            var obj = new Dictionary<string, object> {
                {"id", $"https://dc-mini-project.io/xapi/objects/{objectId}"},
                {"objectType", "Activity"}
            };

            var extNs = extensions != null ? extensions.namespaceUri : DEFAULT_NAMESPACE;
            var extensionsPayload = new Dictionary<string, object>();
            if (ctxExtensions != null) {
                foreach (var kv in ctxExtensions) {
                    extensionsPayload[$"{extNs}{kv.Key}"] = kv.Value;
                }
            }
            var context = new Dictionary<string, object> {
                {"extensions", extensionsPayload}
            };

            var stmt = new Dictionary<string, object> {
                {"actor", actor},
                {"verb", verb},
                {"object", obj},
                {"context", context},
                {"timestamp", DateTime.UtcNow.ToString("o")}
            };
            return SimpleJson.Serialize(stmt);
        }

        IEnumerator FlushLoop() {
            var wait = new WaitForSeconds(flushIntervalSeconds);
            while (true) {
                yield return wait;
                while (queue.Count > 0) {
                    var stmt = queue.Peek();
                    bool ok = false;
                    yield return TryPost(stmt, r => ok = r);
                    if (ok) {
                        queue.Dequeue();
                        SaveQueueToPrefs();
                    } else break;  // network failed; keep in queue for next tick
                }
            }
        }

        IEnumerator TryPost(string body, System.Action<bool> onDone) {
            if (endpoint == null || string.IsNullOrEmpty(endpoint.url)) {
                onDone(false); yield break;
            }
            using (var req = new UnityWebRequest(endpoint.url, "POST")) {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("X-Experience-API-Version", "1.0.3");
                if (!string.IsNullOrEmpty(endpoint.auth))
                    req.SetRequestHeader("Authorization", endpoint.auth);
                yield return req.SendWebRequest();
                onDone(req.result == UnityWebRequest.Result.Success);
            }
        }

        void LoadEndpoint() {
            // Platform-safe read (sync in Editor, async on Android/WebGL). Until the endpoint
            // arrives, statements simply stay queued — FlushLoop tolerates a null endpoint.
            StreamingTextRunner.Load("LRS_endpoints.json", raw => {
                if (raw == null) {
                    Debug.LogWarning("[XApi] LRS_endpoints.json not found — statements will queue only.");
                    return;
                }
                var dict = SimpleJson.Deserialize(raw) as Dictionary<string, object>;
                if (dict != null && dict.TryGetValue("primary", out var p) && p is Dictionary<string, object> pd) {
                    endpoint = new LrsEndpoint {
                        url = pd.TryGetValue("url", out var u) ? u as string : null,
                        auth = pd.TryGetValue("auth", out var a) ? a as string : null
                    };
                }
            });
        }

        void SaveQueueToPrefs() {
            var list = new List<string>(queue);
            PlayerPrefs.SetString(PLAYER_PREFS_QUEUE, string.Join("\n---STMT---\n", list));
            PlayerPrefs.Save();
        }

        void LoadQueueFromPrefs() {
            var raw = PlayerPrefs.GetString(PLAYER_PREFS_QUEUE, "");
            if (string.IsNullOrEmpty(raw)) return;
            foreach (var s in raw.Split(new[] { "\n---STMT---\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                queue.Enqueue(s);
        }

        string GetLearnerAlias() {
            return PlayerPrefs.GetString("dc.learner.alias", "learner");
        }

        string GetAnonymousUuid() {
            var uuid = PlayerPrefs.GetString("dc.learner.uuid", "");
            if (string.IsNullOrEmpty(uuid)) {
                uuid = System.Guid.NewGuid().ToString();
                PlayerPrefs.SetString("dc.learner.uuid", uuid);
            }
            return uuid;
        }

        [System.Serializable]
        class LrsEndpoint {
            public string url;
            public string auth;
        }
    }
}
