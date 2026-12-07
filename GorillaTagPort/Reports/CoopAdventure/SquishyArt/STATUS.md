# Squishy 캠페인 아트 진행

2026-11-26 범위 변경. 사용자가 Squishy Squad 단독판 하나에 집중하도록 지시했다. 이 캠페인의 신규 아트 확장과 미완료 검증은 보류했다. 직전 Unity 미리보기 실행은 테스트 도우미의 중복 이름 ToDictionary 예외로 종료 코드1이며 최종 프리팹/눈높이 검증 완료로 보고하지 않는다. 기존 생성 파일은 보존한다. 현재 단독판 점검은 Reports/Squishy/ART_REVIEW.md에 기록한다.

2026-11-20. CONTRACT v1.2를 적용 중이다. 기존 분홍 토끼를 재사용한 Blender 모델 10종과 맵 전용 Unity 아트 API를 작성했다. 독립 검증·눈높이 캡처를 진행한다.

## 변경 파일

- Assets/Port/CoopAdventure/Art/SquishyArt/Models/*.fbx
- Assets/Editor/CoopAdventure/SquishyArt/CoopFriendArt.cs
- Tools/CoopAdventure/SquishyArt/build_art.py, CoopSquishyArt.blend, model-manifest.json

## 코드 연결 계약

`public static CoopFriendArt.Apply(Transform parent)`는 해당 구역 아래에 코드 빌더가 만든 이름을 찾아 시각을 입힌다. 부모 위치·회전·스케일과 기존 콜라이더를 보존한다. 입구용 아트 훅은 없다. 출구 구역에도 같은 Apply를 한 번 호출하면 된다. 개별 연결 API는 AttachFriend(marker), AttachPedestal(marker), AttachTarget(marker)이다. 기본 스케일은 1이다.

| 코드 소유 마커 | 모델과 피벗 | 기본 위치 제안 |
| --- | --- | --- |
| CoopFriend | Friend 본체, 원점은 몸 중심 | 받침대 위 중심 높이 1.10m |
| CoopFriendPedestal_3 | 친구 복귀 중심 원점 | 맵 (0,1.1,43), 구역 로컬 z15 |
| CoopFriendPedestal_4 | 친구 복귀 중심 원점 | 맵 (0,1.1,52), 구역 로컬 z24 |
| CoopFriendPedestal_5 | 친구 복귀 중심 원점 | 맵 (0,1.1,74), 구역 로컬 z46 |
| CoopFriendTutorialTarget | 원형 판 중심 원점 | 맵 (0,1.25,46), 구역 로컬 z18 |
| CoopFriendExitTarget | 원형 판 중심 원점 | CONTRACT의 맵 (0,1.2,82) |

보스 target1의 CoopBossShield는 Samurai 그래픽 소유다. 이 API는 해당 마커를 편집하지 않는다. CoopFriendContent 원점은 맵 (0,0,28)이다. 받침대 아트 메시만 y=-1.1 오프셋을 구워 마커와 친구 복귀 높이를 보존한다.

Friend 로컬의 실제 시각 앵커는 손잡이 중심 (0,-0.27,+0.09), 왼볼 (-0.205,+0.008,-0.32), 오른볼 (+0.205,+0.008,-0.32)다. 최신 코드 마커와 C# 아트 상수, Blender 모델을 이 좌표로 통일했다. 친구 회전은 identity, 스케일은1이며 얼굴은 -Z다. 보유 루트 위치는 SDK 오른손 좌표에서 손잡이 앵커를 뺀 값이다. 볼 접촉반경 .18m, 당김 .28m, 동료 버프12초를 코드 담당이 소유한다.

## 상태별 외형

모든 상태 오브젝트는 활성 상태로 만들고 기본 MeshRenderer.enabled만 설정한다. Luau는 아래 이름을 찾아 setVisibility로 표시를 바꾼다. 친구의 자식은 친구 변환을 따라간다.

| 상태 | 표시 |
| --- | --- |
| 친구 기본 | CoopFriend 본체, 청록 U자 운반 손잡이, 노랑 양 볼 패드 |
| 친구 강화 | CoopFriend_Art_Charge를 켬. 연두 볼 테두리와 귀 위 전구 |
| 친구 구출/최종 성공 | CoopFriend_Art_Happy를 켬. 머리 위 왕관 별과 양옆 별 |
| 받침대 대기 | {마커명}_Art_PedestalReady 기본 켬 |
| 받침대 성공 | {마커명}_Art_PedestalSuccess를 켬 |
| 던지기 표적 잠김 | {마커명}_Art_TargetIdle 켬, TargetReady·TargetSuccess 끔 |
| 던지기 표적 준비 | TargetIdle·TargetReady 켬, TargetSuccess 끔 |
| 던지기 표적 성공 | TargetIdle·TargetReady 끔, TargetSuccess 켬. 큰 체크와 별 세 개 |

표적 frame은 본체 렌더러다. 판의 중심은 마커 원점이며 원형 판 반경은1.2m다. 기준 판면은 로컬 z=0, 크림·연두 표식은 -Z 쪽으로 0.12m 이내에 놓인다. 장식 프레임 바깥 반경은 약1.44m이며 하단 일부는 바닥 아래로 들어간다. 코드의 출구 target2는 맵 (0,1.2,82), 반경1.2m다. 콜라이더 생성과 표적 판정은 코드 담당 소유다. 프레임에는 충돌체를 추가하지 않는다.

## 검증과 남은 작업

Blender 4.3.2 백그라운드 생성은 종료 코드0, COOP_SQUISHY_ART_OK 10으로 통과했다. 현재 라이브 Blender MCP는 서버 미연결이며 공유 씬 변경은 수행하지 않았다.

`blender.exe -b -t 4 --python-exit-code 1 --python Tools/CoopAdventure/SquishyArt/build_art.py`

전용 검증 경로는 .codex/CoopSquishyArtVerify이며 전용 TMP/TEMP를 사용한다. Unity 6000.1.9f1 프리팹·모델·캡처 검증을 진행한다. 최종 캠페인 SDK·Export와 실제 두 Quest의 집기·협동 버프·던지기·성공 반응 검증은 후속 단계다.
