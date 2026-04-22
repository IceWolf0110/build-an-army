using System;
using System.Collections;
using Gameplay.Bosses.BossEvents;
using UnityEngine;
using Utilities;

namespace K2V.Scripts.UI {
	public class UIBossEventNoti : MonoBehaviour {
		[SerializeField] private Animator _anim;
		[SerializeField] private AnimatorParameter _triggerParam = new("trigger");
		
		private void OnEnable() {
			BossEventController.OnBossEventPrepared += OnBossEventPrepared;
		}

		private void OnDisable() {
			BossEventController.OnBossEventPrepared -= OnBossEventPrepared;
		}

		private void OnBossEventPrepared(BossEventAbstract bossEventAbstract) {
			_triggerParam.SetTrigger(_anim);
		}
	}
}