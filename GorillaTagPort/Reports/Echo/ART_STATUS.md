# Echo Escape 그래픽 상태

2026-12-10 KST. 독립 2인 역할 협동 2.0.0-duo-qa 아트를 확정했다.

기존 보라색 동굴·펄스 엄폐물·추적자 모델을 재사용했다. 실제 EchoDuoRelease.BuildInteractions가 만든 청록 Caller 링, 호박색 Runner 안전장치, 공동 상태판과 슬롯별 역할판, 공동 복구/재플레이 패널에 EchoDuoArt.Apply를 연결했다.

전용 .codex/EchoArtVerify에서 Unity 6000.1.9f1 + Android 타깃 검증 88개 PASS와 종료 코드 0을 확인했다. 해당 Unity 프로세스는 종료됐다. 상호작용 8개 transform/collider 보존, LegacyRuntime, SDK 깊이 텍스트 재질, ASCII·정면·양수스케일, 36W 3줄의 배경 내 수용, 양쪽 RESUME/REPLAY 폭을 검사했다. 불투명판 뒤 글자가 가려지는 검사에서 중앙 200x80 영역의 흰 글자 픽셀이 0이었다.

최종 소스 두 개와 생성 에셋 6개/meta를 코드 담당에게 인계한다. 호출 순서는 EchoEscapeArt.Apply(content), EchoDuoRelease.BuildInteractions(content), EchoDuoArt.Apply(content)다. 파일별 해시는 ArtDuo/manifest.json, 로그는 ArtDuo/verification.log, 캡처는 ArtDuo/media에 보관한다.

상태별 문구와 패널 이동은 실제 코드 계약을 에디터에서 재현했다. 게임플레이·네트워크와 최종 SDK ZIP 검증은 코드 담당의 별도 기록을 따른다. Quest 두 대에서 실제 시야·손접촉·프레임 성능 확인은 남아 있다.
