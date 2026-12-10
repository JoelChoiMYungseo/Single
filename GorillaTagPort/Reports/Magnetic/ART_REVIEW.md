# Magnetic 협동판 아트/코드 합류

2026-12-03. 대상은 두 사람의 역할분담 협동 전용 2.0.0-coop-qa다. 솔로1.3.2와 개인경쟁 UI는 이번 산출물에서 제외한다.

3개 자력 다리의 원점은 map z8/28/48이다. 각 구역은 폭12, 길이20. 근안 손판(-3,1.2,base+2), 반대 손판(3,1.2,base+16), 다리중심(0,-.15,base+8), 크기(2.6,.3,6), 상판y0, 구멍base+5..11이다. 두 명이 교대로 같은 판을 유지한다. 합류는 (0,1.2,base+18). 참가 준비는 x±1.8,z4, 최종 공동출구와 재시작 구역은 x±1.8,z73이다.

코드 마커 MC_Bridge_1..3, MC_Near_1..3, MC_Far_1..3, MC_Retry_1..3, MC_Status_1..3, MC_Status, MC_Role_1/2, MC_Ready_1/2, MC_Replay_1/2. 콜라이더·마커는 코드 소유이며 그래픽은 별도 MagneticCoopArt.Apply(content)에서 모델/재질/표식/튜토리얼을 입힌다. transform.scale1·BoxCollider.size 사용. Bridge root MeshFilter/MeshRenderer를 유지하며 런타임 SDK setCollision/setVisibility로 전환한다.

동적안내는 ASCII 영어 최대3줄×36자. 한명일 때 파트너 대기, 각자의 홀더/이동 역할, 유지/교대/체크포인트 복구, 공동출구와 둘이 재시작이 보여야 한다. 내장 LegacyRuntime.ttf와 정방향 TextMesh가 필요하다. 그래픽 담당과 최종 모형·이름·캡처를 맞춘 뒤 최종ZIP을 확정한다.

## 2026-12-10 동결 아트 검증

현재 원본의 실제 MagneticCoopBuilder.Build()를 .codex/MagneticArtVerify에 동기화했다. 빌더와 아트 소스 해시가 원본과 일치한다. Unity 6000.1.9f1에서 적용 후 검사와 캡처를 실행했고 종료 코드 0을 확인했다. 전용 TMP/TEMP는 TempMagneticCoopArt이며 다른 게임의 검증 경로를 사용하지 않았다.

- 반복 Apply 후 아트 루트가 하나다. 모든 코드 소유 BoxCollider의 이름·위치·회전·스케일·중심·크기·trigger/enable 상태를 적용 전후 비교해 보존했다.
- 3개 다리의 메시 폭2.6m·길이6m가 코드 콜라이더에 맞는다. 초기 닫힌 다리의 수직 레이는 모두 y=-1.35m 안전 바닥에 닿아 틈이 메워지지 않았음을 확인했다.
- 모든 표시 글자에 LegacyRuntime.ttf와 전용 DuoDepthText.mat를 적용했다. 공식 GUI/Depth Text Shader의 ZTest LEqual로 장치 뒤 글자가 비쳐 겹치던 결함을 수정했다. 실제 가림판 전후 중앙 흰 글자 픽셀 수는 6,161→0이었다.
- 공통/구간 HUD에 36개의 W를 3줄씩 넣어 실제 렌더링 폭을 측정했다. 공통판3.89m/안전폭4.02m, 구간판4.86m/안전폭5.05m를 통과했다. 역할판 실제 문구폭은 1.37m/1.54m, 재시작 문구폭은1.99m로 각각 배경판 안에 들어간다.
- 1.47m 눈높이에서 파트너 대기·몸 준비 원·근안 고정·동료 건너기·반대편 고정·복구·둘이 재시작·최대 글자폭을 캡처했다. 문구는 ASCII이며 표시 글자의 스케일은 양수다. 앞/뒤 손자국 문구는 각각 정방향으로 배치한다.
- 준비/재시작은 발밑 원의 몸 진입이다. 재시작판은 STEP OUT, THEN BOTH RE-ENTER / THE GREEN REPLAY CIRCLES로 코드의 재진입 조건을 알린다.

## 최종 파일과 런타임 표시 계약

공개 API는 Assets/Editor/MagneticCoopArt.cs의 public MagneticCoopArt.Apply(Transform content)다. 실제 코드 빌더가 이를 호출한다. 모델7종·팔레트·재질·다리 생성 메시는 Assets/Port/MagneticRun/DuoArt/에 있으며, 재생성 소스와 편집 가능한 blend는 Tools/MagneticRun/DuoArt/에 있다. Blender 원본은 26개 메시, 3,940삼각형이다. [49개 파일·해시 명세](DuoArt/ART_HANDOFF.json)

손판의 <marker>_Idle / _Held / _Latched / _Paused는 각자 단일 MeshRenderer다. GameObject는 활성 상태를 유지하므로 SDK가 이름으로 찾고 setVisibility를 적용한다. MC_Bridge_1..3은 원래 코드 마커의 root MeshFilter/Renderer에 모델을 입혀 기존 setVisibility/setCollision 대상을 유지한다.

반대편 표시 전용 MC_FarStatus_1..3은 구역 원점 기준(-1.8,2.8,14), Y회전180도다. 코드 render가 현재 구간의 상태 문구를 이 이름에도 갱신하도록 코드 담당과 맞췄다. 이 표시는 접촉 판정에 참여하지 않는다.

글자 스케일은 기존 마커 transform을 유지하고 characterSize로 조절한다. 유효 world 글자 크기는 공통 HUD .024, 역할판 .022, 구간/반대편판 .030, 준비/재시작 .025, 손판 힌트 .031이다.

## 재현과 근거

실행 명령은 Tools/MagneticRun/DuoArt/run_review.ps1이다. 전용 복사본의 실제 빌더와 이 아트만 동기화해 MagneticCoopArtReview.Run을 실행한다. [Unity 검사 로그](DuoArt/Unity-ArtReview.log)

- [파트너 대기와 역할판](DuoArt/media/01-partner-wait.png)
- [준비 몸 진입 원](DuoArt/media/02-both-ready-circles.png)
- [근안 고정자](DuoArt/media/03-near-holder.png)
- [건너는 동료](DuoArt/media/04-partner-crosses.png)
- [반대편 고정과 역할 교대](DuoArt/media/05-far-holder-swap.png)
- [체크포인트 복구](DuoArt/media/06-checkpoint-restored.png)
- [공동 재시작](DuoArt/media/07-joint-replay.png)
- [최대 3×36 글자폭](DuoArt/media/08-hud-36-wide.png)
- [가림 전](DuoArt/media/09-depth-visible.png) · [가림 후](DuoArt/media/10-depth-occluded.png)

이 캡처의 상태는 표시 검증용으로 설정했다. 협동 입력·네트워크·SDK 패키지 검사는 코드 담당 결과와 합쳐 확인한다. Quest 두 대의 실제 손 도달·역할 교대·양안 가독성·성능 확인이 남아 있다.

## 로컬 패키지 합류 확인

2026-12-10 코드 담당이 최종 SDK·양플랫폼 내보내기와 번들 감사를 완료했다. 최종 ZIP의 아트 인계 명세·내장 폰트·깊이 재질·반대편 HUD·다리 메시/콜라이더를 감사한 기록을 받았고, 그래픽 담당은 실제 저장 ZIP의161,971바이트 및 SHA256 2757c089de2e87315d475abc7e6ceed335cf822913e91f42c297f6fdea82b21a가 기록과 같은 것을 확인했다. [패키지와 검사 안내](../../Exports/Magnetic-2.0.0-coop-qa/README.md) · [번들 감사](../../Exports/Magnetic-2.0.0-coop-qa/package-audit.json)
