# Cart 협동 아트 최종 점검

2026-12-10. Cart 2.0.0-coop-qa 아트를 최종본으로 확정했다. 원본 프로젝트의 적용 API는 `CartCoopArt.Apply(content)`이며, 실제 `CartCoopRelease.BuildScene()`이 협동 접촉 오브젝트와 기본 Blender 아트를 생성한 뒤 호출한다. [파일별 SHA-256과 캡처 목록](ART_MANIFEST.json)

## 실제 구현

기존 저폴리곤 협곡·정비소·3개 게이트를 재사용했다. 입구에는 두 사람의 공동 화물 목표와 초록 참가 화살표를 표시한다. 화물 주행자는 파트너의 개방을 기다려 게이트를 통과하고, 경로 개방자는 보행로의 전방 스위치를 손으로 친다. 각 공동 체크포인트에서 두 역할을 바꾸며 낙하·시간초과는 공동 체크포인트 복구로 설명한다. 현재 역할과 파트너의 할 일은 코드의 3줄 상태·역할판을 사용한다.

준비·경로 개방·재시작 판과 장벽에는 같은 오브젝트의 메시·재질을 적용했다. 이 구조로 코드가 root와 개별 label의 위치·표시·충돌을 제어한다. 공동 화물 메시의 골드·청록 띠는 두 역할의 공동 목표를 나타낸다. 모든 신규 장식에는 Collider가 없다.

## 최종 필수 수정

- 기본 Font 재질의 글자 투과를 전용 `CartCoop/DepthText` 셰이더와 `CoopDepthText.mat`로 해결했다. ZTest=LEqual(4), ZWrite=0, 알파 블렌딩과 스테레오 인스턴싱 매크로를 사용한다. 공유 `font.material` 원본은 변경하지 않는다.
- 기본 LegacyRuntime 폰트의 ASCII 95자를 64px로 요청한다. 동적 판은 최대 3줄×36자로 맞췄다.
- 입구에서 겹쳤던 옆 보조판을 제거하고 하단 안내를 역할·교대·공동 복구 3줄로 통합했다.
- 잘렸던 개방자 보조판을 보행로 진행 방향으로 이동했다. 접촉 스위치·장벽 위치는 보존했다.

## 검사 결과

Unity 6000.1.9f1의 `.codex/CartArtVerify`에서 `CartCoopArtVerify.Integration`을 실행했다. TMP/TEMP는 해당 프로젝트의 CartArtTemp다. 실제 협동 빌더 생성 후 아트를 두 번 적용했고 종료 코드 0을 확인했다. [최종 Unity 로그](ArtMedia/Coop/unity-art-final.log)

| 항목 | 결과 |
| --- | --- |
| 최신 빌더 일치 | 현재 소스와 검증 복사본의 BuildScene~VerifyScene 동일. 후속 전체 파일 차이는 Export의 native BuildReport 수집 |
| 기본 아트·코드 지형 | Blender 9개 메시와 협동 보행로·도크·3개 잠금 장벽·3개 공식 보드 지급점 검사 PASS |
| 접촉 보존 | 모든 Collider와 Ready/Switch/Barrier/Replay/Cargo/PortOrigin 위치·회전·스케일 전후 동일 |
| 반복 적용 | CartCoopGuidance root 1개, 신규 시각 Collider 0개 |
| 스케일·폰트 | 양수 스케일, LegacyRuntime, ASCII 검사 PASS |
| 최대 문구 폭 | W 36자×3줄에서 메인 4.22m×0.44m, 역할 2.97m×0.31m로 배경 안에 수용 |
| 깊이 재질 | 대상 텍스트 전용 셰이더, ZTest=4/ZWrite=0, 원본 Font 재질과 별개임을 검사 |
| 눈높이 | 아래 8개 캡처 직접 확인. 글자 투과·입구 겹침·개방자 안내 잘림 해결 |
| 동적 표시 구조 | Ready/Replay/Barrier/Cargo의 root 단일 메시 유지. Ready/Replay/Switch 개별 label은 코드가 제어. 항상 표시하는 상태판 배경만 label 자식에 배치 |
| Unity 종료 | 전용 CartArtVerify Unity 프로세스 없음. 최종 실행 종료 코드 0 |

캡처는 Unity 에디터에서 역할판 위치와 교대·파트너 이탈 문구를 코드 계약에 맞게 배치한 화면이다. 실제 두 SDK 클라이언트의 네트워크 실행이나 Quest 플레이를 촬영한 결과는 아니다.

- [입구와 참가 안내](ArtMedia/Coop/integration-01-entry.png)
- [주행자 출발](ArtMedia/Coop/integration-02-start-runner.png)
- [경로 개방자](ArtMedia/Coop/integration-03-route-opener.png)
- [닫힌 공동 게이트](ArtMedia/Coop/integration-04-locked-route.png)
- [2구간 주행 역할 교대](ArtMedia/Coop/integration-05-role-swap.png)
- [파트너 이탈과 대기](ArtMedia/Coop/integration-06-partner-missing.png)
- [2구간 개방 역할 교대](ArtMedia/Coop/integration-07-role-swap-opener.png)
- [공동 재시작 판](ArtMedia/Coop/integration-08-shared-replay.png)

## 확정 파일과 합류

`Assets/Port/CartDownhill/Editor/CartCoopArt.cs` SHA-256은 `26c73ec12ee46c8be1c49a059d6a54576a3d0fa40c111b83a5fea878030b6a72`이다.

`Assets/Port/CartDownhill/Shaders/CartCoopDepthText.shader` SHA-256은 `d924fe0390f3508b1c1501af8b40c1cb32fe9e792dff7ab4cba37e01f1dbf047`이다.

전용 재료 Coop*.mat, CoopMeshes/*.asset, 셰이더·폴더·스크립트 메타 파일을 검증 복사본에서 원본 포트 프로젝트에 반영했다. 검증 소스는 Tools/CartDownhill/CartCoopArtVerify.cs와 verify_coop_art.ps1이다. 전체 파일별 해시는 ART_MANIFEST.json을 따른다.

코드 담당은 이 아트와 Shaders 폴더를 동기화한 뒤 같은 Apply API로 최종 SDK Export와 양 플랫폼 번들 감사를 진행한다. 실제 Quest 두 대의 보드 지급·손 조작·양안 시야·주행 성능은 실기기 확인이 남았다.

## 확정된 코드 협동 계약

CartCoop는 공식 보드 주행자와 x=5.2 전방 보행로의 개방자가 공동 화물을 게이트 1/2/3으로 운반한다. 보드 소유/탑승/공유차량을 조작하는 SDK Luau API는 없다. 화물은 주행자 몸 뒤 시각 표시이며 파트너만 전방 스위치를 열고 주행자만 게이트를 완수한다. 체크포인트마다 역할을 교대한다. 마지막 게이트 후 주행자 Finish와 개방자 sideDock 도착이 모두 필요하다.

동적명은 CartCoopStatus, CartCoopRole_1/2, CartCoopReady_1/2, CartCoopSwitch_1/2/3, CartCoopBarrier_1/2/3, CartCoopCargo, CartCoopReplay_1/2다. 동적 텍스트는 ASCII 최대 3줄×36자다. 역할판은 슬롯별 현재 역할에 따라 checkpoint spawn+(0,1.8,3.5) 위치로 이동한다. 초기 솔로·경주 자료는 보존된 과거 작업이며 이번 협동 아트 적용 경로는 별도 CartCoopArt다.
