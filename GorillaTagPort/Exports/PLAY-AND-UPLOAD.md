# 10개 Gorilla Tag 맵 업로드와 Quest 테스트

2026-11-18, mod.io의 기존 비공개 맵 10개에서 새 아트와 진단 로그를 포함한 1.3.1-qa 파일을 활성화했다. 각 맵의 Private 설정을 확인했다. Quest의 제작자 터미널에서 기존 맵을 최신 파일로 다시 불러오고 `BOOT build=1.3.1-qa`로 버전을 확인한다. [이번 테스트의 조작·로그 수집 순서](1.3.1-qa/QUEST-QA.md)와 [배포 파일 ID·해시](1.3.1-qa/upload-status.json)를 참고한다. [등록된 맵 링크](../PORT_LOG.md#2026-11-09--modio-비공개-업로드-완료)

[Upload/](Upload/)에 있는 `*Port.zip` 하나가 맵 하나다. mod.io에서 게임마다 `Add Level`로 별도 항목을 만들고 해당 ZIP을 그대로 올린다. `Covers/`의 동명 PNG는 등록 화면의 로고다. 예를 들어 Tower는 `TowerPort.zip`과 `Covers/Tower.png`를 사용한다.

검증용 프로젝트 `MagneticVerify`의 중간 Export는 테스트 기록이다. 업로드 파일은 이 문서의 링크에서 고른다.

1. [Gorilla Tag mod.io](https://mod.io/g/gorilla-tag)에 로그인하고 `Add Level`을 누른다. [등록용 소개 문구](MODIO-LISTINGS.md)의 제목·요약·본문을 넣고 로고를 고른다.
2. 파일 등록 화면에서 `Select zip file`로 해당 맵 ZIP을 선택해 업로드한다. 등록한 맵 페이지를 열고 `Subscribe`를 누른다.
3. Quest에서 **Gorilla Tag**를 실행한다. 나무 안의 **Stump → 아래로 내려가는 계단 → Good Monke Mall → Destinations**로 이동한다. Virtual Stump는 2026년 9월 업데이트에서 이름과 입구가 바뀌었고, 10월 업데이트에서 몰에 **Browse Room**이 추가됐다. [공식 업데이트 공지](https://steamcommunity.com/app/1533390/allnews/?l=koreana)
4. 업로드에 쓴 mod.io 계정을 게임에 연결한다. 제작자는 **Destinations Tent**의 **Alarm Clock**을 사용하면 **Dev Terminal**을 열 수 있다. 먼저 그곳에서 본인 맵을 찾는다. 목록에 없으면 웹 구독과 계정 연결을 확인한다. [10월 16일 제작자 터미널 공지](https://steamcommunity.com/app/1533390/announcements/)
5. 맵을 불러오기 전에 Destinations의 게임 모드 선택에서 **CUSTOM**을 선택한다. 이 모드에서 게임 규칙 스크립트가 실행된다. 열린 문으로 들어가 바닥의 초록색 화살표를 따라 앞으로 이동하면 시작한다. 실패 후에는 입구에서 다시 앞으로 이동한다. 클리어 후에는 `HIT FOR NEXT LEVEL` 판을 친다. Tower는 시작 발판에 들어가면 시작하고 정상의 초록색 판을 치면 다음 탑으로 간다. [공식 Luau 실행 안내](https://github.com/Another-Axiom/GT_CustomMapExample/blob/main/Luau/Docs.md)
6. 다른 맵을 고르려면 왼손의 게임 내 시계 버튼을 길게 눌러 Destinations로 돌아간 뒤 맵을 선택한다.

공개 승인 전에는 제작자와 mod.io 맵 팀원이 같은 계정 연결과 구독을 거쳐 시험할 수 있다. 일반 이용자에게 공개하려면 운영진 승인과 공개 표시가 필요하다. Unity의 Play 버튼으로는 Gorilla Tag 본체의 컨트롤과 CUSTOM 모드를 시험할 수 없다. [공식 SDK 업로드·플레이 안내](https://github.com/Another-Axiom/GT_CustomMapExample#exporting-and-uploading-to-modio)

## Quest 실기기 체크리스트

Tower에 입장한 뒤 `TOWER - ENTER THE START PAD` 또는 `L1 HEIGHT`가 보이면 스크립트가 안내판을 갱신한 것이다. 처음 문구 `TOWER CLIMB | REACH THE TOP`이 시작 발판에 진입해도 그대로라면, 선택한 게임 모드를 확인한 뒤 Quest를 USB 데이터 케이블로 연결하고 USB 디버깅을 허용한다. `adb devices`에서 기기 상태가 `device`로 표시되면 맵 재입장 직후의 `adb logcat`에서 Luau 시작 여부와 오류를 확인한다. [공식 Quest 로그 안내](https://github.com/Another-Axiom/GT_CustomMapExample/blob/main/Luau/Docs.md)

Samurai Bamboo는 이번 배포에서 3웨이브 생존 규칙으로 바뀌었다. [1.3.1-qa 테스트 순서](1.3.1-qa/QUEST-QA.md)를 사용한다. 다른 맵의 핵심 조작은 아래 표를 참고한다.

먼저 Samurai에서 초록색 화살표를 지나 오른손 칼이 나타나는지 확인하고 Tower에서 발판 시작과 낙하 복귀를 확인한다. 나머지 맵은 아래 표 순서로 한 판씩 시험한다.

- [ ] **목록과 입장.** mod.io 웹에서 구독 상태가 `Subscribed`이고, Quest에서 같은 계정을 연결했다. Destinations Tent에서 Alarm Clock을 사용해 Dev Terminal을 열고 맵을 찾아 입장한다. 목록에 없다면 연결한 계정과 구독 상태를 먼저 대조한다.
- [ ] **스폰과 안내.** 문을 통과하면 시작 구역에 들어간다. 공중이나 바닥 아래에 나오거나 벽에 갇히지 않는다. 안내판이 맵에 고정되어 있고, 고개를 돌리면 시야에서 벗어난다. CUSTOM 모드에서 조작 안내와 진행 상태가 갱신된다.
- [ ] **시작과 실패.** Tower는 시작 발판에 들어가면 높이가 표시된다. 나머지는 입구의 초록색 화살표를 지나면 시작한다. Tower에서 떨어지면 현재 탑의 시작점으로 자동 복귀한다. 다른 맵에서 실패하면 입구로 돌아오며, 화살표를 다시 지나면 점수와 타이머가 초기화된다.
- [ ] **클리어와 레벨 이동.** 목표를 충족하면 다음 레벨 판을 손으로 치면 이동한다. 3단계 완료 시 `ALL 3 LEVELS CLEAR`가 표시된다.
- [ ] **복귀와 재입장.** 왼손 시계의 복귀 버튼을 길게 눌러 Destinations로 돌아간다. 다른 맵을 열어 이전 맵의 안내, 진행 상태, 이동 효과가 넘어오지 않는지 확인한다. Tower의 `BEST`는 다시 들어갔을 때 저장한 값이 유지되는지 확인한다.
- [ ] **표시와 체감.** 빠르게 이동하거나 손을 연속으로 휘둘러도 화면 끊김, 안내판 깜빡임, 손 추적 이상이나 예기치 않은 순간이동이 반복되지 않는다. 재현되면 어느 조작부터 시작되는지 기록한다.

| 맵 | 1단계에서 확인할 통과 조건 |
| --- | --- |
| Tower | 첫 발판에서 등반할 수 있고 정상에서 클리어한다. 중간 낙하 시 시작점으로 복귀한다. |
| Cart | 보드를 꺼낼 수 있고 체크포인트가 1→2→3 순서로만 센다. 모두 통과하고 제한 시간 안에 결승에 들어가면 클리어한다. |
| Magnetic | 금속에 손을 겨누고 뒤로 당기면 끌려간다. 앞으로 밀면 밀려난다. 게이트를 사용한 뒤 출구에서 클리어한다. |
| Survivor | 적이 접근하고 가까운 적에게 자동 공격한다. 적에 닿으면 HP가 줄고 4마리 처치로 클리어한다. |
| Samurai | 오른손 검으로 위습과 오니를 베고 세 웨이브를 진행한다. XP가 차면 금색·파란색 원에 몸으로 들어가 강화한다. |
| Echo | 느린 이동과 빠른 이동에 반응이 다르다. 오른손을 휘두르면 엄폐물이 잠시 보이고 추적 상태가 바뀐다. 출구로 탈출한다. |
| Hose Cleaner | 오염판을 향해 오른손을 휘두르면 물이 나오고, 멈추면 물이 다시 찬다. 오염판 5개를 닦고 출구로 간다. |
| Plunger | 고정점을 향해 오른손을 튕긴 뒤 손을 뒤로 당기면 앞으로 발사된다. 서로 다른 고정점 2곳에서 발사하고 출구에 도착한다. |
| Squishy | 오른손으로 아군을 건드려 들고 왼손으로 볼을 건드린 뒤 당기면 `BUFF`가 표시된다. 초록 구역으로 던진 아군이 적 3마리를 처치한다. |
| Fighting | 빠른 펀치가 적중하고 빨간 예비동작에 맞춰 치면 카운터가 표시된다. 두 손을 앞에 들어 방어가 되는지 확인한다. |

문제는 `맵 / Quest 기종 / 레벨 / 재현한 조작 / 기대한 결과 / 실제 화면 문구` 순으로 기록한다. 예를 들어 `Cart / Quest 3 / L1 / 보드를 타고 1번 게이트 통과 / GATES 1/3 / GATES 0/3 유지`. 맵이 목록에 안 뜨는 경우는 게임 규칙 문제와 구분해 기록한다.

## Quest 로그 수집

Quest에서 개발자 모드를 켜고 USB 데이터 케이블로 PC에 연결한다. 헤드셋에서 USB 디버깅을 허용한 뒤 **맵을 불러오기 전에** PowerShell에서 다음을 실행한다. 열어 둔 채 10개 맵을 차례대로 플레이하고, 마지막에 `Ctrl+C`로 기록을 끝낸다. 파일은 명령을 실행한 폴더에 생성된다. [공식 Quest 로그 안내](https://github.com/Another-Axiom/GT_CustomMapExample/blob/main/Luau/Docs.md)

```powershell
$adb = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
& $adb devices
& $adb logcat -T 1 -v threadtime -s 'Unity:*' | Tee-Object -FilePath .\single-quest-playtest.log
```

| 마지막 로그 | 확인할 내용 |
| --- | --- |
| `BOOT build=1.3.1-qa`이 없음 | 파일 버전과 CUSTOM 선택을 확인하고 직전 Unity 오류를 찾는다. |
| `WAIT_IN_LOBBY`만 표시 | 문을 통과한 뒤 `IN_MAP`으로 바뀌는지 확인한다. |
| `OBJECT_MISSING` | 뒤에 적힌 오브젝트 이름을 기록한다. |
| `WAIT_ENTRY` 이후 `ENTRY_START`가 없음 | 입구의 초록색 화살표를 따라 이동한 위치와 화면 문구를 기록한다. |
| `PANEL_READY` 이후 `PANEL_HIT`가 없음 | 손을 판 바깥에서 판 가운데로 움직이고 실제 화면 문구를 기록한다. |
| `START` 이후 `RESET_DONE`이 없음 | 초기화 직후의 Unity/Luau 오류와 줄 번호를 기록한다. |
| `START` 이후 점수 변화가 없음 | 해당 맵의 `SPRAY`, `LATCH`, `MAGNET`, `THROW`, `PUNCH` 등과 `PROGRESS`를 대조한다. |

| ZIP | 등록 제목 / 소개 문구 | 레벨과 조작 |
| --- | --- | --- |
| [TowerPort.zip](Upload/TowerPort.zip) | Tower Climb / Climb three increasingly narrow towers. | 20·24·28단 등반. 정상에서 초록색 판을 친다. |
| [MagneticPort.zip](Upload/MagneticPort.zip) | Magnetic Run / Pull and push your way through metal gates. | 금속을 겨누고 손을 뒤로 당기면 인력, 앞으로 밀면 척력. 서로 다른 게이트 1·2·3개 사용 후 출구. |
| [CartPort.zip](Upload/CartPort.zip) | Cart Downhill / Ride a hoverboard through three timed trials. | 출발대에서 보드를 꺼내 1→2→3번 통과 후 결승. 제한 90·65·45초. |
| [SurvivorPort.zip](Upload/SurvivorPort.zip) | Survivor Arena / Dodge a swarm and defeat enemies with auto attacks. | 가까운 적 자동 공격. 피해서 4·6·8마리 처치. |
| [SamuraiPort.zip](Upload/SamuraiPort.zip) | Samurai Bamboo / Survive three waves in a bamboo dojo. | 오른손 검으로 적 절단, 세 웨이브, XP 위력·사거리 강화, 입구 재도전. |
| [EchoPort.zip](Upload/EchoPort.zip) | Echo Escape / Stay quiet and evade the corridor hunter. | 느리게 움직여 탈출. 오른손을 휘둘러 엄폐물을 잠시 드러내면 추적 위험 증가. 레벨마다 추적 강화. |
| [HoseCleanerPort.zip](Upload/HoseCleanerPort.zip) | Hose Cleaner / Spray dirt targets clean before reaching the exit. | 오염판을 향해 오른손을 휘둘러 씻기. 손을 멈추면 물이 찬다. 레벨마다 청소 시간이 증가. |
| [PlungerPort.zip](Upload/PlungerPort.zip) | Plunger Launch / Latch onto anchors and stretch to launch. | 고정점을 향해 오른손을 튕겨 흡착. 손을 뒤로 당겨 발사. 서로 다른 고정점 2·3·4개 사용 후 출구. |
| [SquishyPort.zip](Upload/SquishyPort.zip) | Squishy Squad / Grab, buff and throw an ally into the arena. | 오른손으로 건드려 들기, 왼손으로 볼을 건드린 뒤 당기기, 오른손을 앞으로 휘둘러 던지기. 초록 구역에 던져 적 3·4·5마리 처치. |
| [FightingPort.zip](Upload/FightingPort.zip) | Fighting Training / Practice counter hits and two-hand blocks in solo rounds. | 빠르게 펀치. 빨간 예비동작 중 카운터. 양손을 앞에 두고 방어. 싱글 훈련 3단계. |

표의 조작은 이식판 기준이다. Echo의 소음은 이동 속도와 손동작으로 계산한다. Squishy는 로컬 캐릭터 모형을 사용한다. Fighting은 싱글 훈련이며 네트워크 1:1은 미구현이다. Quest에서 입장부터 클리어까지 실제 플레이 검증은 남아 있다.

로고 사양은 1280×720 PNG다. [mod.io 로고 규격](https://docs.mod.io/restapi/docs/add-mod-media)
