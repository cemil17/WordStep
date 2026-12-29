WordStep HQ — Progress Log (.NET 10)

Current Phase

Phase 4 Completed & Extended (Steps 1–12.1) — Step 13 (Video QA Fixes, Favorites View & Clue Hierarchy Refactor) Active

Completed

[x] Steps 1–6: N-Tier Clean Architecture (Domain, Application, Infrastructure, Mobile, UnitTests) on .NET 10 / C# 14 + Windows build verified (0 warnings, 0 errors).

[x] Security Hygiene (NU1903): Pinned SQLitePCLRaw.lib.e_sqlite3 (2.1.14) and Android-conditional SQLitePCLRaw.lib.e_sqlite3.android (2.1.14).

[x] Steps 7–10: Multi-language infrastructure (LanguageCode, NormalizedGridText, (LanguageCode, Text) uniqueness), auto-discovered seed_*.json with signature-based cache busting, EN/ES/DE packs, scope-aware resume, and multi-language TTS.

[x] Step 11: Added VIBRATE permission, fixed clue banner wrapping (Grid + WordWrap), added SVG/PNG flag chips, and updated app icon/splash (#0F172A).

[x] Step 12: Expanded to 6 languages (EN, ES, DE, IT, FR, PT, 3,600 words), 3×2 dashboard selector, pt-PT TTS locale, multi-language unit tests, and initial cursor/activation fixes.

[x] Step 12.1: Fixed unpackaged Windows DashboardPage x:Name collisions (LogoImage, SelectedLanguageFlagImage), moved flag inside the language pill button, added LanguageHubPage, and synced PropertyChanged flag updates.

In Progress / Next Up (Step 13)

Quick Fixes (Together)

[ ] Replace remaining Turkish modal/button labels (İptal → Cancel, UI consistency).

[ ] Tighten SummaryPage card spacing and add clear Hint / Reveal / Solve / Review badges.

[ ] Strengthen active cell focus highlight on GamePage and clarify Hint button text progression.

Antigravity Tasks (Analysis & Core Implementation)

[ ] Favorites / Saved Words View: Expose a Dashboard entry point/page backed by IProgressRepository to view and practice starred words.

[ ] Hint / Reveal Bug (GameViewModel): Fix no-feedback Hint transition, Reveal letter corruption (HOME → CHMEE) & cursor drift, duplicate ExampleSentence, and preserve movedToNextWord guard.

[ ] Weak Words Count Sync: Eliminate stale 0 flash on Dashboard return.

[ ] Schema, Seed & Clue Engine: Replace TurkishMeaning with Meaning + TargetClue across entities/repos/6-language seed_*.json; add ResolveClueText (Auto / Target / Native).

Tests & Verification

[ ] Run dotnet test tests/WordStep.UnitTests/WordStep.UnitTests.csproj.

[ ] Manual Windows QA for Hint/Reveal/Solve, Favorites list, Weak Words refresh, and 6-language flags/TTS.

[ ] Build signed net10.0-android Release APK and smoke-test on Samsung S24 FE via adb.

Notes

Single source of truth for root progress: C:\Projects\WordStep\PROGRESS.md.

Turkish locale protection enforced (ToUpperInvariant(), StringComparison.OrdinalIgnoreCase).