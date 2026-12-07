# Echo Escape 2인 역할 협동 아트

2026-12-03 KST. 최신 사용자 지시에 따라 독립 2인 역할 협동을 기준으로 전환한다. 솔로 1.3.2 작업은 보존 자료이며 최종 릴리스 대상에서 제외한다. 2~4인 동시 탈출의 이름만 바꾸는 방식으로 완료 처리하지 않는다.

- 기준 소스는 Assets/Editor/EchoEscapeArt.cs, Assets/Port/EchoEscape의 Blender 모델과 Tools/EchoEscape/build_echo_cave.py다. 솔로 안내 수정 소스는 .codex/EchoSoloArtArchive에 보존했다.
- 구현할 루프는 한 명이 오른손 소리 펄스로 길과 엄폐를 드러내고 다른 한 명이 이동해 안전장치를 작동하는 협동이다. 소리가 추적자를 유인하는 위험을 분담하고 구간마다 역할을 바꾼다. 상세 접촉 위치와 이름, 교대 및 복구 조건은 코드 담당의 계약을 따른다.
- 소유 경로는 EchoEscapeArt.cs, Assets/Port/EchoEscape, Tools/EchoEscape, Reports/Echo/ART_REVIEW.md 및 ART_STATUS.md다. 게임 규칙·네트워크와 공용 빌더는 코드 담당 영역이다.
- 검증 경로는 .codex/EchoArtVerify다. 눈높이 1.62m에서 입장·각 역할·안전장치·교대·파트너 대기·복구 상태를 캡처한다. ASCII 3줄/36자 배경판, LegacyRuntime 폰트, 정면 방향과 양수 스케일, 기존 상호작용 transform/이름/충돌 보존을 검사한다.
- 이전 검증 복사본의 CoopAdventure 편집기 코드가 컴파일 오류를 일으켰다. 그 파일은 원본에서 편집하지 않고 새 Echo 검증에서 관련 없는 편집기 소스를 제외할 예정이다.

확정 계약은 Caller 청록 원 (0,.03,z6/21/36), 몸 반경2m에서 오른손 펄스이며 Runner는 호박색 안전장치 (2.2,1.15,17),(-2.2,1.15,32),(2.2,1.15,47)에 몸2m 이내·손 .45m 이내로 접촉한다. Caller는 slot1→slot2→slot1로 교대한다. 마지막에는 두 명 모두 청록 출구에 도착한다.

새 API는 Assets/Editor/EchoDuoArt.cs의 EchoDuoArt.Apply(content)다. 코드 빌더가 기본 동굴 Apply와 EchoCaller_1..3, EchoSwitch_1..3, EchoRole1/2, EchoConsent_1/2 및 EchoConsentLabel_1/2를 생성한 다음 호출한다. 상호작용의 이름·위치·회전·스케일·콜라이더는 코드 계약을 유지한다. 시각 색, 기본폰트, 읽을 수 있는 배경판과 역할 표식만 연결한다. 색상은 코드 담당의 최신 CYAN/AMBER 계약으로 확정했다.

대기에는 파트너 필요를 표시하고, 완료 시 역할교대, 파트너 복귀 시 양쪽 동의패널 접촉 또는 체크포인트 동시진입으로 복구하는 안내를 쓴다. 동적 문구는 코드 담당이 입력하며 아트 검증기의 상태 캡처는 에디터 재현이다.

Tools/EchoEscape/EchoDuoArtVerify.cs는 실제 생성 씬에서 8개 상호작용 앵커의 transform·collider 보존, LegacyRuntime, ASCII, 양수스케일과 36개의 W 3줄이 배경 안에 들어가는지 검사한다. 컴파일 차단을 일으킨 CoopAdventure 파일은 소유 담당의 실제 수정본을 복사본에 갱신했다.

협동 완료, SDK 검증 또는 Quest 플레이 완료를 아직 주장하지 않는다.
