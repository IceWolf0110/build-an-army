using System.Collections.Generic;
using UnityEngine;
using Gameplay.Bosses;
using I2.Loc.SimpleJSON;

namespace Watermelon
{
    public class BotSpawner : MonoBehaviour
    {
        private const string WORLD_BOSS_CURRENT_PLAYER = "worldBoss:currentPlayerAmount";
        
        [SerializeField] private GameObject botPrefab;
        [SerializeField] private BossBehaviour bossBehaviour;
        [SerializeField] private int botCount = 1;
        [SerializeField] private Vector3 spawnOffset = Vector3.zero;

        private List<BotCharacterBehavior> spawnedBots;
        private bool canSpawnBots;

        private void OnEnable()
        {
            NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_CURRENT_PLAYER, OnCurrentPlayerAmountUpdated);
            
            LevelController.OnLevelLoaded += OnLevelLoaded;
        }

        private void OnDisable()
        {
            NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_CURRENT_PLAYER, OnCurrentPlayerAmountUpdated);
            
            LevelController.OnLevelLoaded -= OnLevelLoaded;
        }

        private void OnCurrentPlayerAmountUpdated(string dataJson) {
            if (!canSpawnBots) return;
            
            var parsed = JSON.Parse(dataJson);
            if (parsed == null)
                return;

            var amount = parsed["amount"].AsInt;
            SpawnBots(amount);
        }

        private void OnLevelLoaded(bool isWorldBoss)
        {
            if (isWorldBoss) {
                canSpawnBots = true;
            }
            else
            {
                canSpawnBots = false;
                ClearBots();
            }
        }

        public void SpawnBots(int targetAmount)
        {
            spawnedBots ??= new(targetAmount);

            if (targetAmount > spawnedBots.Count) {
                int amountToSpawn = targetAmount - spawnedBots.Count;
                
                for (int i = 0; i < amountToSpawn; i++) {
                    spawnedBots.Add(SpawnSingleBot());
                }
            } else if (targetAmount < spawnedBots.Count) {
                int amountToDelete = spawnedBots.Count - targetAmount;
                if (amountToDelete > spawnedBots.Count) amountToDelete = spawnedBots.Count;
                
                for (int i = 0; i < amountToDelete; i++) {
                    DestroyBot(spawnedBots[i]);
                }
                
                spawnedBots.RemoveRange(0, amountToDelete);
            }

            Debug.Log($"[BotSpawner] Spawned {botCount} bots");
        }

        private BotCharacterBehavior SpawnSingleBot() {
            GameObject botInstance = Instantiate(botPrefab, transform);
            botInstance.name = $"Bot_{spawnedBots.Count}";

            // Apply spawn offset
            Vector3 spawnPos = botInstance.transform.position + spawnOffset;
            botInstance.transform.position = spawnPos;

            BotCharacterBehavior botBehavior = botInstance.GetComponent<BotCharacterBehavior>();
            if (botBehavior) {
                // Set path points from boss behavior
                botBehavior.SetPathPoints(bossBehaviour.BotPointA, bossBehaviour.BotPointB);
            }
            else {
                Debug.LogWarning($"[BotSpawner] Bot prefab instance {spawnedBots.Count} missing BotCharacterBehavior component");
            }

            return botBehavior;
        }

        public void ClearBots()
        {
            if (spawnedBots == null)
                return;

            foreach (BotCharacterBehavior bot in spawnedBots)
            {
                DestroyBot(bot);
            }

            spawnedBots = null;
            Debug.Log("[BotSpawner] Cleared all bots");
        }

        private void DestroyBot(BotCharacterBehavior botCharacterBehavior) {
            if (botCharacterBehavior) Destroy(botCharacterBehavior.gameObject);
        }

        // public BotCharacterBehavior[] GetSpawnedBots()
        // {
        //     return spawnedBots;
        // }
    }
}
