# Survivor 동료 봇 2.1.0-bot-qa

**로컬 패키지 준비 완료**. maxPlayers2/CUSTOM7. 최신공통helper/marker 및 봇 안내를 전용프로젝트에 정확동기화하고 SDK/양플랫폼Export와 최종ZIP 추출검증을 마쳤다. 두Quest 실기기·외부업로드 미실행.

- ZIP C:\Users\USER\Single\GorillaTagPort\Exports\Survivor-2.1.0-bot-qa\SurvivorPort.zip
- 1,561,611바이트 / SHA256 6cfa08df830a62f9597890bb2dc6b71aa871ebff290f3b32f43fb641ec30afe3
- CUSTOM 원문 SHA256 08950f84bf1ef144a712d4a226ba28d79d978f272b3f450fd0747edd280af088
- 출력 README.md/release-manifest.json/package-audit.json/companion-audit.json 및 플랫폼별BuildReport가 최종 근거다.

한사람의실제SDK손몸입력으로 Guard노출↔Striker궤적공격/동료구조/3웨이브역할교대/replay를수행한다. 봇은공통SoloCompanion의게임계층가상actor로만제공되며 SDK Players/PortNet권한/송신자로들어가지않는다. 준비·다음·재시작은사람입구/패널입력을기다린다. 실제두번째사람과교체또는이탈때같은웨이브체크포인트/손샘플을초기화한다. 기존2.0.0소스와ZIP은보존했다.

소유파일 Assets/Port/SurvivorBot/, Assets/Editor/SurvivorBot/, Tools/SurvivorArena/bot/, Tests/test_survivor_bot.py. 공통Net/helper/marker와공용아트는수정하지않았다. 새빌더에서입구·초기HUD·고정웨이브안내를SOLO + BOT OR TWO PLAYERS/1.5초합류/실제사람교체/역할교대문구로override했다.

최종ZIP에서추출한코드로8검사PASS. 한사람전구간성공/양역할/replay/봇구조/정지무진행/추적소실/봇↔실제2명교체및기존2VM승리·양명실패/재시작·로비/권한이양·중복지연회귀다. Reports/Survivor/Bot/packaged-tests.log. 동일추출본공식Luau compile0. sdk-export.log는SDK메시지0/종료0이고각동기빌드직후BuildReport는StandaloneWindows64와Android모두Succeeded/오류0·경고0이다. 로그의BuildFinishedFailure표기는이보고와구분한다.

양번들실파싱에서정확원문/정원2/새안내/협동아트와4봇marker,실제font/depth atlas/characterSize.42/초기rendererfalse/collider0/양수scale을확인했다. 공통감사도PASS. build-inputs.json에원본/검증복사본동일hash를저장했다.

실행경로 SurvivorDuoVerify/TempSurvivorDuoSDK. 새봇빌더와체커로재생성가능하다. 최종인계시해당검증프로젝트Unity0을확인하고총괄에슬롯반환한다. Git커밋푸시와외부업로드는수행하지않았다. 두Quest의실제손감각·원격지연·양안/프레임은미검증이다. 이전2.0완료기록은DUO-RELEASE-STATUS.md에있다.
