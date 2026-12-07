# Survivor Arena · 2인 역할 협동판

2026-12-03 방향 정정. 사용자 목표는 각 독립맵에서 두 사람의 기여가 필수인 협동이다. 기존1.3.2솔로 작업은 보존하며 이번 릴리스에서 제외한다. 이전 1.4의 최대4명 독립자동공격 모델도 기준 완성판으로 사용하지 않는다.

- 신규버전 2.0.0-coop-qa. 소유경로 Assets/Port/SurvivorDuo/, Assets/Editor/SurvivorDuo/, Tools/SurvivorArena/duo/, Tests/test_survivor_duo.py, Reports/Survivor/Duo/. 기존 멀티/솔로/캠페인/공통모듈은 보존한다.
- 구현루프는 두 슬롯의 방어자와 타격자다. 방어자가 초록 방어원에서 양손을 몸앞에 올려 적을 유인/노출시키고 파트너가 노출된 적을 오른손으로 휘둘러 처치한다. 4/6/8 공동웨이브에서 역할을 교대한다. 근처에서 양손을 모아 다운된 동료를 구조한다.
- 한 명만 있으면 연습/파트너 대기이며 처치/공동완료를 인정하지 않는다. 두 사람의 시작구역 승인 뒤 공동전투. 파트너 이탈/추적손실은 일시정지하고 같은 웨이브 체크포인트를 재시작해 HP/적/타이머가 일치한다. 전원다운/웨이브실패는 두사람 입구패널로 재시작한다.
- maxPlayers=2. 숫자ID 상태직렬화, PortNet 원자복구·권한이양·중복세대검사를 재사용한다. 공통모듈은 수정하지 않는다.
- 검증계획은 실제2VM 손/몸입력으로 시작→유인/처치→구조/역할교대→3웨이브→재시작, 실패복구·이탈·재입장·권한이양·중복/지연입력이다. 상태직접주입을 성공경로에 쓰지 않는다.
- 격리프로젝트 C:/Users/USER/Single/SurvivorDuoVerify, 고유 TempSurvivorDuoSDK, 출력 Exports/Survivor-2.0.0-coop-qa. 아트담당의협동표식/폰트/역할판을합친뒤 Luau/SDK/두플랫폼번들/BuildReport 검증한다. 두 Quest 실기기와 외부업로드는 미실행이다.

2026-12-03 변경직후 — 신규 SurvivorDuo.txt와 실제2VM입력 테스트5개를저장하고전부통과했다. Assets/Editor/SurvivorDuo/SurvivorDuoRelease.cs의 PrepareScene()이실제기본씬→SurvivorDuoArt.Apply→전용합성스크립트/MapDescriptor→2명CUSTOM설정을준비한다. BuildAndExport()가같은경로를거쳐SDK/두플랫폼내보내기를수행한다. Tools/SurvivorArena/duo/build.ps1로전용프로젝트를기존Survivor아트검증프로젝트에서복제하고고유TEMP로실행한다. 아직새ZIP검증완료가아니다.

2026-12-03 빌더수정 — 템플릿으로읽은Squishy솔로빌더에아카이브차단wrapper가추가돼Duo에도복사된것을그래픽검토에서확인했다. SurvivorDuoRelease.BuildAndExport가실제협동구현을직접실행하도록고쳤다. 초기import중인전용복사본에도수정파일을동기화했다. 공유Squishy파일은변경하지않았다.
