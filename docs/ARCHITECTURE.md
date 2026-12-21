# Architecture and security boundaries

## The authority boundary

The broadcaster's Streamer.bot instance is the only authority for game state.

| Responsibility | Owner |
|---|---|
| Catch chance and difficulty calculation | Streamer.bot |
| Catch success/failure random roll | Streamer.bot |
| Trait rolls and daily cooldown | Streamer.bot |
| Mutation rolls and mutation-luck progression | Streamer.bot |
| Collection writes and deduplication | Streamer.bot |
| Rarity and leaderboard point calculation | Streamer.bot |
| Watchtime, follow, subscription, and moderator tenure | Streamer.bot |
| Management commands and permission checks | Streamer.bot |
| Persistent player data | Local `players.json`, written by Streamer.bot |
| Display, filters, search, tabs, and presentation | Twitch Extension |
| Viewer updates | Twitch Extension PubSub broadcast |

## Data flow

1. A viewer sends `!catch <username>` in Twitch chat.
2. Streamer.bot receives the real Twitch chat event, validates the sender and target, loads local player records, calculates the target's chance, performs the random roll, applies mutations, and saves the result.
3. Streamer.bot emits a compact state-change event for the broadcaster-side extension view.
4. The broadcaster-side extension view reads the event/state from the local Streamer.bot WebSocket connection and sends a read-only broadcast with `window.Twitch.ext.send("broadcast", ...)`.
5. Viewer extension instances listen with `window.Twitch.ext.listen("broadcast", ...)` and render the update.

The broadcaster relay is a transport only. It must never calculate or mutate game state. The viewer extension must never send a game-state write request to Streamer.bot.

## Why browser edits cannot cheat

A viewer can edit JavaScript, HTML, CSS, local storage, and displayed values in their own browser. That is expected and cannot be fully prevented.

Those edits remain local because:
- viewer instances do not receive a game-state write credential;
- viewer messages are not accepted as authoritative game commands;
- the catch calculation and random roll happen in Streamer.bot;
- only Streamer.bot writes `players.json`;
- the broadcaster relay only publishes snapshots produced by Streamer.bot.

A modified viewer can lie to that viewer's own screen, but cannot grant themselves catches, points, mutations, or progression for everyone else.

## Local connection requirements

The broadcaster-side extension view will connect to Streamer.bot's WebSocket Server on loopback (initial development default: `127.0.0.1:8080`). Enable WebSocket authentication and use a password. Do not bind the server to a public interface or forward the port.

The browser/Twitch iframe environment must be tested for loopback WebSocket access, mixed-content behavior, and local-network restrictions before this is treated as production-ready. If the embedded browser blocks the connection, choose a local-only companion relay; do not introduce a cloud backend as a workaround without an explicit design decision.

The broadcaster-side view must stay open and connected while the stream is using the extension. Twitch PubSub is not persistent storage, so the relay must publish a fresh compact snapshot when it connects and periodically/on state changes. Keep each PubSub message within Twitch's 5 KB message limit and no faster than one message per second per channel; chunk or delta-encode larger snapshots.

## Migration sequence

1. Port the finalized rules from the current extension engine into Streamer.bot C# code and central configuration.
2. Reuse the proven 1.1.8 player-data and Twitch progression patterns where compatible, without changing the original repository.
3. Make Streamer.bot own all catch, trait, mutation, progression, collection, and leaderboard operations.
4. Replace the extension's standalone EBS/API client and browser calculation scripts with a display-only PubSub client and broadcaster-only local relay.
5. Add integration tests proving that forged viewer-side values are ignored and cannot alter the authoritative data file.
6. Export and test a separate Streamer.bot package before replacing the existing live setup.

## Explicitly out of scope

- A public Node.js EBS or cloud-hosted game server.
- A cloud database.
- Viewer-side catch/trait/collection write endpoints.
- Trusting values supplied by the extension for chance, rarity, mutation, or points.
