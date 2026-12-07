# Samurai Bamboo 2인 협동판

2026-12-03. 사용자의 최우선 방향을 반영해 두 역할이 모두 필요한 독립 협동판으로 전환한다. 현재 단계는 구현 중이다.

- 기존 배포1.3.1-qa는1인 솔로였고, 11/27 SamuraiSolo 수정 작업은 보존 후 릴리스 대상에서 제외한다.
- 기존 Assets/Port/SamuraiRun.txt의4인 공동 생존 작업과 보류 CoopAdventure는 덮어쓰지 않는다.
- 새 소스는 Assets/Port/SamuraiCoop/SamuraiCoop.txt, 전용 빌더는 Assets/Editor/SamuraiCoop/, 도구는 Tools/SamuraiBamboo/에 둔다.
- 버전1.4.0-coop-qa, 정원2, 검증 프로젝트 SamuraiCoopVerify, 전용 TempSamuraiCoopSDK, 출력 Exports/Samurai-1.4.0-coop-qa를 사용한다.
- 실제 협동 루프는 방어막 담당만 검으로 방어막을 깨고, 동료인 약점 담당만 노출된 핵을 베어 처치한다. 세 웨이브 사이 역할을 교대하며 개별 강화 선택을 한다.
- 한 명일 때는 파트너 대기를 표시하며 진행·처치를 판정하지 않는다. 파트너 이탈/재접속/교체 시 현재 웨이브 체크포인트로 두 명을 복귀시키고 재개한다.
- PortNet을 재사용하되 공통 파일은 수정하지 않는다. 숫자ID·라운드세대·상태순번으로 복구하며 실제2VM의손/몸입력으로 두 역할·강화·클리어·패배·재시작을 검증한다.
- SDK/공식Luau컴파일/Windows·Android번들·아트/폰트 합류와최종ZIP감사까지 로컬에서 수행한다. Quest두대실행과 외부업로드는 별도이며 아직실행하지 않았다.
- 다음 행동은 협동 룰/표식 계약과 실제 입력 테스트를 구현하는 것이다.
