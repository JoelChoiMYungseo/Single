# 동료 봇 실제 구현 방식

이 문서는 원본 XR 프로젝트가 아니라 GorillaTagPort의 공식 SDK 유즈맵 구현을 설명한다. Editor C#이 맵과 Luau를 패키징하고, 플레이 중에는 SDK의 Luau tick/onEvent가 규칙을 실행한다.

## 공통 실행 구조

1. `MultiplayerCommon.txt`의 PortNet이 실제 SDK 플레이어와 권한 클라이언트를 관리한다. 실제 actor ID가 작은 참가자가 권한을 맡으며 term/round/sequence로 권한·라운드·패킷 순서를 구분한다. SDK가 제공하는 손/몸 위치와 별도로 게임 상태를 숫자/벡터 row로 동기화한다.
2. `CompanionCommon.txt`는 실제 참가자가 한 명으로1.5초 유지될 때 연습 actor를 만든다. 실제 Players/PortNet 회원에는 추가하지 않는다. 게임 어댑터의 `participants()` 반환 배열에만 이 actor를 덧붙인다.
3. actor는 `bodyPosition`, `leftHandPosition`, `rightHandPosition`, 숫자ID 등을 가진 Lua table이다. 봇ID는 기본9999000이며 충돌을 피한다. 실제 네트워크 RPC 송신자로 사용하지 않는다.
4. 맵별 Bot Driver는 현재 phase/구간/역할/적 노출/사람 준비를 읽고 상대 역할의 포즈 또는 내부 도메인 입력을 만든다. 판정 함수가 준비/공격/스위치 접촉 조건을 검증하고 상태를 진행한다.
5. `CompanionMarkers.Build()`가 만든 몸통·양손·상태판에 actor 포즈를 표시한다. Collider가 없고 초기Renderer는 숨김이다. 역할/행동은3줄36자와 깊이폰트를 사용한다.

소스는 런타임 require가 아니라 정해진 순서로 이어붙인 하나의 chunk로 패키징한다. 대체로 HandHit→PortNet→CompanionCommon→맵 Model/Driver/Main이며 local 의존성에 따라 Driver/Main 순서는 맵별로 다르다.

`move()`는 dt최대.1초와 속도최대12m/s로 목표점까지 보간한다. `pose()`는 즉시 좌표를 설정한다. 모든 봇 이동이 물리 이동이거나 보간인 것은 아니다. 전투 제스처와 패널 접촉에는 pose도 사용한다. 이 구현은 NavMesh/CharacterController/Rigidbody 기반 범용 NPC가 아니다.

실제 두 번째 사람이 들어오면 actor를 제거하고 맵별 어댑터가 체크포인트·슬롯·손속도 이력·제스처 래치를 재설정한다. 다시 한 명이 되면 안정화 후 봇이 참여한다. 일반적인 dedicated server 구조가 아니라 권한 클라이언트 기반이다.

## 게임별 판단과 동작

### Samurai

`SamuraiBotMotion`은 자기 역할에 맞는 첫 생존 적을 고른다. 방어막 담당이면 guard>0, 핵 담당이면 guard==0인 적이다. 적 앞까지 move하고 오른손을 sin(clock*12)*.65로 좌우로 움직이며 방어막/핵 높이에 맞춘다. 기존 검 스윕·역할 판정이 방어막이나 핵 타격을 처리한다. 강화 구간에서는 선택 원으로 이동하며 사람의 강화 선택과 재시작 준비를 기다린다. 가까운 적 탐색이나 시각 인식 AI가 아니다.

### Fighting

패턴 windup과 defender 슬롯을 읽는다. 봇 방어 차례에는 high/mid에 맞춰 양손 높이를 설정한다. 기존 guard()는 몸-더미 거리, 양손의 상대 높이·도달거리·전방 내적을 검사한다. 사람의 방어가 열어 준 counter phase에서는 봇 오른손을 약.3초 후 전방으로 뻗는다. 기존 punch()는 몸 이동을 뺀 손 상대속도1.5~14m/s와 swept crossing을 검사한다. 봇이 hits/HP를 직접 올리거나 줄이지 않는다.

### Squishy

FriendModel이 pedestal/held/flight/combat 상태와 owner/buffer, 볼 접촉·당김, 손속도 투척을 관리한다. 봇 강화 역할은 사람이 집을 때까지 기다렸다가 root기준 노란 볼 좌표(.155,.0075,-.245)에 왼손을 대고 약.3초 뒤 .5m 벌린다. 기존 볼 당김 판정이12초 buff를 만든다. 봇 운반 역할은 기존 집기 범위에 손을 두고 사람의 강화 후 손을 전방 이동·가속해 기존 throw 판정을 유도한다. 버프나 전투 완료를 직접 설정하지 않는다.

### Survivor

웨이브 홀짝으로 Guard/Striker를 나눈다. Guard 봇은 방어원(-3,1.2,10)으로 이동해 양손을 유지한다. Striker 봇은 alive이고 expose>0인 첫 적만 선택하고 접근 후 손을 번갈아 흔든다. 기존 노출·속도·거리 판정이 처치한다. 사람이 다운되면 down 좌표로 가서 양손을 모으며 기존 구조 시간을 채운다. 일반 적 전체를 임의로 지우는 자동공격 치트가 아니다.

### Echo

Caller는 구간별 호출 원에 서서 주기적인 짧은 오른손 변위로 기존 pulse 판정을 발생시킨다. Runner는 reveal>0일 때만 해당 구간의 안전 스위치로 이동한다. 마지막에는 사람이 출구 쪽으로 접근해야 봇도 공동출구로 간다. 펄스가 없는 상태에서 Runner가 목적지를 완료하지 않는다. 경로는 사전에 정한 구간 좌표다.

### HoseCleaner

판 index/level에서 pump와cleaner 슬롯을 정한다. Pump 봇은 실제 펌프 좌표에 손을 유지한다. Cleaner 봇은 DirtTarget 앞3m로 이동해 +Z를 조준하고, 사람의 pumping 상태가 성립할 때 분사 intent를 낸다. 기존 압력·물·rayCast·오염 감소 로직이 세척을 처리한다. 사람이 자기 준비/다음 패널을 승인한 뒤 봇도 동의한다. 출구도 사람의 도착을 기다린다.

### Cart

봇 opener는 사람이 출발점에서 움직이면 전방 스위치로 가서 기존 input(actor,routeOpen,...)을 호출한다. 봇 driver는 게이트가 열릴 때까지 기다렸다가 고정 연습 경로를 이동한다. 기존 gate/dock 위치 판정으로 공동 체크포인트를 완료한다. 공식 SDK 보드 소유권·원격 조향 API가 없으므로 봇이 실제 보드의 물리를 운전하는 구현은 아니다. 실제 사람의 driver 역할은 공식 보드를 사용한다.

### Magnetic

BridgeRules의 holder/stage/bridge/retry를 읽는다. 첫 유지자는 near 손패드, 파트너는 far까지 통과·해제 후 반대 패드를 유지한다. 봇은 통로 중앙 waypoint를 경유해 손/몸을 이동시키고 기존 bridge 접촉·유지·해제 판정이 상태를 진행한다. 사람의 유지가 없으면 횡단 역할은 대기한다. 물리 NavMesh로 동적 우회 경로를 찾지 않는다.

### Tower

WAIT/PREPARE/ACTIVE/JOIN/CHECK/PAUSED/WIN FSM이다. Holder는 아래 blue panel에 손을 유지한다. Climber는 bridge open일 때만 네 모서리를 순회하는20/24/28개 높이 waypoint를 오른다. 한 단계 높이는.65m, 기본 봇 이동은2.5m/s다. 정상 금색 잠금을 터치하고 양측 합류·확인 후 다음 탑으로 간다. Renderer와Collider가 함께 켜지는 기존72개 발판을 사용한다.

### Plunger

keeper/launcher 역할과 armed/flight/meet phase를 읽는다. Keeper는 safety pad 오른손 접촉을 유지한다. Launcher는 짧은 전방 flick→뒤로 당김 손샘플→내부 launch intent를 순서대로 만든다. launch input은 keeper 유지, releaseEvidence의 최근 손 이력·거리 증가·flick, 실제 socket rayCast를 통과해야 한다. 이동 종료는 dock 합류 판정이다. 재시작도 사람의 vote 후 봇이 자기 패널을 스윕한다. 봇 손 회전은 사람 컨트롤러 회전을 복사하지 않고 Quat.fromDirection(+Z)로 설정한다. 사람 손목이 아래/뒤를 향할 때 발사가 막히던 버그를 실제 회전 mock으로 재현해 수정했고 최종 ZIP의8검사를 통과했다. `prepare_bot.py`가 baseline에 BotAdapter를 삽입해 PlungerBot.txt를 생성한다.

## 유지보수상 남은 구조 문제

- 현재 기존Coop 코어와 Bot 전용 코어가 파일로 분리돼 있어 규칙 중복이 있다. 이전 배포본 보존에는 유리하지만 이후 버그 수정이 두 곳에서 갈라질 수 있다. 다음 구조 개선은 shared game core + human input adapter + bot input adapter가 적합하다.
- Plunger의 문자열 replace 기반 생성기는 baseline 문구 변경에 취약하다. 장기적으로 명시적 source fragment 합성 또는 공통 core로 바꾸는 편이 안전하다.
- 봇은 적/역할/목표 좌표를 완전히 알고 있는 scripted FSM이다. 장애물 회피·물리 발판 접촉·실제 보드 주행·사람 같은 판단 품질까지 검증하는 NPC는 아니다.
- SDK mock의 완주·교체 검사는 실제 Quest 손 추적, 양안 가독성, 프레임과 두 기기간 지연 검사를 대체하지 않는다.

최신 ZIP/검사/배포 상태는 Exports/Solo-Bot-QA-20261224 및 Reports/SoloBotQA-20261224를 따른다. 코드 설명과 사이트 업로드 완료 여부를 혼동하지 않는다.
