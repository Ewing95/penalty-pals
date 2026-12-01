# Changelog

## 2.6.0 (in development)

- Season 7 content.
- CI runs the Unity EditMode tests.
- Season 8 "Golden Goals", with bundle tiers: several rewards in one tier. Works on every client version.
- Backend: a season reward is granted once, even when the client retries while the first grant is still running.
  A premium pass bought during a slow claim is no longer lost.
- Validator: seasons only use reward types every live client can read.
- Bundles can have a name and an icon. Icons come from the CDN, so new ones need no app release; older apps ignore
  them.

## 2.5.3 (2026-08-25)

- Celebration rewards, in events and in the shop.
- Golden Boot event, for 2.5 and newer.
- The premium pass is bought through `UnlockPremiumPass`. `LegacyStoreManager` is gone.
- 2.5.1 to 2.5.3: crash fixes on some Android 15 devices.

## 2.4.1 (2026-05-12)

- Events, starting with the Weekend Cup.
- Every request sends `X-Client-Version`.
- Force update prompt.
- The shop uses `StoreService`.
- Backend errors no longer block the game; screens show a short message instead.

## 2.3.2 (2026-02-03)

- Season pass, shop and matches against the backend.
- Requests are retried once when they time out.
