# Architecture and security boundaries

## Authority boundary

Streamer.bot is the only authority for game state.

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
| Viewer updates | Twitch Extension PubSub |

## Data flow

1. A viewer sends `!catch <username>` in Twitch chat.
2. Streamer.bot receives the real chat event, validates sender and target, calculates the target's chance, performs the random roll, applies mutations, and saves the result locally.
3. Streamer.bot signs a short-lived JWT with the Twitch Extension shared secret and sends the event to Twitch's Extension PubSub API.
4. Streamer.bot periodically builds a sanitized public snapshot, compresses and chunks it to fit Twitch PubSub message limits, then publishes each chunk to the channel's `broadcast` topic.
5. Viewer extension instances listen to `broadcast`, reassemble snapshots, and render the read-only state.

There is no browser-to-localhost connection, broadcaster Live Config relay, hosted EBS, cloud database, or public game API. Streamer.bot itself performs the authenticated PubSub publish request.

## Authentication and secret handling

The Streamer.bot transport creates an `external` JWT containing the extension owner user ID, broadcaster channel ID, expiration, and permission to send to `broadcast`. It signs the token with the base64-decoded Extension Secret Key and sends it as a Bearer token to Twitch's Extensions PubSub endpoint.

The secret is stored only in the broadcaster's local `Documents/TwitchCatchGame/Data/config.json` file. It must never be committed to source control, included in the exported package, or delivered to viewer JavaScript. The package contains empty configuration placeholders only.

## Why browser edits cannot cheat

A viewer can edit JavaScript, HTML, CSS, local storage, and displayed values in their own browser. Those edits remain local because:
- viewer instances receive no game-state write credential;
- viewer messages are not accepted as authoritative game commands;
- catch calculations and random rolls happen in Streamer.bot;
- only Streamer.bot writes `players.json`;
- PubSub messages are one-way display updates produced by Streamer.bot.

A modified viewer can lie to that viewer's own screen, but cannot grant themselves catches, points, mutations, or progression for everyone else.

## PubSub delivery constraints

- Twitch PubSub messages are not replayed to viewers who subscribe later. Periodic snapshots provide late viewers with current state.
- Each PubSub message must remain within 5 KB.
- Keep channel sends to no more than one message per second.
- Full snapshots are gzip-compressed and split into bounded chunks; the viewer runtime reassembles and decompresses them.
- Catch/failure events are sent as small independent messages.
- The Streamer.bot action queue serializes publishing, and a local timestamp file enforces spacing between requests.

## Setup

The extension's Panel Viewer Path points to `StreamerGames/games/catch-game/index.html`. The Live Config Path remains blank. The broadcaster imports the 1.2.0 package, runs `CatchGame - Publish Snapshot` once to create the local `extensionPubSub` configuration block, enters the Extension Client ID, extension owner user ID, and base64 secret privately in `config.json`, sets `enabled` to true, and runs the snapshot action again.

The broadcaster ID can be detected from the saved broadcaster player profile. It can also be specified explicitly in configuration.

## Explicitly out of scope

- A public Node.js EBS or cloud-hosted game server.
- A cloud database.
- A local browser relay page or companion application.
- Viewer-side catch/trait/collection write endpoints.
- Trusting values supplied by the extension for chance, rarity, mutation, or points.
