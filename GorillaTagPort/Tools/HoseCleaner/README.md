# Hose Cleaner 아트 소스

2026-12-09 독립 2인 협동 아트는 HoseCleanerCoopBuilder.Build(content)가 만든 Ready/Pump/Next/StationStatus 마커에 HoseCleanerWashBay.Apply(content)를 호출해 적용한다. 최신 인계와 캡처·검증 해시는 Reports/HoseCleaner/ART_REVIEW.md에 있다.

펌프·준비 바닥선은 Blender4.3에서 build_coop_pump.py를 실행해 다시 만든다. HoseSupplyPump.blend와 Assets/Port/HoseCleaner/HoseSupplyPump.fbx, HoseReadyPad.fbx를 출력한다. 펌프 원점은 y1.1m 코드 접촉 마커의 손잡이 중심이다.

협동 아트 검증은 Tools/HoseCleaner/HoseCleanerCoopArtReview.cs를 전용 복사본의 Assets/Editor로 복사해 HoseCleanerCoopArtReview.Review를 실행한다. 실제 CoopBuilder 파일이 필요하다. TMP/TEMP와 SDK cache는 해당 복사본 전용으로 지정한다. LegacyRuntime.ttf와 기존 공식 GUI/Depth Text Shader를 쓰는 HoseDepthText.mat의 재질 참조·characterSize를 최종 폰트 연결에서 유지한다.

`HoseCleaner.blend`에는 세척장과 오염판이 별도 컬렉션으로 들어 있다. 반복되는 베이, 밸브, 걸쇠, 배수 그레이팅과 판의 색 농담은 `build_wash_bay.py`에서 관리한다. 세척장은 기존 8m 코스와 5개 판의 위치를 기준으로 배치했다.

## 다시 생성하기

GorillaTagPort에서 Blender 4.3을 백그라운드로 실행한다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' -b --factory-startup --python-exit-code 1 --python Tools/HoseCleaner/build_wash_bay.py
```

스크립트가 `Assets/Port/HoseCleaner/WashHall.fbx`, `WashPlate.fbx`와 이 폴더의 `HoseCleaner.blend`를 다시 쓴다. Unity 6000.1.9f1에서 **Tools > Port Maps > Apply Hose Cleaner Wash Bay Art**를 실행하면 기존 `HoseCleanerPort.unity`에 배치한다. 모델 파트 이름은 Unity에서 재질을 지정하는 데 쓰인다.

## 공용 빌더 합류 지점

`SevenPortBuilders.Build(string name)`의 `PortMapArt.DressCourse(content, name);` 다음, `AttachLuau` 호출 앞에 한 줄을 추가하면 개별 빌드와 일괄 빌드 모두에서 재생성된다. Hose Cleaner 검증 복사본에서 이 자리에 연결한다.

```csharp
if (name == "HoseCleaner") HoseCleanerWashBay.Apply(content);
```

현재 작업에서는 공용 빌더의 소스 수정 없이 전용 메뉴로 아트를 재적용할 수 있다. 원래 공용 빌더를 실행하면 해당 생성 콘텐츠를 교체하므로 합류 전에는 전용 메뉴를 다시 실행한다.

## 판과 배치 검증

기존 `DirtTarget_0`–`DirtTarget_4`의 직접 렌더러에 Blender 원판 면을 넣고, 테두리와 받침에는 별도 렌더러를 쓴다. 기존 Luau의 `setColor`가 조준 대상의 면을 갈색에서 청록색으로 바꾼다. 밸브, 배수로와 테두리는 장식 메시다. 충돌 범위는 기존의 바닥, 종료 패드와 판 콜라이더를 따른다.

`HoseCleanerArtCheck.cs`는 검증 복사본의 `Assets/Editor`에 넣어서 사용한다. `-executeMethod HoseCleanerArtCheck.CaptureAndCheck`는 아트 적용 전 씬에서 시작해 공용 빌더 호출 지점을 실행하고 시점 캡처와 물리 검사를 수행한다. 기준 캡처를 다시 만들려면 아트 적용 전 씬을 검증 복사본에 준비한다. `-executeMethod HoseCleanerArtCheck.Export`는 검증 복사본에서만 SDK 검증과 Hose Cleaner 패키징을 실행한다.

프로세스를 시작하기 전에 해당 복사본의 `TempHoseCleaner` 폴더를 만들고 `TMP`와 `TEMP`를 그 절대 경로로 설정한다. Export 메서드가 검증 복사본의 company/product를 `HoseCleanerArtValidation`으로 지정해 SDK의 `Application.temporaryCachePath`도 고유하게 만든다. 로그에 해당 이름이 포함되는지 확인한 뒤 SDK를 호출한다. 출력 ZIP은 그 복사본의 `Exports/PortSuite-<timestamp>/HoseCleanerPort.zip`에 생긴다.

Blender 소스 좌표는 Unity의 X 반사를 미리 보정한다. FBX와 Blender에서 파트 이름을 유지해야 전용 임포터의 재질 연결이 동작한다. 원판 표면은 기존 판 두께 0.4m에 맞춰 생성하며, 면 메시만 원래 대상의 스케일을 역보정해 직접 렌더러에 넣는다.
