# Plunger 2인 협동 작업

## 현재 방향 — 2026-12-03

- 현재 코드 단계 — 새 2인 전용 소스와 실제 2VM 입력 테스트 작성 중이다. 1.3.2 솔로 수정은 미완성 검증 기록으로 보존하고 이번 릴리스에서 제외한다.
- 소유 경로 — Assets/Port/PlungerCoop, Assets/Editor/PlungerCoop, Tests/test_plunger_coop.py, Tools/PlungerLaunch/build_coop.ps1·check_coop_release.py. 전용 PlungerCoopVerify/TempPlungerCoopSDK와 Exports/Plunger-2.0.0-coop-qa를 사용한다. maxPlayers=2다.
- 실제 공동 루프 — 유지자는 보이는 안전 패드에 오른손을 0.35초 유지한다. 파트너는 지정 소켓에 튕겨 흡착한 뒤 27cm 당겨 다음 정박점으로 발사한다. 발사자가 정박점에 도착할 때까지 유지해야 하며, 두 사람이 정박점에 합류하면 공동 체크포인트와 역할교대가 열린다. 단독 완료는 불가능하다.
- 복구 — 이탈·실패·권한 이양은 마지막 공동 체크포인트로 돌아가 대기한다. 두 사람이 각자의 보이는 판을 손으로 쓸어 복구한다. 최종 재시작도 양측 확인이 필요하다.
- 검증 계획 — SDK Players 손·몸 입력을 독립 2VM에서 움직여 세 구간/역할교대/대기/복구/공동재시작/중복·지연·이탈·재접속·권한이양을 검증한다. 공식 Luau, SDK6000.1.9f1, Windows/Android BuildReport·번들·폰트/표식 감사 후 ZIP을 인계한다. Quest 두 대는 별도다.

사용자 정정에 따라 독립 맵의 2인 역할분담 협동을 제작한다. 안전앵커 유지와 파트너의 당김·발사를 공동 진행 조건으로 사용하고 구간별 역할교대, 공동 체크포인트와 파트너 대기·이탈복구·재시작을 구현한다. 아래 11월 19일 개인 순위 멀티플레이 기록은 이전 구현 이력이다.

그래픽은 기존 저폴리곤 정비 터널·소켓을 기반으로 전환한다. 솔로 안내 소스를 Tools/PlungerLaunch/Archive에 보존했고 협동 계약을 코드 담당에게 요청했다. 아트 소유 경로·검증 계획·진행 상태는 [ART_REVIEW.md](ART_REVIEW.md)에 기록한다. 현재 협동 아트와 실기기 검증은 진행 전이다.

2026-11-19. 게임 전용 경쟁 규칙, 최종 공통 모듈 다중 VM 회귀, 공식 Luau 컴파일 및 Unity 6000.1.9f1 SDK 검증을 완료했다. Quest 두 대 확인과 통합 배포는 대기다.

- 채팅 ID — 01a1e74e-94e9-7c42-8080-f3cc44ecebfb
- 현재 배포 — 1.3.1-qa 비공개 활성 파일
- 멀티플레이 구현 및 검증 — 담당 채팅이 실제 확인 결과로 갱신
- 방식 — 참가자별 로컬 흡착·당기기·발사. 권한자가 SDK Players 자세와 소켓 좌표로 사용·완주를 확인하고 순위를 공유한다. AimMarker는 로컬 입력만 갱신한다.
- 변경 파일 — Assets/Port/PlungerMultiplayer.txt 및 meta, 최종 SDK에서 갱신한 PlungerRun.asset, Tests/test_plunger_multiplayer.py, Tools/PlungerLaunch/PlungerMultiplayerVerification.cs, PORTING_STRATEGY.md/PORT_LOG.md의 Plunger 기록, 이 STATUS와 Reports/Plunger 검증 로그. 기존 PlungerRun.txt는 배포 기준으로 보존하고 새 전용 규칙을 분리했다.
- 공통 API — MULTIPLAYER-CONTRACT.md v1.1, PortNet.new/tick/onEvent/input/publish/newRound/signal. HandHit → MultiplayerCommon → PlungerMultiplayer 순서이며 TrialCommon을 조합하지 않는다.
- 즉시 사건 — 발사는 로컬 즉시 반응. 검증 점수·단계·완주·순위는 signal(1, Vec3(id,stage,status), Vec3(mask,place,ack), Vec3(cooldown,revision,0))으로 우선 공유하며 같은 상태를 snapshot에 포함한다. 참가자 revision으로 오래된 snapshot의 역전을 막는다.
- 게임 상태 — 소켓 비트마스크 5비트, 단계 1~3, 진행/단계완료/완주/이탈, 순위, 입력 ACK nonce, 남은 쿨다운, 참가자 revision을 직렬화한다. 퇴장 기록에는 숫자 ID를 사용하므로 떠난 Player 참조에 의존하지 않는다.
- 실제 손 동작 검증 — 권한자가 SDK Players의 최근 3.5초 손 자세에서 전방 튕기기와 후방 당기기를 확인하고, 최근 0.8초의 해제 자세로 소켓 Raycast를 수행한다. 발사 직후 아바타가 이동해도 지연 입력을 거부하지 않도록 검증하며, 권한 변경 때 미확정 흡착과 손 이력은 취소한다. 손 이력은 자세 스트리밍 이벤트를 추가하지 않는다.
- 공통 최신 복구 대응 — 첫 경기부터 newRound()로 양수 round를 발급한다. 잘못된 sparse snapshot은 false를 반환하고 권한 복구 시 마지막 완전 snapshot만 채택한다.
- 통합 지점 — 총괄의 MultiplayerSources.json이 PlungerMultiplayer.txt를 선택하고 ReadLuau/PortBatchExporter가 1.4.0-mp-qa/maxPlayers 4로 합성한다. 이 경로를 테스트에서도 compose('Plunger')로 사용한다. 새 씬 노드는 필요 없고 CustomGamemode가 참조하는 기존 PlungerRun.asset을 새 합성으로 갱신한다. 빌더로 씬을 재생성할 경우 DressCourse 직후 PlungerLaunchArt.Apply(content) 연결이 필요하다. 공통 빌더 변경은 총괄 통합 대상이며 전용 SDK 검증은 기존 아트 씬을 유지했다.
- 실행 검증 — `python GorillaTagPort/Tests/test_plunger_multiplayer.py` PASS. 실제 공통 모듈과 2/4 독립 Lua VM을 사용한다. 로컬 발사 즉시 반응/속도 상한, 소켓 중복 점수 방지, 세 단계와 순위, 중복 이벤트·우선 신호 유실 후 snapshot 복구·revision 역전 차단, 추적 끊김, 잘못된 조준 거부, 중도입장, 퇴장과 권한 이양, 재시작, 10항목 payload·14 events/s를 확인했다.
- 공통 수정본 회귀 — 로비 왕복과 낮은 ID 무상태 늦은 입장 후 권한 인수·소켓 점수 유지 PASS. 신규 다인 방 시험은 초기 discovery/복구가 수렴하도록 9초 실행한 후 시작한다. event-before-snapshot, 중복/역순 전송과 이전 라운드 지연 이벤트를 포함한다.
- SDK 검증 — Unity 6000.1.9f1 `-batchmode -quit -projectPath C:/Users/USER/Single/PlungerArtVerify -executeMethod PlungerMultiplayerVerification.Run -logFile C:/Users/USER/Single/PlungerArtVerify/multiplayer-validation-final.log` exit 0, SDK 오류/경고 메시지 0건. 기존 Blender 아트·콜라이더, 통합 ReadLuau/PortBatchExporter, 1.4.0-mp-qa/maxPlayers4를 확인했다. sdk-validation.log/txt와 verification.json에 최종 공통·규칙·TextAsset 해시를 저장했다.
- 공식 Luau — `./.codex/luau-runtime-check/luau-compile.exe GorillaTagPort/Reports/Plunger/composed.luau` exit 0. composed.luau는 Tests/check_exports.py의 compose('Plunger')로 생성했다.
- 검증 상태 — 기존 1.3.1-qa 아트/ZIP을 검증 기준으로 사용했다. 마지막 SDK 복사본과 실제 공통 모듈 해시가 일치한다. adb-devices.txt는 연결 기기 0대다. Quest 두 대 확인과 총괄의 통합 패키징/배포는 대기다.
- 다음 행동 — 총괄이 통합 테스트 산출물을 준비한 뒤 Quest 두 대에서 아래 시험을 수행한다. 빌더 재생성 시 Blender 아트 합류 호출을 유지한다.

진행 기록 방식은 ../README.md를 따른다.

## 경기 규칙과 실기기 확인

각 참가자는 초록 입구로 들어와 같은 방의 세 단계를 진행한다. 단계마다 서로 다른 소켓 2/3/4개에서 발사한 후 출구를 통과해야 하며, 세 단계를 먼저 끝낸 순서로 순위를 준다. 다음 단계는 개인 패널을 손으로 친다. 중도 참가자는 진행 중 경기에 합류하며, 이탈자는 다음 재시작까지 DNF다. 권한자는 참가자 모두 완주/DNF 후 패널로 방 경기를 재시작한다. 출발 시각을 맞추는 카운트다운은 이번 규칙에 포함하지 않았다.

Quest 두 대에서 CUSTOM으로 입장하여 동시에 다른 소켓을 조준하고 각자의 AimMarker가 독립적인지 확인한다. 오른손 튕기기/당기기와 발사 감각, 소켓 2/3/4개 조건, 출구만 지나기 거부, 서로 다른 완료 순위, 방 재시작을 확인한다. 플레이 중 한 기기를 로비로 이동했다 복귀하고, 낮은 playerID 참가자의 뒤늦은 입장과 기존 권한자 퇴장 후 소켓 점수·단계·순위 보존을 확인한다. 로그의 TRACKING_INTERRUPTED, LAUNCH_LOCAL/ACCEPTED/REJECTED, STAGE_CLEAR, FINISH, NET_AUTHORITY_RECOVERY를 대조한다. 최근 해제 자세 검증 창은 0.8초이며 실제 Quest 네트워크에서 판정 허용치를 확인해야 한다.
