# Fighting 멀티플레이 진행 기록

2026-11-19. 코드와 실제 공통 모듈 다중 VM 검증 완료. Unity 6000.1.9f1 SDK 검증 실행 중. Quest 두 대 실기는 미확인.

## 구현

- 방에 1명일 때 SOLO TRAINING과 더미 훈련 3단계. 2~4명일 때 입구 참가 순서로 두 선수를 배정하고 추가 인원은 FIFO 대기·관전한다.
- 두 선수의 SDK Players 손 궤적을 권한자가 검사한다. 속도 1.5 초과, 상대 방향 이동, 몸 이동 제거와 추적 점프 제외를 적용한다. 고단 2 HP, 중단 1 HP, 카운터 3 HP. 체력10, 라운드60초, 최대3라운드/2선승.
- 양손을 상대 앞에 들어 팔로 궤적을 막으면 공격자가 .5초 스턴과 카운터 노출을 받는다. 양측 판정 hitstop은 보통 .08초/카운터 .2초다.
- 두 선수의 재대결 동의, 좌측 보조 버튼 이탈, 실제 방 이탈·로비 이동, 대기자 승격, 중도 입장과 권한 이양을 처리한다. 재대결은 새 network generation을 사용한다.
- 4개 공통 헤더와 참가자/대기열 행으로 HP·승수·선수·대기열·재대결·남은 시간·모든 cooldown/stun/stop/exposed·훈련 상태를 복구한다. 손 샘플은 권한 변경·추적 끊김 뒤 버린다.
- onSignal은 체력/승수/phase 대입과 양손 진동을 우선 전달한다. 게임 revision으로 오래된 snapshot의 HP 역전을 막는다. 유실된 신호의 상태는 전체 snapshot으로 복구한다.
- 참가·이탈·권한 변경·판정·추적 중단·중복/지연·신호 역압력·snapshot 적용 로그를 기록한다.

## 변경 파일

- Assets/Port/FightingDuel.txt — 권한자 전투 모델과 참가자/대기열/라운드 규칙.
- Assets/Port/FightingRun.txt — standalone PortNet 어댑터, solo 훈련, sparse snapshot·우선 신호, HUD, 입력과 로컬 위치/피드백.
- Tools/FightingTraining/test_multiplayer.py — 실제 공통 모듈을 쓰는 2~4 독립 Lua VM 검사. MultiplayerSources.json과 동일한 합성.
- Tools/FightingTraining/FightingMultiplayerVerify.cs — 격리 복사본의 기존 Blender 씬에서 정확한 합성, maxPlayers4, 선수 시작 바닥, SDK Validation 확인.
- Reports/Fighting/logs/multiplayer-tests.json — 실행 결과.
- Reports/Fighting/logs/Unity-SDK-validation.log — 진행 중인 Unity 검사 로그.

## 공통 의존성과 통합

MultiplayerSources.json의 Fighting 목록은 FightingDuel.txt → FightingRun.txt다. ReadLuau는 HandHit → build=1.4.0-mp-qa → MultiplayerCommon → 두 Fighting 소스를 합성한다. TrialCommon과 Trial boot suffix를 제외한다. 공통 ReadLuau·패키저·maxPlayers4 통합은 총괄 담당이며 이 채팅은 공통 모듈을 수정하지 않았다.

PortNet.new/tick/onSnapshot/onInput/onSignal/publish/input/signal/newRound/players/requestSync/isAuthority를 재사용한다. 전체14 events/s와 신호8/s 예산은 공통 모듈이 관리한다. snapshot 수신은 key→{a,b,c} sparse map으로 검증한다. 완성된 Blender 아트와 기존 1.3.1-qa 파일을 기준으로 삼았다.

## 실제 검증

`python GorillaTagPort/Tools/FightingTraining/test_multiplayer.py` 통과. 결과는 logs/multiplayer-tests.json.

- 4VM에서 두 선수와 FIFO 대기자2명, 지연·중복·행 순서 변경.
- 일반 tick 진입점에서 SDK 손 궤적이 상대의 고단에 적중해 HP8을 모든 클라이언트에 공유하고 양측 진동 발생.
- 중단 HP1, 카운터HP3, 양팔 방어·공격자 스턴, 한 손 방어 실패, 느린 접촉·몸 이동 타격 제외.
- 양측 hitstop/쿨다운, 추적 유실·재개와 긴 프레임, timeout과 라운드 승리.
- 우선 신호 뒤 오래된 snapshot이 도착하는 각 프레임에서 HP 증가 없음. 신호 유실과 snapshot 1행 유실 뒤 재동기화.
- 양측 재대결 동의와 generation 변경, 중도 관전자, 로비 왕복, 권한자 이탈과 대기자 승격.
- 공통 담당의 recovery donation 수정본에서 낮은 ID 신규 권한자가 기존 선수2/3과 HP10/7 복구. 이전 실패는 수정본 재실행으로 해소.
- 모든 송신은 rolling 1초 최대14 events, payload10개, 숫자/Vec3/Player만 사용.

공식 luau-compile --null 합성 검사는 1차 통과했으며 최종 source hash와 함께 재실행 예정. SDK 검증은 별도 격리 프로젝트 .codex/FightingMultiplayerVerify에서 Android 대상으로 진행 중. 신규 멀티플레이 ZIP Export/Quest 두 대/배포는 미확인.

## 한계와 남은 확인

SDK에는 headPosition이 없어 고단은 bodyPosition+(0,.55,0) 구체를 사용한다. 팔은 몸 기준 어깨와 추적된 손을 연결한 근사 선분이다. 손 자체를 멈추는 SDK API가 없어 hitstop은 양측 전투 판정 정지와 로컬 velocity0/진동으로 표현한다. Quest 체형별 판정 거리, 원격 손 갱신 지연과 전투 감각은 두 실기기에서 확인해야 한다.

SDK 이벤트는 authenticated sender를 제공하지 않아 공식 공통 계약과 같은 수정되지 않은 클라이언트 방을 전제로 한다. 권한 이양은 마지막 snapshot 이후 상태 일부가 rollback될 수 있다. 이 두 제한은 공통 계약과 동일하다.

다음 행동은 Unity SDK 결과 확인, 최종 합성 컴파일과 상태 기록, 총괄 보고다. 배포는 총괄의 통합 산출물에서 진행한다.

## 2026-11-19 동작 UI와 generation 보완

총괄이 전달한 사용자 손동작 지시에 따라 재대결/훈련재시작은 기존 HandPanel을 눈앞에 표시하고 손 궤적으로 치도록 변경했다. 양쪽 선수 모두 판을 쳐 동의해야 재대결한다. 경기/대기 이탈은 참가 후 초록 입구 밖으로 나갔다가 다시 입구에 몸으로 돌아오면 처리하고 EntryInstruction에 표시한다. 하드웨어 버튼은 선택적 보조다. 기존 HandPanel/HandPanelLabel/EntryInstruction/EntryArrows를 재사용해 새 씬 오브젝트나 아트가 필요하지 않다.

최신 공통 모듈은 round0를 donation에서 제외하므로, 최초 local authority 준비 때 net:newRound()를 호출해 solo/대기 상태부터 generation1 이상에서 복구되도록 고쳤다. 참가자 상태는 숫자ID로만 직렬화한다. 이후 낮은 ID 신규 권한인수·재대결 후 host이탈·보이는 판 양측 동의·solo 손판 재시작·초록 입구 이탈까지 전체 VM PASS를 다시 확인했다.

첫 SDK Validation은 no SDK validation messages와 exit0로 통과했다. 최종 UI·최신 공통·총괄 manifest/ReadLuau/PortBatchExporter까지 복사해 Unity-SDK-final.log로 재검증 중이다.
