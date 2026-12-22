# Squishy Squad 필수2인 역할분담 협동

2026-12-22. **release-ready**. 확정아트와 실제공유마커빌더를 합류한 독립2인협동맵의 필수로컬검증을 마쳤다. 실제 Quest2대 플레이는 미검증이다. 외부업로드·Git커밋/푸시는 총괄 담당이다.

## 최종 산출물

- 버전2.0.0-coop-qa, maxPlayers2, CUSTOM7.
- ZIP 절대경로 C:/Users/USER/Single/GorillaTagPort/Exports/Squishy-2.0.0-coop-qa/SquishyPort.zip
- 크기1043820바이트.
- SHA-256 be8b72338adcc6f86ff52bee0166f954dfe716cce55ec36afd53403830cad716
- CUSTOM소스SHA-256 ed1485f7a81c8ba9543fd5a33dc70f625307cf525e1c83dfb5c8368ef01ee963
- Exports/Squishy-2.0.0-coop-qa/README.md, package-audit.json, release-manifest.json, native-build-reports.json이 최종 근거다.
- 기존1.3.2솔로는보존하며현릴리스대상에서제외했다. 솔로실행기는차단되어있고기록은SOLO-ARCHIVE-1.3.2.md에있다. 기존4인공유판/보류캠페인은현패키지에합성되지않는다.

## 구현과 실제2인 루프

Assets/Port/SquishyCoop/FriendModel.txt와Game.txt는 두참가자의역할을분리한다. 운반자가오른손으로몸통을잡고다른파트너가노랑볼을당겨12초강화한뒤운반자가던져야공동전투가진행된다. 자기강화·오역할집기·무강화투척은거절한다. 라운드운반슬롯1→2→1로교대하며적3/4/5마리를함께완료한다. 시작/다음/재플레이는두슬롯모두의준비구역/손패널승인이필요하다. 한명만있으면PARTNER NEEDED로대기한다. 이탈시진행을정지하고재접속/교체시현재라운드체크포인트를복구한다. 낙하·추적소실·전장밖투척·친구분실복구와원인별제한로그도포함한다.

실제접촉은Ally root(0,1,7),scale.5/identity,heldroot=운반자오른손이다. 몸통집기반경.35m,파트너볼root미터(±.155,.0075,-.245),접촉.18m→추가.28m당김/12초강화다. 전장abs(x)≤9,z9~27,y.4를사용한다. 준비바닥(±1.3,.02,4)/손패널(±1.3,1.1,4),몸구역중심(±1.3,1.2,4)half(.65,2,.8),손반경.4다. 역할판3줄x20ASCII/큰HUD3줄x36ASCII를사용한다.

## 소유 소스와 재생성

- Assets/Port/SquishyCoop/Sources.json이HandHit→build2.0.0→기존MultiplayerCommon→FriendModel→Game 순서를정한다. 공통Net소스는수정하지않았다.
- Assets/Editor/SquishyCoop/SquishyCoopMarkers.cs의Build(content)를최종릴리스/아트검증이공유한다. Ready/Panel/Role/Shield를생성하며Collider없이실제SDK손/몸좌표로판정한다.
- Assets/Editor/SquishyCoop/SquishyCoopRelease.cs의BuildAndExport, Tools/SquishySquad/build_coop.ps1을사용한다. 전용SquishyVerify/TempSquishyCoopSDK와Unity6000.1.9f1을사용한다.
- 최신SquishySquadArt.Apply, 열린CoopTouchPanel, 노랑앞볼, 역할판/파트너대기·회복안내, CoopDepthFont·SDKdepth셰이더를동기화했다. 아트기록은ArtCoop/STATUS.md와frozen-art-hashes.json이다.

## 완료 검증

1. python Tests/test_squishy_coop.py — 실제독립VM/SDK손몸입력6시험통과. 상태직접주입없이양자준비·파트너필수기여·3라운드·역할교대·공동재시작을완주했다. 단독/자기강화/오역할거절,밖착지/추적/낙하,파트너이탈/교체·권한이양·정지·체크포인트,중복/지연/유실·로비재접속을검증했다. coop-tests-2.0.0.log.
2. 최종ZIP실제추출소스로동일6시험재실행통과. coop-packaged-tests-2.0.0.log. 공식luau-compile.exe도exit0이며추출본은 C:/Users/USER/Single/.codex/luau-runtime-check/Squishy-2.0.0-coop-packaged.luau다.
3. 최종아트동기화후총괄이본인소유build_coop.ps1을실행해SDK검증메시지0·두플랫폼Export·Unity종료0을확인했다. 제소유스크립트/마커/SDK복사본과동일하며 coop-sdk-export-2.0.0.log에기록했다. 첫컴파일시int/uint DTO오류는int로수정후해결됐다.
4. Windows/Android 같은Exported씬의독립nativeBuildReport Succeeded/오류0/경고0을SDK PackageMap전에검증했고보고된각번들SHA가최종ZIP내동일플랫폼의바이트SHA와일치한다. 로그의BuildFinishedFailure표기는그최종보고서/동일바이트와대조했다. native-build-reports.json과package-audit.json.
5. python Tools/SquishySquad/check_coop_release.py Exports/Squishy-2.0.0-coop-qa/SquishyPort.zip — CRC/정확원문/정원2/CUSTOM/두UnityFS번들/필수오브젝트/튜토리얼·폰트·depth재질·glyphatlas/새열린손패널/노랑볼검사모두통과. coop-package-audit-2.0.0.log.
6. 초기감사기의정점수증가하한은색/위치를바꿔재사용한정상메시를거절했다. 동결메시전체위치·색·삼각인덱스일치와각실제볼앵커주변노랑정점312개·표면거리검사로교정했다. 최종두번들의Ally6700정점/3072삼각형이동결아트와정확히같다.
7. 동결아트64파일의원본/실제빌드복사본SHA가모두일치한다. manifest SHA 2cb23049e1673e8ba51fb691c29630cfccb0f1d7e62c4acc57e56d47ac3e134e. 최종아트검증은실제Markers.Build→Apply2회,폰트/앵커/충돌체보존,12상태+2깊이뷰확인을통과했다. ArtCoop/에로그/캡처를보존한다.

## 남은 범위

실제Quest2대의CUSTOM입장·협동조작감·연결지연·양안시인성·프레임성능은미검증이다. 이보고는로컬패키지준비완료이며실기기플레이완료로표시하지않는다. 외부업로드와Git커밋/푸시는수행하지않았다.


## 2026-12-22 업로드 전 독립 QA 진단 보완

원점 PortOrigin이 없을 때 최초1회 OBJECT_MISSING 로그를 남기고,15초 HEARTBEAT에 fault명을 포함하도록 Game.txt만 최소수정했다. 회복/재입장 정책과 실제협동루프·아트·버전은 그대로다. SDK scene object를 첫tick전에 제거한 실제2VM 입력mock을32초실행하여 각VM로그1회/heartbeat fault/phase0/미집기/화면누락명을 확인했다. 최종ZIP추출원문6검사와공식Luau컴파일은PASS다. Reports/PreUploadQA-20261222/Squishy-packaged-tests.log 및 Squishy-package-audit.log가이번재검증근거다.

전용SquishyVerify/Unity6000.1.9f1에서SDK메시지0/Export종료0. native보고서는 SDK PackageScene 뒤 같은 Exported씬의 독립 BuildAssetBundles 검증을 Windows/Android각각 실행한결과이며 Succeeded/오류0/경고0이다. 이를SDK원래빌드의Windows보고서캡처라고주장하지않는다. 보고서번들SHA가최종ZIP각플랫폼번들과정확히같아야패키지감사에통과한다. 동결64파일·양번들정확원문/폰트/depth/필수객체/메시감사를재통과했다. Quest두대와mod.io업로드는총괄단계에남아있다.
