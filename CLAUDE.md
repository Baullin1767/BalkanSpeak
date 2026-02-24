# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

BalkanSpeak is a Unity 6 (6000.0.58f2) educational language learning app for Serbian and Russian vocabulary, featuring multiple mini-game modes. It targets mobile platforms with portrait/landscape responsive UI.

## Build & Development

This is a Unity project â€” there is no CLI build command. Open in Unity Editor (version 6000.0.58f2) or build via Unity's Build Settings.

**Solution file:** `BalkanSpeak.sln` (for Rider/Visual Studio)

**Test framework:** Unity Test Framework 1.5.1 is installed. Test assembly exists at `BalkanSpeak.WordCards.Tests.EditMode.csproj` but no active test suites yet.

**Editor tools:** Custom UI builders are accessible via **Tools > BalkanSpeak** menu in Unity Editor.

## Architecture

The project follows a layered Clean Architecture pattern:

```
AppEntryPoint (_LoadingScene)
    â†’ loads MainScene async via UniTask
        â†’ MainSceneWindowsManager orchestrates modules
            â”œâ”€â”€ WordCardMiniGame   (flashcards)
            â”œâ”€â”€ QuizMiniGame       (multiple choice)
            â”œâ”€â”€ MakeSentenceMiniGame (sentence construction)
            â””â”€â”€ CompareTranslationMiniGame (translation matching)
```

### Layer Organization (under `Assets/BalkanSpeak/Sctipts/`)

Note: the `Sctipts` folder name is an intentional legacy typo â€” do not rename it.

- **Core/Domain/** â€” Business entities (`WordRecord`), enums (`WordSource`, `AddWordStatus`), and services (`WordDeckService`)
- **Core/Infrastructure/** â€” Data access: `SeedWordConfigLoader` loads from Resources, `UserWordStorage` persists to JSON at `Application.persistentDataPath`
- **Features/Sections/** â€” Each mini-game in its own folder with a `*MiniGame.cs` MonoBehaviour as the entry point
- **UI/Windows/** â€” `MainSceneWindowsManager` manages scene-level module switching
- **UI/Mobile/** â€” `MobileUiLayout` (responsive scaling) and `MobileSafeArea` (notch handling)
- **Editor/** â€” UI builder tools that generate UI hierarchies at edit time

### Key Patterns

- **ScriptableObject configs** for all content data (loaded from `Assets/Resources/`): `WordSeedConfig`, `QuizQuestionConfig`, `MakeSentencePuzzleConfig`, `CompareTranslationConfig`
- **Component discovery** via `FindFirstObjectByType` (no DI container active â€” Zenject is available but unused)
- **Bootstrap pattern** using `[RuntimeInitializeOnLoadMethod]` for auto-initialization (e.g., `WordCardsBootstrap`)
- **Feature-based namespaces**: `BalkanSpeak.WordCards`, `BalkanSpeak.Quiz`, `BalkanSpeak.MakeSentence`, `BalkanSpeak.CompareTranslation`

### Key Dependencies

- **UniTask** â€” async/await for Unity (used throughout for scene loading and async operations)
- **UniRx** â€” reactive extensions
- **Newtonsoft JSON** â€” serialization for user data persistence
- **Addressables** â€” asset management
- **TextMesh Pro** â€” text rendering

## Scenes

- `_LoadingScene` â€” Bootstrap entry point (set as build index 0)
- `MainScene` â€” Primary gameplay scene with all mini-game modules

## Data Persistence

User word data is saved as JSON (`wordcards_user_words.json`) to `Application.persistentDataPath` using the `WordFileData` wrapper format.

## Adding Vocabulary Content from External Sites

Primary source: `44serbia.ru` topic pages.
Recent examples used in this project:
- `https://44serbia.ru/tema-3-zdorove/`
- `https://44serbia.ru/tema-17-magazin-rynok/`
- `https://44serbia.ru/tema-26-priroda/`

### Serbian Text Rules

- Always use **Latin script** (not Cyrillic) for Serbian text
- Preserve stress marks using **bold letters** inside words (e.g., `Os<b>e</b>ćam se d<b>o</b>bro`, `U<b>ž</b>ivam!`)
- Use proper Serbian Latin diacritics: č, ć, š, ž, đ, lj, nj, dž
- In Unity YAML, encode diacritics as `\uXXXX` inside double-quoted strings (e.g., `"\u010D"`, `"\u0107"`, `"\u0161"`, `"\u017E"`)

### Russian Text Rules

- Keep Russian in Cyrillic, encoded as `\uXXXX` sequences in Unity YAML

### Config Files & ID Conventions

| Config | File | ID format | Fields |
|---|---|---|---|
| WordCards | `Assets/Resources/Topics/{TopicName}/seed_words.asset` | `seed-{topic}-{kebab-case}` | id, serbian, russian, source (always `0`) |
| Quiz | `Assets/Resources/Topics/{TopicName}/questions.asset` | `quiz-{NN}` (global sequential) | id, sentenceWithBlank, option1-option4, correctOptionIndex (0-3) |
| MakeSentence | `Assets/Resources/Topics/{TopicName}/puzzles.asset` | `ms-{NN}` (global sequential) | id, prompt (Russian), words (Serbian array, correct order) |
| CompareTranslation | `Assets/Resources/Topics/{TopicName}/pairs.asset` | `ct-{NN}` (global sequential) | id, serbian, russian |

Topic selection source of truth:
- `Assets/Resources/Topics/topic_registry.asset`
- each topic entry must map to `Topics/{TopicName}` via `resourceFolder`

### Workflow

1. Choose a topic page on `44serbia.ru` and collect source vocabulary/phrases.
2. Convert Serbian Cyrillic -> Latin, marking stress with bold letters inside words.
3. Create/update topic folder: `Assets/Resources/Topics/{TopicName}/`.
4. Fill all four assets in that topic folder: `seed_words.asset`, `questions.asset`, `puzzles.asset`, `pairs.asset`.
5. Add the topic to `Assets/Resources/Topics/topic_registry.asset` with unique `id`, Russian display name, and `resourceFolder`.
6. Keep `quiz-*`, `ms-*`, and `ct-*` IDs globally unique across all topics.
7. Refresh Unity assets and check Console for deserialization errors.
8. Validate in Play mode: topic appears in selector and each mini-game loads only selected topic data.
## Mobile UI

Reference resolution is 1080x1920 (portrait) / 1920x1080 (landscape). `MobileSafeArea` handles notched displays. Always test UI changes against both orientations.

