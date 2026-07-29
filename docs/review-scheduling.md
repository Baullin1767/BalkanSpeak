# Mastery and Spaced Review

[← Back to Documentation Index](./README.md)

`ReviewSchedulingPolicy` and `ReviewProgressStore` provide one scheduling
model for WordCards, Quiz, MakeSentence, and CompareTranslation. Mini-games no
longer remove mastered content from their selection pools.

## Stable identity

The persisted key is the activity prefix plus the content record ID:

| Activity | Key |
|----------|-----|
| WordCards | `wordcards:{WordRecord.Id}` |
| Quiz | `quiz:{QuizQuestionRecord.Id}` |
| MakeSentence | `makesentence:{MakeSentencePuzzleRecord.Id}` |
| CompareTranslation | `compare:{CompareTranslationPairRecord.Id}` |

The activity prefix prevents the same text in different games from sharing
mastery by accident. Content IDs are expected to remain stable and unique
within an activity. If an authored record has no ID, its loader now derives a
deterministic FNV-1a ID from normalized content instead of generating a new
GUID on every load. User-created WordCards retain their persisted GUID.

## Learning and review intervals

An item becomes mastered after six correct answers. Before mastery, successful
answers apply increasing cooldowns:

| Correct count | Next eligible time |
|---------------|--------------------|
| 1 | 5 minutes |
| 2 | 30 minutes |
| 3 | 2 hours |
| 4 | 8 hours |
| 5 | 12 hours |

The sixth correct answer enters spaced review. Successful mastered reviews use
the following interval ladder:

`1 day → 3 days → 7 days → 14 days → 30 days → 60 days`

The 60-day interval is the cap. A wrong answer clears mastery, resets the
interval to immediate eligibility, increments `lapseCount`, and reduces the
correct count to at most four. WordCards do not treat displaying or flipping a
card as a correct answer. The manual **Add to Archive** action is the explicit
WordCards mastery signal and schedules the first review for one day later.

## Selection order and starvation protection

Selection is deterministic apart from injectable tie-breaking:

1. Items not yet credited to the selected sequential topic come first,
   including migrated/mastered items. This keeps topic completion reachable.
2. Active items are selected by eligibility time, then weakness and oldest
   sighting.
3. When active material exists, the oldest due mastered reminder occupies at
   most every fifth selection. If at least 80% of the pool is mastered, that
   fifth slot may take the earliest waiting reminder before its due time. The
   other four selections remain active.
4. Due reminders are ordered by `nextReview`, then `lastReviewed`, so a large
   archive cannot indefinitely starve old entries.
5. If the whole pool is mastered, the earliest `nextReview` wins even when it
   is not due yet. Therefore a game never stops with an “all archived” state.

The per-game selection ordinal is persisted, so repeatedly restarting the app
cannot indefinitely postpone the fifth-slot reminder.

CompareTranslation applies the same policy while filling four distinct rows.
A wrong match records a lapse for the Serbian item selected on the left. Quiz
and MakeSentence record both correct and incorrect outcomes. All four games
register `lastSeen` when an item is selected.

## Persistence and migration

The file remains:

`{Application.persistentDataPath}/balkanspeak_archive.json`

Format version 2 retains the legacy fields and adds:

- `items`: stable key, kind, normalized content, correct count, mastery,
  `lastSeenUtcTicks`, `lastReviewedUtcTicks`, `nextReviewUtcTicks`,
  `intervalMinutes`, and `lapseCount`;
- `streams`: persisted per-game selection counters.

Loading a version-1/unversioned file migrates every legacy `progress` entry.
Counts of six or more become mastered and immediately due, so old archive
material returns instead of disappearing. Legacy `archivedWords` and
`archivedSentences` remain in the JSON; a content-only legacy entry is claimed
by one matching stable key and never fanned out across multiple games/topics.
This preserves old manual WordCards mastery while preventing the former
content-wide removal behavior.

Writes use a `.tmp` file and retain the previous valid file as `.bak`. If the
main JSON cannot be loaded, the backup is tried before a fresh data set is
created. Topic progression remains in its separate
`balkanspeak_topic_progress.json` file and is not rewritten during archive
migration.
