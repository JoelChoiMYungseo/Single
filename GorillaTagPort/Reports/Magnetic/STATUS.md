# Magnetic Run 2인 협동판

2026-12-03. 사용자 최우선 정정으로 두 사람의 상호 기여가 필수인 독립 협동 맵을 구현한다. 이전 솔로1.3.2 작업과 2~4인 경쟁 소스는 보존하며 이번 릴리스에서 제외한다.

- 기준 기술은 실제 PortNet 및 CoopAdventure/Magnetic.txt의 미완성 다리 상태 모델이다. 캠페인 전체를 합치지 않고 Magnetic 전용 상태·체크포인트·튜토리얼로 독립시킨다.
- 루프는 A가 근안 청록 손판을 유지 → B가 실제 다리를 건너 노랑 손판 잠금 해제 → B가 반대 손판을 유지 → A가 건너 합류다. 3개 구간에서 먼저 고정할 플레이어를 1→2→1로 교대한다. 마지막에는 둘이 함께 출구에 도착해야 성공한다.
- 실패는 현재 다리의 직전 체크포인트로 복구한다. 반대편 잠금 성공 후에는 건너간 동료의 위치·성공을 보존한다. 한 명이면 파트너 대기이며 협동 완료 불가. 이탈 시 진행을 멈추고 복귀/교체 시 두 슬롯과 체크포인트를 복구한다.
- 소유 경로는 Assets/Port/MagneticCoop/, Assets/Editor/MagneticCoop/, Tools/MagneticCoop/, Tests/Magnetic/test_coop.py다. 공통 MultiplayerCommon과 기존 솔로/캠페인은 변경하지 않는다.
- 검증 프로젝트는 MagneticCoopVerify, 전용 TEMP는 TempMagneticCoopSDK. 버전2.0.0-coop-qa, 출력 Exports/Magnetic-2.0.0-coop-qa/MagneticPort.zip, maxPlayers=2다.
- 검증 계획은 실제 SDK 모양의 두 독립VM 입력으로 시작·3구간·역할교대·공동출구·재시작·낙하/손해제·파트너대기/복귀·권한이양·중복/지연/유실을 검사한다. 이후 공식Luau 컴파일, 최신 협동아트/폰트 합류, Unity6000.1.9f1 SDK, Windows/Android번들 및 BuildReport를 감사한다. Quest 두 대 실기기 검증은 별도다.
- 현재 실제2VM 입력 테스트5개 PASS. 아트 검증용 MagneticCoopBuilder.Build를 그래픽 담당에 인계했다. 아트합류·SDK·Export 검증 진행 중이며 release-ready가 아니다.

## 과거 작업 기록

# Magnetic Run 1.3.2-qa 独立판 작업

2026-11-27. 실제 배포1.3.1-qa maxPlayers=1을 기준으로 별도 단독판을 구현 중이다. 기존 멀티 MagneticRun.txt 및 보류된 CoopAdventure는 보존한다.

- 코드 소유는 Assets/Port/MagneticSolo/, Assets/Editor/MagneticSolo/, Tools/MagneticRun/build_solo.ps1 및 검사 도구, Tests/Magnetic/test_solo.py다.
- 검증은 MagneticSoloVerify와 TempMagneticSoloSDK에서 격리한다. 최종 대상 Exports/Magnetic-1.3.2-qa/MagneticPort.zip.
- 현재 단계는 시작/조작/클리어/재시작 전용 소스와 입력모킹 작성. 그래픽 담당에 최종 안내·폰트·표식 통합을 요청했다.
- SDK/Windows Android Export/Quest 검증 전이며 release-ready 상태가 아니다.

## 이전 멀티플레이 작업 기록

# Magnetic 멀티플레이 작업

2026-11-19. 게임별 구현·다중 클라이언트 모킹·Unity SDK 검증 완료. Quest 두 대 실기기 확인과 통합 시험 ZIP·배포는 총괄 단계에 남아 있다.

## 구현

- 경쟁형 2~4명. 초록 입구에서 참가한다. 2명 이상인 상태로 참가 대기 3초 후 명단을 잠그고 3초 카운트다운을 시작한다. 단계별 1번 / 1→2번 / 1→2→3번 게이트 사용 후 출구를 통과한다. 첫 3단계 완주자가 우승하며 나머지는 계속 주행한다. 180초 제한과 이탈 DNF, 결과 5초 후 입구 재시작을 지원한다.
- 양손 당김·밀기는 로컬 SDK setPlayerVelocity와 진동으로 즉시 반응한다. authority는 SDK Players의 최근 손 제스처·조준·16m 거리·순서·serial·쿨다운으로 게이트 사용을 검증하고 SDK 몸 위치로 출구를 판정한다. 위치를 별도로 전송하지 않는다.
- snapshot 키 1·11~14에 경기 세대·phase·타이머·우승자·참가자별 단계·게이트·결과·경과시간·serial·쿨다운을 포함한다. 수신 sparse map을 직접 검증하고 원자 적용한다. 중도입장은 관전하며 이탈·권한 변경·추적 끊김·프레임 정지·중복/지연 이벤트에 로그를 남긴다.
- net:signal은 사용하지 않는다. 로컬 이동과 진동은 snapshot을 기다리지 않으며 공통 진행·결과는 최대 5행의 원자 snapshot으로 반영한다. 4인 snapshot은 begin/commit 포함 7이벤트이므로 송신 슬롯·네트워크 지연을 포함한 진행 표시 지연은 Quest에서 확인해야 한다.

## 변경 파일

- Assets/Port/MagneticRun.txt — 전용 PortNet 경기와 로컬 이동. 기존 TrialCommon lifecycle 교체.
- Assets/Editor/MagneticPortBuilder.cs — AttachLuau trial=false.
- Tests/Magnetic/run_multiplayer.py, Tests/Magnetic/multiplayer.luau — 실제 공통 모듈을 사용하는 독립 클라이언트 환경 테스트.
- Tools/MagneticRun/MagneticMultiplayerVerify.cs, Tools/MagneticRun/run_unity.ps1 — 격리된 MagneticArtVerify에서 정상 ReadLuau·AttachLuau·패키저 Configure 경로와 SDK 검사. ValidateMultiplayer 실행 옵션 추가.
- PORTING_STRATEGY.md, PORT_LOG.md, 본 STATUS와 logs — 구현·검증·제약 기록.

## 공통 의존성과 필수 SDK 씬 반영

- 총괄의 Assets/Port/MultiplayerSources.json 단일 합성을 재사용한다. HandHit → build=1.4.0-mp-qa → MultiplayerCommon → MagneticRun이며 maxPlayers=4다. 모킹도 Tests/check_exports.py의 compose("Magnetic")를 사용한다.
- 공통 네트워크 소스·공용 빌더·패키저는 담당자가 통합한 것을 사용했다. Magnetic 담당이 공통 네트워크 코드를 수정하지 않았다.
- 기존 MagneticPort 씬의 MapDescriptor.CustomGamemode에 연결된 MagneticRun.asset 재동기화가 필요하다. 신규 씬 노드는 필요하지 않다. SDK 검증 복사본에서 최종 소스·통합 합성/패키저를 함께 갱신해 확인했다. 메인 씬과 TextAsset의 최종 일괄 동기화·시험 ZIP 생성은 총괄이 진행한다.
- Blender 모델·환경 아트와 1.3.1-qa 배포 파일을 비교 기준으로 사용했다. QA ZIP SHA256은 9b7efb5e6c3ef8b5f46d9805d0133dc9f5f1e315e8580ade82625002ca828dfd다.

## 실행 검증

1. `python GorillaTagPort/Tests/Magnetic/run_multiplayer.py` — PASS. 실제 최종 PortNet·통합 합성에서 독립 4클라이언트, 5번째 관전, 양손 당김/밀기·로컬 가속·순차 게이트·3단계 완주·우승자·중복/100~160ms 지연/역순 이벤트·추적 끊김/프레임 정지·이탈 DNF·권한 이양·재시작을 확인했다. 별도 2클라이언트 경기·snapshot transaction 유실 후 복구·로비 왕복 및 낮은 ID 신규 authority의 기존 경기/게이트 복구도 통과했다. 180초 타임아웃의 snapshot 수치 경계도 확인했다. Wire 폭 10 이하·문자열/boolean 없음·클라이언트당 20이벤트/s 이하를 검사했다.
2. `GorillaTagPort/Tools/MagneticRun/run_unity.ps1 -Action ValidateMultiplayer` — PASS. Unity 6000.1.9f1 Android 타깃에서 정상 통합 ReadLuau·AttachLuau·Configure 실행, SDK Validation 메시지 0개, CUSTOM·maxPlayers=4, 기존 9개 콜라이더 서명과 중력 -6/-3/-6 일치. Unity 프로세스 종료 코드 0. 최종 합성 스크립트 36,958자.
3. `Reports/Magnetic/logs/Luau-multiplayer.log` — 실행 소스와 manifest의 SHA256 및 전체 테스트 결과.
4. `Reports/Magnetic/logs/Unity-SDK-validation.log` — Unity SDK 검사 로그. 첫 시도의 SDK가 씬을 재로드한 뒤 probe가 파괴된 GameObject를 참조하던 문제는 root 재검색으로 수정했고 최종 검증은 통과했다.

## 남은 확인

- Quest 두 대 CUSTOM 실기기에서 양손 자력, 중력 구역, 출발/진행 표시 지연, 권한 이양과 재시작, 양안 UI 및 성능 확인.
- 총괄의 통합 시험 ZIP 생성·검사·배포. 본 작업에서 새 파일을 업로드하지 않았다. 현재 1.3.1-qa 배포 상태와 로컬 1.4.0-mp-qa 구현 상태를 구분한다.
- SDK onEvent는 인증된 sender 인자를 제공하지 않으므로 공통 권한 판정은 수정되지 않은 클라이언트의 방을 전제로 한다. authority 이탈 시 마지막 커밋 이후의 진행은 공통 계약에 따라 롤백될 수 있다.
- 기존 낮은 ID 무상태 인수 결함은 최초 테스트에서 재현했고 공통 담당 수정본으로 재검증해 PASS했다. 현재 게임별 코드 차단 항목은 없다.


## 2026-11-19 최초 참가 대기 복구 추가 회귀

- snapshot 참가자는 기존부터 숫자 playerID로 직렬화하고 SDK Players에서 다시 찾는다. 탈퇴한 SDK Player 참조를 snapshot에 보관하지 않는다.
- 공통 donation이 net.round>0을 요구하므로 첫 참가 승인 직후 net:newRound()를 호출하도록 MagneticRun.txt를 수정했다. 첫 경기 시작 전 1명 대기 상태도 복구 세대가 생긴다. 재시작은 기존 net:newRound()를 유지한다.
- 실제 공통 모듈 회귀를 재실행해 전체 PASS. 신규 2클라이언트에서 단독 참가자 대기 → 낮은 ID5 신규 권한 인수 → 최초 참가자10 유지 → 참가자10 퇴장 → 빈 대기 상태 수렴까지 확인했다. 기존 경기·재시작·DNF·숫자 ID 복구도 통과했다.
- 최종 소스로 Unity 6000.1.9f1 Android SDK 검증 재실행 PASS. 검증 메시지0·CUSTOM/maxPlayers4·9콜라이더·중력 -6/-3/-6 보존·종료0 확인. SDK 복사본 MagneticRun.txt와 메인 소스 SHA256 일치도 확인했다.

- 재개 확인 — 실제 PortNet 2VM의 성공/역할교대/공동출구/공동재시작/1인대기/해제·낙하·추적복구/파트너퇴장·복귀·교체/낮은ID권한인수/중복·유실·지연/잘못된 재시도 입력 거절을 통과했다. 도착원에 서 있을 때 자동재시작하지 않고, 둘이 원 밖으로 나왔다 다시 진입해야 한다.
