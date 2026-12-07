# Cart 멀티플레이 작업

2026-11-19. 게임 전용 구현·독립 다중 VM·Unity 6000.1.9f1 SDK 검증을 마쳤다. Quest 두 대 플레이와 통합 ZIP/배포는 남아 있다.

## 구현 결과

2~4인 경쟁 다운힐이다. 초록 입구로 참가하고 배정 슬롯에서 보드를 가져온 뒤 눈에 보이는 자기 슬롯의 준비판을 손으로 쳐서 준비한다. 2명 이상 전원 준비 시 5초 카운트다운으로 시작한다. 네 출발점은 같은 z=6 선상 1.4m 간격이며, 네 공식 지급기는 2×2로 최소 2.8m 떨어져 있다. 권한자가 SDK Players 몸 위치로 각 참가자의 1→2→3 게이트, 90/65/45초 제한, 결승 순위를 판정한다. 같은 SDK 샘플의 동시 결승은 슬롯 순서로 판정한다. 낙하/퇴장은 DNF이며 중도 입장은 다음 경기까지 관전한다. 결과 후 입구로 돌아가면 다음 단계가 시작된다.

몸 위치만 끊긴 SDK 방 참가자는 퇴장으로 처리하지 않는다. 손 추적 끊김·프레임 간격·시작/게이트/완주/시간 초과·입퇴장·권한 변경·중복/지연/이전 round 패킷을 로그로 남긴다. 참가 의도는 .6초 간격으로 재시도한다.

## 변경 파일

- Assets/Port/CartRun.txt — TrialCommon을 대체하는 전용 PortNet lifecycle.
- Assets/Editor/CartPortBuilder.cs — 네 출발 슬롯/공식 지급기/가시적 준비판, 준비 안내와 멀티플레이 조합 연결.
- Assets/Scenes/CartPort.unity, Assets/Port/CartRun.asset — 최종 통합 소스로 Unity에서 생성한 실제 씬/TextAsset 반영.
- Tests/test_cart_multiplayer.py — 실제 PortNet과 canonical check_exports.compose를 쓰는 독립 2~4 Lua VM 시험.
- Tools/CartDownhill/CartMultiplayerVerify.cs — 전용 복사본의 빌더/충돌 proxy/아트/SDK 검증 진입점.
- PORTING_STRATEGY.md, PORT_LOG.md — Cart 상태와 검증/제약 기록.

Blender 아트 모델과 기존 Exports/1.3.1-qa는 유지한다. 다른 게임과 공통 모듈은 직접 수정하지 않았다.

## 공통 API와 직렬화

총괄의 MultiplayerSources.json 및 ReadLuau를 그대로 사용한다. HandHit → build 1.4.0-mp-qa → MultiplayerCommon → CartRun이며 TrialCommon은 제외한다. maxPlayers=4는 총괄 PortBatchExporter에서 설정한다. net:tick/onEvent/input/publish/newRound/signal 및 sparse onSnapshot 계약을 따른다.

첫 참가 승인에서 net:newRound()로 첫 경기 generation을 시작한다. 태그는 SingleCartNet이다. snapshot key1은 phase/level/remaining, key2는 game revision, key11~14는 참가자 ID와 Vec3(gate,status,rank), Vec3(ready,finish,0)다. 퇴장한 참가자의 ID도 숫자로 보존하므로 live Player 제한으로 DNF snapshot이 막히지 않는다. 상태 0/1/2/3/4/5는 준비/주행/완주/시간초과/퇴장/이탈이다. 최대 6행과 begin/commit이므로 4인 전체 snapshot은 약 .6초 이상의 송신 시간을 쓴다.

카운트다운/START/결과는 phase priority signal을 사용한다. signal과 snapshot 양쪽의 revision으로 오래된 snapshot의 역전을 막으며 START는 기존 참가자 상태0→1도 함께 적용한다. 우선 신호 유실 시 다음 full snapshot으로 회복한다. 권한 인수는 공통 모듈의 마지막 복구 상태를 재사용하며 미전송 진행의 rollback 가능성은 계약과 같다.

## 실행한 검증과 결과

- `python GorillaTagPort/Tests/test_cart_multiplayer.py` — 6개 시나리오 PASS. 4인 순서 게이트/순위/타임아웃, 동일 샘플 tie, 이전 round 재전송, 카운트다운 퇴장, 후발 관전, host 퇴장/승계/DNF/재시작, 중복·유실·지연, 추적 끊김, sparse 행/잘못된 행, signal 뒤 과거 snapshot, 로비 2회 왕복, 무상태 낮은 ID 신규 권한 인수. SDK 위치를 사용하고 포즈 전송은 없다. 실제 HandHit swept-path로 준비판을 치며 버튼 입력만으로는 준비 상태가 바뀌지 않는 것도 확인한다. 일반 4인 경기의 모든 클라이언트가 rolling 1초 최대14이벤트 이하다. 결과는 mock-results.txt.
- Unity 6000.1.9f1 `-batchmode -force-d3d11 -executeMethod CartMultiplayerVerify.Run -quit` — 실제 공통 ReadLuau/manifest/패키저와 최신 공통·Cart 소스를 함께 복사한 전용 검증 프로젝트에서 PASS. SDK Validation 메시지 0건, 4개 출발점 반경 .35m 몸 proxy의 map collider 비접촉/바닥 지지/동일 출발 z, 4개 지급기의 공식 영역 포함과 anchor 간격, Blender9메시·아트 collider0 확인. 검증 프로젝트는 C:/Users/USER/AppData/Local/Temp/CartDownhill-ArtVerify. 결과는 sdk-validation.txt 및 unity-validation.log.
- Unity TextAsset의 실제 .text를 파일로 출력해 `Tests/check_exports.py`의 `compose('Cart')`와 정확히 비교 — PASS. YAML 재해석은 whitespace를 바꿀 수 있어 최종 비교에는 Unity가 직접 출력한 원문을 사용했다. 결과는 composition-verification.txt와 composed-cart.luau.
- `.codex/luau-runtime-check/luau-compile.exe GorillaTagPort/Reports/Cart/composed-cart.luau --binary` — exit0. 최종 원문 SHA256은 composition-verification.txt에 기록한다.
- 최종 검증 공통/원문 SHA256은 composition-verification.txt에 기록한다.
- Unity Android SDK의 `platform-tools/adb.exe devices` — 연결 장치 없음. Quest 두 대 실기기 검증을 수행하지 못했다.

## 남은 문제와 총괄 합류

1. 총괄이 통합 ZIP을 생성·검증·배포한다. 기존 test_trials.py의 Cart 로컬 lifecycle 검사는 test_cart_multiplayer.py로 대체해야 한다. 이 공통 테스트 파일은 총괄이 다른 게임 전환과 함께 처리한다.
2. Quest 두 대에서 실제 SDK 대체 보드 지급/집기와 중복 지급, 슬롯의 팔·보드 상호 충돌, 카운트다운 수신 지연, 주행 중 게이트 판정·순위·권한 변경·성능을 확인한다. 위 충돌 검사는 placeholder/몸 proxy이며 실제 SDK 보드 물리 검증은 남아 있다.
3. source 또는 공통 모듈이 추가 변경되면 동일 검증을 다시 실행하고 generated asset도 동기화한다.

사용자 승인된 총괄 채팅 01a17bb2-fec7-7d70-a4dd-6de38eaa65ea에 이 상태와 경로를 보고한다.

2026-11-19 최종 보완. 공통54301F...는 round>0에서 복구 donation을 생성한다. 첫 경기 generation을 명시해 낮은 ID 신규 입장 복구가 다시 통과했다. 준비 UX는 가시적 CartReady_1~4 및 HIT READY PANEL로 변경했다. 최신 공통의 다중 VM 6시나리오는 PASS이며 최종 준비판 포함 SDK/생성씬 재동기화 결과를 확인 중이다.

## 2026-11-27 독립 수정판 재개

현재 단계는 소스 구현 중이다. 배포 1.3.1-qa CartPort.zip의 maxPlayers=1과 SHA256 a4d9bb5c88e7cf556859c0fbb1085b4d960047cb81cf4955674c55e2b78d4540을 확인했다. 기존 멀티 CartRun/CartPortBuilder/공통 모듈은 보존하며 1인 공식 호버보드 3게이트/90·65·45초 루프를 CartSolo 전용 소스와 빌더에서 보완한다. 출력은 Exports/Cart-1.3.2-qa, 검증은 CartSoloVerify와 전용 TempCartSoloSDK다. 그래픽 담당에게 ApplySolo 진입점·가시적 START/성공 패널·3개 상태판 계약을 전달했다. 아직 release-ready가 아니다.

## 2026-12-03 그래픽 기준 정정

사용자의 최우선 목표는 각 독립 맵의 2인 역할분담 협동이다. 이전 1.3.2 솔로 안내 소스 CartSoloArt.cs와 CartSoloArtVerify.cs는 저장된 중간 작업이며 현재 릴리스·Export 대상에서 제외한다. 2~4인 경주·개인 순위의 UI도 협동판 적용 대상에서 제외한다.

Cart 그래픽 담당은 기존 Blender 협곡·정비소·3개 게이트를 재사용하고 별도 CartCoopArt API에서 두 역할, 자기/파트너 할 일, 공동 체크포인트, 구간 교대, 파트너 대기·이탈·복구를 표시한다. 운전/주행과 전방 경로 개방의 실제 SDK 구현 및 접촉 계약은 코드 담당이 확정한다. 공식 SDK 문서는 보드 사용 영역·지급기 배치만 확인해 주며 공동 탑승·보드 물체 제어 API의 존재를 전제로 한 조작 안내를 만들지 않는다.

현재 Cart Unity는 실행하지 않았다. 검증 경로는 .codex/CartArtVerify, TMP/TEMP는 해당 프로젝트의 CartArtTemp로 분리한다. 그래픽 소유는 Assets/Port/CartDownhill/Editor/CartCoopArt.cs, 전용 생성 재료·시각 메시·검증 도구, Reports/Cart/ART_REVIEW.md·ART_STATUS.md다. 코드 확정 뒤 실제 아트 적용·ASCII 3줄×36자·정면·양수 스케일·눈높이·접촉 marker/collider 전후 보존을 검사한다. 최종 SDK Export와 버전 표시는 코드 담당과 통일한다.

## 2026-12-03 방향 정정과 구현 계약

목표는 Cart 독립 2인 역할분담 협동이다. 이전 CartSolo 1.3.2 및 2~4인 경주 소스는 보존하되 이번 릴리스에서 제외한다. 실제 SDK에는 보드 소유/탑승/조향/물리 화물 부착의 Luau API가 없어 공동탑승 물리 카트는 구현 전제로 쓰지 않는다. 공식 보드의 주행 담당과 별도 전방 보행로의 경로 개방 담당이 공동 화물을 3개 게이트로 운반한다. 파트너만 전방 스위치를 손으로 열 수 있고 주행 담당만 순서 게이트를 통과할 수 있다. 각 공동 체크포인트마다 역할을 교대한다. 둘 중 이탈/시간초과/낙하 시 구간 진행을 폐기하고 공동 체크포인트로 함께 복구한다. 한 명으로는 완료할 수 없다.

소유 경로는 Assets/Port/CartCoop, Assets/Editor/CartCoop, Tests/test_cart_coop.py, Tools/CartDownhill/build_coop.ps1 및 check_coop_release.py, CartCoopVerify, Exports/Cart-2.0.0-coop-qa다. MultiplayerCommon은 읽어서 조합하며 수정하지 않는다. 두 독립 Lua VM 실제 손/몸 입력으로 전체 루프·기여 차단·교대·실패·이탈/재입장·권한 이양·중복/지연·재시작을 검사한다. 최종 Luau/SDK/양 플랫폼번들/폰트/아트 감사를 마친 ZIP만 인계하고 Quest 두 대는 별도 상태로 남긴다. 현재 구현 시작 단계이며 release-ready가 아니다.
