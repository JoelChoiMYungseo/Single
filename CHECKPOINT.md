# Work checkpoint — 2026-12-07

This commit preserves work in progress; it is not a release or a claim that all games have passed headset testing.

- `My project/` contains the original Unity VR prototypes, XR game hub, tutorials, and game scripts.
- `GorillaTagPort/` contains the Gorilla Tag SDK project, map builders, Luau rules, Blender sources, generated art, tests, and per-game reports.
- The current target is ten independent **two-player cooperative maps**, with complementary roles, role changes, shared checkpoints, partner recovery, and shared completion.
- Earlier solo and competitive implementations are retained as history/reference. They are not substitutes for the current cooperative release target. The combined CoopAdventure campaign remains on hold.
- Each game's `GorillaTagPort/Reports/` records implementation and verification status. Mock/VM tests, Unity/SDK checks, exported-bundle inspection, and two-headset playtests are separate forms of evidence.
- Final art integration, SDK/export checks, and actual two-headset verification are incomplete for parts of the suite. This source checkpoint does not publish or update mod.io maps.

Local verification project copies, Unity caches, downloaded reference ZIPs, Python caches, and exported ZIP packages are excluded from Git. Build scripts and release metadata remain in the source tree. Four large SDK example assets use Git LFS; run `git lfs pull` after cloning.

The files and reports are saved as they stood at this checkpoint. Historical reports can include unfinished work and raw diagnostic output; they do not certify the current suite as release-ready.
