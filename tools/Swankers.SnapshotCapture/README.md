# Swankers.SnapshotCapture

The attendee lab reads the anonymized snapshots included in the repository. You can run the Week 14 walkthrough and the Week 4 evals directly from a clone. [Attendee lab](../../demo/AgentOpsRunbook.md)

Pulls MFL exports into `data/snapshot/<date>/`, anonymized by construction: only normalized
domain records are written, franchise names come from `data/franchise-names.json`, pending
trades are never captured, and The Fleecers (`0099`, sim-only) are added with a roster drafted
from free agents.

**Maintainer-only.** AI coding agents must not run this against the live MFL API (CLAUDE.md).

Run from the repo root (so `data/` paths resolve), passing the Key Vault URI:

```
dotnet run --project tools/Swankers.SnapshotCapture -- --KeyVault:Uri <vault-uri> --Capture:Week <N>
```

- Secrets (`Mfl:ApiKey`, `Mfl:LeagueId`, `Mfl:Host`, `Mfl:UserAgent`) load from the Key Vault
  secrets `Mfl--ApiKey`, `Mfl--LeagueId`, `Mfl--Host`, `Mfl--UserAgent`; sign in first with
  `az login`.
- `--Capture:Week` is the current NFL week; matchups are captured for weeks 1..N.
- An optional `--Capture:SnapshotId` selects the dated output directory. The default is today's UTC date. Use a new ID for a new capture so previously published examples still use their original fixture. `--Capture:TransactionCount` controls how many recent transactions to request.

After a capture, spot-check `data/snapshot/<id>/franchises.json`: every name should be a
display name you chose, plus The Fleecers.
Add/drop records with missing or unresolved player IDs are excluded as whole records, and
the capture logs their count; inspect the source if omissions need investigation.
