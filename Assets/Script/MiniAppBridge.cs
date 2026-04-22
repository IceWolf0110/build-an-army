using UnityEngine;
using System;
using System.Collections;
using System.Runtime.InteropServices;
using HuynnLib;
using Watermelon;
using DVAH;
using SimpleJSON;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// addContract:0xb60B3c5A52E26f8f8F01438F4A5E840C7C2861Ba
/// tokenWLD: 0x8603a12c549007a3AFE026EFAD797640Bda30760
/// tokenDAL: 0x717ef2955c812a1deC5BC4d3f90721445BFD6839
/// </summary>


[Serializable]
public class LoginResult { public string status; public string jwt; public string wallet; public string message; public string userData; }
[Serializable]
public class DepositResult { public string status; public string hash; public string message; public float amout; public string tokenCode; }
[Serializable]
public class TokenBalanceResult { public string status; public string balance; public string message; public string tokenCode; }

[Serializable]
public class SwappBAAResult { public string status;  public string message;  public string hash; }
 
[Serializable]
public class MiniKitUserResponse { public string walletId; public string username; }

public class MiniAppBridge : Singleton<MiniAppBridge>
{
    public static event Action<string, string> OnUsernameResolved;
    
    
    
    public const string addContract = "0x1Cb28215b5A2Fd60FAb41c1e8f736f991F2D34f2";
    public const string tokenWLD = "0x8603a12c549007a3AFE026EFAD797640Bda30760";
    public const string tokenDAL = "0xBdb318C73C79957Bc38ED92Ef55398F786D8b608";

    [DllImport("__Internal")] private static extern void LoginFromUnity(string url, string jwt);
    [DllImport("__Internal")] private static extern void DepositFromUnity(string contract, string token, string amount, string payload, string tokenCode);
    [DllImport("__Internal")] private static extern void GetTokenBalanceFromUnity(string tokenAddress, string walletAddress, string tokenCode);

    [DllImport("__Internal")] private static extern void ShowPopUp(string noti);
    [DllImport("__Internal")] private static extern void ShowToast(string noti);

    [DllImport("__Internal")] private static extern void OpenSwapBAA(string address, string payload);

    [DllImport("__Internal")] private static extern void HandleNotiPermission();
    
    [DllImport("__Internal")] private static extern void GetUsernameJS(string walletId);


    [SerializeField] Canvas popupNoti;
    [SerializeField] Text _content, btnConten;
    [SerializeField] Button btnFunc;
    [SerializeField] Canvas popUpBanner;
    public static bool isBannerShown = false;


    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(this.gameObject);

        #if UNITY_WEBGL && !UNITY_EDITOR
HandleNotiPermission();
        #endif
    }

    public void popUpAction(string content, string btnTxt = "", Action btnAction = null)
    {
        btnFunc.onClick.RemoveAllListeners();
        _content.text = content;
        btnFunc.onClick.AddListener(() =>
        {
            btnAction?.Invoke();
        });

        btnConten.text = btnTxt;
        btnFunc.gameObject.SetActive(btnTxt != "");
        popupNoti.enabled = true;
    }

    public void PlayPvp()
    {
        GameController.Unload(null);
        Tween.RemoveAll();
        SceneManager.LoadScene("PVP");
        popUpBannerAction();
    }

    public void popUpBannerAction()
    {
        Debug.LogError("" + isBannerShown);
        if (isBannerShown) return ;

        popUpBanner.enabled = true;
        Debug.LogError("Showed banner");
        isBannerShown = true;
    }

    public void ShowNoti(string content)
    {
        ShowToast(content);
    }

    public Action<bool, SwappBAAResult> onCallSwapBAAAction = null;
    public void CallSwapBAA(string amount, Action<bool, SwappBAAResult> onDone = null)
    {
        onCallSwapBAAAction = onDone;
        StartCoroutine(SwapRoutine(amount));
    }

    private IEnumerator SwapRoutine(string amount)
    {
        var data = $"{{ \"tokenIn\": \"{EnvLoader.Current.TOKEN_WLD}\", \"tokenOut\": \"{EnvLoader.Current.TOKEN_BAA}\", \"amountOut\": \"{amount}\"  }}";
        var req = new RequestBase("api/user/request-swap", data);
        _ = req.Send();

        yield return new WaitUntil(() => req.isDone);

        if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
        {
            ShowNoti(req.response);
            onCallSwapBAAAction?.Invoke(false, null);
            yield break;
        }

        string payload = "";
        try 
        {
            var dataParse = JSON.Parse(req.response);
            // Use .Value to avoid double-quotes that break the JS bridge
            payload = dataParse["data"].Value; 
        
            if (string.IsNullOrEmpty(payload)) {
                payload = dataParse["data"].ToString(); // Fallback
            }

            // Call outside the routine to ensure the Wasm stack is clean
            ExecuteBridgeSwap(payload);
        }
        catch (Exception ex) 
        {
            Debug.LogError($"[SwapRoutine] JSON Error: {ex.Message}");
            onCallSwapBAAAction?.Invoke(false, null);
        }
    }

    // Keeping this as a standard method prevents "Closure" signature mismatches
    private void ExecuteBridgeSwap(string payload) 
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        try {
            OpenSwapBAA(EnvLoader.Current.CONTRACT_ADDR, payload);
        } catch (Exception e) {
            Debug.LogError($"[Bridge] OpenSwapBAA Failed: {e.Message}");
        }
        #endif
    }


    public void OnCallSwapBAADone(string json)
    {
        try 
        {
            var result = JsonUtility.FromJson<SwappBAAResult>(json);
            if (result != null && result.status == "success")
            {
                ShowNoti("Buy BAA success!!");
                onCallSwapBAAAction?.Invoke(true, result);
            }
            else
            {
                ShowNoti("Buy BAA fail!!");
                onCallSwapBAAAction?.Invoke(false, result);
            }
        }
        catch (Exception e) 
        {
            Debug.LogError($"[MiniAppBridge] Error in OnCallSwapBAADone: {e.Message}");
            onCallSwapBAAAction?.Invoke(false, null);
        }
        finally 
        {
            onCallSwapBAAAction = null;
        }
    }


    #region Login & deposit
    public void CallLogin()
    {
        try {
            LoginFromUnity(Module.baseUrl, Module.jwt);
        } catch (Exception e) {
            Debug.LogError($"[Bridge] Login Call Failed: {e.Message}");
        }
    }

    public event Action<bool, DepositResult> OnDepositDone;
    public void CallDeposit(string amount, string payload = "501", string tokenCode = "WLD", Action<bool, DepositResult> callback = null)
    {
        try {
            var token = tokenCode == "WLD" ? EnvLoader.Current.TOKEN_WLD : EnvLoader.Current.TOKEN_BAA;
            OnDepositDone = callback;

            #if UNITY_WEBGL && !UNITY_EDITOR
            if(string.IsNullOrEmpty(EnvLoader.Current.CONTRACT_ADDR)) throw new Exception("Contract Address is Missing");
            
            DepositFromUnity(
                EnvLoader.Current.CONTRACT_ADDR,
                token,
                amount,
                payload,
                tokenCode
            );
            #endif

            #if UNITY_EDITOR
            var fakeDepositResultForTesting = new DepositResult();
            fakeDepositResultForTesting.status = "success";
            fakeDepositResultForTesting.amout = Module.FormatF2FallbackDouble(amount);
            fakeDepositResultForTesting.hash = "Testing Deposit: " + DateTime.Now.ToShortTimeString();
            fakeDepositResultForTesting.tokenCode = tokenCode;

            OnDepositResult(JsonUtility.ToJson(fakeDepositResultForTesting));
            #endif
        } catch (Exception e) {
            Debug.LogError($"[Bridge] Deposit Call Failed: {e.Message}");
            callback?.Invoke(false, null);
        }
    }

    public void CallDepositSKIP(string _wld)
    {
        Debug.Log($"Deposit Called: {_wld}");
#if UNITY_WEBGL && !UNITY_EDITOR
        // DepositFromUnity(
        //     addContract,
        //     EnvLoader.Current.WALLET_ADDRESS,
        //     _wld,
        //     "500"
        // );
#endif
        //depositvalue = Module.deposit_SKIP();
    }

    public void CallGetToken()
    {
        Debug.Log($"CallGetToken: {EnvLoader.Current.TOKEN_WLD} -- {Module.walletID} ");
        CallGetTokenBalance(EnvLoader.Current.TOKEN_WLD, Module.walletID, "WLD");
        CallGetTokenBalance(EnvLoader.Current.TOKEN_BAA, Module.walletID, "BAA");
    }

    public void CallGetTokenBalance(string _tokenAddress, string walletAddress, string tokenCode)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        GetTokenBalanceFromUnity(_tokenAddress, walletAddress, tokenCode);
#else
        Debug.LogWarning("GetTokenBalanceFromUnity can only be called in a WebGL build. Skipping in Editor.");
#endif
    }

    public void CallGetUsername(string walletId) {
        if (string.IsNullOrEmpty(walletId)) return;
        Debug.Log($"C#: Asking JS to fetch username for {walletId}");

        #if UNITY_WEBGL && !UNITY_EDITOR
        GetUsernameJS(walletId);
        #endif
    }


    private bool _isInvokeRepeatingCalled;
    public void OnLoginResult(string json)
    {
        try {
            var result = JsonUtility.FromJson<LoginResult>(json);
            if (result.status == "success")
            {
                Module.jwt = result.jwt;
                Module.walletID = result.wallet;
                Module.Action_EventSignIn(true);
                
                if (!_isInvokeRepeatingCalled) {
                    _isInvokeRepeatingCalled = true;
                    InvokeRepeating(nameof(CallGetToken), 1, 3);
                }
            }
            else
            {
                Debug.LogError("Login error: " + result.message);
                Module.Action_EventSignIn(false);
            }
        } catch (Exception e) {
            Debug.LogError($"[Bridge] OnLoginResult Crash: {e.Message}");
            Module.Action_EventSignIn(false);
        }
    }

    public void OnDepositResult(string json)
    {
        try {
            var result = JsonUtility.FromJson<DepositResult>(json);
            if (result.status == "success")
            {
                OnDepositDone?.Invoke(true, result);
                #if UNITY_WEBGL
                ShowNoti("Buy success!!");
                #endif
            }
            else
            {
                OnDepositDone?.Invoke(false, result);
                string txt = result.message.Contains("reject") ? "User reject!!" : "Deposit fail!!";
                #if UNITY_WEBGL
                ShowNoti(txt);
                #endif
            }
        } catch (Exception e) {
            Debug.LogError($"[Bridge] OnDepositResult Crash: {e.Message}");
            OnDepositDone?.Invoke(false, null);
        } finally {
            OnDepositDone = null;
        }
    }

    public void OnGetTokenBalanceResult(string json)
    {
        try {
            var result = JsonUtility.FromJson<TokenBalanceResult>(json);
            if (result.status == "success")
            {
                double amount = 0;
                if (double.TryParse(result.balance, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out amount))
                {
                    CurrencyController.Set((CurrencyType)Enum.Parse(typeof(CurrencyType), result.tokenCode), (float)amount);
                }
            }
        } catch (Exception e) {
            Debug.LogError($"[Bridge] OnGetTokenBalanceResult Crash: {e.Message}");
        }
    }

    public void OnUsernameReceived(string jsonPayload) {
        try {
            MiniKitUserResponse response = JsonUtility.FromJson<MiniKitUserResponse>(jsonPayload);
            OnUsernameResolved?.Invoke(response.walletId, response.username);
        }
        catch (Exception e) {
            Debug.LogError($"[Bridge] Error parsing MiniKit response: {e.Message}");
        }
    }

    #endregion


    #region Claim
    [Serializable]
    public class ClaimResult
    {
        public string status;
        public string hash;
        public string message;
    }

    public void ClaimTokenWLD(int _amount, string payload = "802")
    {
        //int decimals = 18;
        //BigInteger amount = new BigInteger(_amount) * BigInteger.Pow(10, decimals);
        string amountStr = _amount.ToString();
        this.ClaimTokenWLD(amountStr);
    }

    public void ClaimTokenWLD(string _amount, string payload = "802")
    {
        Debug.Log("ClaimTokenWLD: " + _amount);
        StartClaimRequestSafe(
        EnvLoader.Current.CONTRACT_ADDR,
        EnvLoader.Current.TOKEN_WLD,
        _amount,
        payload,
        Module.walletID);

        float _claim = float.Parse(_amount);
    }

    public void ClaimTokenDAL(int _amount)
    {
        //int decimals = 18;
        //BigInteger amount = new BigInteger(_amount) * BigInteger.Pow(10, decimals);
        string amountStr = _amount.ToString();
        Debug.Log("Claim DAL: " + amountStr);
        StartClaimRequestSafe(
        EnvLoader.Current.CONTRACT_ADDR,
        EnvLoader.Current.TOKEN_BAA,
        amountStr,
        "802",
        Module.walletID);
        // UserModel.Instance.claimDAL += _amount;
        //PlayFabLogin.Instance.LogHubEvent("claim", _amount, "DA");
    }

    #region Claim

    /*
    /// <summary>
    /// Gọi API claim rút token
    /// </summary>
    /// <param name="hubAddress">Địa chỉ hub (thường là addContract)</param>
    /// <param name="tokenAddress">Địa chỉ token đã deposit</param>
    /// <param name="amount">Số token (dạng string, thường là Wei)</param>
    /// <param name="payload">Dữ liệu payload tuỳ game (string/number)</param>
    /// <param name="recipient">Ví nhận</param>
    public void CallClaim(string hubAddress, string tokenAddress, string amount, string payload, string recipient)
    {
        StartCoroutine(ClaimCoroutine(hubAddress, tokenAddress, amount, payload, recipient));
    }

    IEnumerator ClaimCoroutine(string hubAddress, string tokenAddress, string amount, string payload, string recipient)
    {
        string url = "https://api-world-event-listener-dev.nysm.work/api/transaction-request/claim";

        // Tạo payload dạng anonymous type để chuyển thành JSON
        ClaimRequestData postData = new ClaimRequestData()
        {
            hubAddress = hubAddress,
            tokenAddress = tokenAddress,
            amount = amount,
            payload = payload,
            recipient = recipient
        };

        string jsonBody = JsonUtility.ToJson(postData);

        UnityWebRequest req = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();

        req.SetRequestHeader("accept", "application/json");
        req.SetRequestHeader("x-secret", "123");
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
        if (req.result != UnityWebRequest.Result.Success)
#else
    if (req.isNetworkError || req.isHttpError)
#endif
        {
            Debug.LogError("Claim API lỗi: " + req.error + "\nResponse: " + req.downloadHandler.text);
            if (OnClaimFail != null)
            {
                var errResult = JsonUtility.FromJson<ClaimResult>(req.downloadHandler.text);
                OnClaimFail.Invoke(errResult);
            }
        }
        else
        {
            Debug.Log("Claim API thành công! Response: " + req.downloadHandler.text);
            if (OnClaimSuccess != null)
            {
                var result = JsonUtility.FromJson<ClaimResult>(req.downloadHandler.text);
                OnClaimSuccess.Invoke(result);

                CallGetToken();
            }
        }
    }
     */


    #endregion

    #region Claim Request 2
    public event Action<ClaimResult> OnClaimSuccess;
    public event Action<ClaimResult> OnClaimFail;
    [Serializable]
    public class ClaimRequestData
    {
        public string hubAddress;
        public string tokenAddress;
        public string amount;
        public string payload;
        public string recipient;
    }

    private Coroutine currentClaimRequestCoroutine;
    private void StartClaimRequestSafe(string hubAddress, string tokenAddress, string amount, string payload, string recipient)
    {
        if (currentClaimRequestCoroutine != null)
        {
            StopCoroutine(currentClaimRequestCoroutine);
            //Debug.Log("Đã dừng ClaimRequestCoroutine cũ để chạy mới.");
        }

        currentClaimRequestCoroutine = StartCoroutine(ClaimRequestCoroutine(hubAddress, tokenAddress, amount, payload, recipient));
    }

    IEnumerator ClaimRequestCoroutine(string hubAddress, string tokenAddress, string amount, string payload, string recipient)
    {

        // Tạo payload dạng anonymous type để chuyển thành JSON
        ClaimRequestData postData = new ClaimRequestData()
        {
            hubAddress = hubAddress,
            tokenAddress = tokenAddress,
            amount = amount,
            payload = payload,
            recipient = recipient
        };

        string jsonBody = JsonUtility.ToJson(postData);
        var req = new RequestBase("api/user/get-claim-payload", jsonBody);
        _ = req.Send();

        yield return new WaitUntil(() => req.isDone);
        var dataParse = JSON.Parse(req.response);
        Debug.Log(dataParse["data"].ToString());

        ClaimPayload result = JsonUtility.FromJson<ClaimPayload>(dataParse["data"].ToString());
        CallClaim(EnvLoader.Current.CONTRACT_ADDR, result);
    }



    [DllImport("__Internal")]
    private static extern void ClaimFromUnity(string contract, string payloadJson);

    public void CallClaim(string contract, ClaimPayload payload)
    {
        try {
            string payloadJson = JsonUtility.ToJson(payload);
            #if UNITY_WEBGL && !UNITY_EDITOR
            ClaimFromUnity(contract, payloadJson);
            #endif
        } catch (Exception e) {
            Debug.LogError($"[Bridge] CallClaim Failed: {e.Message}");
        }
    }

    public void CallClaim(string contract, string payload)
    {
        Debug.Log("Claim payload: " + payload);
        
#if UNITY_WEBGL && !UNITY_EDITOR
        ClaimFromUnity(contract, payload);
#endif
    }

    // Callback từ JS trả về
    public void OnClaimResult(string json)
    {
        try {
            var result = JsonUtility.FromJson<ClaimResult>(json);
            if (result.status == "success")
            {
                OnClaimSuccess?.Invoke(result);
                #if UNITY_WEBGL
                ShowNoti("Claim success!!");
                #endif
            }
            else
            {
                OnClaimFail?.Invoke(result);
                #if UNITY_WEBGL
                ShowNoti("Claim fail!!!");
                #endif
            }
        } catch (Exception e) {
            Debug.LogError($"[Bridge] OnClaimResult Crash: {e.Message}");
        } finally {
            OnClaimSuccess = null;
            OnClaimFail = null;
        }
    }


    // Định nghĩa payload cho claim (phải giống với cấu trúc claim phía JS)
    [Serializable]
    public class ClaimPayload
    {
        public string id;
        public string chainId;
        public string tokenAddress;
        public string amount;
        public string payload;
        public string expiredBlockNumber;
        public string signature;
        public string adminAddress;
        public string recipient;

    }

    #endregion

    #endregion

    #region Get User Name
    [DllImport("__Internal")]
    private static extern void GetUserDataFromUnity(string userAddress, IntPtr callbackFunc);

    public delegate void UserDataCallback(string jsonResult);

    public void CallGetUserData(string userAddress, UserDataCallback callback)
    {
        // _getUserDataCallback = callback;
        // #if UNITY_WEBGL && !UNITY_EDITOR
        // // We still pass the pointer to satisfy the DllImport, 
        // // but the JS will ignore it and use SendMessage instead.
        // GetUserDataFromUnity(userAddress, IntPtr.Zero); 
        // #else
        // Debug.LogWarning("GetUserDataFromUnity skipping in Editor.");
        // #endif
    }

    private UserDataCallback _getUserDataCallback;

    // Remove the [AOT.MonoPInvokeCallback] and 'static' 
    // This allows SendMessage to find it
    public void InvokeGetUserDataCallback(string jsonResult)
    {
        Debug.Log("C# Received: " + jsonResult);
        if (_getUserDataCallback != null)
        {
            _getUserDataCallback(jsonResult);
            _getUserDataCallback = null;
        }
    }
    #endregion

    #region OpenSwap WLD
    [DllImport("__Internal")]
    private static extern void OpenSwapWldFromUnity();

    public void OpenSwapWld()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
    OpenSwapWldFromUnity();
#else
        Application.OpenURL("https://world.org/mini-app?app_id=app_0d4b759921490adc1f2bd569fda9b53a&path=%2Ftoken%2Fbuy%3Faddress%3D0x2cFc85d8E48F8EAB294be644d9E25C3030863003");
#endif
    }

    #endregion
}
