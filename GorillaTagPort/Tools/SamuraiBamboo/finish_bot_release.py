"""Finalize the practice-bot ZIP only after export and native evidence exist."""
from pathlib import Path
import json, hashlib, subprocess, os, shutil
from check_bot_release import audit
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Exports/Samurai-1.5.0-bot-qa'
REPORT=ROOT/'Reports/Samurai'
data=audit(OUT/'SamuraiPort.zip')
source=OUT/'SamuraiBot-packaged.luau'
env=dict(os.environ,SAMURAI_BOT_SOURCE=str(source))
tests=subprocess.run(['python',str(ROOT/'Tests/test_samurai_bot.py')],cwd=ROOT,env=env,capture_output=True,text=True)
(REPORT/'bot-packaged-tests.log').write_text(tests.stdout+tests.stderr,encoding='utf-8')
assert tests.returncode==0,tests.stderr
compiler=ROOT.parent/'.codex/luau-runtime-check/luau-compile.exe'
compiled=subprocess.run([str(compiler),str(source)],capture_output=True)
(REPORT/'bot-packaged-luau.log').write_text('Official Luau; ZIP extracted source; exit='+str(compiled.returncode)+'\n'+compiled.stderr.decode(errors='replace'),encoding='utf-8')
assert compiled.returncode==0
sdk=json.loads((OUT/'native-build-report.json').read_text())
assert sdk['result']=='Succeeded' and sdk['platform']=='Android' and sdk['totalErrors']==sdk['totalWarnings']==0
native=json.loads((OUT/'native-platform-reports.json').read_text())
assert {r['platform'] for r in native['reports']}=={'StandaloneWindows64','Android'}
for row in native['reports']:
    assert row['result']=='Succeeded' and row['errors']==row['warnings']==0
    p=Path(row['bundle']);row['sha256']=hashlib.sha256(p.read_bytes()).hexdigest();row['bytes']=p.stat().st_size
(OUT/'native-platform-reports.json').write_text(json.dumps(native,indent=2))
assert 'SDK VALIDATION PASS no SDK validation messages' in (REPORT/'bot-BuildAndExport-1.5.0.log').read_text(errors='replace')
shutil.copyfile(source,OUT/'SamuraiBot-source.luau')
manifest={k:data[k] for k in ('version','path','bytes','sha256','source_sha256','maxPlayers','art_sources')}
manifest.update(local_package_ready=True,public_release_ready=False,unity='6000.1.9f1',
    sdk_validation='PASS zero messages',zip_crc='PASS',actual_sdk_bundles='PASS Windows/Android exact source/2 players/bot objects/positive scale/no bot collider/font/depth/.42 text',
    extracted_input_tests='10 PASS one human plus bot and two-human regression',official_luau_exit=0,
    sdk_last_persisted_report=sdk,independent_native_reports=native,
    build_report_scope='SDK logs contain Build Finished Failure. SDK persisted last Android report is Succeeded/0/0. First independent Android attempt stalled and was stopped; retry completed exit0 before cleanup. Immediate native Windows and Android BuildReport checks both Succeeded/0/0 are preserved in bot-native-retry.log; independent reports are not claimed as SDK Windows report. Actual SDK ZIP bundles audited independently.',
    quest_two_devices='NOT TESTED',external_upload='NOT PERFORMED',
    evidence=['package-audit.json','native-build-report.json','native-platform-reports.json','../../Reports/Samurai/bot-packaged-tests.log','../../Reports/Samurai/bot-packaged-luau.log'])
(OUT/'release-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
(REPORT/'bot-verification.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
p=OUT/'README.md';text=p.read_text(encoding='utf-8')
text=text.replace('현재 입력 테스트/공식 Luau 컴파일 완료, Unity SDK/Windows·Android Export 슬롯 대기다. 아직 배포 ZIP은 생성하지 않았다. 기존1.4.0 출력은 보존했다.','로컬 패키지 준비 완료. 최종 ZIP 추출 원문으로 한사람+봇 및 실제2인 회귀10검사·공식Luau·SDK메시지0·Windows/Android 실제번들·봇객체/충돌없음/폰트/depth/문자크기.42/CRC 감사를 통과했다. 기존1.4.0 출력은 보존했다.')
text=text.replace('재생성(총괄 Unity 슬롯 배정 후):','재생성(총괄 Unity 슬롯 배정 후):')
text=text.split('\n\nZIP: ')[0]
text+='\n\nZIP: '+str(data['bytes'])+' bytes\n\nSHA256: '+data['sha256']+'\n\n'+manifest['build_report_scope']+'\n\n검증 캐시는 종료된 자기 SamuraiCoopVerify를 재사용하며 고유 TempSamuraiBotSDK/새 출력 경로로 격리했다. 최종 문서 재감사는 python Tools/SamuraiBamboo/finish_bot_release.py로 수행한다.\n'
p.write_text(text,encoding='utf-8')
status='\n\n## 1.5.0-bot-qa 최종 로컬 패키지 준비 완료\n\n'+json.dumps(manifest,ensure_ascii=False,indent=2)+'\n\n이 절이 앞의 슬롯대기 상태를 대체한다. 기존 협동 ZIP은 보존했다. 실제 Quest 두 대/공개배포/업로드는 미실시다.\n'
with (REPORT/'STATUS.md').open('a',encoding='utf-8') as f:f.write(status)
for name in ('PORT_LOG.md','PORTING_STRATEGY.md'):
    with (ROOT/name).open('a',encoding='utf-8') as f:f.write('\n\n## Samurai 1.5.0-bot-qa 최종 패키지\n\n'+str(data['bytes'])+' bytes / SHA256 '+data['sha256']+'; 최종추출원문 한사람+봇/2인10검사·Luau·SDK·양번들·봇폰트/depth/CRC PASS. 로컬준비완료, Quest2대미검증. Reports/Samurai/STATUS.md와 새출력 release-manifest.json 참조.\n')
print(json.dumps(manifest,ensure_ascii=False,indent=2))
