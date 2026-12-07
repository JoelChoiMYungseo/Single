# Fighting 독립판 1.3.2-qa 진행

2026-11-27 코드 작업 착수. 기존 1.4 멀티 작업은 FightingRun/FightingDuel과 11월19일 기록으로 보존한다. 현재 릴리스 작업은 실제 1.3.1-qa 배포 ZIP의 1인 더미훈련을 기준으로 분리한다.

- 기준 ZIP — Exports/1.3.1-qa/FightingPort.zip. maxPlayers1, CUSTOM7, SHA256 b2659d9494dc095ac49bb540a3fb64e6ee5a1933fb5009867eebe24d1062d904.
- 코드 소유 — Assets/Port/FightingSolo/FightingSolo.txt, Assets/Editor/FightingSolo/FightingSoloRelease.cs, Tests/test_fighting_solo.py, Tools/FightingTraining의 전용 빌드/감사.
- 검증 경로 — FightingSoloVerify, TempFightingSoloSDK, Exports/Fighting-1.3.2-qa. 다른 맵/캠페인/기존 멀티 소스는 변경하지 않는다.
- 다음 행동 — 실제 배포 규칙의 3단계 훈련을 튜토리얼/거절/추적/정체/복구 로그와 함께 분리하고 실제 손 입력 mock으로 검증한다. 그래픽 담당과 HUD3줄36자/입구/결과 손판 계약을 공유했다.
- 현재 상태 — 구현 진행 중. 신규 SDK/번들/Quest 검증 미실행.
