# GorillaTagPort 작업 규칙

- 이 폴더는 Gorilla Tag 공식 `GT_CustomMapExample` 유즈맵 프로젝트다.
  `../My project/`는 원본 게임 참고용으로 보존한다.
- 게임별 맵 제작 전 `PORTING_STRATEGY.md`, 공식 `README.md`, `Luau/Docs.md`,
  해당 `Luau/types/`와 FunctionalityOverview 예제를 확인한다.
- 맵 콘텐츠는 Editor 빌더에서 생성하고, 공통 작업은 `Assets/Editor/PortBuildCommon.cs`에 둔다.
  플레이 규칙은 지원되는 SDK 컴포넌트와 Luau로 만든다. 원본 XRPlayer,
  GorillaLocomotion.Player, Auto Hand, Unity Netcode 런타임을 맵에 넣지 않는다.
- 빌더가 재실행 가능해야 한다. 기존 맵의 수동 편집을 덮어써야 한다면 먼저
  빌더 소스 또는 프리팹에 그 편집을 옮긴다.
- 매 변경마다 `PORTING_STRATEGY.md`의 해당 게임 상태와 `PORT_LOG.md`의
  변경·검증·제약·다음 행동을 갱신한다. 플레이 검증이 없으면 완료로 표시하지 않는다.
- Unity 6000.1.9f1 + Android Build Support에서 SDK Validation과 Quest Export를
  최종 확인한다. 다른 에디터에서의 컴파일은 구조 검증으로만 기록한다.
- 각 게임은 독립 맵으로 빌드·시험한다. 공개 배포 전에는 Quest에서 CUSTOM 모드의
  핵심 행동과 성능을 확인한다.
- 2026-11-20 사용자가 승인한 CoopAdventure는 네 루프를 한 판으로 연결하는 별도 2인 맵이다.
  Design/COOP-ADVENTURE-PRODUCTION.md에 따라 캠페인 관리자와 구역 모듈로 구성한다.
  이 캠페인에 대해서는 기존의 게임별 독립 맵 제작 단위를 적용하지 않는다.
