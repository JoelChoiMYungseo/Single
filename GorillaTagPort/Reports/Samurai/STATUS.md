# Samurai Bamboo 2인 협동판 — 로컬 패키지 준비 완료

2026-12-10. 독립 CUSTOM 맵, 버전 1.4.0-coop-qa, maxPlayers2. 공개 배포 전 Quest 두 대 검증은 남아 있다.

- ZIP: C:\Users\USER\Single\GorillaTagPort\Exports\Samurai-1.4.0-coop-qa\SamuraiPort.zip
- 크기: 999776 bytes
- SHA256: 2d843870adc1e6633f4ba9fd0f790bb0a60dc7d64a13d738c1166f50dc2e0564
- 최종 ZIP 추출 합성 원문 SHA256: 3d0b281b91d1ec47d7f4a772d826379f12796eeb450b0cae36b46cfc7d2d4d0e
- 동결 아트 C# SHA256: b21e4b924cca9ebba5e0feab33392a89db79d5cf0d7b18617a3669de5983bb2e

방어막 담당과 핵 담당이 서로 다른 실제 플레이어여야 처치할 수 있다. 3웨이브 사이 역할을 교대하고 각자 몸으로 강화를 선택한다. 한 명만 있으면 대기하며, 이탈/교체 시 현재 웨이브 체크포인트로 복구한다. 공동 실패·클리어·준비 원 재진입 재시작을 구현했다. 하드웨어 버튼은 필수가 아니다. 방어막 해제 중 본체만 숨겨 핵 가림을 해결했다.

최종 ZIP 추출 원문의 독립 2VM 실제 SDK 손/몸 입력 7검사가 전부 PASS다. 단독 대기, 양측 필수 기여·잘못된 역할 거절, 3웨이브/강화/교대/클리어/재시작, 이탈·추적손실·교체 복구, 공동 실패, 중복/지연/손실·저ID 복구·권한이양을 포함한다. 공식 Luau compile exit0. coop-packaged-tests.log, coop-luau-compile.log를 따른다.

Unity6000.1.9f1 SDK Validation 메시지0·Export 종료0. 실제 ZIP의 Windows/Android UnityFS 모두 정확한 합성 원문·maxPlayers2·CUSTOM7·필수 노드·내장 폰트·깊이 텍스트 재질·아트/모델·CRC 감사를 통과했다. package-audit.json은 두 플랫폼 객체/재질/폰트와 번들 bytes/hash를 기록한다.

SDK 로그의 Build Finished, Result: Failure 문자열은 보존했다. SDK 마지막 저장 BuildReport는 Android Succeeded/errors0/warnings0(native-build-report.json)이다. 같은 최종 저장 씬을 별도로 네이티브 Windows/Android 빌드하여 호출 직후 캡처한 각 보고서도 Succeeded/errors0/warnings0(native-platform-reports.json)이다. 이 독립 보고서를 SDK Windows 보고서로 주장하지 않는다. SDK 실제 ZIP 번들은 별도로 직접 검사했다.

그래픽 ART_HANDOFF.json/ART_REVIEW.md/art-width-check.json/art-verify.log에서 반복 Apply·marker/collider 보존·준비 영역·ASCII/depth/font·실측 폭5.90m/높이0.86m(한도6.05x1.30) PASS를 확인했다. art-captures의 10개 눈높이1.62m 에디터 상태 캡처에서 안내·복구·교대·핵 노출을 확인했다. 실제 Quest 촬영이나 기기 플레이로 주장하지 않는다.

재생성: Tools/SamuraiBamboo/build_coop.ps1 → -BuildReportOnly → -NativeAuditOnly → python Tools/SamuraiBamboo/finish_release.py. 전용 프로젝트 C:/Users/USER/Single/SamuraiCoopVerify, 고유 TempSamuraiCoopSDK. 출력 README의 플레이 순서를 따른다. 최종 release-manifest.json에 bytes/hash/근거가 있다.

기존 솔로·4인·보류 캠페인 작업은 보존했고 공통 Net/다른 게임 소스는 변경하지 않았다. 외부 업로드·커밋·푸시는 수행하지 않았다. 실제 Quest 두 대의 CUSTOM 동작·양안 가독성·성능 미검증이 남은 제약이며 공개 배포 준비 완료로 표시하지 않는다. SDK onEvent에는 인증된 발신자 인수가 없어 정상 협동 클라이언트 방을 전제로 한다.
