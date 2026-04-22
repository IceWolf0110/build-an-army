using System;
using System.Collections;
using DG.Tweening;
using Gameplay.Appearances;
using Gameplay.Controllers;
using Gameplay.Entities;
using HuynnLib.BE;
using K2V.Scripts.SquadShooterExclusives;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using Watermelon;
using Watermelon.K2V.Scripts.Gameplay.Skills;
using Watermelon.SquadShooter;
using Ease = DG.Tweening.Ease;
using Random = UnityEngine.Random;

namespace Gameplay.Bosses {
	public class BossBehaviour : Entity, IHealth, ISkillBearer {
		public Action<BossBehaviour, Vector3> onStartShootAtPosition;
		
		/// <summary>When non-null, all incoming damage is routed through the shield first.</summary>
		public IShieldBehaviour activeShield;
		
		[Sirenix.OdinInspector.BoxGroup("Setup"), SerializeField] private SkillFactory _skillFactory;
		[Sirenix.OdinInspector.BoxGroup("Setup"), SerializeField] private ObjectAppearance _objectAppearance;
		[Sirenix.OdinInspector.BoxGroup("Setup"), SerializeField] private ParticleSystem _damagedVfx;
		[Sirenix.OdinInspector.BoxGroup("Setup"), SerializeField] private float _moveSpeed = 10f;
		[Sirenix.OdinInspector.BoxGroup("Setup"), SerializeField] private float _rotationSpeed = 100f;
		
		[Sirenix.OdinInspector.BoxGroup("Boss Skill Setup"), SerializeField] private float _skillDelay = 2f;
		[Sirenix.OdinInspector.BoxGroup("Boss Skill Setup"), SerializeField] private Transform _defaultShootPosition;
		[Sirenix.OdinInspector.BoxGroup("Bot Test Path"), SerializeField] private Transform _botPointA;
		[Sirenix.OdinInspector.BoxGroup("Bot Test Path"), SerializeField] private Transform _botPointB;
		
		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly] private RobotAppearance _robotAppearance;
		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly] private Vector3 _shootPosition;
		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly] private float _targetYAngle;
		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly] private Transform _shootTarget;
		[Sirenix.OdinInspector.BoxGroup("Runtime"), ShowInInspector, Sirenix.OdinInspector.ReadOnly] private SkillAbstract _lastUsedSkill;

		public UnityEvent<BossBullet> onShootBullet;

		public Transform BotPointA => _botPointA;
		public Transform BotPointB => _botPointB;

		StateData _currentStateData;
		WorldBossEnemyBehaviour _worldBossEnemyBehaviour;

		private RobotAppearance RobotAppearance
		{
			get
			{
				if (!_robotAppearance)
				{
					_robotAppearance = _objectAppearance.CurrentAppearance ? _objectAppearance.CurrentAppearance as RobotAppearance : null;
				}

				return _robotAppearance;
			}
		}

        public float CurrentHealth => _currentStateData.health;

        public float MaxHealth => _currentStateData.maxHealth;

        public void updateBossState(StateData stateData)
		{
			if(!_worldBossEnemyBehaviour) _worldBossEnemyBehaviour = GetComponent<WorldBossEnemyBehaviour>();
			_currentStateData = stateData;
			_worldBossEnemyBehaviour.updateHealth(_currentStateData.health);
			 
		}

		private void Update() {
			if (!GameController.IsGameplayActive || !GameController.IsBattleStarted) return;
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYAngle, 0f), _rotationSpeed * Time.deltaTime);
		}

		public void ChangeToNextSkillState() {
			if (_lastUsedSkill) _lastUsedSkill.DeactivateSkill();
			
			_lastUsedSkill = _skillFactory.UseSkillRandom(this);
		}

		public void SpawnAt(Vector3 position) {
			transform.position = position;
		}
		
		public void MoveTo(Vector3 position, float duration) {
			if (!GameController.IsGameplayActive || !GameController.IsBattleStarted) return;
			if (RobotAppearance) RobotAppearance.SetIsWalking(true);
			Vector3 lastPosition = transform.position;
			
			transform.DOKill();
			transform.DOMove(position, duration).SetSpeedBased().SetEase(Ease.Linear).OnUpdate(() => {
				Vector3 direction = (transform.position - lastPosition).normalized;
				Quaternion targetRotation = Quaternion.LookRotation(direction);
				_targetYAngle = targetRotation.eulerAngles.y;
			}).OnComplete(() => {
				if (RobotAppearance) RobotAppearance.SetIsWalking(false);
			});
		}

		public Vector3 GetSpawnBulletPosition() {
			Vector3 shootPosition =
				RobotAppearance && RobotAppearance.ShootPosition // Try getting from RobotAppearance
					? RobotAppearance.ShootPosition.position
					: _defaultShootPosition // Try getting from _defaultShootPosition
						? _defaultShootPosition.position
						: transform.position; // Get object transform if no available option
			return shootPosition;
		}

		public void DoBurstShootAtPlayer() {
			if (!GameController.IsGameplayActive || !GameController.IsBattleStarted) return;
			if (!_shootTarget) return;
			ShootAt(_shootTarget.position);
			
			transform.DOKill();
			if (RobotAppearance) RobotAppearance.SetIsWalking(false);
			if (RobotAppearance) RobotAppearance.SetShoot();
		}

		public void DoRainShootAtPlayer() {
			if (!GameController.IsGameplayActive || !GameController.IsBattleStarted) return;
			if (!_shootTarget) return;
			ShootAt(_shootTarget.position);
			
			transform.DOKill();
			if (RobotAppearance) RobotAppearance.SetIsWalking(false);
			if (RobotAppearance) RobotAppearance.SetShoot();
		}

		public void ShootAt(Vector3 position) {
			_shootPosition = position;
			
			Vector3 direction = (_shootPosition - transform.position).normalized;
			var rotation =  Quaternion.LookRotation(direction);
			_targetYAngle = rotation.eulerAngles.y;
		}

		/// <summary>
		/// Calling from Animator
		/// </summary>
		private void SpawnBullet() {
			if (!GameController.IsGameplayActive || !GameController.IsBattleStarted) return;
			onStartShootAtPosition?.Invoke(this, _shootPosition);
			
			// if (_bulletPrefab == null)
			// {
			// 	Debug.LogError("BossBehaviour: Bullet prefab is not assigned.");
			// 	return;
			// }
			//
			// Vector3 shootPosition = GetSpawnBulletPosition();
			//
			// PlayShootVfx();
			//
			// var bullet = Instantiate(_bulletPrefab, shootPosition, transform.rotation);
			// bullet.Setup(gameObject, shootPosition, transform.rotation, _shootPosition);
			// // bullet.Setup(gameObject, shootPosition, _shootPosition);
			//
			// onShootBullet?.Invoke(bullet);
		}

		public void PlayShootVfx() {
			if (RobotAppearance) RobotAppearance.PlayShootVfx();
		}

		public override void Damaged(GameObject source, float damage) {
			if (activeShield != null)
			{
				float remaining = activeShield.AbsorbDamage(source, damage);
				if (_damagedVfx && remaining > 0f) _damagedVfx.Play();
				if (remaining <= 0f) return;
				damage = remaining;
			}
			
			onDamaged?.Invoke(source, damage);
			if (_damagedVfx) _damagedVfx.Play();
		}

		public void SetShootTarget(Transform target) {
			_shootTarget = target;
		}

		private bool TryResolveShootTarget()
		{
			if (_shootTarget != null)
				return true;

			if (PlayerBehavior.Instance != null && PlayerBehavior.Instance.FirstCharacter != null)
			{
				_shootTarget = PlayerBehavior.Instance.FirstCharacter.transform;
				return true;
			}

			Gameplay.Controllers.CharacterBehaviour gameplayCharacter = Gameplay.Controllers.CharacterBehaviour.GetBehaviour();
			if (gameplayCharacter != null)
			{
				_shootTarget = gameplayCharacter.transform;
				return true;
			}

			Watermelon.SquadShooter.CharacterBehaviour squadCharacter = Watermelon.SquadShooter.CharacterBehaviour.GetBehaviour();
			if (squadCharacter != null)
			{
				_shootTarget = squadCharacter.transform;
				return true;
			}

			return false;
		}

		private void OnEnable() {
			StartCoroutine(ChangeBossSkillCoroutine());
		}

		private IEnumerator ChangeBossSkillCoroutine() {
			var skillDelay = new WaitForSeconds(_skillDelay);
			int currentShoot = 0;
			
			while (true) {
				if (!GameController.IsGameplayActive || !GameController.IsBattleStarted)
				{
					yield return null;
					continue;
				}

				while (!TryResolveShootTarget())
				{
					yield return null;
				}
				
				ChangeToNextSkillState();
				
				yield return skillDelay;
			}
		}

		public GameObject GetGameObject() {
			return gameObject;
		}
	}
}