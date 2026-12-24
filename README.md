<img src="Assets/Icons/foreground.png" width="100">

# Custom SEKAI: Untitled Stage!
A desktop app for Project SEKAI custom charts. Build a local chart library, edit charts, play them, and auto-play them.

Custom SEKAI is a Unity project based on [OpenSekai](https://github.com/cubeww/OpenSekai). It is an unofficial fan project for learning and research. It is not affiliated with SEGA, Colorful Palette, or Crypton Future Media.

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Getting started](#getting-started)
- [How to use](#how-to-use)
- [Chart folder format](#chart-folder-format)
- [Where your data lives](#where-your-data-lives)
- [Project structure](#project-structure)
- [Build a player](#build-a-player)
- [Troubleshooting](#troubleshooting)
- [Credits](#credits)
- [License](#license)

## Features

- **Local chart library.** Create, duplicate, edit, and delete charts. Import and export charts as ZIP files.
- **Chart editor.** Change notes, timing, BPM, time signatures, and other chart events.
- **Live play.** Play custom charts with notes, long notes, flicks, judgments, combo, score, and the result screen.
- **Auto play.** Watch a chart play itself with PERFECT judgments and the ALL PERFECT result animation.
- **Import from pjsk.moe.** Download an official chart, its audio, jacket, and optional 2DMV.
- **Screen recording.** Set **UI Aspect Ratio** in Settings to frame auto play for a screen recorder.
- **Thumbnail maker.** Use `thumbnailmaker.html` to make a 1600×900 PNG thumbnail from a chart manifest and jacket.
- **Localization.** English, Japanese, Korean, Spanish, Simplified Chinese, and Traditional Chinese.
- **Live settings.** Note speed, timing offset, note skins, sound effects, effects, note opacity, stage cover, background brightness (0–100%), music info display, background mode, and team power.

## Requirements

- **Unity 2022.3.62f3** with Windows Build Support (IL2CPP). Install the Android module only if you build for Android.
- **Git**. Unity downloads some packages from Git URLs on first open.
- **Windows 10 or 11 (64-bit)** for the desktop workflow in this README.
- **Your own song files and charts.** No playable songs are included. Add your own audio, charts, and jacket images.
- **Internet access** for pjsk.moe import and the first package download.

> This project uses game-derived code, fonts, images, and sounds. They belong to their original owners and are not covered by the MIT license. Use only content that you have the right to use, and do not redistribute copyrighted game data.

## Getting started

1. Clone the repository:

   ```bash
   git clone https://github.com/chocohearts/Custom-SEKAI.git
   cd Custom-SEKAI
   ```

2. Open the folder in Unity **2022.3.62f3**. Let Unity download packages and import assets.

3. Build the AssetBundles. In the Unity menu, select:

   **OpenSekai > AssetBundles > Build AssetBundles And Info**

   Wait for the message `OpenSekai AssetBundles built`. The command writes the bundles and `AssetBundleInfo.bytes` to `Assets/StreamingAssets/data/`.

   You must do this before you press Play. The app loads note skins and live sounds from these bundles.

4. Open the main scene:

   `Assets/Sekai/MusicScoreMaker/Ingame/Scenes/MusicScoreMaker.unity`

5. Press **Play**. The local score manager opens.

If the manager shows no scores, select **New** to create one, or select **Import** to load a shared ZIP file.

## How to use

Select **Guide** in the toolbar to open a short guide for these steps.

### Create a chart

1. Select **New**. The app creates a folder with a default manifest and an empty chart.
2. Select the new entry in the list.
3. Fill in the title, chart title, author, difficulty, level, and credits.
4. Use **Change** next to each file field:
   - **Audio**: `.ogg`, `.mp3`, or `.wav`
   - **Jacket**: `.png`, `.jpg`, or `.jpeg`
   - **Score**: `score.json`, `.sus`, or `.txt` (SUS)
   - **2DMV**: `.mp4` (optional)
5. Adjust **Lead-In Silence** when the audio has an intro before the first note. This value moves the chart and the video timeline together.
6. Select **Save**.
7. Select **Play** to test the chart, or **Auto** to watch auto play.

The Score selector converts SUS files to the local `score.json` format during import. Standard SUS chart features keep their behaviour, including long notes, flicks, release notes, trace notes, hidden and ignored ticks, anchor notes, standalone critical ticks, and guides.

### Edit a chart

Select a chart and select **Edit**. The chart editor opens with the notes, timing, BPM, and other events. Return to the manager with the back button when you are done.

### Import and share charts

- **Import** loads a ZIP file, or a folder that contains `manifest.json`.
- **Export ZIP** creates a ZIP of the selected chart in `CustomMusicScores/Exports/`.
- **Export SUS** exports the selected chart as a standard SUS `.sus` file in `CustomMusicScores/Exports/`.
- **Duplicate** makes a copy of a chart and its files.

A shared ZIP keeps the same folder layout as a local chart. It includes the manifest, score, audio, jacket, and optional video.

The SUS export writes standard SUS lines: time signatures, BPM, speed, SE volume, notes, long notes, and guides. Flicks use the standard SUS directions: up, up-left, and up-right.

### Fetch a song from pjsk.moe

1. Select **pjsk.moe** in the toolbar.
2. Select the server: JP, EN, CN, TW, or KR.
3. Select a song, a difficulty, and a vocal version.
4. Select whether to download the 2DMV.
5. Select **Download and import**.

The app downloads the official SUS chart, game-size audio, jacket, and the 2DMV when available. It converts the chart and creates a new local entry.

### Screen record

1. Open **Settings** and set **UI Aspect Ratio** to the frame shape you want.
2. Select a chart and select **Auto** to start auto play.
3. Record the window with your screen recorder.

### Settings

Select **Settings** to change:

- **General**: language, fullscreen, BGM volume, and SE volume
- **Gameplay**: note speed, timing offset, vertical stage cover, simultaneous line, fast/late display, and team power
- **Appearance**: note skin, note SE, note effect, long note opacity, guide opacity, background brightness (0–100%), music info display, and live background

Settings are saved to `ApplicationLocalSettings.json` in the persistent data folder.

## Chart folder format

Each chart is one folder under `Application.persistentDataPath/CustomMusicScores/`.

```text
CustomMusicScores/
├─ My Song_a1b2c3d4e5f6/
│  ├─ manifest.json
│  ├─ score.json
│  ├─ audio.ogg          (or .mp3 / .wav)
│  ├─ jacket.png         (or .jpg / .jpeg)
│  └─ video.mp4          (optional)
├─ PlayHistory.jsonl
└─ Exports/
```

The folder name is `<title>_<shortId>`. The manager updates the folder name when you change the title.

`manifest.json` holds the chart metadata. The manager edits most of these fields:

| Field | Meaning |
| --- | --- |
| `title` | Song title shown in the live music info |
| `scoreTitle` | Chart title shown in the score info |
| `userName` | Chart author |
| `composer`, `lyricist`, `arranger`, `singer` | Song credits |
| `collaborationLabel` | Collaboration ribbon text; leave empty to hide it |
| `musicDifficultyType` | `easy`, `normal`, `hard`, `expert`, `master`, or `append` |
| `playLevel` | Difficulty number |
| `playLevelPlus` | Show `+` after the difficulty number |
| `fillerSec` | Lead-in silence in seconds |
| `secForMusicScoreMaker` | Chart length used by the editor, in seconds |
| `previewStartTimeSec` | Preview start time |
| `description` | Free text notes |

Normal, non-auto play results go to `PlayHistory.jsonl`. The manager reads this file to show the best result for a chart.

## Where your data lives

On Windows, `Application.persistentDataPath` is:

```text
%USERPROFILE%\AppData\LocalLow\Cube\Custom SEKAI\
```

Inside that folder:

- `CustomMusicScores/` — local charts and `PlayHistory.jsonl`
- `ApplicationLocalSettings.json` — volumes, language, fullscreen, and other settings
- `CustomMusicScores/Exports/` — ZIP exports when no other path is given

The built AssetBundles go to `Assets/StreamingAssets/data/`. This folder is generated and ignored by Git. Do not edit it by hand.

## Project structure

```text
Assets/
├─ CustomMusicScoreManager/       Local manager and pjsk.moe client
│  ├─ Runtime/Models/             Manifest and entry models
│  ├─ Runtime/Services/           File import, export, and pjsk.moe
│  ├─ Runtime/UI/                 Manager screens
│  └─ Resources/Screen/Prefabs/   Manager screen prefab
├─ Editor/                        AssetBundle build pipeline
├─ Resources/                     Runtime screens, fonts, wording, and live prefabs
├─ Scripts/Assembly-CSharp/       Game, live, chart editor, and audio decoder code
│  └─ Sekai/
├─ Sekai/assetbundle/resources/   AssetBundle source assets with bundle labels
└─ StreamingAssets/               ACB audio files and built AssetBundle output
audiofiller.html                  Optional browser tool for lead-in silence and OGG/WAV export
thumbnailmaker.html               Optional browser tool for 1600×900 chart thumbnails
rodin-fonts.js                    FOT-RodinNTLG Pro font data for thumbnailmaker.html
achievement-images.js             Achievement result images for thumbnailmaker.html
```

The local manager has its own notes in [`Assets/CustomMusicScoreManager/README.md`](Assets/CustomMusicScoreManager/README.md).

### AssetBundles

Source assets stay in `Assets/Sekai/assetbundle/resources/`. Each asset keeps its AssetBundle label in its `.meta` file. The build pipeline packs these assets and writes:

- `Assets/StreamingAssets/data/AssetBundleInfo.bytes`
- The bundle files under `Assets/StreamingAssets/data/`

The standard Unity **Build** button runs the bundle build first. For a scripted build, run **OpenSekai > AssetBundles > Build AssetBundles And Info** yourself, or the player build can miss the bundle data.

### Optional audio tool

`audiofiller.html` is a standalone web page. Open it in a browser to:

- Add silence at the start of an audio file.
- Preview the waveform and output length.
- Export OGG or WAV.

This is useful when a song needs a fixed lead-in before the first note.

### Thumbnail maker

`thumbnailmaker.html` is a standalone web page. Open it in a browser to:

- Load a chart folder (or `manifest.json`) and its jacket image.
- Edit the title, credits, difficulty, level, badge text, and achievement.
- Preview the 1600×900 thumbnail and save it as a PNG.

You can also drop a manifest or an image onto the preview. The text uses the project FOT-RodinNTLG Pro fonts (Medium, Demi Bold, Extra Bold) from `rodin-fonts.js`. The achievement images (ALL PERFECT, FULL COMBO, LIVE CLEAR, LIVE FINISH, FAILED) come from `achievement-images.js`. Keep both files next to `thumbnailmaker.html`.

The achievement image shows next to the badge pill, or above the title when the badge text is empty.

## Build a player

1. Open **File > Build Settings**.
2. Confirm that these scenes are in the list and enabled:
   - `Assets/Sekai/MusicScoreMaker/Ingame/Scenes/MusicScoreMaker.unity`
   - `Assets/Sekai/Scenes/TransitionBlank.unity`
   - `Assets/Sekai/Scenes/Core.unity`
3. Select **Windows, Mac, Linux > Windows** and `x86_64`.
4. Select **Build**.
5. Keep the `.exe` file and the `<ProductName>_Data` folder together when you copy the build.

The application identifier and product name are set in `ProjectSettings/ProjectSettings.asset`. The current product name is **Custom SEKAI** and the version is **1.0.3**.

For Android, install Android Build Support and the required SDK/NDK modules, then select **Android** in Build Settings.

## Troubleshooting

**The app shows no scores.**
Select **New** to create a chart, or **Import** to load a ZIP. The `CustomMusicScores` folder is created on first launch.

**No note sounds, or asset loading errors.**
Build the AssetBundles first: **OpenSekai > AssetBundles > Build AssetBundles And Info**. Confirm that `Assets/StreamingAssets/data/AssetBundleInfo.bytes` exists.

**The pjsk.moe list does not load.**
Check your internet connection. This feature uses a public service and can fail when the service is offline or rate-limits requests.

**Unity cannot resolve a package.**
Install Git, check your network, and reopen the project. The package list uses Git URLs in `Packages/manifest.json`.

## Credits

- [OpenSekai](https://github.com/cubeww/OpenSekai) by cubeww and contributors — base project and MIT-licensed code.
- [pjsk.moe](https://pjsk.moe) — public song and asset data used by the import feature.
- CRIWARE, UniTask, MessagePack, uPalette, ParticleEffectForUGUI, SoftMaskForUGUI, StandaloneFileBrowser, Native File Picker, DOTween, and other packages keep their own licenses. See the package files and `Assets/` folders for details.
- Project SEKAI COLORFUL STAGE! and its characters, music, art, and other assets belong to SEGA, Colorful Palette, Crypton Future Media, and their respective owners. This project is not affiliated with or endorsed by them.

## License

The source code in this repository is released under the [MIT License](LICENSE).

The MIT license does not cover third-party libraries, fonts, audio, images, prefabs, shaders, or any other game-derived assets. Those items remain the property of their original owners and follow their own terms.
