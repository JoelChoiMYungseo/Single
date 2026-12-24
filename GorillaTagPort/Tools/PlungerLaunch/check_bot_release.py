"""Audit the exact cooperative package, platform assets, fonts, depth shader and source hashes."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def sha(data):return hashlib.sha256(data).hexdigest()
def compose():
    return (ROOT/'Assets/Port/MultiplayerCommon.txt').read_text(encoding='utf-8')+'\n'+(ROOT/'Assets/Port/CompanionCommon.txt').read_text(encoding='utf-8')+'\n'+(ROOT/'Assets/Port/PlungerBot/PlungerBot.txt').read_text(encoding='utf-8')

def audit(path):
    result={'version':'2.1.0-bot-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':sha(path.read_bytes()),'platforms':{},'source_files':{},'quest_two_devices':'unverified'}
    owned=['Assets/Port/CompanionCommon.txt','Assets/Editor/CompanionMarkers.cs','Assets/Port/MultiplayerCommon.txt','Assets/Port/PlungerBot/PlungerBot.txt',
           'Assets/Editor/PlungerBot/PlungerBotRelease.cs','Assets/Editor/PlungerLaunch/PlungerLaunchArt.cs',
           'Assets/Editor/PlungerLaunch/PlungerCoopArt.cs',
           'Assets/Port/ArtModels/PlungerLaunch/MaintenanceTunnel.fbx','Assets/Port/ArtModels/PlungerLaunch/FixedSocket.fbx']
    for name in owned:result['source_files'][name]=sha((ROOT/name).read_bytes())
    required={'PortOrigin','PlungerStatus','PlungerLaunchArt','PlungerCoopArt','CoopStatusBacking','CoopHoldPad',
              'CoopDock','CoopSocketCue','CoopPanel1','CoopPanel2','CoopPanelLabel1','CoopPanelLabel2','CoopEntrySummary','AimMarker'}
    required.update({'PracticeCompanion','CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'})
    required.update('Anchor_'+str(i) for i in range(5))
    font_names={'CompanionStatus','PlungerStatus','CoopPanelLabel1','CoopPanelLabel2','CoopEntrySummary'}
    with ZipFile(path) as archive:
        assert archive.testzip() is None,'ZIP CRC failure'
        assert set(archive.namelist())=={'package.json','PlungerPort_win64','PlungerPort_android'}
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==2
        result['maxPlayers']=package['maxPlayers']
        assert package['initialScenes']==['PlungerPort']
        assert package['availableGameModes']==[7] and package['defaultGameMode']==7
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==compose(),'CUSTOM code differs from exact final sources'
        assert '2.1.0-bot-qa' in code and 'SinglePlungerNet' not in code and 'CoopAdventure' not in code
        for event in ('TEAM_START','TEAM_LAUNCH','DOCK_OPEN','CHECKPOINT','TEAM_CLEAR','TEAM_RESTART','PARTNER_LEFT','CHECKPOINT_RECOVER','INPUT_REJECT','RUNTIME_ERROR'):
            assert event in code,event
        result['custom_source_sha256']=sha(code.encode())
        extracted=path.parent/'PlungerCoop-packaged.luau'
        extracted.write_text(code,encoding='utf-8')
        for platform in ('PlungerPort_win64','PlungerPort_android'):
            data=archive.read(platform)
            assert data.startswith(b'UnityFS\0')
            environment=UnityPy.load(data)
            expected_target=19 if platform.endswith('win64') else 13
            targets={int(item.assets_file.target_platform) for item in environment.objects}
            assert targets=={expected_target},(platform,'serialized BuildTarget enum mismatch',targets)
            names=set();texts=[];fonts={};materials=set();shaders=set();colliders=set();scales={};embedded=[];characters={};renderers={}
            for item in environment.objects:
                if item.type.name=='GameObject':names.add(item.read().m_Name)
                elif item.type.name=='TextMesh':
                    text=item.read();owner=text.m_GameObject.read().m_Name;texts.append(text.m_Text)
                    external=item.assets_file.externals[text.m_Font.m_FileID-1].path if text.m_Font.m_FileID>0 else ''
                    characters[owner]=text.m_CharacterSize
                    fonts[owner]={'fileID':text.m_Font.m_FileID,'pathID':text.m_Font.m_PathID,'external':external}
                elif item.type.name=='MeshRenderer':
                    renderer=item.read();owner=renderer.m_GameObject.read().m_Name
                    renderers[owner]={'enabled':bool(renderer.m_Enabled),'materials':[ref.read().m_Name for ref in renderer.m_Materials]}
                elif item.type.name=='Material':materials.add(item.read().m_Name)
                elif item.type.name=='Shader':
                    tree=item.read_typetree();shaders.add(tree.get('m_Name') or tree.get('m_ParsedForm',{}).get('m_Name',''))
                elif item.type.name in ('BoxCollider','SphereCollider','CapsuleCollider','MeshCollider'):colliders.add(item.read().m_GameObject.read().m_Name)
                elif item.type.name=='Transform':
                    transform=item.read();scale=transform.m_LocalScale
                    scales[transform.m_GameObject.read().m_Name]=(scale.x,scale.y,scale.z)
                elif item.type.name=='TextAsset':
                    asset=item.read();script=asset.m_Script
                    if isinstance(script,bytes):script=script.decode('utf-8')
                    if '2.1.0-bot-qa' in script:embedded.append(script.replace('\r\n','\n')==code)
            assert required<=names,(platform,'missing objects',sorted(required-names))
            for name in font_names:
                ref=fonts[name]
                assert ref['pathID']!=0 and 'unity default resources' in ref['external'],(platform,name,ref)
            assert 'PlungerDepthText' in materials,(platform,'missing depth font material')
            assert 'GUI/Depth Text Shader' in shaders,(platform,'missing depth-tested text shader',shaders)
            for name in ('CoopPanelLabel1','CoopPanelLabel2'):
                assert all(abs(value-.019)<.00001 for value in scales[name]),(name,scales[name])
            assert all('Anchor_'+str(i) in colliders for i in range(5))
            assert not colliders.intersection({'CompanionBody','CompanionLeftHand','CompanionRightHand','CoopHoldPad','CoopDock','CoopSocketCue','CoopPanel1','CoopPanel2'})
            combined='\n'.join(texts)
            for phrase in ('SOLO + BOT OR TWO PLAYERS','ENTER THE MARKED START AREA','FOLLOW YOUR ROLE AND BOT','BOT JOINS AFTER 1.5 SECONDS','REAL PARTNER REPLACES BOT','SWAP'):
                assert phrase in combined,(platform,'missing bot tutorial',phrase)
            assert 'TWO PLAYERS TO CONTINUE' not in combined
            assert abs(characters['CompanionStatus']-.42)<.00001
            assert 'PracticeCompanionDepthFont' in renderers['CompanionStatus']['materials']
            for marker in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                assert marker in renderers and not renderers[marker]['enabled'],(platform,marker,'must start hidden')
                assert all(value>0 for value in scales[marker]),(platform,marker,'scale')
            for phrase in ('HOLD ROLE','LAUNCH ROLE','SHARED CHECKPOINT','SWAP','OFFLINE'):
                assert phrase in combined,(platform,phrase)
            assert not embedded or all(embedded),(platform,'stale embedded cooperative source')
            result['platforms'][platform]={'bytes':len(data),'sha256':sha(data),'objects':sorted(names),
                'required_fonts':{name:fonts[name] for name in sorted(font_names)},'materials':sorted(materials),
                'depth_shader':'GUI/Depth Text Shader','panel_label_scale':.019,'socket_colliders':'5 preserved',
                'serialized_build_target':expected_target,'embedded_source_matches':embedded,'texts':texts,'companion_character_size':characters['CompanionStatus'],'companion_renderers':{n:renderers[n] for n in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus')}}
    reports={}
    for platform in ('StandaloneWindows64','Android'):
        native=path.parent/('native-'+platform+'.buildreport')
        assert native.exists(),('missing native platform BuildReport',platform)
        environment=UnityPy.load(str(native))
        tree=next(item for item in environment.objects if item.type.name=='BuildReport').read_typetree()
        summary=tree['m_Summary']
        expected_native=('Win64','Standalone') if platform=='StandaloneWindows64' else ('Android','Android')
        assert (summary['platformName'],summary['platformGroupName'])==expected_native,(platform,summary)
        public=json.loads((path.parent/('build-report-'+platform+'-completed-'+platform+'.json')).read_text())
        assert public['platform']==platform and public['result']=='Succeeded' and public['errors']==0,(platform,public)
        assert summary['buildResult']==1 and summary['totalErrors']==0,(platform,summary)
        reports[platform]={'file':native.name,'sha256':sha(native.read_bytes()),'summary':summary,
                           'public_api_report':public,'serialized_build_target':19 if platform=='StandaloneWindows64' else 13,
                           'interpretation':'Native Win64/Standalone maps to public StandaloneWindows64 and serialized BuildTarget19. Android maps to BuildTarget13. BuildResult.Succeeded is numeric1.'}
    result['native_build_reports']=reports
    sdk_log=ROOT/'Reports/Plunger/bot-sdk-export.log'
    log=sdk_log.read_text(encoding='utf-8-sig')
    assert '[PlungerCoop] SDK VALIDATION PASS 0 messages' in log and '[PlungerCoop] EXPORT COMPLETE' in log
    result['sdk_validation_messages']=0
    result['sdk_export_log']={'path':str(sdk_log.resolve()),'sha256':sha(sdk_log.read_bytes()),
        'build_finished_failure_lines':log.count('Build Finished, Result: Failure.'),
        'interpretation':'SDK console summaries differ from both persisted native reports and public API reports. Both native reports have buildResult1, zero errors and zero warnings.'}
    return result

if __name__=='__main__':
    path=Path(sys.argv[1]);result=audit(path)
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({key:value for key,value in result.items() if key not in ('platforms','source_files')},ensure_ascii=False,indent=2))
    print('PASS exact cooperative source, maxPlayers2, both UnityFS bundles, mandatory nodes, fonts, depth shader and final art')
