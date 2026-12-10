# Samurai 2인 협동 아트/코드 합류

2026-12-03. 최신 목표는 maxPlayers2, 방어막 담당과 약점 담당의 상호 기여가 필요한 독립 협동판이다. 이전 솔로 안내 제작물은 보존한다.

- 기존 Blade/Spirit/도장 모델은 재사용하되 각 활성 정령의 금색 방어막과 노출된 청록 핵을 구분해 보여준다.
- 역할은 첫 웨이브 slot1 방어막/slot2 약점, 다음 웨이브는 반대이며 세 번째는 다시 교대한다. 각 클라이언트에 자신의 역할과 파트너 행동을 표시한다.
- 동적 텍스트는 SamuraiStatus_1~5와 SamuraiHelp를 사용하고 ASCII3줄/줄당36자를 따른다.
- 각 정령용 동적 표식 이름은 SamuraiCoopShield_1~3, SamuraiCoopCore_1~3이다. 표시 기준은 정령 위치이며 핵 중심은 바닥에서1.15m, 방어막 중심은.9m다. 룰이 정령 위치에 맞춰 이동시킨다. 표식은 충돌 없는 시각 모델이다.
- 두 검은 SamuraiCoopBlade_1/2이며 SDK 각 참가자의 오른손 자세에 붙인다. 입구 준비구역은(-1.7,1.2,4)/(+1.7,1.2,4), half(1.25,2,1.5)이며 두 참가자 모두 몸으로 진입한다.
- 강화 구역은 기존Power(-3.7,1.2,9),Reach(+3.7,1.2,9)다. 파트너 대기·동료가방어막을깨야함·자신의검역할·결과후재준비가읽혀야한다.
- 그래픽 담당은 SamuraiGuidanceArt의 별도 협동 적용 진입점 또는 SamuraiCoopArt.Apply(arena)를 제공하고 코드 전용release가 한 번 호출한다. 실제 정합은 최종 캡처와 번들 감사에서 확인한다.

## 2026-12-10 최종 아트 확정

아트 구현과 로컬 시각 검증을 완료하고 이 소스를 동결한다. 최종 API는 `SamuraiCoopArt.Apply(Transform arena)`이며, 실제 `SamuraiCoopRelease.BuildMap()`가 호출한다.

- 아트 소스 SHA-256은 `B21E4B924CCA9EBBA5E0FEAB33392A89DB79D5CF0D7B18617A3669DE5983BB2E`다. 파일별 해시·API·검증 경로는 ART_HANDOFF.json에 있다.
- 작은 본문은 characterSize .55에서 .85로 확대하고, 상태/도움말 배경은6.25×1.48m로 유지했다. 실제28개UI문구와 긴3줄안내를 검사한 최대 물리폭5.90m/높이0.86m는 허용6.05×1.30m 안에 들어온다. 작은 입구 안내는 별도 판폭에 맞췄다.
- Help 하단을 가리던 빈 Power/Reach 배경판·부속 강조선을 제거했다. 동적 강화 라벨은 기존 어두운 문벽을 배경으로 유지한다.
- 금색/청록 준비 원은 x±1.7,z4, 외곽2.48×2.98m로 실제 준비 판정 안에 있다. 준비 원·안내판은 충돌체를 추가하지 않는다.
- 방어막/핵은 각각 중심피벗·단일 렌더러·active GameObject이며 초깃값은 renderer.enabled=false다. radius .68/.29, 위치는 enemy+(0,.9,0)/(0,1.15,0)다. 코드의 핵 판정radius .45를 보존했다.
- 동적 캡처에서 원래 정령 몸체가 노출 핵을 가리는 것을 확인했다. 코드 담당이 노출 중 본체만 숨기는 표시 조건을 반영했고, 04-wave.png 및 09-exposed-core.png에서 청록 핵과 흰 절단선을 확인했다.
- 실제 협동 BuildMap 후 Apply 두 번, marker/기존 collider 서명 보존, 양수 scale, ASCII/내장 LegacyRuntime 글꼴/깊이 재질, 준비·강화 영역과 중앙 통로 검사가 모두 PASS했다. 전용 Unity6000.1.9f1은 exit0으로 종료했다.
- 검증 로그는 art-verify.log, 수치 근거는 art-width-check.json, 상태별 눈높이1.62m 캡처10장은 art-captures/에 있다. 일반 안내/파트너 대기/재시도/강화·역할교대/핵노출을 확인했다.

전용 프로젝트는 C:/Users/USER/Single/.codex/SamuraiArtVerify/SamuraiCoopVerify다. 반복 임포트되던 미사용 공식 맵을 씬 의존closure와 대조한 뒤 이 소유 복사본의 VerificationArchive/UnusedAssets에만 분리했다. 원본 SDK·다른 게임·코드 검증 프로젝트는 변경하지 않았다. 실제 SDK DLL과 SamuraiCoopRelease.BuildMap을 사용했고 가짜 스텁이나 에러 무시는 사용하지 않았다.

재현은 이 프로젝트 Assets/Editor에 Tools/SamuraiArt/SamuraiGuidanceVerify.cs를 복사하고 SAMURAI_ART_OUTPUT을 절대 출력 경로로 지정한 뒤 Unity6000.1.9f1에서 `-batchmode -quit -force-d3d11 -executeMethod SamuraiGuidanceVerify.Run`을 실행한다. 전용 TEMP/TMP는 프로젝트의 TempSamuraiArtSDK다.

Quest 두 대의 양안 시인성·공동 손동작·프레임 성능은 별도 기기 검증이 남아 있다. 캡처는 에디터에서 상태를 배치해 촬영했다. 최종 SDK/Windows·Android 패키징과 업로드는 코드/총괄 담당이 마감한다.
