# Hose Cleaner 협동 아트/코드 합류

2026-12-03. 1인 문구를 2인 역할 협동으로 정정한다. 코드는 HoseCleanerCoop 폴더, 세척장 아트는 HoseCleanerWashBay.Apply(content)를 재사용한다.

- 기존 판5개 DirtTarget_0~4와 바닥/원점/출구 좌표를 유지한다.
- 새 HoseReady_1/2는 map-local(-1.5,1.2,4)/(1.5,1.2,4), 몸 준비구역 half(1.2,2,1.5)다. 두 명 모두 몸으로 진입해 시작한다.
- HosePump_0~4는 각 판 반대편 x=+1.8(짝수판)/-1.8(홀수판),y1.1,z=10+8i다. 실제 양손 중 하나가 반경 .55m를 유지하고 몸은1.8m 안에 있어야 한다. 양손/오른손 추적상태를 입력 heartbeat로 확인한다. 판 담당은 번갈아 PUMP / SPRAY 역할이다.
- HoseNext_1/2 및 HoseNextLabel_1/2는 (-1.2,1.2,50)/(1.2,1.2,50), label z-.09. 손패널은 각자 SWIPE FOR / NEXT AREA 또는 SWIPE TO / REPLAY 두 줄, .66x.48m 밝은 면/진한 글자다. 두 명이 각각 손으로 쓸어야 다음단계가 된다.
- HoseCleanerStatus는 3줄×36 ASCII 이하, 각 기기에는 YOU PUMP / YOU SPRAY, 파트너 대기/복구/현재 판/물/다음 행동을 표시한다. LegacyRuntime.ttf 실폰트 참조가 필수다.
- 코드 빌더가 판정물·이름·transform·콜라이더를 소유한다. 아트는 별도 안내/펌프표식/역할 대비를 만들고 필수 판정 위치와 가시성을 보존한다. Solo 지시 문구는 최종 협동판에서 치환해야 한다.
- 최종 Export는 그래픽 합류 후 한 산출물로 검증한다. 실Quest 양안시야/2인 조작감은 별도 확인이다.

## 실제 아트 변경과 검증 진행

- 새 Tools/HoseCleaner/build_coop_pump.py가 기존 Blender Parts 구현을 재사용해 HoseSupplyPump.blend, HoseSupplyPump.fbx, HoseReadyPad.fbx를 생성한다. 펌프 원점은 손잡이 접촉 중심이며 몸체 바닥은 y-1.065다. 손바닥과 다섯 손가락이 솟은 흰 손자국을 .55m 접촉 구 안에 배치했다.
- Assets/Editor/HoseCleanerWashBay.cs의 Apply는 HoseReady_1 존재 시 협동 아트를 입힌다. 직접 펌프 렌더러, 바닥 준비선, 두 결과패널 글자, 조작/교대/공동출구/파트너복구 안내와 판 번호를 생성한다. 이름·localPosition/Rotation/Scale·collider는 바꾸지 않는다.
- HoseStationStatus_0~4는 실제 코드 빌더 소유로 (0,2.55,9+8i)에 확정됐다. 코드가 입구와 동일한 로컬 역할/압력OFF/충전/대기/복구 문구를 갱신한다. 아트는 각 표지의 characterSize와 4.25×.72m 배경을 적용한다.
- 검증은 .codex/HoseCleanerArtVerify20261203, TMP/TEMP는 그 아래 TempHoseArt, SDK cache company/product는 HoseCleanerCoopArtVerify다. Unity6000.1.9f1 Android 대상에서 아트·검증 스크립트 컴파일 종료0을 확인했다. 실제 코드빌더 HoseCleanerCoopBuilder.Build(content)를 사용하는 눈높이/기하 검증을 진행한다.
- 검증 도구는 Tools/HoseCleaner/HoseCleanerCoopArtReview.cs다. 임의 게임플레이 마커를 생성하지 않고 실제 코드 빌더를 호출한다. 최종 캡처/로그와 소스 hash, Unity 종료 시점은 검증 후 아래에 기록한다.
- 후반 가독성 보완을 수락했다. 실제 빌더가 HoseStationStatus_0~4를 (0,2.55,9+8i)에 만들고 각 기기 로컬 render가 입구 HUD와 같은 3x36 문구를 갱신한다. 그래픽 Apply는 marker transform 보존·배경·characterSize만 적용한다.
