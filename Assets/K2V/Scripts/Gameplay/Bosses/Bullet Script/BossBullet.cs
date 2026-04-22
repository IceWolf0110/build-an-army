using System;
using System.Collections;
using DG.Tweening;
using Gameplay.Interfaces;
using UnityEngine;
using Watermelon;
using Watermelon.SquadShooter;
using Ease = DG.Tweening.Ease;

namespace Gameplay.Bosses {
	public class BossBullet : MonoBehaviour {
		[SerializeField] private float _bulletSpeed = 2f;
		[SerializeField] private float _bulletFlyTime = 20f;
		[SerializeField] private float _damage = 5f;
		[SerializeField] private bool _debugHitLog = true;
		
		public GameObject Source { get; private set; }
		public bool IsAlive { get; private set; }

		private Vector3 _flyDirection;

		public void Setup(GameObject source, Vector3 spawnPosition, Quaternion rotation, Vector3? targetPosition = null) {
			Source = source;
			transform.position = spawnPosition;
			transform.rotation = rotation;

			if (targetPosition.HasValue)
			{
				_flyDirection = (targetPosition.Value - spawnPosition).normalized;
				if (_flyDirection.sqrMagnitude > 0.0001f)
				{
					transform.rotation = Quaternion.LookRotation(_flyDirection);
				}
			}
			else
			{
				_flyDirection = transform.forward;
			}
			
			if (_debugHitLog)
			{
				Debug.Log($"[BossBullet] Spawned at {spawnPosition}, speed={_bulletSpeed}, damage={_damage}");
			}
			
			// targetPosition.y = spawnPosition.y; // Always keep the bullet moving sideways (no vertical axis)
			
			// _flyDirection = (targetPosition - spawnPosition).normalized;
			// _flyDirection.y = 0f;

			// Vector3 lastPosition = transform.position;
			// transform.DOMove(targetPosition, _bulletSpeed).SetSpeedBased().SetEase(Ease.Linear).OnUpdate(() => {
			// 	Vector3 direction = (transform.position - lastPosition).normalized;
			// 	transform.rotation = Quaternion.LookRotation(direction);
			// }).OnComplete(SetDeleteBullet);

			IsAlive = true;

			StartCoroutine(FlyCoroutine());
		}

		private IEnumerator FlyCoroutine() {
			float flyTime = 0f;
			while (flyTime < _bulletFlyTime) {
				flyTime += Time.deltaTime;
				
				Vector3 lastPosition = transform.position;
				
				transform.position += _flyDirection * (_bulletSpeed * Time.deltaTime);
				
				Vector3 direction = (transform.position - lastPosition).normalized;
				if (direction.sqrMagnitude > 0.0001f)
				{
					transform.rotation = Quaternion.LookRotation(direction);
				}
				
				yield return null;
			}

			SetDeleteBullet();
		}

		public void SetDeleteBullet() {
			if (_debugHitLog)
			{
				Debug.Log($"[BossBullet] Destroyed at {transform.position}");
			}

			Destroy(gameObject);

			IsAlive = false;

			// TODO: Change to do some animation before destroying
		}

		private void OnTriggerEnter(Collider other) {
			if (!IsAlive) return;

			if (other.gameObject == Source) return;

			if (_debugHitLog)
			{
				Debug.Log($"[BossBullet] Trigger enter: {other.name} (layer={other.gameObject.layer})");
			}
			
			if (other.TryGetComponent<CharacterBehaviour>(out var squadCharacterBehavior)
				|| other.GetComponentInParent<CharacterBehaviour>() != null)
			{
				squadCharacterBehavior ??= other.GetComponentInParent<CharacterBehaviour>();
				squadCharacterBehavior.TakeDamage(_damage);
				if (_debugHitLog) Debug.Log($"[BossBullet] Hit SquadShooter.CharacterBehaviour -> damage={_damage}");
				SetDeleteBullet();
				return;
			}

			if (other.TryGetComponent<Watermelon.CharacterBehavior>(out var playerCharacter)
				|| other.GetComponentInParent<Watermelon.CharacterBehavior>() != null)
			{
				playerCharacter ??= other.GetComponentInParent<Watermelon.CharacterBehavior>();
				playerCharacter.TakeDamage(_damage, transform.position);
				if (_debugHitLog) Debug.Log($"[BossBullet] Hit Watermelon.CharacterBehavior -> damage={_damage}");
				SetDeleteBullet();
				return;
			}

			if (other.TryGetComponent<IDamagable>(out var damagable) || other.GetComponentInParent<IDamagable>() != null) {
				damagable ??= other.GetComponentInParent<IDamagable>();
				damagable.Damaged(gameObject, _damage);
				if (_debugHitLog) Debug.Log($"[BossBullet] Hit IDamagable ({damagable.GetType().Name}) -> damage={_damage}");
				SetDeleteBullet();
				return;
			}

			if (_debugHitLog)
			{
				Debug.Log("[BossBullet] No damage receiver found on collider or parents.");
			}
		}
	}
}