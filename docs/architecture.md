# Architecture Overview

[← Back to Documentation Index](./README.md)

---

## Clean Architecture Layers

The project follows a layered Clean Architecture pattern. All scripts reside under `Assets/BalkanSpeak/Sctipts/`.

```
┌──────────────────────────────────────────────┐
│                  UI Layer                     │
│  MainSceneWindowsManager, MobileUiLayout,    │
│  MobileSafeArea                              │
├──────────────────────────────────────────────┤
│              Features Layer                   │
│  WordCardMiniGame, QuizMiniGame,             │
│  MakeSentenceMiniGame,                       │
│  CompareTranslationMiniGame                  │
├──────────────────────────────────────────────┤
│            Core / Domain Layer                │
│  WordRecord, WordDeckService,                │
│  AddWordResult, Enums                        │
├──────────────────────────────────────────────┤
│          Infrastructure Layer                 │
│  SeedWordConfigLoader, UserWordStorage,      │
│  Config loaders per mini-game                │
└──────────────────────────────────────────────┘
```

### Layer Rules

- **Domain** has no Unity dependencies (pure C# entities and services)
- **Infrastructure** depends on Unity's `Resources.Load` and file I/O
- **Features** contain MonoBehaviours that wire domain logic to UI
- **UI** manages scene-level navigation and mobile responsiveness

---

## Bootstrap Flow

### Scene 1: `_LoadingScene` (Build Index 0)

The app starts here. `AppEntryPoint.cs` is attached to a root GameObject.

```csharp
// AppEntryPoint.cs
public class AppEntryPoint : MonoBehaviour
{
    private IEnumerator LoadMainScene()
    {
        AsyncOperation loadOp = SceneManager.LoadSceneAsync("MainScene", LoadSceneMode.Single);
        while (!loadOp.isDone) yield return null;
    }
}
```

**Flow:**
1. Unity loads `_LoadingScene` (build index 0)
2. `AppEntryPoint` starts a coroutine to async-load `MainScene`
3. Once loaded, `_LoadingScene` is unloaded (Single mode)

### Scene 2: `MainScene` (Build Index 1)

Contains the full gameplay UI. `MainSceneWindowsManager` initializes and manages all four mini-game modules.

**Initialization sequence:**
1. `MainSceneWindowsManager.Initialize()` runs
2. Binds to existing UI elements via recursive name search
3. Lazy-instantiates module prefabs (or creates empty GameObjects)
4. Each mini-game module runs its own `InitializeModule()` with guard checks
5. Main menu is displayed by default

---

## Namespace Organization

| Namespace | Location | Contains |
|-----------|----------|----------|
| `BalkanSpeak.WordCards` | Core + Features/WordCards | WordRecord, WordDeckService, WordCardMiniGame |
| `BalkanSpeak.Quiz` | Features/Quiz | QuizMiniGame, QuizQuestionRecord, QuizQuestionConfig |
| `BalkanSpeak.MakeSentence` | Features/MakeASentence | MakeSentenceMiniGame, MakeSentencePuzzleRecord |
| `BalkanSpeak.CompareTranslation` | Features/CompareTranslation | CompareTranslationMiniGame, CompareTranslationPairRecord |
| `BalkanSpeak.UI` | UI/ | MainSceneWindowsManager, MobileUiLayout, MobileSafeArea |

---

## Key Architectural Patterns

### 1. No Dependency Injection

The project does **not** use a DI container (Zenject is available but unused). Instead, components are discovered via:

```csharp
FindFirstObjectByType<T>()
```

And child objects are found by name:

```csharp
FindChildRecursive(parent, "ButtonName")
```

### 2. Lazy Module Instantiation

Each mini-game module is instantiated only when first accessed:

```csharp
void EnsureWordCardsModule()
{
    if (_wordCardsModule != null) return;
    // Instantiate from prefab or create empty + AddComponent
}
```

### 3. Guard-Based Initialization

All modules use a boolean guard to prevent double-initialization:

```csharp
private bool _initialized;

public void InitializeModule()
{
    if (_initialized) return;
    _initialized = true;
    // ... setup
}
```

### 4. Event Rebinding Safety

UI event listeners are always cleared before binding to prevent duplicates:

```csharp
button.onClick.RemoveAllListeners();
button.onClick.AddListener(OnButtonClicked);
```

### 5. Result Objects Over Exceptions

The domain layer uses result objects instead of throwing exceptions:

```csharp
AddWordResult result = service.AddUserWord(serbian, russian);
if (!result.Success)
    ShowError(result.Message);
```

---

## Module Communication

Modules do **not** communicate directly with each other. All navigation goes through `MainSceneWindowsManager`:

```
MainMenu
    ├── [Open WordCards]  → ShowWordCards()  → activates WordCardsModule
    ├── [Open Quiz]       → ShowQuiz()       → activates QuizModule
    ├── [Open Sentence]   → ShowMakeSentence() → activates MakeSentenceModule
    └── [Open Compare]    → ShowCompareTranslation() → activates CompareTranslationModule

Each module:
    └── [Back] → ShowMainMenu() → deactivates module, shows menu
```

No shared state exists between mini-games. Each module loads its own config independently.
