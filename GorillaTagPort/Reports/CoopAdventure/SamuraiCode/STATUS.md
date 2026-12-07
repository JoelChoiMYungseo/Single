# SamuraiCode — CoopAdventure

2026-11-26 Asia/Seoul. 사용자 범위 축소에 따라 안전한 저장을 마쳤고 캠페인 작업을 보류했다. 사용자가 우선 시험할 단독 게임은 Squishy Squad다.

## 저장된 구현

- Assets/Port/CoopAdventure/Campaign.txt — 단일 PortNet 기반 참가자 두 명의 준비·시작, 구역 진행, 공통 친구 상태, 체크포인트, 파트너 이탈 보류·복귀, 중도 입장과 공동 결과.
- Assets/Port/CoopAdventure/Boss.txt — 파트너가 강화한 친구의 방어막 적중 뒤 다른 참가자의 검 절단, 두 번째 패턴의 강제 역할 교대, 12초 약점 창과 현재 패턴 재시도.
- Assets/Port/CoopAdventure/EntryPoint.txt — 캠페인의 단일 tick/onEvent와 진단 로그.
- Assets/Port/CoopAdventure/CoopAdventureSources.json — 두 명 정원과 합성 순서.
- Assets/Editor/CoopAdventure/CoopAdventurePortBuilder.cs — 입구·마지막 통로·보스 판정면, 모듈 및 아트 빌더 합류.
- Tests/CoopAdventure/test_campaign.py — 실제 Campaign/PortNet/구역 조각을 독립 Lua VM에서 실행하는 캠페인·보스 회귀.
- Reports/CoopAdventure/CONTRACT.md — 최종 v1.2 API 및 좌표 계약.

## 마지막으로 실행한 검증

2026-11-20에 python Tests/CoopAdventure/test_campaign.py가 exit0이었다. 준비/시작, 파트너 이탈·복귀, 체크포인트, 두 보스 패턴과 역할 교대, 실제 검 자세 스윕 및 추적 복귀, 구출 상태 유지, 마지막 표적/두 명 도착 전제, 패킷 중복·지연·유실 및 낮은 ID 권한 이양을 확인했다.

이 테스트에서 앞 구역 완료는 관리자 API로 진행시켰고 최종 자력 통로의 exitOpen은 테스트에서 대체했다. 따라서 자력·세척·친구 강화/투척을 처음부터 끝까지 실제 입력으로 이어 플레이한 통합 검증은 남아 있다. 해당 구역의 물리 입력 검증은 각 담당 기록과 함께 확인해야 한다. 다른 담당이 이후 수정한 소스에 대한 캠페인 재검증은 이번 보류 시점에 실행하지 않았다.

캠페인 Unity 6000.1.9f1 SDK Validation, Android/Windows Export와 Quest 두 대 실기기 검증은 이 채팅에서 완료하지 않았다. 기존 Reports/Samurai/unity-sdk-validation.log의 PASS는 독립 Samurai 맵에 대한 결과다.

## 재개할 때 확인할 사항

- 최신 총괄 합의 좌표는 방어막 map(0,1.25,63) r1.45, 약점(0,1.2,61.5), 최종 친구 표적(0,1.2,82) r1.2, 출구 게이트(0,1.7,83)이다. 초기 아트 제안 좌표를 재사용하지 않는다.
- 최종 자력 통로는 near72/far78/finish79/bridge74–76로 합의했다. Magnetic 담당의 실제 소스·빌더가 이전 far80/finish81에서 갱신됐는지 대조한다.
- 코드 Build 다음 아트 Apply는 구역당 한 번 호출해야 한다. HoseBuilder 내부의 아트 호출과 루트의 Apply 호출 중복을 최종 합류에서 정리한다.
- 루트는 CoopBossArt.Apply/ApplyExit를 호출하며 보스 판정 마커는 루트가 만든다. 계약 서두의 optional CoopBossBuilder 언급은 현재 빌더 구조와 대조가 필요하다.
- 아트 상태 루트는 SDK 검색 가능하도록 활성 상태로 유지하며 런타임 visibility만 바꾼다. 각 상태의 자식 렌더러까지 실제 SDK에서 반영되는지 확인한다.
- 초기 입구부터 최종 통로까지 콜라이더·이동 동선, 조각 합성, 전체 snapshot 필드의 원자적 검증과 checkpointPosition(player) 역할별 복귀를 Unity/두 기기에서 확인한다.
- 8–12분 체험 길이와 두 사람의 대기 시간·조작감은 실제 플레이로 측정해야 한다.
- 이번 범위 축소 뒤 캠페인 추가 구현·내보내기·배포는 보류 상태다.

## 공통 및 아트 의존성

HandHit → MultiplayerCommon → Campaign → Magnetic → Hose → Friend → Boss → EntryPoint 순서다. Magnetic id1 keys20–29, Hose id2 keys30–39, Friend id3 keys40–49, Boss id4 keys50–59를 사용한다. Friend는 stage3/4/5, Magnetic은 stage1/5에서 작동한다. 친구 본체와 표적 아트는 SquishyArt, 수호 보스·약점·출구는 SamuraiArt 담당이다.

사용자 승인된 총괄 보고 대상은 01a17bb2-fec7-7d70-a4dd-6de38eaa65ea이며 이 STATUS 경로와 보류 상태를 보고한다.

2026-12-03 최소 컴파일 수정. 본인 소유 CoopAdventurePortBuilder.cs98행의 target-typed new에 곱셈을 적용한 표현이 실제 원본에도 남아 있었다. EchoArtVerify/art-final.log1523·TowerArtVerify/solo-art-preview.log2211·SurvivorArtVerify/solo-art.log2219에서 CS8310/CS8754를 확인했다. new(.53f,.24f,.20f)*2를 new Vector3(.53f,.24f,.20f)*2로 바꿨다. 캠페인 기능·설계·합성 작업은 계속 보류하며 이 변경은 에디터 컴파일 차단 제거만을 위한 것이다.
