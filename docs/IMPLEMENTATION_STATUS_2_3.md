# SkyLyrics Desktop 2.3 — Implementation Status

**Target:** Windows 11 x64 · C# 14 · .NET 10 · WPF  
**Working branch:** `feature/skylyrics-2.3-real-assets`  
**Latest source commit:** `1ce8bd6d9ac5c0448a5fe63f0cb57627c11b4421`  
**Latest passing Windows CI:** run #275 · commit `1ce8bd6d9ac5c0448a5fe63f0cb57627c11b4421`  
**Latest installer:** `SkyLyricsDesktop-Setup-win-x64-2.3.0.275.exe`

## Product status against the master specification

| Area | State | Verified implementation / remaining work |
|---|---|---|
| Native platform foundation | Implemented | C# 14, .NET 10 Windows target, native WPF, x64 build and self-contained Windows packaging. |
| Spotify session integration | Implemented foundation | GSMTC session enumeration, source-identity selection, session-change monitoring, reconnect handling and playback timeline publication exist. Real-device Spotify acceptance remains open. |
| Lyrics resolution and correctness | Implemented foundation | LRCLIB exact lookup/search, candidate ranking, match validation, LRC and Lyricsfile parsing, SQLite cache, local import and provider retry/rate-limit handling exist. |
| Playback synchronization | Implemented foundation | PlaybackClock and SyncScheduler anchor lyric position to the media timeline and handle playback state changes. Manual Spotify seek/pause/resume acceptance remains open. |
| Primary user experience | Partial | Main Live Lyrics workspace, Focus, Mini Player, Library, Settings and Diagnostics exist. Current navigation exposes too many tools as permanent items and does not match the five-destination information architecture. |
| First-run onboarding | Implemented foundation | Native three-screen Welcome / Connect to Spotify / Choose your look flow; Spotify GSMTC status, Open Spotify action, Dark / Light / Follow Windows choices, Skip, and first-run persistence. Existing settings files default to onboarding complete so upgrades are not interrupted. Manual visual/device acceptance remains open. |
| Word Sync Studio | Not implemented to specification | LyricsEditorWindow is a plain LRC text editor with validation and export. It is not the requested media-timeline-based word timestamp editor with mark-word, nudge, undo/redo and preview. |
| Library and personalisation | Partial | Cached lyric records and local imports are available. Recent/favourite/collection workflows and full local association UX need acceptance and completion against the master plan. |
| Appearance, motion and accessibility | Partial | Dark/Light/Follow Windows theme modes, customization, quality settings, shader sources and some Reduced Motion handling exist. System theme follows Windows app-theme preference changes. Responsive collapse, full accessibility review and consistent motion behavior across every window remain. |
| Real asset library | Partial | File-based discovery, metadata, SHA-256, category/search/favorites, preview and apply/reset are implemented. Only one low-resolution raster background and one verified thumbnail are currently committed to the library. |
| Brand and illustration package | Partial | Existing logo SVG, ICO, icons, vector backgrounds, textures, note symbols and three original onboarding SVG illustrations now exist. Empty-state illustrations, full share-card templates and a complete traceable asset pack remain. |
| Installer and automated build | CI passed on #275 | Release build, 190 unit tests, self-contained win-x64 publish, Inno Setup compile, installer verification and artifact upload passed. Run #275 includes onboarding and the Windows theme-following changes. |
| Final acceptance | Not complete | Physical Windows 11 install/launch, real Spotify session acceptance, visual review at all target sizes, memory profiling, full asset validation and code-signing readiness remain. |

## Real asset status

The current branch contains:

- `Assets/Library/Backgrounds/aurora-fjord.jpg` — 384 × 216, 6,710 bytes, SHA-256 `6191043db449c974b625d2ee2d2c23ee1d6b60a1b7e1e390e4eae0d1f3928bcf`.
- `Assets/Library/Thumbnails/backgrounds_aurora-fjord.jpg` — 320 × 180, 7,795 bytes, SHA-256 `c1c71eeed2dd649fb3feb7c0822d5953fffdd5b48c7bfafed442731c8d2bde00`. This thumbnail was corrected in commit `fe3f0f6`; run #270 predates that correction.
- `Assets/Library/asset-sources.json` — provenance metadata for the generated Aurora Fjord artwork.
- `Assets/Illustrations/Onboarding/welcome.svg`, `connect.svg` and `appearance.svg` — three original 640 × 480 vector illustrations packaged as WPF resources for the first-run flow.

The original 1672 × 941 master and 1280 × 720 display export exist in the production asset workspace but are not committed to the repository. They are not part of the current installer. The committed 384 × 216 background is a low-resolution preview, not the required production display image.

The asset metadata still says redistribution review is required. The current installer must not be described as a fully rights-cleared public release until that review is recorded.

## Latest passing CI evidence — run #275

**Run:** https://github.com/sky-pixel-Sp/LiricsDisplayDiscord_-SPOTIFY-/actions/runs/46226032267  
**Commit:** `1ce8bd6d9ac5c0448a5fe63f0cb57627c11b4421`  
**Package:** `SkyLyricsDesktop-Setup-win-x64-2.3.0.275.exe`

| Check | Result |
|---|---:|
| Restore | Success |
| Release build | Success |
| Unit tests | 190 passed · 0 failed · 0 errors · 0 timeouts |
| Self-contained win-x64 publish | Success |
| Inno Setup installer compile | Success |
| Installer verification and SHA-256 | Success |
| Installer artifact upload | Success |
| Test-results artifact upload | Success |

**BuildManifest measurements**

- Published application: 84,619,744 bytes.
- Installer: 78,918,532 bytes.
- SHA-256: `347b934d522db99e5c359bb81bd4231c9633b082c367d92e89e6466b0648d3e8`.

The run includes onboarding, the original onboarding SVG resources, first-run preference handling and Follow Windows theme support. It does not represent completion of the full master product specification.

## Remaining manual acceptance

- Install and launch the latest CI artifact on a physical Windows 11 x64 machine.
- Walk through first-run Welcome, Spotify connection status, Skip and all three theme choices; verify that an existing installation bypasses onboarding.
- Confirm minimize, maximize, close, focus and window ownership behavior.
- Connect to a real Spotify Desktop session; validate start, stop, reconnect, track changes, pause, resume and seek.
- Test exact match, ambiguous candidate, no lyrics, provider offline, cached and local-file states.
- Confirm word highlighting only appears with validated word-level source timestamps.
- Test Focus, Mini Player, Game Mode, tray lifecycle and multi-monitor placement.
- Inspect visual layouts at 1440 × 900, 1024 × 720 and 900 × 620.
- Measure idle/playback memory and asset-switching behavior on the reference laptop.
- Record asset rights, source, dimensions, hashes and redistribution approval for every shipped custom visual.
- Confirm installer signing status. The current Windows CI workflow does not perform code signing.
