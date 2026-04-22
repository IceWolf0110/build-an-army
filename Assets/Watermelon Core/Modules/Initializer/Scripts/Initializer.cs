#pragma warning disable 0649

using System;
using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DVAH;
using HuynnLib;
using HuynnPvp;
using SimpleJSON;
using UnityEngine;
using UnityEngine.EventSystems;
using Watermelon.Upgrades;
using static MiniAppBridge;

namespace Watermelon
{
    [DefaultExecutionOrder(-999)]
    public class Initializer : MonoBehaviour
    {
        private static Initializer initializer;

        [SerializeField] ProjectInitSettings initSettings;
        [SerializeField] EventSystem eventSystem;

        public static GameObject GameObject { get; private set; }
        public static Transform Transform { get; private set; }

        public static ProjectInitSettings InitSettings { get; private set; }
        
        [DllImport("__Internal")] private static extern void HideLoading();

  

        private bool manualActivation;

        public void Awake()
        {
            if (initializer != null) return;

            initializer = this;

            manualActivation = true;

            InitSettings = initSettings;

            GameObject = gameObject;
            Transform = transform;

#if MODULE_INPUT_SYSTEM
            eventSystem.gameObject.GetOrSetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.gameObject.GetOrSetComponent<StandaloneInputModule>();
#endif

            DontDestroyOnLoad(gameObject);

            initSettings.Init(this);

            
        }

        public void Start()
        {
          
#if UNITY_WEBGL && !UNITY_EDITOR
          

                StartCoroutine(waitLoginDone());
#else
            var fakeData = "{\"walletAddress\" : \"0xcd91cbe5620549b53307679a21e9b7727d9753e2\"}";
            var req = new RequestBase("api/auth",fakeData);
            _= req.Send(( res, isDone) =>{
                if (isDone)
                {

                    var data = JSON.Parse(res.response);
                    var fakeMiniAppBridge = "{\"status\":\"success\",\"jwt\":\"" + data["data"]["jwt"].Value + "\",\"wallet\":\"0xcd91cbe5620549b53307679a21e9b7727d9753e2\", \"userData\":\"" + data["data"]["userData"].Value + "\"}";

                    StartCoroutine(waitLoginDone());
                    MiniAppBridge.Instant.OnLoginResult(fakeMiniAppBridge);
                }
                else
                {
                    Debug.LogError("Login failed: " + res.responseCode);
                }
            });
            
#endif

            IEnumerator waitLoginDone()
            {
                yield return new WaitUntil(() => EnvLoader.Current.BASE_URL != null);
                    
                #if UNITY_WEBGL && !UNITY_EDITOR
                MiniAppBridge.Instant.CallLogin();
                #endif
                
                yield return new WaitUntil(() => Module.jwt != "");
                var req = new RequestBase("api/user/userData");
                _ = req.Send();
                Debug.Log("Waiting for login to be done...");
                yield return new WaitUntil(() => req.isDone);

                var dataParse = JSON.Parse(req.response);
                Debug.Log(req.response);
                if (!dataParse["success"].AsBool)
                {
                    Debug.LogError(dataParse["message"].Value);
                    yield break;
                }
                
                updateDataToGlobalSave(dataParse["data"].ToString());

                yield return new WaitUntil(() => Module.jwt != "");

                NetworkingPeer.Instant.ConnectToServer();
                NetworkingPeer.Instant.ListenEvent("gameResult",OnGameResult);
              //  NetworkingPeer.Instant.ListenEvent("playerStatUpdate",OnPlayerPositionUpdate);
            }

              if (!manualActivation)
                    LoadGame(true);
        }

        void OnPlayerPositionUpdate(string json)
        {
            Debug.Log(json);
        }

        void OnGameResult(string json)
        {

            var gameResult = JSON.Parse(json);

            if (!gameResult["success"].AsBool)
            {
                Debug.LogError(gameResult["message"].ToString());
                return;
            }

            UIController.GetPage<UIComplete>().InitClaimBtn(() =>
            {
                MiniAppBridge.Instant.OnClaimSuccess += (result) =>
                {
                    var json = JsonUtility.ToJson(result);
                    var req = new RequestBase("api/user/confirm-claim-payload", json);
                    _ = req.Send();
                };
                MiniAppBridge.Instant.CallClaim(EnvLoader.Current.CONTRACT_ADDR, gameResult["ClaimRequestData"].ToString());
            });

          
            //CurrencyController.Set(CurrencyType.Money, gameResult["userData"]["DAA"].AsInt);
            SaveController.GetSaveObject<LevelNumberSave>("Level Number Save").SetLevelNumber(gameResult["userData"]["level"].AsInt);
            //GameController.OnLevelChangedEvent?.Invoke();
            GameController.bonusCoin = gameResult["BAAearned"].AsInt;
            GameController.OnLevelComplete();

        }

        void updateDataToGlobalSave(string json)
        {
            var dataParse = JSON.Parse(json);

            CurrencyController.Set(CurrencyType.BAA, dataParse["DAA"].AsInt);
            SaveController.GetSaveObject<LevelNumberSave>("Level Number Save").SetLevelNumber(dataParse["level"].AsInt);

            foreach (JSONNode item in dataParse["skins"].AsArray)
            {
                SaveController.GetSaveObject<SkinSave>(item.Value).IsUnlocked = true;
            }

            int currentSkin = dataParse["currentSkin"].Value.GetHashCode();
            SaveController.GetSaveObject<SkinControllerSave>("Skin Controller Save").Update(currentSkin);

            foreach (JSONNode item in dataParse["upgrade"].AsArray)
            {

                var hash = item["id"].Value.GetHashCode();
                SaveController.GetSaveObject<UpgradeSavableObject>(hash).UpgradeLevel = item["level"].AsInt;
            }

            SaveController.Save();
            GameLoading.OnLoadingFinished += () =>
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                HideLoading();
#endif
            };
            LoadGame(true);

            if (dataParse["ClaimRequest"].Count <= 0)
                return;

            IEnumerator reClaim()
            {
                foreach (var item in dataParse["ClaimRequest"].AsArray)
                {
                    Debug.Log("reclaim: " + item.Value);
                    bool wait = true;
                    MiniAppBridge.Instant.OnClaimSuccess += (result) =>
                    {
                        var json = JsonUtility.ToJson(result);
                        var req = new RequestBase("api/user/confirm-claim-payload", json);
                        _ = req.Send();

                        wait = false;
                    };
                    MiniAppBridge.Instant.OnClaimFail += (result) =>
                    {
                        var json = JsonUtility.ToJson(result);
                        var req = new RequestBase("api/user/confirm-claim-payload", json);
                        _ = req.Send();

                        wait = false;
                    };
                    MiniAppBridge.Instant.CallClaim(EnvLoader.Current.CONTRACT_ADDR, item.Value.ToString());

                    while (wait)
                        yield return new WaitForEndOfFrame();
                }
            }

           // StartCoroutine(reClaim());
        }

        public void LoadGame(bool loadingScene)
        {
            if (loadingScene)
            {
                GameLoading.LoadGameScene();
            }
            else
            {
                GameLoading.SimpleLoad();
            }
        }

        public void EnableManualActivation()
        {
            manualActivation = true;
        }
    }
}
