# Squishy Squad 1.3.2-solo-qa

2026-11-26. **upload-ready**. 기존 1인용1.3.1 기준 수정 릴리스의 코드·최신 아트·SDK 내보내기·최종 ZIP 감사를 마쳤다. mod.io 전송은 총괄 담당이다. Quest 실기기 플레이는 미검증이다.

## 최종 산출물

- ZIP 절대 경로는 C:/Users/USER/Single/GorillaTagPort/Exports/Squishy-1.3.2-solo-qa/SquishyPort.zip이다.
- 크기는 979,009바이트다.
- SHA-256은 81817ad36b45b423688891ad45317517379a6c44c4aac36bdbee59fc7f2580a0이다.
- CUSTOM 소스 SHA-256은 b1b1f6986329cf3de74338045e2ac6188d3d23f5537f050a2b4c9e08563ae1d2다.
- maxPlayers=1, CUSTOM=7, Windows/Android 번들과 package.json을 포함한다. 새 전체 소스와 ZIP 스크립트가 정확히 같다.
- Exports/1.3.1-qa/SquishyPort.zip은 이전 배포 기준이다. Assets/Port/SquishyRun.txt의 1.4 공유판 및 CoopAdventure는 이번 ZIP에 포함되지 않았다.

## 변경 파일과 실제 동작

- Assets/Port/SquishySolo/SquishySolo.txt는 1.3.1 ZIP에서 분리한 전체 단독 소스다. 몸통 원점 .35m 오른손 집기, 보유자 왼손 .23m 접촉 후 양손 .55m 초과 벌리기, 5초 버프, 오른손 맵+Z 속도1.8m/s 초과·보유 .25초 초과 던지기, 초록 전장 착지·자동전투, 3/4/5처치와 손 패널 다음/재플레이를 유지한다.
- 단계별 도움말과 원인 로그를 추가했다. 필수 객체 누락은 시작을 막고 이름·대처를 보여준다. 추적 소실·긴 프레임·위치 점프가 던짐으로 해석되지 않도록 이전 샘플을 버린다. 전장 밖 착지는 재집기 안내, 맵 밖 친구는 복귀, 전투 정체는 다음 적·거리·시간을 남긴다. 거절/대기는5~10초 제한, 성공/전환은 즉시 기록한다. 예기치 않은 오류는 한 번 기록하고 해당 실행을 중지한다.
- 화면 도움말은 ASCII 영어, 최대3줄·줄당36자를 매 tick 테스트한다. 오른쪽 STATUS/HELP 판은 최신 아트의 (2.6,1.46,6.185), scale.08을 사용한다. 왼쪽 네 단계 안내와 몸통 청록 손바닥 표식도 반영했다.
- 기존 손 패널의 null 글꼴을 LegacyRuntime 내장 참조로 보완했다. 두 줄 SWIPE FOR/NEXT LEVEL 또는 SWIPE TO/REPLAY를 .58x.36m 안에 맞추고 정방향으로 배치한다. 패널은 첫 시작·플레이 중 숨기고 클리어 때만 표시한다.
- Assets/Editor/SquishySolo/SquishySoloRelease.cs와 Tools/SquishySquad/build_solo.ps1은 전용 SquishyVerify/Unity6000.1.9f1에서 전체 단독 소스를 직접 연결한다. 멀티 합성기는 거치지 않으며 버전/1인 설정/멀티·캠페인 혼입을 검사한다.
- Tests/test_squishy_solo.py와 Tools/SquishySquad/check_solo_release.py는 입력·거절·복구와 최종 패키지를 검증한다.
- 그래픽 담당 변경은 Assets/Editor/SquishySquadArt.cs, Assets/Port/SquishySquad/ 및 Tools/SquishySquad/build_art.py다. 아트의 상세 근거는 ArtSolo/ 및 ART_REVIEW.md에 있다.

## 실행한 검증과 근거

1. python GorillaTagPort/Tests/test_squishy_solo.py — 7테스트 통과. 실제 SDK 모양의 손/몸 위치를 움직여 세 레벨과 손 패널 재플레이, 필수 객체 누락/복구, 집기·짧은 당김·짧은 보유·속도 미달 거절, 추적/프레임/점프, 전장 밖 착지·재집기·친구 복귀·낙하 재시도, 전투 정체·로그 제한, 보호된 런타임 오류 중지를 확인했다.
2. 최종 ZIP의 package.json에서 추출한 실제 코드로 동일7테스트 재실행 — 통과. solo-packaged-tests-1.3.2.log.
3. 공식 luau-compile.exe로 최종 추출본 컴파일 — exit0. 추출본은 C:/Users/USER/Single/.codex/luau-runtime-check/Squishy-1.3.2-solo-packaged.luau다.
4. Tools/SquishySquad/build_solo.ps1 — 최종 아트 Apply·단독 연결·Unity6000.1.9f1 SDK Validation 메시지0, PC/Android ZIP 생성, 프로세스 exit0. solo-sdk-export-1.3.2.log.
5. python GorillaTagPort/Tools/SquishySquad/check_solo_release.py GorillaTagPort/Exports/Squishy-1.3.2-solo-qa/SquishyPort.zip — CRC·정확한 스크립트·1인 CUSTOM 설정·두 플랫폼 실제 UnityFS 파싱 통과. 새 튜토리얼 문자열·상태판·손 패널의 내장 폰트 참조, Ally 6,700vertex/3,072tri를 확인했다. 이전 몸통5,800vertex/2,672tri에 표식900vertex가 추가됐다. Exports/Squishy-1.3.2-solo-qa/package-audit.json.
6. 내보내기 진행 로그에는 Windows/Android의 Build Finished, Result: Failure 표기가 남았다. 최종 저장 BuildReport를 별도 Unity 실행으로 확인한 결과 Android Succeeded(열거값1), totalErrors0, totalWarnings0이며 종료0이었다. 두 플랫폼 ZIP 데이터는 새 아트·소스를 포함하는 실제 번들로 재파싱했다. 이 표기 차이를 숨기지 않고 native-build-report.json과 solo-build-report-1.3.2.log에 보존한다.
7. 최종 entry/pickup/landing.png를 눈높이 렌더로 확인했다. 입장 시 네 단계와 상태/도움말이 정방향·판 안에 표시되고 몸통 표식과 전장 경계가 보인다. 아트 담당의 상태별5개 추가샘플·9개 캡처와 글리프/영역 검사는 ArtSolo/에 있다. 캡처는 에디터 재현이다.

## 남은 확인과 업로드

ADB devices 결과 연결된 Quest가 없다. 실제 CUSTOM 입장, 컨트롤러 집기·당김 감각, 투척 거리와 양안 시인성, 프레임 성능은 사용자의 Quest 테스트로 확인해야 한다. 이번 작업은 로컬 수정·검증·ZIP 준비까지다. 업로드용 버전/절대경로/해시와 이 제한을 총괄에 보고한다.
