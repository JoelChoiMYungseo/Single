# Plunger Launch 로컬 아트 시험판

대표 이미지의 주황 소켓과 청색 조명이 있는 정비 터널을 Blender 4.3.2에서 제작했다. 터널은 리브·벽·데크·피스톤·공급관을 구획별로 묶는다. 소켓 한 모델을 다섯 번 배치하고, 좌우에 따라 회전시켜 입구 쪽과 통로 안쪽 모두에서 주황색 링이 보이게 했다.

- [PlungerLaunch.blend](PlungerLaunch.blend)에서 구획별 원본 메쉬를 편집할 수 있다.
- [build_tunnel.py](build_tunnel.py)가 작업용 `.blend`와 [Unity용 FBX 두 개](../../Assets/Port/ArtModels/PlungerLaunch/)를 생성한다. 절차를 다시 실행하면 생성 파일을 덮어쓴다. Blender에서 수동으로 편집한 내용도 스크립트에 반영하면 다시 생성할 수 있다.
- [PlungerLaunchArt.cs](../../Assets/Editor/PlungerLaunch/PlungerLaunchArt.cs)는 FBX를 모델 프리팹으로 인스턴스화한다. 툴 메뉴 **Tools > Port Maps > Apply Plunger Launch Art**를 실행하면 기존 [PlungerPort.unity](../../Assets/Scenes/PlungerPort.unity)에 적용된다.

프로젝트 루트에서 PowerShell로 재생성한다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' -b --factory-startup --python-exit-code 1 --python Tools/PlungerLaunch/build_tunnel.py
```

## 공용 빌더 연결 위치

공용 빌더를 통합할 때 [SevenPortBuilders.cs](../../Assets/Editor/SevenPortBuilders.cs)의 `Build(string name)` 안에서 `PortMapArt.DressCourse(content, name);` 바로 다음에 이 한 줄을 추가한다. 검증 복사본에서는 이 위치가 `BuildPlunger()`에서 실행된다.

```csharp
if (name == "Plunger") PlungerLaunchArt.Apply(content);
```

`Anchor_0`~`Anchor_4`의 기존 박스는 규칙이 참조하는 좌표와 판정을 유지한다. 주황 링의 맨 앞면은 박스 표면에서 2mm 안쪽이다. 피스톤·리브·배관·화살표는 렌더링 전용이며, 데크의 충돌은 기존 바닥이 담당한다. 칠이 단순해도 Quest에서 읽히도록 스크립트가 FBX 버텍스 컬러에 기본 명암을 굽고 SDK UberShader를 사용한다.

## 검증 재현

독립 프로젝트에 `Assets`, `Packages`, `ProjectSettings`를 복사하고, 위 빌더 연결을 그 복사본에 적용한다. 원본 비교 캡처에는 아트 변경 전의 씬이 필요하다. 이 시험의 기준 씬은 검증 프로젝트의 `Baseline/PlungerPort.unity`에 있다. 이것을 복사본의 `Assets/Scenes/PlungerPort.unity`에 복원한 뒤 [PlungerLaunchVerification.cs](PlungerLaunchVerification.cs)를 복사본의 `Assets/Editor/PlungerLaunch/`에 복사한다.

Unity 6000.1.9f1에서 `-batchmode -quit -force-d3d11 -executeMethod PlungerLaunchVerification.Run`은 원본과 아트를 적용한 씬을 같은 시점으로 촬영한다. `PlungerLaunchVerification.Export`는 기존 SDK 배치 경로로 Plunger 하나를 검증하고 패키징한다. 결과물과 실기기 확인 순서는 [로컬 시험판](../../Exports/Plunger-Launch-art-local/)에 있다.

[export_local.ps1](export_local.ps1)을 PowerShell 7에서 실행하면 검증 복사본의 `PlungerTemp`를 해당 Unity 프로세스의 TMP/TEMP로 지정한다. SDK의 실제 임시 경로가 그 폴더 아래인지 검사한 뒤 Plunger 하나를 `PlungerArtVerify/Exports/PortSuite-<UTC 시각>/`에 내보낸다. 다른 위치의 검증 복사본은 `-VerificationProject` 인수로 지정할 수 있다.
