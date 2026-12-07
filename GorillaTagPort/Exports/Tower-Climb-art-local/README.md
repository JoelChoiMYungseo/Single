# Tower Climb 협곡 아트 로컬 시험판

2026-11-18에 Unity 6000.1.9f1에서 검증했다. 높이가 다른 세 탑은 20·24·28개 발판을 가지며 정상 상면 높이는 13.5·16.1·18.7m다. 사암 블록, 밝은 발판 모서리, 초록 시작 화살표와 민트색 정상 패드 테두리를 추가했다. 붉은 깃발이 걸린 아치와 층리 암벽, 보랏빛 원경은 기존 대표 이미지의 협곡 유적 구성을 따른다.

## 확인한 화면

- [입장 눈높이](media/after/01-entry.png)에서 초록 화살표, 첫 발판과 안내판을 확인했다.
- 세 탑을 함께 보는 검토 카메라는 바닥 높이에서 1.6m이며 코스 밖에 배치했다. [이전](media/before/02-three-towers.png)과 [이후](media/after/02-three-towers.png)를 같은 구도로 비교할 수 있다.
- [등반 중 손 접근 시야](media/after/03-grip.png)에서 발판 모서리와 기둥 사이를 확인했다.
- [정상 눈높이](media/after/04-summit.png)에서 초록 정상 상면과 다음 코스 패널을 확인했다.

Unity 배치모드에서 첫 카메라의 재질 버퍼가 준비되기 전에 캡처하면 색이 한 재질로 표시됐다. 최종 캡처는 카메라 렌더 요청을 먼저 두 번 수행해 색이 정상 표시되는 것을 확인했다. 전후 비교는 초기 버퍼 문제의 영향을 받지 않은 세 탑 전체 구도를 기준으로 한다.

## 모델과 연결

공유 Blender MCP는 Blender 4.3.2의 현재 씬을 실제로 읽었다. 모델 제작은 전용 백그라운드 Blender에서 실행했다. 원본은 [TowerClimb.blend](../../Tools/TowerClimb/TowerClimb.blend), 재생성 소스는 [build_tower_climb.py](../../Tools/TowerClimb/build_tower_climb.py)에 있다. 모델과 재질은 `Assets/Port/TowerClimb`, 씬은 `Assets/Scenes/TowerPort.unity`에 저장했다.

타워 전용 `TowerPortBuilder.Build()`에서 코스 생성 직후 `TowerClimbArt.Apply(content)`를 호출한다. 이 호출은 `AttachLuau` 직전이며 전용 검증 복사본에서 시험한 뒤 반영했다. `Tools/TowerClimb/README.md`에 재생성·검증 절차를 적었다.

## 검증 결과

- Unity 6000.1.9f1의 Android 타깃에서 빌더 재실행과 C# 컴파일을 통과했다.
- 입장 문은 PortOrigin 기준 위치 (0, 0, 0), 전방 +Z다. 바닥 27곳, 발판·정상·입장 다리 상면 79곳, 반지름 7cm 손 접근 SphereCast 72곳을 통과했다.
- 콜라이더 이름·좌표·회전·치수·레이어·활성 상태를 기존 씬과 대조했다. 아트 메시의 축과 마지막 발판 높이도 확인했다.
- 새 아트는 삼각형 18,766개와 렌더러 42개다. [기하 검사 기록](geometry.txt)과 [Unity 로그](logs/Unity-capture-and-geometry.log)를 남겼다.
- 공식 SDK ValidateMap과 패키징에서 오류·경고 메시지 0개를 확인했다. SDK가 준비한 내보내기 씬에 코스 콜라이더 79개와 아트 렌더러가 유지되는 것도 확인했다. [SDK 로그](logs/SDK-Quest-export.log)
- 전용 검증 복사본은 `.codex/TowerClimbVerify`이고, 마지막 내보내기는 하위 `TowerClimbTemp`를 TMP와 TEMP에 지정했다. 패키지 출력도 이 복사본의 Exports에 생성했다.
- [TowerPort.zip](TowerPort.zip)은 406,482바이트다. Windows·Android 번들과 Tower의 CUSTOM 스크립트가 포함되며 ZIP CRC를 확인했다. SHA-256은 `575FB544D1E0331DED59AC5825EA4A9B96A048FA1774786F2367DC36744E60AA`다.

## 남은 실기기 확인

Quest에서 CUSTOM 모드로 입장해 문과 화살표가 보이는지, 세 코스의 발판을 양손으로 짚을 때 모서리 표시가 손 감각과 맞는지 확인한다. 추락 복귀, 초록 정상 진입과 다음 코스 패널, 세 코스 완료, 협곡 방향을 볼 때의 프레임 안정성은 헤드셋에서 확인해야 한다. 이 로컬 시험판의 Quest 플레이 결과는 아직 없다.
