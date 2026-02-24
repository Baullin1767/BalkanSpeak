using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;
using BalkanSpeak.UI;
using BalkanSpeak.Topics;

namespace BalkanSpeak.Topics
{
    public sealed class TopicSelectionManager : MonoBehaviour
    {
        [SerializeField] private string registryResourcePath = "Topics/topic_registry";
        [SerializeField] private string title = "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0442\u0435\u043C\u0443";
        [SerializeField] private string confirmButtonText = "\u041F\u043E\u0434\u0442\u0432\u0435\u0440\u0434\u0438\u0442\u044C";
        [SerializeField] private Color toggleOnColor = new Color(0.22f, 0.52f, 0.28f, 1f);
        [SerializeField] private Color toggleOffColor = new Color(0.17f, 0.38f, 0.56f, 1f);

        private TopicRegistry registry;
        private readonly List<TopicToggle> toggles = new List<TopicToggle>();
        private Button confirmButton;
        private TextMeshProUGUI confirmButtonLabel;
        private bool initialized;

        public event Action OnTopicsConfirmed;

        private void Start()
        {
            InitializeModule();
        }

        public void InitializeModule()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            EnsureEventSystemExists();
            LoadRegistry();

            bool hasUi = TryBindExistingUi();
            if (!hasUi)
            {
                ClearManagedUi();
                BuildUi();
            }

            BindUiEvents();
            UpdateStartButtonState();
        }

        public void ResetModule()
        {
            for (int i = 0; i < toggles.Count; i++)
            {
                toggles[i].IsSelected = false;
                UpdateToggleVisual(toggles[i]);
            }

            UpdateStartButtonState();
        }

        private void LoadRegistry()
        {
            registry = Resources.Load<TopicRegistry>(registryResourcePath);
            if (registry == null)
            {
                Debug.LogWarning($"[TopicSelection] Registry not found at '{registryResourcePath}'.");
            }
        }

        private bool TryBindExistingUi()
        {
            confirmButton = FindComponentInChildrenByName<Button>(transform, "TopicConfirmButton");
            if (confirmButton == null)
            {
                confirmButton = FindComponentInChildrenByName<Button>(transform, "TopicStartButton");
            }

            return confirmButton != null;
        }

        private void BuildUi()
        {
            TMP_FontAsset font = ResolveDefaultFont();

            GameObject canvasObject = CreateUiObject("TopicSelectionCanvas", transform);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            MobileUiLayout.ConfigureCanvasScaler(scaler);

            canvasObject.AddComponent<GraphicRaycaster>();
            StretchRect(canvasObject.GetComponent<RectTransform>());

            GameObject panelObject = CreateUiObject("TopicSelectionPanel", canvasObject.transform);
            RectTransform panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.10f, 0.10f);
            panelRect.anchorMax = new Vector2(0.90f, 0.90f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            MobileUiLayout.AttachSafeArea(panelObject, 12f, 12f, 12f, 12f);

            Image panelBackground = panelObject.AddComponent<Image>();
            panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.94f);

            VerticalLayoutGroup panelLayout = panelObject.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(24, 24, 24, 24);
            panelLayout.spacing = 16f;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandHeight = false;

            CreateTextElement("TopicSelectionTitle", panelObject.transform, title, font, 40, TextAnchor.MiddleCenter, Color.white, 80f);

            GameObject scrollArea = CreateUiObject("TopicScrollArea", panelObject.transform);
            LayoutElement scrollLayout = scrollArea.AddComponent<LayoutElement>();
            scrollLayout.flexibleHeight = 1f;
            scrollLayout.minHeight = 300f;

            Image scrollBackground = scrollArea.AddComponent<Image>();
            scrollBackground.color = new Color(0.09f, 0.15f, 0.24f, 0.6f);

            ScrollRect scrollRect = scrollArea.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            GameObject viewport = CreateUiObject("Viewport", scrollArea.transform);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            StretchRect(viewportRect);
            Image viewportMask = viewport.AddComponent<Image>();
            viewportMask.color = Color.white;
            Mask mask = viewport.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject content = CreateUiObject("Content", viewport.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(16, 16, 16, 16);
            contentLayout.spacing = 12f;
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;

            if (registry != null)
            {
                for (int i = 0; i < registry.Topics.Count; i++)
                {
                    TopicEntry topic = registry.Topics[i];
                    CreateTopicToggle(content.transform, font, topic, i);
                }
            }

            GameObject confirmButtonObj = CreateUiObject("TopicConfirmButton", panelObject.transform);
            Image startBg = confirmButtonObj.AddComponent<Image>();
            startBg.color = new Color(0.22f, 0.52f, 0.28f, 1f);
            confirmButton = confirmButtonObj.AddComponent<Button>();
            confirmButton.targetGraphic = startBg;
            LayoutElement startBtnLayout = confirmButtonObj.AddComponent<LayoutElement>();
            startBtnLayout.preferredHeight = 150f;
            startBtnLayout.minHeight = 72f;

            confirmButtonLabel = CreateTextObject("Label", confirmButtonObj.transform, confirmButtonText, font, 45, TextAnchor.MiddleCenter);
            confirmButtonLabel.color = Color.white;
            StretchRect(confirmButtonLabel.rectTransform);

            confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        private void CreateTopicToggle(Transform parent, TMP_FontAsset font, TopicEntry topic, int index)
        {
            GameObject buttonObj = CreateUiObject($"TopicToggle_{topic.Id}", parent);
            Image background = buttonObj.AddComponent<Image>();
            background.color = toggleOffColor;

            Button button = buttonObj.AddComponent<Button>();
            button.targetGraphic = background;

            LayoutElement layout = buttonObj.AddComponent<LayoutElement>();
            layout.preferredHeight = 160f;
            layout.minHeight = 80f;

            TextMeshProUGUI label = CreateTextObject("Label", buttonObj.transform, topic.NameRussian, font, 55, TextAnchor.MiddleCenter);
            label.color = Color.white;
            StretchRect(label.rectTransform);

            TopicToggle toggle = new TopicToggle(topic, button, background, label);
            toggles.Add(toggle);

            int capturedIndex = index;
            button.onClick.AddListener(() => OnToggleClicked(capturedIndex));
        }

        private void OnToggleClicked(int index)
        {
            if (index < 0 || index >= toggles.Count)
            {
                return;
            }

            TopicToggle toggle = toggles[index];
            toggle.IsSelected = !toggle.IsSelected;
            UpdateToggleVisual(toggle);
            UpdateStartButtonState();
        }

        private void UpdateToggleVisual(TopicToggle toggle)
        {
            if (toggle.Background != null)
            {
                toggle.Background.color = toggle.IsSelected ? toggleOnColor : toggleOffColor;
            }
        }

        private void UpdateStartButtonState()
        {
            bool anySelected = false;
            for (int i = 0; i < toggles.Count; i++)
            {
                if (toggles[i].IsSelected)
                {
                    anySelected = true;
                    break;
                }
            }

            if (confirmButton != null)
            {
                confirmButton.interactable = anySelected;
            }
        }

        private void BindUiEvents()
        {
            if (confirmButton == null)
            {
                return;
            }

            confirmButton.onClick.RemoveListener(OnConfirmClicked);
            confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        private void OnConfirmClicked()
        {
            List<TopicEntry> selected = new List<TopicEntry>();
            for (int i = 0; i < toggles.Count; i++)
            {
                if (toggles[i].IsSelected)
                {
                    selected.Add(toggles[i].Topic);
                }
            }

            TopicSelectionState.SetSelection(selected);
            OnTopicsConfirmed?.Invoke();
        }

        private void CreateTextElement(
            string objectName,
            Transform parent,
            string content,
            TMP_FontAsset font,
            int fontSize,
            TextAnchor alignment,
            Color color,
            float preferredHeight)
        {
            TextMeshProUGUI text = CreateTextObject(objectName, parent, content, font, fontSize, alignment);
            text.color = color;
            LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = preferredHeight;
        }

        private static TextMeshProUGUI CreateTextObject(
            string objectName,
            Transform parent,
            string content,
            TMP_FontAsset font,
            int fontSize,
            TextAnchor alignment)
        {
            GameObject textObject = CreateUiObject(objectName, parent);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = ConvertAlignment(alignment);
            text.text = content;
            text.richText = false;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private void ClearManagedUi()
        {
            Transform existingCanvas = transform.Find("TopicSelectionCanvas");
            if (existingCanvas == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(existingCanvas.gameObject);
            }
            else
            {
                DestroyImmediate(existingCanvas.gameObject);
            }
        }

        private static void EnsureEventSystemExists()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Type inputSystemModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModuleType != null)
            {
                eventSystemObject.AddComponent(inputSystemModuleType);
                return;
            }

            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        private static TextAlignmentOptions ConvertAlignment(TextAnchor alignment)
        {
            switch (alignment)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }

        private static TMP_FontAsset ResolveDefaultFont()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font != null)
            {
                return font;
            }

            return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            return gameObject;
        }

        private static void StretchRect(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private static T FindComponentInChildrenByName<T>(Transform root, string objectName) where T : Component
        {
            if (root == null || string.IsNullOrWhiteSpace(objectName))
            {
                return null;
            }

            Transform target = FindChildRecursive(root, objectName);
            return target == null ? null : target.GetComponent<T>();
        }

        private static Transform FindChildRecursive(Transform root, string objectName)
        {
            if (root.name == objectName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                Transform nested = FindChildRecursive(child, objectName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private sealed class TopicToggle
        {
            public TopicToggle(TopicEntry topic, Button button, Image background, TextMeshProUGUI label)
            {
                Topic = topic;
                Button = button;
                Background = background;
                Label = label;
                IsSelected = false;
            }

            public TopicEntry Topic { get; }
            public Button Button { get; }
            public Image Background { get; }
            public TextMeshProUGUI Label { get; }
            public bool IsSelected { get; set; }
        }
    }
}
