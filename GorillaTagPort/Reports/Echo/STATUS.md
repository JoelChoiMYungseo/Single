# Echo Escape 2.1.0-bot-qa

**FINAL — 로컬 패키지 준비 완료.** 기존ZIP 보존. 새ZIP C:\Users\USER\Single\GorillaTagPort\Exports\Echo-2.1.0-bot-qa\EchoPort.zip, 456,802바이트, SHA256 5be4c05e4d9815f5ba3311389bc906221cf406f026fc6d2b5060d43af6071652.

- 새 소스 Assets/Port/EchoBot/EchoBotRun.txt와 EchoBotDriver.txt. HandHit → MultiplayerCommon → CompanionCommon → EchoBotDriver → EchoBotRun 순서로 합성한다. 새 버전 2.1.0-bot-qa, maxPlayers=2, 출력 Exports/Echo-2.1.0-bot-qa/EchoPort.zip.
- 실제 한 명 안정화 후 게임 참가자 계층에만 동료를 추가한다. SDK Players/PortNet roster·권한·RPC에는 가상 플레이어를 넣지 않는다. 두 번째 사람 입장 시 즉시 마커를 숨기고 체크포인트와 손 샘플·동의를 초기화한다. 다시 한 명이면 동료를 제공한다.
- 봇 Caller는 원 안의 오른손 자세를 실제 펄스 판정으로 전달한다. 봇 Runner는 사람 펄스가 유효할 때 이동해 기존 touches 판정으로 안전장치를 누른다. 마지막에는 사람이 출구로 움직인 뒤 합류한다. 준비/복구/재플레이는 사람 동의 후 봇도 자기 패널 접촉 판정으로 응답한다. phase/score/clear 직접 변경을 하지 않는다.
- python Tests/Echo/test_bot.py — 9 PASS. 실제 한 사람 손/몸 입력으로 전 구간 Caller/Runner 교대·공동 출구·재플레이, 정지 사람 진행 금지, 추적 소실·복구, 실제 2인↔봇 교체와 마커 숨김, 기존 2인 정상/실패/권한 이양/재접속/체크포인트 회귀를 확인했다. 로그 bot-mock-tests.log.
- 공식 luau-compile.exe 합성본 컴파일 exit0, 로그 bot-compile.log. Python 체크 도구 문법 검사 통과.
- 빌더 Assets/Editor/EchoBot/EchoBotRelease.cs, Tools/EchoEscape/build_bot.ps1. 기존 EchoDuoVerify/TempEchoDuoSDK를 재사용하며 두 공통 companion 파일도 동기화하고 CompanionMarkers.Build(content)를 호출한다. 감사 Tools/EchoEscape/check_bot_release.py는 정확 원문/새 버전/2인/두 번들/폰트·깊이/봇 객체·충돌/입력 해시를 확인하도록 준비했다.
- Unity는 총괄 슬롯 승인 전 시작하지 않았다. SDK/실제 번들/BuildReport/추출 코드 재시험/Quest 검증은 대기 중이다. 현재 상태는 로컬 패키지 완료가 아닌 SDK 실행 준비다. 외부 업로드·Git 변경은 하지 않았다.

## 보존된 2.0.0 인계

# Echo Escape 2.0.0-duo-qa 작업

2026-12-10. **로컬 패키지 준비 완료**. 사용자가 모든 게임을 It Takes Two처럼 2인 필수 역할분담 협동으로 정정했다. 이전 1.3.2 솔로와 2~4인 멀티는 소스로 보존하고 이번 릴리스에서 제외한다.

- 기준 — 최신 MultiplayerCommon의 전송/복구 기술과 기존 Echo 동굴/엄폐/추적자 오브젝트를 재사용한다. 게임 규칙은 새 Assets/Port/EchoDuo/EchoDuo.txt에서 독립 구현한다.
- 공동 루프 — 세 구간에서 Caller가 호출 원 안에서 오른손 펄스로 엄폐와 안전장치 작동 시간을 열고, Runner가 해당 안전장치를 손으로 누른다. 1/3구간 slot1 Caller, 2구간 slot2 Caller로 교대한다. 마지막 구간 후 두 사람이 청록 출구에 함께 있어야 성공한다. 한 사람이 자기 펄스로 자기 스위치를 완료할 수 없다.
- 복구 — 한 명만 있으면 partner waiting/practice. 파트너 이탈 또는 추적 소실 중 진행을 보류한다. 구간 완료를 체크포인트로 저장하고 잡힘/경계 이탈 후 두 명의 구역진입 또는 보이는 패널 접촉 동의로 그 구간을 다시 시작한다. 재접속/권한 이양은 snapshot의 숫자 ID·stage·타이머·consent·spawn generation으로 복구한다.
- 소유 경로 — Assets/Port/EchoDuo, Assets/Editor/EchoDuo, Tests/Echo/test_duo.py, Tools/EchoEscape/build_duo.ps1 및 check_duo_release.py, Reports/Echo. 전용 검증 C:/Users/USER/Single/EchoDuoVerify와 TempEchoDuoSDK, 출력 Exports/Echo-2.0.0-duo-qa.
- 아트 계약 — EchoSwitch_1..3와 EchoCaller_1..3 transform·접촉은 코드 빌더 소유. EchoEscapeArt와 협동 후처리는 그래픽 담당 소유. EchoStatus/EchoRole1/EchoRole2, 3줄·36자 ASCII로 역할·다음 행동·대기/복구를 표시한다. 실제 두 VM 입력 성공/실패/이탈/재합류/교대/중복지연, 공식 Luau, SDK6000.1.9f1, 두 번들·폰트·BuildReport를 검증하고 maxPlayers=2 ZIP만 인계한다. Quest 두 대 실기기 미검증은 별도 기록한다.
- 12/03 구현 저장 — EchoDuo.txt, EchoDuoRelease.cs, build_duo.ps1, test_duo.py. 실제 HandHit+MultiplayerCommon+EchoDuo를 조합하며 maxPlayers=2를 별도 설정한다. BuildInteractions(content)는 그래픽 담당이 같은 필수객체를 재생성할 공개 API다. 기본 동굴 Apply→BuildInteractions→EchoDuoArt.Apply 순서로 합친다. 색상 계약 CALLER CYAN / RUNNER AMBER.
- 12/03 검증 — python Tests/Echo/test_duo.py, 6테스트 PASS. 상태 직접 주입 없이 실제 두 VM 손/몸 입력으로 세 구간·역할교대·동반탈출·양측 재플레이, 단독 불가, Runner 무펄스 스위치 거절, Caller의 스위치 대행 불가, 실패 체크포인트와 한명 동의로 재시작 불가, 추적소실/복구, 권한자퇴장→파트너대기→재접속/권한이양/구간복구, 중복·과거입력·유실과 14events/s 예산을 확인했다. 공식 Luau 초도 합성 컴파일 exit0. 최종 수정본/패키지 소스는 다시 검사한다.
- 최종 ZIP — C:\Users\USER\Single\GorillaTagPort\Exports\Echo-2.0.0-duo-qa\EchoPort.zip, 450,852바이트, SHA256 1ca72ae8a97e8cf2ab75186343dca9effd814b8c655fbc75a4f7011c4ebcc72d. Luau SHA256 c2a9a4c5aa9c0df6abcb5893176940372a0018aa9ce1e9435eb2dd5872925fa7. maxPlayers=2, CUSTOM=7.
- 최종 검증 — ZIP 추출 원문으로 독립2VM 8테스트 PASS, 공식 Luau compile exit0. SDK6000.1.9f1 메시지0/Export exit0. 두 UnityFS 실제 파싱, exact 원문·필수객체·폰트/깊이재질·최종아트hash 대조 PASS. final 아트88검사/exit0·15캡처는 ArtDuo/manifest.json에 있다.
- BuildReport — Windows/Android 각 SDK 빌드 반환 직후 실제 summary를 별도 JSON에 저장했다. 둘 다 Succeeded·errors0·warnings0이며 별도 InspectBuildReport도 exit0이다. 로그의 Build Finished Failure 문자열과 판독 방식/정확 행은 Exports/Echo-2.0.0-duo-qa/README.md 및 release-manifest.json에 명시했다.
- 인계 근거 — Exports/Echo-2.0.0-duo-qa/README.md, package-audit.json, release-manifest.json, platform-build-reports.json. 실행 로그 Reports/Echo/duo-packaged-tests.log, duo-packaged-compile.log, duo-sdk-export-2.0.0.log, duo-build-report-2.0.0.log.
- 남은 확인 — Quest 두 대 실기기 플레이·양안 가독성·성능은 미검증. 외부 업로드·Git 커밋/푸시는 실행하지 않았다. 총괄이 인계 ZIP으로 다음 단계를 진행한다.
- 총괄 문서 합류 — PORTING_STRATEGY.md의 Echo는 독립 2인 Caller/Runner 교대 협동, PORT_LOG.md에는 위 최종 버전/경로/해시/로컬검증과 Quest 미검증을 합류하면 된다. 공용 문서 동시편집을 피하고 Echo 소유 보고서에 근거를 고정했다.

## 보존된 솔로 수정 작업

2026-11-27. 사용자 지시에 따라 배포 1.3.1-qa의 1인 플레이를 기준으로 수정 릴리스를 제작 중이다. 기존 멀티 EchoRun.txt와 이전 멀티 검증 기록은 아래 보존한다.

- 기준 ZIP — Exports/1.3.1-qa/EchoPort.zip, maxPlayers=1, CUSTOM=7. ZIP SHA256 92b6b6b5f36cb8fb67cb9330ebc725ed7e50b226956284b6a5435e059c2a9b8c. 배포 소스 SHA256 3424135c39dac3d00d8744283865fe9237f290afe7e06a93d71de2197bbff30a.
- 소유 파일 — Assets/Port/EchoSolo/EchoSolo.txt, Assets/Editor/EchoSolo/EchoSoloRelease.cs, Tests/Echo/test_solo.py 및 sdk_mock.lua, Tools/EchoEscape/build_solo.ps1과 전용 검증 도구. 공용 합성/진단/빌더를 수정하지 않는다.
- 격리 — C:/Users/USER/Single/EchoSoloVerify, TempEchoSoloSDK. 최종 폴더 Exports/Echo-1.3.2-qa. 그래픽 담당은 별도 .codex/EchoArtVerify에서 EchoEscapeArt.Apply를 다듬고 상태판/표식/글꼴을 검증한다.
- 동작 — 초록 구역 진입 시작, 오른손 속도 2.4m/s 초과 펄스·1.5초 엄폐 표시, 빠른 몸 이동·펄스 소음에 추적자 반응, 엄폐에 추적자 정지, 청록 출구 성공, 보이는 손 패널 스와이프로 다음 레벨/재플레이. 3레벨 유지. 실패는 초록 입구 재진입. 버튼 입력이 필요하지 않다.
- 보완 — ASCII 최대 3줄/36자 동적 안내, 필수 객체 누락 시작 보류와 복구, 오른손 추적 소실 중 진행 일시정지, 위치점프/긴 프레임 입력 거절, 단계·거절·정체·추적자/엄폐 상태 로그. 조용한 추적자와의 접촉도 실패로 판정한다.
- 실행 — python Tests/Echo/test_solo.py, 6테스트 PASS. 실제 손/몸 입력으로 3레벨 성공·다음·재플레이, 추적자 접촉·낙하·재시작, 소음/엄폐/조용해짐, 객체 누락/복구, 추적/프레임/위치 점프, 정체 로그 제한, 예외 1회 중지를 확인했다.
- 다음 — 그래픽 최종파일 연결, 공식 Luau 컴파일, Unity 6000.1.9f1 SDK 내보내기, 두 번들/글꼴/소스·BuildReport 검사. Quest 실기기는 미검증이다.

## 보존된 멀티플레이 작업

2026-11-18 KST. Echo 협동 탈출 구현 진행 중. SDK Docs, Player/basic 타입, TeamTag 및 FunctionalityOverview 예제, 기존 Luau와 Blender 아트 검증 소스를 확인했다.

- 채팅 ID — 01a1e74e-86b0-7930-9c93-d7e8cd65f388
- 현재 배포 — 1.3.1-qa 비공개 활성 파일
- 방식 — 같은 맵 2~4명 협동. PortNet 권한자가 참가자 소음, 추적자 이동, 엄폐 충돌과 공동 성공/실패를 결정한다. 참가자 전원이 탈출해야 성공하며 한 명이 잡히거나 경계를 벗어나면 공동 실패한다. 중도 입장은 빈 슬롯에 합류하고 이탈한 참가자는 목표 인원에서 제외한다. 5번째는 관전한다.
- API 의존성 — MULTIPLAYER-CONTRACT.md v1.1 및 MultiplayerCommon PortNet을 사용한다. 실제 권한은 맵 내 최저 playerID 선출이다. tick/onEvent/publish/input/newRound/signal을 연결했다. onSnapshot은 key→{a,b,c} map으로 수신한다.
- 변경 파일 — Assets/Port/EchoRun.txt를 협동 전용 lifecycle로 교체했다. 공통 파일을 수정하지 않았다. 4행 원자적 snapshot에 phase/level/실패 사유, 추적자·소음 위치, alert/pulse, 참가자 4슬롯·탈출 비트, 합류 유예시간과 결과 대기를 담는다.
- 즉시 피드백 — authority가 SDK Players 오른손을 샘플링해 펄스를 결정하며 signal(1, Vec3(revision,playerID,0),0,0)은 엄폐 표시/진동만 우선 전달한다. 룰 상태를 signal로 변경하지 않아 과거 snapshot에 의한 HP/소유권 롤백은 없다. pulseRevision은 중복 시각효과를 방지한다. 공동 판정과 추적자는 snapshot을 사용한다.
- 통합 지점 — PortBuildCommon.ReadLuau가 HandHit + TrialCommon + EchoRun을 조립한다. Echo에는 공통 네트워크를 앞에 조립해야 하며 로컬 TrialCommon lifecycle을 게임 전용 tick으로 대체해야 한다. 공용 빌더/패키저는 총괄 통합 대상이다.
- 검증 명령 — python Tests/Echo/test_multiplayer.py. 실제 HandHit/MultiplayerCommon/EchoRun을 독립 Lua VM 2~4개에 각각 로드하고 이벤트 Player/Vec3를 수신 VM 객체로 직렬화 복원한다. 8개 PASS. 원격 소음·펄스, 엄폐 충돌, 추적 끊김/복귀, 4명 중도 합류, 공동 탈출, 재시작·레벨 진행, 중복/지연/유실, 권한자 퇴장, 상태 일치와 10항목·14events/s 예산을 확인했다.
- 수정한 회귀 — 다음 라운드 snapshot이 전달되기 전의 이전 출구 위치가 즉시 탈출 처리되는 문제를 발견했다. 합류/재시작 2초 유예 중에는 소음·탈출·실패 판정을 보류하고 네 클라이언트의 새 라운드 탈출 비트가 모두 0임을 검사했다. 펄스 신호는 게임 전체 4/s로 합쳐 snapshot 송신 슬롯을 확보한다.
- 검증 미완료 — Unity 6000.1.9f1 SDK Validation과 Quest 두 대 시험은 아직 수행 전이다. 총괄이 공유한 공통 모듈 로비 왕복 term/낮은ID 무상태 이양 수정본으로 추가 회귀가 필요하다. 기존 Blender 아트/1.3.1-qa 검증은 신규 멀티플레이 검증과 구분한다.
- 다음 행동 — 공통 복구 수정본의 로비 재입장·낮은 ID late join 추가 회귀, 공식 Luau 컴파일, 아트 검증 복사본 SDK 검사.

진행 기록 방식은 ../README.md를 따른다.


### 봇 안내 최종 점검

새 EchoBotRelease 빌더만 수정해 대표 입구/첫 상태를 SOLO + BOT OR TWO PLAYERS, ENTER THE MARKED START AREA, FOLLOW YOUR ROLE AND BOT으로 갱신했다. 슬롯판에는 약1.5초 봇합류·구간역할교대·실제사람합류시교체를 표시한다. 기존 아트 소스는 유지했다. 봇 체커는 실제 양 플랫폼에서 신규 안내 전체와 구판 필수2인 문구 부재, CompanionStatus LegacyRuntime/depth shader/characterSize .42, 네 마커 초기 renderer=false 및 모든 종류 collider 0을 검사하도록 보완했다. 모킹9개 및 공식Luau 컴파일 통과, Unity는 슬롯 대기다.


### 봇판 최종 인계

최종 ZIP 추출9입력테스트·공식Luau 통과. SDK 메시지0/Export exit0. 양플랫폼 원문·2인·폰트/depth/atlas/.42/네마커 숨김·충돌0·양수크기·신규안내·아트hash 감사 PASS. Windows/Android native report 둘다 Succeeded/errors0/warnings0, 별도검사exit0. Exports/Echo-2.1.0-bot-qa/README.md 및 release-manifest/package-audit/companion-audit/platform-build-reports.json에 고정했다. 자기 Unity 모두 종료. 실Quest·외부업로드 미실행. 이전 SDK대기 기록은 이 최종결과로 대체한다.
