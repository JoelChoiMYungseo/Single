# Squishy 1.3.2-solo-qa 아트 반영

2026-11-26. 몸통 집기 표식과 정면 안내판의 소규모 보완을 구현했다. Unity6000.1.9f1 독립 복사본에서 빌드·시각 검증을 마치고 총괄에 전달했다. 최종 단독 스크립트·SDK 검증·ZIP 내보내기는 코드 담당이 이어받는다.

## 변경 파일과 적용

- Assets/Editor/SquishySquadArt.cs
- Tools/SquishySquad/build_art.py, SquishySquad.blend
- Assets/Port/SquishySquad/Models/Ally.fbx, Entry.fbx
- Assets/Port/SquishySquad/AllyMesh.asset, EntryMesh.asset
- Tools/SquishySquad/SquishySoloArtVerify.cs, verify_solo_art.ps1

최종 빌드에 위 소스와 Assets/Port/SquishySquad/의 최신 에셋을 복사한 다음 기존 SquishySquadArt.Apply(content)를 호출하고 씬을 저장한다. API 추가는 없다. 맵의 생성 빌더에서 이 호출을 재실행할 수 있다. 규칙 소스·공용 빌더·최종 ZIP을 이 그래픽 작업에서 편집하지 않았다. 검증된 씬은 .codex/SquishyArtSoloVerify/Assets/Scenes/SquishyPort.unity에 있으며 메인 씬의 최종 저장은 코드 담당의 단독 스크립트 연결과 함께 진행한다.

## 반영 내용

몸통 앞면에 청록색 손바닥 표식을 버텍스 색으로 구웠다. 기본 scale .5일 때 표식900개 버텍스가 모두 원점 .35m 안에 있다. 초기 root=(0,1,7)과 보유 root=오른손인 기존 단독 규칙에 맞춘 정적 안내다.

기존 캔디 안내판을 x=-2.5, y=1.48, z≈6.3으로 옮겼다. 글자는 z=6.185의 -Z 앞면에 놓고 양수 스케일·identity 회전으로 만든다. 마지막 줄의 판 내부 여백을 확보하고, 집기 시점에서 판이 중앙 시야를 가리지 않도록 첫 배치보다 왼쪽으로 조정했다.

판의 최종 표시는 다음과 같다.

| 구분 | 실제 영어 문구 |
| --- | --- |
| 릴리스 | SOLO  1.3.2-solo-qa |
| 집기 | 1  PICK UP WITH RIGHT HAND / Touch the blue body mark |
| 강화 | 2  BRING HANDS CLOSE, THEN SPREAD / Spread over 55 cm - powered for 5s |
| 던지기 | 3  THROW FORWARD / Into the green field |
| 다음 단계 | 4  AFTER CLEAR / Hit the hand panel for NEXT |

동적 SquishyStatus는 오른쪽 별도 보라 배경판으로 옮기고 글자 scale을 .030에서 .080으로 키웠다. 위치는 (2.6,1.46,6.185)이며 흰색 LegacyRuntime 폰트를 사용한다. 배경판 면은3.55x1.2m, 제목은 STATUS / HELP다. 중앙 말랑이와 전방 투척 시야를 비우고 입구 화면에서 왼쪽 조작판과 오른쪽 도움말이 함께 보이게 했다.

코드 담당의 동적 메시지 계약은 영어 ASCII 최대3줄·줄당36자(공백 포함)다. 각 줄을 newline으로 나눈다. 상세 진단 수치는 로그에 두고 화면에서는 짧은 상태·막힌 이유·다음 행동을 표시한다. 친구 보유/버프, 손 추적 소실, 객체 누락, 전장 밖 착지, 전투 정체의 다섯 예시를 이 계약으로 검증했다. 실제 게임 코드에서 메시지를 고르는 책임은 코드 담당에게 있다.

실제 빌드의 기존 언어에 맞춰 영어 ASCII를 사용하고 Unity 내장 LegacyRuntime.ttf를 명시했다. 정적 간판의 문자마다 글리프 지원을 검사한다. 제어 하드웨어 버튼 안내는 포함하지 않는다. 강화의 정확한 접촉·버프·던지기 판정과 진행/실패 진단 로그는 코드 담당 소유다.

## 검증

전용 .codex/SquishyArtSoloVerify를 사용했고 TEMP/TMP는 해당 프로젝트의 TempSquishyArtSolo로 지정했다. 코드 담당과 실행 시간을 조율했고 시각 검증 완료 후 Unity를 종료했다.

1. Blender4.3.2 재생성 종료0. [로그](../art-blender-20261126.log)
2. verify_solo_art.ps1 -Action Build 종료0. Apply2회 오브젝트 수, 콜라이더 목록, Ally 초기 위치·스케일 보존 검사 통과. [빌드 로그](solo-art-Build.log)
3. verify_solo_art.ps1 -Action Capture 종료0. 저장 씬을 새 Unity 프로세스에서 열고 눈높이1.62m 캡처9장 생성. 정적·동적 안내의 글리프, 방향·스케일, 판 내부 경계와 표식 반경 검사를 통과했다. [검사 결과](visual-check.txt) · [캡처 로그](solo-art-Capture.log)

| 시점 | 캡처 |
| --- | --- |
| 정면 입장 | [버전·전체 안내판·초록 방향](media/01-entry.png) |
| 안내판 접근 | [문자 방향과 하단 여백](media/02-guide.png) |
| 집기 접근 | [몸통 표식과 초록 전장](media/03-pickup-field.png) |
| 보유 상태 재현 | [몸통 표식 근접](media/04-held-body-mark.png) |
| 보유/버프 HUD | [3줄 상태와 다음 동작](media/05-hud-held.png) |
| 추적 소실 HUD | [손을 다시 보여 달라는 안내](media/06-hud-tracking.png) |
| 객체 누락 HUD | [오류와 재진입 안내](media/07-hud-object-missing.png) |
| 전장 밖 착지 HUD | [재집기와 전방 투척 안내](media/08-hud-outside.png) |
| 전투 정체 HUD | [상태와 다음 행동](media/09-hud-combat.png) |

캡처는 에디터에서 정적 배치와 보유 root 위치를 재현했다. 실제 컨트롤러 입력·손 가림·추적은 Quest에서 확인해야 한다. 안내판의 모든 단계를 읽는 검증은 입구와 안내판 접근 시점으로 수행했다. 집기 근접 시점에서는 판의 왼쪽 가장자리가 시야에 들어오며 말랑이와 전장 중앙은 보인다.

## 최종 빌드 인계

총괄 채팅에 변경 파일·API·검증 결과·Unity 종료를 보고했다. 동적 HUD 보완 후 최신 에셋·로그·9장을 다시 전달했고 코드 담당의 Export 대기를 해제하도록 알렸다. 코드 담당에게 최종 1.3.2-solo-qa ZIP에서 릴리스 문구, 네 단계 안내, 청록 몸통 표식, 읽을 수 있는3줄 HUD와 영어 폰트 포함을 확인하도록 요청했다. 코드 담당의 SDK/PC·Android Export와 실제 Quest 확인은 이 아트 검증과 별도 결과로 기록한다.
