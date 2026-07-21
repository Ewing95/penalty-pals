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

## Reward types

| Type | Needs |
|---|---|
| `Coins`, `Gems` | `amount` |
| `Kit`, `BallSkin`, `Celebration` | `itemId` from the catalog, with the matching item class |

Celebrations only go in events with `"minClientVersion": "2.5"`. Older clients can't show them.

## "Unknown reward type"

The validator only knows the types above. For the 2.2 hotfix we published with `--allow-unknown-types`. Ask Sam before
doing that again.
