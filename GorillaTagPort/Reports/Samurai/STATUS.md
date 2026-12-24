# Samurai Bamboo 2인 협동판 — 로컬 패키지 준비 완료

2026-12-10. 독립 CUSTOM 맵, 버전 1.4.0-coop-qa, maxPlayers2. 공개 배포 전 Quest 두 대 검증은 남아 있다.

- ZIP: C:\Users\USER\Single\GorillaTagPort\Exports\Samurai-1.4.0-coop-qa\SamuraiPort.zip
- 크기: 999776 bytes
- SHA256: 2d843870adc1e6633f4ba9fd0f790bb0a60dc7d64a13d738c1166f50dc2e0564
- 최종 ZIP 추출 합성 원문 SHA256: 3d0b281b91d1ec47d7f4a772d826379f12796eeb450b0cae36b46cfc7d2d4d0e
- 동결 아트 C# SHA256: b21e4b924cca9ebba5e0feab33392a89db79d5cf0d7b18617a3669de5983bb2e

방어막 담당과 핵 담당이 서로 다른 실제 플레이어여야 처치할 수 있다. 3웨이브 사이 역할을 교대하고 각자 몸으로 강화를 선택한다. 한 명만 있으면 대기하며, 이탈/교체 시 현재 웨이브 체크포인트로 복구한다. 공동 실패·클리어·준비 원 재진입 재시작을 구현했다. 하드웨어 버튼은 필수가 아니다. 방어막 해제 중 본체만 숨겨 핵 가림을 해결했다.

최종 ZIP 추출 원문의 독립 2VM 실제 SDK 손/몸 입력 7검사가 전부 PASS다. 단독 대기, 양측 필수 기여·잘못된 역할 거절, 3웨이브/강화/교대/클리어/재시작, 이탈·추적손실·교체 복구, 공동 실패, 중복/지연/손실·저ID 복구·권한이양을 포함한다. 공식 Luau compile exit0. coop-packaged-tests.log, coop-luau-compile.log를 따른다.

Unity6000.1.9f1 SDK Validation 메시지0·Export 종료0. 실제 ZIP의 Windows/Android UnityFS 모두 정확한 합성 원문·maxPlayers2·CUSTOM7·필수 노드·내장 폰트·깊이 텍스트 재질·아트/모델·CRC 감사를 통과했다. package-audit.json은 두 플랫폼 객체/재질/폰트와 번들 bytes/hash를 기록한다.

SDK 로그의 Build Finished, Result: Failure 문자열은 보존했다. SDK 마지막 저장 BuildReport는 Android Succeeded/errors0/warnings0(native-build-report.json)이다. 같은 최종 저장 씬을 별도로 네이티브 Windows/Android 빌드하여 호출 직후 캡처한 각 보고서도 Succeeded/errors0/warnings0(native-platform-reports.json)이다. 이 독립 보고서를 SDK Windows 보고서로 주장하지 않는다. SDK 실제 ZIP 번들은 별도로 직접 검사했다.

그래픽 ART_HANDOFF.json/ART_REVIEW.md/art-width-check.json/art-verify.log에서 반복 Apply·marker/collider 보존·준비 영역·ASCII/depth/font·실측 폭5.90m/높이0.86m(한도6.05x1.30) PASS를 확인했다. art-captures의 10개 눈높이1.62m 에디터 상태 캡처에서 안내·복구·교대·핵 노출을 확인했다. 실제 Quest 촬영이나 기기 플레이로 주장하지 않는다.

재생성: Tools/SamuraiBamboo/build_coop.ps1 → -BuildReportOnly → -NativeAuditOnly → python Tools/SamuraiBamboo/finish_release.py. 전용 프로젝트 C:/Users/USER/Single/SamuraiCoopVerify, 고유 TempSamuraiCoopSDK. 출력 README의 플레이 순서를 따른다. 최종 release-manifest.json에 bytes/hash/근거가 있다.

기존 솔로·4인·보류 캠페인 작업은 보존했고 공통 Net/다른 게임 소스는 변경하지 않았다. 외부 업로드·커밋·푸시는 수행하지 않았다. 실제 Quest 두 대의 CUSTOM 동작·양안 가독성·성능 미검증이 남은 제약이며 공개 배포 준비 완료로 표시하지 않는다. SDK onEvent에는 인증된 발신자 인수가 없어 정상 협동 클라이언트 방을 전제로 한다.


## 1.5.0-bot-qa — 동료 봇 입력 검증 완료, Unity 슬롯 대기

기존1.4.0 협동 ZIP과 소스를 보존했다. 새 SamuraiBot/SamuraiBotMotion 어댑터에서 실제 한 명이1.5초 이상 머무르면 반대 역할의 로컬 연습 동료가 참여한다. 실제 두 번째 사람 입장 시 즉시 철수하고 현재 웨이브 체크포인트/손 샘플을 초기화한다. 퇴장 후 다시 봇이 참여한다. SDK Players/PortNet roster/election/RPC 발신자에 봇을 넣지 않으며 봇 모드 상태는 네트워크 publish하지 않는다.

봇은 몸·오른손 자세만 움직여 기존 attack 및 intent 판정을 거친다. phase/점수/clear를 변경하지 않는다. 사람의 준비 원 진입에 응답해 준비하며 웨이브마다 반대 역할을 수행한다. SOLO + BOT/역할/행동은 공통 충돌 없는 body/hands/status 마커로 표시한다. 손 추적 소실 시 정지한다.

Tests/test_samurai_bot.py에서 실제 한 사람 SDK 손몸 입력으로 3웨이브/양역할/강화/클리어/replay, 정지인간완료금지, 추적소실, 실제2인 입퇴장교체/체크포인트와 기존2인 회귀를 통과했다. bot-input-tests.log의10 PASS 및 공식 Luau exit0(bot-luau-compile.log). 기존 test_samurai_coop.py 7검사도 유지된다. Test의 skip_single은 봇판에서 이탈 시 봇 전환이 예상됨을 나타내며 기존판 기본 검사는 그대로다.

전용 빌더 Assets/Editor/SamuraiCoop/SamuraiBotRelease.cs, build_bot.ps1, check_bot_release.py를 준비했다. CompanionCommon→SamuraiBotMotion→SamuraiBot 합성/CompanionMarkers.Build를 포함한다. maxPlayers2 유지. 검증 프로젝트 SamuraiBotVerify, 고유 TempSamuraiBotSDK, 새 출력 Exports/Samurai-1.5.0-bot-qa/SamuraiPort.zip이다. 현재 ZIP/SDK/양번들 검사는 아직 미실행으로 로컬 패키지 완료를 주장하지 않는다. 총괄 READY_REPORT 전달 후 Unity 슬롯을 기다린다. 실제 Quest 두 대/업로드/커밋은 미실시다.


## 1.5.0-bot-qa 최종 로컬 패키지 준비 완료

{
  "version": "1.5.0-bot-qa",
  "path": "C:\\Users\\USER\\Single\\GorillaTagPort\\Exports\\Samurai-1.5.0-bot-qa\\SamuraiPort.zip",
  "bytes": 1006712,
  "sha256": "5b377cb381f20127cf33c3832f297fb729c8a344c69b061bbbc08d387291b158",
  "source_sha256": "8172a043623922e99f0a7142aca9affa19109ff590c74bd97a892819822dd110",
  "maxPlayers": 2,
  "art_sources": {
    "Assets/Editor/CompanionMarkers.cs": "5e311e29e01a790323adcef624bdd8e3988a9a05f4cdb2f110fe35d7d79daf51",
    "Assets/Port/CompanionCommon.txt": "f21eea21024a20ea407b14ae1f104fb66f44ba34600263e229311d42aa873211",
    "Assets/Editor/SamuraiArt/SamuraiCoopArt.cs": "b21e4b924cca9ebba5e0feab33392a89db79d5cf0d7b18617a3669de5983bb2e",
    "Assets/Port/SamuraiArt/CoopShield.fbx": "e90dae4944f9f5b261e0a3a8ad914fc51a718699b6cda9ea1d23708f0265936a",
    "Assets/Port/SamuraiArt/CoopCore.fbx": "dc9aeff8b928d550fbf509be00b5ca6e49c31810b3c435dd44c86e866b4a1878"
  },
  "local_package_ready": true,
  "public_release_ready": false,
  "unity": "6000.1.9f1",
  "sdk_validation": "PASS zero messages",
  "zip_crc": "PASS",
  "actual_sdk_bundles": "PASS Windows/Android exact source/2 players/bot objects/positive scale/no bot collider/font/depth/.42 text",
  "extracted_input_tests": "10 PASS one human plus bot and two-human regression",
  "official_luau_exit": 0,
  "sdk_last_persisted_report": {
    "result": "Succeeded",
    "platform": "Android",
    "totalErrors": 0,
    "totalWarnings": 0
  },
  "independent_native_reports": {
    "reports": [
      {
        "platform": "StandaloneWindows64",
        "result": "Succeeded",
        "errors": 0,
        "warnings": 0,
        "scene": "Assets/Scenes/SamuraiPort.unity",
        "bundle": "C:\\Users\\USER\\Single\\SamuraiCoopVerify\\TempSamuraiCoopSDK\\NativePlatformAudit\\StandaloneWindows64\\samurai_windows_audit",
        "source": "Independent native bundle build of the final saved cooperative scene; SDK ZIP audited separately.",
        "sha256": "8b117b1697733779716073b71054dba80b6e04f66b3ffa0f5ca7af03f64db262",
        "bytes": 1164296
      },
      {
        "platform": "Android",
        "result": "Succeeded",
        "errors": 0,
        "warnings": 0,
        "scene": "Assets/Scenes/SamuraiPort.unity",
        "bundle": "C:\\Users\\USER\\Single\\SamuraiCoopVerify\\TempSamuraiCoopSDK\\NativePlatformAudit\\Android\\samurai_android_audit",
        "source": "Independent native bundle build of the final saved cooperative scene; SDK ZIP audited separately.",
        "sha256": "b46b6588cab6c7045661447d7c7e922692ffd569cd4bf01e26308af195e1a1b8",
        "bytes": 1186008
      }
    ]
  },
  "build_report_scope": "SDK logs contain Build Finished Failure. SDK persisted last Android report is Succeeded/0/0. Separate native builds capture each platform immediately, both Succeeded/0/0; not claimed as SDK Windows report. Actual SDK ZIP bundles audited independently.",
  "quest_two_devices": "NOT TESTED",
  "external_upload": "NOT PERFORMED",
  "evidence": [
    "package-audit.json",
    "native-build-report.json",
    "native-platform-reports.json",
    "../../Reports/Samurai/bot-packaged-tests.log",
    "../../Reports/Samurai/bot-packaged-luau.log"
  ]
}

이 절이 앞의 슬롯대기 상태를 대체한다. 기존 협동 ZIP은 보존했다. 실제 Quest 두 대/공개배포/업로드는 미실시다.

이번 독립 native 보고서 중간번들은 동일 자기 프로젝트의 기존 TempSamuraiCoopSDK/NativePlatformAudit 경로에 저장됐다(보고서에 절대경로/hash 포함). SDK TEMP/TMP는 TempSamuraiBotSDK였다. 재생성 빌더의 native 경로도 TempSamuraiBotSDK로 통일했다.


## 1.5.0-bot-qa 최종 로컬 패키지 준비 완료

{
  "version": "1.5.0-bot-qa",
  "path": "C:\\Users\\USER\\Single\\GorillaTagPort\\Exports\\Samurai-1.5.0-bot-qa\\SamuraiPort.zip",
  "bytes": 1003882,
  "sha256": "726c01211ead5102a3e75cdcdb2e0094972916a61e451401c26c10dcaf85b23c",
  "source_sha256": "77ccfd8fa3a4cbf47bcef99e9e7c9648e0ee829c5c0d6bd998a27a02a07b955e",
  "maxPlayers": 2,
  "art_sources": {
    "Assets/Editor/CompanionMarkers.cs": "5e311e29e01a790323adcef624bdd8e3988a9a05f4cdb2f110fe35d7d79daf51",
    "Assets/Port/CompanionCommon.txt": "f21eea21024a20ea407b14ae1f104fb66f44ba34600263e229311d42aa873211",
    "Assets/Editor/SamuraiArt/SamuraiCoopArt.cs": "b21e4b924cca9ebba5e0feab33392a89db79d5cf0d7b18617a3669de5983bb2e",
    "Assets/Port/SamuraiArt/CoopShield.fbx": "e90dae4944f9f5b261e0a3a8ad914fc51a718699b6cda9ea1d23708f0265936a",
    "Assets/Port/SamuraiArt/CoopCore.fbx": "dc9aeff8b928d550fbf509be00b5ca6e49c31810b3c435dd44c86e866b4a1878"
  },
  "local_package_ready": true,
  "public_release_ready": false,
  "unity": "6000.1.9f1",
  "sdk_validation": "PASS zero messages",
  "zip_crc": "PASS",
  "actual_sdk_bundles": "PASS Windows/Android exact source/2 players/bot objects/positive scale/no bot collider/font/depth/.42 text",
  "extracted_input_tests": "10 PASS one human plus bot and two-human regression",
  "official_luau_exit": 0,
  "sdk_last_persisted_report": {
    "result": "Succeeded",
    "platform": "Android",
    "totalErrors": 0,
    "totalWarnings": 0
  },
  "independent_native_reports": {
    "reports": [
      {
        "platform": "StandaloneWindows64",
        "result": "Succeeded",
        "errors": 0,
        "warnings": 0,
        "scene": "Assets/Scenes/SamuraiPort.unity",
        "bundle": "C:/Users/USER/Single/SamuraiCoopVerify/TempSamuraiBotSDK/NativePlatformAudit/StandaloneWindows64/samurai_windows_audit",
        "source": "Independent native final-scene Windows build; immediate BuildReport checked by builder and logged in Reports/Samurai/bot-native-first-stall.log line970. Android uses preserved SDK Export report, not stalled independent build.",
        "sha256": "1af35f0643bf9284ad695cfd3ed6025302d2627323e42a5caac992e575b27865",
        "bytes": 1164164
      }
    ]
  },
  "build_report_scope": "SDK logs contain Build Finished Failure. SDK persisted last Android report is Succeeded/0/0. Independent native Windows final-scene BuildReport checked immediately and recorded in bot-native-first-stall.log, Succeeded/0/0; not claimed as SDK Windows report. Android evidence is the preserved SDK final Export report, Succeeded/0/0. Extra independent Android audit stalled, its own process was stopped; no successful independent Android report is claimed. Actual SDK ZIP bundles audited independently.",
  "quest_two_devices": "NOT TESTED",
  "external_upload": "NOT PERFORMED",
  "evidence": [
    "package-audit.json",
    "native-build-report.json",
    "native-platform-reports.json",
    "../../Reports/Samurai/bot-packaged-tests.log",
    "../../Reports/Samurai/bot-packaged-luau.log"
  ]
}

이 절이 앞의 슬롯대기 상태를 대체한다. 기존 협동 ZIP은 보존했다. 실제 Quest 두 대/공개배포/업로드는 미실시다.


## 1.5.0-bot-qa 최종 로컬 패키지 준비 완료

{
  "version": "1.5.0-bot-qa",
  "path": "C:\\Users\\USER\\Single\\GorillaTagPort\\Exports\\Samurai-1.5.0-bot-qa\\SamuraiPort.zip",
  "bytes": 1003882,
  "sha256": "726c01211ead5102a3e75cdcdb2e0094972916a61e451401c26c10dcaf85b23c",
  "source_sha256": "77ccfd8fa3a4cbf47bcef99e9e7c9648e0ee829c5c0d6bd998a27a02a07b955e",
  "maxPlayers": 2,
  "art_sources": {
    "Assets/Editor/CompanionMarkers.cs": "5e311e29e01a790323adcef624bdd8e3988a9a05f4cdb2f110fe35d7d79daf51",
    "Assets/Port/CompanionCommon.txt": "f21eea21024a20ea407b14ae1f104fb66f44ba34600263e229311d42aa873211",
    "Assets/Editor/SamuraiArt/SamuraiCoopArt.cs": "b21e4b924cca9ebba5e0feab33392a89db79d5cf0d7b18617a3669de5983bb2e",
    "Assets/Port/SamuraiArt/CoopShield.fbx": "e90dae4944f9f5b261e0a3a8ad914fc51a718699b6cda9ea1d23708f0265936a",
    "Assets/Port/SamuraiArt/CoopCore.fbx": "dc9aeff8b928d550fbf509be00b5ca6e49c31810b3c435dd44c86e866b4a1878"
  },
  "local_package_ready": true,
  "public_release_ready": false,
  "unity": "6000.1.9f1",
  "sdk_validation": "PASS zero messages",
  "zip_crc": "PASS",
  "actual_sdk_bundles": "PASS Windows/Android exact source/2 players/bot objects/positive scale/no bot collider/font/depth/.42 text",
  "extracted_input_tests": "10 PASS one human plus bot and two-human regression",
  "official_luau_exit": 0,
  "sdk_last_persisted_report": {
    "result": "Succeeded",
    "platform": "Android",
    "totalErrors": 0,
    "totalWarnings": 0
  },
  "independent_native_reports": {
    "reports": [
      {
        "platform": "StandaloneWindows64",
        "result": "Succeeded",
        "errors": 0,
        "warnings": 0,
        "scene": "Assets/Scenes/SamuraiPort.unity",
        "bundle": "C:/Users/USER/Single/SamuraiCoopVerify/TempSamuraiBotSDK/NativePlatformAudit/StandaloneWindows64/samurai_windows_audit",
        "source": "Retry completed exit0; immediate native BuildReport checked by builder and preserved in Reports/Samurai/bot-native-retry.log. Independent final-scene audit; SDK bundles audited separately.",
        "sha256": "1af35f0643bf9284ad695cfd3ed6025302d2627323e42a5caac992e575b27865",
        "bytes": 1164164
      },
      {
        "platform": "Android",
        "result": "Succeeded",
        "errors": 0,
        "warnings": 0,
        "scene": "Assets/Scenes/SamuraiPort.unity",
        "bundle": "C:/Users/USER/Single/SamuraiCoopVerify/TempSamuraiBotSDK/NativePlatformAudit/Android/samurai_android_audit",
        "source": "Retry completed exit0; immediate native BuildReport checked by builder and preserved in Reports/Samurai/bot-native-retry.log. Independent final-scene audit; SDK bundles audited separately.",
        "sha256": "9620903dfbf0451a553a091b1f360ccc5c349031481f98b742580356d07e9386",
        "bytes": 1188217
      }
    ]
  },
  "build_report_scope": "SDK logs contain Build Finished Failure. SDK persisted last Android report is Succeeded/0/0. First independent Android attempt stalled and was stopped; retry completed exit0 before cleanup. Immediate native Windows and Android BuildReport checks both Succeeded/0/0 are preserved in bot-native-retry.log; independent reports are not claimed as SDK Windows report. Actual SDK ZIP bundles audited independently.",
  "quest_two_devices": "NOT TESTED",
  "external_upload": "NOT PERFORMED",
  "evidence": [
    "package-audit.json",
    "native-build-report.json",
    "native-platform-reports.json",
    "../../Reports/Samurai/bot-packaged-tests.log",
    "../../Reports/Samurai/bot-packaged-luau.log"
  ]
}

이 절이 앞의 슬롯대기 상태를 대체한다. 기존 협동 ZIP은 보존했다. 실제 Quest 두 대/공개배포/업로드는 미실시다.
