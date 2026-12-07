# Hose Cleaner 2인 역할 협동판

2026-12-03. 사용자 방향을 2인 역할분담 협동으로 정정했다. 구현·검증 중이며 release-ready 전이다.

- 기존 1.3.2 Solo 소스와 도구는 보존하고 이번 릴리스에서 제외한다. 기록은 SOLO-STATUS.md, 기존 2~4인 동시세척 작업은 MULTIPLAYER-STATUS.md에 보존한다. CoopAdventure는 보류 상태다.
- 기준은 기존 HoseCleanerRun의 PortNet/SDK 조준과 1.3.1 세척장 아트다. 새 Assets/Port/HoseCleanerCoop/HoseCleanerCoop.txt가 정확히 두 숫자ID 슬롯을 관리한다. 한 명은 펌프 손 접촉, 다른 한 명은 오른손 분사를 맡고 판마다 역할을 교대한다. 펌프 손 접촉과 파트너 분사가 동시에 유효해야만 오염이 감소한다.
- 공동목표는 5판 세척+두 사람 출구 도달이다. 두 사람의 시작/다음단계/재플레이 동의가 필요하며 혼자서는 진행·완료하지 않는다. 3단계, 판별 체크포인트, 낙하/파트너 이탈 시 현재 판만 복구하고 이전 판 완료를 유지한다.
- 슬롯/진행/오염/물/압력/준비/복구세대/시간은 원자 snapshot으로 복구한다. 재시도·역할별 판 종료·새 단계 입력은 round/진행세대로 이전 지연 입력을 차단한다. 공통 MultiplayerCommon은 수정하지 않는다.
- 소유 경로는 Assets/Port/HoseCleanerCoop/, Assets/Editor/HoseCleanerCoop/, Tools/HoseCleaner/build_coop.ps1 및 check_coop_release.py, Tests/test_hose_coop.py, Reports/HoseCleaner/다.
- 버전 1.5.0-coop-qa, 검증 C:/Users/USER/Single/HoseCleanerCoopVerify, TEMP/TMP=TempHoseCleanerCoopSDK, company/product=HoseCleanerCoopVerify. 출력 Exports/HoseCleaner-1.5.0-coop-qa/HoseCleanerPort.zip, maxPlayers=2다.
- 실제 2VM에서 두 준비구역→펌프/조준→역할교대→5판→두 출구→두 손패널 다음/재시작을 입력으로 수행한다. 솔로 대기, 펌프 해제, 잘못된 역할/조준, 손추적/긴프레임, 낙하, 파트너 이탈/복귀·중도입장·권한이양·중복/유실/지연을 검증한다.
- SDK6000.1.9f1/Windows Android Export·최종 폰트/아트·두 번들 내용·BuildReport·원문/hash 대조까지 검증한다. Quest 실기기 2대는 별도 미검증이며 업로드는 총괄 담당이다.
- 실제 빌더가 Assets/Editor/HoseCleanerCoop/HoseCleanerCoopBuilder.cs에 저장됐다. 공개 API는 Build(Transform content), 배치 실행 API는 HoseCleanerCoopBuilder.PrepareScene이다. 기존 HoseCleanerPortContent에 마커를 만들고 마지막에 HoseCleanerWashBay.Apply(content)를 호출한다. 아트 검증과 최종 Export 모두 같은 빌더를 사용한다.
- python Tests/test_hose_coop.py의 3개 실제2VM 테스트가 PASS다. 상태 주입 없이15판/3단계·두 결과패널·유실 재시작·펌프 부재/추적 소실·판 체크포인트·낙하·솔로 대기·후발 입장·권한 이양과 파트너 교체를 수행했다.
