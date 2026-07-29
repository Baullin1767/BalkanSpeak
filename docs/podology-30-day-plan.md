# Podology 30-Day Content Plan

[← Back to Documentation Index](./README.md)

---

## Purpose

The podology course mirrors the 30-day plan at the end of
`Сербский для подолога.docx`. Each day is one independently selectable topic
with complete content for WordCards, Quiz, MakeSentence, and
CompareTranslation.

The ordered entries in `topic_registry.asset` are now the canonical
progression sequence. Each entry carries an explicit category, order, and
unlock mode; runtime code never infers progression from display names or
folder names. See [Topic Categories & Progression](./topic-progression.md).

## Data Contract

- Topic IDs: `podo-day-01` … `podo-day-30`
- Resource folders: `Topics/PodoDay01` … `Topics/PodoDay30`
- Registry order: days 01–30 immediately after the legacy topics
- Category: `Podology`; unlock mode: `Sequential`; order: 1–30
- Standard day coverage: 12 WordCards, 4 Quiz, 4 MakeSentence, 8 pairs
- Day 30 coverage: 12 WordCards, 5 Quiz, 5 MakeSentence, 8 pairs
- New ID ranges: `quiz-1001` … `quiz-1295`,
  `ms-1001` … `ms-1295`, and `ct-1001` … `ct-1298`
- Serbian source text is transliterated and proofread as Serbian Latin.
  Non-ASCII YAML characters are stored with `\uXXXX` escapes.

## Ordered Mapping

| Day | Topic ID | Folder | Focus |
|---:|---|---|---|
| 01 | `podo-day-01` | `PodoDay01` | Люди, кабинет и оборудование |
| 02 | `podo-day-02` | `PodoDay02` | Части стопы и пальцы |
| 03 | `podo-day-03` | `PodoDay03` | Строение ногтя |
| 04 | `podo-day-04` | `PodoDay04` | Описание кожи |
| 05 | `podo-day-05` | `PodoDay05` | Описание ногтя |
| 06 | `podo-day-06` | `PodoDay06` | Приветствие и размещение клиента |
| 07 | `podo-day-07` | `PodoDay07` | Повторение и сценарий встречи |
| 08 | `podo-day-08` | `PodoDay08` | Общие вопросы анамнеза |
| 09 | `podo-day-09` | `PodoDay09` | Вопросы о боли |
| 10 | `podo-day-10` | `PodoDay10` | Травмы и физическая нагрузка |
| 11 | `podo-day-11` | `PodoDay11` | Обувь и носки |
| 12 | `podo-day-12` | `PodoDay12` | Домашний уход |
| 13 | `podo-day-13` | `PodoDay13` | Заболевания, лекарства и аллергии |
| 14 | `podo-day-14` | `PodoDay14` | Полный сбор анамнеза |
| 15 | `podo-day-15` | `PodoDay15` | Стержневая мозоль |
| 16 | `podo-day-16` | `PodoDay16` | Подошвенная бородавка |
| 17 | `podo-day-17` | `PodoDay17` | Вросший ноготь |
| 18 | `podo-day-18` | `PodoDay18` | Онихолизис |
| 19 | `podo-day-19` | `PodoDay19` | Онихогрифоз и деформированный ноготь |
| 20 | `podo-day-20` | `PodoDay20` | Грибковые инфекции |
| 21 | `podo-day-21` | `PodoDay21` | Гиперкератоз, трещины и кожа |
| 22 | `podo-day-22` | `PodoDay22` | Фразы в процессе работы |
| 23 | `podo-day-23` | `PodoDay23` | Объяснение плана процедуры |
| 24 | `podo-day-24` | `PodoDay24` | Уход за ногтями и кожей |
| 25 | `podo-day-25` | `PodoDay25` | Рекомендации по обуви и носкам |
| 26 | `podo-day-26` | `PodoDay26` | Заживление и тревожные признаки |
| 27 | `podo-day-27` | `PodoDay27` | Врач и границы компетенции |
| 28 | `podo-day-28` | `PodoDay28` | Результат и следующий приём |
| 29 | `podo-day-29` | `PodoDay29` | Полный приём от приветствия до прощания |
| 30 | `podo-day-30` | `PodoDay30` | Пять ситуаций: мозоль, бородавка, врастание, онихолизис, онихогрифоз |

## Validation and Legacy IDs

Run **Tools > BalkanSpeak > Validate > Validate Minigame Configs** after any
content edit. It validates every registered topic and enforces the podology
coverage above.

The three legacy topics originally reused the same `quiz-*`, `ms-*`, and
`ct-*` values. Their record text is unchanged, but their IDs are assigned
non-overlapping numeric ranges so all present and future topic selections meet
the global-ID contract.
