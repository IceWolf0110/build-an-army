using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Watermelon.K2V.Scripts.Gameplay.Skills {
	public class SkillFactory : MonoBehaviour {
		[BoxGroup("Ref"), SerializeField] private SkillContainer _skillContainer;
		
		// Assume that all SkillAbstract is a prefab, spawn a prefab to use it
		// Enable and disable it when needed
		[BoxGroup("Runtime"), ShowInInspector] private Dictionary<int, SkillAbstract> _skillPool;

		/// <summary>
		/// Instantiate a Skill at index. If index lower than 0 => then instantiate random skill
		/// </summary>
		/// <param name="bearer">The bearer to use the skill</param>
		/// <param name="index">The index of the skill in the SkillContainer, can be negative for randomness</param>
		/// <returns></returns>
		public SkillAbstract InstantiateSkill(ISkillBearer bearer, int index, Func<SkillAbstract, bool> onSkillValidate) {
			// Checks if the skill is already instantiated
			_skillPool ??= new Dictionary<int, SkillAbstract>();
			if (_skillPool.TryGetValue(index, out var skillToCast)) {
				// Reuse the cached skill
				return skillToCast;
			}

			// Try getting the skill in the container
			SkillAbstract skillPrefab = index < 0 ?
				_skillContainer.GetSkillRandom(out index, onSkillValidate) :
				_skillContainer.GetSkill(index, onSkillValidate);
			if (!skillPrefab) return null;
			
			// Checks if the skill can be used by the bearer
			if (!skillPrefab.RequiredBearerType(bearer)) return null;
			
			// Instantiate, parent to null and cache it to the pool
			skillToCast = Instantiate(skillPrefab, Vector3.zero, Quaternion.identity);
			_skillPool[index] = skillToCast;
			
			return skillToCast;
		}
		
		public SkillAbstract UseSkill(ISkillBearer bearer, int index) {
			var skillToCast = InstantiateSkill(bearer, index, null);
			if (!skillToCast) return null;
			
			skillToCast.SetSkillBearer(bearer);
			skillToCast.gameObject.SetActive(true);
			skillToCast.ActivateSkill();
			
			return skillToCast;
		}
		
		public SkillAbstract UseSkillRandom(ISkillBearer bearer) {
			int totalSkills = _skillContainer != null ? _skillContainer.SkillCount : 0;
			if (totalSkills <= 0) return null;

			var triedIndexes = new HashSet<SkillAbstract>();
			while (triedIndexes.Count < totalSkills) {
				var skillToCast = InstantiateSkill(bearer, -1, ValidateSkill);
				if (!skillToCast) continue;
				if (!triedIndexes.Add(skillToCast)) continue;

				if (skillToCast is ISkillActivationCondition conditionalSkill && !conditionalSkill.CanActivate(bearer)) {
					continue;
				}

				skillToCast.SetSkillBearer(bearer);
				skillToCast.gameObject.SetActive(true);
				skillToCast.ActivateSkill();
				return skillToCast;
			}

			return null;

			bool ValidateSkill(SkillAbstract skill) {
				return !triedIndexes.Contains(skill);
			}
		}
	}
}