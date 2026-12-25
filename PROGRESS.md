WordStep — Development Progress Log (.NET 10)

Current Phase

Phase 4 Completed & Extended (Steps 1–12) — Step 13 (QA Fixes, Favorites View & Clue Hierarchy Refactor) Active

Completed

[x] Product scope, MVP features (Auto-Check, Hint Escalation, Flashcard Summary, Simple SRS), and CEFR (A1-C2) mechanics defined.

[x] Stitch UI design prompts prepared (Dashboard, Gameplay Grid, Summary).

[x] .NET 10 / C# 14 N-Tier Clean Architecture rules (PROJECT_RULES.md) and bootstrap script (setup.ps1) created.

[x] Step 1: Initialized WordStep.slnx and projects (WordStep.Domain, WordStep.Application, WordStep.Infrastructure, WordStep.UnitTests) with <LangVersion>14</LangVersion>, <Nullable>enable</Nullable>, <ImplicitUsings>enable</ImplicitUsings>.

[x] Step 2: Implemented WordStep.Domain layer with zero external dependencies (Enums, Value Objects, Entities, Interfaces).

[x] Step 3: Implemented WordStep.Application layer (BoardValidator, WordSelector, CrosswordGeneratorEngine, DI).

[x] Step 4: Implemented xUnit test suite in tests/WordStep.UnitTests/ (BoardValidatorTests, WordSelectorTests, CrosswordGeneratorEngineTests, InfrastructureSeedAndSqliteTests).

[x] Step 5: Created curated vocabulary seed data (seed_words.json) and WordStep.Infrastructure layer (NativeAOT JSON context, SQLite persistence, DatabaseSeeder, repositories, TTS/Haptic services).

[x] Step 6: Built .NET 10 MAUI presentation layer (WordStep.Mobile) targeting net10.0-android;net10.0-windows10.0.19041.0 with <MauiXamlInflator>SourceGen</MauiXamlInflator> and x:DataType compiled bindings.

[x] Security Hygiene (NU1903 Fix): Pinned SQLitePCLRaw.lib.e_sqlite3 (2.1.14) and Android-conditional SQLitePCLRaw.lib.e_sqlite3.android (2.1.14) to resolve GHSA-2m69-gcr7-jv3q.

[x] Step 7 (Manual Polish & Video QA Fixes): Level-wide fallback in WordSelector, compacted DashboardPage and SummaryPage layouts, #F8F9FA background to eliminate navigation flash, GamePage Stage 1 hint presentation, and "pen" -> "kalem" correction.

[x] Step 8 (Multi-Language Infrastructure): Added LanguageCode and NormalizedGridText with (LanguageCode, Text) uniqueness and auto-discovered embedded seed_*.json files in DatabaseSeeder.

[x] Step 9 (Spanish Language Integration, Scope-Aware Resume & Multi-Language TTS): Added seed_es.json, language-scoped SavedPuzzleState, leak-free WordSelector fallback, and multi-language TTS locale resolution.

[x] Step 10 (German Language Integration, Signature-Based Auto-Seeding & Multi-Language Tests): Added seed_de.json, signature-based cache busting (wordstep_seed_signature) in DatabaseSeeder, and multi-language unit test assertions.

[x] Step 11 (Android Stabilization, Security Patch, UI Polish & Custom App Icon): Added VIBRATE permission, fixed clue banner wrapping (Grid + WordWrap), added SVG/PNG flag chips, and updated app icon/splash branding (#0F172A).

[x] Step 12 (6-Language Expansion IT/FR/PT, 3×2 Grid, TTS Locale, Seed Meaning Key & Cursor Fix): Expanded dashboard to 3×2 (en, es, de, it, fr, pt), added pt-PT TTS mapping, updated unit tests for 3,600 words, and refined ActivateClue / EvaluateAffectedCluesAsync cursor handling.

[x] Step 12.1 (Unpackaged Windows Asset & Dashboard Language Hub UI Fixes):

Fixed MAUIG2064 / CS0229 / CS0102 duplicate x:Name collisions (LogoImage, SelectedLanguageFlagImage) in DashboardPage.xaml.

Placed LogoImage cleanly in the Top Header (Aspect="AspectFit") and embedded SelectedLanguageFlagImage inside the clickable language-switch button (Border pill).

Updated DashboardPage.xaml.cs with PropertyChanged subscriptions and ApplyUnpackagedFlagSources() so selecting any language (e.g., es) updates the flag immediately.

Added LanguageHubPage.xaml (.cs) and centered the 7-language honeycomb selector.

In Progress / Next Up (Step 13 — Video QA Fixes, Favorites & Clue Hierarchy Refactor)

A. Quick Fixes We Can Do Together (Ufak Tefek)

[ ] UI Language Consistency: Replace remaining Turkish modal/button labels (e.g., İptal → Cancel, Değiştir / Bir dil seçin consistency check with selected UI language).

[ ] Summary Page Rhythm & Badges: Tighten vertical spacing between word cards in SummaryPage.xaml and add clear visual badges (Hint, Reveal, Solve, Review) with tooltip/caption explaining why Review is shown.

[ ] GamePage Focus Feedback: Make the active cell highlight border slightly more distinct when stepping through clues with < / > arrows.

[ ] Hint Button Hierarchy: Clarify button text progression (Hint → Letter / Reveal → Solve) so users immediately see what the next tap will do.

B. Deep Analysis & Implementation Tasks (Antigravity)

[ ] Favorites / Saved Words Feature:

Analysis: Currently users can star words on SummaryPage, but there is no screen or Dashboard entry point to view/practice bookmarked words.

Task: Add a Favorites / Saved Words entry point (Dashboard card or tab) backed by IProgressRepository so bookmarked words can be browsed, listened to (TTS), and un-starred.

[ ] Hint / Reveal Cursor & Letter Overwrite Bug (GameViewModel):

Analysis (from QA video 00:20–00:36 & 01:14–01:20): Pressing Hint on 3 ACROSS gave no visible feedback before advancing to 4 DOWN; pressing Reveal after typing HOME resulted in corrupted cell state (CHMEE) and cursor drift.

Task: Fix Reveal cell indexing and cursor locking, remove duplicate ExampleSentence from ActiveClueMeaning in RefreshBoardPresentation(), and preserve the movedToNextWord guard in PressKeyAsync.

[ ] Dashboard Weak Words Sync Timing:

Analysis (from QA video 01:03 vs 01:48): Review Weak Words briefly displays 0 before updating to 3 on return.

Task: Ensure DashboardViewModel.InitializeAsync() refreshes counts before/during OnAppearing without flashing stale 0 values.

[ ] Schema & Seed Reset (Meaning + TargetClue):

Task: Replace TurkishMeaning with Meaning + TargetClue across Word, WordRecord, WordClue, WordStepJsonContext, and DatabaseSeeder; re-author/normalize seed_*.json for all 6 languages (en, es, de, it, fr, pt).

[ ] Engine & Clue Resolution:

Task: Update CrosswordGeneratorEngine for TargetClue priority + Meaning fallback; add ResolveClueText (Auto A1–A2 native support / B1+ target context, Target, Native) and expose a simple clue-language preference toggle.

C. Test & Verification Checklist

[ ] Unit Tests: Run dotnet test tests/WordStep.UnitTests/WordStep.UnitTests.csproj (verify 6-language seeding, TargetClue fallback, Reveal / cursor invariants, and Favorites repository queries).

[ ] Manual QA (Windows):

[ ] Verify Hint → Reveal → Solve progression on both empty and partially typed words (no letter corruption or unintended jump).

[ ] Star words on SummaryPage, return to Dashboard, and confirm they appear in the new Favorites view.

[ ] Confirm Review Weak Words count updates immediately after finishing a puzzle.

[ ] Switch languages (en, es, de, it, fr, pt, tr) and verify header logo + pill flag + TTS locale.

[ ] Android Release & Device Smoke Test:

[ ] Re-seed SQLite, build signed net10.0-android Release APK, and smoke-test on Samsung S24 FE via adb (vibration, TTS, clue wrapping, flags, app icon).

Architectural Decisions & Notes

Target framework locked to net10.0 across all projects (global.json uses "rollForward": "latestMajor" with .NET 11 SDK).

Turkish locale protection enforced (ToUpperInvariant(), StringComparison.OrdinalIgnoreCase).

Platform features (IAudioPronunciationService, IHapticService, IPuzzleStateRepository) remain abstracted for headless xUnit testing.- [x] [HQ-2026-12-22 16:14] Toprak -> wordstep-hq.html iÃ§ine "Bu butonu Toprak ekledi" butonu eklendi
- [x] [HQ-2026-12-22 16:31] Deniz -> DashboardPage.xaml iÃ§ine "Bu butonu Deniz ekledi" butonu eklendi
- [x] [HQ-2026-12-22 16:32] Deniz -> DashboardPage.xaml UTF-8 test
- [x] [HQ-2026-12-22 16:33] Deniz -> DashboardPage.xaml UTF-8 test
- [x] [HQ-2026-12-22 16:46] Toprak -> wordstep-hq.html iÃ§ine "Bu butonu Toprak ekledi" butonu eklendi
- [x] [HQ-2026-12-22 16:50] Deniz -> wordstep-hq.html iÃ§ine "Bu butonu Deniz ekledi" butonu eklendi
- [x] [HQ-2026-12-22 16:55] Deniz -> wordstep-hq.html iÃ§ine "Bu butonu Deniz ekledi" butonu eklendi
- [x] [HQ-2026-12-22 16:57] Deniz -> wordstep-hq.html iÃ§ine "Bu butonu Deniz ekledi" butonu eklendi
- [x] [HQ-2026-12-29 19:13] Deniz (lead, minor) -> src\WordStep.Mobile\Views\DashboardPage.xaml patch uygulandÄ± (buildOk=True)
- [x] [HQ-2026-12-29 19:28] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:30] Lider (Deniz) -> Toprak [major] kullanÄ±cÄ± onayÄ±na sevk etti: Patch: src/WordStep.Mobile/Views/DashboardPage.xaml
- [x] [HQ-2026-12-29 19:40] Lider (Deniz, minor) -> src\WordStep.Mobile\Views\DashboardPage.xaml sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:41] Lider (Deniz) -> Deniz [major] kullanÄ±cÄ± onayÄ±na sevk etti: Patch: src/WordStep.Mobile/Views/DashboardPage.xaml
- [x] [HQ-2026-12-29 19:47] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:50] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:51] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:53] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:54] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:54] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:56] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:57] Lider (Deniz, lead) -> verify_and_run sonrasÄ± TESTLER BAÅARISIZ (exit=1)
- [x] [HQ-2026-12-29 19:58] Lider (Deniz, lead) -> Testler geÃ§ti, WordStep.Mobile ayaÄŸa kaldÄ±rÄ±ldÄ± (verify_and_run)
- [x] [HQ-2026-12-29 20:01] Lider (Deniz, lead) -> Testler geÃ§ti, WordStep.Mobile ayaÄŸa kaldÄ±rÄ±ldÄ± (verify_and_run)
- [x] [HQ-2026-12-29 20:02] Lider (Deniz, lead) -> Testler geÃ§ti, WordStep.Mobile ayaÄŸa kaldÄ±rÄ±ldÄ± (verify_and_run)
- [x] [HQ-2026-12-29 20:07] Lider (Deniz, lead) -> Testler geÃ§ti, WordStep.Mobile ayaÄŸa kaldÄ±rÄ±ldÄ± (verify_and_run)
- [x] [HQ-2026-12-29 20:07] Lider (Deniz, lead) -> Testler geÃ§ti, WordStep.Mobile ayaÄŸa kaldÄ±rÄ±ldÄ± (verify_and_run)
- [x] [HQ-2026-12-29 20:09] Lider (Deniz, lead) -> Testler geÃ§ti, WordStep.Mobile ayaÄŸa kaldÄ±rÄ±ldÄ± (verify_and_run)
- [x] [HQ-2026-12-29 20:10] Lider (Deniz) -> Toprak [major] kullanÄ±cÄ± onayÄ±na sevk etti: Patch: src/WordStep.Mobile/Views/DashboardPage.xaml

- [x] [2026-12-24] Step 13 Revizyonları: GameViewModel.ResolveClueText A1/A2/Native modunda ExampleSentence karışıklığı giderildi; DashboardPage.xaml '{0} • Change' hizalandı; Windows derlemesi 0W/0E ve 22/22 birim test geçti (seeder count testi hariç).
- [x] [2026-12-24] Step 13 Kapanış: SummaryPage.xaml kart aralığı/rozetler ve GamePage.xaml Hint hiyerarşisi doğrulandı; InfrastructureSeedAndSqliteTests NormalizedGridText tekilleştirmesi (3636) güncellendi; CsWinRT1032 kaynağı (HexLanguageSelectorDrawable.cs:14 IReadOnlyList collection expression) raporlandı.
- [x] [2026-12-24] Final Kapanış: DatabaseSeeder.SeedIfEmptyAsync idempotent hale getirildi (23/23 xUnit geçti); HexLanguageSelectorDrawable.cs CsWinRT1032 uyarısı giderildi; Windows derlemesi 0 Uyarı / 0 Hata.
- [x] [2026-12-24] UI/Rozet & Doğrulama: Kategori modalında İptal kalıntısı temiz, SummaryWordItemViewModel Assisted rozeti aktif, SavedWordsCount dil bazlı filtreleniyor; 23/23 xUnit ve Windows derlemesi (0W/0E) doğrulandı.
- [x] [2026-12-24] ClueMode & SeenPoolHelper: ClueMode (Native/Bridge/Target) enumu, GameViewModel/GamePage anlık mod seçicisi, GameViewModel.RefreshBoardPresentation mükerrer ExampleSentence engeli ve SeenPoolHelper (yalnızca tamamlanan bulmacalarda seenCount/totalCount & cycleCount) eklendi; Windows derlemesi 0W/0E.
- [x] [2026-12-24] SavedWordsPage & GamePage UI: SavedWordsPage/SavedWordsViewModel (IServiceScopeFactory + MainThread + 40'lı batch + dil/seviye filtresi + Summary kart düzeni + MaximumWidthRequest=720) eklendi; GamePage Hint butonu sabit genişlik (96) ve ExampleSentence layout-shift engeli (MinimumHeightRequest=36 + Opacity DataTrigger) tamamlandı; Windows derlemesi 0W/0E.

- [x] [2026-12-24] SavedWordsPage & TTS: SavedWordsPage Summary kart diline (Padding=20,12, ItemSpacing=8, AccentContainer rozet, mavi-mor aksiyon butonları) hizalandı; MauiAudioPronunciationService eksik locale durumunda sessiz kalmak yerine sistem varsayılanına düşecek şekilde düzeltildi; Windows derlemesi 0W/0E.