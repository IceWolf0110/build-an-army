using System;
using UnityEngine;
using System.Collections;
using SimpleJSON;  
using DVAH;
using Watermelon;

public class ConnectionChecker : MonoBehaviour
{
    public static ConnectionChecker Instance { get; private set; }

    public float checkInterval = 5f;
    public float timeOutThreshold = 10f;

    // private const string HealthEndpoint = "api/health";
    // private const string HealthyStatus = "healthy";
    private const string ReconnectingMessage = "Reconnecting..";

    private Coroutine checkConnectionCoroutine;
    private bool isReconnecting;
    private float _lastPongTime;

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
        Module.Event_SignIn += OnSignInResult;
        
        NetworkingPeer.Instant.ListenEvent("pong_heartbeat", OnPongReceived);

        _lastPongTime = Time.time;

        if (checkConnectionCoroutine == null)
        {
            checkConnectionCoroutine = StartCoroutine(CheckConnectionRoutine());
        }
    }

    private void OnDisable()
    {
        Module.Event_SignIn -= OnSignInResult;
        NetworkingPeer.Instant.RemoveListener("pong_heartbeat", OnPongReceived);

        if (checkConnectionCoroutine != null)
        {
            StopCoroutine(checkConnectionCoroutine);
            checkConnectionCoroutine = null;
        }
    }
    
    private void OnPongReceived(string data)
    {
        _lastPongTime = Time.time;
    }

    private IEnumerator CheckConnectionRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(checkInterval);

            if (isReconnecting)
                continue;

            // Gửi request check connection
            NetworkingPeer.Instant.EmmitEvent("ping_heartbeat", "{}");

            if (Time.time - _lastPongTime > timeOutThreshold)
            {
                Debug.LogWarning("[Monitor] Server timed out. Forcing reconnect...");
                HandleConnectionCheckResponse();
            }
        }
    }

    // Đổi method thành bị time out thì reconnect luôn
    private void HandleConnectionCheckResponse()
    {
        Debug.LogWarning("Connection check failed (timeout/network error). Reconnecting...");
        OnRetryConnection();
        
        // if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
        // {
        //     // Thất bại (timeout hoặc lỗi network) -> Reconnect
        //     Debug.LogWarning("Connection check failed (timeout/network error). Reconnecting...");
        //     OnRetryConnection();
        //     return;
        // }
        //
        // var data = JSON.Parse(req.response);
        // if (data == null)
        // {
        //     Debug.LogWarning("Connection check failed: invalid response payload. Reconnecting...");
        //     OnRetryConnection();
        //     return;
        // }
        //
        // string status = data["status"].Value;
        // if (status != HealthyStatus)
        // {
        //     // Backend health endpoint trả status: healthy/unhealthy
        //     Debug.LogWarning($"Connection check failed: status={status}. Reconnecting...");
        //     OnRetryConnection();
        //     return;
        // }
        //
        // Debug.Log("Connection check successful.");
    }

    private void OnRetryConnection()
    { 
        if (isReconnecting)
            return;

        isReconnecting = true;

        ReconnectingGraphics.Show(ReconnectingMessage);

        try {
            MiniAppBridge.Instant.CallLogin();
        }
        catch (Exception e) {
            Debug.LogError("[ConnectionChecker] Error trying to reconnect: " + e);
            isReconnecting = false;
        }
    }

    private void OnSignInResult(bool isSuccess)
    {
        isReconnecting = false;

        if (isSuccess)
        {
            ReconnectingGraphics.HideCurrent();
            return;
        }

        // Keep panel open so input stays blocked while waiting for next retry.
        ReconnectingGraphics.Show(ReconnectingMessage);
    }
}