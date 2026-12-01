# Architecture

Last updated for 2.6.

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
- `IconService` (2.6) downloads bundle icons from the PlayFab CDN: `GetContentDownloadUrl` gives a link, then it
  fetches the PNG. If that fails, screens show text, so a missing icon never blocks anything.
- Title data is read once at boot. The season definition is parsed with Newtonsoft, the config with JsonUtility.

## Backend

- CloudScript functions: `ReportMatchResult`, `ClaimSeasonReward`, `ClaimEventReward`, `GrantDailyBonus`,
  `UnlockPremiumPass`.
- Season progress lives in the player's read-only data under `season_progress`. Event wins under `event_progress`.
- Rewards are recorded in the `ClaimLedger` table before they're granted: event rewards since 2.4, season rewards
  since 2.6. The client retries a request that times out, and on busy days a grant takes longer than the timeout, so
  a claim must be safe to receive twice. Season rewards still also check the `claimed` list in `season_progress`,
  which covers claims made before the ledger.
- Premium pass: `UnlockPremiumPass` (2.5) takes the gems and unlocks the premium track. 2.3 and 2.4 still buy the pass
  through `/Client/PurchaseItem` (`LegacyStoreManager`), so its premium-pass branch stays until those versions are gone.
- A season tier can give several rewards at once (a bundle). They're granted together, once, and every client
  version lists them all. An optional `bundles` field gives a bundle a name and an icon, which 2.6 shows.
- Files players download, like bundle icons, live on the PlayFab CDN. Locally that's `backend/cdn`, served at
  `/Content`.

## Client versions

Clients send `X-Client-Version` since 2.4. **2.3 doesn't**, so a request without the header is either a tool like
Postman or a 2.3 player, and the backend treats both as the latest client. The backend reads the header through
`VersionGate`, and content can use `minClientVersion` to hide itself from older clients (events only, for now). That
can't protect 2.3.

Season title data goes to every client unfiltered, and every client throws on a reward type it doesn't know. So
seasons only use reward types 2.3 can read (`Coins`, `Gems`, `Kit`, `BallSkin`). The content validator enforces this.

## Errors

CloudScript failures we expect (tier locked, not enough gems...) come back as HTTP 200 with an `Error` object, the way
PlayFab does it, and the client shows a short message. Anything unhandled is a 500. Real PlayFab would wrap that in a
200 too; the mock doesn't.
