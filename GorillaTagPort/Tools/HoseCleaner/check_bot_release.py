"""Audit the two-role cooperative ZIP and deserialize Windows and Android scenes."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def compose():
    return '\n'.join((ROOT/'Assets/Port'/p).read_text(encoding='utf-8-sig') for p in
        ('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt','HoseCleanerBot/HoseCleanerBot.txt'))

def native_reports(directory,platforms):
    reports={}
    for path in sorted((directory/'NativeBuildReports').glob('*.buildreport')):
        try:
            env=UnityPy.load(path.read_bytes())
            record=next(obj.read_typetree() for obj in env.objects if obj.type.name=='BuildReport')
        except (ValueError,StopIteration,EOFError):
            continue
        summary=record['m_Summary']
        for platform,details in platforms.items():
            files=[item for item in record['m_Files'] if item['role']=='AssetBundle' and
                Path(item['path']).name.lower()==platform.lower()]
            equivalent=None
            if not files and platform.endswith('win64') and summary['platformName']=='Win64' and \
                Path(summary['outputPath']).resolve()==(directory/'NativeWindowsCheck').resolve():
                # Incremental Windows verification reports only its manifest when reusing the payload.
                # Bind that real Windows report to the native file and the ZIP by exact bytes and SHA.
                evidence=json.loads((directory/'native-windows-report.json').read_text(encoding='utf-8'))
                bundle=directory/'NativeWindowsCheck/hosecleanerport_win64'
                digest=hashlib.sha256(bundle.read_bytes()).hexdigest()
                assert evidence['platform']=='StandaloneWindows64' and evidence['result_enum']==1
                assert evidence['errors']==evidence['warnings']==0
                assert digest==evidence['bundle_sha256']==evidence['zip_bundle_sha256']==details['sha256']
                assert bundle.stat().st_size==evidence['bundle_bytes']==details['bytes']
                files=[{'totalSize':bundle.stat().st_size}]
                equivalent={'method':'VerifyWindowsReport native Windows incremental build',
                    'payload_sha256':digest,'report_payload_listing':'cached payload; manifest-only native file list',
                    'report_total_size':summary['totalSize'],'evidence':'native-windows-report.json'}
            if files:
                reports[platform]={'file':str(path.resolve()),'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
                    'platform':summary['platformName'],'buildType':summary['buildType'],
                    'result_enum':summary['buildResult'],'errors':summary['totalErrors'],
                    'warnings':summary['totalWarnings'],'build_start_ticks':summary['buildStartTime']['ticks'],
                    'bundle_bytes':files[0]['totalSize'],'zip_bundle_bytes':details['bytes']}
                if equivalent:reports[platform]['equivalence']=equivalent
    assert set(reports)==set(platforms),('Missing native platform report',set(platforms)-set(reports))
    for platform,report in reports.items():
        assert report['result_enum']==1 and report['errors']==0 and report['warnings']==0,(platform,report)
        assert report['bundle_bytes']==report['zip_bundle_bytes'],(platform,'Report/bundle byte mismatch',report)
        report['result']='Succeeded'
    (directory/'native-platform-reports.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')
    return reports

def audit(path):
    result={'version':'1.6.0-bot-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
        'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'maxPlayers':2,'platforms':{}}
    art=json.loads((ROOT/'Reports/HoseCleaner/ArtReview20261203/source-hashes.json').read_text(encoding='utf-8-sig'))
    for name,digest in art['art_sha256'].items():
        assert hashlib.sha256((ROOT/name).read_bytes()).hexdigest()==digest,('Unapproved art change',name)
    result['art_sha256']=art['art_sha256']
    verify=ROOT.parent/'HoseCleanerBotVerify'
    result['companion_sha256']={name:hashlib.sha256((ROOT/name).read_bytes()).hexdigest() for name in
        ('Assets/Port/CompanionCommon.txt','Assets/Editor/CompanionMarkers.cs')}
    assert (ROOT/'Assets/Editor/CompanionMarkers.cs').read_bytes()==(verify/'Assets/Editor/CompanionMarkers.cs').read_bytes()
    for name in ('Assets/Editor/HoseCleanerWashBay.cs','Assets/Editor/HoseCleanerCoop/HoseCleanerCoopBuilder.cs',
                 'Assets/Editor/HoseCleanerBot/HoseCleanerBotRelease.cs','Assets/Shaders/3DText_WithCulling.shader',
                 'Assets/Port/HandHit.txt','Assets/Port/MultiplayerCommon.txt','Assets/Port/CompanionCommon.txt','Assets/Port/HoseCleanerBot/HoseCleanerBot.txt'):
        target=verify/name if not any(folder in name for folder in ('/Editor/HoseCleanerCoop/','/Editor/HoseCleanerBot/')) else verify/'Assets/Editor'/Path(name).name
        assert (ROOT/name).read_bytes()==target.read_bytes(),('Verification copy differs',name)
    result['code_sha256']={name:hashlib.sha256((ROOT/name).read_bytes()).hexdigest() for name in
        ('Assets/Port/HandHit.txt','Assets/Port/MultiplayerCommon.txt','Assets/Port/CompanionCommon.txt','Assets/Port/HoseCleanerBot/HoseCleanerBot.txt')}
    source=compose().replace('\r\n','\n')
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert set(z.namelist())=={'HoseCleanerPort_win64','HoseCleanerPort_android','package.json'}
        p=json.loads(z.read('package.json'))
        assert p['maxPlayers']==2 and p['initialScenes']==['HoseCleanerPort']
        assert p['defaultGameMode']==7 and p['availableGameModes']==[7]
        code=p['customGamemodeScript'].replace('\r\n','\n')
        assert code==source,'Packaged script differs from current cooperative composition'
        assert 'HoseCleanerDuo' in code and '1.6.0-bot-qa' in code
        assert 'CoopAdventure' not in code and 'TEAM_REPLAY' in code
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        for platform in ('HoseCleanerPort_win64','HoseCleanerPort_android'):
            data=z.read(platform);assert data.startswith(b'UnityFS\0')
            env=UnityPy.load(data)
            names=set();texts={};fonts={};transforms={};mesh_triangles={};text_materials={};bot_colliders=[];bot_visible={};bot_scales={}
            for obj in env.objects:
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name=='Transform':
                    t=obj.read();name=t.m_GameObject.read().m_Name
                    transforms[name]=[t.m_LocalPosition.x,t.m_LocalPosition.y,t.m_LocalPosition.z]
                    if name in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                        bot_scales[name]=[t.m_LocalScale.x,t.m_LocalScale.y,t.m_LocalScale.z]
                elif obj.type.name.endswith('Collider'):
                    collider=obj.read()
                    if collider.m_GameObject.read().m_Name in ('CompanionBody','CompanionLeftHand','CompanionRightHand'):bot_colliders.append(obj.type.name)
                elif obj.type.name=='TextMesh':
                    t=obj.read();name=t.m_GameObject.read().m_Name;texts[name]=t.m_Text
                    external=obj.assets_file.externals[t.m_Font.m_FileID-1].path if t.m_Font.m_FileID>0 else ''
                    fonts[name]={'pathID':t.m_Font.m_PathID,'external':external,'characterSize':t.m_CharacterSize}
                elif obj.type.name=='Mesh':
                    m=obj.read();mesh_triangles[m.m_Name]=sum(s.indexCount//3 for s in m.m_SubMeshes)
                elif obj.type.name=='MeshRenderer':
                    renderer=obj.read();owner=renderer.m_GameObject.read().m_Name
                    if owner in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):bot_visible[owner]=bool(renderer.m_Enabled)
                    if renderer.m_Materials and renderer.m_Materials[0].m_PathID:
                        material=renderer.m_Materials[0].read()
                        if material.m_Name in ('HoseDepthText','PracticeCompanionDepthFont'):
                            shader=material.m_Shader.read()
                            shader_name=getattr(shader,'m_Name',None) or shader.m_ParsedForm.m_Name
                            text_materials[owner]={'material':material.m_Name,'shader':shader_name}
            required={'PortOrigin','HoseCleanerStatus','AimMarker','PracticeCompanion','CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}
            for i in range(5):required|={f'DirtTarget_{i}',f'HosePump_{i}',f'HoseStationStatus_{i}'}
            for i in (1,2):required|={f'HoseReady_{i}',f'HoseNext_{i}',f'HoseNextLabel_{i}'}
            assert required<=names,(platform,required-names)
            assert not bot_colliders
            assert len(bot_visible)==4 and not any(bot_visible.values()),bot_visible
            assert len(bot_scales)==4 and all(v>0 for scale in bot_scales.values() for v in scale)
            assert abs(fonts['CompanionStatus']['characterSize']-.42)<.001
            for name in ['HoseCleanerStatus','CompanionStatus']+[f'HoseStationStatus_{i}' for i in range(5)]+[f'HoseNextLabel_{i}' for i in (1,2)]:
                assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(name,fonts[name])
                assert text_materials.get(name,{}).get('shader')=='GUI/Depth Text Shader',(platform,name,'missing depth-text material')
            for i in range(5):
                expected=[1.8 if i%2==0 else -1.8,1.1,10+8*i]
                assert all(abs(a-b)<.001 for a,b in zip(transforms[f'HosePump_{i}'],expected))
                assert mesh_triangles[f'HosePump_{i}Art']==544
            assert texts['HoseNextLabel_1']=='SWIPE FOR\nNEXT AREA'
            all_text='\n'.join(texts.values())
            assert 'SOLO + BOT OR TWO PLAYERS' in texts['EntryInstruction']
            assert 'BOT JOINS' in texts['HoseRightHandGuide']
            assert 'REAL PARTNER REPLACES THE BOT' in texts['HoseRightHandGuide']
            for phrase in ('PUMP','PARTNER','SWAP','BOTH'):
                assert phrase in all_text,(platform,phrase)
            assert mesh_triangles['WashPlateFace']==378
            assert mesh_triangles['HoseReady_1Art']==mesh_triangles['HoseReady_2Art']==72
            # Windows static batching combines the hall. Android retains shared source meshes.
            if platform.endswith('win64'):
                assert mesh_triangles.get('Combined Mesh (root: scene)',0)>=17000
            else:
                assert mesh_triangles['WashHall_Grate']==6612 and mesh_triangles['WashHall_Frame']==3168
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'objects':sorted(names),'texts':texts,'fonts':fonts,'transforms':transforms,
                'text_materials':text_materials,'bot_renderer_initially_enabled':bot_visible,
                'bot_scales':bot_scales,'bot_collider_count':len(bot_colliders),
                'unique_mesh_triangles':sum(mesh_triangles.values()),'mesh_triangles':mesh_triangles}
        (path.parent/'packaged-source.luau').write_text(code,encoding='utf-8')
    result['native_build_reports']=native_reports(path.parent,result['platforms'])
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    return result

if __name__=='__main__':
    result=audit(Path(sys.argv[1]))
    print(json.dumps({k:v for k,v in result.items() if k!='platforms'},indent=2))
    print('PASS two-player CUSTOM source, cooperative art, pump pivots, real fonts and both UnityFS bundles')
