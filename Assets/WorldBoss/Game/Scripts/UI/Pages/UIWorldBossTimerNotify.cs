using System;
using System.Collections;
using UnityEngine;

namespace Watermelon.SquadShooter {
	[RequireComponent(typeof(UIWorldBoss))]
	public class UIWorldBossTimerNotify : MonoBehaviour {
		[BoxGroup("Timer")] public float updateTimerDelay = 1f;
		[BoxGroup("Timer")] public float updateRankingDelay = 60f;

		private UIWorldBoss _uiWorldBoss;

		private void Awake() {
			_uiWorldBoss = GetComponent<UIWorldBoss>();
		}

		private void OnEnable() {
			StartCoroutine(UpdateTimer());
			StartCoroutine(UpdateRanking());
		}

		private IEnumerator UpdateTimer() {
			var delay = new WaitForSeconds(updateTimerDelay);
			
			while (true) {
				yield return delay;

				if (_uiWorldBoss) _uiWorldBoss.UpdateCountdownLabel();
			}
		}

		private IEnumerator UpdateRanking() {
			var delay = new WaitForSeconds(updateRankingDelay);
			
			while (true) {
				yield return delay;

				if (_uiWorldBoss) _uiWorldBoss.GetDataWorldBoss();
			}
		}
	}
}