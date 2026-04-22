using System;
using System.Collections;
using System.Collections.Generic;
using DVAH;
using SimpleJSON;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Watermelon.SquadShooter
{
    [Serializable]
    public class RankingData
    {
        public string walletId;
        public int damage;
    }

    public class UIWorldBoss : UIPage
    {
        private const string DEBUG_PREFIX = "[WorldBoss][UI]";
        private const string WORLD_BOSS_JOIN_WORLD_BOSS_ERROR = "server:joinWorldBossError";
        private const string WORLD_BOSS_ENTER_BATTLE = "worldBoss:enterBattle";
        private const string WORLD_BOSS_DEFEATED_EVENT = "worldBoss:endGame";
        private const string MAIN_GAME_SCENE_NAME = "Game";
        private const string WORLD_BOSS_DATA_ENDPOINT = "api/worldBoss/getData";
        private const string WORLD_BOSS_TICKET_PRICE_ENDPOINT = "api/worldBoss/getTicketPrice";
        private const int MAX_RANKING_ENTRIES = 10;
        private const string DEFAULT_COUNTDOWN_TEXT = "--:--:--";

        private GameObject _characterModel;
        private Coroutine _loadDataCoroutine;
        private readonly List<UIRankingItem> _rankingItems = new List<UIRankingItem>();
        private readonly List<RankingData> _serverRankingData = new List<RankingData>();
        private DateTime? _bossStartTimeLocal;
        private bool _isInitialised;
        private bool _isTransitioningToGameplay;
        private bool _battleStartTriggered;

        private bool _isExtractTicketPriceSuccess;
        private double _extractedTicketPrice;

        [Header("World Boss Health Bar")]
        [SerializeField] List<UIWorldBossHpBar> bossHealthBars;
        
        [Header("World Boss WLD Text")]
        [SerializeField] TextMeshProUGUI totalWLDText;
        [SerializeField] TextMeshProUGUI payWLDText;

        [Header("World Boss Countdown Timer")]
        [SerializeField] TextMeshProUGUI countdownTimerText;
        [SerializeField] string liveCountdownPrefix = "LIVE";

        [Header("Start WorldBoss Buttons")]
        [SerializeField] Button playStartWorldBossButton;

        [Header("Local Testing")]
        [SerializeField] bool enableLocalWorldBossTest;
        [SerializeField] string localTestTransactionHashPrefix = "local-worldboss";

        [Header("Boss Defeated Popup")]
        [SerializeField] GameObject bossDefeatedPopup;
        [SerializeField] Button backToMainMenuButton;

        [Header("Ranking Panel")]
        public GameObject rankingPanel;
        public Button rankingCloseButton;
        public Button rankingOpenButton;

        public UIRankingItem rankingItemPrefab;
        public Transform rankingContent;

        public override void Init()
        {
            if (_isInitialised)
                return;

            Debug.Log("[UIWorldBoss] INITIALISING SOCKET LISTENING EVENTS");
            NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_JOIN_WORLD_BOSS_ERROR, OnJoinWorldBossError);
            NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_ENTER_BATTLE, OnWorldBossEnterBattle);
            NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_DEFEATED_EVENT, OnWorldBossDefeated);
            Debug.Log("[UIWorldBoss] FINISHED INITIALISING");
            
            _isInitialised = true;
            _characterModel = FindObjectOfType<CharacterBehavior>(true)?.gameObject;
            if (playStartWorldBossButton != null && !HasPersistentOnClick(playStartWorldBossButton, nameof(OnPlayAgainButtonClicked)))
            {
                playStartWorldBossButton.onClick.AddListener(OnPlayAgainButtonClicked);
            }

            if (rankingOpenButton != null)
            {
                rankingOpenButton.onClick.AddListener(OpenRankingPanel);
            }

            if (rankingCloseButton != null)
            {
                rankingCloseButton.onClick.AddListener(CloseRankingPanel);
            }

            if (backToMainMenuButton != null)
            {
                backToMainMenuButton.onClick.AddListener(OnBackToMainMenuClicked);
            }

            if (rankingPanel != null)
                rankingPanel.SetActive(false);

            if (bossDefeatedPopup != null)
            {
                bossDefeatedPopup.SetActive(false);
            }

            SetTotalWld(0);
            // UpdateCountdownLabel();

            StartCoroutine(GetTicketPrice());
        }

        public void GetDataWorldBoss()
        {
            if (!IsPageDisplayed) return;
            
            if (_loadDataCoroutine != null)
                StopCoroutine(_loadDataCoroutine);

            _loadDataCoroutine = StartCoroutine(LoadWorldBossData());
        }

        private IEnumerator LoadWorldBossData()
        {
            Debug.Log($"{DEBUG_PREFIX} GetDataWorldBoss -> requesting endpoint: {WORLD_BOSS_DATA_ENDPOINT}");

            var request = new RequestBase(WORLD_BOSS_DATA_ENDPOINT);
            _ = request.Send();
            yield return new WaitUntil(() => request.isDone);

            _loadDataCoroutine = null;

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"World Boss request failed: {request.result} - {request.responseCode}");
                yield break;
            }

            Debug.Log($"{DEBUG_PREFIX} Response World Boss Data: {request.response}");

            var parsedResponse = JSON.Parse(request.response);
            if (parsedResponse == null)
            {
                Debug.LogWarning($"{DEBUG_PREFIX} Response parse failed.");
                yield break;
            }

            bool isSuccess = parsedResponse["success"].AsBool;
            Debug.Log($"{DEBUG_PREFIX} Response condition -> success={isSuccess}");
            if (!isSuccess)
                yield break;

            ApplyWorldBossData(parsedResponse["data"]);
        }

        IEnumerator GetTicketPrice() {
            Debug.Log($"{DEBUG_PREFIX} GetTicketPrice -> requesting endpoint: {WORLD_BOSS_TICKET_PRICE_ENDPOINT}");
            
            _isExtractTicketPriceSuccess = false;

            var request = new RequestBase(WORLD_BOSS_TICKET_PRICE_ENDPOINT);
            _ = request.Send();
            yield return new WaitUntil(() => request.isDone);

            if (request.result != UnityWebRequest.Result.Success) {
                Debug.LogError($"Ticket Price request failed: {request.result} - {request.responseCode}");
                yield break;
            }
            
            Debug.Log($"{DEBUG_PREFIX} Response GetTicketPrice: {request.response}");
            
            var parsedResponse = JSON.Parse(request.response);
            if (parsedResponse == null)
            {
                Debug.LogWarning($"{DEBUG_PREFIX} Response parse failed.");
                yield break;
            }
            
            _isExtractTicketPriceSuccess = parsedResponse["success"].AsBool;
            Debug.Log($"{DEBUG_PREFIX} Response condition -> success={_isExtractTicketPriceSuccess}");
            if (!_isExtractTicketPriceSuccess)
                yield break;

            _extractedTicketPrice = parsedResponse["data"]["ticketPrice"].AsDouble;

            if (payWLDText) payWLDText.text = $"{System.Math.Round(_extractedTicketPrice, 2)}";
        }

        public override void PlayShowAnimation()
        {
            UIController.OnPageOpened(this);
        }

        public override void PlayHideAnimation()
        {
            UIController.OnPageClosed(this);
        }

        public void Open()
        {
            UIController.ShowPage<UIWorldBoss>();
            IsPageDisplayed = true;
            _isTransitioningToGameplay = false;
            _battleStartTriggered = false;
            _characterModel?.SetActive(false);
            GetDataWorldBoss();
        }

        public void Close(bool returnToMainMenu = true)
        {
            if (_loadDataCoroutine != null)
            {
                StopCoroutine(_loadDataCoroutine);
                _loadDataCoroutine = null;
            }

            bool shouldReturnToMainMenu = returnToMainMenu && !_isTransitioningToGameplay;
            UIController.HidePage<UIWorldBoss>(shouldReturnToMainMenu ? GameController.ReturnToMainMenu : null);
            IsPageDisplayed = false;
            _isTransitioningToGameplay = false;

            _characterModel?.SetActive(true);
            CloseRankingPanel();
        }

        public void OnPlayAgainButtonClicked()
        {
            Debug.Log("Play World Boss Battle");
            if (playStartWorldBossButton != null)
                playStartWorldBossButton.interactable = false;

            if (enableLocalWorldBossTest)
            {
                if (playStartWorldBossButton != null)
                    playStartWorldBossButton.interactable = true;

                Debug.Log("[UIWorldBoss] Local WorldBoss test is enabled. Skipping deposit call.");
                PlayButtonSound();
                StartWorldBossBattle(CreateLocalTestTransactionHash(), _extractedTicketPrice);
                return;
            }

            StartCoroutine(DelayDeposit());

            return;
            
            IEnumerator DelayDeposit() {
                StartCoroutine(GetTicketPrice());
                
                yield return null;
                yield return null;
                
                if (!_isExtractTicketPriceSuccess) {
                    float waitTimer = 30f;

                    while (waitTimer > 0f && !_isExtractTicketPriceSuccess) {
                        yield return new WaitForSeconds(1f);
                        waitTimer -= 1f;
                    }

                    if (!_isExtractTicketPriceSuccess) {
                        string message = "Timed out while connecting to the server, please try again later!";
                        Debug.LogError(message);
                        MiniAppBridge.Instant.ShowNoti(message);
                        
                        yield break;
                    }
                }
                
                MiniAppBridge.Instant.CallDeposit($"{_extractedTicketPrice}", "501", "WLD",
                    (isSuccess, result) => // Để tạm 501
                    {
                        if (playStartWorldBossButton != null)
                            playStartWorldBossButton.interactable = true;

                        if (!isSuccess || result == null || result.status != "success") {
                            Debug.LogWarning("World Boss deposit was cancelled or failed.");
                            return;
                        }

                        PlayButtonSound();
                        double betAmount = result.amout > 0 ? result.amout : _extractedTicketPrice;
                        StartWorldBossBattle(result.hash, betAmount);
                    });
            }
        }

        public void ShowBossDefeatedPopup()
        {
            if (bossDefeatedPopup != null)
            {
                bossDefeatedPopup.SetActive(true);
            }
        }

        private void OnBackToMainMenuClicked()
        {
            PlayButtonSound();

            Close(true);
        }

        private void OpenRankingPanel()
        {
            if (rankingPanel != null)
            {
                rankingPanel.SetActive(true);
                PopulateRanking();
            }
        }

        private void PopulateRanking()
        {
            ClearRankingItems();

            if (rankingItemPrefab == null || rankingContent == null)
                return;

            _serverRankingData.Sort((left, right) => right.damage.CompareTo(left.damage));

            int playersToShow = Mathf.Min(_serverRankingData.Count, MAX_RANKING_ENTRIES);
            for (int index = 0; index < playersToShow; index++)
            {
                var rankingItem = Instantiate(rankingItemPrefab, rankingContent);
                var rankingData = _serverRankingData[index];

                // UpdateItemText(rankingItem, "TOP", (index + 1).ToString());
                // UpdateItemText(rankingItem, "USERNAME", "Unknown");
                // UpdateItemText(rankingItem, "DAMAGE", FormatNumber(rankingData.damage));
                
                rankingItem.Setup(rankingData.walletId, $"{(index + 1).ToString()}", FormatNumber(rankingData.damage));

                _rankingItems.Add(rankingItem);
                rankingItem.gameObject.SetActive(true);
            }
        }

        private void UpdateItemText(GameObject item, string childName, string text)
        {
            var target = FindChildByName(item.transform, childName);
            if (target != null && target.TryGetComponent(out TextMeshProUGUI tmp))
                tmp.text = text;
        }

        private void CloseRankingPanel()
        {
            if (rankingPanel != null)
                rankingPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            playStartWorldBossButton?.onClick.RemoveListener(OnPlayAgainButtonClicked);
            rankingOpenButton?.onClick.RemoveListener(OpenRankingPanel);
            rankingCloseButton?.onClick.RemoveListener(CloseRankingPanel);
            backToMainMenuButton?.onClick.RemoveListener(OnBackToMainMenuClicked);
            NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_JOIN_WORLD_BOSS_ERROR, OnJoinWorldBossError);
            NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_ENTER_BATTLE, OnWorldBossEnterBattle);
            NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_DEFEATED_EVENT, OnWorldBossDefeated);
            
            ClearRankingItems();
        }

        private void OnJoinWorldBossError(string json) {
            var parsed = JSON.Parse(json);
            if (parsed == null)
                return;

            var message = parsed["message"];
            
            Debug.LogError(message);
            MiniAppBridge.Instant.ShowNoti(message);
        }
        
        private void OnWorldBossEnterBattle(string json) {
            var parsed = JSON.Parse(json);
            if (parsed == null)
                return;

            TriggerBattleStart();
        }

        private void OnWorldBossDefeated(string json)
        {
            ShowBossDefeatedPopup();
        }

        private void ApplyWorldBossData(JSONNode worldBossData)
        {
            if (worldBossData == null || worldBossData.IsNull)
            {
                Debug.LogWarning($"{DEBUG_PREFIX} ApplyWorldBossData -> data is null");
                return;
            }
            
            int currentHpPascal = worldBossData["CurrentBossHP"].AsInt;
            int currentHpCamel = worldBossData["currentBossHP"].AsInt;
            int maxHpPascal = worldBossData["MaxBossHP"].AsInt;
            int maxHpCamel = worldBossData["maxBossHP"].AsInt;
            int totalWldPascal = worldBossData["TotalWLD"].AsInt;
            int totalWldCamel = worldBossData["totalRewardPool"].AsInt;
            long startTimePascal = worldBossData["StartTime"].AsLong;
            long startTimeCamel = worldBossData["startTime"].AsLong;

            int resolvedCurrentHp = Mathf.Max(currentHpPascal, currentHpCamel);
            int resolvedMaxHp = Mathf.Max(maxHpPascal, maxHpCamel);
            int resolvedTotalWld = Mathf.Max(totalWldPascal, totalWldCamel);
            long resolvedStartTime = Math.Max(startTimePascal, startTimeCamel);

            bool hasBossHealthBar = bossHealthBars is { Count: > 0 };
            bool hasActiveBoss = resolvedMaxHp > 0;
            bool bossAlive = resolvedCurrentHp > 0;
            bool hasStartTime = resolvedStartTime > 0;

            Debug.Log($"{DEBUG_PREFIX} ApplyWorldBossData conditions -> hasBossHealthBar={hasBossHealthBar}, hasActiveBoss={hasActiveBoss}, bossAlive={bossAlive}, hasStartTime={hasStartTime}, hp(Pascal/camel)={currentHpPascal}/{currentHpCamel}, max(Pascal/camel)={maxHpPascal}/{maxHpCamel}, totalWld(Pascal/camel)={totalWldPascal}/{totalWldCamel}, start(Pascal/camel)={startTimePascal}/{startTimeCamel}");

            if (!hasBossHealthBar)
                Debug.LogWarning($"{DEBUG_PREFIX} bossHealthBars reference is missing in inspector.");

            if (bossHealthBars is { Count: > 0 }) {
                foreach (var bossHealthBar in bossHealthBars) {
                    bossHealthBar.UpdateHealthBar(worldBossData["CurrentBossHP"].AsInt,
                        worldBossData["MaxBossHP"].AsInt);
                }
            }
            
            SetTotalWld(resolvedTotalWld);

            long startTimeMillis = resolvedStartTime;
            _bossStartTimeLocal = startTimeMillis > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(startTimeMillis).LocalDateTime
                : (DateTime?)null;
            UpdateCountdownLabel();
            
            _serverRankingData.Clear();
            
            var rankingNode = worldBossData["winnerList"].AsArray;
            if (rankingNode != null)
            {
                foreach (JSONNode node in rankingNode)
                {
                    _serverRankingData.Add(new RankingData
                    {
                        walletId = node["walletId"],
                        damage = node["damage"].AsInt
                    });
                }
            }
            
            if (rankingPanel != null && rankingPanel.activeSelf)
                PopulateRanking();
        }

        private void SetTotalWld(int totalWld)
        {
            if (totalWLDText != null)
                totalWLDText.text = FormatNumber(totalWld);
        }

        public void UpdateCountdownLabel()
        {
            if (!IsPageDisplayed)
                return;
            
            if (!countdownTimerText)
                return;

            if (!_bossStartTimeLocal.HasValue)
            {
                countdownTimerText.text = DEFAULT_COUNTDOWN_TEXT;
                return;
            }

            TimeSpan delta = _bossStartTimeLocal.Value - DateTime.Now;
            if (delta.TotalSeconds > 0)
            {
                countdownTimerText.text = FormatTime(delta);
                return;
            }

            countdownTimerText.text = string.IsNullOrEmpty(liveCountdownPrefix)
                ? FormatTime(DateTime.Now - _bossStartTimeLocal.Value)
                : $"{liveCountdownPrefix} {FormatTime(DateTime.Now - _bossStartTimeLocal.Value)}";
        }

        private void StartWorldBossBattle(string transactionHash, double betAmount)
        {
            // if (LevelController.Instance == null)
            // {
            //     Debug.LogError("LevelController instance is null. Cannot load WorldBoss map.");
            //     return;
            // }

            Debug.Log("Start WorldBoss with tx: " + transactionHash);

            if (!GameController.VerifyWorldBossTransactionHash(betAmount, transactionHash))
            {
                Debug.LogError("Failed to load WorldBoss level. StartLevel was cancelled on the client side.");
                return;
            }

            if (enableLocalWorldBossTest)
            {
                Debug.Log("[UIWorldBoss] Starting WorldBoss gameplay immediately for local test.");
                TriggerBattleStart();
                return;
            }

            // Don't start battle here, let the server notify to start the battle first
            // TriggerBattleStart();
        }

        private void TriggerBattleStart()
        {
            if (_battleStartTriggered)
                return;

            _battleStartTriggered = true;
            _isTransitioningToGameplay = true;

            GameController.StartWorldBossMode();
        }

        private static bool HasPersistentOnClick(Button button, string methodName)
        {
            if (button == null)
                return false;

            int callbacksCount = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < callbacksCount; i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == methodName)
                    return true;
            }

            return false;
        }

        private string CreateLocalTestTransactionHash()
        {
            string prefix = string.IsNullOrWhiteSpace(localTestTransactionHashPrefix)
                ? "local-worldboss"
                : localTestTransactionHashPrefix.Trim();

            return $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        }

        private static string FormatNumber(int value)
        {
            return value.ToString("N0");
        }

        private static string FormatTime(TimeSpan time)
        {
            int totalHours = Mathf.Max(0, (int)time.TotalHours);
            int minutes = Mathf.Max(0, time.Minutes);
            int seconds = Mathf.Max(0, time.Seconds);

            return $"{totalHours:00}:{minutes:00}:{seconds:00}";
        }

        private static void PlayButtonSound()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }

        private void ClearRankingItems()
        {
            for (int index = 0; index < _rankingItems.Count; index++)
            {
                if (_rankingItems[index])
                    Destroy(_rankingItems[index].gameObject);
            }

            _rankingItems.Clear();
        }

        private static Transform FindChildByName(Transform parent, string childName)
        {
            if (parent == null)
                return null;

            Transform exactMatch = parent.Find(childName);
            if (exactMatch != null)
                return exactMatch;

            for (int index = 0; index < parent.childCount; index++)
            {
                Transform child = parent.GetChild(index);
                if (string.Equals(child.name, childName, StringComparison.OrdinalIgnoreCase))
                    return child;
            }

            return null;
        }
    }
}