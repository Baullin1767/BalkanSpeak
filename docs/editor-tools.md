# Editor Tools

[← Back to Documentation Index](./README.md)

---

## Config Validation Menu

**File:** `Assets/BalkanSpeak/Sctipts/Editor/ConfigValidationMenu.cs`

### Access

Unity Editor menu: **Tools > BalkanSpeak > Validate > Validate Minigame Configs**

### What It Does

Loads all four content config assets from Resources and logs their statistics to the Unity Console:

```
[ConfigValidation] WordCards=42, Quiz=8, MakeSentence=6, CompareTranslation=10.
FoundAssets: WordCards=true, Quiz=true, MakeSentence=true, CompareTranslation=true
```

### Checks Performed

| Config | Asset Path | Metric |
|--------|-----------|--------|
| WordCards | `WordCards/seed_words` | Number of word entries |
| Quiz | `Quiz/questions` | Number of questions |
| MakeSentence | `MakeSentence/puzzles` | Number of puzzles |
| CompareTranslation | `CompareTranslation/pairs` | Number of pairs |

Also reports whether each asset was successfully found and loaded.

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
