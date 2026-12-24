# Survivor Arena 2.1.0-bot-qa

**로컬 패키지 준비 완료**. 실제1명+동료봇 또는 실제2명으로 원래 Guard/Striker 협동을 시험한다. 정원2, CUSTOM7. 두 Quest 실기기와 외부 업로드는 미실행이다.

ZIP `C:\Users\USER\Single\GorillaTagPort\Exports\Survivor-2.1.0-bot-qa\SurvivorPort.zip`

크기 1,561,611바이트. SHA-256 `6cfa08df830a62f9597890bb2dc6b71aa871ebff290f3b32f43fb641ec30afe3`.

한 사람 입장1.5초 뒤 게임 참가 계층에만 봇이 합류한다. 사람이 초록 입구에 들어가 시작한다. Guard는 원안에서 양손을 올려 적을 노출시키고 Striker는 황금 적을 오른손으로 휘둘러 처치한다. 봇은 상대 역할의 실제 손/몸 pose만 제공하고 점수나 phase를 직접 바꾸지 않는다. 4/6/8 웨이브에서 사람도 두 역할을 교대한다. 다운 동료2m 내에서 양손을 모아1.5초 구조한다. 다음/replay는 사람이 호박색 패널을 쓸면 봇이 응답한다. 실제 두 번째 사람이 오면 봇이 철수하고 동일 웨이브 체크포인트/손샘플을 초기화한다. 사람이 추적을 잃으면 대기하며 혼자 무참여 상태로 완료하지 않는다.

최종 ZIP 추출 코드 입력8검사, 공식Luau컴파일0, Unity6000.1.9f1 SDK메시지0/내보내기0, Windows/Android BuildReport 각각Succeeded/오류0·경고0, 두번들 정확원문/정원2/CRC/필수객체/새안내/폰트깊이 재질 검사 통과. 공통 companion 감사도 실제 atlas와 characterSize.42,4개marker 초기rendererfalse/충돌0/양수scale을 확인했다. SDK Build Finished Failure 문구는 두플랫폼 실제 BuildReport와 구분해 로그에 보존한다.

재생성은 저장소에서 `Tools/SurvivorArena/bot/build.ps1`, 감사는 `python Tools/SurvivorArena/bot/check_release.py Exports/Survivor-2.1.0-bot-qa/SurvivorPort.zip`과 `python Tools/QA/audit_companion_markers.py Exports/Survivor-2.1.0-bot-qa/SurvivorPort.zip --report Exports/Survivor-2.1.0-bot-qa/companion-audit.json`이다. 총괄 SDK 슬롯을 사용하며 SurvivorDuoVerify/TempSurvivorDuoSDK를 재사용한다.

이 폴더의 release-manifest.json/package-audit.json/companion-audit.json 및 Reports/Survivor/Bot/에 근거가 있다. 기존2.0.0 ZIP은 그대로 보존했다. 봇 연습은 두 헤드셋의 네트워크 지연·양안·성능 검증을 대체하지 않는다.
