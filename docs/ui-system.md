# UI System

[← Back to Documentation Index](./README.md)

---

## MainSceneWindowsManager

**File:** `UI/Windows/MainSceneWindowsManager.cs` (401 lines)
**Namespace:** `BalkanSpeak.UI`

The scene-level orchestrator that manages navigation between the main menu and all four mini-game modules.

### Responsibilities

1. Binds to UI elements in the scene hierarchy by name
2. Lazy-instantiates mini-game module prefabs
3. Switches between main menu and individual modules
4. Handles "Back to Menu" navigation

### Module Switching

```csharp
// Deactivate all modules, activate one
public void ShowWordCards()
{
    HideAllModules();
    EnsureWordCardsModule();
    _wordCardsModule.gameObject.SetActive(true);
}

public void ShowMainMenu()
{
    HideAllModules();
    _mainMenuPanel.SetActive(true);
}
```

### UI Element Discovery

Uses recursive child search by name:

```csharp
Transform FindChildRecursive(Transform parent, string name)
```

### Expected UI Names (Serialized)

| Name | Type | Purpose |
|------|------|---------|
| `MainMenuPanel` | Panel | Main menu container |
| `PlaceholderPanel` | Panel | Fallback/placeholder |
| `OpenWordCardsButton` | Button | Navigate to WordCards |
| `OpenQuizButton` | Button | Navigate to Quiz |
| `OpenMakeSentenceButton` | Button | Navigate to MakeSentence |
| `OpenCompareTranslationButton` | Button | Navigate to CompareTranslation |
| `BackToMenuButton` | Button | Return to main menu |
| `PlaceholderText` | Text | Placeholder display text |

### Module Prefab References

The manager holds optional references to module prefabs:

| Field | Prefab |
|-------|--------|
| `_wordCardsPrefab` | `WordCardsModule.prefab` |
| `_quizPrefab` | `QuizModule.prefab` |
| `_makeSentencePrefab` | `MakeSentenceModule.prefab` |
| `_compareTranslationPrefab` | `CompareTranslationModule.prefab` |

If a prefab reference is null, the manager creates an empty GameObject and adds the component dynamically.

---

## Prefabs

All UI prefabs are under `Assets/BalkanSpeak/Prefabs/`.

| Prefab | Path | Size | Description |
|--------|------|------|-------------|
| AppEntryPoint | `Root/AppEntryPoint.prefab` | — | Bootstrap object for _LoadingScene |
| LoadingScreenView | `UI/LoadingScreenView.prefab` | 8.7 KB | Loading screen overlay |
| WordCardsModule | `UI/Modules/WordCardsModule.prefab` | 83 KB | Full WordCards mini-game UI |
| QuizModule | `UI/Modules/QuizModule.prefab` | 78 KB | Full Quiz mini-game UI |
| MakeSentenceModule | `UI/Modules/MakeSentenceModule.prefab` | 56 KB | Full MakeSentence mini-game UI |
| CompareTranslationModule | `UI/Modules/CompareTranslationModule.prefab` | 111 KB | Full CompareTranslation mini-game UI |

---

## Mobile Layout System

### MobileUiLayout

**File:** `UI/Mobile/MobileUiLayout.cs` (52 lines)
**Namespace:** `BalkanSpeak.UI`

Static utility class for configuring responsive Canvas scaling.

#### Reference Resolutions

| Orientation | Resolution | Match Mode |
|-------------|-----------|------------|
| **Portrait** (height ≥ width) | 1080 × 1920 | matchWidthOrHeight = 0 (match width) |
| **Landscape** (width > height) | 1920 × 1080 | matchWidthOrHeight = 1 (match height) |

#### Methods

```csharp
// Configure a CanvasScaler based on current orientation
static void ConfigureCanvasScaler(CanvasScaler scaler)

// Add MobileSafeArea component with insets
static void AttachSafeArea(GameObject target, float left, float right, float top, float bottom)

// Get current device safe area insets as Vector4(left, right, top, bottom)
static Vector4 GetSafeAreaInsets()
```

---

### MobileSafeArea

**File:** `UI/Mobile/MobileSafeArea.cs` (65 lines)
**Namespace:** `BalkanSpeak.UI`

MonoBehaviour component that adjusts a RectTransform to respect device notches and safe areas.

#### Properties (Serialized)

| Field | Type | Description |
|-------|------|-------------|
| `leftPadding` | float | Extra left inset (pixels) |
| `rightPadding` | float | Extra right inset (pixels) |
| `topPadding` | float | Extra top inset (pixels) |
| `bottomPadding` | float | Extra bottom inset (pixels) |

#### Behavior

- On `Start()` and every `Update()`, checks if screen dimensions changed
- If changed, recalculates safe area anchors and applies to RectTransform
- Uses `Screen.safeArea` to get the device's safe rect
- Converts to normalized anchor coordinates and applies padding offsets

#### Usage

Attached to panels that need notch awareness. Typically configured via `MobileUiLayout.AttachSafeArea()`.

---

## UI Construction Patterns

### Prefab-Based (Primary)

Mini-game modules are pre-built as prefabs with all UI elements named consistently. The module's `TryBindExistingUi()` method finds elements by name:

```csharp
bool TryBindExistingUi()
{
    _titleText = FindChildRecursive(transform, "QuizTitleText")?.GetComponent<TextMeshProUGUI>();
    _questionText = FindChildRecursive(transform, "QuizQuestionText")?.GetComponent<TextMeshProUGUI>();
    // ... etc
    return allFound;
}
```

### Procedural Fallback

If `TryBindExistingUi()` fails (no prefab loaded), each module's `BuildUi()` method creates the entire Canvas hierarchy programmatically:

```csharp
void BuildUi()
{
    // Create Canvas
    var canvas = gameObject.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

    // Create CanvasScaler
    var scaler = gameObject.AddComponent<CanvasScaler>();
    MobileUiLayout.ConfigureCanvasScaler(scaler);

    // Create panels, buttons, text, etc.
    // ...
}
```

This dual approach ensures modules work both when instantiated from prefabs and when created dynamically.

---

## Navigation Flow

```
┌─────────────────────────┐
│       Main Menu         │
│                         │
│  [Word Cards]           │──→ WordCardMiniGame
│  [Quiz]                 │──→ QuizMiniGame
│  [Make Sentence]        │──→ MakeSentenceMiniGame
│  [Compare Translation]  │──→ CompareTranslationMiniGame
│                         │
└─────────────────────────┘
         ↑
         │ [Back to Menu]
         │
    Every module has a
    back button that
    returns here
```

Each module is activated/deactivated via `SetActive(true/false)` — no scene loading involved. All modules exist within `MainScene`.
