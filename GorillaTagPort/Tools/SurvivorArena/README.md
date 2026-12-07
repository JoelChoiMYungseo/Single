# Survivor Arena 로컬 아트

[대표 이미지](../../Exports/Covers/Survivor-key-art.jpg)의 호박색 등불, 바위와 수풀, 뿔 달린 붉은 적을 숲 경기장에 옮겼다. 외곽의 침엽수는 세 겹으로 배치했다. 중앙은 기존 경기장 크기로 열어 두고 경계 등불 주변의 색은 바닥 메시의 정점에 굽는다.

## 소스와 재생성

- `SurvivorArena.blend`에 숲, 바닥과 초록 화살표, 등불, 적의 메시와 눈높이 미리보기 카메라를 정리했다.
- Blender 4.3에서 다음 명령을 실행하면 이 폴더의 Blender 씬과 `Assets/Port/SurvivorArena/`의 FBX 4개, SDK 스카이박스를 재생성한다. 절대 경로를 사용하면 실행 중인 Blender와 별도로 작업할 수 있다.

  ```powershell
  & 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' --background --factory-startup --python-exit-code 12 --python (Resolve-Path Tools/SurvivorArena/build_survivor_arena.py).Path
  ```

- Unity에서 **Tools > Port Maps > Apply Survivor Arena Art**를 실행하면 씬에 아트를 적용한다. 기존 `Entry`, `ArenaFloor`, `ArenaPost_0..3`의 콜라이더를 사용한다. `Enemy_1..8`의 기존 렌더러에 적 모델을 배정하므로 Luau가 이동과 표시 여부를 제어하는 오브젝트 이름이 유지된다.

## 공용 빌더 연결

`SevenPortBuilders.Build`에서 `PortBuildCommon.TrialEntrance(content)` 다음에 있는 `PortMapArt.DressCourse(content, name)` 호출을 아래 분기로 바꿔 검증 복사본에서 시험했다. 공용 빌더를 합칠 때 같은 지점을 사용한다.

```csharp
if (name == "Survivor") SurvivorArenaArt.Apply(content);
else PortMapArt.DressCourse(content, name);
```

## Unity 검증

전용 검증 복사본의 `Assets/Editor/`에 `SurvivorArenaVerify.cs`를 복사한다. Unity **6000.1.9f1**에서 `-batchmode -quit -force-d3d11`로 `-executeMethod SurvivorArenaVerify.CompareBuild`를 실행하면 공용 빌더 호출 지점을 시험하고 `SurvivorQA/`에 전후 캡처를 저장한다. 전후 비교에는 아트 적용 전 씬이 필요하다. `SurvivorArenaVerify.Apply`로 메뉴와 적용 후 검사만 반복할 수 있다.

`SurvivorArenaVerify.Export`는 프로젝트의 SDK 내보내기 어댑터에서 Survivor 하나를 지정한다. Android·Windows Build Support를 설치한 같은 버전으로 검증 복사본에서만 실행한다. Unity 자식 프로세스의 `TMP`, `TEMP`를 검증 복사본의 `SurvivorTemp` 절대 경로로 지정한다. 이 메서드는 해당 경로를 확인하고 ZIP을 `SurvivorQA/SurvivorPort.zip`으로 출력한다.

캡처는 눈높이 1.62 m에서 찍고, 교전 컷은 두 적을 카메라 가까이 옮겨 얼굴과 실루엣을 확인한다. 캡처를 위한 배치는 씬에 저장하지 않는다. [캡처와 검증 기록](../../Exports/Survivor-Arena-art-local/README.md)
