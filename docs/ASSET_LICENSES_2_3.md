# SkyLyrics Desktop 2.3 — Asset License Register

This register records the provenance and redistribution status of custom assets shipped with SkyLyrics Desktop. A file must have an identifiable source, a documented licence/terms basis, and a verified checksum before it is approved for public redistribution.

## Approval rules

- Do not bundle commercial album artwork, proprietary interface captures, watermarked stock, or third-party illustrations without documented rights.
- Keep original masters and record every optimized derivative.
- Record creator/source, terms or licence URL, attribution requirements, redistribution basis, and SHA-256 of the exact bytes.
- An unknown or unverified redistribution basis is a release blocker for that asset.
- Do not infer a licence from a file extension, file name, visual style, or the fact that an image was generated.
- Font licensing is independent from image, video, sound and UI-art licensing.

## Existing repository assets

| Group | Current evidence | Disposition |
|---|---|---|
| Poppins | `Assets/Fonts/Poppins/OFL.txt` exists | Retain notice; verify the exact font binaries and build provenance before redistribution. |
| Bebas Neue | `Assets/Fonts/BebasNeue/OFL.txt` exists | Retain notice; verify the exact font binaries and build provenance before redistribution. |
| SVG backgrounds, textures, icons, logo and note symbols | Present in the existing source tree; file-level creator and licence records are not complete | Keep inventoried, but do not describe them as fully provenance-cleared until individual source records are supplied. |
| HLSL effects | Source files in `Assets/Effects` | Code assets, not media artwork. Retain source history and any applicable notices. |
| Application ICO | `Assets/SkyLyrics.ico` | Existing app icon; inspect all embedded sizes and add creator/source evidence to the manifest. |

## Original onboarding SVG artwork

The following source files were authored specifically for SkyLyrics Desktop's native first-run flow:

- `Assets/Illustrations/Onboarding/welcome.svg`
- `Assets/Illustrations/Onboarding/connect.svg`
- `Assets/Illustrations/Onboarding/appearance.svg`

They are original 640 × 480 vector compositions and do not contain Spotify logos, album covers or third-party brand marks. Their provenance is the project source history and the onboarding implementation commit. Public redistribution approval is still subject to the project's final licence and release review; this register does not claim legal clearance.

## Generated Aurora Fjord asset

The current metadata file is `src/SkyLyrics.Desktop/Assets/Library/asset-sources.json`. It records:

- Source: generated specifically for the SkyLyrics Desktop 2.3 asset production session.
- Creator: AI-generated original artwork; prompt authored for SkyLyrics.
- License status: **Generated-output redistribution review required; publisher must verify applicable terms and local law before public redistribution.**
- Tags: aurora, northern-lights, fjord, night, water, cinematic, background and skylyrics-2.3.

Committed files:

| File | Dimensions | Bytes | SHA-256 | Status |
|---|---:|---:|---|---|
| `Backgrounds/aurora-fjord.jpg` | 384 × 216 | 6,710 | `6191043db449c974b625d2ee2d2c23ee1d6b60a1b7e1e390e4eae0d1f3928bcf` | Valid JPEG preview; redistribution review required. |
| `Thumbnails/backgrounds_aurora-fjord.jpg` | 320 × 180 | 7,795 | `c1c71eeed2dd649fb3feb7c0822d5953fffdd5b48c7bfafed442731c8d2bde00` | Valid optimized derivative; redistribution status follows its source artwork. |

The production workspace also contains a 1672 × 941 master and a 1280 × 720 display export. These are not currently committed to the Git repository or included in the Windows installer. They must be added as original files and their SHA-256 values recorded before the full asset-delivery requirement is satisfied.

## Release gate

The current metadata does not constitute legal approval. Before a public release, verify the applicable generation terms and local law, document the decision and attribution requirements, and ensure the asset manifest and catalog match every shipped file's path, dimensions, byte size and SHA-256. A pending asset must not be described as rights-cleared.
