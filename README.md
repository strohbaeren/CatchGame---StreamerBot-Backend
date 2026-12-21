# Catch Game — Streamer.bot Backend

This repository contains the trusted, local game system for the Catch Game Twitch Extension.

## Architecture

- **Streamer.bot 1.2.0** owns all game rules, calculations, player records, collections, progression, traits, mutations, and leaderboard scoring.
- Authoritative player data stays in local `players.json` and `config.json` files managed by Streamer.bot.
- The Twitch Extension viewer page is display-only and listens to Twitch Extension PubSub.
- Streamer.bot signs and publishes read-only updates directly to Twitch's Extension PubSub API.
- Catch and trait commands continue to be processed in Twitch chat.

There is **no hosted EBS, cloud database, public game API, local browser relay page, or extra companion application** in this design. The streamer only needs Streamer.bot and the Twitch Extension.

## Repository layout

- `docs/ARCHITECTURE.md` — security boundaries and data flow.
- `docs/RULES_PORT.md` — finalized rules being ported into Streamer.bot.
- `StreamerBot/Source/` — extracted C# action sources.
- `StreamerBot/Source/action-manifest.json` — source-to-package action mapping.
- `StreamerBot/Packages/CatchGame_StreamBot_1.2.0.sb` — generated importable package.
- `tools/build_package_1_2_0.py` — reproducible package builder.
- `tools/validate_package_1_2_0.py` — static package/source validator.

The original `TwitchCatchGame` repository and its 1.1.8 setup remain untouched.

## One-time Twitch Extension setup

1. In the Twitch Extension configuration, set the **Panel Viewer Path** to `StreamerGames/games/catch-game/index.html`.
2. Leave the **Live Config Path** blank. There is no Live Config relay page to open.
3. Import the 1.2.0 Streamer.bot package and run `CatchGame - Publish Snapshot` once. The action creates an `extensionPubSub` section in `Documents/TwitchCatchGame/Data/config.json` if it does not already exist.
4. Open that local `config.json` and fill in the section below. Keep the shared secret private; never put it in the extension's JavaScript, GitHub, or a public file.
5. Set `enabled` to `true`, save the file, and run `CatchGame - Publish Snapshot` once more. A successful publish is logged by Streamer.bot.

Example configuration:

```json
"extensionPubSub": {
  "enabled": true,
  "clientId": "YOUR_TWITCH_EXTENSION_CLIENT_ID",
  "ownerUserId": "YOUR_EXTENSION_OWNER_TWITCH_USER_ID",
  "broadcasterId": "",
  "sharedSecretBase64": "YOUR_BASE64_EXTENSION_SECRET"
}
```

- `clientId`: the Twitch Extension Client ID shown in the Developer Console.
- `ownerUserId`: the numeric Twitch user ID of the account that owns the extension. If the extension owner is also the broadcaster, it may be left blank and Streamer.bot will use the broadcaster ID.
- `broadcasterId`: optional numeric broadcaster ID. Leave blank to detect the broadcaster from the saved broadcaster player profile.
- `sharedSecretBase64`: the base64-encoded **Key** from the extension's Secret Keys settings. Do not decode it before entering it.

The secret is specific to the Twitch Extension and must be configured privately on each Streamer.bot installation. It is deliberately not included in the exported package.

## Updates and message limits

- Streamer.bot sends small catch/failure events directly to Twitch Extension PubSub.
- Full snapshots are gzip-compressed, base64-encoded, split into messages below Twitch's 5 KB limit, and reassembled by viewer pages.
- Snapshot publishing runs periodically from the existing watchtime tracking timer so viewers who join later receive current state. The broadcaster can also run `CatchGame - Publish Snapshot` manually.
- The transport serializes messages and enforces a delay between sends to stay within Twitch's one-message-per-second-per-channel guidance.
- PubSub is not persistent storage. Streamer.bot's local JSON files remain authoritative.

## Security rules

1. Never accept catch chance, mutation results, points, collection entries, traits, or progression values from viewer browsers.
2. Never expose the extension shared secret to viewer-side code.
3. Never expose Streamer.bot's WebSocket server to the internet or LAN for this design; the extension no longer connects to it.
4. Only Streamer.bot writes the authoritative player data.
5. Viewer pages only listen to the `broadcast` PubSub topic. A viewer can fake their own local display but cannot change the broadcaster's saved data or other viewers' displays.

## Build and validate

The GitHub Actions workflow builds the package and runs the static validator whenever relevant source files change. To build locally:

```bash
python tools/build_package_1_2_0.py
python -m pip install pygments
python tools/validate_package_1_2_0.py
```

Before replacing any live setup, import 1.2.0 into a separate Streamer.bot test profile and test chat catches, traits, profile snapshots, collections, leaderboard data, late viewer snapshots, and PubSub delivery. Do not alter the working 1.1.8 installation until the separate test passes.
