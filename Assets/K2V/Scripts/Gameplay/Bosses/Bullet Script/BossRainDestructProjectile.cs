using UnityEngine;

namespace Gameplay.Bosses {
    public class BossRainDestructProjectile : MonoBehaviour {
        [Header("Flight")]
        [SerializeField] private float _riseHeight = 8f;
        [SerializeField] private float _riseSpeed = 14f;
        [SerializeField] private float _fallSpeed = 18f;
        [SerializeField] private float _maxLifetime = 8f;

        [Header("Explosion")]
        [SerializeField] private float _damage = 12f;
        [SerializeField] private float _explosionRadius = 1.9f;
        [SerializeField] private ParticleSystem _impactParticlePrefab;
        [SerializeField] private float _impactParticleLifetime = 3f;
        [SerializeField] private bool _debugLog;

        [Header("Ground Snap")]
        [SerializeField] private bool _snapToGround = true;
        [SerializeField] private LayerMask _groundMask = ~0;
        [SerializeField] private float _groundRayHeight = 10f;
        [SerializeField] private float _groundRayDistance = 30f;

        private GameObject _source;
        private Vector3 _targetGroundPosition;
        private Vector3 _apexPosition;
        private float _spawnTime;
        private bool _isAlive;
        private FlightState _state;
        
        public bool IsAlive => _isAlive;

        private enum FlightState {
            Rising,
            Falling
        }

        public void Init(GameObject source, Vector3 spawnPosition, Vector3 targetPosition) {
            _source = source;

            transform.position = spawnPosition;
            _targetGroundPosition = GetGroundPosition(targetPosition);

            float baseApexY = Mathf.Max(spawnPosition.y, _targetGroundPosition.y);
            _apexPosition = new Vector3(spawnPosition.x, baseApexY + Mathf.Max(0.5f, _riseHeight), spawnPosition.z);

            _spawnTime = Time.time;
            _state = FlightState.Rising;
            _isAlive = true;
        }

        private void Update() {
            if (!_isAlive) {
                return;
            }

            if (Time.time - _spawnTime >= Mathf.Max(0.5f, _maxLifetime)) {
                Explode();
                return;
            }

            switch (_state) {
                case FlightState.Rising:
                    MoveTo(_apexPosition, _riseSpeed, FlightState.Falling);
                    break;
                case FlightState.Falling:
                    MoveTo(_targetGroundPosition, _fallSpeed, FlightState.Falling);
                    break;
            }
        }

        private void MoveTo(Vector3 destination, float speed, FlightState nextState) {
            Vector3 previousPosition = transform.position;
            transform.position = Vector3.MoveTowards(transform.position, destination, Mathf.Max(0.01f, speed) * Time.deltaTime);

            Vector3 direction = transform.position - previousPosition;
            if (direction.sqrMagnitude > 0.0001f) {
                transform.rotation = Quaternion.LookRotation(direction.normalized);
            }

            if (Vector3.SqrMagnitude(transform.position - destination) <= 0.0001f) {
                if (_state == FlightState.Rising) {
                    _state = nextState;
                    return;
                }

                Explode();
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
                Debug.Log($"[BossRainDestructProjectile] Exploded at {explodePosition}, playerHit={playerHit}");
            }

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

        private void OnDrawGizmos() {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _explosionRadius);
        }
    }
}