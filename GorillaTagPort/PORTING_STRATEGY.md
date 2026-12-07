# VR 게임 → Gorilla Tag 유즈맵 제작 기준

## 멀티플레이 전환 작업

2026-11-18 사용자 요청에 따라 게임별 코드 채팅 10개에서 멀티플레이를 구현 중이다. 초기 시험 목표는 2~4명이며 경기·협동 방식과 검증 결과는 [공용 작업 보고](Reports/README.md)의 게임별 STATUS.md에 남긴다. Samurai 담당이 공통 네트워크 API의 첫 버전을 만들고 총괄 채팅이 API 변경과 합류 지점을 조율한다. 현재 비공개 배포된 1.3.1-qa는 로컬 멀티플레이 구현과 별도로 관리한다.

## 2026-11-18 테스트 배포 준비

10개 게임의 최종 Blender 아트 시험판과 공통 진단 로그를 `Exports/1.3.1-qa/`에 모았다. 각 플랫폼의 아트 번들은 게임별 SDK 시험판과 바이트 단위로 같다. 패키지의 CUSTOM 규칙을 최신 진단 포함 Luau로 갱신했고, 현재 씬 10개의 SDK Validation, Luau 컴파일, 로직 및 예외 주입 테스트와 번들 파싱을 통과했다. 부팅·손 추적·15초 heartbeat·긴 프레임·오브젝트 누락·입력·라운드 진행·최초 실행 오류를 기록한다. 오류가 난 판은 중지하고 로그 저장과 방 재입장을 안내한다. 업로드 상태는 `Exports/1.3.1-qa/upload-status.json`, 실기기 시험 절차는 같은 폴더의 `QUEST-QA.md`에 기록한다. Quest 플레이 검증은 사용자의 다음 테스트로 확인한다.

## 기준 자료와 결론

- 원본 게임: `../My project/Assets/Scenes/`와 `../My project/Assets/Scripts/`.
- 사용자가 제공한 맵 SDK: `../My project/GT_CustomMapExample-main.zip`.
  이 프로젝트는 ZIP의 **전체 예제**를 기준으로 하며 Unity **6000.1.9f1**이다.
  처음 사용한 v6.4 Minimal과 겹치는 SDK 파일은 바이트 단위로 같았고,
  전체 예제의 나머지 파일을 이 프로젝트에 합쳤다. `ProjectSettings/EditorBuildSettings.asset`만
  타워 포트 씬을 가리키도록 유지했다.
- 이동 참고 코드: `../My project/Assets/GorillaLocomotion-main/GorillaLocomotion-main/Player.cs`.
  원본 게임에서는 이를 Auto Hand의 손과 연결하지만 Gorilla Tag 유즈맵 안에서는
  게임이 자체 플레이어를 제공한다. 이 `Player.cs`, Auto Hand 리그, Netcode DLL을
  맵에 복사하지 않는다. 허용된 이동 조정은 SDK Luau의 `PlayerSettings`를 쓴다.
- 공식 기능 기준: 이 프로젝트의 `README.md`, `Luau/Docs.md`, `Luau/types/`,
  `Assets/Scenes/FunctionalityOverview_*.unity`. SDK 업데이트 시 이 문서를 먼저 다시 확인한다.

**제작 단위는 게임당 유즈맵 하나**로 한다. Gorilla Tag 맵은 일반 Unity 앱/씬 묶음이
아니며, CUSTOM 모드의 Luau는 맵당 한 스크립트다. SDK의 AI·Grabbable Map Entity는
현재 단일 zone에서 쓰는 것이 안전하므로, 10개 게임을 START 허브 한 맵에 밀어넣는
방식보다 독립 맵으로 검증·배포하는 편이 낫다.

## 변환 원칙

1. **게임의 재미를 보존한다.** 이름이나 도형만 옮겨서 완료로 표시하지 않는다.
2. **SDK가 제공하는 동작을 우선 쓴다.** 맵 지형·콜라이더·MapDescriptor·AccessDoor,
   AI Agent, Grabbable Entity, Gravity Zone, Hoverboard 등은 공식 컴포넌트로 구성한다.
3. **규칙은 Luau로 다시 작성한다.** 기존 C# MonoBehaviour와 Netcode RPC는 맵
   Export 대상이 아니다. Luau API에 없는 물리·시각 효과는 대체 설계를 기록한다.
4. **사용자 파일을 보존한다.** 원본 Unity 프로젝트는 읽기 전용 참고다. 이식 코드는
   `GorillaTagPort/Assets/Editor/`와 `Assets/Port/`에서 관리한다.
5. **자동 생성과 수동 편집을 분리한다.** 빌더를 재실행하면 포트 씬의 생성 콘텐츠가
   교체된다. 수동 변경이 필요하면 빌더 입력·프리팹·소스에 먼저 반영한다.
6. **검증 결과를 과장하지 않는다.** 에디터 컴파일, SDK Validate, Quest 실행,
   mod.io 업로드·승인은 각각 별도 상태로 기록한다.

## 10개 게임 구현 상태

[업로드·플레이 안내](Exports/PLAY-AND-UPLOAD.md)에 각 게임의 현재 조작, 3단계 목표, ZIP 이름을 정리했다. Tower의 3개 코스 외에는 같은 경기장이나 코스에서 단계별 규칙을 바꾼다. 테스트판의 격투는 싱글 훈련이고 Echo는 이동과 트리거로 소음을 계산한다. 원본 카트 조향, 볼 Blendshape, 마이크 입력, 네트워크 대전, 일부 물리와 연출은 후속 과제다.

| 맵 | 다음 실기기 확인 | 원본과 남은 차이 |
| --- | --- | --- |
| Tower | 세 코스의 발판 거리와 정상 판정 | 붕괴 블록 및 원본 HUD |
| Magnetic | 2~4인 경쟁의 양손 자력·순차 게이트·완주, 중도입장·권한 이양, 중력 구간과 Quest 두 대 프레임 확인 | 멀티플레이 Luau 및 실제 PortNet 다중 VM 회귀 구현. Unity SDK 검증과 Quest 검증은 Reports/Magnetic/STATUS.md 기준. 물체 견인과 충돌 스턴은 후속 범위 |
| Cart 로컬 아트 시험판 | 초록 화살표 진입·이동, 보드 지급과 손의 레일 접촉, 세 게이트 통과, Quest 프레임 | 원본 막대 조향과 카트 이탈 |
| Survivor 1.4.0-mp-qa 협동 구현 | 두 Quest의 공동 적·개인 HP·4/6/8 웨이브, 중도입장·권한 이양과 원격 반영 지연 | 모킹 15개·Unity 6000.1.9f1 SDK 통과. 정식 AI 이동, 경험치 및 선택형 성장 |
| Samurai 1.3.0-test | 오른손 검 방향과 판정, 3웨이브, 몸으로 강화 선택, 재도전, Quest 성능 | 1.2.0 대나무 베기 코스에서 3–5분 솔로 생존 경기장으로 전환. 원본의 칼 짚고 튀기와 콤보는 후속 범위 |
| Echo | 수정 동굴 아트 시험판에서 입장 화살표, 오른손 펄스, 숨은 엄폐물 충돌, 추적자 식별, 탈출과 Quest 성능 | 마이크와 반향 음향, 경로 탐색 |
| HoseCleaner | 2~4인 협동 청소, 개별 물, 공동 5판·출구·3단계 재시작, 중도 입장·권한 이전, 세척장 시인성과 Quest 성능 | 실제 물줄기와 오염 몬스터. PortNet 다중 VM 회귀 및 Unity SDK 결과는 Reports/HoseCleaner/STATUS.md, Quest 두 대 확인 대기 |
| Plunger | 초록 시작 안내, 오른손 내밀기·당기기 타이밍, 소켓 판정과 발사 속도 | 움직이는 대상과 양손 동시 흡착 |
| Squishy | 1.3.2-solo-qa 1인 수정 ZIP을 upload-ready로 준비. Quest 시작·집기·볼 버프·던지기·전투·손 패널 재플레이와 프레임 확인 대기 | 단독 전체 소스/최신 아트/단계별 도움말·진단 적용. 7모킹·SDK·ZIP 감사 통과, 내보내기 진행 로그 표기 차이는 Reports/Squishy/STATUS.md에 기록. 실제 그랩 엔티티·볼 앵커는 후속 범위 |
| Fighting 1.4.0-mp-qa 개발 | 2~4명 방에서 1대1·대기/관전, 고·중단/양팔 방어/카운터, 라운드·재대결·이탈, Quest 두 대 전투 감각 | 권한자 1대1·고중단·양측 판정 hitstop과 다중 VM 구현. Unity SDK 검증 진행 중, Quest 미확인. [최신 작업 기록](Reports/Fighting/STATUS.md) |

### 맵 그래픽

| 맵 | 그래픽 컨셉 |
| --- | --- |
| Tower | 사암 블록과 밝은 발판 테두리를 가진 20·24·28단 유적 탑. 초록 시작 화살표와 민트색 정상 테두리, 붉은 깃발 아치와 보랏빛 협곡 원경. Blender 원본과 재생성은 Tools/TowerClimb에서 관리 |
| Cart | 노을 협곡과 호버보드 정비소, 골드·청록·코랄 게이트, 초록 시작 화살표와 체크무늬 도착선. [아트 소스 및 빌더 연결](Tools/CartDownhill/README.md) |
| Magnetic | 청색·적색 코일과 케이블, 철제 트러스, 금속 타깃, 출구 링을 갖춘 산업 자력 실험실. [로컬 아트 시험판](Tools/MagneticRun/README.md) |
| Survivor | 세 겹의 침엽수 숲과 호박색 등불·로프 경계, 열린 중앙과 붉은 뿔 달린 적. Blender 전용 모델과 눈높이 비교는 [로컬 아트 시험판](Exports/Survivor-Arena-art-local/README.md)에 기록. Quest 시야·접촉감·성능 확인 대기 |
| Samurai | 곡선 기와 처마와 붉은 기둥, 등불이 달린 이중 지붕 도장, 마디와 잎이 있는 대나무 숲, 노을과 달. 초록 입구 화살표와 황금·파란 강화 구역 |
| Echo | 두꺼운 보라 암벽과 갱목, 펄스에 드러나는 자주색 수정 엄폐물, 붉은 눈의 추적자, 청록색 탈출 지점. [아트 시험판 재생성](Tools/EchoEscape/README.md) |
| Hose Cleaner | Blender로 만든 청록 산업 세척장. 흰 테두리 원판, 황동 밸브, 상단 배관, 배수 그레이팅과 초록 출발 유도. 오염판은 갈색에서 밝은 청록으로 바뀐다 |
| Plunger | 주황색 고정 소켓 5개, 청색 천장등, 다각 리브·피스톤·배관이 있는 정비 터널. [로컬 아트 시험판](Tools/PlungerLaunch/README.md) |
| Squishy | 파스텔 장난감 경기장, 둥근 간판·캔디 바위·소용돌이 사탕, 분홍 토끼 아군과 보라 목표물, 실제 판정에 맞춘 초록 착지 경계. 11/26 단독1.3.2-solo-qa용 몸통 표식·정면 조작판·읽기 쉬운3줄 상태판을 구현하고 Unity6000.1.9f1 눈높이9장으로 확인했다. 코드 담당 최종 SDK/Export 및 Quest 실기기 확인 대기. [최신 아트 결과](Reports/Squishy/ArtSolo/STATUS.md) |
| Fighting | 붉은 링 경계와 글러브를 낀 스파링 더미 |

`PortArt.cs`에서 저폴리곤 메시를 생성하고 `PortMapArt.cs`에서 맵별 배치를 관리한다. 움직이거나 색이 바뀌는 오브젝트는 같은 렌더러의 메시를 교체해 Luau 연결을 유지한다. 배경 장식은 콜라이더 없이 재질별로 합친다.

Cart 로컬 아트는 전용 `CartDownhillArt`와 Blender FBX 프리팹을 사용한다. Unity 6000.1.9f1의 Cart 전용 복사본에서 9개 메시·10,995개 삼각형, 입구 통로와 트랙 610개 위치, 7개 눈높이 캡처를 확인했다. 전용 TMP/TEMP에서 SDK Validation 메시지 0건과 ZIP 생성·두 번들 재파싱·Luau 원문 대조를 통과했다. 실제 보드 지급·주행 가독성·손 충돌과 Quest 성능은 실기기 확인 항목이다. [결과·로그·캡처·ZIP](Exports/Cart-Downhill-art-local/README.md)

Plunger의 Blender 정비 터널 로컬 시험판은 2026-11-18 Unity 6000.1.9f1에서 SDK 검증과 Windows·Android 패키징을 통과했다. 전용 아트 소스와 공용 빌더의 통합 호출 위치, 같은 눈높이의 전후 캡처를 [작업 안내](Tools/PlungerLaunch/README.md)에 정리했다. Quest의 CUSTOM 입장·흡착·발사·성능은 [실기기 확인 순서](Exports/Plunger-Launch-art-local/QUEST-QA.md)에 따라 확인해야 한다.

Magnetic의 로컬 아트 시험판은 `Tools/MagneticRun/build_lab.py`가 Blender 모델을 재생성하고 `MagneticRunArt.Dress`가 전용 재질과 씬 배치를 적용한다. Unity 6000.1.9f1의 맵별 검증 복사본에서 충돌·타깃 정렬, 눈높이 비교 캡처, SDK Validation과 PC·Android ZIP 생성을 확인했다. [검증 기록과 Quest 확인 순서](Tools/MagneticRun/README.md)

1.2.0은 Tower 외 9개 맵에서 초록색 화살표로 표시된 입구 구역에 몸이 들어오면 시작한다. 실패 후에도 같은 구역에 다시 들어가면 재도전한다. Samurai를 시작 검증의 첫 맵으로 두고 `ENTRY_START`와 오른손 칼 표시를 확인한다.

### Samurai Bamboo 1.3.0-test

초록색 화살표를 지나 대나무 도장으로 들어가 오른손에 붙는 검을 직접 휘두른다. 위습과 오니는 마주 보고 달려오다가 황금색 예고 후 공격한다. 세 웨이브는 각 60초이며 3/5/7마리 처치가 목표다. 시간이 부족하면 웨이브당 20초를 한 번 연장한다. XP 선택에 쓰는 최대 36초를 포함해 완주 시간은 약 3–5분이다. 체력이 바닥나거나 연장 후 목표가 부족하면 패배한다. 결과를 본 뒤 입구 화살표로 다시 진입한다.

처치 XP가 기준에 도달하면 1·2웨이브 사이에 황금색과 파란색 원이 열리고, 몸으로 들어가 위력 +1 또는 사거리 +32cm를 선택한다. 18초 내 선택하지 않으면 다음 웨이브가 시작된다. 도장 게시판에 체력, 시간, 처치 목표, XP와 능력치를 반복 표시한다. Luau가 20Hz로 적 최대 10개를 재사용하고, 검 판정은 프레임마다 직전 자세와 현재 자세 사이를 검사한다. 사무라이는 전용 빌더와 독립 규칙을 사용한다. [Quest 재현 순서](Exports/Samurai-Bamboo-1.3.0-test/QUEST-QA.md)

로컬 아트 시험판은 [SamuraiPort.unity](Assets/Scenes/SamuraiPort.unity)와 [Unity 캡처](Exports/Samurai-Bamboo-art-local/media/)에 있다. Blender 4.3에서 `Tools/build_samurai_roof.py`를 백그라운드로 실행하면 지붕·기둥·대나무 OBJ와 노을 이미지를 다시 생성할 수 있다. Unity에서 **Tools > Port Maps > Build Samurai Bamboo**를 실행해 씬에 반영한다. Quest에서는 실제 입장 직후 화살표와 안내판이 한 시야에 들어오는지, 강화 원과 전투 중 적의 실루엣이 읽히는지, 대나무가 배경에 보일 때 프레임이 안정적인지 확인한다.

### Hose Cleaner 로컬 아트 시험판

2026-11-18에 Blender 4.3.2 배치로 세척장과 판 FBX를 생성했다. 재생성 소스는 [Tools/HoseCleaner](Tools/HoseCleaner/README.md), 배치 구현은 `Assets/Editor/HoseCleanerWashBay.cs`에 있다. **Tools > Port Maps > Apply Hose Cleaner Wash Bay Art**로 현재 씬에 적용한다. 공용 빌더의 `DressCourse` 직후 호출하는 합류 지점을 전용 검증 복사본에서 시험했으며, 실제 공용 소스의 합류는 남아 있다.

Unity 6000.1.9f1의 Hose Cleaner 전용 검증 복사본에서 중앙 이동 경로, 5개 판에 대한 45개 조준 레이, 기존 8개 콜라이더 배치와 안내판 크기 검사를 통과했다. 교체·추가 메시 30개 렌더러, 19,774개 삼각형이다. [입장과 판 비교 캡처](Exports/HoseCleaner-art-local/media/)는 눈높이 1.55m에서 찍었다. 청소 완료 캡처는 기존 Luau의 최종 색 값을 편집기에서 적용했다. 실제 Quest 입력·색 변화·양안 시야·성능 확인은 [Quest 확인 순서](Exports/HoseCleaner-art-local/QUEST-QA.md)에 남겨 두었다.

SDK Validation 메시지 0건과 Android·Windows 패키징을 통과한 [로컬 ZIP](Exports/HoseCleaner-art-local/HoseCleanerPort.zip)을 저장했다. ZIP의 CRC, 단일 HoseCleaner 시작 씬, CUSTOM 설정과 기존 Luau 일치를 확인했다. TMP/TEMP 및 SDK 임시 캐시는 Hose Cleaner 전용으로 지정했다. 검증된 아트 씬은 `Assets/Scenes/HoseCleanerPort.unity`에 반영했다.

## 코드 중심 생산 순서

1. **기획 한 장:** 원본 씬과 시스템을 읽고 핵심 행동·승리/실패·입출력·대체안을 기록한다.
2. **SDK 매핑:** `README.md`, `Luau/Docs.md`, `Luau/types`, FunctionalityOverview 씬에서
   실제 컴포넌트와 함수 이름을 확인한다. 없으면 억지 포트 대신 규칙을 재설계한다.
3. **빌더 작성:** 공식 `MinimalExample`을 복제해 `MapRoot`, `MapDescriptor`,
   `AccessDoorPlaceholder`를 유지한다. 생성 지형·콜라이더·재료·텍스트를 Editor C#로 만든다.
   선택한 빌더를 실행하면 해당 씬만 Build Settings에서 활성화해 다른 독립 맵이
   같은 ZIP에 섞이지 않도록 한다. 현재 구현된 씬 일괄 재생성은
   `Tools > Port Maps > Build Implemented Maps`에서 실행한다.
4. **Luau 작성:** `Assets/Port/<Game>.txt`를 원본으로 관리하고 빌더가 `TextAsset`을
   동기화해 `CustomGamemode`에 연결한다. 맵 오브젝트 이름은 상수/문서로 맞춘다.
5. **로컬 검사:** 정확한 Unity 버전에서 빌더 재실행 → 컴파일 오류 0 →
   씬 참조·발판 콜라이더·문 간섭 확인 → `Tools > Export Maps`의 Validation 0 errors.
6. **Quest 검사:** Android용 ZIP Export → mod.io의 비공개/제작자 시험 →
   Virtual Stump에서 CUSTOM 모드로 입장·이동·승리/실패·성능을 확인한다.
7. **배포:** 이름·설명·로고·스크린샷을 준비해 mod.io에 올린다.
   공개 노출은 운영진 승인과 Public 상태 이후다.
8. **기록:** 빌더, Luau, SDK 버전, 검사 결과, 알려진 제약을 이 문서와
   `PORT_LOG.md`에 같은 변경에서 함께 업데이트한다.

## 다음 검증 순서

1. Quest에서 여러 맵의 게임 규칙이 시작되지 않는다는 보고가 있다. 1.1.1 파일로 Fighting의 `PANEL_HIT`, Tower의 `START`와 첫 오류를 Quest 로그에서 확인한다. 그다음 10개 맵의 조작·실패·클리어를 `Exports/PLAY-AND-UPLOAD.md` 순서로 시험한다.
2. Cart의 보드 지급과 체크포인트, Magnetic의 손 방향·자력·중력 구간을 확인한다.
3. 나머지 맵에서 주요 조작, 목표 달성, 재도전을 검증한다. 관찰된 동작을 기록한 뒤 물리·시각 효과와 네트워크 기능의 차이를 줄인다.

## 2026-11-09 변경

- 10개 게임에 3단계 로컬 플레이 규칙을 연결했다. 9개 맵이 `TrialCommon.txt`를 공유하며 Tower는 세 코스를 독립 규칙으로 관리한다.
- SDK의 출입구 좌표 변환을 `PortOrigin` 기준으로 보정한다.
- SDK 내보내기 설정을 게임당 하나의 씬과 CUSTOM 스크립트로 지정한다. 일괄 도구는 원본 SDK 검증 및 패키징을 호출하고, DLL 해시가 다르면 중단한다.
- 실제 업로드·헤드셋 실행은 ZIP 검사와 따로 기록한다. [변경 이력](PORT_LOG.md)

### Fighting Training 로컬 아트 시험판 · 2026-11-18

어두운 아케이드 링과 관중석, 트러스와 조명, 스프링 더미를 Blender 4.3.2에서 제작해 FightingPort 씬에 적용했다. [아트 원본·재생성·검증 안내](Exports/Fighting-Training-art-local/README.md)와 [눈높이 캡처](Exports/Fighting-Training-art-local/media/)를 저장했다. 22,330 triangles, 메시 렌더러 5개이며 기존 Opponent의 파랑/빨강 신호와 입구 시작 구역을 사용한다. Unity 6000.1.9f1의 Fighting 전용 복사본에서 시야·손 경로·콜라이더 및 SDK Validation을 확인했고 Fighting 전용 TMP/TEMP에서 Android·Windows ZIP을 생성했다. Quest에서 실제 입장·시작·타격과 가드·카운터·성능 확인이 남아 있다.

공용 빌더의 Fighting 전용 호출은 검증 복사본에서 시험했다. 연결 위치는 아트 안내에 기록했다. 기존 공용 빌더로 재생성한 뒤에는 Fighting 전용 아트 적용 메뉴를 실행한다.


### Tower Climb 협곡 아트 로컬 시험판 — 2026-11-18

Blender 원본과 재생성은 Tools/TowerClimb에, 전용 모델·재질과 배치는 Assets/Port/TowerClimb 및 Assets/Editor/TowerClimb에 있다. TowerPortBuilder가 코스 생성 직후 TowerClimbArt.Apply(content)를 실행한다. Unity 6000.1.9f1 Android 타깃의 전용 복사본에서 상면 79곳·손 접근 72곳·입장 바닥 27곳과 기존 콜라이더 서명을 검증했다. 공식 SDK Validation·Windows/Android 내보내기에서 오류·경고 메시지 0개를 확인했다. 아트는 18,766 삼각형과 렌더러 42개이며 결과는 Exports/Tower-Climb-art-local/README.md에 정리했다. Quest CUSTOM 실기기의 입장·손 동선·정상 패널·복귀·성능 확인이 남아 있다.

### Tower 멀티플레이 구현 중 · 2026-11-18

TowerRun은 공통 PortNet에 연결한 2~4인 동시 출발 경쟁 규칙이다. 권한자가 SDK Players 위치로 낙하 복귀·높이·정상 완주 순서/시간을 판정하고, 20·24·28단 탑을 공동 진행한다. 진행 중 입장자는 다음 탑부터 참가하며 180초 제한, 결과 8초와 마지막 결과 12초 후 재시작한다. 전용 빌더는 기존 Blender 아트와 충돌 배치를 재사용하고 안내 문구를 갱신한다. 실제 공통 모듈을 통한 독립 Lua 클라이언트 테스트를 진행 중이며, 로비 재입장 후 term 회복 문제를 공통 담당에게 보고했다. Unity 6000.1.9f1 SDK와 Quest 두 대 검증은 각각 별도로 남아 있다. 최신 진행은 Reports/Tower/STATUS.md에 기록한다.

### Survivor 협동 멀티플레이 구현 중 · 2026-11-18

SurvivorRun은 2~4명 공동 적 풀, 개인 HP/무적/공격 대기, 공동 웨이브 결과와 재시작을 권한 클라이언트가 판정한다. PortNet 원자 스냅샷에 복구 타이머까지 포함한다. 기본 다중 VM 검사와 Unity 6000.1.9f1 SDK Validation은 통과했다. 낮은 ID 무상태 참가자 권한 인수의 공통 모듈 회귀, 최종 통합본과 두 Quest 확인이 남아 있다. 현재 비공개 1.3.1-qa 배포와 구분한다. 최신 결과는 Reports/Survivor/STATUS.md에 있다.

## 2026-11-19 — Cart 멀티플레이 로컬 구현

CartRun은 공통 PortNet 계약의 독립 경기 lifecycle을 사용한다. 2~4명은 입구로 참가한 뒤 각자의 보드를 가져와 출발 슬롯의 눈에 보이는 준비판을 손으로 쳐서 준비한다. 전원 준비 후 5초 카운트다운으로 출발하며 권한자가 SDK Players 위치로 참가자별 1→2→3 게이트와 결승 순위를 판정한다. 단계별 90/65/45초 제한, 이탈·낙하 DNF, 중도 입장 관전과 다음 경기 재참가를 처리한다. 같은 SDK 샘플의 동시 결승은 슬롯 순서로 판정한다.

네 개 공식 보드 지급기는 2×2로 분산하고 네 출발점은 동일 z=6 선상 1.4m 간격이다. Blender CartDownhillArt를 유지한다. 총괄의 MultiplayerSources.json·공통 조합·패키저 설정을 검증 복사본에도 적용한다. 실제 공통 모듈을 포함한 독립 2~4 Lua VM의 상태 수렴·순서·타임아웃·순위·재시작·로비 왕복·권한 인수·이벤트 손실/중복 시험 결과는 Reports/Cart/STATUS.md에 기록한다. Quest 두 대의 실제 보드 집기, 팔·보드 충돌, 출발 수신 지연과 주행 성능은 미검증이다. 기존 배포 1.3.1-qa와 로컬 멀티플레이 소스는 구분한다.

### Tower 멀티플레이 코드 및 SDK 확인 · 2026-11-19

Tower 전용 2~4인 경쟁 구현과 실제 독립 VM 7개 회귀가 통과했다. 총괄의 단일 MultiplayerSources 합성과 최신 공통 recovery donation 모듈로 로비 왕복·낮은 ID 권한 인수도 통과했다. 공식 Luau 컴파일과 Unity 6000.1.9f1 Android 타깃의 SDK ValidateMap 메시지 0건을 확인했다. 20/24/28 발판·기존 콜라이더·Blender 아트와 1.4.0-mp-qa/maxPlayers=4를 검증했다. TowerPortBuilder 재생성에서 아트 적용 후 경주 안내 문구를 갱신한다. 총괄 통합 패키징과 Quest 두 대 플레이는 남아 있다. 상세 결과는 Reports/Tower/STATUS.md와 logs/Unity-final-common-recovery.log에 기록했다.

2026-11-19 Survivor 협동 후속 확인 — 공통 낮은 ID 신규 권한 복구 수정본으로 15개 다중 VM 검사와 통합 합성 Luau 컴파일, Unity 6000.1.9f1 SDK Validation 메시지 0건을 확인했다. 코드/SDK 단계는 완료했고 총괄의 시험 ZIP 및 두 Quest 확인이 남아 있다. Reports/Survivor/STATUS.md가 최신 기록이다.

2026-11-19 Tower 추가 복구 회귀에서는 최초 카운트다운·취소 대기·결과 대기의 탈퇴자와 낮은 ID 권한 인수를 확인했다. 참가자는 숫자 playerID로 보관하고 최초 활성 상태부터 round>0임을 확인했으며 실제 다중 VM 테스트 총 10개가 통과했다. 이번 변경은 테스트와 기록에 한정된다.

### 2026-11-19 Plunger 경쟁 멀티플레이

PlungerMultiplayer.txt는 참가자별 즉시 흡착·당기기·발사와 검증된 소켓 사용, 3단계 완주 및 도착 순위를 제공한다. SDK Players 손 자세 이력과 소켓 Raycast로 사용을 확인하고 숫자 ID/비트마스크/ACK/revision snapshot 및 우선 signal로 상태를 공유한다. 단일 MultiplayerSources.json 합성, 실제 PortNet 2/4 독립 VM 회귀, 공식 Luau 컴파일과 Unity 6000.1.9f1 SDK 검증 메시지 0건을 확인했다. 기존 Blender 아트와 콜라이더를 보존하고 PlungerRun.asset을 새 규칙으로 갱신했다. Quest 두 대 플레이와 총괄 통합 테스트 배포는 대기다. Reports/Plunger/STATUS.md와 verification.json에 결과 및 재현 명령을 기록했다.

### 2026-11-26 CoopAdventure 보류

사용자가 단독 Squishy Squad 하나를 우선 시험하도록 범위를 축소했다. 새 2인 캠페인의 공통 진행·보스·빌더 소스와 모킹 회귀는 저장되어 있으며, 전체 물리 입력 통합·SDK·실기기 검증은 재개 후 확인한다. 현재 재개 기준은 [SamuraiCode 작업 상태](Reports/CoopAdventure/SamuraiCode/STATUS.md)다.

### Tower 독립 2인 역할분담 협동 · 2026-12-03

새 릴리스는 TowerCoop이며 기존 솔로/경주는 보존용이다. 홀더가발판유지, 클라이머정상잠금, 둘합류, 공동확인과역할교대로3탑을완료한다. 게임전용2VM입력6테스트가통과했고 실제TowerCoopBuilder/공식SDK검증·최종아트합류를진행한다. 상세상태는 Reports/Tower/STATUS.md와 COOP-DIRECTION.md를따른다.
