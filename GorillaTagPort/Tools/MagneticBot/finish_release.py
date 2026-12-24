"""Close the bot package using its actual bundled rules and native reports."""
from pathlib import Path
from zipfile import ZipFile
import hashlib,json,os,subprocess,sys
from check_release import ROOT,audit

output=ROOT/'Exports/Magnetic-2.1.0-bot-qa'
package=output/'MagneticPort.zip'
result=audit(package)
sys.path.insert(0,str(ROOT/'Tools/QA'))
from audit_companion_markers import audit as audit_markers
markers=audit_markers(package)
(output/'companion-marker-audit.json').write_text(json.dumps(markers,indent=2),encoding='utf-8')
with ZipFile(package) as archive:
    code=json.loads(archive.read('package.json'))['customGamemodeScript'].replace('\r\n','\n')
source=output/'packaged-source.luau';source.write_text(code,encoding='utf-8')
env=os.environ.copy();env['MAGNETIC_BOT_SOURCE']=str(source.resolve())
tests=subprocess.run([sys.executable,str(ROOT/'Tests/Magnetic/test_bot.py')],env=env,capture_output=True,text=True)
(output/'packaged-input-tests.log').write_text(tests.stdout+tests.stderr,encoding='utf-8');tests.check_returncode()
compiled=subprocess.run([str(ROOT.parent/'.codex/luau-runtime-check/luau-compile.exe'),str(source)],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE,text=True)
(output/'luau-compile.log').write_text('exit='+str(compiled.returncode)+'\n'+compiled.stderr,encoding='utf-8');compiled.check_returncode()
(output/'package-audit.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
inputs={}
for name in json.loads((ROOT/'Assets/Port/MagneticBot/Sources.json').read_text())['scripts']:
    inputs[name]=hashlib.sha256((ROOT/'Assets/Port'/name).read_bytes()).hexdigest()
inputs['CompanionMarkers.cs']=hashlib.sha256((ROOT/'Assets/Editor/CompanionMarkers.cs').read_bytes()).hexdigest()
manifest={k:v for k,v in result.items() if k!='platforms'}
manifest.update(local_package_ready=True,quest_two_headsets='unverified',external_upload='coordinator pending',
                source_inputs=inputs,checks=['actual ZIP source: one human plus bot, role swap, replay, idle/tracking/handover and two-human regression PASS',
                'official Luau exit0','SDK/Windows/Android, per-platform native reports and bundle hash match',
                '4 hidden collision-free companion markers, positive scale, real depth shader/atlas/font and characterSize .42'])
(output/'release-manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
readme=f'''# Magnetic Run {result['version']}

로컬 봇 동료 패키지 준비 완료. maxPlayers2, 혼자+봇 또는 실제2인 협동. 실제 Quest는 미검증이다.

ZIP {result['zip']}

크기 {result['bytes']} bytes, SHA256 {result['sha256']}.

혼자 입장하면 약1.5초 뒤 봇이 합류한다. 왼쪽 YOU 시작 원에 몸을 넣어 시작한다. 사람은 1·3구간 청록 손판 유지 후 봇의 노랑 유지에 맞춰 건넌다. 2구간은 봇이 먼저 청록을 유지하므로 사람이 건너 노랑을 해제하고 계속 유지해 봇을 통과시킨다. 실제 손 접촉·몸 이동이 필요하며 정지한 사람 대신 봇이 완료하지 않는다. 세 구간 후 초록 출구로 이동한다. 재시작은 원 밖으로 나왔다 YOU 원에 다시 진입한다. 실제 두번째 사람이 들어오면 봇이 철수하고 현재 반구간 체크포인트로 복구한다.

package-audit.json, companion-marker-audit.json, packaged-input-tests.log, luau-compile.log, 두 플랫폼 native-build-report JSON/원본 .buildreport가 근거다. SDK Build Finished Failure 표기와 달리 각 플랫폼 빌드 반환 후 저장·새 에디터에서 재판독한 native 보고서는 Succeeded/errors0이며 실제 ZIP 번들 SHA256과 연결된다.

재생성은 Tools/MagneticBot/build_bot.ps1 -Action BuildAndExport 및 -Action InspectBuildReport 후 finish_release.py다. 감사의 Unity 기본 resource 해석을 위해 finish_release.py는 C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/Resources CWD에서 실행한다. 전용 MagneticBotVerify/TempMagneticBotSDK를 사용한다. 기존2.0.0 ZIP은 보존한다. 봇은 SDK Player·PortNet회원·권한·RPC발신자가 아니며 게임의 가상 동료 동작 계층에만 참여한다. SDK sender 인증 한계와 마지막 커밋 이후 롤백 가능성은 남아 있다. 실기기 손 감각·양안·프레임·2헤드셋 네트워크 검증은 미실시이며 업로드는 총괄 담당이다.
'''
(output/'README.md').write_text(readme,encoding='utf-8')
print(json.dumps(manifest,indent=2))
