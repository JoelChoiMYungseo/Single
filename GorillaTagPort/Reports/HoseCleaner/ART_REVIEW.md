# Hose Cleaner 협동 아트/코드 합류

2026-12-10 재개 확인. source-hashes.json의 모든 아트·참조 파일 SHA-256이 현재 원본과 일치한다. 최신 협동 빌더도 검증 당시 b3a01673...와 같고, 마지막 아트 Unity 로그는 종료0이며 해당 아트 프로세스는 종료됐다. 이전 검증·9개 캡처를 그대로 최종 아트 근거로 확정한다. 추가 생성/Unity 재실행은 하지 않았다. 현존 257,591바이트 ZIP은 코드 담당이 재Export 대상으로 분류한 이전 산출물이므로 최종 패키지 감사는 코드 담당의 갱신 결과를 따른다.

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

## 2026-12-09 아트 확정과 코드 인계

실제 최신 HoseCleanerCoopBuilder.Build(content)로 Unity 6000.1.9f1 Android 대상 검증을 마쳤다. 종료 코드 0이며 아트 Unity PID50476은 종료됐다. 같은 소스 재검증 로그는 [unity-review.log](ArtReview20261203/unity-review.log), 전체 파일/의존성 SHA-256은 [source-hashes.json](ArtReview20261203/source-hashes.json)에 저장했다.

- Apply 두 번 실행 후 renderer 수, code-owned marker localPosition/Rotation/Scale와 collider 서명이 일치한다. 5개 펌프의 접촉 중심/바닥 높이·파트너 시야, 판에 대한 45개 조준 ray 및 중앙 보행 경로 검사를 통과했다.
- 입구+5개 구간 HUD에 실제 역할/파트너대기/재시도/압력OFF/충전 문구를 넣어 ASCII3줄×36자와 배경 내 실제 글자 bounds를 검사했다. Next/Replay 라벨도 .58×.36m 이내다. 모든 TextMesh는 LegacyRuntime.ttf, 양수 스케일, 공식 깊이 텍스트 재질을 사용한다.
- 이전 캡처에서 발견한 펌프 대형 표지의 시야 차단은 몸체의 작은 표찰로 수정했다. HUD와 시작 문구 겹침은 marker 이동 없이 TextAnchor/배경으로 해소했다. 기본 font.material을 게임전용 HoseDepthText.mat로 바꿔 뒷면/원거리 글자 투과를 막았다. 셰이더는 프로젝트의 기존 Assets/Shaders/3DText_WithCulling.shader를 그대로 참조한다.
- [두 준비구역](ArtReview20261203/01-two-ready-zones.png), [펌프 역할](ArtReview20261203/03-pump-role.png), [분사 역할](ArtReview20261203/04-spray-role.png), [교대](ArtReview20261203/05-role-swap.png), [공동출구](ArtReview20261203/06-joint-exit.png), [파트너대기](ArtReview20261203/07-partner-recovery-hud.png), [결과패널](ArtReview20261203/08-next-panel-1.png)을 눈높이1.55m에서 직접 검토했다. 상태별 캡처는 코드 문구/표시 규칙을 편집기에서 배치한 비교다.

최종 API는 기존과 같은 HoseCleanerWashBay.Apply(content=HoseCleanerPortContent)다. 코드 빌더가 Ready/Pump/Next/StationStatus를 만든 뒤 호출한다. 아트 확정 파일은 Assets/Editor/HoseCleanerWashBay.cs, Assets/Port/HoseCleaner/ 전체 생성 에셋·meta, Tools/HoseCleaner/build_coop_pump.py·HoseSupplyPump.blend·HoseCleanerCoopArtReview.cs다. 기존 WashHall/Plate 재생성 소스도 유지한다.

Apply SHA-256은 578212dc4c1c092e0c2fbdd08853f5bbc99f68f90e4c288e6708636003e052a6이다. 검증 code builder SHA-256은 b3a01673f83be13b5653efc0762bd7f53bddc7870baf54f05f5aa15c233b7fed다. HoseDepthText.mat SHA-256은 6bf2b8a41c260b303c1f6157cdd957260834ba5e0a209b6960265c1999e2821f다.

생성 아트 에셋과 meta를 원본 소유 경로에 반영했다. 최종 Export는 코드 담당의 최신 Release가 이 파일들을 동기화해 수행하며 Font 연결 과정에서 renderer.sharedMaterial과 characterSize를 유지한다. SDK/두 플랫폼 번들 대조는 최종 코드 Export 결과로 확인한다. Quest 두 대의 실제 손 동작·시인성·성능은 남아 있다.
