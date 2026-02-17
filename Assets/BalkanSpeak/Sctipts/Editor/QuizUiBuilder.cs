#if UNITY_EDITOR
using System;
using BalkanSpeak.Quiz;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class QuizUiBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/Quiz/Create Base Quiz UI In Active Scene";

    [MenuItem(MenuPath)]
    public static void CreateBaseQuizUiInActiveScene()
    {
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("[Quiz] Active scene is not valid.");
            return;
        }

        EnsureEventSystemExists();

        GameObject quizRoot = GameObject.Find("QuizModule");
        if (quizRoot == null)
        {
            quizRoot = new GameObject("QuizModule");
        }

        if (quizRoot.GetComponent<QuizMiniGame>() == null)
        {
            quizRoot.AddComponent<QuizMiniGame>();
        }

        Transform existingCanvas = quizRoot.transform.Find("QuizCanvas");
        if (existingCanvas != null)
        {
            Object.DestroyImmediate(existingCanvas.gameObject);
        }

        BuildUi(quizRoot.transform);
        Selection.activeGameObject = quizRoot;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Quiz] Base quiz UI created in active scene.");
    }

    private static void BuildUi(Transform parent)
    {
        Font font = ResolveDefaultFont();

        GameObject canvasObject = CreateUiObject("QuizCanvas", parent);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        StretchRect(canvasObject.GetComponent<RectTransform>());

        GameObject panelObject = CreateUiObject("QuizPanel", canvasObject.transform);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.16f, 0.10f);
        panelRect.anchorMax = new Vector2(0.84f, 0.90f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelBackground = panelObject.AddComponent<Image>();
        panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.94f);

        VerticalLayoutGroup panelLayout = panelObject.AddComponent<VerticalLayoutGroup>();
        panelLayout.padding = new RectOffset(24, 24, 24, 24);
        panelLayout.spacing = 12f;
        panelLayout.childAlignment = TextAnchor.UpperCenter;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        panelLayout.childForceExpandHeight = false;

        CreateText("QuizTitleText", panelObject.transform, "Quiz", font, 40, TextAnchor.MiddleCenter, Color.white, 72f);
        CreateText("QuizQuestionText", panelObject.transform, "-", font, 34, TextAnchor.MiddleCenter, Color.white, 120f);

        for (int i = 0; i < 4; i++)
        {
            int optionNumber = i + 1;
            CreateOptionButton(panelObject.transform, font, optionNumber);
        }

        Button nextButton = CreateButton(panelObject.transform, "NextQuestionButton", "Next Question", font, 22);
        LayoutElement nextLayout = nextButton.gameObject.AddComponent<LayoutElement>();
        nextLayout.preferredHeight = 64f;

        CreateText(
            "QuizStatusText",
            panelObject.transform,
            "Choose the missing word.",
            font,
            20,
            TextAnchor.MiddleCenter,
            new Color(0.75f, 0.98f, 0.79f, 1f),
            46f);
    }

    private static void CreateOptionButton(Transform parent, Font font, int optionNumber)
    {
        Button button = CreateButton(parent, $"OptionButton{optionNumber}", string.Empty, font, 24);
        LayoutElement buttonLayout = button.gameObject.AddComponent<LayoutElement>();
        buttonLayout.preferredHeight = 72f;

        Text label = CreateTextObject($"OptionLabel{optionNumber}", button.transform, "-", font, 24, TextAnchor.MiddleCenter);
        label.color = Color.white;
        StretchRect(label.rectTransform);
    }

    private static Button CreateButton(Transform parent, string objectName, string label, Font font, int fontSize)
    {
        GameObject buttonObject = CreateUiObject(objectName, parent);
        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.17f, 0.38f, 0.56f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;

        Text labelText = CreateTextObject("Label", buttonObject.transform, label, font, fontSize, TextAnchor.MiddleCenter);
        labelText.color = Color.white;
        StretchRect(labelText.rectTransform);
        return button;
    }

    private static void CreateText(
        string objectName,
        Transform parent,
        string content,
        Font font,
        int fontSize,
        TextAnchor alignment,
        Color color,
        float preferredHeight)
    {
        Text text = CreateTextObject(objectName, parent, content, font, fontSize, alignment);
        text.color = color;
        LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = preferredHeight;
    }

    private static Text CreateTextObject(
        string objectName,
        Transform parent,
        string content,
        Font font,
        int fontSize,
        TextAnchor alignment)
    {
        GameObject textObject = CreateUiObject(objectName, parent);
        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.text = content;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static Font ResolveDefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            return font;
        }

        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font != null)
        {
            return font;
        }

        return Font.CreateDynamicFontFromOSFont("Arial", 16);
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
