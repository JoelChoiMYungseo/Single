"""Close the release only after the packaged rules, native reports and both bundles pass."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import os
import subprocess
import sys

from check_release import ROOT,audit

output=ROOT/'Exports/Magnetic-2.0.0-coop-qa'
package=output/'MagneticPort.zip'
result=audit(package)
with ZipFile(package) as archive:
    code=json.loads(archive.read('package.json'))['customGamemodeScript'].replace('\r\n','\n')
source=output/'packaged-source.luau'
source.write_text(code,encoding='utf-8')
env=os.environ.copy()
env['MAGNETIC_COOP_SOURCE']=str(source.resolve())
tests=subprocess.run([sys.executable,str(ROOT/'Tests/Magnetic/test_coop.py')],env=env,
                     capture_output=True,text=True)
(output/'packaged-2vm-tests.log').write_text(tests.stdout+tests.stderr,encoding='utf-8')
tests.check_returncode()
compile_result=subprocess.run([str(ROOT.parent/'.codex/luau-runtime-check/luau-compile.exe'),str(source)],
                              stdout=subprocess.DEVNULL,stderr=subprocess.PIPE,text=True)
(output/'luau-compile.log').write_text('exit='+str(compile_result.returncode)+'\n'+compile_result.stderr,encoding='utf-8')
compile_result.check_returncode()
inputs=json.loads((output/'build-inputs.json').read_text(encoding='utf-8'))
handoff=ROOT/'Reports/Magnetic/DuoArt/ART_HANDOFF.json'
assert hashlib.sha256(handoff.read_bytes()).hexdigest()==inputs['art_handoff_sha256'],'Final art handoff changed'
result['art_handoff_sha256']=inputs['art_handoff_sha256']
result['source_inputs']=inputs['source_files']
(output/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
manifest={'version':result['version'],'validation_date':'2026-12-10','zip':result['zip'],'bytes':result['bytes'],'sha256':result['sha256'],
          'maxPlayers':2,'gameplay':'two-player role-dependent cooperation','local_package_ready':True,
          'quest_two_headsets':'unverified','external_upload':'coordinator pending',
          'source_sha256':result['source_sha256'],'art_handoff_sha256':inputs['art_handoff_sha256'],
          'art_files':inputs['art_files'],'source_inputs':inputs['source_files'],
          'checks':{'sdk':'Unity 6000.1.9f1 validation and export passed','two_platform_native_reports':'Succeeded, zero errors; bundle SHA256 matches ZIP',
                    'bundle_audit':'both native bundles parsed, embedded source exact, maxPlayers2, fonts and depth text verified',
                    'packaged_2vm_tests':'5 passed, physical SDK hand/body poses','luau_compile_exit':0},
          'art_review':str((ROOT/'Reports/Magnetic/DuoArt/Unity-ArtReview.log').resolve())}
(output/'release-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
readme=f'''# Magnetic Run 2인 협동 {result['version']}

로컬 협동 패키지 준비 완료. Quest 두 대 실기기 플레이는 미검증이다.

- ZIP {result['zip']}
- 크기 {result['bytes']:,} bytes
- SHA256 {result['sha256']}
- CUSTOM 원문 SHA256 {result['source_sha256']}
- 최종 아트 인계 SHA256 {inputs['art_handoff_sha256']}
- maxPlayers=2, CUSTOM=7, Windows/Android 번들을 포함한다.

## 플레이

1. 두 사람이 각자의 색 원에 몸으로 들어가 준비한다. 한 명일 때는 파트너 대기다.
2. 1구간은 플레이어1이 청록 손자국을 0.6초 유지한다. 플레이어2가 다리를 건너 노랑 손판을 0.4초 만져 잠금을 해제한다.
3. 플레이어2가 노랑 손판을 0.6초 유지하는 동안 플레이어1이 건너 초록 플랫폼에 합류한다. 몸은 장치1.8m 이내, 손은 접촉점0.65m 이내여야 한다.
4. 2구간은 플레이어2가 먼저 고정한다. 3구간은 플레이어1이 먼저 고정한다. 두 사람 모두 구간마다 고정과 통과를 수행한다.
5. 세 다리를 해결한 뒤 둘이 초록 출구에 도착하면 공동 클리어다. 재시작은 둘이 원 밖으로 나왔다 각자의 초록 재시작 원에 다시 진입한다.
6. 낙하·장치유지 해제 시 현재 구간 체크포인트에서 재시도한다. 반대편 잠금을 푼 뒤 실패하면 이미 건넌 동료는 반대편으로 복귀한다. 주황 손판도 체크포인트 재시도를 요청한다.
7. 파트너 이탈 중에는 진행을 보류한다. 재접속/교체 후 두 슬롯과 직전 체크포인트를 복구한다. 하드웨어 버튼은 필수가 아니다.

## 검증 근거

- package-audit.json — ZIP CRC, 정확한 CUSTOM 원문·maxPlayers2, 두 UnityFS 번들, 필수 객체·폰트·depth 재질·다리 콜라이더·최종 아트.
- packaged-2vm-tests.log — ZIP에서 추출한 실제 원문으로 5개 독립2VM 입력 검사. 정상경로·상호기여/교대·공동출구/재시작·1인완료금지·손해제/낙하·파트너이탈/복귀·권한이양·중복/지연/유실을 확인했다.
- native-build-report-Windows.json / Android.json 및 원본 .buildreport — SDK가 각 플랫폼 번들 빌드를 반환한 직후 저장하고 새 에디터에서 재판독했다. 실제 ZIP 번들 SHA256과 연결한다. SDK의 Build Finished 로그 표기보다 저장된 해당 report의 platform/result/totalErrors를 판독했다.
- build-inputs.json / release-manifest.json — 원본과 검증 복사본의 최종 아트·룰 입력과 산출물 해시.
- Reports/Magnetic/Coop/Unity-BuildAndExport.log / Unity-InspectBuildReport.log — 공식 SDK 검증·내보내기·보고서 재판독.
- Reports/Magnetic/DuoArt/Unity-ArtReview.log 및 media — 실제 빌더/반복 아트·충돌체/3개 틈·10개 상태/깊이 캡처. 에디터 재현이며 실기기 플레이와 구분한다.

## 재생성

프로젝트 루트 C:/Users/USER/Single에서 실행한다.

```powershell
python GorillaTagPort/Tests/Magnetic/test_coop.py
GorillaTagPort/Tools/MagneticCoop/build_coop.ps1 -Action BuildAndExport
GorillaTagPort/Tools/MagneticCoop/build_coop.ps1 -Action InspectBuildReport
Set-Location 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/Resources'
python C:/Users/USER/Single/GorillaTagPort/Tools/MagneticCoop/finish_release.py
```

두 번들 감사에서 UnityPy가 Unity 기본 Font/Material 자원을 해석하므로 finish_release.py와 check_release.py는 위 Unity Resources 작업 디렉터리에서 실행한다. SDK 로그의 두 Build Finished, Result: Failure 표기는 Windows/Android 각각 남아 있으나 해당 빌드가 반환한 실제 native BuildReport는 모두 Succeeded·오류0·경고0이다. 원본 .buildreport와 각 플랫폼 JSON·실제 번들 SHA256을 판독 근거로 보존했다.

전용 MagneticCoopVerify와 TempMagneticCoopSDK를 사용한다. 기존 솔로·경쟁·캠페인 소스는 이번 ZIP에 포함되지 않는다. 공식 SDK onEvent에는 인증된 sender 인자가 없어 수정되지 않은 클라이언트 방을 전제로 한다. 권한 변경 시 마지막 커밋 이후 진행은 롤백될 수 있다. Quest 두 대의 손 접촉 감각·양안 가독성·프레임 성능·완주시간은 후속 실기기 확인 항목이다. 외부 업로드는 총괄에서 진행한다.
'''
(output/'README.md').write_text(readme,encoding='utf-8')
print(json.dumps({key:manifest[key] for key in ('version','zip','bytes','sha256','maxPlayers','local_package_ready','quest_two_headsets')},indent=2))
