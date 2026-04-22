using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Watermelon
{
    public class ChestUIController : MonoBehaviour
    {
        public Button openButton;

        public Button closeButton;
        public TextMeshProUGUI itemNameText;
        public ChestManager chestManager;
        public Button chestButton;

        void Start()
        {
            if (chestManager != null)
            {
                chestManager.Init();
            }

            if (openButton != null)
            {
                openButton.onClick.AddListener(Open);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }

            if (chestButton != null)
            {
                chestButton.onClick.AddListener(OnChestButtonClick);
            }

            gameObject.SetActive(false);
        }

        public void Open()
        {
            if (itemNameText != null)
            {
                itemNameText.text = string.Empty;
            }

            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        public void OnChestButtonClick()
        {
            Debug.Log("Chest Button Clicked");
            var rewarded = chestManager.OpenChest(EContainerTier.Tier0);

            if (rewarded.rewardedItem != null)
            {
                itemNameText.text = rewarded.rewardedItem.itemName;
                Debug.Log("Gacha Item: " + rewarded.rewardedItem.itemName);
            }
            else
            {
                Debug.LogWarning("Failed to get an item from the chest.");
            }
        }
    }
}
