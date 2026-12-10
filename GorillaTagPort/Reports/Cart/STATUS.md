# Cart Downhill 2인 협동 최종 상태

2026-12-10. **로컬 협동 QA 패키지 준비 완료.** Quest 두 대 실기기 검증은 미실시이며 업로드·Git 커밋/푸시는 총괄 담당이다.

## 최종 인계

- 버전은 2.0.0-coop-qa, maxPlayers=2, CUSTOM 모드다.
- ZIP 절대 경로는 C:/Users/USER/Single/GorillaTagPort/Exports/Cart-2.0.0-coop-qa/CartPort.zip이다.
- 706,595 bytes, SHA-256 `6ea7ca185bbb628ce81bffa9518249b945ad65479b9a97c1c95948051f18e381`.
- ZIP CUSTOM 원문 SHA-256 `c9321e44cf4a080bf819784478de1de0802a9bce3d794722b26682407ed4ebe8`.
- 플레이/재생성/검증/실기기 제약은 Exports/Cart-2.0.0-coop-qa/README.md에 기록했다.
- release-manifest.json에 준비 완료 판정, 패키지·원문·아트·소스 해시, 개별 플랫폼 보고서와 테스트 근거를 묶었다. package-audit.json과 art-sync-audit.json도 같은 폴더에 저장했다.

## 실제 협동 루프

두 사람이 초록 입구로 참가해 각자 READY판을 손으로 치면 시작한다. 한 명은 공식 보드를 이용해 트랙의 화물을 운반하고, 다른 한 명은 별도 보행로에서 전방 스위치를 손으로 쳐 12초 동안 경로 장벽을 연다. 주행자는 파트너 역할을 대신해 스위치를 열 수 없다. 열린 게이트를 통과해야 공동 체크포인트가 저장되며 세 구간의 주행 슬롯은 1→2→1로 교대한다. 각 구간은 75초다.

마지막 게이트 후 주행자의 결승 도착과 개방자의 측면 도크 도착이 모두 있어야 공동 완료다. 두 사람 모두 REPLAY판을 쳐야 재시작한다. 한 명만 있으면 파트너 대기로 표시하고 완료하지 않는다. 낙하·경계 이탈·시간초과는 공동 체크포인트로 복구한다. 파트너 이탈 시 진행을 멈추며 재접속 또는 새 파트너가 입구로 들어온 뒤 같은 체크포인트에서 양측 준비로 재개한다.

SDK에는 보드 소유·탑승 조회, 원격 조향, 공유 물리 차량에 화물을 붙이는 Luau API가 없다. 화물은 주행자의 SDK 몸 위치를 따르는 시각 표시이며 협력은 실제 손 접촉·게이트 통과·역할 교대·양측 도착으로 판정한다. 실제 보드 조작은 공식 SDK가 소유한다.

## 소유 소스와 재생성

- Assets/Port/CartCoop/CartCoop.txt — 협동 lifecycle, 두 슬롯·역할·체크포인트·시간·경로 개방·공동 완료·복구/재시작.
- Assets/Editor/CartCoop/CartCoopRelease.cs — 실제 BuildScene/공식 SDK Export/개별 BuildReport 계측. main의 기존 MP 씬을 덮어쓰지 않고 전용 복사본 씬에서 재생성한다.
- Tools/CartDownhill/build_coop.ps1 — C:/Users/USER/Single/CartCoopVerify 및 전용 TempCartCoopSDK를 사용한다. 중복 클래스가 생기던 flat 복사 경로를 정상화했다. 과거 중복 파일 제거는 이 전용 프로젝트의 본인 파일 2개만 대상으로 했다.
- Tools/CartDownhill/check_coop_release.py — 정확 원문·CRC·2인 CUSTOM·양 번들·필수 객체/충돌체/폰트/atlas/depth 재질 감사.
- Tests/test_cart_coop.py — 실제 공통 모듈과 독립 2VM의 SDK 손/몸 입력. 게임 상태 직접 주입으로 정상 성공을 대체하지 않는다.
- 아트 담당 소스는 Assets/Port/CartDownhill/Editor/CartCoopArt.cs와 해당 Shaders/Materials/CoopMeshes이며 API는 CartCoopArt.Apply(content)다.

합성은 HandHit.txt → MultiplayerCommon.txt → CartCoop/CartCoop.txt다. 공통 Net, 다른 게임 소스, 기존 CartSolo·4인 경주 소스와 1.3.1 배포본을 수정하지 않았다. 협동판은 별도 Export 경로다.

## 최종 실행 근거

1. build_coop.ps1 최종 두 Unity 실행 exit0. Unity 6000.1.9f1, SDK editor DLL 핀 해시 검사, SDK Validation 메시지 0건. 실제 트랙/레일/결승 Collider 보존, 기존 Blender9메시, 세 공식 보드 거점, 보행로/측면 도크 지지와 세 장벽을 검사했다. 로그는 coop-BuildAndExport-2.0.0.log 및 coop-InspectBuildReport-2.0.0.log.
2. check_coop_release.py 최종 ZIP 감사 PASS. CRC/정확한 CUSTOM 원문/maxPlayers2/단일 Cart 시작 씬, Windows·Android 실제 UnityFS 파싱, 공동 화물/스위치/장벽/Ready/Replay/역할판/내장 폰트 참조/atlas를 확인했다. 두 번들의 협동 텍스트는 CartCoop/DepthText, ZTest=LEqual4, ZWrite=0이다.
3. CART_COOP_PACKAGE를 최종 ZIP으로 지정한 test_cart_coop.py — 5개 테스트 PASS. 정상 세 구간·상호 기여 필수·1인 완료 차단·구간 교대·공동 도크 완료·양측 재시작, 낙하/경계/시간초과 복구, 파트너 이탈/재입장 및 새 낮은 ID 권한 인수 후 체크포인트 유지, 중복·유실·과거 입력·추적 소실·14events/s 예산을 확인했다. coop-packaged-tests.log에 결과를 저장했다.
4. 최종 packaged-cart-coop.luau에 공식 luau-compile --binary 실행 exit0.
5. native-build-report-StandaloneWindows64.json과 native-build-report-Android.json은 각 SDK BuildAssetBundles 반환 직후 읽은 보고서다. 두 플랫폼 모두 Succeeded, errors0, warnings0. 별도 Unity 재실행의 마지막 저장 Android 보고서도 Succeeded다.
6. 원시 SDK 로그에는 Windows 974행과 Android 1372행의 Build Finished, Result: Failure 표기가 남는다. Windows 보고서는 해당 호출 반환 후 다음 SDK Android 시작 로그 1057행에서, Android는 반환 후 package.json 생성 1562행에서 읽었다. 위 표기 모순과 정확한 판독 대상을 숨기지 않고 release-manifest.json에 저장했다. 두 실제 출력 번들도 별도로 재파싱했다.
7. 그래픽 담당의 최종 실제 BuildScene Integration, 8개 눈높이 캡처, 접촉/Collider 보존·반복 Apply·양수 스케일·ASCII3×36·깊이 검사 exit0. 글자 지형 투과/입구 겹침/개방자 안내 잘림을 수정했다. ART_REVIEW.md·ART_STATUS.md·ART_MANIFEST.json에 근거가 있다. 동결된 runtime Assets 파일은 최종 검증 프로젝트와 전부 hash 일치다. Tools 검증 파일은 아트 담당 전용 입력이며 SDK runtime 복사 대상이 아니다.

## 아트 동결 해시

- CartCoopArt.cs — `26c73ec12ee46c8be1c49a059d6a54576a3d0fa40c111b83a5fea878030b6a72`.
- CartCoopDepthText.shader — `d924fe0390f3508b1c1501af8b40c1cb32fe9e792dff7ab4cba37e01f1dbf047`.
- 기존 CartDownhill.fbx — `8c5dddf5987c272ba20a5de08b039e289c473357c16fd41e7d46fcf48f11f67f`.

## 남은 범위

ADB devices에 연결 장치가 없다. 실제 Quest 두 대의 CUSTOM 입장·보드 지급/탑승·손 감각·장벽 열림 지연·재접속/권한 이양·양안 가독성·프레임 성능은 미검증이다. 외부 mod.io 업로드와 Git 커밋/푸시는 수행하지 않았다. 로컬 필수 검증이 모두 통과했으므로 추가 기능/테스트 확장 없이 이 패키지를 총괄에 인계한다.
