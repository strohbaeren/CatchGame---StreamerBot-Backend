# Finalized Catch Game rules being ported

This document records the current rules that the Streamer.bot implementation must own. The browser must not calculate or submit any of these values.

## Catch difficulty

The target's difficulty is the product of its applicable factors:

- Highest active rank multiplier only.
- Watchtime multiplier.
- Follow-age multiplier.
- Current subscription-tier tenure multiplier.
- Moderator tenure multiplier.
- Head Moderator tenure multiplier.
- Highest qualifying badge multiplier only.
- Active trait difficulty multiplier.

The catch chance is:

`90 / (1 + 0.03426 * (difficulty - 1))`

The result is capped at 90%. Tenure factors stack multiplicatively, separately from the highest rank and highest badge selection.

Final rank multipliers:

| Rank | Multiplier |
|---|---:|
| Follower | 1.00× |
| VIP | 1.35× |
| Tier 1 Subscriber | 1.75× |
| Tier 2 Subscriber | 2.10× |
| Tier 3 Subscriber | 2.50× |
| Moderator | 3.00× |
| Head Moderator | 7.00× |
| Broadcaster | 9.00× |

## Traits

Only one trait is active at a time. A new daily roll replaces the previous trait.

| Tier | Roll chance | Traits |
|---|---:|---|
| Common | 50% | Prismatic, Golden Soul |
| Uncommon | 25% | Celestial Bloodline, Blessed |
| Rare | 15% | Voidborn, Elusive |
| Epic | 7% | Unstable |
| Legendary | 2% | Legendary |
| Mythic | 1% | Critical |

Trait difficulty multipliers:

- Prismatic: 1.25×
- Golden Soul: 1.25×
- Celestial Bloodline: 1.50×
- Blessed: 1.25×
- Voidborn: 1.50×
- Elusive: 2.00×
- Unstable: 1.75×
- Legendary: 1.75×
- Critical: 3.00×

Catcher-side mutation bonuses:

- Prismatic: Rainbow ×2
- Golden Soul: Golden ×3
- Voidborn: Void ×3
- Celestial Bloodline: Celestial ×2
- Critical: Just_ ×100, making its final chance exactly 5%

## Mutations

Mutations roll independently after a successful catch, so multiple mutations can appear on one collectible.

| Mutation | Base chance |
|---|---:|
| Golden | 15% |
| Frozen | 8% |
| Void | 5% |
| Rainbow | 3% |
| Celestial | 1.5% |
| Corrupted | 1% |
| Just_ | 0.05% |

Catcher progression increases the other mutation chances proportionally. The configured values are fractional bonuses: 0.30 means +30%, so a 15% mutation becomes 19.5% before trait bonuses. Critical's Just_ chance is fixed at 5% and ignores mutation-level luck.

The current progression table is:

| Level | Successful catches required | Mutation bonus |
|---:|---:|---:|
| 1 | 0 | 0% |
| 2 | 5 | 2% |
| 3 | 10 | 4% |
| 4 | 15 | 6% |
| 5 | 20 | 9% |
| 6 | 30 | 12% |
| 7 | 40 | 16% |
| 8 | 50 | 20% |
| 9 | 60 | 25% |
| 10 | 75 | 30% |
| 11 | 80 | 31% |

After the final configured row, levels continue every five successful catches with another +1 percentage point. Catcher level affects mutation rolls only, never catch chance.

## Collections and scoring

- Catching the same target repeatedly is allowed.
- A collection keeps one best entry for each target plus exact mutation combination.
- If the same variant is caught again, keep the rarer version; a less-rare copy does not replace it.
- Different mutation combinations for the same target are separate collectibles.
- Every successful catch still increments the catch total and progression, even if the collection entry is unchanged.
- Each unique collectible contributes its combined rarity denominator as points.
- Top Catchers is the top three by the sum of those points, not by the single rarest collectible.
- Display the leaderboard total as `1/{totalPoints}`.

Combined collectible rarity uses the target's base catch chance multiplied by the **base** mutation probabilities. Catcher trait bonuses and mutation-level luck change acquisition probability, not displayed rarity.

## Chat and permissions

- `!catch <username>`: attempt a catch.
- `!catchstats`: catcher level, successful catches, active trait, and the target's current catch chance.
- `!collection`: collected targets, mutation(s), base rarity, and combined odds.
- `!topcatchers`: top three by combined collection points.
- `!trait`: one daily trait roll.
- No `!dex` command.

Catch announcements stay low-spam: collectible name and base rarity only. No level-up announcements.

Broadcaster and Head Mods have the full management command set by default. A central configuration toggle can disable Head Mod access globally; the Broadcaster always retains access. The `!cgsilent` toggle deletes only sent `!catch` command messages, not catch announcements or ordinary chat.

Historical StreamElements watchtime import is optional and disabled by default. Ongoing live watchtime tracking remains active regardless of that import setting.
