# Plunger Launch 아트 검토

## 2026-12-03 방향 정정

현재 목표는 독립 맵의 2인 역할분담 협동이다. 안전앵커를 유지하는 사람과 당겨 발사해 다음 정박점을 여는 사람이 구간마다 역할을 바꾸며 공동 목표를 진행한다. 코드 담당이 실제 손·좌표·조건·노드 계약을 확정한 뒤 그 계약으로 안내를 제작한다.

11월 27일 솔로 안내 아트는 검증 전 중단했다. 소스는 Tools/PlungerLaunch/Archive/SoloArt-20261127.cs.txt와 SoloArtReview-20261127.cs.txt에 보존했다. 11월 18일 저폴리곤 정비 터널과 소켓 FBX를 협동 공간의 기반으로 재사용한다.

- 소유 소스는 Assets/Editor/PlungerLaunch/PlungerLaunchArt.cs, 맵 전용 ArtModels/PlungerLaunch, Tools/PlungerLaunch의 아트 스크립트다.
- 검증 복사본은 .codex/PlungerArtVerify이며 전용 TMP/TEMP와 캡처 출력 폴더를 사용한다.
- 기존 Anchor_0~4, PortOrigin, AimMarker, HandPanel의 상호작용 이름·좌표·콜라이더는 보존한다. 새 협동 노드는 코드 담당 계약 후 표식을 배치한다.
- 상태판은 기본 폰트가 지원하는 ASCII 3줄·줄당36자를 기준으로 배경판·최대폭·정면·양수 스케일·눈높이 캡처를 확인한다.
- 첫 작업은 코드 담당과 안전앵커 유지·발사·역할교대·대기·실패복구·공동재시작 계약을 확인하는 것이다.

Unity 실행과 협동 아트 검증은 아직 진행하지 않았다. 실기기 2인 검증은 별도 결과를 기록한다.
