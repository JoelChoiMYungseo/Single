# Plunger Launch 2.0.0-coop-qa

2026-12-10. **로컬 패키지 준비 완료 · release-ready**. 두 사람이 역할을 나누는 독립 협동 맵이다. Quest 두 대 실기기 플레이는 미검증이며 업로드는 총괄 담당이다.

- ZIP은 `C:/Users/USER/Single/GorillaTagPort/Exports/Plunger-2.0.0-coop-qa/PlungerPort.zip`이다.
- 크기 220,155바이트, SHA-256 `5a192f7f75b4d4545edff66258ffb503e34ae1e443702b964de0d6324b8e83a9`다.
- maxPlayers=2, CUSTOM=7, Windows64·Android UnityFS 번들을 포함한다.
- 정확한 CUSTOM 원문 SHA-256은 `b66ed2609f10dd3c2c67d78a4c7dc25f494fb86e254e663f31447c50f8df3753`이다.

## 플레이 순서

두 사람 모두 CUSTOM으로 입장하여 초록 시작 구역에 들어간다. 화면의 P1/P2 번호를 확인한다. 첫 구간에서 P1은 파란 손 패드에 오른손을 25cm 이내로 대고 0.35초 이상 유지한다. P2는 표시된 주황 소켓을 오른손으로 조준해 1.4m/s 초과로 튕기고, 흡착 후 3초 안에 27cm 초과로 당겨 다음 초록 정박점으로 발사한다. 버튼 입력은 필요하지 않다.

발사자가 정박점에 도착해 DOCK OPEN이 표시될 때까지 파트너가 안전 패드를 유지한다. 그 뒤 유지자도 같은 정박점에 합류해야 공동 체크포인트가 완료된다. 소켓 0·2·4와 정박점 z18·34·51의 세 구간을 진행하며 구간마다 유지/발사 역할을 바꾼다. 한 명만으로는 공동 완료할 수 없다.

낙하, 비행 중 유지 해제나 손 추적 소실, 파트너 이탈은 마지막 공동 체크포인트로 복귀한다. 두 사람이 돌아온 뒤 각자의 번호가 적힌 보이는 패널을 손으로 쓸어 복구한다. 최종 클리어 후에도 두 사람이 패널을 확인해야 재시작한다. 한 사람이 대기하거나 확인한 상태는 공동 완료·재시작으로 처리되지 않는다.

## 검증 근거

1. `Tests/test_plunger_coop.py`의 독립 2VM 실제 손·몸 입력 7종과 최종 ZIP 추출 원문을 이용한 동일 7종이 통과했다. 세 구간·역할교대·양측 기여·공동 재시작, 잘못된 역할/단독 진행 차단, 유지 해제 실패와 양측 복구, 중복/역순/신호 유실/이전 라운드 지연 입력, 로비·호스트 이탈·재접속·체크포인트 보존, 낙하·추적 소실·해제 증거 만료와 이벤트 예산을 확인했다. 정상 성공 경로에는 게임 상태 주입을 사용하지 않았다. `packaged-two-vm-tests.txt`에 결과를 저장했다.
2. `PlungerCoop-packaged.luau`는 최종 package.json에서 추출한 정확한 코드다. 공식 `luau-compile.exe` exit 0을 `luau-compile.txt`에 기록했다.
3. Unity 6000.1.9f1의 전용 PlungerCoopVerify와 TempPlungerCoopSDK/ADB5074로 SDK Validation 메시지 0건, 양 플랫폼 내보내기와 프로세스 exit 0을 확인했다. 로그는 `Reports/Plunger/coop-sdk-export.log`다.
4. `package-audit.json`은 ZIP CRC, 정확 원문, 2인 CUSTOM 설정, 두 실제 번들의 필수 노드·기본 폰트·GUI/Depth Text Shader·.019 패널 라벨·소켓 콜라이더와 최종 아트 소스 해시를 확인한다. Windows의 직렬화 BuildTarget은 19, Android는 13이다. `source-art-sync.json`은 최종 원본과 검증 프로젝트의 코드·아트 파일 해시 일치를 증명한다.
5. SDK 콘솔에는 두 번 `Build Finished, Result: Failure.`가 출력된다. 각 플랫폼 빌드 직후 보존한 native BuildReport를 직접 읽은 결과는 모두 buildResult=1, totalErrors=0, totalWarnings=0이며 공개 API 판독도 Succeeded다. Windows native 명칭 Win64/Standalone은 공개 API StandaloneWindows64 및 실제 번들 BuildTarget19와 대조했다. 각 `native-*.buildreport`와 `build-report-*-completed-*.json` 및 감사 JSON에 이 차이를 보존했다.
6. 최신 아트는 실제 `PlungerCoopRelease.BuildScene`으로 검증한 `PlungerLaunchArt.Apply` → `PlungerCoopArt.Apply`다. 11개 눈높이 캡처, 폰트/깊이/패널 폭/.019/양수 scale/원래 콜라이더·Transform 보존 및 재실행 검증은 `Reports/Plunger/ArtCoop`에 있다. HUD offset은 (0,1.05,2.5)다.

## 재생성

기존 SDK 검증 프로젝트의 Assets/Packages/ProjectSettings를 전용 `PlungerCoopVerify`로 복사한 뒤 `Tools/PlungerLaunch/build_coop.ps1`을 실행한다. 이 스크립트가 협동 코드, 동결 아트와 생성 에셋을 동기화하고 `PlungerCoopRelease.BuildAndExport`를 호출한다. 이어서 `python GorillaTagPort/Tools/PlungerLaunch/check_coop_release.py GorillaTagPort/Exports/Plunger-2.0.0-coop-qa/PlungerPort.zip`으로 감사한다. `PLUNGER_COOP_SOURCE`를 추출된 luau 절대경로로 설정하면 최종 추출 코드를 같은 2VM 테스트로 검사할 수 있다.

초기 cold import가 무관한 공식 맵의 UV 처리에서 정체하여 해당 전용 실행을 중지하고, 종료된 같은 게임 검증 프로젝트의 Library 캐시를 재사용했다. 최종 SDK 내보내기는 정상 종료했다. cold import 로그는 `Reports/Plunger/Coop/cold-import-stalled.log`에 보존했다.

실제 Quest 두 대의 발사 감각, 네트워크 환경에서의 자세 판정 허용치, 양안 HUD 가독성과 프레임 성능은 후속 실기기 확인 항목이다. 기존 솔로·개인 경주 소스는 보존된 이전 작업이다.
