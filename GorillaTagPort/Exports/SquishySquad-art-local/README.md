# Squishy Squad 로컬 아트 시험판

파스텔 장난감 경기장에 둥근 간판, 사탕 바위와 소용돌이 막대사탕, 분홍색 토끼 아군과 보라색 목표물을 배치했다. 초록 착지 구역은 기존 판정인 가로 18m, z=9~27m에 맞춘 사각형이며 원형 표식이 중앙 조준 방향을 보여 준다.

- [Unity 씬](../../Assets/Scenes/SquishyPort.unity)
- [Blender 씬](../../Tools/SquishySquad/SquishySquad.blend)
- [재생성 소스와 빌더 호출 위치](../../Tools/SquishySquad/README.md)
- [로컬 시험 ZIP](SquishyPort.zip)

| 눈높이 1.62m 시점 | 기존 | 시험판 |
| --- | --- | --- |
| 입장 | [기존 입장](media/before-01-entry.png) | [간판과 초록 화살표](media/after-01-entry.png) |
| 아군 집기 | [기존 아군](media/before-02-pickup.png) | [분홍 아군과 초록 구역](media/after-02-pickup.png) |
| 착지 구역 | [기존 경기장](media/before-03-landing.png) | [착지 경계와 목표물](media/after-03-landing.png) |

캡처는 Unity 6000.1.9f1의 같은 카메라 좌표·화각으로 촬영했다. 집기·착지 화면의 목표물 위치와 표시 수는 레벨 1을 에디터에서 재현한 것이다. 입장 시점에서 왼쪽 보조 안내판은 일부가 화각 밖에 있고, 정면 간판의 시작 안내와 바닥 화살표가 보인다.

## 확인 결과

- Blender MCP로 공유 Blender 4.3.2 씬 읽기를 확인했다. 모델링은 별도 백그라운드 Blender에서 수행했다.
- 전용 SquishyVerify 프로젝트에서 빌더 호출을 연결해 재생성했다. 새 아트는 8종 메시, 고유 삼각형 30,324개다. 콜라이더 8개의 위치·크기, 입장 문과 PortOrigin이 전후 일치한다. 바닥 8개 지점과 중앙 손 동선 3개, 아군·초기 목표물까지의 충돌 광선 검사를 통과했다. [검사 결과](after-probes.txt)
- 공식 SDK 검증 메시지 0건. 전용 TMP/TEMP인 SquishyVerify/TempSquishySDK와 전용 출력 경로에서 ZIP을 생성했고 Unity 종료 코드는 0이었다. 내부 번들 빌드 요약에는 Windows·Android 모두 Failure가 기록됐다. ZIP CRC와 두 플랫폼의 실제 씬 오브젝트·메시를 UnityPy로 별도 검사해 아트 포함을 확인했다. Windows의 배경은 정적 배칭으로 합쳐졌고 Android에는 개별 메시가 들어 있다. [내보내기 로그](export-isolated.log) · [번들 검사](bundle-inspection.json)
- ZIP SHA-256은 `7a69325139b6d09b7d53d87c86f7f8b558470557070a63a624a0923d62de0b2a`다.

## Quest 실기기 확인

ADB 기기 목록이 비어 있어 실제 CUSTOM 입장과 플레이는 미검증이다.

1. Virtual Stump에서 입장해 정면 간판·초록 화살표를 따라 시작하고 ENTRY_START를 확인한다.
2. 오른손으로 아군을 집고 왼손으로 볼을 당겨 BUFF를 확인한다. 아군의 양 볼과 귀가 손 시야에서 구분되는지 본다.
3. 초록 외곽의 안쪽·바깥쪽에 던져 LAND 판정과 표시 경계가 일치하는지 확인한다.
4. 세 레벨의 목표물 구분, 재도전, 양손 이동 중 충돌 접촉감과 Quest 프레임 성능을 확인한다.
