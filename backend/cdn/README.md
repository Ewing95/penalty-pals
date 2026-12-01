# CDN content

Files players download at runtime, such as bundle icons. In production LiveOps upload them to the PlayFab CDN (Game
Manager: Content > File Management) under the same path. Locally, MockPlayFab serves this folder, and clients get a
link through `GetContentDownloadUrl`, as they do with PlayFab.

New art reaches players without an app release. Upload the file first, then reference it from title data.

| Folder | What | Format |
|---|---|---|
| `icons/` | Bundle icons, referenced from a season's `bundles` (see `title-data/README.md`) | 512 × 512 PNG, lowercase names like `bundle_s8_champion.png` |

The Season 8 icons here are placeholders until Art delivers the real ones. Replacing a file is all it takes.
