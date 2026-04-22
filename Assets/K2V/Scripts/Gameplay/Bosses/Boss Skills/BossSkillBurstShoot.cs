using Sirenix.OdinInspector;
using UnityEngine;
using Watermelon.K2V.Scripts.Gameplay.Skills;

namespace Gameplay.Bosses.Boss_Skills {
	public class BossSkillBurstShoot : SkillAbstract {
		[BoxGroup("Bullet Setup"), SerializeField] private BossBullet _bulletPrefab;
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
				boss.DoBurstShootAtPlayer();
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

			var spawnBulletPosition = bossBehaviour.GetSpawnBulletPosition();
			
			var bullet = Instantiate(_bulletPrefab, spawnBulletPosition, transform.rotation);
			bullet.Setup(gameObject, spawnBulletPosition, transform.rotation, shootPosition);
		}
		
		protected override void DeactivateSkillLogic() {
			_isSkillActive = false;
		}
	}
}