# Reader redesign (v0.8.0) design

Status: approved by the user as a mockup on 2026-12-01 ("approved"). Android only.

## Intent
The library cover grid (poster layout) stays exactly as is. The reader's top bar and bottom bar look plain and the only theme control is a Night toggle that inverts every page, which turns the user's black-with-silver-lettering covers light gray. The user wants a better look and feel with real Dark (Night) and Light modes.

## Goals
- New reader top bar: back, title with "Page X of Y . N%" under it, search, more menu.
- New reader bottom bar: draggable page slider (1 to N), four icon plus label buttons: Zoom lock, Zoom, Bookmark, Display.
- Display sheet: Theme (Night or Light), Invert pages toggle, Brightness slider, Keep screen on toggle.
- Night and Light apply to the whole Android app, not only the reader.
- Fix the bug: pages are inverted only when Theme is Night and Invert pages is on.

## Non-goals
- No change to the library grid, covers, Continue Reading card, or filters.
- No EPUB or audiobook work (separate plan, v0.9.0).
- No Windows or Linux UI changes.

## Anti-goals
- Nothing online, no Google fonts, icons or services. Icons are local vector paths (Tabler, MIT) embedded in the app.
- A dark cover must never be inverted unless the user turns Invert pages on.

## Constraints
- Offline and private. Settings live in a local JSON file beside the library data.
- Version stamp stays bottom-left; full version in Settings. Release is v0.8.0 (build 13), signed with the existing key (no key changes).
- Release description shows the updated mockup.

## Approaches
1. Theme brushes as DynamicResource keys swapped at runtime (picked): one place defines Night and Light palettes, XAML references keys, so Light needs no second layout.
2. Two copies of every screen: rejected, doubles the layout to maintain.
3. Follow the phone's system theme only: rejected, the user asked for a choice in the app.

## Decisions made by the builder (not the user)
- Invert pages is remembered per book and defaults to off, so covers display true. The mockup showed it on; off is the safe default because on reproduces the bug.
- Theme and brightness are global. Brightness dims with an overlay inside the app only, it does not change system brightness.
- Keep screen on is off by default and applies in the reader only.
- Palette is the user's Blackout theme (approved 2026-12-01): plain black base, dark gray #1C1C1C surfaces, navy #2A326F and #313A82 only on selected items and progress, rectangular 8px corners, thin white playhead line. Light mode is the same navy on #F2F2F2 and white.
