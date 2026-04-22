using Sirenix.OdinInspector;
using UnityEngine;
using Watermelon.K2V.Scripts.Gameplay.Skills;

namespace Gameplay.Bosses.Boss_Skills {
	public class BombTimerSkill : SkillAbstract {
		[BoxGroup("Bomb Setup"), SerializeField] private BossTimedBounceBomb _bombPrefab;
		private bool _isSkillActive;
		private bool _hasThrownThisActivation;

		protected override void SetupLogic(ISkillBearer oldSkillBearer, ISkillBearer newSkillBearer) {
			if (oldSkillBearer is BossBehaviour oldBoss) {
				oldBoss.onStartShootAtPosition -= OnShoot;
			}

			if (newSkillBearer is BossBehaviour newBoss) {
				newBoss.onStartShootAtPosition += OnShoot;
			}
		}

		public override bool RequiredBearerType(ISkillBearer bearer) {
			return bearer is BossBehaviour;
		}
		
		protected override void ActivateSkillLogic() {
			if (SkillBearer is BossBehaviour boss) {
				_isSkillActive = true;
				_hasThrownThisActivation = false;
				boss.DoBurstShootAtPlayer();
			}
		}

		private void OnShoot(BossBehaviour bossBehaviour, Vector3 shootPosition) {
			if (!_isSkillActive) {
				return;
			}

			if (_hasThrownThisActivation) {
				return;
			}

			if (bossBehaviour == null) {
				return;
			}

			_hasThrownThisActivation = true;

			bossBehaviour.PlayShootVfx();

			if (_bombPrefab == null) {
				Debug.LogWarning("BombTimerSkill: Bomb prefab is not assigned.");
				return;
			}

			var spawnBulletPosition = bossBehaviour.GetSpawnBulletPosition();

			var bomb = Instantiate(_bombPrefab, spawnBulletPosition, Quaternion.identity);
			bomb.Init(gameObject, spawnBulletPosition, shootPosition);
		}
		
		protected override void DeactivateSkillLogic() {
			_isSkillActive = false;
			_hasThrownThisActivation = false;
		}
	}
}