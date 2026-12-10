"""Finalize evidence for the exact audited Samurai cooperative package."""
from pathlib import Path
import hashlib, json, shutil, subprocess, os
from check_coop_release import audit

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Exports/Samurai-1.4.0-coop-qa'
REPORT=ROOT/'Reports/Samurai'
result=audit(OUT/'SamuraiPort.zip')
source=OUT/'SamuraiCoop-packaged.luau'
env=dict(os.environ,SAMURAI_COOP_SOURCE=str(source))
tests=subprocess.run(['python',str(ROOT/'Tests/test_samurai_coop.py')],cwd=ROOT,env=env,capture_output=True,text=True)
(REPORT/'coop-packaged-tests.log').write_text(tests.stdout+tests.stderr,encoding='utf-8')
assert tests.returncode==0,tests.stderr
compile_result=subprocess.run([str(ROOT.parent/'.codex/luau-runtime-check/luau-compile.exe'),str(source)],capture_output=True)
(REPORT/'coop-luau-compile.log').write_text('Official Luau compiler; final ZIP extracted source\nexit='+str(compile_result.returncode)+'\n'+compile_result.stderr.decode(errors='replace'),encoding='utf-8')
assert compile_result.returncode==0
sdk=json.loads((OUT/'native-build-report.json').read_text())
assert sdk['platform']=='Android' and sdk['result']=='Succeeded' and sdk['totalErrors']==sdk['totalWarnings']==0
native=json.loads((OUT/'native-platform-reports.json').read_text())
assert {r['platform'] for r in native['reports']}=={'StandaloneWindows64','Android'}
for r in native['reports']:
    assert r['result']=='Succeeded' and r['errors']==r['warnings']==0
    bundle=Path(r['bundle'])
    assert bundle.is_file()
    r['bytes']=bundle.stat().st_size
    r['sha256']=hashlib.sha256(bundle.read_bytes()).hexdigest()
(OUT/'native-platform-reports.json').write_text(json.dumps(native,indent=2),encoding='utf-8')
assert 'SDK VALIDATION PASS no SDK validation messages' in (REPORT/'coop-BuildAndExport-1.4.0.log').read_text(errors='replace')
art=json.loads((REPORT/'ART_HANDOFF.json').read_text(encoding='utf-8-sig'))
assert art['frozen'] and art['exitCode']==0
assert art['sourceSha256']==result['art_sources']['Assets/Editor/SamuraiArt/SamuraiCoopArt.cs']
shutil.copyfile(source,OUT/'SamuraiCoop-source.luau')
stale=OUT/'packaged-current-source.luau'
if stale.exists(): shutil.copyfile(source,stale)
manifest={k:result[k] for k in ('version','path','bytes','sha256','source_sha256','maxPlayers','art_sources')}
manifest.update(date='2026-12-10',local_package_ready=True,public_release_ready=False,
    unity='6000.1.9f1',sdk_validation='PASS; zero messages',packaged_physical_input_2vm='7 checks PASS',
    official_luau_compile_exit=0,zip_crc='PASS',bundle_content_audit='PASS both SDK ZIP bundles',
    sdk_persisted_build_report=sdk,independent_native_platform_reports=native['reports'],
    build_report_note='SDK log prints Build Finished, Result: Failure. Persisted SDK last report is Android Succeeded/0 errors/0 warnings. Separate native builds of the same saved scene captured each platform report immediately; both Succeeded/0/0. Independent native reports are not claimed to be the SDK Windows report.',
    quest_two_devices='NOT TESTED; required before public release',external_upload='NOT PERFORMED',
    evidence=['package-audit.json','native-build-report.json','native-platform-reports.json','../../Reports/Samurai/coop-packaged-tests.log','../../Reports/Samurai/coop-luau-compile.log','../../Reports/Samurai/ART_HANDOFF.json'])
(OUT/'release-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
(REPORT/'verification.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
readme=(OUT/'README.md').read_text(encoding='utf-8-sig')
readme=readme.replace('& Tools/SamuraiBamboo/build_coop.ps1 -BuildReportOnly','& Tools/SamuraiBamboo/build_coop.ps1 -BuildReportOnly\n& Tools/SamuraiBamboo/build_coop.ps1 -NativeAuditOnly') if '-NativeAuditOnly' not in readme else readme
readme=readme.replace('검증 로그와 최신 상태는 Reports/Samurai/STATUS.md에 있다. 이 README 작성 시점의 SDK/ZIP 최종 감사는 진행 중이며, 최종 해시는 감사 후 release-manifest.json에 기록한다.','로컬 패키지 준비 완료(2026-12-10). 최종 ZIP 추출 원문으로 독립 2VM 실제 손/몸 입력 7검사와 공식 Luau 컴파일을 통과했다. SDK 메시지0, 양플랫폼 번들의 원문·2인·필수객체·폰트·깊이재질·아트hash·CRC 감사 PASS다. 자세한 근거는 Reports/Samurai/STATUS.md 및 release-manifest.json이다.\n\nSDK 로그에는 Build Finished, Result: Failure가 찍히지만 SDK의 마지막 저장 BuildReport(Android)는 Succeeded/오류0/경고0이다. 별도로 같은 최종 저장 씬을 두 플랫폼에서 네이티브 빌드해 호출 직후 각 BuildReport의 Succeeded/오류0/경고0을 확인했다. 이 별도 보고서를 SDK Windows 보고서로 간주하지 않는다. 두 SDK 실제 번들 자체는 package-audit.json으로 검사했다.')
readme+='\n\n최종 ZIP: SamuraiPort.zip — '+str(result['bytes'])+' bytes\n\nSHA256: '+result['sha256']+'\n\n방어막이 열리면 정령 본체를 숨겨 청록 핵을 표시한다. 현재 노출 상태는 art-captures/09-exposed-core.png에 기록했다.\n' if result['sha256'] not in readme else ''
(OUT/'README.md').write_text(readme,encoding='utf-8')
status=f'''# Samurai Bamboo 2인 협동판 — 로컬 패키지 준비 완료

2026-12-10. 독립 CUSTOM 맵, 버전 {result['version']}, maxPlayers2. 공개 배포 전 Quest 두 대 검증은 남아 있다.

- ZIP: {result['path']}
- 크기: {result['bytes']} bytes
- SHA256: {result['sha256']}
- 최종 ZIP 추출 합성 원문 SHA256: {result['source_sha256']}
- 동결 아트 C# SHA256: {art['sourceSha256']}

방어막 담당과 핵 담당이 서로 다른 실제 플레이어여야 처치할 수 있다. 3웨이브 사이 역할을 교대하고 각자 몸으로 강화를 선택한다. 한 명만 있으면 대기하며, 이탈/교체 시 현재 웨이브 체크포인트로 복구한다. 공동 실패·클리어·준비 원 재진입 재시작을 구현했다. 하드웨어 버튼은 필수가 아니다. 방어막 해제 중 본체만 숨겨 핵 가림을 해결했다.

최종 ZIP 추출 원문의 독립 2VM 실제 SDK 손/몸 입력 7검사가 전부 PASS다. 단독 대기, 양측 필수 기여·잘못된 역할 거절, 3웨이브/강화/교대/클리어/재시작, 이탈·추적손실·교체 복구, 공동 실패, 중복/지연/손실·저ID 복구·권한이양을 포함한다. 공식 Luau compile exit0. coop-packaged-tests.log, coop-luau-compile.log를 따른다.

Unity6000.1.9f1 SDK Validation 메시지0·Export 종료0. 실제 ZIP의 Windows/Android UnityFS 모두 정확한 합성 원문·maxPlayers2·CUSTOM7·필수 노드·내장 폰트·깊이 텍스트 재질·아트/모델·CRC 감사를 통과했다. package-audit.json은 두 플랫폼 객체/재질/폰트와 번들 bytes/hash를 기록한다.

SDK 로그의 Build Finished, Result: Failure 문자열은 보존했다. SDK 마지막 저장 BuildReport는 Android Succeeded/errors0/warnings0(native-build-report.json)이다. 같은 최종 저장 씬을 별도로 네이티브 Windows/Android 빌드하여 호출 직후 캡처한 각 보고서도 Succeeded/errors0/warnings0(native-platform-reports.json)이다. 이 독립 보고서를 SDK Windows 보고서로 주장하지 않는다. SDK 실제 ZIP 번들은 별도로 직접 검사했다.

그래픽 ART_HANDOFF.json/ART_REVIEW.md/art-width-check.json/art-verify.log에서 반복 Apply·marker/collider 보존·준비 영역·ASCII/depth/font·실측 폭5.90m/높이0.86m(한도6.05x1.30) PASS를 확인했다. art-captures의 10개 눈높이1.62m 에디터 상태 캡처에서 안내·복구·교대·핵 노출을 확인했다. 실제 Quest 촬영이나 기기 플레이로 주장하지 않는다.

재생성: Tools/SamuraiBamboo/build_coop.ps1 → -BuildReportOnly → -NativeAuditOnly → python Tools/SamuraiBamboo/finish_release.py. 전용 프로젝트 C:/Users/USER/Single/SamuraiCoopVerify, 고유 TempSamuraiCoopSDK. 출력 README의 플레이 순서를 따른다. 최종 release-manifest.json에 bytes/hash/근거가 있다.

기존 솔로·4인·보류 캠페인 작업은 보존했고 공통 Net/다른 게임 소스는 변경하지 않았다. 외부 업로드·커밋·푸시는 수행하지 않았다. 실제 Quest 두 대의 CUSTOM 동작·양안 가독성·성능 미검증이 남은 제약이며 공개 배포 준비 완료로 표시하지 않는다. SDK onEvent에는 인증된 발신자 인수가 없어 정상 협동 클라이언트 방을 전제로 한다.
'''
(REPORT/'STATUS.md').write_text(status,encoding='utf-8')
entry='\n\n## Samurai — 2026-12-10 독립 2인 협동 로컬 패키지 마감\n\n방어막/핵의 필수 역할분담·웨이브 교대·공동 체크포인트/재시작을 구현했다. 동결 B21E4B 아트와 핵 노출 표시를 통합한 최종 ZIP 추출원문 실제2VM 7검사·공식Luau·SDK 메시지0·Windows/Android 실제 번들 원문/2인/폰트/depth/아트/CRC 감사를 통과했다. SDK 마지막 Android 및 별도 양플랫폼 native BuildReport의 Succeeded/오류0/경고0과 로그 Failure 문자열의 구분은 Reports/Samurai/STATUS.md에 기록했다. 로컬 준비 완료, Quest2대·공개배포·업로드는 미실시다. 최종 bytes/hash/재생성은 Exports/Samurai-1.4.0-coop-qa/release-manifest.json 및 README를 따른다.\n'
for name in ('PORT_LOG.md','PORTING_STRATEGY.md'):
    p=ROOT/name
    if '## Samurai — 2026-12-10 독립 2인 협동 로컬 패키지 마감' not in p.read_text(encoding='utf-8-sig'):
        with p.open('a',encoding='utf-8') as f:f.write(entry)
print(json.dumps(manifest,ensure_ascii=False,indent=2))
