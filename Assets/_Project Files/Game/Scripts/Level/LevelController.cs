using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Watermelon
{
    public class LevelController : MonoBehaviour {
        private const string WORLD_BOSS_DATABASE_PATH = "Assets/_Project Files/Data/Level System/Levels Database WorldBoss.asset";
        public static event SimpleBoolCallback OnLevelLoaded; // TRUE if the level is loaded in world boss

        private static LevelController instance;
        public static LevelController Instance => instance;

        [SerializeField] LevelsDatabase database;
        [SerializeField] LevelsDatabase worldBossDatabase;

        [SerializeField] PlayerBehavior playerBehavior;
        [SerializeField] MovementManager movementManager;
        [SerializeField] EnemyStatsMultiplier _enemyStatsMultiplierIncreaseEachLoop;

        private LevelSpawner levelSpawner;
        private SkinsManager skinsManager;
        private EnemyStatsMultiplierSave _enemyStatsMultiplierSave;

        public static LevelsDatabase Database => instance.database;
        public static LevelsDatabase WorldBossDatabase => instance.worldBossDatabase;
        public static LevelSpawner LevelSpawner => instance.levelSpawner;
        public static SkinsManager SkinsManager => instance.skinsManager;
        public static MovementManager MovementManager => instance.movementManager;
        public static EnemyStatsMultiplier CurrentEnemyStatsMultiplier => instance._enemyStatsMultiplierSave.enemyStatsMultiplier;

        public static LevelData LevelData { get; private set; }

        public static bool LevelLoaded { get; private set; }

        public static int StageId { get; private set; }

        public void Init()
        {
            instance = this;

#if UNITY_EDITOR
            AutoAssignWorldBossDatabase();
#endif

            levelSpawner = new LevelSpawner();
            skinsManager = new SkinsManager();
            _enemyStatsMultiplierSave = SaveController.GetSaveObject<EnemyStatsMultiplierSave>("EnemyStatsMultiplier");

            skinsManager.Init(database);
            if (worldBossDatabase != null)
            {
                skinsManager.RegisterAdditionalEnemies(worldBossDatabase.EnemiesData);
            }
            levelSpawner.Init(skinsManager);

            playerBehavior.Init();

            movementManager.SetPlayer(playerBehavior);

            LevelLoaded = false;
        }

        private void Start()
        {
            VirtualCamera gameplayCamera = CameraController.GetCamera(CameraType.Gameplay);
            gameplayCamera.SetTarget(playerBehavior.transform);
        }

        public bool LoadWorldBossLevel()
        {
            LevelData worldBossLevelData = GetWorldBossLevelData();
            if (worldBossLevelData == null)
            {
                Debug.LogError($"World Boss level was not found in {WORLD_BOSS_DATABASE_PATH}.");
                return false;
            }

            UnloadLevel();

            skinsManager.Init(worldBossDatabase);

            LevelData = worldBossLevelData;

            if (LevelData.RoadsData.IsNullOrEmpty())
            {
                Debug.LogError("There are no Roads elements in the World Boss level!");
                return false;
            }

            RoadData roadData = worldBossDatabase.GetRoadData(LevelData.RoadsData[^1].id);
            if (roadData == null)
            {
                Debug.LogError($"Road data '{LevelData.RoadsData[^1].id}' was not found in the WorldBoss LevelsDatabase.");
                return false;
            }

            movementManager.Init(LevelData.MovementMode, roadData);

            levelSpawner.SpawnWorldBossLevel(LevelData);

            LevelLoaded = true;

            playerBehavior.SetInitialPosition(LevelData.PlayerSpawnPositionZ);

            CameraData cameraData = worldBossDatabase.GetCameraData(LevelData.CameraDataId);

            if (cameraData != null)
            {
                VirtualCamera gameplayCamera = CameraController.GetCamera(CameraType.Gameplay);
                gameplayCamera.SetFollowOffset(cameraData.FollowOffset);
                gameplayCamera.SetRotation(cameraData.Rotation);
                gameplayCamera.SetFov(cameraData.FOV);
            }
            else
            {
                Debug.LogError($"There are no Camera Data with '{LevelData.CameraDataId}' id in the WorldBoss database!");
            }

            playerBehavior.SetShouldMoveSideways(cameraData != null && cameraData.IsMovingSideways);
            
            StageId = 1;
            
            OnLevelLoaded?.Invoke(true);
            
            return true;
        }

        public void LoadLevel(int levelId)
        {
            UnloadLevel();

            skinsManager.Init(database);

            if (levelId >= database.Levels.Count)
            {
                if (GameController.Data.RandomizeLevelsAfterReachingLast)
                {
                    levelId = Random.Range(0, database.Levels.Count);
                    _enemyStatsMultiplierSave.enemyStatsMultiplier += _enemyStatsMultiplierIncreaseEachLoop;
                }
                else
                {
                    levelId = database.Levels.Count - 1;
                }
            }

            LevelData = database.Levels[levelId];

            if (LevelData.RoadsData.IsNullOrEmpty())
                Debug.LogError($"There are no Roads elements in the level #{levelId}!");

            RoadData roadData = database.GetRoadData(LevelData.RoadsData[^1].id);

            movementManager.Init(LevelData.MovementMode, roadData);

            levelSpawner.SpawnLevel(LevelData);

            LevelLoaded = true;

            playerBehavior.SetInitialPosition(LevelData.PlayerSpawnPositionZ);

            CameraData cameraData = database.GetCameraData(LevelData.CameraDataId);

            if (cameraData != null)
            {
                VirtualCamera gameplayCamera = CameraController.GetCamera(CameraType.Gameplay);
                gameplayCamera.SetFollowOffset(cameraData.FollowOffset);
                gameplayCamera.SetRotation(cameraData.Rotation);
                gameplayCamera.SetFov(cameraData.FOV);
            }
            else
            {
                Debug.LogError($"There are no Camera Data with '{LevelData.CameraDataId}' id in the database!");
            }

            playerBehavior.SetShouldMoveSideways(cameraData.IsMovingSideways);
            
            StageId = 1;
            
            OnLevelLoaded?.Invoke(false);
        }

        public void StartLevel()
        {
            movementManager.ResetMovement();
            movementManager.SetInitialPosition(LevelData.PlayerSpawnPositionZ);

            playerBehavior.Clear();

            playerBehavior.StartLevel(LevelData.CharacterType);
        }

        public void DestroyLevel()
        {
            if (levelSpawner != null)
                levelSpawner.Clear();

            if (skinsManager != null)
                skinsManager.Unload();

            if (playerBehavior != null)
                playerBehavior.Clear();

            LevelLoaded = false;
        }

        public void UnloadLevel()
        {
            if (levelSpawner != null)
                levelSpawner.Clear();

            if (skinsManager != null)
                movementManager.ResetMovement();

            if (playerBehavior != null)
                playerBehavior.Clear();

            LevelLoaded = false;
        }

        public void Revive()
        {
            playerBehavior.Revive(LevelData.CharacterType);
        }

        public static void ReachedSecondStage()
        {
            StageId = 2;
        }

        private LevelData GetWorldBossLevelData()
        {
            if (worldBossDatabase == null || worldBossDatabase.Levels == null || worldBossDatabase.Levels.Count == 0)
                return null;

            return worldBossDatabase.Levels[0];
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            AutoAssignWorldBossDatabase();
        }

        private void AutoAssignWorldBossDatabase()
        {
            if (worldBossDatabase != null)
                return;

            worldBossDatabase = AssetDatabase.LoadAssetAtPath<LevelsDatabase>(WORLD_BOSS_DATABASE_PATH);
        }
#endif
    }
}