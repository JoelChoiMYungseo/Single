# Survivor 2.1.0-bot-qa

준비 명령은 저장소에서 Tools/SurvivorArena/bot/build.ps1이다. 총괄의 Unity 슬롯 배정 뒤에 실행한다. 기존 SurvivorDuoVerify와 고유 TempSurvivorDuoSDK를 재사용하며 새 출력 Exports/Survivor-2.1.0-bot-qa/SurvivorPort.zip에 내보낸다. 기존2.0.0 ZIP은 보존한다.

봇은 Guard 노출·Striker 손 타격·사람 구조의 실제 pose만 제공한다. 한 사람 입력 전체3웨이브 및 기존2인 회귀는 python Tests/test_survivor_bot.py, 합성은 compose.py, 최종 감사는 check_release.py를 사용한다. CompanionCommon/CompanionMarkers는 총괄 소유 파일을 복사하며 수정하지 않는다.

현재 코드8검사와 공식Luau 컴파일은 통과했고 새SDK/번들/실Quest검증은 대기다. Reports/Survivor/STATUS.md가 최신 단계다.
