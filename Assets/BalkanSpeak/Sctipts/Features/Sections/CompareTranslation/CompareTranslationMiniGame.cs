using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;
using BalkanSpeak.UI;
using BalkanSpeak.Topics;
using BalkanSpeak.Archive;
namespace BalkanSpeak.CompareTranslation
{
    [Serializable]
    public sealed class CompareTranslationPairRecord
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string serbian = string.Empty;
        [SerializeField] private string russian = string.Empty;

        public string Id => id;
        public string Serbian => serbian;
        public string Russian => russian;

        public CompareTranslationPairRecord()
        {
        }

        public CompareTranslationPairRecord(string id, string serbian, string russian)
        {
            this.id = id ?? string.Empty;
            this.serbian = serbian ?? string.Empty;
            this.russian = russian ?? string.Empty;
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(serbian) && !string.IsNullOrWhiteSpace(russian);
        }
    }

    public sealed class CompareTranslationConfigLoader
    {
        private readonly string resourcePath;

        public CompareTranslationConfigLoader(string resourcePath)
        {
            this.resourcePath = string.IsNullOrWhiteSpace(resourcePath) ? "CompareTranslation/pairs" : resourcePath;
        }

        public List<CompareTranslationPairRecord> Load()
        {
            CompareTranslationConfig configAsset = Resources.Load<CompareTranslationConfig>(resourcePath);
            if (configAsset == null)
            {
                Debug.LogWarning($"[CompareTranslation] Config not found in Resources at path '{resourcePath}'.");
                return new List<CompareTranslationPairRecord>();
            }

            return Normalize(configAsset.Pairs);
        }

        public static List<CompareTranslationPairRecord> Normalize(IList<CompareTranslationPairRecord> sourcePairs)
        {
            List<CompareTranslationPairRecord> normalized = new List<CompareTranslationPairRecord>();
            if (sourcePairs == null)
            {
                return normalized;
            }

            for (int i = 0; i < sourcePairs.Count; i++)
            {
                CompareTranslationPairRecord source = sourcePairs[i];
                if (source == null || !source.IsValid())
                {
                    continue;
                }

                string id = string.IsNullOrWhiteSpace(source.Id)
                    ? ReviewItemKey.StableContentId(
                        "compare",
                        source.Serbian,
                        source.Russian)
                    : source.Id.Trim();

                normalized.Add(new CompareTranslationPairRecord(id, source.Serbian.Trim(), source.Russian.Trim()));
            }

            return normalized;
        }
    }

    public sealed class CompareTranslationMiniGame : MonoBehaviour
    {
        [SerializeField] private string configResourcePath = "CompareTranslation/pairs";
        [SerializeField] private string title = "Сравни перевод";
        [SerializeField] private Color defaultButtonColor = new Color(0.17f, 0.38f, 0.56f, 1f);
        [SerializeField] private Color selectedButtonColor = new Color(0.35f, 0.54f, 0.74f, 1f);
        [SerializeField] private Color correctButtonColor = new Color(0.22f, 0.52f, 0.28f, 1f);
        [SerializeField] private Color wrongButtonColor = new Color(0.62f, 0.24f, 0.24f, 1f);

        private const int RowsPerRound = 4;

        private readonly List<CompareTranslationPairRecord> allPairs = new List<CompareTranslationPairRecord>();
        private readonly List<CompareTranslationPairRecord> currentRoundPairs = new List<CompareTranslationPairRecord>();

        private readonly Button[] leftButtons = new Button[RowsPerRound];
        private readonly TextMeshProUGUI[] leftLabels = new TextMeshProUGUI[RowsPerRound];
        private readonly Image[] leftBackgrounds = new Image[RowsPerRound];
        private readonly Button[] rightButtons = new Button[RowsPerRound];
        private readonly TextMeshProUGUI[] rightLabels = new TextMeshProUGUI[RowsPerRound];
        private readonly Image[] rightBackgrounds = new Image[RowsPerRound];

        private TextMeshProUGUI titleText;
        private TextMeshProUGUI statusText;
        private Button nextRoundButton;

        private int[] rightToPairIndex = Array.Empty<int>();
        private bool[] matchedLeft = Array.Empty<bool>();
        private bool[] matchedRight = Array.Empty<bool>();
        private int activeRowCount;
        private int selectedLeftIndex = -1;
        private int selectedRightIndex = -1;
        private int wrongLeftIndex = -1;
        private int wrongRightIndex = -1;
        private Coroutine wrongFeedbackRoutine;
        private bool initialized;

        private void Start()
        {
            InitializeModule();
        }

        private void OnEnable()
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
            LoadPairs();

            bool hasUi = TryBindExistingUi();
            if (!hasUi)
            {
                ClearManagedUi();
                BuildUi();
                TryBindExistingUi();
            }

            BindUiEvents();
            StartNextRound();
        }

        public void ResetModule()
        {
            initialized = false;
            allPairs.Clear();
            currentRoundPairs.Clear();
            selectedLeftIndex = -1;
            selectedRightIndex = -1;
            wrongLeftIndex = -1;
            wrongRightIndex = -1;
            if (wrongFeedbackRoutine != null)
            {
                StopCoroutine(wrongFeedbackRoutine);
                wrongFeedbackRoutine = null;
            }
        }

        private void LoadPairs()
        {
            allPairs.Clear();
            if (TopicSelectionState.HasSelection)
            {
                allPairs.AddRange(TopicContentLoader.LoadCompareTranslationPairs());
            }
            else
            {
                CompareTranslationConfigLoader loader = new CompareTranslationConfigLoader(configResourcePath);
                allPairs.AddRange(loader.Load());
            }
        }

        private bool TryBindExistingUi()
        {
            titleText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "CompareTranslationTitleText");
            statusText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "CompareTranslationStatusText");
            nextRoundButton = FindComponentInChildrenByName<Button>(transform, "NextCompareRoundButton");

            for (int i = 0; i < RowsPerRound; i++)
            {
                int buttonNumber = i + 1;
                leftButtons[i] = FindComponentInChildrenByName<Button>(transform, $"LeftButton{buttonNumber}");
                leftLabels[i] = FindComponentInChildrenByName<TextMeshProUGUI>(transform, $"LeftLabel{buttonNumber}");
                leftBackgrounds[i] = leftButtons[i] == null ? null : leftButtons[i].GetComponent<Image>();

                rightButtons[i] = FindComponentInChildrenByName<Button>(transform, $"RightButton{buttonNumber}");
                rightLabels[i] = FindComponentInChildrenByName<TextMeshProUGUI>(transform, $"RightLabel{buttonNumber}");
                rightBackgrounds[i] = rightButtons[i] == null ? null : rightButtons[i].GetComponent<Image>();
            }

            if (titleText != null)
            {
                titleText.text = title;
                titleText.richText = true;
            }

            if (statusText != null)
            {
                statusText.richText = true;
            }

            for (int i = 0; i < RowsPerRound; i++)
            {
                if (leftLabels[i] != null)
                {
                    leftLabels[i].richText = true;
                }

                if (rightLabels[i] != null)
                {
                    rightLabels[i].richText = true;
                }
            }

            return titleText != null
                   && statusText != null
                   && nextRoundButton != null
                   && leftButtons[0] != null
                   && leftButtons[1] != null
                   && leftButtons[2] != null
                   && leftButtons[3] != null
                   && rightButtons[0] != null
                   && rightButtons[1] != null
                   && rightButtons[2] != null
                   && rightButtons[3] != null
                   && leftLabels[0] != null
                   && leftLabels[1] != null
                   && leftLabels[2] != null
                   && leftLabels[3] != null
                   && rightLabels[0] != null
                   && rightLabels[1] != null
                   && rightLabels[2] != null
                   && rightLabels[3] != null;
        }

        private void BindUiEvents()
        {
            if (nextRoundButton != null)
            {
                nextRoundButton.onClick.RemoveAllListeners();
                nextRoundButton.onClick.AddListener(StartNextRound);
            }

            for (int i = 0; i < RowsPerRound; i++)
            {
                if (leftButtons[i] != null)
                {
                    int capturedIndex = i;
                    leftButtons[i].onClick.RemoveAllListeners();
                    leftButtons[i].onClick.AddListener(() => OnLeftSelected(capturedIndex));
                }

                if (rightButtons[i] != null)
                {
                    int capturedIndex = i;
                    rightButtons[i].onClick.RemoveAllListeners();
                    rightButtons[i].onClick.AddListener(() => OnRightSelected(capturedIndex));
                }
            }
        }

        private void StartNextRound()
        {
            if (allPairs.Count == 0)
            {
                ShowEmptyState("No pairs configured.\nAdd pairs to Assets/Resources/CompareTranslation/pairs.asset");
                return;
            }

            if (wrongFeedbackRoutine != null)
            {
                StopCoroutine(wrongFeedbackRoutine);
                wrongFeedbackRoutine = null;
            }

            activeRowCount = Mathf.Min(RowsPerRound, allPairs.Count);
            currentRoundPairs.Clear();
            ReviewSelectionItem[] selectionItems = new ReviewSelectionItem[allPairs.Count];
            for (int i = 0; i < allPairs.Count; i++)
            {
                CompareTranslationPairRecord pair = allPairs[i];
                selectionItems[i] = new ReviewSelectionItem(
                    ReviewItemKey.CompareTranslation(pair.Id),
                    ReviewItemKind.Word,
                    pair.Serbian,
                    pair.Russian,
                    !TopicProgressService.IsSelectedActivityItemRecorded(
                        TopicActivity.CompareTranslation,
                        pair.Id));
            }

            for (int i = 0; i < activeRowCount; i++)
            {
                int selectedIndex = UserArchiveService.SelectNextIndex(
                    selectionItems,
                    "compare");
                if (selectedIndex < 0 || selectedIndex >= allPairs.Count)
                {
                    break;
                }

                currentRoundPairs.Add(allPairs[selectedIndex]);
                selectionItems[selectedIndex] = default;
            }

            activeRowCount = currentRoundPairs.Count;
            if (activeRowCount == 0)
            {
            ShowEmptyState("Нет корректно настроенных пар перевода.");
                return;
            }

            rightToPairIndex = new int[activeRowCount];
            for (int i = 0; i < activeRowCount; i++)
            {
                rightToPairIndex[i] = i;
            }

            Shuffle(rightToPairIndex);
            matchedLeft = new bool[activeRowCount];
            matchedRight = new bool[activeRowCount];
            selectedLeftIndex = -1;
            selectedRightIndex = -1;
            wrongLeftIndex = -1;
            wrongRightIndex = -1;

            SetStatus("Выберите сербское слово и его русский перевод.", false);
            if (nextRoundButton != null)
            {
                nextRoundButton.interactable = true;
            }

            UpdateButtonsVisuals();
        }

        private void ShowEmptyState(string message)
        {
            activeRowCount = 0;
            currentRoundPairs.Clear();
            rightToPairIndex = Array.Empty<int>();
            matchedLeft = Array.Empty<bool>();
            matchedRight = Array.Empty<bool>();
            selectedLeftIndex = -1;
            selectedRightIndex = -1;
            wrongLeftIndex = -1;
            wrongRightIndex = -1;

            if (nextRoundButton != null)
            {
                nextRoundButton.interactable = false;
            }

            SetStatus(message, true);
            UpdateButtonsVisuals();
        }

        private void OnLeftSelected(int index)
        {
            if (index < 0 || index >= activeRowCount || matchedLeft[index])
            {
                return;
            }

            selectedLeftIndex = index;
            TryResolveSelection();
            UpdateButtonsVisuals();
        }

        private void OnRightSelected(int index)
        {
            if (index < 0 || index >= activeRowCount || matchedRight[index])
            {
                return;
            }

            selectedRightIndex = index;
            TryResolveSelection();
            UpdateButtonsVisuals();
        }

        private void TryResolveSelection()
        {
            if (selectedLeftIndex < 0 || selectedRightIndex < 0)
            {
                return;
            }

            int leftPairIndex = selectedLeftIndex;
            int rightPairIndex = rightToPairIndex[selectedRightIndex];
            bool isCorrect = leftPairIndex == rightPairIndex;

            if (isCorrect)
            {
                matchedLeft[selectedLeftIndex] = true;
                matchedRight[selectedRightIndex] = true;
                CompareTranslationPairRecord matchedPair = currentRoundPairs[leftPairIndex];
                ArchiveUpdateResult archiveResult = UserArchiveService.RegisterCorrectWord(
                    ReviewItemKey.CompareTranslation(matchedPair.Id),
                    matchedPair.Serbian,
                    matchedPair.Russian);
                TopicActivityUpdateResult progress = TopicProgressService.RecordSelectedActivity(
                    TopicActivity.CompareTranslation,
                    matchedPair.Id);
                string progressFeedback = TopicProgressService.FormatProgressFeedback(progress);
                string successMessage = archiveResult.AddedToArchive
                    ? "Верная пара. Слово изучено и запланировано для повторения."
                    : "Верная пара.";

                if (IsRoundComplete())
                {
                    successMessage = "Раунд завершён. Нажмите «Следующий раунд».";
                }

                SetStatus(successMessage + progressFeedback, false);
                selectedLeftIndex = -1;
                selectedRightIndex = -1;
                wrongLeftIndex = -1;
                wrongRightIndex = -1;
                return;
            }

            wrongLeftIndex = selectedLeftIndex;
            wrongRightIndex = selectedRightIndex;
            CompareTranslationPairRecord missedPair = currentRoundPairs[leftPairIndex];
            UserArchiveService.RegisterIncorrectWord(
                ReviewItemKey.CompareTranslation(missedPair.Id),
                missedPair.Serbian,
                missedPair.Russian);
            selectedLeftIndex = -1;
            selectedRightIndex = -1;
            SetStatus("Неверная пара. Попробуйте ещё раз.", true);

            if (wrongFeedbackRoutine != null)
            {
                StopCoroutine(wrongFeedbackRoutine);
            }

            wrongFeedbackRoutine = StartCoroutine(ClearWrongFeedbackRoutine());
        }

        private IEnumerator ClearWrongFeedbackRoutine()
        {
            SetPairButtonsInteractable(false);
            UpdateButtonsVisuals();
            yield return new WaitForSeconds(0.35f);
            wrongLeftIndex = -1;
            wrongRightIndex = -1;
            SetPairButtonsInteractable(true);
            UpdateButtonsVisuals();
            wrongFeedbackRoutine = null;
        }

        private void UpdateButtonsVisuals()
        {
            for (int i = 0; i < RowsPerRound; i++)
            {
                bool isActive = i < activeRowCount;

                if (leftButtons[i] != null)
                {
                    leftButtons[i].gameObject.SetActive(isActive);
                }

                if (rightButtons[i] != null)
                {
                    rightButtons[i].gameObject.SetActive(isActive);
                }

                if (!isActive)
                {
                    continue;
                }

                if (leftLabels[i] != null)
                {
                    leftLabels[i].text = currentRoundPairs[i].Serbian;
                }

                if (rightLabels[i] != null)
                {
                    rightLabels[i].text = currentRoundPairs[rightToPairIndex[i]].Russian;
                }

                if (leftBackgrounds[i] != null)
                {
                    leftBackgrounds[i].color = ResolveButtonColor(i, matchedLeft, selectedLeftIndex, wrongLeftIndex);
                }

                if (rightBackgrounds[i] != null)
                {
                    rightBackgrounds[i].color = ResolveButtonColor(i, matchedRight, selectedRightIndex, wrongRightIndex);
                }

                if (leftButtons[i] != null)
                {
                    leftButtons[i].interactable = !matchedLeft[i];
                }

                if (rightButtons[i] != null)
                {
                    rightButtons[i].interactable = !matchedRight[i];
                }
            }
        }

        private Color ResolveButtonColor(int index, IReadOnlyList<bool> matched, int selectedIndex, int wrongIndex)
        {
            if (index == wrongIndex)
            {
                return wrongButtonColor;
            }

            if (matched[index])
            {
                return correctButtonColor;
            }

            if (index == selectedIndex)
            {
                return selectedButtonColor;
            }

            return defaultButtonColor;
        }

        private bool IsRoundComplete()
        {
            if (matchedLeft == null || matchedLeft.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < matchedLeft.Length; i++)
            {
                if (!matchedLeft[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void SetPairButtonsInteractable(bool value)
        {
            for (int i = 0; i < RowsPerRound; i++)
            {
                if (i >= activeRowCount)
                {
                    continue;
                }

                if (leftButtons[i] != null)
                {
                    leftButtons[i].interactable = value && !matchedLeft[i];
                }

                if (rightButtons[i] != null)
                {
                    rightButtons[i].interactable = value && !matchedRight[i];
                }
            }
        }

        private void SetStatus(string message, bool isError)
        {
            if (statusText == null)
            {
                return;
            }

            statusText.text = message;
            statusText.color = isError
                ? new Color(1f, 0.62f, 0.62f, 1f)
                : new Color(0.75f, 0.98f, 0.79f, 1f);
        }

        private static void Shuffle(int[] values)
        {
            if (values == null)
            {
                return;
            }

            for (int i = values.Length - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                (values[i], values[swapIndex]) = (values[swapIndex], values[i]);
            }
        }

        private void BuildUi()
        {
            TMP_FontAsset font = ResolveDefaultFont();

            GameObject canvasObject = CreateUiObject("CompareTranslationCanvas", transform);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            MobileUiLayout.ConfigureCanvasScaler(scaler);

            canvasObject.AddComponent<GraphicRaycaster>();
            StretchRect(canvasObject.GetComponent<RectTransform>());

            GameObject panelObject = CreateUiObject("CompareTranslationPanel", canvasObject.transform);
            RectTransform panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.12f, 0.10f);
            panelRect.anchorMax = new Vector2(0.88f, 0.90f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            MobileUiLayout.AttachSafeArea(panelObject, 12f, 12f, 12f, 12f);

            Image panelBackground = panelObject.AddComponent<Image>();
            panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.94f);

            VerticalLayoutGroup panelLayout = panelObject.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(24, 24, 24, 24);
            panelLayout.spacing = 12f;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandHeight = false;

            CreateText("CompareTranslationTitleText", panelObject.transform, title, font, 40, TextAnchor.MiddleCenter, Color.white, 72f);
            CreateText("CompareTranslationInstructionText", panelObject.transform, "Сопоставьте сербские слова с русскими переводами.", font, 24, TextAnchor.MiddleCenter, Color.white, 54f);

            GameObject columnsHeader = CreateUiObject("ColumnsHeader", panelObject.transform);
            HorizontalLayoutGroup headerLayout = columnsHeader.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = true;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headersLayout = columnsHeader.AddComponent<LayoutElement>();
            headersLayout.preferredHeight = 44f;

            CreateText("SerbianHeader", columnsHeader.transform, "Сербский", font, 24, TextAnchor.MiddleCenter, Color.white, 44f);
            CreateText("RussianHeader", columnsHeader.transform, "Русский", font, 24, TextAnchor.MiddleCenter, Color.white, 44f);

            GameObject columnsRoot = CreateUiObject("ColumnsRoot", panelObject.transform);
            HorizontalLayoutGroup columnsLayout = columnsRoot.AddComponent<HorizontalLayoutGroup>();
            columnsLayout.spacing = 12f;
            columnsLayout.childControlWidth = true;
            columnsLayout.childControlHeight = true;
            columnsLayout.childForceExpandWidth = true;
            columnsLayout.childForceExpandHeight = false;
            LayoutElement columnsRootLayout = columnsRoot.AddComponent<LayoutElement>();
            columnsRootLayout.minHeight = 420f;
            columnsRootLayout.preferredHeight = 420f;

            GameObject leftColumn = CreateUiObject("LeftColumn", columnsRoot.transform);
            VerticalLayoutGroup leftColumnLayout = leftColumn.AddComponent<VerticalLayoutGroup>();
            leftColumnLayout.spacing = 10f;
            leftColumnLayout.childControlWidth = true;
            leftColumnLayout.childControlHeight = true;
            leftColumnLayout.childForceExpandHeight = false;
            leftColumnLayout.childForceExpandWidth = true;

            GameObject rightColumn = CreateUiObject("RightColumn", columnsRoot.transform);
            VerticalLayoutGroup rightColumnLayout = rightColumn.AddComponent<VerticalLayoutGroup>();
            rightColumnLayout.spacing = 10f;
            rightColumnLayout.childControlWidth = true;
            rightColumnLayout.childControlHeight = true;
            rightColumnLayout.childForceExpandHeight = false;
            rightColumnLayout.childForceExpandWidth = true;

            for (int i = 0; i < RowsPerRound; i++)
            {
                int buttonNumber = i + 1;
                CreateChoiceButton(leftColumn.transform, $"LeftButton{buttonNumber}", $"LeftLabel{buttonNumber}", "-", font);
                CreateChoiceButton(rightColumn.transform, $"RightButton{buttonNumber}", $"RightLabel{buttonNumber}", "-", font);
            }

            Button nextButton = CreateChoiceButton(panelObject.transform, "NextCompareRoundButton", "Label", "Следующий раунд", font);
            LayoutElement nextLayout = nextButton.gameObject.AddComponent<LayoutElement>();
            nextLayout.preferredHeight = 64f;

            CreateText(
                "CompareTranslationStatusText",
                panelObject.transform,
                "Выберите пару.",
                font,
                20,
                TextAnchor.MiddleCenter,
                new Color(0.75f, 0.98f, 0.79f, 1f),
                46f);
        }

        private Button CreateChoiceButton(Transform parent, string objectName, string labelName, string labelText, TMP_FontAsset font)
        {
            GameObject buttonObject = CreateUiObject(objectName, parent);
            Image background = buttonObject.AddComponent<Image>();
            background.color = defaultButtonColor;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;

            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 84f;

            TextMeshProUGUI label = CreateTextObject(labelName, buttonObject.transform, labelText, font, 24, TextAnchor.MiddleCenter);
            label.color = Color.white;
            StretchRect(label.rectTransform);
            return button;
        }

        private void CreateText(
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
            text.richText = true;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private void ClearManagedUi()
        {
            Transform existingCanvas = transform.Find("CompareTranslationCanvas");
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
            case TextAnchor.UpperLeft:
                return TextAlignmentOptions.TopLeft;
            case TextAnchor.UpperCenter:
                return TextAlignmentOptions.Top;
            case TextAnchor.UpperRight:
                return TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleLeft:
                return TextAlignmentOptions.Left;
            case TextAnchor.MiddleCenter:
                return TextAlignmentOptions.Center;
            case TextAnchor.MiddleRight:
                return TextAlignmentOptions.Right;
            case TextAnchor.LowerLeft:
                return TextAlignmentOptions.BottomLeft;
            case TextAnchor.LowerCenter:
                return TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight:
                return TextAlignmentOptions.BottomRight;
            default:
                return TextAlignmentOptions.Center;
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
    }
}
