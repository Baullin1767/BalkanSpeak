# Dependencies & Project Settings

[← Back to Documentation Index](./README.md)

---

## Unity Version

**Unity 6** — version `6000.0.58f2`

---

## Package Dependencies

From `Packages/manifest.json`:

### Core Packages

| Package | Version | Purpose |
|---------|---------|---------|
| `com.unity.ugui` | 2.0.0 | Unity UI system (Canvas, Button, Text, etc.) |
| `com.unity.inputsystem` | 1.14.2 | Modern input handling (touch, keyboard) |
| `com.unity.render-pipelines.universal` | 17.0.4 | Universal Render Pipeline (URP) |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | JSON serialization (Newtonsoft.Json) |
| `com.unity.addressables` | 2.7.6 | Addressable asset management |
| `com.unity.textmeshpro` | (built-in) | Advanced text rendering (TMP) |

### Development Packages

| Package | Version | Purpose |
|---------|---------|---------|
| `com.unity.test-framework` | 1.5.1 | Unit/integration testing |
| `com.unity.timeline` | 1.8.9 | Timeline animation system |

### Third-Party

| Package | Source | Purpose |
|---------|--------|---------|
| `com.coplaydev.unity-mcp` | Git (main branch) | Custom package |

### Mentioned in CLAUDE.md (May Be Transitive)

| Package | Purpose |
|---------|---------|
| **UniTask** | Async/await for Unity (scene loading, async operations) |
| **UniRx** | Reactive extensions for Unity |

---

## Player Settings

**File:** `ProjectSettings/ProjectSettings.asset`

### General

| Setting | Value |
|---------|-------|
| Product Name | BalkanSpeak |
| Company Name | (default) |
| Color Space | Linear |
| Active Input Handling | Both (old + new) |

### Screen & Orientation

| Setting | Value |
|---------|-------|
| Default Orientation | Portrait |
| Portrait Supported | Yes |
| Portrait Upside Down | Yes |
| Landscape Left | Yes |
| Landscape Right | Yes |
| Default Screen Width | 1920 |
| Default Screen Height | 1080 |

### Android-Specific

| Setting | Value |
|---------|-------|
| Full Screen Mode | Fullscreen |
| Resizable Activity | Enabled |

### iOS-Specific

| Setting | Value |
|---------|-------|
| Portrait Orientations | Enabled |

---

## Render Pipeline

Uses **Universal Render Pipeline (URP)** 17.0.4.

Config assets:
- `Assets/Settings/UniversalRP.asset` — URP pipeline settings
- `Assets/UniversalRenderPipelineGlobalSettings.asset` — Global URP settings

---

## Test Framework

Unity Test Framework 1.5.1 is installed. A test assembly exists:

- **Project:** `BalkanSpeak.WordCards.Tests.EditMode.csproj`
- **Status:** No active test suites yet (assembly is set up but empty)

---

## Solution File

`BalkanSpeak.sln` — compatible with:
- JetBrains Rider
- Visual Studio
- Visual Studio Code (with C# extension)
