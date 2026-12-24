# Echo Escape 2.1.0-bot-qa

로컬 패키지 준비 완료. maxPlayers=2, CUSTOM=7. 기존 2.0.0 ZIP을 보존한 새 버전이다. 실제 한 사람 입장 약1.5초 후 동료 봇이 합류하며 실제 두 번째 사람이 들어오면 봇을 철수시키고 체크포인트부터 두 사람이 재개한다.

- ZIP `C:\Users\USER\Single\GorillaTagPort\Exports\Echo-2.1.0-bot-qa\EchoPort.zip`
- 크기 456,802바이트
- SHA256 `5be4c05e4d9815f5ba3311389bc906221cf406f026fc6d2b5060d43af6071652`
- 포함 원문 SHA256 `17fad85a15d51e180c9380ac8664db1996dd7ee751cc3173329dba9b370b2457`

## 플레이

표시된 시작 구역에 들어간다. 사람이 Caller인 1/3구간에는 청록 원에서 오른손을 반복해서 휘둘러 Runner 봇의 경로와 안전장치를 드러낸다. 사람이 Runner인 2구간에는 Caller 봇의 펄스 동안 이동해 호박색 안전장치를 손으로 누른다. 봇은 기존 펄스·접촉 판정을 통과하며 사람의 기여가 필요하다. 마지막에는 사람이 청록 출구로 이동하면 봇이 합류한다. 완료/실패/복구 패널은 사람이 손으로 접촉해야 봇도 자기 동의판에 응답한다. 하드웨어 필수 버튼은 없다. 추적 소실 중에는 대기하며 실제 사람↔봇 교체 시 현재 구간과 손 샘플을 초기화한다.

## 검증

Unity6000.1.9f1 SDK 메시지0, Windows/Android Export exit0. check_bot_release.py에서 정확한 포함 원문/2.1.0 버전/정원2/CUSTOM/기존 객체·아트hash/신규 안내와 폰트·깊이 재질을 감사했다. root audit_companion_markers.py에서 두 플랫폼의 네 마커 초기 숨김·콜라이더0·양수 크기·실제 글꼴/깊이 ZTest/atlas·CompanionStatus characterSize .42를 확인했다. package-audit.json과 companion-audit.json에 기록했다.

ZIP 추출 EchoBot-packaged.luau를 ECHO_BOT_SOURCE로 지정해 실제 한 사람 SDK 손몸 입력의 모든 구간/양쪽 역할/출구/replay, 정지/추적소실, 실제2인↔봇 교체와 기존2인 네트워크 회귀 9개 테스트를 통과했다. 추출 원문의 공식 Luau compile도 exit0이다. 근거는 Reports/Echo/bot-packaged-tests.log와 bot-packaged-compile.log다. 대표 entry.png에서 새 안내가 판 안에 표시됨을 확인했다.

Windows/Android 실제 native BuildReport는 각각 Succeeded, 오류0·경고0이다. SDK 로그의 Build Finished Failure 문자열(Windows1029행/Android1440행)과 함께 보존했다. 실제 각 BuildAssetBundles 반환 직후 GetLatestReport summary를 windows-build-report.json/android-build-report.json에 저장했고, 별도 InspectBuildReport 실행으로 platform-build-reports.json 집계와 마지막 native 보고서를 확인해 exit0으로 종료했다. 두 번들의 실제 내용 감사도 통과했다.

## 재생성

전용 프로젝트 EchoDuoVerify 및 TempEchoDuoSDK를 재사용한다. `Tools/EchoEscape/build_bot.ps1`은 최신 두 companion 공통파일을 복사하고 기존아트→맵객체→협동아트→CompanionMarkers.Build 순서로 생성한다. `Tools/EchoEscape/check_bot_release.py`와 `Tools/QA/audit_companion_markers.py`가 최종 ZIP을 검사한다. `Tests/Echo/test_bot.py`는 ECHO_BOT_SOURCE 환경변수로 추출 원문을 실행할 수 있다. 공통 Net/다른게임/아트 원본은 이번 작업에서 수정하지 않았다.

## 남은 확인

Quest 실제 손 추적·양안 가독성·성능과 두 기기 네트워크는 미검증이다. 로컬 봇 시험은 실기기2대 시험을 대체하지 않는다. 외부 업로드와 Git은 총괄 담당이다. 권한 이양은 마지막 커밋 스냅샷 기준 복구이며 SDK 이벤트 송신자 인증 정보는 제공되지 않는다.
