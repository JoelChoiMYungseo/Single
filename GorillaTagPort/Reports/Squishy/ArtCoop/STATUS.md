# Squishy 필수2인 협동 아트

2026-12-10 **아트 동결 완료**. 실제 코드 소유 SquishyCoopMarkers.Build(content)로 생성한 씬에서 최신 SquishySquadArt.Apply(content)를 반복 적용하고 Check/Capture 모두 Unity6000.1.9f1 종료0을 확인했다. 아래 초기 의존성은 해소됐다. 최종 파일·SHA-256은 [frozen-art-hashes.json](frozen-art-hashes.json)이며 코드 담당에게 최종 SDK/Export를 인계했다. 아트 검증 Unity는 종료됐다.

같은 날 코드 담당의 최종 로컬 패키지 합류도 완료됐다. Exports/Squishy-2.0.0-coop-qa/SquishyPort.zip은1,044,201바이트, SHA-256 `564da73a73b1e92269e4c1d73d2affb0f1f79c9d8fe1bdd7330e5b9bb1e0b538`다. 두 플랫폼에서 노랑 볼 각 앵커 주변312정점, 동결 메시의 위치·색·인덱스 전체 일치, 열린 손 패널/방어막/폰트/깊이재질과64파일 SHA 일치를 코드 담당이 감사했다. [최종 패키지 감사](../../../Exports/Squishy-2.0.0-coop-qa/package-audit.json) · [코드 최종 상태](../STATUS.md). 추가 아트 변경은 필요하지 않으며 Quest2대 실기기는 미검증이다.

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

당시 대기했던 실제 빌더는 Assets/Editor/SquishyCoop/SquishyCoopMarkers.cs로 인계받아 검증에 사용했다. 검증 복사본과 원본 빌더 SHA-256이 같다. 대체 스텁은 사용하지 않았다.

## 최종 파일과 적용 API

원본 포트 프로젝트의 다음 파일을 최종 빌드 복사본에 동기화한다.

- Assets/Editor/SquishySquadArt.cs
- Assets/Port/SquishySquad/ 전체와 .meta. 새 CoopShield·CoopTouchPanel FBX/메시, CoopDepthFont·슬롯 재질을 포함한다.
- 기존 공식 Assets/Shaders/3DText_WithCulling.shader. 아트는 이 셰이더를 재사용하며 원본을 편집하지 않았다.
- 코드 소유 Assets/Editor/SquishyCoop/SquishyCoopMarkers.cs

적용 순서는 SquishyCoopMarkers.Build(content) → SquishySquadArt.Apply(content) → 씬 저장이다. content는 실제 SquishyPortContent다. API 변경은 없다. 메인 씬의 단독·협동 스크립트 연결과 최종 저장·SDK 내보내기는 코드 소유 릴리스 빌더가 수행한다.

| 파일 | SHA-256 |
| --- | --- |
| SquishySquadArt.cs | e2c435b2e72d52b3208f5ea0d96fc377ae9d67c30eb8416cc3368b07adc1adb3 |
| SquishyCoopMarkers.cs | cdc79c8d8c30476429c40c037e05d6067e12f09413bd21c546714941f02eafa7 |
| CoopDepthFont.mat | 67a11e825b1b6c2f2676e410bebf42ec7b951c58bb4270e9b039345f762f7455 |
| CoopTouchPanel.fbx | abc41a65b8eb35b453c0f7248852a3ffea677573cdc0c0e6153bdba8e0bd5c63 |

## 최종 검증 근거

- 전용 .codex/SquishyArtCoopVerify, TempSquishyArtCoop를 사용했다. 명령은 Tools/SquishySquad/verify_coop_art.ps1 -Action Check, 이어서 -Action Capture다.
- 실제 마커 빌더와 Apply2회에서 객체 수, 상호작용 좌표·회전·스케일, 콜라이더 위치·크기·중심·enabled·trigger·layer가 보존됐다. Ready/Panel 계약과 Shield scale(18,2.8,.1)/Collider 없음, 중앙 손 이동 통로3개를 통과했다. 양 볼 앵커에서 실제 메시까지 최근접 거리는 각각 약8.95mm다. [geometry-check.txt](geometry-check.txt)
- 글꼴은 LegacyRuntime, 영어 ASCII다. 큰 HUD는3줄x36자, 각 역할판은3줄x20자이며 실제 렌더 경계와 글리프를 검사했다. 판 앞 글자와 양수 스케일·정면 방향을 확인했다.
- 기본 GUI 글꼴 재질을 깊이 테스트하는 공식 GUI/Depth Text Shader로 바꿨다. Queue3000, ZTest LEqual, ZWrite Off이며 역할 글자는 z3.965, 배경 앞면은z3.98로15mm 앞에 놓인다. 실제 카메라에서 글자 ON/OFF를 비교해 판 뒤에서는 렌더가 동일하고 앞에서는 달라지는 것을 확인했다. [visual-check.txt](visual-check.txt)
- 불투명 손 패널이 뒤 튜토리얼 하단을 가리는 결함을 확인해 같은 위치·스케일·판정의 열린 테두리 메시로 교체했다. 새 눈높이에서 하단 안내를 읽을 수 있음을 확인했다. 테두리는 전경 표식으로 일부 겹치지만 넓은 면으로 글자를 덮지 않는다.
- Check/Capture 모두 프로세스 종료0이다. [체크 로그](coop-art-Check.log) · [캡처 로그](coop-art-Capture.log). 상태 캡처12장은 눈높이1.62m, 추가2장은 역할판 앞/뒤 깊이 검사다.

| 캡처 | 내용 |
| --- | --- |
| [01](media/01-entry-partner-wait.png) | 입장·두 역할·파트너 대기 |
| [02](media/02-both-ready.png) | 양쪽 준비 패널·바닥표식. 이 에디터 샘플의 CIRCLES는 코드 담당이 실제 런타임에서 ZONES로 정정했다. |
| [03](media/03-carrier-and-partner-cheek.png) | 운반 중 파트너가 보는 노랑 앞볼 |
| [04](media/04-partner-charge-field-open.png) | 파트너 강화 후 열린 전장 |
| [05](media/05-role-swap.png) | 라운드2 운반/강화 역할교대 |
| [06](media/06-partner-left-paused.png) | 파트너 이탈·진행 보존 안내 |
| [07](media/07-checkpoint-restored.png) | 체크포인트 복구 안내 |
| [08](media/08-shared-progress.png) | 공유 전투 진행 |
| [09](media/09-team-clear-replay.png) | 공동 클리어·양자 재시작 |
| [10](media/10-sync-recovery.png) | 공유 체크포인트 동기화 |
| [11](media/11-missing-object.png) | 누락 객체 원인 안내 |
| [12](media/12-current-jobs.png) | 현재 운반자·파트너 할 일 |
| [13](media/13-role-panels-from-back.png) · [14](media/14-role-panels-front.png) | 역할 글자의 뒤 가림·앞 표시 |

이 캡처는 에디터에서 상태 문구와 말랑이 위치를 재현한 시각 검증이다. 실제 두 명 입력·네트워크 복구·SDK·플랫폼 번들·Quest 검증을 대신하지 않는다. 최종 SDK/Export와 패키지 원문/아트 대조는 코드 담당이 완료했고 근거는 이 문서 상단에 연결했다. Quest2대의 손 가림·조작감·프레임 성능은 실기기 확인이 남아 있다.
