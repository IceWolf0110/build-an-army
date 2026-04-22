using UnityEngine;
using TMPro;

namespace Gameplay.Bosses {
    public class BossTimedBounceBomb : MonoBehaviour {
        [Header("Movement")]
        [SerializeField] private float _travelTime = 2.4f;
        [SerializeField] private float _explodeDelayAtTarget = 3f;
        [SerializeField] private bool _randomizeExplodeDelayAtTarget = true;
        [SerializeField] private Vector2 _explodeDelayRandomRange = new Vector2(2f, 4f);
        [SerializeField] private float _arcHeight = 0.75f;
        [SerializeField] private float _hopFrequency = 1.8f;

        [Header("Explosion")]
        [SerializeField] private float _damage = 10f;
        [SerializeField] private float _explosionRadius = 2f;
        [SerializeField] private ParticleSystem _impactParticlePrefab;
        [SerializeField] private float _impactParticleLifetime = 3f;
        [SerializeField] private bool _debugLog;

        [Header("Countdown UI")]
        [SerializeField] private TMP_Text _countdownText;
        [SerializeField] private bool _countdownAsInteger = true;
        [SerializeField] private string _countdownFloatFormat = "0.0";
        [SerializeField] private Vector3 _countdownWorldOffset = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private bool _countdownBillboardToCamera = true;

        [Header("Ground Snap")]
        [SerializeField] private bool _snapToGround = true;
        [SerializeField] private LayerMask _groundMask = ~0;
        [SerializeField] private float _groundRayHeight = 10f;
        [SerializeField] private float _groundRayDistance = 30f;

        private GameObject _source;
        private Vector3 _startGroundPosition;
        private Vector3 _targetGroundPosition;
        private float _spawnTime;
        private float _arrivedTime;
        private float _explodeDelayAtTargetRuntime;
        private bool _isAlive;
        private bool _hasArrived;

        public void Init(GameObject source, Vector3 spawnPosition, Vector3 targetPosition) {
            _source = source;
            _startGroundPosition = GetGroundPosition(spawnPosition);
            _targetGroundPosition = GetGroundPosition(targetPosition);
            _spawnTime = Time.time;
            _arrivedTime = -1f;
            _explodeDelayAtTargetRuntime = GetExplodeDelayAtTargetRuntime();
            _isAlive = true;
            _hasArrived = false;

            transform.position = _startGroundPosition;
            Vector3 forward = _targetGroundPosition - _startGroundPosition;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f) {
                transform.rotation = Quaternion.LookRotation(forward.normalized);
            }

            SetCountdownVisible(true);
        }

        private void Update() {
            if (!_isAlive) {
                return;
            }

            if (_hasArrived) {
                transform.position = _targetGroundPosition;
                SetCountdownVisible(true);
                UpdateCountdownTransform();
                UpdateCountdownText(GetRemainingExplosionTime());

                if (Time.time - _arrivedTime >= Mathf.Max(0f, _explodeDelayAtTargetRuntime)) {
                    Explode();
                }

                return;
            }

            float duration = Mathf.Max(0.1f, _travelTime);
            float elapsed = Time.time - _spawnTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            Vector3 basePosition = Vector3.Lerp(_startGroundPosition, _targetGroundPosition, progress);
            basePosition = GetGroundPosition(basePosition);

            float hopT = (elapsed * Mathf.Max(0.1f, _hopFrequency)) % 1f;
            float bounce = 4f * hopT * (1f - hopT) * Mathf.Max(0f, _arcHeight);
            Vector3 newPosition = basePosition + Vector3.up * bounce;

            Vector3 delta = newPosition - transform.position;
            transform.position = newPosition;
            if (delta.sqrMagnitude > 0.0001f) {
                transform.rotation = Quaternion.LookRotation(delta.normalized);
            }

            UpdateCountdownTransform();
            UpdateCountdownText(GetRemainingExplosionTime());

            if (progress >= 1f) {
                _hasArrived = true;
                _arrivedTime = Time.time;
                _targetGroundPosition = GetGroundPosition(_targetGroundPosition);
                transform.position = _targetGroundPosition;
                SetCountdownVisible(true);
            }
        }

        private void Explode() {
            if (!_isAlive) {
                return;
            }

            _isAlive = false;
            Vector3 explodePosition = GetGroundPosition(transform.position);
            SpawnImpactParticle(explodePosition);

            bool playerHit = false;
            Collider[] colliders = Physics.OverlapSphere(explodePosition, Mathf.Max(0.1f, _explosionRadius));
            for (int i = 0; i < colliders.Length; i++) {
                Collider col = colliders[i];

                if (col.gameObject == _source) {
                    continue;
                }

                if (col.TryGetComponent(out Watermelon.CharacterBehavior playerCharacter)
                    || col.GetComponentInParent<Watermelon.CharacterBehavior>() != null) {
                    playerCharacter ??= col.GetComponentInParent<Watermelon.CharacterBehavior>();
                    if (playerCharacter != null) {
                        playerCharacter.TakeDamage(_damage, explodePosition);
                        playerHit = true;
                    }
                }

                if (col.TryGetComponent(out Watermelon.SquadShooter.CharacterBehaviour squadCharacter)
                    || col.GetComponentInParent<Watermelon.SquadShooter.CharacterBehaviour>() != null) {
                    squadCharacter ??= col.GetComponentInParent<Watermelon.SquadShooter.CharacterBehaviour>();
                    if (squadCharacter != null) {
                        squadCharacter.TakeDamage(_damage);
                        playerHit = true;
                    }
                }
            }

            if (_debugLog) {
                Debug.Log($"[BossTimedBounceBomb] Exploded at {explodePosition}, playerHit={playerHit}");
            }

            UpdateCountdownText(0f);
            SetCountdownVisible(false);

            Destroy(gameObject);
        }

        private void SpawnImpactParticle(Vector3 position) {
            if (_impactParticlePrefab == null) {
                return;
            }

            ParticleSystem impact = Instantiate(_impactParticlePrefab, position, Quaternion.identity);
            impact.Play();

            float lifeTime = Mathf.Max(0.1f, _impactParticleLifetime);
            var main = impact.main;
            if (!main.loop) {
                lifeTime = Mathf.Max(lifeTime, main.duration + main.startLifetime.constantMax);
            }

            Destroy(impact.gameObject, lifeTime);
        }

        private Vector3 GetGroundPosition(Vector3 position) {
            if (!_snapToGround) {
                return position;
            }

            Vector3 rayOrigin = position + Vector3.up * Mathf.Max(0.1f, _groundRayHeight);
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, Mathf.Max(0.1f, _groundRayDistance), _groundMask, QueryTriggerInteraction.Ignore)) {
                position.y = hit.point.y;
            }

            return position;
        }

        private float GetRemainingExplosionTime() {
            if (!_isAlive) {
                return 0f;
            }

            float travelDuration = Mathf.Max(0.1f, _travelTime);
            float explodeDelay = Mathf.Max(0f, _explodeDelayAtTargetRuntime);

            if (_hasArrived) {
                float stayElapsed = Mathf.Max(0f, Time.time - _arrivedTime);
                return Mathf.Max(0f, explodeDelay - stayElapsed);
            }

            float travelElapsed = Mathf.Max(0f, Time.time - _spawnTime);
            float travelRemaining = Mathf.Max(0f, travelDuration - travelElapsed);
            return travelRemaining + explodeDelay;
        }

        private float GetExplodeDelayAtTargetRuntime() {
            if (!_randomizeExplodeDelayAtTarget) {
                return Mathf.Max(0f, _explodeDelayAtTarget);
            }

            float min = _explodeDelayRandomRange.x;
            float max = _explodeDelayRandomRange.y;
            if (max < min) {
                float temp = min;
                min = max;
                max = temp;
            }

            return Mathf.Max(0f, Random.Range(min, max));
        }

        private void UpdateCountdownText(float remainingTime) {
            if (_countdownText == null) {
                return;
            }

            remainingTime = Mathf.Max(0f, remainingTime);
            if (_countdownAsInteger) {
                _countdownText.text = Mathf.CeilToInt(remainingTime).ToString();
                return;
            }

            _countdownText.text = remainingTime.ToString(_countdownFloatFormat);
        }

        private void SetCountdownVisible(bool visible) {
            if (_countdownText == null) {
                return;
            }

            if (_countdownText.gameObject.activeSelf != visible) {
                _countdownText.gameObject.SetActive(visible);
            }
        }

        private void UpdateCountdownTransform() {
            if (_countdownText == null) {
                return;
            }

            Transform countdownTransform = _countdownText.transform;
            countdownTransform.position = transform.position + _countdownWorldOffset;

            if (!_countdownBillboardToCamera) {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) {
                return;
            }

            Transform camTransform = cam.transform;
            countdownTransform.rotation = Quaternion.LookRotation(camTransform.forward, camTransform.up);
        }
    }
}