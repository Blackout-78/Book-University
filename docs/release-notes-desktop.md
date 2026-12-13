**Fixed in v0.11.1:** highlighting stopped at the first word on phones (the drag scrolled the page instead). Press and hold a word, then drag: every word up to your finger is selected.

**Added in v0.11.0:** highlights and notes in PDFs and EPUBs.
- Press and hold a word, drag to the last word, let go. The highlight toolbar shows: 4 colors (yellow, blue, green, red), Note, Copy.
- Tap a highlight to change its color, edit its note, copy it, or delete it.
- Highlights button (pen) in the reader top bar: every highlight and note in the book, with All, Highlights and Notes filters. Tap a card to jump there.
- Saved on your device only. Scanned PDF pages (pictures only) have no text to highlight. In EPUBs one highlight stays inside one paragraph.

**Mockup (v0.11.0)**

![Book University highlights and notes mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-highlights-0.11.0.png)

**Added in v0.10.0:** Book University for Windows and Linux. Same screens and features as the phone: library with covers, PDF and EPUB reading, audiobooks (M4B, MP3, M4A, folders), bookmarks, search, Night and Light themes. Offline, no Google.

**Install (Windows)**
1. Download `BookUniversity-Windows-v0.11.1.zip` from this release.
2. Right-click the zip, choose Extract All.
3. Open the extracted folder and run `BookUniversity.exe`.
4. To update later: download the new zip, delete the old folder, extract the new one.

**Install (Linux)**
1. Download `BookUniversity-Linux-v0.11.1.tar.gz` from this release.
2. Extract it into a new folder: `mkdir BookUniversity && tar -xzf BookUniversity-Linux-v0.11.1.tar.gz -C BookUniversity`
3. Run `./BookUniversity/BookUniversity`
4. For audiobooks, install VLC once: `sudo apt install vlc`

**Keys:** Right arrow, Page Down or Space = next page. Left arrow or Page Up = previous page. Esc = back. Space plays or pauses audio. Click the middle of a page to show or hide the bars.

**Updates:** Settings, then Open GitHub Releases.

**Mockup (v0.10.0)**

![Book University desktop mockup](https://raw.githubusercontent.com/Blackout-78/book-university/main/docs/mockup-desktop-0.10.0.png)
