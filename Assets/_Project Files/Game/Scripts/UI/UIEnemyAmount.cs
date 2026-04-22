using System;
using TMPro;
using UnityEngine;

namespace Watermelon {
	public class UIEnemyAmount : MonoBehaviour {
		[SerializeField] private TMP_Text _amountText;

		private int _currentEnemyCount;
		
		private void Start() {
			_currentEnemyCount = 0;
			foreach (var enemy in LevelController.LevelSpawner.Enemies) {
				if (enemy && enemy.IsAlive) {
					enemy.OnDeath += OnDeath;
					_currentEnemyCount++;
				}
			}
			
			SetAmount(_currentEnemyCount);
		}

		private void OnDeath(ITargetable obj) {
			_currentEnemyCount--;
			if (_currentEnemyCount < 0) _currentEnemyCount = 0;
			SetAmount(_currentEnemyCount);
		}
		
		private void SetAmount(int amount) {
			_amountText.text = amount.ToString();
		}
	}
}