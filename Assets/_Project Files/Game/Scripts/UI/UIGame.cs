using System;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class UIGame : UIPage
    {
        [Header("Game Settings")]
        [SerializeField] RectTransform safeAreaRectTransform;
        [SerializeField] CurrencyUIPanelSimple coinsPanel;

        [Space]
        [SerializeField] InputHandler inputHandler;
        
        [Header("Level Containers")]
        [SerializeField] CanvasGroup levelContainer;
        [SerializeField] CanvasGroup worldBossContainer;

        public InputHandler InputHandler => inputHandler;

        public override void Init()
        {
            coinsPanel.Init();

            NotchSaveArea.RegisterRectTransform(safeAreaRectTransform);
            LevelController.OnLevelLoaded += OnLevelLoaded;
        }

        private void OnDestroy() {
            LevelController.OnLevelLoaded -= OnLevelLoaded;
        }

        public override void PlayHideAnimation()
        {
            coinsPanel.Disable();

            UILevelNumberText.Hide();

            UIController.OnPageClosed(this);
        }

        public override void PlayShowAnimation()
        {
            coinsPanel.Activate();

            UILevelNumberText.Show();

            UIController.OnPageOpened(this);
        }
        
        private void OnLevelLoaded(bool isWorldBoss) {
            if (levelContainer) levelContainer.alpha = isWorldBoss ? 0f : 1f;
            if (worldBossContainer) worldBossContainer.alpha = isWorldBoss ? 1f : 0f;
        }
    }
}
