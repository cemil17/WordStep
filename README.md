# WordStep

**AI-Powered Language Learning & Crossword Mobile Application**

WordStep, kullanıcıların İngilizce kelime bilgisini geliştirmesini hedefleyen, CEFR seviyelerine (A1–C2) göre çalışan, çapraz bulmaca tabanlı bir mobil öğrenme uygulamasıdır.

## 1. Technology Stack

- **Framework:** .NET 10
- **Language:** C# 14
- **Mobile:** .NET MAUI
- **Architecture:** N-Tier Clean Architecture
- **Database:** SQLite (`sqlite-net-pcl`)
- **MVVM:** CommunityToolkit.Mvvm
- **Testing:** xUnit
- **Serialization:** System.Text.Json Source Generators

## 2. Project Structure

```text
WordStep.slnx
├── global.json
├── README.md
├── PROJECT_RULES.md
├── PROGRESS.md
├── design/
│   ├── 01_dashboard.html
│   ├── 02_gameplay.html
│   └── 03_summary.html
├── antigravity/
│   └── rules.md
├── src/
│   ├── WordStep.Domain/
│   ├── WordStep.Application/
│   ├── WordStep.Infrastructure/
│   └── WordStep.Mobile/
└── tests/
    └── WordStep.UnitTests/
```

### Layer Responsibilities

| Project | Responsibility |
|---|---|
| Domain | Entities, enums, value objects, interfaces |
| Application | Use cases, crossword engine, validation, SRS |
| Infrastructure | SQLite, repositories, JSON seeding, platform services |
| Mobile | MAUI Views, ViewModels, UI and resources |
| UnitTests | Algorithm, domain and infrastructure tests |

## 3. Core Features

- CEFR-based learning: A1, A2, B1, B2, C1, C2.
- Dynamic crossword generation.
- Automatic answer validation.
- Contextual hints and progressive word revealing.
- Word pronunciation using Text-to-Speech.
- Haptic feedback.
- Learning progress tracking.
- Flashcard-style puzzle summary.
- Simple Spaced Repetition System (SRS).
- Offline-first SQLite storage.
- Puzzle state persistence.

## 4. AI Engineering Rules

All AI coding agents working on this project must follow these rules.

### 4.1 Role and Output

- Act as a Senior .NET 10 MAUI and Clean Architecture Engineer.
- Avoid unnecessary explanations and conversational filler.
- Prefer concise architectural diffs and code.
- When modifying existing files, show only changed methods or sections with sufficient context.
- Group related interfaces, DTOs and implementations logically.

### 4.2 Progress Tracking

`PROGRESS.md` is the single source of truth for development progress.

Before writing code in a new session:

1. Read `PROGRESS.md`.
2. Understand the current phase and completed work.
3. Identify the next unchecked task.

After every completed feature, bug fix or architectural step, update `PROGRESS.md` with:

- Completed tasks marked `[x]`.
- Exact file paths created or modified.
- Immediate next task marked `[ ]`.
- Architectural decisions and NuGet packages added.
- Known edge cases and outstanding issues.

When asked "Nerede kalmıştık?" or "What's next?":

- Read `PROGRESS.md`.
- Summarize completed milestones in no more than three bullets.
- Identify and propose the next unchecked task.

### 4.3 Architecture Rules

- Domain must have zero external dependencies.
- Apply dependency inversion.
- Presentation must never access database implementations directly.
- Keep business logic outside XAML code-behind.
- Use interfaces for repositories and platform services.
- Keep responsibilities separated between layers.

### 4.4 .NET 10 / C# 14 Standards

- Target .NET 10.
- Use C# 14.
- Enable nullable reference types.
- Enable implicit usings.
- Use primary constructors and collection expressions where appropriate.
- Use `Span<char>` and `ReadOnlySpan<char>` for allocation-sensitive crossword operations.
- Prefer guard clauses such as `ArgumentNullException.ThrowIfNull`.
- Use asynchronous operations for SQLite I/O and puzzle generation.
- Use `ConfigureAwait(false)` in Infrastructure and Application layers where appropriate.

### 4.5 Turkish Locale Safety

This is a critical requirement.

- Never use culture-dependent `.ToUpper()` or `.ToLower()` for word normalization.
- Use `.ToUpperInvariant()` and `.ToLowerInvariant()`.
- Use `StringComparison.OrdinalIgnoreCase` for case-insensitive comparisons.
- Ensure English words containing `i` are not corrupted by Turkish locale conversion.

### 4.6 AOT and Serialization

- Avoid unnecessary reflection-heavy patterns.
- Use System.Text.Json Source Generators.
- Define `[JsonSerializable]` metadata for relevant models and seed data.
- Keep NativeAOT and trimming compatibility in mind.

### 4.7 MVVM and Dependency Injection

- Use CommunityToolkit.Mvvm.
- Prefer `[ObservableProperty]` and `[RelayCommand]`.
- Keep ViewModels testable.
- Register services, repositories, ViewModels and Views in `MauiProgram.cs`.
- Use Singleton for shared database and core services where appropriate.
- Use Transient for Pages and ViewModels where appropriate.

## 5. Crossword Engine Specifications

### Board

- Default board size: 9x9.
- C1–C2 levels may use 10x10 boards.
- Every word except the seed word must intersect at least one existing word.
- Words must not create unintended adjacent character sequences.
- Validate surrounding cells and head/tail boundaries before placement.

### Candidate Scoring

Generate up to 50 candidate boards in memory.

Select the board with the highest score:

`(IntersectionCount * 10) + PlacedWordCount`

### Fallback Rules

- Skip words that cannot be placed.
- Never throw an exception merely because a word does not fit.
- Apply a maximum iteration limit.
- If fewer than four words fit, retry using another seed word.

## 6. Gameplay Rules

### Auto-Check

When the final letter of an active word is entered:

- Validate the word immediately.
- Correct answers: green (`#4CAF50`).
- Incorrect answers: red (`#E53935`).
- Trigger light haptic feedback.
- Lock correctly completed words.

### Hint Escalation

Hints must follow this order:

1. Show a contextual example sentence, if available.
2. Reveal one letter in the active word.
3. Reveal the entire active word and increment `MistakeCount`.

### Custom Keyboard

- Do not rely on the native OS soft keyboard for crossword grid input.
- Implement a custom MAUI keyboard.
- Bind keyboard input directly to the active cell in `GameViewModel`.
- Automatically advance to the next empty cell.
- Skip locked cells.
- Provide a dedicated "Next Word" button.

## 7. Simple SRS Rules

The puzzle word pool should follow this distribution:

- 20%: Words with `MistakeCount > 0`.
- 80%: Unseen or low-mastery words.

All selected words must match the target CEFR level and selected category.

## 8. Database and Lifecycle

### Database Seeding

- Seed `wordstep.db3` on first application launch.
- Use embedded `seed_words.json`.
- Deserialize using System.Text.Json Source Generators.
- Perform initialization asynchronously.
- Display a loading indicator until initialization completes.

### App Lifecycle Persistence

- Save active puzzle state to SQLite.
- Persist on app sleep and word completion.
- Restore unfinished puzzles when the application restarts.

### Audio and Haptics

Wrap platform APIs behind interfaces:

- `IAudioPronunciationService`
- `IHapticService`

ViewModels must not directly depend on MAUI platform APIs.

## 9. Design System

| Element | Color |
|---|---|
| Primary | `#3F51B5` |
| Accent | `#FFB300` |
| Success | `#4CAF50` |
| Error | `#E53935` |
| Background | `#F8F9FA` |

### Stitch Design References

Before implementing any MAUI page, inspect its corresponding reference under `/design`.

| Reference | Page |
|---|---|
| `design/01_dashboard.html` | Dashboard |
| `design/02_gameplay.html` | Gameplay |
| `design/03_summary.html` | Summary |

Translate HTML/CSS into native MAUI layouts:

- Use `Grid`, `VerticalStackLayout` and `HorizontalStackLayout`.
- Prefer `Border` for cards and rounded containers.
- Centralize colors and styles in `Resources/Styles/Colors.xaml` and `Styles.xaml`.
- Avoid unnecessary nested layouts.
- Preserve reference spacing, typography, corner radii and colors.

## 10. Development Progress

**Current Phase:** Phase 1 – .NET 10 Solution Setup & Core Domain Layer

### Completed

- [x] Product scope and MVP features defined.
- [x] CEFR A1–C2 learning mechanics defined.
- [x] Auto-Check, Hint Escalation, Flashcard Summary and Simple SRS specified.
- [x] Stitch UI design references prepared.
- [x] .NET 10 / C# 14 architecture rules documented.
- [x] Solution structure created.
- [x] Domain entities and interfaces created.
- [x] Crossword engine, BoardValidator and WordSelector implemented.
- [x] Initial xUnit tests created.
- [x] Initial multilingual seed data added.
- [x] MAUI Dashboard, Gameplay and Summary pages created.
- [x] Initial GitHub repository created and code pushed.

### Next Steps

- [ ] Verify clean .NET 10 build across all five projects.
- [ ] Review crossword placement, intersection and adjacency edge cases.
- [ ] Verify Turkish locale safety with dedicated tests.
- [ ] Verify SRS 20/80 distribution.
- [ ] Review SQLite seeding and persistence.
- [ ] Verify app lifecycle puzzle restoration.
- [ ] Review custom keyboard behavior and auto-check.
- [ ] Validate all MAUI pages against Stitch references.
- [ ] Run the complete unit test suite.

### Architectural Decisions

- .NET 10 is the target framework.
- C# 14 language features are preferred.
- SQLite is the local persistence solution.
- System.Text.Json Source Generators are used for serialization.
- Platform-specific TTS and haptics are abstracted behind interfaces.
- Turkish locale-safe normalization is mandatory.
- `PROGRESS.md` remains the authoritative development task tracker.

---

## 11. Development Workflow

Clone the repository:

```bash
git clone https://github.com/cemil17/WordStep.git
```

Build the solution:

```bash
dotnet build WordStep.slnx
```

Run tests:

```bash
dotnet test WordStep.slnx
```

Commit and push changes:

```bash
git add .
git commit -m "Describe your changes"
git push
```

**Repository:** https://github.com/cemil17/WordStep
