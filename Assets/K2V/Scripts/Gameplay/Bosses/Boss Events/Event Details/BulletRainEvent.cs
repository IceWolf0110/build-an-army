using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using Watermelon;

namespace Gameplay.Bosses.BossEvents.EventDetails {
	public class BulletRainEvent : BossEventAbstract {
		[BoxGroup("Setup"), SerializeField] private BulletWarning _bulletWarningPrefab;
		[BoxGroup("Setup"), SerializeField] private float _spawnYPosition = 5f;
		[BoxGroup("Setup"), SerializeField] private int _minBulletCount = 7;
		[BoxGroup("Setup"), SerializeField] private int _maxBulletCount = 13;
		[BoxGroup("Setup"), SerializeField] private float _delayEachSpawn = 0.2f;
		
		public override void ExecuteBossEvent() {
			var target = PlayerBehavior.Instance.FirstCharacter.transform;
			var boss = FindObjectOfType<BossBehaviour>();
			
			if (!target || !boss) return;
			
			var bossTransform = boss.transform;

			StartCoroutine(DelaySpawn());
			return;

			IEnumerator DelaySpawn() {
				var delay = new WaitForSeconds(_delayEachSpawn);
				
				int bulletCount = Random.Range(_minBulletCount, _maxBulletCount);
			
				float x = target.position.x;
				float y = target.position.y;
			
				for (int i = 0; i < bulletCount; i++) {
					float randomX;
					float randomZ;
				
					if (i == 0 || i == bulletCount - 1) {
						randomX = x;
						randomZ = target.position.z;
					}
					else {
						randomX = Random.Range(x - 4f, x + 4f);
						randomZ = Random.Range(bossTransform.position.z, target.position.z);
					}
				
					Vector3 targetPosition = new Vector3(randomX, y, randomZ);
					Vector3 spawnPosition = new Vector3(randomX, y + _spawnYPosition, randomZ);
				
					var bulletWarning = Instantiate(_bulletWarningPrefab, targetPosition, Quaternion.identity);
					bulletWarning.SpawnBullet(spawnPosition, targetPosition);
					
					yield return delay;
				}
			}
		}
	}
}