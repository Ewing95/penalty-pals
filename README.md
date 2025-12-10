# Penalty Pals

Mobile penalty-shootout game. This repo holds the Unity client, a local mock of our PlayFab backend, the LiveOps
content and the tools around them.

## What's where

| Folder | What |
|---|---|
| `client/` | Unity project. One scene (`Assets/Scenes/Main.unity`), UI built in code. |
| `backend/MockPlayFab.Server` | Local stand-in for PlayFab: Client API endpoints, title data, catalog, economy. SQLite instead of Azure SQL. |
| `backend/MockPlayFab.CloudScript` | Our CloudScript functions. In production they run as Azure Functions. |
| `backend/MockPlayFab.Tests` | Backend tests (xUnit). |
| `backend/title-data` | Seasons, events and the catalog. LiveOps edit these, see its README. |
| `tools/content-validator` | Checks title data before it's published. |
| `ci/` | Our TeamCity build as scripts. |
| `docs/` | Architecture and release process. |

## You need

- .NET 10 SDK
- Unity 6000.3.27f1 (install through Unity Hub)

## Run it

1. Backend: `dotnet run --project backend/MockPlayFab.Server`. It listens on http://localhost:5080 and keeps its data in
   `backend/MockPlayFab.Server/data/`. Delete that folder to start from scratch.
2. Client: open `client/` in Unity, open `Assets/Scenes/Main.unity` and press Play.

Each install is one player. To play as a new player, clear PlayerPrefs (Edit > Clear All PlayerPrefs).

## Build and test

`./ci/build.sh` (macOS/Linux) or `./ci/build.ps1` (Windows) runs what TeamCity runs: build, backend tests, content
validation and the Unity EditMode tests. If Windows refuses to run scripts, use
`powershell -ExecutionPolicy Bypass -File ci\build.ps1`.

## Admin endpoints

All need the header `X-Admin-Key: local-admin-key`.

| Endpoint | Body | Use |
|---|---|---|
| `POST /Admin/ReloadTitleData` | – | Pick up edits in `backend/title-data` |
| `POST /Admin/SetTitleData` | `{ "Key", "Value" }` | Hotfix one key, in memory only |
| `POST /Admin/AddUserVirtualCurrency` | `{ "PlayFabId", "VirtualCurrency", "Amount" }` | Give a player coins (`CO`) or gems (`GM`) |
| `POST /Admin/SetSeasonXp` | `{ "PlayFabId", "Xp" }` | Jump a player to a season tier |
| `POST /Admin/GetPlayer` | `{ "PlayFabId" }` | Everything stored for one player: currencies, inventory, read-only data |

The client logs its PlayFabId at login: look for `[PP] Logged in as PlayFabId` in the Console. Admin endpoints answer
`AccountNotFound` for a PlayFabId that doesn't exist.

## Slow networks

`MockLatency__GrantMs=6000 dotnet run --project backend/MockPlayFab.Server` adds a delay before every grant, like the
economy service on a bad day. The client gives up on a request after 5 seconds.
