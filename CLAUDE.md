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

## Adding Vocabulary Content from External Sites

Primary source: `44serbia.ru` topic pages (e.g., `/tema-1-samochuvstvie-sostoyanie/`).

### Serbian Text Rules

- Always use **Latin script** (not Cyrillic) for Serbian text
- Preserve **stress marks** as capital letters within words (e.g., "OsEćam se dObro", "UžIvam!")
- Use proper Serbian Latin diacritics: č, ć, š, ž, đ, lj, nj, dž
- In Unity YAML, encode diacritics as `\uXXXX` inside double-quoted strings (e.g., `"\u010D"` for č, `"\u0107"` for ć, `"\u0161"` for š, `"\u017E"` for ž)

### Russian Text Rules

- Keep Russian in Cyrillic, encoded as `\uXXXX` sequences in Unity YAML to match existing format

### Config Files & ID Conventions

| Config | File | ID format | Fields |
|---|---|---|---|
| WordCards | `Assets/Resources/WordCards/seed_words.asset` | `seed-{kebab-case}` | id, serbian, russian, source (always `0`) |
| Quiz | `Assets/Resources/Quiz/questions.asset` | `quiz-{NN}` (sequential) | id, sentenceWithBlank, option1–option4, correctOptionIndex (0-3) |
| MakeSentence | `Assets/Resources/MakeSentence/puzzles.asset` | `ms-{NN}` (sequential) | id, prompt (Russian), words (Serbian array, correct order) |
| CompareTranslation | `Assets/Resources/CompareTranslation/pairs.asset` | `ct-{NN}` (sequential) | id, serbian, russian |

### Workflow

1. Fetch vocabulary from the source URL
2. Convert Serbian Cyrillic → Latin, keeping stress-mark capitals
3. Append entries to all 4 `.asset` files by editing the YAML directly
4. After editing, refresh Unity assets and check `read_console` for deserialization errors
5. Content per topic should cover all 4 mini-games: ~20 word cards, ~8 quiz questions, ~6 sentence puzzles, ~10 translation pairs

## Mobile UI

Reference resolution is 1080x1920 (portrait) / 1920x1080 (landscape). `MobileSafeArea` handles notched displays. Always test UI changes against both orientations.
