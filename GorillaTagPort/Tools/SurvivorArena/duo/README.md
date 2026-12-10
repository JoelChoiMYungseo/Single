# Survivor 두 사람 협동 릴리스

현재 버전은2.0.0-coop-qa, maxPlayers=2다. 빌드 명령은 `./build.ps1`, 감사 명령은 `python check_release.py ../../../Exports/Survivor-2.0.0-coop-qa/SurvivorPort.zip`이다. 저장소 루트에서는 `Tools/SurvivorArena/duo/build.ps1` 및 `python Tools/SurvivorArena/duo/check_release.py Exports/Survivor-2.0.0-coop-qa/SurvivorPort.zip`을 사용한다.

빌더는 SurvivorDuoVerify에서 기존 SurvivorPort 씬에 동결 SurvivorDuoArt.Apply를 적용하고 HandHit→build identity→MultiplayerCommon→SurvivorDuo 전용 소스를 연결한다. 공용 합성 목록을 변경하지 않는다. 동일 PrepareScene 경로를 아트 검증에서도 사용한다. 고유 TEMP에서 두 플랫폼을 SDK로 빌드하고 각 동기 빌드 직후 BuildReport를 기록한다.

최종 파일·해시·검증·제약은 Exports/Survivor-2.0.0-coop-qa/{README.md,release-manifest.json,package-audit.json}, 진행 근거는 Reports/Survivor/STATUS.md다. 이 스크립트는 업로드나 Git 커밋을 수행하지 않는다.
