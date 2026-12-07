# 1.3.1-qa 테스트 배포

2026-11-18. 최종 맵 아트 ZIP 10개의 SDK `package.json.customGamemodeScript`에 진단 규칙을 반영했다. 각 Android·Windows 번들은 해당 아트 시험판과 SHA-256이 같다. 게임별 원본 ZIP과 최종 해시는 manifest.json에 기록했다.

`Tools/prepare_qa_release.py`로 재생성한다. Luau 컴파일, ZIP CRC, 단일 시작 씬·CUSTOM 설정, 최신 소스 대조와 두 번들의 바이트 일치를 검사한다. 모든 플랫폼 번들을 UnityPy로 읽은 결과는 bundle-verification.json에 보관했다. 로직 테스트 결과는 logic-tests.log에 있다.

현재 프로젝트의 최종 씬 10개에서 Unity 6000.1.9f1 `PortBatchExporter.ValidateAndSyncAll`로 Luau TextAsset을 갱신하고 SDK Validation을 수행했다. 결과는 ../../Logs/release-1.3.1-validation.log에 있다. 아트 빌드 당시 SDK 내부 Build Finished 요약에 Failure가 남은 맵이 있었으며, 실제 생성된 두 플랫폼 번들 파싱과 아트 포함 검사를 별도로 수행했다.

로그는 부팅 버전, 추적 변화, 15초 생존 신호, 긴 프레임, 초기화·라운드 진행, 입력 성공 및 최초 tick 오류를 포함한다. 실행 오류 뒤에는 해당 판을 중지하고 재입장을 안내한다. 기존 로직 테스트 3종과 진단 예외 주입·출력 빈도 테스트를 통과했다.

[Quest 조작·로그 수집 순서](QUEST-QA.md)

mod.io 기존 비공개 맵 10개에서 1.3.1-qa 파일 활성화와 Private 설정을 확인했다. 맵 승인은 Pending이다. 업로드 파일 ID와 로컬 해시는 upload-status.json에 기록했다. Quest 실기기 플레이 결과는 아직 없다.
