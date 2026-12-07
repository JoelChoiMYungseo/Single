# Hose Cleaner 2인 협동 전환

2026-12-03. 사용자 정정에 따라 펌프 물공급 유지 + 파트너 분사·세척, 구간별 역할교대가 필수인 독립 2인 맵으로 전환한다. 1.3.2 솔로 기록과 소스는 보존용이고 릴리스/Export 대상에서 제외한다. 이전 2~4인 동시 세척 구현 역시 그대로 협동 완성으로 간주하지 않는다.

그래픽 담당은 Reports/HoseCleaner/ART_REVIEW.md에서 역할·좌표 계약, 실제 아트 변경과 눈높이 검증을 관리한다. 소유 경로는 Assets/Editor/HoseCleanerWashBay.cs, Assets/Port/HoseCleaner/, Tools/HoseCleaner/아트 도구다. 펌프/준비/역할·복구 상태와 정확한 접촉 마커는 코드 담당 확정 후 적용한다. 전용 검증은 .codex/HoseCleanerArtVerify20261203이다. 실제 Quest2대 플레이는 미검증이다.

---
# Hose Cleaner 1.3.2-qa 독립판

2026-11-27. 구현과 실제 입력 mock 검증 진행 중. release-ready 확정 전이다.

- 기준은 Exports/1.3.1-qa/HoseCleanerPort.zip의 maxPlayers=1/CUSTOM=7이다. 기존 HoseCleanerRun.txt의 1.4 협동 규칙 및 CoopAdventure는 보존하며 이번 ZIP에 합성하지 않는다. 이전 기록은 MULTIPLAYER-STATUS.md에 보존했다.
- 독립 전체 소스는 Assets/Port/HoseCleanerSolo/HoseCleanerSolo.txt이며 배포 ZIP의 실제 단독 소스에서 추출했다. 시작은 entry 몸 진입, 오른손 속도>1.1 분사·8m 조준, 멈춰 충전, 5판 세척 후 출구, 3단계와 손 패널 다음/재플레이를 유지한다.
- 이름/판정 좌표는 기존 그대로다. DirtTarget_0~4는 side±2.5,z12+8i, entry(0,1.2,4), spawn(0,1.2,5), exit(0,1,51), 결과 HandPanel=body+(0,.2,.8), label z-.09다.
- 그래픽 합류 계약은 HoseCleanerWashBay.Apply(content=HoseCleanerPortContent)다. 폰트는 LegacyRuntime.ttf, 동적 HUD 최대3줄·줄당36 ASCII, 상태판 첫 줄 L1 | CLEAN n/5 | WATER n%, 도움말2줄이다. 패널은 SWIPE FOR / NEXT LEVEL 또는 SWIPE TO / REPLAY의 2줄이고 .58x.36m에 맞춘다.
- 새 로그는 필수객체 누락/INPUT_BLOCKED, 손 추적/프레임/위치점프 거절, SPRAY_START/STOP/REJECT, WATER_FULL, PLATE_CLEAN, PROGRESS_STALLED, FAIL/CLEAR/NEXT_LEVEL/REPLAY, 1회 RUNTIME_ERROR/RUN_STOPPED다. 반복 거절은5초, 정체는10초 제한한다.
- 소유 파일은 HoseCleanerSolo 소스와 전용 Release.cs, Tests/test_hose_solo.py, Tools/HoseCleaner/build_solo.ps1 및 check_solo_release.py, 이 보고서와 README다.
- 검증 프로젝트는 C:/Users/USER/Single/HoseCleanerSoloVerify, TEMP/TMP=TempHoseCleanerSoloSDK, company/product=HoseCleanerSoloVerify다. 최종 산출물은 Exports/HoseCleaner-1.3.2-qa/HoseCleanerPort.zip이다.
- 현재 3레벨+재플레이/객체누락복구/추적·긴프레임·손점프/물고갈·정체·낙하복귀/예외중지의 실제 입력 테스트를 실행한다. SDK/두 번들/BuildReport/최신 아트 결합은 다음 단계다.
- Quest 실기기 플레이는 미검증이며 외부 업로드는 총괄이 수행한다.

