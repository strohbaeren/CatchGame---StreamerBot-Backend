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
- `StreamerBot/` — Streamer.bot C# action source, configuration, and importable package as implementation progresses.
- `tests/` — calculation and data-integrity tests as implementation progresses.

## Important: development status

The repository is currently being prepared for the migration. The first working branches are:

- `feature/server-authoritative-game-engine` — this repository.
- `feature/display-only-catch-game` — the Twitch Extension repository.

The existing Catch Game 1.1.8 repository is a reference only and will not be modified. Do not import an in-development package over the working 1.1.8 setup until the replacement has been tested.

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
