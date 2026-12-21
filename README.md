# Catch Game — Streamer.bot Backend

This repository contains the **trusted, local game system** for the Catch Game Twitch Extension.

The design is intentionally local-first:

- Streamer.bot on the broadcaster's PC owns all game rules, calculations, player records, collections, progression, traits, mutations, and leaderboard scoring.
- The authoritative player data stays in local `players.json` and `config.json` files managed by Streamer.bot.
- The Twitch Extension viewer page is display-only. Viewers can edit their own browser display, but those edits cannot change the shared game.
- A broadcaster-only Live Config page connects to local Streamer.bot and forwards read-only updates through Twitch Extension PubSub.
- Catch and trait commands continue to be processed from Twitch chat.

There is **no hosted EBS, cloud database, or public game API** in the target design.

## Repository layout

- `docs/ARCHITECTURE.md` — security boundaries and data flow.
- `docs/RULES_PORT.md` — finalized rules being ported into Streamer.bot.
- `StreamerBot/Source/Gameplay/` — Streamer.bot C# gameplay action source.
- `StreamerBot/Source/Traits/` — Streamer.bot C# trait action source.
- `StreamerBot/Source/Setup/` — configuration initialization and migration source.
- `StreamerBot/Source/action-manifest.json` — source-to-package action mapping.
- `tools/build_package_1_2_0.py` — reproducible package builder.
- `tools/validate_package_1_2_0.py` — static package/source validator.
- `tests/` — retained 1.1.8 test-action source references.

## Current migration status

Development is happening on `feature/server-authoritative-game-engine`. The original `TwitchCatchGame` repository and its 1.1.8 setup remain untouched.

Implemented in this branch:

- Ported the 1.1.8 production C# action sources as the starting point.
- Updated default rank multipliers, trait rarity assignments, mutation rates, and mutation-luck progression.
- Added safe configuration migration so older settings receive missing defaults without overwriting unrelated user settings.
- Moved catch chance calculation, success/failure rolls, mutation rolls, collection writes, progression, and leaderboard scoring into Streamer.bot.
- Added the broadcaster-only `CatchGame - Publish Snapshot` action. It publishes sanitized profiles, collections, leaderboard data, public rates, and recent activity.
- Added local `General.Custom` WebSocket events for catch results and snapshots.
- Added `!cgsilent`. Broadcaster and authorized Head Mods can toggle deletion of incoming `!catch` command messages. It does not delete catch announcements or ordinary chat messages. Deletion tries the bot account first, then the broadcaster account.
- Added a package builder and static validator for the new importable Streamer.bot package.

The companion `Streamer-Games` feature branch now contains:
- a viewer page that only listens to Twitch Extension PubSub;
- no browser-side game calculation engine or cloud API client;
- a broadcaster Live Config page that uses the official Streamer.bot client, requests snapshots, and forwards updates to Twitch PubSub;
- regression tests for the viewer security boundary.

## Build and validate the Streamer.bot package

From the repository root:

```bash
python tools/build_package_1_2_0.py
python -m pip install pygments
python tools/validate_package_1_2_0.py
```

The package output is:

`StreamerBot/Packages/CatchGame_StreamBot_1.2.0.sb`

The package builder starts from the preserved 1.1.5 export baseline, applies the 1.1.8 action sources and current changes, and adds the snapshot publisher and `!cgsilent` action.

## Still required before replacing the live 1.1.8 setup

- Import the generated package into a separate Streamer.bot test profile and confirm all actions, commands, timers, queues, and C# scripts load.
- Verify the local WebSocket connection from Twitch's embedded Live Config page.
- Confirm the Twitch extension's allowed script domains include `cdn.jsdelivr.net` for the pinned official Streamer.bot client.
- Configure the Twitch Extension Panel Viewer Path to `StreamerGames/games/catch-game/index.html` and Live Config Path to `StreamerGames/games/catch-game/live.html`.
- Test catch, trait, collection, leaderboard, snapshot chunking, late viewer snapshots, and `!cgsilent` end to end.
- Do not replace the working 1.1.8 setup until these tests pass.

## Security rules

1. Never accept catch chance, mutation results, points, collection entries, traits, or progression values from a viewer's browser.
2. Never expose a write endpoint or management action to viewer-side code.
3. Keep Streamer.bot's WebSocket Server bound to `127.0.0.1`; do not expose it to the internet or LAN.
4. The broadcaster Live Config page is a relay only. It forwards Streamer.bot output and does not calculate game results.
5. A viewer may fake their own local display, but cannot change the broadcaster's saved data or other viewers' displays.

## Working branches

- `feature/server-authoritative-game-engine` — this repository.
- `feature/display-only-catch-game` — the Twitch Extension repository.
