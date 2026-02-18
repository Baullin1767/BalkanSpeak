#if UNITY_EDITOR
using System;
using BalkanSpeak.CompareTranslation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using BalkanSpeak.UI;
using Object = UnityEngine.Object;

public static class CompareTranslationUiBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/Compare Translation/Create Base UI In Active Scene";

    [MenuItem(MenuPath)]
    public static void CreateBaseUiInActiveScene()
    {
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("[CompareTranslation] Active scene is not valid.");
            return;
        }

        EnsureEventSystemExists();

        GameObject moduleRoot = GameObject.Find("CompareTranslationModule");
        if (moduleRoot == null)
        {
            moduleRoot = new GameObject("CompareTranslationModule");
        }

        if (moduleRoot.GetComponent<CompareTranslationMiniGame>() == null)
        {
            moduleRoot.AddComponent<CompareTranslationMiniGame>();
        }

        Transform existingCanvas = moduleRoot.transform.Find("CompareTranslationCanvas");
        if (existingCanvas != null)
        {
            Object.DestroyImmediate(existingCanvas.gameObject);
        }

        BuildUi(moduleRoot.transform);
        Selection.activeGameObject = moduleRoot;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[CompareTranslation] Base UI created in active scene.");
    }

    private static void BuildUi(Transform parent)
    {
        TMP_FontAsset font = ResolveDefaultFont();

        GameObject canvasObject = CreateUiObject("CompareTranslationCanvas", parent);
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

        CreateText("CompareTranslationTitleText", panelObject.transform, "Compare Translation", font, 40, TextAnchor.MiddleCenter, Color.white, 72f);
        CreateText(
            "CompareTranslationInstructionText",
            panelObject.transform,
            "Match Serbian words with Russian translations.",
            font,
            24,
            TextAnchor.MiddleCenter,
            Color.white,
            54f);

        GameObject columnsHeader = CreateUiObject("ColumnsHeader", panelObject.transform);
        HorizontalLayoutGroup headerLayout = columnsHeader.AddComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 12f;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = true;
        headerLayout.childForceExpandHeight = false;
        LayoutElement headersLayout = columnsHeader.AddComponent<LayoutElement>();
        headersLayout.preferredHeight = 44f;

        CreateText("SerbianHeader", columnsHeader.transform, "Serbian", font, 24, TextAnchor.MiddleCenter, Color.white, 44f);
        CreateText("RussianHeader", columnsHeader.transform, "Russian", font, 24, TextAnchor.MiddleCenter, Color.white, 44f);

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

        for (int i = 0; i < 4; i++)
        {
            int buttonNumber = i + 1;
            CreateChoiceButton(leftColumn.transform, $"LeftButton{buttonNumber}", $"LeftLabel{buttonNumber}", "-", font);
            CreateChoiceButton(rightColumn.transform, $"RightButton{buttonNumber}", $"RightLabel{buttonNumber}", "-", font);
        }

        Button nextButton = CreateChoiceButton(panelObject.transform, "NextCompareRoundButton", "Label", "Next Round", font);
        LayoutElement nextLayout = nextButton.gameObject.AddComponent<LayoutElement>();
        nextLayout.preferredHeight = 64f;

        CreateText(
            "CompareTranslationStatusText",
            panelObject.transform,
            "Select a pair.",
            font,
            20,
            TextAnchor.MiddleCenter,
            new Color(0.75f, 0.98f, 0.79f, 1f),
            46f);
    }

    private static Button CreateChoiceButton(Transform parent, string objectName, string labelName, string labelText, TMP_FontAsset font)
    {
        GameObject buttonObject = CreateUiObject(objectName, parent);
        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.17f, 0.38f, 0.56f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;

        LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 84f;

        TextMeshProUGUI label = CreateTextObject(labelName, buttonObject.transform, labelText, font, 24, TextAnchor.MiddleCenter);
        label.color = Color.white;
        StretchRect(label.rectTransform);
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
