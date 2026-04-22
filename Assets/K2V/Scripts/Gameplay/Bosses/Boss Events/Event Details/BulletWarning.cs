using System.Collections;
using UnityEngine;

namespace Gameplay.Bosses.BossEvents.EventDetails {
	public class BulletWarning : MonoBehaviour {
		[SerializeField] private BossRainDestructProjectile _bulletPrefab;
		[SerializeField] private float _warningDuration = 3f;
		
		private Vector3 _spawnPosition;
		private Vector3 _targetPosition;

		public void SpawnBullet(Vector3 spawnPosition, Vector3 targetPosition) {
			_spawnPosition = spawnPosition;
			_targetPosition = targetPosition;

			transform.position = targetPosition;

			StartCoroutine(DelayShoot());
			return;

			IEnumerator DelayShoot() {
				yield return new WaitForSeconds(_warningDuration);
				
				var bullet = Instantiate(_bulletPrefab, _spawnPosition, transform.rotation);
				bullet.Init(gameObject, _spawnPosition, _targetPosition);
				
				yield return new WaitUntil(() => !bullet.IsAlive);
				
				Destroy(gameObject);
			}
		}
	}
}