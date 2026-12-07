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

현재 Unity 임포트 및 실제 빌더 캡처를 진행 중이다. 결과와 소스 해시, 종료 상태는 최종 검증 뒤 이 문서에 추가한다. SDK 최종 Export와 두 Quest 실기기는 코드 담당/총괄의 별도 검증 상태에 따른다.
