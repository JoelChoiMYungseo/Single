# Magnetic Run 2인 협동 2.0.0-coop-qa

로컬 협동 패키지 준비 완료. Quest 두 대 실기기 플레이는 미검증이다.

- ZIP C:\Users\USER\Single\GorillaTagPort\Exports\Magnetic-2.0.0-coop-qa\MagneticPort.zip
- 크기 161,971 bytes
- SHA256 2757c089de2e87315d475abc7e6ceed335cf822913e91f42c297f6fdea82b21a
- CUSTOM 원문 SHA256 54bf036c617805418767a996ec28d7eaaf6e4f956be07ee52aa8d28486a26802
- 최종 아트 인계 SHA256 be3a9a35b8621ed71a6c0079cd4ee8e9b462db89c74c072e4352edf04233df07
- maxPlayers=2, CUSTOM=7, Windows/Android 번들을 포함한다.

## 플레이

1. 두 사람이 각자의 색 원에 몸으로 들어가 준비한다. 한 명일 때는 파트너 대기다.
2. 1구간은 플레이어1이 청록 손자국을 0.6초 유지한다. 플레이어2가 다리를 건너 노랑 손판을 0.4초 만져 잠금을 해제한다.
3. 플레이어2가 노랑 손판을 0.6초 유지하는 동안 플레이어1이 건너 초록 플랫폼에 합류한다. 몸은 장치1.8m 이내, 손은 접촉점0.65m 이내여야 한다.
4. 2구간은 플레이어2가 먼저 고정한다. 3구간은 플레이어1이 먼저 고정한다. 두 사람 모두 구간마다 고정과 통과를 수행한다.
5. 세 다리를 해결한 뒤 둘이 초록 출구에 도착하면 공동 클리어다. 재시작은 둘이 원 밖으로 나왔다 각자의 초록 재시작 원에 다시 진입한다.
6. 낙하·장치유지 해제 시 현재 구간 체크포인트에서 재시도한다. 반대편 잠금을 푼 뒤 실패하면 이미 건넌 동료는 반대편으로 복귀한다. 주황 손판도 체크포인트 재시도를 요청한다.
7. 파트너 이탈 중에는 진행을 보류한다. 재접속/교체 후 두 슬롯과 직전 체크포인트를 복구한다. 하드웨어 버튼은 필수가 아니다.

## 검증 근거

- package-audit.json — ZIP CRC, 정확한 CUSTOM 원문·maxPlayers2, 두 UnityFS 번들, 필수 객체·폰트·depth 재질·다리 콜라이더·최종 아트.
- packaged-2vm-tests.log — ZIP에서 추출한 실제 원문으로 5개 독립2VM 입력 검사. 정상경로·상호기여/교대·공동출구/재시작·1인완료금지·손해제/낙하·파트너이탈/복귀·권한이양·중복/지연/유실을 확인했다.
- native-build-report-Windows.json / Android.json 및 원본 .buildreport — SDK가 각 플랫폼 번들 빌드를 반환한 직후 저장하고 새 에디터에서 재판독했다. 실제 ZIP 번들 SHA256과 연결한다. SDK의 Build Finished 로그 표기보다 저장된 해당 report의 platform/result/totalErrors를 판독했다.
- build-inputs.json / release-manifest.json — 원본과 검증 복사본의 최종 아트·룰 입력과 산출물 해시.
- Reports/Magnetic/Coop/Unity-BuildAndExport.log / Unity-InspectBuildReport.log — 공식 SDK 검증·내보내기·보고서 재판독.
- Reports/Magnetic/DuoArt/Unity-ArtReview.log 및 media — 실제 빌더/반복 아트·충돌체/3개 틈·10개 상태/깊이 캡처. 에디터 재현이며 실기기 플레이와 구분한다.

## 재생성

프로젝트 루트 C:/Users/USER/Single에서 실행한다.

```powershell
python GorillaTagPort/Tests/Magnetic/test_coop.py
GorillaTagPort/Tools/MagneticCoop/build_coop.ps1 -Action BuildAndExport
GorillaTagPort/Tools/MagneticCoop/build_coop.ps1 -Action InspectBuildReport
Set-Location 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/Resources'
python C:/Users/USER/Single/GorillaTagPort/Tools/MagneticCoop/finish_release.py
```

두 번들 감사에서 UnityPy가 Unity 기본 Font/Material 자원을 해석하므로 finish_release.py와 check_release.py는 위 Unity Resources 작업 디렉터리에서 실행한다. SDK 로그의 두 Build Finished, Result: Failure 표기는 Windows/Android 각각 남아 있으나 해당 빌드가 반환한 실제 native BuildReport는 모두 Succeeded·오류0·경고0이다. 원본 .buildreport와 각 플랫폼 JSON·실제 번들 SHA256을 판독 근거로 보존했다.

전용 MagneticCoopVerify와 TempMagneticCoopSDK를 사용한다. 기존 솔로·경쟁·캠페인 소스는 이번 ZIP에 포함되지 않는다. 공식 SDK onEvent에는 인증된 sender 인자가 없어 수정되지 않은 클라이언트 방을 전제로 한다. 권한 변경 시 마지막 커밋 이후 진행은 롤백될 수 있다. Quest 두 대의 손 접촉 감각·양안 가독성·프레임 성능·완주시간은 후속 실기기 확인 항목이다. 외부 업로드는 총괄에서 진행한다.
