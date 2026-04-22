using Gameplay.Bosses;
using HuynnPvp;
using SimpleJSON;
using Sirenix.OdinInspector;
using UnityEngine;
using Watermelon;
using Watermelon.SquadShooter;

namespace K2V.Scripts.SquadShooterExclusives {
	[RequireComponent(typeof(BossBehaviour))]
	public class WorldBossEnemyBehaviour : BaseEnemyBehavior, Watermelon.ITargetable {
		public static float TotalDamageDealt;
		
		private const string WORLD_BOSS_KICK_EVENT = "server:kickWorldBoss";
		private const string WORLD_BOSS_HIT_EVENT = "client:dealDamage";
		private const string WORLD_BOSS_HP_UPDATED_EVENT = "worldBoss:hpUpdated";
		[FoldoutGroup("Debug"), SerializeField] private Watermelon.EnemyData _placeholderData;
		[FoldoutGroup("Debug"), SerializeField] private bool _debugHitLog = true;
		
		public event System.Action<Watermelon.ITargetable> OnDeath;
		
		public override void OnAnimatorCallback(EnemyCallbackType enemyCallbackType) {
			
		}

		public override void Attack() {
			
		}

		protected override void Awake()
		{

		}
		
		public void updateHealth(float health)
        {
            currentHealth = health;
        }

		private void Start() {
			SetEnemyData(_placeholderData, true);
			currentHealth = 999999f;
		}

		private void OnEnable()
		{
			TotalDamageDealt = 0f;
			
			NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_HP_UPDATED_EVENT, OnWorldBossHpUpdated);
			NetworkingPeer.Instant.ListenEvent(WORLD_BOSS_KICK_EVENT, OnWorldBossKicked);
		}
		
		private void OnDisable()
		{
			NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_HP_UPDATED_EVENT, OnWorldBossHpUpdated);
			NetworkingPeer.Instant.RemoveListener(WORLD_BOSS_KICK_EVENT, OnWorldBossKicked);
			OnDeath?.Invoke(this);
		}

		public override void Initialise() {
			
		}

		public override void TakeDamage(float damage, Vector3 projectilePosition, Vector3 projectileDirection) {
			GetComponent<BossBehaviour>().Damaged(null, damage);
		}
		
		public override void SetEnemyData(Watermelon.EnemyData enemyData, bool isElite) {
			this.enemyData = _placeholderData;
		}

		public GameObject GetGameObject()
		{
			return gameObject;
		}

		public void GetHit(float damage, Vector3 hitPoint, float gunModifier = 1)
		{
			float finalDamage = damage * gunModifier;
			int damageToSend = Mathf.Max(1, Mathf.RoundToInt(finalDamage));
			if (_debugHitLog)
			{
				Debug.Log($"[WorldBoss] GetHit at {hitPoint} raw={damage} modifier={gunModifier} final={finalDamage}");
			}

			NetworkingPeer.Instant.EmmitEvent(WORLD_BOSS_HIT_EVENT, $"{{\"damage\":{damageToSend}}}");

			GetComponent<BossBehaviour>().Damaged(null, finalDamage);

			TotalDamageDealt += damageToSend;
			
			SpawnFloatingText(hitPoint, finalDamage);
		}

		private void OnWorldBossHpUpdated(string json)
		{
			var parsed = JSON.Parse(json);
			if (parsed == null)
				return;

			float nextHealth = parsed["data"]["CurrentBossHP"].AsFloat;
			nextHealth = Mathf.Max(nextHealth, 0f);

			if (nextHealth >= 0)
				updateHealth(nextHealth);
		}

		private void OnWorldBossKicked(string data) {
			string errorMessage = "Verification failed. You have been kicked."; // Default fallback

			try {
				if (!string.IsNullOrEmpty(data)) {
					var parsedData = JSON.Parse(data);
					if (parsedData != null && parsedData["message"] != null) {
						// Grab the string value of the message
						errorMessage = parsedData["message"].Value;
					}
				}
			}
			catch (System.Exception e) {
				UnityEngine.Debug.LogWarning("[World Boss] Failed to parse kick message: " + e.Message);
			}

			// 2. Show the actual server message to the player
			Debug.LogError($"[World Boss] Kicked {errorMessage}");
			MiniAppBridge.Instant.ShowNoti(errorMessage);

			// NetworkingPeer.Instant.EmmitEvent("endGame", "{\"isWin\":false}");

			if (GameManager.Instant) {
				GameManager.Instant.BackToMENU();
				return;
			}

			UIController.HidePage<UIGame>(GameController.ReturnToMainMenu);
		}

		private void SpawnFloatingText(Vector3 hitPoint, float damage) {
			string damageText = $"-{Mathf.RoundToInt(damage * 10f) / 10f}";
			
			hitPoint.y += 1.5f;
			hitPoint.z -= 3f;
			
			FloatingTextController.SpawnFloatingText("Damage", damageText, hitPoint, Quaternion.identity, 2.0f, Color.red);
		}
	}
}