# Samurai Bamboo 1.4.0-coop-qa

두 사람이 도장에 입장해 함께 정령을 물리치는 독립 CUSTOM 맵이다. 금색 검을 든 방어막 담당이 금색 방어막을 깨면, 청록 검을 든 약점 담당이 드러난 청록 핵을 벤다. 한 사람이 두 역할을 모두 수행할 수 없으며 웨이브마다 역할이 바뀐다.

## 플레이 순서

1. 두 명이 같은 방에서 CUSTOM으로 입장한다. 각자 PLAYER1/PLAYER2 준비 원에 몸으로 들어간다. 한 명만 있거나 오른손 추적이 끊기면 파트너 대기를 표시한다.
2. 자신의 검 색과 상태판 역할을 확인한다. 방어막 담당은 정령의 금색 방어막을 빠르게 두 번 벤다. POWER 강화가 있으면 필요한 타격 수가 줄어든다.
3. 방어막이 사라지면 동료인 약점 담당이 12초 안에 청록 핵을 벤다. 창이 끝나면 방어막부터 다시 연다. 정령이 금색으로 빛나면 공격이 오므로 뒤로 물러난다.
4. 웨이브별 공동 처치 목표는2/3/4마리다. 각 웨이브는90초 안에 목표를 채워야 한다. 체력은 각자6이며 동료가 쓰러지면 공동 실패한다.
5. 웨이브 사이18초 동안 각자 금색 POWER 또는 파란색 REACH 원에 들어가 한 가지를 고른다. 다음 웨이브에는 방어막/약점 역할이 반대로 바뀐다.
6. 마지막 웨이브를 함께 마치면 공동 클리어다. 결과를 본 뒤 두 명 모두 입구의 각 준비 원에 다시 들어가 재시작한다.
7. 파트너가 나가면 진행이 멈춘다. 복귀하거나 빈 슬롯에 새 동료가 들어오면 현재 웨이브 시작 체크포인트로 함께 돌아간다. 완료한 이전 웨이브의 성장과 보상은 유지한다.

하드웨어 버튼은 필수 조작에 사용하지 않는다.

## 재생성과 검증

PowerShell에서 GorillaTagPort를 작업 디렉터리로 사용한다.

```powershell
python Tests/test_samurai_coop.py
& Tools/SamuraiBamboo/build_coop.ps1
& Tools/SamuraiBamboo/build_coop.ps1 -BuildReportOnly
& Tools/SamuraiBamboo/build_coop.ps1 -NativeAuditOnly
python Tools/SamuraiBamboo/check_coop_release.py Exports/Samurai-1.4.0-coop-qa/SamuraiPort.zip
```

전용 프로젝트는 C:/Users/USER/Single/SamuraiCoopVerify이며 Unity6000.1.9f1을 사용한다. 고유 TEMP/TMP는 해당 프로젝트의 TempSamuraiCoopSDK다. 소스는 Assets/Port/SamuraiCoop/SamuraiCoop.txt, 실제 합성은 HandHit + MultiplayerCommon + 전용 룰이며 정원은2다. 아트는 SamuraiCoopArt.Apply(arena)로 합류한다.

로컬 패키지 준비 완료(2026-12-10). 최종 ZIP 추출 원문으로 독립 2VM 실제 손/몸 입력 7검사와 공식 Luau 컴파일을 통과했다. SDK 메시지0, 양플랫폼 번들의 원문·2인·필수객체·폰트·깊이재질·아트hash·CRC 감사 PASS다. 자세한 근거는 Reports/Samurai/STATUS.md 및 release-manifest.json이다.

SDK 로그에는 Build Finished, Result: Failure가 찍히지만 SDK의 마지막 저장 BuildReport(Android)는 Succeeded/오류0/경고0이다. 별도로 같은 최종 저장 씬을 두 플랫폼에서 네이티브 빌드해 호출 직후 각 BuildReport의 Succeeded/오류0/경고0을 확인했다. 이 별도 보고서를 SDK Windows 보고서로 간주하지 않는다. 두 SDK 실제 번들 자체는 package-audit.json으로 검사했다.

실제 Quest 두 대의 조작감·양안 글자 시인성·프레임 성능은 아직 확인하지 않았다. SDK 내 onEvent는 인증된 발신자 인수를 제공하지 않으므로 정상 협동 클라이언트의 방에서 동작하는 프로토콜이다.


최종 ZIP: SamuraiPort.zip — 999776 bytes

SHA256: 2d843870adc1e6633f4ba9fd0f790bb0a60dc7d64a13d738c1166f50dc2e0564

방어막이 열리면 정령 본체를 숨겨 청록 핵을 표시한다. 현재 노출 상태는 art-captures/09-exposed-core.png에 기록했다.
