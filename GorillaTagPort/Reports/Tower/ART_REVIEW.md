# Tower 협동 아트 합류 계약

2026-12-03 정정. 솔로 및 경주 안내는 기존 보존본에 한정한다. 새 독립 2인 협동 2.0.0-coop-qa가 릴리스 목표다. 안전패널 유지로 발판 활성, 정상잠금으로 안전확보, 두 명 합류 후 좌우 확인 패널, 다음 탑 역할교대를 읽을 수 있어야 한다. 역할/할일/대기는 최대3줄×36자 ASCII, 실제 built-in font 참조와 각상태의 눈높이 캡처를 검증한다. 세부 좌표와 API는 코드·그래픽 합류 메시지로 확정하며 새 TowerCoop 전용 파일을 사용한다.

## 확정 접촉과 적용 API

실제 기본 씬은 코드 담당의 TowerCoopBuilder.Build()가 만드는 Assets/Scenes/TowerCoopPort.unity다. 코드는 마지막에 TowerCoopArt.ApplyCoop(content)를 호출한다. 기본 구조 생성 뒤, 스크립트 합성/저장 전에 적용한다. root는 TowerPortContent다.

- stageX는 0/12/24, 정상 상면 높이는 13.5/16.1/18.7이다.
- HoldPanel_Ln은 (stageX-2.4,1.25,4.5)의 파란 유지 패널이다.
- LockPanel_Ln은 (stageX,topY+1.2,6.8)의 금색 정상 잠금이다.
- NextA_Ln과 NextB_Ln은 (stageX-1,topY+1.2,6.8), (stageX+1,topY+1.2,6.8)이며 각각 slot1/state.a와 slot2/state.b다.
- 모든 패널은 .66×.48×.14, 정면 -Z다. Label 이름은 패널 이름 뒤 Label이다. NextA/B는 실제 패널과 라벨을 코드가 함께 숨기거나 표시하며 아트가 별도 상시 확인 표식을 추가하지 않는다.
- 동적 발판 이름은 최종 합의한 1-based CoopStep_Ln_1..20/24/28이다. 코드·빌더·아트·검증을 이 계약으로 고정한다.

## 실제 제작한 그래픽

Tools/TowerClimb/build_tower_coop.py가 기존 Blender 모델링 함수를 재사용해 정적 발판 없는 CoopTower01/02/03과 정규화 CoopGrip을 생성한다. Blender 원본은 Tools/TowerClimb/TowerCoop.blend, Unity 출력은 Assets/Port/TowerCoopArt다. 원래 솔로/경주 Tower01/02/03을 덮어쓰지 않는다.

Assets/Editor/TowerClimb/TowerCoopArt.cs가 동적 발판의 기존 MeshFilter와 단일 MeshRenderer에 초록 상면/민트 모서리/짙은 녹색 측면 메시를 적용한다. 코드의 가시성 토글에 따라 발판 전체가 사라지도록 자식 Renderer를 두지 않는다. collider와 transform은 코드 값을 유지한다.

시작·정상 CoopStatus_Ln/CoopSummitStatus_Ln은 코드 문자열을 보존하며 ASCII 3줄×36자를 위한 배경판과 기본 폰트로 스타일링한다. 시작에는 홀더 유지→클라이머 잠금→둘 정상 합류→함께 확인/역할교대의 4줄 튜토리얼을 실제로 배치했다. 파란 유지 패널과 금색 잠금은 각각 명시적인 표식이 있다.

## 검증 진행

전용 복사본은 .codex/TowerArtVerify, TMP/TEMP는 하위 TempTowerArtSDK다. 원본의 소유 담당이 수정한 CoopAdventurePortBuilder.cs의 명시적 Vector3를 복사본에 동기화했으며 캠페인 Editor 소스를 포함해 실제 컴파일한다.

Tools/TowerClimb/TowerCoopArtVerify.cs의 BuildAndReview는 실제 TowerCoopBuilder.Build를 사용한다. 코드의 상태 문자열을 선택해 렌더하는 프레젠테이션 캡처이며 Unity에서 Luau 네트워크 실행을 모사한 결과로 표시하지 않는다. 파트너 대기/홀더/등반/잠금 후 합류/공동 확인/최종 재시작/추적 소실/필수 객체 오류와 최악 폭 36W×3을 검사한다. ApplyCoop 2회 재생성, collider·접촉 marker 보존과 동적 발판 단일Renderer도 확인한다.

## 2026-12-09 최종 아트 확정

Unity 6000.1.9f1 / Android에서 실제 TowerCoopBuilder.Build()와 BuildAndReview를 실행해 종료 코드 0을 확인했다. 마지막 실행 로그는 [Unity-coop-art-final-20261209.log](logs/Unity-coop-art-final-20261209.log), 검사 요약은 [review.txt](art-captures/review.txt)다.

- 6개 상태판에서 실제 상태문구 10종과 최악 폭 36W×3, 총 66개 폭/높이 검사가 통과했다. 기본 LegacyRuntime 폰트, Normal 스타일, -Z 정면과 양수 scale을 확인했다.
- ApplyCoop 2회 실행 후 collider의 크기·중심·활성·trigger·layer와 접촉 marker의 이름·위치·회전·scale 서명을 대조했다. 새 아트 collider는 0개다.
- 72개 동적 발판은 정규화 메시를 가진 Renderer 하나씩이며 상시 남는 발판 자식 Renderer가 없다. [길 꺼짐](art-captures/01-climber-wait-path-off.png)과 [길 켜짐](art-captures/03-climber-path-on.png)을 같은 눈높이와 구도로 확인했다.
- 첫 실행 캡처에서 시작 상태판이 첫 발판의 시야를 가렸다. 상태판만 (stageX+3.8,1.70,4.6)으로 이동해 보드 최소 x가 stageX+2.275가 되도록 수정했다. 기존 등반 footprint와 접촉 패널은 유지했고 같은 검사를 재실행해 통과했다.
- [입장 튜토리얼](art-captures/00-entry-tutorial.png), [파란 유지 패널](art-captures/02-holder-blue-panel.png), [정상 L1](art-captures/04-summit-confirm-L1.png), [정상 L2](art-captures/04-summit-confirm-L2.png), [최종 공동 재시작 안내](art-captures/04-summit-confirm-L3.png), [파트너 대기/복구](art-captures/05-partner-wait-recovery.png)를 확인했다. 캡처 카메라는 해당 바닥/정상에서 약 1.6m다. 상태판은 깊이 검사를 하는 기존 GUI/Depth Text Shader를 사용한다.

직전 중단의 TowerCoopRelease.cs CS0266은 코드 담당이 NativeReport.errors/warnings를 실제 BuildSummary와 같은 int로 수정했고 이 원본 파일을 동기화해 컴파일했다. 아트 검증의 Unity fake-null collider 조회 예외도 TryGetComponent로 수정했다. 해당 오류가 있었던 실행을 성공 근거로 사용하지 않는다.

아트는 여기서 동결한다. [art-source-hashes.json](art-source-hashes.json)에 최종 API·Blender 원본·생성 스크립트·검증 소스·모델·재질·메시와 meta의 SHA-256을 기록했다. 코드 담당은 Assets/Editor/TowerClimb/TowerCoopArt.cs와 Assets/Port/TowerCoopArt 전체 및 폴더 meta를 동기화하고 기존 빌더를 재실행하면 된다. 원본의 씬과 Luau·Export 설정은 그래픽 채팅에서 덮어쓰지 않았다.

검증용 Unity 프로세스는 종료했다. 코드 담당에게 파일/API·검사·캡처·종료를 인계해 최종 Export를 진행하도록 알렸다. 그래픽 검증은 Unity의 실제 생성 씬에 런타임 문구 샘플과 표시 상태를 적용한 프레젠테이션 검증이다. 최종 SDK/번들 결과와 네트워크 동작 검증은 코드 담당 기록을 따르며, 두 Quest의 실제 손 접촉·가독성·성능 확인이 남아 있다.

## 2026-12-10 최종본 재확인

아트 manifest22파일의 SHA-256이 현재원본과 모두일치하고 캡처8장이 보존돼 있음을 확인했다. 최신 TowerCoopBuilder는 기존 ApplyCoop 호출과1-based72발판 계약을 유지하며 검증복사본의 빌더와 바이트일치한다. API소스hash는 286bc72c40948318dd7d188316b95e2fa59408a0a119382c96bdaefa112486ae다. TowerArtVerify Unity프로세스0이며 아트완료/동결상태를 코드·총괄에 재인계했다. 아트재제작이나재검증이 필요한 변경은 발견되지 않았다. 최종SDK패키징은 코드담당의미완료범위이며 이아트검증을 ZIP완료주장으로 사용하지 않는다.
