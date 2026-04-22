using UnityEngine;
using Gameplay.Bosses;
using Gameplay.Interfaces;
using System.Collections.Generic;

namespace Watermelon
{
    public class BotCharacterBehavior : MonoBehaviour, IDamagable
    {
        [SerializeField] private CharacterGraphicsBehavior characterGraphicsBehavior;
        [SerializeField] private Transform gunHolder;
        [SerializeField] private bool hideHealthBar = true;

        [Header("Bot Patrol")]
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float reachThreshold = 0.05f;

        [Header("Bot Movement Feel")]
        [SerializeField, Range(0f, 1f)] private float centerBias = 0.7f;
        [SerializeField] private float centerHoldRadius = 0.4f;
        [SerializeField] private float smoothTransitionTime = 0.2f;

        [Header("Bot Dodge")]
        [SerializeField] private LayerMask threatLayerMask = ~0;
        [SerializeField] private float threatCheckRadius = 3.5f;
        [SerializeField] private float threatZRange = 2.5f;
        [SerializeField] private float dodgeDistance = 1.25f;
        [SerializeField] private float dodgeDuration = 0.35f;
        [SerializeField] private float dodgeSpeedMultiplier = 2f;

        [Header("Bot Shooting")]
        [SerializeField] private string gunId;
        [SerializeField] private bool autoShoot = true;
        [SerializeField] private float fireRate = 3f;

        private readonly Collider[] threatBuffer = new Collider[24];

        private bool moveToPointB = true;
        private bool isDodging;
        private float dodgeEndTime;
        private float dodgeTargetX;
        private float minX;
        private float maxX;
        private float centerX;
        private float currentTargetX;
        private float movementVelocityX;
        private float nextShootTime;
        private float nextGunLoadRetryTime;
        private float nextHurtAnimationTime;

        private GunBehavior gunBehavior;

        private void Start()
        {
            if (characterGraphicsBehavior != null)
                characterGraphicsBehavior.Init();

            HideHealthVisuals();

            LoadGun();
            UpdatePathBounds();
            currentTargetX = HasValidPath() ? maxX : 0;
        }

        public void SetPathPoints(Transform a, Transform b)
        {
            pointA = a;
            pointB = b;
            UpdatePathBounds();

            if (!HasValidPath())
                return;

            float distanceToA = Mathf.Abs(transform.position.x - minX);
            float distanceToB = Mathf.Abs(transform.position.x - maxX);
            moveToPointB = distanceToA <= distanceToB;
            currentTargetX = moveToPointB ? maxX : minX;
        }

        public void SetGun(string newGunId)
        {
            gunId = newGunId;
            LoadGun();
        }

        private void Update()
        {
            if (!GameController.IsGameplayActive)
                return;

            if (HasValidPath())
            {
                UpdatePathBounds();
                UpdateMovement();
            }
            UpdateShooting();
        }

        private void UpdateMovement()
        {
            if (TryGetDodgeDirection(out float dodgeDirection))
            {
                isDodging = true;
                dodgeEndTime = Time.time + Mathf.Max(0.05f, dodgeDuration);
                dodgeTargetX = Mathf.Clamp(transform.position.x + dodgeDirection * dodgeDistance, minX, maxX);
            }

            if (isDodging)
            {
                currentTargetX = dodgeTargetX;

                if (Time.time >= dodgeEndTime)
                    isDodging = false;
            }
            else
            {
                float patrolTargetX = moveToPointB ? maxX : minX;

                if (Mathf.Abs(transform.position.x - patrolTargetX) <= Mathf.Max(0.001f, reachThreshold))
                    moveToPointB = !moveToPointB;

                float centerTargetX = Mathf.Abs(transform.position.x - centerX) <= Mathf.Max(0.01f, centerHoldRadius)
                    ? centerX
                    : Mathf.Lerp(patrolTargetX, centerX, Mathf.Clamp01(centerBias));

                currentTargetX = Mathf.Clamp(centerTargetX, minX, maxX);
            }

            float speed = moveSpeed * (isDodging ? Mathf.Max(1f, dodgeSpeedMultiplier) : 1f);
            float currentX = transform.position.x;
            float smoothTime = isDodging ? smoothTransitionTime * 0.45f : smoothTransitionTime;
            float nextX = Mathf.SmoothDamp(currentX, currentTargetX, ref movementVelocityX, Mathf.Max(0.01f, smoothTime), Mathf.Max(0.1f, speed), Time.deltaTime);
            nextX = Mathf.Clamp(nextX, minX, maxX);

            Vector3 nextPosition = transform.position;
            nextPosition.x = nextX;
            transform.position = nextPosition;

            bool isMoving = Mathf.Abs(movementVelocityX) > 0.03f || Mathf.Abs(nextX - currentX) > 0.0001f;
            if (isMoving && characterGraphicsBehavior != null)
                characterGraphicsBehavior.EnableMovingAnimation();
            else if (!isMoving && characterGraphicsBehavior != null)
                characterGraphicsBehavior.DisableMovingAnimation();
        }

        private bool HasValidPath()
        {
            return pointA != null && pointB != null;
        }

        private void HideHealthVisuals()
        {
            if (!hideHealthBar)
                return;

            HealthbarBehaviour[] healthbars = GetComponentsInChildren<HealthbarBehaviour>(true);
            for (int i = 0; i < healthbars.Length; i++)
            {
                if (healthbars[i] != null)
                    healthbars[i].gameObject.SetActive(false);
            }
        }

        public void Damaged(GameObject source, float damage)
        {
            if (Time.time < nextHurtAnimationTime)
                return;

            nextHurtAnimationTime = Time.time + 0.12f;

            if (characterGraphicsBehavior != null)
            {
                characterGraphicsBehavior.DoRedOverlayColor();
            }
        }

        private void LoadGun()
        {
            if (string.IsNullOrEmpty(gunId) || gunHolder == null || LevelController.SkinsManager == null)
                return;

            if (gunBehavior != null)
            {
                Destroy(gunBehavior.gameObject);
                gunBehavior = null;
            }

            gunBehavior = LevelController.SkinsManager.GetGun(gunId);
            if (gunBehavior == null)
                return;

            gunBehavior.transform.SetParent(gunHolder);
            gunBehavior.transform.localPosition = Vector3.zero;
            gunBehavior.transform.localRotation = Quaternion.identity;
            gunBehavior.transform.localScale = Vector3.one;
            gunBehavior.SetHolder(gunHolder);
            gunBehavior.RecalculateBulletRange(new List<StatModifier>(), 0.1f);

            if (characterGraphicsBehavior != null)
                characterGraphicsBehavior.SetShootingPose(gunBehavior.GunData.PoseAnimation);
        }

        private void UpdateShooting()
        {
            if (!autoShoot)
                return;

            if (gunBehavior == null)
            {
                if (Time.time >= nextGunLoadRetryTime)
                {
                    nextGunLoadRetryTime = Time.time + 0.5f;
                    LoadGun();
                }

                return;
            }

            if (Time.time < nextShootTime)
                return;

            nextShootTime = Time.time + 1f / Mathf.Max(0.1f, fireRate);

            if (characterGraphicsBehavior != null)
                characterGraphicsBehavior.PlayShootingImpactAnimation();

            gunBehavior.Shoot(1f, true);
        }

        private void UpdatePathBounds()
        {
            if (!HasValidPath())
                return;

            minX = Mathf.Min(pointA.position.x, pointB.position.x);
            maxX = Mathf.Max(pointA.position.x, pointB.position.x);
            centerX = (minX + maxX) * 0.5f;
        }

        private bool TryGetDodgeDirection(out float dodgeDirection)
        {
            dodgeDirection = 0f;

            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                Mathf.Max(0.1f, threatCheckRadius),
                threatBuffer,
                threatLayerMask,
                QueryTriggerInteraction.Collide);

            float nearestSqrDistance = float.MaxValue;
            bool foundThreat = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider threatCollider = threatBuffer[i];
                if (threatCollider == null)
                    continue;

                Transform threatTransform = GetThreatTransform(threatCollider);
                if (threatTransform == null)
                    continue;

                Vector3 toThreat = threatTransform.position - transform.position;
                if (Mathf.Abs(toThreat.z) > threatZRange)
                    continue;

                float sqrDistance = toThreat.sqrMagnitude;
                if (sqrDistance >= nearestSqrDistance)
                    continue;

                nearestSqrDistance = sqrDistance;
                dodgeDirection = transform.position.x >= threatTransform.position.x ? 1f : -1f;
                foundThreat = true;
            }

            return foundThreat;
        }

        private static Transform GetThreatTransform(Collider threatCollider)
        {
            if (threatCollider.TryGetComponent(out BossBullet bossBullet))
                return bossBullet.transform;

            if (threatCollider.TryGetComponent(out BossRainDestructProjectile rainProjectile))
                return rainProjectile.transform;

            if (threatCollider.TryGetComponent(out BossTimedBounceBomb timedBomb))
                return timedBomb.transform;

            BossBullet parentBullet = threatCollider.GetComponentInParent<BossBullet>();
            if (parentBullet != null)
                return parentBullet.transform;

            BossRainDestructProjectile parentRainProjectile = threatCollider.GetComponentInParent<BossRainDestructProjectile>();
            if (parentRainProjectile != null)
                return parentRainProjectile.transform;

            BossTimedBounceBomb parentTimedBomb = threatCollider.GetComponentInParent<BossTimedBounceBomb>();
            if (parentTimedBomb != null)
                return parentTimedBomb.transform;

            return null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;

            if (pointA != null && pointB != null)
                Gizmos.DrawLine(new Vector3(pointA.position.x, transform.position.y, transform.position.z), new Vector3(pointB.position.x, transform.position.y, transform.position.z));

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, threatCheckRadius);
        }
#endif
    }
}
