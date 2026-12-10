# Echo Escape 2.0.0-duo-qa

2026-12-10. 로컬 패키지 준비 완료. 두 사람이 서로 다른 역할을 맡는 독립 협동 맵이며 maxPlayers=2, CUSTOM=7이다. 외부 업로드는 총괄 담당이다. Quest 두 대 실기기 플레이는 미검증이다.

- ZIP은 `C:\Users\USER\Single\GorillaTagPort\Exports\Echo-2.0.0-duo-qa\EchoPort.zip`다.
- 크기는 450,852바이트다.
- ZIP SHA-256은 `1ca72ae8a97e8cf2ab75186343dca9effd814b8c655fbc75a4f7011c4ebcc72d`다.
- 포함 Luau SHA-256은 `c2a9a4c5aa9c0df6abcb5893176940372a0018aa9ce1e9435eb2dd5872925fa7`다.
- 정확한 원문·두 플랫폼 데이터·폰트·깊이 재질·필수 객체와 입력 아트 해시는 `package-audit.json`, 최종 판정과 제한은 `release-manifest.json`에 있다.

## 플레이 순서

1. 두 사람이 같은 방에서 CUSTOM으로 EchoPort에 들어간다. 상태판에서 자기 슬롯과 역할을 확인하고 함께 초록 시작 구역에 들어간다. 한 명이면 파트너 대기 상태이며 협동 진행/완료가 발생하지 않는다.
2. Caller는 청록 호출 원 안에서 오른손을 휘둘러 4초 동안 숨은 엄폐와 안전장치를 드러낸다. 반복 펄스로 Runner의 이동 시간을 확보한다. 빠른 이동과 펄스는 추적자를 유인한다.
3. Runner는 호박색 안전장치에 접근해 손으로 접촉한다. Caller의 유효 펄스가 있어야 작동하며 Caller가 대신 누를 수 없다. 첫 구간 Caller는 슬롯1, 둘째는 슬롯2, 셋째는 슬롯1이다.
4. 안전장치 완료마다 체크포인트를 저장하고 역할을 바꾼다. 세 장치를 완료한 뒤 두 사람 모두 청록 출구에 도착해야 공동 성공한다. 추적자의 몸을 피해서 이동한다.
5. 잡힘·맵 이탈·구간 시간 초과는 공동 실패다. 파트너 이탈이나 손 추적 소실은 진행을 보류한다. 파트너와 추적을 복구한 뒤 둘 다 자기 슬롯의 보이는 RESUME 패널을 손으로 누르거나 초록 시작 구역으로 돌아가 현재 구간을 재개한다. 완료 후에는 둘 다 REPLAY 패널을 눌러 처음부터 시작한다. 하드웨어 버튼은 필요하지 않다.

## 재생성과 검증

저장소는 `C:/Users/USER/Single/GorillaTagPort`, 전용 프로젝트는 `C:/Users/USER/Single/EchoDuoVerify`, 임시 폴더는 `EchoDuoVerify/TempEchoDuoSDK`다.

```powershell
& Tools/EchoEscape/build_duo.ps1
python Tools/EchoEscape/check_duo_release.py Exports/Echo-2.0.0-duo-qa/EchoPort.zip
$env:ECHO_DUO_SOURCE = 'C:/Users/USER/Single/GorillaTagPort/Exports/Echo-2.0.0-duo-qa/EchoDuo-packaged.luau'
python Tests/Echo/test_duo.py
Remove-Item Env:ECHO_DUO_SOURCE
& Tools/EchoEscape/build_duo.ps1 -Action InspectBuildReport
```

빌더는 기존 EchoPort 씬에서 EchoEscapeArt.Apply → EchoDuoRelease.BuildInteractions → EchoDuoArt.Apply 순서로 생성한다. HandHit + 버전 지정 + MultiplayerCommon + EchoDuo를 하나의 SDK 스크립트로 직접 연결한다. 기존 솔로·이전 멀티·캠페인 소스는 이번 패키지에 합성하지 않는다.

- 최종 ZIP 추출 소스를 실제 독립 VM 두 개에서 실행한 8테스트가 통과했다. 역할별 손/몸 입력·세 구간·교대·동반 출구·두 사람 재플레이·단독 완료 불가·잘못된 역할/무펄스 거절·공동 실패·한 사람 재시작 불가·추적 소실·파트너 이탈/재접속·권한 이양·과거/중복/유실 이벤트를 확인했다. 정상 성공 경로에 게임 상태 직접 주입을 사용하지 않았다.
- 추출 Luau의 공식 luau-compile은 exit0이다. Unity 6000.1.9f1 SDK Validation 메시지0, Export exit0이며 Windows/Android UnityFS를 실제 파싱했다.
- 아트는 88검사·exit0이다. LegacyRuntime, ASCII3줄36자, SDK GUI/Depth Text Shader, 8개 앵커 transform/충돌 보존, 동의판 폭과 글자 가림 검사를 확인했다. 아트 검증 캡처15장은 `Reports/Echo/ArtDuo/media`에 있으며 에디터 재현이다.

## BuildReport 판독

내보내기 로그의 Windows 912행과 Android 1287행에 `Build Finished, Result: Failure.`가 남는다. 실제 SDK 각 BuildAssetBundles 반환 직후의 GetLatestReport를 각각 `windows-build-report.json`과 `android-build-report.json`에 저장했다. 두 보고서는 Succeeded, 오류0·경고0이다. 별도 에디터 실행의 InspectBuildReport도 두 보고서와 마지막 Android native 보고서를 대조해 exit0으로 종료했다. 집계는 `platform-build-reports.json`, 원본 로그는 `Reports/Echo/duo-sdk-export-2.0.0.log`와 `duo-build-report-2.0.0.log`에 보존한다. NativeReports 폴더와 report-start-ticks.txt는 이전 보고서 수집 시도의 보존 자료이며 최종 판독에는 사용하지 않는다.

## 남은 확인

Quest 두 대에서 실제 CUSTOM 입장·원격 손 추적/펄스 감각·스위치 접촉·파트너 이탈과 복구·양안 가독성·프레임 성능을 확인해야 한다. 권한 이양은 마지막 커밋 스냅샷까지 복구하므로 전송 중이던 최근 진행은 되돌아갈 수 있다. SDK 이벤트에는 인증된 송신자 정보가 없다. 이 기록은 로컬 수정·검증·패키지 인계 완료를 뜻한다.
