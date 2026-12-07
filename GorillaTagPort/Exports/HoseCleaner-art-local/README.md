# Hose Cleaner 로컬 아트 시험판

2026-11-18. Blender 4.3.2에서 생성한 청록 산업 세척장을 Unity 6000.1.9f1의 전용 검증 복사본에서 배치·검사했다.

- [입장 전](media/01-entry-before.png)과 [입장 후](media/02-entry-after.png)
- [기존 판](media/03-target-before.png), [새 오염판](media/04-target-dirty.png), [청소 완료 색 비교](media/05-target-clean-simulation.png)
- [재생성 소스와 공용 빌더 합류 지점](../../Tools/HoseCleaner/README.md)
- [Unity 캡처·물리 검사 로그](unity-capture.log)와 [SDK 패키징 로그](unity-export.log)
- [Quest 확인 순서](QUEST-QA.md)

눈높이 1.55m에서 촬영했다. 청소 완료 비교 이미지는 기존 Luau의 최종 색을 편집기에서 적용했다. 판의 얼룩 농담도 동일한 렌더러에서 색을 따라 바뀐다. 실제 헤드셋에서 분사 입력, 색 변화, 이동 체감, 양안 시야와 프레임을 확인해야 한다.

중앙 경로의 바닥·캡슐 검사, 5개 판에 대한 조준 레이 45개, 기존 콜라이더 8개와 안내판 문구 크기 검사가 통과했다. 전용 아트 적용을 반복해 렌더러 수와 콜라이더 배치가 일치하는 것도 확인했다. 추가·교체 메시의 합계는 30개 렌더러와 19,774개 삼각형이다. 벽·배관·밸브·받침은 충돌 없는 장식 메시다.

[HoseCleanerPort.zip](HoseCleanerPort.zip)은 SDK Validation 메시지 0건으로 Android·Windows 번들을 생성했다. ZIP CRC, 두 UnityFS 번들, 단일 HoseCleaner 시작 씬, CUSTOM 설정 및 기존 Luau 소스 일치 검사를 통과했다. SDK 임시 캐시는 전용 `TempHoseCleaner/HoseCleanerArtValidation/HoseCleanerArtValidation`을 사용했다.

크기 218,236바이트. SHA-256은 `d35e6de8daa7931a10cfb70d2eeb387a11059ab52e9ba39c3ba8495db88c9f6b`이다.

검증된 씬은 `Assets/Scenes/HoseCleanerPort.unity`에 반영했다. 공용 빌더 호출 지점은 검증 복사본에서 시험했으며 실제 소스 합류는 남아 있다. 합류 전 공용 빌더를 실행한 경우 전용 아트 메뉴를 실행해 재적용한다.
