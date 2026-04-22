using System;
using System.Globalization;
using HuynnPvp;
using K2V.Scripts.SquadShooterExclusives;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class UIGameOver : UIPage
    {
        [Header("Settings")]
        [SerializeField] float noThanksDelay;

        [SerializeField] UIScaleAnimation levelFailed;

        [SerializeField] UIFadeAnimation backgroundFade;

        [SerializeField] UIScaleAnimation continueButtonScalable;
        [SerializeField] Button continueButton;
        [SerializeField] TextMeshProUGUI ctnBtnText;

        [Header("No Thanks Label")]
        [SerializeField] Button noThanksButton;
        [SerializeField] TextMeshProUGUI noThanksText;
        [Header("Text Total Dmg")]
        [SerializeField] TextMeshProUGUI totalDmgText;

        private TweenCase continuePingPongCase;

        // BARE METAL TIMERS
        private float fadeTimer = -1f;
        private float hideTimer = -1f;
        private float noThanksTimer = -1f;

        public override void Init()
        {
            continueButton.onClick.AddListener(ContinueButton);
            noThanksButton.onClick.AddListener(NoThanksButton);
        }

        private void Update()
        {
            // Direct timer checks. No Reflection. No Coroutines.
            if (fadeTimer > 0)
            {
                fadeTimer -= Time.unscaledDeltaTime;
                if (fadeTimer <= 0)
                {
                    fadeTimer = -1f;
                    OnFadeDelayComplete(); // Direct compile-safe call
                }
            }

            if (noThanksTimer > 0)
            {
                noThanksTimer -= Time.unscaledDeltaTime;
                if (noThanksTimer <= 0)
                {
                    noThanksTimer = -1f;
                    EnableNoThanksUI(); // Direct compile-safe call
                }
            }

            if (hideTimer > 0)
            {
                hideTimer -= Time.unscaledDeltaTime;
                if (hideTimer <= 0)
                {
                    hideTimer = -1f;
                    OnHideDelayComplete(); // Direct compile-safe call
                }
            }
        }

        #region Show/Hide

        public override void PlayShowAnimation()
        {
            int level = SaveController.GetSaveObject<LevelNumberSave>("Level Number Save").levelNumber;
            float revivePrice = 0.2f;
            if (level > 2 && level <= 6) revivePrice = 0.6f;
            if (level > 6) revivePrice = 1f;

            if (ctnBtnText)
                ctnBtnText.text = $"Spend {revivePrice.ToString(CultureInfo.InvariantCulture)} WLD to revive!";

            levelFailed.Hide(immediately: true);
            continueButtonScalable.Hide(immediately: true);
            HideNoThanksButton();

            float fadeDuration = 0.3f;
            backgroundFade.Show(fadeDuration);

            // START TIMER
            fadeTimer = fadeDuration * 0.8f;
        }

        private void OnFadeDelayComplete()
        {
            Debug.Log("--- ENTERED FADE COMPLETE ---");

            // 1. Turn on Level Failed text
            if (levelFailed != null && levelFailed.Transform != null)
            {
                levelFailed.Transform.gameObject.SetActive(true);
                levelFailed.Transform.localScale = Vector3.one;
            }

            // 2. Turn on Continue Button
            if (continueButtonScalable != null && continueButtonScalable.Transform != null)
            {
                continueButtonScalable.Transform.gameObject.SetActive(true);
                continueButtonScalable.Transform.localScale = new Vector3(1.05f, 1.05f, 1.05f);
            }

            // 3. Start No Thanks timer
            noThanksTimer = noThanksDelay;

            // ==========================================
            // THE QUARANTINE ZONE - DO NOT RUN THESE
            // ==========================================
            // UIController.OnPageOpened(this);
            
            if (GameController.IsWorldBossGame) {
                totalDmgText.text = $"Total Damage: {WorldBossEnemyBehaviour.TotalDamageDealt}";
            }
            
            Debug.Log("--- SURVIVED FADE COMPLETE ---");
        }

        public override void PlayHideAnimation()
        {
            backgroundFade.Hide(0.3f);
            
            // START HIDE TIMER
            hideTimer = 0.3f;
        }

        private void OnHideDelayComplete()
        {
            // Since we aren't using the PingPong tween, we don't need to kill it.
            // if (continuePingPongCase != null && continuePingPongCase.IsActive) continuePingPongCase.Kill();

            UIController.OnPageClosed(this);
        }

        #endregion

        #region NoThanks Block

        public void ShowNoThanksButton(float delayToShow = 0.3f, bool immediately = false)
        {
            if (immediately)
            {
                EnableNoThanksUI();
                return;
            }

            // START NO THANKS TIMER
            noThanksTimer = delayToShow;
        }

        private void EnableNoThanksUI()
        {
            noThanksButton.gameObject.SetActive(true);
            noThanksText.gameObject.SetActive(true);
        }

        public void HideNoThanksButton()
        {
            noThanksButton.gameObject.SetActive(false);
            noThanksText.gameObject.SetActive(false);
        }

        #endregion

        #region Buttons 

        public void ContinueButton()
        {
            if (GameManager.Instant)
            {
                GameManager.Instant.BackToMENU();
                return;
            }
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            int level = SaveController.GetSaveObject<LevelNumberSave>("Level Number Save").levelNumber;
            float revivePrice = 0.2f;
            if (level > 2 && level <= 6) revivePrice = 0.6f;
            if (level > 6) revivePrice = 1f;

            if (CurrencyController.Get(CurrencyType.WLD) < revivePrice)
            {
                MiniAppBridge.Instant.popUpAction("Not enough WLD!!", "Buy WLD", MiniAppBridge.Instant.OpenSwapWld);
                return;
            }

            MiniAppBridge.Instant.CallDeposit(revivePrice.ToString(CultureInfo.InvariantCulture), "500", callback: (isSuccess, result) =>
            {
                if (isSuccess)
                {
                    GameController.OnRevive();
                    NetworkingPeer.Instant.EmmitEvent("startMove", "{}");
                }
                else
                    Debug.LogError(result.message);
            });
        }

        public void NoThanksButton()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            if (!GameController.IsWorldBossGame) {
                NetworkingPeer.Instant.EmmitEvent("endGame", "{\"isWin\":false}");
            }

            if (GameManager.Instant)
            {
                GameManager.Instant.BackToMENU();
                return;
            }
            UIController.HidePage<UIGameOver>(GameController.ReturnToMainMenu);
        }

        #endregion
    }
}