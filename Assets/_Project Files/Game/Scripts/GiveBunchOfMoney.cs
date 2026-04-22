using System;
using UnityEngine;

namespace Watermelon {
	public class GiveBunchOfMoney : MonoBehaviour {
		private void Start() {
			CurrencyController.Add(CurrencyType.BAA, 10000);
			Destroy(gameObject);
		}
	}
}