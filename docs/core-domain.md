# Core Domain & Services

[← Back to Documentation Index](./README.md)

---

All core domain types reside under `Assets/BalkanSpeak/Sctipts/Core/Domain/`.

---

## Entities

### WordRecord

**File:** `Core/Domain/Entities/WordRecord.cs`
**Namespace:** `BalkanSpeak.WordCards`

The fundamental vocabulary unit used across the entire application.

```csharp
public class WordRecord
{
    public string Id       { get; }   // e.g., "seed-hello" or GUID
    public string Serbian  { get; }   // Latin script with stress marks
    public string Russian  { get; }   // Cyrillic
    public WordSource Source { get; } // Seed (0) or User (1)

    public WordRecord(string id, string serbian, string russian, WordSource source)
    public bool IsValid()  // true if both Serbian and Russian are non-empty
}
```

**Used by:** WordCardMiniGame (directly), other mini-games use their own record types.

---

### AddWordResult

**File:** `Core/Domain/Entities/AddWordResult.cs`
**Namespace:** `BalkanSpeak.WordCards`

Result wrapper for word addition operations. Follows the Result pattern (no exceptions).

```csharp
public class AddWordResult
{
    public bool Success           { get; }
    public AddWordStatus Status   { get; }
    public string Message         { get; }
    public WordRecord Word        { get; }

    // Factory methods
    public static AddWordResult Succeeded(WordRecord word)
    public static AddWordResult Failed(AddWordStatus status, string message)
}
```

---

## Enums

### WordSource

**File:** `Core/Domain/Enums/WordSource.cs`

```csharp
public enum WordSource
{
    Seed = 0,   // Pre-loaded from config asset
    User = 1    // Added by user at runtime
}
```

### AddWordStatus

**File:** `Core/Domain/Enums/AddWordStatus.cs`

```csharp
public enum AddWordStatus
{
    Success          = 0,  // Word added successfully
    SerbianRequired  = 1,  // Serbian field empty
    RussianRequired  = 2,  // Russian field empty
    DuplicateSerbian = 3,  // Word already exists (case-insensitive)
    SaveFailed       = 4   // File I/O error during persistence
}
```

---

## Services

### WordDeckService

**File:** `Core/Domain/Services/WordDeckService.cs` (115 lines)
**Namespace:** `BalkanSpeak.WordCards`

The core business logic service for vocabulary management. Merges seed and user word lists, handles validation, and coordinates persistence.

#### Constructor

```csharp
public WordDeckService(IList<WordRecord> seedWords, UserWordStorage userWordStorage)
```

- Accepts pre-loaded seed words and a storage backend
- Immediately loads existing user words from storage
- Builds merged word list

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Words` | `IReadOnlyList<WordRecord>` | Combined seed + user words, deduplicated |

#### Methods

**`AddUserWord(string serbian, string russian)`** → `AddWordResult`

Full validation and persistence pipeline:

```
Input: (serbian, russian)
    ↓ Trim whitespace
    ↓ Check: serbian non-empty → SerbianRequired
    ↓ Check: russian non-empty → RussianRequired
    ↓ Check: no duplicate serbian (case-insensitive) → DuplicateSerbian
    ↓ Create WordRecord with new GUID
    ↓ Add to userWords list
    ↓ Save via UserWordStorage
    ├── Success → rebuild merged list, return Succeeded
    └── Failure → rollback (remove from list), return SaveFailed
```

#### Internal Methods

- **`RebuildMergedWords()`** — Creates a new merged list: seed words first, then user words. Deduplicates by Serbian text (case-insensitive), keeping the first occurrence.
- **`ContainsSerbianWord(string serbian)`** — Case-insensitive search across merged word list.

---

## Placeholder Files

The following files exist as empty namespace placeholders (reserved for future use):

| File | Namespace |
|------|-----------|
| `Core/Domain/Entities/Entities.cs` | — |
| `Core/Domain/Enums/Enums.cs` | — |
| `Core/Domain/Services/Services.cs` | — |
| `Core/Domain/UseCases/UseCases.cs` | — |
| `Core/Infrastructure/IdentityProviders/IdentityProviders.cs` | — |
| `Core/Infrastructure/Utils/Utils.cs` | — |
| `Features/Base/Auth/Auth.cs` | — |
| `Features/Base/Profile/Profile.cs` | — |
| `Features/Sections/CompareTheTranslation/CompareTheTranslation.cs` | — |
