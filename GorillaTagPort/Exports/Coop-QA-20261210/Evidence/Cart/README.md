# Cart Downhill 2.0.0-coop-qa

2026-12-10. **로컬 협동 QA 패키지 준비 완료.** 두 사람 역할분담 협동, maxPlayers=2, CUSTOM 모드다. Quest 두 대 실기기 플레이는 미검증이며 외부 업로드는 총괄 담당이다.

- ZIP은 `C:/Users/USER/Single/GorillaTagPort/Exports/Cart-2.0.0-coop-qa/CartPort.zip`이다.
- 크기는 706,595 bytes다.
- SHA-256은 `6ea7ca185bbb628ce81bffa9518249b945ad65479b9a97c1c95948051f18e381`이다.
- ZIP의 실제 CUSTOM 원문 SHA-256은 `c9321e44cf4a080bf819784478de1de0802a9bce3d794722b26682407ed4ebe8`이다.
- 최종 판정과 파일별 근거는 [릴리스 명세](release-manifest.json), [두 번들 감사](package-audit.json), [동결 아트 동기화](art-sync-audit.json)에 있다.

## 플레이 순서

1. 두 사람이 CUSTOM으로 들어와 초록 입구를 지난다. 혼자 있으면 파트너를 기다리며 완료할 수 없다.
2. 배정 위치에서 자기 역할판을 읽고, 두 사람 모두 눈에 보이는 READY판을 어느 손으로든 쳐서 준비한다. 주행자는 가까운 공식 보드 지급기를 이용한다.
3. 주행자는 트랙에서 화물을 운반한다. 전방 개방자는 오른쪽 보행로에서 현재 구간의 FRONT SWITCH를 손으로 쳐 12초 동안 길을 연다. 주행자만 스위치를 대신 조작해 진행할 수 없다.
4. 주행자가 열린 게이트를 통과하면 공동 체크포인트가 저장되고 둘의 역할이 교대한다. 구간 제한 시간은 75초다. 세 구간의 주행 슬롯은 1→2→1이다.
5. 마지막 게이트 후 주행자는 결승, 개방자는 오른쪽 결승 도크에 모두 도착해야 공동 완료다. 둘 다 자기 REPLAY판을 쳐야 새 운반을 시작한다.
6. 낙하·시간초과는 두 사람을 현재 공동 체크포인트로 복구한다. 파트너가 나가면 진행을 멈추고, 돌아오거나 새 파트너가 초록 입구로 참가한 뒤 같은 체크포인트에서 두 사람이 다시 준비한다.

공식 SDK가 보드 조작을 제공한다. Luau에는 보드 탑승·소유 조회나 공유 차량에 물리 화물을 붙이는 API가 없으므로 화물은 주행자 SDK 위치에 따라 표시된다. 두 사람의 필수 협력은 개방자 손 접촉과 주행자 통과, 구간 교대 및 양측 도착으로 판정한다.

## 재생성과 검증

PowerShell에서 `GorillaTagPort/Tools/CartDownhill/build_coop.ps1`을 실행한다. Unity 6000.1.9f1과 Windows/Android Build Support가 필요하다. 기본 전용 프로젝트는 `C:/Users/USER/Single/CartCoopVerify`, 임시 경로는 그 안의 `TempCartCoopSDK`다. 실제 소스는 HandHit → MultiplayerCommon → CartCoop/CartCoop.txt 순서로 합성한다. 기존 솔로·경주·캠페인 소스와 맵을 보존한다.

`python GorillaTagPort/Tools/CartDownhill/check_coop_release.py GorillaTagPort/Exports/Cart-2.0.0-coop-qa/CartPort.zip`으로 ZIP CRC, 원문, 2인 CUSTOM, 양 플랫폼 실제 UnityFS, 필수 객체·장벽 충돌체·내장 폰트 참조·font atlas·깊이 검사 재질을 감사한다. 양 번들에서 CartCoop/DepthText, ZTest=LEqual(4), ZWrite=0을 확인했다.

`CART_COOP_PACKAGE` 환경변수에 최종 ZIP 절대 경로를 지정한 뒤 `python GorillaTagPort/Tests/test_cart_coop.py`를 실행하면 실제 추출 원문으로 독립 2VM 입력 테스트 5개를 수행한다. 정상 역할·파트너 필수 기여·교대·양측 완료/재시작, 낙하·시간초과·경계 복구, 이탈/재입장·새 낮은 ID 권한 인수·체크포인트 보존, 중복/유실/지연 입력·추적 소실·이벤트 예산이 통과했다. 게임 상태를 직접 완료로 주입하지 않았다. [최종 추출 코드 테스트 로그](../../Reports/Cart/coop-packaged-tests.log)

최종 추출 원문은 `packaged-cart-coop.luau`이며 공식 luau-compile --binary가 exit0을 반환했다. SDK Validation은 메시지 0건, 두 Unity 실행 프로세스는 exit0이다.

## 각 플랫폼 BuildReport와 콘솔 표기

[Windows 보고서](native-build-report-StandaloneWindows64.json)와 [Android 보고서](native-build-report-Android.json)는 각각 해당 SDK BuildAssetBundles 호출이 반환된 직후 저장했다. 두 보고서는 모두 Succeeded, errors=0, warnings=0이다. 별도 Unity 실행이 저장된 마지막 Android 보고서도 다시 읽었다. [별도 판독](native-build-report.json)

동일 로그의 `Build Finished, Result: Failure` 표기는 두 플랫폼 구간 모두 남아 있다. 이 문자열을 성공으로 고쳐 기록하지 않았다. Windows는 해당 호출 반환 후 다음 SDK Android 시작 로그에서, Android는 호출 반환 후 package.json 생성 로그에서 읽은 정확한 보고서를 위 파일에 저장했다. 실제 생성 번들도 별도로 재파싱했다. 원시 로그와 정확한 판독 위치는 릴리스 명세에 있다. [SDK 로그](../../Reports/Cart/coop-BuildAndExport-2.0.0.log)

## 최종 아트와 실기기 범위

기존 협곡/정비소 Blender 아트에 협동 표식·화물·역할/대기 안내와 전용 깊이 글꼴 재질을 합류했다. 글자 지형 투과·입구 겹침·개방자 안내 잘림을 수정했으며, 확정 아트 전체 Assets 파일을 최종 검증 복사본에 동기화했다. [아트 최종 검토·8개 눈높이 캡처](../../Reports/Cart/ART_REVIEW.md), [아트 파일 해시](../../Reports/Cart/ART_MANIFEST.json)

ADB에 연결된 Quest가 없어 실제 두 대의 보드 지급·탑승, 장벽 열림 지연, 손 조작감, 재접속/권한 이양, 양안 시인성과 성능은 확인하지 못했다. 모킹·에디터·번들 검증과 실기기 검증은 별도 상태다.
