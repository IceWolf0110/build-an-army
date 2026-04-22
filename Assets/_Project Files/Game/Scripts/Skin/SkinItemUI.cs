using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DVAH;

namespace Watermelon
{
    public class SkinItemUI : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private Image skinIconImage;
        [SerializeField] private TextMeshProUGUI skinNameText;
        [SerializeField] private Button itemButton;
        
        [Header("Buying")]
        [SerializeField] private Transform buyGroup;
        [SerializeField] private TextMeshProUGUI priceText;
        
        [Header("Buying")]
        [SerializeField] private Transform selectGroup;
        [SerializeField] private TextMeshProUGUI selectTmp;
        [SerializeField] private string selectText = "Select";
        [SerializeField] private string selectedText = "Selected";

        [Header("Skin Data")]
        public SkinData currentSkinData;

        private void Start()
        {
            
            if (currentSkinData != null)
            {
                UpdateUI();
            }

            itemButton.onClick.AddListener(OnItemClicked);
        }

        private void OnEnable() {
            SkinController.SkinUnlocked += SkinDataUpdated;
            SkinController.SkinSelected += SkinDataUpdated;

            UpdateBuyButton();
        }

        private void OnDisable() {
            SkinController.SkinUnlocked -= SkinDataUpdated;
            SkinController.SkinSelected -= SkinDataUpdated;
        }

        private void SkinDataUpdated(ISkinData skinData) {
            UpdateBuyButton();
        }

        public void Setup(SkinData skinDataToShow)
        {
            currentSkinData = skinDataToShow;
            UpdateUI();
        }

        private void UpdateUI()
        {
            if (currentSkinData == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            skinIconImage.sprite = currentSkinData.skinIcon;
            skinNameText.text = currentSkinData.skinName;
            UpdateBuyButton();
        }

        private void UpdateBuyButton() {
            if (SkinController.Instance.IsSkinUnlocked(currentSkinData.ID)) {
                bool isSelected = SkinController.Instance.IsSkinSelected(currentSkinData.ID);
                selectTmp.text = isSelected ? selectedText : selectText;
                itemButton.interactable = !isSelected;
                
                selectGroup.gameObject.SetActive(true);
                buyGroup.gameObject.SetActive(false);
            }
            else {
                priceText.text = currentSkinData.price.Amount.ToString();
                
                var price = currentSkinData.price;
                itemButton.interactable = true;
                
                selectGroup.gameObject.SetActive(false);
                buyGroup.gameObject.SetActive(true);
            }
        }

        private void OnItemClicked() {
            if (currentSkinData == null) return;
            
            if (SkinController.Instance.IsSkinUnlocked(currentSkinData.ID)) {
                SkinController.Instance.SelectSkin(currentSkinData.ID);
                var data = "{\"skin\":\"" + currentSkinData.ID + "\"}";
                var req = new RequestBase("api/user/selectSkin", data);
                _= req.Send();
                return;
            }
                
            var price = currentSkinData.price;
            if (price.EnoughMoneyOnBalance())
            {

                MiniAppBridge.Instant.CallDeposit(price.Amount.ToString(), "800", "BAA", (isSuccess, result) =>
                {
                    if (!isSuccess)
                        return;
                    SkinController.Instance.UnlockSkin(currentSkinData.ID, true);
                    Debug.Log("paid");

                    var data = "{\"skin\":\"" + currentSkinData.ID + "\", \"hash\":\"" + result.hash + "\"}";
                    var req = new RequestBase("api/user/buySkin", data);
                    _ = req.Send();

                    data = "{\"skin\":\"" + currentSkinData.ID + "\"}";
                    req = new RequestBase("api/user/selectSkin", data);
                    _ = req.Send();
                });

            }
            else
            {
                Debug.Log("not enough money");
                MiniAppBridge.Instant.popUpAction("Not enough BAA");
            }
        }

        private void OnDestroy()
        {
            if (itemButton != null)
            {
                itemButton.onClick.RemoveListener(OnItemClicked);
            }
        }
    }
}