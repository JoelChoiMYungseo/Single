# SamuraiArt — CoopAdventure

Updated 2026-11-20. Blender models generated. Exact Unity 6000.1.9f1 import, prefab generation and eye-level visual QA in progress.

## Integration API

- `CoopBossArt.Apply(Transform parent)` takes CoopBossContent at map (0,0,48).
- `CoopBossArt.ApplyExit(Transform parent)` takes CoopExitContent at map (0,0,70).
- `CoopBossArt.ApplyBlade(Transform marker)` replaces the visual mesh/material of a blade marker while preserving its transform and collider. Apply also finds existing CoopBlade_1 / CoopBlade_2 descendants and applies the toy sword.
- `CoopBossArt.BuildPrefabs()` regenerates GuardianArt.prefab, ExitArt.prefab and ToySwordArt.prefab in the owned art folder.
- Apply replaces only CoopGuardianArt / CoopExitArt descendants. Interaction marker names/transforms/colliders belong to campaign code.
- State models are active GameObjects with exactly one MeshRenderer each. Initially hidden states have renderer.enabled=false. Adventure.object can cache them normally and SDK setVisibility can control the named root directly. No recursive child visibility is required.

## Contract v1 geometry

Metres in the relevant zone parent. +Z follows progression. Marker coordinates match Reports/CoopAdventure/CONTRACT.md.

| Gameplay marker | Zone centre | Map centre | Visible target |
| --- | --- | --- | --- |
| CoopBossShield | (0,1.25,15) | (0,1.25,63) | orange iris, gold ring and pink friend silhouette, radius1.45 |
| CoopBossWeakpoint | (0,1.2,13.5) | (0,1.2,61.5) | gold exposed core with horizontal white cut stripe. Source suggested half extents (.53,.24,.20), code owns final test |
| CoopExitGate | (0,1.7,13) | (0,1.7,83) | two cream sliding doors with orange handles. Visible opening width4.48, height3.93 |
| Exit target2 | (0,1.2,12) | (0,1.2,82) | owned by SquishyArt, radius1.2. One metre before doors, clear central sightline |
| CoopBlade_1 / _2 | hand-local | controlled by code | broad blunt toy sword, segment (0,0,.08) to (0,0,1.04) |

The boss rear body is behind its reachable cutting core. The throwing ring is behind the locked core in +Z, while the core becomes bright and legible when the shield breaks. Keep shader visuals separate from hit-test markers. The exit has no Samurai-owned duplicate throw target.

## Runtime state mapping

| State | Show | Hide |
| --- | --- | --- |
| Shielded / timeout reset | CoopGuardianShieldIntact, CoopGuardianWeakLocked | CoopGuardianShieldBroken, CoopGuardianWeakExposed, CoopGuardianWeakCut |
| Shield broken | CoopGuardianShieldBroken, CoopGuardianWeakExposed | CoopGuardianShieldIntact, CoopGuardianWeakLocked, CoopGuardianWeakCut |
| Successful cut | CoopGuardianShieldBroken, CoopGuardianWeakCut | CoopGuardianShieldIntact, CoopGuardianWeakLocked, CoopGuardianWeakExposed |
| Pattern1 | CoopGuardianRolesRound1 | CoopGuardianRolesRound2 |
| Pattern2 | CoopGuardianRolesRound2 | CoopGuardianRolesRound1 |
| Exit locked | CoopExitClosed | CoopExitOpen, CoopExitSuccess |
| Exit open | CoopExitOpen, CoopExitSuccess | CoopExitClosed |

CoopGuardianBody and CoopExitFrame remain visible. Round1 sign left is cyan friend-throw pictogram and right is yellow sword. Round2 reverses actions. The role colours denote the two slots, with initial thrower assignment reflected by code. SetText on CoopGuardianInstruction communicates current actions, retry or role exchange. CoopExitInstruction is a separate text renderer.

All state geometry roots have local position zero with geometry authored in zone coordinates. Visibility is the state-control API. Do not move a visual root to the gameplay target centre again.

## Changed files

- Tools/CoopAdventure/SamuraiArt/build_samurai_adventure.py
- Tools/CoopAdventure/SamuraiArt/CoopSamuraiArtVerify.cs
- Assets/Editor/CoopAdventure/SamuraiArt/CoopBossArt.cs
- Assets/Port/CoopAdventure/Art/SamuraiArt/*.obj, SamuraiArtLayout.json and generated mesh/material/prefab assets
- Reports/CoopAdventure/SamuraiArt/STATUS.md and Captures/

Source reuses the established Model primitive/export helpers from Tools/build_samurai_roof.py. Unity uses PortArt.BakeDirectionalShade and GorillaTag/UberShader. Materials are baked into mesh vertex colors and combined per state for a single renderer and shared material.

## Verification

Blender generation command from GorillaTagPort PowerShell

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/CoopAdventure/SamuraiArt/build_samurai_adventure.py
```

For isolated Unity verification, copy the owned Art/SamuraiArt and Editor/CoopAdventure/SamuraiArt directories plus Tools/CoopAdventure/SamuraiArt/CoopSamuraiArtVerify.cs into a Unity 6000.1.9f1 project containing the SDK, PortArt and existing dependencies. Set COOP_SAMURAI_REPORT to the absolute capture output and run

```powershell
& 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe' -batchmode -quit -projectPath '<verification project>' -executeMethod CoopSamuraiArtVerify.Run -logFile '<report>/unity-verify.log'
```

The checker runs Apply twice, preserves synthetic code marker/collider signatures, checks active state-object lookup and vertex colors, checks core placement and captures shielded/exposed/role-swap/exit closed/open states at eye height1.62m.

## Remaining work

- Campaign code must call ApplyExit, apply the two swords and map authoritative states to the named renderers.
- Integrated SDK Validation, Android/Windows campaign export and runtime friend/sword alignment follow the final map assembly.
- Quest two-headset readability, role exchange, arrival and frame performance require devices.
- User has requested distribution to the dedicated code/art chats and approved reporting to the coordinator. No mod.io upload is part of this art task.
