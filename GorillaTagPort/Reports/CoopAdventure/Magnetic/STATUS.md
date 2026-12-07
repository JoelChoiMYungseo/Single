# CoopAdventure Magnetic 코드

2026-11-20. 최신 확정은 중앙 단일 다리다. 과거의 x±1.6 두 다리/길이8m 안은 폐기했다.

## 확정 좌표와 아트 계약

좌표는 PortOrigin 기준 맵 좌표다. parent CoopMagneticContent는 맵(0,0,8), CoopExitContent는 맵(0,0,70)이다. transform.localScale=1, BoxCollider.size로 충돌체 크기를 지정한다.

| 이름 | 맵 위치/범위 | 역할 |
| --- | --- | --- |
| CoopMagneticBridge | 중심(0,-.15,16), 크기(2.6,.3,6), 상판y0, z13~19 | 중앙 단일 다리. A고정/B통과 후 B고정/A통과에 같은 판 재사용 |
| CoopMagneticNearControl | (-3,1.2,10) | 근안 손판 |
| CoopMagneticFarControl | (3,1.2,24) | 건너편 해제·고정 손판 |
| CoopMagneticRetry | (-4.5,1.2,9) | 보이는 재시도 손판 |
| CoopMagneticStatus | (0,2.5,10) | 구역 안내 |
| CoopFinalBridge | 중심(0,-.15,76), 크기(2.6,.3,4), 상판y0, z74~78 | 최종 통로의 같은 협동 기믹 |
| CoopFinalNearControl | (-3,1.2,72) | 최종 근안 손판 |
| CoopFinalFarControl | (3,1.2,80) | 최종 반대 손판 |
| CoopFinalRetry | (-4.5,1.2,71) | 최종 재시도 손판 |
| CoopFinalStatus | (0,2.5,72) | 최종 안내 |

자력 합류는 맵(0,1.2,26), 최종 합류는 (0,1.2,81)이다. 최종 양손 장치와 합류는 출구 게이트z83 이전에서 해결하고, Friend target2(z82) 후 둘이 출구z85에 들어간다. 아트는 코드 마커 자식 Visual에 붙이며 Bridge의 local y+.15 보정으로 모델 상판을 y0에 맞춘다. 별도 손판 StateIdle/StateHeld/StateLatched/StatePaused 자식을 렌더 코드에서 표시한다.

## 구현과 API

- Assets/Port/CoopAdventure/Magnetic.txt에 순수 협동 상태와 Adventure id1 어댑터를 등록했다. 독립 tick/onEvent/PortNet을 만들지 않는다. snapshot 키20~23 총4행, 숫자 참가자ID, 밀집 rows/희소 validate·apply를 사용한다.
- A가 근안 손판에 0.6초 접촉하면 단일 다리를 고정한다. B가 건너 반대 손판을 0.4초 접촉해 첫 잠금을 풀고, 같은 손판을 0.6초 유지하면 다리가 열려 A가 건넌다. 역할은 최초 조작자와 동료로 정한다.
- 첫 잠금 이후 실패는 A근안/B건너편의 직전 구간 체크포인트를 유지한다. 1.5초 재시도 대기. Adventure.retry와 모듈 checkpointPosition(player) hook 연결을 공통 담당에게 요청했다. 파트너 누락은 보류한다.
- 최종 통로도 같은 모델을 재사용하며 Adventure.modules[1].exitOpen()와 finalOpen을 제공한다. 친구 투척/출구 성공은 공통 Friend 서비스와 캠페인 관리자가 판정한다.
- 빌더 진입점은 CoopMagneticBuilder.Build(parent), CoopMagneticExitBuilder.Build(exitParent)로 제공할 예정이다. 루트 빌더의 후자 호출을 총괄에 요청했다.

## 검증과 다음 행동

- 현재 단계는 계약 v1 연결과 구역 빌더 구현 중이다. 독립2VM·SDK·Export·Quest 확인은 아직 실행 전이다.
- 실제 Campaign+PortNet으로 두 역할·실패/직전 복구·반대 ID 권한이양·중도이탈/복귀·중복/지연/유실·최종 통로를 검증한다.
- 60~90초 첫 협동 성공은 배치·안내로 목표를 잡으며 실제 Quest 두 명의 소요시간과 기다림은 별도 기록한다.
