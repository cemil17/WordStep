# WordStep

**AI-Powered Language Learning & Crossword Mobile Application**

WordStep, 7 dilde (EN, ES, DE, IT, FR, PT, TR) ve CEFR seviyelerinde (A1–C2) çalışan, çapraz bulmaca tabanlı bir mobil kelime öğrenme uygulamasıdır.

## 1. Technology Stack

- **Framework:** .NET 10
- **Language:** C# 14
- **Mobile:** .NET MAUI (`net10.0-android;net10.0-windows10.0.19041.0`)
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
├── wordstep-hq/
│   └── docs/
├── src/
│   ├── WordStep.Domain/
│   ├── WordStep.Application/
│   ├── WordStep.Infrastructure/
│   └── WordStep.Mobile/
└── tests/
    └── WordStep.UnitTests/
Layer Responsibilities
Project	Responsibility
Domain	Entities, enums, value objects, interfaces
Application	Use cases, crossword engine, validation, SRS
Infrastructure	SQLite, repositories, JSON seeding, platform services
Mobile	MAUI Views, ViewModels, UI and resources
UnitTests	Algorithm, domain and infrastructure tests
3. Core Features
CEFR-based learning: A1, A2, B1, B2, C1, C2 across 6 languages (EN, ES, DE, IT, FR, PT).
Dynamic crossword generation (9x9 default, 10x10 for C1–C2).
Automatic answer validation with Turkish locale-safe normalization.
3-stage hint escalation (contextual sentence, single-letter reveal, full-word solve).
Word pronunciation using Text-to-Speech with locale resolution.
Haptic feedback (android.permission.VIBRATE).
Flashcard-style puzzle summary and Simple SRS (20% mistake review / 80% new or low-mastery).
Offline-first SQLite storage with language-scoped puzzle state persistence.
4. AI Engineering Rules

All AI coding agents working on this project must follow these rules.

4.1 Role and Output
Act as a Senior .NET 10 MAUI and Clean Architecture Engineer.
Avoid unnecessary explanations and conversational filler.
Prefer concise architectural diffs and code.
When modifying existing files, show only changed methods or sections with sufficient context.
Group related interfaces, DTOs and implementations logically.
4.2 Progress Tracking

PROGRESS.md is the single source of truth for development progress.

Before writing code in a new session:

Read PROGRESS.md.
Understand the current phase and completed work.
Identify the next unchecked task.

After every completed feature, bug fix or architectural step, update PROGRESS.md with:

Completed tasks marked [x].
Exact file paths created or modified.
Immediate next task marked [ ].
Architectural decisions and NuGet packages added.
Known edge cases and outstanding issues.

When asked "Nerede kalmıştık?" or "What's next?":

Read PROGRESS.md.
Summarize completed milestones in no more than three bullets.
Identify and propose the next unchecked task.
4.3 Architecture Rules
Domain must have zero external dependencies.
Apply dependency inversion.
Presentation must never access database implementations directly.
Keep business logic outside XAML code-behind.
Use interfaces for repositories and platform services.
Keep responsibilities separated between layers.
4.4 .NET 10 / C# 14 Standards
Target .NET 10.
Use C# 14.
Enable nullable reference types.
Enable implicit usings.
Use primary constructors and collection expressions where appropriate.
Use Span<char> and ReadOnlySpan<char> for allocation-sensitive crossword operations.
Prefer guard clauses such as ArgumentNullException.ThrowIfNull.
Use asynchronous operations for SQLite I/O and puzzle generation.
Use ConfigureAwait(false) in Infrastructure and Application layers where appropriate.
4.5 Turkish Locale Safety
Never use culture-dependent .ToUpper() or .ToLower() for word normalization.
Use .ToUpperInvariant() and .ToLowerInvariant().
Use StringComparison.OrdinalIgnoreCase for case-insensitive comparisons.
Ensure words containing i are not corrupted by Turkish locale conversion.
4.6 AOT and Serialization
Avoid unnecessary reflection-heavy patterns.
Use System.Text.Json Source Generators.
Define [JsonSerializable] metadata for relevant models and seed data.
Keep NativeAOT and trimming compatibility in mind.
4.7 MVVM and Dependency Injection
Use CommunityToolkit.Mvvm.
Prefer [ObservableProperty] and [RelayCommand].
Keep ViewModels testable.
Register services, repositories, ViewModels and Views in MauiProgram.cs.
Use Singleton for shared database and core services where appropriate.
Use Transient for Pages and ViewModels where appropriate.
5. Crossword Engine Specifications
Default board size: 9x9; C1–C2 levels may use 10x10.
Every word except the seed word must intersect at least one existing word.
Candidate scoring: generate up to 50 boards and select highest (IntersectionCount * 10) + PlacedWordCount.
Fallback: skip unplaceable words; retry with another seed word if fewer than 4 words fit.
6. Gameplay Rules
Auto-Check: Validate on final letter; lock and highlight solved words (#4CAF50), flag errors (#E53935), trigger light haptics.
Hint Escalation: (1) Contextual example sentence, (2) Reveal one letter, (3) Solve active word and record mistake/review signal.
Custom Keyboard: Custom MAUI QWERTY input bound directly to GameViewModel.
7. Simple SRS Rules
20%: Words with MistakeCount > 0.
80%: Unseen or low-mastery words matching CEFR level, category, and active LanguageCode.
8. Database and Lifecycle
Auto-discover embedded Data/seed_*.json resources and upsert into wordstep.db3 using signature-based cache busting.
Persist active puzzle state on sleep/completion with LanguageCode scoping.
Abstract TTS and haptics behind IAudioPronunciationService and IHapticService.
9. Design System
Element	Color
Primary	#3F51B5
Accent	#FFB300
Success	#4CAF50
Error	#E53935
Background	#F8F9FA
10. Development Progress

Current Phase: Phase 4 Completed (Steps 1–12) — Step 13 (Learning Unit & Clue Hierarchy Refactor) Next

Detailed task checkboxes and file-level logs live in PROGRESS.md.

Immediate Next Steps
[ ] Step 13: Replace TurkishMeaning with Meaning + TargetClue, reset seed_*.json across 6 languages.
[ ] Fix GameViewModel hint/sentence duplication, Reveal cursor drift, and İptal → Cancel UI leak.
[ ] Add mistake/hint/solve badges on SummaryPage and route Solve words to priority review.
[ ] Run dotnet test tests/WordStep.UnitTests/WordStep.UnitTests.csproj and smoke-test Release APK on Samsung S24 FE.
11. Development Workflow
git clone [https://github.com/cemil17/WordStep.git](https://github.com/cemil17/WordStep.git)
dotnet build WordStep.slnx
dotnet test WordStep.slnx

Repository: https://github.com/cemil17/WordStep
