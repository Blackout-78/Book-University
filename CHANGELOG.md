# Book University version history

Offline, private PDF reader for Windows, Linux and Android.

## v0.11.1 (build 22)
- Fixed: on phones a highlight stopped at the first word. Dragging after press-and-hold scrolled the page instead. Now the drag selects every word up to your finger (PDF and EPUB).

## v0.11.0 (build 21)
- Added: highlights and notes in PDFs and EPUBs. Press and hold a word, drag to the last word, let go. Pick one of 4 colors (yellow, blue, green, red), add a note, or copy the text.
- Added: tap a highlight to change its color, edit its note, copy it, or delete it.
- Added: Highlights button in the reader top bar. Lists every highlight and note in the book (All, Highlights, Notes). Tap a card to jump to that page.
- Saved on your device only (highlights.json). PDF pages that are only a picture (scans) have no text to highlight. In EPUBs one highlight stays inside one paragraph.

## v0.10.0 (build 20)
- Added: Windows and Linux app. Same screens, features and look as the phone: library, PDF and EPUB reader, audiobooks, Settings.
- Desktop: arrow keys, Page Up/Down or Space turn pages; Esc goes back; Space plays or pauses audio. Covers fill the window in more columns.
- Desktop audio uses VLC: it is bundled on Windows. On Linux install it once with sudo apt install vlc.
- Downloads: Windows .zip and Linux .tar.gz on the desktop-latest release.

## v0.9.2 (build 19)
- Fixed: button text sat at the top of every button (Settings, chips, toggles). It is now centered.
- Changed: new Settings. Three cards (Page turning, Look, About), real on/off switches, even segmented buttons for Arrows and Arrow size, and a live preview of the arrow style and size.
- Changed: reader bars (top bar, page slider, tools) are hidden when you open a book. Tap the middle of the page to show or hide them. The page now fills the screen.
- Changed: page-turn arrows are see-through (45%) and sit 8px from the corner. Slider style: corner buttons with a progress line between them.

## v0.9.1 (build 18)
- Changed: new library top and bottom. Title bar with search, underlined tabs (Library, Bookmarks, Settings) under it, slimmer Continue card.
- Changed: type chips (All, PDF, EPUB, Audio) and a Filter button (Reading, Finished, Unread) now sit in the bottom bar. Square Blackout corners.
- Cover grid unchanged. Still offline, no Google.

## v0.9.0 (build 17)
- Added: EPUB reading. Reflowing text by chapter, text size and Serif/Sans in the Display sheet, chapter list, search, bookmarks, remembers where you stopped.
- Added: audiobooks. M4B, MP3 and M4A files, or a whole folder as one book. -30s/+30s, speed, sleep timer, chapters, bookmarks. Keeps playing with the screen off.
- Added: library type chips (All, PDF, EPUB, Audio) and a type label on every cover.
- Everything from v0.8.x is unchanged. Still offline, no Google.

## v0.8.2 (build 16)
- Fixed: app crashed on launch in v0.8.1 (slider color aliases). Slider colors are now set in code. Added a test that blocks this.

## v0.8.1 (build 15)
- Android: page-turn arrows in the reader. Four styles (Edges, Pill, Slider row, Corners) and three sizes, chosen in Settings. Optional tap on screen edges and volume keys to turn pages.
- Android: new Settings page (page turning, theme, keep screen on, version history, Open GitHub Releases).
- Fixed: page slider handle now matches the Blackout colors.

## v0.8.0 (build 14)
- Android: new reader top bar (back, title with page and percent, search, more) and bottom bar (page slider, Zoom lock, Zoom, Bookmark, Display).
- Android: Display sheet with Night and Light themes in the Blackout look (black base, navy accents), Invert pages, Brightness, Keep screen on.
- Fixed: Night mode inverted every page, turning dark covers light gray. Pages now invert only when Invert pages is on (off by default, remembered per book).

## v0.7.0 (build 12)
- Android: new Library screen. Cover grid (first page of each PDF, made on the phone), Continue Reading card, filters (All, Reading, Finished, Unread), search, and a + button for Add files or Add folder.

## v0.6.5 (build 11)
- Android: pinch to zoom in the reader (25 to 400), with a percentage badge. Zoom box and lock stay in sync.

## v0.6.4 (build 10)
- Fixed: Android app crashed on open (wrong app theme). Tested on an Android 14 emulator.

## v0.6.3 (build 9)
- Android: shows a crash report on screen if the app fails to start, so the cause can be fixed.

## v0.6.2 (build 8)
- Fixed: the Android app had no icon or Open button after install (the app's own code was missing from the APK). Updated Avalonia to 11.3 to fix the build.

## v0.6.1 (build 7)
- Settings page with version history on Windows and Linux.

## v0.6.0 (build 6)
- Android app: library, reader, zoom lock, search, bookmarks, Night mode.
- Progress bars in the Android library and reader.
- Signed APK built by GitHub Actions and published on GitHub Releases.

## v0.5.0 (build 5)
- Type a zoom number (25 to 400).

## v0.4.0 (build 4)
- Library: add many PDFs at once (files, a whole folder, drag and drop).
- Remembers the last page read for each PDF.
- Remove a PDF from the library without touching the original file.

## v0.3.0 (build 3)
- Search with a results list.
- Bookmarks, saved on this computer.
- Windows and Linux builds published as downloads.

## v0.2.0 (build 2)
- Open a PDF and draw its pages.
- Page turns, zoom, and zoom lock.

## v0.1.0 (build 1)
- Desktop shell in Night style.
- Zoom and Night toggles.
- Version and build stamp.
