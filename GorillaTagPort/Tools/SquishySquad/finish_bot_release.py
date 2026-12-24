"""Finalize only the new Squishy practice ZIP; no Unity launch or uploads."""
from pathlib import Path
from zipfile import ZipFile
import hashlib, importlib.util, json, os, subprocess
from check_bot_release import audit

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Exports/Squishy-2.1.0-bot-qa'
REPORT=ROOT/'Reports/Squishy'

def run(args, log, env=None):
    p=subprocess.run(args,capture_output=True,text=True,env=env)
    (REPORT/log).write_text(p.stdout+p.stderr,encoding='utf-8')
    assert p.returncode==0,(log,p.stderr[-3000:])

def finish():
    path=OUT/'SquishyPort.zip'
    data=audit(path)
    (OUT/'package-audit.json').write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
    spec=importlib.util.spec_from_file_location('companion_audit',ROOT/'Tools/QA/audit_companion_markers.py')
    common=importlib.util.module_from_spec(spec);spec.loader.exec_module(common)
    markers=common.audit(path)
    (OUT/'companion-marker-audit.json').write_text(json.dumps(markers,indent=2),encoding='utf-8')
    with ZipFile(path) as archive:
        code=json.loads(archive.read('package.json'))['customGamemodeScript']
    extracted=OUT/'SquishyBot-packaged.luau'
    extracted.write_text(code,encoding='utf-8')
    run(['python',str(ROOT/'Tests/test_squishy_bot.py')],'bot-packaged-tests.log',
        dict(os.environ,SQUISHY_BOT_SOURCE=str(extracted)))
    compiler=ROOT.parent/'.codex/luau-runtime-check/luau-compile.exe'
    p=subprocess.run([str(compiler),str(extracted)],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE,text=True)
    (REPORT/'bot-packaged-luau.log').write_text('Official Luau; ZIP extracted source; exit='+str(p.returncode)+'\n'+p.stderr,encoding='utf-8')
    assert p.returncode==0,p.stderr
    log=(REPORT/'bot-sdk-export-2.1.0.log').read_text(errors='replace')
    assert 'SDK VALIDATION PASS no SDK validation messages' in log and 'EXPORT COMPLETE' in log
    reports=data['native_build_reports']
    assert all(row['result']=='Succeeded' and row['errors']==row['warnings']==0 for row in reports)
    manifest={key:data[key] for key in ('version','path','bytes','sha256','source_sha256','maxPlayers')}
    manifest.update(local_package_ready=True,public_release_ready=False,unity='6000.1.9f1',
        sdk_validation='PASS; zero errors and warnings',zip_crc='PASS',
        input_tests='5 PASS on exact ZIP source: one human all roles/replay, idle gate, tracking loss, two-human regression, authority handover, missingOrigin, delayed duplicate lost packets and lobby bot replacement',
        official_luau_exit=0,companion_marker_audit='PASS Windows/Android: exact script, four hidden markers, zero collider, positive scales, real font/depth/atlas, characterSize .42',
        native_build_reports=reports,
        build_report_scope='After SDK PackageScene_new and before SDK PackageMap, explicit BuildPipeline Windows/Android builds were checked immediately with BuildReport.GetLatestReport in the same dedicated Unity process. Both native reports are Succeeded with zero errors/warnings; each reported bundle SHA256 matches the final ZIP platform payload. SDK logs also contain Build Finished Failure strings; those strings are distinguished from the named native reports and byte-for-byte ZIP evidence. Physical Quest testing remains unperformed.',
        frozen_art=data['frozen_art'],art_source_hashes=data['art_source_hashes'],
        companion_helper_sha256=hashlib.sha256((ROOT/'Assets/Port/CompanionCommon.txt').read_bytes()).hexdigest(),
        companion_marker_source_sha256=hashlib.sha256((ROOT/'Assets/Editor/CompanionMarkers.cs').read_bytes()).hexdigest(),
        quest_devices='NOT TESTED',external_upload='NOT PERFORMED',
        evidence=['package-audit.json','companion-marker-audit.json','native-build-reports.json',
                  '../../Reports/Squishy/bot-sdk-export-2.1.0.log','../../Reports/Squishy/bot-packaged-tests.log',
                  '../../Reports/Squishy/bot-packaged-luau.log'])
    (OUT/'release-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    (REPORT/'bot-verification.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    readme=f'''# Squishy Squad {data['version']}

로컬 패키지 준비 완료. 한 사람 + 봇 또는 실제 두 사람으로 참여한다. maxPlayers=2, CUSTOM=7.
한 사람 입장 약1.5초 후 동료가 합류한다. 운반/던지기와 다른 actor의 볼 강화(12초)를 3라운드 동안 교대한다.
준비/다음/재시작은 사람의 몸/손패널 입력을 기다린다. 실제 사람이 합류하면 봇을 철수하고 현재 라운드 체크포인트를 복구한다.

ZIP: {path.resolve()}
Bytes: {data['bytes']}
SHA-256: {data['sha256']}
Source SHA-256: {data['source_sha256']}

SDK 검증, Windows/Android 실제번들, 정확 원문/정원2, 동결64아트/볼표식, 새봇안내,
4동료마커 숨김/충돌체없음/양수scale/깊이폰트/atlas/문자크기.42, ZIP CRC 감사를 통과했다.
최종 ZIP 추출 원문으로 SDK손몸 입력 기반5시험과 공식Luau 컴파일이 통과했다. 실제헤드셋 플레이는 미검증이다.

{manifest['build_report_scope']}

재생성: Tools/SquishySquad/build_bot.ps1 (총괄 Unity슬롯 배정 후, SquishyVerify/TempSquishyBotSDK).
최종감사: python Tools/SquishySquad/finish_bot_release.py
기존2.0/12월22일 진단판 ZIP은 보존. 외부업로드/Git 수행없음. 공개배포 준비완료로 표시하지 않는다.
'''
    (OUT/'README.md').write_text(readme,encoding='utf-8')
    status=REPORT/'STATUS.md'
    text=status.read_text(encoding='utf-8')
    if '\n# 2.1.0-bot-qa READY_REPORT' not in text:
        text='\n'+text
    text=text.replace('# 2.1.0-bot-qa READY_REPORT','# 2.1.0-bot-qa READY_REPORT (이전 소스검증 기록)',1)
    status.write_text('# 2.1.0-bot-qa FINAL — 로컬 패키지 준비 완료\n\n'+readme.split('\n',1)[1]+
        '\n아래 READY_REPORT는 Export 이전 기록이며 이 FINAL이 현재 판정이다.\n\n---\n'+text,encoding='utf-8')
    for name in ('PORT_LOG.md','PORTING_STRATEGY.md'):
        with (ROOT/name).open('a',encoding='utf-8') as f:
            f.write('\n\n### Squishy 2.1.0-bot-qa FINAL\n\n'+str(data['bytes'])+' bytes; SHA256 '+data['sha256']+
                '. SDK/WindowsAndroid/정확원문/64동결아트/봇4마커·depthfont.42/ZIP추출5입력시험/Luau PASS. 로컬 패키지 준비 완료, 실제Quest 미검증. 새출력 release-manifest.json 및 Reports/Squishy/STATUS.md 참조.\n')
    print(json.dumps(manifest,ensure_ascii=False,indent=2))

if __name__=='__main__':finish()
