# 1.3.1-qa Quest 테스트

10개 맵의 Blender 아트 시험판에 같은 진단 로그를 포함했다. Samurai는 3웨이브 생존 규칙이다. 각 맵의 기존 mod.io 페이지에 테스트 파일을 활성화한 뒤 사용한다.

1. Quest를 USB 데이터 케이블로 연결하고 헤드셋에서 USB 디버깅을 허용한다.
2. 맵을 열기 전에 PowerShell에서 아래 명령을 실행한다. 테스트가 끝나면 Ctrl+C로 기록을 마친다.

```powershell
& 'C:/Users/USER/Single/GorillaTagPort/Tools/CollectQuestLogs.ps1'
```

3. Gorilla Tag에서 제작자 터미널로 기존 맵을 다시 불러온다. 입장 전 CUSTOM을 선택한다. 로그에 `[SINGLE QA] <맵> BOOT build=1.3.1-qa`가 있는지 확인한다. 이전 버전이면 맵을 나갔다가 최신 파일로 다시 내려받는다.
4. Tower는 첫 시작 발판에 들어가고 다른 맵은 초록색 입구 화살표를 따라간다. 시작 전 안내, 실제 핵심 조작, 실패·재시작, 레벨 진행을 순서대로 시험한다.

| 맵 | 먼저 확인할 동작 |
| --- | --- |
| Tower | 첫 발판으로 시작, 손으로 등반, 낙하 복귀, 세 정상과 다음 탑 판 |
| Cart | 높은 출발대의 보드 지급, 1→2→3 게이트, 결승, 타임아웃 |
| Magnetic | 금속 타깃에 손을 겨눈 뒤 당기기·밀기, 게이트 진행, 출구 |
| Survivor | 접근하는 적을 피하며 자동 공격, 피격, 4·6·8마리 목표 |
| Samurai | 입구 진입 후 오른손 검, 위습·오니 절단, 세 웨이브, 금/파랑 강화 원에 몸으로 진입, 패배 후 재진입 |
| Echo | 오른손 펄스, 수정 엄폐물의 표시·충돌, 소음 반응, 추적자와 탈출 |
| HoseCleaner | 오른손을 판에 겨누고 휘둘러 분사, 정지해 충전, 다섯 판의 청소 색, 출구 |
| Plunger | 주황 소켓을 겨누고 손 튕기기, 흡착 후 당겨 발사, 서로 다른 소켓, 출구 |
| Squishy | 오른손 접촉 집기, 왼손 볼 당기기 버프, 초록 전장에 던지기, 착지 후 전투 |
| Fighting | 빠른 펀치, 양손 전방 가드, 더미의 빨간 공격 예고에 카운터 |

게임마다 `스폰 위치 / 글자가 읽히는 방향 / 바닥 및 손 접촉 / 핵심 조작 / 실패 재도전 / 클리어 / 프레임 끊김`을 확인한다. 전투 및 강화 예시 캡처는 에디터 재현이므로 실기기 동작과 대조해야 한다.

| 로그 | 의미와 함께 기록할 내용 |
| --- | --- |
| `BOOT build=1.3.1-qa` | 새 파일의 CUSTOM 규칙 실행 |
| `FIRST_TICK`, `ORIGIN_READY` | 프레임 갱신과 맵 좌표 기준점 준비 |
| `WAIT_PLAYER`, `WAIT_IN_LOBBY` | 플레이어 준비 또는 로비 대기 |
| `HEARTBEAT` | 15초마다 맵, 상태, 레벨/웨이브, 체력/점수, 플레이어 좌표. 멈춘 상태가 이어지는지 대조 |
| `TRACKING_LOST`, `TRACKING_READY` | 손 위치 추적 상태 변화. `hands=L-`면 오른손 위치가 없음 |
| `FRAME_GAP`, `MOTION_SKIPPED` | 긴 갱신 간격과 유효하지 않은 손 속도 샘플 건너뛰기 |
| `OBJECT_MISSING` | 뒤에 적힌 씬 오브젝트를 찾지 못함 |
| `ENTRY_START`, `START`, `RESET_DONE` | 입장·라운드 시작·초기화 완료 |
| `PANEL_READY`, `PANEL_WAIT`, `PANEL_HIT` | 클리어 후 다음 레벨 판 준비·대기·타격 |
| `PICKUP`, `CHEEK_PINCH`, `BUFF`, `THROW`, `LAND` | Squishy 집기부터 전투 착지까지 |
| `SPRAY`, `LATCH`, `LAUNCH`, `MAGNET`, `PULSE`, `PUNCH`, `COUNTER`, `BLOCK` | 각 맵 입력 성공 |
| `PROGRESS`, `HURT`, `FAIL`, `CLEAR` | 진행·피격·결과 |
| `RUNTIME_ERROR`, `RUN_STOPPED` | 최초 실행 오류와 줄 번호. 부분 실행 반복을 막기 위해 해당 판을 멈춘다. 로그를 저장하고 방에서 나간 뒤 다시 입장 |

문제가 나면 `맵 / 레벨·웨이브 / 마지막 조작 / 화면 문구 / 기대한 결과`와 생성된 로그 파일을 함께 보관한다. 로그에는 전체 Unity 오류와 `[SINGLE QA]` 기록이 함께 들어 있다.

Quest에서의 실제 조작과 프레임 성능은 이번 사용자 테스트로 확인한다.
