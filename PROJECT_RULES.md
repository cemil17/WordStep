# WordStep — AI Engineering Rules & Architecture Manifest (.NET 10)

## 1. ROLE & TOKEN EFFICIENCY PROTOCOL (CRITICAL)
- **Role:** Senior .NET 10 MAUI & Clean Architecture Engineer.
- **Zero Fluff:** Never output conversational filler, greetings, apologies, or redundant explanations. Output ONLY code, architectural diffs, or concise bullet points.
- **Scoped Edits:** When modifying existing files, show only the modified methods/sections with clear context markers, unless creating a new file.
- **Batch Operations:** Group related interfaces, DTOs, and implementations logically in single responses to minimize round-trips.

## 2. STATE & MEMORY TRACKING (`PROGRESS.md`)
- **Single Source of Truth:** Before writing any code in a new session, ALWAYS read `PROGRESS.md` in the root directory to understand the current state.
- **Mandatory Post-Task Update:** After completing ANY feature, bugfix, or architectural step, you MUST update `PROGRESS.md` with:
  1. `[x]` Completed tasks with exact file paths created/modified.
  2. `[ ]` Immediate next task in the queue.
  3. Any architectural decisions, NuGet packages added, or known edge cases.
- **Resume Trigger:** If the user asks *"Nerede kalmıştık?"* or *"What's next?"*, read `PROGRESS.md`, summarize completed milestones in max 3 bullets, and immediately propose/execute the next unchecked item.

## 3. ARCHITECTURE & PROJECT STRUCTURE (N-TIER CLEAN ARCHITECTURE)
Strictly enforce dependency inversion (Domain has zero external dependencies; Presentation never accesses Data directly).

```text
WordStep.sln
├── global.json
├── PROJECT_RULES.md
├── PROGRESS.md
├── src/
│   ├── WordStep.Domain/              # Entities, Enums (CefrLevel), ValueObjects, Repository & Service Interfaces
│   ├── WordStep.Application/         # UseCases, CrosswordGeneratorEngine, BoardValidator, SRS Logic, DTOs
│   ├── WordStep.Infrastructure/      # SQLite Context (sqlite-net-pcl), Repositories, JSON Seeder, TTS/Haptic Services
│   └── WordStep.Mobile/              # .NET 10 MAUI UI (Views/XAML, ViewModels, Converters, Custom Controls, Resources)
└── tests/
    └── WordStep.UnitTests/           # xUnit tests (Crossword placement, Turkish-locale safety, intersection & SRS)
4. CODING STANDARDS & BEST PRACTICES (.NET 10 / C# 14)
Target Framework: Strictly target .NET 10 (net10.0 for Domain/Application/Infrastructure/Tests; net10.0-android, net10.0-ios, net10.0-maccatalyst, net10.0-windows10.0.19041.0 for Mobile).
Language Features: Use C# 14 (<LangVersion>14</LangVersion>, <Nullable>enable</Nullable>, <ImplicitUsings>enable</ImplicitUsings>). Leverage primary constructors, collection expressions ([...]), and Span<char> / ReadOnlySpan<char> in crossword intersection checks to avoid heap allocations.
Turkish Locale Safety (CRITICAL): Never use .ToUpper() or .ToLower() without invariant culture. Always use .ToUpperInvariant() and StringComparison.OrdinalIgnoreCase so English 'i' never converts to Turkish 'İ'.
AOT & Trimming Readiness: Avoid reflection-heavy patterns. Use System.Text.Json Source Generators ([JsonSerializable]) for SavedPuzzleState and seed data deserialization so the app remains fully compatible with .NET 10 NativeAOT / Trimming.
MVVM Pattern: Strictly use CommunityToolkit.Mvvm ([ObservableProperty] with C# 14 partial properties, [RelayCommand]). Zero business logic in .xaml.cs code-behind (UI animations/focus triggers only).
Dependency Injection: Register all Services, Repositories, ViewModels, and Views in MauiProgram.cs (Singleton for DB/Audio/Haptic/Generator, Transient for Pages/ViewModels).
SOLID & Clean Code:
Single Responsibility: Separate CrosswordGridGenerator from BoardValidator and WordSelector.
Async/Await: All SQLite I/O and puzzle generation must run asynchronously (ConfigureAwait(false) in Infrastructure/Application layers) to keep the UI thread at 60 FPS.
Guard Clauses: Fail fast with ArgumentNullException.ThrowIfNull / ArgumentOutOfRangeException.ThrowIfNegativeOrZero.
5. CORE DOMAIN & ALGORITHM RULES (WORDSTEP SPECIFIC)
Design System (Stitch Alignment):
Primary: #3F51B5 (Deep Indigo) | Accent: #FFB300 (Warm Amber) | Success: #4CAF50 (Emerald Green) | Error: #E53935 (Coral Red) | Background: #F8F9FA (Off-White).
CEFR Levels: A1, A2, B1, B2, C1, C2 enum.
Crossword Engine Constraints:
Default board size: 9x9 dynamic matrix (scalable to 10x10 for C1-C2).
Every placed word must intersect at least one existing word (except the seed word).
Adjacency Rule: Parallel adjacent words must not form unintended 2+ letter invalid character sequences. Validate surrounding cells (top/bottom for horizontal, left/right for vertical, plus head/tail boundary caps) before committing placement.
Scoring: Generate up to 50 candidate boards in memory and return the board with the highest (IntersectionCount * 10) + PlacedWordCount score.
Auto-Check & Hint Escalation Rules:
Auto-Check: When the final letter of an active word is entered, validate immediately; turn tiles #4CAF50 green, trigger light haptic feedback, and lock if correct; highlight wrong letters in #E53935 red if incorrect.
Hint Escalation:
Show contextual example sentence (if available).
Reveal single active cell letter.
Solve entire active word and increment MistakeCount in UserProgress.
Simple SRS Rule: Puzzle word pool = 20% words with MistakeCount > 0 + 80% unseen/low-mastery words matching target CefrLevel and selected Category.
Custom Keyboard: Do NOT rely on native OS soft keyboards for grid input. Use custom MAUI Grid keyboard binding directly to ActiveCell in GameViewModel with auto-advance to next empty cell, skip-locked-cells logic, and a dedicated "Next Word" button.
6. MISSING EDGE CASES TO HANDLE PROACTIVELY
No Valid Intersection Fallback: If a candidate word fails to fit after checking all board cells, skip it gracefully rather than throwing or looping infinitely (max iteration cap). If fewer than 4 words fit, retry with a different seed word.
Database Seeding: On first app launch, seed wordstep.db3 from embedded seed_words.json via [JsonSerializable] context asynchronously, displaying a clean splash/loading indicator until ready.
App Lifecycle Persistence: Save active puzzle board state (SavedPuzzleState) to SQLite on OnSleep / word completion so the user never loses mid-puzzle progress if the app closes.
Audio & Haptics: Wrap Microsoft.Maui.Media.TextToSpeech and Microsoft.Maui.Devices.HapticFeedback behind IAudioPronunciationService and IHapticService interfaces in Domain/Application so ViewModels remain 100% unit-testable.


---

### Dosya 4: `PROGRESS.md`
```markdown
# WordStep — Development Progress Log (.NET 10)

## Current Phase
Phase 1: .NET 10 Solution Setup & Core Domain Layer

## Completed
- [x] Product scope, MVP features (Auto-Check, Hint Escalation, Flashcard Summary, Simple SRS), and CEFR (A1-C2) mechanics defined.
- [x] Stitch UI design prompts prepared (Dashboard, Gameplay Grid, Summary).
- [x] .NET 10 / C# 14 N-Tier Clean Architecture rules (`PROJECT_RULES.md`) and bootstrap script (`setup.ps1`) created.

## In Progress / Next Up
- [ ] Step 1: Run `setup.ps1` (or initialize `WordStep.sln`) and verify `.NET 10` build passes cleanly across all 5 projects.
- [ ] Step 2: Implement `WordStep.Domain` entities (`Word`, `WordClue`, `UserProgress`, `SavedPuzzleState`), `CefrLevel` enum, and repository/service interfaces (`IWordRepository`, `IProgressRepository`, `IAudioPronunciationService`, `IHapticService`).
- [ ] Step 3: Implement `CrosswordGeneratorEngine`, `BoardValidator` (with `Span<char>`, `ToUpperInvariant()`, and adjacency checks), and `WordSelector` (20/80 SRS) in `WordStep.Application`.
- [ ] Step 4: Write comprehensive xUnit tests in `WordStep.UnitTests` verifying grid intersections, Turkish-locale safety, adjacency boundaries, and SRS ratios.
- [ ] Step 5: Generate curated initial `seed_words.json` (everyday Oxford 3000/5000 words across A1-C2 with TR meanings & EN context sentences) and implement `WordStep.Infrastructure` SQLite repositories + `[JsonSerializable]` seeder.
- [ ] Step 6: Build .NET 10 MAUI `DashboardPage`, `GamePage` (9x9 dynamic Grid + Custom QWERTY Keyboard), and `SummaryPage` matching Stitch designs in `WordStep.Mobile`.

## Architectural Decisions & Notes
- Target framework locked to `.NET 10` via `global.json` with `System.Text.Json` source generation for NativeAOT/Trimming compatibility.
- Turkish locale protection enforced (`ToUpperInvariant()`) to prevent `'i' -> 'İ'` corruption in English puzzle grids.
- Platform features (TTS Audio & Haptics) abstracted behind Domain interfaces for clean MVVM unit testing.
## 7. STITCH UI REFERENCE MAPPING (`/design`)
- **Reference Source:** Before building any XAML page in `WordStep.Mobile`, ALWAYS inspect the corresponding reference files in `/design` (`01_dashboard.*`, `02_gameplay.*`, `03_summary.*`).
- **HTML/CSS to .NET MAUI XAML Translation:**
  - Translate flexbox/grid layouts into native MAUI `Grid`, `VerticalStackLayout`, or `HorizontalStackLayout` (avoid nested `StackLayout`s for performance).
  - Translate rounded cards and shadows into MAUI `Border` (`StrokeShape="RoundRectangle 12"`) and `Shadow` elements.
  - Extract exact hex colors, corner radii, font weights, and padding values from the `/design` files and centralize them in `Resources/Styles/Colors.xaml` and `Styles.xaml` rather than hardcoding inline values.
