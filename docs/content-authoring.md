# Content Authoring Guide

[← Back to Documentation Index](./README.md)

---

## Overview

Vocabulary content is topic-based.
Each topic has its own 4 ScriptableObject config files under:
- `Assets/Resources/Topics/{TopicName}/seed_words.asset`
- `Assets/Resources/Topics/{TopicName}/questions.asset`
- `Assets/Resources/Topics/{TopicName}/puzzles.asset`
- `Assets/Resources/Topics/{TopicName}/pairs.asset`

Available topics are configured in:
- `Assets/Resources/Topics/topic_registry.asset`

---

## Source Material

Primary source: `44serbia.ru` topic pages.
Examples:
- `https://44serbia.ru/tema-3-zdorove/`
- `https://44serbia.ru/tema-17-magazin-rynok/`
- `https://44serbia.ru/tema-26-priroda/`

The podology course is sourced from `Сербский для подолога.docx` and follows
the ordered mapping in [Podology 30-Day Content Plan](./podology-30-day-plan.md).
Its topic IDs are `podo-day-01` through `podo-day-30`, and its resource folders
are `Topics/PodoDay01` through `Topics/PodoDay30`.

Each topic should produce content for all four mini-games:
- ~20 word cards
- ~8 quiz questions
- ~6 sentence puzzles
- ~10 translation pairs

---

## Text Encoding Rules

### Serbian Text

- Script: always **Latin** (never Cyrillic)
- Stress marks: use bold letters in stressed syllables (for example: `d<b>o</b>bro`)
- Diacritics: use proper Serbian Latin (`č, ć, š, ž, đ, lj, nj, dž`)
- In Unity YAML: encode non-ASCII symbols as `\uXXXX` in double-quoted strings

### Russian Text

- Keep Russian in Cyrillic
- In Unity YAML: encode with `\uXXXX` sequences

---

## Config File Formats

### 1. WordCards (`seed_words.asset`)

**Path:** `Assets/Resources/Topics/{TopicName}/seed_words.asset`  
**ID format:** `seed-{topic}-{kebab-case}`

Fields:
- `id`
- `serbian`
- `russian`
- `source` (always `0`)

### 2. Quiz (`questions.asset`)

**Path:** `Assets/Resources/Topics/{TopicName}/questions.asset`  
**ID format:** `quiz-{NN}` (global sequential)

Fields:
- `id`
- `sentenceWithBlank`
- `option1`-`option4`
- `correctOptionIndex` (0-3)

### 3. MakeSentence (`puzzles.asset`)

**Path:** `Assets/Resources/Topics/{TopicName}/puzzles.asset`  
**ID format:** `ms-{NN}` (global sequential)

Fields:
- `id`
- `prompt` (Russian)
- `words` (Serbian words in correct order)

### 4. CompareTranslation (`pairs.asset`)

**Path:** `Assets/Resources/Topics/{TopicName}/pairs.asset`  
**ID format:** `ct-{NN}` (global sequential)

Fields:
- `id`
- `serbian`
- `russian`

---

## Workflow: Adding a New Topic

1. Collect vocabulary from a `44serbia.ru` topic page.
2. Convert Serbian entries to Latin script and mark stress with bold letters.
3. Create folder `Assets/Resources/Topics/{TopicName}/`.
4. Create/fill all 4 assets (`seed_words`, `questions`, `puzzles`, `pairs`).
5. Add topic entry to `Assets/Resources/Topics/topic_registry.asset`:
- unique `id`
- Russian display name (`nameRussian`)
- `resourceFolder` = `Topics/{TopicName}`
6. Keep `quiz-*`, `ms-*`, and `ct-*` IDs globally unique across all topics.
7. Refresh Unity and check Console for deserialization warnings.
8. Test in Play mode via Topic Selection UI.

For an ordered course, keep entries in learning order in `topic_registry.asset`.
The current runtime uses registry order only for display; progression and
unlocking are intentionally outside the content-authoring layer.

---

## Validation

Validation rules are unchanged:
- WordCards: Serbian + Russian must be non-empty
- Quiz: sentence and all 4 options required; `correctOptionIndex` in range 0-3
- MakeSentence: at least 2 non-empty words
- CompareTranslation: Serbian + Russian must be non-empty

The editor validator also checks:
- every registry topic has all four config assets
- topic IDs and resource folders are unique
- `quiz-*`, `ms-*`, and `ct-*` IDs are globally unique
- quiz blanks/options and MakeSentence prompts are structurally usable
- CompareTranslation Serbian values are unique within each topic
- podology Serbian text contains no Cyrillic characters
- each podology day has at least 12 WordCards, 4 Quiz questions,
  4 MakeSentence puzzles, and 8 CompareTranslation pairs
