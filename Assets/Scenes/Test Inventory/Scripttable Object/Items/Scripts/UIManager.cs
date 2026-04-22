using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Watermelon
{
    public class UIManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GachaGunManager gachaManager;

        [Header("UI Elements for Result")]
        [SerializeField] private GameObject resultPanel; // Panel chứa kết quả
        [SerializeField] private TMP_Text gunNameText;
        [SerializeField] private Image gunIconImage;
        [SerializeField] private TMP_Text gunRankText;

        [Header("UI Buttons")]
        [SerializeField] private Button openButton;

        void Start()
        {
            // Gán hàm OpenChest cho sự kiện onClick của button
            openButton.onClick.AddListener(OpenChest);
            resultPanel.SetActive(false); // Ban đầu ẩn panel kết quả
        }

        public void OpenChest()
        {
            ItemGunData rewardedGun = gachaManager.GetRandomGun();
            if (rewardedGun == null) return;

            InventoryManager.Instance.AddGun(rewardedGun);

            // 3. Hiển thị kết quả ra UI
            ShowResult(rewardedGun);
        }

        private void ShowResult(ItemGunData gun)
        {
            gunNameText.text = gun.gunName;
            gunIconImage.sprite = gun.icon;
            gunRankText.text = "Rank: " + gun.rank.ToString();

            resultPanel.SetActive(true);
        }
    }
}
