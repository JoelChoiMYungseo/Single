# Survivor 협동 멀티플레이 상태

2026-11-19 갱신. 게임 전용 협동 구현과 실제 공통 모듈의 다중 VM 16개 검사를 통과했다. 로비 왕복과 낮은 ID 무상태 신규 권한의 복구 회귀도 PASS다. 1.4.0-mp-qa 통합 합성/설정 경로의 Unity 6000.1.9f1 SDK Validation도 메시지 0건과 종료코드 0을 확인했다. 이 게임의 코드·모킹·SDK 검증은 완료했으며 총괄의 시험 산출물 패키징과 두 Quest 실기기 확인이 남아 있다.

## 현재 동작

- 같은 맵 2~4명 협동. 권한 클라이언트가 적 8개 풀을 공유하고 SDK Players 위치로 가까운 생존 참가자를 추적한다.
- 참가자별 HP 3, 접촉당 1 피해와 1초 무적, 가까운 적 자동 공격과 처치 수에 따른 공격 간격 단축을 판정한다. 사망자는 다음 웨이브까지 관전한다. 전원 사망 또는 전원 이탈 시 공동 실패한다.
- 공동 4/6/8명 적 웨이브, 입구 패널로 다음 웨이브·최종 재시작, 실패 후 입구 재진입을 권한 요청으로 처리한다.
- 중도 참가·이탈·권한 변경·입력 추적 손실/복구·재시작을 기록한다. 손 추적이 끊긴 참가자는 복구 전까지 공격/피격/추적 대상에서 제외한다. 맵 퇴장 시 해당 VM의 상태를 비운다.
- 원자 스냅샷에 적 위치/생존 여부, 참가자 HP/공격 대기/무적 시간, 웨이브·공동 결과·시간을 담는다. 최대 8행이며 공통 제한 아래에서 전송한다. signal은 피격·처치 진동만 전달하고 HP나 결과를 변경하지 않는다.

## 변경 파일과 통합 의존성

- Assets/Port/SurvivorRun.txt — 게임 시뮬레이션, PortNet 어댑터, 독립 tick/onEvent, 표시와 진단 부트.
- Tests/test_survivor_multiplayer.py — 실제 공통 모듈 및 게임 코드를 독립 Lua VM 2~4개에서 실행하는 SDK 모킹.
- Tools/SurvivorArena/SurvivorMultiplayerVerify.cs — 기존 격리 아트 검증 프로젝트에서 합성 Luau·4명 설정·SDK Validation. 아트 씬을 재생성하지 않는다.
- Reports/Survivor/STATUS.md 및 검증 로그.
- 공통 계약 v1.1 및 복구 transaction 수정본 SHA256 3BCDC95DB0F7C23DDFA91883338623C096E62756B9B9DDA6D9D03BDC087ABE9A의 실제 PortNet.new/tick/onEvent/publish/input/newRound/signal을 재사용한다. 수신 스냅샷은 sparse key→{a,b,c}로 읽는다.
- 총괄이 MultiplayerSources.json 단일 목록으로 PortBuildCommon.ReadLuau와 Tests/check_exports.compose를 통합했다. Survivor 검증도 이 통합 조합을 직접 실행한다. Survivor의 조합은 HandHit → MultiplayerCommon → SurvivorRun이며 TrialCommon을 제외한다. 게임 파일 자체가 diagnostics/reportBoot를 설치하므로 별도 Trial 부트를 붙이지 않는다. PortBatchExporter.Configure는 통합 목록의 maxPlayers=4를 사용한다.

## 실제 검증

- python Tests/test_survivor_multiplayer.py — 2026-11-19 전체 16개 검사 PASS, 종료코드 0. Reports/Survivor/multiplayer-tests.log. 공동 처치, 4명 중도 참가, 손 추적 손실/복구, 권한 이탈, 이전 권한 지연 패킷, snapshot 유실 복구, 공동 재시작, 개별 무적과 전원 사망, 전체 타이머 직렬화, 역순 commit/row/begin과 중복의 원자성, signal 전송 중 HP 보존, 3웨이브와 replay, 10항목 payload 및 rolling 1초당 14이벤트 이하를 확인했다.
- 낮은 ID 무상태 참가 회귀 — 2026-11-18 실패했던 기존 actor2/3의 wave2 → 새 actor1 권한 인수는 2026-11-19 공통 복구 transaction 수정본으로 PASS다. 기존 웨이브·참가자·HP·타이머를 보존하고 수렴한다. 잘못된 snapshot은 게임 콜백이 false로 거부한다.
- .codex/luau-runtime-check/luau-compile.exe .codex/luau-runtime-check/SurvivorCoop.luau — 종료코드 0. HandHit·MultiplayerCommon·SurvivorRun 합성본. Reports/Survivor/luau-compile.log.
- Unity 6000.1.9f1 -batchmode -quit -force-d3d11 -projectPath C:/Users/USER/Single/.codex/SurvivorArenaVerify -executeMethod SurvivorMultiplayerVerify.Validate -logFile C:/Users/USER/Single/GorillaTagPort/Reports/Survivor/unity-sdk.log — 종료코드 0, SDK validation passed, maxPlayers=4; no SDK validation messages. 기존 SurvivorArenaArt와 Enemy_8 존재도 검사했다.
- 최종 SDK 재검증 — 위 명령을 최신 공통 0536E1FC…·게임·HandHit·MultiplayerSources.json·PortBuildCommon.cs·PortBatchExporter.cs를 함께 복사한 격리 프로젝트에서 실행했다. unity-sdk-integrated.log에 SDK validation passed, maxPlayers=4; no SDK validation messages 및 종료코드 0이 있다. 1.4.0-mp-qa build identity와 기존 아트/적 풀도 확인했다. 입력 해시는 verified-sources.json이다.

## 남은 확인과 배포

- 공통 복구 차단 항목은 2026-11-19 회귀 통과로 해소했다. 공용 빌더/manifest 합성 경로의 SDK 검증까지 통과했다. 통합 시험 ZIP 생성은 총괄 담당이다.
- 두 Quest에서 실제 공격/피격, 늦은 입장·이탈·로비 복귀·결과 공유·프레임 및 표시 지연 확인. 실기기는 아직 실행하지 않았다.
- 적 렌더링은 원자 스냅샷 갱신 간격의 영향을 받는다. 진동만 우선 사건으로 전달하며 원격 적 위치·HP·결과 반영 지연은 실기기 측정 대상이다.
- 권한 이양은 마지막 완전 스냅샷에서 이어져 그 이후 진행이 일부 되돌아갈 수 있다. SDK는 이벤트 발신자 인증 인수를 제공하지 않으므로 협동 방의 수정되지 않은 클라이언트를 전제로 한다.
- 1.3.1-qa는 기존 비공개 배포 기준이다. 새 멀티플레이 시험 ZIP/Quest Export 및 업로드는 총괄에서 진행한다.

## 변경 경과

- 기준 SDK/예제·규칙 확인 → 권한 상태 모델 → 공통 계약 v1.1 연결 → 실제 독립 VM 테스트 → 우선 진동 신호 연결 → SDK Validation.
- 초기 직렬화 테스트는 허용 범위 밖 100초 쿨다운을 인위적으로 넣어 실패했다. 테스트를 실제 게임 범위 0.8초로 수정해 통과했다.
- 2026-11-18 총괄 보고에 따라 공통 로비 term/낮은 ID 무상태 권한 인수 회귀를 추가했다. 당시 로비 PASS·낮은 ID FAIL을 재현했고, 2026-11-19 공통 복구 수정본에서 양쪽 모두 PASS로 확인했다.

2026-11-19 변경 직후 — 재개 후 낮은 ID 무상태 권한 인수 결함이 공통 담당의 복구 transaction 수정본에서 해소되었다. python Tests/test_survivor_multiplayer.py의 15개 PASS와 종료코드 0을 Reports/Survivor/multiplayer-tests.log에 저장했다. 스냅샷 의미 검증 실패 시 false를 반환하도록 게임 콜백을 수정했다. 수정본을 기존 격리 복사본으로 복사하고 Unity SDK 최종 검증을 실행 중이다. verified-sources.txt에 검증 입력 해시를 기록했다.

2026-11-19 변경 직후 — 총괄의 MultiplayerSources.json 단일 합성 목록 및 build=1.4.0-mp-qa를 반영했다. 테스트는 check_exports.compose('Survivor')의 실제 통합 합성본을 실행한다. SDK verifier도 공용 ReadLuau/PortBatchExporter.Configure를 직접 호출하도록 바꾸고 최신 공용 C#·manifest·Luau를 전용 검증 복사본에 함께 갱신했다. 통합 소스 해시는 verified-sources.json, SDK 로그는 unity-sdk-integrated.log다.

2026-11-19 변경 직후 — 총괄이 test_trials.py를 통합 suite 실행기로 교체해 기존 AST mock 추출이 실패했다. Survivor 테스트에 독립 SDK mock을 두어 이 의존성을 제거했다. 현재 공통 0536E1FC…에서 15개 PASS를 다시 저장했다. 최종 공통 수정본으로 SDK 재검증 중이다.

## 필요한 SDK 씬 변경과 두 Quest 확인

기존 Enemy_1..8, PortOrigin, SurvivorStatus, HandPanel/HandPanelLabel을 그대로 사용한다. 추가 메시·콜라이더·플레이어 리그·네트워크 컴포넌트는 필요하지 않다. 합성 SurvivorRun.asset를 MapDescriptor.CustomGamemode에 갱신하고 maxPlayers=4·CUSTOM 모드를 지정하는 기존 공용 동기화가 필요하다. main 작업 씬은 총괄의 통합 검증/내보내기 단계에서 동기화한다.

두 Quest에서는 같은 CUSTOM 방에 입장해 같은 적이 사라지고 각자의 HP가 줄어드는지, 한 명 사망 후 다른 참가자가 이어서 싸우는지, 4/6/8 웨이브 결과와 재시작이 일치하는지 확인한다. 도중 입장·로비 왕복·기존 권한자 이탈을 각각 실행하고 적/HP/웨이브 복구 및 원격 화면 지연과 프레임을 확인한다. 이 실기기 단계와 업로드는 아직 미실행이다.

2026-11-19 최종 — 게임 전용 소스 변경, 독립 2~4 VM 전체 16개 PASS, 공식 Luau 합성 컴파일 종료코드 0, 통합 ReadLuau/Configure를 통한 Unity 6000.1.9f1 SDK Validation 메시지 0건/종료코드 0. 총괄에 완료 범위와 실기기 미검증 범위를 보고한다.

2026-11-19 최종복구 추가 — 스냅샷은 참가자 숫자 ID만 직렬화해 탈퇴한 live Player 참조를 보관하지 않는다. 다만 전투 시작 전 roster가 채워지는 준비 상태가 generation0에 남을 수 있어 첫 참가 승인 시 newRound를 호출하도록 수정했다. 준비·전투·웨이브클리어·실패 상태에서 actor2 권한자가 퇴장하는 동시에 무상태 actor1이 들어와 생존 actor3의 committed snapshot을 복구하는 회귀를 추가했다. 실제 공통 모듈의 독립 VM 16개 PASS를 확인했다. 전투 중 시간은 계속 흐르므로 전달 중 snapshot의 타이머 지연은 2초 이내로 검사하며 나머지 상태는 정확히 비교한다.
