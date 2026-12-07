# Tower 멀티플레이 작업

2026-11-19 최종 갱신. Tower 전용 구현·다중 VM·공식 Luau 컴파일·Unity 6000.1.9f1 SDK 검증을 완료했다. Quest 두 대 플레이와 총괄 통합 패키징·배포는 남아 있다.

## 구현한 경기

- 같은 맵에서 2~4명 등반 경쟁. 첫 탑 시작 구역에 2명 이상 모이면 3초 카운트다운 후 함께 출발한다.
- 권한자가 SDK Players의 현재 위치로 높이·정상·낙하를 판정한다. 위치를 별도 이벤트로 송신하지 않는다.
- 참가자별 현재 높이·최고 높이·완주 순위와 시간·낙하 복구 일련번호를 완전 snapshot에 저장한다. 낙하하면 해당 참가자만 현재 코스 시작점으로 복귀한다.
- 코스 제한은 180초다. 전원 완주 또는 시간 종료 후 결과 8초를 보여주고 다음 탑에 함께 입장한다. 20·24·28개 발판의 세 탑을 마치면 최종 결과 12초 후 첫 탑에서 재시작한다.
- 진행 중 입장자는 관전하며 다음 탑부터 참가한다. 5번째 플레이어는 관전한다. 이탈자는 남은 경기 완료 조건에서 제외한다. 시작 카운트다운에서 2명 미만이 되면 취소하고 다시 모집한다.
- 관전자·대기자의 맵 아래 추락도 시작점으로 복구한다. 완주자가 추락하면 정상 관전 위치로 복귀하며 순위를 유지한다.
- 같은 판정 샘플의 동시 완주는 정렬된 playerID 순으로 결정한다. UI는 실시간 높이 순과 고정 완주 순위를 함께 표시한다.

## 변경 파일과 정상 진입점

- Assets/Port/TowerRun.txt — 전용 PortNet 경기 lifecycle. 기존 솔로 소스를 교체했다.
- Assets/Editor/TowerPortBuilder.cs — 2~4인 경주 및 자동 다음 탑 안내. TowerClimbArt.Apply 뒤 안내 문구를 적용해 아트가 솔로 문구를 덮는 문제를 수정했다.
- Tests/test_tower_rules.py — 실제 공통 모듈과 전용 룰을 독립 Lua 런타임들에 로드하는 7개 회귀 테스트.
- Tests/TowerMultiplayerVerify.cs — 전용 Unity 검증 복사본에서 빌더·충돌·아트·합성·SDK 검사.
- PORTING_STRATEGY.md, PORT_LOG.md — 변경/검증/실기기 상태를 갱신했다.
- 필수 씬 반영 — 최종 통합 시 TowerPortBuilder.Build()를 재실행해 세 안내판·정상 패널 문구와 TowerRun.asset을 갱신한다. 코스 지형·콜라이더·Blender 모델의 변경은 없다. 검증 복사본의 같은 재생성에서 기존 충돌 서명을 확인했다.

## 공통 의존성과 통합

- 총괄의 MultiplayerSources.json을 사용한다. 합성은 HandHit → build=1.4.0-mp-qa → MultiplayerCommon → TowerRun이다. TrialCommon과 별도 Trial boot 후첨은 없다.
- PortNet.new, tick, onEvent, players, ready, isAuthority, publish, newRound, signal을 사용한다. 공통 파일은 Samurai/총괄이 관리하며 Tower에서 편집하지 않았다.
- 태그는 SingleTowerNet이다. publish는 헤더 1행 + 참가자 최대 4행, keys 1 및 101~104다. 실제 onSnapshot 수신의 sparse map을 직접 키/pairs로 읽고 전체 의미 검증 후 적용한다. 거부 시 false를 반환해 재동기화한다.
- GO 신호는 code=1, a=Vec3(raceSerial,stage,0), b=0, c=0이다. serial/stage/round 일치 때 로컬 카운트다운 위치 고정만 해제한다. 경주·순위·복구 상태는 snapshot에서만 적용하므로 신호 뒤 과거 snapshot이 완주 상태를 덮는 경로가 없다. 유실 시 RACING snapshot으로 복구한다.
- 스냅샷에는 phase, stage, course serial, 제한/결과/카운트다운 잔여시간, 경과시간, 완주 수, 모든 참가자 상태를 포함한다. 권한 이양은 마지막 완전 snapshot을 복구한다. 그 이후 아직 전달되지 않은 변화는 공통 계약에 따라 되돌아갈 수 있다.
- 최초 방 복구, 로비 재입장 term 및 낮은 ID 입장자의 상태 인수는 최신 공통 recovery donation 수정본을 사용한다. 한도는 공통 페이싱으로 14 events/s 이하, payload 10항목이며 숫자/Vec3만 경기 값으로 전송한다.

## 실제 검증과 결과

- python GorillaTagPort/Tests/test_tower_rules.py — 7개 PASS. Tests/check_exports.compose('Tower')를 재사용하므로 통합 합성과 같은 소스를 실행한다.
- 2명/4명 실제 독립 VM, 5번째 관전, 세 탑·재시작·낙하 개별 복구·순위/시간, 정상 바깥 무효, 제한 시간 종료, 카운트다운 취소, 중도 입장/퇴장, 손 추적 끊김, 로비 왕복, 권한 이양, 낮은 ID 무상태 입장자의 기존 경기 복구를 확인했다.
- 실제 wire codec으로 각 VM의 서로 다른 SDK Player 인스턴스를 전달했다. 지연/재정렬/중복/행 유실/GO 유실/과거 round GO와 전 권한자 패킷을 주입하고 상태 수렴 및 14 events/s 이하를 확인했다. 잘못된 게임 snapshot도 적용하지 않는다.
- 공식 .codex/luau-runtime-check/luau-compile.exe로 최종 합성 TowerMultiplayer.luau 컴파일 exit 0. 출력은 logs/Luau-compile.txt다.
- Unity 6000.1.9f1, Android target, .codex/TowerClimbVerify에서 TowerMultiplayerVerify.Run 실행 exit 0. 공식 SDK ValidateMap 메시지 0건, 20/24/28 발판·기존 콜라이더 서명·Blender 아트 루트·실제 합성 PortNet·build 1.4.0-mp-qa 및 maxPlayers=4 검사 PASS.
- 최종 SDK 로그는 logs/Unity-final-common-recovery.log다. 앞선 통합 합성 검사 로그는 logs/Unity-1.4.0-mp-qa.log다.
- SDK 실행 명령 — Unity.exe -batchmode -nographics -quit -projectPath C:/Users/USER/Single/.codex/TowerClimbVerify -buildTarget Android -executeMethod TowerMultiplayerVerify.Run -logFile C:/Users/USER/Single/GorillaTagPort/Reports/Tower/logs/Unity-final-common-recovery.log
- SDK 복사본의 MultiplayerCommon.txt와 검증 시 원본 바이트 일치를 확인했다. SHA256 0536e1fc9abac19b349d7c07d93cd958da01c79a173b58b8277a5a47e4f21355.

## 남은 확인과 배포

- adb devices 결과 연결 기기 0대. Quest 두 대 실기기 확인은 미실행이다.
- Quest CUSTOM 방에서 2~4명 동시 출발 편차, 상대 높이·완주 순서, 낙하 후 본인만 복귀, 3개 탑 자동 전환, 로비 왕복과 권한자 퇴장, 실제 손 충돌과 성능을 확인해야 한다. 네트워크 지연 시 snapshot UI/복구 지연이 있어 실측이 필요하다.
- 배포 기준 아트는 1.3.1-qa다. 최종 멀티플레이 package export·CRC/번들·패키지 원문 대조와 업로드는 총괄 통합 단계다. 이 채팅에서 새 배포 파일을 업로드하지 않았다.
- Tower 전용 코드상 현재 남은 차단 사항은 없다. 총괄이 통합 빌더 재생성과 패키징 후 실기기 검증을 이어간다.

## 해결한 중간 문제

처음 실제 VM 4개 시나리오 중 로비 재입장 term 불일치로 1개가 실패했다. 총괄/공통 담당에게 재현을 전달했고, 최신 공통 모듈에서 로비 왕복 및 낮은 ID 무상태 권한 인수 테스트가 모두 통과했다. 첫 Unity 시도는 임시 검증 조립이 준비되기 전에 실행되어 composed script 검사에서 중단했다. 이후 총괄의 실제 단일 합성 파일을 적용한 최종 SDK 검증은 통과했다.

## 2026-11-19 탈퇴 참가자 및 첫 활성 round 추가 회귀

- Tower snapshot의 참가자 식별자는 이미 Vec3 안의 숫자 playerID다. live Player 참조는 네트워크 envelope의 현재 송신자만 사용하고 게임의 보관 상태에는 넣지 않는다. 테스트 wire 검사에도 경기 payload에 live Player가 없음을 추가했다.
- 첫 참가 승인과 카운트다운 생성은 net:newRound() 다음 beginCourse() 순서다. 최초 활성 상태부터 round>0이며, 이후 취소 대기·결과 대기에도 해당 generation을 유지한다. 최초 round0 WAIT는 참가자가 없는 초기 상태다.
- 최초 카운트다운 중 참가자 탈퇴와 낮은 ID 신규 입장, 결과 대기 중 완주자 탈퇴 후 낮은 ID 권한 복구, 취소된 준비 대기의 기존 이탈자 상태 복구와 새 경기 시작을 추가했다.
- python GorillaTagPort/Tests/test_tower_rules.py — 최신 공통 모듈로 10개 PASS. phase 전환 직후 원격 완전 snapshot 도착까지 기다려 수렴을 확인한다. 테스트만 추가했고 Tower 런타임 소스 변경은 없다. 기존 Unity SDK 검증과 Quest 두 대 미확인 상태는 앞 기록과 같다.

## 2026-11-27 독립 1.3.2-qa 수정판 착수

실제 배포 기준 Exports/1.3.1-qa/TowerPort.zip은 maxPlayers=1, CUSTOM7, 407313bytes, SHA256 d26931ce38c4195625abd397de3961f8b6054c8e9ed690ff6426c4923e48039e다. 기존 멀티 TowerRun/빌더/테스트는 보존한다. 전용 Assets/Port/TowerSolo, Assets/Editor/TowerSolo, Tests/test_tower_solo.py 및 Tools/TowerClimb/solo 전용 도구에서 원본 단독 루프를 보완한다. 검증은 TowerSoloVerify/TempTowerSoloSDK, 출력은 Exports/Tower-1.3.2-qa다. 시작구역·등반·낙하재도전·정상·패널접촉 다음탑·최종 재플레이와 안내/진단을 먼저 구현한다. 그래픽 담당과 ASCII3줄×36자, 코드문구 보존·실제패널 위치·L3 재플레이 계약을 공유했다.

TowerSolo.txt에 전용 단독 lifecycle을 작성했다. 1.3.1의 시작/정상/20·24·28발판 좌표와 이동 설정·기록을 유지하며 최종 정상 재플레이를 추가했다. 패널 실제 박스에 양손 중 하나의 접촉/교차를 판정하고 추적 끊김·긴 프레임·손 점프 후 샘플을 버린다. 필수 코스 객체 검사, 상태/다음행동3줄 안내, 시작·실패·복구·정체·입력거절·예외 로그를 포함한다. 아직 테스트/패키징 전이다.

## 2026-12-03 그래픽 방향 정정 — 독립 2인 협동

최신 사용자 지시에 따라 Tower의 최종 목표는 발판·다리 유지 담당과 등반·안전장치 해제 담당이 체크포인트마다 교대하고 두 사람 모두 도착해야 완료하는 2인 협동이다. 저장된 솔로 아트 ApplySoloGuidance와 TowerSoloArtVerify는 보존하며 협동 릴리스 적용/Export 대상에서 제외한다. 기존 경주 소스도 별도로 보존한다. 그래픽 소유는 Assets/Editor/TowerClimb, Assets/Port/TowerClimb, Tools/TowerClimb 아트 도구와 Reports/Tower/ART_REVIEW.md다. 코드 담당이 확정한 접촉 이름·좌표·역할·3줄×36자 계약에 맞춰 ApplyCoopGuidance를 구현하고 .codex/TowerArtVerify/TempTowerArtSDK에서 눈높이 캡처·폰트·글자폭·collider/marker 보존을 검증한다. 직전 솔로 아트 시도는 복사본 캠페인 소스의 CS8310/CS8754로 중단되어 검증 완료 근거가 없으며, 해당 소스는 원본에서 수정하지 않았다. 상세 진행은 ART_REVIEW.md에 기록한다.

## 2026-12-03 최우선 방향 정정

새 릴리스 목표는 Tower 2인 역할분담 협동이다. 솔로 1.3.2와 2~4인 경주를 릴리스 대상으로 삼지 않는다. 기존 작업은 보존하고 별도 TowerCoop 소스·전용 빌드 경로에서 HOLDER 유지 → CLIMBER 정상 잠금 → 둘 합류 → 역할교대의 실제 협동 루프를 구현한다. 상세 소유 경로/복구/검증 계획은 COOP-DIRECTION.md다. 현재 최종 협동 ZIP은 아직 없다.

## 2026-12-03 실제 협동 루프 및 빌더 인계

TowerCoop.txt와 Tests/test_tower_coop.py의 실제2VM 입력 6개 테스트가 통과했다. 전체3탑·두 사람 필수유지/잠금/합류·역할교대·공동재시작, 단독/잘못된역할/먼손 거부, 추락·홀더추적끊김·파트너이탈/교체·권한이양·오래된snapshot과중복/지연/유실을 확인했다. TowerCoopBuilder.Build()가 새 Assets/Scenes/TowerCoopPort.unity를 생성한다. 최종 발판 이름은 1-based CoopStep_Ln_1..20/24/28이며 그래픽과 최종 합의했다. 모든 Hold/Lock/NextA/B 라벨 이름은 패널명+Label이다. 72개 조건부 발판은 단일 renderer와collider를 함께토글하고 초기false다. 빌더 파일/API를 그래픽 및 총괄에 우선 인계했다. 전용 TowerCoopVerify 복사본과 TowerCoopRelease SDK/번들 내보내기를 준비중이다.
