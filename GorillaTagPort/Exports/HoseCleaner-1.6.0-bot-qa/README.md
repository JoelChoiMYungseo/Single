# Hose Cleaner 1.6.0-bot-qa

로컬 패키지 준비 완료. 혼자서는 동료 봇으로 펌프/조준세척 역할을 번갈아 시험하고 실제 두 사람도 같은 협동 규칙으로 플레이한다. maxPlayers=2. Quest 실제 장치 테스트는 미실행이다.

- ZIP `C:\Users\USER\Single\GorillaTagPort\Exports\HoseCleaner-1.6.0-bot-qa\HoseCleanerPort.zip`
- 256,821 bytes, SHA-256 `c50f10cf7980300234d0fac238b9bba34a8c16d34167b1de14fb638c74a52a7d`
- 추출 원문 SHA-256 `d49c3e75a65aea739393a25187d6c0252f1eb59fccc097a07eeb7995c48987be`
- 근거 [package-audit.json](package-audit.json), [release-manifest.json](release-manifest.json), [native-platform-reports.json](native-platform-reports.json).

혼자 입장하면 약1.5초 뒤 SOLO + BOT 동료가 보인다. 자신의 준비 구역에 들어가 시작한다. YOU PUMP이면 표시된 펌프를 손으로 유지하고, YOU SPRAY이면 오른손을 휘둘러 현재 갈색 판을 조준한다. 봇은 반대쪽 역할만 수행하며 판마다 역할을 바꾼다. 물이 부족하면 펌프를 유지하며 분사 손을 멈춘다. 다섯 판을 마치고 사람이 초록 출구로 가면 봇도 합류한다. 사람의 결과판 쓸기 뒤 봇이 동의하며 다음 구간 또는 3구간 뒤 재플레이한다. 사람 손 추적이 사라지면 봇 입력이 멈춘다. 실제 파트너가 들어오면 봇은 즉시 철수하고 현재 판 체크포인트부터 재개한다.

최종 ZIP에서 추출한 코드로 단독+봇 실제 입력4테스트, 기존2인 회귀3테스트, 공식Luau 컴파일을 통과했다. 단독15판/3구간/재시작, 정지/추적가드, 2인과봇 교체 및 권한자 퇴장 후 새 동료를 확인했다. 봇은 SDK Players/PortNet 회원·권한·RPC 송신자로 삽입되지 않는다. 점수/단계 강제완료 없이 기존 펌프 접촉·조준 판정을 사용한다.

Unity6000.1.9f1 SDK Validation 메시지0, 양 플랫폼 실제 번들 원문·정원2·봇4객체·초기숨김·collider0·양수scale·LegacyRuntime.ttf·GUI/Depth Text Shader·characterSize.42·새 입구 안내 감사를 통과했다. 실제 native 두 플랫폼 보고서는 Succeeded(1)/오류0/경고0이다. SDK 요약의 Failure 문자열과 native 판독 차이는 원문 로그에 보존했다. 캐시된 Windows payload의 보고서가 manifest만 나열하면 실제 Windows 파일과 ZIP의 SHA/bytes가 완전히 일치해야 통과한다.

재생성은 GorillaTagPort에서 `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/HoseCleaner/build_bot.ps1`, 필요시 `-VerifyWindows`로 Windows 동등성 보고서를 저장하고 `python Tools/HoseCleaner/check_bot_release.py Exports/HoseCleaner-1.6.0-bot-qa/HoseCleanerPort.zip`로 감사한다. `HOSE_BOT_TEST_SOURCE`를 packaged-source.luau 절대경로로 지정해 Tests/test_hose_bot.py를 실행한다. 전용 프로젝트 HoseCleanerBotVerify와 그 안의 고유 Temp를 사용한다. SDK 동시 실행은 총괄 슬롯으로 조율한다.

공통 helper SHA는 CompanionCommon `f21eea21024a20ea407b14ae1f104fb66f44ba34600263e229311d42aa873211`, CompanionMarkers `5e311e29e01a790323adcef624bdd8e3988a9a05f4cdb2f110fe35d7d79daf51`다. 기존1.5 ZIP SHA e3403640...는 그대로 보존했다. 외부 업로드/Git은 총괄 담당이다. 봇 연습은 실제 두 헤드셋의 지연·양안시야·성능 검증을 대체하지 않는다.
