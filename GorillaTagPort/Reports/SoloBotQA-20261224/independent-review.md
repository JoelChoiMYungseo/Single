# 동료 봇 10개 독립 정적 QA

검사 기준: Design/SOLO-COMPANION.md. 실제 Assets/Port/*Bot 어댑터/동작 드라이버, CompanionCommon.txt, 게임별 BotRelease/Builder, test_*bot.py, check_bot_release.py를 직접 읽었다. 기존 PASS 보고를 이번 검증으로 재인용하지 않는다. 이 문서만 수정했고 Unity/실기기/외부 업로드/Git 작업은 수행하지 않았다.

## 소스 판정

|게임|사람의 필수 반대 역할과 봇 진행 경로|교체 처리|
|---|---|---|
|Samurai|Motion 드라이버는 손/몸/기존 intent만 생성. guard가 있는 적에는 방어막 역할만, 노출 적에는 핵 역할만 공격. breaker가 웨이브마다 교대하며 공격 함수는 기존 속도/거리/상대역할 판정.|sync 변경 시 duo·poses·tracking 초기화 및 현재웨이브 복구. presence는 실제 roster + 별도 actor 참가자 목록만 사용.|
|Fighting|봇은 방어 차례 양손 자세 또는 카운터 차례 펀치 궤적만 공급. 사람의 반대역할 block/counter 없이는 9연계타 완료 불가.|최신 adapter에 inactive companion.actor 숫자 슬롯이 실제 member가 아닌 경우 staleBot 감지·슬롯/phase/gesture reset이 추가된 것을 읽음. 동적 재현은 root 결과와 구분.|
|Squishy|Bot.update는 사람 운반 때 파트너 볼 손동작, 봇 운반 때 사람의 실제 볼 강화 후 이동/투척만 수행. level2에서 사람 강화 필수. 점수/clear는 전투 판정 소유.|sync 변경 시 duo·ready·touchLatch·tracked·friend.previous·preview 초기화 및 현재 구간 복구.|
|Survivor|Driver는 방어원 양손 또는 노출적 타격 손궤적만 생성. 구조는 다운동료 근처 양손 유지. wave 교대에 따라 사람도 방어/타격을 수행.|sync에서 members/motion 초기화, epoch 진행 후 phase5 체크포인트 재동의, swing/panel 래치 초기화.|
|Echo|Caller는 원에서 펄스, Runner는 유효 reveal 동안 이동/안전장치, 마지막 사람 출구 접근 후 봇 합류. 동의는 사람 vote 후 봇 touches 판정 경유.|sync에서 samples/botSpawn/votes/ids 초기화, 진행 중 pause. membership은 사라진 참가자 슬롯을 지우고 adapter 목록 재할당.|
|HoseCleaner|botUpdate는 기존 onInput을 사용. 펌프 역할에는 손 유지, 분사 역할에는 사람 펌프 유효 시 조준 입력. 사람 준비 mask/다음패널 후에만 bot 동의.|sync 변경 시 inputs·손이력 및 현재 판 checkpoint 복구. 실제 사람 입장하면 actor 비활성.|
|Cart|봇 driver는 사람이 연 route에서만 이동; 봇 opener는 사람이 출발한 뒤 실제 스위치 위치에서 기존 input 호출. checkpoint마다 교대, 양쪽 dock 판정 유지.|sync 변경 시 손샘플·토큰·ready/open 초기화, 실제 두명일 때 actor 숫자 슬롯 제거 후 phase4 복구.|
|Magnetic|BotActions는 근거리 유지/통과/반대유지 위치만 생성. MagneticBridge 기존 contact/hold/cross predicates가 진척 소유. 3구간 holder 교대.|sync에서 실제첫참가자+현재actor/실제둘째만 game.duo에 설정; ready·래치 초기화, 진행구간 retry. roster는 유효 player 아니면 슬롯 재할당.|
|Tower|driveBot은 열린발판 경로·홀더패널·정상 lock 위치를 이동. 사람의 반대 역할과 공동정상/각자패널이 필수. 봇이 state.open/phase를 직접 획득시키지 않음.|sync 변경 시 authority가 a/b 제거 및 PAUSED restore, botSerial 초기화.|
|Plunger|BotAdapter의 숫자 launch intent도 기존 releaseEvidence, keeper 실제손/몸거리, socket raycast를 통과. phase/shot 증가가 botTick에 없음. 사람 safety/launch 교대 필수.|sync에서 newRound/resetAttempt/id1·id2·pending 초기화. 기존 authority callback도 motion/history를 지우고 checkpoint rollback.|

SDK Players에 table.insert/가짜Player 대입하거나 PortNet roster/election을 봇목록으로 덮는 경로는 해당10 adapter에서 발견하지 못했다. CompanionCommon:participants는 입력목록을 새 table에 복사한 뒤 actor를 붙이며 게임 판정용으로만 사용한다. 각 bot driver의 humanTracked gate 또는 상위게임추적검사가 존재한다. 로그는 helper 전환/제한간격으로 출력한다. 단, 정지한 사람의 **유효한 유지 자세**는 정상 조작일 수 있으므로 “아무 이동 없음”을 무조건 freeze로 간주하지 않았다. 예: pump hold/guard를 계속 유지하면 봇의 반대동작은 합법이다.

정상플레이를 확정적으로 막는 추가 blocker는 이번 정적검토에서 찾지 못했다. 이는 소스 판독 결과이며 완주/추적소실/권한이양 동적검사를 대체하지 않는다.

## 마커 생성·아트 순서

CompanionMarkers.Build는 body/양손 capsule/sphere의 Collider를 제거하고, Text의 characterSize=.42, LegacyRuntime.ttf, 전용 GUI/Depth Text Shader 재질을 연결한 뒤 전체 Renderer.enabled=false로 초기화한다. root가 완료한 실제Unity 마커 검증은 root 근거이며 이검토자가 실행한 결과로 주장하지 않는다.

- Samurai/Fighting/Survivor/Echo/Cart/Plunger/Hose는 기존 아트 뒤 Build 호출.
- TowerBuilder는 TowerCoopArt.ApplyCoop 뒤 Build.
- MagneticBuilder는 Build를 호출하고 Release가 이후 MagneticCoopArt.Apply를 재호출한다. 아트의 TextMesh loop는 MC_* 이름만 스타일하므로 CompanionStatus를 건드리지 않는다.
- Squishy는 Markers.Build → 기존SquishySquadArt.Apply 순서다. 후속 ApplyInteractions는 SquishyReady/Panel/Role/Shield 등 명시 이름을 대상으로 하며 CompanionStatus/PracticeCompanion을 덮는 전체 text/material loop는 확인되지 않았다.
- Hose 최종 전체TextMesh font loop는 font만 설정하고 기존 sharedMaterial 없으면 실패한다. characterSize/material/renderer.enabled를 덮지 않는다. Samurai의 후속 font 루프도 이미 font가 있으면 재질을 유지한다.

따라서 빌더 소스에서 공통마커 계약을 깨는 확정 후속덮어쓰기 경로는 찾지 못했다. **그러나 최종 양플랫폼 번들에서 그대로 직렬화됐는지는 별도 필수 감사다.**

## 패키지 감사에서 보완할 점

기존 check_bot_release.py의 CompanionStatus 검증범위가 서로 다르다. Samurai는 hidden renderer와 .42 크기 및 font/depth를 직접 검증한다. Squishy는 봇 오브젝트 존재를 검사하지만 기존 font/depth 검사 이름목록에는 CompanionStatus가 빠져 있었다. 일부 다른 checker는 font/depth를 포함하지만 .42·initialRendererFalse는 확인하지 않는다. root에 공통 최종 번들 감사로 10개 모두 다음을 강제하도록 요청했다.

1. Windows/Android 모두 CompanionBody/LeftHand/RightHand/Status 존재 및 실제Renderer 초기 false.
2. 양수 scale, collider 없음, CompanionStatus의 실제font/glyph atlas/depth shader/characterSize .42.
3. 최종 ZIP 실제 CUSTOM 원문=새버전 Sources 합성과 정확히 일치, maxPlayers2/CUSTOM7, 해당 원문으로 bot+기존2인 입력검사·공식Luau 컴파일.
4. native BuildReport의 정확 출처와 최종번들SHA 일치. 독립동일씬 native 검사와 SDK 원래 호출 캡처를 혼동하지 않는다.

실제Bot test 파일10개에는 solo 완주/교대/사람동의 재시작과 idle·추적·실제두명 전환 항목이 준비돼 있다. 단순 테스트 이름 존재를 동적 PASS로 판단하지 않았다. 특히 권한자이탈 후 새권한자의 이전actor 숫자슬롯 잔존 회귀는 root가 발견한 Fighting 사례처럼 별도 실제 VM 경로가 필요하다. 이번 검토의 나머지9개는 위 표의 reset/reassign 코드가 존재하지만 그 모든 재접속 조합을 직접 실행한 것으로 표시하지 않는다.

## 판정

소스 정적 검토상 추가확정 gameplay blocker 없음. 패키지 생산중인 작업이므로 업로드 가능/전체완료 판정은 아직 부여하지 않는다. 최종10ZIP 원문 검사, 모든동적bot/실제2인전환/권한이양, 양번들 공통마커 감사가 완료되어야 비공개 시험판으로 인계할 수 있다. 실제 Quest조작·양안·성능/두헤드셋네트워크는 계속 미확인이다.
