# SkyLyrics Desktop — Master Specification Gap Audit

**Audit date:** 2026-11-29  
**Specification:** User-provided `SkyLyrics Desktop — Master Product, UX, UI & Real-Assets Plan`  
**Repository:** `sky-pixel-Sp/LiricsDisplayDiscord_-SPOTIFY-`  
**Working branch:** `feature/skylyrics-2.3-real-assets`  
**Audited source commit:** `fe3f0f67c45014d709a185d71926cbb45bc82353`

This document separates features confirmed in source from features that are partial, missing or not yet accepted on a real Windows device. A passing compile or unit-test run is not evidence that every product workflow is complete.

## 1. Confirmed foundation

| Master-spec area | Current source evidence | Status |
|---|---|---|
| Native Windows app | .NET 10 Windows target, WPF, x64, native windows and installer | Implemented foundation |
| Spotify session | WindowsMediaSessionMonitor uses GSMTC session enumeration, selected source identity, event refresh and reconnect logic | Implemented foundation; real-device acceptance open |
| Track metadata and playback clock | Session metadata, playback state and timeline are mapped into PlaybackSnapshot / PlaybackClock | Implemented foundation |
| Lyrics provider | LRCLIB client supports exact lookup, search, request throttling, 429 Retry-After handling and cancellation | Implemented foundation |
| Match correctness | Candidate ranker and LyricsMatchValidator exist; candidates can be searched and selected in the main window | Implemented foundation |
| Lyric formats | LRC, plain-text and Lyricsfile parsers exist; LyricsDocument distinguishes word, line, unsynced and instrumental modes | Implemented foundation |
| Cache / offline base | SQLite cache and local lyric loader exist | Implemented foundation; negative-cache expiry and full offline UX need audit |
| Synchronization | PlaybackClock and SyncScheduler coordinate lyric state against playback time | Implemented foundation; real Spotify seek/pause/resume acceptance open |
| Secondary display windows | Lyrics Focus and Floating / Mini Player WPF windows exist | Partial; multi-monitor and lifecycle acceptance open |
| Library / import | Cached lyric Library and local LRC / Lyricsfile import paths exist | Partial; favourites, collections and association UX need completion |
| Settings / diagnostics | Settings and Diagnostics windows exist | Partial; Settings still exposes extra Discord and OBS configuration beyond the locked v1 scope |
| Asset browser | AssetCatalogService and AssetLibraryWindow support file discovery, metadata, preview, favorites, apply/reset | Implemented foundation; media collection and device acceptance open |

## 2. Material gaps against the master plan

### Product flow and navigation

- The required three-screen first-run onboarding is not present in the source tree.
- The required five primary destinations (Home, Lyrics, Library, Word Sync Studio, Settings) are not reflected by the current sidebar.
- The current sidebar exposes many separate tools at once, including Focus, Mini Player, Game Mode, Asset Library, import actions, Diagnostics and sync offset. Diagnostics should become a Settings subsection.
- The disconnected-state promise requires a clear **Open Spotify** action and a current, non-stale state. The current source needs explicit verification against that acceptance criterion.

### Word Sync Studio

- `LyricsEditorWindow` is a text-based LRC editor with validation and export.
- It is not a timeline-based word timing studio.
- Missing requirements include mark-word against the playback timeline, seek/replay, nudge, undo/redo, selected-word inspection, monotonic ordering validation and preview using the actual player animation.
- Word highlight must remain disabled unless valid source or user-authored word timestamps exist.

### Real-asset and visual system

- The repository contains one low-resolution raster preview (384 × 216) and one valid thumbnail (320 × 180); the original master (1672 × 941) and display (1280 × 720) exports are not committed.
- The asset package does not yet include the planned set of original backgrounds, onboarding illustrations, empty-state illustrations, share-card templates or actual GIF/video media.
- Existing vector assets and shader sources provide a foundation, but file-level provenance and licence records are incomplete for part of the legacy set.
- The Aurora Fjord generated-output redistribution review is still marked required. This is not legal clearance.
- A full `ASSET_MANIFEST.md` and catalog now exist, but only the explicitly verified files are marked as such.

### Layout and accessibility

- The current MainWindow minimum size is 980 × 610, while the master plan specifies a 900 × 620 minimum.
- The main shell uses fixed side-column widths; there is no verified compact navigation collapse at 1024 × 720 or 900 × 620.
- Reduced-motion and quality controls exist in parts of the app, but the full system-wide preference, keyboard/focus, contrast and text-scale review remains open.

### Final acceptance

- Windows CI proves restore, compile, unit tests, self-contained publish and installer packaging. It does not prove the real Spotify workflow on a physical Windows 11 device.
- No physical install/upgrade/uninstall acceptance, real-session video evidence, multi-monitor test, idle-memory measurement or final visual inspection is recorded.
- The current workflow does not code-sign the installer.

## 3. Asset and build facts

- Latest passing build: Windows CI #270, commit `9039c5f51a7dd507fe65fcc4ff4c4a20db747f96`.
- Test result: 187 / 187 passed; 0 failed, errors or timeouts.
- Installer: `SkyLyricsDesktop-Setup-win-x64-2.3.0.270.exe`.
- Installer size: 78,905,983 bytes.
- Installer SHA-256: `e77dae24fe56849a7acf6bb0becdd72d07fcaa65d602c8a6584962f1474c678f`.
- The installer from run #270 predates the corrected thumbnail in commit `fe3f0f6`. Windows CI #271 is the validation build for the correction.
- The current low-resolution background and thumbnail must not be described as the full production asset package.

## 4. Recommended implementation order

1. **Close P1 — real assets and provenance.** Commit the real 1672 × 941 master and 1280 × 720 display export, regenerate the thumbnail, expand the background collection, and finish file-level manifest / rights review.
2. **Rework information architecture and onboarding.** Add the three-screen first-run flow and consolidate the main navigation into the five specified destinations. Move diagnostics and advanced tools into their appropriate secondary locations.
3. **Build the real Word Sync Studio.** Add timeline-driven word marking, seek/replay, nudge, undo/redo, validation and faithful preview without audio capture or fabricated timing.
4. **Finish responsive and accessibility behavior.** Validate 1440 × 900, 1024 × 720 and 900 × 620; collapse navigation and reduce artwork before clipping lyric text; test Reduced Motion, contrast, keyboard and text scaling.
5. **Complete acceptance.** Run manual Spotify session, lyrics correctness, install/upgrade/uninstall, multi-monitor, memory and visual checks on Windows 11 x64. Record evidence before declaring a public release.

## 5. Exit criteria

Do not mark a phase complete from filenames, XAML markup or a successful CI run alone. The corresponding feature must exist, use real source data/assets, pass automated tests where applicable, and pass the manual acceptance items defined by the master specification.
