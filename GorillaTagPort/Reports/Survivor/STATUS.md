# Survivor Arena · 2인 역할 협동판

2026-12-10. **로컬 패키지 준비 완료**. 버전2.0.0-coop-qa, maxPlayers=2, CUSTOM=7. 최종 동결 아트와 실제 빌더를 합쳐 SDK/Windows/Android 내보내기, 최종 ZIP 원문 기반2VM 테스트 및 패키지 감사를 마쳤다. 두 Quest 실기기와 외부 업로드는 미실행이다.

## 최종 산출물

- ZIP — C:/Users/USER/Single/GorillaTagPort/Exports/Survivor-2.0.0-coop-qa/SurvivorPort.zip
- 크기 — 1,556,159바이트.
- SHA-256 — 13807ae0c756668c8c3e4433769880c3e7a27ce5054399f16f0c7e73b9cca844
- CUSTOM 원문 SHA-256 — 4dfc2813e8b976e03dd6a5263e2eac5c3024c52607f33f1956cb7f411ff0f539
- 아트 API SHA-256 — F57314733744FB62AD6392810E44B8809D4B2661ED5D0B127B2B8E2ABB74A6A7
- 양면 구조 메시 에셋 SHA-256 — 9C0B26DCF7034A16EABD52B5CDB31F9ACDF8ECFD8884BF118367E826ED08E1CA
- 같은 출력 폴더에 README.md, package-audit.json, release-manifest.json과 플랫폼별 build-report-windows.json/build-report-android.json을 저장했다.

## 실제 협동 동작

두 사람 모두 초록 입구에1초 머물러 시작한다. GUARD는 반경1.8m 방어원(-3,0,10)에서 양손을 몸통1.1m 이내, 몸통y-.25 이상, 손간격.35m 이상으로 유지해3m 내 적을 노출시킨다. STRIKER는 몸2.5m 이내에서 오른손 궤적이 노출된 적.8m 안을 .8m/s 이상으로 지나도록 휘두른다. 방어 기여 없이 타격만으로 처치할 수 없다.

공동4/6/8 처치 웨이브마다 두 사람의 패널 쓸기 승인으로 진행하고 역할을 교대한다. 다운된 동료2m 내에서 양손을 .4m 안으로 모아1.5초 유지하면 구조한다. 전원 다운/시간 만료는 두 사람의 패널 승인으로 해당 웨이브를 재시작한다. 마지막 승리 뒤 양쪽 승인으로 첫 웨이브부터 재플레이한다.

한 명이면 파트너 대기이며 공동 진행을 인정하지 않는다. 이탈·추적 소실·권한 교체 때 멈추고 두 사람이 초록 입구로 돌아오면 같은 웨이브 체크포인트에서 HP/적을 초기화한다. 숫자ID만 직렬화하고 공통 PortNet의 원자 복구/중복·지연 세대 검사를 재사용했다. 하드웨어 버튼은 필수가 아니다.

## 소유 파일과 재생성

- Assets/Port/SurvivorDuo/SurvivorDuo.txt — 권한 상태·역할·노출/휘두르기·구조·체크포인트·공동 패널·HUD·진단.
- Assets/Editor/SurvivorDuo/SurvivorDuoRelease.cs — 실제 PrepareScene/BuildAndExport, 전용 합성·MapDescriptor·2명 설정, 각 플랫폼 BuildReport 기록.
- Tools/SurvivorArena/duo/{build.ps1,compose.py,check_release.py,README.md} 및 Tests/test_survivor_duo.py.
- 그래픽 담당 소유 SurvivorDuoArt.Apply와 생성 DuoArt를 사용한다. root SurvivorDuoGuides, 단일 Renderer의 SurvivorRescue_1/2, 방어원·역할/구조 안내·기본 폰트·깊이 재질을 포함한다.
- 전용 C:/Users/USER/Single/SurvivorDuoVerify, TempSurvivorDuoSDK. 기존 Assets/Scenes/SurvivorPort.unity에 같은 PrepareScene을 적용한다.
- 저장소 GorillaTagPort에서 Tools/SurvivorArena/duo/build.ps1 실행 뒤 python Tools/SurvivorArena/duo/check_release.py Exports/Survivor-2.0.0-coop-qa/SurvivorPort.zip으로 감사한다.

기존 솔로1.3.2 작업과1.4 최대4인 구현·캠페인은 보존하며 이번 ZIP에 포함하지 않는다. 이전 멀티/솔로 기록은 MULTIPLAYER-STATUS-20261119.md와 SOLO-STATUS-20261127.md에 있다. 공통 Net·다른 게임 소스는 이 작업에서 변경하지 않았다.

## 완료 근거

1. 최종 ZIP 추출 코드로 실제2VM 손/몸 입력 테스트6개 PASS. 세 웨이브/역할교대/양쪽 기여/구조/공동 재시작/솔로 진행 차단/노출 전 타격 거절/손 추적 복구/필수 객체/로비 왕복/파트너 이탈 및 재접속/권한 이양/중복·지연과 이벤트 예산을 확인했다. 정상 성공에 상태 직접 주입을 사용하지 않았다. Reports/Survivor/Duo/packaged-tests.log.
2. 동일 추출 원문의 공식 luau-compile.exe 종료0. Reports/Survivor/Duo/{packaged.luau,luau-compile.log}.
3. Unity6000.1.9f1의 실제 PrepareScene → SDK Validation 메시지0건 → 양 플랫폼 내보내기 종료0. Reports/Survivor/Duo/sdk-export.log.
4. SDK 로그에는 두 Build Finished, Result: Failure 표기가 있다. 각 동기 BuildAssetBundles 호출 직후 저장한 플랫폼별 BuildReport는 StandaloneWindows64/Android 모두 Succeeded, 오류0·경고0이다. 최종 두 JSON은 같은 최종 ZIP 빌드에 대응한다. 옛 Android-only native-build-report.json은 이전 ZIP의 자료여서 최종 출력에서 제거했다.
5. package-audit.json — CRC, 정확한 원문과2명 CUSTOM, 양 플랫폼 UnityFS 실제 파싱, Enemy_1..8/방어원/구조표식/튜토리얼/상태판/패널/기본 폰트, DepthFont의 GUI/Depth Text Shader/직렬화 ZTest4·ZWrite0을 확인했다. 각 구조 표식은 단일 Renderer이며1632vertex/816tri의 직각 양면 메시다. 동결 아트 hash 및 원본/복사본 생성 에셋 바이트 일치를 확인했다.
6. 실제 PrepareScene 경로의 그래픽 검증은 반복 Apply·콜라이더/패널 보존·반경1.8·양수scale·ASCII3줄36자·구조표식·깊이 셰이더와 눈높이9캡처를 통과했다. Reports/Survivor/Duo/Art/{unity-art.log,source-hashes.json,verified-inputs.json,media/}, ART_REVIEW.md.

## 수정 경과와 남은 제약

솔로 템플릿의 아카이브 wrapper가 협동 빌더에 복사된 것을 발견해 실제 BuildAndExport 경로로 고쳤다. 첫 패키지 감사의 DepthFont 재질명 오해와 MeshFilter의 내장 기본 메시 참조/저장 이름 차이는 감사 코드를 실제 객체 참조 기반으로 수정했다. 런타임의 새로운 기획이나 공유 SDK 수정은 하지 않았다. 최종 동결 구조 표식이 이전 ZIP과 달라 재내보내기했다.

두 Quest에서 실제 손 판정·원격 갱신 지연·양안 가독성과 성능은 확인해야 한다. 권한 교체는 마지막 완전 스냅샷에서 복구한다. 실기기 완료나 외부 업로드 완료로 표시하지 않는다. 사용자 승인된 총괄 보고에는 이 로컬 준비 완료 범위와 제한을 함께 전달한다.
