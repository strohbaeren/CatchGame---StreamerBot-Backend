# Streamer.bot source tools

## Build TwitchCatchGame 1.1.8

Run from the workspace root:

```powershell
python tools/build_release_1_1_8.py
python tools/validate_release_1_1_8.py
```

The builder starts from the preserved 1.1.5 export and embeds all C# source blocks listed in `Source/action-manifest.json`.

## Extract the original 1.1.5 export

```powershell
python tools/extract_streamerbot.py StreamerBot/TwitchCatchGame_Self_Installing_1.1.5.sb --output extracted
```

## Safety

Back up the live Streamer.bot export and `Documents/TwitchCatchGame/Data` before importing. Do not commit runtime player data, config files, StreamElements JWTs, OAuth tokens, or other private credentials.
