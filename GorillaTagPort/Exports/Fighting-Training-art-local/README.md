# Fighting Training 로컬 아트 시험판

대표 이미지의 보랏빛 외곽, 따뜻한 조명, 스프링 더미를 실내 아케이드 스파링장으로 옮겼다. 시작 통로에는 밝은 초록색 화살표와 바닥 표지를 두고, 링 앞쪽은 열어 두었다. 로프와 관중석은 통과 가능한 시각 장식이다. 램프와 주변 명암에는 버텍스 색을 사용한다.

## 소스와 재생성

- [FightingTraining.blend](../../Tools/FightingTraining/FightingTraining.blend)에는 수정 가능한 파츠와 재질이 들어 있다.
- [build_fighting_training.py](../../Tools/FightingTraining/build_fighting_training.py)가 Blender 씬과 Unity용 `.fightmesh` 다섯 개를 다시 생성한다. 파라미터나 배치 변경은 이 스크립트에 반영한다.
- Unity 6000.1.9f1에서 FightingPort 씬을 열고 **Tools > Port Maps > Apply Fighting Training Art**를 실행하면 [FightingPort.unity](../../Assets/Scenes/FightingPort.unity)의 기존 플레이 오브젝트에 아트를 적용한다.
- 더미는 라운드 리셋 좌표 `(0, 1, 10)`에 배치했다. 기존 `Opponent`의 단일 MeshRenderer에 명암이 들어간 회색 메시를 쓰므로 기본 파랑과 예고 빨강 모두 눈·글러브·가슴 표식이 드러난다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/FightingTraining/build_fighting_training.py
```

## 공용 빌더 합류 지점

`SevenPortBuilders.Build(string name)`의 `PortBuildCommon.AttachLuau(...)` 뒤, `SaveAndRegister(scene, path)` 직전에 아래 한 줄을 둔다. `FightingArtVerify`의 복사본에 이 연결을 적용했다. 공용 빌더에서 Fighting 씬을 재생성한 뒤에는 이 한 줄을 병합하거나 Fighting 전용 메뉴를 다시 실행한다.

```csharp
if (name == "Fighting") FightingTrainingArt.Apply(content);
```

## 검증 재현

1. Fighting 전용 Unity 프로젝트 복사본에 기존 Fighting 기준 씬, 현재 Fighting 아트, 위 빌더 연결을 넣는다. [FightingTrainingVerify.cs](../../Tools/FightingTraining/FightingTrainingVerify.cs)를 복사본의 `Assets/Editor/FightingTraining/`에 넣는다.
2. Unity 6000.1.9f1 배치에서 `-executeMethod FightingTrainingVerify.CaptureAndCheck`를 실행한다. 카메라 렌더링을 위해 그래픽을 활성화한다. 스크립트는 출입문, CUSTOM TextAsset과 콜라이더 서명, 바닥 지지, 타격 경로의 공간을 확인한다. 입구와 타격 위치의 전후 캡처를 복사본 `media/`에 쓴다.
3. Unity를 시작하기 전에 프로세스 환경 변수 `TEMP`와 `TMP`를 복사본 아래의 Fighting 전용 폴더로 지정한다. SDK는 기본 임시 폴더를 다른 맵과 공유한다. 복사본에서 `-executeMethod FightingTrainingVerify.ExportQuest`로 SDK Validation과 패키징을 실행한다. 캡처부터 내보내기까지 한 번에 실행하려면 `-executeMethod FightingTrainingVerify.VerifyAndExport`를 사용한다. 비교 컷은 눈높이 1.5m 전후로 설정했으며 SDK가 내보낼 때 제거하는 Virtual Stump 미리보기를 양쪽에서 제외한다. 붉은 컷에는 Luau가 사용하는 예고 색과 같은 값을 렌더러에 적용한다.

Quest에서는 Virtual Stump에서 처음 들어오는 방향과 초록 시작 신호, 양손 앞쪽 펀치·가드의 편안함, 실제 빨간 예고와 카운터, 프레임을 확인한다.

## 최종 검증 결과

2026-11-18 기록 기준 Unity 6000.1.9f1 최종 실행이 종료 코드 0으로 끝났다. SDK Validation 경고·오류 0, Fighting 전용 TMP/TEMP와 출력 폴더에서 Android·Windows ZIP 573,858바이트를 생성했다. ZIP의 CUSTOM 스크립트는 현재 Fighting 소스 조합과 일치한다. 검증된 씬과 모델 메타데이터를 작업 프로젝트에 반영했다.

- `FightingPort.zip`에 Windows 번들 275,674바이트, Android 번들 293,928바이트와 package.json이 들어 있다.
- `logs/FightingValidated.log`에 최종 검사와 패키징 결과, `logs/Blender.log`에 모델 생성 결과를 보관했다.
- `media/01-entry-before.png`와 `02-entry-after.png`가 입구 비교, `03-stance-before.png`와 `04-stance-after.png`가 타격 위치 비교다. `05-stance-windup-preview.png`는 붉은 예고 시각 확인, `06-ring-after.png`는 눈높이 링 전경이다.
- 입구 캡처 눈높이 1.5m, 타격 위치 1.52m, 시야각 66도다. Quest의 실제 출입·손 조작·공격 타이밍·성능 검증은 남아 있다.
