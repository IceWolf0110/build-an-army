using Sirenix.OdinInspector;
using UnityEngine;
using Watermelon.K2V.Scripts.Gameplay.Skills;

namespace Gameplay.Bosses.Boss_Skills {
	public class RainofDestructShoot : SkillAbstract {
		[BoxGroup("Bullet Setup"), SerializeField] private BossRainDestructProjectile _bulletPrefab;
		private bool _isSkillActive;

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
				boss.DoRainShootAtPlayer();
			}
		}

		private void OnShoot(BossBehaviour bossBehaviour, Vector3 shootPosition) {
			if (!_isSkillActive) {
				return;
			}

			if (bossBehaviour == null) {
				return;
			}

			bossBehaviour.PlayShootVfx();

			if (_bulletPrefab == null) {
				Debug.LogWarning("RainofDestructShoot: Projectile prefab is not assigned.");
				return;
			}

			var spawnBulletPosition = bossBehaviour.GetSpawnBulletPosition();
			
			var bullet = Instantiate(_bulletPrefab, spawnBulletPosition, transform.rotation);
			bullet.Init(gameObject, spawnBulletPosition, shootPosition);
		}
		
		protected override void DeactivateSkillLogic() {
			_isSkillActive = false;
		}
	}
}