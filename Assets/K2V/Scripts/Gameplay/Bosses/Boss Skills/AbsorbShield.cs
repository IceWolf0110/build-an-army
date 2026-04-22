using Sirenix.OdinInspector;
using UnityEngine;
using Watermelon.K2V.Scripts.Gameplay.Skills;

namespace Gameplay.Bosses.Boss_Skills {
	/// <summary>
	/// Shield skill: boss becomes immune to all damage until the shield HP is depleted.
	/// Players must destroy the shield first before they can damage the boss.
	/// </summary>
	public class AbsorbShield : SkillAbstract, IShieldBehaviour, ISkillActivationCondition {

		[Sirenix.OdinInspector.BoxGroup("Shield Config")]
		[SerializeField, Tooltip("Total HP of the shield before it breaks")]
		private float _shieldMaxHP = 300f;

		[Sirenix.OdinInspector.BoxGroup("Shield Config")]
		[SerializeField, Tooltip("Optional GameObject spawned as the shield visual (parented to the boss)")]
		private GameObject _shieldVisualPrefab;

		[Sirenix.OdinInspector.BoxGroup("Shield Config")]
		[SerializeField, Tooltip("Local position offset of the shield visual relative to the boss")]
		private Vector3 _shieldLocalOffset = Vector3.zero;

		[Sirenix.OdinInspector.BoxGroup("Shield Config")]
		[SerializeField, Tooltip("Local scale of the spawned shield visual")]
		private Vector3 _shieldLocalScale = Vector3.one;

		[Sirenix.OdinInspector.BoxGroup("Shield Config")]
		[SerializeField, Range(0.05f, 1f), Tooltip("Shield can be used each time boss HP drops by this ratio of max HP")]
		private float _hpStepRatio = 0.1f;

		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly]
		private float _currentShieldHP;

		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly]
		private float _nextTriggerHealthRatio = 0.9f;

		private GameObject _spawnedShieldVisual;
		private BossBehaviour _boss;
		private bool _isTriggerInitialized;


		protected override void SetupLogic(ISkillBearer oldSkillBearer, ISkillBearer newSkillBearer) {
			// Shield does not use the shoot event; no subscription needed.
			_boss = newSkillBearer as BossBehaviour;
		}

		public override bool RequiredBearerType(ISkillBearer bearer) {
			return bearer is BossBehaviour;
		}

		public bool CanActivate(ISkillBearer bearer) {
			if (bearer is not BossBehaviour boss) return false;

			float maxHealth = boss.MaxHealth;
			if (maxHealth <= 0f) return false;

			if (!_isTriggerInitialized) {
				_nextTriggerHealthRatio = Mathf.Clamp01(1f - _hpStepRatio);
				_isTriggerInitialized = true;
			}

			float triggerHealth = maxHealth * _nextTriggerHealthRatio;
			return boss.CurrentHealth <= triggerHealth;
		}

		protected override void ActivateSkillLogic() {
			if (SkillBearer is not BossBehaviour boss) return;

			if (_isTriggerInitialized) {
				_nextTriggerHealthRatio = Mathf.Max(0f, _nextTriggerHealthRatio - _hpStepRatio);
			}

			_boss = boss;
			_currentShieldHP = _shieldMaxHP;

			// Register this skill as the active shield so BossBehaviour.Damaged() routes through us.
			boss.activeShield = this;

			// Spawn visual parented to boss
			if (_shieldVisualPrefab != null) {
				_spawnedShieldVisual = Instantiate(_shieldVisualPrefab, boss.transform);
				Transform shieldTransform = _spawnedShieldVisual.transform;
				shieldTransform.localPosition = _shieldLocalOffset;
				shieldTransform.localRotation = Quaternion.identity;
				shieldTransform.localScale = _shieldLocalScale;
			}

			Debug.Log($"[AbsorbShield] Shield activated. HP = {_shieldMaxHP}");
		}

		protected override void DeactivateSkillLogic() {
			RemoveShield();
		}

		// IShieldBehaviour 

		public float AbsorbDamage(GameObject source, float damage) {
			if (_currentShieldHP <= 0f) {
				// Shield already broken; let damage through.
				return damage;
			}

			_currentShieldHP -= damage;

			if (_currentShieldHP <= 0f) {
				float overflow = -_currentShieldHP; // damage that exceeded remaining shield HP
				_currentShieldHP = 0f;
				BreakShield();
				// Return the overflow so the boss still takes the remaining hit
				return overflow;
			}

			// Fully absorbed
			return 0f;
		}

		//  Internal 

		private void BreakShield() {
			Debug.Log("[AbsorbShield] Shield broken!");

			RemoveShield();

			// Tell the skill system this skill is done so the boss cycles to the next skill.
			DeactivateSkill();
		}

		private void RemoveShield() {
			if (_boss != null && _boss.activeShield == (IShieldBehaviour)this) {
				_boss.activeShield = null;
			}

			if (_spawnedShieldVisual != null) {
				Destroy(_spawnedShieldVisual);
				_spawnedShieldVisual = null;
			}
		}
	}
}