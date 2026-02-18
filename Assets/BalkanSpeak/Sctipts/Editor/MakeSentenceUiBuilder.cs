#if UNITY_EDITOR
using System;
using BalkanSpeak.MakeSentence;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using BalkanSpeak.UI;
using Object = UnityEngine.Object;

public static class MakeSentenceUiBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/Make Sentence/Create Base Make Sentence UI In Active Scene";

    [MenuItem(MenuPath)]
    public static void CreateBaseMakeSentenceUiInActiveScene()
    {
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("[MakeSentence] Active scene is not valid.");
            return;
        }

        EnsureEventSystemExists();

        GameObject moduleRoot = GameObject.Find("MakeSentenceModule");
        if (moduleRoot == null)
        {
            moduleRoot = new GameObject("MakeSentenceModule");
        }

        if (moduleRoot.GetComponent<MakeSentenceMiniGame>() == null)
        {
            moduleRoot.AddComponent<MakeSentenceMiniGame>();
        }

        Transform existingCanvas = moduleRoot.transform.Find("MakeSentenceCanvas");
        if (existingCanvas != null)
        {
            Object.DestroyImmediate(existingCanvas.gameObject);
        }

        BuildUi(moduleRoot.transform);
        Selection.activeGameObject = moduleRoot;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[MakeSentence] Base UI created in active scene.");
    }

    private static void BuildUi(Transform parent)
    {
        TMP_FontAsset font = ResolveDefaultFont();

        GameObject canvasObject = CreateUiObject("MakeSentenceCanvas", parent);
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

        CreateText("MakeSentenceTitleText", panelObject.transform, "Make a Sentence", font, 40, TextAnchor.MiddleCenter, Color.white, 72f);
        CreateText("PromptText", panelObject.transform, "Arrange the sentence:", font, 30, TextAnchor.MiddleCenter, Color.white, 72f);
        CreateText("SentenceLineText", panelObject.transform, "____", font, 34, TextAnchor.MiddleCenter, Color.white, 88f);

        GameObject controlsRow = CreateUiObject("ControlsRow", panelObject.transform);
        HorizontalLayoutGroup controlsLayout = controlsRow.AddComponent<HorizontalLayoutGroup>();
        controlsLayout.spacing = 10f;
        controlsLayout.childControlWidth = true;
        controlsLayout.childControlHeight = true;
        controlsLayout.childForceExpandWidth = true;
        controlsLayout.childForceExpandHeight = false;

        CreateActionButton(controlsRow.transform, "UndoButton", "Undo", font);
        CreateActionButton(controlsRow.transform, "ClearButton", "Clear", font);
        CreateActionButton(controlsRow.transform, "NextSentenceButton", "Next Sentence", font);

        GameObject bankArea = CreateUiObject("WordBankArea", panelObject.transform);
        LayoutElement bankAreaLayout = bankArea.AddComponent<LayoutElement>();
        bankAreaLayout.flexibleHeight = 1f;
        bankAreaLayout.minHeight = 260f;

        Image bankBackground = bankArea.AddComponent<Image>();
        bankBackground.color = new Color(0.09f, 0.15f, 0.24f, 0.8f);

        GameObject bankContent = CreateUiObject("WordBankContent", bankArea.transform);
        RectTransform bankContentRect = bankContent.GetComponent<RectTransform>();
        StretchRect(bankContentRect);

        GridLayoutGroup gridLayout = bankContent.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(300f, 68f);
        gridLayout.spacing = new Vector2(10f, 10f);
        gridLayout.padding = new RectOffset(16, 16, 16, 16);
        gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
        gridLayout.childAlignment = TextAnchor.UpperLeft;
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = Screen.height >= Screen.width ? 2 : 3;

        CreateText(
            "MakeSentenceStatusText",
            panelObject.transform,
            "Tap words in correct order.",
            font,
            20,
            TextAnchor.MiddleCenter,
            new Color(0.75f, 0.98f, 0.79f, 1f),
            46f);
    }

    private static void CreateActionButton(Transform parent, string objectName, string label, TMP_FontAsset font)
    {
        Button button = CreateButton(parent, objectName, label, font, 22, new Color(0.17f, 0.38f, 0.56f, 1f));
        LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 64f;
        layout.minHeight = 64f;
    }

    private static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        TMP_FontAsset font,
        int fontSize,
        Color backgroundColor)
    {
        GameObject buttonObject = CreateUiObject(objectName, parent);
        Image background = buttonObject.AddComponent<Image>();
        background.color = backgroundColor;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;

        TextMeshProUGUI labelText = CreateTextObject("Label", buttonObject.transform, label, font, fontSize, TextAnchor.MiddleCenter);
        labelText.color = Color.white;
        StretchRect(labelText.rectTransform);
        return button;
    }

    private static void CreateText(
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
