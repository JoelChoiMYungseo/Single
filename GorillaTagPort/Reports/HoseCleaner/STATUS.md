# Hose Cleaner 1.6.0-bot-qa

단계 LOCAL_PACKAGE_READY. 총괄 슬롯에서 최종 SDK/Export와 ZIP 추출 검증을 완료했다. Quest 실기기는 미검증이다. 기존 1.5.0 ZIP은 보존했고 이전 인계는 COOP-1.5-STATUS.md에 있다.

- Assets/Port/HoseCleanerBot/HoseCleanerBot.txt는 1.5 협동 규칙을 재사용한다. SoloCompanion은 게임 참가자 계층에서만 추가한다. SDK Players/PortNet 회원·권한·RPC 송신자에는 봇이 들어가지 않는다.
- 봇은 실제 펌프 마커 접촉 또는 실제 판 rayCast에 들어가는 조준 입력을 수행한다. 같은 onInput/pumping/aim/simulate를 통과하며 phase/점수/완료를 직접 수정하지 않는다. 준비/다음/replay는 사람의 원래 구역·손 패널 동의 후 봇이 응답한다. 판마다 사람도 펌프/분사 역할을 교대한다. 공동 출구는 사람이 먼저 도달해야 봇이 합류한다.
- 사람 양손 추적 소실은 봇 입력을 제거한다. 실제2인↔봇 변경은 현재 판 체크포인트와 손 샘플을 초기화한다. SOLO + BOT와 봇의 역할/행동은 공통 CompanionStatus/몸통/양손에 표시한다.
- 신규 빌더 Assets/Editor/HoseCleanerBot/HoseCleanerBotRelease.cs, 도구 Tools/HoseCleaner/build_bot.ps1 및 check_bot_release.py. 검증 프로젝트 HoseCleanerBotVerify, 고유 TempHoseCleanerCoopSDK는 그 프로젝트 하위에만 생성되고 company/product는 HoseCleanerBotVerify다. 새 출력 Exports/HoseCleaner-1.6.0-bot-qa/HoseCleanerPort.zip, 정원2 유지.
- 합성 HandHit→MultiplayerCommon→CompanionCommon→HoseCleanerBot. 빌더는 기존 마커/아트 뒤 CompanionMarkers.Build(content)를 호출한다. 공통 두 파일은 root 소유이며 수정하지 않았다.
- python Tests/test_hose_bot.py —3테스트 PASS. 실제 한 사람의 SDK 손·몸 입력만으로15판/3구간/역할교대/공동exit/패널replay, 정지인간·추적소실 완료금지, 실제2인 입장/퇴장 교체, 실제2인 성공·다음패널을 확인했다. 게임 상태 직접 주입 없음.
- 같은 새 소스로 기존2인 full_three_levels_replay/partner_pump_tracking_checkpoint/replacement 회귀3개 PASS. 공식 luau-compile.exe의 새 전체 합성 exit0.
- Tests/test_hose_bot.py는 원래2VM SDK fixture/전송 버스를 재사용하며 봇은 실제 SDK roster에 넣지 않는다. 단독 성공 뒤 SDK/PortNet roster가 모두1임을 확인한다.
- Unity 시작/SDK/Export는 총괄 슬롯 지시 전 실행하지 않았다. 실행 후 ZIP추출 동일시험·봇마커/폰트/depth·양번들/BuildReport/maxPlayers2 감사를 마쳐야 한다. Quest실기기 미검증. 업로드/Git은 총괄 담당이다.

## 최종 인계

ZIP C:\Users\USER\Single\GorillaTagPort\Exports\HoseCleaner-1.6.0-bot-qa\HoseCleanerPort.zip / 256821B / SHA256 c50f10cf7980300234d0fac238b9bba34a8c16d34167b1de14fb638c74a52a7d. 원문 SHA d49c3e75a65aea739393a25187d6c0252f1eb59fccc097a07eeb7995c48987be. maxPlayers2.

최종 추출 원문으로 단독+봇4테스트/기존2인3회귀/공식Luau PASS. SDK Validation 메시지0, Windows Android 실제번들·새입구안내·봇4marker/초기rendererfalse/collider0/양수scale/.42글자·폰트/depth PASS. 각native Succeeded(1)/오류경고0, 캐시된Windows는 실제bundle전체SHA로ZIP과동등성확인. Exports/HoseCleaner-1.6.0-bot-qa/README.md,package-audit.json,release-manifest.json,native-platform-reports.json에근거저장. 전용Unity모두종료확인. 기존1.5ZIP hash불변. 업로드/Git미실행.
