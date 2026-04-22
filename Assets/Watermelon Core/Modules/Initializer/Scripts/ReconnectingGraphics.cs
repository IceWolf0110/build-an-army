using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace Watermelon
{
    public class ReconnectingGraphics : MonoBehaviour
    {
        private const string DefaultMessage = "Reconnecting..";
        private static ReconnectingGraphics currentInstance;

        [SerializeField] TextMeshProUGUI reconnectingText;
        [SerializeField] Image backgroundImage;
        [SerializeField] CanvasScaler canvasScaler;
        [SerializeField] Camera reconnectingCamera;
        [SerializeField] bool useGameLoadingCallbacks = true;

        public static void Show(string message = DefaultMessage)
        {
            if (currentInstance == null)
                currentInstance = CreateRuntimeInstance();

            currentInstance.SetMessage(message);
        }

        public static void HideCurrent()
        {
            if (currentInstance == null)
                return;

            currentInstance.FadeAndDestroy();
            currentInstance = null;
        }

        private static ReconnectingGraphics CreateRuntimeInstance()
        {
            GameObject go = new GameObject("Reconnecting Graphics");

            GameObject cameraObject = new GameObject("Reconnecting Camera");
            cameraObject.transform.SetParent(go.transform);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.Depth;

            GameObject canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(go.transform);

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject backgroundObject = new GameObject("Background");
            RectTransform backgroundRectTransform = backgroundObject.AddComponent<RectTransform>();
            backgroundRectTransform.SetParent(canvasObject.transform);
            backgroundRectTransform.anchorMin = new Vector2(0, 0);
            backgroundRectTransform.anchorMax = new Vector2(1, 1);
            backgroundRectTransform.pivot = new Vector2(0.5f, 0.5f);
            backgroundRectTransform.anchoredPosition = Vector2.zero;
            backgroundRectTransform.sizeDelta = Vector2.zero;

            Image bgImage = backgroundObject.AddComponent<Image>();
            bgImage.color = new Color(0.5f, 0.6f, 1.0f, 1.0f);
            bgImage.raycastTarget = true;

            GameObject textObject = new GameObject("Text");
            RectTransform textRectTransform = textObject.AddComponent<RectTransform>();
            textRectTransform.SetParent(canvasObject.transform);
            textRectTransform.anchorMin = new Vector2(0, 0);
            textRectTransform.anchorMax = new Vector2(1, 0);
            textRectTransform.pivot = new Vector2(0.5f, 0);
            textRectTransform.anchoredPosition = Vector2.zero;
            textRectTransform.sizeDelta = new Vector2(0, 350);

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Converted;
            text.horizontalAlignment = HorizontalAlignmentOptions.Center;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.fontSize = 90;
            text.text = DefaultMessage;
            text.raycastTarget = false;

            ReconnectingGraphics graphics = go.AddComponent<ReconnectingGraphics>();
            graphics.reconnectingText = text;
            graphics.backgroundImage = bgImage;
            graphics.canvasScaler = scaler;
            graphics.reconnectingCamera = camera;
            graphics.useGameLoadingCallbacks = false;

            return graphics;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            if (canvasScaler != null)
                canvasScaler.MatchSize();

            SetMessage(DefaultMessage);
        }

        private void OnEnable()
        {
            if (!useGameLoadingCallbacks)
                return;

            GameLoading.OnLoading += OnReconnecting;
            GameLoading.OnLoadingFinished += OnReconnectingFinished;
        }

        private void OnDisable()
        {
            if (!useGameLoadingCallbacks)
                return;

            GameLoading.OnLoading -= OnReconnecting;
            GameLoading.OnLoadingFinished -= OnReconnectingFinished;
        }

        private void OnDestroy()
        {
            if (currentInstance == this)
                currentInstance = null;
        }

        private void OnReconnecting(float state, string message)
        {
            SetMessage(message);
        }

        private void OnReconnectingFinished()
        {
            FadeAndDestroy();
        }

        private void SetMessage(string message)
        {
            if (reconnectingText == null)
                return;

            reconnectingText.text = message;
        }

        private void FadeAndDestroy()
        {
            if (reconnectingText != null)
                reconnectingText.DOFade(0.0f, 0.6f, unscaledTime: true);

            if (backgroundImage == null)
            {
                Destroy(gameObject);
                return;
            }

            backgroundImage.DOFade(0.0f, 0.6f, unscaledTime: true).OnComplete(delegate
            {
                Destroy(gameObject);
            });
        }
    }
}
