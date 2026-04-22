
using System.Collections;
using HuynnPvp;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Watermelon.IAPStore;
using Watermelon.SquadShooter;
using TMPro;
using System;
using System.Collections.Generic;
using DVAH;
using I2.Loc.SimpleJSON;
using K2V.Scripts.UI;

namespace Watermelon
{
    public class UIMainMenu : UIPage
    {
        private static readonly DateTime CampaignEndUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        private const string StreakUrl = "https://world.org/mini-app?app_id=app_0d4b759921490adc1f2bd569fda9b53a";
        private const string ClaimWldUsdcUrl = "http://worldcoin.org/mini-app?app_id=app_3bad693dfd325f182719939bd9ab0aa8";
        private const string PredictGoldUrl = "https://world.org/mini-app?app_id=app_e9baf6f3e3b178311f9147adbe3f1ffd";

        public readonly float STORE_AD_RIGHT_OFFSET_X = 300F;

        [SerializeField] RectTransform safeAreaRectTransform;

        [Space]
        [SerializeField] Button playButton, pvpBtn, WorldBossBtn;
        [SerializeField] RectTransform tapToPlayRect;

        [Space]
        [SerializeField] UIScaleAnimation coinsLabelScalable;
        [SerializeField] CurrencyUIPanelSimple coinsPanel;

        [Space]
        [SerializeField] UIMainMenuButton iapStoreButton;
        [SerializeField] UIMainMenuButton noAdsButton;
        [SerializeField] Button streakButton;
        [SerializeField] TextMeshProUGUI streakCountdownText;
        [SerializeField] Button directButton;
        [SerializeField] TextMeshProUGUI claimWldCountdownText;
        [SerializeField] Button directButton1;
        [SerializeField] TextMeshProUGUI bonusCountdownText;


        [Space]
        [SerializeField] UINoAdsPopUp noAdsPopUp;

        [Space]
        [SerializeField] UIUpgradesPanel upgradesPanel;
        
        [Header("Mail Panel")]
        [SerializeField] GameObject mailPanel;
        [SerializeField] Button mailOpenButton;
        [SerializeField] GameObject mailCount;
        [SerializeField] TextMeshProUGUI mailCountText;
        [SerializeField] Button mailCloseButton;
        [SerializeField] Transform mailContent;
        [SerializeField] GameObject mailItemPrefab;
        [SerializeField] UIMailDetailPanel mailDetailPanel;
        private List<GameObject> _mailItems = new List<GameObject>();
        private HashSet<string> _readMailIds = new HashSet<string>();
        private const string READ_MAILS_PREFS_KEY = "ReadMailIDs";

        private TweenCase tapToPlayPingPong;
        private TweenCase showHideStoreAdButtonDelayTweenCase;

        private void OnEnable()
        {
            AdsManager.ForcedAdDisabled += ForceAdPurchased;
            MiniAppBridge.Instant.popUpBannerAction();
        }

        private void OnDisable()
        {
            AdsManager.ForcedAdDisabled -= ForceAdPurchased;
        }

        public override void Init()
        {
            coinsPanel.Init();

            iapStoreButton.Init(STORE_AD_RIGHT_OFFSET_X);
            noAdsButton.Init(STORE_AD_RIGHT_OFFSET_X);

            iapStoreButton.Button.onClick.AddListener(IAPStoreButton);
            noAdsButton.Button.onClick.AddListener(NoAdButton);
            streakButton?.onClick.AddListener(StreakButton);
            directButton?.onClick.AddListener(ClaimWldUsdcButton);
            directButton1?.onClick.AddListener(PredictGoldButton);
            coinsPanel.AddButton.onClick.AddListener(AddCoinsButton);

            playButton.onClick.AddListener(TapToPlayButton);
            pvpBtn?.onClick.AddListener(() =>
            {
                GameController.Unload(null);
                Tween.RemoveAll();
                SceneManager.LoadScene("PVP");
            });
            WorldBossBtn?.onClick.AddListener(() =>
            {
                AudioController.PlaySound(AudioController.AudioClips.buttonSound);
                var worldBossPage = UIController.GetPage<UIWorldBoss>();
                if (worldBossPage != null)
                    UIController.HidePage<UIMainMenu>(() => worldBossPage.Open());
                else
                    Debug.LogError("UIWorldBoss page not registered in UIController.");
            });

            noAdsPopUp.Initialise();

            NotchSaveArea.RegisterRectTransform(safeAreaRectTransform);
            
            if (mailOpenButton != null)
            {
                mailOpenButton.onClick.AddListener(OpenMailPanel);
            }
            
            if (mailCloseButton != null)
            {
                mailCloseButton.onClick.AddListener(CloseMailPanel);
            }
            
            if (mailCount != null)
            {
                mailCount.SetActive(false);
            }
            if (mailCountText != null)
            {
                // Giá trị của text được set, nhưng việc hiển thị sẽ do GameObject mailCount quyết định
                mailCountText.text = "0";
            }

            if (mailDetailPanel != null)
            {
                mailDetailPanel.gameObject.SetActive(false);
            }
            
            LoadReadMailIds();

        }

        // Letting UpgradesController get initialised
        private void Start()
        {
            MiniAppBridge.Instant.popUpBannerAction();
            upgradesPanel.Init();

        }

        private void Update() {
            UpdateStreaksCountdown();
            UpdateClaimWldCountdown();
            UpdateBonusCountdown();
            RefreshCampaignButtonsVisibility();
        }

        private void UpdateStreaksCountdown()
        {
            if (streakCountdownText != null)
            {
                TimeSpan remainingTime = GetStreaksRemainingTime();
                streakCountdownText.text = remainingTime.TotalSeconds <= 0
                    ? "00:00:00"
                    : FormatCountdown(remainingTime);
            }
        }
        
        private void UpdateClaimWldCountdown()
        {
            if (claimWldCountdownText != null)
            {
                TimeSpan remainingTime = GetCampaignRemainingTime();
                claimWldCountdownText.text = remainingTime.TotalSeconds <= 0
                    ? "00:00:00"
                    : FormatCountdown(remainingTime);
            }
        }

        private void UpdateBonusCountdown()
        {
            if (bonusCountdownText != null)
            {
                TimeSpan remainingTime = GetCampaignRemainingTime();
                bonusCountdownText.text = remainingTime.TotalSeconds <= 0
                    ? "00:00:00"
                    : FormatCountdown(remainingTime);
            }
        }

        #region Show/Hide

        public override void PlayShowAnimation()
        {
            showHideStoreAdButtonDelayTweenCase?.Kill();

            HideAdButton(true);
            iapStoreButton.Hide(true);
            SetButtonVisible(streakButton, false);
            SetButtonVisible(directButton, false);
            SetButtonVisible(directButton1, false);
            ShowTapToPlay();
            
            LoadMails(); // Lấy số lượng mail khi menu chính hiện ra

            coinsLabelScalable.Show();

            UILevelNumberText.Show();

                ShowAdButton();
                iapStoreButton.Show();
                RefreshCampaignButtonsVisibility(true);

            UIController.OnPageOpened(this);
        }

        public override void PlayHideAnimation()
        {
            showHideStoreAdButtonDelayTweenCase?.Kill();

            HideTapToPlayText(immediately: true);

            coinsLabelScalable.Hide(immediately: true);
            iapStoreButton.Hide(immediately: true);
            SetButtonVisible(streakButton, false);
            SetButtonVisible(directButton, false);
            SetButtonVisible(directButton1, false);

            HideAdButton(immediately: true);

            UIController.OnPageClosed(this);
        }

        #endregion

        #region Tap To Play Label

        public void ShowTapToPlay(bool immediately = false)
        {
            if (tapToPlayPingPong != null && tapToPlayPingPong.IsActive)
                tapToPlayPingPong.Kill();

            if (immediately)
            {
                tapToPlayRect.localScale = Vector3.one;

                tapToPlayPingPong = tapToPlayRect.transform.DOPingPongScale(1.0f, 1.05f, 0.9f, Ease.Type.QuadIn, Ease.Type.QuadOut, unscaledTime: true);

                return;
            }

            // RESET
            tapToPlayRect.localScale = Vector3.zero;

            tapToPlayRect.DOPushScale(Vector3.one * 1.2f, Vector3.one, 0.35f, 0.2f, Ease.Type.CubicOut, Ease.Type.CubicIn).OnComplete(delegate
            {

                tapToPlayPingPong = tapToPlayRect.transform.DOPingPongScale(1.0f, 1.05f, 0.9f, Ease.Type.QuadIn, Ease.Type.QuadOut, unscaledTime: true);

            });

        }

        public void HideTapToPlayText(bool immediately = false)
        {
            if (tapToPlayPingPong != null && tapToPlayPingPong.IsActive)
                tapToPlayPingPong.Kill();

            if (immediately)
            {
                tapToPlayRect.localScale = Vector3.zero;

                return;
            }

            tapToPlayRect.DOPushScale(Vector3.one * 1.2f, Vector3.zero, 0.2f, 0.35f, Ease.Type.CubicOut, Ease.Type.CubicIn);
        }

        #endregion

        #region Ad Button Label

        private void ShowAdButton(bool immediately = false)
        {
            if (AdsManager.IsForcedAdEnabled())
            {
                noAdsButton.Show(immediately);
            }
            else
            {
                noAdsButton.Hide(immediately: true);
            }
        }

        private void HideAdButton(bool immediately = false)
        {
            if (AdsManager.IsForcedAdEnabled())
            {
                noAdsButton.Hide(immediately);
            }
        }

        private void ForceAdPurchased()
        {
            noAdsButton.Hide(true);
        }

        #endregion

        #region Buttons

        public void TapToPlayButton()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
            UILevelNumberText.UpdateLevelNumber();
            if (GameManager.Instant)
            {



            }
            else
            {
                StartGenerating();
            }

            return;



            void StartGenerating()
            {
                GameController.StartLevel();
            }
        }

        public void IAPStoreButton()
        {
            UIController.ShowPage<UIStore>();

            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }
        
        public void StreakButton()
        {
            Application.OpenURL(StreakUrl);
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }

        public void ClaimWldUsdcButton()
        {
            Application.OpenURL(ClaimWldUsdcUrl);
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }

        public void PredictGoldButton()
        {
            Application.OpenURL(PredictGoldUrl);
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }

        public void NoAdButton()
        {
            noAdsPopUp.Show();
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }

        public void AddCoinsButton()
        {
            UIController.ShowPage<UIStore>();
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }
        
        private static TimeSpan GetStreaksRemainingTime()
        {
            DateTime nowUtc = DateTime.UtcNow;
            
            DateTime endOfDayUtc = nowUtc.Date.AddDays(1);

            return endOfDayUtc - nowUtc;
        }

        private static TimeSpan GetCampaignRemainingTime()
        {
            return CampaignEndUtc - DateTime.UtcNow;
        }

        private static string FormatCountdown(TimeSpan remainingTime)
        {
            int totalHours = Mathf.Max(0, (int)remainingTime.TotalHours);
            int minutes = Mathf.Max(0, remainingTime.Minutes);
            int seconds = Mathf.Max(0, remainingTime.Seconds);
            return string.Format("{0:D2}:{1:D2}:{2:D2}", totalHours, minutes, seconds);
        }

        private void RefreshCampaignButtonsVisibility(bool immediately = false)
        {
            bool isExpired = GetCampaignRemainingTime().TotalSeconds <= 0;
            SetButtonVisible(streakButton, true);

            if (isExpired)
            {
                SetButtonVisible(directButton, false);
                SetButtonVisible(directButton1, false);
                return;
            }

            SetButtonVisible(directButton, true);
            SetButtonVisible(directButton1, true);
        }

        private static void SetButtonVisible(Button button, bool isVisible)
        {
            if (button != null)
            {
                button.gameObject.SetActive(isVisible);
            }
        }

        #endregion
        
        #region Mail Detail
        public void ShowMailDetail(string mailId, string content)
        {
            if (mailDetailPanel != null)
            {
                mailDetailPanel.Show(content, mailId);
            }

            // Nếu mailId hợp lệ và chưa được đọc, hãy đánh dấu là đã đọc và lưu lại
            if (!string.IsNullOrEmpty(mailId) && !_readMailIds.Contains(mailId))
            {
                _readMailIds.Add(mailId);
                SaveReadMailIds();
            }
        }
        #endregion

        #region Mail
        private void OpenMailPanel()
        {
            if (mailPanel != null)
            {
                mailPanel.SetActive(true);
            }
        }

        private void CloseMailPanel()
        {
            if (mailPanel != null)
            {
                mailPanel.SetActive(false);

                if (mailCount != null)
                {
                    mailCount.SetActive(false);
                }
            }
        }

        public void LoadMails()
        {
            StartCoroutine(LoadMailsCoroutine());
        }

        private IEnumerator LoadMailsCoroutine()
        {
            // Clear existing UI elements first
            foreach (var item in _mailItems)
            {
                if (item != null) Destroy(item);
            }
            _mailItems.Clear();

            var request = new RequestBase("api/mail/getMails");
            _ = request.Send();
            
            // Wait for the network call to finish
            yield return new WaitUntil(() => request.isDone);

            // Store the raw string response so we can break out of the coroutine flow
            string rawResponse = request.response;
            
            // Call a standard class method to handle the parsing and UI building.
            // This prevents the dynCall_iiii mismatch in WebAssembly.
            ProcessMailResponse(rawResponse);
        }

        // Processing moved outside of the Coroutine
        private void ProcessMailResponse(string rawResponse)
        {
            try
            {
                if (string.IsNullOrEmpty(rawResponse))
                {
                    Debug.LogError("Get Mails Failed: No response");
                    UpdateMailBadge(0);
                    return;
                }

                var data = JSON.Parse(rawResponse);
                
                if (data != null && data["success"] != null && data["success"].AsBool)
                {
                    var mailArray = data["data"].AsArray;

                    // Update UI badge
                    UpdateMailBadge(mailArray.Count);

                    // Create UI Items
                    foreach (JSONNode node in mailArray)
                    {
                        GameObject itemGO = Instantiate(mailItemPrefab, mailContent);

                        string mailId = node["id"];
                        string content = node["content"] != null ? node["content"].Value : node.Value;

                        var mailItem = itemGO.GetComponent<UIMailItem>();
                        if (mailItem != null)
                        {
                            bool isNew = !string.IsNullOrEmpty(mailId) && !_readMailIds.Contains(mailId);
                            mailItem.Initialise(mailId, content, this, isNew);
                        }

                        itemGO.SetActive(true);
                        _mailItems.Add(itemGO);
                    }
                }
                else
                {
                    UpdateMailBadge(0);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[UIMainMenu] Error processing mails: {e.Message}");
                UpdateMailBadge(0);
            }
        }

        private void LoadReadMailIds()
        {
            string savedIds = PlayerPrefs.GetString(READ_MAILS_PREFS_KEY, "");
            if (!string.IsNullOrEmpty(savedIds))
            {
                _readMailIds = new HashSet<string>(savedIds.Split(','));
            }
        }

        private void SaveReadMailIds()
        {
            string idsToSave = string.Join(",", _readMailIds);
            PlayerPrefs.SetString(READ_MAILS_PREFS_KEY, idsToSave);
            PlayerPrefs.Save();
        }

        private void UpdateMailBadge(int count)
        {
            if (mailCount != null)
            {
                mailCount.SetActive(count > 0);
            }

            if (mailCountText != null)
            {
                mailCountText.text = count.ToString();
            }
        }
        #endregion
    }


}
