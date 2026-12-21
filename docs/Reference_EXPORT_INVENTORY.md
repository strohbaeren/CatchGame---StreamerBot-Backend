# Export inventory

Generated from the uploaded Streamer.bot export.

## Export metadata

- Name: `currentCatchGameSetup`
- Author field: `Ca11MeOskar`
- Export version: `24`
- Exported from Streamer.bot: `1.0.7`
- Actions: 63
- Commands: 21
- Timers: 3
- Queues: 1
- WebSocket servers/clients: 0/0

## Important enabled-state observations

- Actions enabled: 63 / 63
- Commands enabled: 0 / 21
- Timers enabled: 0 / 3

**Important:** All 21 exported commands and all 3 exported timers are disabled in this export. This is recorded as observed; do not enable them automatically without understanding the intended deployment/setup process.

## Commands

- `!catch, !Catch` — disabled
- `!Catchstats, !CatchStats, !catchstats` — disabled
- `!Collection, !collection` — disabled
- `!TopCatchers, !Topcatchers, !topCatchers, !topcatchers` — disabled
- `!trait, !Trait` — disabled
- `!cgaddcatches` — disabled
- `!cgsetcatches` — disabled
- `!cgsetwatchtime` — disabled
- `!cgresetprogress` — disabled
- `!cgtrait` — disabled
- `!cgcleartrait` — disabled
- `!cgresettraitcooldown` — disabled
- `!cggrant` — disabled
- `!cgremove` — disabled
- `!cgclearcollection` — disabled
- `!cghelp` — disabled
- `!cgprofile` — disabled
- `!traits` — disabled
- `!mutations` — disabled
- `!cgsetmodtime` — disabled
- `!cgsetheadmodtime` — disabled

## Timers

- `CatchGame - Follow Check` — disabled; repeating; interval 3600 seconds
- `CatchGame - Sub Check` — disabled; repeating; interval 900 seconds
- `CatchGame - Twitch Role Check` — disabled; repeating; interval 900 seconds

## Actions

### Core and player tracking
- CatchGame - Setup Player Data
- CatchGame - Register Chatter
- CatchGame - Track Watchtime
- CatchGame - Track Followtime
- CatchGame - Register Follow
- CatchGame - Check One Follow
- CatchGame - Check All Follows
- CatchGame - Register Sub
- CatchGame - Update Sub
- CatchGame - Register Gift Sub
- CatchGame - Register Resub
- CatchGame - Check Sub Status
- CatchGame - Track Twitch Roles
- CatchGame - Sync Twitch Roles
- CatchGame - Track Achievement Badges
- CatchGame - Track Hype Train Leaders
- CatchGame - Calculate Catch Difficulty
- CatchGame - Execute Catch
- CatchGame - Show Catch Stats
- CatchGame - Show Collection
- CatchGame - Show Top Catchers
- CatchGame - Initialize Trait Config
- CatchGame - Roll Trait
- CatchGame - Show Traits
- CatchGame - Show Mutations
- CatchGame - Import StreamElements Watchtime

### Management
- CatchGame - Management Core
- CatchGame - Initialize Management Config
- CatchGame - Admin - CGAddCatches
- CatchGame - Admin - CGSetCatches
- CatchGame - Admin - CGSetWatchtime
- CatchGame - Admin - CGResetProgress
- CatchGame - Admin - CGTrait
- CatchGame - Admin - CGClearTrait
- CatchGame - Admin - CGResetTraitCooldown
- CatchGame - Admin - CGGrant
- CatchGame - Admin - CGRemove
- CatchGame - Admin - CGClearCollection
- CatchGame - Admin - CGHelp
- CatchGame - Admin - CGProfile
- CatchGame - Admin - CGSetModTime
- CatchGame - Admin - CGSetHeadModTime

### Testing
- The export contains 17 actions grouped under `CatchGame - Testing Stuff`. These are retained in the export and should be reviewed before any cleanup.

## Review notes

- The implementation is stored in Streamer.bot actions and sub-actions; it is not yet a clean standalone C# project.
- The export is from Streamer.bot 1.0.7.
- The uploaded wrapper was decoded and parsed successfully as a Streamer.bot export JSON document.
- A scan of JSON property names found no obvious token, secret, password, OAuth, or client-secret fields. This is not a guarantee that arbitrary text values contain no sensitive information; review before making the repository public.
- Keep player data and credentials out of Git.
