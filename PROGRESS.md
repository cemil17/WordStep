# WordStep — Development Progress Log (.NET 10)

## Current Phase
Phase 4 Completed: .NET 10 MAUI Presentation Layer (`WordStep.Mobile`)

## Completed
- [x] Product scope, MVP features (Auto-Check, Hint Escalation, Flashcard Summary, Simple SRS), and CEFR (A1-C2) mechanics defined.
- [x] Stitch UI design prompts prepared (Dashboard, Gameplay Grid, Summary).
- [x] .NET 10 / C# 14 N-Tier Clean Architecture rules (`PROJECT_RULES.md`) and bootstrap script (`setup.ps1`) created.
- [x] Step 1: Initialized `WordStep.slnx` and projects `src/WordStep.Domain/WordStep.Domain.csproj`, `src/WordStep.Application/WordStep.Application.csproj`, `src/WordStep.Infrastructure/WordStep.Infrastructure.csproj`, `tests/WordStep.UnitTests/WordStep.UnitTests.csproj` with `<LangVersion>14</LangVersion>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>` and NuGet packages restored. *(Note: `WordStep.Mobile` was skipped by `setup.ps1` because the `maui` workload is not installed on the local .NET 11.0.100 SDK; `global.json` updated to `"rollForward": "latestMajor"` while all projects strictly target `net10.0`.)*
- [x] Step 2: Implemented `WordStep.Domain` layer with zero external dependencies:
  - Enums: `src/WordStep.Domain/Enums/CefrLevel.cs`, `src/WordStep.Domain/Enums/WordDirection.cs`, `src/WordStep.Domain/Enums/HapticFeedbackKind.cs`
  - Value Objects: `src/WordStep.Domain/ValueObjects/GridPosition.cs`
  - Entities: `src/WordStep.Domain/Entities/Word.cs`, `src/WordStep.Domain/Entities/WordClue.cs`, `src/WordStep.Domain/Entities/UserProgress.cs`, `src/WordStep.Domain/Entities/SavedPuzzleState.cs`
  - Interfaces: `src/WordStep.Domain/Interfaces/IWordRepository.cs`, `src/WordStep.Domain/Interfaces/IProgressRepository.cs`, `src/WordStep.Domain/Interfaces/IPuzzleStateRepository.cs`, `src/WordStep.Domain/Interfaces/IAudioPronunciationService.cs`, `src/WordStep.Domain/Interfaces/IHapticService.cs`
- [x] Step 3: Implemented `WordStep.Application` layer in C# 14:
  - Models: `src/WordStep.Application/Models/PuzzleGenerationRequest.cs`, `src/WordStep.Application/Models/GeneratedPuzzle.cs`, `src/WordStep.Application/Models/WordValidationResult.cs`
  - Services: `src/WordStep.Application/Services/BoardValidator.cs` (`ReadOnlySpan<char>`, `ToUpperInvariant()`, head/tail boundary caps, parallel adjacency checks, Auto-Check clue validation), `src/WordStep.Application/Services/WordSelector.cs` (20% mistake-review / 80% unseen-or-low-mastery Simple SRS), `src/WordStep.Application/Services/CrosswordGeneratorEngine.cs` (9x9 default, 10x10 for C1-C2, up to 50 scored candidate boards, graceful skip & seed retry fallback)
  - DI: `src/WordStep.Application/DependencyInjection.cs`
- [x] Step 4: Implemented and verified xUnit test suite in `tests/WordStep.UnitTests/` (21/21 passing via `dotnet test`):
  - `tests/WordStep.UnitTests/BoardValidatorTests.cs` (tr-TR locale safety `'i' -> 'I'`, parallel adjacency, head/tail caps, same-direction overlap prevention, Auto-Check validation)
  - `tests/WordStep.UnitTests/WordSelectorTests.cs` (20/80 SRS ratio, empty-mistake backfill, level/category filtering)
  - `tests/WordStep.UnitTests/CrosswordGeneratorEngineTests.cs` (C1-C2 10x10 scaling, intersections & scoring, unplaceable word fallback, deterministic seeding, clue numbering)
  - `tests/WordStep.UnitTests/InfrastructureSeedAndSqliteTests.cs` (180-word seed validation, SQLite seeder & repository round-trips, AOT JSON `SavedPuzzleState` persistence, A1-C2 end-to-end puzzle generation)
- [x] Step 5: Created curated vocabulary seed data and `WordStep.Infrastructure` layer:
  - Embedded Seed Data: `src/WordStep.Infrastructure/Data/seed_words.json` (180 unique everyday words: 30 per CEFR level A1-C2 with categories, Turkish meanings, and English `_____` fill-in-the-blank sentences)
  - Serialization (NativeAOT): `src/WordStep.Infrastructure/Serialization/WordStepJsonContext.cs` (`[JsonSerializable]` for `List<Word>`, `Word`, `SavedPuzzleState`)
  - Persistence & Seeder: `src/WordStep.Infrastructure/Persistence/WordStepDbContext.cs`, `src/WordStep.Infrastructure/Persistence/DatabaseSeeder.cs`, `src/WordStep.Infrastructure/Persistence/Entities/WordRecord.cs`, `src/WordStep.Infrastructure/Persistence/Entities/UserProgressRecord.cs`, `src/WordStep.Infrastructure/Persistence/Entities/SavedPuzzleRecord.cs`
  - Repositories: `src/WordStep.Infrastructure/Repositories/SqliteWordRepository.cs`, `src/WordStep.Infrastructure/Repositories/SqliteProgressRepository.cs`, `src/WordStep.Infrastructure/Repositories/SqlitePuzzleStateRepository.cs`
  - Services & DI: `src/WordStep.Infrastructure/Services/MauiAudioPronunciationService.cs`, `src/WordStep.Infrastructure/Services/MauiHapticService.cs`, `src/WordStep.Infrastructure/DependencyInjection.cs`

- [x] Step 6: Built .NET 10 MAUI presentation layer (`src/WordStep.Mobile/WordStep.Mobile.csproj`, targeting `net10.0-android;net10.0-windows10.0.19041.0`, `<LangVersion>14</LangVersion>`, added to `WordStep.slnx`) matching Stitch designs in `/design`:
  - Design Tokens & Styles: `src/WordStep.Mobile/Resources/Styles/Colors.xaml`, `src/WordStep.Mobile/Resources/Styles/Styles.xaml` (extracted from `01_dashboard.html`, `02_gameplay.html`, `03_summary.html`)
  - Session & Converters: `src/WordStep.Mobile/Services/PuzzleSessionService.cs`, `src/WordStep.Mobile/Converters/InvertedBoolConverter.cs`
  - ViewModels (C# 14 partial `[ObservableProperty]` & `[RelayCommand]`): `src/WordStep.Mobile/ViewModels/DashboardViewModel.cs`, `src/WordStep.Mobile/ViewModels/CefrLevelCardItem.cs`, `src/WordStep.Mobile/ViewModels/GameViewModel.cs`, `src/WordStep.Mobile/ViewModels/GridCellViewModel.cs`, `src/WordStep.Mobile/ViewModels/SummaryViewModel.cs`, `src/WordStep.Mobile/ViewModels/SummaryWordItemViewModel.cs`
  - Views & Navigation: `src/WordStep.Mobile/Views/DashboardPage.xaml` (`.cs`), `src/WordStep.Mobile/Views/GamePage.xaml` (`.cs` — dynamic 9x9/10x10 grid, Auto-Check, 3-stage hint, custom QWERTY keyboard, resume/lifecycle persistence), `src/WordStep.Mobile/Views/SummaryPage.xaml` (`.cs` — TTS pronunciation & word bookmarking), `src/WordStep.Mobile/AppShell.xaml` (`.cs`), `src/WordStep.Mobile/App.xaml.cs`, `src/WordStep.Mobile/MauiProgram.cs` (DI + async `DatabaseSeeder`)
  - Verified Windows build: `dotnet build src/WordStep.Mobile/WordStep.Mobile.csproj -f net10.0-windows10.0.19041.0` succeeded with 0 warnings and 0 errors.
- [x] Security Hygiene (NU1903 Fix): `SQLitePCLRaw.bundle_green` (max 2.1.11) transitively pulled vulnerable `2.1.11` (`GHSA-2m69-gcr7-jv3q`); pinned `SQLitePCLRaw.lib.e_sqlite3` (`2.1.14`) in `src/WordStep.Infrastructure/WordStep.Infrastructure.csproj` and `src/WordStep.Mobile/WordStep.Mobile.csproj` (+ `SQLitePCLRaw.lib.e_sqlite3.android` `2.1.14` for `android` TFM) so all builds pass with **0 warnings / 0 errors**.

## In Progress / Next Up
- [ ] Optional: Install Android SDK (`XA5300` on `net10.0-android` when building full `WordStep.slnx`) and `CommunityToolkit.Maui` `14.2.2` if toolkit-specific behaviors/popups are needed later.

## Architectural Decisions & Notes
- Target framework locked to `net10.0` across all projects; `global.json` uses `"version": "10.0.100"` with `"rollForward": "latestMajor"` so the installed `.NET 11.0.100` SDK builds `net10.0` cleanly.
- NuGet packages added: `Microsoft.Extensions.DependencyInjection.Abstractions` (11.0.1) in Application; `sqlite-net-pcl` (1.11.285), `SQLitePCLRaw.bundle_green` (2.1.11), `SQLitePCLRaw.lib.e_sqlite3` (2.1.14), and `Microsoft.Maui.Essentials` (10.0.51) in Infrastructure; `CommunityToolkit.Mvvm` (8.4.2), `SQLitePCLRaw.lib.e_sqlite3` (2.1.14), and `SQLitePCLRaw.lib.e_sqlite3.android` (2.1.14, android TFM) in Mobile (`CommunityToolkit.Maui` skipped because `18.0.0` requires `net11.0` and installing `14.2.2` was declined by user).
- `WordStep.Mobile` targets `net10.0-android;net10.0-windows10.0.19041.0` with `<MauiXamlInflator>SourceGen</MauiXamlInflator>` and `x:DataType` compiled bindings for AOT/Trimming readiness.
- Turkish locale protection enforced (`ToUpperInvariant()` and `StringComparison.OrdinalIgnoreCase`) to prevent `'i' -> 'İ'` corruption in English puzzle grids.
- Platform features (TTS Audio & Haptics) and puzzle persistence (`IPuzzleStateRepository`) abstracted behind Domain interfaces for clean MVVM unit testing; `MauiAudioPronunciationService` and `MauiHapticService` safely guard against `NotImplementedException` when executed from non-MAUI test hosts.

- [x] Step 7 (Manual Polish & Video QA Fixes):
  - `src/WordStep.Application/Services/WordSelector.cs`: Added automatic level-wide fallback when a selected category returns fewer than 8 words (fixes B1 + Daily Life 2-word puzzle repetition).
  - `src/WordStep.Mobile/Views/DashboardPage.xaml`: Tightened vertical spacing, compacted Resume banner and 5x5 preview, and set `BackgroundColor="#F8F9FA"` to fit all sections cleanly without scroll/flash.
  - `src/WordStep.Mobile/Views/SummaryPage.xaml`: Fixed right-edge clipping by moving `MaximumWidthRequest="480"` inside `ScrollView`, adding `LineBreakMode="TailTruncation"`, and setting `BackgroundColor="#F8F9FA"`.
  - `src/WordStep.Mobile/ViewModels/GameViewModel.cs`: Verified Stage 1 Hint escalation displays the English fill-in-the-blank context sentence and updates `HintButtonText` clearly.

- [x] Step 7 (Manual Polish & Video QA Fixes):
  - `src/WordStep.Application/Services/WordSelector.cs`: Added automatic level-wide fallback when a selected category returns fewer than 8 words (fixes B1 + Daily Life 2-word puzzle repetition).
  - `src/WordStep.Mobile/Views/DashboardPage.xaml`: Tightened vertical spacing, compacted Resume banner and 5x5 preview, and set `BackgroundColor="#F8F9FA"` to fit all sections cleanly without scroll/flash.
  - `src/WordStep.Mobile/Views/SummaryPage.xaml`: Fixed right-edge clipping by moving `MaximumWidthRequest="480"` inside `ScrollView`, adding `LineBreakMode="TailTruncation"`, and setting `BackgroundColor="#F8F9FA"`.
  - `src/WordStep.Mobile/ViewModels/GameViewModel.cs`: Updated `RefreshBoardPresentation()` so Stage 1 Hint escalation directly appends the English context sentence to `ActiveClueMeaning`.
  - `src/WordStep.Infrastructure/Data/seed_words.json`: Updated `"pen"` Turkish translation to `"kalem"`.
  - `src/WordStep.Mobile/Views/GamePage.xaml` & `AppShell.xaml`: Added `BackgroundColor="#F8F9FA"` to eliminate navigation white flash.
- [x] Step 8 (Multi-Language Infrastructure):
  - Added `LanguageCode` and `NormalizedGridText` to `Word` and `WordRecord` with composite unique index (`IX_Words_Lang_Text`).
  - Updated `IWordRepository.GetByLevelAsync` and `SqliteWordRepository` to filter/upsert by `(LanguageCode, Text)`.
  - Refactored `DatabaseSeeder` to auto-discover and upsert all embedded `seed_*.json` resources while inferring `LanguageCode` from filenames.
  - Updated unit test stubs and fallback expectation in `WordSelectorTests.cs` (21/21 passing).

- [x] Step 9 (Spanish Language Integration, Scope-Aware Resume & Multi-Language TTS):
  - `src/WordStep.Infrastructure/Data/seed_es.json`: Added 600 CEFR-level Spanish vocabulary records (100 per level) bundled automatically via `<EmbeddedResource Include="Data\seed_*.json" />` in `WordStep.Infrastructure.csproj`.
  - `src/WordStep.Application/Services/WordSelector.cs`: Added `languageCode = "en"` parameter to `SelectCandidateWordsAsync` and propagated it to both primary and category-fallback `GetByLevelAsync` queries to prevent cross-language leakage.
  - `src/WordStep.Application/Services/CrosswordGeneratorEngine.cs`: Propagated `request.LanguageCode` to `WordSelector` and added `GetGridText(word)` helper to use `NormalizedGridText` (accent-stripped) during grid validation, intersection scoring, placement, and clue generation.
  - `src/WordStep.Domain/Entities/SavedPuzzleState.cs`: Added `LanguageCode` property (default `"en"`) for language-scoped puzzle persistence.
  - `src/WordStep.Mobile/ViewModels/DashboardViewModel.cs`: Enabled `LanguageCode = SelectedLanguageCode` in `LaunchPuzzleAsync`, wrapped `SelectLanguageAsync` in `try/catch/finally`, and scoped `HasSavedPuzzle` and `ResumeSavedPuzzleAsync` to match `SelectedLanguageCode`.
  - `src/WordStep.Mobile/ViewModels/GameViewModel.cs`: Tracked `_languageCode` across generated and resumed puzzles, persisted it in `SaveCurrentStateAsync`, and prefixed `LevelBadgeText` with the active language badge (`EN` / `ES`).
  - `src/WordStep.Application/Interfaces/IAudioPronunciationService.cs`, `src/WordStep.Mobile/Services/MauiAudioPronunciationService.cs`, & `src/WordStep.Mobile/ViewModels/SummaryViewModel.cs`: Extended `SpeakWordAsync` with `languageCode = "en"`, added `ResolvePreferredLocaleTag` (`en-US`, `es-ES`, `de-DE`, `fr-FR`, `it-IT`) with language-prefix fallback, and passed `_completedLanguageCode` from `SummaryViewModel` (with dynamic uppercase language badge).
  - `tests/WordStep.UnitTests/WordSelectorTests.cs`: Updated `StubWordRepository.GetByLevelAsync` to filter by `LanguageCode` and added unit tests verifying strict language filtering and leak-free category fallback.
  - `tests/WordStep.UnitTests/InfrastructureSeedAndSqliteTests.cs`: Updated assertions for 1,200 total records (100 per language per CEFR level), `(LanguageCode, Text)` uniqueness, and `NormalizedGridText` A–Z validation.
  - Verified EN/ES switching, metrics isolation, and gameplay end-to-end on Windows after clearing the legacy local SQLite `.db3` file.
- [ ] Pending Cleanup (Before Adding Next Languages):
  - Remove the 6 remaining intra-language duplicate entries across `seed_words.json` / `seed_es.json` to achieve 1,200 unique `(LanguageCode, Text)` records and 23/23 passing unit tests.
  - Ensure `DashboardPage.OnAppearing` refreshes metrics when returning from an in-progress ES puzzle so the scoped `Resume` banner appears immediately.


- [x] Step 10 (German Language Integration, Signature-Based Auto-Seeding & Multi-Language Tests):
  - `src/WordStep.Infrastructure/Persistence/DatabaseSeeder.cs`: Added signature-based cache-busting (`wordstep_seed_signature` via `Preferences` with `Microsoft.Maui.Storage`) and `DistinctBy((LanguageCode, Text))` deduplication so newly added `seed_*.json` files automatically upsert into SQLite without manually deleting `.db3` (preserving `UserProgress` and saved puzzle state). Wrapped `Preferences` calls in `try/catch (NotImplementedException)` for headless unit test compatibility.
  - `src/WordStep.Infrastructure/Data/seed_de.json`: Added 600 curated German CEFR vocabulary records (100 per level, A1–C2) with A–Z `NormalizedGridText` (`Ä→AE`, `Ö→OE`, `Ü→UE`, `ß→SS`) and `_____` fill-in-the-blank example sentences.
  - `src/WordStep.Mobile/ViewModels/DashboardViewModel.cs`: Added `IsGermanSelected` property and updated `OnSelectedLanguageCodeChanged`.
  - `src/WordStep.Mobile/Views/DashboardPage.xaml`: Restored and completed all three language selector chips side-by-side (`EN • English`, `ES • Español`, `DE • Deutsch`).
  - `src/WordStep.Mobile/ViewModels/GameViewModel.cs`: Generalized `LevelBadgeText` prefix to dynamically display `_languageCode.Trim().ToUpperInvariant()` (supporting `EN`, `ES`, `DE`, and future languages).
  - `tests/WordStep.UnitTests/InfrastructureSeedAndSqliteTests.cs`: Updated assertions for 1,800 total words (300 per CEFR level; 100 each for `en`, `es`, `de`), `(LanguageCode, Text)` uniqueness, and `SavedPuzzleState.LanguageCode` round-trip.
  - `tests/WordStep.UnitTests/WordSelectorTests.cs`: Extended strict language filtering and category-fallback leak tests to include `de` alongside `en` and `es`.
- [ ] Next Steps:
  - Run `dotnet test tests/WordStep.UnitTests/WordStep.UnitTests.csproj` to confirm all tests pass after adding `seed_de.json`.
  - Prepare Android build/testing (`net10.0-android`) and verify TTS locales on Android.

- [x] Step 11 (Android Stabilization, Security Patch, UI Polish & Custom App Icon):
  - **Android Crash Fix (`VIBRATE`):** Added `android.permission.VIBRATE` to `AndroidManifest.xml` to prevent app crashes on Samsung S24 FE when entering letters or using hints.
  - **Security Vulnerability Remediation (`NU1903`):** Resolved `GHSA-2m69-gcr7-jv3q` vulnerability without suppressing warnings via `NoWarn`:
    - `src/WordStep.Infrastructure/WordStep.Infrastructure.csproj`: Added `SQLitePCLRaw.lib.e_sqlite3` `2.1.14` with `ExcludeAssets="runtime;native"` alongside `SQLitePCLRaw.bundle_green` `2.1.11`.
    - `src/WordStep.Mobile/WordStep.Mobile.csproj`: Added platform-conditional `SQLitePCLRaw.lib.e_sqlite3.android` `2.1.14` (Android) and `SQLitePCLRaw.lib.e_sqlite3` `2.1.14` (non-Android).
  - **Clue Banner Wrapping Fix:**
    - `src/WordStep.Mobile/Views/GamePage.xaml`: Replaced `HorizontalStackLayout` with `Grid ColumnDefinitions="Auto,*"` and switched `ActiveClueMeaning` from `LineBreakMode="TailTruncation"` to `LineBreakMode="WordWrap"` (`MaxLines="3"`) so long clue texts wrap cleanly instead of truncating on the right.
  - **Dashboard Language Flag Chips:**
    - `src/WordStep.Mobile/Resources/Images/`: Added `flag_gb.svg`, `flag_es.svg`, and `flag_de.svg` for consistent cross-platform rendering (avoiding Windows emoji font fallback to `GB`/`ES`/`DE` text).
    - `src/WordStep.Mobile/Views/DashboardPage.xaml`: Updated the language selector chips (`EN • English`, `ES • Español`, `DE • Deutsch`) to use `<HorizontalStackLayout>` with `<Image Source="flag_*.png" WidthRequest="18" HeightRequest="12" Aspect="AspectFill" />`.
  - **Custom App Icon & Branding:**
    - `src/WordStep.Mobile/WordStep.Mobile.csproj`: Removed default `.NET` purple icon foreground (`ForegroundFile="Resources\AppIcon\appiconfg.svg"`), updated `MauiIcon` to `Resources\AppIcon\appicon.png`, and aligned icon/splash background color to `#0F172A`.
- [ ] Next Steps:
  - Run `dotnet test tests/WordStep.UnitTests/WordStep.UnitTests.csproj` to confirm all tests pass after adding `seed_de.json` and updating SQLite packages.
  - Verify `flag_gb.svg`, `flag_es.svg`, and `flag_de.svg` render properly on both Windows and Android (check file extensions / OneDrive sync and clear `bin`/`obj`).
  - Place the final Stitch-generated `appicon.png` into `src/WordStep.Mobile/Resources/AppIcon/` and confirm no default overlay remains.
  - Publish the signed Android Release APK using:
    `dotnet publish src\WordStep.Mobile\WordStep.Mobile.csproj -f net10.0-android -c Release -p:AndroidPackageFormat=apk -p:AndroidSdkDirectory="%LOCALAPPDATA%\Android\Sdk"`
  - Install and smoke-test the Release APK on Samsung S24 FE (clue wrapping, flags, app icon, vibration, and TTS locales).
- [x] Step 12 (6-Language Expansion IT/FR/PT, 3×2 Grid, TTS Locale, Seed Meaning Key & Cursor Fix):
  - **3×2 Language Selector (`DashboardPage.xaml` & `DashboardViewModel.cs`):** Expanded the dashboard language selector from 3 chips to a 3×2 `Grid` supporting all 6 languages (`en`, `es`, `de`, `it`, `fr`, `pt`) and added `IsItalianSelected`, `IsFrenchSelected`, and `IsPortugueseSelected` properties (with `OnSelectedLanguageCodeChanged` notifications).
  - **Views & Summary Multi-Language Support (`GamePage.xaml`, `SummaryPage.xaml`, `SummaryViewModel.cs`):** Verified multi-language bindings across `GamePage` and `SummaryPage` and confirmed dynamic language badge & puzzle generation flow in `SummaryViewModel`.
  - **TTS Locale Support (`MauiAudioPronunciationService.cs`):** Added `"pt" => "pt-PT"` mapping alongside `"en-US"`, `"es-ES"`, `"de-DE"`, `"fr-FR"`, and `"it-IT"` in `ResolvePreferredLocaleTag`.
  - **Clue Meaning Mapping & Seed Keys (`CrosswordGeneratorEngine.cs`, `Word.cs`, `seed_it.json` / `seed_fr.json` / `seed_pt.json`):** Confirmed `Word.TurkishMeaning` and `WordClue.ClueText` mapping and identified normalizing `"Definition"` keys to `"TurkishMeaning"` in `seed_it.json`, `seed_fr.json`, and `seed_pt.json` (plus re-seeding SQLite) so `ActiveClueMeaning` renders cleanly on new languages.
  - **Unit Tests (`InfrastructureSeedAndSqliteTests.cs` & `WordSelectorTests.cs`):** Updated seed/SQLite tests for 6 languages (3,600 total words; 100 per CEFR level per language; A1–C2 puzzle generation across all 6 languages) and extended `SelectCandidateWordsAsync_FiltersStrictlyByLanguageCode` to `en`, `es`, `de`, `it`, `fr`, and `pt`.
  - **Gameplay Cursor & Clue Activation (`GameViewModel.cs`):** Updated `ActivateClue` so an empty, unlocked starting cell stays on cell 1 instead of jumping to cell 2 (advancing only when the first cell is occupied/locked), and updated `EvaluateAffectedCluesAsync` (`Task<bool>`) + `PressKeyAsync` so transitioning to the next word after solving does not advance an extra cell (`AdvanceToNextEditableCellInActiveClue`).

## In Progress / Next Up
- [ ] Run `dotnet test tests/WordStep.UnitTests/WordStep.UnitTests.csproj` to verify all 6-language tests pass.
- [ ] Build signed Android Release APK (`net10.0-android`) and install/smoke-test on Samsung S24 FE via `adb`.