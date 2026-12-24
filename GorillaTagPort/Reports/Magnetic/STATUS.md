# Magnetic Run 2.1.0-bot-qa — FINAL

**로컬 패키지 준비 완료.** 한 사람+동료 봇 또는 실제 두 사람이 같은 역할분담 협동 루프를 수행한다. maxPlayers=2 유지. 실Quest 조작/두헤드셋은 미검증이다.

- ZIP C:\Users\USER\Single\GorillaTagPort\Exports\Magnetic-2.1.0-bot-qa\MagneticPort.zip
- 크기 168333 bytes
- SHA256 ead933d829ca4c02b7f89c6e8f6a140d6b765005c3607bf4ba955fe3006711d9
- CUSTOM 원문 SHA256 b3fca3cfa114d9ba7ee3c0676d4da2867687b5e5ba7ee093dec6a3a7f2df18d6
- Exports/Magnetic-2.1.0-bot-qa/README.md, package-audit.json, companion-marker-audit.json, release-manifest.json을 최종인계기준으로 사용한다.

## 통과 근거

1. 실제 최종ZIP 추출소스로 입력4테스트 PASS, 공식Luau exit0. 한사람의 SDK손몸 입력으로3구간 유지/통과/해제/반대유지/합류·역할교대·공동출구·사람입력replay. 정지인간완료금지·손추적소실·실제2인↔bot교체·권한이양/재접속 및 기존2인 정상/실패/유실회귀를 포함한다. packaged-input-tests.log/luau-compile.log.
2. 전용 MagneticBotVerify/TempMagneticBotSDK에서 최신helper와markers를 동기화해 SDK 메시지0, 3개실제gap/동적통과면, Windows/Android Export exit0.
3. Windows/Android SDK빌드반환직후 각각NativeReport캡처 후 새 에디터 재로드 exit0. 둘다Succeeded/errors0/warnings0, 실제ZIP두번들SHA256일치. SDK의 Build Finished Failure 로그표기는 보존하고 해당NativeReport를 판독했다.
4. 두UnityFS·정확원문·새버전·정원2/CUSTOM·3bridges·새대표튜토리얼/접촉marker·기존아트/내장depth폰트감사 PASS. 공용audit_companion_markers로4marker양수scale·초기hidden·collider0·실제 GUI/Depth Text Shader ZTest/ZWrite·atlas·font·characterSize.42를 직접확인했다.
5. 입구는 SOLO + BOT OR TWO PLAYERS, 약1.5초bot합류, 실제시작원/역할교대/사람합류시봇철수/사람입력replay안내로 신규전용빌더에서override한다. 공용아트/Net/helper는 수정하지않았다.

## 재생성 및 범위

Tools/MagneticBot/build_bot.ps1 -Action BuildAndExport 및 -Action InspectBuildReport, 이후 Tools/MagneticBot/finish_release.py. 감사실행 CWD는 C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/Resources. 소스/빌더/체커는 MagneticBot 전용경로다. 봇은 SDK Players/PortNet회원/권한/RPC송신자로 등록하지않으며 가상동료의 몸/손만 정상판정에 제공한다. 기존2.0.0 ZIP hash2757c089...는 변경없다. 외부업로드·Git은 총괄담당이다. 이 작업의 전용Unity는 모두 종료했다. 실Quest손감각·시야/성능·실제네트워크는 미검증이다.

## 이전 기록

# Magnetic Run 2.1.0-bot-qa — READY_REPORT

한 명의 실제 사람이 동료 봇과 기존 협동 판정을 시험하는 별도 소스/빌더를 준비했다. 기존2.0.0 협동ZIP은 보존한다. maxPlayers=2 유지. Unity SDK/Export는 총괄 실행슬롯 대기이며 새ZIP 준비완료 상태가 아니다.

- 새 소유 소스 Assets/Port/MagneticBot/{Sources.json,BotActions.txt,MagneticBotGame.txt}. 기존 BridgeRules를 재사용한다. CompanionCommon은 앞쪽에 합성하며 SDK Players/PortNet 회원·권한·RPC발신자는 실제사람만 포함한다.
- 1.5초 뒤 동료는 상대손판 유지·중앙 실제 다리 경로 이동·반대해제·반대손판 유지·합류를 수행한다. game phase/점수/완료를 직접 변경하지 않는다. 준비와 replay는 사람의 원 진입 뒤 봇이 동일 ready 판정을 응답한다. 3구간의 최초 고정 역할을 교대하여 사람도 양쪽 역할을 수행한다.
- 정지한 사람은 완료불가. 손추적 없을 때 봇 이동중지. 실제2인 입장 시 즉시 봇철수, 현재 반구간 체크포인트/입력래치 초기화. 1인으로 복귀하면 안전체크포인트와 봇을 제공한다.
- python Tests/Magnetic/test_bot.py — 4테스트 PASS. 실제한사람만 움직여 전구간·교대·공동출구·replay, 정지/추적소실, 실제2인↔봇 교체, 낮은ID권한이양/재접속 및 기존2인 정상/낙하/복구/지연·중복·유실 경로 회귀를 포함한다. 로그 Reports/Magnetic/Bot/input-tests.log.
- 공식 .codex/luau-runtime-check/luau-compile.exe의 Magnetic-2.1.0-bot.luau 컴파일 exit0.
- 빌더 Assets/Editor/MagneticBot/{MagneticBotBuilder,MagneticBotRelease}.cs. CompanionMarkers.Build(content)를 호출하고 기존 MagneticCoopArt를 재사용한다. Tools/MagneticBot/build_bot.ps1는 공용 CompanionCommon/CompanionMarkers를 전용 MagneticBotVerify로 복사하며 PrepareOnly 옵션에서는 Unity를 실행하지 않는다. TempMagneticBotSDK, 출력 Exports/Magnetic-2.1.0-bot-qa/MagneticPort.zip.
- Tools/MagneticBot/check_release.py는 새원문/2.1버전/maxPlayers2와 동료몸통·양손·status/충돌없음·depth font를 기존두번들감사에 추가한다. 아직 실제2.1 ZIP에 적용하지 않았다.
- 남은 작업은 총괄슬롯 수신 후 실제Unity컴파일/SDK/Export, ZIP추출소스 재검사·두NativeReport·봇객체/폰트/아트감사 및 최종manifest 작성이다. 실제Quest는 미검증이다. 공용helper와Net·다른게임소스는 수정하지 않았다.

## 이전 협동판 기록

# Magnetic Run 2.0.0-coop-qa

2026-12-10. **로컬 패키지 준비 완료 / release-ready**. 두 사람의 역할분담이 필수인 독립 협동 맵이다. Quest 두 대 실기기 플레이는 미검증이며 외부 업로드는 총괄 담당이다.

## 최종 인계

- ZIP — C:/Users/USER/Single/GorillaTagPort/Exports/Magnetic-2.0.0-coop-qa/MagneticPort.zip
- 크기 — 161,971 bytes
- SHA256 — 2757c089de2e87315d475abc7e6ceed335cf822913e91f42c297f6fdea82b21a
- CUSTOM 원문 SHA256 — 54bf036c617805418767a996ec28d7eaaf6e4f956be07ee52aa8d28486a26802
- maxPlayers=2, CUSTOM=7, Windows/Android 번들 및 package.json.
- 최종 아트 — ART_HANDOFF.json be3a9a35b8621ed71a6c0079cd4ee8e9b462db89c74c072e4352edf04233df07. 인계49파일과 코드 빌더·게임/공통 룰의 원본/검증 복사본 해시를 build-inputs.json에 기록했다.
- Exports/Magnetic-2.0.0-coop-qa/README.md, package-audit.json, release-manifest.json을 최종 기준으로 사용한다.

## 게임 동작

두 명이 색 원에 진입해 함께 시작한다. A가 청록 손판을 유지하는 동안 B가 실제 열린 다리를 건너 노랑 잠금을 푼다. B가 반대편 손판을 유지하면 A가 건너 합류한다. 3구간의 최초 고정 역할은 슬롯1→2→1이며 두 사람 모두 고정·통과를 수행한다. 마지막에는 둘이 출구에 도착해야 공동 성공한다. 재시작은 둘이 초록 원 밖으로 나왔다 다시 진입한다. 개인 순위나 PvP 판정이 없다.

손판은 손0.65m/몸1.8m 이내, 최초 고정0.6초/반대 잠금0.4초/반대 고정0.6초, 해제 유예0.45초다. 실패는 직전 반구간으로 복구하고 잠금 성공 뒤에는 건너간 동료의 위치·성공을 보존한다. 한 명일 때 파트너 대기이며 협동 완료가 불가하다. 이탈·재접속·교체/권한 이양은 숫자 슬롯ID와 원자 snapshot으로 복구한다.

## 완료 근거

1. 최종 ZIP의 package.json에서 추출한 실제 원문으로 독립2VM 손/몸 입력 테스트5개 PASS. 세 구간 역할교대·상호기여 필수·공동출구/공동재시작·1인완료금지·낙하/유지해제/손추적·반구간복구·파트너이탈/복귀/교체·낮은ID권한 인수·중복/지연/유실·잘못된 재시도 거절을 검증했다. packaged-2vm-tests.log.
2. 같은 최종 추출 원문의 공식 luau-compile.exe 종료0. luau-compile.log.
3. Unity6000.1.9f1 SDK Validation 메시지0, 세 다리의 실제 닫힌 gap/열린 collider, 반복 Art.Apply의 collider 보존과 공식 Windows/Android Export 종료0. Reports/Magnetic/Coop/Unity-BuildAndExport.log.
4. 두 Native BuildReport 원본을 SDK의 각 BuildAssetBundles 반환 직후 각각 캡처하고 별도 새 에디터에서 재로드해 PASS. Windows StandaloneWindows64 및 Android 각각 Succeeded(1), errors0/warnings0, 보고서의 bundleSHA256이 ZIP 해당 번들과 정확히 일치한다. Unity-InspectBuildReport.log 및 Windows.buildreport/Android.buildreport와 두 JSON.
5. SDK 로그에는 두 플랫폼 모두 Build Finished, Result: Failure 표기가 남아 있다. 판독 대상은 해당 SDK 호출이 반환한 뒤의 실제 저장 Native BuildReport와 그 새 에디터 재판독이며, 두 플랫폼 모두 성공이다. 이 차이를 숨기지 않고 원본 로그/보고서를 보존했다.
6. 두 UnityFS 번들을 실제 파싱해 CUSTOM 원문·2인 설정·필수 마커/상태halo/다리 Mesh와 Collider·LegacyRuntime 내장폰트 참조·DuoDepthText 재질을 확인했다. ZIP CRC와 exact source 모두 PASS. package-audit.json.
7. 아트 담당의 실제 빌더/반복Apply/3개 바닥틈/3x36폭/10장 시야·상태·깊이 캡처 PASS. GUI/Depth Text Shader로 뒤 글자 비침을 수정했고 가림 픽셀6161→0을 확인했다. Reports/Magnetic/DuoArt/Unity-ArtReview.log, ART_HANDOFF.json, media. 캡처는 에디터 재현이다.

## 소유 파일과 재생성

- Assets/Port/MagneticCoop/BridgeRules.txt, MagneticCoop.txt, Sources.json.
- Assets/Editor/MagneticCoop/MagneticCoopBuilder.cs, MagneticCoopRelease.cs.
- Tools/MagneticCoop/build_coop.ps1, record_inputs.py, check_release.py, finish_release.py.
- Tests/Magnetic/test_coop.py. 원본이나 최종ZIP 추출원문을 환경변수 MAGNETIC_COOP_SOURCE로 지정해 같은 입력 검증을 한다.
- 아트 API는 Assets/Editor/MagneticCoopArt.cs의 MagneticCoopArt.Apply(content), 자산은 Assets/Port/MagneticRun/DuoArt다.
- 전용 MagneticCoopVerify 및 TempMagneticCoopSDK를 사용한다. 정확한 명령은 최종Exports README에 있다. UnityPy의 기본 Font/Material 자원 판독을 위해 check_release.py/finish_release.py의 CWD는 Unity6000.1.9f1/Editor/Data/Resources로 지정한다.

## 제한과 완료 범위

Quest 두 대의 실제 손 접촉 감각·양안 시야·네트워크 지연·프레임 성능·플레이 시간은 미검증이다. 로컬 필수 검증과 ZIP 준비는 완료했다. SDK onEvent는 인증된 sender 인자를 제공하지 않아 수정되지 않은 클라이언트 방을 전제로 하며 권한 변경 때 마지막 커밋 뒤 진행은 롤백될 수 있다. 기존 솔로/경쟁/보류 캠페인 작업과 공통Net·다른게임 파일은 이번 작업에서 변경하지 않았다. mod.io 업로드 및 Git 커밋/푸시는 수행하지 않았다.

## 중단·복구 기록

초기 자체 릴리스 검사기의 BuildReport 숫자형 불일치를 수정했다. 최초 전체자산 import 중 시스템 중단 로그를 보존하고, 동일 pinned Magnetic 검증 프로젝트의 완료 cache를 전용 복사본에서 읽기 재사용해 복구했다. 최종 수행에서 모두 통과했다. 이전 기록은 아래에 보존한다.

## 이전 작업 기록

# Magnetic Run 2인 협동판 — 2026-12-09 재개

저장된 협동 소스와 실제2VM 테스트5개를 재실행해 PASS했다. 최초 SDK 실행은 전용 새 Library import 후 릴리스 검증기의 BuildReport.totalErrors/Warnings 형식(int)과 필드(uint) 불일치로 중단했다. 코드 소유 필드를 int로 고쳐 재실행 중이다. 게임 규칙·2VM 정상경로는 통과 상태다.

최종 협동 아트는 그래픽 담당이 실제 마커 빌더/반복Apply/3개 gap/내장 폰트/3x36폭/8장 시야 캡처를 통과했다. 반대면 글자 투과 문제를 발견해 공식 GUI/Depth Text Shader 기반 텍스트 재질로 보완한 최종 pixel 검증 중이다. 최종 아트 hash 확정 후 정확한 복사본으로 Export하며 이전 임시 결과를 완료판으로 인계하지 않는다.

Windows/Android의 SDK BuildAssetBundles 반환 직후 각각 native BuildReport를 캡처하고, 별도 새 에디터에서 저장된 report를 다시 판독하도록 릴리스 검사기를 보완했다. 각 report의 bundle SHA256과 ZIP 실제 번들 hash를 대조한다. 아직 최종 ZIP/감사json이 없으므로 **release-ready 아님**. Quest 두 대는 미검증이다.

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
