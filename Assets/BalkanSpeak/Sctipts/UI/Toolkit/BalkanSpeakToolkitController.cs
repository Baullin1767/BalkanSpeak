using System;
using System.Collections.Generic;
using BalkanSpeak.Archive;
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.MakeSentence;
using BalkanSpeak.Quiz;
using BalkanSpeak.Topics;
using BalkanSpeak.WordCards;
using UnityEngine;
using UnityEngine.UIElements;

namespace BalkanSpeak.UI.Toolkit
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class BalkanSpeakToolkitController : MonoBehaviour
    {
        private readonly List<VisualElement> screens = new List<VisualElement>();
        private readonly List<TopicEntry> selectedTopics = new List<TopicEntry>();
        private readonly List<int> sentenceOrder = new List<int>();
        private readonly Dictionary<int, Button> sentenceTokenButtons = new Dictionary<int, Button>();

        private UIDocument document;
        private VisualElement root;
        private Button backButton;
        private Button changeTopicButton;
        private VisualElement topicScreen;
        private ScrollView topicListScroll;
        private VisualElement topicList;
        private Label topicTitle;
        private Button confirmTopicsButton;
        private TopicCategory? activeCategory;

        private List<WordRecord> words;
        private int wordIndex;
        private bool wordRevealed;
        private Button wordArchiveButton;

        private List<QuizQuestionRecord> questions;
        private int quizIndex;
        private bool quizAnswered;

        private List<MakeSentencePuzzleRecord> puzzles;
        private int sentenceIndex;

        private List<CompareTranslationPairRecord> pairs;
        private List<CompareTranslationPairRecord> roundPairs;
        private int compareRound;
        private int selectedLeft = -1;
        private int selectedRight = -1;
        private int matchedPairs;

        private void Awake()
        {
            MainSceneWindowsManager legacyManager = GetComponent<MainSceneWindowsManager>();
            if (legacyManager != null)
            {
                legacyManager.enabled = false;
            }

            Transform legacyCanvas = transform.Find("MainMenuCanvas");
            if (legacyCanvas != null)
            {
                legacyCanvas.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            document = GetComponent<UIDocument>();
            root = document.rootVisualElement;
            if (root == null)
            {
                return;
            }

            root.RegisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);
            BindStaticUi();
            ShowTopicCategories();
        }

        private void OnDisable()
        {
            if (root != null)
            {
                root.UnregisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);
            }
        }

        private void OnRootGeometryChanged(GeometryChangedEvent evt)
        {
            if (!ReferenceEquals(evt.target, root))
            {
                return;
            }

            VisualElement app = root.Q("app");
            VisualElement safeAreaElement = root.Q("safe-area");
            if (app == null || safeAreaElement == null)
            {
                return;
            }

            Rect panelRect = root.contentRect;
            bool compact = panelRect.width < 650f || panelRect.height < 650f;
            bool shortScreen = panelRect.height < 920f;
            app.EnableInClassList("compact", compact);
            app.EnableInClassList("short", shortScreen);

            if (!compact)
            {
                safeAreaElement.style.paddingLeft = 30f;
                safeAreaElement.style.paddingRight = 30f;
                safeAreaElement.style.paddingTop = 22f;
                safeAreaElement.style.paddingBottom = 26f;
                return;
            }

            Rect safeArea = Screen.safeArea;
            Resolution currentResolution = Screen.currentResolution;
            float sourceWidth = Screen.width;
            float sourceHeight = Screen.height;

            // Device Simulator reports safeArea in simulated-device pixels, while
            // Screen.width/height can contain the scaled Game View size. Use the
            // simulated resolution whenever the safe area does not fit that size.
            if (safeArea.xMax > sourceWidth || safeArea.yMax > sourceHeight)
            {
                sourceWidth = Mathf.Max(sourceWidth, currentResolution.width);
                sourceHeight = Mathf.Max(sourceHeight, currentResolution.height);
            }

            float horizontalScale = panelRect.width / Mathf.Max(1f, sourceWidth);
            float verticalScale = panelRect.height / Mathf.Max(1f, sourceHeight);
            float unsafeLeft = safeArea.xMin * horizontalScale;
            float unsafeRight = Mathf.Max(0f, sourceWidth - safeArea.xMax) * horizontalScale;
            float unsafeTop = Mathf.Max(0f, sourceHeight - safeArea.yMax) * verticalScale;
            float unsafeBottom = safeArea.yMin * verticalScale;

            safeAreaElement.style.paddingLeft = 14f + unsafeLeft;
            safeAreaElement.style.paddingRight = 14f + unsafeRight;
            safeAreaElement.style.paddingTop = 8f + unsafeTop;
            safeAreaElement.style.paddingBottom = 10f + unsafeBottom;
        }

        private void BindStaticUi()
        {
            screens.Clear();
            AddScreen("topic-screen");
            AddScreen("menu-screen");
            AddScreen("word-screen");
            AddScreen("quiz-screen");
            AddScreen("sentence-screen");
            AddScreen("compare-screen");
            AddScreen("empty-screen");

            backButton = root.Q<Button>("back-button");
            changeTopicButton = root.Q<Button>("change-topic-button");
            topicScreen = root.Q("topic-screen");
            topicListScroll = root.Q<ScrollView>("topic-list-scroll");
            topicList = root.Q("topic-list");
            topicTitle = root.Q<Label>("topic-title");
            confirmTopicsButton = root.Q<Button>("confirm-topics-button");

            backButton.clicked += OnBack;
            changeTopicButton.clicked += ShowTopicCategories;
            confirmTopicsButton.clicked += ConfirmTopics;
            root.Q<Button>("word-cards-button").clicked += ShowWordCards;
            root.Q<Button>("quiz-button").clicked += ShowQuiz;
            root.Q<Button>("sentence-button").clicked += ShowSentence;
            root.Q<Button>("compare-button").clicked += ShowCompare;
            root.Q<Button>("empty-back").clicked += ShowMenu;
            root.Q<Button>("flash-card").clicked += RevealWord;
            root.Q<Button>("word-next").clicked += NextWord;
            wordArchiveButton = root.Q<Button>("word-archive");
            wordArchiveButton.clicked += ArchiveCurrentWord;
            root.Q<Button>("quiz-next").clicked += NextQuiz;
            root.Q<Button>("sentence-reset").clicked += ResetSentenceAnswer;
            root.Q<Button>("sentence-check").clicked += CheckSentence;
            root.Q<Button>("sentence-next").clicked += NextSentence;
            root.Q<Button>("compare-next").clicked += BuildCompareRound;
        }

        private void AddScreen(string name)
        {
            VisualElement screen = root.Q(name);
            if (screen != null)
            {
                screens.Add(screen);
            }
        }

        private void ShowOnly(VisualElement screen, bool showBack, bool showChangeTopic)
        {
            foreach (VisualElement candidate in screens)
            {
                candidate.EnableInClassList("hidden", candidate != screen);
            }

            backButton.EnableInClassList("hidden", !showBack);
            changeTopicButton.EnableInClassList("hidden", !showChangeTopic);
        }

        private void ShowTopicCategories()
        {
            activeCategory = null;
            selectedTopics.Clear();
            topicTitle.text = "Что изучаем сегодня?";
            topicList.Clear();
            topicListScroll.scrollOffset = Vector2.zero;
            confirmTopicsButton.AddToClassList("hidden");

            AddCategoryCard(TopicCategory.Podology, "Подологическая лексика\nПрофессиональный курс по дням");
            ShowOnly(topicScreen, false, false);
        }

        private void AddCategoryCard(TopicCategory category, string text)
        {
            Button button = new Button { text = text };
            button.AddToClassList("topic-card");
            button.AddToClassList("category-card");
            button.clicked += () => ShowTopics(category);
            topicList.Add(button);
        }

        private void ShowTopics(TopicCategory category)
        {
            TopicRegistry registry = Resources.Load<TopicRegistry>("Topics/topic_registry");
            activeCategory = category;
            selectedTopics.Clear();
            topicList.Clear();
            topicListScroll.scrollOffset = Vector2.zero;
            topicTitle.text = TopicEntry.GetCategoryNameRussian(category);

            if (registry != null)
            {
                foreach (TopicEntry topic in registry.GetTopics(category))
                {
                    AddTopicButton(topic);
                }
            }

            confirmTopicsButton.RemoveFromClassList("hidden");
            confirmTopicsButton.SetEnabled(false);
            ShowOnly(topicScreen, true, false);
        }

        private void AddTopicButton(TopicEntry topic)
        {
            bool unlocked = TopicProgressService.IsUnlocked(topic);
            string prefix = unlocked ? (TopicProgressService.IsCompleted(topic) ? "✓  " : "") : "🔒  ";
            Button button = new Button { text = prefix + topic.NameRussian };
            button.AddToClassList("topic-card");
            button.SetEnabled(unlocked);
            if (!unlocked)
            {
                button.AddToClassList("locked");
            }

            button.clicked += () =>
            {
                if (selectedTopics.Contains(topic))
                {
                    selectedTopics.Remove(topic);
                    button.RemoveFromClassList("selected");
                }
                else
                {
                    selectedTopics.Add(topic);
                    button.AddToClassList("selected");
                }

                confirmTopicsButton.SetEnabled(selectedTopics.Count > 0);
            };
            topicList.Add(button);
        }

        private void ConfirmTopics()
        {
            if (selectedTopics.Count == 0)
            {
                return;
            }

            TopicSelectionState.SetSelection(selectedTopics);
            ShowMenu();
        }

        private void ShowMenu()
        {
            if (!TopicSelectionState.HasSelection)
            {
                ShowTopicCategories();
                return;
            }

            ShowOnly(root.Q("menu-screen"), false, true);
        }

        private void ShowWordCards()
        {
            words = TopicContentLoader.LoadWordCards();
            if (words.Count == 0)
            {
                ShowEmpty("Для выбранной темы карточки ещё не добавлены.");
                return;
            }

            wordIndex = -1;
            SelectNextWord(false);
            ShowOnly(root.Q("word-screen"), true, true);
        }

        private void DrawWord()
        {
            ResetGameScroll("word-screen");
            WordRecord word = words[wordIndex];
            wordRevealed = false;
            root.Q<Label>("word-serbian").text = word.Serbian;
            root.Q<Label>("word-russian").text = word.Russian;
            root.Q<Label>("word-russian").AddToClassList("hidden");
            root.Q<Label>("word-hint").RemoveFromClassList("hidden");
            SetStatus("word-archive-status", string.Empty, null);
            UpdateWordArchiveButton();
        }

        private void RevealWord()
        {
            wordRevealed = true;
            root.Q<Label>("word-russian").RemoveFromClassList("hidden");
            root.Q<Label>("word-hint").AddToClassList("hidden");
        }

        private void NextWord()
        {
            if (!wordRevealed)
            {
                RevealWord();
                return;
            }

            RecordProgress(TopicActivity.WordCards, words[wordIndex].Id);
            SelectNextWord(true);
        }

        private void SelectNextWord(bool avoidCurrentWord)
        {
            ReviewSelectionItem[] selectionItems = new ReviewSelectionItem[words.Count];
            for (int i = 0; i < words.Count; i++)
            {
                WordRecord candidate = words[i];
                selectionItems[i] = new ReviewSelectionItem(
                    ReviewItemKey.WordCards(candidate.Id),
                    ReviewItemKind.Word,
                    candidate.Serbian,
                    candidate.Russian,
                    !TopicProgressService.IsSelectedActivityItemRecorded(
                        TopicActivity.WordCards,
                        candidate.Id));
            }

            string excludedKey = avoidCurrentWord && wordIndex >= 0
                ? ReviewItemKey.WordCards(words[wordIndex].Id)
                : string.Empty;
            int nextIndex = UserArchiveService.SelectNextIndex(
                selectionItems,
                "wordcards",
                excludedKey);
            wordIndex = nextIndex >= 0 && nextIndex < words.Count
                ? nextIndex
                : UnityEngine.Random.Range(0, words.Count);
            DrawWord();
        }

        private void ArchiveCurrentWord()
        {
            if (words == null || wordIndex < 0 || wordIndex >= words.Count)
            {
                return;
            }

            WordRecord word = words[wordIndex];
            bool added = UserArchiveService.AddWordToArchive(
                ReviewItemKey.WordCards(word.Id),
                word.Serbian,
                word.Russian);
            UpdateWordArchiveButton();
            SetStatus(
                "word-archive-status",
                added
                    ? "Слово в архиве — теперь оно будет появляться реже."
                    : "Слово уже находится в архиве.",
                true);
        }

        private void UpdateWordArchiveButton()
        {
            WordRecord word = words[wordIndex];
            bool archived = UserArchiveService.IsMastered(
                ReviewItemKey.WordCards(word.Id),
                ReviewItemKind.Word,
                word.Serbian,
                word.Russian);
            wordArchiveButton.text = archived ? "Уже в архиве" : "Убрать в архив";
            wordArchiveButton.SetEnabled(!archived);
        }

        private void ShowQuiz()
        {
            questions = TopicContentLoader.LoadQuizQuestions();
            if (questions.Count == 0)
            {
                ShowEmpty("Для выбранной темы вопросы ещё не добавлены.");
                return;
            }

            quizIndex = 0;
            DrawQuiz();
            ShowOnly(root.Q("quiz-screen"), true, true);
        }

        private void DrawQuiz()
        {
            ResetGameScroll("quiz-screen");
            QuizQuestionRecord question = questions[quizIndex];
            quizAnswered = false;
            root.Q<Label>("quiz-progress").text = $"Вопрос {quizIndex + 1} из {questions.Count}";
            root.Q<Label>("quiz-question").text = question.SentenceWithBlank;
            VisualElement options = root.Q("quiz-options");
            options.Clear();
            SetStatus("quiz-status", "Выберите вариант", null);
            root.Q<Button>("quiz-next").AddToClassList("hidden");

            for (int i = 0; i < 4; i++)
            {
                int optionIndex = i;
                Button button = new Button { text = question.GetOption(i) };
                button.AddToClassList("option-button");
                button.clicked += () => AnswerQuiz(optionIndex, button);
                options.Add(button);
            }
        }

        private void AnswerQuiz(int optionIndex, Button selectedButton)
        {
            if (quizAnswered)
            {
                return;
            }

            quizAnswered = true;
            QuizQuestionRecord question = questions[quizIndex];
            bool correct = optionIndex == question.CorrectOptionIndex;
            selectedButton.AddToClassList(correct ? "correct" : "wrong");
            List<Button> optionButtons = root.Q("quiz-options").Query<Button>().ToList();
            for (int i = 0; i < optionButtons.Count; i++)
            {
                if (i == question.CorrectOptionIndex)
                {
                    optionButtons[i].AddToClassList("correct");
                }
            }

            SetStatus("quiz-status", correct ? "Верно! Отличный выбор." : "Почти. Верный ответ подсвечен.", correct);
            if (correct)
            {
                RecordProgress(TopicActivity.Quiz, question.Id);
            }
            root.Q<Button>("quiz-next").RemoveFromClassList("hidden");
        }

        private void NextQuiz()
        {
            quizIndex = (quizIndex + 1) % questions.Count;
            DrawQuiz();
        }

        private void ShowSentence()
        {
            puzzles = TopicContentLoader.LoadMakeSentencePuzzles();
            if (puzzles.Count == 0)
            {
                ShowEmpty("Для выбранной темы фразы ещё не добавлены.");
                return;
            }

            sentenceIndex = UnityEngine.Random.Range(0, puzzles.Count);
            DrawSentence();
            ShowOnly(root.Q("sentence-screen"), true, true);
        }

        private void DrawSentence()
        {
            ResetGameScroll("sentence-screen");
            MakeSentencePuzzleRecord puzzle = puzzles[sentenceIndex];
            root.Q<Label>("sentence-prompt").text = puzzle.Prompt;
            root.Q<Button>("sentence-next").AddToClassList("hidden");
            SetStatus("sentence-status", string.Empty, null);
            sentenceOrder.Clear();
            sentenceTokenButtons.Clear();
            VisualElement tokens = root.Q("sentence-tokens");
            tokens.Clear();

            List<int> shuffled = new List<int>();
            for (int i = 0; i < puzzle.Words.Length; i++)
            {
                shuffled.Add(i);
            }
            Shuffle(shuffled);

            foreach (int tokenIndex in shuffled)
            {
                Button token = new Button { text = puzzle.Words[tokenIndex] };
                token.AddToClassList("token-button");
                token.clicked += () => AddSentenceToken(tokenIndex, token);
                sentenceTokenButtons[tokenIndex] = token;
                tokens.Add(token);
            }

            DrawSentenceAnswer();
        }

        private void AddSentenceToken(int tokenIndex, Button token)
        {
            if (sentenceOrder.Contains(tokenIndex))
            {
                return;
            }

            sentenceOrder.Add(tokenIndex);
            token.SetEnabled(false);
            token.AddToClassList("used");
            DrawSentenceAnswer();
        }

        private void DrawSentenceAnswer()
        {
            VisualElement answer = root.Q("sentence-answer");
            answer.Clear();
            if (sentenceOrder.Count == 0)
            {
                Label placeholder = new Label("Нажимайте на слова по порядку");
                placeholder.AddToClassList("answer-placeholder");
                answer.Add(placeholder);
                return;
            }

            MakeSentencePuzzleRecord puzzle = puzzles[sentenceIndex];
            foreach (int index in sentenceOrder)
            {
                Button token = new Button { text = puzzle.Words[index] };
                token.AddToClassList("answer-token");
                token.clicked += () => RemoveSentenceToken(index);
                answer.Add(token);
            }
        }

        private void RemoveSentenceToken(int tokenIndex)
        {
            sentenceOrder.Remove(tokenIndex);
            if (sentenceTokenButtons.TryGetValue(tokenIndex, out Button button))
            {
                button.SetEnabled(true);
                button.RemoveFromClassList("used");
            }
            DrawSentenceAnswer();
        }

        private void ResetSentenceAnswer()
        {
            sentenceOrder.Clear();
            foreach (Button button in sentenceTokenButtons.Values)
            {
                button.SetEnabled(true);
                button.RemoveFromClassList("used");
            }
            DrawSentenceAnswer();
            SetStatus("sentence-status", string.Empty, null);
        }

        private void CheckSentence()
        {
            MakeSentencePuzzleRecord puzzle = puzzles[sentenceIndex];
            bool correct = sentenceOrder.Count == puzzle.Words.Length;
            for (int i = 0; correct && i < puzzle.Words.Length; i++)
            {
                correct = sentenceOrder[i] == i;
            }

            int answerIndex = 0;
            foreach (VisualElement token in root.Q("sentence-answer").Children())
            {
                if (!token.ClassListContains("answer-token"))
                {
                    continue;
                }

                bool tokenCorrect = answerIndex < sentenceOrder.Count && sentenceOrder[answerIndex] == answerIndex;
                token.EnableInClassList("correct", tokenCorrect);
                token.EnableInClassList("wrong", !tokenCorrect);
                answerIndex++;
            }

            SetStatus("sentence-status", correct ? "Фраза собрана верно!" : "Порядок пока неверный. Попробуйте ещё раз.", correct);
            if (correct)
            {
                RecordProgress(TopicActivity.MakeSentence, puzzle.Id);
                root.Q<Button>("sentence-next").RemoveFromClassList("hidden");
            }
            else
            {
                root.Q<Button>("sentence-next").AddToClassList("hidden");
            }
        }

        private void NextSentence()
        {
            if (puzzles.Count > 1)
            {
                int randomOffset = UnityEngine.Random.Range(1, puzzles.Count);
                sentenceIndex = (sentenceIndex + randomOffset) % puzzles.Count;
            }

            DrawSentence();
        }

        private void ShowCompare()
        {
            pairs = TopicContentLoader.LoadCompareTranslationPairs();
            if (pairs.Count == 0)
            {
                ShowEmpty("Для выбранной темы пары слов ещё не добавлены.");
                return;
            }

            compareRound = 0;
            BuildCompareRound();
            ShowOnly(root.Q("compare-screen"), true, true);
        }

        private void BuildCompareRound()
        {
            ResetGameScroll("compare-screen");
            compareRound++;
            selectedLeft = -1;
            selectedRight = -1;
            matchedPairs = 0;
            roundPairs = new List<CompareTranslationPairRecord>();
            int count = Mathf.Min(5, pairs.Count);
            int start = ((compareRound - 1) * count) % pairs.Count;
            for (int i = 0; i < count; i++)
            {
                roundPairs.Add(pairs[(start + i) % pairs.Count]);
            }

            List<int> rightOrder = new List<int>();
            for (int i = 0; i < count; i++)
            {
                rightOrder.Add(i);
            }
            Shuffle(rightOrder);

            VisualElement grid = root.Q("pair-grid");
            grid.Clear();
            for (int row = 0; row < count; row++)
            {
                int leftIndex = row;
                int rightIndex = rightOrder[row];
                Button left = new Button { text = roundPairs[leftIndex].Serbian, userData = leftIndex };
                Button right = new Button { text = roundPairs[rightIndex].Russian, userData = rightIndex };
                left.AddToClassList("pair-button");
                right.AddToClassList("pair-button");
                left.clicked += () => SelectPair(left, true);
                right.clicked += () => SelectPair(right, false);
                grid.Add(left);
                grid.Add(right);
            }

            root.Q<Label>("compare-progress").text = $"Раунд {compareRound}";
            SetStatus("compare-status", "Выберите по одному слову из каждой колонки", null);
            root.Q<Button>("compare-next").AddToClassList("hidden");
        }

        private void SelectPair(Button button, bool left)
        {
            if (!button.enabledSelf || button.ClassListContains("matched"))
            {
                return;
            }

            foreach (Button candidate in root.Q("pair-grid").Query<Button>().ToList())
            {
                if (!candidate.ClassListContains("matched") && ((left && candidate.parent.IndexOf(candidate) % 2 == 0) || (!left && candidate.parent.IndexOf(candidate) % 2 == 1)))
                {
                    candidate.RemoveFromClassList("selected");
                }
            }

            button.AddToClassList("selected");
            if (left)
            {
                selectedLeft = (int)button.userData;
            }
            else
            {
                selectedRight = (int)button.userData;
            }

            if (selectedLeft < 0 || selectedRight < 0)
            {
                return;
            }

            ResolvePair();
        }

        private void ResolvePair()
        {
            List<Button> buttons = root.Q("pair-grid").Query<Button>().ToList();
            Button leftButton = buttons.Find(button => buttons.IndexOf(button) % 2 == 0 && (int)button.userData == selectedLeft && button.ClassListContains("selected"));
            Button rightButton = buttons.Find(button => buttons.IndexOf(button) % 2 == 1 && (int)button.userData == selectedRight && button.ClassListContains("selected"));
            bool correct = selectedLeft == selectedRight;
            if (correct)
            {
                leftButton.RemoveFromClassList("selected");
                rightButton.RemoveFromClassList("selected");
                leftButton.AddToClassList("matched");
                rightButton.AddToClassList("matched");
                leftButton.SetEnabled(false);
                rightButton.SetEnabled(false);
                RecordProgress(TopicActivity.CompareTranslation, roundPairs[selectedLeft].Id);
                matchedPairs++;
                SetStatus("compare-status", matchedPairs == roundPairs.Count ? "Раунд завершён!" : "Верная пара!", true);
                if (matchedPairs == roundPairs.Count)
                {
                    root.Q<Button>("compare-next").RemoveFromClassList("hidden");
                }
            }
            else
            {
                leftButton.RemoveFromClassList("selected");
                rightButton.RemoveFromClassList("selected");
                leftButton.AddToClassList("wrong");
                rightButton.AddToClassList("wrong");
                leftButton.schedule.Execute(() => leftButton.RemoveFromClassList("wrong")).StartingIn(350);
                rightButton.schedule.Execute(() => rightButton.RemoveFromClassList("wrong")).StartingIn(350);
                SetStatus("compare-status", "Не совпало — попробуйте другую пару.", false);
            }

            selectedLeft = -1;
            selectedRight = -1;
        }

        private void ShowEmpty(string message)
        {
            root.Q<Label>("empty-copy").text = message;
            ShowOnly(root.Q("empty-screen"), true, true);
        }

        private void OnBack()
        {
            if (topicScreen != null && !topicScreen.ClassListContains("hidden") && activeCategory.HasValue)
            {
                ShowTopicCategories();
                return;
            }

            ShowMenu();
        }

        private void SetStatus(string labelName, string message, bool? success)
        {
            Label label = root.Q<Label>(labelName);
            label.text = message;
            label.EnableInClassList("success", success == true);
            label.EnableInClassList("error", success == false);
        }

        private void ResetGameScroll(string screenName)
        {
            ScrollView scrollView = root?.Q<ScrollView>(screenName);
            if (scrollView == null)
            {
                return;
            }

            scrollView.scrollOffset = Vector2.zero;
            scrollView.schedule.Execute(() => scrollView.scrollOffset = Vector2.zero);
        }

        private static void RecordProgress(TopicActivity activity, string itemId)
        {
            if (!string.IsNullOrWhiteSpace(itemId))
            {
                TopicProgressService.RecordSelectedActivity(activity, itemId);
            }
        }

        private static void Shuffle<T>(IList<T> values)
        {
            for (int i = values.Count - 1; i > 0; i--)
            {
                int index = UnityEngine.Random.Range(0, i + 1);
                (values[i], values[index]) = (values[index], values[i]);
            }
        }
    }
}
