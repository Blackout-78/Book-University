# EPUB and audiobook support (v0.9.0) - Design

**Status:** approved by the user ("approved") on the mockup `docs/mockup-epub-audio-0.9.0.png`.

## Intent
Book University reads PDFs only. The user also wants EPUB books and audiobooks in the same library, offline, no Google, installed from GitHub.

## Goals
- Library holds PDF, EPUB and audio. Type filter chips: All, PDF, EPUB, Audio. Each cover has a type label.
- EPUB reader: reflowing text by chapter, text size and font (Serif/Sans) in the Display sheet, chapter slider, page arrows, bookmarks, Night/Light, remembered position.
- Audiobook player: play/pause, -30s, +30s, speed (0.75x to 2.0x), sleep timer (15/30/45/60 min, end of chapter), chapter list, bookmarks, remembered position, plays with the screen off.
- Formats: EPUB; M4B, MP3, M4A, plus a folder of audio files imported as one book.

## Non-goals
- No images inside EPUB text in v0.9.0 (text, headings, paragraphs only). No DRM EPUBs. No streaming, no network.
- No Windows/Linux UI in this release.

## Anti-goals
- Existing PDF reading, covers grid, Night/Light, arrows and Settings must not change behavior.
- No new permissions beyond what audio playback needs (foreground service, notifications).

## Approaches considered
1. **Reuse the existing reader page for EPUB** (a text surface next to the PDF image; reuse top bar, slider, arrows, Display sheet). Least code, one look. **Chosen.**
2. Separate EPUB view. More code, duplicated bars, risk of drift.
3. WebView for EPUB. Heavier, harder to theme, more surface for network use.
For audio: a separate player screen (own root), Android `MediaPlayer` owned by a foreground service so playback survives the screen turning off. **Chosen** over Media3 (extra dependency) and over playing inside the activity (dies when backgrounded).

## Design calls (mine, user can override)
- Library entry gets `Kind` (Pdf default, so old libraries still load), plus `PositionMs`/`DurationMs` for audio and `ScrollFraction` for EPUB. EPUB position: chapter index in `LastPage`, `Pages` = chapter count.
- EPUB parsing is pure logic in the shared project using only the .NET base library (ZipArchive, XDocument), so it is unit-tested on CI.
- Audio timeline (tracks, chapters, global position, sleep timer, time formatting) is pure logic, unit-tested. Single-file M4B chapters come from the MP4 `chpl` atom when present; otherwise one chapter. A folder of files uses one chapter per file in natural order (2 before 10).
- Type chips are a second row above the existing Reading/Finished/Unread chips. The type label stays at the bottom-right of the cover (existing spot) instead of top-left. Audio playback speed 1.0x default.
- Sleep timer "end of chapter" stops at the next chapter boundary.

## Left to the builder
Exact layout spacing, icon paths (local Tabler-style), notification text.
