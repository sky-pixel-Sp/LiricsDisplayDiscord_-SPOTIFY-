# SkyLyrics Desktop 2.3 — Asset Inventory

**Repository:** `sky-pixel-Sp/LiricsDisplayDiscord_-SPOTIFY-`  
**Branch:** `feature/skylyrics-2.3-real-assets`  
**Audit source commit:** `1ce8bd6d9ac5c0448a5fe63f0cb57627c11b4421`  
**Audit date:** 2026-11-29

## Repository facts

The solution is a native Windows desktop application:

- C# 14 / .NET 10 Windows target.
- WPF desktop UI.
- x64 target and Windows CI.
- Existing Inno Setup installer workflow.
- Existing Windows GSMTC, LRCLIB, SQLite cache and playback scheduler layers.

## Existing visual source inventory

| Area | Files / state | Finding |
|---|---|---|
| Vector backgrounds | 6 SVG | Aurora, graphite, ocean, splash, sunset and violet scene files. These are vector scenes, not a photographic raster collection. |
| Vector textures | 4 SVG | Bokeh, grain, light-leak and vignette. |
| Note symbols | 3 SVG | Blue, mint and violet note symbols. |
| UI icons | 10 SVG | Activity, audio-lines, file-music, focus, gamepad, headphones, list-music, maximize, panel-bottom and settings. |
| Branding | 1 logo SVG + 1 ICO | Existing brand files; full logo/mark/wordmark export package and provenance review remain open. |
| Onboarding illustrations | 3 original SVG | Welcome, Connect to Spotify and Choose your look; 640 × 480 viewBox, embedded as WPF resources. |
| Font notices | 2 OFL text notices | Poppins and Bebas Neue notices exist. The exact bundled font binaries and build-time font provenance still require validation. |
| Effects | 2 HLSL source files | Grain and chromatic aberration shader sources; not pre-rendered motion assets. |
| Animated media | 0 committed GIF / MP4 / WebM assets | The asset browser can preview supported media, but no real animated media pack has passed acceptance. |
| Visualizer artwork | 0 media-based visualizer scenes | Existing waveform is rendered by application code; no real sample-driven media scene pack is committed. |

## Current raster library

| Path | Dimensions | Bytes | SHA-256 | State |
|---|---:|---:|---|---|
| `src/SkyLyrics.Desktop/Assets/Library/Backgrounds/aurora-fjord.jpg` | 384 × 216 | 6,710 | `6191043db449c974b625d2ee2d2c23ee1d6b60a1b7e1e390e4eae0d1f3928bcf` | Valid JPEG preview; too small to be the production display master. |
| `src/SkyLyrics.Desktop/Assets/Library/Thumbnails/backgrounds_aurora-fjord.jpg` | 320 × 180 | 7,795 | `c1c71eeed2dd649fb3feb7c0822d5953fffdd5b48c7bfafed442731c8d2bde00` | Valid JPEG; corrected in commit `fe3f0f6`. |

The 1672 × 941 original master and 1280 × 720 display export remain outside the repository in the production asset workspace. They must be committed as real files before the library can be considered complete. The current low-resolution JPEG is not a substitute for those variants.

## Existing application features to preserve

- GSMTC playback session monitoring and source identity selection.
- LRCLIB lookup, parsing, candidate ranking and match validation.
- Local LRC / Lyricsfile import and SQLite cache.
- PlaybackClock and SyncScheduler as the sole lyric timing authority.
- Focus window, Mini Player, Game Mode, OBS overlay and Discord presence.
- Theme/customization preferences, system tray and global hotkey services.
- Asset catalog discovery and native WPF Asset Library.

Decorative animations and visualizer effects must never modify lyric timestamps or fabricate audio samples.

## 21st.dev visual research

21st.dev searches returned music-player, music-player-card, waveform-player and synchronized-lyrics patterns, plus welcome and empty-state components. These are visual references only. The product remains native WPF; React/shadcn snippets are not embedded in the desktop runtime. The intended direction remains Premium Editorial Music Interface: calm, readable, restrained, music-focused and non-cyber.

## Onboarding source assets

The native first-run window uses three committed SVG illustrations:

- `src/SkyLyrics.Desktop/Assets/Illustrations/Onboarding/welcome.svg`
- `src/SkyLyrics.Desktop/Assets/Illustrations/Onboarding/connect.svg`
- `src/SkyLyrics.Desktop/Assets/Illustrations/Onboarding/appearance.svg`

Each has a 640 × 480 viewBox and is included as a WPF resource. The window is shown only when no local settings file existed on first launch. Its connection state comes from the real GSMTC session inventory; the app does not fabricate a Spotify connection state.

## Asset readiness

P0 inventory is documented. The three onboarding illustrations are now in the repository and used by the first-run flow. P1 is still partial: one valid low-resolution raster preview and one valid thumbnail are in the repository. The master/display pair, full original background collection, empty-state illustrations, motion media, a complete asset manifest and approved redistribution records remain outstanding.

No claim is made that a multi-background 4K master library, animation pack, or 150–250 MB media collection exists.
