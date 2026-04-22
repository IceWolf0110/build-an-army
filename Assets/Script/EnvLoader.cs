// EnvLoader.cs
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace HuynnLib
{
    [Serializable]
    public class AppConfig
    {
        public string SECRET_KEY;
        public string VERSION;

        public string CONTRACT_ADDR;
        public string TOKEN_WLD;

        public string TOKEN_BAA;
        public string ENV;

        public string BASE_URL;
    }

    [AddComponentMenu("HuynnLib/Env Loader")]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10000)] // chạy thật sớm
    public class EnvLoader : MonoBehaviour
    {
        public static AppConfig Current { get; private set; }
        public static bool IsReady { get; private set; }

        // Nếu bạn muốn các hệ thống khác chờ:
        public static IEnumerator WaitUntilReady()
        {
            while (!IsReady) yield return null;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private IEnumerator Start()
        {
            IsReady = false;

            // 1) Ưu tiên StreamingAssets (đồng nhất mọi platform)
            var saPath = CombineUrl(Application.streamingAssetsPath, "config.json");

#if UNITY_WEBGL && !UNITY_EDITOR
            // Trong WebGL, thêm query để bust cache
            saPath = AddCacheBuster(saPath, Application.version);
#endif
            yield return LoadFromUrl(saPath, onSuccess: cfg =>
            {
                Current = cfg;
                IsReady = true;
                Debug.Log($"[Env] Loaded from StreamingAssets | ENV={cfg.ENV} VERSION={cfg.VERSION}");
            });

            if (IsReady) yield break;

            // 2) Fallback: cạnh index.html (nếu bạn deploy để ở root)
#if UNITY_WEBGL && !UNITY_EDITOR
            var rootPath = "./config.json";
            rootPath = AddCacheBuster(rootPath, Application.version);
            yield return LoadFromUrl(rootPath, onSuccess: cfg =>
            {
                Current = cfg;
                IsReady = true;
                Debug.Log($"[Env] Loaded from ./config.json | VERSION={cfg.VERSION}");
            });
#else
            // 3) Fallback editor/standalone: cũng thử file cạnh build (ít dùng)
            var rootFs = System.IO.Path.Combine(Application.dataPath, "../config.json");
            var rootUrl = ToRequestUrl(rootFs);
            yield return LoadFromUrl(rootUrl, onSuccess: cfg =>
            {
                Current = cfg;
                IsReady = true;
                Debug.Log($"[Env] Loaded fallback near build | ENV={cfg.ENV} VERSION={cfg.VERSION}");
            });
#endif

            if (!IsReady)
            {
                Debug.LogError("[Env] Could not load config.json from any location. Check file path/hosting/cors/cache.");
            }
        }

        // ---------- Helpers ----------

        private static IEnumerator LoadFromUrl(string url, Action<AppConfig> onSuccess)
        {
            var niceUrl = url; // giữ lại để log
            using (var req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
                var ok = (req.result == UnityWebRequest.Result.Success);
#else
                var ok = !(req.isNetworkError || req.isHttpError);
#endif
                if (!ok)
                {
                    Debug.LogWarning($"[Env] Load failed: {req.error} | url={niceUrl}");
                    yield break;
                }

                try
                {
                    var text = req.downloadHandler.text;
                    var cfg = JsonUtility.FromJson<AppConfig>(text);
                    if (cfg == null) throw new Exception("JSON parse result is null");
                    onSuccess?.Invoke(cfg);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Env] Parse error at url={niceUrl}\n{e}");
                }
            }
        }

        // Kết hợp path/URL an toàn cho cả FS & Web
        private static string CombineUrl(string basePath, string relative)
        {
            if (string.IsNullOrEmpty(basePath)) return relative;
            basePath = basePath.Replace("\\", "/").TrimEnd('/');
            relative = relative.Replace("\\", "/").TrimStart('/');
            var combined = $"{basePath}/{relative}";
            return ToRequestUrl(combined);
        }

        // Chuẩn hóa thành URL hợp lệ cho UnityWebRequest
        private static string ToRequestUrl(string pathOrUrl)
        {
            var s = pathOrUrl.Replace("\\", "/");

            // Nếu đã là http(s) hoặc đã có scheme file/jar thì giữ nguyên
            if (s.StartsWith("http://") || s.StartsWith("https://") ||
                s.StartsWith("file://") || s.StartsWith("jar:file://"))
                return s;

#if UNITY_WEBGL && !UNITY_EDITOR
            // Trên WebGL, Application.streamingAssetsPath trả thường là "StreamingAssets"
            // dùng relative URL (cùng origin) là ổn.
            return s;
#else
            // Editor/Standalone: chuyển sang file:// nếu là đường dẫn hệ thống
            return "file://" + s;
#endif
        }

        private static string AddCacheBuster(string url, string verOrTag)
        {
            // nếu url đã có query thì nối bằng &; không thì dùng ?
            return url.Contains("?") ? $"{url}&v={UnityWebRequest.EscapeURL(verOrTag)}"
                                     : $"{url}?v={UnityWebRequest.EscapeURL(verOrTag)}";
        }
    }
}
