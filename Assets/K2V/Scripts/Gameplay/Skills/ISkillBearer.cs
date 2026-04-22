using System;
using UnityEngine;

namespace Watermelon.K2V.Scripts.Gameplay.Skills {
	public interface ISkillBearer {
		public GameObject GetGameObject();

		public Type GetBearerType() {
			return this.GetType();
		}
	}
}