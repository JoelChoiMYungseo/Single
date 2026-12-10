# Magnetic Run 2인 협동 아트

2026-12-03 사용자 정정에 따라 독립 2인 역할분담 협동판을 현재 제작 대상으로 삼는다. 기존 솔로 안내 소스와 경쟁형 실험실 아트는 보존된 이전 작업이다.

- 실제 구현할 흐름은 한 명의 자력 장치 유지 → 동료의 다리 통과·반대편 잠금 해제 → 반대편 장치 유지로 역할 교대 → 두 명 합류다. 대기·현재 역할·복구·공동 재시작을 표시한다.
- 기준 자산은 MagneticLab 저폴리 산업 모델과 보존된 CoopAdventure/MagneticArt의 다리·손자국 장치다. 독립맵용 경로와 API로 재사용하며 새 캠페인 합성은 보류 상태다.
- 소유 경로는 Assets/Editor/MagneticCoopArt.cs, Assets/Port/MagneticRun/DuoArt/, Tools/MagneticRun/DuoArt/, Reports/Magnetic/ART_REVIEW.md와 본 파일이다. 최종 Apply API는 public MagneticCoopArt.Apply(Transform content)다.
- 코드 담당의 최종 마커 이름·접촉좌표·다리 크기·역할 상태·HUD 문자폭을 먼저 맞춘다. 상호작용 collider/marker의 transform과 이름을 유지하고 외형 및 안내만 적용한다.
- 검증은 .codex/MagneticArtVerify에서 Unity 6000.1.9f1과 전용 TMP/TEMP를 사용한다. 반복 적용, 콜라이더 보존, ASCII 폰트·정면·양수 스케일, 1.47m 눈높이 양쪽 역할 시야와 상태별 안내를 확인한다.
- 2026-12-10 로컬 아트 검증을 완료하고 동결했다. 실제 MagneticCoopBuilder.Build()와 반복 Apply, 콜라이더/마커 보존, 3개 열린 낙차, ASCII 기본 폰트·정면·글자폭·깊이 가림 검사가 PASS했다. 전용 Unity는 종료 코드 0으로 종료됐다.
- 최종 원본 파일과 해시는 DuoArt/ART_HANDOFF.json에 기록했다. Apply 소스 SHA256은 8EFC02E3687C9A0D552B679B8D646AE333887A768FE753A2C17E5973E5F33248다. 원본 모델/재질/생성 메시와 meta를 동기화해 코드 담당에 인계했다.
- 근거는 DuoArt/Unity-ArtReview.log와 DuoArt/media/의 눈높이 상태 캡처 8장 및 깊이 검증 2장이다. SDK Validation과 최종 Windows/Quest 패키징은 코드 담당이 이 동결본으로 진행한다.
- 실제 2인 Quest 조작·역할 교대·양안 UI·성능 검증은 남아 있다.

2026-12-10 코드 담당이 동결 아트를 포함한 SDK/Windows·Android 패키징과 번들 감사를 완료했다. 그래픽 담당도 저장된 ZIP 크기161,971바이트와 SHA256 2757c089de2e87315d475abc7e6ceed335cf822913e91f42c297f6fdea82b21a를 확인했다. 근거는 Exports/Magnetic-2.0.0-coop-qa/package-audit.json 및 README.md다. 로컬 패키지는 준비됐으며 두 Quest 실기기 검증이 남아 있다.
