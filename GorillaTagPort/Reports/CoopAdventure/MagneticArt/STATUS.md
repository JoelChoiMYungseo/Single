# CoopAdventure Magnetic 아트

2026-11-20. 입구와 자력 다리 실제 저폴리 모델을 제작 중이다.

- 총괄의 최신 확정안은 중앙 단일다리 폭2.6m, 상판y0, mapz13~19다. 다리 구역 원점(0,0,8)에 대해 로컬 중심(0,0,8), 길이6m다.
- 손판은 map(-3,1.2,10)/(3,1.2,24), 구역 로컬(-3,1.2,2)/(3,1.2,16)다. 합류는 mapz26, 구역로컬z18이다. 이전 두다리 x±1.6 제안은 이 최신안으로 교체했다.
- Blender MCP 씬 읽기는 127.0.0.1:9876 연결 실패다. 설치된 Blender 4.3.2 배치 프로세스에서 실제 FBX와 편집 가능한 blend를 생성한다.
- 소스는 Tools/CoopAdventure/MagneticArt/build_factory.py, 모델·팔레트는 Assets/Port/CoopAdventure/Art/MagneticArt/다. 기존 Tools/MagneticRun/build_lab.py의 Assembly 메시 생성기만 재사용한다.
- 공개 훅은 CoopMagneticArt.Apply(Transform parent), 입구는 CoopMagneticArt.ApplyEntrance(Transform parent)를 작성한다. 코드 소유 collider/marker의 이름·transform을 유지하고 시각 자식만 붙인다.
- Unity 눈높이 캡처와 판정면 대조는 전용 CoopMagneticArtVerify 복사본에서 진행 예정이다. 코드 객체 이름의 정확한 prefix와 초기 상태 렌더 계약을 맞추는 중이다.
