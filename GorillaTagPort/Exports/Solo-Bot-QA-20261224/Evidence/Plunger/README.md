# Plunger Launch 2.1.0-bot-qa

**FINAL · 로컬 패키지 준비 완료**. maxPlayers=2를 유지하며, 실제 한 사람이면 약 1.5초 뒤 연습 동료 봇이 상대 역할을 수행한다. 실제 두 번째 사람이 들어오면 봇이 철수하고 공동 체크포인트에서 두 사람으로 복구한다.

- ZIP은 C:/Users/USER/Single/GorillaTagPort/Exports/Plunger-2.1.0-bot-qa/PlungerPort.zip, 231,808바이트다.
- SHA-256은 726d573e3ba07ec1c3e54bf8199beb49aba55ba5361870abc09e6e3cdd35a670다.
- CUSTOM 원문 SHA-256은 48a772c6ab22700f8ed70804b39cdf3bc0ce1a72b3eb35c4b5e3afcbcb2a2bf2다.

## 혼자 플레이

표시된 시작 구역으로 들어간다. 1·3구간에서 사람은 파란 패드에 오른손을 유지한다. 봇이 소켓에 손을 튕겨 흡착하고 당겨 발사한 뒤 초록 정박점에 도착하면 사람이 합류한다. 2구간은 봇이 안전 패드를 유지한다. 사람은 표시된 소켓에 오른손을 튕겨 흡착하고 27cm 초과로 당겨 발사한 다음 초록 정박점으로 간다. 봇까지 합류해야 공동 구간이 완료된다.

사람이 가만히 있거나 손 추적이 소실되면 봇 혼자 완료하지 않는다. 실패·복구·최종 재시작은 사람의 보이는 번호 패널 쓸기 입력이 필요하다. 봇은 그 뒤 자기 패널을 확인한다. 실제 파트너와 봇이 교체될 때는 현재 체크포인트의 손 샘플과 흡착을 초기화한다. SDK Players와 PortNet 회원에는 가상 동료를 추가하지 않는다.

## 완료 근거

- 최종 ZIP 추출 코드의 입력 테스트 8종 PASS. 한 사람의 실제 SDK 모양 손·몸 입력만으로 세 구간 양 역할과 재시작, 정지/추적 소실 시 완료 금지, 실제 2인↔봇 교체, 권한자 이탈·복귀 및 기존 2인 성공·실패복구·중복/유실/지연 회귀를 포함한다. packaged-input-tests.txt에 저장했다.
- 추출 원문 공식 Luau 컴파일 PASS. 원문·버전·CUSTOM7·maxPlayers2·CRC·양 플랫폼 실제 UnityFS·필수 객체·새 솔로 안내를 package-audit.json으로 대조했다.
- Unity 6000.1.9f1 SDK Validation 메시지 0건, Windows/Android 내보내기 exit0. 두 native BuildReport는 각각 buildResult1/errors0/warnings0, 공개 API는 Succeeded다. SDK 콘솔 Failure 표기와 native Win64/공개 StandaloneWindows64 명칭 차이는 감사 기록에 보존했다.
- companion-marker-audit.json은 양 번들 몸통/양손/상태판 4개 초기 renderer hidden, collider0, 양수 scale, 명시적 font, characterSize .42, 실제 glyph atlas, GUI/Depth Text Shader의 LEqual/ZWrite off 및 번들 TextAsset과 package.json 원문 일치를 검증한다.
- 기존 아트는 새 빌더에서 호출하고 봇판 입구·복구·출구 안내만 최종 override했다. 기존 2.0.0 협동 ZIP은 보존했다.

## 재생성

Tools/PlungerLaunch/prepare_bot.py로 고정 협동판과 BotAdapter.txt를 합성한다. Tests/test_plunger_bot.py와 공식 컴파일 후, 배정된 Unity 슬롯에서 Tools/PlungerLaunch/build_bot.ps1을 실행한다. PlungerCoopVerify/TempPlungerCoopSDK와 ADB5074를 사용한다. check_bot_release.py 및 Tools/QA/audit_companion_markers.py로 새 출력물을 감사한다. PLUNGER_COOP_SOURCE를 추출 luau 경로로 설정하면 최종 ZIP 코드로 입력 검증을 실행한다.

봇 연습과 모킹은 실제 Quest 두 대의 네트워크 지연·양안 가독성·성능 검증을 대체하지 않는다. 실기기 검증과 외부 업로드는 별도이며 업로드·컬렉션·Git은 총괄 담당이다.


## Independent bot wrist fix

Human wrist down/back failed before the fix with an actual quaternion rotation mock. BotAdapter and generated source now use Quat.fromDirection(Vec3.new(0,0,1)). New regression plus seven existing tests and all eight tests on the final ZIP source passed. SDK re-export exit0, exact code, both bundles, companion markers and native reports passed. Before/after evidence is Reports/Plunger/bot-wrist-before.txt and bot-wrist-after.txt. Quest hardware remains unverified.
