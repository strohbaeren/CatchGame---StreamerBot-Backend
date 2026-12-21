# Catch Game — Streamer.bot Backend

This repository contains the **trusted, local game system** for the Catch Game Twitch Extension.

The design is intentionally local-first:

- Streamer.bot on the broadcaster's PC owns the game rules, calculations, player records, collections, progression, traits, mutations, and leaderboards.
- The authoritative player data stays in a local `players.json` file managed by Streamer.bot.
- The Twitch Extension is a display layer. Viewer-side JavaScript may be inspected or modified, but it cannot write game state or decide game outcomes.
- The broadcaster-side extension view connects to the broadcaster's local Streamer.bot instance, then publishes read-only game updates through Twitch Extension PubSub.
- Catch commands continue to be processed by Streamer.bot from Twitch chat.

There is **no hosted EBS, cloud database, or public game API** in the target design.

## Repository layout

- `docs/ARCHITECTURE.md` — security boundaries and data flow.
- `docs/RULES_PORT.md` — finalized rules being ported into Streamer.bot.
- `StreamerBot/Source/Gameplay/` — Streamer.bot C# gameplay action source.
- `StreamerBot/Source/Traits/` — Streamer.bot C# trait action source.
- `StreamerBot/Source/Setup/` — configuration initialization and migration source.
- `tests/` — calculation and data-integrity tests as implementation progresses.

## Migration status

Work is in progress on `feature/server-authoritative-game-engine`.

Completed in this branch so far:

- Added the local-only security architecture and rules-port documentation.
- Copied the 1.1.8 C# action sources into this repository as the starting point. The original `TwitchCatchGame` repository has not been modified.
- Updated the new setup defaults to the finalized rank multipliers and current trait rarity assignments.
- Added safe config migration for older rank values, legacy trait names/tiers, and the Just_ base-probability representation.
- Updated the new catch action to apply catcher mutation luck correctly, keep Just_ fixed at 5% for Critical, keep displayed rarity based on base mutation odds, and use the low-spam success announcement.
- Added a local Streamer.bot WebSocket event after catch results so the broadcaster relay can forward display-only updates.

Still to do before this is a working replacement:

- Finish and verify all C# actions against the current Streamer.bot version.
- Add the snapshot publisher and relay protocol for profiles, collections, feed, and leaderboard.
- Build the broadcaster live view that connects to local Streamer.bot and publishes PubSub updates.
- Replace the extension's EBS/API client and browser-side game engine with a read-only PubSub display client.
- Add `!cgsilent`, complete management/permission integration, and test the full importable package.
- Verify the loopback WebSocket connection from Twitch's embedded browser and test the complete flow in Streamer.bot.

The copied files are a **working migration baseline, not a finished replacement**. Do not import an in-development package over the working 1.1.8 setup until the replacement has been tested.

Working branches:

- `feature/server-authoritative-game-engine` — this repository.
- `feature/display-only-catch-game` — the Twitch Extension repository.

## Security rules

1. Never accept catch chance, mutation results, points, collection entries, traits, or progression values from a viewer's browser.
2. Never expose a write endpoint or management action to viewer-side extension code.
3. Validate Twitch chat event identity and management permissions inside Streamer.bot.
4. Only Streamer.bot writes the authoritative player file.
5. Treat all extension PubSub messages as display data, not commands.
6. Keep Streamer.bot's local WebSocket Server restricted to loopback and password-protected. Never expose it to the public internet.
7. The broadcaster-side extension view must be open and connected to relay live updates. This requirement will be verified during integration testing.

## References

- [Twitch Extensions documentation](https://dev.twitch.tv/docs/extensions/)
- [Twitch Extension PubSub reference](https://dev.twitch.tv/docs/extensions/reference/)
- [Streamer.bot C# documentation](https://docs.streamer.bot/api/csharp/)
- [Streamer.bot WebSocket documentation](https://docs.streamer.bot/api/websocket/)
