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

}
