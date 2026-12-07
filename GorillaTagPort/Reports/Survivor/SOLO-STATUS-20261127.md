# Survivor 2인 역할분담 협동 전환

2026-12-03 사용자 방향 정정. 목표는 유인·방어와 노출 적 처치, 동료 구조와 구간별 역할교대를 두 사람이 함께 수행하는 독립 협동 경기장이다. 아래 1.3.2 단독판 작업은 보존 기록이며 이번 릴리스 대상에서 제외한다. 협동 그래픽의 소유 경로·기준 소스·검증 계획은 [ART_REVIEW.md](ART_REVIEW.md)에 기록했다. 실제 접촉 계약은 코드 담당과 확정 중이며 현재 완성·실기기 검증 상태가 아니다.

2026-11-27. 기준 배포 Exports/1.3.1-qa/SurvivorPort.zip의 maxPlayers=1/CUSTOM7을 확인했다. 기존 Assets/Port/SurvivorRun.txt와1.4협동구현은 보존한다. 이전 멀티기록은 MULTIPLAYER-STATUS-20261119.md에 있다.

- 소유소스는 Assets/Port/SurvivorSolo/SurvivorSolo.txt, Assets/Editor/SurvivorSolo/, Tests/test_survivor_solo.py와 Tools/SurvivorArena의 solo전용스크립트다.
- 1.3.1 전체 단독소스를분리한뒤 같은4/6/8적·HP3·7m자동공격·1초무적을유지하고 단계안내·고정입구패널·필수객체·양손추적/긴프레임복구·정체로그를보강했다. 하드웨어버튼은쓰지않는다.
- 검증경로 C:/Users/USER/Single/SurvivorSoloVerify, 전용TempSurvivorSoloSDK, Exports/Survivor-1.3.2-qa.
- 다음 작업은 실제입력기반mock, 그래픽담당최종Apply/폰트와조합, 공식Luau컴파일 및 SDK/플랫폼번들감사다. 아직완료판이아니다. Quest실기기와외부업로드미실행.
