# Tower Climb 2.1.0-bot-qa

로컬 패키지 준비 완료. 정원은 2명이며 한 사람으로 입장하면 약 1.5초 후 연습 동료 봇이 참가한다. 실제 두 번째 사람이 입장하면 봇이 철수하고 현재 탑 시작 체크포인트에서 두 사람으로 재개한다. 기존 2.0 업로드 ZIP은 보존했다.

최종 ZIP은 `C:\Users\USER\Single\GorillaTagPort\Exports\Tower-2.1.0-bot-qa\TowerCoopPort.zip`이다. 크기는 392685 bytes, SHA-256은 `2bd108a1f3677aeb588935079decb73c1f4df4436599fe2bbdbc615a874819a2`다. 정확 원문 SHA-256은 `1a26ab8fe0a2b8daf0deab470032adac541d49a98599912e8a0d7d7b91e0181b`다.

초록 시작 구역에 들어가 자신의 HOLDER/CLIMBER 역할을 따른다. HOLDER는 아래 파란 패널을 유지하고 CLIMBER는 켜진 발판을 올라 금색 잠금을 유지한다. 잠긴 뒤 홀더도 정상에 합류한다. 자신의 A/B 확인 패널을 유지하면 동료가 반대쪽에 응답한다. 세 탑에서 역할이 교대하며 마지막에도 사람이 패널을 유지해야 재시작한다. 사람의 추적이 사라지면 봇의 손 입력을 비우고 기다린다. 봇은 기존 판정에 손·몸 위치로 기여하며 SDK Players/Net 권한/송신자가 되지 않는다.

최종 ZIP의 실제 원문으로 입력 테스트 8개와 공식 Luau 컴파일을 통과했다. SDK 검증과 양 플랫폼 export/별도 BuildReport 검사 exit0, 양쪽 Succeeded/errors0/warnings0다. SDK의 Build Finished Failure 요약 표기는 원본 로그와 실제 보고서에 함께 보존했다. 두 번들을 파싱해 정확 원문, 2인 설정, 72개 조건부 발판, 신규 튜토리얼, 봇 4개 노드·무충돌·초기 숨김·기본 폰트·깊이 shader·상태판 characterSize .42를 확인했다.

재생성은 기존 warm TowerCoopVerify/TempTowerCoopSDK에서 아래 명령을 사용한다. SDK 실행은 총괄 슬롯 배정 후 수행한다.

```powershell
& GorillaTagPort/Tools/TowerClimb/build_bot.ps1 -Step BuildAndExport
& GorillaTagPort/Tools/TowerClimb/build_bot.ps1 -Step InspectBuildReport
python GorillaTagPort/Tools/TowerClimb/check_bot_release.py GorillaTagPort/Exports/Tower-2.1.0-bot-qa/TowerCoopPort.zip
$env:TOWER_BOT_ZIP = (Resolve-Path GorillaTagPort/Exports/Tower-2.1.0-bot-qa/TowerCoopPort.zip).Path
python GorillaTagPort/Tests/test_tower_bot.py
```

package-audit.json과 release-manifest.json, 두 플랫폼 JSON/원본 buildreport에 결과를 저장했다. 상세 로그는 Reports/Tower/logs/bot-*에 있다. 봇 연습과 mock은 실제 두 Quest의 접촉감·지연·양안 시야·성능 검증을 대체하지 않는다. 실기기는 미검증이며 외부 업로드는 총괄 담당이다.
