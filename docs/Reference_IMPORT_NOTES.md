# Baseline export notes

The uploaded file named `mostuptodatecatchgame` was successfully decoded and parsed as a Streamer.bot export.

## What was confirmed

- Streamer.bot source version: **1.0.7**
- Export metadata name: `currentCatchGameSetup`
- 63 actions; all 63 are marked enabled.
- 21 commands; all 21 are marked disabled.
- 3 timers; all 3 are marked disabled.
- 1 queue.
- No WebSocket servers or clients.

## Important caution

The enabled/disabled values above are exactly what the export contains. They have not been changed. Do not assume commands or timers should be enabled just because the actions are enabled.

## Preservation

The original export should be stored unchanged under `StreamerBot/`. The inventory in [EXPORT_INVENTORY.md](EXPORT_INVENTORY.md) is a human-readable reference, not a replacement for the importable export.

## Next review steps

- Trace each command to its action and required arguments.
- Inspect event triggers and sub-action dependencies.
- Identify configuration variables and persistent data paths.
- Confirm the StreamElements historical watchtime import toggle and ongoing watchtime tracking behavior.
- Review permission gates for Broadcaster and Head Mods.
- Review mutation and trait calculations against the agreed design specification.
- Only then plan any code extraction or refactoring.
