# Magnetic Run 2인 협동 아트

2026-12-03 사용자 정정에 따라 독립 2인 역할분담 협동판을 현재 제작 대상으로 삼는다. 기존 솔로 안내 소스와 경쟁형 실험실 아트는 보존된 이전 작업이다.

- 실제 구현할 흐름은 한 명의 자력 장치 유지 → 동료의 다리 통과·반대편 잠금 해제 → 반대편 장치 유지로 역할 교대 → 두 명 합류다. 대기·현재 역할·복구·공동 재시작을 표시한다.
- 기준 자산은 MagneticLab 저폴리 산업 모델과 보존된 CoopAdventure/MagneticArt의 다리·손자국 장치다. 독립맵용 경로와 API로 재사용하며 새 캠페인 합성은 보류 상태다.
- 소유 경로는 Assets/Editor/MagneticDuoArt.cs, Assets/Port/MagneticRun/DuoArt/, Tools/MagneticRun/DuoArt/, Reports/Magnetic/ART_REVIEW.md와 본 파일이다.
- 코드 담당의 최종 마커 이름·접촉좌표·다리 크기·역할 상태·HUD 문자폭을 먼저 맞춘다. 상호작용 collider/marker의 transform과 이름을 유지하고 외형 및 안내만 적용한다.
- 검증은 .codex/MagneticArtVerify에서 Unity 6000.1.9f1과 전용 TMP/TEMP를 사용한다. 반복 적용, 콜라이더 보존, ASCII 폰트·정면·양수 스케일, 1.47m 눈높이 양쪽 역할 시야와 상태별 안내를 확인한다.
- 현재 단계는 방향 정정 기록과 코드 계약 맞춤이다. 실제 2인 Quest 조작·역할 교대·양안 UI·성능 검증은 남아 있다.
