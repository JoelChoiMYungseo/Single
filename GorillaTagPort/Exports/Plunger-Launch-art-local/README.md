# Plunger Launch 로컬 아트 시험판

[PlungerPort.zip](PlungerPort.zip)은 2026-11-18 Unity 6000.1.9f1에서 SDK 검증 메시지 0건으로 Windows·Android 번들을 패키징했다. ZIP CRC와 두 UnityFS 번들, Plunger 단일 시작 씬, 솔로 CUSTOM 설정, 포함된 Luau와 원본의 일치를 확인했다. 크기는 189,510바이트이며 SHA-256은 `850df22087487f9018ac39afe0231a3cb4dfd3e8d422199825faf2e9024b5af3`이다. [검증 수치](validation.json) · [검증 로그 발췌](validation-log.txt)

Unity 6000.1.9f1의 1.67m 카메라에서 변경 전후의 같은 좌표와 시야각을 비교했다. 촬영 지점은 시작문 기준 좌표이며 Quest 인게임 캡처는 [실기기 확인 순서](QUEST-QA.md)에 따라 추가할 수 있다.

| 시점 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 입장 직후 · 초록 화살표와 시작 안내 | [열기](media/01-entry-before.png) | [열기](media/01-entry-after.png) |
| 시작 위치 · 첫 소켓과 통로 전체 | [열기](media/02-start-before.png) | [열기](media/02-start-after.png) |
| 첫 소켓 접근 · 두 흡착 면과 상부 피스톤 | [열기](media/03-socket-before.png) | [열기](media/03-socket-after.png) |
| 출구 접근 · 유도등과 완주 패드 | [열기](media/04-exit-before.png) | [열기](media/04-exit-after.png) |

실행 시 Luau가 표시하는 두 줄 조작 안내를 같은 TextMesh에 넣어 [간판 안에 들어오는지 확인한 캡처](media/05-entry-help-after.png)도 남겼다. 이 캡처는 에디터에서 문구를 대입해 촬영했다.

[Blender 재생성과 씬 연결](../../Tools/PlungerLaunch/README.md)

터널 메시 8개는 9,188삼각형이다. 다섯 소켓 접근 광선 15개와 바닥·몸 동선 샘플을 검사했고, 기존 콜라이더·연결된 Luau를 비교했다. ADB에 연결된 Quest가 없어 실기기 CUSTOM 입장·오른손 흡착·발사·성능 확인은 남아 있다.
