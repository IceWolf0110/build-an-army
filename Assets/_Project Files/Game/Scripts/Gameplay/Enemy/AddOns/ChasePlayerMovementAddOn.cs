using System;
using System.Collections.Generic;
using HuynnPvp;
using UnityEngine;

namespace Watermelon {
	public class ChasePlayerMovementAddOn : EnemyAddOn {
		[SerializeField] private ObjectDetector objectDetector;
		[SerializeField] private float chaseSpeed = 1.5f;
		[SerializeField] private float stopDistanceFromPlayer = 4f;

		private List<CharacterBehavior> targetCharacters = new List<CharacterBehavior>();
		
		protected override void AddOnInitBehaviour() {
			EnemyBehavior.UseDefaultMovementBehaviour = false;
			
			objectDetector.onObjectEnter.AddListener(OnObjectEnter);
			objectDetector.onObjectExit.AddListener(OnObjectExit);
		}

		private void ValidateFirstTarget() {
			while (targetCharacters.Count > 0 && !targetCharacters[0]) {
				targetCharacters.RemoveAt(0);
			}
		}

		private void Update() {
			if (!EnemyBehavior.IsAlive) return;
			
			ValidateFirstTarget();
			if (targetCharacters.Count == 0) {
				return;
			}
			Vector3 direction = targetCharacters[0].transform.position - EnemyBehavior.transform.position;
			float distance = direction.magnitude;
			direction.Normalize();

			if (distance > stopDistanceFromPlayer) {
				EnemyBehavior.SetMoveSpeed(true, chaseSpeed);
				EnemyBehavior.transform.position += direction * (chaseSpeed * Time.deltaTime);
			}
			else {
				EnemyBehavior.SetMoveSpeed(false, 0f);
			}
			
			Quaternion lookRotation = Quaternion.LookRotation(direction);
			EnemyBehavior.transform.rotation = Quaternion.Slerp(EnemyBehavior.transform.rotation, lookRotation, Time.deltaTime * chaseSpeed);
		}
		
		private void OnObjectEnter(Transform obj) {
			if (obj.TryGetComponent<CharacterBehavior>(out CharacterBehavior characterBehavior)) {
				targetCharacters.Add(characterBehavior);
			}
		}
		
		private void OnObjectExit(Transform obj) {
			if (obj.TryGetComponent<CharacterBehavior>(out CharacterBehavior characterBehavior)) {
				targetCharacters.Remove(characterBehavior);
			}
		}
	}
}