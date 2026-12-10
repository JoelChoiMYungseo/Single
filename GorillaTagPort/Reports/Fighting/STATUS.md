# Fighting Training 1.5.0-coop-qa

2026-12-10. **로컬 패키지 준비 완료 · release-ready**. 최신 협동 아트와 실제 2인 전투 규칙을 합친 ZIP의 필수 검증을 마쳤다. Quest 두 대의 실제 플레이·성능은 미검증이다. 외부 업로드는 총괄 담당이다.

## 최종 파일

- ZIP — C:/Users/USER/Single/GorillaTagPort/Exports/Fighting-1.5.0-coop-qa/FightingPort.zip
- 크기 — 599,043 bytes
- SHA256 — 7890dc1589a3a27101d9b52b18c43a83b248dc7d8f7f066f8fcdfe0581c84acf
- 실제 CUSTOM 소스 SHA256 — 0b6d9580d69ec68f72a5b96c11022e9c928d68d3dabca0cd7d38bc08bcd51242
- maxPlayers2, CUSTOM7, 단일 FightingPort 씬. Windows/Android 실제 UnityFS 번들을 포함한다.
- CoopArt SHA256 — d6dce3c6c5981f4255aaab250538272e462ef1d5fa30dac28a726b46a19ff050
- 최종 코드·아트 검사 씬 SHA256 — a71075dff579beb3f855643b600bc6f4bec3809439c068952c2fc684fdea0f03
- 기계 판정 — 출력 폴더 release-manifest.json의 releaseReady=true와 package-audit.json.

## 실제 협동 규칙

한 명이 예고된 고/중단을 양손으로 방어해 약점을 열면 파트너만 빠른 펀치로 카운터할 수 있다. 방어자 자신의 타격과 닫힌 약점 타격은 거절한다. 매 성공 뒤 두 역할을 바꾸고, 3연계타격마다 공동 체크포인트를 저장해 총3구간·9연계타격으로 클리어한다. 구간 수와 체력4는 이번 구현의 훈련 규칙으로 정했다.

양손을 앞으로 내미는 실제 전진 패링은 약점3초, 유지 방어는2.5초다. 고단은 SDK bodyPosition 기준 손 높이+.25~.8m, 중단은-.45~+.1m이며 두 손이 몸 앞1.05m 이내여야 한다. 타격은 SDK 손 궤적과 몸 이동을 분리해 속도1.5m/s 초과·14m/s 미만으로 판정한다. 실제 위치는 공식 Players에서 읽고 포즈 스트림을 별도로 보내지 않는다.

초록 구역으로 둘 다 참가한 뒤 더미2.6m 안으로 함께 접근하면 시작한다. 단독 입장은 파트너 대기/연습으로 표시하고 협동완료를 주지 않는다. 방어 실패/약점 시간초과는 공동체력을 깎는다. 두 사람 모두 보이는 READY/RETRY/REPLAY 판을 실제 손으로 쳐 구간진행·실패복구·재시작에 동의한다. 파트너 이탈·추적소실은 진행을 멈추고 현재 체크포인트에서 복구한다. 결과/체크포인트는 보존하고 동의를 새로 받는다. 하드웨어 버튼은 필요 없다.

## 소유 소스와 재생성

- Assets/Port/FightingCoop/FightingCoop.txt — 새 2인 협동 규칙.
- Assets/Editor/FightingCoop/FightingCoopRelease.cs — 공식 SDK6000.1.9f1 전용 직접 합성·2인 설정·아트 합류·내보내기·플랫폼별 보고서 캡처/재로드.
- Tools/FightingTraining/build_coop.ps1 — FightingCoopVerify/TempFightingCoopSDK 전용 빌드와 -InspectOnly native 감사.
- Tools/FightingTraining/check_coop_release.py — 정확 원문·ZIPCRC·양번들·객체·폰트·깊이 shader 및 native 보고서 감사.
- Tests/test_fighting_coop.py — 실제 두 독립 VM/SDK 손·몸 입력 시험. 정상 성공은 상태를 직접 주입하지 않는다.
- 아트 담당 — FightingTrainingArt.Apply 다음 FightingTrainingCoopArt.Apply. CoopDepthFont는 기존 GUI/Depth Text Shader를 사용한다. 공유 shader와 Net은 수정하지 않았다.

기존 FightingRun/FightingDuel의 PvP 및 FightingSolo 소스는 별도로 보존했다. 이번 ZIP은 독립 협동 소스만 직접 연결한다. 다른 게임·보류 캠페인·Git 커밋/푸시·외부 업로드는 이 작업에서 변경하지 않았다.

## 실행한 필수 검증

1. `python Tests/test_fighting_coop.py`와 최종 ZIP에서 추출한 실제 코드로 같은4테스트 — PASS. 9연계타격/3구간/역할교대/두 사람 필수기여/전진패링/닫힌약점·잘못된 역할 거절/실패와 양측손판 재시작/단독완료금지/손추적 중단/권한자 이탈·재접속/두 번째 체크포인트 복구를 확인했다. 지연·중복·행 순서변경을 실제 공통 Net으로 처리하고 rolling 1초 최대14 events를 검사했다. 근거 Coop/packaged-input-tests.log.
2. 공식 luau-compile.exe --null 최종 추출본 — exit0. 근거 Coop/packaged-luau-compile.log.
3. Unity6000.1.9f1 SDK Validation — no SDK validation messages. Windows/Android Export 및 프로세스 exit0. 근거 coop-sdk-export.log.
4. 최종 ZIP CRC·package.json·maxPlayers2·CUSTOM7·정확 원문·두 UnityFS 실제 파싱·필수 안내/시작링/더미/결과판·내장폰트·CoopDepthFont의 GUI/Depth Text Shader와 ZTest4(LEqual) — PASS. 근거 출력 package-audit.json.
5. 각 플랫폼 native-StandaloneWindows64.buildreport/native-Android.buildreport를 별도 Unity 실행에서 각각 재로드 — 둘 다 Succeeded(열거값1), errors0/warnings0. 출력 native-build-report-<platform>-observed.json 및 -reloaded.json, coop-native-report.log에 근거를 보존했다.
6. 최종 실제 빌더 저장씬 읽기 InspectRelease — PASS/exit0. 코드/아트 씬 해시 일치, 폰트/깊이/문구폭/정면/양수스케일/협동 초기문구/초기결과판 숨김/collider없는 안내 확인. Art/Final-20261210/manifest.json, logs/ReleaseArtFinal.log와4캡처. 동적 역할/기다림/체크포인트/손판과 기존 transform·collider 보존 검사는 Art/Final-20261209에 있다. 캡처는 에디터 시각 검증이다.

## Build Finished 표기 차이와 남은 확인

SDK 내보내기 로그의 Windows/Android Build Finished 줄은 각각 Failure로 표기됐다. 각 플랫폼 완료 경계에서 실제 LastBuild.buildreport를 따로 보관하고 별도 Unity 프로세스에서 플랫폼을 확인한 뒤 재로드한 결과는 각각 Succeeded(1)/errors0/warnings0다. 마지막 Android 보고서 하나로 두 플랫폼을 추정하지 않았다. 원본 보고서와 관측·재로드JSON, 두 번들의 파싱 결과를 함께 보존했다.

ADB devices에 연결된 Quest가 없다. 실제 두 기기의 CUSTOM 입장·손가림·체형별 방어높이·원격 손 갱신 지연·약점 시간/전투감각·양안 가독성·프레임 성능은 확인해야 한다. SDK 이벤트 송신자 인증 한계와 마지막 committed snapshot 뒤의 권한이양 rollback 가능성은 공통 Net 계약과 동일하다. 로컬 패키지 필수 검증은 모두 통과했으며 추가 확장 없이 총괄에 인계한다.
