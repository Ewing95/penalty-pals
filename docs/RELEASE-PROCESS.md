# Release process

A new client goes to the stores every few months, and a new season starts about every eight weeks. Releases go out
on a Tuesday.

## Order

1. **Client.** Cut `release/x.y` from `main`, bump `AppVersion.Current` and `bundleVersion`, build in TeamCity and
   submit to the App Store and Google Play.
2. **Backend.** When the new client is live in the stores, deploy the backend (CloudScript and any schema migration).
3. **Content.** LiveOps publish the title data for the release (season, events, catalog) through WebTools.
4. Post in #penalty-pals-live.

Client first means the new client is out before anything it needs is switched on.

## Rollback

- **Content:** republish the previous title data. Takes minutes.
- **Backend:** redeploy the previous build from TeamCity.
- **Client:** a store release can't be rolled back. Fix forward with a new build.

## Checklist

- [ ] CI green on the release branch (build, tests, content validation)
- [ ] Release notes in Jira
- [ ] Smoke test on one iOS and one Android device
- [ ] LiveOps know the date the content goes live
