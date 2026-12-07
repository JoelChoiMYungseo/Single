# 총괄 통합 기록

2026-11-19 재개. 게임별 코드 채팅 10개에서 멀티플레이 구현·검증을 이어가고 있다. 현재 배포는 1.3.1-qa이며 멀티플레이 검증·업로드 완료를 뜻하지 않는다.

## 2026-11-19 통합 진행

- 사용량 한도로 중단된 코드 채팅 10개를 모두 재개했다.
- MultiplayerSources.json을 Unity/Python 공통 합성 목록으로 추가했다. ReadLuau, PortBatchExporter maxPlayers=4, check_exports와 QA 패키저를 같은 목록에 연결했다. 새 로컬 버전은 1.4.0-mp-qa다.
- 10개 합성 스크립트가 공식 Luau 컴파일을 통과했다. root 프로젝트 Unity 6000.1.9f1에서 최종 씬 10개의 스크립트 동기화 및 SDK Validation 메시지 0건·종료 코드 0을 확인했다. 아직 최종 SDK Export 전이다.
- 공통 복구 수정 후 Tower·Cart·Survivor·Squishy·HoseCleaner·Plunger·Magnetic·Echo·Fighting 실제 모듈 테스트를 총괄이 재실행해 모두 exit0을 확인했다. 낮은 ID 및 로비 복구 검사도 통과했다. 결과는 IntegrationValidation/results.json에 있다. 공통 전용 테스트도 PASS다.
- 추가로 초기 donor 전송 전체 지연/유실 상황에서도 신규 권한자가 기존 방을 덮지 않는지 공통 담당에게 검증을 요청했다. Samurai 전용 시험 및 최종 peer blade 씬 반영, 이 공통 추가 검사 이후 최종 소스 해시로 마감한다.
- test_trials.py를 실제 8개 멀티플레이 suite 실행기로 전환했다. 기존 mock를 AST로 읽던 다른 테스트의 의존성은 담당자가 독립 fixture로 옮기는 중이다. fixture 전환과 최종 합성 버전으로 다시 확인한다.

## 공통 API

Tower 담당의 수신 형태 확인을 실제 코드와 대조했다. publish는 dense {key,a,b,c} 목록을 받고 onSnapshot은 key→{a,b,c} sparse map을 전달한다. 계약 문서에 수신 형태와 직접 키 접근/pairs 사용을 명시했다. 다른 담당에게도 전달해 수신 시 ipairs/#rows로 높은 키의 상태를 누락하지 않도록 한다.

Samurai 담당이 MULTIPLAYER-CONTRACT.md v1을 작성했다. 총괄이 다른 코드 채팅 9개에 계약 경로와 조립 순서를 전달했다. 합성은 HandHit → MultiplayerCommon → 게임별 전용 룰이다. 전용 lifecycle로 바뀐 게임에는 TrialCommon을 중복 합성하지 않는다.

Fighting·Magnetic·HoseCleaner·Survivor·Tower·Cart·Echo·Plunger가 상태 복구, 권한·roster 변경, 중복·지연 이벤트 처리 요구를 보고했다. 계약의 PortNet API를 재사용한다. 공통 모듈은 Samurai가 관리한다.

## 총괄이 요청한 수정

### 통합 검증 차단 항목

Tower의 실제 공통 모듈 테스트에서 로비 왕복 뒤 상태 수렴 실패를 보고받았고 총괄도 python GorillaTagPort/Tests/test_tower_rules.py로 4개 중 1개 실패를 재현했다. test_countdown_cancel_timeout_and_lobby_rejoin에서 복귀 peer가 이전 phase/course에 남는다. 보고된 원인은 invalidate/재선출 시 term이 불필요하게 증가해 기존 권한자의 snapshot을 거부하는 것이다. Samurai 공통 담당에게 수정과 로비 왕복·권한 이양 회귀 검증을 요청했다.

공통 담당이 권한자별 knownTerms/knownFrames 복구를 반영했다. 총괄 재실행에서 Tower 4테스트·Cart 전체가 PASS이고 Survivor 로비 왕복도 PASS다. 해당 로비 왕복 재현은 수정 후 통과했으며 낮은 ID 무상태 인수는 별도로 남아 있다.

Squishy 담당은 더 낮은 playerID의 무상태 늦은 입장자가 권한을 가져와 phase0로 기존 방을 덮을 가능성도 보고했다. 같은 담당에게 초기 복구 전 권한 준비 조건을 검증하도록 전달했다. 두 사례는 수정·실제 모듈 테스트 결과를 확인하기 전까지 해결로 표시하지 않는다.

Survivor 담당이 reentry_regressions()로 낮은 ID 입장을 구체화했고 총괄도 직접 실패를 재현했다. 기존 ID 2/3이 wave2를 공유한 뒤 새 ID1 입장 시 wave1로 손실되며 289행 assert가 실패한다. 공통 담당에게 재현을 전달했다. Survivor의 별도 Unity SDK Validation 통과와 이 런타임 복구 결함은 구분한다.

공통 계약 v1.1에서 net:signal(code,a,b,c)와 onSignal(code,a,b,c,round)이 추가됐다. 권한자 로컬 즉시 전달, 원격 우선 송신, 독립 사건 sequence를 제공한다. 큐 16개·사건 최대 8/s·전체 최대 14/s이며 ACK는 보장하지 않는다. 총괄이 다른 코드 채팅 9개에 API를 전달하고, 사건 후 오래된 snapshot이 최신 체력/소유권 등을 되돌리지 않도록 양쪽 경로의 게임/엔티티 revision 검사와 유실 복구 테스트를 요청했다. 공통 모듈 테스트는 작성 중으로 보고받았다.

v1의 snapshot은 한 행당 이벤트 하나이며 전송은 초당 최대 14개다. 48행 전체는 begin/commit을 포함해 최소 약 3.6초가 필요하므로 카운터·히트스톱·피격의 즉시 피드백에 사용하기 어렵다. Samurai 담당에게 권한자가 보내는 짧은 우선순위 사건 API, snapshot과 독립적인 사건 sequence, 전송 예산과 대기시간 검증을 요청했다. 다른 게임 담당에게도 이 제약과 API 검토를 전달했다. 확정한 API 변경은 총괄이 다시 배포한다.

## 공용 합류 지점

- PortBuildCommon.ReadLuau — 계약에 따른 게임별 opt-in 합성. 모든 전용 룰의 실제 경로와 완료 상태를 확인한 뒤 적용한다.
- PortBatchExporter — 게임별 TrialCommon 여부를 합성과 맞추고 maxPlayers를 4로 설정한다.
- Tests/check_exports.py와 QA 패키저 — Unity와 같은 스크립트 합성을 사용한다.
- 기존 솔로 테스트 — 멀티플레이로 교체한 룰은 해당 게임의 다중 클라이언트 테스트로 검증하며 기존 남은 솔로 룰도 계속 검사한다.
- Cart 담당 — CartRun을 전용 PortNet lifecycle로 교체하고 빌더의 trial 인수를 false로 바꾸며 test_cart_multiplayer.py를 담당한다.
- Cart 추가 보고 — 실제 공통 모듈 4VM에서 게이트 순서·결승 순위·타임아웃·후발 관전·host 이탈/DNF/권한이전/재시작·유실·추적 끊김·phase signal 뒤 오래된 sparse snapshot 차단을 통과했다고 보고했다. phase 신호와 global revision을 사용한다. 공통 복구 결함 수정 후 회귀 및 별도 Unity SDK 확인은 남아 있다.
- Magnetic 담당 — MagneticRun.txt 전용 lifecycle 작성. 합성은 HandHit → MultiplayerCommon → MagneticRun이며 TrialCommon과 reportBoot(Trial.name) 후첨을 제외한다. 총괄도 현재 세 소스를 조합해 공식 Luau 컴파일 통과를 확인했다. 다중 클라이언트 모킹은 진행 중이므로 상태 일치 검증과 SDK 검사는 별도로 확인한다.
- Plunger 담당 — HandHit → MultiplayerCommon → PlungerMultiplayer.txt로 전환한다. 기존 PlungerRun은 참고용으로 보존한다. 참가자 revision으로 우선 사건 후 snapshot 역전을 막고 독립 VM 테스트를 진행 중이다.
- Squishy 담당 — HandHit → MultiplayerCommon → SquishyRun으로 합성하며 TrialCommon을 제외한다. 2행 복구 snapshot 및 revision을 반영했고 실제 모듈 다중 VM 테스트를 진행 중이다.
- HoseCleaner 담당 — HandHit → MultiplayerCommon → HoseCleanerRun으로 합성하고 TrialCommon과 별도 Trial boot suffix를 제외한다. 2~6행 snapshot으로 오염·참가자별 물·점수를 복구하고 실제 공통 모듈 VM 테스트를 진행 중이다.
- Survivor 담당 — HandHit → MultiplayerCommon → SurvivorRun으로 합성하고 TrialCommon과 별도 boot 후첨을 제외한다. 최대 8행 snapshot으로 적·참가자·타이머를 복구하고 signal은 진동에 사용한다. 실제 모듈을 쓰는 2~4VM에서 공동 처치·HP·무적·중도입장·중복·권한이양·유실·재시작·이벤트 예산 통과를 보고했다. 로비 term 및 낮은 ID 무상태 이양은 공통 수정본으로 추가 검사하고, Unity SDK 검증은 별도 확인한다.
- Fighting 담당 — HandHit → MultiplayerCommon → FightingDuel.txt → FightingRun.txt 순서로 합성하고 TrialCommon을 제외한다. 복구 snapshot 약 10행에 HP·승수·phase·전투 타이머·선수 배정·대기열·재대결 동의를 포함한다. 판정은 권한자에서 즉시 실행하며 고/중단 적중·블록·카운터의 양측 진동·히트스톱 UI는 공통 우선 사건 API를 기다린다. 전체 snapshot 경로의 약 1초 지연을 즉시 피드백 완료로 간주하지 않는다.
- Fighting 후속 보고 — v1.1 onSignal을 연결하고 실제 4VM의 첫 시험에서 즉시 판정·양손 진동·follower 사건·과거 snapshot HP 역전 방지·FIFO·권한 이탈 후 선수 교체·중복/지연·이벤트 예산을 통과했다고 보고했다. 재대결·late join·유실·공통 복구 수정본 검증은 진행 중이다.

각 게임의 최신 결과는 해당 STATUS.md에서 확인한다. 검증이 끝난 항목만 통합하고 변경 파일·실행 로그를 기록한다.
