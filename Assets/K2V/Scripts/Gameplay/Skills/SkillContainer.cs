using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Watermelon.K2V.Scripts.Gameplay.Skills {
	[CreateAssetMenu(menuName = "Watermelon K 2 V/Skill Container", fileName = "New Skill Container")]
	public class SkillContainer : ScriptableObject {
		[BoxGroup("Setup"), SerializeField] private List<SkillRate> _availableSkillPrefabs;

		public int SkillCount => _availableSkillPrefabs?.Count ?? 0;

		public SkillAbstract GetSkill(int index, Func<SkillAbstract, bool> onSkillValidate) {
			if (_availableSkillPrefabs == null || _availableSkillPrefabs.Count == 0) return null;

			if (index < 0) return ValidateSkill(_availableSkillPrefabs[0].skill);
			if (index >= _availableSkillPrefabs.Count) return ValidateSkill(_availableSkillPrefabs[^1].skill);
			return ValidateSkill(_availableSkillPrefabs[index].skill);

			SkillAbstract ValidateSkill(SkillAbstract skill) {
				return onSkillValidate != null && !onSkillValidate(skill) ? null : skill;
			}
		}

		public SkillAbstract GetSkillRandom(out int index, Func<SkillAbstract, bool> onSkillValidate) {
			if (_availableSkillPrefabs == null || _availableSkillPrefabs.Count == 0) {
				index = -1;
				return null;
			}

			float totalWeight = 0;
			foreach (var rate in _availableSkillPrefabs) {
				totalWeight += rate.spawnRate;
			}

			float randomNumber = Random.Range(0, totalWeight);

			float currentWeightSum = 0;
			for (var i = 0; i < _availableSkillPrefabs.Count; i++) {
				var item = _availableSkillPrefabs[i];
				currentWeightSum += item.spawnRate;

				if (randomNumber < currentWeightSum) {
					index = i;
					
					if (onSkillValidate != null && !onSkillValidate(item.skill)) {
						if (index == 0) index++;
						else index--;

						return _availableSkillPrefabs[index].skill;
					}
					
					return item.skill;
				}
			}

			// Fallback (should not be reached if logic is correct)
			index = 0;
			return _availableSkillPrefabs[0].skill;
		}
	}

	[System.Serializable]
	public struct SkillRate {
		public float spawnRate;
		public SkillAbstract skill;
	}
}