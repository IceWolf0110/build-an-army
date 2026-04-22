using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HuynnLib;
using UnityEngine.Events;
using Watermelon;
using UnityEngine.SceneManagement;
using TMPro;
using SimpleJSON;

namespace HuynnPvp
{
    public class GameManager : MonoBehaviour
    { 
        [SerializeField] private UIWaitForOpponents _waitForOpponents;

        [SerializeField] CameraController cameraController;
        [SerializeField] CameraFollow3D cameraFollow3D;

        public TMP_Text timerUIText;

        [SerializeField] MovementManager movementManager;

        [SerializeField] GameObject joystick;

        [SerializeField] Transform targetDetecter;

        public UnityEvent onFinishedLoading;

        static GameManager instant;
        public static GameManager Instant => instant;

        [SerializeField] Canvas popUpBuyWLD;

        public static float WLDBet = 1;
        public static float WLDReward => (WLDBet * 3) * 0.9f;

        public static bool setupWL = true;

        public static float MaxTime = 60;

        EnemyBehavior[] enemies;

[SerializeField]
        LineRenderer arrowLineRenderer;

        Coroutine countdownCoroutine;
        void Awake()
        {
            instant = this;
            NetworkingPeer.Instant.ListenEvent("gameResult", onEndPvp);
            NetworkingPeer.Instant.ListenEvent("gameStarted", onGameStart);
        }

        void onGameStart(string json){
            var dataParse = JSON.Parse(json);
            GameManager.MaxTime = dataParse["maxTime"].AsFloat;

            if(dataParse["isWin"] != null){
                 GameManager.setupWL = dataParse["isWin"].AsBool;
                this.enemies = FindObjectsOfType<EnemyBehavior>();
                int i = 0;
                foreach (var e in this.enemies)
                {
                    e.recalculateHealth(i++);
                }
               
                Debug.Log($"PVP Game Start - {GameManager.setupWL}!");
            }
           

            if(countdownCoroutine != null) StopCoroutine(countdownCoroutine);
            countdownCoroutine = StartCoroutine(CountdownTimer());
        }

        private IEnumerator CountdownTimer()
		{

			while (GameManager.MaxTime > 0)
			{
				// Calculate minutes and seconds
				int minutes = Mathf.FloorToInt(GameManager.MaxTime / 60);
				int seconds = Mathf.FloorToInt(GameManager.MaxTime % 60);

				// Format as "mm:ss"
				string timeText = string.Format("{0:00}:{1:00}", minutes, seconds);

                if(!GameController.IsGameplayActive){
                    yield return new WaitForEndOfFrame();
                    continue;
                }

				// Log the countdown
				Debug.Log($"Countdown: {timeText}");
				GameManager.Instant.timerUIText.text = timeText;

				// Wait for 1 second
				yield return new WaitForSeconds(1f);
				GameManager.MaxTime -= 1f;
			}
			// Log when countdown reaches 00:00
			Debug.LogError(GameManager.MaxTime);
			Debug.Log("Countdown: 00:00 - Time's up!");
			GameManager.Instant.timerUIText.text = "Time's up!";
			
			 if(countdownCoroutine != null){
				 StopCoroutine(countdownCoroutine);
				 GameManager.MaxTime = 60;
			 }
        }


        void onEndPvp(string json){
             var gameResult = JSON.Parse(json);

            if (gameResult["success"].AsBool)
            { 
                return;
            }

            GameController.OnGameFail();
        }

        void OnDestroy()
        {
            NetworkingPeer.Instant.RemoveListener("gameResult", onEndPvp);
            NetworkingPeer.Instant.RemoveListener("gameStarted", onGameStart);

            if(countdownCoroutine != null){
                StopCoroutine(countdownCoroutine);
                GameManager.MaxTime = 60;
            }
        }


        public IEnumerator WaitPlayer()
        {
            if (_waitForOpponents)
            {
                _waitForOpponents.PlayAnim();
                _waitForOpponents.onCompletelyFadeOut.AddListener(OnCompletelyFadeOut);
                _waitForOpponents.onFinished.AddListener(OnFinished);
            }

            yield return new WaitUntil(() => cameraFollow3D.Target != null);
            cameraController.enabled = false;
            movementManager.enabled = false;

            cameraFollow3D.Target.gameObject.AddComponent<PlayerController3D>();
            joystick.SetActive(true);

            targetDetecter.SetParent(cameraFollow3D.Target);
            targetDetecter.localPosition = Vector3.zero;

            

        }


        void Update()
        {
            if (this.enemies == null || this.enemies.Length == 0)
            {
                arrowLineRenderer.enabled = false;
                return;
            }

            var _enemies = Array.FindAll(this.enemies, e => e != null && !e.Health.IsDepleted);
            if (_enemies.Length > 1 || _enemies.Length == 0)
                return;
            if (this.targetDetecter == null || _enemies[0] == null)
                return;
                
            if(Vector3.Distance(this.targetDetecter.position, _enemies[0].transform.position) < 10f){
                this.arrowLineRenderer.enabled = false;
                return;
            }
            
            arrowLineRenderer.enabled = true;
            this.arrowLineRenderer.SetPosition(0,targetDetecter.position+Vector3.up);
            this.arrowLineRenderer.SetPosition(1,_enemies[0].transform.position + Vector3.up);
        }

        private void OnCompletelyFadeOut()
        {
            _waitForOpponents.onCompletelyFadeOut.RemoveListener(OnCompletelyFadeOut);

            // TODO: Do something here before finished
            _waitForOpponents.StopAnim();
        }

        private void OnFinished()
        {
            _waitForOpponents.onFinished.RemoveListener(OnFinished);

            onFinishedLoading?.Invoke();
        }

        public void Init()
        {
            StartCoroutine(WaitPlayer());
        }

        public void BackToMENU()
        {
            GameController.Unload(null);
            Tween.RemoveAll();
            SceneManager.LoadScene("Game");
        }

        public void ShowPopUpBuyWLD()
        {
            popUpBuyWLD.enabled = true;
        }

        public void BuyWLD()
        {
            MiniAppBridge.Instant.OpenSwapWld();
        }

        public void setWLDBattle(int amount)
        {
            GameManager.WLDBet = amount;
            #if UNITY_EDITOR
             WaitGameManager();
             return;
            #endif
            if (CurrencyController.GetCurrency(CurrencyType.WLD).Amount < GameManager.WLDBet)
            {
                MiniAppBridge.Instant.popUpAction("Not enough WLD!!", "Buy WLD", MiniAppBridge.Instant.OpenSwapWld);
                return;
            }
            // Only is the GameManager.Instant (in battle mode), it will play
            MiniAppBridge.Instant.CallDeposit(GameManager.WLDBet.ToString(), "800", callback: (isSuccess, result) =>
            {
                if (result.status == "success")
                   WaitGameManager();
            }, tokenCode: "WLD");
                
            void WaitGameManager() {
                Debug.Log("Waiting game Manager PVP init....");
                GameManager.Instant.onFinishedLoading.AddListener(OnFinishedLoading);
                GameManager.Instant.Init();
            }

            void OnFinishedLoading() {
                GameManager.Instant.onFinishedLoading.RemoveListener(OnFinishedLoading);
                GameController.StartLevel();
            }
        }
    }
}
