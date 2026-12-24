> **2026-12-24 동료 봇10종 로컬 QA 완료:** 혼자 또는 두 사람으로 플레이하는 새 `bot-qa` 파일은 [최종 ZIP·플레이 방법](GorillaTagPort/Exports/Solo-Bot-QA-20261224/README.md), 검사는 [동료 봇 QA](GorillaTagPort/Reports/SoloBotQA-20261224/STATUS.md). 맵 입력66검사+공통5검사/컴파일10개/실양번들감사10개 PASS. 기존 비공개 mod.io 맵10개를 봇판으로 업데이트했고 현재버전·비공개·혼자시작 설명을 확인했다.

# Single — Unity VR 프로토타입 모음

**2026-12-10 최신 결과:** Gorilla Tag용 독립 **2인 역할분담 협동 맵 10개**의 로컬 QA 패키지를 완성했다. [테스트 ZIP·두 사람의 플레이 방법](GorillaTagPort/Exports/Coop-QA-20261210/README.md), [최종 검증표](GorillaTagPort/Reports/COOP-RELEASE-STATUS.md)를 참고한다. 최종 ZIP 추출 코드 검사 58건·Luau 컴파일 10개·패키지 감사 10개가 통과했다. 실제 Quest 두 대 검증과 mod.io 업로드는 별도다.

유즈맵 제작 프로젝트는 `GorillaTagPort/`이며 SDK 검증 버전은 Unity **6000.1.9f1**이다. 아래 `My project/` 설명은 Unity 6000.2.6f2의 원본 프로토타입을 다룬다. 연결된 MCP가 원본 프로젝트를 가리키는 경우 유즈맵 프로젝트와 구분한다.

`My project/`에 여러 VR 게임 실험을 씬별로 모은 Unity 프로젝트다. 현재 에디터 버전은 `6000.2.6f2`이며 URP, OpenXR, Input System, XR Hands를 사용한다. Auto Hand와 Gorilla Locomotion 등 외부 에셋도 `Assets/`에 포함되어 있다.

**Unity Hub에서 열 폴더는 `C:\Users\USER\Single\My project`다.** 바깥쪽 `Single` 폴더를 열면 아래 게임 씬이 보이지 않는다.

## 구조

| 경로 | 역할 |
| --- | --- |
| `My project/Assets/Scenes/` | 프로토타입 씬과 기본 `SampleScene`; `Gorilla/`에는 이동 실험 씬 |
| `My project/Assets/Scripts/Core/` | 공통 `PlayerRig`, `ILocomotionDriver`, 이동 관측 어댑터, XR 모드 전환 |
| `My project/Assets/Scripts/{Survivor,Samurai,Tower,Magnetic,Echo,HoseCleaner,Plunger,Cart}/` | 각 게임의 런타임 로직. `Danmaku/`, `Weapons/`, `Locomotion/`은 보조 시스템 |
| `My project/Assets/Scripts/Editor/` | 씬별 `*SceneBuilder`와 공통 생성 도구 `MakeAssetsUtil`, `AutoHandRigFactory` |
| `My project/Assets/Prefabs/`, `Materials/`, `Settings/`, `XR/` | 게임 에셋, URP와 XR 설정 |
| `My project/Packages/`, `ProjectSettings/` | Unity 패키지와 프로젝트 설정 |
| `My project/.claude/` | 설계 문서, 스크립트 규칙, 지식 인덱스 |
| `My project/RULES.md` | 프로젝트 작업 제약 |
| `HANDOFF.md` | 이전 작업 시점의 인수인계 기록. 현재 상태는 이 README와 실제 파일을 우선 확인 |
| `MAINTENANCE.md` | 전체 게임 씬 점검 결과, 반복 검증 절차, 후속 리팩토링 순서 |
| `GorillaTagPort/PORTING_STRATEGY.md` | Gorilla Tag 유즈맵 10종 변환 기준·우선순위·생산 절차 |
| `GorillaTagPort/PORT_LOG.md` | 유즈맵별 구현·검증·미확인 사항 기록 |

## 프로토타입과 씬 생성

Unity 에디터에서 `My project/`를 열고 **`Assets/Scenes/START GameHub.unity`**를 Play하면 게임 선택 화면이 나온다. 이 씬은 `XRPlayer` 프리팹의 카메라·양손을 사용한다. VR 컨트롤러로 게임 버튼을 가리키고 트리거를 눌러 입장한다. 게임 중 컨트롤러의 메뉴 버튼을 누르면 손 레이가 보이는 게임 메뉴가 열린다. **홈으로 · 게임 선택**을 가리키고 트리거를 누르면 시작 화면으로 돌아간다. VR `B/Y` 버튼으로도 홈으로 갈 수 있다. 데스크톱에서는 `B`(한글 입력 `ㅠ`)·Esc로 메뉴를 연다. 각 빌더 메뉴는 씬을 다시 구성하고 저장한다. 스크립트의 생성 로직을 바꿨다면 해당 메뉴를 다시 실행해야 씬에 반영된다.

| 게임 | 씬 | 에디터 메뉴 | 상태 |
| --- | --- | --- | --- |
| 시작 화면 | `START GameHub.unity` | `Tools/Game Hub/Build Start Scene` | 빌드 첫 씬 |
| Survivor | `Game1 tang.unity` | `Tools/Survivor/Build Game` | 씬 있음 |
| Samurai | `Game2 samu.unity` | `Tools/Samurai/Build Samu Scene` | 씬 있음 |
| Tower | `GAME3 tower.unity` | `Tools/Tower/Build Crumbling Tower Scene` | 씬 있음 |
| Magnetic | `GAME4 Mag.unity` | `Tools/Magnetic/Build GAME4 Scene` | 씬 있음 |
| Echo | `GAME5 eho.unity` | `Tools/Echo/Build GAME5 Scene` | 씬 있음 |
| HoseCleaner | `GAME6 hose.unity` | `Tools/HoseCleaner/Build Game` | 씬 있음 |
| Plunger | `GAME7 plunger.unity` | `Tools/Plunger/Build Game` | 씬 있음 |
| Cart | `GAME8 cart.unity` | `Tools/Cart/Build Game` | 씬 있음 |
| Squishy | `GAME9 squishy.unity` | `Tools/Squishy/Build Demo Scene` | 테스트 씬 있음 |
| Fighting | `GAME10 fighter.unity` | `Tools/Fighting/Build Demo Scene` | 로컬/LAN 1v1 테스트 씬 있음 |

`ProjectSettings/EditorBuildSettings.asset`에는 시작 화면이 첫 번째이고, 게임 씬 10개가 그 뒤에 등록되어 있다. `Tools/Game Hub/Build Missing Game Scenes And Start` 메뉴로 누락된 GAME6/7 씬과 시작 화면을 다시 생성할 수 있다. 위 표는 파일과 코드의 존재를 확인한 결과이며, 헤드셋 실행 성공을 뜻하지는 않는다.

게임 씬에 입장하면 조작·목표를 설명하는 한글 안내판이 25초 동안 표시된다. 키보드 `T` 또는 VR 컨트롤러의 기본 버튼(A/X)으로 닫거나 다시 열 수 있다. 메뉴를 거치지 않고 게임 씬을 직접 Play해도 표시된다. 안내판은 처음 카메라 앞에 놓이고 시선을 따라 움직이지 않는다. GAME10은 HOST 전 카메라가 없으므로 데스크톱 안내를 먼저 보여 주고, 연결 후 카메라가 생기면 월드 안내판을 만든다.

## 코드 흐름

씬 빌더가 플레이어 리그, 게임 오브젝트, 참조를 연결한다. 각 게임 시스템은 가능한 한 `Core/PlayerRig`를 통해 플레이어 위치와 속도를 읽고, 이동 구현은 `ILocomotionDriver`로 분리한다. `PlayerRig.Teleport()`는 물리 속도를 초기화한 뒤 드라이버에 순간이동을 알린다. 외부 이동 코드는 `ObservedLocomotionDriver`로 연결할 수 있다. Auto Hand 프리팹 조립은 `Editor/AutoHandRigFactory.cs`에 모여 있다. 세부 계약과 주의점은 `My project/.claude/domain/` 문서를 참고한다.

## Squishy Anime Auto-Battler 코드 준비 상태

`My project/Assets/Scenes/GAME9 squishy.unity`를 열고 VR 헤드셋을 연결한 뒤 Play를 누른다. 선반 위 캐릭터의 볼을 핀치해 당겼다 놓고, 몸통을 잡아 청록색 전장으로 던지면 적을 자동으로 공격한다. 씬은 `Tools/Squishy/Build Demo Scene`으로 다시 만들 수 있다. 빌더가 Auto Hand 리그, 볼 블렌드셰이프, 효과음, 전장 NavMesh와 연습용 적을 구성한다. 전용 아트가 없는 상태라 시각 요소는 기본 도형이다. Unity 에디터 `6000.2.3f1`의 프로젝트 복사본에서 빌더 컴파일과 씬 생성은 확인했으며, 헤드셋 입력과 Quest 실행은 아직 확인하지 않았다.

## VR 1v1 파이팅 플레이 테스트

`My project/Assets/Scenes/GAME10 fighter.unity`를 열고 Play를 누른다. 화면 왼쪽 위 **HOST** 버튼으로 방을 만든다. 다른 실행 창이 필요하다. 에디터에서 `Tools/Fighting/Build Windows Test Client`를 실행하면 `My project/Builds/Fighting/FightingClient.exe`가 만들어진다. 이 파일을 실행해 **CLIENT**를 누르면 같은 PC의 `127.0.0.1:7777`에 연결된다. 다른 PC라면 CLIENT 화면의 Host IP에 호스트 PC의 LAN IP를 입력한다. 두 창 모두 데스크톱에서는 **J/K 주먹, Space 가드**이고, 헤드셋이 연결되면 추적된 손으로 때리고 막는다. 서버가 팔 방어를 우선 판정하고, 상대가 공격 중 맞으면 `COUNTER` 표시와 긴 히트스톱을 낸다.

이 씬은 기본 도형으로 만든 로컬/LAN 검증용이다. 인터넷 Relay 방 생성은 아직 연결되지 않았다. 두 헤드셋과 Quest 기기 실행은 별도로 검증해야 한다. 전투 로직은 `My project/Assets/Scripts/Fighting/`, 재생성 메뉴는 `Tools/Fighting/Build Demo Scene`이다.

## 작업 시 확인할 문서

- `My project/RULES.md`: 현재 유효한 제약을 확인한다. RULE-02와 RULE-04는 문서상 해제되었으며 기존 `.meta` GUID는 유지한다.
- `My project/.claude/INDEX.md`: 관련 설계·코딩 문서를 찾는다.
- `My project/CLAUDE.md`: 에이전트용 진입점.

이 문서는 2026-10-28의 파일 구조와 설정을 바탕으로 작성했다. VR 기기에서의 동작은 별도 검증이 필요하다.
