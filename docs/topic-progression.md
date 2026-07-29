# Topic Categories & Progression

[← Back to Documentation Index](./README.md)

---

## Data Model

Every `TopicEntry` has explicit serialized metadata:

| Field | Purpose |
|---|---|
| `id` | Stable persistence and lookup key |
| `category` | `Everyday` or `Podology`; never inferred from display text |
| `order` | Stable order inside the category |
| `unlockMode` | `AlwaysUnlocked` or `Sequential` |

Russian UI category names are **«Повседневная лексика»** and
**«Подологическая лексика»**. Legacy `tema1`–`tema3` entries use `Everyday` +
`AlwaysUnlocked`. `podo-day-01`–`podo-day-30` use `Podology` + `Sequential`,
ordered 1–30.

Missing metadata on a legacy serialized `TopicEntry` retains enum defaults
(`Everyday`, `AlwaysUnlocked`), so existing assets remain readable.

## Unlock Rules

- A fresh profile can access `tema1`–`tema3` and `podo-day-01`.
- Completing podology day N records that stable topic ID as completed and adds
  only the first sequential topic with a greater order (day N+1) to the
  persisted unlocked-ID list.
- Activity from a locked topic is rejected. A fabricated `TopicEntry` is
  resolved back to the canonical registry entry before selection.
- All four main-menu entry methods re-check that a non-empty selection exists
  and every selected topic is unlocked. Direct calls and old button paths
  therefore return to topic selection instead of loading fallback content.

## Completion Criterion

A podology topic completes when the learner finishes **one** of these tracks:

| Mini-game | Credited action | Unique items required |
|---|---|---:|
| WordCards | Open the Russian translation side of a seed card | 6 |
| Quiz | Give the correct answer for a question | 4 |
| MakeSentence | Assemble a sentence in the correct order | 4 |
| CompareTranslation | Match a Serbian/Russian pair correctly | 4 |

Only unique stable record IDs count. Repeating the same card, question,
sentence, or pair does not increase progress. Opening a mini-game or merely
displaying content never grants progress. If a future topic contains fewer
items than the normal threshold, its requirement is clamped to its actual
valid item count.

Randomized mini-games prioritize valid items not yet credited to the selected
topic. This prevents completion from depending on waiting for random repeats;
it does not implement archive frequency or spaced repetition (task 3).

The current count is appended to mini-game feedback. On the threshold action,
the UI explicitly reports topic completion and whether the next day opened.
The topic picker marks completed topics with a check and locked topics with a
lock, disabled button state, and the instruction to complete the previous day.

## Persistence Contract

File: `{Application.persistentDataPath}/balkanspeak_topic_progress.json`

The versioned JSON is independent from `balkanspeak_archive.json` and
`wordcards_user_words.json`. It stores:

- unlocked stable topic IDs;
- completed stable topic IDs;
- per-topic/per-mini-game unique content record IDs.

Writes are atomic (`.tmp` + replace) and retain a `.bak` copy. Load falls back
to the backup after malformed or unreadable primary data. Defaults are
reconciled without clearing valid existing progress, allowing registry content
and display metadata to evolve while completed stable topic IDs survive.
