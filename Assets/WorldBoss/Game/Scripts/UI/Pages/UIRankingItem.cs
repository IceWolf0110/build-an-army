using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Watermelon.SquadShooter {
	public class UIRankingItem : MonoBehaviour {
		[SerializeField] private TextMeshProUGUI _rankingText;
		[SerializeField] private TextMeshProUGUI _usernameText;
		[SerializeField] private TextMeshProUGUI _damageText;

		private bool _eventRegistered;
		private string _walletId;

		public void Setup(string walletId, string rankingText, string damageText) {
			_walletId = walletId;
			
			if (_rankingText) _rankingText.text = rankingText;
			if (_damageText) _damageText.text = damageText;

			StartCoroutine(DelayCallUsername());
		}

		private void OnEnable() {
			MiniAppBridge.OnUsernameResolved += OnUsernameResolved;
			_eventRegistered = true;
		}

		private void OnDestroy() {
			MiniAppBridge.OnUsernameResolved -= OnUsernameResolved;
			_eventRegistered = false;
		}

		private void OnUsernameResolved(string walletId, string username) {
			if (_walletId == walletId) {
				if (_usernameText) _usernameText.text = username;
			}
		}

		private IEnumerator DelayCallUsername() {
			if (!_eventRegistered) {
				yield return new WaitUntil(() => _eventRegistered);
			}
			
			MiniAppBridge.Instant.CallGetUsername(_walletId);
		}
	}
}