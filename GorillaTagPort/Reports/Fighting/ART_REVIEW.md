# Fighting 협동 아트/코드 계약

2026-12-03. 목표는 2인 보스 훈련 협동, 1.5.0-coop-qa/maxPlayers2다. 이전 solo 안내는 릴리스에서 제외한다.

한 명은 고단/중단을 두 손으로 막아 보스 경직을 만들고 파트너는 열린 더미 약점을 빠르게 친다. 매 패턴 뒤 역할교대, 세 번의 공동 타격마다 체크포인트이며 세 구간이다. 현재 역할·고/중단·약점 열림·파트너 기다림·두 사람 재시작 판을 명확히 표시해야 한다.

기존 Opponent/PortOrigin/HandPanel/Label을 재사용한다. FightingStatus는3줄36ASCII 이내. EntryInstruction은 2인 공동 입구, 결과판은 SWIPE TO/READY 또는 RETRY/REPLAY다. 양측 보이는 판은 로컬 렌더링이며 상태 동의만 네트워크 입력으로 보낸다.

코드/그래픽 별도 검증 복사본을 사용하고 최종 builder가 그래픽의 재실행 가능한 Apply를 호출한다. 기존 멀티/solo/캠페인 아트와 다른 맵을 덮어쓰지 않는다.

## 협동 접촉계약과 실제 반영

코드 담당이 확정한 버전은 1.5.0-coop-qa, maxPlayers2다. 두 슬롯 시작 몸 위치는 (-.9,1.2,8.7), (.9,1.2,8.7), 더미 중심은 (0,1,10)이다. 방어는 고단 손높이 bodyY+.25~.8, 중단 -.45~+.1과 몸 앞 양손을 사용한다. 방어자가 연 약점은 파트너의 빠른 손만 타격한다. 패턴 후 역할교대, 3회 공동 카운터마다 다음 구간, 총3구간이다. 파트너 이탈·실패는 현재 공동 체크포인트에서 복구하며 양측 보이는 손판 동의를 사용한다.

Assets/Editor/FightingTraining/FightingTrainingCoopArt.cs의 FightingTrainingCoopArt.Apply(content)를 기존 환경 적용 뒤 호출한다. FightingStatus와 EntryInstruction은 3줄36ASCII, HandPanelLabel은 3줄12ASCII에 맞춰 LegacyRuntime.ttf와 배경 내 최대 W폭으로 계산한다. 결과판은 기존 HandPanel을 배경으로 쓴다. 기존 텍스트·더미·판·마커 transform과 collider를 바꾸지 않는다.

FightingCoopGuide 아래 안내판4개와 바닥 시작링2개를 실제 생성했다. 청록 방어판은 고/중단 양손 위치, 황금 카운터판은 파트너가 연 약점/교대, 입구 양쪽 판은 공동단계·양측준비/재시도와 파트너대기/체크포인트복구를 설명한다. 시작링 A/B는 같은 중립색이다. 역할은 패턴마다 교대하므로 슬롯을 방어/타격색으로 고정하지 않았다.

Tools/FightingTraining/FightingCoopArtVerify.cs에서 상호작용 transform·collider 보존, 재적용, ASCII폰트·양수스케일·정면·텍스트폭과 각 슬롯/대기/체크포인트/손판 시점을 확인한다. 상태 예시는 실제 FightingCoop.txt show()의 문구를 사용한다. 캡처는 에디터에서 해당 문구를 적용한 시각 검증이며 네트워크 런타임 검증은 코드 담당의 두 VM 검사로 별도 확인한다.

## 2026-12-03 최종 아트 검증과 인계

최종 Apply는 FightingTrainingCoopArt.Apply(content)다. 코드 담당의 FightingCoopRelease가 FightingTrainingArt.Apply 뒤 이 API를 호출하도록 연결했다. 검증 소스 SHA256은 59a8e9cc9bd5b51e356930c60e42c197df86f0ea207521ce2cdaf0198ecbb4de다. 전체 생성에셋·검증스크립트 해시는 Art/source-hashes.json에 저장했다.

Unity 6000.1.9f1의 .codex/FightingArtVerify, 전용 ArtTemp에서 실제 컴파일·아트 검사를 실행했다. 공통 캠페인 CS8310/CS8754는 소유 담당이 수정한 실제 CoopAdventurePortBuilder.cs를 복사본에 동기화해 해소했다. 최종 로그 Art/logs/Unity-Art.log에 PASS와 종료 코드0이 있다. Fighting 아트 Unity 프로세스는 종료했다.

검사 항목은 기존 상호작용 transform/collider 보존, 반복 적용 시 단일 FightingCoopGuide, ASCII 기본폰트 glyph, 정면방향·양수스케일, 상태/입구3줄36자 및 결과판 폭이다. 모든 안내판에는 어두운 배경을 두었고, 프레임이 배경 앞을 가리던 첫 시각 문제를 수정했다. 동적 상태의 실제 문구와 최대 W폭을 캡처했다.

Art/media에 입구, 방어/타격 설명, 실제 두 시작 슬롯, 파트너대기, 체크포인트, 준비/재시도 손판과 최대폭 확인 등11장의 1440x900 에디터 캡처가 있다. 눈높이는1.55m, FOV66도다. 상태 문구는 현재 FightingCoop.txt show()의 문구를 적용한 시각 확인이며 실제 두 클라이언트 전투/동기화 실행을 대신하지 않는다.

전달 파일은 Assets/Editor/FightingTraining/FightingTrainingCoopArt.cs와 meta, Assets/Port/FightingTraining/CoopBoard.mat·CoopGuard.mat·CoopCounter.mat·CoopSlot.mat·CoopStartRing.asset 및 각 meta다. 새 원본 FightingPort 씬을 이 그래픽 작업에서 덮어쓰지 않고 코드 담당의 최종 협동 빌더가 재생성한다. 최종SDK/Android·Windows번들/공동플레이·권한이양은 코드 담당의1.5.0-coop-qa 결과로 합친다. Quest 두 대의 손가림·높이·실제글자가독성과 성능 확인은 남아 있다.

## 2026-12-09 최종 합류와 필수 결함 수정

새 아트 장식 없이 기존 1.5.0-coop-qa를 최신 실제 FightingCoopRelease 저장씬과 대조했다. 원본/코드 검증복사본의 이전 아트 해시는 일치했다. 통합 감사 첫 실행은 숨은 HandPanelLabel의 옛 HIT FOR NEXT LEVEL 문구가 12자 계약을 넘겨 실패했다. 코드 담당이 Release 초기값을 SWIPE TO / READY로 수정했다.

텍스트 투과를 막기 위해 프로젝트에 이미 있는 Assets/Shaders/3DText_WithCulling.shader의 GUI/Depth Text Shader(ZTest LEqual)를 Fighting 전용 CoopDepthFont.mat로 재사용했다. 공유 셰이더는 수정하지 않았다. 전체 ASCII를 LegacyRuntime.ttf 64 크기 atlas에 요청해 재질에 연결한다. 최종 아트 SHA256은 d6dce3c6c5981f4255aaab250538272e462ef1d5fa30dac28a726b46a19ff050다. 12월3일의 59a8e9... 이후 이 필수 깊이 수정이 최종본이다.

실제 코드 빌더 저장씬의 사본에서 CoopArt를 적용해 Unity6000.1.9f1 아트검사 PASS/exit0을 확인했다. DepthVerify.log와 최신 눈높이 캡처는 Art/Final-20261209에 저장한다. 기존 접촉transform/collider, 반복적용, ASCII기본폰트, depth shader, 정면/양수스케일, 3줄36자 및 손판폭을 검사한다. 최종 아트는 이 시점에 확정해 코드 담당에게 새 소스와 CoopDepthFont.mat/meta를 전달했다. 남은 통합 단계는 코드의 새 해시 적용 최종 저장씬을 읽기복사해 InspectRelease로 확인하는 것이다.

## 2026-12-10 최종 합류 완료

최종 확정 아트는 FightingTrainingCoopArt.Apply(content), SHA256 d6dce3c6c5981f4255aaab250538272e462ef1d5fa30dac28a726b46a19ff050다. 코드 담당의 최종 FightingCoopRelease가 이 소스와 CoopDepthFont.mat를 적용해 저장한 실제 씬을 읽기복사하여 InspectRelease로 검사했다. 코드검증본과 아트검증본의 씬 SHA256은 a71075dff579beb3f855643b600bc6f4bec3809439c068952c2fc684fdea0f03으로 일치한다.

Unity6000.1.9f1의 ReleaseArtFinal.log가 RELEASE PASS 및 종료코드0을 기록했다. 실제 협동 초기문구, LegacyRuntime ASCII폰트, GUI/Depth Text Shader, 정면/양수스케일/3줄문구폭, collider 없는 가이드, 더미중심(0,1,10), 결과판초기숨김을 검사했다. 입구와 A/B눈높이1.62m, 시작링시점4캡처를 시각검토했다. 별도 DepthDelivery.log는 기존transform/collider보존·반복Apply·동적대기/체크포인트/준비재시도판·최대폭 검사를 PASS했다. 아트Unity는 종료됐다.

최종 파일목록/해시와 실제빌더 씬 일치 근거는 Art/Final-20261210/manifest.json, 로그는 같은 폴더 logs/, 실제릴리스시점4캡처는 media/다. 깊이재질 적용 동적문구와 손판11캡처는 Art/Final-20261209/media/에 보관했다. 원본 씬과 공용/다른게임 소스는 이 아트 작업에서 덮어쓰지 않았다. 최종 패키지/Android·Windows native 보고서 감사는 코드 담당의 1.5.0-coop-qa 산출물로 연결한다. Quest 두 대의 손가림·체형별 가독성·실제성능 확인은 남아 있다.
