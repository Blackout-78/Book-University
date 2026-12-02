# Reader redesign (v0.8.0) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** New Android reader top and bottom bars, a Display sheet with Night and Light themes, and a fix so dark covers are no longer inverted.

**Architecture:** Pure logic (`ReaderTheme`, `Palette`, `ReaderSettings`) lives in shared files under `BookUniversity/`, linked into the Android csproj and a new xunit project. Palettes are applied by swapping DynamicResource brushes in `Application.Resources`. UI changes are confined to `MobileView.axaml(.cs)`.

**Tech Stack:** C# .NET 8, Avalonia 11.3, PDFtoImage, xunit (tests only).

**Spec:** `docs/superpowers/specs/2026-12-01-reader-redesign-design.md`

## Global Constraints

- Offline. No network calls, no Google fonts, icons or services.
- Icons: local `StreamGeometry` paths (Tabler outline, MIT), stored in `BookUniversity.Android/Icons.axaml`.
- Version stamp bottom-left; full version in Settings. Release is `0.8.0`, build `13`.
- Library grid, covers, Continue Reading card and filters are untouched.
- Blackout palette (user-approved). Night: bg `#000000`, bar `#0A0A0A`, sheet `#111111`, text `#F2F2F2`, muted `#9A9A9A`, line `#1C1C1C`, chip `#1C1C1C`, selected `#2A326F`, fill `#313A82`. Light: bg `#F2F2F2`, bar `#FFFFFF`, sheet `#FFFFFF`, text `#111111`, muted `#5C5C5C`, line `#DCDCDC`, chip `#E6E6E6`, selected `#2A326F`, fill `#2A326F`. Navy only on selected items and progress fill; rectangular 8px corners; progress marker is a thin white playhead line.
- Touch targets at least 48dp; text contrast at least 4.5:1.

## Review Focus

- Dark cover with Night and Invert pages off: pixels unchanged (task 1).
- Missing or corrupt settings file: defaults load, no crash (task 2).
- Light palette text and muted text reach 4.5:1 on bg and bar (task 3).
- Very long title: truncates with an ellipsis and never pushes the icons off screen (task 4).
- Switching theme while reading keeps page, zoom and scroll position (task 4).

---

### Task 1: ReaderTheme logic and test project (reproduces the bug)

**Files:**
- Create: `BookUniversity/ReaderTheme.cs`, `BookUniversity.Tests/BookUniversity.Tests.csproj`, `BookUniversity.Tests/ReaderThemeTests.cs`, `.github/workflows/tests.yml`
- Modify: `BookUniversity.Android/BookUniversity.Android.csproj` (link `ReaderTheme.cs`)

**Interfaces:**
- Produces: `enum AppTheme { Night, Light }`; `static class ReaderTheme { static bool ShouldInvertPage(AppTheme theme, bool invertPages) }`

- [ ] **Step 1: Write failing tests** in `ReaderThemeTests.cs`: `Night_InvertOff_DoesNotInvert` (false), `Night_InvertOn_Inverts` (true), `Light_InvertOn_DoesNotInvert` (false), `Light_InvertOff_DoesNotInvert` (false). The test csproj targets `net8.0`, references xunit 2.*, and links `..\BookUniversity\ReaderTheme.cs` via `<Compile Include>`.
- [ ] **Step 2: Run** `dotnet test BookUniversity.Tests` . Expected: build FAIL (`ReaderTheme` not defined).
- [ ] **Step 3: Implement** `ReaderTheme.ShouldInvertPage` returning `theme == AppTheme.Night && invertPages`. Namespace `BookUniversity`, `internal`; add `InternalsVisibleTo` through a `<Compile Include>` link so tests need no attribute.
- [ ] **Step 4: Run** `dotnet test BookUniversity.Tests` . Expected: 4 passed.
- [ ] **Step 5: Add `tests.yml`** (on push and pull_request, ubuntu, setup-dotnet 8.0.x, `dotnet test BookUniversity.Tests`). Commit: `git commit -m "test: ReaderTheme invert rules"`.

### Task 2: ReaderSettings store

**Files:**
- Create: `BookUniversity/ReaderSettings.cs`, `BookUniversity.Tests/ReaderSettingsTests.cs`
- Modify: `BookUniversity.Android/BookUniversity.Android.csproj` (link file), test csproj (link file)

**Interfaces:**
- Consumes: `AppTheme` (task 1)
- Produces: `sealed class ReaderSettings { ReaderSettings(string path); AppTheme Theme {get;set;}; int Brightness {get;set;} /*20-100, default 100*/; bool KeepScreenOn {get;set;}; bool GetInvert(string bookId); void SetInvert(string bookId, bool value); void Save(); }` Follow the JSON-file pattern in `BookmarkStore.cs`.

- [ ] **Step 1: Write failing tests**: `Defaults_WhenFileMissing` (Night, 100, false, invert false), `RoundTrip_PersistsValues`, `CorruptFile_FallsBackToDefaults` (file contains `{not json`), `Brightness_ClampedTo20And100`.
- [ ] **Step 2: Run** `dotnet test BookUniversity.Tests --filter ReaderSettingsTests` . Expected: FAIL (type not defined).
- [ ] **Step 3: Implement** `ReaderSettings` with System.Text.Json, catching all read exceptions into defaults, clamping brightness in the setter.
- [ ] **Step 4: Run** the same filter. Expected: 4 passed.
- [ ] **Step 5: Commit** `feat: reader settings store`.

### Task 3: Palettes and contrast

**Files:**
- Create: `BookUniversity/Palette.cs`, `BookUniversity.Tests/PaletteTests.cs`

**Interfaces:**
- Consumes: `AppTheme`
- Produces: `sealed record Palette(string Bg, string Bar, string Sheet, string Tx, string Mu, string Ln, string Chip, string Sel, string Fill)`; `static class Palettes { static Palette For(AppTheme t); static double Contrast(string hexA, string hexB) }` (WCAG relative-luminance ratio). Values from Global Constraints.

- [ ] **Step 1: Write failing tests**: `Contrast_BlackOnWhite_Is21`, and for both themes `Tx_On_Bg_AtLeast4_5`, `Tx_On_Bar_AtLeast4_5`, `Mu_On_Bg_AtLeast4_5`, `Mu_On_Bar_AtLeast4_5`, `White_On_Sel_AtLeast4_5`.
- [ ] **Step 2: Run** `--filter PaletteTests` . Expected: FAIL (not defined).
- [ ] **Step 3: Implement** `Palette`, `Palettes.For`, `Palettes.Contrast`.
- [ ] **Step 4: Run.** Expected: all pass. If a pair misses 4.5, darken that Light value and say so in the commit message.
- [ ] **Step 5: Commit** `feat: Night and Light palettes with contrast tests`.

### Task 4: Reader UI, theme wiring, Display sheet

**Files:**
- Create: `BookUniversity.Android/Icons.axaml`
- Modify: `BookUniversity.Android/MobileApp.axaml` (merge Icons, define brush resources), `BookUniversity.Android/MobileView.axaml` (replace hard-coded colors with `{DynamicResource Bg/Bar/Sheet/Tx/Mu/Ln/Chip/Sel/Fill}`; new `ReaderRoot` top and bottom bars; `DisplaySheet`; remove `NightButton`), `BookUniversity.Android/MobileView.axaml.cs` (lines 46, 92, 149, 510, 521: replace `_night` with settings; wire sheet), `BookUniversity.Android/MainActivity.cs` (keep screen on flag)

**Interfaces:**
- Consumes: `ReaderSettings`, `ReaderTheme.ShouldInvertPage`, `Palettes.For`
- Produces: `MobileView.ApplyTheme(AppTheme t)` (sets the nine brush resources on `Application.Current.Resources`); named controls `DisplayButton`, `DisplaySheet`, `ThemeNightButton`, `ThemeLightButton`, `InvertSwitch`, `BrightnessSlider`, `KeepOnSwitch`, `PageSlider`, `DimOverlay`.

- [ ] **Step 1: Icons.axaml**: `StreamGeometry` keys `IconBack, IconSearch, IconMore, IconLock, IconZoom, IconBookmark, IconDisplay` from Tabler outline paths. Binding style: `PathIcon Data="{StaticResource IconX}"`.
- [ ] **Step 2: Theme resources**: define the nine brush keys in `MobileApp.axaml`; `ApplyTheme` replaces their colors; call it in the `MobileView` constructor from `ReaderSettings.Theme`. Replace hard-coded Night colors in `MobileView.axaml` outside the library cover grid with the keys.
- [ ] **Step 3: Top bar**: back, two-line title (`TitleText` ellipsis, `SubText` "Page X of Y . N%"), search, more. Each button 48dp with `AutomationProperties.Name`. `TitleText` uses `TextTrimming="CharacterEllipsis"` inside a `*` column.
- [ ] **Step 4: Bottom bar**: `PageSlider` (Minimum 1, Maximum page count; on drag release calls `GoToAsync(value-1)`), then four icon-over-label buttons (Zoom lock toggle, Zoom, Bookmark, Display). The current-page label shows beside the slider. The existing `ZoomPanel` and `SearchPanel` keep working.
- [ ] **Step 5: Display sheet**: bottom-anchored `Border` over the reader, closes on outside tap. Theme segmented buttons call `ApplyTheme` and `settings.Save()` without re-rendering when `ShouldInvertPage` is unchanged, else `RenderAsync(keepScroll: true)`. `InvertSwitch` calls `SetInvert(_key, v)` then `RenderAsync(keepScroll: true)`. `BrightnessSlider` (20-100) sets `DimOverlay.Opacity = (100 - v) / 100.0 * 0.8`. `KeepOnSwitch` sets the window keep-screen-on flag in `MainActivity` (add `Window.AddFlags/ClearFlags(WindowManagerFlags.KeepScreenOn)`).
- [ ] **Step 6: Render fix**: in `RenderAsync` replace `night` with `ReaderTheme.ShouldInvertPage(_settings.Theme, _settings.GetInvert(_key))`.
- [ ] **Step 7: Build** `dotnet build BookUniversity.Android/BookUniversity.Android.csproj -c Release` locally if the Android workload is present, otherwise by CI. Expected: 0 errors. Run `dotnet test BookUniversity.Tests`. Expected: all pass.
- [ ] **Step 8: Emulator check** with the existing `android-test` workflow on the built APK: app starts, process alive, no FATAL in logcat.
- [ ] **Step 9: Commit** `feat: reader top bar, bottom bar, Display sheet, Night and Light themes`.

### Task 5: Version 0.8.0 and release notes

**Files:**
- Modify: `BookUniversity/AppInfo.cs` (Version `0.8.0`, Build `13`), `BookUniversity/VersionHistory.cs` (new first line `v0.8.0 (build 13): Reader redesign, Night and Light themes, dark covers no longer inverted`), `CHANGELOG.md` (new `## v0.8.0 (build 13)` section), `BookUniversity.Android/BookUniversity.Android.csproj` (`ApplicationVersion` 8, `ApplicationDisplayVersion` 0.8.0), `docs/release-notes-android.md`
- Create: `docs/mockup-reader-0.8.0.png` (screenshot of the approved mockup, referenced from the release notes)

- [ ] **Step 1: Bump** the files above.
- [ ] **Step 2: Release notes**: what was added (new bars, Display sheet, Night and Light, brightness, keep screen on), what was fixed (dark covers no longer inverted), and the mockup image.
- [ ] **Step 3: Verify** `dotnet test BookUniversity.Tests` passes and the stamp reads `Book University v0.8.0 (build 13)`.
- [ ] **Step 4: Commit** `release: v0.8.0 reader redesign`, push to main (user allows Blackout-78 pushes), run the release workflow, confirm the signed APK is attached.
