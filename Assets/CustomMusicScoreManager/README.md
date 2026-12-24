# Custom Music Score Manager

This folder contains the local-only custom music score manager.

- `Runtime/Models`: manifest and custom score entry data types.
- `Runtime/Services`: filesystem scanning, import/export, pjsk.moe, and entry loading.
- `Runtime/UI`: UGUI screens and widgets.
- `Resources/Prefabs`: prefabs loaded through Unity `Resources`.
- `Resources/Screen/Prefabs`: screen-layer prefabs loaded by Sekai's `ScreenLayerData`.
- `Sprites` and `Materials`: UI assets owned by the manager.
- `Editor`: editor-only helpers.

Keep custom score manager code and assets here so imported Project Sekai assets stay separate.

The first local manager screen is implemented as `ScreenLayerMusicScoreMakerTop.prefab`.
It intentionally reuses the existing `MenuScreenType.MusicScoreMakerTop` entry so we do not
need to add another global screen enum or modify `EntryScreenLayers.asset`.

Local score entries are stored under:

`Application.persistentDataPath/CustomMusicScores/<title>_<shortId>/`

Normal non-auto play results are appended to:

`Application.persistentDataPath/CustomMusicScores/PlayHistory.jsonl`

Expected entry files:

- `manifest.json`
- `score.json`
- audio file named by `manifest.audioFileName`
- jacket image named by `manifest.jacketFileName`
- optional 2DMV mp4 named by `manifest.videoFileName`

The manager's Score selector accepts `score.json` directly or an official SUS `.txt` / `.sus`;
SUS files are converted to the local `score.json` format on import.

The manager's **Export SUS** button exports the selected chart as a standard SUS `.sus` file
in `CustomMusicScores/Exports/`. The export uses standard SUS lines and vanilla flick codes.

`manifest.title` is the song title shown in live MusicInfo. `manifest.scoreTitle`
is the custom score title shown in the score-info area.
`manifest.collaborationLabel` controls the MusicInfo collaboration ribbon; leave it
empty to hide the ribbon.

## Fetch from pjsk.moe

The toolbar `pjsk.moe` button fetches official songs from the same public data and
asset hosts that https://pjsk.moe uses. You can select the server: JP, EN, CN, TW, or KR.

- song, difficulty and vocal data: `https://metadata.pjsk.moe/<server>/master/*.json`
- chart: `https://storage.pjsk.moe/sekai-<server>-assets/music/music_score/<id>_01/<difficulty>.txt` (SUS)
- audio: `.../music/long/<vocalBundle>/<vocalBundle>.mp3` (game-size audio)
- jacket: `.../music/jacket/<jacketBundle>/<jacketBundle>.png`
- 2DMV: `.../live/2dmode/sekai_mv/<mvBundle>/<mvBundle>.mp4`, then `original_mv`

The SUS chart goes through the normal SUS import path and becomes `score.json`.
Downloads land in a new entry under `CustomMusicScores`; temporary files are deleted.
The 2DMV download is optional and is skipped when no video exists.
