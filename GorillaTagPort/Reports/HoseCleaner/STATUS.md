# Hose Cleaner 1.5.0-coop-qa

2026-12-10. **로컬 패키지 준비 완료 / release-ready**. 두 사람의 펌프 유지와 파트너 분사·세척이 함께 있어야 진행하는 독립 협동 맵이다. maxPlayers=2. Quest 두 대 실기기 플레이는 미검증이며 업로드는 총괄 담당이다.

## 최종 인계

- ZIP 절대 경로는 `C:\Users\USER\Single\GorillaTagPort\Exports\HoseCleaner-1.5.0-coop-qa\HoseCleanerPort.zip`다.
- 252,798바이트, SHA-256 `e3403640854731651b281782fc6228206ed3db5595743cf76dcef28f4c2a7afc`.
- CUSTOM 소스 SHA-256 `1d298cd1de8819f5b1c9120440fcd299c4bd99c831c5351cdd4ba83cf73067f3`.
- Exports/HoseCleaner-1.5.0-coop-qa/README.md, package-audit.json, release-manifest.json, native-platform-reports.json에 전체 근거와 해시가 있다.

## 구현과 소유 파일

- Assets/Port/HoseCleanerCoop/HoseCleanerCoop.txt는 숫자ID 두 슬롯, 두 준비 동의, 파트너의 실제 펌프 접촉과 분사의 동시 유효성, 판마다 역할 교대, 공유 물/압력·오염, 5판+두 출구 공동 완료, 두 결과패널 다음/재플레이를 관리한다.
- 낙하는 약1초 뒤 현재 판 체크포인트로 복구한다. 이전 판은 유지하며 파트너 이탈 시 일시정지, 복귀/교체 시 현재 판을 초기화한다. 빈 roster 틱 없이 파트너가 교체돼도 새 진행세대와 체크포인트로 복구한다. 입력의 round/SDK 손 추적/역할/거리/조준을 검사하고 중복·지연은 PortNet을 재사용한다. 공통Net은 수정하지 않았다.
- Assets/Editor/HoseCleanerCoop/HoseCleanerCoopBuilder.cs와 HoseCleanerCoopRelease.cs, Tools/HoseCleaner/build_coop.ps1/check_coop_release.py, Tests/test_hose_coop.py가 전용 소스다. 검증은 C:/Users/USER/Single/HoseCleanerCoopVerify와 고유 TempHoseCleanerCoopSDK/company/product를 사용한다.
- 그래픽 확정 Apply578212dc.../builderb3a01673.../HoseDepthText6bf2b8a4... 및 shader94f195ae...를 동기화했다. 실제 GUI/Depth Text Shader와 LegacyRuntime.ttf, 5개 후반 HUD/펌프/두 결과판을 양 번들에서 확인했다. 아트의 marker/collider 보존·45조준ray·파트너시야·보행·실글자bounds·9캡처 검증은 ArtReview20261203과 ART_REVIEW.md에 있다.
- 기존 1.3.2 Solo와 2~4인 동시세척, CoopAdventure 소스는 별도 보존했다. 이번 ZIP에는 새2인 규칙만 합성한다. Git/외부업로드는 수행하지 않았다.

## 최종 실행 근거

1. python Tests/test_hose_coop.py — 실제2VM 손·몸 입력 5테스트 PASS. 정상15판/3단계·두 패널 재시작, 펌프 필수·추적 중단·역할교대, 단독 대기·후발·파트너 복귀/교체/권한 이전, 낙하·누락 객체·긴 프레임·중복/지연/유실을 확인한다. 정상 성공 경로에 상태 강제완료를 쓰지 않는다.
2. 최종 ZIP 추출본을 HOSE_COOP_TEST_SOURCE로 동일5테스트 PASS. final-packaged-input-tests.log. 공식 luau-compile.exe로 같은 추출본 exit0. final-luau-compile.log.
3. 최신 아트 전용 SDK Export — Unity6000.1.9f1, SDK Validation 메시지0, Windows/Android ZIP 생성, exit0. coop-BuildAndExport-1.5.0.log.
4. check_coop_release.py — CRC·정확CUSTOM원문·2인·필수동적객체/폰트/깊이재질·승인아트hash·플랫폼별 topology와 실제 양 UnityFS 파싱 PASS. final-package-audit.log와 package-audit.json.
5. SDK 요약은 두 플랫폼에 Failure 문자열을 남기지만 실제 native Android는 Succeeded(1)/오류경고0이고127277B ZIP 번들과 일치한다. 독립 Windows native incremental 검증은 Succeeded(1)/오류경고0, payload114450B SHA45bb9e68...가 ZIP Windows와 동일하다. Windows native 파일 목록은 캐시된 payload로 manifest만 나열하므로 실제파일·C#검증JSON·ZIP SHA를 함께 검증했다. native-platform-reports.json에 두 원본 보고서 hash와 정확한 판독범위를 기록했다.

## 남은 확인

Quest 두 대의 실제 CUSTOM 입장·펌프/분사 손감각·파트너 양안시야·성능은 미검증이다. 원본 SDK의 클라이언트 이벤트에는 인증된 sender 인자가 없어 수정되지 않은 협동 클라이언트를 전제로 한다. 권한 이전은 마지막 커밋 및 현재 판 체크포인트에서 복구한다. 현재 로컬 필수 검사 차단은 없다. 다음 행동은 총괄의 업로드·실기기 시험이다.
