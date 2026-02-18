#if UNITY_EDITOR
using System;
using BalkanSpeak.WordCards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using BalkanSpeak.UI;
using Object = UnityEngine.Object;

public static class WordCardsUiBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/WordCards/Create Base UI In Active Scene";

    [MenuItem(MenuPath)]
    public static void CreateBaseUiInActiveScene()
    {
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("[WordCards] Active scene is not valid.");
            return;
        }

        EnsureEventSystemExists();

        GameObject moduleRoot = GameObject.Find("WordCardsModule");
        if (moduleRoot == null)
        {
            moduleRoot = new GameObject("WordCardsModule");
        }

        if (moduleRoot.GetComponent<WordCardMiniGame>() == null)
        {
            moduleRoot.AddComponent<WordCardMiniGame>();
        }

        Transform existingCanvas = moduleRoot.transform.Find("WordCardsCanvas");
        if (existingCanvas != null)
        {
            Object.DestroyImmediate(existingCanvas.gameObject);
        }

        BuildUi(moduleRoot.transform);
        Selection.activeGameObject = moduleRoot;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[WordCards] Base UI created in active scene.");
    }

    private static void BuildUi(Transform parent)
    {
        GameObject canvasObject = CreateUiObject("WordCardsCanvas", parent);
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
        MobileUiLayout.AttachSafeArea(panelObject, 12f, 12f, 12f, 12f);

        Image panelBackground = panelObject.AddComponent<Image>();
        panelBackground.color = new Color(0.05f, 0.08f, 0.12f, 0.92f);

        VerticalLayoutGroup panelLayout = panelObject.AddComponent<VerticalLayoutGroup>();
        panelLayout.padding = new RectOffset(24, 24, 24, 24);
        panelLayout.spacing = 14f;
        panelLayout.childAlignment = TextAnchor.UpperCenter;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        panelLayout.childForceExpandHeight = false;

        TextMeshProUGUI titleText = CreateText("Title", panelObject.transform, "Word Cards", 40, TextAnchor.MiddleCenter);
        titleText.color = Color.white;
        LayoutElement titleLayout = titleText.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredHeight = 70f;

        CreateCardArea(panelObject.transform);
        CreateAddWordArea(panelObject.transform);
    }

    private static void CreateCardArea(Transform parent)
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

        Button currentCardButton = CreateButton(cardArea.transform, "CurrentCardButton", string.Empty, out _);
        LayoutElement cardButtonLayout = currentCardButton.gameObject.AddComponent<LayoutElement>();
        cardButtonLayout.preferredHeight = 220f;
        cardButtonLayout.minHeight = 220f;
        currentCardButton.GetComponent<Image>().color = new Color(0.12f, 0.26f, 0.45f, 1f);

        TextMeshProUGUI cardText = CreateText("CurrentWordText", currentCardButton.transform, "-", 42, TextAnchor.MiddleCenter);
        cardText.color = Color.white;
        StretchRect(cardText.rectTransform);

        Button nextWordButton = CreateButton(cardArea.transform, "NextWordButton", "Next Word", out TextMeshProUGUI nextWordLabel);
        nextWordLabel.fontSize = 22;
        LayoutElement nextButtonLayout = nextWordButton.gameObject.AddComponent<LayoutElement>();
        nextButtonLayout.preferredHeight = 64f;
        nextButtonLayout.minHeight = 64f;
    }

    private static void CreateAddWordArea(Transform parent)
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

        CreateInputField(inputRow.transform, "SerbianInput", "Serbian word");
        CreateInputField(inputRow.transform, "RussianInput", "Russian translation");

        Button addButton = CreateButton(inputRow.transform, "AddWordButton", "Add Word", out TextMeshProUGUI buttonText);
        buttonText.fontSize = 20;
        LayoutElement addButtonLayout = addButton.gameObject.AddComponent<LayoutElement>();
        addButtonLayout.preferredWidth = 180f;
        addButtonLayout.minHeight = 54f;

        TextMeshProUGUI statusText = CreateText("StatusText", addSection.transform, "Ready", 18, TextAnchor.MiddleCenter);
        statusText.color = new Color(0.75f, 0.98f, 0.79f, 1f);
        statusText.overflowMode = TextOverflowModes.Truncate;
    }

    private static TMP_InputField CreateInputField(Transform parent, string objectName, string placeholder)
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

    private static Button CreateButton(Transform parent, string objectName, string buttonLabel, out TextMeshProUGUI buttonText)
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
