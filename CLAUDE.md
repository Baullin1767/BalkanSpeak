# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

BalkanSpeak is a Unity 6 (6000.0.58f2) educational language learning app for Serbian and Russian vocabulary, featuring multiple mini-game modes. It targets mobile platforms with portrait/landscape responsive UI.

## Build & Development

This is a Unity project — there is no CLI build command. Open in Unity Editor (version 6000.0.58f2) or build via Unity's Build Settings.

**Solution file:** `BalkanSpeak.sln` (for Rider/Visual Studio)

**Test framework:** Unity Test Framework 1.5.1 is installed. Test assembly exists at `BalkanSpeak.WordCards.Tests.EditMode.csproj` but no active test suites yet.

**Editor tools:** Custom UI builders are accessible via **Tools > BalkanSpeak** menu in Unity Editor.

## Architecture

The project follows a layered Clean Architecture pattern:

```
AppEntryPoint (_LoadingScene)
    → loads MainScene async via UniTask
        → MainSceneWindowsManager orchestrates modules
            ├── WordCardMiniGame   (flashcards)
            ├── QuizMiniGame       (multiple choice)
            ├── MakeSentenceMiniGame (sentence construction)
            └── CompareTranslationMiniGame (translation matching)
```

### Layer Organization (under `Assets/BalkanSpeak/Sctipts/`)

Note: the `Sctipts` folder name is an intentional legacy typo — do not rename it.

- **Core/Domain/** — Business entities (`WordRecord`), enums (`WordSource`, `AddWordStatus`), and services (`WordDeckService`)
- **Core/Infrastructure/** — Data access: `SeedWordConfigLoader` loads from Resources, `UserWordStorage` persists to JSON at `Application.persistentDataPath`
- **Features/Sections/** — Each mini-game in its own folder with a `*MiniGame.cs` MonoBehaviour as the entry point
- **UI/Windows/** — `MainSceneWindowsManager` manages scene-level module switching
- **UI/Mobile/** — `MobileUiLayout` (responsive scaling) and `MobileSafeArea` (notch handling)
- **Editor/** — UI builder tools that generate UI hierarchies at edit time

### Key Patterns

- **ScriptableObject configs** for all content data (loaded from `Assets/Resources/`): `WordSeedConfig`, `QuizQuestionConfig`, `MakeSentencePuzzleConfig`, `CompareTranslationConfig`
- **Component discovery** via `FindFirstObjectByType` (no DI container active — Zenject is available but unused)
- **Bootstrap pattern** using `[RuntimeInitializeOnLoadMethod]` for auto-initialization (e.g., `WordCardsBootstrap`)
- **Feature-based namespaces**: `BalkanSpeak.WordCards`, `BalkanSpeak.Quiz`, `BalkanSpeak.MakeSentence`, `BalkanSpeak.CompareTranslation`

### Key Dependencies

- **UniTask** — async/await for Unity (used throughout for scene loading and async operations)
- **UniRx** — reactive extensions
- **Newtonsoft JSON** — serialization for user data persistence
- **Addressables** — asset management
- **TextMesh Pro** — text rendering

## Scenes

- `_LoadingScene` — Bootstrap entry point (set as build index 0)
- `MainScene` — Primary gameplay scene with all mini-game modules

## Data Persistence

User word data is saved as JSON (`wordcards_user_words.json`) to `Application.persistentDataPath` using the `WordFileData` wrapper format.

## Mobile UI

Reference resolution is 1080x1920 (portrait) / 1920x1080 (landscape). `MobileSafeArea` handles notched displays. Always test UI changes against both orientations.
