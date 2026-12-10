# Plunger Launch 아트 검토

## 최종 협동 패키지 연결 — 2026-12-10

코드 담당이 [Plunger 2.0.0-coop-qa 로컬 패키지](../../Exports/Plunger-2.0.0-coop-qa/README.md)를 release-ready로 인계했다. ZIP 220,155바이트, SHA-256은 `5a192f7f75b4d4545edff66258ffb503e34ae1e443702b964de0d6324b8e83a9`이다. 아트 담당도 최종 파일의 해시·CRC·maxPlayers=2와 [생성 아트 해시 일치](../../Exports/Plunger-2.0.0-coop-qa/generated-art-hashes.json)를 확인했다.

코드 담당의 [패키지 감사](../../Exports/Plunger-2.0.0-coop-qa/package-audit.json)에서 양 번들의 필수 노드·기본 폰트·깊이 셰이더·0.019 패널 라벨과 동결 아트를 확인했다. 최종 추출 코드의 7종 2VM 회귀, 공식 Luau, SDK 메시지 0건, Windows·Android native 성공 근거는 패키지 README와 release-manifest.json에 있다. 이 로컬 패키지를 최종 협동 아트 합류본으로 연결한다. Quest 두 대 실기기 검증은 남아 있다.

## 2026-12-10 최종 인계 재확인

source-hashes.json에 기록한 모든 아트 소스·모델·생성 메시·재질의 SHA-256이 현재 원본 포트 프로젝트와 일치한다. 최신 코드의 PlungerCoopRelease.BuildScene 메서드도 실제 아트 검증에 사용한 복사본과 정확히 같다. 기존 Unity 종료 코드 0과 캡처 11개를 확인했고, 아트 검증 PID 25184는 종료 상태다.

아트 변경과 추가 Unity 실행 없이 이 버전을 최종 확정했다. 코드 담당에게 같은 Apply API와 확정 파일로 최종 패키징을 계속하도록 인계했다. 아트 차단은 없다. [재확인 기록](ArtCoop/handoff-20261210.json)

## 2026-12-03 방향 정정

현재 목표는 독립 맵의 2인 역할분담 협동이다. 안전앵커를 유지하는 사람과 당겨 발사해 다음 정박점을 여는 사람이 구간마다 역할을 바꾸며 공동 목표를 진행한다. 코드 담당이 실제 손·좌표·조건·노드 계약을 확정한 뒤 그 계약으로 안내를 제작한다.

## 확정된 협동 아트 계약

- 버전은 2.0.0-coop-qa이며 코드 빌더의 PlungerCoopRelease.BuildScene()으로 생성한 콘텐츠를 사용한다.
- 각 구간의 사용 소켓은 Anchor_0, Anchor_2, Anchor_4이며 z는 12, 28, 44다. 소켓 앞 안전패드는 x1.5, y1.3, z9.2/25.2/41.2에 표시된다. 오른손을 중심 25cm 안에 0.35초 유지하고 파트너가 정박점에 도착할 때까지 유지한다.
- 발사 담당은 지정 소켓에 오른손을 튕겨 흡착한 뒤 27cm보다 더 당겨 다음 정박점으로 간다. 초록 정박점 z18/34/51에 둘이 합류하면 공동 체크포인트와 역할교대가 열린다.
- 파란 손 실루엣은 CoopHoldPad의 기존 단일 Renderer를 사용한다. 지정 소켓은 STAGE 1/2/3, 비사용 소켓은 OFFLINE으로 표시했다. 표식의 부모 Transform·Collider를 바꾸지 않는다.
- CoopPanel1/2, CoopPanelLabel1/2는 코드가 표시·이동한다. 복구·최종 재시작은 각자 번호가 붙은 판을 손으로 쓸어 양측 확인한다.
- PlungerStatus의 3줄·36자 HUD는 코드가 눈앞 2.5m에 이동시킨다. CoopStatusBacking을 같은 회전과 local +Z 6cm 오프셋으로 함께 이동한다. 코드의 body 기준 높이 1.05m와 아트 배경 3.2×0.85×0.07m를 맞췄다.

## 적용 API와 소유 파일

코드의 BuildScene은 협동 노드를 만든 뒤 PlungerLaunchArt.Apply(content), PlungerCoopArt.Apply(content) 순서로 호출한다. 소스는 Assets/Editor/PlungerLaunch의 두 C# 파일이다. 아트 검증 진입점은 Tools/PlungerLaunch/PlungerArtReview.cs의 PlungerArtReview.Run()이다. 이 파일을 검증 복사본의 Assets/Editor/PlungerLaunch 아래에 복사해 실행한다.

기존 Blender 원본·FBX를 재사용했다. 안전패드 손 메시는 PlungerCoopHoldHand.asset으로 재생성한다. 글자는 LegacyRuntime.ttf를 명시하고 SDK의 GUI/Depth Text Shader를 쓰는 PlungerDepthText.mat에 ASCII를 미리 요청한다. 간판 뒤의 글자가 앞 표면을 뚫고 표시되던 문제를 이 재질로 수정했다.

11월 27일 솔로 안내 아트는 검증 전 중단했다. 소스는 Tools/PlungerLaunch/Archive/SoloArt-20261127.cs.txt와 SoloArtReview-20261127.cs.txt에 보존했다. 11월 18일 저폴리곤 정비 터널과 소켓 FBX를 협동 공간의 기반으로 재사용한다.

- 소유 소스는 Assets/Editor/PlungerLaunch/PlungerLaunchArt.cs, 맵 전용 ArtModels/PlungerLaunch, Tools/PlungerLaunch의 아트 스크립트다.
- 검증 복사본은 .codex/PlungerArtVerify이며 전용 TMP/TEMP와 캡처 출력 폴더를 사용한다.
- 기존 Anchor_0~4, PortOrigin, AimMarker, HandPanel의 상호작용 이름·좌표·콜라이더는 보존한다. 새 협동 노드는 코드 담당 계약 후 표식을 배치한다.
- 상태판은 기본 폰트가 지원하는 ASCII 3줄·줄당36자를 기준으로 배경판·최대폭·정면·양수 스케일·눈높이 캡처를 확인한다.
- 코드 담당과 안전앵커 유지·발사·역할교대·대기·실패복구·공동재시작 계약을 확정했다.

## 2026-12-09 재개

마지막 실제 협동 빌더 검증은 P1 SWIPE / TO RESTART 문구 너비가 0.64m로 패널 안전 폭 0.61m를 초과해 실패했다. 해당 협동 라벨 scale을 0.021에서 0.019로 줄였다. .codex/PlungerArtVerify에서 고유 PlungerTemp와 ADB 포트 5073을 사용해 Unity 6000.1.9f1 검증을 다시 실행했고 종료 코드 0으로 통과했다. 이 시점의 아트를 최종 확정해 코드 담당에게 인계했다.

## 최종 검증과 산출물

- 실제 PlungerCoopRelease.BuildScene()을 사용했다. 이후 두 아트 Apply를 반복 실행해 중복 생성이 없고 기존 상호작용 이름·Transform·Collider 직렬화 데이터가 같음을 확인했다.
- 모든 TextMesh의 명시적 기본 폰트·깊이 검사 재질·ASCII 지원과 모든 Transform의 양수 스케일을 확인했다. 벽 안내판의 정면과 배경판 안의 문자 폭·높이도 검사했다.
- 36개의 W를 3줄 넣은 상태판의 너비는 약 2.84m로 3.2m 배경 안에 들어간다. HUD 배경 하단 1.825m가 눈높이 1.67m보다 높아 전방 소켓의 중앙 조준선을 가리지 않는다.
- 실제 패널 문구 P1 SWIPE / TO RESUME는 약 0.54×0.21m, P1 SWIPE / TO RESTART는 약 0.58×0.21m로 0.66×0.48m 판 안에 들어간다. 밝은 역할색 바탕에 어두운 글자를 사용한다.
- [검증 체크](ArtCoop/checks.txt), [Unity 전체 로그](ArtCoop/unity-art-review.log), [소스·모델 해시](ArtCoop/source-hashes.json), [눈높이 캡처 11개](ArtCoop/media/)를 저장했다.
- 캡처는 Unity 에디터의 1.67m 카메라 렌더다. 유지자·발사자·파트너 이탈·복구·재시작 문구는 시각 QA를 위해 TextMesh에 대입했다. 실제 2VM 게임 루프와 최종 SDK/Windows·Android ZIP 검증은 코드 담당의 결과를 사용한다. Quest 두 대의 실제 입장·손 동작·파트너 인지·성능은 남아 있다.

| 캡처 | 확인 대상 |
| --- | --- |
| [입구](ArtCoop/media/01-entry.png) | 2인 협동 시작 안내와 좌우 역할판 |
| [유지 역할](ArtCoop/media/02-hold-role.png) | 파란 패드 유지·파트너 착지·합류 |
| [발사 역할](ArtCoop/media/03-launch-role.png) | 오른손 튕기기·27cm 초과 당기기 |
| [복구](ArtCoop/media/04-recovery-tutorial.png) | 파트너 대기·공동 체크포인트·양측 패널 |
| [소켓](ArtCoop/media/05-sockets.png) | 사용 소켓과 OFFLINE 소켓 구분 |
| [패드와 정박점](ArtCoop/media/06-hold-pad-and-dock.png) | 파란 손 실루엣·주황 소켓·초록 정박점 |
| [유지자 상태](ArtCoop/media/07-holder-status.png) | 자신의 역할과 파트너 목표 |
| [발사자 상태](ArtCoop/media/08-launcher-status.png) | 파트너 기여와 자신의 현재 행동 |
| [파트너 이탈](ArtCoop/media/09-partner-missing.png) | 대기와 양측 복구 안내 |
| [복구 판](ArtCoop/media/10-recovery-panel.png) | 번호·정면·안전한 글자 폭 |
| [재시작 판](ArtCoop/media/11-restart-panel.png) | 재시작 문구 잘림 수정 |

코드 담당의 최신 파일은 아트 검증 후 Export BuildReport 보존 기능이 추가되어 전체 파일 해시가 달라졌다. 검증에 사용한 BuildScene 메서드와 현재 메서드는 바이트 기준 문구가 일치한다. 두 빌더 파일 해시와 이 차이를 source-hashes.json에 기록했다.

아트 검증 Unity 프로세스 PID 25184는 정상 종료했다. 최종 API는 PlungerLaunchArt.Apply(content) 다음 PlungerCoopArt.Apply(content)이며 코드 담당이 같은 파일·생성 에셋으로 최종 패키징을 진행할 수 있다.
