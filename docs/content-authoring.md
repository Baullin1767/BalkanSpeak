# Content Authoring Guide

[← Back to Documentation Index](./README.md)

---

## Overview

Vocabulary content for BalkanSpeak is stored in four ScriptableObject config files (Unity YAML format). Content can be added by editing these `.asset` files directly or through the Unity Inspector.

---

## Source Material

**Primary source:** `44serbia.ru` topic pages (e.g., `/tema-1-samochuvstvie-sostoyanie/`)

Each topic should produce content for all four mini-games:
- ~20 word cards
- ~8 quiz questions
- ~6 sentence puzzles
- ~10 translation pairs

---

## Text Encoding Rules

### Serbian Text

- **Script:** Always use **Latin** (never Cyrillic)
- **Stress marks:** Represent as capital letters within words
  - Example: `"OsEćam se dObro"` — stressed syllables are capitalized
- **Diacritics:** Use proper Serbian Latin characters: `č, ć, š, ž, đ, lj, nj, dž`
- **In Unity YAML:** Encode diacritics as `\uXXXX` inside double-quoted strings

| Character | Unicode Escape |
|-----------|----------------|
| č | `\u010D` |
| ć | `\u0107` |
| š | `\u0161` |
| ž | `\u017E` |
| đ | `\u0111` |
| Č | `\u010C` |
| Ć | `\u0106` |
| Š | `\u0160` |
| Ž | `\u017D` |
| Đ | `\u0110` |

### Russian Text

- **Script:** Keep in Cyrillic
- **In Unity YAML:** Encode as `\uXXXX` sequences to match existing format

---

## Config File Formats

### 1. WordCards — `seed_words.asset`

**Path:** `Assets/Resources/WordCards/seed_words.asset`
**ID format:** `seed-{kebab-case}`

| Field | Type | Description |
|-------|------|-------------|
| `id` | string | `seed-{kebab-case}` (e.g., `seed-feeling-good`) |
| `serbian` | string | Serbian word/phrase in Latin script |
| `russian` | string | Russian translation in Cyrillic |
| `source` | int | Always `0` (Seed) |

**Example YAML entry:**
```yaml
- id: seed-feeling-good
  serbian: "OsE\u0107am se dObro"
  russian: "\u0427\u0443\u0432\u0441\u0442\u0432\u0443\u044E \u0441\u0435\u0431\u044F \u0445\u043E\u0440\u043E\u0448\u043E"
  source: 0
```

---

### 2. Quiz — `questions.asset`

**Path:** `Assets/Resources/Quiz/questions.asset`
**ID format:** `quiz-{NN}` (sequential, zero-padded)

| Field | Type | Description |
|-------|------|-------------|
| `id` | string | `quiz-01`, `quiz-02`, etc. |
| `sentenceWithBlank` | string | Sentence with blank marker |
| `option1` – `option4` | string | Four answer choices |
| `correctOptionIndex` | int | 0–3, index of correct option |

---

### 3. MakeSentence — `puzzles.asset`

**Path:** `Assets/Resources/MakeSentence/puzzles.asset`
**ID format:** `ms-{NN}` (sequential, zero-padded)

| Field | Type | Description |
|-------|------|-------------|
| `id` | string | `ms-01`, `ms-02`, etc. |
| `prompt` | string | Russian instruction text |
| `words` | string[] | Serbian words in **correct order** |

The game shuffles the words for display; the stored order is the answer.

---

### 4. CompareTranslation — `pairs.asset`

**Path:** `Assets/Resources/CompareTranslation/pairs.asset`
**ID format:** `ct-{NN}` (sequential, zero-padded)

| Field | Type | Description |
|-------|------|-------------|
| `id` | string | `ct-01`, `ct-02`, etc. |
| `serbian` | string | Serbian word/phrase |
| `russian` | string | Russian translation |

---

## Workflow: Adding a New Topic

1. **Fetch vocabulary** from the source URL (e.g., `44serbia.ru` topic page)
2. **Convert Serbian Cyrillic → Latin**, preserving stress-mark capitals
3. **Append entries** to all four `.asset` files by editing the YAML directly
4. **Refresh Unity assets** (`Ctrl+R` or reimport) and check Console for deserialization errors
5. **Validate configs** via menu: **Tools > BalkanSpeak > Validate > Validate Minigame Configs**
6. **Test in Play mode** — verify new content appears in all four mini-games

### ID Numbering

When adding new entries, continue the sequential numbering from the last existing entry:
- Check the last `quiz-NN` and increment
- Check the last `ms-NN` and increment
- Check the last `ct-NN` and increment
- For word cards, create descriptive kebab-case IDs: `seed-{topic}-{word}`

---

## Validation

Each record type has an `IsValid()` method that checks:

| Config | Validation Rules |
|--------|-----------------|
| WordCards | Both `serbian` and `russian` must be non-empty |
| Quiz | Non-empty sentence, all 4 options non-empty, `correctOptionIndex` in 0–3 |
| MakeSentence | 2+ non-empty words in the array |
| CompareTranslation | Both `serbian` and `russian` must be non-empty |

Invalid entries are filtered out during config loading and logged as warnings.
