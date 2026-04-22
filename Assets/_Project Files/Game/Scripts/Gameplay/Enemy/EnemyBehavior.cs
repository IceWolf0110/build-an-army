using System;
using System.Collections;
using System.Collections.Generic;
using HuynnPvp;
using Tundayne;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Watermelon
{
    public class EnemyBehavior : OppositeMover, ITargetable, ILevelInitable, IClearable, IWeaponPlacementReceiver
    {
        private static readonly int MOVEMENT_SPEED_FLOAT_HASH = Animator.StringToHash("Movement Speed");

        [SerializeField] Animator animator;

        [SerializeField] CharacterGraphicsBehavior characterGraphicsBehavior;
        [SerializeField] Collider enemyCollider;

        [SerializeField] Transform gunHolder;

        [SerializeField] EnemyAnimationCallbackHandler enemyAnimationCallbackHandler;

        [SerializeField] ParticleSystem hitParticle;
        [SerializeField] Renderer enemyRenderer;

        [SerializeField] List<WeaponPlacementData> weaponPlacementData;
        public List<WeaponPlacementData> WeaponPlacementData => weaponPlacementData;

        [SerializeField] private bool useDefaultMovementBehaviour = true;
        public bool UseDefaultMovementBehaviour { get => useDefaultMovementBehaviour; set => useDefaultMovementBehaviour = value; }

        public EnemyLevelData LevelData { get; private set; }

        public GameObject GameObject => gameObject;
        public Transform GunHolder => gunHolder;

        public HealthBehavior Health { get; private set; }

        private float _calculatedDamage;
        // public float Damage { get; private set; }
        
        public float Damage => !LevelData.StatCopyPlayer ? _calculatedDamage :
            PlayerBehavior.Instance && PlayerBehavior.Instance.FirstCharacter
            ? PlayerBehavior.Instance.FirstCharacter.Damage
            : 5f;
        
        public bool IsAlive => Health.CurrentHealth > 0f;

        private GunBehavior gunBehavior;

        private Coroutine shootingCoroutine;

        private TweenCase overlayCase;
        private TweenCase disablingCase;

        private FloatingTextBehavior floatingText;
        private float lastTimeFloatingText;
        private float flyingDamage;

        public void Init(AbstractLevelData data)
        {
            LevelData = (EnemyLevelData)data;

            if (LevelData == null)
            {
                Debug.LogError("You are trying to init EnemyBehavior with the wrong data!");

                return;
            }

            Health = GetComponent<HealthBehavior>();
            Health.Initialise(LevelData.Health);

            Health.ShowOnChange = true;
            Health.HideOnFull = true;

            _calculatedDamage = LevelData.DamageRandomPoint != 0f ? Random.Range(LevelData.Damage, LevelData.DamageRandomPoint) : LevelData.Damage;
            _calculatedDamage *= LevelController.CurrentEnemyStatsMultiplier.damage;

            transform.position = LevelData.Position;
            transform.rotation = Quaternion.Euler(0, 180, 0);

            RegisterMovement();

            LoadGun();

            StopShooting();

            enemyAnimationCallbackHandler.Init(this);

            disablingCase.KillActive();

            characterGraphicsBehavior.Init();

            enemyCollider.enabled = true;

            if (LevelData.AdditionalAddOns is { Count: > 0 }) {
                foreach (var addOn in LevelData.AdditionalAddOns) {
                    var newAddOn = Instantiate(addOn, transform);
                    newAddOn.Init(this);
                }
            }
        }

        public void recalculateHealth(int index = 0){
          
            bool isWin = (GameManager.Instant && GameManager.setupWL);
            if(isWin)
                return;

            float fireRate =  PlayerBehavior.Instance && PlayerBehavior.Instance.FirstCharacter
                        ? PlayerBehavior.Instance.FirstCharacter.FireRate : LevelData.FireRate;
            float damage = PlayerBehavior.Instance && PlayerBehavior.Instance.FirstCharacter
                        ? PlayerBehavior.Instance.FirstCharacter.Damage : LevelData.Damage;

            Health.Initialise( isWin ? LevelData.Health: damage * (60 * fireRate) * (0.3f * (index+1)) );
            
        }

        private void LoadGun()
        {
            string gunId = LevelData.GunId;
            if(gunId == "none")
            {
                characterGraphicsBehavior.SetShootingPose(null);

                return;
            }

            gunBehavior = LevelController.SkinsManager.GetGun(gunId);

            if (gunBehavior != null)
            {
                gunBehavior.transform.SetParent(gunHolder);
                gunBehavior.SetHolder(transform);

                bool placedWeapon = false;
                for (int i = 0; i < weaponPlacementData.Count; i++)
                {
                    WeaponPlacementData placementData = weaponPlacementData[i];

                    if (placementData.WeaponId == gunBehavior.GunData.Id)
                    {
                        TransferWeaponData(placementData.WeaponId, gunBehavior.transform);

                        placedWeapon = true;
                        break;
                    }
                }

                if (!placedWeapon)
                {
                    gunBehavior.transform.localPosition = Vector3.zero;
                    gunBehavior.transform.localRotation = Quaternion.identity;
                    gunBehavior.transform.localScale = Vector3.one;
                }

                float extendRange = LevelData.ExtenedRange ? Random.Range(2,4) : 0;
                var modifier = new StatModifier(OperationType.Plus, extendRange);
                gunBehavior.RecalculateBulletRange(new List<StatModifier>(){modifier}, 0.1f);

                characterGraphicsBehavior.SetShootingPose(gunBehavior.GunData.PoseAnimation);
            }
            else
            {
                characterGraphicsBehavior.SetShootingPose(null);
            }
        }

        private IEnumerator ShootingCoroutine() {
            float fireRate = 3f;
            if (!LevelData.StatCopyPlayer ) {
                fireRate = LevelData.FireRateRandomPoint != 0f
                    ? Random.Range(LevelData.FireRate, LevelData.FireRateRandomPoint)
                    : LevelData.FireRate;
                fireRate *= LevelController.CurrentEnemyStatsMultiplier.fireRate;
            }
            
            while (true)
            {
                if (GameController.IsGameplayActive)
                {
                    characterGraphicsBehavior.PlayShootingImpactAnimation();
                    
                    if (gunBehavior != null) gunBehavior.Shoot(Damage, false);
                }

                if (LevelData.StatCopyPlayer) {
                    fireRate = PlayerBehavior.Instance && PlayerBehavior.Instance.FirstCharacter
                        ? PlayerBehavior.Instance.FirstCharacter.FireRate
                        : 3f;
                }
                
                yield return new WaitForSeconds(1 / fireRate);
            }
        }

        public override void SetMoveSpeed(bool isMoving, float moveSpeed)
        {
            base.SetMoveSpeed(isMoving, moveSpeed);

            animator.SetFloat(MOVEMENT_SPEED_FLOAT_HASH, isMoving ? 1 : 0);
        }

        protected override void FixedUpdateMove() {
            if (useDefaultMovementBehaviour) {
                base.FixedUpdateMove();
            }
        }

        public event Action<ITargetable> OnDeath;
        public GameObject GetGameObject() => gameObject;

        public void GetHit(float damage, Vector3 hitPoint, float gunModifier)
        {
            Health.Subtract(damage);

            if (hitParticle != null) hitParticle.Play();

            if (Health.IsDepleted)
            {
                Die();
            }
            else
            {
                if (!overlayCase.ExistsAndActive())
                {
                    overlayCase = enemyRenderer.material.DOColor(Shader.PropertyToID("_EmissionColor"), Color.red, 0.15f).SetCustomEasing(Ease.GetCustomEasingFunction("Reversable Bounce")).OnComplete(() => enemyRenderer.material.SetColor(Shader.PropertyToID("_EmissionColor"), Color.clear));
                }

                FloatDamageText(damage);

                characterGraphicsBehavior.PlayShootingImpactAnimation();
            }
        }

        private void Die()
        {
            if (LevelData.DropType != DropableItemType.None)
            {
                for (int i = 0; i < LevelData.DropItemsCount; i++)
                {
                    Drop.DropItem(new DropData() { amount = (int)LevelData.DropItemValue, currencyType = LevelData.DropCurrencyType, dropType = LevelData.DropType }, transform.position, Vector3.zero, DropFallingStyle.Default);
                }
            }

            RemoveMover();

            StopShooting();

            characterGraphicsBehavior.PlayDyingAnimation();
            characterGraphicsBehavior.DoDeathOverlayColor();

            var direction = -transform.forward * 3f;
            disablingCase = transform.DOMove(transform.position + direction, 2f).SetEasing(Ease.Type.QuintOut).OnComplete(Clear);

            enemyCollider.enabled = false;

            AudioController.PlaySound(AudioController.AudioClips.screams.GetRandomItem());
            Haptic.Play(Haptic.HAPTIC_LIGHT);

            NetworkingPeer.Instant.EmmitEvent("enemyDie","{}");
            
            OnDeath?.Invoke(this);
        }

        private void FloatDamageText(float damage)
        {
            if (floatingText != null && Time.time - lastTimeFloatingText < 0.3f)
            {
                flyingDamage += damage;

                string damageText = $"-{Mathf.RoundToInt(flyingDamage * 10f) / 10f}";
                floatingText.SetText(damageText);
            }
            else
            {
                flyingDamage = damage;

                string damageText = $"-{Mathf.RoundToInt(flyingDamage * 10f) / 10f}";
                floatingText = FloatingTextController.SpawnFloatingText("Damage", damageText, transform.position.AddToY(2f), Quaternion.identity, 1.0f, Color.red) as FloatingTextBehavior;
            }

            lastTimeFloatingText = Time.time;
        }

        public void Clear()
        {
            RemoveMover();
            StopShooting();

            if(this != null)
            {
                if (gameObject != null)
                    gameObject.SetActive(false);

                if (gunBehavior != null)
                {
                    gunBehavior.transform.SetParent(PoolManager.DefaultContainer);
                    gunBehavior.gameObject.SetActive(false);
                    gunBehavior = null;
                }

                if (enemyCollider != null)
                    enemyCollider.enabled = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gunBehavior == null) return;
            if (other.GetComponent<TargetDetector>() != null)
            {
                StartShooting();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (gunBehavior == null) return;
            if (other.GetComponent<TargetDetector>() != null)
            {
                StopShooting();
            }
        }

        public void Shoot()
        {
            if (gunBehavior != null) gunBehavior.Shoot(Damage, false);
        }

        public void StartShooting()
        {
            if (shootingCoroutine == null)
            {
                shootingCoroutine = StartCoroutine(ShootingCoroutine());
            }
        }

        public void StopShooting()
        {
            if (this == null) return;

            if (shootingCoroutine != null)
            {
                StopCoroutine(shootingCoroutine);

                shootingCoroutine = null;
            }
        }

        #region Weapon Placement

        public void TransferWeaponData(string weaponId, Transform weaponTransform)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();

            for (int i = 0; i < weaponPlacementData.Count; i++)
            {
                WeaponPlacementData data = weaponPlacementData[i];
                if (data.WeaponId == weaponId)
                {
                    data.Apply(weaponTransform);

                    return;
                }
            }

            weaponPlacementData.Add(new WeaponPlacementData(weaponId, weaponTransform));
        }

        public void SetWeaponData(string weaponId, Transform weaponTransform)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();

            for (int i = 0; i < weaponPlacementData.Count; i++)
            {
                WeaponPlacementData data = weaponPlacementData[i];
                if (data.WeaponId == weaponId)
                {
                    data.SetData(weaponTransform);

                    return;
                }
            }

            weaponPlacementData.Add(new WeaponPlacementData(weaponId, weaponTransform));
        }

        public bool HasWeaponDataChanged(string weaponId, Transform weaponTransform)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();

            for (int i = 0; i < weaponPlacementData.Count; i++)
            {
                WeaponPlacementData data = weaponPlacementData[i];
                if (data.WeaponId == weaponId)
                {
                    return data.HasDataChanged(weaponTransform);
                }
            }

            return true;
        }

        public void CloneWeaponPlacementData(IWeaponPlacementReceiver other)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();
            weaponPlacementData.Clear();

            for (int i = 0; i < other.WeaponPlacementData.Count; i++)
            {
                weaponPlacementData.Add(other.WeaponPlacementData[i].Clone());
            }
        }

        #endregion
    }
}
