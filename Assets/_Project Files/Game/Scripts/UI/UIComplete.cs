using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;
using System.Collections.Generic;
using TMPro;
using Watermelon.IAPStore;
using HuynnPvp;

namespace Watermelon
{
    public class UIComplete : UIPage
    {
        [SerializeField] RectTransform safeAreaRectTransform;

        [Space]
        [SerializeField] UIFadeAnimation backgroundFade;
        [SerializeField] UIScaleAnimation levelCompleteLabel;

        [Space]
        [SerializeField] UIScaleAnimation rewardLabel;
        [SerializeField] Image rewardCurrencyIcon;
        [SerializeField] TextMeshProUGUI rewardAmountText;

        [Header("Coins Label")]
        [SerializeField] UIScaleAnimation coinsPanelScalable;
        [SerializeField] CurrencyUIPanelSimple coinsPanelUI;

        [Header("Buttons")]
        [SerializeField] UIFadeAnimation multiplyRewardButtonFade;
        [SerializeField] Button multiplyRewardButton;
        [SerializeField] UIFadeAnimation noThanksButtonFade;
        [SerializeField] Button noThanksButton;
        [SerializeField] TMP_Text noThanksButtonText;

        [SerializeField] Button claimBtn;

        private TweenCase noThanksAppearTween;
        private static int coinsHash = "BAA".GetHashCode();

        private readonly string NO_THANKS_TEXT = "NO, THANKS";
        private readonly string CONTINUE_TEXT = "CONTINUE";

        private float currentReward;

        public override void Init()
        {
            NotchSaveArea.RegisterRectTransform(safeAreaRectTransform);

            multiplyRewardButton?.onClick.AddListener(MultiplyRewardButton);
            noThanksButton?.onClick.AddListener(NoThanksButton);

            coinsPanelUI.Init();
        }

        public void InitClaimBtn(Action onClick)
        {
            claimBtn.onClick.RemoveAllListeners();
            claimBtn.onClick.AddListener(() => onClick?.Invoke());
            MiniAppBridge.Instant.OnClaimSuccess += (result) =>
            {
                UnityMainThread.wkr.AddJob(() =>
                {
                     claimBtn.gameObject.SetActive(false);
                });
               
            };
        }

        #region Show/Hide
        public override void PlayShowAnimation()
        {
            if (isPageDisplayed)
                return;

            isPageDisplayed = true;
            canvas.enabled = true;

            claimBtn.gameObject.SetActive(true);
            rewardLabel.Hide(immediately: true);
            multiplyRewardButtonFade.Hide(immediately: true);
            if (multiplyRewardButton != null)
                multiplyRewardButton.interactable = false;
            noThanksButtonFade.Hide(immediately: true);
            noThanksButton.interactable = false;
            coinsPanelScalable.Hide(immediately: true);

            noThanksButtonText.text = NO_THANKS_TEXT;

            backgroundFade.Show(duration: 0.3f);
            levelCompleteLabel.Show();

            coinsPanelScalable.Show();

            rewardCurrencyIcon.sprite = CurrencyController.GetCurrency(LevelController.LevelData.RewardCurrency).Icon;
            currentReward = GameManager.Instant != null ? GameManager.WLDReward : (int)GameController.bonusCoin;

            ShowRewardLabel(currentReward, false, 0.3f, delegate
            {
                if (GameManager.Instant != null)
                {
                    multiplyRewardButtonFade.Show();
                    if (multiplyRewardButton != null)
                        multiplyRewardButton.interactable = true;
                    return;
                }
                rewardLabel.Transform.DOPushScale(Vector3.one * 1.1f, Vector3.one, 0.2f, 0.2f).OnComplete(delegate
                {
                    FloatingCloud.SpawnCurrency(coinsHash, (RectTransform)rewardLabel.Transform, (RectTransform)coinsPanelScalable.Transform, 10, "", () =>
                    {
                        //CurrencyController.Add(CurrencyType.Money, currentReward);

                        multiplyRewardButtonFade.Show();
                        if (multiplyRewardButton != null)
                            multiplyRewardButton.interactable = true;

                        noThanksAppearTween = Tween.DelayedCall(1.5f, delegate
                        {
                            noThanksButtonFade.Show();
                            noThanksButton.interactable = true;
                        });
                    });
                });
            });
        }

        public override void PlayHideAnimation()
        {
            if (!isPageDisplayed)
                return;

            backgroundFade.Hide(0.25f);
            coinsPanelScalable.Hide();

            Tween.DelayedCall(0.25f, delegate
            {
                canvas.enabled = false;
                isPageDisplayed = false;

                UIController.OnPageClosed(this);
            });
        }


        #endregion

        #region RewardLabel

        public void ShowRewardLabel(float rewardAmounts, bool immediately = false, float duration = 0.3f, Action onComplted = null)
        {
            rewardLabel.Show(immediately: immediately);

            if (immediately)
            {
                rewardAmountText.text = "+" + rewardAmounts;
                onComplted?.Invoke();

                return;
            }

            rewardAmountText.text = "+" + 0;

            Tween.DoFloat(0, rewardAmounts, duration, (float value) =>
            {

                rewardAmountText.text = "+" + (int)value;
            }).OnComplete(delegate
            {

                onComplted?.Invoke();
            });
        }

        #endregion

        #region Buttons

        public void MultiplyRewardButton()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            if (noThanksAppearTween != null && noThanksAppearTween.IsActive)
            {
                noThanksAppearTween.Kill();
            }

            noThanksButton.interactable = false;

            AdsManager.ShowRewardBasedVideo((bool success) =>
            {
                if (success)
                {
                    int rewardMult = 3;

                    noThanksButtonFade.Hide(immediately: true);
                    multiplyRewardButtonFade.Hide(immediately: true);
                    if (multiplyRewardButton != null)
                        multiplyRewardButton.interactable = false;

                    ShowRewardLabel(currentReward * rewardMult, false, 0.3f, delegate
                    {
                        FloatingCloud.SpawnCurrency(coinsHash, (RectTransform)rewardLabel.Transform, (RectTransform)coinsPanelScalable.Transform, 10, "", () =>
                        {
                            //CurrencyController.Add(CurrencyType.Money, currentReward * rewardMult);

                            noThanksButtonText.text = CONTINUE_TEXT;

                            noThanksButton.interactable = true;
                            noThanksButton.gameObject.SetActive(true);
                            noThanksButtonFade.Show();
                        });
                    });
                }
                else
                {
                    NoThanksButton();
                }
            });
        }

        public void NoThanksButton()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);

            UIController.HidePage<UIComplete>(GameController.ReturnToMainMenu);
        }

        public void HomeButton()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }
        #endregion
    }
}
