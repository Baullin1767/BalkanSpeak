# Editor Tools

[← Back to Documentation Index](./README.md)

---

## Config Validation Menu

**File:** `Assets/BalkanSpeak/Sctipts/Editor/ConfigValidationMenu.cs`

### Access

Unity Editor menu: **Tools > BalkanSpeak > Validate > Validate Minigame Configs**

### What It Does

Loads `Topics/topic_registry`, then validates all four content config assets
for every registered topic and logs aggregate statistics to the Unity Console:

```
[ConfigValidation] PASSED. Topics=33, PodologyTopics=30, WordCards=563,
Quiz=279, MakeSentence=279, CompareTranslation=443. IDs are globally unique;
all podology Serbian text is Latin.
```

### Checks Performed

For each registry entry it verifies asset presence, record validity, ID
uniqueness, usable quiz blanks/options, MakeSentence prompts, and translation
pair ambiguity. Podology topics additionally enforce Latin Serbian text and
minimum per-game coverage.

### Use Case

Run this after adding new vocabulary content to verify all configs loaded correctly and entry counts match expectations.

---

## Deleted Editor Tools

The following UI builder scripts previously existed but have been deleted (visible in git status):

| Script | Purpose |
|--------|---------|
| `AllSectionsUiBuilder.cs` | Generated UI for all sections at once |
| `CompareTranslationUiBuilder.cs` | Generated CompareTranslation UI hierarchy |
| `MainMenuUiBuilder.cs` | Generated main menu UI hierarchy |
| `MakeSentenceUiBuilder.cs` | Generated MakeSentence UI hierarchy |
| `QuizUiBuilder.cs` | Generated Quiz UI hierarchy |
| `WordCardsUiBuilder.cs` | Generated WordCards UI hierarchy |
| `ModulePrefabBuilder.cs` | Built module prefabs from generated UI |

These were accessible via **Tools > BalkanSpeak** in the Unity Editor. Their functionality has been replaced by the prefab-based approach with runtime fallback UI generation built into each mini-game MonoBehaviour.
