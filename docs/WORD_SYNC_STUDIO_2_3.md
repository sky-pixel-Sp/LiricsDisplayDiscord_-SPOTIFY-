# SkyLyrics Desktop 2.3 — Word Sync Studio

**Source:** native WPF · Windows GSMTC playback session · Lyricsfile 1.0  
**Current source commit:** `b5e175776161d8d4cc342748e90a25786786ffec`  
**Latest build:** Windows CI #280 · 194 tests passed

## User workflow

1. Open Word Sync Studio from the SkyLyrics sidebar.
2. Start a track in Spotify Desktop. The studio reads the currently selected Windows media session and displays its current playback position.
3. Import a local `.lrc`, `.yaml`, `.yml` or `.lyrics` file, or open the active lyric document from the current track.
4. Select a line and mark its start from the live playback position.
5. Select individual word chips and use **Mark selected word** or **Mark next word** as each word is heard.
6. Use ±50 ms nudges for fine adjustments, with Undo / Redo to reverse edits.
7. Seek to a measured word or replay a measured line through the selected GSMTC media session.
8. Export a Lyricsfile 1.0 document. Unmarked words remain untimed; no word end time is fabricated.

## Timing source and track matching

- `IPlaybackSessionSource.Current` provides the selected `PlaybackSnapshot`.
- The displayed position is interpolated from the latest media timeline using a monotonic `Stopwatch` only while playback status is Playing.
- The estimate is clamped to the snapshot's available start/end bounds.
- The studio records a timestamp only when the document's title/artist and selected source identity match the current media snapshot. Without a matching current track, the timing controls do not write timestamps.
- The app does not record, fingerprint or analyze the audio stream. The user marks timestamps against playback.
- Play, Pause and Seek are sent through the new `IPlaybackSessionController` contract to the active GSMTC session.

## Timestamp integrity

- New line starts and word starts are taken from the measured playback position.
- Word starts are constrained to be non-decreasing in text order.
- Line starts are constrained by neighboring measured line starts and existing word starts.
- Nudging revalidates word order. If a prior end time would become invalid, that end is cleared rather than adjusted by guessing.
- New word end times remain null. The studio does not infer a word's end from the next word.
- Existing source word text is preserved. The source line text remains authoritative when a file contains partial word timing.

## Lyricsfile 1.0 output

`LyricsFileSerializer` writes the application Lyricsfile 1.0 YAML schema:

- version
- metadata: title, artist, album, duration, language, instrumental status
- lines: original line text, measured start/end if present
- words: source word text and measured start/end values if present
- plain text when supplied by the source document

The serializer rejects missing title/artist, empty non-instrumental content, missing line starts in a synchronized export, negative timestamps, and non-monotonic line/word starts. It preserves null word ends rather than filling them in.

## Automated coverage

Four serializer tests verify:

- Word-sync round-trip while preserving null word end times.
- Partial word timing while preserving the complete original line text.
- Rejection of a lyric line without a measured start timestamp.
- Rejection of non-monotonic word timestamps.

The complete Windows CI run #280 passed 194/194 unit tests, built the Release solution, published self-contained win-x64 output and uploaded a verified Windows installer.

## Remaining work / acceptance

- Implement a preview that uses the same rendering and word animation as the main lyric player.
- Add a guided mode for first-time word timing.
- Add a configurable keyboard shortcut for marking the next word.
- Add a draggable seek scrubber/timeline in the studio.
- Manually test track matching, seek/play/pause/replay behavior and timing precision with Spotify Desktop installed on Windows 11.
- Confirm saved Lyricsfile imports back into the normal player and produces identical timed-word highlighting.
- Test pause, resume, seek, reconnect, playback-rate changes if exposed, and track switches.

The studio is an implemented foundation, not a fully accepted release feature until these remaining items are verified.
