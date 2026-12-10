# Fighting Training 1.5.0-coop-qa

두 명이 역할을 바꿔 가며 더미 보스를 공략하는 독립 Gorilla Tag CUSTOM 맵이다. maxPlayers=2다. 2026-12-10 로컬 패키지 필수 검증을 모두 마쳐 release-ready다. Quest 두 대 실기기 확인은 별도다.

## 플레이 순서

1. 두 사람 모두 초록 입구로 들어온 뒤 더미 앞 좌우 시작 링으로 이동한다. 혼자 들어오면 파트너 대기/연습만 표시하며 협동 클리어를 주지 않는다.
2. 자기 상태판에 DEFEND 역할이 표시된 사람은 더미를 바라보고 두 손을 몸 앞에 둔다. HIGH는 몸 기준 위쪽, MID는 몸 기준 아래쪽이다. 예고가 끝나는 순간 방어 자세가 맞으면 금색 약점이 열린다. 맞는 자세로 두 손을 앞으로 내밀어 패링하면 약점 시간이 늘어난다.
3. COUNTER 역할 파트너가 금색 더미 몸을 빠르게 친다. 더미가 닫혀 있거나 자기 방어로 연 약점을 스스로 치면 진행되지 않는다. 타격 뒤 두 역할이 바뀐다.
4. 세 번의 연계 타격마다 공동 체크포인트에 도달한다. 각자의 눈앞에 보이는 판을 둘 다 손으로 쳐 다음 구간을 준비한다. 세 구간의 총9연계타격으로 공동 클리어한다.
5. 팀 체력은4다. 방어 실패나 열린 약점 시간 초과로 체력을 잃는다. 실패 시 두 사람 모두 RETRY 판을 쳐 현재 체크포인트부터 다시 시작한다. 클리어 후 둘 다 REPLAY 판을 치면 처음부터 시작한다.
6. 파트너 이탈/손 추적 중단은 대기와 공동 체크포인트 복구로 처리한다. 결과/체크포인트 판은 보존하고 재동의를 받는다. 하드웨어 버튼은 필수가 아니다.

## 소스와 재생성

- 규칙은 Assets/Port/FightingCoop/FightingCoop.txt다. 공식 Players의 손/몸 위치를 권한자가 검사하고 기존 MultiplayerCommon의 숫자ID·원자 snapshot·우선 신호를 재사용한다.
- 전용 내보내기는 Assets/Editor/FightingCoop/FightingCoopRelease.cs다. 기존 FightingTrainingArt.Apply 다음 FightingTrainingCoopArt.Apply를 호출하고 실제 협동 소스만 직접 연결한다. solo/PvP/캠페인 합성기는 사용하지 않는다.
- 기존 공식 SDK와 Blender 씬을 가진 FightingCoopVerify에서 `powershell -ExecutionPolicy Bypass -File GorillaTagPort/Tools/FightingTraining/build_coop.ps1`을 실행한다. 고유 TempFightingCoopSDK와 pinned Unity6000.1.9f1을 사용한다.
- 후속 `build_coop.ps1 -InspectOnly`는 저장된 native BuildReport를 별도 프로세스에서 검사한다.
- `python GorillaTagPort/Tests/test_fighting_coop.py`는 실제 두 독립 VM 손/몸 입력으로 성공·파트너 필수 기여·역할교대·패링·실패·손판 재시작·이탈/추적/권한이양·두 번째 체크포인트 복구를 시험한다.
- `python GorillaTagPort/Tools/FightingTraining/check_coop_release.py <FightingPort.zip>`은 CRC·2인CUSTOM·정확 원문·Windows/Android UnityFS·필수 오브젝트·내장폰트·협동아트 혼입을 감사한다.

## 실기기 확인

SDK bodyPosition을 기준으로 방어 높이를 판정한다. Quest 체형별 손 높이·원격 손 갱신 지연·패링/약점 시간·양안 안내판 가독성·프레임 성능은 두 실기기에서 확인해야 한다. SDK 이벤트의 송신자 인증 한계와 마지막 committed snapshot 이후 권한이양 rollback 가능성은 공통 계약과 동일하다.

최종 ZIP은 C:/Users/USER/Single/GorillaTagPort/Exports/Fighting-1.5.0-coop-qa/FightingPort.zip이며 599,043 bytes다. SHA256은 7890dc1589a3a27101d9b52b18c43a83b248dc7d8f7f066f8fcdfe0581c84acf다. 검증 결과는 STATUS.md와 출력 폴더의 package-audit.json 및 release-manifest.json에 기록했다. 외부 업로드는 총괄 담당이다.


## 검증 완료 근거

최종 ZIP 추출 원문으로 실제2VM4테스트와 공식Luau컴파일을 통과했다. SDK Validation 메시지0, Windows/Android번들 실제파싱·정확원문·2인CUSTOM·폰트/depth재질·아트합류검사를 마쳤다. 각 플랫폼 native BuildReport를 별도 재로드해 모두 Succeeded(1)/errors0/warnings0를 확인했다. SDK의 Build Finished Failure 표기와 이 native판독의 차이는 숨기지 않고 출력의 observed/reloaded JSON과 원본.buildreport에 보존했다. 최종저장씬 그래픽 InspectRelease도PASS이며 두검사씬hash가 일치한다.

Quest 두 대의 실제 플레이/성능과 외부 업로드는 미실행이다. 연결된 ADB 기기가 없어 실기기 검증은 별도다.
