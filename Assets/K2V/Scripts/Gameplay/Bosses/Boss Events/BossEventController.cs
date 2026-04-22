using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gameplay.Bosses.BossEvents {
	public class BossEventController : MonoBehaviour {
		public static Action<BossEventAbstract> OnBossEventPrepared;
		
		[Header("Timer Settings")]
		[Tooltip("Minimum seconds before the next boss event.")] public float minWaitTime = 15f;
		[Tooltip("Maximum seconds before the next boss event.")] public float maxWaitTime = 20f;
		
		[Header("Events Settings")]
		public List<BossEventAbstract> bossEvents = new List<BossEventAbstract>();

		private BossEventAbstract _preparedBossEvent;
		private float _currentTimer;
		private bool _hasNotifiedEvent;

		private void Start() {
			ResetTimer();
		}

		private void Update() {
			_currentTimer -= Time.deltaTime;

			if (_currentTimer <= 0f) {
				TriggerBossEvent();
				ResetTimer();
			}
			else if (!_hasNotifiedEvent && _currentTimer <= 3f) {
				_hasNotifiedEvent = true;
				PrepareBossEvent();
				OnBossEventPrepared?.Invoke(_preparedBossEvent);
			}
		}

		private void PrepareBossEvent() {
			if (bossEvents == null || bossEvents.Count == 0) return;
			
			_preparedBossEvent = bossEvents[Random.Range(0, bossEvents.Count)];
		}

		private void TriggerBossEvent() {
			if (!_preparedBossEvent) PrepareBossEvent();
			if (_preparedBossEvent) _preparedBossEvent.ExecuteBossEvent();
		}

		private void ResetTimer() {
			_hasNotifiedEvent = false;
			_currentTimer = Random.Range(minWaitTime, maxWaitTime);
		}
	}
}