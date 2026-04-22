using System;
using SimpleJSON;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon.SquadShooter {
	public class UIWorldBossHpBar : MonoBehaviour {
		private const string WORLD_BOSS_HP_UPDATED_EVENT = "worldBoss:hpUpdated";
		private const string WORLD_BOSS_DEFEATED_EVENT = "worldBoss:endGame";
		private const string DEBUG_PREFIX = "[WorldBoss][HpBar]";

		// Static cache: shared across lobby and gameplay instances so the gameplay HP bar
		// can restore the last known boss HP immediately when it activates, without waiting
		// for the next socket event.
		private static int s_CachedCurrentHp = -1;
		private static int s_CachedMaxHp = 0;

		[SerializeField] Slider fillBar;
		[SerializeField] TextMeshProUGUI valueHealthText;

		private void Awake() {
			Debug.Log($"{DEBUG_PREFIX} Awake -> default state: BOSS IS NOT ACTIVE");
			SetNoBossHealthBar();
		}

		private void Start() {
			// Register socket listeners.
			NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_HP_UPDATED_EVENT, OnWorldBossHpUpdated);
			NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_DEFEATED_EVENT, OnWorldBossDefeated);
			Debug.Log($"{DEBUG_PREFIX} Start -> Listening events: {WORLD_BOSS_HP_UPDATED_EVENT}, {WORLD_BOSS_DEFEATED_EVENT}");

			// If we already know the boss HP (e.g. fetched in the lobby), apply it
			// immediately so the gameplay HP bar doesn't sit on "BOSS IS NOT ACTIVE!"
			// while waiting for the first socket event.
			if (s_CachedMaxHp > 0) {
				Debug.Log($"{DEBUG_PREFIX} Start -> restoring cached HP: {s_CachedCurrentHp}/{s_CachedMaxHp}");
				UpdateHealthBar(s_CachedCurrentHp, s_CachedMaxHp);
			}
		}

		private void OnDestroy() {
			NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_HP_UPDATED_EVENT, OnWorldBossHpUpdated);
			NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_DEFEATED_EVENT, OnWorldBossDefeated);
			Debug.Log($"{DEBUG_PREFIX} Removed listeners");
		}

		private void OnWorldBossDefeated(string json)
		{
			Debug.Log($"{DEBUG_PREFIX} Received defeated event payload: {json}");
			// Show HP going to 0 first, then clear the bar to "no boss" state.
			// OnWorldBossHpUpdated(json);
			SetNoBossHealthBar();
		}

		private void OnWorldBossHpUpdated(string json) {
			if (!gameObject.activeSelf || !gameObject.activeInHierarchy) return;
			
			Debug.Log($"{DEBUG_PREFIX} Received hpUpdated payload: {json}");
			
			var parsed = JSON.Parse(json);
			if (parsed == null) {
				Debug.LogWarning($"{DEBUG_PREFIX} Parse failed. Payload is not valid JSON.");
				return;
			}

			JSONNode hpNode = parsed["data"];
			if (hpNode == null || hpNode.IsNull)
				hpNode = parsed;

			int currentHpPascal = hpNode["CurrentBossHP"].AsInt;
			int currentHpCamel = hpNode["currentBossHP"].AsInt;
			int maxHpPascal = hpNode["MaxBossHP"].AsInt;
			int maxHpCamel = hpNode["maxBossHP"].AsInt;

			int currentHp = Mathf.Max(currentHpPascal, currentHpCamel);
			int maxHp = Mathf.Max(maxHpPascal, maxHpCamel);

			Debug.Log($"{DEBUG_PREFIX} Condition check -> currentHp(Pascal/camel): {currentHpPascal}/{currentHpCamel}, maxHp(Pascal/camel): {maxHpPascal}/{maxHpCamel}, resolved: current={currentHp}, max={maxHp}, isBossActive={maxHp > 0}");
			UpdateHealthBar(currentHp, maxHp <= 0 ? 1 : maxHp);
		}

		public void SetNoBossHealthBar() {
			Debug.Log($"{DEBUG_PREFIX} SetNoBossHealthBar called");

			// Clear static cache so new instances don't restore stale boss data when
			// the boss session has ended.
			s_CachedCurrentHp = -1;
			s_CachedMaxHp = 0;

			if (fillBar) {
				fillBar.maxValue = 1f;
				fillBar.value = 1f;
			}

			if (valueHealthText)
				valueHealthText.text = "BOSS IS NOT ACTIVE!";
		}

		public void UpdateHealthBar(int currentHealth, int maxHealth) {
			int safeMaxHealth = Mathf.Max(1, maxHealth);
			int safeCurrentHealth = Mathf.Clamp(currentHealth, 0, safeMaxHealth);

			Debug.Log($"{DEBUG_PREFIX} UpdateHealthBar -> input current/max: {currentHealth}/{maxHealth}, safe current/max: {safeCurrentHealth}/{safeMaxHealth}");

			// Update static cache so other HP bar instances (e.g. gameplay HP bar)
			// can restore this value immediately on Start() without waiting for a socket event.
			if (safeMaxHealth > 0) {
				s_CachedCurrentHp = safeCurrentHealth;
				s_CachedMaxHp = safeMaxHealth;
			}

			if (fillBar) {
				fillBar.maxValue = safeMaxHealth;
				fillBar.value = safeCurrentHealth;
			}

			if (valueHealthText)
				valueHealthText.text = $"{FormatNumber(safeCurrentHealth)} / {FormatNumber(safeMaxHealth)}";
		}

		private static string FormatNumber(int value) {
			return value.ToString("N0");
		}
	}
}