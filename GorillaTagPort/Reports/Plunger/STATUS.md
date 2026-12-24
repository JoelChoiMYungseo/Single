# Plunger 2인 협동 작업

## 봇판 FINAL 인계

2.1.0-bot-qa 로컬 패키지 준비 완료. 총괄 배정 슬롯에서 최신 CompanionCommon/CompanionMarkers(.42)/봇 안내를 동기화하고 Unity6000.1.9f1 SDK Validation 0메시지, Windows/Android export exit0을 확인했다. 자기 Unity는 종료했다.

- ZIP — C:/Users/USER/Single/GorillaTagPort/Exports/Plunger-2.1.0-bot-qa/PlungerPort.zip, 231808B.
- SHA256 — 726d573e3ba07ec1c3e54bf8199beb49aba55ba5361870abc09e6e3cdd35a670.
- 정확 CUSTOM 원문 SHA256 — 48a772c6ab22700f8ed70804b39cdf3bc0ce1a72b3eb35c4b5e3afcbcb2a2bf2.
- 최종 ZIP 추출 코드 입력 8테스트 및 공식 Luau PASS. 기존 사람 2인 회귀와 한 사람의 양 역할·3구간·replay·정지/추적 소실·실제 사람↔봇·권한자 이탈복귀를 포함한다.
- 양 번들 정확 원문/maxPlayers2/CUSTOM7/새 안내/필수 객체 및 4 동료 marker 초기 hidden/collider0/positive/font/depth/실atlas/characterSize.42 감사를 통과했다. 두 native 플랫폼 보고서는 result1/errors0/warnings0 및 공개 API Succeeded다. SDK 로그 표기 차이는 README/감사 JSON에 기록했다.
- 근거 — 새 출력 폴더 README.md/package-audit.json/companion-marker-audit.json/release-manifest.json/packaged-input-tests.txt/luau-compile.txt/양 native report. bot-sdk-export.log에 SDK 실행 기록이 있다.
- 실제 Quest 두 대 검증과 외부 업로드는 미실시다. 기존 협동 ZIP은 보존했고 공통 Net·아트 Apply·다른 게임 소스를 수정하지 않았다. 아래 READY_REPORT는 이번 최종 실행 전 기록이다.

## 동료 봇 실행 준비

2.1.0-bot-qa 소스·입력 검증 및 전용 빌더/감사기 준비 완료. **READY_REPORT**, Unity/SDK/Export는 총괄 슬롯 대기이며 새 ZIP의 release-ready를 주장하지 않는다. 기존 2.0.0 ZIP은 보존한다.

- 새 소유 파일은 Assets/Port/PlungerBot/PlungerBot.txt, BotAdapter.txt, Assets/Editor/PlungerBot/PlungerBotRelease.cs, Tools/PlungerLaunch/prepare_bot.py·build_bot.ps1·check_bot_release.py, Tests/test_plunger_bot.py다.
- SoloCompanion은 게임 참가자 조회에만 연결한다. SDK Players/PortNet 회원·권한·이벤트 송신자로 추가하지 않는다. 봇은 안전 패드를 유지하거나 실제 측정 가능한 손 튕김·당김 샘플과 기존 input/releaseEvidence 판정을 통과해 발사하고 정박점으로 이동한다. 점수/phase 직접 변경으로 완료하지 않는다.
- 사람은 1/3구간 유지, 2구간 발사를 수행한다. 준비/복구/replay는 사람의 판 접촉을 기다린 뒤 봇이 자기 판을 실제 손 위치로 쓸어 확인한다. 실제 두 사람 전환 시 체크포인트/샘플/래치를 초기화한다.
- `python GorillaTagPort/Tests/test_plunger_bot.py` 7종 PASS. 한 사람 입력만으로 3구간·양역할·replay, 정지 인간/추적 소실 완료 금지, 실제2인↔봇 전환, 권한자 이탈/복귀, 기존2인 성공·복구·중복/유실/지연 회귀를 포함한다. Reports/Plunger/bot-tests.txt에 결과가 있다. bot-composed.luau 공식 Luau 컴파일 exit0.
- 전용 빌드는 기존 자기 프로젝트 PlungerCoopVerify/TempPlungerCoopSDK/ADB5074를 재사용하고 Exports/Plunger-2.1.0-bot-qa/PlungerPort.zip으로 출력한다. maxPlayers2 유지. `build_bot.ps1`은 두 root 공통 파일을 동기화하고 CompanionMarkers.Build를 호출한다. 공통 파일은 수정하지 않았다.
- 재생성은 prepare_bot.py → 입력 테스트/컴파일 → 총괄 슬롯 승인 후 build_bot.ps1 → check_bot_release.py 순서다. SDK·번들·최종 추출 코드 재시험 및 Quest 실기기는 아직 대기다.

## 최종 인계 — 2026-12-10

**로컬 패키지 준비 완료 · release-ready**. 버전 2.0.0-coop-qa, maxPlayers=2의 독립 역할분담 협동이다. 실 Quest 두 대 플레이는 미검증이며 외부 업로드는 총괄 담당이다.

- ZIP 절대경로 — C:/Users/USER/Single/GorillaTagPort/Exports/Plunger-2.0.0-coop-qa/PlungerPort.zip
- 크기 — 220,155바이트.
- SHA-256 — 5a192f7f75b4d4545edff66258ffb503e34ae1e443702b964de0d6324b8e83a9.
- 정확한 CUSTOM 원문 SHA-256 — b66ed2609f10dd3c2c67d78a4c7dc25f494fb86e254e663f31447c50f8df3753.
- 실제 2VM — 최종 ZIP 추출 원문으로 7종 PASS. 양측 필수 기여, 세 구간·역할교대·양측 재시작, 잘못된 역할/단독 완료 차단, 유지 해제 실패·공동 복구, 중복/역순/신호 유실/이전 세대 지연 이벤트, 로비·호스트 이탈·재접속·체크포인트 보존, 낙하·추적 소실·지연 해제 만료·이벤트 예산을 확인했다. 정상 경로는 실제 SDK 모양 손·몸 입력으로 실행했고 상태 주입을 사용하지 않았다.
- SDK·번들 — Unity 6000.1.9f1 SDK Validation 메시지 0건, 전용 PlungerCoopVerify/TempPlungerCoopSDK/ADB5074 내보내기 exit0. Windows/Android 두 UnityFS 번들을 재파싱하고 BuildTarget19/13, ZIP CRC, maxPlayers2/CUSTOM7, 필수 노드, 명시적 기본 폰트·GUI/Depth Text Shader·.019 패널, 최신 아트/검증 복사본 코드 해시 일치를 확인했다.
- BuildReport — 두 플랫폼 각각 보존한 native report의 buildResult1/totalErrors0/totalWarnings0 및 공개 API Succeeded를 확인했다. Windows raw 이름 Win64/Standalone은 공개 API StandaloneWindows64·번들 BuildTarget19와 대조했다. SDK 로그에는 Build Finished/Failure가 두 번 남으며, 이 표기 차이를 감사 JSON과 README에 그대로 보존했다.
- 아트 — 실제 BuildScene과 동결 PlungerLaunchArt.Apply → PlungerCoopArt.Apply, HUD offset(0,1.05,2.5), .019 라벨과 깊이 재질을 합류했다. 원본/검증 복사본과 모델·생성 에셋 동기화 근거를 source-art-sync.json/input-art-sync.json/generated-art-hashes.json에 저장했다. 그래픽의 11캡처와 계약 검사는 ArtCoop에 있다.
- 최종 근거 — Exports/Plunger-2.0.0-coop-qa/README.md, package-audit.json, release-manifest.json, packaged-two-vm-tests.txt, luau-compile.txt, native-StandaloneWindows64.buildreport/native-Android.buildreport. 재생성은 Tools/PlungerLaunch/build_coop.ps1, 감사는 Tools/PlungerLaunch/check_coop_release.py다.
- 중단 복구 — 초기 cold import는 무관한 공식 맵 UV unwrap에 정체했다. 소유 PID와 직접 자식만 확인해 중지하고 cold Library를 전용 폴더에 백업한 뒤 같은 게임의 종료된 검증 프로젝트 Library 캐시를 재사용했다. 총괄이 이어 실행한 최종 export exit0과 산출물로 감사를 마쳤다. 코드 담당은 플랫폼 명칭 검사만 정확히 보완했고 게임 소스·아트를 재작성하지 않았다.
- 남은 범위 — 실제 Quest 두 대의 조작감·네트워크 자세 허용치·양안 HUD/프레임 성능 확인과 총괄의 외부 배포.

## 아트 인계 — 2026-12-09

실제 협동 빌더 PlungerCoopRelease.BuildScene과 최신 아트 API 두 개를 Unity 6000.1.9f1에서 검증해 exit 0을 확인했다. 안전패드·정박점·역할교대·대기/복구 안내, 기본 폰트와 깊이 재질, 36자×3줄 상태판, 패널 문구 폭, 눈높이 소켓 조준선, 기존 Transform·Collider 보존을 통과했다. 아트 소스와 생성 에셋을 동결해 코드 담당에게 인계했고 아트 Unity는 종료했다. [ART_REVIEW](ART_REVIEW.md)와 [해시·검증 기록](ArtCoop/source-hashes.json)에 최종 API·11개 캡처·검증 범위를 기록했다. 최종 SDK/ZIP과 Quest 두 대 확인은 코드 통합 결과에 따라 갱신한다.

## 현재 방향 — 2026-12-03

2026-12-09 재개. 실제 2VM 입력 회귀 7종 PASS. 세 구간의 양측 필수 기여·역할교대·양쪽 패널 재시작, 한 명 대기/잘못된 역할 차단, 유지 해제 실패·양측 복구, 중복/역순/우선 신호 유실/이전 라운드 지연 이벤트, 로비·호스트 이탈과 재접속·체크포인트 보존, 낙하·이벤트 예산, 실제 해제 샘플 만료와 손 추적 소실을 확인했다. 정상 성공 경로는 SDK 손/몸 입력만 움직였고 게임 상태를 주입하지 않았다.

회귀에서 찾은 문제를 수정했다. 숫자 소켓 ID의 객체명 변환을 정수로 고정했고, 실행 중단 후 복귀는 네트워크 권한 상태를 재동기화한다. 발사 검증은 정지한 손을 새 해제로 해석하지 않도록 실제 당기는 거리 증가 샘플을 요구한다. HUD y offset은 아트 권고 1.05m다. 최신 아트의 .019 패널 라벨을 합류하며, 현재 최종 SDK/ZIP 감사 전이므로 release-ready는 아니다.

- 현재 코드 단계 — 위 최종 인계의 협동 소스·2VM·SDK·양 플랫폼 패키지 감사를 완료했다. 1.3.2 솔로 수정은 미완성 검증 기록으로 보존하고 이번 릴리스에서 제외한다.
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

### 봇판 마지막 안내 보완

전용 PlungerBotRelease에서 입구·상태판·고정 복구/출구를 SOLO + BOT OR TWO PLAYERS, 1.5초 합류, 역할교대, 실제 파트너 교체 및 사람 패널 안내로 갱신했다. 기존 아트 Apply는 수정하지 않았다. 런타임 첫 대기 안내도 동일 계약이며 7종 회귀/공식 Luau를 다시 통과했다. 감사기는 양 bundle의 새 안내 전체, CompanionStatus 명시적 font·depth material·characterSize .42, 몸통/양손/상태 4 renderer 초기 hidden, 양수 scale과 모든 collider 타입 부재를 확인한다. 이 bundle 검사는 SDK 슬롯 후 실제 출력물에서 실행해야 한다. READY_REPORT를 총괄에 갱신했고 Unity는 시작하지 않았다.


## Independent bot wrist fix

Human wrist down/back failed before the fix with an actual quaternion rotation mock. BotAdapter and generated source now use Quat.fromDirection(Vec3.new(0,0,1)). New regression plus seven existing tests and all eight tests on the final ZIP source passed. SDK re-export exit0, exact code, both bundles, companion markers and native reports passed. Before/after evidence is Reports/Plunger/bot-wrist-before.txt and bot-wrist-after.txt. Quest hardware remains unverified.
