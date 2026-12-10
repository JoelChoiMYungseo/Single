# Hose Cleaner 1.5.0-coop-qa

2026-12-10. **로컬 패키지 준비 완료**. 실제 두 사람의 역할분담이 필요한 독립 CUSTOM 맵이며 maxPlayers=2다. Quest 두 대 실기기 조작감·성능은 미검증이다. 외부 업로드는 총괄 담당이다.

- ZIP은 `C:\Users\USER\Single\GorillaTagPort\Exports\HoseCleaner-1.5.0-coop-qa\HoseCleanerPort.zip`다.
- 크기는 252,798바이트, SHA-256은 `e3403640854731651b281782fc6228206ed3db5595743cf76dcef28f4c2a7afc`다.
- ZIP CUSTOM 원문 SHA-256은 `1d298cd1de8819f5b1c9120440fcd299c4bd99c831c5351cdd4ba83cf73067f3`다.
- [전체 감사](package-audit.json), [인계 manifest](release-manifest.json), [플랫폼별 native 결과](native-platform-reports.json)에 원문·플랫폼·아트·보고서 해시를 저장했다.

## 플레이 순서

1. 같은 방의 CUSTOM 모드로 두 사람이 입장해 각자의 색 준비구역에 몸으로 들어간다. 혼자 있으면 PARTNER NEEDED가 표시되고 협동 진행을 보류한다.
2. 각 판 앞의 HUD에서 YOU PUMP / YOU SPRAY를 확인한다. 펌프 담당은 흰 손자국의 .55m 안에 손을 계속 두고, 분사 담당은 8m 안에서 갈색 판을 조준하며 오른손을 휘두른다. 두 행동이 동시에 유효할 때만 세척된다.
3. 물이 부족하면 펌프 담당은 계속 잡고 분사 담당은 손을 멈춰 충전을 기다린다. 한 판을 마치면 다음 판으로 함께 이동하며 펌프/분사 역할을 바꾼다.
4. 다섯 판이 모두 청록색이 되면 두 사람이 초록 출구에 함께 들어간다. 한 명만 도착하면 기다린다.
5. 각자의 초록 결과판을 손으로 쓸어 다음 단계에 동의한다. 두 사람 모두 동의하면 다음 단계로 이동하고, 3단계 뒤에는 함께 재플레이한다.
6. 낙하하면 약1초 뒤 두 사람이 현재 판 체크포인트로 돌아온다. 이전 판 완료는 유지한다. 파트너 이탈 중에는 정지하고 복귀/교체 시 현재 판부터 재개한다.

## 검증과 판독 범위

- ZIP에서 추출한 실제 원문으로 독립2VM 입력 테스트5개와 공식 Luau 컴파일을 통과했다. 15판/3단계와 두 손패널 재시작, 파트너 펌프 필수·역할교대, 이탈/재접속·중도입장·권한이양, 체크포인트·낙하·추적/긴프레임·누락 객체·중복/지연/유실을 확인했다. 정상 플레이 검증에서 게임 상태를 강제로 완료시키지 않았다.
- Unity6000.1.9f1의 전용 HoseCleanerCoopVerify, 고유 TempHoseCleanerCoopSDK에서 SDK Validation 메시지0과 Windows/Android ZIP 생성을 확인했다. 두 UnityFS 번들을 실제 파싱해 두 슬롯/5펌프/5판/6HUD/2결과판, LegacyRuntime.ttf 및 GUI/Depth Text Shader 재질 참조, 승인된 아트 입력 해시를 검사했다.
- SDK의 문자열 요약에는 두 플랫폼 모두 `Build Finished, Result: Failure`가 남는다. 실제 native Android 보고서는 Succeeded(1)/오류0/경고0이며 ZIP의127277바이트 Android 번들과 연결된다. Windows는 별도 native incremental 검증이 Succeeded(1)/오류0/경고0이며 실제114450바이트 파일 SHA가 ZIP Windows 번들과 완전히 같다. 그 native 보고서는 캐시된 payload 때문에 manifest만 나열하므로 파일 SHA 동등성을 추가로 검사했다. Android 보고서를 Windows 근거로 사용하지 않았다.
- 확정 아트 Apply SHA는 `578212dc4c1c092e0c2fbdd08853f5bbc99f68f90e4c288e6708636003e052a6`다. 기존 Solo·2~4인 동시세척·보류 캠페인은 별도 보존했다.

## 재생성과 감사

GorillaTagPort에서 다음 명령을 실행한다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/HoseCleaner/build_coop.ps1
python Tools/HoseCleaner/check_coop_release.py Exports/HoseCleaner-1.5.0-coop-qa/HoseCleanerPort.zip
$env:HOSE_COOP_TEST_SOURCE=(Resolve-Path Exports/HoseCleaner-1.5.0-coop-qa/packaged-source.luau).Path
python Tests/test_hose_coop.py
```

빌드는 Assets/Editor/HoseCleanerCoop/HoseCleanerCoopBuilder.cs의 실제 마커 생성 뒤 HoseCleanerWashBay.Apply를 호출한다. 폰트 연결에서 승인된 깊이재질과 characterSize를 보존한다. 빌드 스크립트는 native 보고서를 즉시 보존한다. Unity가 Windows 보고서 payload를 캐시하면 HoseCleanerCoopRelease.VerifyWindowsReport를 전용 복사본에서 실행하고 그 native 보고서와 native-windows-report.json을 함께 감사한다. 실제 번들 SHA가 ZIP과 일치해야 통과한다.
