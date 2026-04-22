using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class UIWorldBossController : MonoBehaviour
    {
        public static UIWorldBossController Instance { get; private set; }

        [SerializeField] private TMP_Text warningLog;
        [SerializeField] private Animator warningAnimator;
        [SerializeField] private CanvasGroup warningRootCanvasGroup;
        [SerializeField] private CanvasGroup warningBackgroundCanvasGroup;
        [SerializeField] private CanvasGroup warningTextCanvasGroup;
        [SerializeField] private MonoBehaviour[] warningBackgroundScrollers;
        [SerializeField] private float defaultFadeDuration = 0.12f;
        [SerializeField] private string playTriggerName = "Play";
        [SerializeField] private float gameplayUnlockFallbackDuration = 6f;
        [SerializeField] private bool autoCreateWarningStripes = true;
        [SerializeField] private bool autoApplyStripeLayout = true;
        [SerializeField] private float stripeDistanceFromCenter = 40f;
        [SerializeField] private float stripeThickness = 34f;
        [SerializeField] private float stripeHorizontalOverscan = 140f;
        [SerializeField] private float stripeScrollSpeed = 120f;

        private const string TOP_STRIPE_NAME = "WarningStripeTop";
        private const string BOTTOM_STRIPE_NAME = "WarningStripeBottom";
        private static Texture2D stripeTexture;

        private Coroutine rootTweenRoutine;
        private Coroutine backgroundTweenRoutine;
        private Coroutine textTweenRoutine;
        private Coroutine unlockFallbackRoutine;
        private bool isAnimationFinished = false;

        private void Awake()
        {
            Instance = this;

            if (warningTextCanvasGroup == null && warningLog != null)
            {
                warningTextCanvasGroup = warningLog.GetComponent<CanvasGroup>();
                if (warningTextCanvasGroup == null)
                    warningTextCanvasGroup = warningLog.gameObject.AddComponent<CanvasGroup>();
            }

            if (warningRootCanvasGroup != null)
            {
                warningRootCanvasGroup.blocksRaycasts = false;
                warningRootCanvasGroup.interactable = false;
            }

            if (warningBackgroundCanvasGroup != null)
            {
                warningBackgroundCanvasGroup.blocksRaycasts = false;
                warningBackgroundCanvasGroup.interactable = false;
            }

            if (warningTextCanvasGroup != null)
            {
                warningTextCanvasGroup.blocksRaycasts = false;
                warningTextCanvasGroup.interactable = false;
            }

            if (autoCreateWarningStripes)
                EnsureWarningStripeObjects();

            if (autoApplyStripeLayout)
                ApplyWarningStripeLayout();

            ResetVisualState();

            // Subscribe to level load events to auto-play warning sequence when WorldBoss loads
            LevelController.OnLevelLoaded += OnLevelLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            LevelController.OnLevelLoaded -= OnLevelLoaded;
        }

        private void OnLevelLoaded(bool isWorldBoss)
        {
            if (isWorldBoss)
            {
                PlayWarningSequence();
            }
        }

        [ContextMenu("Apply Warning Stripe Layout")]
        private void ApplyWarningStripeLayout()
        {
            if (warningBackgroundScrollers == null || warningBackgroundScrollers.Length == 0)
                return;

            int positionedCount = 0;
            for (int i = 0; i < warningBackgroundScrollers.Length; i++)
            {
                MonoBehaviour scroller = warningBackgroundScrollers[i];
                if (scroller == null)
                    continue;

                RectTransform stripeRect = scroller.transform as RectTransform;
                if (stripeRect == null)
                    continue;

                stripeRect.anchorMin = new Vector2(0f, 0.5f);
                stripeRect.anchorMax = new Vector2(1f, 0.5f);
                stripeRect.pivot = new Vector2(0.5f, 0.5f);
                stripeRect.sizeDelta = new Vector2(stripeHorizontalOverscan * 2f, stripeThickness);

                float yOffset = 0f;
                if (positionedCount == 0)
                    yOffset = stripeDistanceFromCenter;
                else if (positionedCount == 1)
                    yOffset = -stripeDistanceFromCenter;

                stripeRect.anchoredPosition = new Vector2(0f, yOffset);
                positionedCount++;
            }
        }

        [ContextMenu("Create Warning Stripe Objects")]
        private void CreateWarningStripeObjects()
        {
            EnsureWarningStripeObjects(true);
            ApplyWarningStripeLayout();
        }

        public void PlayWarningSequence()
        {
            ResetVisualState();
            SetBackgroundScrollerState(true, true);
            GameController.IsGameplayActive = false;
            GameController.IsBattleStarted = false;
            isAnimationFinished = false;

            if (warningAnimator == null)
            {
                GameController.IsGameplayActive = true;
                GameController.IsBattleStarted = true;
                SetBackgroundScrollerState(false, true);
                return;
            }

            if (unlockFallbackRoutine != null)
                StopCoroutine(unlockFallbackRoutine);

            unlockFallbackRoutine = StartCoroutine(UnlockGameplayFallback());

            warningAnimator.ResetTrigger(playTriggerName);
            warningAnimator.SetTrigger(playTriggerName);
        }

        public void StopWarningSequence()
        {
            if (unlockFallbackRoutine != null)
            {
                StopCoroutine(unlockFallbackRoutine);
                unlockFallbackRoutine = null;
            }

            SetBackgroundScrollerState(false, true);
            GameController.IsGameplayActive = true;
            GameController.IsBattleStarted = true;
            ResetVisualState();
        }

        // Call this from the final Animation Event in WarningSequence clip.
        public void FinishWarningSequence()
        {
            isAnimationFinished = true;
        }

        public void SetWarningText(string message)
        {
            if (warningLog != null)
                warningLog.text = message;

            // Allow text-only event flow (without FadeText events).
            if (warningTextCanvasGroup != null)
                warningTextCanvasGroup.alpha = 1f;
        }

        public void FadeRoot(float targetAlpha)
        {
            StartAlphaTween(warningRootCanvasGroup, targetAlpha, ref rootTweenRoutine);
        }

        public void FadeBackground(float targetAlpha)
        {
            StartAlphaTween(warningBackgroundCanvasGroup, targetAlpha, ref backgroundTweenRoutine);
        }

        public void FadeText(float targetAlpha)
        {
            StartAlphaTween(warningTextCanvasGroup, targetAlpha, ref textTweenRoutine);
        }

        private void ResetVisualState()
        {
            if (warningLog != null)
                warningLog.text = string.Empty;

            SetCanvasAlpha(warningRootCanvasGroup, 0f);
            SetCanvasAlpha(warningBackgroundCanvasGroup, 0f);
            SetCanvasAlpha(warningTextCanvasGroup, 0f);
        }

        private void StartAlphaTween(CanvasGroup canvasGroup, float targetAlpha, ref Coroutine routine)
        {
            if (canvasGroup == null)
                return;

            if (routine != null)
                StopCoroutine(routine);

            routine = StartCoroutine(TweenCanvasAlpha(canvasGroup, targetAlpha, defaultFadeDuration));
        }

        private IEnumerator TweenCanvasAlpha(CanvasGroup canvasGroup, float targetAlpha, float duration)
        {
            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.01f, duration);

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
        }

        private static void SetCanvasAlpha(CanvasGroup canvasGroup, float alpha)
        {
            if (canvasGroup != null)
                canvasGroup.alpha = alpha;
        }

        private IEnumerator UnlockGameplayFallback()
        {
            float minimumDuration = Mathf.Max(0.5f, gameplayUnlockFallbackDuration);
            yield return new WaitForSecondsRealtime(minimumDuration);
            
            // Ensure animation has finished before unlocking
            while (!isAnimationFinished)
                yield return null;
            
            unlockFallbackRoutine = null;
            SetBackgroundScrollerState(false, true);
            Time.timeScale = 1f;  // Resume normal gameplay
            GameController.IsGameplayActive = true;
            GameController.IsBattleStarted = true;
        }

        private void SetBackgroundScrollerState(bool isPlaying, bool resetPosition)
        {
            if (warningBackgroundScrollers == null)
                return;

            for (int i = 0; i < warningBackgroundScrollers.Length; i++)
            {
                MonoBehaviour scroller = warningBackgroundScrollers[i];
                if (scroller == null)
                    continue;

                if (isPlaying)
                    scroller.SendMessage("Play", resetPosition, SendMessageOptions.DontRequireReceiver);
                else
                    scroller.SendMessage("Stop", resetPosition, SendMessageOptions.DontRequireReceiver);
            }
        }

        private void EnsureWarningStripeObjects(bool forceRecreate = false)
        {
            if (warningBackgroundCanvasGroup == null)
                return;

            RectTransform parentRect = warningBackgroundCanvasGroup.transform as RectTransform;
            if (parentRect == null)
                return;

            RectTransform topStripe = FindStripe(parentRect, TOP_STRIPE_NAME);
            RectTransform bottomStripe = FindStripe(parentRect, BOTTOM_STRIPE_NAME);

            if (forceRecreate)
            {
                if (topStripe != null)
                    DestroyImmediate(topStripe.gameObject);
                if (bottomStripe != null)
                    DestroyImmediate(bottomStripe.gameObject);

                topStripe = null;
                bottomStripe = null;
            }

            if (topStripe == null)
                topStripe = CreateStripeObject(parentRect, TOP_STRIPE_NAME, stripeScrollSpeed);

            if (bottomStripe == null)
                bottomStripe = CreateStripeObject(parentRect, BOTTOM_STRIPE_NAME, -stripeScrollSpeed);

            var scrollers = new List<MonoBehaviour>();

            if (topStripe != null)
            {
                var topScroller = topStripe.GetComponent<UIWarningStripeScroller>();
                if (topScroller != null)
                    scrollers.Add(topScroller);
            }

            if (bottomStripe != null)
            {
                var bottomScroller = bottomStripe.GetComponent<UIWarningStripeScroller>();
                if (bottomScroller != null)
                    scrollers.Add(bottomScroller);
            }

            warningBackgroundScrollers = scrollers.ToArray();
        }

        private static RectTransform FindStripe(RectTransform parent, string stripeName)
        {
            Transform child = parent.Find(stripeName);
            return child as RectTransform;
        }

        private RectTransform CreateStripeObject(RectTransform parent, string objectName, float speed)
        {
            GameObject stripeObject = new GameObject(objectName, typeof(RectTransform), typeof(RawImage), typeof(UIWarningStripeScroller));
            RectTransform rect = stripeObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);

            RawImage rawImage = stripeObject.GetComponent<RawImage>();
            rawImage.texture = GetOrCreateStripeTexture();
            rawImage.raycastTarget = false;
            rawImage.uvRect = new Rect(0f, 0f, 8f, 1f);

            UIWarningStripeScroller scroller = stripeObject.GetComponent<UIWarningStripeScroller>();
            scroller.SetTarget(rawImage, speed);

            return rect;
        }

        private static Texture2D GetOrCreateStripeTexture()
        {
            if (stripeTexture != null)
                return stripeTexture;

            const int width = 64;
            const int height = 16;
            stripeTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            stripeTexture.wrapMode = TextureWrapMode.Repeat;
            stripeTexture.filterMode = FilterMode.Bilinear;

            Color yellow = new Color(1f, 0.82f, 0.12f, 1f);
            Color black = new Color(0.08f, 0.08f, 0.08f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int stripe = ((x + y * 2) / 10) % 2;
                    stripeTexture.SetPixel(x, y, stripe == 0 ? yellow : black);
                }
            }

            stripeTexture.Apply();
            return stripeTexture;
        }
    }

    public class UIWarningStripeScroller : MonoBehaviour
    {
        [SerializeField] private RawImage targetImage;
        [SerializeField] private float speed = 120f;
        [SerializeField] private bool useUnscaledTime = true;

        private bool isPlaying;

        public void SetTarget(RawImage image, float scrollSpeed)
        {
            targetImage = image;
            speed = scrollSpeed;
        }

        private void Update()
        {
            if (!isPlaying || targetImage == null)
                return;

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            Rect uv = targetImage.uvRect;
            uv.x += speed * dt * 0.01f;
            targetImage.uvRect = uv;
        }

        public void Play(bool resetPosition)
        {
            if (targetImage == null)
                targetImage = GetComponent<RawImage>();

            if (targetImage == null)
                return;

            if (resetPosition)
            {
                Rect uv = targetImage.uvRect;
                uv.x = 0f;
                targetImage.uvRect = uv;
            }

            isPlaying = true;
        }

        public void Stop(bool resetPosition)
        {
            isPlaying = false;

            if (targetImage == null)
                return;

            if (resetPosition)
            {
                Rect uv = targetImage.uvRect;
                uv.x = 0f;
                targetImage.uvRect = uv;
            }
        }
    }
}
