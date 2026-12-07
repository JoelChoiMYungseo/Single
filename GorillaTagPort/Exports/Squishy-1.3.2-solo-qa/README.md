# Squishy Squad 1.3.2-solo-qa

1인용 수정 시험판이다. 기존 1.3.1의 몸통 집기·보유자 왼손 강화·던지기·자동전투·손 패널 재플레이 흐름에 몸통 표식, 읽기 쉬운 안내판과 단계별 도움말·진단 로그를 추가했다.

## 플레이 순서

1. Gorilla Tag에서 이 맵을 CUSTOM으로 열고 초록 화살표를 따라 들어간다. 로그에 BOOT build=1.3.2-solo-qa가 표시되는지 확인한다.
2. 오른손을 분홍 친구 몸통의 청록 표식 가까이 댄다. 집기 판정은 몸통 중심에서 .35m 미만이다.
3. 친구를 든 오른손에 왼손을 가까이 모은 뒤 두 손을 크게 벌린다. 접촉은 .23m 미만, 강화는 손 사이 .55m 초과다. BUFF 5s와 진동으로 확인한다.
4. 초록 전장을 향해 오른손을 앞으로 튕긴다. 너무 가까운 곳에 떨어지면 다시 집어 더 앞으로 던진다. 버튼을 누를 필요는 없다.
5. 초록 구역에 착지한 친구는 적을 자동으로 추적·공격한다. 레벨별 목표는 3·4·5마리다.
6. 클리어 후 앞에 나타난 작은 초록 손 패널을 손으로 쓸어 다음 레벨로 진행한다. 세 레벨 뒤에는 같은 패널로 재플레이한다.

## 진단 로그

로그는 [SINGLE QA] Squishy로 시작한다. 같은 대기·거절 메시지는 5~10초 간격으로 제한한다.

- OBJECT_MISSING이면 필수 이름과 현재 단계를 기록한다. 맵을 다시 불러와 확인한다.
- INPUT_BLOCKED/TRACKING_LOST이면 양손 위치를 확인한다. 추적 재개·긴 프레임·급격한 위치 점프를 던짐으로 해석하지 않는다.
- PICKUP_REJECT는 손과 몸통 중심 거리, BUFF_REJECT는 손 간격, THROW_REJECT는 보유 시간과 전방 손 속도를 남긴다.
- LAND_OUTSIDE는 착지 좌표와 전장 범위를 남긴다. ALLY_RECOVER는 맵 밖 친구의 복귀 원인을 남긴다.
- COMBAT_STALLED는 다음 적·거리·점수·무진행 시간을 남기며 화면에도 다음 행동을 안내한다.
- CLEAR/NEXT_LEVEL/REPLAY로 진행을 확인한다. RUNTIME_ERROR/RUN_STOPPED이면 로그를 저장하고 방에 다시 입장한다.

SDK와 에디터 검증, 모킹 시험 결과는 package-audit.json과 GorillaTagPort/Reports/Squishy/STATUS.md에 기록한다. 실제 Quest 조작감·양안 시인성·성능은 아직 미검증이다. 캡처는 Unity 에디터의 눈높이 재현이다.

## 재생성

공유 작업 폴더에서 Tools/SquishySquad/build_solo.ps1을 실행한다. 전용 SquishyVerify의 Unity6000.1.9f1과 Android Build Support를 사용한다. 전체 단독 Luau는 Assets/Port/SquishySolo/SquishySolo.txt이며 멀티플레이 합성기를 거치지 않고 직접 연결된다. 아트는 최신 SquishySquadArt.Apply로 적용한다.

## 최종 패키지 확인

최종 ZIP은 979,009바이트이며 SHA-256은 `81817ad36b45b423688891ad45317517379a6c44c4aac36bdbee59fc7f2580a0`다. package-audit.json은 두 플랫폼 번들·정확한 CUSTOM 소스·튜토리얼·몸통 표식·내장 폰트 참조 대조 결과다. 최종 ZIP에서 추출한 코드로 입력/거절/복구7테스트와 공식 Luau 컴파일을 통과했다.

내보내기 진행 로그에는 Windows/Android의 `Build Finished, Result: Failure` 표기가 남아 있다. 대조한 보고서는 최종 SDK PackageMap 뒤 저장된 SquishyVerify/Library/LastBuild.buildreport이며 마지막 Android AssetBundle 빌드다. 별도 Unity6000.1.9f1 실행의 BuildReport.GetLatestReport()는 `Succeeded`, 오류0·경고0을 반환했다. 이 결과는 Windows의 별도 BuildReport를 확인했다는 의미로 사용하지 않는다. 실제 Windows/Android 번들은 모두 새 아트·소스를 포함해 파싱됐다. 원본 보고서 요약은 native-build-report.json, Unity 확인 로그는 GorillaTagPort/Reports/Squishy/solo-build-report-1.3.2.log에 있다.

상태는 upload-ready다. 실제 Quest 플레이는 연결 기기가 없어 미검증이다.
