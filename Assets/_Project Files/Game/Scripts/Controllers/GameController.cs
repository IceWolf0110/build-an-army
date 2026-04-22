using System.Collections;
using System.Globalization;
using DVAH;
using HuynnPvp;
using SimpleJSON;
using UnityEngine;
using Watermelon.SquadShooter;

namespace Watermelon
{
    public class GameController : MonoBehaviour
    {
        private static readonly string LEVEL_NUMBER_SAVE_NAME = "Level Number Save";

        private static GameController gameController;

        [DrawReference]
        [SerializeField] GameData data;

        [LineSpacer]
        [SerializeField] UIController uiController;
        [SerializeField] CameraController cameraController;
        [SerializeField] MusicSource musicSource;

        [LineSpacer]
        [SerializeField] DropableItemSettings dropSetting;

        private static ParticlesController particlesController;
        private static FloatingTextController floatingTextController;
        private static LevelController levelController;
        private static UpgradesController upgradesController;
        private static SkinController skinController;

        public static GameData Data => gameController.data;

        public static bool IsGameplayActive = false;
        public static bool IsBattleStarted = false;
        public static bool IsWorldBossGame = false;

        private static LevelNumberSave save;

        public static SimpleCallback OnLevelChangedEvent;

        public static float bonusCoin = 20;

        private void Awake()
        {
            IsGameplayActive = false;
            IsBattleStarted = false;

            gameController = this;

            // Cache components
            gameObject.CacheComponent(out particlesController);
            gameObject.CacheComponent(out floatingTextController);
            gameObject.CacheComponent(out levelController);
            gameObject.CacheComponent(out upgradesController);
            gameObject.CacheComponent(out skinController);

            // Initialise UI Controller to let other classes use UIController.GetPage method
            uiController.Init();

            musicSource.Init();
            musicSource.Activate();

            // Initialise other controlles
            cameraController.Initialise();
            upgradesController.Initialise();
            skinController.Init();
            particlesController.Init();
            floatingTextController.Init();
            levelController.Init();

            Drop.Initialise(dropSetting);

            // Initialise currency cloud and pages
            uiController.InitPages();
        }

        private void Start()
        { 
            save = SaveController.GetSaveObject<LevelNumberSave>(LEVEL_NUMBER_SAVE_NAME);
            //MiniAppBridge.Instant.CallGetToken();
            // Display default page
            if (UIController.GetPage<UIMainMenu>() != null)
                UIController.ShowPage<UIMainMenu>();

            // Load menu/map/level
            if (Data.LoadLevelInMainMenu)
            { 
                levelController.LoadLevel(save.LevelNumber);
            }
        }

        public static void StartLevel()
        {
            bool isPvp = GameManager.Instant != null;
            float wldBet = GameManager.Instant != null ? GameManager.WLDBet : 0;
            string finishPos = LevelController.LevelData.FinishLevelData[0].Position.z.ToString(CultureInfo.InvariantCulture);
            if (!LevelController.LevelLoaded)
            {
                levelController.LoadLevel(save.LevelNumber);
            }

            string jsonData = "{\"isPvp\":" + isPvp.ToString().ToLower() + ", \"finishPos\": " + finishPos + ", \"wldBet\": " + wldBet + " }";
            
            NetworkingPeer.Instant.EmmitEvent("startGame", jsonData);
            if (!LevelController.LevelLoaded)
            {
                levelController.LoadLevel(save.LevelNumber);
            }

            levelController.StartLevel();

            if (UIController.GetPage<UIMainMenu>() != null)
            {
                UIController.HidePage<UIMainMenu>(UIController.ShowPage<UIGame>);
            }
            else if (UIController.GetPage<UIGame>() != null)
            {
                UIController.ShowPage<UIGame>();
            }

            SavePresets.CreateSave("Level " + (save.LevelNumber + 1).ToString("000"), "Levels");

            IsGameplayActive = true;
            IsBattleStarted = true;
            IsWorldBossGame = false;
        }

        public static bool VerifyWorldBossTransactionHash(double wldBet = 0f, string depositTxHash = "")
        {
            // string finishPos = LevelController.LevelData.FinishLevelData[0].Position.z.ToString(CultureInfo.InvariantCulture);
            // string worldBossBet = wldBet.ToString(CultureInfo.InvariantCulture);
            // string txHashField = string.IsNullOrEmpty(depositTxHash) ? "" : ", \"depositTxHash\": \"" + depositTxHash + "\"";
            // string jsonData = "{\"isPvp\":false, \"isWorldBoss\":true, \"finishPos\": " + finishPos + ", \"wldBet\": " + worldBossBet + txHashField + " }";
            // NetworkingPeer.Instant.EmmitEvent("startGame", jsonData);
            
            string jsonData = "{\"depositHash\":\"" + depositTxHash + "\"}";
            NetworkingPeer.Instant.EmmitEvent("worldBoss:joinGame", jsonData);
            
            return true;
        }

        public static void StartWorldBossMode() {
            Debug.Log("[StartWorldBossMode] Starting WorldBoss mode!");
            
            if (!levelController) {
                Debug.LogError("[StartWorldBossMode] LevelController is null!");
                return;
            }

            if (!levelController.LoadWorldBossLevel()) {
                Debug.LogError("[StartWorldBossMode] There was an error calling LoadWorldBossLevel()!");
                return;
            }
            
            levelController.StartLevel();

            UIWorldBoss worldBossPage = UIController.GetPage<UIWorldBoss>();
            if (worldBossPage != null)
            {
                worldBossPage.Close(false);
                UIController.ShowPage<UIGame>();
            }
            else if (UIController.GetPage<UIMainMenu>() != null)
            {
                UIController.HidePage<UIMainMenu>(UIController.ShowPage<UIGame>);
            }
            else if (UIController.GetPage<UIGame>() != null)
            {
                UIController.ShowPage<UIGame>();
            }

            // WorldBoss gameplay is unlocked by UIWorldBossController after warning completes.
            IsGameplayActive = false;
            IsBattleStarted = false;
            IsWorldBossGame = true;
        }

        public static void OnGameFail()
        {

            if (IsGameplayActive)
            {
                NetworkingPeer.Instant.EmmitEvent("stopMove", "{}");
                 IsGameplayActive = false;
            }

            IsBattleStarted = false;
             
            UIController.HidePage<UIGame>(UIController.ShowPage<UIGameOver>);

            AudioController.PlaySound(AudioController.AudioClips.lose);
             
        }

        public static void OnRevive()
        {
            UIController.HidePage<UIGameOver>();
            UIController.ShowPage<UIGame>();

            IsGameplayActive = true;
            IsBattleStarted = true;

            levelController.Revive();
        }

        public static void OnChestReached()
        {
            IsGameplayActive = false;
            IsBattleStarted = false;
        }

        public static void OnLevelComplete()
        {
            // if(IsGameplayActive)
            //     NetworkingPeer.Instant.EmmitEvent("endGame", "{\"isWin\":true}");
            
            IsGameplayActive = false;
            IsBattleStarted = false;

            UIController.HidePage<UIGame>();
            UIController.ShowPage<UIComplete>();

            //save.IncrementLevelNumber();
            OnLevelChangedEvent?.Invoke();

            AudioController.PlaySound(AudioController.AudioClips.win);
         
        }


        public static void ReturnToMainMenu()
        {
            if (UIController.GetPage<UIMainMenu>() != null)
                UIController.ShowPage<UIMainMenu>();

            levelController.UnloadLevel();

            if (Data.LoadLevelInMainMenu && UIController.GetPage<UIMainMenu>() != null)
            {
                levelController.LoadLevel(save.LevelNumber);
            }
        }

        public static void Unload(SimpleCallback unloadCallback)
        {
            levelController.DestroyLevel();

            Drop.Unload();

            unloadCallback?.Invoke();
        }
    }
}