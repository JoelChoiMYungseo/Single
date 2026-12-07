# Cart 협동 아트 검토

2026-12-03. 사용자 목표를 독립된 2인 역할분담 협동 맵으로 정정했다.

이전 CartSoloArt.cs와 CartSoloArtVerify.cs는 작업 보존 상태다. 솔로 릴리스·최종 Export 검증을 실행하지 않았다. 현재 독립 4인 경주 소스와 Blender 모델은 참고 기준으로 보존한다. 협동판은 별도 CartCoopArt API에서 기존 협곡·정비소·3개 게이트를 재사용한다.

## 구현 목표와 계약

공동 운반 목표에서 주행자와 전방 경로 개방자가 함께 기여하고 구간마다 역할을 교대한다. 두 슬롯, 조작 위치·이름, 역할별 손 동작, 공동 체크포인트·파트너 이탈/복구·재시작은 코드 담당과 확정한 뒤 실제 안내에 반영한다. 역할·자기 할 일·파트너 할 일을 ASCII 3줄×36자 상태판에 표시한다. 한 명의 파트너 대기/연습과 두 명의 공동 완료를 명확히 표시한다.

공식 README의 Hoverboard Area/Dispenser는 보드 영역과 지급기를 제공한다. 공동 탑승·원격 조향·운반 물리 연결은 문서에서 확인되지 않았으므로 그런 입력을 튜토리얼로 확정하지 않는다. 코드 담당의 SDK 검토에 따라 실제 제공되는 구역·손 접촉·보이는 판을 표시한다.

## 파일과 검증

- 그래픽 API 예정 파일은 Assets/Port/CartDownhill/Editor/CartCoopArt.cs다.
- 아트 자료는 기존 Tools/CartDownhill/CartDownhill.blend 및 Assets/Port/CartDownhill/Models를 재사용한다.
- 검증은 .codex/CartArtVerify 및 전용 CartArtTemp에서 Unity 6000.1.9f1로 실행한다.
- 실제 역할 상태를 배치한 눈높이 캡처, 기본 폰트 ASCII 지원, 줄 수·최대 폭, 양수 스케일, 판 정면 및 marker/collider 보존을 확인한다.
- 현재 협동 아트와 협동 SDK·Quest 실기기는 미검증이다. 코드와 접촉 계약을 확정하고 실행 결과로 이 기록을 갱신한다.

## 2026-12-03 코드 협동 계약

CartSolo는 보존·릴리스 제외다. 새 CartCoop는 공식 보드 주행자와 x=5.2 전방 보행로의 개방자가 공동 화물을 게이트 1/2/3으로 운반한다. 보드 소유/탑승/공유차량을 조작하는 SDK Luau API는 없다. 화물은 주행자 몸 뒤 시각 표시이며 파트너만 전방 스위치를 열고 주행자만 게이트를 완수한다. 체크포인트마다 역할을 교대한다. 아트 진입점은 CartCoopArt.Apply(content), 동적명은 CartCoopStatus, CartCoopRole_1/2, CartCoopReady_1/2, CartCoopSwitch_1/2/3, CartCoopBarrier_1/2/3, CartCoopCargo, CartCoopReplay_1/2다. 동적 텍스트는 ASCII 최대3줄×36자다. 코드 빌더의 충돌체/접촉 위치는 유지하고 아트는 가시적 표식·폰트·정방향/크기와 역할 안내를 보완한다.
