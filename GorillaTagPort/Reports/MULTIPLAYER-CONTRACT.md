# Multiplayer contract v1.1

Updated 2026-11-18. Owner Samurai. Initial target 2–4 cooperative clients.

## Composition

Concatenate HandHit.txt, MultiplayerCommon.txt, then the game's rule file. MultiplayerCommon declares local PortNet. A game creates one instance with PortNet.new(options), calls net:tick(dt) every frame, and forwards SDK onEvent(tag,data) to net:onEvent(tag,data). The module does not replace tick/onEvent.

Integration owner should update PortBuildCommon.ReadLuau at its source composition point and PortBatchExporter.Configure(maxPlayers=4). Adapters must explicitly opt in and stop composing TrialCommon when replacing its lifecycle. Keep independent scene names and existing art. Tests/check_exports.py and rule test assemblers must use the same composition. Samurai builder will supply Blade_2 through Blade_4 while retaining Blade for slot 1.

## Public API

- PortNet.new({tag="SingleSamuraiNet", onAuthority=function(isLocal,previousID), onSnapshot=function(rows,round), onInput=function(player,code,a,b,c), onSignal=function(code,a,b,c,round), onRoster=function(players), log=function(event,detail)}) returns a network instance.
- net:tick(dt) polls SDK Players and elects the lowest playerID currently in the map. SDK master may remain in the Virtual Stump, so election uses map membership.
- net:isAuthority() is true only after the authority has settled for one second. net:players() returns sorted in-map SDK Player references, including LocalPlayer. The game caps active participants at four.
- net:publish(rows) queues a complete replacement snapshot. rows is a dense array of {numericKey,a,b,c}. Keys are unique integers 1–512, at most 48 rows. Values are finite numbers, Vec3, Quat or live Player references. Use Vec3 to pack small numeric tuples. The adapter must validate each field's semantic bounds on application.
- onSnapshot(rows,round) receives a sparse map indexed by numericKey, with values {a,b,c}. For example, publishing {{101,player,stats,timers}} delivers rows[101]={player,stats,timers}. Read required keys directly or iterate with pairs. Do not use ipairs or #rows to enumerate/count a received snapshot. The sender's dense row list and receiver's keyed map intentionally have different shapes.
- net:input(code,a,b,c) sends intent to the authority, or invokes onInput locally on the authority. codes are integers 1–255. All three values are required. Adapter validates player position and its own gameplay state before applying intent.
- net:newRound() increments authoritative round generation and discards older queued snapshots. Returns generation. Called only by the authority. net.round is the current accepted generation.
- net:signal(code,a,b,c) is authority-only. It delivers onSignal locally immediately and queues a priority packet to followers, with an independent signal sequence and round generation. Maximum 16 queued signals, at most eight per second, false means caller must retry or use the next snapshot. Use for immediate state deltas and hit feedback. A full snapshot is still needed for recovery. Followers with no complete snapshot suppress signals until ready. Delivery is best effort. State-changing signals must be idempotent assignments and include their own entity revision if needed. Signals can precede a new-round snapshot, so adapters must check the supplied round and handle transition explicitly.
- net:requestSync() asks for a full snapshot. Peers automatically retry while unsynchronized and periodically after synchronization. The authority republishes periodic complete snapshots.
- net:onEvent(tag,data) returns true for this protocol's tag. Game-specific SDK callbacks can handle false.
- net.ready becomes true after a complete snapshot or after local authority settles. Inputs remain blocked before state recovery.
- net:invalidate() clears local membership/recovery on leaving map. tick also does this automatically.

## Transport

One tag per map. All data use a fixed ten-entry envelope {1, Player, term, round, sequence, kind, key, a, b, c}. kind 0 snapshot begin, 1 row, 2 commit, 3 input, 4 sync request, 5 authority signal. Begin key is row count. Rows are staged and applied only when commit and all declared unique rows arrived. Reordering is supported within the active transaction. Duplicates and stale authority/term/round/sequence are ignored and logged with throttling. Incomplete transactions are replaced by later begin packets and recover through periodic snapshots. Authority change invalidates pending packets. New authority resumes its most recent committed state and advances term.

Global send pacing is one event per 0.075 seconds (at most 14 in a rolling second). Authority signals preempt snapshot rows at the next send slot (minimum .125 seconds between signals) while snapshot transactions remain staged. Signal sequences are independent of snapshot sequences. Inputs have priority, at most four per second per client, with repeated intent coalesced. No other emitEvent calls are permitted for opted-in games. Snapshots are frozen while transmitting and new publish calls replace the waiting snapshot. A complete snapshot is periodically repeated. No player poses are broadcast. Read SDK Players positions and hand poses for rendering and validation.

## Authority and failure limits

SDK onEvent provides no authenticated sender argument. A Player included in payload is validated against current membership, but cannot cryptographically prove who emitted it. This cooperative room protocol assumes unmodified clients. Do not claim anti-cheat or server authority.

On authority exit, the lowest remaining participant resumes the last fully committed snapshot after a one-second settle. Updates newer than that snapshot may roll back. Adapters must serialize all timers, cooldowns, RNG/spawn cursor, health and upgrades required for continuation. Newly arriving clients wait for a full snapshot before actions. Empty rooms have no persistent server state.

## Samurai adapter

Keys 1–3 carry round/wave/team totals and timers. Keys 11–20 carry pooled enemy position, HP, windup, cooldown and spawn identity. Keys 101–104 carry participant Player, stats and attack state. Shared XP and per-player power/reach choices. Only authority simulates hits, enemy attacks, deaths, XP, waves and reset. Local clients display four SDK hand-driven blade visuals, send entry and choice intents, and teleport only their own avatar after authoritative participation/result changes.
