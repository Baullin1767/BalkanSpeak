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
        [SerializeField] private string categoryTitle = "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u043A\u0430\u0442\u0435\u0433\u043E\u0440\u0438\u044E";
        [SerializeField] private string topicTitle = "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0442\u0435\u043C\u0443";
        [SerializeField] private string confirmButtonText = "\u041F\u043E\u0434\u0442\u0432\u0435\u0440\u0434\u0438\u0442\u044C";
        [SerializeField] private string backToCategoriesText = "\u2190 \u041A \u043A\u0430\u0442\u0435\u0433\u043E\u0440\u0438\u044F\u043C";
        [SerializeField] private Color toggleOnColor = new Color(0.22f, 0.52f, 0.28f, 1f);
        [SerializeField] private Color toggleOffColor = new Color(0.17f, 0.38f, 0.56f, 1f);
        [SerializeField] private Color toggleLockedColor = new Color(0.18f, 0.20f, 0.23f, 0.85f);
        [SerializeField] private Color everydayCategoryColor = new Color(0.17f, 0.38f, 0.56f, 1f);
        [SerializeField] private Color podologyCategoryColor = new Color(0.22f, 0.52f, 0.28f, 1f);

        private TopicRegistry registry;
        private readonly List<TopicToggle> toggles = new List<TopicToggle>();
        private Button confirmButton;
        private TextMeshProUGUI confirmButtonLabel;
        private TextMeshProUGUI progressHint;
        private TextMeshProUGUI titleLabel;
        private Transform contentRoot;
        private ScrollRect topicScrollRect;
        private Button backToCategoriesButton;
        private TopicCategory? activeCategory;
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
            TopicProgressService.ProgressChanged -= OnProgressChanged;
            TopicProgressService.ProgressChanged += OnProgressChanged;
            UpdateStartButtonState();
        }

        private void OnDestroy()
        {
            TopicProgressService.ProgressChanged -= OnProgressChanged;
        }

        public void ResetModule()
        {
            ShowCategorySelection();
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

            titleLabel = CreateTextObject(
                "TopicSelectionTitle",
                panelObject.transform,
                categoryTitle,
                font,
                40,
                TextAnchor.MiddleCenter);
            titleLabel.color = Color.white;
            LayoutElement titleLayout = titleLabel.gameObject.AddComponent<LayoutElement>();
            titleLayout.preferredHeight = 80f;

            progressHint = CreateTextObject(
                "TopicProgressHint",
                panelObject.transform,
                "\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u0432\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0440\u0430\u0437\u0434\u0435\u043B \u043B\u0435\u043A\u0441\u0438\u043A\u0438.",
                font,
                24,
                TextAnchor.MiddleCenter);
            progressHint.color = new Color(0.82f, 0.9f, 1f, 1f);
            LayoutElement progressHintLayout = progressHint.gameObject.AddComponent<LayoutElement>();
            progressHintLayout.preferredHeight = 72f;

            GameObject scrollArea = CreateUiObject("TopicScrollArea", panelObject.transform);
            LayoutElement scrollLayout = scrollArea.AddComponent<LayoutElement>();
            scrollLayout.flexibleHeight = 1f;
            scrollLayout.minHeight = 300f;

            Image scrollBackground = scrollArea.AddComponent<Image>();
            scrollBackground.color = new Color(0.09f, 0.15f, 0.24f, 0.6f);

            topicScrollRect = scrollArea.AddComponent<ScrollRect>();
            topicScrollRect.horizontal = false;
            topicScrollRect.vertical = true;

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

            topicScrollRect.viewport = viewportRect;
            topicScrollRect.content = contentRect;
            contentRoot = content.transform;

            GameObject backButtonObj = CreateUiObject("BackToCategoriesButton", panelObject.transform);
            Image backBackground = backButtonObj.AddComponent<Image>();
            backBackground.color = new Color(0.14f, 0.25f, 0.38f, 1f);
            backToCategoriesButton = backButtonObj.AddComponent<Button>();
            backToCategoriesButton.targetGraphic = backBackground;
            LayoutElement backLayout = backButtonObj.AddComponent<LayoutElement>();
            backLayout.preferredHeight = 92f;
            backLayout.minHeight = 64f;
            TextMeshProUGUI backLabel = CreateTextObject(
                "Label",
                backButtonObj.transform,
                backToCategoriesText,
                font,
                34,
                TextAnchor.MiddleCenter);
            backLabel.color = Color.white;
            StretchRect(backLabel.rectTransform);
            backToCategoriesButton.onClick.AddListener(ShowCategorySelection);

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
            ShowCategorySelection();
        }

        private void ShowCategorySelection()
        {
            activeCategory = null;
            toggles.Clear();
            ClearContent();

            if (titleLabel != null)
            {
                titleLabel.text = categoryTitle;
            }

            SetProgressHint("\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u0432\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0440\u0430\u0437\u0434\u0435\u043B \u043B\u0435\u043A\u0441\u0438\u043A\u0438.");
            SetActive(backToCategoriesButton, false);
            SetActive(confirmButton, false);

            if (registry == null || contentRoot == null)
            {
                return;
            }

            TMP_FontAsset font = ResolveDefaultFont();
            CreateCategoryButton(TopicCategory.Everyday, font);
            CreateCategoryButton(TopicCategory.Podology, font);
            ResetScrollPosition();
        }

        private void CreateCategoryButton(TopicCategory category, TMP_FontAsset font)
        {
            List<TopicEntry> categoryTopics = registry.GetTopics(category);
            if (categoryTopics.Count == 0)
            {
                return;
            }

            int unlockedCount = 0;
            int completedCount = 0;
            for (int i = 0; i < categoryTopics.Count; i++)
            {
                if (TopicProgressService.IsUnlocked(categoryTopics[i]))
                {
                    unlockedCount++;
                }

                if (TopicProgressService.IsCompleted(categoryTopics[i]))
                {
                    completedCount++;
                }
            }

            GameObject buttonObject = CreateUiObject($"TopicCategory_{category}", contentRoot);
            Image background = buttonObject.AddComponent<Image>();
            background.color = category == TopicCategory.Podology
                ? podologyCategoryColor
                : everydayCategoryColor;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;
            LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 220f;
            layout.minHeight = 150f;

            string categoryName = TopicEntry.GetCategoryNameRussian(category);
            string summary = category == TopicCategory.Podology
                ? $"\u041E\u0442\u043A\u0440\u044B\u0442\u043E {unlockedCount} \u0438\u0437 {categoryTopics.Count}  \u2022  \u041F\u0440\u043E\u0439\u0434\u0435\u043D\u043E {completedCount}"
                : $"\u0422\u0435\u043C: {categoryTopics.Count}";
            TextMeshProUGUI label = CreateTextObject(
                "Label",
                buttonObject.transform,
                $"{categoryName}\n<size=65%>{summary}</size>",
                font,
                42,
                TextAnchor.MiddleCenter);
            label.color = Color.white;
            label.richText = true;
            StretchRect(label.rectTransform);

            button.onClick.AddListener(() => ShowTopicSelection(category));
        }

        private void ShowTopicSelection(TopicCategory category)
        {
            activeCategory = category;
            toggles.Clear();
            ClearContent();

            if (titleLabel != null)
            {
                titleLabel.text = topicTitle;
            }

            SetProgressHint(
                $"\u041A\u0430\u0442\u0435\u0433\u043E\u0440\u0438\u044F: {TopicEntry.GetCategoryNameRussian(category)}. \u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0442\u0435\u043C\u0443.");
            SetActive(backToCategoriesButton, true);
            SetActive(confirmButton, true);

            if (registry == null || contentRoot == null)
            {
                UpdateStartButtonState();
                return;
            }

            TMP_FontAsset font = ResolveDefaultFont();
            List<TopicEntry> categoryTopics = registry.GetTopics(category);
            for (int i = 0; i < categoryTopics.Count; i++)
            {
                CreateTopicToggle(contentRoot, font, categoryTopics[i]);
            }

            ResetScrollPosition();
            UpdateStartButtonState();
        }

        private void CreateTopicToggle(Transform parent, TMP_FontAsset font, TopicEntry topic)
        {
            GameObject buttonObj = CreateUiObject($"TopicToggle_{topic.Id}", parent);
            Image background = buttonObj.AddComponent<Image>();
            background.color = toggleOffColor;

            Button button = buttonObj.AddComponent<Button>();
            button.targetGraphic = background;

            LayoutElement layout = buttonObj.AddComponent<LayoutElement>();
            layout.preferredHeight = 160f;
            layout.minHeight = 80f;

            TextMeshProUGUI label = CreateTextObject("Label", buttonObj.transform, topic.NameRussian, font, 44, TextAnchor.MiddleCenter);
            label.color = Color.white;
            label.richText = true;
            StretchRect(label.rectTransform);

            TopicToggle toggle = new TopicToggle(topic, button, background, label);
            toggles.Add(toggle);
            toggle.IsUnlocked = TopicProgressService.IsUnlocked(topic);
            UpdateToggleVisual(toggle);

            int capturedIndex = toggles.Count - 1;
            button.onClick.AddListener(() => OnToggleClicked(capturedIndex));
        }

        private void OnToggleClicked(int index)
        {
            if (index < 0 || index >= toggles.Count)
            {
                return;
            }

            TopicToggle toggle = toggles[index];
            if (!toggle.IsUnlocked)
            {
                SetProgressHint(
                    $"\u0422\u0435\u043C\u0430 \u00AB{toggle.Topic.NameRussian}\u00BB \u043F\u043E\u043A\u0430 \u0437\u0430\u043A\u0440\u044B\u0442\u0430. \u0417\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u0435 \u043F\u0440\u0435\u0434\u044B\u0434\u0443\u0449\u0438\u0439 \u0434\u0435\u043D\u044C.");
                return;
            }

            toggle.IsSelected = !toggle.IsSelected;
            UpdateToggleVisual(toggle);
            UpdateStartButtonState();
        }

        private void UpdateToggleVisual(TopicToggle toggle)
        {
            if (!toggle.IsUnlocked)
            {
                toggle.IsSelected = false;
                if (toggle.Background != null)
                {
                    toggle.Background.color = toggleLockedColor;
                }

                if (toggle.Button != null)
                {
                    toggle.Button.interactable = false;
                }

                if (toggle.Label != null)
                {
                    toggle.Label.color = new Color(0.68f, 0.7f, 0.74f, 1f);
                    toggle.Label.text =
                        $"\uD83D\uDD12 {toggle.Topic.NameRussian}\n<size=70%>\u0417\u0430\u043A\u0440\u044B\u0442\u043E: \u0437\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u0435 \u043F\u0440\u0435\u0434\u044B\u0434\u0443\u0449\u0438\u0439 \u0434\u0435\u043D\u044C</size>";
                }

                return;
            }

            if (toggle.Button != null)
            {
                toggle.Button.interactable = true;
            }

            if (toggle.Background != null)
            {
                toggle.Background.color = toggle.IsSelected ? toggleOnColor : toggleOffColor;
            }

            if (toggle.Label != null)
            {
                toggle.Label.color = Color.white;
                toggle.Label.text = TopicProgressService.IsCompleted(toggle.Topic)
                    ? $"\u2713 {toggle.Topic.NameRussian}"
                    : toggle.Topic.NameRussian;
            }
        }

        private void UpdateStartButtonState()
        {
            if (!activeCategory.HasValue)
            {
                if (confirmButton != null)
                {
                    confirmButton.interactable = false;
                }

                return;
            }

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

            if (anySelected)
            {
                SetProgressHint("\u0412\u044B\u0431\u043E\u0440 \u0433\u043E\u0442\u043E\u0432. \u041D\u0430\u0436\u043C\u0438\u0442\u0435 \u00AB\u041F\u043E\u0434\u0442\u0432\u0435\u0440\u0434\u0438\u0442\u044C\u00BB.");
            }
            else
            {
                SetProgressHint("\u0417\u0430\u043A\u0440\u044B\u0442\u044B\u0435 \u0434\u043D\u0438 \u043E\u0442\u043A\u0440\u044B\u0432\u0430\u044E\u0442\u0441\u044F \u043F\u043E \u043E\u0434\u043D\u043E\u043C\u0443 \u043F\u043E\u0441\u043B\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0438\u044F \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E\u0433\u043E \u0434\u043D\u044F.");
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
            if (!activeCategory.HasValue)
            {
                SetProgressHint("\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u0432\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u043A\u0430\u0442\u0435\u0433\u043E\u0440\u0438\u044E.");
                return;
            }

            List<TopicEntry> selected = new List<TopicEntry>();
            for (int i = 0; i < toggles.Count; i++)
            {
                if (toggles[i].IsSelected)
                {
                    selected.Add(toggles[i].Topic);
                }
            }

            TopicSelectionState.SetSelection(selected);
            if (!TopicSelectionState.HasSelection)
            {
                SetProgressHint("\u041D\u0435 \u0443\u0434\u0430\u043B\u043E\u0441\u044C \u043F\u043E\u0434\u0442\u0432\u0435\u0440\u0434\u0438\u0442\u044C \u0432\u044B\u0431\u043E\u0440. \u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u043E\u0442\u043A\u0440\u044B\u0442\u0443\u044E \u0442\u0435\u043C\u0443.");
                UpdateStartButtonState();
                return;
            }

            OnTopicsConfirmed?.Invoke();
        }

        private void OnProgressChanged()
        {
            if (!activeCategory.HasValue)
            {
                ShowCategorySelection();
                return;
            }

            for (int i = 0; i < toggles.Count; i++)
            {
                toggles[i].IsUnlocked = TopicProgressService.IsUnlocked(toggles[i].Topic);
                UpdateToggleVisual(toggles[i]);
            }

            UpdateStartButtonState();
            SetProgressHint("\u041F\u0440\u043E\u0433\u0440\u0435\u0441\u0441 \u0441\u043E\u0445\u0440\u0430\u043D\u0451\u043D. \u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0434\u0435\u043D\u044C \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D.");
        }

        private void SetProgressHint(string message)
        {
            if (progressHint != null)
            {
                progressHint.text = message;
            }
        }

        private void ClearContent()
        {
            if (contentRoot == null)
            {
                return;
            }

            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                GameObject child = contentRoot.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void ResetScrollPosition()
        {
            Canvas.ForceUpdateCanvases();
            RectTransform contentRect = contentRoot as RectTransform;
            if (contentRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            }

            Canvas.ForceUpdateCanvases();
            if (topicScrollRect != null)
            {
                topicScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private static void SetActive(Component component, bool active)
        {
            if (component != null)
            {
                component.gameObject.SetActive(active);
            }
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
                IsUnlocked = true;
            }

            public TopicEntry Topic { get; }
            public Button Button { get; }
            public Image Background { get; }
            public TextMeshProUGUI Label { get; }
            public bool IsSelected { get; set; }
            public bool IsUnlocked { get; set; }
        }
    }
}
