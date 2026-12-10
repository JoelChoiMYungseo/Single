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

## 2026-12-10 최종 확정

실제 EchoDuoRelease.BuildInteractions를 재사용한 .codex/EchoArtVerify에서 Unity 6000.1.9f1 + Android 타깃으로 88개 검사 PASS, 종료 코드 0을 확인했다. 해당 Unity 프로세스는 종료됐다. [최종 파일 해시](ArtDuo/manifest.json)와 [검증 로그](ArtDuo/verification.log)를 보관한다.

상호작용 앵커 8개의 위치·회전·스케일·collider를 보존했다. 모든 글자는 LegacyRuntime과 기존 SDK GUI/Depth Text Shader를 사용한다. ASCII·정면·양수스케일을 검사했다. 36개의 W 3줄에서 상태판 글자 폭은 3.63m, 배경은 3.8m이며 역할판은 3.23m, 배경은 3.4m다. 두 슬롯의 RESUME/REPLAY 문구가 기존 .9m×.6m 패널 안에 들어간다.

기본 GUI/Text의 원거리 글자 투과와 중복 튜토리얼 겹침을 수정했다. 불투명판으로 글자 앞을 가린 캡처의 중앙 200×80 영역에서 뒤 글자 흰 픽셀이 0임을 확인했다. 신규 배경판·구간 표식에는 collider가 없다. Caller 원은 동일 transform에서 메시만 교체해 판정 반경2m와 맞췄다.

[입장](ArtDuo/media/entry.png), [2구간 역할교대](ArtDuo/media/handover.png), [슬롯1 역할](ArtDuo/media/role-1.png), [슬롯2 역할](ArtDuo/media/role-2.png), [안전장치](ArtDuo/media/switch-1.png), [공동 복구판](ArtDuo/media/consent.png), [파트너 복구](ArtDuo/media/recovery.png), [글자 가림](ArtDuo/media/depth-occluded.png)을 눈높이1.62m에서 촬영했다.

최종 API는 EchoDuoArt.Apply(content)다. EchoEscapeArt.Apply와 코드 담당의 BuildInteractions 뒤에 호출한다. 코드 담당은 후처리 뒤 consent 글자 fit/깊이재질을 덮어쓰던 할당도 제거했다.

소스는 Assets/Editor/EchoEscapeArt.cs와 EchoDuoArt.cs다. 생성 에셋은 Assets/Port/EchoEscape의 InstructionBacking.mat, DuoBoard.mat, DuoCallerCyan.mat, DuoRunnerAmber.mat, DuoCallerRing.asset, EchoDuoDepthText.mat 및 각각의 meta다. Apply에서 재생성한다.

캡처의 상태·패널 이동은 실제 코드 계약을 에디터에서 재현했다. 최종 SDK ZIP과 네트워크 판정은 코드 담당의 실행 결과를 따른다. Quest 두 대의 실제 시야·손접촉·프레임 성능은 미검증이다.
