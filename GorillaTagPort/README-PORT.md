# Gorilla Tag 유즈맵 10개

업로드용 파일과 Quest 조작은 [업로드·플레이 안내](Exports/PLAY-AND-UPLOAD.md)에 정리했다. 각 맵은 독립 `*Port.zip`이고, 등록용 PNG는 `Exports/Covers/`에 있다. 원본 Unity VR 게임은 `../My project/`에서 관리한다.

## 씬 확인 및 재생성

1. Unity Hub에서 `GorillaTagPort`를 **Unity 6000.1.9f1**로 연다. Quest 번들 빌드에는 Android Build Support가 필요하다.
2. `Assets/Scenes/*Port.unity` 중 확인할 씬을 연다. 이 에디터에서는 씬과 콜라이더를 확인하고, 실제 조작은 Gorilla Tag의 CUSTOM 모드에서 시험한다.
3. 빌더나 Luau를 수정했다면 `Tools > Port Maps > Build Implemented Maps`로 씬과 TextAsset을 갱신한다.
4. 개별 Export는 해당 씬을 연 뒤 `Tools > Port Maps > Prepare Open Port Scene for SDK Export`를 누른다. `Tools > Export Maps`에서 초기 씬과 CUSTOM 스크립트를 확인하고 검증·내보내기한다.

일괄 내보내기는 닫힌 프로젝트의 검증 복사본에서 `-batchmode -nographics -quit -projectPath <복사본 경로> -executeMethod PortBatchExporter.RebuildAndExportAll -logFile <로그 경로>`로 실행한다. SDK 내부의 씬 준비·번들·패키징을 사용한다. SDK DLL이 바뀌면 해시 검사에서 중단되므로 공식 창으로 진행한다.

10개 ZIP을 모은 뒤 `python Tests/check_exports.py Exports/Upload`로 파일 무결성, 번들 헤더, 맵별 초기 씬, CUSTOM 설정과 Luau 소스 일치를 검사한다.

[구조](ARCHITECTURE.md) · [작업 기준](PORTING_STRATEGY.md) · [변경 및 검증 이력](PORT_LOG.md) · [기획 AI 지시문](PLANNING_PROMPT.md)
