# 프로젝트 작업 가이드

이 폴더는 Unity `6000.2.6f2` VR 프로토타입 프로젝트다. 전체 폴더 구조, 씬과 에디터 빌더 메뉴, 현재 빌드 설정은 저장소 루트의 [`README.md`](../README.md)를 참고한다.

## 작업 시작

1. [`RULES.md`](./RULES.md)의 현재 유효한 제약을 읽는다. RULE-02(에셋 직접 편집)와 RULE-04(ProjectSettings 직접 수정)는 2026-08-24에 해제되었다. 기존 `.meta` GUID는 유지한다.
2. [`.claude/INDEX.md`](./.claude/INDEX.md)에서 작업에 맞는 도메인 문서와 스크립트 규칙을 찾는다.
3. `Assets/Scripts/Editor/`의 해당 씬 빌더와 `Assets/Scripts/<게임>/`의 런타임 코드를 함께 확인한다. 빌더 코드를 고쳤다면 에디터에서 해당 메뉴를 다시 실행해야 씬에 반영된다.

## 핵심 설계

- `Assets/Scripts/Core/PlayerRig.cs`가 게임 로직의 플레이어 참조 창구다. 이동 구현은 `ILocomotionDriver`로 연결한다.
- `Assets/Scripts/Editor/MakeAssetsUtil.cs`는 씬 빌더의 공통 생성 도구다. `AutoHandRigFactory.cs`는 Auto Hand 리그 생성을 담당한다.
- 프로토타입별 씬과 스크립트는 독립적으로 유지한다. 구체적인 게임 목록과 메뉴 경로는 루트 README에 있다.
- 프로젝트 패키지는 `Packages/manifest.json`, 에디터 버전은 `ProjectSettings/ProjectVersion.txt`를 기준으로 확인한다.

`HANDOFF.md`는 과거 작업 기록이므로 경로·상태·미해결 이슈를 현재 사실로 단정하지 않는다.
