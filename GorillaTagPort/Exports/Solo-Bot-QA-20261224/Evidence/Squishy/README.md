# Squishy Squad 2.1.0-bot-qa

로컬 패키지 준비 완료. 한 사람 + 봇 또는 실제 두 사람으로 참여한다. maxPlayers=2, CUSTOM=7.
한 사람 입장 약1.5초 후 동료가 합류한다. 운반/던지기와 다른 actor의 볼 강화(12초)를 3라운드 동안 교대한다.
준비/다음/재시작은 사람의 몸/손패널 입력을 기다린다. 실제 사람이 합류하면 봇을 철수하고 현재 라운드 체크포인트를 복구한다.

ZIP: C:\Users\USER\Single\GorillaTagPort\Exports\Squishy-2.1.0-bot-qa\SquishyPort.zip
Bytes: 1061527
SHA-256: 61ae30306eb685e2e02f0c006f63601472d605fd54eb30d3f72a8aafc78e3cea
Source SHA-256: c32b6d2b6a5799ee3dc6bdbbbb73741c21e33cfd6db920a067fa0b50c5c6b477

SDK 검증, Windows/Android 실제번들, 정확 원문/정원2, 동결64아트/볼표식, 새봇안내,
4동료마커 숨김/충돌체없음/양수scale/깊이폰트/atlas/문자크기.42, ZIP CRC 감사를 통과했다.
최종 ZIP 추출 원문으로 SDK손몸 입력 기반5시험과 공식Luau 컴파일이 통과했다. 실제헤드셋 플레이는 미검증이다.

After SDK PackageScene_new and before SDK PackageMap, explicit BuildPipeline Windows/Android builds were checked immediately with BuildReport.GetLatestReport in the same dedicated Unity process. Both native reports are Succeeded with zero errors/warnings; each reported bundle SHA256 matches the final ZIP platform payload. SDK logs also contain Build Finished Failure strings; those strings are distinguished from the named native reports and byte-for-byte ZIP evidence. Physical Quest testing remains unperformed.

재생성: Tools/SquishySquad/build_bot.ps1 (총괄 Unity슬롯 배정 후, SquishyVerify/TempSquishyBotSDK).
최종감사: python Tools/SquishySquad/finish_bot_release.py
기존2.0/12월22일 진단판 ZIP은 보존. 외부업로드/Git 수행없음. 공개배포 준비완료로 표시하지 않는다.
