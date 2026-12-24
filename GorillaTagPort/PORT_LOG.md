# 유즈맵 제작 기록

## 2026-11-18 — 멀티플레이 구현 분담과 총괄 보고

- 사용자가 10개 게임을 멀티플레이로 전환하고 게임별 코드 채팅에서 분담하도록 요청했다. 코드 채팅 10개에 실제 구현 작업을 전달했고 모두 실행 중인 것을 확인했다.
- 초기 시험 범위는 2~4명으로 잡았다. Tower·Cart·Magnetic·Plunger는 동시 경쟁, Survivor·Samurai·Echo·HoseCleaner·Squishy는 협동, Fighting은 실제 1대1과 대기·관전을 작업 목표로 전달했다. 이는 구현 방향이며 검증 완료 상태가 아니다.
- Samurai 코드 채팅이 공통 네트워크 모듈과 API 계약의 첫 담당이다. 게임별 소스·상태·테스트는 해당 코드 채팅에서 작성하고 공통 빌더 변경은 총괄에서 통합한다.
- Reports/README.md에 담당 채팅과 공유 절차를 기록하고 게임별 STATUS.md를 준비했다. 완료·차단·공통 API 변경 시 총괄 채팅에 결과를 직접 보고하도록 사용자 승인을 포함해 전달했다.
- 현재 배포는 1.3.1-qa다. 로컬 멀티플레이 개발과 SDK 검증, 다중 클라이언트 모킹, Quest 실기기, 배포 상태를 구분해 기록한다.

## 2026-11-18 — 10개 아트 맵 1.3.1-qa 로그·배포 준비

- 각 맵의 최종 아트 ZIP에서 Android·Windows 번들을 그대로 사용하고 SDK package.json의 customGamemodeScript를 현재 규칙으로 갱신했다. 게임별 원본 경로, 번들과 최종 ZIP 해시는 Exports/1.3.1-qa/manifest.json에 있다.
- HandHit의 공통 진단에 build=1.3.1-qa, 손 추적 상태 변화, 15초 heartbeat와 좌표, 긴 프레임, 최초 tick 오류 포착·해당 판 중지를 추가했다. 공통 시험판에는 유효하지 않은 손 속도 샘플과 다음 판 패널 대기, Squishy에는 집기·볼 접촉 로그를 추가했다. 오류 안내판을 표시하고 방 재입장을 요구한다.
- Unity 6000.1.9f1에서 최종 씬 10개를 열어 Luau TextAsset을 갱신했고 SDK Validation 메시지 0건, 종료 코드 0을 확인했다. 아트 재생성 없이 현재 씬을 검사했다. 로그는 Logs/release-1.3.1-validation.log에 있다.
- 기존 Tower·8개 공통 시험판·Samurai 로직 테스트, 오류 주입 및 로그 빈도·추적 복구 검사, 공식 Luau 컴파일, ZIP CRC·CUSTOM·소스 일치·번들 바이트 일치, 플랫폼 번들 20개 파싱을 통과했다.
- 사용자가 이번 10개 약관 동의와 비공개 업로드를 승인했다. mod.io 기존 맵 10개에 1.3.1-qa를 올렸고, 각 파일 행의 활성 상태와 프로필의 Private 선택을 확인했다. 맵 승인은 Pending이다. 파일 ID·다운로드 URL·로컬 ZIP 해시는 Exports/1.3.1-qa/upload-status.json에 기록했다. Exports/Upload/도 같은 ZIP으로 갱신했다. Samurai의 소개를 실제 세 웨이브·강화 규칙에 맞췄다.
- adb devices에 연결된 기기가 없다. Tools/CollectQuestLogs.ps1 및 Exports/1.3.1-qa/QUEST-QA.md로 실제 CUSTOM 입장·조작·충돌·가독성·프레임을 사용자와 확인한다.

각 맵 변경 시 **변경 내용 / SDK·Unity 버전 / 검증 결과 / 남은 위험 / 다음 행동**을 기록한다.
에디터 컴파일과 Quest 플레이를 같은 “테스트 완료”로 묶지 않는다.

## 2026-11-18 — Hose Cleaner 로컬 세척장 아트

- Blender MCP 4.3.2의 애드온 상태와 열린 씬 읽기에 성공했다. 공유 씬 경합을 피하려고 별도 배치에서 `Tools/HoseCleaner/build_wash_bay.py`를 실행해 `HoseCleaner.blend`, `WashHall.fbx`, `WashPlate.fbx`를 만들었다.
- 청록 벽·창·천장 보, 상부 배관, 황동 핸드휠과 플랜지, 배수 그레이팅, 원판 테두리와 받침을 배치했다. 입구 안내 문구를 표지판 안에 넣고 초록 화살표를 코스 방향으로 돌렸다. FBX 좌우 변환과 판 표면 깊이를 검사해 받침·밸브 및 기존 조준 범위에 맞췄다.
- 전용 `HoseCleanerWashBay.Apply`와 메뉴를 작성했다. `SevenPortBuilders.Build`의 `DressCourse` 직후 호출하는 합류 지점은 `Tools/HoseCleaner/README.md`에 기록하고 `.codex/HoseCleanerVerify` 복사본에서 연결해 시험했다.
- Unity 6000.1.9f1에서 캡처·물리 검사 종료 코드 0. 중앙 경로의 바닥과 캡슐 통과, 각 판의 9개 조준 레이 총 45개, 판의 Luau 판정 범위와 기존 8개 콜라이더 배치, 안내 문구의 표지판 내부 배치가 통과했다. 추가·교체 메시 30개 렌더러와 19,774개 삼각형이다.
- [눈높이 캡처](Exports/HoseCleaner-art-local/media/)와 [검증 로그](Exports/HoseCleaner-art-local/unity-capture.log)를 저장했다. 청소 완료 캡처는 편집기 색 시뮬레이션이다. Quest의 실제 입력, 런타임 색, 손 충돌 체감, 프레임·양안 시야 검증은 남아 있다.
- SDK Validation 메시지 0건, Android·Windows 번들 생성 및 종료 코드 0을 확인했다. SDK 캐시는 전용 `TempHoseCleaner/HoseCleanerArtValidation/HoseCleanerArtValidation`을 사용했다. 반복 아트 적용의 렌더러 수·콜라이더 일치도 통과했다.
- [로컬 ZIP](Exports/HoseCleaner-art-local/HoseCleanerPort.zip)은 218,236바이트다. `Tests/check_exports.py --games HoseCleaner`에서 CRC, 두 UnityFS 번들, 단일 HoseCleaner 시작 씬, CUSTOM 설정과 기존 Luau 소스 일치를 확인했다. SHA-256은 `d35e6de8daa7931a10cfb70d2eeb387a11059ab52e9ba39c3ba8495db88c9f6b`이다. [패키징 로그](Exports/HoseCleaner-art-local/unity-export.log)
- 검증된 `Assets/Scenes/HoseCleanerPort.unity`와 맵 전용 모델·메시·머티리얼을 원본 작업 프로젝트에 반영했다. 공용 빌더, Luau 소스·TextAsset과 공용 내보내기 설정은 기존 해시와 일치한다. 배관·밸브·받침·벽은 장식 메시로 구성했고, 실기기 이동 체감 확인은 남아 있다. 다음 작업은 기록된 호출 지점 합류와 Quest 확인 순서 수행이다.

## 2026-11-18 — Survivor Arena 로컬 아트 시험판

- Blender MCP에서 4.3.2 라이브 씬 읽기를 확인하고 별도 배치 프로세스로 저폴리곤 침엽수, 바위·수풀, 호박색 등불·로프, 열린 바닥과 붉은 적을 생성했다. [Blender 소스와 재생성·연결 위치](Tools/SurvivorArena/README.md)
- Survivor 전용 Unity 6000.1.9f1 검증 복사본에서 공용 빌더 분기와 전용 적용 메뉴를 확인했다. 최종 씬은 기존 씬에 아트를 적용해 저장했다. 기존 Luau 소스와 TextAsset의 SHA-256 일치를 확인했다.
- 눈높이 1.62m의 입장·중앙·교전 전후 캡처를 저장했다. 입구 정렬, 초록 화살표 배치, 바닥 연속성, 손 위치 27곳·전방 스윕 15개, 적 8개의 시야 검사를 통과했다. 장식 렌더러 6개·삼각형 43,044개, 적당 삼각형 488개다.
- SDK Validation 메시지 0건과 ZIP 생성·종료 코드 0을 확인했다. 내부 번들 빌드 요약은 `Failure`로 기록되었으며, ZIP CRC 검사와 UnityPy로 Android·Windows 번들의 실제 Survivor 오브젝트·메시 읽기를 통과했다. 전용 TMP/TEMP와 SurvivorQA 출력 폴더를 사용했다. ZIP SHA-256은 `6b04e8940fdfe99cd3d773b046b66a039c3a4cc6a5ac590ae424803512d2889c`다. [결과·캡처·검증 로그](Exports/Survivor-Arena-art-local/README.md)
- ADB에 기기가 없어 Quest의 실제 입장 시야, 손 접촉감, 게임 진행과 성능 확인이 남았다.

## 2026-11-17 — Plunger Launch 로컬 아트 시험판

- 대표 이미지의 주황 링과 청색 조명을 Blender 4.3.2의 저폴리곤 메시로 제작했다. 소켓은 통로를 향한 면과 입구를 향한 면을 표시하고, 배관·피스톤·리브는 조준선 바깥에 배치했다. [맵 전용 재생성 소스](Tools/PlungerLaunch/README.md)
- `PlungerArtVerify`에서 Unity 6000.1.9f1로 공용 빌더 연결과 아트 재적용을 시험했다. 입장 문은 `PortOrigin`과 같은 원점에서 +Z를 향한다. 기존 콜라이더와 연결된 Luau를 대조했고, 다섯 소켓에 대한 접근 광선 15개와 바닥·몸 동선 샘플 검사를 통과했다. [1.67m 시점 전후 캡처](Exports/Plunger-Launch-art-local/README.md)
- 실기기에서 CUSTOM 입장 뒤 시작 안내가 보이는지, 오른손 흡착·발사의 판정과 프레임 성능이 안정적인지 확인한다. [Quest 확인 순서](Exports/Plunger-Launch-art-local/QUEST-QA.md)

## 2026-11-18 — Plunger 아트 검증과 로컬 패키징

- 긴 게임 안내가 입구 간판 안에 들어오도록 Plunger 전용 TextMesh 크기를 조정했다. 실제 Luau 안내 문구를 에디터에서 대입해 너비 3.70m, 높이 0.24m로 확인하고 추가 캡처를 남겼다. Blender 원본의 우측 소켓 인스턴스 방향도 Unity 배치와 맞췄다.
- 이전 SDK 패키징은 공용 임시 경로에서 Windows 번들을 찾지 못해 실패했다. 맵 전용 실행 스크립트가 프로세스의 TMP/TEMP를 `PlungerArtVerify/PlungerTemp`로 지정하고 SDK 실제 임시 경로를 검사한다. 새 실행은 Unity 6000.1.9f1에서 SDK 검증 메시지 0건, Windows·Android 번들 생성, 종료 코드 0을 반환했다.
- [로컬 ZIP](Exports/Plunger-Launch-art-local/PlungerPort.zip)은 189,510바이트다. CRC, UnityFS 번들 두 개, Plunger 단일 시작 씬, 솔로 CUSTOM 설정, 포함된 Luau의 원본 일치를 확인했다. SHA-256은 `850df22087487f9018ac39afe0231a3cb4dfd3e8d422199825faf2e9024b5af3`이다. [검증 기록](Exports/Plunger-Launch-art-local/validation.json)
- ADB 연결 장치가 없어 Quest 플레이와 프레임 성능은 미검증이다. 다음 행동은 위 Quest 순서에 따라 입장 시야·소켓 조준·오른손 발사·출구·성능을 확인하는 것이다.

## Tower — 첫 시험 이식

- 원본: `../My project/Assets/Scenes/GAME3 tower.unity`.
- SDK: 사용자가 제공한 `GT_CustomMapExample-main.zip` 전체 예제. Unity 6000.1.9f1.
- 이동 참고: 제공 `GorillaLocomotion-main/Player.cs`의 점프 상한 6.5,
  배율 1.1. Luau의 `PlayerSettings`로 허용된 값만 적용한다.
- 구현: `Assets/Scenes/TowerPort.unity`, `Assets/Editor/TowerPortBuilder.cs`,
  `Assets/Port/TowerRun.txt`와 연결된 `TowerRun.asset`.
- 확인: 6000.1.17f1 Minimal 임시 복사본에서 초기 빌더 컴파일/씬 생성 성공.
  입장 문은 씬 YAML의 참조만 확인했으며 실제 프리팹 로드는 검증하지 못했다.
  20개 발판, CustomGamemode 참조, Build Settings 등록은 확인했다.
- 새 발견: 제공 전체 SDK 예제를 합친 뒤 같은 6000.1.17f1 임시 에디터에서
  `AccessDoorPlaceholder` 프리팹을 읽지 못했다. 공통 빌더는 이제 이를 즉시 오류로
  보고한다. 요구 버전 6000.1.9f1에서 재검증하기 전에는 Export 가능으로 표시하지 않는다.
- 6000.1.17f1 임시 에디터에서 `TowerRun.asset`을 Unity `TextAsset`으로 다시 읽고
  `TowerRun.txt`와 내용이 같은 것도 확인했다.
- 미확인: 6000.1.9f1 SDK Validate, Android ZIP Export, Quest 손 이동,
  Luau 점수·리셋 실행, 조명, 공개 업로드.
- 다음 행동: 정확한 Unity 버전 설치 후 씬 Validation → 비공개 Quest 테스트.
- 설치 준비: Unity CLI dry-run에서 6000.1.9f1 + Android Build Support/SDK/NDK/JDK
  다운로드 약 6.0GB를 확인했다. 실제 설치는 아래 2026-10-29 기록에서 완료했다.

## Cart — 공식 Hoverboard 기반 두 번째 시험 이식

- 원본: `../My project/Assets/Scenes/GAME8 cart.unity`.
- SDK 근거: `README.md`의 Hoverboard Area/Dispenser 절과 해당 공식 프리팹.
- 변경: `Assets/Editor/CartPortBuilder.cs`가 내리막 트랙, 콜라이더, 공식
  Hoverboard Area/Dispenser를 배치한다. `Assets/Port/CartRun.txt`는
  출발 위치·완주 거리·추락 복귀·기록을 처리한다.
- 차이: 원본 카트와 조향 막대는 사용하지 않는다. Gorilla Tag 보드 조작에 맞춘 변형이다.
- 확인: 6000.1.17f1에서 C# 스크립트 컴파일 오류는 발견되지 않았다.
- 미확인: 요구 버전에서 프리팹 임포트·씬 생성, 공식 SDK Validate,
  Quest 보드 획득·주행·완주.
- 다음 행동: 빌더를 실행해 `CartPort.unity`를 생성하고 SDK/실기기 검증.

## 2026-10-29 — 정확한 에디터 설치 및 두 씬 생성 성공

- Unity CLI가 6000.1.9f1, Android Build Support, SDK, NDK r27c,
  OpenJDK 17, CMake 설치 성공을 반환했다.
- 정확한 버전에서도 최초 SDK 임포트는 실패했다. OpenVRSettings.asset이 임포트 중
  반복 수정되어 에셋 갱신 오류가 발생했고, 모든 prefab의 importer가 null이었다.
- 빈 Unity 프로젝트에서는 prefab 생성·로드가 정상 동작했다.
- 검증 복사본에서 OpenVR 패키지 의존성을 제외하자 공식 prefab 임포트와
  PortSuiteBuilder.BuildImplementedMaps 실행이 모두 성공했다(종료 코드 0).
- 수정한 manifest/lock과 생성된 TowerPort/CartPort 씬, Luau TextAsset,
  머티리얼, Build Settings를 GorillaTagPort에 반영했다.
- 이전 기록의 입장 문 실패는 버전 차이만으로 설명되지 않는다. OpenVR의
  반복 임포트 오류가 확인된 원인이며, 패키지 복원 시 재검증해야 한다.
- 미완료: 공식 MAP VALIDATION, Android 맵 ZIP, Quest CUSTOM 플레이 검증.
- 다음 행동: 두 씬 각각 공식 Validation → ZIP Export → Quest 비공개 시험.

## 2026-10-29 — 공식 Export 시도

- Unity 6000.1.9f1 검증 복사본에서 MapExportSettings를 Tower 단일 씬,
  CUSTOM 모드, TowerRun TextAsset으로 설정하고 SDK ValidateMap을 호출했다.
- ValidateMap은 false를 반환했으며 오류 목록은 채워지지 않았다. 씬 자체
  검증 실패라고 단정할 수 없어 Editor GUI의 MAP VALIDATION 확인이 필요하다.
- SDK TryExportMap은 배치 모드의 SaveFilePanel이 취소되어 false를 반환했다.
  ExportMap도 같은 파일 대화상자를 사용한다. 업로드용 ZIP은 생성되지 않았다.
- 다음 행동: Unity Editor GUI에서 Tools > Export Maps를 열어 MAP VALIDATION,
  MAP EXPORT SETTINGS를 확인하고 각 맵을 개별 ZIP으로 내보낸다.

## Magnetic — 2026-10-29 시험 변환

- 원본: `../My project/Assets/Scenes/GAME4 Mag.unity`, `Assets/Scripts/Magnetic/`.
- `MagneticPortBuilder.cs`, `MagneticRun.txt`, `MagneticPort.unity` 생성.
- SDK `BasicGravityZoneSettings` 세 구역, 입장 문, 주행 코스, 목표·추락 복귀를 연결.
- Unity 6000.1.9f1 검증 복사본에서 빌더 실행 성공. 씬 직렬화에서 중력 세기
  -6/-3/-6과 CustomGamemode 참조를 확인했다.
- 원본의 양손 조준 인력·척력, 충돌 스턴은 아직 구현되지 않았다.
  공식 MAP VALIDATION, ZIP Export, Quest 플레이도 미검증이다.
- 다음: 손 입력·속도 API로 핵심 자력 조작 재설계 가능성을 확인하고,
  실제 Quest에서 중력 구역과 플레이 감각을 점검한다.

## Magnetic — 2026-12-10 독립 2인 협동 아트 동결

- public MagneticCoopArt.Apply(content)와 Assets/Port/MagneticRun/DuoArt/를 최신 실제 MagneticCoopBuilder.Build에 합류했다. 손 고정/역할 교대 장치와 양면 안내, 대기·복구 HUD, 몸 진입 준비/재시작 원을 구현했다.
- Unity6000.1.9f1의 .codex/MagneticArtVerify에서 반복 적용·콜라이더/마커 보존·3개 다리 낙차·ASCII 기본폰트·정면/양수 스케일·글자폭·글자 깊이 가림 PASS. 가림판 전후 글자 픽셀은6161→0, 종료코드0이다.
- 최종 모델7종/원본26메시3940삼각형, 캡처10장과 해시49파일을 [아트 보고](Reports/Magnetic/ART_REVIEW.md)에 기록했다. 원본 소스/생성 에셋/meta를 반영하고 코드 담당에게 SHA256 및 Unity 종료를 인계했다.
- 다음 단계는 코드 담당의 동결 아트 기반 SDK·Windows/Quest 최종 패키징과 두 Quest 실기기 확인이다.

## Magnetic — 2026-11-17 로컬 아트 시험판

- 대표 이미지의 적·청색 대비와 트러스를 기존 직선 코스에 옮겼다. 코일, 케이블, 금속 타깃, 출구 링과 진행 방향을 가리키는 초록 화살표를 Blender 4.3.2의 저폴리곤 메시로 만들었다. 전체 모델은 메시 74개, 17,560삼각형이다.
- 공유 Blender는 MCP로 씬을 읽었다. 아트 생성은 별도 Blender 배치에서 실행했다. [Blender 재생성 및 Unity 아트 연결](Tools/MagneticRun/README.md)
- Unity 6000.1.9f1의 `../MagneticArtVerify`에서 공식 입장 문 앵커와 코스 원점, 바닥, 아트 전후 콜라이더 9개의 위치와 크기, 중앙 손 동선, 세 타깃의 표면 정렬을 비교했다. 양손 위치를 샘플링한 정면·측면 레이캐스트 12회가 지정된 타깃에 맞았다.
- 2026-11-18 마무리 검증에서 아트 반복 적용 후 루트 1개와 눈높이 1.47m 전후 캡처 6장을 확인했다. 입구 안내 문구는 타깃 조준선 위로 옮기고 크기를 줄였으며, 초록 화살표는 코스 진행 방향으로 배치했다.
- 공식 SDK Validation 메시지 0개. 맵 전용 TMP/TEMP와 출력 폴더로 PC·Android 번들을 포함한 [215,367바이트 ZIP](Exports/Magnetic-Run-art-local/MagneticPort.zip)을 생성했다. [캡처·충돌 로그](Exports/Magnetic-Run-art-local/Unity-Capture.log), [패키징 로그](Exports/Magnetic-Run-art-local/Unity-Export.log).
- 검증한 씬과 맵 전용 모델·재질을 원본 프로젝트에 반영했다. `MagneticPortBuilder.Build()`의 아트 호출을 `MagneticRunArt.Dress(content)`로 연결했다. 호출 위치는 시작·목표 오브젝트 생성 후, Luau 연결 및 씬 저장 전이다. 규칙 소스와 공통 빌더는 이번 아트 작업의 편집 대상에서 제외했다.
- Quest에서는 CUSTOM 입장 직후 초록 유도, `ENTRY_START`, 컨트롤러를 쥐는 각도에 따른 조준, 당김·밀기의 감각, 중력 구역과 프레임 페이싱을 확인해야 한다.

## 2026-10-29 — 나머지 7개 기초 씬 생성

- `SevenPortBuilders.BuildAll`이 Survivor, Samurai, Echo, HoseCleaner, Plunger,
  Squishy, Fighting 독립 씬을 생성했다. 각 씬에 SDK MapRoot/입장 문,
  코스 또는 아레나, 게임별 TextAsset과 진행/복귀 규칙을 연결했다.
- Samurai/HoseCleaner/Plunger/Squishy에는 SDK Grabbable Base를 배치했다.
  실제 집기 동작은 Quest에서 아직 검증하지 않았다.
- Unity 6000.1.9f1 검증 복사본에서 일곱 빌더가 모두 예외 없이 완료됐다.
  변환 프로젝트 `Assets/Scenes/`의 Port 씬은 총 10개다.
- 제한: 일곱 씬은 원본 핵심 조작이 없는 기초 단계다. 공식 SDK Validation,
  Android ZIP, Quest 테스트 및 mod.io 업로드는 아직 없다.
- 다음: 게임별 핵심 메커닉을 SDK API로 개별 구현하고 Quest로 검증한다.

## 2026-11-02 — 구조 감사 및 공통 빌더 리팩토링

- 상세 결과: AUDIT-2026-11-02.md. 10개 게임 전체 이식 완료가 아님을 재확인.
- 버전/dirty scene/활성 MapRoot/소스 경로/저장 실패 검사를 공통화.
- Magnetic 중력 필드 누락 시 즉시 실패하도록 수정.
- Unity 6000.1.9f1 검증 복사본에서 PortSuiteBuilder 전체 실행 성공, 종료 코드 0.
- 공식 SDK Validation, ZIP, Quest, 네트워크 실행 검증은 여전히 미완료.

## 2026-11-02 — 런 규칙 수정

- Tower: 로컬 플레이어 준비/로비 확인, 시작 패드 진입 후 런 시작,
  초기 낙하·코스 이탈 복귀, 목표 발판 위 3차원 범위 검사, 완료 중복 방지,
  저장값 타입·범위 검사 추가. 기록은 타워 구역 안에서만 갱신.
- Cart/Magnetic: LocalPlayer 준비·로비 검사와 상태 텍스트 지연 검색 추가.
- 미구현 7개: 60초/좌표 도달 가짜 클리어 삭제. MAP PREVIEW / GAMEPLAY PENDING 표시.
  낙하 복귀만 유지. 실제 게임 기능을 추가한 변경은 아니다.
- Tests/test_tower_rules.py: 실제 Lua 소스를 Lua 런타임(lupa)에 로드하고 SDK만 모킹하여
  초기화/로비/낙하/시작/목표 범위/완료 중복/리셋/7개 미리보기 회귀 테스트 통과.
  Luau 엔진·Quest 호환성을 검증한 테스트는 아니다.
- 정확한 Unity 6000.1.9f1에서 전체 씬 재생성 성공, 종료 코드 0.
  생성 씬과 TextAsset을 제작 프로젝트에 반영했다.
- SDK ValidateMap의 인수는 openWindow, allowEarlyOut, treatWarningsAsErrors,
  showSuccessPopup이다. 창을 열지 않는 false/false/false/false 호출에서도 결과 false.
  공식 Validation 통과로 표시하지 않는다. Export ZIP/Quest 검증은 남아 있다.

## 2026-11-09 — 게임별 3단계 과제와 업로드 ZIP 10개

- Tower에 별도 20·24·28단 코스를 추가했다. 나머지 9개는 공통 시작·다음 레벨·재시도 흐름을 공유한다. 게임별 동작과 원본 기능 차이는 `PORTING_STRATEGY.md`, 조작은 `Exports/PLAY-AND-UPLOAD.md`에 기록했다.
- 빌더가 `PortOrigin`을 생성한다. SDK가 입장 문을 맞추면서 씬을 옮겨도 Luau 시작점과 목표 판정이 씬과 함께 이동한다. Magnetic의 저중력 구역은 기본 회전을 사용한다.
- SDK 구현을 확인해 검증 반환값 해석을 바로잡았다. 이 버전의 `ValidateMap`은 오류 여부를 반환한다. Unity 6000.1.9f1에서 10개 맵 모두 SDK 검증 메시지 없이 통과했고, SDK의 Windows·Android 번들 패키징을 실행했다.
- ZIP 대조에서 이전 빌더로 생성된 7개가 공통 Luau 없이 패키징되는 것을 발견했다. 최신 빌더로 재생성하고 해당 ZIP들을 교체했다. Export 준비 단계에서 TextAsset을 소스와 비교해 누락된 경우 중단한다.
- `Exports/Upload/`의 10개 최종 ZIP이 CRC, 두 UnityFS 번들, 초기 씬, CUSTOM 설정과 최신 Luau 대조를 모두 통과했다. `Tests/test_tower_rules.py`, `Tests/test_trials.py`의 SDK 모킹 테스트도 통과했다. 로그는 `../ports-final-export.log`와 `../ports-seven-export.log`에 있다.
- `Exports/Covers/`에 등록용 PNG 10개를 준비했다. mod.io에 파일을 등록하거나 Quest에서 실행하는 검증은 남아 있다. 다음 단계는 Tower부터 제작자 계정으로 등록해 실제 조작과 클리어를 확인하는 것이다.

## 2026-11-09 — mod.io 비공개 업로드 완료

10개 맵의 등록 페이지와 ZIP 다운로드 항목을 확인했다. [My Content → Mods](https://mod.io/content)에서 모두 `Private` 및 `Pending`으로 표시된다. Quest 실기기 플레이 검증은 남아 있다.

| 맵 | mod.io 페이지 |
| --- | --- |
| Tower | [SINGLE Tower Climb](https://mod.io/g/gorilla-tag/m/single-tower-climb) |
| Magnetic | [SINGLE Magnetic Run](https://mod.io/g/gorilla-tag/m/single-magnetic-run) |
| Cart | [SINGLE Cart Downhill](https://mod.io/g/gorilla-tag/m/single-cart-downhill) |
| Survivor | [SINGLE Survivor Arena](https://mod.io/g/gorilla-tag/m/single-survivor-arena) |
| Samurai | [SINGLE Samurai Bamboo](https://mod.io/g/gorilla-tag/m/single-samurai-bamboo) |
| Echo | [SINGLE Echo Escape](https://mod.io/g/gorilla-tag/m/single-echo-escape) |
| Hose Cleaner | [SINGLE Hose Cleaner](https://mod.io/g/gorilla-tag/m/single-hose-cleaner) |
| Plunger | [SINGLE Plunger Launch](https://mod.io/g/gorilla-tag/m/single-plunger-launch) |
| Squishy | [SINGLE Squishy Squad](https://mod.io/g/gorilla-tag/m/single-squishy-squad) |
| Fighting | [SINGLE Fighting Training](https://mod.io/g/gorilla-tag/m/single-fighting-training) |

## 2026-11-12 — Quest 입장 후 게임 무응답

- 사용자는 여러 맵에서 게임이 시작되지 않았고 Tower에서 X도 반응하지 않았다고 보고했다. 맵 입장과 게임 규칙 실행을 별도로 확인한다.
- 업로드에 사용한 로컬 ZIP 10개의 초기 씬, CUSTOM 설정, 스크립트 포함 여부를 다시 검증했다. ZIP에서 추출한 Luau 스크립트는 공식 Luau 컴파일러를 통과했다. 헤드셋에서 실제로 활성화된 게임 모드와 런타임 실행 결과는 확인이 필요하다.
- `adb devices`에 연결된 Quest가 없다. 다음 단계는 Tower 재입장 직후의 Quest 로그에서 Luau 시작 여부와 첫 오류를 확인하는 것이다. `Exports/PLAY-AND-UPLOAD.md`에 모드 선택 시점과 Tower 안내판 판별 문구를 추가했다.

## 2026-11-13 — 1.1.1 Quest 플레이 테스트

- 10개 맵에 `[SINGLE QA]` 로그를 추가했다. 맵별로 Luau 실행, 첫 tick, 로비·맵 진입, 손 추적과 오브젝트 조회, 시작·재도전·점수·클리어를 기록한다. 주요 손동작의 판정과 실패 원인도 남긴다.
- 로컬 Tower 및 9개 공통 시험판 테스트에서 시작·재도전·진행 이벤트를 확인했다. Quest 실기기 검증은 남아 있다. 플레이 순서와 `adb logcat` 명령은 `Exports/PLAY-AND-UPLOAD.md`에 있다.
- Unity 6000.1.9f1에서 10개 SDK 검증 및 Android·Windows 번들 내보내기를 마쳤다. 패키지 대조와 추출 Luau 컴파일을 통과한 ZIP을 `Exports/Upload/`에 반영했다.
- mod.io 기존 비공개 맵 10개에서 1.1.1이 활성 파일인 것을 확인했다. Quest 실기기 확인이 남아 있다.

## 2026-11-13 — 맵별 저폴리곤 그래픽

- 10개 맵에 컨셉별 지형 장식과 색상 팔레트를 추가했다. 대나무, 오염판, 고정 소켓, 적과 아군, 훈련 더미는 공유 메시로 교체했다. 배경 장식은 맵당 두 개의 메시로 합쳤다.
- 기존 게임 오브젝트의 이름, 콜라이더, 조작 판정과 Luau는 유지했다. Tower와 나머지 9개 로컬 게임 규칙 테스트를 다시 통과했다.
- Unity 6000.1.9f1에서 10개 맵의 SDK 검증과 Android·Windows ZIP 대조를 통과했다. 그래픽 적용 ZIP은 `Exports/PortSuite-20261113-063716/`에 있다. mod.io의 1.1.1과 Quest 실기기 그래픽은 별도로 확인해야 한다.

## 2026-11-13 — 1.2.0 입장 구역 자동 시작

- Samurai의 시작판이 반응하지 않는다는 보고에 따라 Tower 외 9개 맵의 시작·재도전 조건을 초록색 화살표로 표시한 입구 구역 진입으로 교체했다. 시작에 손 추적이나 타격 판정이 필요하지 않다. 입장 판정은 `ENTRY_START` 로그로 확인한다.
- 대나무 숲, 수정 동굴 천장, 다운힐 암벽, 원형 경기장 외곽과 산업 배관을 추가했다. 추가 배경은 이동 충돌에 영향을 주지 않는다.
- 로컬 테스트에서 로비에서는 시작하지 않고, 손 위치 없이 입구를 통과하면 시작하며, 실패 후 입구를 다시 통과하면 재도전하는 것을 확인했다. Quest 실기기 확인은 남아 있다.

## 2026-11-16 — 1.2.0 비공개 배포

- `Exports/PortSuite-20261113-074512/`의 ZIP 10개를 기존 mod.io 맵에 올렸다. 각각 1.2.0이 활성 파일이고 레벨은 `Pending` 상태임을 확인했다. 파일 활성화 확인 시점에는 mod.io 파일 검사가 진행 중이었다.
- Quest에서 CUSTOM으로 Samurai를 다시 불러와 초록색 바닥 화살표를 지나면 오른손에 칼이 나타나는지 확인한다. 실기기 결과는 아직 기록되지 않았다.

## 2026-11-17 — mod.io 소개 및 대표 이미지

- 기존 비공개 맵 10개의 Summary, Description, 대표 이미지를 업데이트하고 재로딩 후 내용을 확인했다. 게임 파일은 1.2.0이다.
- 사무라이 1.3.0-test의 Unity 캡처 3장을 갤러리에 올리고 개발 중인 빌드의 미리보기로 표시했다. [문구, 이미지와 참고 맵](Exports/MODIO-LISTINGS.md)

## 2026-11-16 — Samurai Bamboo 1.3.0-test 로컬 빌드

- 1.2.0의 대나무 절단 코스를 솔로 생존 경기장으로 바꿨다. 입구 화살표, 오른손 검, 60초 웨이브 3개, 보라 위습·붉은 오니, 처치 XP, 위력·사거리 강화, 패배·클리어 뒤 재시도를 연결했다. 적은 활성 최대 10마리이며 씬의 오브젝트를 재사용한다.
- `SamuraiRun.txt`를 독립 규칙으로 전환했다. `TrialCommon.txt`와 다른 아홉 맵의 규칙·씬·패키지는 유지했다. 원본 `My project`의 검 절단과 경험치 규칙은 읽기 전용으로 참고했다.
- 로컬 모킹에서 입장, 정지한 검과 끊긴 추적 무효 처리, 첫 절단, 웨이브·처치 목표, 강화 두 종류 및 선택 제한 시간, 공격 예고 회피, 피격·패배·클리어, 재시도 초기화와 적 상한을 확인했다. 기존 Tower 및 공통 시험판 8개도 통과했다.
- Unity 6000.1.9f1에서 사무라이 씬만 생성한 뒤 공식 SDK Validation 메시지 0건, Android 및 Windows 패키징 성공을 확인했다. [SamuraiPort.zip](Exports/Samurai-Bamboo-1.3.0-test/SamuraiPort.zip)은 CRC, UnityFS 번들 두 개, 단일 시작 씬, 솔로 CUSTOM 설정, 스크립트 일치 확인 및 추출 Luau 컴파일을 통과했다. SHA-256은 `9161b146556b38f72628fe901f510a9a7c212b971e8817da7b1b19dfe0b19681`이다.
- Unity 갤러리 캡처에서 게시판 글자 겹침을 발견했다. 글자 크기를 줄이고 입구 및 경기장 게시판을 상태에 따라 전환한 뒤, 캡처 세 장에서 다시 확인했다. [mod.io 등록 문구 및 이미지](Exports/Samurai-Bamboo-1.3.0-test/MODIO.md)
- Quest가 ADB에 연결되어 있지 않아 실기기 플레이, 검 조작감, 피격 피드백 및 프레임 성능은 미검증이다. 다음 실기기 시험은 [Quest 플레이 순서](Exports/Samurai-Bamboo-1.3.0-test/QUEST-QA.md)를 사용한다. mod.io에는 업로드하지 않았다.

## 2026-11-17 — Samurai Bamboo 로컬 아트 시험판

- Blender MCP로 4.3.2 라이브 씬 읽기를 확인했다. 모델은 백그라운드 Blender에서 생성했다. 곡선 처마, 붉은 기둥, 등불, 이중 지붕 도장, 마디·잎이 있는 대나무와 노을을 Samurai 전용 Unity 빌더에 연결했다.
- Unity 6000.1.9f1에서 입구·전투·강화·마당을 캡처했다. 눈높이 입구 캡처에서 초록 화살표와 안내판을 확인했고, 중앙 캡슐 검사에서 입구부터 마당까지 간섭이 없었다. Blender 모델은 32개 렌더러와 37,416개 삼각형으로 구성된다. 전투·강화 캡처는 에디터에서 상태를 배치해 촬영했다.
- 공식 SDK Validation 메시지 0건, Android·Windows 번들 내보내기와 ZIP 무결성 검사를 통과했다. [로컬 ZIP](Exports/Samurai-Bamboo-art-local/SamuraiPort.zip) SHA-256은 `52a8c1be3e4278df8a713ef1232df9b7127c6deb840598b61cfeaf61505922e7`이다.
- ADB에 Quest가 연결되지 않아 실제 입장 시야, 플레이 중 가독성, 프레임 성능은 실기기에서 확인해야 한다. mod.io 업로드는 보류했다.

## 2026-11-17 — Echo Escape 수정 동굴 아트 시험판

- Blender MCP의 4.3.2 씬 읽기에 성공했다. Echo 전용 백그라운드 Blender에서 암벽, 갱목, 수정 엄폐물과 붉은 눈의 추적자를 만들었다. Blender 모델, Unity 시험판 씬, 재생성 스크립트를 EchoEscape 폴더에 보관했다. [재생성 및 공용 빌더 연결 위치](Tools/EchoEscape/README.md)
- Echo 전용 Unity 6000.1.9f1 복사본에서 빌더 연결을 시험했다. 입장 기준점, 초록 화살표와 새 안내판, 엄폐물 충돌, 중앙 손 동선, 좌·중·우에서 탈출 지점 시야를 확인했다. 눈높이 1.62m에서 기존 씬과 시험판을 촬영하고 펄스 전후를 에디터에서 재현했다.
- SDK 검증 메시지 0건. 내부 번들 요약은 `Failure`였으나 SDK는 로컬 ZIP 생성과 종료 코드 0을 반환했다. Android·Windows 번들을 별도로 읽어 최종 씬 오브젝트와 모델 5종을 확인했다. [로컬 ZIP, 캡처와 검증](Exports/Echo-Escape-art-local/README.md)
- ADB에 Quest가 없어 실제 CUSTOM 입장, 오른손 펄스, 손 접촉감과 프레임 성능 검증이 남았다. mod.io 업로드는 보류했다.

## 2026-11-18 Fighting Training 로컬 아트 시험판

- Blender 4.3.2 MCP의 상태와 씬을 읽어 실제 연결을 확인했다. 공유 Blender는 읽기 전용으로 사용하고 별도 배치 프로세스에서 모델링했다.
- 어두운 아케이드 스파링장에 링 로프·모서리 패드·계단식 관중석·트러스·따뜻한 조명 기구·보라색 벽등·스프링 더미를 만들었다. Blender 원본과 재생성 스크립트는 `Tools/FightingTraining/`, 메시와 재질은 `Assets/Port/FightingTraining/`, 배치는 `Assets/Editor/FightingTraining/`에서 관리한다.
- `Assets/Scenes/FightingPort.unity`에 적용했다. 더미를 기존 라운드 시작 좌표 (0, 1, 10)에 배치하고 단일 Opponent 렌더러로 파랑/빨강 색 변경 연결을 유지했다. 화살표를 링 방향으로 돌리고 입구 문구 크기와 상태 문구 위치를 조정했다.
- Unity 6000.1.9f1의 `../FightingArtVerify`에서 출입문, CUSTOM 스크립트, 기존 콜라이더 서명, 바닥 지지, 입장 시야와 손 경로를 검사했다. 아트 22,330 triangles / 메시 렌더러 5개이며 재적용 시 루트가 중복되지 않는다. 같은 눈높이의 전후·붉은 예고 캡처 6개를 저장했다.
- SDK Validation에서 경고·오류 0을 확인했다. 기본 임시 경로를 사용한 첫 패키징은 다른 맵과 경합해 Windows 번들이 사라졌다. Fighting 전용 TMP/TEMP로 재시도해 Android와 Windows 번들이 있는 ZIP 생성을 확인했다.
- 공용 빌더 연결은 검증 복사본에서 시험했다. `SevenPortBuilders.Build(string name)`의 AttachLuau 다음, SaveAndRegister 직전에 `if (name == "Fighting") FightingTrainingArt.Apply(content);`를 합친다. 작업 프로젝트에서는 전용 Apply Fighting Training Art 메뉴로 재적용한다.
- 남은 확인은 Quest에서 실제 출입 방향·ENTRY_START, 양손 펀치/가드, 예고 타이밍과 카운터, 라운드 진행, 성능이다. 붉은 캡처는 기존 Luau의 색 값을 에디터에서 적용한 시각 확인이다. 로프와 관중석은 collider-free 장식으로 설계했다.
- 재생성·검증 순서와 결과물은 `Exports/Fighting-Training-art-local/README.md`에서 확인한다.


## 2026-11-18 — Squishy Squad 로컬 아트 시험판

- 공유 Blender 4.3.2의 MCP 씬 읽기를 확인하고 별도 배치 프로세스에서 모델 8종을 생성했다. 둥근 간판, 사탕 바위, 소용돌이 막대사탕과 분홍 토끼 아군을 Squishy 전용 소스에 정리했다. [재생성 및 공용 빌더 호출 위치](Tools/SquishySquad/README.md)
- SquishyVerify 전용 Unity 6000.1.9f1 복사본에서 빌더 연결을 시험했다. FBX 앞뒤 축을 교정하고 초록 바닥을 기존 착지 판정에 맞췄다. 눈높이 1.62m 전후 캡처 6장, 바닥 8개 지점, 손 동선 3개, 아군·초기 목표물 시야의 충돌 광선을 확인했다. 아트는 고유 삼각형 30,324개다. 집기와 착지 캡처는 에디터에서 레벨 1 상태를 재현했다.
- 전용 TMP/TEMP와 출력 경로에서 공식 SDK 검증 메시지 0건, ZIP 생성과 종료 코드 0을 확인했다. Unity 내부 빌드 요약에는 두 플랫폼 모두 Failure가 남았다. Android·Windows 번들을 UnityPy로 열어 최종 씬 오브젝트와 메시 포함을 확인했고 ZIP CRC 검사를 통과했다. [결과와 로그](Exports/SquishySquad-art-local/README.md)
- 검증된 Squishy 씬과 맵 전용 아트를 원본 프로젝트에 반영했다. 공용 빌더의 영구 연결 호출은 위 문서에 기록했다. ADB에 Quest가 없어 실제 입장·집기·버프·던지기와 프레임 성능 확인이 남았다.

## 2026-11-18 — Tower Climb 협곡 아트 로컬 시험판

- Blender MCP로 4.3.2 공유 씬 읽기를 확인한 뒤 전용 배치 프로세스에서 사암 탑·아치·협곡 3D 메시를 제작했다. 원본과 재생성 스크립트는 Tools/TowerClimb, Unity 모델·재질은 Assets/Port/TowerClimb에 정리했다.
- TowerPortBuilder의 전용 아트 호출을 TowerClimbArt.Apply(content)로 연결했다. 원래 20·24·28단 코스에 밝은 모서리, 초록 시작 화살표, 민트색 정상 테두리와 안내판을 배치했다. Assets/Scenes/TowerPort.unity에 검증한 씬을 반영했다.
- Unity 6000.1.9f1 Android 타깃 전용 복사본 .codex/TowerClimbVerify에서 상면 79곳·손 SphereCast 72곳·입장 바닥 27곳과 기존 콜라이더 서명을 대조했다. 아트는 18,766 삼각형, 렌더러 42개다.
- 모델 임포트의 X축 반전을 내보내기에서 보정했다. 배치모드 첫 카메라 재질 초기화를 위한 두 번의 사전 렌더 후 최종 입장 캡처의 색을 확인했다.
- 최종 SDK 실행에는 TowerClimbTemp 전용 TMP/TEMP와 복사본의 Exports 출력 폴더를 사용했다. 공식 Validation·Windows/Android 패키징에서 오류·경고 메시지 0개, 내보내기 씬의 코스 콜라이더와 아트 유지, ZIP CRC를 확인했다.
- 산출물과 전후 캡처, 검사·SDK 로그, 406,482바이트 로컬 ZIP은 Exports/Tower-Climb-art-local/README.md에서 연결했다. 재생성 실행 스크립트 verify_tower_climb.ps1도 전용 TMP/TEMP를 설정한다.
- 남은 확인은 Quest CUSTOM 입장·손 동선과 충돌 체감·세 정상/패널·복귀·성능이다. 실제 헤드셋 플레이 결과는 아직 없다.

## 2026-11-18 — Cart Downhill 로컬 아트 시험판

- Blender MCP 4.3.2 씬 읽기로 연결을 확인한 뒤 독립 Blender 배치 프로세스에서 협곡·폭포·정비소·서로 다른 3개 게이트를 생성했다. 소스와 .blend는 Tools/CartDownhill, Unity 모델·재료·프리팹은 Assets/Port/CartDownhill에 정리했다. Cart 전용 빌더의 아트 호출을 검증 복사본에서 시험한 뒤 연결했다.
- Unity 6000.1.9f1의 CartDownhill-ArtVerify에서 9개 메시·10,995개 삼각형, 아트 재적용, 통로 캡슐 2개와 트랙 610개 위치의 손 여유 공간·바닥 지지를 확인했다. 입구와 지급점·트랙·게이트 판정 좌표, 기존 충돌체 및 Luau의 전후 일치를 검사했다. 플레이어 눈높이 7개 위치의 전후 캡처를 남겼다.
- 공용 SDK 임시 폴더에서 번들이 사라졌던 이전 패키징을 Cart 전용 TMP/TEMP로 재실행했다. 공식 SDK Validation 메시지 0건, SDK 종료 코드 0. ZIP CRC·두 번들 재파싱·아트와 SDK 셰이더 포함·단일 Cart 시작 씬·CUSTOM·포함 Luau 원문 대조를 통과했다. SDK 내부 Build Finished의 Failure 표시는 원본 로그와 시험판 README에 함께 기록했다.
- [로컬 결과와 캡처](Exports/Cart-Downhill-art-local/README.md), [시험 ZIP](Exports/Cart-Downhill-art-local/CartPort.zip). ZIP SHA-256은 `3724c3875e992ad7aad853607d562ef911dfce93ea741dfd79574f33dfed347f`이다.
- ADB 기기 목록이 비어 있어 실제 보드 지급·손과 레일 접촉·주행 가독성·Quest 성능은 [실기기 확인 순서](Exports/Cart-Downhill-art-local/QUEST-QA.md)에 남겼다. mod.io 업로드는 별도 요청 대기다.

### 2026-11-18 Tower 2~4인 경쟁 구현 시작

- TowerRun.txt를 공통 PortNet snapshot/GO 신호에 연결했다. 참가자별 높이·완주 순위/시간·낙하 복구, 공동 다음 탑과 재시작을 권한자 상태로 관리한다.
- TowerPortBuilder.cs 안내 문구와 Tests/test_tower_rules.py의 실제 2~4클라이언트 검증을 갱신했다. 기존 Blender 아트와 코스 배치를 기준으로 사용했다.
- 첫 4개 테스트 중 3개 통과. 공통 transport의 로비 재입장 term 불일치가 나머지 수렴을 막아 총괄에 재현을 전달했다. 공통 모듈은 담당자가 수정한다.
- SDK/Quest 두 대 검증과 배포는 아직 완료되지 않았다. 자세한 변경·검증·공통 합류 지점은 Reports/Tower/STATUS.md에 있다.

## 2026-11-18 Survivor 협동 멀티플레이 구현

SurvivorRun을 SDK Players 기반 2~4명 협동 권한 시뮬레이션으로 전환했다. 적 8개 풀·개별 HP/무적/자동 공격·공동 4/6/8 웨이브·재시작을 공유하며 HandHit → MultiplayerCommon → SurvivorRun으로 합성한다. PortNet sparse 원자 스냅샷과 우선 진동 신호를 재사용했다. 독립 다중 VM의 기본 및 로비 복귀 검사는 통과했고 Unity 6000.1.9f1의 기존 Survivor 아트 검증 복사본에서 SDK Validation 메시지 0건을 확인했다. 낮은 ID 무상태 참가자의 권한 인수가 진행을 초기화하는 공통 결함 회귀는 실패하여 총괄/공통 담당에 공유했다. 최종 공통 수정본 검증, Quest 두 대 시험과 배포 통합이 남아 있다. 상세는 Reports/Survivor/STATUS.md와 해당 폴더의 로그에 기록한다.

## 2026-11-19 — Cart 멀티플레이 구현 및 로컬 검사

- 변경 — CartRun.txt를 PortNet 독립 lifecycle로 전환했다. 2~4인 준비/카운트다운, 참가자별 순서 게이트, 권한자 결승 순위와 시간 제한, 이탈/낙하 DNF, 중도 관전과 재시작을 구현했다. phase signal의 revision과 전체 sparse snapshot으로 상태 역전을 차단한다. CartPortBuilder는 네 공식 지급기와 같은 출발선의 네 슬롯, 손으로 치는 가시적 준비판을 생성한다. 기존 Blender 아트를 재사용한다.
- 검증 — Tests/test_cart_multiplayer.py는 실제 MultiplayerCommon을 독립 VM에 조합하고 위치는 SDK Player 모킹에서 제공한다. 4인 순위/타임아웃, 동시 샘플 tie, 이전 round replay, 카운트다운 이탈, 새 낮은 ID 권한 인수와 로비 왕복, 이벤트 중복/유실, 추적 끊김과 14events/s 이하를 통과했다. Tools/CartDownhill/CartMultiplayerVerify.cs가 Unity SDK 검증과 출발점/지급기 충돌 proxy 및 아트 보존을 검사한다. 최종 실행 결과는 Reports/Cart/STATUS.md를 따른다.
- 제약 — 전용 Unity 복사본에 총괄이 통합한 MultiplayerSources.json·ReadLuau·패키저를 함께 복사해 검증한다. Quest 두 대 실제 플레이와 최종 내보내기/배포는 남아 있다.
- 다음 — 총괄 공통 조합 연결 후 통합 산출물 검사, Quest CUSTOM 2~4인 보드 지급·접촉·카운트다운·순위·성능 시험.


## Magnetic — 2026-11-19 멀티플레이 코드 시험판

- MagneticRun.txt를 PortNet 기반 전용 lifecycle로 교체했다. SDK 양손 제스처는 로컬 자력 가속·진동을 즉시 적용하며 authority는 원격 SDK 손 자세·조준·거리·쿨다운·serial로 순차 게이트를 검증한다. 2~4명, 참가 대기 3초+출발 대기 3초, 3단계 출구, 첫 완주자, 180초 제한/DNF, 결과 5초 후 재시작을 관리한다.
- snapshot의 비연속 키 1·11~14에 경기 단계·세대·타이머·우승자·참가자의 게이트·진행·결과·serial·쿨다운을 포함했다. 중도입장은 관전하며 SDK Players 위치를 재사용한다. 로비 복귀, 이탈, 권한 변경, 추적 끊김, 중복·지연 이벤트 로그를 남긴다.
- Tests/Magnetic/run_multiplayer.py는 실제 공통 모듈과 통합 MultiplayerSources.json의 합성을 독립 Luau 환경에서 실행한다. 4클라이언트 경쟁·5번째 관전, 2클라이언트 유실·로비복귀, 양손 당김/밀기, 3단계 순서·완주, 권한 이양, 낮은 ID 신규 authority의 기존 진행 복구를 통과했다. Reports/Magnetic/logs/Luau-multiplayer.log에 사용 소스 SHA256과 결과를 저장한다.
- MagneticPortBuilder의 TrialCommon 합성을 해제했다. 공용 ReadLuau/패키저/manifest 합류는 총괄 변경을 사용한다. 필수 씬 변경은 기존 MapDescriptor에 연결된 MagneticRun.asset의 재동기화이며 새 노드는 필요하지 않다. Blender 아트·9개 콜라이더·중력 -6/-3/-6 기준을 SDK 검사에서 비교한다.
- Tools/MagneticRun/run_unity.ps1 -Action ValidateMultiplayer로 검증 복사본에서 최종 통합 소스와 Unity 6000.1.9f1 SDK를 검사한다. 상세 결과와 다음 행동은 Reports/Magnetic/STATUS.md에 기록한다. Quest 두 대 실기기와 통합 시험 ZIP/배포는 남아 있다.

### 2026-11-19 Tower 멀티플레이 검증 결과

- 최신 공통 복구 모듈 및 단일 MultiplayerSources.json으로 Tower 실제 독립 VM 7테스트 PASS. 로비 왕복과 낮은 ID 중도 입장의 기존 경기 복구도 PASS.
- 공식 Luau 컴파일 exit 0, Unity 6000.1.9f1 Android SDK 검증 메시지 0건. 20·24·28개 발판·기존 충돌·Blender 아트와 1.4.0-mp-qa/maxPlayers=4 합성 확인.
- 아트 스타일 적용 후 경주 패널 안내를 넣도록 TowerPortBuilder를 보완했다. 통합 시 해당 빌더 재생성으로 안내와 TextAsset을 갱신한다.
- adb 연결 기기 0대. Quest 두 대 플레이, 총괄 통합 패키지 내보내기와 배포는 미완료다. Reports/Tower/STATUS.md 및 logs/Unity-final-common-recovery.log에 상세 결과를 저장했다.

## 2026-11-19 Fighting 멀티플레이 코드와 다중 VM

FightingDuel.txt/FightingRun.txt를 권한자 1대1과 FIFO 대기·관전, solo 더미 훈련으로 구성했다. 고·중단 손 궤적, 양팔 방어, 카운터, 양측 판정 hitstop과 블록 스턴, 체력·3라운드/2선승·재대결·이탈을 구현했다. 공통 PortNet과 MultiplayerSources.json을 재사용하고 공통 코드는 총괄/공통 담당이 통합한다.

`python Tools/FightingTraining/test_multiplayer.py`가 실제 공통 모듈 2~4개 독립 VM에서 일반 tick SDK손 타격/체력 공유, FIFO, 재대결, 추적 끊김, 지연·중복·순서역전·유실, 우선 신호 뒤 과거 snapshot 차단, 로비 왕복, 낮은 ID 신규 권한 인수와 기존 host 이탈을 통과했다. 로그는 Reports/Fighting/logs/multiplayer-tests.json. Unity6000.1.9f1 Android 전용 복사본 SDK Validation은 진행 중이며 Quest 두 대 실기는 미확인이다. bodyPosition 기준 고단/어깨 근사와 SDK hitstop 표현 제한은 Reports/Fighting/STATUS.md에 기록했다. 다음 행동은 SDK 결과 확인·최종 컴파일·총괄 통합 보고다.

## 2026-11-19 Survivor 협동 검증 마감

공통 복구 transaction 수정본으로 로비 왕복·낮은 ID 무상태 참가자 권한 인수까지 독립 VM 전체 15개 검사를 통과했다. Survivor onSnapshot의 의미 검증 실패 반환을 false로 명시했다. 총괄의 MultiplayerSources.json/check_exports.compose/ReadLuau/PortBatchExporter.Configure를 통한 1.4.0-mp-qa·4명 설정으로 공식 Luau 컴파일과 Unity 6000.1.9f1 SDK Validation 메시지 0건·종료코드 0을 확인했다. Tests/test_trials.py의 통합 suite 전환 뒤 테스트의 이전 AST mock 의존성을 제거했다. 필요한 씬 동기화는 기존 오브젝트/MapDescriptor의 합성 스크립트와 인원 설정이며 추가 아트/씬 오브젝트는 없다. 상세 및 해시/로그는 Reports/Survivor/STATUS.md, multiplayer-tests.log, unity-sdk-integrated.log, verified-sources.json. 두 Quest와 시험 ZIP/배포는 총괄 단계에 남는다.

## 2026-11-19 Hose Cleaner 협동 멀티플레이 구현

- HoseCleanerRun.txt를 2~4인 PortNet 전용 협동 규칙으로 교체했다. 권한자가 다섯 오염판·중복 완료·참가자별 물·공유 3단계·출구와 팀 재시작을 계산한다. SDK Players의 손 자세와 8m rayCast를 재사용하고 0.9초 입력 임대 및 같은 round의 재시작 재전송을 적용한다.
- 숫자 playerID를 복구 행에 저장해 탈퇴한 Player 참조 없이 상태를 인수한다. HandHit → MultiplayerCommon → HoseCleanerRun 합성은 총괄의 공용 ReadLuau/MultiplayerSources 설정을 재사용한다.
- Tests/test_hose_multiplayer.py가 실제 통합 합성을 독립 2~4VM에서 실행한다. 동시 청소·물 고갈/충전·가림/사거리·중복/역순/유실·권한 퇴장·중도 입장·로비 왕복·낮은 ID 무상태 인수·손 패널 재시작 유실·긴 프레임·원자적 의미 검증·14events/s를 확인한다. 최신 실행 결과와 공통 SHA는 Reports/HoseCleaner/STATUS.md를 따른다.
- Tools/HoseCleaner/HoseCleanerMultiplayerCheck.cs가 기존 Blender 아트 씬을 복사본에서 유지하면서 Unity6000.1.9f1 SDK Validation, 4인 설정, 5판 참조와 메시/충돌/배치 보존을 확인한다. Quest 두 대 실제 결과와 통합 배포는 별도이며 Reports/HoseCleaner/QUEST-QA.md에 확인 절차를 기록했다.

### 2026-11-19 Tower 복구 추가 회귀

Tower snapshot은 숫자 playerID만 영구 보관하고 첫 참가 승인 전에 newRound를 호출함을 확인했다. 최초 카운트다운·취소 대기·결과 대기에서 탈퇴자와 낮은 ID 입장자의 권한 복구를 추가해 실제 공통 모듈 독립 VM 테스트 10개가 통과했다. 런타임 소스 변경은 없으며 상세 기록은 Reports/Tower/STATUS.md에 있다.

- Magnetic 추가 회귀 — 첫 참가 승인에서 net:newRound()를 호출해 generation0 대기 명단의 donation 누락을 방지했다. 실제 PortNet의 첫 참가 대기·낮은 ID 인수·대기자 퇴장 수렴을 추가해 전체 PASS. snapshot 참가자는 숫자 playerID로 유지한다.

## 2026-11-19 Survivor 첫 참가 및 동시 입퇴장 복구 보완

Survivor의 참가자 상태는 숫자 playerID만 저장해 탈퇴한 live Player 참조에 의존하지 않는다. 전투 시작 전에도 의미 있는 roster가 생기므로 최초 참가 승인 시 newRound를 호출해 generation0 donation 제외를 피했다. 준비·전투·웨이브클리어·실패 상태에서 기존 권한자 퇴장과 낮은 ID 무상태 신규 참가가 동시에 일어나도 생존 follower의 committed snapshot으로 복구하는 실제 PortNet 회귀를 추가했다. Tests/test_survivor_multiplayer.py 전체 16개 PASS 및 공식 Luau 합성 컴파일 종료코드0. 수정 소스의 Unity6000.1.9f1 SDK 재검증 결과는 Reports/Survivor/unity-sdk-recovery.log 및 STATUS.md에 기록한다.

### 2026-11-19 Plunger 경쟁 멀티플레이 구현 및 검증

- Assets/Port/PlungerMultiplayer.txt, PlungerRun.asset, Tests/test_plunger_multiplayer.py와 Tools/PlungerLaunch/PlungerMultiplayerVerification.cs를 작성/갱신했다. 기존 PlungerRun.txt는 1.3.1 참고 소스다.
- 실제 공통 모듈 2/4 VM에서 즉시 발사, 소켓 중복 방지, 3단계·순위, 잘못된 조준 거부, 이벤트 중복/역순/유실, revision 역전 차단, 지연 중 아바타 이동, 추적 끊김, 중도 입장/퇴장, 로비 재입장, 낮은 ID 무상태 권한 인수, 재시작과 이벤트 예산을 확인했다.
- 공식 Luau 컴파일 PASS. Unity 6000.1.9f1의 기존 Plunger 아트 검증 복사본에서 최종 공통 소스/1.4.0-mp-qa/maxPlayers4와 SDK 검증 메시지 0건, 아트·콜라이더 보존을 확인했다. 최종 SDK TextAsset을 이 프로젝트에 반영했다.
- 연결 ADB 기기 0대. Quest 두 대의 조작/소켓 판정 허용치/시인성/프레임 검증과 총괄의 통합 ZIP 배포는 대기다. Reports/Plunger/STATUS.md, sdk-validation.log, verification.json에 상태와 재현 절차를 저장했다.

## 2026-11-26 — CoopAdventure 범위 보류

- 사용자 요청으로 우선 시험 대상을 단독 Squishy Squad 하나로 축소했다. 캠페인의 공통 관리자·보스·입구/출구 빌더와 v1.2 계약은 저장해 보존했다.
- 마지막 캠페인 독립 VM 테스트는 2026-11-20 PASS이며, 실제 앞 구역 입력부터 보스·최종 통로까지의 통합 플레이와 캠페인 SDK/Quest 검증은 남아 있다.
- 재개 시점, 변경 파일, 아트/API 의존성과 남은 합류 문제는 Reports/CoopAdventure/SamuraiCode/STATUS.md에 기록했다. 캠페인 추가 제작과 배포는 보류 상태다.

## 2026-11-26 — Squishy Squad 단독판 아트 재사용 점검

- 현재 씬·빌더·Luau와 기존 눈높이 캡처를 대조했다. 분홍 토끼와 파스텔 경기장, 실제 착지 범위에 맞춘 초록 전장은 재사용 가능하다.
- 집기/볼의 별도 접촉 표식 부재와 입장 안내판 일부 잘림을 기록하고 실제 판정 기준을 코드 담당과 맞추도록 총괄 채팅에 보고했다. Reports/Squishy/ART_REVIEW.md에 근거와 검증 범위를 정리했다.
- CoopAdventure 신규 아트 확장과 미완료 검증을 보류했다. 이번은 소스와 기존 캡처 점검이며 신규 Unity 실행·Quest 검증·업로드는 수행하지 않았다.

## 2026-11-26 — Squishy 단독판 범위 축소 및 기존 ZIP 대조

- 사용자 요청으로 Squishy 단독 게임 하나에 집중하고 CoopAdventure 확장을 보류했다. 기존 Exports/1.3.1-qa/SquishyPort.zip(1인, SHA-256 e61a999c2ddeec8c0981db19f5a75874b8b20058a12afa57ac1daa5715642147)과 최신 1.4.0-mp-qa 공유 소스를 대조했다. 최신 공유 소스를 포함하는 새 ZIP은 없다.
- 기존 ZIP 실제 Luau를 SDK mock에서 실행해 시작·집기·볼 버프·던지기·착지/자동전투·세 레벨(3/4/5처치)·손 패널 재플레이를 확인했다. CRC·UnityFS 헤더·공식 Luau 컴파일도 통과했다. 최신 공유 소스의 다중 VM 10시나리오 및 추가 세 레벨/입구 재시작도 통과했다.
- 실제 접촉 수치와 버전별 재시작 차이, 로그·산출물 경로를 Reports/Squishy/STATUS.md에 갱신했다. Quest 실기기 확인은 남아 있다. 새 게임 코드 변경·Export·업로드는 하지 않았다.

### 2026-11-26 — Squishy 1.3.1-qa 아트 안내 기준 확정

- 코드 담당이 실제 1인용1.3.1-qa ZIP에서 확정한 root 반경 집기, 양손23cm 안 접촉 후55cm 초과 벌리기·5초 버프, +Z 던지기와 손 패널 재시작 기준을 Reports/Squishy/ART_REVIEW.md에 반영했다.
- 몸통 손바닥 표식, 입구 보조판 재배치, 실제 동작 순서 문구의 세 가지 소규모 보완안을 준비했다. 최신 미배포1.4 소스와 구분했으며 모델·씬·규칙·ZIP 변경과 신규 Unity/Quest 검증은 수행하지 않았다.

### 2026-11-26 — Squishy 1.3.2-solo-qa 몸통 표식·튜토리얼 아트 구현

- 기존 분홍 토끼 몸통에 집기 반경 내 청록 손바닥 표식을 넣고 캔디 안내판을 정면에서 읽히는 x=-2.5 위치로 옮겼다. 실제 단독판 동작 네 단계와 최종1.3.2-solo-qa 표시를 영어 ASCII/LegacyRuntime 폰트로 구현했다.
- .codex/SquishyArtSoloVerify와 전용 TEMP/TMP에서 Unity6000.1.9f1 Apply2회 안정성·콜라이더/Ally변환 보존, 글리프·텍스트 경계·방향, 표식900버텍스 .35m내 검사를 통과했다. 새 프로세스에서 눈높이 캡처4장을 확인했다.
- 최신 아트 소스·모델·메시를 총괄에 인계했고 Unity 종료를 알렸다. 코드 담당이 최종 단독 스크립트 연결→Apply→SDK/Export를 진행한다. 실제 Quest 손 가림·조작감 검증은 남아 있다. Reports/Squishy/ArtSolo/STATUS.md에 명령·로그·캡처와 인계 파일을 기록했다.

### Squishy 단독판 동적 상태판 가독성 보완

- 코드 담당 요청으로 SquishyStatus를 (2.6,1.46,6.185)의 별도 보라 배경판으로 이동하고 scale .08 흰 글자로 키웠다. 이름은 유지하고 ASCII 최대3줄·줄당36자 계약을 총괄에 전달했다.
- 보유/버프·추적끊김·객체누락·밖착지·전투정체의 5개 3줄 예시를 판 내부 bounds와 글리프로 검사하고 눈높이 캡처했다. 총9장과 최신 Build/Capture exit0 로그를 Reports/Squishy/ArtSolo/에 보관했다.
- 아트 Unity 프로세스 종료와 최신 생성 에셋 전달을 총괄에 보고했다. 최종 단독 코드 연결·SDK/Export와 실제 Quest 확인은 코드 담당의 후속 결과다.

## 2026-11-26 — Squishy 1.3.2-solo-qa 수정 릴리스

- 사용자의 튜토리얼·집기 표시·선제 진단 로그 요청을 구현했다. 기존 1.3.1 ZIP의 단독 루프를 Assets/Port/SquishySolo/SquishySolo.txt로 분리하고, 최신 몸통 표식·왼쪽 안내·오른쪽 STATUS/HELP 판을 적용했다. 기존 멀티/캠페인 소스와 별개로 maxPlayers1을 직접 설정한다.
- 실제 입력 기반7테스트와 최종 ZIP 추출 소스의7테스트, 공식 Luau 컴파일, Unity6000.1.9f1 SDK Validation 메시지0·ZIP 생성·종료0을 확인했다. 두 플랫폼 번들·문자·폰트 참조·새 표식·정확한 CUSTOM 원문을 재파싱했다. 진행 로그 Failure 표기는 최종 저장 BuildReport(Android Succeeded, 오류/경고0) 및 실제 번들 검사와 대조해 기록했다.
- 최종 ZIP은 Exports/Squishy-1.3.2-solo-qa/SquishyPort.zip(979009바이트), SHA-256 81817ad36b45b423688891ad45317517379a6c44c4aac36bdbee59fc7f2580a0이다. Reports/Squishy/STATUS.md에 재현 명령과 전체 근거를 남겼다. upload-ready로 총괄에 전달하며 Quest 실기기 플레이는 남아 있다.

### 2026-12-03 TowerCoop 구현

별도 TowerCoop 소스/빌더/Release/실제2VM입력테스트를작성했다. 홀더유지→클라이머잠금→둘정상합류→공동확인/역할교대/재시작을검증했다. 동적발판1..20/24/28과실제패널노드를그래픽에인계했다. SDK/최종아트/번들감사는진행중이며 아직릴리스완료가아니다.

### Tower 2인 협동 아트 합류 — 2026-12-09

TowerCoopArt.ApplyCoop는 실제 TowerCoopBuilder.Build의 별도협동씬에 적용한다. 정적발판없는 Blender 탑과 단일Renderer 동적초록발판, 파랑유지·금색잠금·민트정상·A/B공동확인 안내를 구현했다. Unity6000.1.9f1 Android의 최종아트검증exit0으로 상태문구66개폭/높이·72발판Renderer·기본폰트/정면/양수scale·콜라이더/접촉marker보존을 확인했다. Reports/Tower/ART_REVIEW.md에 캡처8장·소스hash·코드인계를기록했다. 최종SDK/번들은 코드담당, Quest 두대접촉/가독성/성능은 별도확인이다.


### 2인 협동 릴리스 총괄 확인표 — 2026-12-09

현재 대상은 10개 독립 2인 역할분담 협동 맵이다. Reports/README.md의 현재 목표와 Reports/COOP-RELEASE-STATUS.md에 입력검사·아트인계·최종SDK/번들·실기기·업로드를 분리해 기록했다. 이전 솔로·개인경주·PvP와 보류 캠페인은 현재 릴리스 대상을 대체하지 않는다. 생성된 ZIP도 최종 아트 해시·정확 원문·2인 설정·두 플랫폼 감사가 맞기 전에는 완료본으로 표시하지 않는다. 이 문서 변경은 게임 코드 변경이나 배포가 아니며, 실제 Quest 두 대 플레이와 새 협동판 업로드는 아직 확인되지 않았다. 다음 행동은 각 담당의 확정 아트 합류와 로컬 최종 패키지 감사를 마치는 것이다.

## 2026-12-10 Survivor 2인 역할 협동 로컬 패키지 마감

2.0.0-coop-qa/maxPlayers2의 독립 Survivor 맵을 동결 아트로 SDK 내보냈다. 방어자 노출+파트너 오른손 타격, 구조·역할교대·공동4/6/8웨이브와 체크포인트/양쪽 재시작을 최종 ZIP 원문으로 실제2VM6테스트 통과했다. 공식 Luau 종료0, Unity6000.1.9f1 SDK 메시지0/종료0, Windows·Android BuildReport 각각Succeeded/오류0·경고0, 양번들의정확원문·기본폰트·깊이재질·필수객체·양면표식과동결아트일치를감사했다. ZIP 1,556,159bytes/SHA256 13807ae0c756668c8c3e4433769880c3e7a27ce5054399f16f0c7e73b9cca844. Exports/Survivor-2.0.0-coop-qa/{README.md,release-manifest.json,package-audit.json}에 근거를 저장했다. SDK의 Build Finished Failure 표기는 플랫폼별 실제 BuildReport와 구분해 보존한다. 로컬 패키지 준비 완료이며 두 Quest/외부 업로드는 미실행이다.

## 2026-12-10 — Squishy 2인 협동 아트 동결

- 실제 코드 소유 SquishyCoopMarkers.Build(content)→SquishySquadArt.Apply를 전용 .codex/SquishyArtCoopVerify/TempSquishyArtCoop/Unity6000.1.9f1에서 검사했다. 반복Apply·마커변환·콜라이더 속성·볼앵커·중앙손통로를 통과했다.
- 2인 역할·파트너12초강화·교대·대기/복구·공동진행의 눈높이12장과 역할판 깊이2장을 확보했다. 공식 Depth Text Shader의 queue3000/ZTestLEqual을 적용하고 뒤ON/OFF동일·앞차이 렌더비교를 통과했다. 손패널이튜토리얼을덮는결함은 transform/판정유지+열린테두리Mesh로 수정했다.
- Check/Capture 종료0, 원본아트·모델·재질·meta복사, 파일/hash 동결과 Unity종료를 짝코드 및 총괄에 보고했다. Reports/Squishy/ArtCoop/STATUS.md와 frozen-art-hashes.json이 인계기준이다. 코드 최종SDK/Export와 실제Quest2대검증은 후속이며 외부업로드·커밋은수행하지않았다.

## 2026-12-10 Fighting 1.5.0-coop-qa 인계

두 명 필수 방어/패링→파트너 카운터·패턴별 교대·3구간 공동 체크포인트·양측 손판 재시작을 구현했다. 기존 solo/PvP/캠페인은 현재 릴리스에서 제외했다. 최종depth 아트와 실제 빌더 저장씬 합류검사 PASS, ZIP추출 원문으로2VM4테스트 및 공식Luau컴파일 PASS, SDK 메시지0, Windows/Android 실제 번들·2인CUSTOM·폰트/LEqual깊이재질·정확원문 감사 PASS. 각 플랫폼 native보고서를 별도 재로드해 Succeeded(1)/errors0/warnings0를 확인했고 SDK로그의 Build Finished Failure 차이를 원본보고서/JSON과 함께 보존했다.

최종 Exports/Fighting-1.5.0-coop-qa/FightingPort.zip은599043 bytes, SHA256 7890dc1589a3a27101d9b52b18c43a83b248dc7d8f7f066f8fcdfe0581c84acf다. release-manifest.json의 releaseReady=true. Reports/Fighting/STATUS.md·README 및 출력 README/package-audit.json에 재생성법/플레이순서/근거를 기록했다. 로컬 패키지 준비 완료이며 Quest 두 대 플레이/성능과 외부업로드는 미실행이다.

## 2026-12-10 — Squishy 필수2인 협동 로컬 패키지 완료

- 새2.0.0-coop-qa 소스와 실제 SquishyCoopMarkers.Build/최신아트를 합류했다. 운반자와 별도파트너강화가 있어야 전투가 진행되며3라운드역할1/2/1교대와양측준비/다음/재플레이를 구현했다. 한명일때대기,이탈정지/교체·복구,실패체크포인트를 포함한다.
- 최종ZIP추출소스의실제2VM5시험·공식Luau,SDK검증,Windows/Android각nativeBuildReport Succeeded/오류·경고0 및그번들바이트SHA의ZIP일치,CRC/정확원문/정원2/필수오브젝트/깊이폰트/노랑볼/열린패널감사를통과했다. 동결아트64파일과실제빌드복사본도동일하다.
- 정점수증가하한으로인한검사기오판은동결메시의모든위치·색·인덱스와실제볼앵커노랑표면검사로교정했다. 코드변경없이확정아트를엄격히대조했다.
- Exports/Squishy-2.0.0-coop-qa/SquishyPort.zip,1044201바이트,SHA256 564da73a73b1e92269e4c1d73d2affb0f1f79c9d8fe1bdd7330e5b9bb1e0b538. README/package-audit/release-manifest/native-build-reports 및 Reports/Squishy/STATUS.md에근거를저장했다. release-ready이며실제Quest2대는미검증이다. 업로드/커밋은총괄이담당한다.

### 2026-12-10 Plunger 2인 협동 로컬 패키지 인계

- PlungerCoop 전용 소스·빌더·2VM 입력 회귀·감사기를 추가하고 동결 협동 아트를 합류했다. 세 구간 안전 유지→파트너 발사→양측 정박점 합류→역할교대와 공동 복구/재시작을 제공한다.
- 최종 ZIP 추출 원문의 실제 2VM 7종 및 공식 Luau 컴파일 PASS. Unity6000.1.9f1 SDK Validation 메시지0·Export exit0, Windows/Android BuildTarget19/13·정확원문·2인설정·필수노드·폰트/깊이/아트감사 PASS.
- 두 native 플랫폼 BuildReport result1/errors0/warnings0과 공개 API Succeeded 확인. SDK 콘솔의 Failure 표기 차이 및 native Win64/Standalone과 공개 StandaloneWindows64 이름 대조 근거를 보존했다.
- Exports/Plunger-2.0.0-coop-qa/PlungerPort.zip 220155B, SHA256 5a192f7f75b4d4545edff66258ffb503e34ae1e443702b964de0d6324b8e83a9. README/package-audit/release-manifest 및 Reports/Plunger/STATUS.md에 인계했다. 로컬 release-ready이며 실제 Quest2대와 총괄 업로드는 대기다.

## 2026-12-10 Hose Cleaner 2인 역할 협동판 최종 인계

HoseCleanerCoop/HoseCleanerCoop.txt와 전용 builder/release를 사용해 펌프 유지·파트너 분사 동시 기여, 판별 역할교대·체크포인트, 공동출구·두 패널 다음/재플레이를 구현했다. 기존 Solo/MP/캠페인 소스는 보존했다. 최종 아트 Apply578212dc...의 작은 펌프표찰/구간별HUD/공식Depth Text Shader와 LegacyRuntime 폰트를 보존해 maxPlayers2 CUSTOM ZIP으로 내보냈다.

최종 ZIP은 Exports/HoseCleaner-1.5.0-coop-qa/HoseCleanerPort.zip,252798B,SHA256 e3403640854731651b281782fc6228206ed3db5595743cf76dcef28f4c2a7afc다. ZIP 추출 원문으로 실제2VM입력5테스트와 공식Luau 컴파일을 통과했고 SDK Validation 메시지0, Windows/Android 실제UnityFS 파싱·원문/폰트/깊이재질·아트hash 감사를 통과했다. SDK의 Failure 요약 문자열은 보존했으며 실제 Android native보고서와 Windows 독립 native incremental 검증의 정확ZIP payloadSHA로 두 플랫폼 Succeeded(1)/오류경고0을 대조했다. manifest만 나열하는 Windows 캐시 보고서는 native 파일114450B의 전체SHA와 ZIP 동등성을 추가 검사했다.

전체 준비완료 판정과 한계는 Exports/HoseCleaner-1.5.0-coop-qa/README.md, package-audit.json, release-manifest.json 및 Reports/HoseCleaner/STATUS.md에 있다. Quest 두 대 실기기는 미검증이며 외부업로드/추가Git커밋은 총괄이 맡는다.

## 2026-12-10 Cart 2인 협동 QA 패키지

CartCoop 전용 소스/빌더로 주행자와 전방 개방자가 상호 기여하고 세 구간마다 역할을 교대한다. 마지막 공동 도크 도착·양측 손 패널 재시작, 낙하/이탈 시 공동 체크포인트 복구를 구현했다. 기존 솔로/4인 경주와 캠페인은 보존했다. Exports/Cart-2.0.0-coop-qa/CartPort.zip은 maxPlayers2이며 최종 추출 원문 2VM5테스트·Luau·Unity6000.1.9f1 SDK0메시지·Windows/Android 번들 및 개별 Succeeded/0error BuildReport·동결 아트/폰트/depth/CRC 감사를 통과했다. 로컬 패키지 준비 완료, 실제 Quest 두 대와 외부 업로드는 미실시다. bytes/hash/원시 BuildFinished Failure 표기와 정확한 개별 보고서 판독은 Reports/Cart/STATUS.md 및 해당 Exports의 release-manifest.json을 따른다.


## Magnetic — 2026-12-10 독립2인 협동 패키지 마감

- 두 사람의 유지/통과·반대편 해제/고정·합류를 세 구간에서 교대하는 MagneticCoop 전용 소스/빌더/아트를 최종 통합했다. maxPlayers2, 공동 체크포인트·이탈복구·출구·재시작이다.
- 최종ZIP 추출원문으로 실제2VM5테스트와 공식Luau컴파일 PASS. Unity6000.1.9f1 SDK 메시지0·Windows/Android Export0, 원문/폰트/depth/필수객체/다리/CRC/두native보고서의 ZIP 번들 SHA256 감사를 통과했다.
- SDK 로그의 양플랫폼 Build Finished Failure 표기는 별도로 보존했다. 각 Native BuildReport를 호출반환직후 캡처·새에디터재로드해 Succeeded/errors0/warnings0을 확인했다.
- Exports/Magnetic-2.0.0-coop-qa/MagneticPort.zip 161971 bytes, SHA256 2757c089de2e87315d475abc7e6ceed335cf822913e91f42c297f6fdea82b21a. README/package-audit.json/release-manifest.json을 저장했다. Quest2대 실기기와 mod.io 업로드는 남아 있다.

### 2026-12-10 TowerCoop 최종 인계

최신동결아트22파일을적용한독립2인협동ZIP385684B/5b55a48d348c1ef995ccdf44d16de86f547b4ef7392e5d30294af7d52521b09a를로컬준비완료로기록했다. 최종ZIP원문6VM테스트·Luau·SDK·양플랫폼실제BuildReport·번들/폰트/깊이재질/72발판/원문CRLF까지의일치감사PASS. 초기CaptureReport누락을본인Release의SDK완료경계처리로수정해Windows/Android 원본보고서도보존했다. SDK로그Failure와NativeSucceeded차이를README에명시했다. 상세자료는Exports/Tower-2.0.0-coop-qa 및 Reports/Tower/STATUS.md. 실Quest2대미검증,외부업로드미수행.

## 2026-12-10 — Samurai 협동 아트 최종 인계

- 두 준비 원·협동 역할/대기/복구 안내와 3×36 ASCII 상태판, 금색 방어막/청록 핵 모델을 SamuraiCoopArt.Apply에 연결했다.
- 실제 SamuraiCoopRelease.BuildMap 기반 Unity6000.1.9f1 검사 exit0. 본문폭/높이, 내장글꼴/깊이재질, 기존marker/collider/양수scale와 준비/강화 동선이 PASS했다. 작은글자와 빈배경의 Help 가림을 수정했다.
- 노출 핵이 기존 정령 몸체에 가리던 결함을 캡처로 발견했고 코드 담당이 본체 표시 조건을 수정했다. 노출 핵 클로즈업을 포함한 캡처10장을 Reports/Samurai/art-captures에 저장했다.
- 아트해시 B21E4B924CCA9EBBA5E0FEAB33392A89DB79D5CF0D7B18617A3669DE5983BB2E를 동결하고 ART_HANDOFF.json으로 코드/총괄에 인계한다. 최종 SDK/양플랫폼 패키지는 코드 담당 소유이며 Quest 두 대 조작/성능 확인은 미실행이다.


## Samurai — 2026-12-10 독립 2인 협동 로컬 패키지 마감

방어막/핵의 필수 역할분담·웨이브 교대·공동 체크포인트/재시작을 구현했다. 동결 B21E4B 아트와 핵 노출 표시를 통합한 최종 ZIP 추출원문 실제2VM 7검사·공식Luau·SDK 메시지0·Windows/Android 실제 번들 원문/2인/폰트/depth/아트/CRC 감사를 통과했다. SDK 마지막 Android 및 별도 양플랫폼 native BuildReport의 Succeeded/오류0/경고0과 로그 Failure 문자열의 구분은 Reports/Samurai/STATUS.md에 기록했다. 로컬 준비 완료, Quest2대·공개배포·업로드는 미실시다. 최종 bytes/hash/재생성은 Exports/Samurai-1.4.0-coop-qa/release-manifest.json 및 README를 따른다.


### 10개 독립 2인 협동 로컬 QA 최종 마감 — 2026-12-10

최종 ZIP 10개에서 추출한 실제 CUSTOM 원문으로 독립 2VM 입력 검사 총58건, 공식Luau컴파일10개, 게임별 패키지 감사10개가 모두 통과했다. 각 게임의 확정아트·정원2/CUSTOM·Windows/Android 번들·폰트/depth·필수객체·CRC/해시 및 플랫폼 보고서의 구체 근거를 game별 release-manifest/README에 보존했다. 최종 ZIP과 플레이 방법/정규화한 manifest는 Exports/Coop-QA-20261210에 모았으며, 총괄 검증 결과는 Reports/FinalCoopQA-20261210/results.json이다. 연결된 원본 My project Unity6000.2.6f2에서는 MCP로 시작/10게임 총11씬의 누락스크립트·깨진프리팹/객체참조0과 시작화면33초 Play·콘솔오류경고0을 확인했고, EditMode 실제테스트0개는 통과건수에 포함하지 않았다. 유즈맵 SDK는 별도Unity6000.1.9f1이며 두 검증범위를 구분한다. 실제Quest두대 입력·양안·성능/네트워크 런타임과 mod.io 업로드는 미실행이다. 로컬 QA 준비 완료이며 공개배포·실기기완료를 의미하지 않는다.


### Squishy 업로드 전 진단 보완 — 2026-12-22

PortOrigin 누락 최초1회 OBJECT_MISSING 및 heartbeat fault명을 추가했다. 기존복구정책/2인협동루프/아트/버전유지, 공통Net과다른맵무변경. 실제SDK객체누락주입32초진단과기존입력루프를포함한최종ZIP6개2VM시험·공식Luau·Unity6000.1.9f1 SDK메시지0/Export0·양번들원문/2인/폰트depth/동결64파일감사를통과했다. 같은Exported씬독립native Windows/Android보고서는Succeeded/0오류0경고이며보고번들SHA=ZIP번들SHA로연결된다. SDK원래플랫폼보고서로범위를확대해주장하지않는다. 최종ZIP 1043820bytes/SHA256 be8b72338adcc6f86ff52bee0166f954dfe716cce55ec36afd53403830cad716, Exports/Squishy-2.0.0-coop-qa/release-manifest.json 및 Reports/PreUploadQA-20261222/가근거다. Quest두대/업로드는미실행이며총괄이컬렉션과업로드를관리한다.


### 2026-12-22 업로드 전 QA 및 비공개 10종 업데이트
최종ZIP코드 2VM59검사/컴파일10개PASS. Squishy 원점누락로그1회·heartbeat fault명과실제누락주입검사추가, 해당맵만재Export. 나머지9ZIP보존. 기존10mod에새협동파일업로드/페이지버전확인/솔로설명갱신/Private유지확인. 모두게임관리자승인Pending이며Quest2대플레이미확인. 근거 Reports/PreUploadQA-20261222/README.md, packaged-results.json, upload-status.json.

### Fighting 동료 봇 준비
1.6.0-bot-qa 전용 소스/빌더/체커를 분리하고 사람1인 실제입력 전구간·교대·재시작/정지완료금지/추적/실제2인교체/기존2인 회귀5개와 공식Luau 컴파일을 통과했다. SDK 실행은 총괄 슬롯 대기다. 근거 Reports/Fighting/STATUS.md.


### 2026-12-24 혼자 테스트하는 동료 봇 10종 착수
사용자가10개모두동료봇을요청했다. Design/SOLO-COMPANION.md의한사람연습actor/실제두명교체/역할교대/명시적인SOLO+BOT표시계약으로진행한다. 공용CompanionCommon/CompanionMarkers는총괄소유이며게임별코드채팅10개가각상대역할동작과입력검사를담당한다. SDK Players/PortNet권한에가짜참가자를넣지않는다. 이전업로드ZIP은보존하고신규버전출력으로분리한다. 현황 Reports/SoloBotQA-20261224/STATUS.md.


## Samurai 1.5.0-bot-qa 입력검증

한명+동료봇의 반대역할/3wave/교대/replay,정지인간완료금지,추적소실,실제2인교체와2인회귀 PASS. 기존판보존. SDK/Export는 총괄슬롯 대기로 미실행이며 로컬패키지미완료. Reports/Samurai/STATUS.md의봇절과bot-verification.json을따른다.


## Squishy 2.1.0-bot-qa 소스 검증

사람1명+상대역할 동료봇을 게임 전용 어댑터에 구현했다. 사람 입력3구간/교대/replay·정지/추적·실제2인교체·기존2인회귀3시험 통과. 기존Net/Companion공통은 수정하지 않았다. Reports/Squishy/STATUS.md의 READY_REPORT를 기준으로 총괄 Unity슬롯 배정 후 전용SDK/Export를 진행한다. 현재 봇ZIP은 없고 기존업로드ZIP은 보존한다.


### Echo 2.1.0-bot-qa 준비

Echo 동료 봇의 상대역할 입력과 1인/실제2인 교체를 구현했다. 실제 입력 9개 모킹·공식Luau 컴파일 통과. 기존ZIP 보존, 새출력 Echo-2.1.0-bot-qa, maxPlayers2. Unity는 총괄 슬롯을 기다린다. 상세 Reports/Echo/STATUS.md 및 READY_REPORT.json.


## Samurai 1.5.0-bot-qa 최종 패키지

1006712 bytes / SHA256 5b377cb381f20127cf33c3832f297fb729c8a344c69b061bbbc08d387291b158; 최종추출원문 한사람+봇/2인10검사·Luau·SDK·양번들·봇폰트/depth/CRC PASS. 로컬준비완료, Quest2대미검증. Reports/Samurai/STATUS.md와 새출력 release-manifest.json 참조.

### Squishy bot 2.1.0 안내·권한이양 후속검증

추가 안내감사: 새빌더의 Apply 후 override로 SOLO + BOT OR TWO PLAYERS/1.5초 동료합류/라운드역할교대/실제사람의봇교체 안내를 반영했다. 공용아트는 무수정. 새체커는 양번들 CompanionStatus 포함 실제폰트·depth·atlas/characterSize .42/4마커 초기renderer false·collider0 및 구형 필수2인 문구 제거를 검사한다. 권한자 이탈→남은사람 권한이양→봇→새실제사람 합류 후 정상승리, 지연·중복·재정렬·유실입력/로비봇교체·복귀, missingOrigin 회귀를 포함한5시험과 공식Luau exit0. SDK/Export는 아직 슬롯대기이며 번들감사 실행 전이다.

Fighting 봇판 FINAL. Exports/Fighting-1.6.0-bot-qa/FightingPort.zip 606241B / bdaf44908491b4faafbdd3011c1e0b1fc07fef32001870ff0b1578ab63634acc. 최종추출원문6회귀/Luau/SDK/양번들·봇마커·안내·폰트depth·native직렬보고서감사PASS. release-manifest readytrue, 자기Unity종료/슬롯반환. Quest·업로드미실행. Reports/Fighting/BOT-README.md.

## Hose Cleaner 1.6.0-bot-qa 최종 인계
한 사람의 SDK 입력으로 동료봇과15판/3구간/역할교대/재플레이를 검증했다. 실제2인 교체와 권한 이전을 포함한 ZIP추출4테스트+2인3회귀/공식Luau/SDK/양번들/폰트·depth·봇4객체·collider0/native보고서 감사 PASS. 256821B SHA256 c50f10cf7980300234d0fac238b9bba34a8c16d34167b1de14fb638c74a52a7d. Exports/HoseCleaner-1.6.0-bot-qa/release-manifest.json과 Reports/HoseCleaner/STATUS.md 참조. 기존1.5ZIP 보존, Quest실기기 미검증.


## Samurai 1.5.0-bot-qa 최종 패키지

1003882 bytes / SHA256 726c01211ead5102a3e75cdcdb2e0094972916a61e451401c26c10dcaf85b23c; 최종추출원문 한사람+봇/2인10검사·Luau·SDK·양번들·봇폰트/depth/CRC PASS. 로컬준비완료, Quest2대미검증. Reports/Samurai/STATUS.md와 새출력 release-manifest.json 참조.


## Samurai 1.5.0-bot-qa 최종 패키지

1003882 bytes / SHA256 726c01211ead5102a3e75cdcdb2e0094972916a61e451401c26c10dcaf85b23c; 최종추출원문 한사람+봇/2인10검사·Luau·SDK·양번들·봇폰트/depth/CRC PASS. 로컬준비완료, Quest2대미검증. Reports/Samurai/STATUS.md와 새출력 release-manifest.json 참조.

### Tower 2.1.0-bot-qa 로컬 완료

한 사람+동료봇/실제두사람 전환판 최종 ZIP 392685B, SHA256 2bd108a1f3677aeb588935079decb73c1f4df4436599fe2bbdbc615a874819a2. 최종ZIP원문8입력테스트·공식Luau·SDK·양플랫폼native보고서/번들/신규튜토리얼/봇마커font·depth·.42·초기숨김·무충돌감사PASS. Exports/Tower-2.1.0-bot-qa의README/package-audit/release-manifest로인계. 기존2.0과공용Net/아트는보존. 실Quest미검증이며모든본인Unity종료후슬롯반환.


### Echo 봇판 최종 로컬 패키지

2.1.0-bot-qa maxPlayers2. 456,802바이트, SHA256 5be4c05e4d9815f5ba3311389bc906221cf406f026fc6d2b5060d43af6071652. ZIP추출9테스트/Luau·SDK·양번들·폰트/depth/atlas/마커감사·각플랫폼BuildReport 통과. Exports/Echo-2.1.0-bot-qa/README.md 및 Reports/Echo/STATUS.md. Quest 미검증, 업로드 총괄담당.

## Cart 2.1.0-bot-qa FINAL

한 실제 사람+표시 경로 연습 actor 또는 실제2인 모드를 추가했다. 사람의 주행/전방스위치 구간교대와 준비/replay 입력을 유지하며 실제사람 입퇴장시 공동checkpoint복구한다. SDK송신자/회원에봇을추가하지않았다. 새ZIP 715192B/e0705038272decdc667c84149ed0c7b5a711dcbbbf6bbb6679b5a7e93879cb89는 최종추출4입력테스트/Luau/SDK0메시지/양실제번들/마커숨김·충돌0·폰트depthatlas.42/개별nativeSucceeded 감사를 통과했다. Exports/Cart-2.1.0-bot-qa의 README와manifest에 근거를 저장했다. 기존2.0ZIP보존, Quest미검증, 외부업로드미실시, SDK슬롯반환.


### Magnetic 동료봇2.1.0 FINAL

전용MagneticBot 소스와정상협동판정으로한사람+봇/실제2인교체·3구간교대·공동완료/replay를검증했다. 최종ZIP 168333 bytes, SHA256 ead933d829ca4c02b7f89c6e8f6a140d6b765005c3607bf4ba955fe3006711d9. 추출소스4입력/공식Luau/SDK/두번들·NativeReport/새안내·4봇표식실감사PASS. Reports/Magnetic/STATUS.md 및 Exports/Magnetic-2.1.0-bot-qa/를참조한다. 실Quest미검증,업로드대기.

## Survivor 동료 봇 2.1.0-bot-qa 로컬 마감

사람1명+상대역할봇/실제2명교체를기존Guard/Striker판정에연결했다. 최종ZIP추출8입력검사와공식Luau0,SDK메시지0/Export0,Windows·Android각BuildReport Succeeded/오류0·경고0 및정확원문/정원2/봇4marker숨김/충돌0/양수scale/font-depth-atlas/characterSize.42/새안내감사통과. Exports/Survivor-2.1.0-bot-qa/SurvivorPort.zip 1,561,611bytes/SHA256 6cfa08df830a62f9597890bb2dc6b71aa871ebff290f3b32f43fb641ec30afe3. README·manifest·두감사json을저장했다. 기존2.0ZIP은보존하고두Quest실기기/업로드는미실행이다.


### Squishy 2.1.0-bot-qa FINAL

1061527 bytes; SHA256 61ae30306eb685e2e02f0c006f63601472d605fd54eb30d3f72a8aafc78e3cea. SDK/WindowsAndroid/정확원문/64동결아트/봇4마커·depthfont.42/ZIP추출5입력시험/Luau PASS. 로컬 패키지 준비 완료, 실제Quest 미검증. 새출력 release-manifest.json 및 Reports/Squishy/STATUS.md 참조.

### Plunger 2.1.0-bot-qa FINAL

- 한 사람은 안전 유지와 발사 역할을 3구간에서 교대하며, 봇은 기존 손 샘플/발사/패널/정박 판정을 통과하는 상대 입력만 제공한다. 실제 두 번째 사람 입장/이탈은 체크포인트에서 봇과 교체한다.
- ZIP 추출 원문 입력 7종·공식 Luau PASS, Unity6000.1.9f1 SDK0메시지/export0, 양 native report result1/errors0/warnings0, 양번들 정확원문/2인/CUSTOM/새안내/4marker hidden·collider0·positive·font·depth·atlas·.42 PASS.
- Exports/Plunger-2.1.0-bot-qa/PlungerPort.zip 231637B SHA256 26ce744666acbc6622b47ff54a1d0e857443cc3ab4b9850db5058d8655f635df. README/package-audit/companion-marker-audit/release-manifest 및 STATUS에 인계. 자기 Unity0, 슬롯 반환. Quest2대·외부업로드는 대기.


### 2026-12-24 동료 봇10종 로컬 패키지 마감
실제한사람손몸으로상대역할봇과전구간/교대/replay,정지·추적소실/실제2인전환·권한이양/기존2인회귀를각전용SDKmock으로구현했다. 총괄최종ZIP65입력+공통5검사/컴파일10개/실양번들동료4marker·font/depth/atlas/.42/hidden·collider0감사10개PASS. pinnedUnity SDK/WindowsAndroid 및개별보고서범위보존. 기존ZIP해시불변. 신규 Exports/Solo-Bot-QA-20261224/README.md와manifest.json/Reports/SoloBotQA-20261224/STATUS.md가현재기준. 실제Quest단독/두기기간플레이와외부업로드는미실행으로구분한다.
Plunger bot wrist fix: independent Quat.fromDirection(+Z) in BotAdapter/generated source. Rotation-aware down/back regression failed before and passed after. Final ZIP extracted 8 tests/Luau/SDK/both bundle audits/native reports PASS. 231808B SHA256 726d573e3ba07ec1c3e54bf8199beb49aba55ba5361870abc09e6e3cdd35a670. Own Unity0, slot returned; Quest unverified.

2026-12-24: 사용자 이번 배치 약관동의 후 기존 Private 맵10개를 최종 bot-qa ZIP으로 업데이트. 페이지 현재버전/Private/한글 solo+bot 소개10개 확인. 원격파일ID와 로컬ZIP해시=Exports/Solo-Bot-QA-20261224/upload-status.json. 실제Quest검증은 미실행.
