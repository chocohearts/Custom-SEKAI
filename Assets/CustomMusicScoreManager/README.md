# Custom Music Score Manager

This folder contains the local-only custom music score manager.

- `Runtime/Models`: manifest and custom score entry data types.
- `Runtime/Services`: filesystem scanning, import/export, and entry loading.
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

It also accepts Sonolus LevelData (`.json` or `.json.gz`) from Next SEKAI and NextRUSH+.
`SonolusLevelDataConverter` turns that chart into SUS text first, so its extended notes reach
the same importer as an uploaded SUS file. The converter writes two kinds of extra header:

- `#TIL00` for a Next SEKAI timescale change, which becomes a PJSK hi-speed change.
- `#NSEKAI_NOTE "bar'step:lane:elevation:style,..."` for raised and coloured notes. The SUS
  converter reads it and stores the height and the colour style on the note, so the live
  view can lift and tint the note. The style is the Next SEKAI note colour index.
- `#NSEKAI_CAMERA "bar'step:lane:size:zoom:rotate:tilt:ease,..."` for `CameraChange` entities.
  The live view pans, zooms, rotates and tilts the stage from these moves.
- `#NSEKAI_STAGE "bar'step:rotate:xLaneTranslate:yLaneTranslate:elevation:anchor:rotationCenter:xOffset:yOffset:ease,..."`
  for the `StageTransformChange` chain of each `Stage` entity. The live stage turns, moves and
  rises with these moves, and the camera tilt shapes the rise: a flat stage lifts less.
- `#NSEKAI_STAGE_STYLE "bar'step:laneColor:laneAlpha:judgeLineAlpha:divisionLineAlpha:noteAlpha:ease,..."`
  for the `StageStyleChange` chain. `laneColor` is a Next SEKAI note colour index, so the lane
  background takes the colour of the chart, and the alphas hide the lane art and the judge line.
- `#NSEKAI_STAGE_MASK "bar'step:lane:size:maskNotes:ease,..."` for the `StageMaskChange` chain.
  The stage shows only the lanes inside the band, so the rest of the stage disappears.
- `#NSEKAI_STAGE_PIVOT "bar'step:lane:divisionSize:divisionParity:yOffset:ease,..."` for the
  `StagePivotChange` chain. The note lanes and the lane dividers move with the pivot lane,
  and the judge line and the notes rise with `yOffset`. The division spacing is kept, but
  the fixed lane art has no sprites for a changed divider spacing.
- `#NSEKAI_STAGE_WINDOW "fromStart:untilEnd"` for the draw window of the `Stage`. A stage
  without `fromStart` starts at its first mask, and a stage without `untilEnd` ends at its
  last mask.

Stage styles also carry the judge line colour and the full-width flag:
`bar'step:laneColor:laneAlpha:judgeLineAlpha:divisionLineAlpha:noteAlpha:ease:judgeLineColor:judgeLineStyle:leftBorderStyle:rightBorderStyle:fullWidth`.
The judge line takes a colour from the same palette, `noteAlpha` fades the note bodies, and
`fullWidth` hides the lane art. The judge line style and the stage border styles are read but
not drawn, because the lane art has no sprites for them. Camera moves also carry
`zoomTargetLane:zoomTargetY:zoomVerticalAlign` after `ease`, so a zoom can focus away from
the judge line centre.

Both headers are plain text, so a chart from another tool simply has none of them.

The `ease` field is the engine easing index, from 0 to 41. Index 0 holds the value until the
next move and 1 is linear; the other values are the quad, sine, cubic, quart, quint, expo,
circ, back, elastic and step curves. `SonolusEase` in `Runtime/Sonolus` holds those curves, so a
camera move and a stage move use the same curve the engine uses.

`manifest.title` is the song title shown in live MusicInfo. `manifest.scoreTitle`
is the custom score title shown in the score-info area.
`manifest.collaborationLabel` controls the MusicInfo collaboration ribbon; leave it
empty to hide the ribbon.

## Fetch from sekai.best

The toolbar `sekai.best` button fetches official songs from the same public data and
asset hosts that https://sekai.best/music uses:

- song, difficulty and vocal data: `https://sekai-world.github.io/sekai-master-db-diff/*.json`
- chart: `https://storage.sekai.best/sekai-jp-assets/music/music_score/<id>_01/<difficulty>.txt` (SUS)
- audio: `.../music/long/<vocalBundle>/<vocalBundle>.mp3` (game-size audio)
- jacket: `.../music/jacket/<jacketBundle>/<jacketBundle>.png`
- 2DMV: `.../live/2dmode/sekai_mv/<mvBundle>/<mvBundle>.mp4`, then `original_mv`

The SUS chart goes through the normal SUS import path and becomes `score.json`.
Downloads land in a new entry under `CustomMusicScores`; temporary files are deleted.
The 2DMV download is optional and is skipped when no video exists.

## Fetch from Next SEKAI

The toolbar `Next SEKAI` button uses the public Sonolus API of the Next SEKAI server
at `https://coconut.sonolus.com/next-sekai`:

- list: `GET .../sonolus/levels/list` with `type=advanced` for public charts, or
  `type=filter` for the signed-in author. The list accepts `keywords`, `includeTagIds`
  for the difficulty, `sort` (`newest`, `popular`, `default`), `author`, `status`
  (`published`, `reviewing`, `draft`) and `cursor`.
- chart, music and jacket: `GET .../sonolus/levels/<name>`. `data` is the gzipped
  Next SEKAI LevelData chart, `bgm` is the MP3 audio, and `cover` is the PNG jacket.

The chart goes through `SonolusLevelDataConverter` and the normal import path.
Login uses the Sonolus website handshake. The app makes a random key and a SHA-1
challenge, opens
`https://open.sonolus.com/external-login/coconut.sonolus.com/next-sekai/sonolus/web/authenticate/<challenge>`,
and polls `POST .../sonolus/web/authenticate` with the key. The server returns a
session for the `Sonolus-Session` header. Next SEKAI uses the same Sonolus approval
flow as UntitledCharts, but each server issues its own session.
