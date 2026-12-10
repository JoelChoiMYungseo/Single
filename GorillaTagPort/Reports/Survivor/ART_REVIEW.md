# Survivor 2인 협동 아트 계약 정정

2026-12-03. 최신 사용자 지시는 두사람 역할분담이 필수인 독립협동맵이다. 기존 solo 아트·소스는 보존하고 신규 SurvivorDuo 소스/전용빌드에 합류한다. 버전2.0.0-coop-qa, maxPlayers2.

## 확정 계약과 실제 구현

상대 씬은 Assets/Scenes/SurvivorPort.unity다. 기존 침엽수·등불·붉은 적 모델을 재사용하고 아래 아트를 실제 추가했다.

| 대상 | 코드 계약 | 아트 구현 |
| --- | --- | --- |
| 방어 | local(-3,0,10), 반경1.8. 몸통 y-.25 이상·몸통1.1m 이내의 양손을 .35m 이상 벌림. 3m 내 적 노출 | 외반경1.8m 초록 원과 GUARD 안내판. 고개·방향 조건을 추가하지 않는다. |
| 타격 | 노출 적만 오른손 궤적 .8m·속도 .8m/s 이상, 몸2.5m 이내 | STRIKER 안내판에 황금 적과 오른손 휘두르기, 웨이브별 역할교대 설명 |
| 구조 | 다운 위치2m 내, 양손간격 .4m 이하1.5초 유지 | SurvivorRescue_1/2를 초록 원 안 십자의 단일 MeshRenderer로 구성. 보조판에 2m·1.5초 표시 |
| 시작·복귀 | 두 사람 몸이 입구 x±3,z2..6에1초 | 초록 사각 경계와 두명 시작 안내. 이탈·추적손실 뒤 양쪽 복귀 및 같은 웨이브 체크포인트 안내 |
| 결과 | 공유 HandPanel(0,1.4,4), .66×.48×.14. 각자 손으로 쓸어 두 승인 | 마커·scale 유지. 호박색 렌더러, label +.09/Y180과 BOTH SWIPE 두 줄 |
| 상태 | 각자의 역할·공동 상태, ASCII3줄·36자 | 어두운 배경과 기본 폰트. SurvivorStatus local(0,2.55,1.1), Y180, fontSize48, scale .030 |

Apply API는 **SurvivorDuoArt.Apply(content)**다. 소스는 Assets/Editor/SurvivorArena/SurvivorDuoArt.cs이며 root **SurvivorDuoGuides** 아래 협동안내를 재생성한다. 구조 마커가 있으면 transform을 보존하고 메시를 교체한다. 신규 마커는 y=-20에 둬 코드가 표시·위치를 갱신하기 전 시야 밖에 둔다.

생성 아트는 Assets/Port/SurvivorArena/DuoArt/에 보관한다. 기존 단독판·협동1.4 소스와 공용 빌더는 그래픽 작업에서 수정하지 않는다.

## 검증과 수정

전용 .codex/SurvivorArtVerify, Unity6000.1.9f1와 전용 SurvivorArtTemp를 사용한다. 소유 담당이 수정한 실제 CoopAdventurePortBuilder.cs와 캠페인 Editor 소스를 함께 포함해 컴파일한다.

첫 실행에서 구조 마커 컴포넌트의 Unity null 처리로 MissingComponentException이 발생했다. 이 Apply 소스에서 명시적으로 컴포넌트를 검사하도록 수정했다. 다음 실행은 반복 적용·콜라이더/패널마커 보존·양수scale·ASCII36자 및 HUD/패널폭 검사 PASS였다.

해당 캡처에서 기본 Text 재질이 뒤쪽 글자를 관통해 표시하고 상태판이 입장 시야를 가리는 문제를 확인했다. GUI/Depth Text Shader의 전용 폰트 재질로 바꾸고 상태판을 위 표의 위치로 조정했다. HandPanelLabel은 fontSize48·scale.0185로 여백을 확보했다.

최종 검증은 실제 SurvivorDuoRelease.PrepareScene()을 호출한 조합으로 진행한다. Tools/SurvivorArena/SurvivorDuoArtVerify.cs의 화면 상태 배치는 아트 가독성 검사다. 게임플레이와 SDK 내보내기는 코드 담당의 검증 결과를 따른다. Quest 두 대의 실제 시야·손 접촉감·성능 확인은 남아 있다.

## 2026-12-09 최종 동결

아트 담당 범위의 구현과 에디터 검증을 완료했다. **SurvivorDuoArt.Apply(content)**의 SHA-256은 `F57314733744FB62AD6392810E44B8809D4B2661ED5D0B127B2B8E2ABB74A6A7`이다. 신규 안내 root는 SurvivorDuoGuides이며 구조 표식은 두 방향의 원·십자를 하나의 메시·렌더러에 합쳤다.

실제 SurvivorDuoRelease.PrepareScene()으로 2.0.0-coop-qa/maxPlayers2 씬을 준비했다. 반복 적용, 기존 콜라이더와 패널 마커 보존, 외반경1.8m, 기본 시야 밖의 구조 표식2개·각 단일 렌더러, ASCII36자·3줄 HUD, 양수scale과 패널 글자폭 검사 PASS, Unity 종료코드0을 확인했다. 해당 검증 프로세스는 종료했다.

깊이 폰트의 정확한 이름은 **GUI/Depth Text Shader**, 경로는 Assets/Shaders/3DText_WithCulling.shader, GUID는 `d4fbe1775ae8ff64caf3e3d51f30ae69`다. DepthFont.mat GUID는 `7c05135224eacd24897d1afd2d2a16fa`다. 실제 Material→Shader 연결을 로그로 확인했다.

[최종 로그](Duo/Art/unity-art.log), [아트 파일·해시](Duo/Art/source-hashes.json), [검증 조합 해시](Duo/Art/verified-inputs.json)를 저장했다. 생성 메시·재질과 .meta는 Assets/Port/SurvivorArena/DuoArt에 동기화했다. 검증 후 코드 담당이 BuildReport 감사 훅만 추가했고 PrepareScene의 아트 조합은 동일함을 diff로 확인했다.

[입장](Duo/Art/media/01-two-player-entry.png) · [방어원](Duo/Art/media/02-defender-circle.png) · [방어자 상태](Duo/Art/media/03-guard-status.png) · [타격자 상태](Duo/Art/media/04-striker-status.png) · [파트너 대기](Duo/Art/media/05-partner-wait.png) · [36자 최대폭](Duo/Art/media/06-max-hud.png) · [공동 패널](Duo/Art/media/07-result-panel.png) · [구조](Duo/Art/media/08-rescue.png) · [구조 측면](Duo/Art/media/09-rescue-side.png)

캡처는 눈높이1.62m·수직FOV61도에서 상태를 에디터에 배치한 가독성 증거다. 동적 Lua 표시·두 플랫폼 최종 번들 대조는 코드 담당에게 인계했고, 같은 동결 파일로 최종 내보내기를 시작했다는 회신을 받았다. 두 Quest의 실제 스테레오 시야·손 접촉·프레임 검증은 남아 있다.

2026-12-10 인계 확인. 동결 매니페스트의 모든 아트 파일 해시가 현재 원본과 일치한다. 최신 SurvivorDuoRelease.PrepareScene()의 메서드 본문도 검증 당시 복사본과 바이트 단위로 동일하다. 코드 담당의 SurvivorDuoVerify에 있는 아트 API도 F5731473…으로 일치한다. 아트 검증 Unity는 종료된 상태다. 그래픽 담당의 추가 변경 없이 이 동결본을 최종 인계하며, 최종 패키지·플랫폼 감사와 실기기 상태는 코드 담당의 STATUS를 따른다.

## 2026-12-10 최종 코드·번들 합류

동결 API F57314733744FB62AD6392810E44B8809D4B2661ED5D0B127B2B8E2ABB74A6A7와 양면 RescueCross 에셋9C0B26DC…를 전용 코드 검증 프로젝트에 그대로 동기화했다. 실제 SDK 최종 내보내기 종료0 및 Windows/Android BuildReport 각각 Succeeded/오류0·경고0, 두 번들 파싱과 객체·폰트·DepthFont GUI/Depth Text Shader의 ZTest4/ZWrite0을 확인했다. 최종 ZIP은 Exports/Survivor-2.0.0-coop-qa/SurvivorPort.zip, SHA256 13807ae0c756668c8c3e4433769880c3e7a27ce5054399f16f0c7e73b9cca844이다. 그래픽의 추가 변경 없이 로컬 패키지 준비 완료로 확정하며 두 Quest 실기기는 미검증이다. 상세는 STATUS.md와 출력 폴더의 package-audit.json/release-manifest.json에 있다.
