# SkyLyrics Desktop — Asset Manifest

**Branch:** `feature/skylyrics-2.3-real-assets`  
**Source commit:** `fe3f0f67c45014d709a185d71926cbb45bc82353`  
**Status:** Partial inventory; public redistribution review remains open.

## Verified raster files

| File | Type | Dimensions | SHA-256 | Used by | Packaging / status |
|---|---|---:|---|---|---|
| `src/SkyLyrics.Desktop/Assets/Library/Backgrounds/aurora-fjord.jpg` | JPEG | 384 × 216 | `6191043db449c974b625d2ee2d2c23ee1d6b60a1b7e1e390e4eae0d1f3928bcf` | Main workspace ambient background and Asset Library | Copied to publish by `SkyLyrics.Desktop.csproj`; valid preview only, not the required production display size. |
| `src/SkyLyrics.Desktop/Assets/Library/Thumbnails/backgrounds_aurora-fjord.jpg` | JPEG | 320 × 180 | `c1c71eeed2dd649fb3feb7c0822d5953fffdd5b48c7bfafed442731c8d2bde00` | Asset Library list preview | Discovered as a thumbnail derivative; valid JPEG after correction in commit `fe3f0f6`. |

Both files inherit the generated-artwork provenance and pending redistribution review recorded in `Assets/Library/asset-sources.json`.

## Required assets not yet committed

- Aurora Fjord original master, 1672 × 941.
- Aurora Fjord display export, 1280 × 720.
- Additional original photographic / editorial background themes and their display / thumbnail derivatives.
- Onboarding illustrations for Welcome, Connect to Spotify and Choose your look.
- Empty-state illustrations for disconnected Spotify, no lyrics, provider offline, empty library and no imported files.
- Complete brand package: logo and compact mark exports, horizontal/stacked wordmarks and brand sheet.
- Share-card templates and motion review exports.
- Real GIF / MP4 / WebM media files for animation preview validation.
- Complete per-file provenance and licence records for legacy vector art, font binaries and any new media.

## Legacy source groups

The source tree also contains six vector backgrounds, four vector textures, three note symbols, ten SVG UI icons, a logo SVG, an ICO app icon, and two HLSL effect source files. These are inventoried in `ASSET_INVENTORY_2_3.md`; creator and licence evidence is incomplete for part of the legacy set.

## Validation policy

- Recompute SHA-256 from the exact file bytes for every change.
- Do not substitute a small thumbnail for a display image or master.
- Do not mark a file as approved when redistribution review is pending.
- Rebuild the asset catalog after any file addition, replacement or deletion.
- Inspect each asset at its actual target UI size and on both Dark and Light themes.
