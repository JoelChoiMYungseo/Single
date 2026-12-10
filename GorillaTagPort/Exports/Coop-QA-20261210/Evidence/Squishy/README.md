# Squishy Squad 2.0.0-coop-qa

필수2인 역할분담 협동 시험판이다. 한 명은 친구를 들고 던지고, 다른 사람은 노란 앞볼을 당겨12초 강화한다. 서로 다른 두 사람의 강화·투척이 있어야 초록 전장에 투입돼 공동 전투가 진행된다. 세 라운드에서 운반 역할은 PLAYER1→PLAYER2→PLAYER1로 바뀐다.

## 조작

1. CUSTOM 모드로 같은 방에 두 명이 입장한다. 한 명뿐이면 PARTNER NEEDED 상태로 기다린다.
2. 각자의 청록/노랑 준비 구역에 몸으로 들어가거나 열린 테두리 손 패널을 건드린다. 둘 다 승인해야 시작한다.
3. 역할판의 CARRY AND THROW 참가자가 친구 몸통을 오른손으로 집는다. 파트너는 노란 앞볼에 어느 손이든 가까이 댔다가 바깥쪽으로 크게 당긴다.
4. PARTNER CHARGE가 표시되면 운반자가 초록 전장을 향해 오른손을 앞으로 튕긴다. 강화 없이 던지거나 자기 손으로 강화하려는 동작은 승인되지 않는다.
5. 초록 전장 안에 착지한 친구는 적3/4/5마리를 공동 목표로 자동 공격한다. 라운드 완료 뒤 둘 다 준비 구역/패널로 다음을 승인한다. 마지막에는 둘 다 승인해 재플레이한다.
6. 파트너가 나가면 진행이 멈춘다. 재접속하거나 새 파트너가 들어오면 현재 라운드 체크포인트에서 복구한다. 낙하도 현재 라운드를 복구한다. 친구를 전장 밖으로 던지거나 추적을 잃으면 친구가 안전하게 돌아온다.

## 검증 기록

최종 ZIP의 정원2/CUSTOM·정확한 합성 원문·두 플랫폼 번들·필수 객체·노랑 볼/열린 손 패널·폰트/깊이재질과 아트 동기화 해시는 package-audit.json에 기록한다. 각 플랫폼의 실제 native BuildReport는 native-build-reports.json에 보존하고 최종 ZIP 번들 바이트 해시와 대조한다. 준비 상태와 최종 ZIP 해시는 release-manifest.json 및 Reports/Squishy/STATUS.md에서 확인한다.

공식 Luau 컴파일과 독립2VM의 실제 손·몸 입력으로 파트너 필수 기여,3라운드 역할 교대·공동 재시작, 이탈/교체·체크포인트, 중복/지연/유실/재접속을 검사한다. 성공 흐름에 상태 직접 주입이나 단독 강제완료를 사용하지 않는다. 화면의 역할/상태/다음 행동과 원인별 제한 로그를 제공한다.

실제 Quest 두 대의 조작감·연결 지연·양안 시인성·프레임 성능은 미검증이다. 에디터 캡처와 모킹은 실기기 플레이 결과로 취급하지 않는다. 외부 업로드는 총괄이 담당한다.

## 재생성

Tools/SquishySquad/build_coop.ps1은 전용 SquishyVerify/TempSquishyCoopSDK 및 Unity6000.1.9f1을 사용한다. 실제 SquishyCoopMarkers.Build→최신 SquishySquadArt.Apply로 장면을 생성하고 Assets/Port/SquishyCoop/Sources.json 순서로 합성한다. 기존 솔로 릴리스와 캠페인은 이 경로에 합성되지 않는다.

## 최종 로컬 준비 상태

2026-12-10 **release-ready**. 모든 필수 로컬 검증이 통과했다. ZIP은1044201바이트, SHA-256 `564da73a73b1e92269e4c1d73d2affb0f1f79c9d8fe1bdd7330e5b9bb1e0b538`다. 실제 Quest2대 플레이는 미검증이다.

최종 ZIP 추출 소스의 독립2VM 시험5개와 공식Luau컴파일exit0을 확인했다. Windows/Android native BuildReport는 각각Succeeded/오류0/경고0이며 각 보고서의번들SHA와 ZIP내번들SHA가 정확히 같다. SDK진행로그의BuildFinishedFailure표기는 이 각플랫폼 최종보고서 및동일바이트와 대조했다. `native-build-reports.json`과 `package-audit.json`에 근거가 있다.

동결아트64파일은 원본과실제빌드복사본이모두SHA일치한다. Ally는6700정점/3072삼각형을재사용하며 동결메시의모든위치·색·삼각인덱스가최종두번들에정확히일치한다. 각파트너볼앵커에서2.5cm이내노랑표면이있고5.5cm주변노랑정점312개씩을확인했다. 열린테두리CoopTouchPanel·방어막·필수준비/역할오브젝트와내장폰트,각판의GUI/DepthText셰이더queue3000/ZTestLEqual/ZWriteOff/글리프atlas참조도확인했다.
