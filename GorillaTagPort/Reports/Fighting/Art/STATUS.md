# Fighting 협동 아트 상태

2026-12-03. 목표를 두 명 필수 공동 더미전으로 정정했다. 협동 구현 진행 중이며 코드 접촉계약 확정 대기 중이다. 기존 솔로 모델·가이드는 보존한다. 신규 릴리스 완성·Quest 통과로 표시하지 않는다.

소유 경로와 다음 작업은 ../ART_REVIEW.md에 기록했다. 전용 검증 경로는 .codex/FightingArtVerify, 임시폴더 ArtTemp다. 먼저 코드의 이름·좌표·역할교대·HUD 계약을 받고 협동 역할 표식을 실제 구현한다.

## 협동 아트 인계 완료

2026-12-03. 1.5.0-coop-qa 코드 계약으로 안내판4개·시작링2개·공동상태/입구배경·손판폰트를 실제 구현했다. API는 FightingTrainingCoopArt.Apply(content), 기존 환경 Apply 다음에 호출한다.

Unity6000.1.9f1 전용 .codex/FightingArtVerify/ArtTemp에서 최종 아트검사 PASS, 종료코드0. 마커/상호작용transform과collider 보존, 재적용, ASCII폰트/정면/양수스케일/문구폭을 확인했다. 현재 아트Unity는 종료했다. 실제카메라11장과 로그는 media/ 및 logs/Unity-Art.log, 전체해시는 source-hashes.json에 있다.

검증소스 SHA256 59a8e9cc9bd5b51e356930c60e42c197df86f0ea207521ce2cdaf0198ecbb4de. 코드담당이 최신소스/Coop생성에셋을 재복사해 최종협동 Export에 반영한다. 최종SDK/번들·두VM과 Quest 두 대의 플레이/성능은 코드·총괄 검증과 연결한다.

## 2026-12-10 최종 확정

아트 확정·실제 코드빌더 합류 검사 완료. 최종 API FightingTrainingCoopArt.Apply(content), hash d6dce3c6c5981f4255aaab250538272e462ef1d5fa30dac28a726b46a19ff050. CoopDepthFont.mat는 기존 GUI/Depth Text Shader를 사용한다. 코드 최종 저장씬과 아트 검사씬 hash a71075dff579beb3f855643b600bc6f4bec3809439c068952c2fc684fdea0f03 일치.

최종InspectRelease PASS/exit0, 깊이·폰트·문구폭·정면·양수스케일·협동초기문구·collider없는가이드·초기결과판숨김 확인. 기존Apply 보존검사도 PASS다. Art/Final-20261210/manifest.json과 logs/ 및 media/4캡처에 근거가 있다. 아트Unity 종료. 추가아트변경 없이 코드최종패키지에 합류하며 Quest실기기2대 확인은 남았다.
