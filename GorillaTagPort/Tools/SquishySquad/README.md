# Squishy Squad 아트

2026-12-10 현재 릴리스 기준은 독립2인 역할분담 협동2.0.0-coop-qa다. 최종 아트는 동결됐고 [파일·해시·적용 순서·14장 캡처](../../Reports/Squishy/ArtCoop/STATUS.md)를 따른다. 실제 SquishyCoopMarkers.Build(content) 뒤 SquishySquadArt.Apply(content)를 호출한다. 과거 솔로1.3.2 소스/산출물은 보존 기록이다.

| 소스 | 역할 |
| --- | --- |
| [SquishySquad.blend](SquishySquad.blend) | 컬렉션별로 편집 가능한 Blender 씬. 아군, 목표물, 기둥은 입구 앞에 따로 놓아 비교할 수 있다. |
| [build_art.py](build_art.py) | Blender 씬과 Unity용 FBX·하늘 텍스처를 다시 생성하는 소스. 형상, 색상, 배치 좌표를 여기서 수정한다. |
| [Models](../../Assets/Port/SquishySquad/Models/) | 입구, 착지 구역, 좌·우·후면 사탕 배경, 아군, 목표물, 경기장 기둥에 쓰는 모델. FBX에는 재질별 색과 면 음영을 버텍스 색으로 굽는다. |
| [SquishySquadArt.cs](../../Assets/Editor/SquishySquadArt.cs) | FBX 가져오기와 맵 전용 Unity 배치. 원래 겹치는 장식의 렌더러를 끄고 기존 아군·목표물의 렌더러에 모델을 연결한다. |
| [SquishySquadVerification.cs](SquishySquadVerification.cs) | 검증 복사본 전용 Unity 배치 진입점. 시점 비교와 Quest 내보내기에 사용한다. |

Blender 4.3에서 스크립트를 실행하면 두 결과물인 `.blend`와 Unity 모델이 갱신된다. `.blend`에 가한 수동 수정은 필요한 경우 스크립트에도 옮긴다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' -b -t 4 --python-exit-code 1 --python Tools/SquishySquad/build_art.py
```

Unity에서 `SquishyPort.unity`를 열고 **Tools > Port Maps > Apply Squishy Squad Art to Open Scene**을 실행하면 맵 전용 아트를 배치해 씬을 저장한다. 원본의 입장 문 및 콜라이더와 Luau가 찾는 `Ally`, `Enemy_1…8`, `SquishyStatus`는 그대로 참조한다. 바닥의 연두색 외곽은 `|x| ≤ 9`, `9 ≤ z ≤ 27`인 착지 판정에 맞췄다. 원은 던질 방향을 보여 주는 표식이다.

## 빌더 연결과 검증 복사본

`SevenPortBuilders.Build(string name)`에서 `PortMapArt.DressCourse(content, name);` 바로 다음, `AttachLuau`와 저장 이전에 합친다.

```csharp
if (name == "Squishy") SquishySquadArt.Apply(content);
```

비교 검증에는 프로젝트의 `Assets`, `Packages`, `ProjectSettings`, `Plugins`를 별도 `SquishyVerify` Unity 프로젝트로 복사한다. 위 호출을 복사본에만 연결하고 비교 중 기존 빌드도 만들 수 있게 조건에 `&& SquishySquadVerification.IncludeArt`를 붙인다. `SquishySquadVerification.cs`를 복사본의 `Assets/Editor`에 둔다. 비교를 다시 시작할 때는 본 프로젝트의 원래 `SquishyPort.unity`를 복사본에 가져와 기존 스카이박스 상태에서 시작한다.

`verify.ps1`을 `-Action Compare`, 이어서 `-Action CaptureAndExportQuest`로 실행한다. 저장된 씬을 새 Unity 프로세스에서 다시 열어 최종 캡처를 생성한다. 내보내기만 재시도할 때는 `-Action ExportQuest`를 사용한다. 실행기는 프로세스의 TMP/TEMP를 `SquishyVerify/TempSquishySDK`로 지정한다. 결과 ZIP은 `SquishyVerify/Exports/SquishySquad-art-local`에 생성한다.

전후 캡처는 같은 카메라 위치와 눈높이 1.62m를 사용한다. 입장 화면 다음 두 장은 레벨 1의 Luau 목표 위치와 표시 상태를 Unity에 재현해 촬영한다. Quest에서는 Virtual Stump에서 들어올 때 화살표 방향이 자연스러운지, 오른손 집기와 왼손 당기기가 읽히는지, 던진 아군이 초록 경계 안에 들어갈 때 목표물과 구분되는지 확인한다.
