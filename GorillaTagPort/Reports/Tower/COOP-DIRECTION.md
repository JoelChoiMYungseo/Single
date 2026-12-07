# Tower Climb 2인 협동 방향 정정

2026-12-03. 사용자 최우선 목표는 각각 독립된 2인 역할분담 협동 게임이다. 기존 TowerSolo/1.3.2-qa와 2~4인 경주 TowerRun은 보존용이며 새 협동 릴리스/Export에서 제외한다.

- 기준 기술 — 공식 SDK Players 손/몸 좌표, GameObject.setCollision/setVisibility, 기존 PortNet 원자 snapshot 및 revision 있는 우선 신호를 재사용한다. 공통 모듈은 수정하지 않는다.
- 실제 루프 — 각 탑에서 HOLDER가 아래 안전 패널을 계속 접촉해야 20/24/28개 발판 길이 열린다. CLIMBER는 열린 길로 정상에 올라 정상 잠금을 손으로 유지해 영구 안전장치를 건다. 이후 HOLDER도 올라와 둘 다 정상에 도착해야 공동 체크포인트가 된다. 각자 확인 패널을 터치해 함께 다음 탑으로 이동하며 HOLDER/CLIMBER 역할이 교대한다. 세 탑 이후에도 양측 동의로 재시작한다.
- 실패 — 잠금 전 홀더 해제/추락은 두 사람을 현재 탑 시작 체크포인트로 복구한다. 파트너 이탈은 일시정지하고 현재 탑 시작으로 복구, 재접속/교체 파트너를 받은 뒤 재개한다. 한 명은 파트너 대기를 표시하며 협동 클리어하지 않는다.
- 소유 경로 — Assets/Port/TowerCoop, Assets/Editor/TowerCoop, Tests/test_tower_coop.py, Tools/TowerClimb/*coop*, Reports/Tower. 전용 TowerCoopVerify/TempTowerCoopSDK, Exports/Tower-2.0.0-coop-qa, 버전 2.0.0-coop-qa, maxPlayers=2.
- 검증 — 실제 서로 분리된 2VM SDK 위치 입력으로 유지·등반·잠금·홀더 합류·역할 교대·3탑·공동 재시작. 단독 완료 방지, 중도 입장·이탈·재접속·권한 이양·중복/지연/유실·오래된 snapshot 역전을 포함한다. 공식 Luau, Unity6000.1.9f1 SDK, Windows/Android 실제번들·폰트/아트·BuildReport를 검사한다. Quest 두 대 실기기는 별도 미확인으로 기록한다.
