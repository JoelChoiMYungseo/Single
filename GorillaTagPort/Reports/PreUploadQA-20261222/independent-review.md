# Independent pre-upload review — 2026-12-22

Scope: Read the actual `customGamemodeScript` from each final ZIP, not only prior PASS summaries. No game, builder, ZIP, shared module, or release manifest was modified. Extracted `.luau` files beside this report retain packaged bytes. Use 1-based line numbers below.

Reference method: GitHub `msitarzewski/agency-agents/testing/testing-reality-checker.md` as an evidence-first review checklist only. Its website/Playwright-specific commands are inapplicable to Luau/VR and were not claimed as executed. Prior reports are evidence to cross-check, not proof of physical VR success.

## Diagnostic coverage in all 10 actual packages

| Game | Missing object | Tracking diagnostic | Rejected input | Authority recovery | Stalled progress | Runtime error |
|---|---:|---:|---:|---:|---:|---:|
| Samurai | 581 | 44 | 695 | 441 | 860 | 100 |
| Tower | 549 | 697 | 530 | 326 | 660 | 750 |
| Cart | 791 | 44 | 622 | 441 | 778 | 100 |
| Magnetic | 822 | 44 | 763 | 442 | 857 | 100 |
| Survivor | 904 | 44 | 695 | 442 | 791 | 100 |
| Echo | 569 | 44 | 666 | 442 | 748 | 100 |
| HoseCleaner | 761 | 44 | 626 | 441 | 752 | 100 |
| Plunger | 645 | 687 | 594 | 326 | 706 | 840 |
| Squishy | 1058 | 44 | 974 | 442 | 948 | 100 |
| Fighting | 657 | 44 | 634 | 442 | 808 | 100 |

`Net:reject` rate-limits invalid-network diagnostics by reason to at most once per 3 seconds. Most gameplay rejection/stall logs use 5–10 second event cooldowns; boot/checkpoint/role/clear logs occur on transitions. Existing diagnostic code is already substantial; adding repeated unconditional per-frame prints would worsen Quest QA.

## Findings

1. **P2 diagnostic gap, Squishy only:** packaged `Squishy.luau:1054–1055` sets `fault="PortOrigin"` and returns if the origin is absent, without its own `OBJECT_MISSING` event. Other required nodes emit that event at 1058. The generic 15-second heartbeat/runtime wrapper still runs, and the game cannot proceed without the origin. This concerns a corrupted/missing marker, not normal input. Recommended minimal future change: log the missing origin once before setting the latch, and include the fault name in the diagnostic heartbeat. Do not claim this branch is covered by the later required-object loop.
2. **P2 diagnostic detail:** shared `traceLimited` and most per-game rate helpers key by event, not by detail. Several simultaneous missing objects/rejection causes can suppress each other for 5–10 seconds. This bounds log volume but the first missing item may be the only item in that time window. HUD shows the first failing marker; it is sufficient for sequential recovery, not a full missing-node inventory.
3. **Low log-volume risk:** `NET_SNAPSHOT` is emitted on accepted snapshots in common Net (`Samurai:530`, `Cart:530`, other shared-prefix packages near 531; Tower/Plunger near 415). Echo/Hose wrap common logs with an extra rate limit. The other adapters do not. Transport pacing bounds this, but prolonged QA sessions will include routine snapshots. Filter by game/event and keep a recent log window; avoid per-frame additions. No immediate performance failure was reproduced by this static review.

No definite normal-path gameplay blocker was identified by source inspection alone. This is **not** proof that every runtime input works. Parent's independent packaged-input rerun is required before private upload; Quest two-headset/controller/latency/performance validation remains pending. Private test upload is distinct from public-release certification.

## Evidence and boundaries

- Reviewed all 10 final ZIP scripts extracted from `Exports/Coop-QA-20261210`; per-game filenames/versions/hashes are defined in its manifest.
- All scripts contain missing-object, invalid-input, partner/network recovery, stalled-progress and runtime-error diagnostics; exact first occurrences above.
- Required-object failure paths generally stop safely and show a reload/rejoin instruction. Runtime exception wrappers log `RUNTIME_ERROR` + `RUN_STOPPED` rather than continuing partial attacks or resets.
- Read-only static review; did not claim fresh Unity build, new 2VM success, real headset gameplay, or mod.io publication.


## Squishy finding 1 resolved — 2026-12-22

The origin-missing one-shot diagnostic and heartbeat fault were added without changing the recovery latch. The real packaged script passed the new 32-second missing-SDK-object test plus all five existing two-VM tests; official compile and complete SDK/package audit passed. Other static-review observations are diagnostic tradeoffs, not demonstrated gameplay blockers.
