# Plunger Launch 1.3.2-qa

2026-11-27 작업 중. 1.3.1-qa의 실제 1인용 배포 규칙을 수정한다. 기존 4인 PlungerMultiplayer와 캠페인은 별도 작업으로 보존한다.

기준 ZIP은 Exports/1.3.1-qa/PlungerPort.zip, SHA-256 8255ec18946a40e8c06768cfaa4fefceb6ab92eae1f0c5ed1e7c67aac319514a이며 maxPlayers=1이다. 최신 멀티 합성기 경로를 거치지 않고 Assets/Port/PlungerSolo/PlungerSolo.txt 전체 소스를 직접 연결한다.

코드 소유 파일은 Assets/Port/PlungerSolo/*, Assets/Editor/PlungerSolo/*, Tests/test_plunger_solo.py, Tools/PlungerLaunch/build_solo.ps1 및 check_solo_release.py다. PlungerSoloVerify 프로젝트와 TempPlungerSoloSDK를 사용한다. 결과는 Exports/Plunger-1.3.2-qa에 저장한다. 그래픽 담당의 최신 PlungerLaunchArt.Apply 및 FBX/폰트/튜토리얼과 합친 뒤 최종 번들을 검증한다.

오른손을 주황 소켓에 조준하여 전방으로 1.4m/s 초과 튕기면 12m 이내에 흡착한다. 같은 손을 27cm 초과 뒤로 당기면 소켓 방향으로 발사한다. 흡착은 3초 뒤 풀린다. 서로 다른 소켓 2/3/4개를 사용하고 출구 구역으로 들어가 단계를 마친다. 초록색 판을 손으로 쓸어 다음 단계와 재시작을 선택한다. 떨어지거나 코스 밖으로 나가면 입구로 복귀하며 초록 화살표로 재진입한다. 하드웨어 버튼 입력은 요구하지 않는다.

최종 SDK·플랫폼 번들·BuildReport·폰트/표식 감사 및 Quest 확인 상태는 STATUS.md에 갱신한다.
