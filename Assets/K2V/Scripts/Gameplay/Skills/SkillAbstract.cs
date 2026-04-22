using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;

namespace Watermelon.K2V.Scripts.Gameplay.Skills {
	public abstract class SkillAbstract : MonoBehaviour {
		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector] public ISkillBearer SkillBearer { get; private set; }
		
		public void SetSkillBearer(ISkillBearer bearer) {
			var oldSkillBearer = SkillBearer;
			SkillBearer = bearer;
			SetupLogic(oldSkillBearer, SkillBearer);
		}

		protected abstract void SetupLogic(ISkillBearer oldSkillBearer, ISkillBearer newSkillBearer);

		/// <summary>
		/// Required the class type of the bearer to use this skill.<br/>
		/// If the bearer is any type, just returns true.
		/// </summary>
		/// <returns>True if the bearer type is the one it needs</returns>
		public abstract bool RequiredBearerType(ISkillBearer bearer);


		public void ActivateSkill() {
			ActivateSkillLogic();
		}

		public void DeactivateSkill() {
			DeactivateSkillLogic();
			gameObject.SetActive(false);
		}
		
		protected abstract void ActivateSkillLogic();
		protected abstract void DeactivateSkillLogic();
	}
}