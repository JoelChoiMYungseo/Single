# Samurai 1.5.0-bot-qa

혼자 입장하면 동료 봇이 반대 역할을 맡는다. 준비 원에 몸으로 들어가 시작하고 방어막을 베거나 동료가 연 청록 핵을 벤다. 세 웨이브 사이 POWER/REACH 원에서 강화하며 역할이 교대한다. 결과 후 준비 원으로 돌아가 재시작한다. 실제 다른 사람이 들어오면 현재 웨이브를 두 사람으로 재개한다.

로컬 패키지 준비 완료. 최종 ZIP 추출 원문으로 한사람+봇 및 실제2인 회귀10검사·공식Luau·SDK메시지0·Windows/Android 실제번들·봇객체/충돌없음/폰트/depth/문자크기.42/CRC 감사를 통과했다. 기존1.4.0 출력은 보존했다.

재생성(총괄 Unity 슬롯 배정 후):

```powershell
& Tools/SamuraiBamboo/build_bot.ps1
& Tools/SamuraiBamboo/build_bot.ps1 -BuildReportOnly
& Tools/SamuraiBamboo/build_bot.ps1 -NativeAuditOnly
python Tools/SamuraiBamboo/check_bot_release.py Exports/Samurai-1.5.0-bot-qa/SamuraiPort.zip
$env:SAMURAI_BOT_SOURCE=(Resolve-Path Exports/Samurai-1.5.0-bot-qa/SamuraiBot-packaged.luau).Path
python Tests/test_samurai_bot.py
```

실제 Quest 두 대 검증은 별도다. 상세 근거는 Reports/Samurai/STATUS.md와 bot-verification.json을 따른다.


ZIP: 1003882 bytes

SHA256: 726c01211ead5102a3e75cdcdb2e0094972916a61e451401c26c10dcaf85b23c

SDK logs contain Build Finished Failure. SDK persisted last Android report is Succeeded/0/0. First independent Android attempt stalled and was stopped; retry completed exit0 before cleanup. Immediate native Windows and Android BuildReport checks both Succeeded/0/0 are preserved in bot-native-retry.log; independent reports are not claimed as SDK Windows report. Actual SDK ZIP bundles audited independently.

검증 캐시는 종료된 자기 SamuraiCoopVerify를 재사용하며 고유 TempSamuraiBotSDK/새 출력 경로로 격리했다. 최종 문서 재감사는 python Tools/SamuraiBamboo/finish_bot_release.py로 수행한다.
