# Cart 2.1.0-bot-qa

로컬 QA 패키지 준비 완료. 1인+연습 봇 또는 실제 2인 협동이며 maxPlayers=2, CUSTOM 모드다.

ZIP은 C:/Users/USER/Single/GorillaTagPort/Exports/Cart-2.1.0-bot-qa/CartPort.zip, 715,192 bytes다. SHA-256은 `e0705038272decdc667c84149ed0c7b5a711dcbbbf6bbb6679b5a7e93879cb89`, CUSTOM 원문 SHA-256은 `5763044e2a40266fe9a5720c90c917dc6eaedf909dbb48ca8dec2c0d36da309f`다.

## 플레이

초록 입구에 들어가면 실제 사람이 1명인 상태가 약 1.5초 유지된 뒤 연습 동료가 합류한다. 자기 READY판을 손으로 쳐 준비한다. 사람은 첫째·셋째 구간 주행, 둘째 구간 전방 스위치 개방을 직접 한다. 봇은 상대 역할만 수행하며 사람의 준비·이동·스위치·재시작을 기다린다. 추적이 없으면 봇 동작을 멈춘다.

주행자는 열린 게이트로 화물을 운반하고 개방자는 측면 통로의 FRONT SWITCH를 쳐 길을 연다. 구간마다 역할이 바뀌며 마지막에는 주행자 결승과 개방자 측면 도크 도착이 모두 필요하다. 완료 후 사람의 REPLAY판 접촉을 기다려 함께 재시작한다. 실제 두 번째 사람이 들어오면 봇은 즉시 철수하고 현재 공동 체크포인트부터 손 샘플과 준비를 초기화한다. 한 명으로 돌아오면 체크포인트에서 봇이 다시 합류한다.

봇은 표시된 경로를 따르는 연습 actor다. 공식 보드 탑승·원격 조향을 조작하는 SDK API를 만들지 않았다. SDK Players/PortNet 회원/권한/네트워크 송신자는 실제 사람만 포함한다. 봇은 게임 내부 참가자·판정 계층에서만 동작한다.

## 검증과 재생성

총괄 SDK 슬롯을 받은 뒤 Tools/CartDownhill/build_bot.ps1을 실행한다. CartCoopVerify와 전용 TempCartCoopSDK를 재사용하며 기존 2.0 ZIP은 보존한다. 합성은 HandHit → MultiplayerCommon → CompanionCommon → CartBot/CartBot.txt다.

최종 ZIP에 check_bot_release.py와 Tools/QA/audit_companion_markers.py를 실행했다. 정확한 원문·CRC·정원2·CUSTOM·두 실제 UnityFS·협동 객체·신규 1인/봇 안내·네 봇 마커 양수 스케일/초기 가림/충돌0·내장폰트/atlas·characterSize .42·깊이 셰이더를 통과했다. package-audit.json과 companion-audit.json에 결과가 있다.

CART_BOT_PACKAGE 환경변수를 최종 ZIP 절대 경로로 지정한 test_cart_bot.py의 실제 추출 코드 입력 테스트 4개가 통과했다. 1인 전구간/교대/replay, 정지·추적 소실, 실제 2인 입퇴장, 권한자 이탈 후 봇/새 낮은 ID 파트너 복귀, 기존 정상 2인 및 중복·지연 회귀를 포함한다. packaged-cart-coop.luau는 공식 Luau 컴파일 exit0이다.

SDK Validation 메시지0, Export/별도 보고서 판독 Unity exit0이다. Windows와 Android의 개별 저장 native-build-report JSON은 Succeeded/errors0/warnings0이다. 원시 로그의 Build Finished Failure 표기는 그대로 보존했으며 각 SDK 빌드 호출 반환 후의 정확한 보고서와 실제 번들 감사를 판독 근거로 삼았다. release-manifest.json에 범위와 근거를 기록했다.

Quest 실기기와 외부 업로드는 미실시다. 봇 연습은 실제 두 헤드셋의 네트워크 지연·보드 조작감·양안 시인성·성능 검증을 대체하지 않는다.
