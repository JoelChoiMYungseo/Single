# Tower Climb 협곡 아트

Blender 원본은 [TowerClimb.blend](TowerClimb.blend)에 있다. `Tower01`, `Tower02`, `Tower03`, `CanyonRim`, `DistantMesas` 컬렉션은 Unity 모델 파일에 대응한다. 사암 샤프트와 아치, 주황색 암벽과 보랏빛 원경은 [대표 이미지](../../Exports/Covers/Tower-key-art.jpg)의 색과 실루엣에서 가져왔다. 밝은 모서리는 발판 상면을 따라가고, 민트색 테두리는 아래에서 보는 정상 패드에도 이어진다. 바닥의 초록 화살표는 세 코스에서 기존 시작 판정선 `z = 3.5`를 향한다.

## 재생성

GorillaTagPort 루트에서 Blender 4.3.2로 실행한다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' -b --factory-startup --python-exit-code 1 --python Tools/TowerClimb/build_tower_climb.py
```

스크립트는 이 폴더의 Blender 파일과 `Assets/Port/TowerClimb`의 OBJ, 큐브맵 입력 PNG, 배치 검증용 JSON을 생성한다. 코스의 치수와 팔레트는 생성 스크립트에서 편집한다. Unity는 각 발판, 정상, 출발 바닥, 입장 다리의 콜라이더를 JSON과 대조한 뒤 아트를 적용한다.

## Unity 연결

Unity 6000.1.9f1에서 **Tools > Tower Port > Build Map**을 실행하면 코스와 협곡 아트를 함께 재생성한다. 기존 씬을 열고 **Tools > Tower Port > Apply Canyon Art**로 아트만 갱신할 수도 있다. [TowerPortBuilder.cs](../../Assets/Editor/TowerPortBuilder.cs)의 코스 생성 직후, `AttachLuau` 직전에 `TowerClimbArt.Apply(content);`를 연결했다. 같은 호출은 검증 복사본에서 먼저 시험했다. 배치, 팔레트, SDK 하늘 참조는 [TowerClimbArt.cs](../../Assets/Editor/TowerClimb/TowerClimbArt.cs)에서 관리한다.

## 로컬 검증 재실행

프로젝트의 `Assets`, `Packages`, `ProjectSettings`를 전용 검증 디렉터리에 복사한다. [TowerClimbVerify.cs](TowerClimbVerify.cs)를 복사본의 `Assets/Editor/TowerClimb`에 넣는다. 전후 비교를 재현하려면 `TowerPort.unity`에 협곡 아트 적용 전 버전을 준비하고 다음을 순서대로 실행한다.

- `-batchmode -quit -force-d3d11 -buildTarget Android -executeMethod TowerClimbVerify.Baseline`은 같은 카메라 구도의 전 캡처와 충돌 기준을 기록한다.
- `-batchmode -quit -force-d3d11 -buildTarget Android -executeMethod TowerClimbVerify.Candidate`는 연결한 빌더를 재실행하고 충돌과 모델 위치를 대조한 뒤 후 캡처를 기록한다.
- `-batchmode -quit -buildTarget Android -executeMethod TowerClimbVerify.ExportQuest`는 기존 SDK 어댑터로 Tower 하나의 Validation과 ZIP 내보내기를 실행한다.

각 Unity 명령에 복사본의 `-projectPath`와 별도의 `-logFile`을 지정한다. 다음 명령은 이전 에디터 프로세스가 종료된 뒤 실행한다. 화면은 `TowerClimbEvidence` 폴더에 저장된다. 눈높이는 바닥 또는 해당 발판 상면에서 약 1.6m로 잡았다. 세 탑 한 컷은 같은 높이의 코스 밖 검토 카메라를 사용한다.

[verify_tower_climb.ps1](verify_tower_climb.ps1)은 전용 `TowerClimbTemp`를 TMP와 TEMP에 지정하고 Unity 프로세스를 순서대로 실행한다. 기본 검증 복사본은 작업공간의 `.codex/TowerClimbVerify`이며 `-ProjectPath`로 지정할 수 있다. `-Steps Baseline,Candidate,ExportQuest`를 지정하면 전체 순서를 실행한다. 패키지는 해당 복사본의 `Exports/PortSuite-<시각>/TowerPort.zip`에 생성된다.

## Quest에서 확인할 동작

CUSTOM 모드에서 문을 통과해 화살표를 따라가며 첫 시작과 추락 후 복귀를 확인한다. 각 코스에서 양손으로 연속 모서리를 짚어 충돌 체감과 시각적 경계가 맞는지 보고, 정상 패드와 다음 코스 패널을 확인한다. 3코스까지 완료하고 협곡 쪽을 바라볼 때의 프레임 안정성을 확인한다.
