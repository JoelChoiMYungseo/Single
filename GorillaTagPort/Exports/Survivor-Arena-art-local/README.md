# Survivor Arena 로컬 아트 시험판

Blender 4.3.2에서 생성한 저폴리곤 숲 경기장이다. 외곽에는 세 겹의 침엽수와 바위, 수풀, 호박색 등불과 로프를 배치했다. 중앙을 열어 두고 붉은 뿔 달린 적이 보이도록 바닥과 배경 색을 조정했다. 등불 주변의 바닥 색과 적의 접촉 그림자는 정점 색으로 표현한다.

[Blender 원본 및 재생성](../../Tools/SurvivorArena/README.md) · [Unity 씬](../../Assets/Scenes/SurvivorPort.unity)

## 플레이어 시점 비교

Unity 6000.1.9f1, D3D11, 눈높이 1.62 m, 수직 시야각 61도에서 촬영했다. 교전 컷은 에디터에서 적 두 개를 접근시킨 배치다.

| 시점 | 적용 전 | 적용 후 |
| --- | --- | --- |
| 입장 | [기존](media/before-entry.png) | [초록 화살표와 안내](media/after-entry.png) |
| 중앙 | [기존](media/before-arena.png) | [열린 중앙과 침엽수](media/after-arena.png) |
| 교전 | [기존](media/before-combat.png) | [붉은 적](media/after-combat.png) |

## 에디터 검사

- Survivor 전용 검증 복사본 `C:/Users/USER/Single/.codex/SurvivorArenaVerify`에서 실행했다.
- SDK 입구와 PortOrigin 정렬, 초록 화살표와 시작 구역의 배치, 바닥 연속성을 통과했다.
- 손 위치 27곳과 전방 스윕 15개, 적 8개의 시야를 물리 검사로 확인했다. 장식 메시의 콜라이더 수는 0개다. 기존 Entry, ArenaFloor와 네 모서리 기둥의 콜라이더를 사용한다.
- 장식 렌더러 6개, 장식 삼각형 43,044개, 적당 삼각형 488개다. 기존 적 렌더러에 모델을 배정해 Luau의 이동·표시 연결을 사용한다.
- 맵 전용 적용 메뉴를 기존 씬에 실행한 결과를 최종 씬으로 저장했다. 공용 빌더 분기는 검증 복사본에서 시험했고 [합칠 호출 위치](../../Tools/SurvivorArena/README.md)에 기록했다.
- [최종 적용 및 동선 검사 로그](validation/final-art.log) · [공용 빌더 연결 검사 로그](validation/compare.log)

## SDK 패키징

Unity 6000.1.9f1에서 SDK Validation 메시지 0건, ZIP 생성과 프로세스 종료 코드 0을 확인했다. [SurvivorPort.zip](SurvivorPort.zip)은 1,513,788바이트이며 SHA-256은 `6b04e8940fdfe99cd3d773b046b66a039c3a4cc6a5ac590ae424803512d2889c`다.

내부 Windows·Android 빌드 요약은 각각 `Failure`로 기록되었다. 생성된 ZIP의 CRC 검사를 통과했고 UnityPy로 두 플랫폼의 UnityFS 번들을 직접 읽어 새 숲, 바닥, 화살표와 적 메시, SurvivorArenaArt·PortOrigin·Enemy 오브젝트를 확인했다. 실제 기기 실행은 다음 절차로 확인해야 한다. [SDK 로그](validation/export-survivor.log) · [번들 읽기 결과](validation/package-inspection.json)

패키징 프로세스의 TMP/TEMP는 `SurvivorArenaVerify/SurvivorTemp`, 출력은 `SurvivorArenaVerify/SurvivorQA`로 지정했다. 이 ZIP은 로컬 검증용이다.

## Quest 실기기 확인

ADB 연결 기기 0대다. 실제 CUSTOM 입장과 접촉감, 게임 진행, 스테레오 시야 및 프레임 성능은 실기기에서 확인해야 한다.

1. 입장 직후 초록 화살표와 안내문이 읽히고, 앞쪽으로 이동하면 게임이 시작되는지 확인한다.
2. 바닥을 짚어 좌우와 앞뒤로 움직이고 모서리 기둥의 손 접촉감을 확인한다.
3. 등불과 나무가 배경에 있을 때 적을 구분하고, 자동 공격·피격·실패 후 재시도를 확인한다.
4. 적이 모두 접근하는 상황에서 프레임 안정성과 양안 피로를 확인한다.
