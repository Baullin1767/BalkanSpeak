# BalkanSpeak — Project Documentation

BalkanSpeak is a Unity 6 educational language-learning app for **Serbian** and **Russian** vocabulary, featuring four mini-game modes with responsive mobile UI.

---

## Table of Contents

| Document | Description |
|----------|-------------|
| [Architecture Overview](./architecture.md) | Clean Architecture layers, bootstrap flow, scene structure |
| [Mini-Games](./mini-games.md) | All four game modes: WordCards, Quiz, MakeSentence, CompareTranslation |
| [Core Domain & Services](./core-domain.md) | Entities, enums, WordDeckService, data validation |
| [Data & Persistence](./data-persistence.md) | ScriptableObject configs, JSON storage, data flow diagrams |
| [UI System](./ui-system.md) | MainSceneWindowsManager, mobile layout, safe area, prefabs |
| [Editor Tools](./editor-tools.md) | Config validation menu, UI builders |
| [Dependencies & Project Settings](./dependencies.md) | Package manifest, Unity version, player settings |
| [Content Authoring Guide](./content-authoring.md) | Adding vocabulary, text encoding rules, config formats |
| [Podology 30-Day Content Plan](./podology-30-day-plan.md) | Ordered podology topics, coverage, IDs, and future unlock mapping |
| [Topic Categories & Progression](./topic-progression.md) | Category metadata, unlock rules, completion thresholds, persistence |
| [Mastery & Spaced Review](./review-scheduling.md) | Central scheduling policy, intervals, selection fairness, archive migration |

---

## Quick Facts

| Property | Value |
|----------|-------|
| **Engine** | Unity 6 (6000.0.58f2) |
| **Target** | Mobile (Android / iOS), portrait primary |
| **Reference Resolution** | 1080×1920 (portrait) / 1920×1080 (landscape) |
| **Languages** | Serbian (Latin script) ↔ Russian (Cyrillic) |
| **Scenes** | `_LoadingScene` (bootstrap) → `MainScene` (gameplay) |
| **Solution File** | `BalkanSpeak.sln` |
| **Scripts Folder** | `Assets/BalkanSpeak/Sctipts/` (intentional legacy typo) |

---

## High-Level Architecture

```
AppEntryPoint (_LoadingScene, Build Index 0)
    → async loads MainScene
        → MainSceneWindowsManager orchestrates modules
            ├── WordCardMiniGame    (flashcards)
            ├── QuizMiniGame        (multiple choice)
            ├── MakeSentenceMiniGame (sentence construction)
            └── CompareTranslationMiniGame (translation matching)
```

## Directory Structure

```
Assets/BalkanSpeak/
├── Sctipts/
│   ├── AppEntryPoint.cs
│   ├── Core/
│   │   ├── Data/           — ScriptableObject config definitions
│   │   ├── Domain/         — Entities, Enums, Services
│   │   └── Infrastructure/ — Config loaders, file I/O
│   ├── Features/
│   │   └── Sections/       — Mini-game implementations
│   ├── UI/
│   │   ├── Windows/        — MainSceneWindowsManager
│   │   └── Mobile/         — Responsive layout, safe area
│   └── Editor/             — Unity Editor tools
├── Prefabs/
│   ├── Root/               — AppEntryPoint prefab
│   └── UI/Modules/         — Module prefabs (4 mini-games)
├── Scenes/
│   ├── _LoadingScene.unity
│   └── MainScene.unity
├── Art/                    — Sprites & graphics
├── Audio/                  — Sound files
└── Fonts/                  — Custom fonts

Assets/Resources/
├── WordCards/seed_words.asset
├── Quiz/questions.asset
├── MakeSentence/puzzles.asset
└── CompareTranslation/pairs.asset
```
