# HoseCleaner 멀티플레이 작업

2026-11-19 Asia/Seoul. 중단 작업 재개. 공통 복구 회귀와 Unity SDK 검증 진행 중.

- 채팅 ID — 01a1e74e-8d92-7002-ba9e-9ccf6d11b3c4
- 현재 배포 — 1.3.1-qa 비공개 활성 파일
- 구현 목표 — 2~4명이 동일한 5개 오염판을 닦는다. 권한자가 오염도, 참가자별 물과 입력 유효기간, 완료·단계·재시작을 결정한다. SDK Players의 몸·손 자세를 재사용한다.
- 읽은 기준 — AGENTS.md, PORTING_STRATEGY.md, 공식 README.md, Luau/Docs.md, Player.d.lua, basic.d.lua, FunctionalityOverview 및 TeamTag 이벤트·권한·상태 재요청 예제.
- API 의존성 — Samurai 담당 MultiplayerCommon.txt와 Reports/MULTIPLAYER-CONTRACT.md v1.1 재사용. snapshot 의미 검증 실패는 false를 반환해 공통 복구가 잘못된 상태를 확정하지 않도록 보완했다.
- 공통 합류 지점 — PortBuildCommon.ReadLuau와 Tools/prepare_qa_release.py의 합성에서 공통 모듈을 HoseCleanerRun 앞에 포함. 기존 TrialCommon 로컬 시작/실패/진행을 공유 협동 tick으로 대체해야 한다. 공용 파일 변경은 총괄 통합 대상으로 기록.
- 아트 기준 — 현재 HoseCleanerPort.unity 및 Exports/1.3.1-qa의 검증된 Blender 아트를 유지하여 규칙 갱신만 시험한다.
- 변경 파일 — Assets/Port/HoseCleanerRun.txt를 협동 전용 어댑터로 교체. 기존 TrialCommon을 합성하지 않고 HandHit → MultiplayerCommon → HoseCleanerRun 순서로 연결한다.
- 공통 계약 — ../MULTIPLAYER-CONTRACT.md v1.1 확인. PortNet.new/tick/onEvent/input/publish/newRound/players/isAuthority를 사용한다. 발행은 dense {key,a,b,c}, 수신은 sparse rows[key]={a,b,c}로 처리한다. 상태 행 1은 phase/level/score/time, 행 2는 5개 dirt, 101~104는 Player/개별 water다. 입력 1 시작, 2 분사(active,target,round), 3 팀 재시작.
- 구현 동작 — 권한자 20Hz 청소·물 계산, SDK 원격 손 자세와 rayCast로 가림/8m 사거리 검사, 0.9초 입력 임대, 로컬 낙하 복귀, 5판 완료 후 팀원 한 명 출구 도달 시 전체 클리어, 3단계 공유 재시작. 권한 이전 시 분사는 정지하고 마지막 커밋의 물·오염도를 재사용한다.
- 즉시 피드백 요구 — 조준점은 로컬 rayCast로 매 프레임 갱신한다. 오염 색·팀 점수·물은 권한자 스냅샷을 표시한다. 청소는 연속 누적 작업이므로 별도 고우선 사건 API 없이 시작하되 실제 스냅샷 지연과 입력 임대 만료를 다중 클라이언트에서 측정한다.
- 검증 소스 — Tests/test_hose_multiplayer.py 추가. 실제 HandHit/MultiplayerCommon/HoseCleanerRun을 독립 Lua VM에서 합성하고 SDK Player 참조를 VM별로 직렬화한다. 동시 청소·개별 물·추적 중단·4인 중도 입장·권한 이양·중복/역순/지연/유실·팀 완료와 손 패널 재시작·세대 차단·14events/s를 실행할 예정.
- Unity 6000.1.9f1 SDK Validation — network SHA a91c4bea0a3ed4802a72e144ad09d397c61dfb8467f413e57768f35d7df271cb에서 메시지 0건, 4인 설정, 5개 오염판, 기존 아트 기하·충돌 보존 PASS. 콘텐츠 콜라이더 8개, 전체 콘텐츠 19,842 triangles. 최종 공통 SHA가 이후 변경되어 재검사 예정.
- SDK 검증 도구 — Tools/HoseCleaner/HoseCleanerMultiplayerCheck.cs를 추가했다. 기존 .codex/HoseCleanerVerify 복사본에서 현재 아트 씬에 3개 Luau를 합성하고, 4인 descriptor/export 설정·5개 판 참조·SDK Validation·연결 전후 아트 기하 일치를 검사한다. 공용 빌더·패키저는 수정하지 않는다.
- 모킹 중간 결과 — 실제 공통 모듈로 동시 청소·중복 점수 방지·개별 물·추적 중단·4인 중도 입장·기존 참가자 권한 이양·유실 복구·팀 클리어·손 패널 재시작·세대 차단·물 고갈·로비 왕복을 통과했다.
- 2026-11-19 재실행 — 최신 공통 수정본으로 python Tests/test_hose_multiplayer.py 전체 PASS. 로비 왕복과 fresh low-ID player1의 level2/round2 인수 복구도 독립 확인하고 총괄에 보고했다. 공통 모듈은 이 채팅에서 수정하지 않았다.
- 공통 복구 회귀 — 이전 fresh low-ID 초기화 결함은 공통 donation/settle 순서 수정 후 통과했다. 테스트 조건은 80ms 기본 지연 + snapshot 행에 120ms 추가 지연 + 60ms 뒤 중복 패킷이다. 진행 상태와 물·roster의 수렴을 확인한다.
- 재시작 유실 보완 — 손 패널을 친 round를 기억해 0.3초마다 같은 round의 재시작 입력을 재전송하고, 권한자 새 round를 받으면 중단한다. 처음 전송을 유실시키는 회귀를 추가했다.
- 총괄 합성 반영 — Tests/check_exports.py의 compose('HoseCleaner')를 다중 VM에서 직접 실행하도록 바꿨다. 솔로 test_trials.py의 mock 추출 의존성은 제거했다. SDK 검증도 통합된 PortBuildCommon.ReadLuau를 재사용하도록 갱신했다.
- SDK 1차 검증 도구 수정 — Unity Object의 null 처리를 명시적으로 검사하도록 Geometry 비교 코드를 고쳤다. 첫 실행은 검증 도구에서 MissingComponentException으로 중단되었으며 최종 검사를 재실행한다.
- SDK 2차 검증 도구 수정 — SDK ValidateMap의 씬 재로딩 뒤 오브젝트를 다시 조회하고 메시 경로·이름·정점수와 충돌/변환 서명으로 아트를 비교한다. 두 번째 실행은 SDK 메시지 검사 뒤 검증 도구의 파괴된 오브젝트 참조에서 중단되어 재실행한다.
- 현재 공통 회귀 — 이후 공통 SHA54301F09...의 재전송 donation 변경에서 Tests/test_hose_multiplayer.py:275가 실패한다. owner1 퇴장 뒤 owner2가 ready=false/recovering=true/NET_REJECT payload 상태다. 탈퇴 Player1을 포함한 복구 행이 Net:value 회원 검사에서 거부되는 것으로 추정하여 총괄에 재현과 SHA를 보고했다. 게임 어댑터는 변경하지 않고 공통 담당 수정 후 재실행한다.
- 탈퇴 멤버 복구 보완 — 게임 전용 snapshot 참가자 행을 Player 참조에서 숫자 playerID로 변경했다. 수신은 현재 SDK Players로 ID를 해석하고 이미 탈퇴한 행은 제외한다. 공통 모듈을 수정하지 않고도 과거 커밋의 물·오염 상태를 복구하며 탈퇴 객체가 담긴 payload 거부를 피한다. 새 권한자는 reconcile로 현재 참가자를 추가한다.
- Quest 두 대 실기기 — 미실행.
- 배포 — 총괄 통합 후 진행. 현재 1.3.1-qa와 로컬 구현을 구분한다.
- 다음 행동 — 상태 모델 구현, 공통 API 계약 반영, 실제 입력 경로 및 장애 모킹, 별도 검증 복사본에서 SDK 검사.

진행 기록 방식은 ../README.md를 따른다.
