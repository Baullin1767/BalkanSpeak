using BalkanSpeak.MakeSentence;
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.Quiz;
using BalkanSpeak.WordCards;
using BalkanSpeak.Topics;
using UnityEngine;
using UnityEngine.UI;

using TMPro;
public sealed class MainSceneWindowsManager : MonoBehaviour
{
    [SerializeField] private string mainMenuPanelName = "MainMenuPanel";
    [SerializeField] private string placeholderPanelName = "PlaceholderPanel";
    [SerializeField] private string placeholderTextName = "PlaceholderText";
    [SerializeField] private string backToMenuButtonName = "BackToMenuButton";
    [SerializeField] private string changeTopicButtonName = "ChangeTopicButton";
    [SerializeField] private string changeTopicButtonText = "Change Topic";

    [SerializeField] private string openWordCardsButtonName = "OpenWordCardsButton";
    [SerializeField] private string openQuizButtonName = "OpenQuizButton";
    [SerializeField] private string openMakeSentenceButtonName = "OpenMakeSentenceButton";
    [SerializeField] private string openCompareTranslationButtonName = "OpenCompareTranslationButton";

    [Header("Module Prefabs")]
    [SerializeField] private WordCardMiniGame wordCardsPrefab;
    [SerializeField] private QuizMiniGame quizPrefab;
    [SerializeField] private MakeSentenceMiniGame makeSentencePrefab;
    [SerializeField] private CompareTranslationMiniGame compareTranslationPrefab;

    private GameObject mainMenuPanel;
    private GameObject placeholderPanel;
    private TextMeshProUGUI placeholderText;
    private Button backToMenuButton;
    private Button changeTopicButton;
    private Button openWordCardsButton;
    private Button openQuizButton;
    private Button openMakeSentenceButton;
    private Button openCompareTranslationButton;
    private WordCardMiniGame wordCardsModule;
    private QuizMiniGame quizModule;
    private MakeSentenceMiniGame makeSentenceModule;
    private CompareTranslationMiniGame compareTranslationModule;
    private TopicSelectionManager topicSelectionModule;
    private bool hasConfirmedTopics;
    private bool initialized;

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (initialized)
        {
            return;
        }

        initialized = true;
        if (!TryBindUi())
        {
            Debug.LogError("[MainMenu] UI is missing. Run Tools/BalkanSpeak/Main Menu/Create Base Menu UI In Active Scene.");
            return;
        }

        EnsureTopicSelectionModule();
        EnsureWordCardsModule();
        EnsureQuizModule();
        EnsureMakeSentenceModule();
        EnsureCompareTranslationModule();
        BindUiEvents();
        ShowTopicSelection();
    }

    private bool TryBindUi()
    {
        mainMenuPanel = FindObjectByName(mainMenuPanelName);
        placeholderPanel = FindObjectByName(placeholderPanelName);
        placeholderText = FindComponentByName<TextMeshProUGUI>(placeholderTextName);
        backToMenuButton = FindComponentByName<Button>(backToMenuButtonName);
        changeTopicButton = FindComponentByName<Button>(changeTopicButtonName);
        EnsureChangeTopicButton();

        openWordCardsButton = FindComponentByName<Button>(openWordCardsButtonName);
        openQuizButton = FindComponentByName<Button>(openQuizButtonName);
        openMakeSentenceButton = FindComponentByName<Button>(openMakeSentenceButtonName);
        openCompareTranslationButton = FindComponentByName<Button>(openCompareTranslationButtonName);

        return mainMenuPanel != null
               && placeholderPanel != null
               && placeholderText != null
               && backToMenuButton != null
               && openWordCardsButton != null
               && openQuizButton != null
               && openMakeSentenceButton != null
               && openCompareTranslationButton != null;
    }

    private void EnsureTopicSelectionModule()
    {
        topicSelectionModule = FindFirstObjectByType<TopicSelectionManager>();
        if (topicSelectionModule != null)
        {
            topicSelectionModule.OnTopicsConfirmed -= OnTopicsConfirmed;
            topicSelectionModule.OnTopicsConfirmed += OnTopicsConfirmed;
            return;
        }

        GameObject moduleRoot = new GameObject("TopicSelectionModule");
        topicSelectionModule = moduleRoot.AddComponent<TopicSelectionManager>();
        topicSelectionModule.OnTopicsConfirmed += OnTopicsConfirmed;
    }

    private void EnsureWordCardsModule()
    {
        wordCardsModule = FindFirstObjectByType<WordCardMiniGame>();
        if (wordCardsModule != null)
        {
            return;
        }

        if (wordCardsPrefab != null)
        {
            wordCardsModule = Instantiate(wordCardsPrefab, transform);
            wordCardsModule.gameObject.name = "WordCardsModule";
        }
        else
        {
            GameObject moduleRoot = new GameObject("WordCardsModule");
            wordCardsModule = moduleRoot.AddComponent<WordCardMiniGame>();
        }
    }

    private void EnsureQuizModule()
    {
        quizModule = FindFirstObjectByType<QuizMiniGame>();
        if (quizModule != null)
        {
            return;
        }

        if (quizPrefab != null)
        {
            quizModule = Instantiate(quizPrefab, transform);
            quizModule.gameObject.name = "QuizModule";
        }
        else
        {
            GameObject moduleRoot = new GameObject("QuizModule");
            quizModule = moduleRoot.AddComponent<QuizMiniGame>();
        }
    }

    private void EnsureMakeSentenceModule()
    {
        makeSentenceModule = FindFirstObjectByType<MakeSentenceMiniGame>();
        if (makeSentenceModule != null)
        {
            return;
        }

        if (makeSentencePrefab != null)
        {
            makeSentenceModule = Instantiate(makeSentencePrefab, transform);
            makeSentenceModule.gameObject.name = "MakeSentenceModule";
        }
        else
        {
            GameObject moduleRoot = new GameObject("MakeSentenceModule");
            makeSentenceModule = moduleRoot.AddComponent<MakeSentenceMiniGame>();
        }
    }

    private void EnsureCompareTranslationModule()
    {
        compareTranslationModule = FindFirstObjectByType<CompareTranslationMiniGame>();
        if (compareTranslationModule != null)
        {
            return;
        }

        if (compareTranslationPrefab != null)
        {
            compareTranslationModule = Instantiate(compareTranslationPrefab, transform);
            compareTranslationModule.gameObject.name = "CompareTranslationModule";
        }
        else
        {
            GameObject moduleRoot = new GameObject("CompareTranslationModule");
            compareTranslationModule = moduleRoot.AddComponent<CompareTranslationMiniGame>();
        }
    }

    private void BindUiEvents()
    {
        RebindButton(backToMenuButton, ShowMainMenu);
        RebindButton(openWordCardsButton, ShowWordCards);
        RebindButton(openQuizButton, ShowQuiz);
        RebindButton(openMakeSentenceButton, ShowMakeSentence);
        RebindButton(openCompareTranslationButton, ShowCompareTranslation);
        RebindButton(changeTopicButton, ShowTopicSelection);
    }

    private void EnsureChangeTopicButton()
    {
        if (changeTopicButton != null || backToMenuButton == null)
        {
            return;
        }

        Transform parent = backToMenuButton.transform.parent;
        if (parent == null)
        {
            return;
        }

        GameObject clone = Instantiate(backToMenuButton.gameObject, parent);
        clone.name = changeTopicButtonName;

        RectTransform backRect = backToMenuButton.GetComponent<RectTransform>();
        RectTransform cloneRect = clone.GetComponent<RectTransform>();
        if (backRect != null && cloneRect != null)
        {
            cloneRect.anchorMin = backRect.anchorMin;
            cloneRect.anchorMax = backRect.anchorMax;
            cloneRect.pivot = backRect.pivot;
            cloneRect.sizeDelta = backRect.sizeDelta;
            cloneRect.anchoredPosition = backRect.anchoredPosition + new Vector2(0f, -backRect.rect.height - 20f);
        }

        TextMeshProUGUI label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.text = changeTopicButtonText;
        }

        changeTopicButton = clone.GetComponent<Button>();
        clone.SetActive(false);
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

    private void OnTopicsConfirmed()
    {
        hasConfirmedTopics = true;
        ResetAllModules();
        ShowMainMenu();
    }

    private void ResetAllModules()
    {
        if (wordCardsModule != null)
        {
            wordCardsModule.ResetModule();
        }

        if (quizModule != null)
        {
            quizModule.ResetModule();
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.ResetModule();
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.ResetModule();
        }
    }

    public void ShowTopicSelection()
    {
        SetActiveSafe(mainMenuPanel, false);
        SetActiveSafe(placeholderPanel, false);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, false);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, false);

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(false);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(false);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(false);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(false);
        }

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(true);
            topicSelectionModule.ResetModule();
        }
    }

    public void ShowMainMenu()
    {
        SetActiveSafe(mainMenuPanel, true);
        SetActiveSafe(placeholderPanel, false);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, false);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, hasConfirmedTopics);

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(false);
        }

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(false);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(false);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(false);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(false);
        }
    }

    public void ShowWordCards()
    {
        if (!CanOpenSelectedTopics())
        {
            ShowTopicSelection();
            return;
        }

        SetActiveSafe(mainMenuPanel, false);
        SetActiveSafe(placeholderPanel, false);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, true);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, hasConfirmedTopics);

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(false);
        }

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(true);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(false);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(false);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(false);
        }
    }

    public void ShowQuiz()
    {
        if (!CanOpenSelectedTopics())
        {
            ShowTopicSelection();
            return;
        }

        SetActiveSafe(mainMenuPanel, false);
        SetActiveSafe(placeholderPanel, false);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, true);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, hasConfirmedTopics);

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(false);
        }

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(false);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(true);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(false);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(false);
        }
    }

    public void ShowMakeSentence()
    {
        if (!CanOpenSelectedTopics())
        {
            ShowTopicSelection();
            return;
        }

        SetActiveSafe(mainMenuPanel, false);
        SetActiveSafe(placeholderPanel, false);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, true);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, hasConfirmedTopics);

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(false);
        }

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(false);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(false);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(true);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(false);
        }
    }

    public void ShowCompareTranslation()
    {
        if (!CanOpenSelectedTopics())
        {
            ShowTopicSelection();
            return;
        }

        SetActiveSafe(mainMenuPanel, false);
        SetActiveSafe(placeholderPanel, false);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, true);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, hasConfirmedTopics);

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(false);
        }

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(false);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(false);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(false);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(true);
        }
    }

    private void ShowPlaceholder(string gameName)
    {
        SetActiveSafe(mainMenuPanel, false);
        SetActiveSafe(placeholderPanel, true);
        SetActiveSafe(backToMenuButton == null ? null : backToMenuButton.gameObject, true);
        SetActiveSafe(changeTopicButton == null ? null : changeTopicButton.gameObject, hasConfirmedTopics);

        if (topicSelectionModule != null)
        {
            topicSelectionModule.gameObject.SetActive(false);
        }

        if (wordCardsModule != null)
        {
            wordCardsModule.gameObject.SetActive(false);
        }

        if (quizModule != null)
        {
            quizModule.gameObject.SetActive(false);
        }

        if (makeSentenceModule != null)
        {
            makeSentenceModule.gameObject.SetActive(false);
        }

        if (compareTranslationModule != null)
        {
            compareTranslationModule.gameObject.SetActive(false);
        }

        if (placeholderText != null)
        {
            placeholderText.text = $"{gameName}\nComing soon";
        }
    }

    private static bool CanOpenSelectedTopics()
    {
        return TopicSelectionState.HasSelection
               && TopicProgressService.AreAllUnlocked(TopicSelectionState.SelectedTopics);
    }

    private GameObject FindObjectByName(string objectName)
    {
        Transform target = FindChildRecursive(transform, objectName);
        return target == null ? null : target.gameObject;
    }

    private T FindComponentByName<T>(string objectName) where T : Component
    {
        Transform target = FindChildRecursive(transform, objectName);
        return target == null ? null : target.GetComponent<T>();
    }

    private static Transform FindChildRecursive(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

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

    private static void SetActiveSafe(GameObject target, bool value)
    {
        if (target != null)
        {
            target.SetActive(value);
        }
    }
}
