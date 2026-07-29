# Data & Persistence

[← Back to Documentation Index](./README.md)

---

## ScriptableObject Configs

All content data is stored in ScriptableObject assets under `Assets/Resources/` and loaded at runtime via `Resources.Load<T>()`.

### WordSeedConfig

**File:** `Core/Data/WordSeedConfig.cs`
**Asset:** `Assets/Resources/WordCards/seed_words.asset`
**Menu:** `Create > BalkanSpeak > WordCards > Seed Config`

```csharp
[CreateAssetMenu(fileName = "seed_words", menuName = "BalkanSpeak/WordCards/Seed Config")]
public sealed class WordSeedConfig : ScriptableObject
{
    public IList<WordRecord> Words { get; }
}
```

| Field | Description |
|-------|-------------|
| `Words` | List of `WordRecord` entries (id, serbian, russian, source) |

**ID format:** `seed-{kebab-case}` (e.g., `seed-feeling-good`)

---

### QuizQuestionConfig

**File:** `Core/Data/QuizQuestionConfig.cs`
**Asset:** `Assets/Resources/Quiz/questions.asset`
**Menu:** `Create > BalkanSpeak > Quiz > Question Config`

```csharp
public sealed class QuizQuestionConfig : ScriptableObject
{
    public IList<QuizQuestionRecord> Questions { get; }
}
```

| Field | Type | Description |
|-------|------|-------------|
| `Id` | string | `quiz-{NN}` sequential |
| `SentenceWithBlank` | string | Sentence with blank to fill |
| `Option1`–`Option4` | string | Four answer choices |
| `CorrectOptionIndex` | int | 0–3, which option is correct |

---

### MakeSentencePuzzleConfig

**File:** `Core/Data/MakeSentencePuzzleConfig.cs`
**Asset:** `Assets/Resources/MakeSentence/puzzles.asset`
**Menu:** `Create > BalkanSpeak > Make Sentence > Puzzle Config`

```csharp
public sealed class MakeSentencePuzzleConfig : ScriptableObject
{
    public IList<MakeSentencePuzzleRecord> Puzzles { get; }
}
```

| Field | Type | Description |
|-------|------|-------------|
| `Id` | string | `ms-{NN}` sequential |
| `Prompt` | string | Russian instruction text |
| `Words` | string[] | Serbian words in correct order |

---

### CompareTranslationConfig

**File:** `Core/Data/CompareTranslationConfig.cs`
**Asset:** `Assets/Resources/CompareTranslation/pairs.asset`
**Menu:** `Create > BalkanSpeak > Compare Translation > Pairs Config`

```csharp
public sealed class CompareTranslationConfig : ScriptableObject
{
    public IList<CompareTranslationPairRecord> Pairs { get; }
}
```

| Field | Type | Description |
|-------|------|-------------|
| `Id` | string | `ct-{NN}` sequential |
| `Serbian` | string | Serbian word (Latin script) |
| `Russian` | string | Russian translation (Cyrillic) |

---

## Config Loaders

Each config type has a dedicated loader class that follows the same pattern:

```
Resources.Load<TConfig>(path)
    → Extract records list
    → Normalize(records)
        → Trim whitespace
        → Validate (IsValid())
        → Generate missing IDs
        → Filter invalid entries
    → Return clean list
```

| Loader | Config Type | Resource Path |
|--------|-------------|---------------|
| `SeedWordConfigLoader` | WordSeedConfig | `WordCards/seed_words` |
| `QuizQuestionConfigLoader` | QuizQuestionConfig | `Quiz/questions` |
| `MakeSentencePuzzleConfigLoader` | MakeSentencePuzzleConfig | `MakeSentence/puzzles` |
| `CompareTranslationConfigLoader` | CompareTranslationConfig | `CompareTranslation/pairs` |

---

## User Data Persistence

### Topic Progress

Topic unlock and per-activity completion data is stored separately from the
archive:

```
{Application.persistentDataPath}/balkanspeak_topic_progress.json
```

The JSON uses stable topic IDs and stable content-record IDs. It stores
unlocked topic IDs, completed topic IDs, and the unique item IDs credited for
each mini-game track. Writes use a temporary file and keep a `.bak` copy of
the previous valid state. A missing, empty, or older file safely defaults to
all `AlwaysUnlocked` topics plus the first topic of every sequential category.
Unknown IDs are preserved but never grant access to a registered locked topic.

Adding or renaming content does not reset completed topics because completion
is keyed by topic ID (`podo-day-01` … `podo-day-30`), not by Russian display
text. Existing archive and `wordcards_user_words.json` data are not migrated
or rewritten by this system.

### UserWordStorage

**File:** `Core/Infrastructure/WordCards/UserWordStorage.cs` (87 lines)
**Namespace:** `BalkanSpeak.WordCards`

Handles read/write of user-added vocabulary to the device filesystem.

#### File Location

```
{Application.persistentDataPath}/wordcards_user_words.json
```

Platform-specific paths:
- **Android:** `/data/data/com.company.balkanspeak/files/wordcards_user_words.json`
- **iOS:** `/var/mobile/Containers/Data/Application/{GUID}/Documents/wordcards_user_words.json`
- **Editor:** `C:\Users\{user}\AppData\LocalLow\{company}\BalkanSpeak\wordcards_user_words.json`

#### File Format (WordFileData)

```json
{
    "words": [
        {
            "id": "a1b2c3d4-...",
            "serbian": "Zdravo",
            "russian": "Привет",
            "source": 1
        }
    ]
}
```

**Wrapper class:** `WordFileData.cs`
```csharp
[Serializable]
public sealed class WordFileData
{
    public List<WordRecord> words = new List<WordRecord>();
}
```

#### Operations

| Method | Description |
|--------|-------------|
| `Load()` | Deserializes JSON file → `List<WordRecord>`. Returns empty list on error. |
| `Save(IReadOnlyList<WordRecord>)` | Serializes to JSON. Creates directory if needed. Returns `bool` success. |

**Serializer:** Uses Unity's `JsonUtility` (not Newtonsoft.Json).

---

## Data Flow Diagrams

### Startup — Loading Seed Vocabulary

```
seed_words.asset (Resources)
    ↓ Resources.Load<WordSeedConfig>()
SeedWordConfigLoader.Load()
    ↓ Normalize & validate
List<WordRecord> seedWords
    ↓
WordDeckService(seedWords, userStorage)
    ↓ userStorage.Load()
List<WordRecord> userWords (from JSON)
    ↓
RebuildMergedWords()
    ↓ Deduplicate (seed first, then user)
IReadOnlyList<WordRecord> Words
    ↓
WordCardMiniGame uses merged list
```

### Runtime — Adding a User Word

```
User Input: ("Zdravo", "Привет")
    ↓
WordDeckService.AddUserWord()
    ↓ Trim whitespace
    ↓ Validate: non-empty Serbian ✓
    ↓ Validate: non-empty Russian ✓
    ↓ Validate: no duplicate ✓
    ↓ Create WordRecord(GUID, "Zdravo", "Привет", User)
    ↓ Add to userWords list
    ↓ UserWordStorage.Save(userWords)
    ↓
wordcards_user_words.json (updated)
    ↓ RebuildMergedWords()
Updated merged word list
    ↓
AddWordResult.Succeeded(word)
```

### Config Loading per Mini-Game

```
                    ┌─── seed_words.asset ──→ WordCardMiniGame
                    │
Resources/ ─────────┼─── questions.asset ───→ QuizMiniGame
                    │
                    ├─── puzzles.asset ─────→ MakeSentenceMiniGame
                    │
                    └─── pairs.asset ───────→ CompareTranslationMiniGame
```

Each mini-game loads its config independently. There is no shared config loading service.
