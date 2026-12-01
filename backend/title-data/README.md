# Title data

Each file here becomes a PlayFab title data key: `config.json` → `config`, `events.json` → `events`,
`seasons/season_N.json` → `season_N`. `catalog.json` is the item catalog.

## New season

1. Copy the previous season file. Change `seasonId`, `name`, the dates, the rewards and `premiumPassItemId`.
2. Add the new items and the season pass to `catalog.json`. Items stay in the catalog forever, because players own them.
3. Run the validator: `dotnet run --project tools/content-validator -- backend/title-data`
4. On launch day, switch `config.activeSeasonId`. Clients only read the active season.
5. Delete the season file from two seasons ago.

The season's `startsAt`/`endsAt` only drive the countdown in the client. The season changes when `activeSeasonId` does.

**Don't switch `activeSeasonId` back once a season has started.** A player's progress from another season is dropped
the first time they play the active one, so switching back and forth wipes XP and claims. If a live season file is
wrong, publish a fixed copy of it instead.

## Reward types

| Type | Needs |
|---|---|
| `Coins`, `Gems` | `amount` |
| `Kit`, `BallSkin`, `Celebration` | `itemId` from the catalog, with the matching item class |

Celebrations only go in events with `"minClientVersion": "2.5"`. Older clients can't show them, and a client that
meets a reward type it doesn't know stops loading. Seasons can't be hidden from old clients, so seasons only use
`Coins`, `Gems`, `Kit` and `BallSkin`. The validator checks this.

## Bundles

A bundle is a tier that gives several rewards at once: list them all in the track.

```json
"premium": [
  { "type": "Kit", "itemId": "kit_s8_champion" },
  { "type": "BallSkin", "itemId": "ball_s8_golden" },
  { "type": "Gems", "amount": 50 }
]
```

The player gets all of them with one claim, and the reward popup lists them all. This works on every client version.
Put the main item first: the season pass row shows the first reward and "+2". There is no `Bundle` reward type,
because older clients would stop loading.

## "Unknown reward type"

The validator only knows the types above. For the 2.2 hotfix we published with `--allow-unknown-types`. Ask Sam before
doing that again.
