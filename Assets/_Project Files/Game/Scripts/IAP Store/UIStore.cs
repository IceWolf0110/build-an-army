using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon.IAPStore
{
    public class UIStore : UIPage
    {
        private const float DEFAULT_STORE_HEIGHT_OFFSET = 300;

        [BoxGroup("References", "References")]
        [SerializeField] RectTransform safeAreaTransform;
        [BoxGroup("References")]
        [SerializeField] CurrencyUIPanelSimple coinsUI;

        [BoxGroup("Buttons", "Buttons")]
        [SerializeField] Button closeButton;
        [Header("Store Tabs")]
        [SerializeField] Button UHDTabButton;
        [SerializeField] Button skinTabButton;
        [SerializeField] GameObject UHDscrollView;
        [SerializeField] GameObject skinScrollView;

        private TweenCase[] appearTweenCases;
        private Transform[] offersTransforms;

        private void Awake()
        {

            closeButton.onClick.AddListener(OnCloseButtonClicked);

            UHDTabButton.onClick.AddListener(() => ShowScrollView(1));
            skinTabButton.onClick.AddListener(() => ShowScrollView(2));
        }

        public override void Init()
        {
            NotchSaveArea.RegisterRectTransform(safeAreaTransform);

            coinsUI.Init();
        }

        public override void PlayHideAnimation()
        {
            UIController.OnPageClosed(this);
        }

        public override void PlayShowAnimation()
        {
            
            ShowScrollView(1); 
            
            UIController.OnPageOpened(this);
        }

        private void ShowScrollView(int index)
        {
            UHDscrollView.SetActive(index == 1);
            skinScrollView.SetActive(index == 2);
            UHDTabButton.interactable = index != 1;
            skinTabButton.interactable = index != 2;
        }
       

        public void Hide()
        {
            appearTweenCases.KillActive();

            UIController.HidePage<UIStore>();
        }

        private void OnCloseButtonClicked()
        {
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
            UIController.HidePage<UIStore>();
        }

        public void SpawnCurrencyCloud(RectTransform spawnRectTransform, CurrencyType currencyType, int amount, SimpleCallback completeCallback = null)
        {
            FloatingCloud.SpawnCurrency(currencyType.ToString(), spawnRectTransform, coinsUI.RectTransform, amount, null, completeCallback);
        }
    }
}