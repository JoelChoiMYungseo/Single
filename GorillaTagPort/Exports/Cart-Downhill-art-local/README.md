# Cart Downhill 로컬 아트 시험판

2026-11-18에 검증했다. Blender MCP는 4.3.2 라이브 씬 읽기로 연결을 확인했고, 모델링은 독립 Blender 배치 프로세스에서 수행했다. 대표 이미지의 노을·협곡·금빛 레이스 게이트를 바탕으로 바위 협곡, 소나무와 폭포, 호버보드 정비소, 골드 01·청록 02·코랄 03 게이트를 만들었다. 서로 다른 게이트 실루엣과 바닥 유도로 좌·우·좌 판정 위치를 표시한다.

- [플레이어 눈높이 비교](media/before-after.jpg)
- [입장](media/after-01-entry.png), [정비소](media/after-02-workshop.png), [지급점](media/after-07-pickup-pad.png)
- [로컬 시험 ZIP](CartPort.zip)
- [재생성·Unity 연결](../../Tools/CartDownhill/README.md)
- [Quest 실기기 순서](QUEST-QA.md)

검증 프로젝트는 사용자 로컬 Temp의 CartDownhill-ArtVerify이며 Unity 6000.1.9f1을 사용했다. SDK 프로세스의 TMP/TEMP는 이 프로젝트 아래 CartTemp, ZIP 출력은 Exports/CartOutput-20261118-004641로 지정했다.

## 확인한 결과

| 항목 | 결과 |
| --- | --- |
| Blender 원본 | Tools/CartDownhill/CartDownhill.blend 및 build_cart.py, FBX와 하늘 재생성 |
| Unity 아트 | 9개 메시, 10,995 삼각형, 재적용 후 프리팹 1개, 추가 Collider 0개 |
| 게임플레이 대조 | 입구·PortOrigin·지급점·기존 BoxCollider·게이트 판정 좌표 및 Luau SHA-256 일치 |
| 입장 통로 | 캡슐 검사 2개 통과. 초록 화살표와 안내판 캡처 확인 |
| 손 동선·트랙 | 5개 가로 위치 × 122개 진행 위치에서 반지름 16cm 구체 여유 공간 및 바닥 레이캐스트 통과 |
| 목표 시야 | 눈높이 7개 위치의 전후 캡처. 3개 게이트·번호·진행 방향과 도착선 확인 |
| 공식 SDK Validation | 메시지 0건 |
| Windows·Android ZIP | SDK 종료 코드 0, 두 UnityFS 번들 재파싱, 158개 오브젝트씩 확인 |
| 번들 포함물 | Cart 단일 시작 씬, 아트 9종, SDK UberShader, CUSTOM 모드 및 로컬 최대 1인 확인 |
| 패키지 무결성 | ZIP CRC 및 포함 Luau 원문 대조 통과. 상세 package-validation.json |
| Quest 실기기 | ADB 기기 목록 비어 있음. 실제 입장·보드 지급·주행·양안 가독성·프레임 미검증 |
| mod.io | 별도 요청 대기 |

ZIP SHA-256은 `3724c3875e992ad7aad853607d562ef911dfce93ea741dfd79574f33dfed347f`이다.

`art-validation.log`에 메시별 수치, 충돌 검사와 Luau 해시를 기록했다. `sdk-validation.log`에 SDK 호출과 번들 생성 결과를 남겼다. 해당 Unity 로그에는 두 번들의 내부 Build Finished가 Failure로 표시된 줄도 있다. 최종 SDK 패키징은 오류 메시지 0건과 종료 코드 0을 반환했고, 생성된 두 번들을 독립적으로 재파싱해 아트와 셰이더를 확인했다.

소스 CartPortBuilder의 아트 호출을 CartDownhillArt.Apply로 연결했다. 공용 소스의 빌더·Luau 변경 없이 Cart 전용 프리팹과 모델을 적용했다. SDK 내보내기 설정의 변경은 검증 복사본에서 수행했다. 소스 Cart 씬·프리팹·메타 파일은 검증된 복사본에서 반영했다.

캡처는 에디터 렌더이며 투명한 SDK 프리뷰 도형이 보인다. 실제 보드 지급 오브젝트는 SDK가 게임에서 생성한다. 폭포와 하늘은 정적 아트다. 손 여유 공간 검사는 정적인 구체·캡슐 근사치이며 주행 중 실제 손 스윕과 보드 물리는 Quest에서 확인한다.
