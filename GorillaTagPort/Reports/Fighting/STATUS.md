# Fighting 독립판 1.3.2-qa 진행

2026-11-27 코드 작업 착수. 기존 1.4 멀티 작업은 FightingRun/FightingDuel과 11월19일 기록으로 보존한다. 현재 릴리스 작업은 실제 1.3.1-qa 배포 ZIP의 1인 더미훈련을 기준으로 분리한다.

- 기준 ZIP — Exports/1.3.1-qa/FightingPort.zip. maxPlayers1, CUSTOM7, SHA256 b2659d9494dc095ac49bb540a3fb64e6ee5a1933fb5009867eebe24d1062d904.
- 코드 소유 — Assets/Port/FightingSolo/FightingSolo.txt, Assets/Editor/FightingSolo/FightingSoloRelease.cs, Tests/test_fighting_solo.py, Tools/FightingTraining의 전용 빌드/감사.
- 검증 경로 — FightingSoloVerify, TempFightingSoloSDK, Exports/Fighting-1.3.2-qa. 다른 맵/캠페인/기존 멀티 소스는 변경하지 않는다.
- 다음 행동 — 실제 배포 규칙의 3단계 훈련을 튜토리얼/거절/추적/정체/복구 로그와 함께 분리하고 실제 손 입력 mock으로 검증한다. 그래픽 담당과 HUD3줄36자/입구/결과 손판 계약을 공유했다.
- 현재 상태 — 구현 진행 중. 신규 SDK/번들/Quest 검증 미실행.

## 2026-12-03 협동 방향 정정 · 그래픽

사용자 정정으로 Fighting의 최종 목표는 두 명이 방어·패링과 카운터 타격을 나누는 공동 더미전이다. 1.3.2 솔로 가이드 작업은 보존하며 현재 릴리스 아트에서 제외한다. 현재 구현·검증 계획은 ART_REVIEW.md와 Art/STATUS.md에 기록했다. 코드의 확정 접촉계약을 받은 뒤 협동 역할·교대·대기·복구 표식을 적용한다.

## 2026-12-03 방향 정정

사용자 최우선 목표는 두 사람이 역할을 나누는 협동이다. 1.3.2 solo와 기존 PvP 소스는 보존하며 이번 릴리스에서 제외한다. 새 버전은 1.5.0-coop-qa, maxPlayers2, 독립 FightingPort 맵이다.

- 기준 기술 — 공식 SDK Players 손/몸 위치, 기존 MultiplayerCommon의 권한자/숫자ID/snapshot/우선 신호. 공통 모듈 수정 없음.
- 실제 루프 — 한 명이 고단/중단 예고를 보고 양손 방어 또는 실제 손 전진 패링으로 보스를 경직시킨다. 파트너만 열린 약점을 빠른 펀치로 타격할 수 있다. 타격 후 두 역할을 바꾼다. 3번 협동 카운터마다 공동 체크포인트, 총3구간. 실패 또는 파트너 이탈은 현재 체크포인트로 복구한다. 재시작은 두 사람의 보이는 판 동의.
- 경로 — Assets/Port/FightingCoop/FightingCoop.txt, Assets/Editor/FightingCoop/FightingCoopRelease.cs, Tests/test_fighting_coop.py, Tools/FightingTraining/build_coop.ps1 및 check_coop_release.py. FightingCoopVerify/TempFightingCoopSDK, Exports/Fighting-1.5.0-coop-qa.
- 검증 — 정상 성공·역할교대·실패·기다림/복귀·권한이양·재시작을 실제 두 VM 손/몸 입력으로 검사. 단독 또는 강제 상태 주입 성공은 정상 플레이 근거로 사용하지 않는다. 최종 Luau/SDK/두 번들/BuildReport/폰트와 아트 검증 후 ZIP 인계. Quest 두 대는 별도.

## 2026-12-03 협동 실행 진행

실제 두 Lua VM 입력 시험 3개 통과. 정상9회 연계타격/3구간과 손판양측재플레이, 닫힌 약점/방어자의 자기카운터 거부/공동실패·재시작, 단독완료금지/추적중단/권한자이탈·재접속을 확인했다. 결과·체크포인트 화면은 파트너 이탈/추적 유실 때 지워지지 않고 양측 동의를 새로 받도록 보완했다.

FightingCoopRelease/build_coop.ps1을 작성해 첫 실제 SDK 실행. own BuildReport DTO의 uint/int 불일치 CS0266을 발견해 int로 수정했다. 첫 로그는 coop-sdk-export.log이며 최종 아트 전달 후 최신 소스로 다시 실행한다. 다른 프로젝트/프로세스/공통 파일 변경은 하지 않았다.

## 협동 아트 검증 인계 · 2026-12-03

FightingTrainingCoopArt.Apply와 Coop생성에셋 전달 완료. .codex/FightingArtVerify의 Unity6000.1.9f1 아트검사가 종료코드0으로 통과했고, 기존transform/collider 보존·폰트·정면·문자폭을 확인했다. 실제눈높이11캡처와 로그/해시는 Art/에 저장했다. 아트Unity 종료. 코드담당의1.5.0-coop-qa 최종빌드가 최신소스를 재적용한다. 상세는 ART_REVIEW.md와 Art/STATUS.md.
