# Squishy 필수2인 협동 아트

2026-12-03. 사용자 방향 정정에 따라 독립 Squishy Squad를2인 역할분담 협동으로 전환한다. 솔로1.3.2와 캠페인 통합 아트는 현재 릴리스·Export·업로드 대상에서 제외한다.

## 기준과 실제 구현 범위

- 재사용 기반은 Assets/Port/SquishySquad/의 분홍 말랑이·캔디 경기장·초록 전장과 SquishySquadArt.Apply(content)다.
- 이전 솔로 안내·아트 구현은 Reports/Squishy/ArtSolo/SourceArchive/의 소스 사본과 Exports/Squishy-1.3.2-solo-qa/ 산출물로 보존한다.
- 코드가 확정할2인 루프는 A가 말랑이를 잡아 들고 B가 볼을 당겨 강화한 뒤 A가 던져 공동목표를 해결하는 동작이다. 강화자와 투척자는 서로 다른 참가자이며 라운드마다 역할을 바꾼다.
- 아트는 운반/투척과 파트너 볼당김의 접촉 위치, 두 사람의 할 일·교대·대기/복구·공동진행을 실제3D 표식과 판으로 표시한다.
- 한 명일 때는 파트너 대기/연습으로 명확히 표시한다. 협동 완료·개인순위·PvP·4인 READY 안내를 섞지 않는다.

## 소유와 의존성

그래픽 소유는 Assets/Editor/SquishySquadArt.cs, Assets/Port/SquishySquad/, Tools/SquishySquad/ 및 Reports/Squishy/ArtCoop/다. 코드 담당 채팅은01a1e74e-9d58-7d51-af5b-000fecaa9bb6다. 역할과 접촉 앵커, held pose,2인 준비/재시작 마커·좌표·렌더 상태·버전명을 요청했다. 게임 규칙·공용 빌더·네트워크 소스는 그래픽에서 편집하지 않는다.

기존 SquishyStatus는 영어 ASCII 최대3줄·줄당36자를 지원하는 배경판이다. 코드와 상태/각자 할 일의 문자폭 계약을 확정한 뒤 역할판을 보완한다. 코드 담당의 새 규칙 경로는 Assets/Port/SquishyCoop/, 빌더는 Assets/Editor/SquishyCoop/, 버전은2.0.0-coop-qa다.

## 검증 계획

전용 .codex/SquishyArtCoopVerify와 전용 TMP/TEMP에서 Unity6000.1.9f1을 사용한다. 코드 담당과 Unity 실행 시간을 조율한다. Apply 재실행에서 객체·콜라이더·마커 변환 보존, 영어 폰트 전 글리프, 안내가 판 안에 들어가는지, 입구·보유·파트너 강화·교대/대기/복구 눈높이 캡처를 확인한다. 실제2인 입력·네트워크·SDK/ZIP·Quest는 담당 검증과 별도로 보고한다. 외부 업로드는 총괄 소유다.

## 확정 계약과 재개 지점

Ally root=(0,1,7), scale=.5, identity회전, 보유root=운반자오른손이다. 몸통집기반경.35m는운반자전용이다. 파트너노랑앞볼패드의앵커는root기준실제미터(±.155,.0075,-.245), 모델local(±.31,.015,-.49)다. 코드FriendModel과일치함을읽어확인했다. 파트너접촉.18m후추가.28m당김으로12초강화한다.

코드마커는 SquishyReady_1/2=(±1.3,.02,4),scale(1.3,.04,1.6), SquishyPanel_1/2=(±1.3,1.1,4),scale(.5,.5,.08)이다. 몸진입중심(±1.3,1.2,4),half(.65,2,.8),손반경.4를코드가소유한다. 역할판SquishyRole_1/2는아트가(±1.3,.55,3.965)에배치하며3줄x20ASCII/scale.055다. 큰SquishyStatus는3줄x36ASCII/scale.08을유지한다. 시각전용SquishyShield는(0,1.4,9),scale(18,2.8,.1),Collider없음이다.

2.0.0-coop-qa/양자준비·노랑앞볼·12초파트너강화·공동클리어후역할교대안내,슬롯색과낮은역할판,새정규화방어막메시를소스에작성했다. Blender4.3.2 CLI재생성은종료0이다. 기본빌더가Ready/Panel/Role/Shield를만든뒤기존SquishySquadArt.Apply(content)를호출한다. 아트는해당마커의Transform/Collider를보존하며역할TextMesh의시각위치·폰트만정한다.

재개시유일한미완료의존성은코드담당의실제standalone markerbuilder파일/API다. 두차례정확히요청했고총괄에도보고했다. 해당파일이저장되면검증복사본에가져와실제빌더로생성한씬에서Tools/SquishySquad/SquishyCoopArtVerify.cs의Check와Capture를실행한다. 새2인협동Unity·Quest검증은아직완료되지않았다.
