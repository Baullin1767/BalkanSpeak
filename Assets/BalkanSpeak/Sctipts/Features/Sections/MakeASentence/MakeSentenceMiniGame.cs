using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;
using BalkanSpeak.UI;
using BalkanSpeak.Topics;
using BalkanSpeak.Archive;
namespace BalkanSpeak.MakeSentence
{
    [Serializable]
    public sealed class MakeSentencePuzzleRecord
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string prompt = string.Empty;
        [SerializeField] private string[] words = Array.Empty<string>();

        public string Id => id;
        public string Prompt => prompt;
        public string[] Words => words ?? Array.Empty<string>();

        public MakeSentencePuzzleRecord()
        {
        }

        public MakeSentencePuzzleRecord(string id, string prompt, string[] words)
        {
            this.id = id ?? string.Empty;
            this.prompt = prompt ?? string.Empty;
            this.words = words ?? Array.Empty<string>();
        }

        public bool IsValid()
        {
            if (words == null || words.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < words.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(words[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }

    public sealed class MakeSentencePuzzleConfigLoader
    {
        private readonly string resourcePath;

        public MakeSentencePuzzleConfigLoader(string resourcePath)
        {
            this.resourcePath = string.IsNullOrWhiteSpace(resourcePath) ? "MakeSentence/puzzles" : resourcePath;
        }

        public List<MakeSentencePuzzleRecord> Load()
        {
            MakeSentencePuzzleConfig configAsset = Resources.Load<MakeSentencePuzzleConfig>(resourcePath);
            if (configAsset == null)
            {
                Debug.LogWarning($"[MakeSentence] Config not found in Resources at path '{resourcePath}'.");
                return new List<MakeSentencePuzzleRecord>();
            }

            return Normalize(configAsset.Puzzles);
        }

        public static List<MakeSentencePuzzleRecord> Normalize(IList<MakeSentencePuzzleRecord> sourcePuzzles)
        {
            List<MakeSentencePuzzleRecord> normalized = new List<MakeSentencePuzzleRecord>();
            if (sourcePuzzles == null)
            {
                return normalized;
            }

            for (int i = 0; i < sourcePuzzles.Count; i++)
            {
                MakeSentencePuzzleRecord source = sourcePuzzles[i];
                if (source == null || !source.IsValid())
                {
                    continue;
                }

                string id = string.IsNullOrWhiteSpace(source.Id)
                    ? Guid.NewGuid().ToString("N")
                    : source.Id.Trim();

                string prompt = string.IsNullOrWhiteSpace(source.Prompt) ? "Arrange the sentence:" : source.Prompt.Trim();
                string[] words = new string[source.Words.Length];
                for (int j = 0; j < source.Words.Length; j++)
                {
                    words[j] = source.Words[j].Trim();
                }

                normalized.Add(new MakeSentencePuzzleRecord(id, prompt, words));
            }

            return normalized;
        }
    }

    public sealed class MakeSentenceMiniGame : MonoBehaviour
    {
        [SerializeField] private string configResourcePath = "MakeSentence/puzzles";
        [SerializeField] private string title = "Make a Sentence";
        [SerializeField] private Color tokenDefaultColor = new Color(0.17f, 0.38f, 0.56f, 1f);
        [SerializeField] private Color tokenUsedColor = new Color(0.10f, 0.24f, 0.36f, 1f);

        private readonly List<MakeSentencePuzzleRecord> puzzles = new List<MakeSentencePuzzleRecord>();
        private readonly List<TokenWidget> tokenWidgets = new List<TokenWidget>();
        private readonly List<int> selectedTokenIndices = new List<int>();

        private TextMeshProUGUI titleText;
        private TextMeshProUGUI promptText;
        private TextMeshProUGUI sentenceLineText;
        private RectTransform wordBankContent;
        private Button undoButton;
        private Button clearButton;
        private Button nextSentenceButton;
        private TextMeshProUGUI statusText;

        private MakeSentencePuzzleRecord currentPuzzle;
        private int[] shuffledTokenOrder = Array.Empty<int>();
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
            LoadPuzzles();

            bool hasUi = TryBindExistingUi();
            if (!hasUi)
            {
                ClearManagedUi();
                BuildUi();
                TryBindExistingUi();
            }

            BindUiEvents();
            ShowRandomPuzzle(false);
        }

        public void ResetModule()
        {
            initialized = false;
            puzzles.Clear();
            selectedTokenIndices.Clear();
            currentPuzzle = null;
        }

        private void LoadPuzzles()
        {
            puzzles.Clear();
            if (TopicSelectionState.HasSelection)
            {
                puzzles.AddRange(TopicContentLoader.LoadMakeSentencePuzzles());
            }
            else
            {
                MakeSentencePuzzleConfigLoader loader = new MakeSentencePuzzleConfigLoader(configResourcePath);
                puzzles.AddRange(loader.Load());
            }
        }

        private bool TryBindExistingUi()
        {
            titleText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "MakeSentenceTitleText");
            promptText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "PromptText");
            sentenceLineText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "SentenceLineText");
            wordBankContent = FindComponentInChildrenByName<RectTransform>(transform, "WordBankContent");
            undoButton = FindComponentInChildrenByName<Button>(transform, "UndoButton");
            clearButton = FindComponentInChildrenByName<Button>(transform, "ClearButton");
            nextSentenceButton = FindComponentInChildrenByName<Button>(transform, "NextSentenceButton");
            statusText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "MakeSentenceStatusText");

            if (titleText != null)
            {
                titleText.text = title;
                titleText.richText = true;
            }

            if (sentenceLineText != null)
            {
                sentenceLineText.richText = true;
            }

            if (promptText != null)
            {
                promptText.richText = true;
            }

            if (statusText != null)
            {
                statusText.richText = true;
            }

            return promptText != null
                   && sentenceLineText != null
                   && wordBankContent != null
                   && undoButton != null
                   && clearButton != null
                   && nextSentenceButton != null
                   && statusText != null;
        }

        private void BindUiEvents()
        {
            RebindButton(undoButton, UndoLastToken);
            RebindButton(clearButton, ClearSelection);
            RebindButton(nextSentenceButton, () => ShowRandomPuzzle(true));
        }

        private static void RebindButton(Button button, UnityEngine.Events.UnityAction callback)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(callback);
        }

        private void ShowRandomPuzzle(bool avoidCurrentPuzzle)
        {
            if (puzzles.Count == 0)
            {
                ShowEmptyConfigState();
                return;
            }

            List<int> availableIndices = new List<int>();
            for (int i = 0; i < puzzles.Count; i++)
            {
                MakeSentencePuzzleRecord candidate = puzzles[i];
                if (candidate == null || IsPuzzleArchived(candidate))
                {
                    continue;
                }

                availableIndices.Add(i);
            }

            if (availableIndices.Count == 0)
            {
                currentPuzzle = null;
                selectedTokenIndices.Clear();
                ClearTokenWidgets();
                sentenceLineText.text = "-";
                promptText.text = "No available sentences.";
                SetStatus("All sentences are archived.", false);
                undoButton.interactable = false;
                clearButton.interactable = false;
                nextSentenceButton.interactable = false;
                return;
            }

            List<int> progressCandidates = new List<int>();
            for (int i = 0; i < availableIndices.Count; i++)
            {
                int puzzleIndex = availableIndices[i];
                if (!TopicProgressService.IsSelectedActivityItemRecorded(
                        TopicActivity.MakeSentence,
                        puzzles[puzzleIndex].Id))
                {
                    progressCandidates.Add(puzzleIndex);
                }
            }

            List<int> selectionPool = progressCandidates.Count > 0 ? progressCandidates : availableIndices;
            int selectedAvailableIndex = UnityEngine.Random.Range(0, selectionPool.Count);
            if (avoidCurrentPuzzle && selectionPool.Count > 1 && currentPuzzle != null)
            {
                int guard = 0;
                while (puzzles[selectionPool[selectedAvailableIndex]].Id == currentPuzzle.Id && guard < 20)
                {
                    selectedAvailableIndex = UnityEngine.Random.Range(0, selectionPool.Count);
                    guard++;
                }
            }

            int nextIndex = selectionPool[selectedAvailableIndex];
            currentPuzzle = puzzles[nextIndex];
            selectedTokenIndices.Clear();
            BuildWordBankForCurrentPuzzle();
            UpdateSentenceLine();
            SetStatus("Tap words in correct order.", false);
            promptText.text = currentPuzzle.Prompt;
            undoButton.interactable = false;
            clearButton.interactable = false;
            nextSentenceButton.interactable = true;
        }

        private static bool IsPuzzleArchived(MakeSentencePuzzleRecord puzzle)
        {
            if (puzzle == null)
            {
                return true;
            }

            string sentence = string.Join(" ", puzzle.Words);
            if (UserArchiveService.IsSentenceArchived(sentence, puzzle.Prompt))
            {
                return true;
            }

            for (int i = 0; i < puzzle.Words.Length; i++)
            {
                if (UserArchiveService.IsSerbianWordArchived(puzzle.Words[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private void ShowEmptyConfigState()
        {
            currentPuzzle = null;
            selectedTokenIndices.Clear();
            ClearTokenWidgets();
            sentenceLineText.text = "-";
            promptText.text = "No make-sentence puzzles configured.";
            SetStatus("Add puzzles to Assets/Resources/MakeSentence/puzzles.asset", true);
            undoButton.interactable = false;
            clearButton.interactable = false;
            nextSentenceButton.interactable = false;
        }

        private void BuildWordBankForCurrentPuzzle()
        {
            ClearTokenWidgets();

            if (currentPuzzle == null)
            {
                return;
            }

            shuffledTokenOrder = CreateShuffledIndices(currentPuzzle.Words.Length);
            for (int i = 0; i < shuffledTokenOrder.Length; i++)
            {
                int tokenIndex = shuffledTokenOrder[i];
                string tokenValue = currentPuzzle.Words[tokenIndex];

                Button tokenButton = CreateTokenButton(wordBankContent, tokenValue, out TextMeshProUGUI tokenLabel, out Image tokenBackground);
                int capturedTokenIndex = tokenIndex;
                tokenButton.onClick.AddListener(() => OnTokenClicked(capturedTokenIndex));

                tokenWidgets.Add(new TokenWidget(capturedTokenIndex, tokenButton, tokenLabel, tokenBackground));
            }
        }

        private void ClearTokenWidgets()
        {
            for (int i = 0; i < tokenWidgets.Count; i++)
            {
                TokenWidget widget = tokenWidgets[i];
                if (widget != null && widget.Button != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(widget.Button.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(widget.Button.gameObject);
                    }
                }
            }

            tokenWidgets.Clear();
        }

        private void OnTokenClicked(int tokenIndex)
        {
            if (currentPuzzle == null)
            {
                return;
            }

            if (selectedTokenIndices.Count >= currentPuzzle.Words.Length)
            {
                return;
            }

            if (selectedTokenIndices.Contains(tokenIndex))
            {
                return;
            }

            selectedTokenIndices.Add(tokenIndex);
            UpdateTokenButtonsState();
            UpdateSentenceLine();

            undoButton.interactable = selectedTokenIndices.Count > 0;
            clearButton.interactable = selectedTokenIndices.Count > 0;

            if (selectedTokenIndices.Count == currentPuzzle.Words.Length)
            {
                ValidateCurrentSelection();
            }
        }

        private void UndoLastToken()
        {
            if (selectedTokenIndices.Count == 0)
            {
                return;
            }

            selectedTokenIndices.RemoveAt(selectedTokenIndices.Count - 1);
            UpdateTokenButtonsState();
            UpdateSentenceLine();
            SetStatus("Keep going.", false);
            undoButton.interactable = selectedTokenIndices.Count > 0;
            clearButton.interactable = selectedTokenIndices.Count > 0;
        }

        private void ClearSelection()
        {
            if (selectedTokenIndices.Count == 0)
            {
                return;
            }

            selectedTokenIndices.Clear();
            UpdateTokenButtonsState();
            UpdateSentenceLine();
            SetStatus("Selection cleared.", false);
            undoButton.interactable = false;
            clearButton.interactable = false;
        }

        private void ValidateCurrentSelection()
        {
            if (currentPuzzle == null)
            {
                return;
            }

            bool isCorrect = true;
            for (int i = 0; i < selectedTokenIndices.Count; i++)
            {
                string selectedWord = currentPuzzle.Words[selectedTokenIndices[i]];
                string expectedWord = currentPuzzle.Words[i];
                if (!string.Equals(selectedWord, expectedWord, StringComparison.Ordinal))
                {
                    isCorrect = false;
                    break;
                }
            }

            if (isCorrect)
            {
                string resolvedSentence = string.Join(" ", currentPuzzle.Words);
                ArchiveUpdateResult archiveResult = UserArchiveService.RegisterCorrectSentence(
                    $"makesentence:{currentPuzzle.Id}",
                    resolvedSentence,
                    currentPuzzle.Prompt);
                TopicActivityUpdateResult progress = TopicProgressService.RecordSelectedActivity(
                    TopicActivity.MakeSentence,
                    currentPuzzle.Id);
                string progressFeedback = TopicProgressService.FormatProgressFeedback(progress);

                if (archiveResult.AddedToArchive)
                {
                    SetStatus("Correct sentence! Added to archive." + progressFeedback, false);
                }
                else
                {
                    SetStatus("Correct sentence!" + progressFeedback, false);
                }
            }
            else
            {
                SetStatus("Wrong order. Use Undo/Clear or Next.", true);
            }
        }

        private void UpdateTokenButtonsState()
        {
            for (int i = 0; i < tokenWidgets.Count; i++)
            {
                TokenWidget widget = tokenWidgets[i];
                bool used = selectedTokenIndices.Contains(widget.TokenIndex);
                if (widget.Button != null)
                {
                    widget.Button.interactable = !used;
                }

                if (widget.Background != null)
                {
                    widget.Background.color = used ? tokenUsedColor : tokenDefaultColor;
                }
            }
        }

        private void UpdateSentenceLine()
        {
            if (sentenceLineText == null || currentPuzzle == null)
            {
                return;
            }

            int total = currentPuzzle.Words.Length;
            bool shouldMarkByCorrectness = selectedTokenIndices.Count == total;
            List<string> lineTokens = new List<string>(total);
            for (int i = 0; i < selectedTokenIndices.Count; i++)
            {
                string selectedWord = currentPuzzle.Words[selectedTokenIndices[i]];
                if (!shouldMarkByCorrectness)
                {
                    lineTokens.Add(selectedWord);
                    continue;
                }

                string expectedWord = currentPuzzle.Words[i];
                bool isCorrectPosition = string.Equals(selectedWord, expectedWord, StringComparison.Ordinal);
                string color = isCorrectPosition ? "#7BFF9A" : "#FF7B7B";
                lineTokens.Add($"<color={color}>{selectedWord}</color>");
            }

            for (int i = selectedTokenIndices.Count; i < total; i++)
            {
                lineTokens.Add("____");
            }

            sentenceLineText.text = string.Join(" ", lineTokens);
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

        private static int[] CreateShuffledIndices(int length)
        {
            int[] indices = new int[length];
            for (int i = 0; i < length; i++)
            {
                indices[i] = i;
            }

            for (int i = length - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                (indices[i], indices[swapIndex]) = (indices[swapIndex], indices[i]);
            }

            return indices;
        }

        private void BuildUi()
        {
            TMP_FontAsset font = ResolveDefaultFont();

            GameObject canvasObject = CreateUiObject("MakeSentenceCanvas", transform);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            MobileUiLayout.ConfigureCanvasScaler(scaler);

            canvasObject.AddComponent<GraphicRaycaster>();
            StretchRect(canvasObject.GetComponent<RectTransform>());

            GameObject panelObject = CreateUiObject("MakeSentencePanel", canvasObject.transform);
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

            CreateText("MakeSentenceTitleText", panelObject.transform, title, font, 40, TextAnchor.MiddleCenter, Color.white, 72f);
            CreateText(
                "PromptText",
                panelObject.transform,
                "Arrange the sentence:",
                font,
                30,
                TextAnchor.MiddleCenter,
                Color.white,
                72f);

            CreateText("SentenceLineText", panelObject.transform, "____", font, 34, TextAnchor.MiddleCenter, Color.white, 88f);

            GameObject controlsRow = CreateUiObject("ControlsRow", panelObject.transform);
            HorizontalLayoutGroup controlsLayout = controlsRow.AddComponent<HorizontalLayoutGroup>();
            controlsLayout.spacing = 10f;
            controlsLayout.childControlWidth = true;
            controlsLayout.childControlHeight = true;
            controlsLayout.childForceExpandWidth = true;
            controlsLayout.childForceExpandHeight = false;

            undoButton = CreateActionButton(controlsRow.transform, "UndoButton", "Undo", font);
            clearButton = CreateActionButton(controlsRow.transform, "ClearButton", "Clear", font);
            nextSentenceButton = CreateActionButton(controlsRow.transform, "NextSentenceButton", "Next Sentence", font);

            GameObject bankArea = CreateUiObject("WordBankArea", panelObject.transform);
            LayoutElement bankAreaLayout = bankArea.AddComponent<LayoutElement>();
            bankAreaLayout.flexibleHeight = 1f;
            bankAreaLayout.minHeight = 260f;

            Image bankBackground = bankArea.AddComponent<Image>();
            bankBackground.color = new Color(0.09f, 0.15f, 0.24f, 0.8f);

            GameObject bankContentObject = CreateUiObject("WordBankContent", bankArea.transform);
            wordBankContent = bankContentObject.GetComponent<RectTransform>();
            StretchRect(wordBankContent);

            GridLayoutGroup gridLayout = bankContentObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(300f, 136f);
            gridLayout.spacing = new Vector2(10f, 10f);
            gridLayout.padding = new RectOffset(16, 16, 16, 16);
            gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
            gridLayout.childAlignment = TextAnchor.UpperLeft;
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = Screen.height >= Screen.width ? 2 : 3;

            statusText = CreateText(
                "MakeSentenceStatusText",
                panelObject.transform,
                "Tap words in correct order.",
                font,
                20,
                TextAnchor.MiddleCenter,
                new Color(0.75f, 0.98f, 0.79f, 1f),
                46f);
        }

        private Button CreateActionButton(Transform parent, string objectName, string label, TMP_FontAsset font)
        {
            Button button = CreateTokenButton(parent, label, out TextMeshProUGUI labelText, out _);
            button.gameObject.name = objectName;
            labelText.font = font;
            labelText.fontSize = 22;
            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 64f;
            layout.minHeight = 64f;
            return button;
        }

        private Button CreateTokenButton(Transform parent, string label, out TextMeshProUGUI labelText, out Image background)
        {
            TMP_FontAsset font = ResolveDefaultFont();
            GameObject buttonObject = CreateUiObject("TokenButton", parent);
            background = buttonObject.AddComponent<Image>();
            background.color = tokenDefaultColor;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;

            labelText = CreateTextObject("Label", buttonObject.transform, label, font, 55, TextAnchor.MiddleCenter);
            labelText.color = Color.white;
            StretchRect(labelText.rectTransform);
            return button;
        }

        private TextMeshProUGUI CreateText(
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
            return text;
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
            Transform existingCanvas = transform.Find("MakeSentenceCanvas");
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

        private sealed class TokenWidget
        {
            public TokenWidget(int tokenIndex, Button button, TextMeshProUGUI label, Image background)
            {
                TokenIndex = tokenIndex;
                Button = button;
                Label = label;
                Background = background;
            }

            public int TokenIndex { get; }
            public Button Button { get; }
            public TextMeshProUGUI Label { get; }
            public Image Background { get; }
        }
    }
}
