# Architecture

Last updated for 2.5.

## Overview

```
Unity client ──> PlayFab Client API ──> CloudScript (Azure Functions) ──> PlayFab economy, Azure SQL
```

Locally, `MockPlayFab.Server` plays every part to the right of the client. Endpoint names and response shapes
follow PlayFab's, so the client code is the same against both.

## Client

- `AppRoot` boots the game: login, title data, catalog, inventory, season progress, then the home screen.
- `BackendClient` sends every request. It adds `X-Authorization` and `X-Client-Version` and retries once when a
  request times out.
- `AppServices` gives screens access to the services.
- Shop purchases go through `StoreService`.
- Title data is read once at boot. The season definition is parsed with Newtonsoft, the config with JsonUtility.

## Backend

- CloudScript functions: `ReportMatchResult`, `ClaimSeasonReward`, `ClaimEventReward`, `GrantDailyBonus`,
  `UnlockPremiumPass`.
- Season progress lives in the player's read-only data under `season_progress`. Event wins under `event_progress`.
- Event rewards are recorded in the `ClaimLedger` table before they're granted (2.4). Season rewards check the
  `claimed` list in `season_progress`.
- Premium pass: `UnlockPremiumPass` (2.5) takes the gems and unlocks the premium track. `/Client/PurchaseItem` is
  only used by the shop.

## Client versions

Every client sends `X-Client-Version`. The backend reads it through `VersionGate`, and content can use
`minClientVersion` to hide itself from older clients (events only, for now). Requests without the header come from
tools like Postman and are treated as the latest client.

## Errors

CloudScript failures we expect (tier locked, not enough gems...) come back as HTTP 200 with an `Error` object, the way
PlayFab does it, and the client shows a short message. Anything unhandled is a 500. Real PlayFab would wrap that in a
200 too; the mock doesn't.
