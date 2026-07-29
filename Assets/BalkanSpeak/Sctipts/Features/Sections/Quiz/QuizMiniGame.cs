using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;
using BalkanSpeak.UI;
using BalkanSpeak.Topics;
using BalkanSpeak.Archive;
namespace BalkanSpeak.Quiz
{
    [Serializable]
    public sealed class QuizQuestionRecord
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string sentenceWithBlank = string.Empty;
        [SerializeField] private string option1 = string.Empty;
        [SerializeField] private string option2 = string.Empty;
        [SerializeField] private string option3 = string.Empty;
        [SerializeField] private string option4 = string.Empty;
        [SerializeField] private int correctOptionIndex;

        public string Id => id;
        public string SentenceWithBlank => sentenceWithBlank;
        public int CorrectOptionIndex => correctOptionIndex;

        public QuizQuestionRecord()
        {
        }

        public QuizQuestionRecord(
            string id,
            string sentenceWithBlank,
            string option1,
            string option2,
            string option3,
            string option4,
            int correctOptionIndex)
        {
            this.id = id ?? string.Empty;
            this.sentenceWithBlank = sentenceWithBlank ?? string.Empty;
            this.option1 = option1 ?? string.Empty;
            this.option2 = option2 ?? string.Empty;
            this.option3 = option3 ?? string.Empty;
            this.option4 = option4 ?? string.Empty;
            this.correctOptionIndex = correctOptionIndex;
        }

        public string GetOption(int index)
        {
            return index switch
            {
                0 => option1,
                1 => option2,
                2 => option3,
                3 => option4,
                _ => string.Empty
            };
        }

        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(sentenceWithBlank))
            {
                return false;
            }

            if (correctOptionIndex < 0 || correctOptionIndex > 3)
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(option1)
                   && !string.IsNullOrWhiteSpace(option2)
                   && !string.IsNullOrWhiteSpace(option3)
                   && !string.IsNullOrWhiteSpace(option4);
        }
    }

    public sealed class QuizQuestionConfigLoader
    {
        private readonly string resourcePath;

        public QuizQuestionConfigLoader(string resourcePath)
        {
            this.resourcePath = string.IsNullOrWhiteSpace(resourcePath) ? "Quiz/questions" : resourcePath;
        }

        public List<QuizQuestionRecord> Load()
        {
            QuizQuestionConfig configAsset = Resources.Load<QuizQuestionConfig>(resourcePath);
            if (configAsset == null)
            {
                Debug.LogWarning($"[Quiz] Config not found in Resources at path '{resourcePath}'.");
                return new List<QuizQuestionRecord>();
            }

            return Normalize(configAsset.Questions);
        }

        public static List<QuizQuestionRecord> Normalize(IList<QuizQuestionRecord> sourceQuestions)
        {
            List<QuizQuestionRecord> normalized = new List<QuizQuestionRecord>();
            if (sourceQuestions == null)
            {
                return normalized;
            }

            for (int i = 0; i < sourceQuestions.Count; i++)
            {
                QuizQuestionRecord source = sourceQuestions[i];
                if (source == null || !source.IsValid())
                {
                    continue;
                }

                string id = string.IsNullOrWhiteSpace(source.Id)
                    ? ReviewItemKey.StableContentId(
                        "quiz",
                        source.SentenceWithBlank,
                        source.GetOption(0),
                        source.GetOption(1),
                        source.GetOption(2),
                        source.GetOption(3),
                        source.CorrectOptionIndex.ToString())
                    : source.Id.Trim();

                QuizQuestionRecord normalizedQuestion = new QuizQuestionRecord(
                    id,
                    source.SentenceWithBlank.Trim(),
                    source.GetOption(0).Trim(),
                    source.GetOption(1).Trim(),
                    source.GetOption(2).Trim(),
                    source.GetOption(3).Trim(),
                    source.CorrectOptionIndex);

                normalized.Add(normalizedQuestion);
            }

            return normalized;
        }
    }

    public sealed class QuizMiniGame : MonoBehaviour
    {
        [SerializeField] private string configResourcePath = "Quiz/questions";
        [SerializeField] private string title = "Викторина";

        [SerializeField] private Color defaultOptionColor = new Color(0.17f, 0.38f, 0.56f, 1f);
        [SerializeField] private Color correctOptionColor = new Color(0.22f, 0.52f, 0.28f, 1f);
        [SerializeField] private Color wrongOptionColor = new Color(0.62f, 0.24f, 0.24f, 1f);

        private readonly List<QuizQuestionRecord> questions = new List<QuizQuestionRecord>();
        private Button[] optionButtons = new Button[4];
        private TextMeshProUGUI[] optionLabels = new TextMeshProUGUI[4];
        private Image[] optionBackgrounds = new Image[4];

        private TextMeshProUGUI titleText;
        private TextMeshProUGUI questionText;
        private TextMeshProUGUI statusText;
        private Button nextQuestionButton;

        private QuizQuestionRecord currentQuestion;
        private readonly int[] displayedOptionOrder = { 0, 1, 2, 3 };
        private bool answerLocked;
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
            LoadQuestions();

            bool hasUi = TryBindExistingUi();
            if (!hasUi)
            {
                ClearManagedUi();
                BuildUi();
                TryBindExistingUi();
            }

            BindUiEvents();
            ShowRandomQuestion(false);
        }

        public void ResetModule()
        {
            initialized = false;
            questions.Clear();
            currentQuestion = null;
            answerLocked = false;
        }

        private void LoadQuestions()
        {
            questions.Clear();
            if (TopicSelectionState.HasSelection)
            {
                questions.AddRange(TopicContentLoader.LoadQuizQuestions());
            }
            else
            {
                QuizQuestionConfigLoader loader = new QuizQuestionConfigLoader(configResourcePath);
                questions.AddRange(loader.Load());
            }
        }

        private bool TryBindExistingUi()
        {
            titleText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "QuizTitleText");
            questionText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "QuizQuestionText");
            statusText = FindComponentInChildrenByName<TextMeshProUGUI>(transform, "QuizStatusText");
            nextQuestionButton = FindComponentInChildrenByName<Button>(transform, "NextQuestionButton");

            for (int i = 0; i < 4; i++)
            {
                int buttonNumber = i + 1;
                optionButtons[i] = FindComponentInChildrenByName<Button>(transform, $"OptionButton{buttonNumber}");
                optionLabels[i] = FindComponentInChildrenByName<TextMeshProUGUI>(transform, $"OptionLabel{buttonNumber}");
                optionBackgrounds[i] = optionButtons[i] == null ? null : optionButtons[i].GetComponent<Image>();
            }

            if (titleText != null)
            {
                titleText.text = title;
            }

            if (questionText != null)
            {
                questionText.richText = true;
            }

            if (statusText != null)
            {
                statusText.richText = true;
            }

            for (int i = 0; i < optionLabels.Length; i++)
            {
                if (optionLabels[i] != null)
                {
                    optionLabels[i].richText = true;
                }
            }

            return questionText != null
                   && statusText != null
                   && nextQuestionButton != null
                   && optionButtons[0] != null
                   && optionButtons[1] != null
                   && optionButtons[2] != null
                   && optionButtons[3] != null
                   && optionLabels[0] != null
                   && optionLabels[1] != null
                   && optionLabels[2] != null
                   && optionLabels[3] != null;
        }

        private void BindUiEvents()
        {
            if (nextQuestionButton != null)
            {
                nextQuestionButton.onClick.RemoveListener(OnNextQuestionClicked);
                nextQuestionButton.onClick.AddListener(OnNextQuestionClicked);
            }

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null)
                {
                    continue;
                }

                int optionIndex = i;
                optionButtons[i].onClick.RemoveAllListeners();
                optionButtons[i].onClick.AddListener(() => OnOptionSelected(optionIndex));
            }
        }

        private void OnNextQuestionClicked()
        {
            ShowRandomQuestion(true);
        }

        private void OnOptionSelected(int selectedIndex)
        {
            if (answerLocked || currentQuestion == null)
            {
                return;
            }

            answerLocked = true;
            int selectedOptionIndex = displayedOptionOrder[selectedIndex];
            bool isCorrect = selectedOptionIndex == currentQuestion.CorrectOptionIndex;
            int displayedCorrectIndex = FindDisplayedIndex(currentQuestion.CorrectOptionIndex);

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null)
                {
                    optionButtons[i].interactable = false;
                }

                if (optionBackgrounds[i] == null)
                {
                    continue;
                }

                if (i == displayedCorrectIndex)
                {
                    optionBackgrounds[i].color = correctOptionColor;
                }
                else if (i == selectedIndex && !isCorrect)
                {
                    optionBackgrounds[i].color = wrongOptionColor;
                }
                else
                {
                    optionBackgrounds[i].color = defaultOptionColor;
                }
            }

            if (isCorrect)
            {
                string reviewKey = ReviewItemKey.Quiz(currentQuestion.Id);
                ArchiveUpdateResult archiveResult = UserArchiveService.RegisterCorrectSentence(
                    reviewKey,
                    BuildResolvedSentence(currentQuestion));
                TopicActivityUpdateResult progress = TopicProgressService.RecordSelectedActivity(
                    TopicActivity.Quiz,
                    currentQuestion.Id);
                string progressFeedback = TopicProgressService.FormatProgressFeedback(progress);

                if (archiveResult.AddedToArchive)
                {
                    SetStatus("Правильно! Фраза изучена и запланирована для повторения." + progressFeedback, false);
                }
                else
                {
                    SetStatus("Правильно!" + progressFeedback, false);
                }
            }
            else
            {
                UserArchiveService.RegisterIncorrectSentence(
                    ReviewItemKey.Quiz(currentQuestion.Id),
                    BuildResolvedSentence(currentQuestion));
                SetStatus("Неверно. Перейдите к следующему вопросу.", true);
            }
        }

        private static string BuildResolvedSentence(QuizQuestionRecord question)
        {
            if (question == null)
            {
                return string.Empty;
            }

            string sentence = question.SentenceWithBlank ?? string.Empty;
            string answer = question.GetOption(question.CorrectOptionIndex) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(sentence) || string.IsNullOrWhiteSpace(answer))
            {
                return sentence.Trim();
            }

            string resolved = sentence.Replace("____", answer);
            resolved = resolved.Replace("___", answer);
            return resolved.Trim();
        }

        private void ShowRandomQuestion(bool avoidCurrentQuestion)
        {
            if (questionText == null || statusText == null)
            {
                return;
            }

            if (questions.Count == 0)
            {
                currentQuestion = null;
                questionText.text = "Вопросы викторины не настроены.";
                SetStatus("Добавьте вопросы в настройки викторины.", true);
                if (nextQuestionButton != null)
                {
                    nextQuestionButton.interactable = false;
                }

                for (int i = 0; i < optionButtons.Length; i++)
                {
                    if (optionButtons[i] != null)
                    {
                        optionButtons[i].interactable = false;
                    }

                    if (optionLabels[i] != null)
                    {
                        optionLabels[i].text = "-";
                    }

                    if (optionBackgrounds[i] != null)
                    {
                        optionBackgrounds[i].color = defaultOptionColor;
                    }
                }

                return;
            }

            ReviewSelectionItem[] selectionItems = new ReviewSelectionItem[questions.Count];
            for (int i = 0; i < questions.Count; i++)
            {
                QuizQuestionRecord question = questions[i];
                selectionItems[i] = new ReviewSelectionItem(
                    ReviewItemKey.Quiz(question.Id),
                    ReviewItemKind.Sentence,
                    BuildResolvedSentence(question),
                    string.Empty,
                    !TopicProgressService.IsSelectedActivityItemRecorded(
                        TopicActivity.Quiz,
                        question.Id));
            }

            string excludedKey = avoidCurrentQuestion && currentQuestion != null
                ? ReviewItemKey.Quiz(currentQuestion.Id)
                : string.Empty;
            int nextIndex = UserArchiveService.SelectNextIndex(
                selectionItems,
                "quiz",
                excludedKey);
            if (nextIndex < 0 || nextIndex >= questions.Count)
            {
                currentQuestion = null;
                questionText.text = "Нет корректно настроенных вопросов викторины.";
                SetStatus("Не удалось выбрать вопрос.", true);
                return;
            }

            currentQuestion = questions[nextIndex];
            answerLocked = false;
            ShuffleDisplayedOptionOrder();
            questionText.text = currentQuestion.SentenceWithBlank;
            SetStatus("Выберите пропущенное слово.", false);

            if (nextQuestionButton != null)
            {
                nextQuestionButton.interactable = true;
            }

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null)
                {
                    optionButtons[i].interactable = true;
                }

                if (optionLabels[i] != null)
                {
                    int optionIndex = displayedOptionOrder[i];
                    optionLabels[i].text = currentQuestion.GetOption(optionIndex);
                }

                if (optionBackgrounds[i] != null)
                {
                    optionBackgrounds[i].color = defaultOptionColor;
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

        private void ShuffleDisplayedOptionOrder()
        {
            for (int i = 0; i < displayedOptionOrder.Length; i++)
            {
                displayedOptionOrder[i] = i;
            }

            for (int i = displayedOptionOrder.Length - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                (displayedOptionOrder[i], displayedOptionOrder[swapIndex]) = (displayedOptionOrder[swapIndex], displayedOptionOrder[i]);
            }
        }

        private int FindDisplayedIndex(int optionIndex)
        {
            for (int i = 0; i < displayedOptionOrder.Length; i++)
            {
                if (displayedOptionOrder[i] == optionIndex)
                {
                    return i;
                }
            }

            return -1;
        }

        private void BuildUi()
        {
            TMP_FontAsset font = ResolveDefaultFont();

            GameObject canvasObject = CreateUiObject("QuizCanvas", transform);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            MobileUiLayout.ConfigureCanvasScaler(scaler);

            canvasObject.AddComponent<GraphicRaycaster>();
            StretchRect(canvasObject.GetComponent<RectTransform>());

            GameObject panelObject = CreateUiObject("QuizPanel", canvasObject.transform);
            RectTransform panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.16f, 0.10f);
            panelRect.anchorMax = new Vector2(0.84f, 0.90f);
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

            CreateText("QuizTitleText", panelObject.transform, title, font, 40, TextAnchor.MiddleCenter, Color.white, 72f);
            CreateText("QuizQuestionText", panelObject.transform, "-", font, 34, TextAnchor.MiddleCenter, Color.white, 120f);

            for (int i = 0; i < 4; i++)
            {
                int optionNumber = i + 1;
                CreateOptionButton(panelObject.transform, font, optionNumber);
            }

            Button nextButton = CreateButton(panelObject.transform, "NextQuestionButton", "Следующий вопрос", font, 22);
            LayoutElement nextLayout = nextButton.gameObject.AddComponent<LayoutElement>();
            nextLayout.preferredHeight = 64f;

            CreateText(
                "QuizStatusText",
                panelObject.transform,
                "Выберите пропущенное слово.",
                font,
                20,
                TextAnchor.MiddleCenter,
                new Color(0.75f, 0.98f, 0.79f, 1f),
                46f);
        }

        private void CreateOptionButton(Transform parent, TMP_FontAsset font, int optionNumber)
        {
            Button button = CreateButton(parent, $"OptionButton{optionNumber}", string.Empty, font, 24);
            LayoutElement buttonLayout = button.gameObject.AddComponent<LayoutElement>();
            buttonLayout.preferredHeight = 72f;

            TextMeshProUGUI label = CreateTextObject($"OptionLabel{optionNumber}", button.transform, "-", font, 24, TextAnchor.MiddleCenter);
            label.color = Color.white;
            StretchRect(label.rectTransform);
        }

        private Button CreateButton(Transform parent, string objectName, string label, TMP_FontAsset font, int fontSize)
        {
            GameObject buttonObject = CreateUiObject(objectName, parent);
            Image background = buttonObject.AddComponent<Image>();
            background.color = defaultOptionColor;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;

            TextMeshProUGUI labelText = CreateTextObject("Label", buttonObject.transform, label, font, fontSize, TextAnchor.MiddleCenter);
            labelText.color = Color.white;
            StretchRect(labelText.rectTransform);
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
            Transform existingCanvas = transform.Find("QuizCanvas");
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
