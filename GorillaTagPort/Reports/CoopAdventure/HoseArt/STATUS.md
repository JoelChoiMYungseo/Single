# HoseArt 세척·구조 구역

2026-11-20. 모델과 전용 Apply 구현 작성, Unity 눈높이 검증 준비 중.

## 합류 API

`public static CoopHoseArt.Apply(Transform parent)`. parent는 구역 원점 map(0,0,28)의 `CoopHoseContent`이다. 코드의 `CoopHoseBuilder.Build(parent)`가 먼저 게임 마커와 콜라이더를 만든 뒤 호출한다. 별도 입구/출구 훅은 없다. 부모 아래 `HoseArtContent`만 재생성하고, 동적 대상의 직접 MeshFilter/Renderer를 교체한다. 적용 전 생성된 마커 이름·transform·콜라이더와 코드의 visibility 상태를 유지한다.

| 코드 마커 | 구역 로컬 중심 | 아트와 상태 |
|---|---|---|
| WashDirt_1/2 | (±1.4,1.35,9) | 갈색 오염 커버. 세척 중 setColor 가능, 노출되면 커버 숨김 |
| RescueHandle_1/2 | (±1.4,1.25,8.68) | 노랑 원형 손잡이. 초기 숨김, 노출 시 표시. 중심 반경 .35m에서 잡고 -Z .35m 당기기 |
| RescueGate | (0,1.35,11.2) | 크림/주황 봉형 문. 두 잠금 완료 시 숨김 또는 코드의 열림 동작 |
| RescueStatus | (0,2.7,6.5) | 코드의 TextMesh. 배경 보드와 타이틀을 아트가 제공 |

친구 감금 중심 map(0,1.1,40.3), 구역 로컬(0,1.1,12.3). 케이스는 로컬(0,0,12.3)에 배치한다. 친구 모델·소유권·구조 뒤 받침은 Squishy 담당이다. 미리보기에서만 친구 위치를 대역으로 표시할 수 있다.

좌우 역할 패드는 local(±2.7,0,6.8), 크기2.45×2.3m. 두 패드와 잠금 사이에는 시야를 가리는 벽을 두지 않는다. 1단계 A WASH/B PULL, 2단계 B WASH/A PULL을 각 잠금 위에 표시한다. 실제 조작은 손 접촉/당김이며 패드는 역할 안내 시각이다.

## 변경 파일과 의존성

- `Tools/CoopAdventure/HoseArt/build_rescue_bay.py`, `HoseRescue.blend`
- `Assets/Port/CoopAdventure/Art/HoseArt/*.fbx`
- `Assets/Editor/CoopAdventure/CoopHoseArt.cs`
- 기존 `Tools/HoseCleaner/build_wash_bay.py`의 Parts 저폴리 메시·배관·FBX 내보내기 구현을 import해 재사용한다.
- 공식 GorillaTag/UberShader, PortBuildCommon.Text/Cube, 코드 담당의 게임 마커가 필요하다.
- CONTRACT.md v1의 원점·코드/아트 분리·역할색을 확인했다. 정확한 앵커는 HoseCode/STATUS.md의 제안을 그대로 채택했다.

## 검증

- Blender MCP 현재 연결 실패(127.0.0.1:9876). 공유 메모리 씬을 편집하지 않고 Blender4.3.2 배치를 사용했다.
- 생성 명령은 프로젝트 루트에서 `blender.exe -b --factory-startup --python-exit-code 1 --python Tools/CoopAdventure/HoseArt/build_rescue_bay.py`이다. FBX 8개와 .blend 저장 성공.
- Unity6000.1.9f1 전용 검증 복사본에서 상태별 눈높이 캡처, 재적용, 코드 마커·콜라이더 보존 및 파트너 시야·손 당김 공간 검증을 진행한다.
- 캠페인 통합 SDK Validation/Export와 실제 Quest2대 입력·시간·성능 검증은 통합 및 실기기 단계에 남아 있다.
