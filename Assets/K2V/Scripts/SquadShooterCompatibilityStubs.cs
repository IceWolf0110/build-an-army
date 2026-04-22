// Squad Shooter compatibility stubs.
// These are minimal implementations to allow the K2V and Project Data scripts to
// compile. No actual gameplay logic is wired up here.

using System;
using UnityEngine;
using UnityEngine.Events;

// ─────────────────────────────────────────────────────────────────────────────
//  Gameplay.Entities
// ─────────────────────────────────────────────────────────────────────────────
namespace Gameplay.Entities
{
    /// <summary>Base entity MonoBehaviour with a damage event – used by BossBehaviour.</summary>
    public abstract class Entity : MonoBehaviour
    {
        public Action<GameObject, float> onDamaged;

        public virtual void Damaged(GameObject source, float damage)
        {
            onDamaged?.Invoke(source, damage);
        }
    }

}

    // ─────────────────────────────────────────────────────────────────────────────
    //  Gameplay.Bosses – shared interfaces
    // ─────────────────────────────────────────────────────────────────────────────
    namespace Gameplay.Bosses
    {
        /// <summary>Implement this to intercept and absorb damage directed at the boss.</summary>
        public interface IShieldBehaviour
        {
            /// <summary>
            /// Called when the boss would take damage. The shield absorbs it.
            /// Returns the damage that passes through (0 = fully absorbed).
            /// </summary>
            float AbsorbDamage(GameObject source, float damage);
        }
    }

// ─────────────────────────────────────────────────────────────────────────────
//  HuynnLib.BE
// ─────────────────────────────────────────────────────────────────────────────
namespace HuynnLib.BE
{
    [Serializable]
    public struct StateData
    {
        public float health;
        public float maxHealth;
    }
}

// ─────────────────────────────────────────────────────────────────────────────
//  Gameplay.Controllers  – player character singleton access
// ─────────────────────────────────────────────────────────────────────────────
namespace Gameplay.Controllers
{
    /// <summary>
    /// Stub singleton. Add this component to the player prefab so that
    /// BossBehaviour.ShootCoroutine can resolve the player's transform via GetBehaviour().
    /// </summary>
    public class CharacterBehaviour : MonoBehaviour
    {
        private static CharacterBehaviour _instance;

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static CharacterBehaviour GetBehaviour() => _instance;

        public void TakeDamage(float damage)
        {
            var health = GetComponent<Watermelon.HealthBehavior>();
            if (health != null) health.Subtract(damage);
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────────
//  Gameplay.Interfaces
// ─────────────────────────────────────────────────────────────────────────────
namespace Gameplay.Interfaces
{
    public interface IDamagable
    {
        void Damaged(GameObject source, float damage);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
//  Utilities – AnimatorParameter & Appearance base
// ─────────────────────────────────────────────────────────────────────────────
namespace Utilities
{
    [Serializable]
    public class AnimatorParameter
    {
        [SerializeField] private string _name;

        public AnimatorParameter() { }

        public AnimatorParameter(string name)
        {
            _name = name;
        }

        public void SetBool(Animator animator, bool value)
        {
            if (animator != null && !string.IsNullOrEmpty(_name))
                animator.SetBool(_name, value);
        }

        public void SetTrigger(Animator animator)
        {
            if (animator != null && !string.IsNullOrEmpty(_name))
                animator.SetTrigger(_name);
        }

        public void SetFloat(Animator animator, float value)
        {
            if (animator != null && !string.IsNullOrEmpty(_name))
                animator.SetFloat(_name, value);
        }

        public void SetInt(Animator animator, int value)
        {
            if (animator != null && !string.IsNullOrEmpty(_name))
                animator.SetInteger(_name, value);
        }
    }

    /// <summary>
    /// Base appearance class. RobotAppearance extends this.
    /// Place an Animator anywhere on the prefab hierarchy; it will be located automatically.
    /// </summary>
    public abstract class Appearance : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        public Renderer Renderer => _renderer;

        public Animator Animator { get; private set; }

        public UnityEvent<string> onSendMessage = new UnityEvent<string>();

        protected virtual void Awake()
        {
            Animator = GetComponent<Animator>()
                    ?? GetComponentInChildren<Animator>(true);
        }

        public virtual void SetShowAppearance(bool show)
        {
            gameObject.SetActive(show);
        }

        public virtual void SetEmissionColor(Color color)
        {
            if (_renderer == null) return;
            foreach (var mat in _renderer.materials)
            {
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", color);
            }
        }

        public virtual void SetBaseColor(Color color)
        {
            if (_renderer == null) return;
            foreach (var mat in _renderer.materials)
            {
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", color);
            }
        }

        // Animator events on appearance clips call this by name.
        public virtual void InvokeMessage(string message)
        {
            onSendMessage?.Invoke(message);
        }

        // Overload for animation events configured without a parameter.
        public virtual void InvokeMessage()
        {
            onSendMessage?.Invoke(string.Empty);
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────────
//  Watermelon.SquadShooter – Squad Shooter base types
// ─────────────────────────────────────────────────────────────────────────────
namespace Watermelon.SquadShooter
{
    public enum EnemyCallbackType
    {
        Shoot,
        Hit,
        Death
    }

    /// <summary>Abstract base for Squad Shooter enemy MonoBehaviours. WorldBossEnemyBehaviour inherits this.</summary>
    public abstract class BaseEnemyBehavior : MonoBehaviour
    {
        protected float currentHealth;
        protected Watermelon.EnemyData enemyData;
        protected float visionRange;

        protected virtual void Awake() { }

        public abstract void OnAnimatorCallback(EnemyCallbackType callbackType);
        public abstract void Attack();
        public abstract void Initialise();
        public abstract void TakeDamage(float damage, Vector3 projectilePosition, Vector3 projectileDirection);
        public abstract void SetEnemyData(Watermelon.EnemyData enemyData, bool isElite);
    }

    /// <summary>
    /// Stub player character component used by Squad Shooter bullet collision scripts.
    /// Add this to the player prefab alongside the real CharacterBehavior.
    /// </summary>
    public class CharacterBehaviour : MonoBehaviour
    {
        private static CharacterBehaviour _instance;

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static CharacterBehaviour GetBehaviour() => _instance;

        public CameraCase MainCameraCase { get; private set; } = new CameraCase();

        public void TakeDamage(float damage)
        {
            var health = GetComponent<Watermelon.HealthBehavior>();
            if (health != null) health.Subtract(damage);
        }
    }

    public class CameraCase
    {
        public void Shake(float duration, float strength, float fadeOut, float power)
        {
            // Wire up to the real camera shake system when ready.
        }
    }

    /// <summary>Stub physics layer constants matching this project's Layer Manager setup.</summary>
    public static class PhysicsHelper
    {
        public static readonly int LAYER_PLAYER   = LayerMask.NameToLayer("Player");
        public static readonly int LAYER_OBSTACLE = LayerMask.NameToLayer("Obstacle");
    }

    /// <summary>Stub boss-bomber enemy class referenced by BossBombBehaviour.</summary>
    public class BossBomberBehaviour : MonoBehaviour
    {
        public virtual void OnBombExploded(BossBombBehaviour bomb, bool playerHit) { }
    }
}
