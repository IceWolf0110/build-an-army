using UnityEngine;
using System;
using System.Threading;
using System.Collections.Concurrent;
using SimpleJSON;
using DVAH;
using Watermelon;

public class PlayerSessionSync : MonoBehaviour
{
    public static PlayerSessionSync Instance { get; private set; }

    [SerializeField] public float syncInterval = 2f; // Interval polling (giây)

    private volatile string safeJwt = "";
    private volatile string safeWalletID = "";
    
    private Thread syncThread;
    private bool isRunning = true;

    private ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();

    // Cache match data để có thể access từ main thread
    private JSONNode cachedMatchData;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        NetworkingPeer.Instant.ListenEvent("session_sync_response", ResponseFromSocket);
        
        StartSyncThread();
    }

    private void OnDisable()
    {
        NetworkingPeer.Instant.RemoveListener("session_sync_response", ResponseFromSocket);
        
        StopSyncThread();
    }

    private void Update() {
        safeJwt = Module.jwt;
        safeWalletID = Module.walletID;
        
        // Xử lý actions từ background thread trên main thread (thread-safe)
        while (mainThreadActions.TryDequeue(out Action action))
        {
            action?.Invoke();
        }
    }

    private void OnDestroy()
    {
        StopSyncThread();
    }

    // ===== Background Thread Loop =====

    private void SyncLoop()
    {
        while (isRunning)
        {
            try
            {
                if (string.IsNullOrEmpty(safeJwt))
                {
                    WaitForNextSyncTick();
                    continue;
                }
                
                // NOTE: Thay vì chờ req hoàn thành, Socket sẽ gọi một event mới luôn nên chỉ cần emit event rồi bỏ xó ở đó
                NetworkingPeer.Instant.EmmitEvent("get_user_data_session_sync", safeWalletID);

                if (!isRunning)
                {
                    break;
                }
            }
            catch (Exception e)
            {
                mainThreadActions.Enqueue(() =>
                {
                    Debug.LogError($"[Sync] Thread error: {e.Message}");
                });
            }

            WaitForNextSyncTick();
        }
    }

    private void StartSyncThread()
    {
        if (syncThread != null && syncThread.IsAlive)
        {
            return;
        }

        isRunning = true;
        syncThread = new Thread(SyncLoop)
        {
            IsBackground = true,
            Name = "PlayerSessionSyncThread"
        };
        syncThread.Start();
    }

    private void StopSyncThread()
    {
        isRunning = false;

        if (syncThread != null && syncThread.IsAlive)
        {
            syncThread.Join();
        }

        syncThread = null;
    }

    private void WaitForNextSyncTick()
    {
        int totalSleepMs = Mathf.Max(100, (int)(syncInterval * 1000f));
        int sleptMs = 0;

        while (isRunning && sleptMs < totalSleepMs)
        {
            Thread.Sleep(50);
            sleptMs += 50;
        }
    }

    // ===== Main Thread Methods =====
    private void ResponseFromSocket(string responseText) {
        mainThreadActions.Enqueue(() => HandleUserDataResponse(responseText));
    }
    
    private void HandleUserDataResponse(string responseText)
    {
        if (string.IsNullOrEmpty(responseText))
        {
            Debug.LogWarning("[Sync] Empty userData response.");
            return;
        }

        var payload = JSON.Parse(responseText);
        if (payload == null)
        {
            Debug.LogWarning("[Sync] Invalid userData payload.");
            return;
        }

        if (payload["status"] != "success")
        {
            Debug.LogWarning($"[Sync] userData response error: {payload["message"]}");
            return;
        }

        JSONNode userData = payload["data"];
        if (userData == null)
        {
            Debug.LogWarning("[Sync] userData payload has no data node.");
            return;
        }

        cachedMatchData = userData;
        ApplyUserData(cachedMatchData);
    }

    private void ApplyUserData(JSONNode userData)
    {
        string walletAddress = GetString(userData, "walletAddress", string.Empty);
        if (!string.IsNullOrEmpty(walletAddress))
        {
            Module.walletID = walletAddress;
        }

        int level = 0;
        if (TryGetInt(userData, "level", out level))
        {
            SaveController.GetSaveObject<LevelNumberSave>("Level Number Save").SetLevelNumber(level);
        }

        int baa = 0;
        if (TryGetInt(userData, "BAA", out baa))
        {
            CurrencyController.Set(CurrencyType.BAA, baa);
        }

        string currentSkin = GetString(userData, "currentSkin", string.Empty);
        Debug.Log($"[Sync] userData updated => wallet:{walletAddress}, level:{level}, BAA:{baa}, currentSkin:{currentSkin}");
    }

    private static string GetString(JSONNode node, string key, string defaultValue)
    {
        if (node == null)
        {
            return defaultValue;
        }

        string value = node[key].Value;
        return string.IsNullOrEmpty(value) ? defaultValue : value;
    }

    private static bool TryGetInt(JSONNode node, string key, out int value)
    {
        value = 0;

        if (node == null || string.IsNullOrEmpty(key))
        {
            return false;
        }

        string raw = node[key].Value;
        return int.TryParse(raw, out value);
    }

}