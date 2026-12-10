# Tower Climb 2.0.0-coop-qa

2026-12-10 로컬 패키지 준비 완료. 두 사람이 서로 다른 역할을 수행하는 독립 협동 맵이며 maxPlayers=2, CUSTOM=7이다. Quest 두 대 실기기 플레이는 미검증이다. 외부 업로드는 총괄 담당이다.

최종 ZIP은 `C:/Users/USER/Single/GorillaTagPort/Exports/Tower-2.0.0-coop-qa/TowerCoopPort.zip`이다. 크기는 385,684 bytes, SHA-256은 `5b55a48d348c1ef995ccdf44d16de86f547b4ef7392e5d30294af7d52521b09a`다. 실제 CUSTOM 원문 SHA-256은 `cc7e52091d3a6be4a1df39a79a9629a21a24925ed0c6e6d4dfd9e112099d3d31`이다. 원문은 원래 CR/LF를 포함해 원본 합성·package.json·Windows/Android 번들 내 TextAsset과 정확히 일치한다.

## 두 사람의 플레이 순서

1. Virtual Stump에서 CUSTOM을 선택하고 두 사람이 입장한다. 둘 다 초록 시작 구역으로 걸어가면 A/B 슬롯과 HOLDER/CLIMBER 역할을 받는다. 한 명은 파트너 대기 상태다.
2. HOLDER는 아래 파란 패널에 어느 손이든 계속 접촉한다. 초록 발판이 실제로 나타나고 충돌이 활성화된다. CLIMBER는 열린 발판을 짚고 올라간다.
3. CLIMBER가 정상의 금색 잠금 패널을 손으로 유지한다. 이때 HOLDER가 여전히 아래 패널을 유지해야 잠금이 승인된다. 길이 잠기면 HOLDER도 올라간다.
4. 두 사람 모두 민트 정상에 도착해야 공동 체크포인트가 된다. A는 왼쪽 A 패널, B는 오른쪽 B 패널을 함께 유지하면 다음 탑으로 이동하고 역할이 교대한다.
5. 20·24·28개 발판의 세 탑을 함께 완료한 뒤에도 A/B 두 패널을 함께 유지하면 첫 탑에서 역할을 바꿔 재시작한다.

잠금 전 유지 해제나 추락은 두 사람을 현재 탑 시작점으로 복구한다. 파트너 이탈은 현재 탑 체크포인트로 복구하고 일시정지한다. 돌아온 파트너 또는 교체 파트너가 초록 시작 구역으로 들어오면 같은 탑을 재개한다. 하드웨어 버튼은 필요 없다. 시작/정상 안내판에 자신의 역할과 다음 행동, 파트너 대기·추적 소실·오류 안내가 표시된다.

## 재생성과 검증

공식 GT_CustomMapExample SDK 기반의 전용 `C:/Users/USER/Single/TowerCoopVerify`와 Unity 6000.1.9f1 + Android/Windows Build Support를 사용한다. TEMP/TMP는 이 프로젝트의 `TempTowerCoopSDK`다. `TowerCoopBuilder.Build()`가 별도 `Assets/Scenes/TowerCoopPort.unity`를 만들고 `TowerCoopArt.ApplyCoop(content)` 및 전용 스크립트를 합성한다. 기존 솔로/경주/캠페인은 이 릴리스에 합성하지 않는다.

저장소 루트에서 실행한다.

```powershell
& GorillaTagPort/Tools/TowerClimb/build_coop.ps1 -Step BuildAndExport
& GorillaTagPort/Tools/TowerClimb/build_coop.ps1 -Step InspectBuildReport
python GorillaTagPort/Tools/TowerClimb/check_coop_release.py GorillaTagPort/Exports/Tower-2.0.0-coop-qa/TowerCoopPort.zip
$env:TOWER_COOP_ZIP = (Resolve-Path GorillaTagPort/Exports/Tower-2.0.0-coop-qa/TowerCoopPort.zip).Path
python GorillaTagPort/Tests/test_tower_coop.py
```

Blender 모델 재생성은 `GorillaTagPort/Tools/TowerClimb/build_tower_coop.py`다. 원본은 같은 폴더의 `TowerCoop.blend`, 출력은 `Assets/Port/TowerCoopArt`다. 확정 아트 22파일의 hash는 `art-source-hashes.json`에 있다. 최종 아트 API SHA-256은 `286bc72c40948318dd7d188316b95e2fa59408a0a119382c96bdaefa112486ae`다.

## 완료 근거

- 최종 ZIP 추출 소스로 실제 독립 SDK 모양의 Lua VM 손·몸 입력 6테스트 통과. 세 탑의 필수 양측 기여·역할교대·공동완료·공동재시작, 단독 완료 방지, 잘못된 역할/먼 손 거부, 유지 해제/추적 소실, 파트너 교체와 권한 이양, 늦은 입장·중복/지연/유실·과거 snapshot을 검사했다.
- 최종 ZIP 추출 원문을 공식 luau-compile.exe로 컴파일해 exit 0을 확인했다.
- Unity 6000.1.9f1 SDK Validation 메시지 0건, BuildAndExport exit 0. 72개 발판의 단일 Renderer와 Collider 동시 토글·실제 ray 검사, 총 79개 Collider와 장식의 우회 Collider 0개를 확인했다.
- 두 실제 UnityFS 번들을 재파싱해 원문 TextAsset, 2인 CUSTOM 설정, 20/24/28 조건부 발판, 유지/잠금/확인 패널, 기본 폰트와 GUI/Depth Text Shader를 확인했다. ZIP CRC도 통과했다.
- 아트의 실제 빌더 검증 66문구 폭/높이, 기본 폰트·정면·양수 scale, Apply 2회와 collider/marker 서명, 8개 눈높이 캡처를 확인했다. 결과와 캡처는 `../../Reports/Tower/ART_REVIEW.md`와 `../../Reports/Tower/art-captures`에 있다.

SDK 로그에는 Windows와 Android 각각 `Build Finished, Result: Failure` 표기가 남는다. 이 표기를 성공으로 읽지 않았다. SDK의 동기 빌드 완료 경계에서 각 플랫폼의 현재 BuildReport와 원본 `.buildreport`를 보존했고, Windows/Android 모두 실제 `Succeeded`(숫자 1), errors 0, warnings 0이다. 별도 Unity `InspectBuildReport` 실행도 exit 0이다. 플랫폼별 JSON과 원본 보고서, SDK 로그를 함께 보존했다.

- `package-audit.json`은 최종 ZIP/양 플랫폼 감사다.
- `release-manifest.json`은 버전·bytes·hash·아트 hash·준비 완료 판정과 실기기 제한이다.
- `native-build-report-StandaloneWindows64.json`과 `native-StandaloneWindows64.buildreport`는 Windows 보고서다.
- `native-build-report-Android.json`과 `native-Android.buildreport`는 Android 보고서다.
- 실제 실행 로그는 `../../Reports/Tower/logs/coop-BuildAndExport.log`, `coop-InspectBuildReport.log`, `coop-packaged-tests.log`, `coop-packaged-luau-compile.txt`다.

ADB 연결 Quest는 0대다. 실제 두 헤드셋의 손 접촉 감각·네트워크 지연·양안 가독성·프레임 성능은 추가 실기기 확인 항목이다.
