# EPUB and audiobook support Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans. Steps use checkbox syntax.

**Goal:** Add EPUB reading and audiobook playback to Book University v0.9.0.
**Architecture:** Pure logic in `BookUniversity/` (shared, tested on CI); Android UI and playback in `BookUniversity.Android/`.
**Tech Stack:** Avalonia 11.3, .NET 8 base library (ZipArchive, XDocument), Android MediaPlayer + foreground service, xunit.
**Spec:** docs/superpowers/specs/2026-12-01-epub-audio-design.md

## Global Constraints
Offline. No Google. Night/Light Blackout palette. Version stamp bottom-left. Minimum code. Tests on CI (no local dotnet).

## Review Focus
- EPUB with missing/odd metadata, no cover, or a broken chapter: open the rest, do not crash.
- Old library.json without `Kind`: loads as PDF.
- Audio file that cannot play: show a message, no crash.
- Phone call or earbuds unplugged: pause.
- Empty folder or folder with no audio: report "could not read".

### Task 1: Book kinds and library fields
Files: `BookUniversity/BookKind.cs` (enum `BookKind {Pdf, Epub, Audio}`, `BookKinds.FromFileName(string) -> BookKind?`), `LibraryStore.cs` (Kind, PositionMs, DurationMs, ScrollFraction, Tracks).
Tests: `BookKindTests` (pdf/epub/m4b/mp3/m4a/unknown by extension, case-insensitive).
- [ ] Failing tests, implement, run on CI.

### Task 2: EPUB parser
File: `BookUniversity/EpubBook.cs`: `EpubBook.Open(Stream) -> EpubBook` with `Title`, `Chapters` (list of `EpubChapter(Title, Blocks)`), `CoverBytes`. Blocks are (isHeading, text).
Tests (build EPUB zips in memory): spine order, title from opf, heading/paragraph extraction, entities, skips non-linear/missing items, cover via manifest properties and via `meta name=cover`, garbage zip throws `InvalidDataException`.
- [ ] Failing tests, implement, CI.

### Task 3: Audio timeline
File: `BookUniversity/AudioTimeline.cs`: `AudioTimeline(IReadOnlyList<(string Path,long DurationMs)>, IReadOnlyList<AudioChapter>?)` with `TotalMs`, `ToGlobal(track,offset)`, `Locate(globalMs)`, `ChapterAt(globalMs)`, `NextChapterStart`, `Format(ms)`, `AudioSpeeds`, `NaturalOrder` comparer, `SleepTimer`.
Tests: mapping both ways, chapter lookup, clamping, natural sort, format `1:12:08`/`0:05`, sleep timer expiry and end-of-chapter.
- [ ] Failing tests, implement, CI.

### Task 4: MP4 chapters
File: `BookUniversity/Mp4Chapters.cs`: `Mp4Chapters.Read(Stream) -> List<AudioChapter>` from `moov/udta/chpl`.
Tests: synthetic bytes with 3 chapters; no chpl -> empty; truncated -> empty.
- [ ] Failing tests, implement, CI.

### Task 5: Library import and chips
Android: accept EPUB/audio in file picker; folder import (audio folder = one book, PDFs/EPUBs inside still added); type chips row; type label binding; cover for EPUB from `CoverBytes`.
- [ ] Build on CI; XamlNames test covers new names.

### Task 6: EPUB reader
Android: EpubScroll surface in ReaderRoot; chapter slider/arrows; text size and font in Display sheet; save position.
- [ ] Build on CI.

### Task 7: Audio player and service
Android: AudioRoot screen, AudioService (foreground, MediaPlayer, audio focus, becoming-noisy pause), chapters list, bookmarks, speed, sleep timer; manifest permissions.
- [ ] Build on CI; emulator smoke test (app alive, no crash).

### Task 8: Release
Bump 0.9.0 build 17, version history, changelog, release notes with mockup, merge to main, android-test, verify asset.
