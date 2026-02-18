#if UNITY_EDITOR
using System;
using BalkanSpeak.MakeSentence;
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.Quiz;
using BalkanSpeak.WordCards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using BalkanSpeak.UI;
using Object = UnityEngine.Object;

public static class MainMenuUiBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/Main Menu/Create Base Menu UI In Active Scene";

    [MenuItem(MenuPath)]
    public static void CreateBaseMenuUiInActiveScene()
    {
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("[MainMenu] Active scene is not valid.");
            return;
        }

        EnsureEventSystemExists();
        EnsureWordCardsModuleExists();
        EnsureQuizModuleExists();
        EnsureMakeSentenceModuleExists();
        EnsureCompareTranslationModuleExists();

        GameObject managerRoot = GameObject.Find("MainSceneWindowsManager");
        if (managerRoot == null)
        {
            managerRoot = new GameObject("MainSceneWindowsManager");
        }

        if (managerRoot.GetComponent<MainSceneWindowsManager>() == null)
        {
            managerRoot.AddComponent<MainSceneWindowsManager>();
        }

        Transform existingCanvas = managerRoot.transform.Find("MainMenuCanvas");
        if (existingCanvas != null)
        {
            Object.DestroyImmediate(existingCanvas.gameObject);
        }

        BuildUi(managerRoot.transform);
        Selection.activeGameObject = managerRoot;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[MainMenu] Base menu UI created in active scene.");
    }

    private static void BuildUi(Transform parent)
    {
        GameObject canvasObject = CreateUiObject("MainMenuCanvas", parent);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
        MobileUiLayout.ConfigureCanvasScaler(canvasScaler);

        canvasObject.AddComponent<GraphicRaycaster>();
        StretchRect(canvasObject.GetComponent<RectTransform>());

        BuildMainMenuPanel(canvasObject.transform);
        BuildPlaceholderPanel(canvasObject.transform);
        BuildBackButton(canvasObject.transform);
    }

    private static void BuildMainMenuPanel(Transform parent)
    {
        GameObject panel = CreateUiObject("MainMenuPanel", parent);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.34f, 0.18f);
        panelRect.anchorMax = new Vector2(0.66f, 0.82f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        MobileUiLayout.AttachSafeArea(panel, 16f, 16f, 16f, 16f);

        Image panelBackground = panel.AddComponent<Image>();
        panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.94f);

        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 24, 24);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI title = CreateText("MenuTitle", panel.transform, "Choose Mini Game", 38, TextAnchor.MiddleCenter);
        title.color = Color.white;
        LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredHeight = 72f;

        CreateMenuButton(panel.transform, "OpenWordCardsButton", "Word Cards");
        CreateMenuButton(panel.transform, "OpenQuizButton", "Quiz");
        CreateMenuButton(panel.transform, "OpenMakeSentenceButton", "Make a Sentence");
        CreateMenuButton(panel.transform, "OpenCompareTranslationButton", "Compare Translation");
    }

    private static void BuildPlaceholderPanel(Transform parent)
    {
        GameObject panel = CreateUiObject("PlaceholderPanel", parent);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.34f, 0.30f);
        panelRect.anchorMax = new Vector2(0.66f, 0.70f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        MobileUiLayout.AttachSafeArea(panel, 16f, 16f, 16f, 16f);

        Image panelBackground = panel.AddComponent<Image>();
        panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.94f);

        TextMeshProUGUI text = CreateText("PlaceholderText", panel.transform, "Coming soon", 34, TextAnchor.MiddleCenter);
        text.color = Color.white;
        StretchRect(text.rectTransform);
    }

    private static void BuildBackButton(Transform parent)
    {
        Button backButton = CreateMenuButton(parent, "BackToMenuButton", "Back To Menu");
        RectTransform buttonRect = backButton.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0f, 1f);
        buttonRect.anchorMax = new Vector2(0f, 1f);
        buttonRect.pivot = new Vector2(0f, 1f);
        Vector4 safeInsets = MobileUiLayout.GetSafeAreaInsets();
        buttonRect.anchoredPosition = new Vector2(24f + safeInsets.x, -(24f + safeInsets.w));
        buttonRect.sizeDelta = new Vector2(240f, 64f);
    }

    private static Button CreateMenuButton(Transform parent, string objectName, string label)
    {
        Button button = CreateButton(parent, objectName, label, out TextMeshProUGUI buttonText);
        buttonText.fontSize = 25;
        LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 74f;
        return button;
    }

    private static Button CreateButton(Transform parent, string objectName, string buttonLabel, out TextMeshProUGUI buttonText)
    {
        GameObject buttonObject = CreateUiObject(objectName, parent);
        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.17f, 0.38f, 0.56f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;

        buttonText = CreateText("Label", buttonObject.transform, buttonLabel, 19, TextAnchor.MiddleCenter);
        buttonText.color = Color.white;
        StretchRect(buttonText.rectTransform);
        return button;
    }

    private static TextMeshProUGUI CreateText(string objectName, Transform parent, string content, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = CreateUiObject(objectName, parent);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = ResolveDefaultFont();
        text.fontSize = fontSize;
        text.alignment = ConvertAlignment(alignment);
        text.text = content;
        text.color = Color.white;
        text.richText = false;
            text.overflowMode = TextOverflowModes.Overflow;
        return text;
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
        if (Object.FindFirstObjectByType<EventSystem>() != null)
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

    private static void EnsureWordCardsModuleExists()
    {
        if (Object.FindFirstObjectByType<WordCardMiniGame>() != null)
        {
            return;
        }

        GameObject moduleRoot = new GameObject("WordCardsModule");
        moduleRoot.AddComponent<WordCardMiniGame>();
    }

    private static void EnsureQuizModuleExists()
    {
        if (Object.FindFirstObjectByType<QuizMiniGame>() != null)
        {
            return;
        }

        GameObject moduleRoot = new GameObject("QuizModule");
        moduleRoot.AddComponent<QuizMiniGame>();
    }

    private static void EnsureMakeSentenceModuleExists()
    {
        if (Object.FindFirstObjectByType<MakeSentenceMiniGame>() != null)
        {
            return;
        }

        GameObject moduleRoot = new GameObject("MakeSentenceModule");
        moduleRoot.AddComponent<MakeSentenceMiniGame>();
    }

    private static void EnsureCompareTranslationModuleExists()
    {
        if (Object.FindFirstObjectByType<CompareTranslationMiniGame>() != null)
        {
            return;
        }

        GameObject moduleRoot = new GameObject("CompareTranslationModule");
        moduleRoot.AddComponent<CompareTranslationMiniGame>();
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
}
#endif
