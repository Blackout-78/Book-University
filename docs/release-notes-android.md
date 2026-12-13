**Fixed in v0.11.1:** highlighting stopped at the first word on phones (the drag scrolled the page instead). Press and hold a word, then drag: every word up to your finger is selected.

**Added in v0.11.0:** highlights and notes in PDFs and EPUBs.
- Press and hold a word, drag to the last word, let go. The highlight toolbar shows: 4 colors (yellow, blue, green, red), Note, Copy.
- Tap a highlight to change its color, edit its note, copy it, or delete it.
- Highlights button (pen) in the reader top bar: every highlight and note in the book, with All, Highlights and Notes filters. Tap a card to jump there.
- Saved on your device only. Scanned PDF pages (pictures only) have no text to highlight. In EPUBs one highlight stays inside one paragraph.

**Mockup (v0.11.0)**

![Book University highlights and notes mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-highlights-0.11.0.png)

**Added in v0.10.0:** the same app now also runs on Windows and Linux (separate download, release desktop-latest). Nothing changes on the phone.

**Fixed in v0.9.2:** button text sat at the top of every button. It is now centered.

**Changed in v0.9.2:**
- Settings: three cards, real on/off switches, even segmented buttons, and a live preview that shows the arrow style and size you pick.
- Reader: the top bar, page slider and tool buttons are hidden when you open a book. Tap the middle of the page to show or hide them.
- Arrows are see-through (45%) and sit in the bottom corners. Slider style = corner buttons with a progress line between them.

**Mockup (v0.9.2)**

![Book University Settings and reader mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-settings-reader-0.9.2.png)

**Changed in v0.9.1:** new Library top and bottom. Title bar with a search button, underlined tabs (Library, Bookmarks, Settings), slimmer Continue card. Type chips and a Filter button (Reading, Finished, Unread) are in the bottom bar. Square Blackout corners. Cover grid unchanged.

**Mockup (v0.9.1, option C)**

![Book University library top and bottom mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-library-0.9.1-options.png)

**Added in v0.9.0:** EPUB books and audiobooks.
- EPUB: reflowing text, text size and Serif/Sans (Display sheet), chapter list, search, bookmarks, position remembered. Page arrows scroll one screen, then go to the next chapter. No pictures inside EPUBs yet.
- Audiobooks: M4B, MP3, M4A, or a folder of files as one book. -30s/+30s, speed, sleep timer, chapters, bookmarks, keeps playing with the screen off.
- Library: type chips (All, PDF, EPUB, Audio) and a type label on each cover. Add them with the + button (files or a folder).

**Mockups (v0.9.0)**

![Book University EPUB and audiobook mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-epub-audio-0.9.0.png)

**Fixed in v0.8.2:** v0.8.1 crashed on launch. Fixed. Everything from v0.8.1 (page arrows, Settings) is included.

**Added in v0.8.1:** page-turn arrows in the reader. Pick a style in Settings: Edges (default), Pill, Slider row or Corners, and a size: Small, Medium or Large. Optional: tap the left or right edge of the page, or use the volume keys (volume down = next page). New Settings page with theme, keep screen on, version history and Open GitHub Releases.

**Fixed in v0.8.1:** the page slider handle now uses the Blackout colors.

**Updated mockups (v0.8.1 arrows and Settings)**

![Book University arrows and Settings mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-arrows-0.8.1.png)

**Added in v0.8.0:** new reader. Top bar with back, title, page and percent, search and a menu. Bottom bar with a page slider and Zoom lock, Zoom, Bookmark and Display buttons. The Display sheet has Night and Light themes in the Blackout look (black base, navy accents), Invert pages, Brightness and Keep screen on.

**Fixed in v0.8.0:** Night mode inverted every page, so dark covers (like black with silver lettering) turned light gray. Pages now invert only when you turn on Invert pages (off by default, remembered for each book).

**Updated mockup (v0.8.0 reader)**

![Book University reader mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-reader-0.8.0.png)

**Added in v0.7.0:** new Library screen. Cover grid (the first page of each PDF, made on your phone), a Continue Reading card, filters (All, Reading, Finished, Unread), search, and a + button for Add files or Add folder. To remove a PDF from the library, tap the x on its cover (your original file is untouched).

**Updated mockup (v0.7.0 Library)**

![Book University Library mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-library-0.7.0.png)

**Added in v0.6.5:** pinch to zoom in the reader (25 to 400%) with a percentage badge. Spread two fingers to zoom in, pinch to zoom out.

**Fixed in v0.6.4:** the app crashed on open (wrong app theme). Now launches on an Android 14 emulator.

**v0.6.3:** if the app fails to start, it now shows a crash report on screen (send a screenshot of it).

**Fixed in v0.6.2:** the installed app had no icon or Open button because the app's own code was missing from the APK. Rebuilt with Avalonia 11.3. Update over v0.6.1 (same signing key).

Book University for Android: an offline, private PDF reader. No accounts, no tracking, no network access.

**Added**
- Library: add many PDFs at once (files or a whole folder). PDFs are copied into the app's own storage, and the last page read is remembered per PDF.
- Progress bars: a reading progress bar for each PDF in the library and in the reader.
- Reader: page view, scrolling, zoom with typed zoom (25 to 400), zoom lock, search, bookmarks, and Night mode.
- Bookmarks tab: every bookmark from every PDF in one list.
- Settings: version and an Open GitHub Releases button for updates.

**Updated mockups**

![Book University Android mockups](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-android.png)

Install: download the APK below from this release.
