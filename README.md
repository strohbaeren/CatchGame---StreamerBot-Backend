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
- `StreamerBot/Source/Gameplay/` — Streamer.bot C# gameplay action source.
- `StreamerBot/Source/Traits/` — Streamer.bot C# trait action source.
- `StreamerBot/Source/Setup/` — configuration initialization source.
- `tests/` — calculation and data-integrity tests as implementation progresses.

## Migration status

The first migration slice is in place on the development branch:

- Added the architecture and security-boundary document.
- Copied the existing 1.1.8 C# action sources into this repository as the starting point for the new integration. The original `TwitchCatchGame` repository remains untouched.
- The copied files are a **baseline, not a finished replacement**. They still need to be reconciled with the finalized extension-game rules, the local relay, and the new display-only extension.
- The extension's standalone EBS and browser engine have not yet been removed. They will only be removed after the Streamer.bot implementation and read-only extension relay are ready to replace them.

Working branches:

- `feature/server-authoritative-game-engine` — this repository.
- `feature/display-only-catch-game` — the Twitch Extension repository.

Do not import an in-development package over the working 1.1.8 setup until the replacement has been tested.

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
