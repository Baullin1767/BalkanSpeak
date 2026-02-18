using UnityEngine;
using UnityEngine.UI;

namespace BalkanSpeak.UI
{
    public static class MobileUiLayout
    {
        public static void ConfigureCanvasScaler(CanvasScaler scaler)
        {
            if (scaler == null)
            {
                return;
            }

            bool isPortrait = Screen.height >= Screen.width;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.referenceResolution = isPortrait ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = isPortrait ? 0f : 1f;
        }

        public static void AttachSafeArea(GameObject target, float left, float right, float top, float bottom)
        {
            if (target == null)
            {
                return;
            }

            MobileSafeArea safeArea = target.GetComponent<MobileSafeArea>();
            if (safeArea == null)
            {
                safeArea = target.AddComponent<MobileSafeArea>();
            }

            safeArea.leftPadding = left;
            safeArea.rightPadding = right;
            safeArea.topPadding = top;
            safeArea.bottomPadding = bottom;
        }

        public static Vector4 GetSafeAreaInsets()
        {
            Rect safeArea = Screen.safeArea;
            float left = safeArea.xMin;
            float right = Mathf.Max(0f, Screen.width - safeArea.xMax);
            float bottom = safeArea.yMin;
            float top = Mathf.Max(0f, Screen.height - safeArea.yMax);
            return new Vector4(left, bottom, right, top);
        }
    }

    [RequireComponent(typeof(RectTransform))]
    public sealed class MobileSafeArea : MonoBehaviour
    {
        public float leftPadding;
        public float rightPadding;
        public float topPadding;
        public float bottomPadding;

        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (safeArea != lastSafeArea || screenSize != lastScreenSize)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            Rect safeArea = Screen.safeArea;
            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);

            Vector2 min = safeArea.position;
            Vector2 max = safeArea.position + safeArea.size;
            min.x /= width;
            min.y /= height;
            max.x /= width;
            max.y /= height;

            rectTransform.anchorMin = min;
            rectTransform.anchorMax = max;
            rectTransform.offsetMin = new Vector2(leftPadding, bottomPadding);
            rectTransform.offsetMax = new Vector2(-rightPadding, -topPadding);

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
