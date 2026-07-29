using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;
using BalkanSpeak.UI;
using BalkanSpeak.Topics;
using BalkanSpeak.Archive;
namespace BalkanSpeak.WordCards
{
    public sealed class WordCardMiniGame : MonoBehaviour
    {
        [SerializeField] private string seedConfigResourcePath = "WordCards/seed_words";
        [SerializeField] private string userWordsFileName = "wordcards_user_words.json";
        [SerializeField] private string title = "Word Cards";
        [SerializeField] private int cardFontSize = 65;
        [SerializeField] private Color frontColor = new Color(0.12f, 0.26f, 0.45f, 1f);
        [SerializeField] private Color backColor = new Color(0.22f, 0.45f, 0.22f, 1f);

        private WordDeckService wordDeckService;
        private Button currentCardButton;
        private TextMeshProUGUI currentWordText;
        private Image currentCardBackground;
        private Button nextWordButton;
        private Button addToArchiveButton;
        private TMP_InputField serbianInput;
        private TMP_InputField russianInput;
        private Button addWordButton;
        private TextMeshProUGUI statusText;
        private TMP_FontAsset defaultFont;
        private WordRecord currentWord;
        private bool isFrontSide;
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
            defaultFont = ResolveDefaultFont();
            EnsureEventSystemExists();

            string storagePath = Path.Combine(Application.persistentDataPath, userWordsFileName);
            List<WordRecord> seedWords;
            if (TopicSelectionState.HasSelection)
            {
                seedWords = TopicContentLoader.LoadWordCards();
            }
            else
            {
                SeedWordConfigLoader configLoader = new SeedWordConfigLoader(seedConfigResourcePath);
                seedWords = configLoader.Load();
            }

            UserWordStorage userWordStorage = new UserWordStorage(storagePath);
            wordDeckService = new WordDeckService(seedWords, userWordStorage);

            bool hasExistingUi = TryBindExistingUi();
            if (!hasExistingUi)
            {
                ClearManagedUi();
                BuildUi();
            }

            BindUiEvents();
            ShowRandomWord(false);
            SetStatus($"Loaded {wordDeckService.Words.Count} words. User data: {storagePath}", false);
        }

        public void ResetModule()
        {
            initialized = false;
            wordDeckService = null;
            currentWord = null;
            isFrontSide = false;
        }

        private bool TryBindExistingUi()
        {
            currentCardButton = FindComponentInChildrenByName<Button>(transform, "CurrentCardButton");
            nextWordButton = FindComponentInChildrenByName<Button>(transform, "NextWordButton");
            addToArchiveButton = FindComponentInChildrenByName<Button>(transform, "AddToArchiveButton");
            serbianInput = FindComponentInChildrenByName<TMP_InputField>(transform, "SerbianInput");
            russianInput = FindComponentInChildrenByName<TMP_InputField>(transform, "RussianInput");
            addWordButton = FindComponentInChildrenByName<Button>(transform, "AddWordButton");
            statusText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "StatusText");
            currentWordText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "CurrentWordText");
            currentCardBackground = currentCardButton == null ? null : currentCardButton.GetComponent<Image>();
            if (currentWordText != null)
            {
                currentWordText.richText = true;
            }

            return currentCardButton != null
                   && nextWordButton != null
                   && addToArchiveButton != null
                   && serbianInput != null
                   && russianInput != null
                   && addWordButton != null
                   && statusText != null
                   && currentWordText != null
                   && currentCardBackground != null;
        }

        private void BindUiEvents()
        {
            if (currentCardButton != null)
            {
                currentCardButton.onClick.RemoveListener(OnCurrentCardClicked);
                currentCardButton.onClick.AddListener(OnCurrentCardClicked);
            }

            if (nextWordButton != null)
            {
                nextWordButton.onClick.RemoveListener(OnNextWordClicked);
                nextWordButton.onClick.AddListener(OnNextWordClicked);
            }

            if (addToArchiveButton != null)
            {
                addToArchiveButton.onClick.RemoveListener(OnAddToArchiveClicked);
                addToArchiveButton.onClick.AddListener(OnAddToArchiveClicked);
            }

            if (addWordButton != null)
            {
                addWordButton.onClick.RemoveListener(OnAddWordClicked);
                addWordButton.onClick.AddListener(OnAddWordClicked);
            }
        }

        private void BuildUi()
        {
            GameObject canvasObject = CreateUiObject("WordCardsCanvas", transform);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
            MobileUiLayout.ConfigureCanvasScaler(canvasScaler);

            canvasObject.AddComponent<GraphicRaycaster>();
            StretchRect(canvasObject.GetComponent<RectTransform>());

            GameObject panelObject = CreateUiObject("WordCardsPanel", canvasObject.transform);
            RectTransform panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.06f, 0.06f);
            panelRect.anchorMax = new Vector2(0.94f, 0.94f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            MobileUiLayout.AttachSafeArea(panelObject, 12f, 12f, 60f, 12f);

            Image panelBackground = panelObject.AddComponent<Image>();
            panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.92f);

            VerticalLayoutGroup panelLayout = panelObject.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(24, 24, 24, 24);
            panelLayout.spacing = 14f;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandHeight = false;

            TextMeshProUGUI titleText = CreateText("Title", panelObject.transform, title, 40, TextAnchor.MiddleCenter);
            titleText.color = Color.white;
            LayoutElement titleLayout = titleText.gameObject.AddComponent<LayoutElement>();
            titleLayout.preferredHeight = 70f;

            CreateCardArea(panelObject.transform);
            CreateAddWordArea(panelObject.transform);
        }

        private void CreateCardArea(Transform parent)
        {
            GameObject cardArea = CreateUiObject("CardArea", parent);
            LayoutElement cardAreaLayout = cardArea.AddComponent<LayoutElement>();
            cardAreaLayout.flexibleHeight = 1f;
            cardAreaLayout.minHeight = 280f;

            Image areaBackground = cardArea.AddComponent<Image>();
            areaBackground.color = new Color(0.09f, 0.15f, 0.24f, 0.8f);

            VerticalLayoutGroup areaLayout = cardArea.AddComponent<VerticalLayoutGroup>();
            areaLayout.padding = new RectOffset(16, 16, 16, 16);
            areaLayout.spacing = 12f;
            areaLayout.childAlignment = TextAnchor.MiddleCenter;
            areaLayout.childControlWidth = true;
            areaLayout.childControlHeight = true;
            areaLayout.childForceExpandHeight = false;

            currentCardButton = CreateButton(cardArea.transform, "CurrentCardButton", string.Empty, out _);
            LayoutElement cardButtonLayout = currentCardButton.gameObject.AddComponent<LayoutElement>();
            cardButtonLayout.preferredHeight = 220f;
            cardButtonLayout.minHeight = 220f;
            currentCardBackground = currentCardButton.GetComponent<Image>();
            currentCardBackground.color = frontColor;

            currentWordText = CreateText("CurrentWordText", currentCardButton.transform, "-", cardFontSize, TextAnchor.MiddleCenter);
            currentWordText.color = Color.white;
            StretchRect(currentWordText.rectTransform);

            GameObject actionRow = CreateUiObject("CardActionRow", cardArea.transform);
            HorizontalLayoutGroup actionRowLayout = actionRow.AddComponent<HorizontalLayoutGroup>();
            actionRowLayout.spacing = 10f;
            actionRowLayout.childControlWidth = true;
            actionRowLayout.childControlHeight = true;
            actionRowLayout.childForceExpandWidth = true;
            actionRowLayout.childForceExpandHeight = false;
            LayoutElement actionRowElement = actionRow.AddComponent<LayoutElement>();
            actionRowElement.preferredHeight = 64f;
            actionRowElement.minHeight = 64f;

            nextWordButton = CreateButton(actionRow.transform, "NextWordButton", "Next Word", out TextMeshProUGUI nextWordLabel);
            nextWordLabel.fontSize = 35;
            LayoutElement nextButtonLayout = nextWordButton.gameObject.AddComponent<LayoutElement>();
            nextButtonLayout.preferredHeight = 100f;
            nextButtonLayout.minHeight = 100f;
            nextButtonLayout.flexibleWidth = 1f;

            addToArchiveButton = CreateButton(actionRow.transform, "AddToArchiveButton", "Add to Archive", out TextMeshProUGUI archiveLabel);
            archiveLabel.fontSize = 35;
            LayoutElement archiveButtonLayout = addToArchiveButton.gameObject.AddComponent<LayoutElement>();
            archiveButtonLayout.preferredHeight = 100f;
            archiveButtonLayout.minHeight = 100f;
            archiveButtonLayout.flexibleWidth = 1f;
        }

        private void CreateAddWordArea(Transform parent)
        {
            GameObject addSection = CreateUiObject("AddWordSection", parent);
            VerticalLayoutGroup sectionLayout = addSection.AddComponent<VerticalLayoutGroup>();
            sectionLayout.spacing = 8f;
            sectionLayout.childAlignment = TextAnchor.MiddleCenter;
            sectionLayout.childControlWidth = true;
            sectionLayout.childControlHeight = true;
            sectionLayout.childForceExpandHeight = false;

            TextMeshProUGUI sectionTitle = CreateText("AddTitle", addSection.transform, "Add New Word", 26, TextAnchor.MiddleCenter);
            sectionTitle.color = new Color(0.9f, 0.95f, 1f, 1f);

            GameObject inputRow = CreateUiObject("InputRow", addSection.transform);
            HorizontalLayoutGroup inputRowLayout = inputRow.AddComponent<HorizontalLayoutGroup>();
            inputRowLayout.spacing = 8f;
            inputRowLayout.childControlWidth = true;
            inputRowLayout.childControlHeight = true;
            inputRowLayout.childForceExpandWidth = true;
            inputRowLayout.childForceExpandHeight = false;

            serbianInput = CreateInputField(inputRow.transform, "SerbianInput", "Serbian word");
            russianInput = CreateInputField(inputRow.transform, "RussianInput", "Russian translation");

            addWordButton = CreateButton(inputRow.transform, "AddWordButton", "Add Word", out TextMeshProUGUI buttonText);
            buttonText.fontSize = 20;
            LayoutElement addButtonLayout = addWordButton.gameObject.AddComponent<LayoutElement>();
            addButtonLayout.preferredWidth = 180f;
            addButtonLayout.minHeight = 54f;

            statusText = CreateText("StatusText", addSection.transform, "Ready", 18, TextAnchor.MiddleCenter);
            statusText.color = new Color(0.75f, 0.98f, 0.79f, 1f);
            statusText.enableWordWrapping = true;
            statusText.overflowMode = TextOverflowModes.Truncate;
        }

        private void OnCurrentCardClicked()
        {
            if (currentWord == null)
            {
                return;
            }

            bool revealedTranslation = isFrontSide;
            isFrontSide = !isFrontSide;
            ApplyCurrentWordState();
            if (revealedTranslation)
            {
                TopicActivityUpdateResult progress = TopicProgressService.RecordSelectedActivity(
                    TopicActivity.WordCards,
                    currentWord.Id);
                string feedback = TopicProgressService.FormatProgressFeedback(progress);
                if (!string.IsNullOrWhiteSpace(feedback))
                {
                    SetStatus("\u041F\u0435\u0440\u0435\u0432\u043E\u0434 \u043E\u0442\u043A\u0440\u044B\u0442." + feedback, false);
                }
            }
        }

        private void OnNextWordClicked()
        {
            ShowRandomWord(true);
        }

        private void OnAddToArchiveClicked()
        {
            if (currentWord == null)
            {
                SetStatus("No word selected.", true);
                return;
            }

            bool added = UserArchiveService.AddWordToArchive(currentWord.Serbian, currentWord.Russian);
            if (added)
            {
                SetStatus("Word added to archive.", false);
                return;
            }

            SetStatus("Word is already in archive.", false);
        }

        private void ShowRandomWord(bool avoidCurrentWord)
        {
            IReadOnlyList<WordRecord> words = wordDeckService == null ? Array.Empty<WordRecord>() : wordDeckService.Words;
            if (words.Count == 0)
            {
                currentWord = null;
                currentCardButton.interactable = false;
                nextWordButton.interactable = false;
                if (addToArchiveButton != null)
                {
                    addToArchiveButton.interactable = false;
                }
                currentWordText.text = "No words.\nAdd your first word below.";
                currentCardBackground.color = frontColor;
                return;
            }

            List<int> availableIndices = new List<int>();
            for (int i = 0; i < words.Count; i++)
            {
                WordRecord candidate = words[i];
                if (candidate == null)
                {
                    continue;
                }

                if (UserArchiveService.IsWordArchived(candidate.Serbian, candidate.Russian))
                {
                    continue;
                }

                availableIndices.Add(i);
            }

            if (availableIndices.Count == 0)
            {
                currentWord = null;
                currentCardButton.interactable = false;
                nextWordButton.interactable = false;
                if (addToArchiveButton != null)
                {
                    addToArchiveButton.interactable = false;
                }

                currentWordText.text = "All words are archived.";
                currentCardBackground.color = frontColor;
                return;
            }

            List<int> progressCandidates = new List<int>();
            for (int i = 0; i < availableIndices.Count; i++)
            {
                int wordIndex = availableIndices[i];
                if (!TopicProgressService.IsSelectedActivityItemRecorded(
                        TopicActivity.WordCards,
                        words[wordIndex].Id))
                {
                    progressCandidates.Add(wordIndex);
                }
            }

            List<int> selectionPool = progressCandidates.Count > 0 ? progressCandidates : availableIndices;
            int selectedAvailableIndex = UnityEngine.Random.Range(0, selectionPool.Count);
            if (avoidCurrentWord && selectionPool.Count > 1 && currentWord != null)
            {
                int safeGuard = 0;
                while (words[selectionPool[selectedAvailableIndex]].Id == currentWord.Id && safeGuard < 20)
                {
                    selectedAvailableIndex = UnityEngine.Random.Range(0, selectionPool.Count);
                    safeGuard++;
                }
            }

            int nextIndex = selectionPool[selectedAvailableIndex];
            currentWord = words[nextIndex];
            isFrontSide = true;
            currentCardButton.interactable = true;
            nextWordButton.interactable = availableIndices.Count > 1;
            if (addToArchiveButton != null)
            {
                addToArchiveButton.interactable = true;
            }
            ApplyCurrentWordState();
        }

        private void ApplyCurrentWordState()
        {
            if (currentWord == null)
            {
                return;
            }

            currentWordText.text = isFrontSide ? currentWord.Serbian : currentWord.Russian;
            currentCardBackground.color = isFrontSide ? frontColor : backColor;
        }

        private void OnAddWordClicked()
        {
            AddWordResult result = wordDeckService.AddUserWord(serbianInput.text, russianInput.text);
            if (!result.Success)
            {
                SetStatus(result.Message, true);
                return;
            }

            serbianInput.text = string.Empty;
            russianInput.text = string.Empty;
            currentWord = result.Word;
            isFrontSide = true;
            nextWordButton.interactable = wordDeckService.Words.Count > 1;
            currentCardButton.interactable = true;
            ApplyCurrentWordState();
            SetStatus($"Added: {result.Word.Serbian} -> {result.Word.Russian}", false);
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

        private TMP_InputField CreateInputField(Transform parent, string objectName, string placeholder)
        {
            GameObject inputObject = CreateUiObject(objectName, parent);
            Image background = inputObject.AddComponent<Image>();
            background.color = new Color(0.19f, 0.26f, 0.37f, 1f);

            LayoutElement layout = inputObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1f;
            layout.minHeight = 54f;

            TMP_InputField inputField = inputObject.AddComponent<TMP_InputField>();
            inputField.targetGraphic = background;
            inputField.lineType = TMP_InputField.LineType.SingleLine;
            inputField.contentType = TMP_InputField.ContentType.Standard;

            GameObject textArea = CreateUiObject("Text Area", inputObject.transform);
            RectTransform textAreaRect = textArea.GetComponent<RectTransform>();
            textAreaRect.anchorMin = Vector2.zero;
            textAreaRect.anchorMax = Vector2.one;
            textAreaRect.offsetMin = new Vector2(12f, 8f);
            textAreaRect.offsetMax = new Vector2(-12f, -8f);

            TextMeshProUGUI placeholderText = CreateText("Placeholder", textArea.transform, placeholder, 18, TextAnchor.MiddleLeft);
            placeholderText.color = new Color(0.8f, 0.84f, 0.9f, 0.7f);
            StretchRect(placeholderText.rectTransform);

            TextMeshProUGUI inputText = CreateText("Text", textArea.transform, string.Empty, 20, TextAnchor.MiddleLeft);
            inputText.color = Color.white;
            StretchRect(inputText.rectTransform);

            inputField.placeholder = placeholderText;
            inputField.textComponent = inputText;
            return inputField;
        }

        private Button CreateButton(Transform parent, string objectName, string buttonLabel, out TextMeshProUGUI buttonText)
        {
            GameObject buttonObject = CreateUiObject(objectName, parent);
            Image background = buttonObject.AddComponent<Image>();
            background.color = new Color(0.27f, 0.5f, 0.27f, 1f);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;

            buttonText = CreateText("Label", buttonObject.transform, buttonLabel, 19, TextAnchor.MiddleCenter);
            buttonText.color = Color.white;
            StretchRect(buttonText.rectTransform);
            return button;
        }

        private TextMeshProUGUI CreateText(string objectName, Transform parent, string content, int fontSize, TextAnchor alignment)
        {
            GameObject textObject = CreateUiObject(objectName, parent);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = defaultFont;
            text.fontSize = fontSize;
            text.alignment = ConvertAlignment(alignment);
            text.text = content;
            text.color = Color.white;
            text.richText = true;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private void ClearManagedUi()
        {
            Transform existingCanvas = transform.Find("WordCardsCanvas");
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
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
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

        private static T FindComponentInChildrenByName<T>(Transform root, string objectName) where T : Component
        {
            if (root == null || string.IsNullOrWhiteSpace(objectName))
            {
                return null;
            }

            Transform target = FindChildRecursive(root, objectName);
            if (target == null)
            {
                return null;
            }

            return target.GetComponent<T>();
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

        private static void StretchRect(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
