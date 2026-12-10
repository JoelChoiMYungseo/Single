# Survivor Arena 2.0.0-coop-qa

2026-12-10. **로컬 패키지 준비 완료**. maxPlayers=2인 역할 분담 협동 독립 맵이다. 외부 업로드와 두 Quest 실기기 플레이는 아직 실행하지 않았다.

- ZIP은 `C:\Users\USER\Single\GorillaTagPort\Exports\Survivor-2.0.0-coop-qa\SurvivorPort.zip`다.
- 크기는 1,556,159바이트, SHA-256은 `13807ae0c756668c8c3e4433769880c3e7a27ce5054399f16f0c7e73b9cca844`다.
- CUSTOM 원문 SHA-256은 `4dfc2813e8b976e03dd6a5263e2eac5c3024c52607f33f1956cb7f411ff0f539`다.
- 동결 아트 API SHA-256은 `f57314733744fb62ad6392810e44b8809d4b2661ed5d0b127b2b8e2abb74a6a7`다.
- Windows/Android 번들 및 package.json을 포함하고 CUSTOM=7, maxPlayers=2를 확인했다.

## 두 사람의 플레이 순서

1. 같은 CUSTOM 방에서 두 사람이 초록 입구 구역에 들어가 1초 머문다. 한 명만 있으면 파트너 대기로 유지되며 처치나 공동 완료를 인정하지 않는다.
2. GUARD는 초록 원 local(-3,0,10), 반경1.8m 안에서 양손을 몸통1.1m 안에 올리고 .35m 이상 벌린다. 3m 안의 적이 황금색으로 노출된다.
3. STRIKER는 노출 적에 접근해 오른손으로 휘두른다. 몸이 적2.5m 안에 있고 손 궤적이 적.8m 안을 .8m/s 이상으로 지나야 처치한다. 방어자의 노출 기여가 필수다.
4. 4/6/8 처치 웨이브를 완료한다. 결과 때 두 사람이 입구 호박색 패널을 각각 손으로 쓸면 다음 웨이브로 이동하며 방어/타격 역할이 교대된다.
5. 동료가 다운되면 초록 구조 표식2m 안에서 양손을 .4m 이내로 모아1.5초 유지한다. 전원 다운이나 제한시간 종료는 두 사람의 패널 승인으로 해당 웨이브를 재시도한다.
6. 파트너 이탈·손 추적 소실·권한 교체 때 전투를 멈춘다. 두 사람이 복귀해 초록 입구에1초 머물면 같은 웨이브 체크포인트에서 HP와 적을 초기화하고 다시 시작한다. 마지막 웨이브 뒤 두 사람의 패널 승인으로 첫 웨이브를 재플레이한다.

하드웨어 버튼은 필수가 아니다. 각자 HUD에 역할·현재 할 일·파트너 대기·구조·패널 승인을 표시한다.

## 검증 근거

- `package-audit.json`에서 ZIP CRC, 정확한 CUSTOM 원문, 두 플랫폼 UnityFS의 필수 객체·기본 폰트·깊이 재질·방어원·양면 구조 표식과 최신 HUD 배치를 확인했다. 동결 아트 파일 및 검증 복사본의 생성 에셋도 일치한다.
- 최종 ZIP에서 추출한 원문으로 실제 SDK 모양의 두 VM 손/몸 입력 테스트6개가 통과했다. 세 웨이브·역할 교대·양쪽 기여·구조·공동 재시작·이탈/로비 복귀·추적 복구·권한 교체·중복/지연을 검사했다. 성공 경로에 상태 직접 주입을 사용하지 않는다. 로그는 `Reports/Survivor/Duo/packaged-tests.log`다.
- 같은 추출본의 공식 Luau 컴파일은 종료코드0이다.
- 전용 SurvivorDuoVerify, 고유 TempSurvivorDuoSDK, Unity6000.1.9f1에서 SDK Validation 메시지0건 및 SDK 내보내기 종료0을 확인했다.
- SDK 로그의 두 `Build Finished, Result: Failure` 표기는 보존했다. 각 동기 빌드 직후 저장한 `build-report-windows.json`과 `build-report-android.json`은 각각 StandaloneWindows64/Android, Succeeded, 오류0·경고0이다. Windows 번들 691,710바이트와 Android 번들 852,484바이트를 별도로 실제 파싱했다.
- 아트 검증은 실제 PrepareScene 경로, 반복 Apply·콜라이더/패널 보존·ASCII3줄36자·1.8m 원·단일 Renderer 구조 표식·깊이 셰이더·눈높이9캡처를 통과했다. 캡처는 에디터 재현이다.

## 재생성

저장소 GorillaTagPort에서 `Tools/SurvivorArena/duo/build.ps1`을 실행한다. 기존 Survivor 전용 아트 검증 복사본을 바탕으로 C:/Users/USER/Single/SurvivorDuoVerify를 준비하며 새 협동 소스·동결 아트를 복사한다. SurvivorDuoRelease.PrepareScene()과 BuildAndExport()를 사용한다. 이어 `python Tools/SurvivorArena/duo/check_release.py Exports/Survivor-2.0.0-coop-qa/SurvivorPort.zip`으로 감사한다. 게임 코드와 아트의 소유 경로 및 상세 로그는 Reports/Survivor/STATUS.md와 ART_REVIEW.md에 있다.

기존 솔로1.3.2, 최대4인1.4 및 CoopAdventure 작업은 이 ZIP의 릴리스 대상에서 제외하고 보존한다. 두 Quest에서 손 판정·원격 갱신 지연·양안 가독성과 성능을 확인해야 한다. 실기기 완료로 표시하지 않았다.
