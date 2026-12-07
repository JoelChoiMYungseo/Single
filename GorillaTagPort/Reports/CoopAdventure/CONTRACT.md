# CoopAdventure module contract v1.2

Updated 2026-11-20. Owner SamuraiCode. One two-player CUSTOM map, one PortNet instance, one tick/onEvent.

## Source and map assembly

Compose HandHit.txt → MultiplayerCommon.txt → CoopAdventure/Campaign.txt → CoopAdventure/Magnetic.txt → CoopAdventure/Hose.txt → CoopAdventure/Friend.txt → CoopAdventure/Boss.txt → CoopAdventure/EntryPoint.txt. Module files register only, and do not declare tick/onEvent or create another PortNet. The final EntryPoint supplies SDK tick/onEvent and diagnostics. The public local table is Adventure (same concatenated Lua scope).

CoopAdventurePortBuilder.Build creates Assets/Scenes/CoopAdventurePort.unity from the official template, preserving MapRoot/AccessDoorPlaceholder and PortOrigin. It creates CoopEntranceContent at (0,0,0), CoopMagneticContent at (0,0,8), CoopHoseContent at (0,0,28), CoopFriendContent at (0,0,28), CoopBossContent at (0,0,48), CoopExitContent at (0,0,70). Each module builder exposes public static Build(Transform parent). Code owns interaction colliders and markers. Art has a separate Apply(Transform parent) entry point and may replace meshes/materials while preserving names and transforms. Root builder discovers optional builders by exact class names CoopMagneticBuilder, CoopHoseBuilder, CoopFriendBuilder, CoopBossBuilder via reflection and passes the appropriate parent. Missing required gameplay builders block release verification, while the shell builder can run during parallel development.

CoopAdventureSources.json is the standalone composition manifest. It specifies maxPlayers=2, version and the ordered fragments. Coordinator connects the separate scene/manifest to shared packaging without changing existing independent maps.

## Shared state and authority

Adventure.state has phase 0 lobby / 1 running / 2 clear, stage 1 magnetic / 2 rescue / 3 friend tutorial / 4 boss / 5 exit, checkpoint (same stage numbering), elapsed seconds and revision. Adventure.duo is two numeric playerIDs, zero means vacancy. Start waits for both players in visible ready zones. Participant departure pauses rule updates. Returning ID or a replacement fills the vacant slot, recovers full state and is placed at the current checkpoint. Existing participant remains in place. Spectators do not send gameplay input.

Adventure.friend is the common Squishy-owned state with mode 0 pedestal / 1 held / 2 flying, ownerID, bufferID, buff seconds, position and velocity (map-local Vec3), serial and target (numeric). Adventure.rescued is 0/1. Manager serializes shared friend state. Friend module exclusively updates ownership, buff, throw and return. Other modules consume validated service notifications.

The host is the only client that calls module.update(dt) and module.input(player,opcode,a,b,c). Every client may call module.localUpdate(dt) for input collection and module.render(dt) for presentation. Read SDK player poses, and send intents through Adventure.request(moduleID,opcode,a,b). Third value is reserved by routing. Values are required and follow PortNet limits.

## Module registration and helpers

Adventure.register({
 id=1, firstKey=20, lastKey=29,
 reset=function(checkpointRetry),
 update=function(dt),
 input=function(player,opcode,a,b),
 rows=function() return {{20,a,b,c},...} end,
 validate=function(keyedRows) return true end,
 apply=function(keyedRows),
 localUpdate=function(dt),
 render=function(dt),
 always=false
})

IDs and rows — Magnetic id1 keys20–29, Hose id2 keys30–39, Friend id3 keys40–49, Boss id4 keys50–59. Keep total campaign snapshot <=48 rows. Each module should target <=4 rows. rows returns dense rows. validate/apply receive the common sparse key→{a,b,c} map. Validate all required rows before manager commits any module. No string/boolean/nested payloads. Serialize participant references as numeric IDs so departed players remain recoverable.

- Adventure.authority() returns whether the settled local PortNet authority may simulate.
- Adventure.player(id), Adventure.players(), Adventure.slot(player), Adventure.partner(player) resolve SDK members.
- Adventure.origin is the exported PortOrigin position. Module coordinates are map-local. Adventure.localPosition(player) subtracts origin.
- Adventure.object(name) returns cached SDK GameObject. Adventure.world(x,y,z) adds map origin.
- Adventure.request(moduleID,opcode,a,b) queues a local intent. opcode 1–31. The manager routes code=moduleID*32+opcode. Membership, current stage and pause are checked before module.input.
- Adventure.changed() increments game revision and requests a full snapshot. Module changes must use it.
- Adventure.complete(stage) advances only the current stage on the authority. Store completion prerequisites in module state before calling it.
- Adventure.retry(reason) resets only the current checkpoint, schedules both players' local teleports and returns friend to the appropriate pedestal through the Friend module reset. Retry uses the same round and a monotonic checkpointRevision.
- Adventure.friendHit(targetID,throwerID,bufferID,serial) is invoked only by the authoritative Friend module after collision/swept target validation. The manager forwards it to the current module's friendHit callback. Boss consumes target1 shield, exit consumes target2.
- Adventure.status(text) is local per-module instruction text on the shared stage HUD.
- Adventure.emitFeedback(code,a,b,c) sends authority signal with per-game revision. Reserve signal codes1–9 for manager. Modules use10+id. Signals are presentation feedback. Full state recovery remains authoritative.

Module localUpdate collects SDK hand/body actions after net.ready. Authority input validates the physical target position; incoming intent alone cannot solve a puzzle. Tracking interruptions reset prior hand samples and never fabricate a hit/throw. Checkpoint retry after falls is per-stage and returns within ~3 seconds.

## Friend / boss / final corridor contract

Friend tutorial stage3 uses the rescue room around map z43. Completing a partner buff and a validated throw advances stage3→4. At boss stage4, target1 is a shield centered at map (0,1.25,63), radius1.45. After a partner-buffed impact, the thrower holds the boss's attention and the buffer must cut the exposed weakpoint with the right-hand katana. Pattern1 permits either pair. Pattern2 requires the former cutter to throw, and the former thrower to buff/cut. A solo owner-buff or same-player throw/cut is rejected.

Boss shield marker CoopBossShield at zone-local(0,1.25,15). Weakpoint CoopBossWeakpoint at zone-local(0,1.2,13.5). Two sword visuals CoopBlade_1, CoopBlade_2. Boss challenge lasts until two role-swapped successes, with a 12-second weakpoint window and safe retry of the current pattern. No fixed timer forces campaign termination.

Final stage5 — Magnetic module exposes finalOpen=0/1 and handles a second mutually operated passage using existing magnetic action. It must expose Adventure.modules[1].exitOpen() returning boolean. The Friend module performs target2 swept throw detection at map(0,1.2,82), radius1.2. Manager requires finalOpen and target2 hit, then both players in exit zone map(0,1.2,85) to clear. Gate marker CoopExitGate at zone-local(0,1.7,13), readiness zones centered map(-1.8,1.2,4) and(+1.8,1.2,4), each halfsize(1.35,2,1.5).

Checkpoints map-local — stage1 (0,1.2,9), stage2 (0,1.2,29), stage3 (0,1.2,43), stage4 (0,1.2,50), stage5 (0,1.2,72). Squad starts at entry then walks through opened routes. Falls return the squad to the last checkpoint. Partner return/new participant spawns only that avatar at the checkpoint.

## Validation and reporting

Use the real Campaign+PortNet in independent Lua VMs. Test module routing, atomic snapshots, stages, partner loss/return, reset, duplicate/delayed packets and authority changes. Module-specific tests must drive real SDK hand/body poses for required cooperative actions. Report SDK validation separately from Quest two-device timing/play feel. All changes and dependencies go to Reports/CoopAdventure/<Owner>/STATUS.md, with approved report to coordinator chat.


## Integration clarifications v1.2

The coordinator's 2026-11-20 final geometry is authoritative. Shield map(0,1.25,63) radius1.45, weakpoint map(0,1.2,61.5), exit target2 map(0,1.2,82) radius1.2, gate map(0,1.7,83). Magnetic final near(-3,1.15,72), far(+3,1.15,78), finish(0,1.2,79), bridge z74–76. Code and art must use these values together.

Code builders Build(parent) create colliders and gameplay markers. Art applies afterward. Exact art calls are CoopMagneticArt.ApplyEntrance(entrance), CoopMagneticArt.Apply(magnetic), CoopMagneticArt.ApplyExit(exit), CoopHoseArt.Apply(hose), CoopFriendArt.Apply(friend), CoopBossArt.Apply(boss), CoopBossArt.ApplyExit(exit). Code never calls Art.Build. The final corridor code uses CoopMagneticExitBuilder.Build(exit). Stateful art objects stay active for SDK lookup and use runtime visibility.

Friend id3 registers always=true and acts only in stages3/4/5 while phase1. Magnetic id1 update/localUpdate/input are routed in stages1 and5. Other modules run only in their stage. Renders run in all stages and hide unavailable interactions. Each module has at most ten reserved keys and should target four rows. Pure model fragments precede their adapters in the explicit composition manifest.

Boss visual roots are CoopGuardianShieldIntact, CoopGuardianShieldBroken, CoopGuardianWeakLocked, CoopGuardianWeakExposed, CoopGuardianWeakCut, CoopGuardianRolesRound1, CoopGuardianRolesRound2, CoopGuardianInstruction. Exit visuals are CoopExitClosed, CoopExitOpen, CoopExitSuccess. Code markers are CoopBossShield, CoopBossWeakpoint and CoopExitGate.

Friend art scale is1. Handle local(0,-.27,+.09), cheek pads(±.205,.008,-.32). Friend module exclusively owns its richer service state and projects it into Adventure.friend on update/apply; the manager serializes the common projection and Friend rows retain full throw/recall/pinch recovery. Friend art owns tutorial/exit target2, Boss art owns target1 shield. Target notifications originate only from the authority's validated Friend trajectory and partner buff.

A module may implement checkpointPosition(player), returning a map-local Vec3 for that participant after retry/rejoin. The manager uses it before the default checkpoint. Stage5 uses Magnetic id1. reset(true) preserves completed substeps required for these positions. reset(false) initializes a new stage/round. The hook is used only after accepted state recovery.
