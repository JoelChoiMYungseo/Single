# Fighting Training 1.6.0-bot-qa

로컬 패키지 준비 완료. 정원2. 실제 사람이 한 명이면1.5초 후 동료 봇이 반대 역할을 수행한다. 실제 두 번째 사람이 입장하면 봇이 철수하고 현재 체크포인트에서 복구한다. 기존1.5.0 ZIP은 보존했다.

ZIP은 C:\Users\USER\Single\GorillaTagPort\Exports\Fighting-1.6.0-bot-qa\FightingPort.zip이며 606,241 bytes다.
SHA256은 bdaf44908491b4faafbdd3011c1e0b1fc07fef32001870ff0b1578ab63634acc다.

## 조작

초록 입구에 들어가 더미 앞으로 이동한다. 상태판의 내 역할을 따른다. 방어 때는 고/중단 높이에 양손을 몸 앞에 들고, 패링은 예고 끝에 두 손을 앞으로 내민다. 파트너가 약점을 열면 빠르게 더미 몸을 친다. 성공마다 역할이 바뀌므로 사람도 양쪽 역할을 수행한다. 3회 연계타격마다 체크포인트, 총3구간이다.

사람이 가만히 있거나 추적이 없으면 봇만으로 완료할 수 없다. READY/RETRY/REPLAY는 사람이 눈앞의 판을 손으로 쳐야 봇이 동의한다. 실제 사람 교체·권한 변경 때 봇 슬롯과 손 샘플을 초기화한다.

## 재생성과 근거

Tools/FightingTraining/build_bot.ps1을 기존 FightingCoopVerify/TempFightingCoopSDK에서 실행한다. 신규 FightingBotRelease가 CompanionCommon/CompanionMarkers 최신본과 전용소스를 복사하며 공식Unity6000.1.9f1을 사용한다. 공동SDK슬롯은 총괄과 조율한다.

Tools/FightingTraining/check_bot_release.py에 이 ZIP을 전달하면 CRC/원문/버전/2인/양UnityFS/신규안내/봇4객체·collision0·positive scale·초기숨김·font/depth를 검사한다. 최종 추출원문에 FIGHTING_BOT_TEST_SOURCE를 지정하고 Tests/test_fighting_bot.py를 실행하면 실제 한 사람 전구간/교대/replay·정지완료금지·추적소실·실제2인교체·권한이양·기존2인 회귀6테스트를 재현한다. 최종원문공식Luau컴파일도PASS다.

package-audit.json과 release-manifest.json, Reports/Fighting/bot-sdk-export.log 및 Coop/bot-packaged-tests.log·bot-packaged-compile.log에 근거가 있다. SDK Validation no messages와 export exit0를 확인했다. 각 native.buildreport를 UnityPy로 직접 파싱해 플랫폼/result1/errors0/warnings0와 해당 AssetBundle byte count를 ZIP entry와 대조했다. 두 bundle SHA는 ZIP에서 독립 산출한다. SDK가 삭제한 임시파일의 SHA와 대조했다고 주장하지 않는다. SDK의 Build Finished Failure 표기는 원본보고서의 성공값1과 함께 보존했다.

Quest 실기기와 실제 두 헤드셋의 네트워크/양안/성능 검증, 외부 업로드는 미실행이다.
