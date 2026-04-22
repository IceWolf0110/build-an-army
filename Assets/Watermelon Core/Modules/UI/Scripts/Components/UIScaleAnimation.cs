using UnityEngine;

namespace Watermelon
{
    [System.Serializable]
    public class UIScaleAnimation
    {
        [SerializeField] Transform transform;
        public Transform Transform => transform;

        private TweenCase scaleTweenCase;

        public UIScaleAnimation(Transform transform)
        {
            this.transform = transform;
        }

        public UIScaleAnimation(GameObject gameObject) : this(gameObject.transform) { }
        public UIScaleAnimation(Component component) : this(component.transform) { }

        public void Show(float scaleMultiplier = 1.1f, float duration = 0.5f, float delay = 0f, bool immediately = false, SimpleCallback onCompleted = null)
        {
            if(transform == null)
            {
                Debug.LogError("Transform value cannot be null. Please ensure it is assigned in the Inspector or passed through the constructor.");
                if (onCompleted != null) onCompleted();
                return;
            }

            scaleTweenCase.KillActive();

            if (immediately)
            {
                transform.localScale = Vector3.one;
                if (onCompleted != null) onCompleted();
                return;
            }

            // RESET
            transform.localScale = Vector3.zero;
            scaleTweenCase = transform.DOPushScale(Vector3.one * scaleMultiplier, Vector3.one, duration * 0.64f, duration * 0.36f, Ease.Type.CubicOut, Ease.Type.CubicIn, delay);
            
            // WEBGL FIX: Pass the named delegate directly to avoid IL2CPP closure mutation
            if (onCompleted != null) 
            {
                scaleTweenCase.OnComplete(onCompleted);
            }
        }

        public void Hide(float scaleMultiplier = 1.1f, float duration = 0.5f, float delay = 0f, bool immediately = false, SimpleCallback onCompleted = null)
        {
            if (transform == null)
            {
                Debug.LogError("Transform value cannot be null. Please ensure it is assigned in the Inspector or passed through the constructor.");
                if (onCompleted != null) onCompleted();
                return;
            }

            scaleTweenCase.KillActive();

            if (immediately)
            {
                transform.localScale = Vector3.zero;
                if (onCompleted != null) onCompleted();
                return;
            }

            scaleTweenCase = transform.DOPushScale(Vector3.one * scaleMultiplier, Vector3.zero, duration * 0.36f, duration * 0.64f, Ease.Type.CubicOut, Ease.Type.CubicIn, delay);
            
            // WEBGL FIX: Direct delegate pass
            if (onCompleted != null) 
            {
                scaleTweenCase.OnComplete(onCompleted);
            }
        }

        public void Unload()
        {
            scaleTweenCase?.KillActive();
        }
    }
}