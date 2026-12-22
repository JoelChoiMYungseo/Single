# 2인 협동 유즈맵 10종 — 로컬 QA 완료

2026-12-10. 이 폴더의 ZIP 10개는 각각 독립된 Gorilla Tag CUSTOM 맵이다. 두 사람이 다른 역할을 수행하고 교대하며 공동 목표를 완료한다. 예전 솔로·개인 경주판과 구분한다.

## 검증 결과

- 최종 ZIP 추출 코드의 독립 2클라이언트 손·몸 입력 검사 총 58건 통과.
- 10개 Luau 컴파일 및 10개 패키지 감사 통과. 정원 2명, CUSTOM 모드, Windows·Android 실제 번들, 정확한 스크립트, 필수 객체, 폰트·깊이 재질과 최종 아트 해시를 확인했다.
- 각 플랫폼 빌드 보고서 및 SDK 로그의 판독 범위는 `Evidence/<게임>/README.md`와 릴리스 명세에 기록했다. 일부 SDK 로그의 `Build Finished, Result: Failure` 문구와 성공 보고서의 차이를 숨기지 않았다. Samurai의 별도 네이티브 재검사를 SDK Windows 보고서로 표시하지 않는다.
- 연결된 MCP는 원본 `My project`, Unity 6000.2.6f2였다. 원본 11개 씬의 스크립트·프리팹·객체 참조 검사와 시작 화면 약 33초 실행을 확인했고 콘솔 오류·경고는 0건이었다. 원본 EditMode 테스트는 실제 케이스 0개라 통과 건수에 포함하지 않았다.
- 유즈맵 SDK 검증 에디터는 별도 Unity 6000.1.9f1이다. MCP 원본 씬 검사와 유즈맵의 SDK·번들·2클라이언트 검사를 서로 대체하지 않는다.

**실제 Quest 두 대 플레이·양안 가독성·입력 지연·성능 확인은 남아 있다. ADB 연결 기기 0대이며, 이 폴더를 생성하면서 mod.io에 업로드하지 않았다.**

## 두 사람이 플레이할 때

1. 기존 비공개 mod.io 맵 파일을 갱신할 때 각 게임의 ZIP을 개별 파일로 사용한다. 이 폴더 전체나 `Evidence`를 맵 ZIP 대신 올리지 않는다. 업로드·활성 버전과 계정 접근 권한은 별도로 확인한다.
2. 두 사람이 같은 맵의 같은 방에서 CUSTOM으로 입장한다. 각자의 준비 원·표시판 안내에 따라 준비한다. 한 명만 있으면 파트너 대기이며 협동 완료가 되지 않는다.
3. 상태판에서 자기 역할과 파트너의 할 일을 확인한다. 구간·웨이브가 바뀌면 역할이 교대한다. 필수 동작에 하드웨어 버튼을 요구하지 않는다.
4. 공동 완료 뒤에는 양측 준비·확인 표시를 따라 다음 구간 또는 재시작을 승인한다. 맵마다 몸 진입과 손 접촉의 구분이 있으므로 아래의 게임별 안내를 읽는다.
5. 한 명이 나갔다가 돌아오는 복구도 시험한다. 문제가 생기면 게임 이름·버전·멈춘 단계·담당 역할과 `[SINGLE QA]` 로그를 함께 남긴다.

| ZIP | 역할 분담 | 세부 안내 |
| --- | --- | --- |
| `SamuraiPort.zip` | 금색 방어막 담당이 열어 주면 다른 사람이 청록 핵 절단 | [Samurai](Evidence/Samurai/README.md) |
| `TowerCoopPort.zip` | 아래 패널 유지 → 파트너 정상 잠금 해제 → 둘 합류 | [Tower](Evidence/Tower/README.md) |
| `CartPort.zip` | 공식 보드 주행 담당 + 전방 스위치·경로 개방 담당 | [Cart](Evidence/Cart/README.md) |
| `MagneticPort.zip` | 다리 유지 → 파트너 건너기·해제 → 반대편에서 길 열기 | [Magnetic](Evidence/Magnetic/README.md) |
| `SurvivorPort.zip` | 방어원에서 양손으로 적 노출 → 파트너 타격, 동료 구조 | [Survivor](Evidence/Survivor/README.md) |
| `EchoPort.zip` | 호출 원에서 펄스 → 파트너 안전장치 작동, 마지막 동반 탈출 | [Echo](Evidence/Echo/README.md) |
| `HoseCleanerPort.zip` | 펌프 유지 담당 + 분사·세척 담당, 판마다 교대 | [HoseCleaner](Evidence/HoseCleaner/README.md) |
| `PlungerPort.zip` | 안전패드 유지 → 파트너 소켓 발사 → 정박점에서 합류 | [Plunger](Evidence/Plunger/README.md) |
| `SquishyPort.zip` | 한 명이 운반·투척, 다른 사람이 노란 볼을 당겨 12초 강화 | [Squishy](Evidence/Squishy/README.md) |
| `FightingPort.zip` | 양손 방어·패링으로 빈틈 만들기 → 파트너 카운터 | [Fighting](Evidence/Fighting/README.md) |

Cart의 공동 화물은 주행자 위치를 따르는 시각 표시다. SDK에 공동 탑승·원격 조향 API가 없어 물리적으로 한 차량에 함께 탑승하는 게임으로 구현하지 않았다.

## 파일 확인

`manifest.json`에 ZIP별 크기·SHA256·버전·검사 수를 기록했다. `final-qa-results.json`은 총괄의 최종 패키지 입력 검사 결과이고, `Evidence/<게임>/`에는 원래 담당이 작성한 패키지 감사·릴리스 명세·빌드 보고서가 있다. 원본 프로젝트의 상세 로그는 `GorillaTagPort/Reports/FinalCoopQA-20261210/`와 `Reports/LiveMCP-20261210/`에 있다.


2026-12-22 재점검: GitHub Reality Checker 원칙으로 독립 코드 검토와 실제 패키지 입력 재검사를 수행했다. Squishy 원점 누락 진단을 보완한 새 ZIP으로 교체했다. 최신 검증·업로드 기록은 ../../Reports/PreUploadQA-20261222/에 둔다.
