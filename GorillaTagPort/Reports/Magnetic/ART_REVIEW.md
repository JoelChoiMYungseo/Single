# Magnetic 협동판 아트/코드 합류

2026-12-03. 대상은 두 사람의 역할분담 협동 전용 2.0.0-coop-qa다. 솔로1.3.2와 개인경쟁 UI는 이번 산출물에서 제외한다.

3개 자력 다리의 원점은 map z8/28/48이다. 각 구역은 폭12, 길이20. 근안 손판(-3,1.2,base+2), 반대 손판(3,1.2,base+16), 다리중심(0,-.15,base+8), 크기(2.6,.3,6), 상판y0, 구멍base+5..11이다. 두 명이 교대로 같은 판을 유지한다. 합류는 (0,1.2,base+18). 참가 준비는 x±1.8,z4, 최종 공동출구와 재시작 구역은 x±1.8,z73이다.

코드 마커 MC_Bridge_1..3, MC_Near_1..3, MC_Far_1..3, MC_Retry_1..3, MC_Status_1..3, MC_Status, MC_Role_1/2, MC_Ready_1/2, MC_Replay_1/2. 콜라이더·마커는 코드 소유이며 그래픽은 별도 MagneticCoopArt.Apply(content)에서 모델/재질/표식/튜토리얼을 입힌다. transform.scale1·BoxCollider.size 사용. Bridge root MeshFilter/MeshRenderer를 유지하며 런타임 SDK setCollision/setVisibility로 전환한다.

동적안내는 ASCII 영어 최대3줄×36자. 한명일 때 파트너 대기, 각자의 홀더/이동 역할, 유지/교대/체크포인트 복구, 공동출구와 둘이 재시작이 보여야 한다. 내장 LegacyRuntime.ttf와 정방향 TextMesh가 필요하다. 그래픽 담당과 최종 모형·이름·캡처를 맞춘 뒤 최종ZIP을 확정한다.

현재 아트 합류와 SDK/양안 Quest 가독성은 검증 전이다.
