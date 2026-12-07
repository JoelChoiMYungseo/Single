# Magnetic Run 아트 시험판

## 소스와 재생성

- `MagneticLab.blend`에는 입구, 3개 자력 시험 베이, 금속 타깃, 출구를 컬렉션별로 담았다. 씬의 카메라는 입구 눈높이 프레이밍을 위한 것이다.
- `build_lab.py`는 Unity 기준 미터 좌표로 메시를 만들고 Blender 씬과 `Assets/Port/MagneticRun/Models/MagneticLab.fbx`를 함께 다시 쓴다. `LabPalette.json`에서 Blender와 Unity의 색을 관리한다. 재생성할 변경은 스크립트나 팔레트에 반영한다.
- `Assets/Editor/MagneticRunArt.cs`는 FBX에 공식 Gorilla Tag 셰이더를 할당하고, 새 장식을 기존 `MagneticPortContent` 아래에 배치한다. 동일한 아트를 여러 번 적용해도 장식 루트는 하나만 생성된다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' -b --factory-startup --python-exit-code 1 --python Tools/MagneticRun/build_lab.py
```

Unity 6000.1.9f1에서 **Tools > Magnetic Port > Build Map**을 실행하면 아트를 포함한 씬을 재생성한다. `Assets/Editor/MagneticPortBuilder.cs`의 `Build()`는 시작·목표 오브젝트 생성 후, Luau 연결 및 씬 저장 전에 `MagneticRunArt.Dress(content);`를 호출한다. 이 연결은 별도 `MagneticArtVerify` 프로젝트에서 먼저 실행하고 검증했다. **Tools > Magnetic Port > Apply Lab Art to Open Scene**은 열린 Magnetic 씬의 아트만 다시 적용한다. 이 명령으로 적용한 씬을 유지하려면 저장한다.

## 2026-11-18 검증 결과

Blender MCP로 공유 씬 읽기에 성공했다. 모델은 공유 Blender 상태와 분리한 배치 프로세스에서 생성했다. Unity 검증은 `C:/Users/USER/Single/MagneticArtVerify` 복사본에서 Unity 6000.1.9f1로 실행했다.

- 모델 74개 메시, 17,560삼각형. 아트 재적용 후 루트 1개를 확인했다.
- 기존 콜라이더 9개의 이름, 중심, 크기와 트리거 상태가 일치했다. 중앙 손 동선, 바닥과 세 타깃에 대한 양손 정면·측면 레이캐스트 12회가 통과했다.
- 공식 SDK Validation은 오류·경고 메시지가 없었다. Windows·Android 번들 및 `package.json`을 포함한 [로컬 ZIP](../../Exports/Magnetic-Run-art-local/MagneticPort.zip)을 생성했다. ZIP 크기는 215,367바이트이며 SHA-256은 `285FE5246533F4CB1BD8BF4A0DC5B7C3C897E625F0D9173FBDC83C705EEDD7B7`이다.
- [Unity 캡처·충돌 로그](../../Exports/Magnetic-Run-art-local/Unity-Capture.log)와 [SDK 패키징 로그](../../Exports/Magnetic-Run-art-local/Unity-Export.log)를 저장했다.

검증 실행 도구 `run_unity.ps1`은 Unity 프로세스에 `MagneticArtVerify/TempMagneticArt`를 TMP와 TEMP로 전달한다. SDK 출력은 검증 프로젝트의 `Exports/PortSuite-<timestamp>`에 생성된다.

```powershell
./Tools/MagneticRun/run_unity.ps1 -Action RecaptureSavedScene
./Tools/MagneticRun/run_unity.ps1 -Action ExportQuest
```

`CaptureAndCheck`는 기존 아트와 비교하는 최초 검증용이다. 검증 복사본의 입력 씬에 아트 적용 전 버전을 복원한 뒤 실행한다. 결과 씬과 캡처를 다시 생성하며, 저장된 최종 씬만 촬영할 때는 `RecaptureSavedScene`을 쓴다.

## 비교 시점

카메라는 모두 Unity에서 높이 1.47m로 고정했다. 입구는 공식 문 앵커에서 코스 방향으로 1.25m 들어온 위치다. 첫 타깃과 출구를 바라보는 사진도 같은 위치와 시야각으로 전후를 비교할 수 있다.

- 입구 [기존](../../Exports/Magnetic-Run-art-local/media/before-entry.png) · [아트 적용](../../Exports/Magnetic-Run-art-local/media/after-entry.png)
- 첫 타깃 [기존](../../Exports/Magnetic-Run-art-local/media/before-first-target.png) · [아트 적용](../../Exports/Magnetic-Run-art-local/media/after-first-target.png)
- 출구 [기존](../../Exports/Magnetic-Run-art-local/media/before-exit.png) · [아트 적용](../../Exports/Magnetic-Run-art-local/media/after-exit.png)

## Quest에서 확인할 동작

1. Virtual Stump에서 CUSTOM으로 입장한다. 입장 방향으로 초록 화살표와 안내가 보이는지, 몸을 전진시키면 `ENTRY_START`와 `START`가 이어지는지 확인한다.
2. 첫 타깃의 정면과 측면을 양손으로 번갈아 겨눈다. 당김·밀기 방향과 힘, 진동, 타깃과 손의 체감 접촉을 확인한다.
3. 세 베이의 중력 변화와 자력 판정, 출구와 레벨 진행, Quest 프레임 페이싱을 확인한다.
