# Echo Escape 수정 동굴

`EchoEscape.blend`의 동굴 컬렉션에는 Unity 코스 좌표와 맞춘 세 구간이 있다. 엄폐물과 추적자 컬렉션은 다섯 엄폐물 위치와 추적자의 라운드 시작 위치를 보여준다. Blender 4.3.2에서 생성한 면 색과 삼각형을 `Assets/Port/EchoEscape/EchoCave.meshes.json`에서 Unity로 읽는다. 편집 원본은 `build_echo_cave.py`이며, 자동 생성된 모델과 JSON 에셋은 같은 실행에서 갱신한다.

## 다시 만들기

1. 저장소 루트에서 아래 명령을 실행한다.

   ```powershell
   & 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' -b --factory-startup -t 4 --python-exit-code 1 -P GorillaTagPort/Tools/EchoEscape/build_echo_cave.py
   ```

2. Unity 6000.1.9f1에서 **Tools > Port Maps > Build Echo Escape Art Trial**을 실행한다. `Assets/Scenes/EchoPort.unity`의 콜라이더와 Luau가 참조하는 오브젝트를 사용해 `Assets/Port/EchoEscape/EchoEscapeArtTrial.unity`를 재생성한다. 시험판 씬은 에디터에서도 바로 열 수 있다.
3. 공용 빌더에 합칠 때는 `SevenPortBuilders.Build(string name)` 안에서 `PortMapArt.DressCourse(content, name);` 직후, `AttachLuau` 전 위치에 아래 한 줄을 추가한다. Echo 분기는 기존 지형과 플레이 오브젝트를 만든 다음 아트만 교체한다.

   ```csharp
   if (name == "Echo") EchoEscapeArt.Apply(content);
   ```

## 디자인과 확인 범위

- 암벽, 희미한 보라색 수정, 갱목은 코스 가장자리와 천장을 감싼다. 천장과 배경은 세 구간의 메시로 묶여 있다.
- 엄폐물 다섯 개는 기존 `SoundCover_0..4` 렌더러에 연결한다. 펄스가 없을 때도 박스 충돌이 유지되므로, 바닥의 희미한 윤곽으로 엄폐 자리와 손이 닿을 수 있는 경계를 예고한다.
- 추적자는 낮은 자세와 긴 팔, 적주황 눈으로 구분한다. 입구는 초록 화살표, 탈출 지점은 청록색 수정과 바닥 테두리로 표시한다.

검증을 반복하려면 별도의 Unity 프로젝트에 `Assets`, `Packages`, `ProjectSettings`를 복사한다. 그 복사본에만 위 빌더 호출을 추가하고 `EchoEscapeArtVerify.cs`를 `Assets/Editor`에 넣는다. Unity 6000.1.9f1에서 Android 타깃으로 `-batchmode -quit -executeMethod EchoEscapeArtVerify.Run`을 실행한다. 비교용 `before` 캡처를 반복하려면 먼저 원본 `EchoPort.unity`를 복사본의 동일 위치에 덮어쓴다. 캡처는 해당 프로젝트의 `Evidence` 폴더에 생성된다. 이어서 같은 에디터에서 `EchoEscapeArtVerify.ExportQuest`를 실행해 SDK 검증과 로컬 ZIP 패키징을 다시 확인할 수 있다.
