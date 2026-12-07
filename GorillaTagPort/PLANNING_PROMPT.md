# 기획 프롬프트에 전달할 명령

아래 블록을 그대로 기획 담당 AI 채팅에 붙여 넣는다. 기준 파일은 이 저장소에 있다.

```text
너는 Unity VR 게임 10개를 Gorilla Tag Custom Map SDK의 유즈맵 10개로 변환하는 기획 담당이다.
원본 프로젝트는 C:\Users\USER\Single\My project 이고, 변환 프로젝트는
C:\Users\USER\Single\GorillaTagPort 이다. 원본을 직접 SDK ZIP으로 압축하는 계획을 쓰지 마라.

먼저 GorillaTagPort/PORTING_STRATEGY.md, PORT_LOG.md, AGENTS.md,
README.md, Luau/Docs.md, Luau/types/ 를 읽어라. 그다음 원본의
Assets/Scenes/START GameHub.unity 및 아래 10개 씬과 대응 C#을 조사해라.

1 Survivor: Assets/Scenes/Game1 tang.unity, Assets/Scripts/Survivor/
2 Samurai: Assets/Scenes/Game2 samu.unity, Assets/Scripts/Samurai/
3 Tower: Assets/Scenes/GAME3 tower.unity, Assets/Scripts/Tower/
4 Magnetic: Assets/Scenes/GAME4 Mag.unity, Assets/Scripts/Magnetic/
5 Echo: Assets/Scenes/GAME5 eho.unity, Assets/Scripts/Echo/
6 HoseCleaner: Assets/Scenes/GAME6 hose.unity, Assets/Scripts/HoseCleaner/
7 Plunger: Assets/Scenes/GAME7 plunger.unity, Assets/Scripts/Plunger/
8 Cart: Assets/Scenes/GAME8 cart.unity, Assets/Scripts/Cart/
9 Squishy: Assets/Scenes/GAME9 squishy.unity, Assets/Scripts/Squishy/
10 Fighting: Assets/Scenes/GAME10 fighter.unity, Assets/Scripts/Fighting/

각 게임마다 다음을 표로 작성해라: 원본 핵심 조작, 승리·실패, 필요한 에셋,
공식 SDK에서 확인된 대응 API/컴포넌트와 출처, SDK에 없는 기능,
플레이 감각을 유지하는 재설계안, 구현할 Editor 빌더/맵 씬/Luau,
Quest에서 직접 확인할 검증 기준, 배포 차단 조건.

현재 10개 독립 씬에 게임별 조작과 3단계 로컬 과제가 있다. 최신 구현·검증 상태는 PORT_LOG.md와 Exports/PLAY-AND-UPLOAD.md를 확인해라. Echo 마이크와 Fighting 네트워크 1:1은 미구현이며, Quest 입장·조작·클리어와 mod.io 공개 승인을 파일 생성과 구분해라. 게임당 독립 유즈맵 ZIP 하나로 계획해라.
원본 C# MonoBehaviour, XRPlayer, GorillaLocomotion.Player, Auto Hand,
Netcode 코드를 런타임 맵에 그대로 포함하는 안을 제시하지 마라.
마이크 입력, Blendshape/Joint, 임의 물리 충돌 콜백, RPC 등은 SDK 지원이
확인되지 않은 기능이다. 불가능하다고 단정하지도, 된다고 약속하지도 말고
문서/타입/Quest 검증 과제를 분명히 적어라.

결과는 게임별 구현 명세 10개와 공통 제작 파이프라인, 우선순위,
기능 손실을 최소화한 재설계 결정표로 작성해라. 완료 기준은
코드 컴파일, SDK MAP VALIDATION 0 error, Android Export ZIP,
Quest CUSTOM 모드 플레이, mod.io 비공개 업로드 확인을 분리해라.
```
