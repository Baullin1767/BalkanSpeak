# Mini-Games

[← Back to Documentation Index](./README.md)

---

The app features four mini-game modules, each in its own folder under `Assets/BalkanSpeak/Sctipts/Features/Sections/`.

---

## 1. WordCards (Flashcards)

**File:** `Features/Sections/WordCards/UI/WordCardMiniGame.cs` (502 lines)
**Namespace:** `BalkanSpeak.WordCards`

### How It Works

- Displays a flashcard with Serbian text on the front and Russian on the back
- Tap the card to flip it
- "Next" button loads a random word (avoids repeating the current one)
- Users can add their own words via input fields

### Game Flow

```
[Card shows Serbian]
    ↓ tap card
[Card flips to Russian]
    ↓ tap "Next"
[New random card appears]
```

### User Word Addition

Users can add custom vocabulary through two input fields (Serbian + Russian). The flow:

1. User types Serbian and Russian words
2. Clicks "Add"
3. `WordDeckService.AddUserWord()` validates:
   - Both fields non-empty
   - No duplicate Serbian word (case-insensitive)
4. On success: saved to JSON, status shows green confirmation
5. On failure: status shows red error message

### UI Hierarchy

```
WordCardsCanvas
├── WordCardsPanel
│   ├── Title ("Word Cards")
│   ├── CardArea
│   │   ├── CurrentCardButton (clickable card with text)
│   │   └── NextWordButton
│   ├── AddWordSection
│   │   ├── AddTitle
│   │   ├── InputRow
│   │   │   ├── SerbianInput (TMP_InputField)
│   │   │   ├── RussianInput (TMP_InputField)
│   │   │   └── AddWordButton
│   │   └── StatusText (feedback messages)
```

### Color Scheme

| Element | Color | RGB |
|---------|-------|-----|
| Front (Serbian) | Dark Blue | (0.12, 0.26, 0.45) |
| Back (Russian) | Dark Green | (0.22, 0.45, 0.22) |
| Success message | Light Green | (0.75, 0.98, 0.79) |
| Error message | Light Red | (1.0, 0.62, 0.62) |

---

## 2. Quiz (Multiple Choice)

**File:** `Features/Sections/Quiz/QuizMiniGame.cs` (622 lines)
**Namespace:** `BalkanSpeak.Quiz`

### How It Works

- Shows a sentence with a blank (e.g., "Ja ___ dobro" — "I am ___ well")
- Four answer options displayed as buttons
- Once an answer is selected, it locks — no changing
- Correct answer turns green; wrong answer turns red and correct one also highlighted
- "Next" button loads a random new question

### Game Flow

```
[Question displayed with blank]
    ↓ select answer
[Answer locked, feedback shown]
    ↓ tap "Next"
[New random question]
```

### Supporting Classes

**QuizQuestionRecord** — Data model for a single question:
- `Id`: string
- `SentenceWithBlank`: string (sentence with blank marker)
- `Option1`–`Option4`: answer choices
- `CorrectOptionIndex`: int (0–3)
- `GetOption(int index)`: helper to get option by index
- `IsValid()`: validates non-empty fields and correct index in range

**QuizQuestionConfigLoader** — Loads `Resources/Quiz/questions.asset`:
- Normalizes questions, validates, generates missing IDs
- Same pattern as `SeedWordConfigLoader`

### UI Hierarchy

```
QuizCanvas
├── QuizPanel
│   ├── QuizTitleText
│   ├── QuizQuestionText (sentence with blank)
│   ├── OptionButton1 → OptionLabel1
│   ├── OptionButton2 → OptionLabel2
│   ├── OptionButton3 → OptionLabel3
│   ├── OptionButton4 → OptionLabel4
│   ├── NextQuestionButton
│   └── QuizStatusText
```

### Color Scheme

| State | Color | RGB |
|-------|-------|-----|
| Default | Blue | (0.17, 0.38, 0.56) |
| Correct | Green | (0.22, 0.52, 0.28) |
| Wrong | Red | (0.62, 0.24, 0.24) |

---

## 3. MakeSentence (Word Arrangement)

**File:** `Features/Sections/MakeASentence/MakeSentenceMiniGame.cs` (739 lines)
**Namespace:** `BalkanSpeak.MakeSentence`

### How It Works

- A Russian prompt tells the user what sentence to construct
- Serbian words are displayed in shuffled order as clickable tokens
- User taps words in the order they think is correct
- A sentence line shows selected words and remaining blanks (e.g., "Ja sam ____ ____")
- Used words are visually dimmed
- "Undo" removes the last selected word; "Clear" resets all
- When all words are placed, order is validated automatically

### Game Flow

```
[Russian prompt + shuffled word tokens]
    ↓ tap words in order
[Sentence line fills: "word1 word2 ____ ____"]
    ↓ all words placed
[Auto-validate: correct → green message / wrong → red message]
    ↓ tap "Next"
[New random puzzle]
```

### Supporting Classes

**MakeSentencePuzzleRecord** — Data model:
- `Id`: string
- `Prompt`: string (Russian instruction)
- `Words`: string[] (Serbian words in correct order)
- `IsValid()`: requires 2+ non-empty words

**TokenWidget** — Inner class for word bank buttons:
- `TokenIndex`: int
- `Button`: Unity Button component
- `Label`: TMP text
- `Background`: Image component

**MakeSentencePuzzleConfigLoader** — Loads `Resources/MakeSentence/puzzles.asset`

### UI Hierarchy

```
MakeSentenceCanvas
├── MakeSentencePanel
│   ├── MakeSentenceTitleText
│   ├── PromptText (Russian instruction)
│   ├── SentenceLineText ("word1 word2 ____ ____")
│   ├── ControlsRow
│   │   ├── UndoButton
│   │   ├── ClearButton
│   │   └── NextSentenceButton
│   ├── WordBankArea
│   │   └── WordBankContent (GridLayoutGroup)
│   │       └── [TokenButtons — dynamically created]
│   └── MakeSentenceStatusText
```

### Word Bank Layout

Words are arranged in a `GridLayoutGroup` with:
- 2–3 columns depending on word count
- Each token is a button with text label

---

## 4. CompareTranslation (Matching Pairs)

**File:** `Features/Sections/CompareTranslation/CompareTranslationMiniGame.cs` (805 lines)
**Namespace:** `BalkanSpeak.CompareTranslation`

### How It Works

- Each round shows 4 Serbian words (left column) and 4 Russian translations (right column, shuffled)
- User selects a Serbian word, then its Russian match
- Correct match: both turn green and lock
- Wrong match: both flash red for 0.35 seconds, then reset
- Round completes when all 4 pairs are matched
- "Next Round" loads 4 new pairs

### Game Flow

```
[4 Serbian words on left, 4 Russian on right (shuffled)]
    ↓ tap left word
[Left word highlighted]
    ↓ tap right word
[Check match]
    ├── Correct → both green, locked
    └── Wrong → both flash red → reset selection
    ↓ all 4 matched
[Round complete message]
    ↓ tap "Next Round"
[New 4 pairs loaded]
```

### Supporting Classes

**CompareTranslationPairRecord** — Data model:
- `Id`: string
- `Serbian`: string
- `Russian`: string
- `IsValid()`: both fields non-empty

**CompareTranslationConfigLoader** — Loads `Resources/CompareTranslation/pairs.asset`

### UI Hierarchy

```
CompareTranslationCanvas
├── CompareTranslationPanel
│   ├── CompareTranslationTitleText
│   ├── CompareTranslationInstructionText
│   ├── ColumnsHeader
│   │   ├── SerbianHeader
│   │   └── RussianHeader
│   ├── ColumnsRoot
│   │   ├── LeftColumn
│   │   │   ├── LeftButton1 → LeftLabel1
│   │   │   ├── LeftButton2 → LeftLabel2
│   │   │   ├── LeftButton3 → LeftLabel3
│   │   │   └── LeftButton4 → LeftLabel4
│   │   └── RightColumn
│   │       ├── RightButton1 → RightLabel1
│   │       ├── RightButton2 → RightLabel2
│   │       ├── RightButton3 → RightLabel3
│   │       └── RightButton4 → RightLabel4
│   ├── NextCompareRoundButton
│   └── CompareTranslationStatusText
```

### Color Scheme

| State | Color | RGB |
|-------|-------|-----|
| Default | Blue | (0.17, 0.38, 0.56) |
| Selected | Light Blue | (0.35, 0.54, 0.74) |
| Correct | Green | (0.22, 0.52, 0.28) |
| Wrong | Red | (0.62, 0.24, 0.24) |

### Timing

- Wrong match feedback duration: **0.35 seconds** (coroutine-based)

---

## Common Patterns Across All Mini-Games

1. **Random selection with repeat avoidance** — each module tracks the current item index and avoids showing it again immediately
2. **Config loading** — each module has a dedicated `*ConfigLoader` class with normalize/validate steps
3. **Procedural UI building** — each module can generate its full UI hierarchy at runtime if prefab is missing
4. **Guard-based init** — `_initialized` boolean prevents double setup
5. **Status text feedback** — all modules have a status text area for success/error messages
