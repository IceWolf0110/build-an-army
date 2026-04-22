using System;
using UnityEngine;

namespace Watermelon {
	/// <summary>
	/// AddOn for the enemy
	/// This will be spawned alongside with the EnemyBehaviour
	/// This will be the child of the EnemyBehaviour's Transform
	/// </summary>
	public abstract class EnemyAddOn : MonoBehaviour {
		public EnemyBehavior EnemyBehavior { get; private set; }

		public void Init(EnemyBehavior enemyBehavior) {
			EnemyBehavior = enemyBehavior;
			AddOnInitBehaviour();
		}
		
		protected abstract void AddOnInitBehaviour();
	}
}