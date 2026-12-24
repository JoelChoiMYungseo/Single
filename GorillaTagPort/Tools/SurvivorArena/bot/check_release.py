"""Audit the exact two-player script and real Windows/Android content of Survivor ZIP."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys
from compose import ROOT,VERSION,compose
sys.path.insert(0,str(ROOT.parent/'.codex/SurvivorArenaVerify/BundleInspect'))
import UnityPy

REQUIRED={'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus','SurvivorDuoGuides','GuardRadius1_8','SurvivorRescue_1','SurvivorRescue_2',
          'DuoDefenderTutorial','DuoStrikerTutorial','DuoRescueTutorial','DuoWaveTutorial',
          'SurvivorStatus','HandPanel','HandPanelLabel','PortOrigin','SurvivorArenaArt',
          *(f'Enemy_{i}' for i in range(1,9))}
LABELS={'CompanionStatus','DuoDefenderTutorial','DuoStrikerTutorial','DuoRescueTutorial','DuoWaveTutorial',
        'SurvivorStatus','HandPanelLabel','EntryInstruction'}

def audit(path):
    result={'version':VERSION,'path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as archive:
        assert archive.testzip() is None
        assert set(archive.namelist())=={'SurvivorPort_win64','SurvivorPort_android','package.json'}
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==2
        assert package['initialScenes']==['SurvivorPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==compose().replace('\r\n','\n'),'Exact packaged code differs'
        assert 'SurvivorBotV21' in code and 'CoopAdventure' not in code
        result['custom_source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        for platform in ('SurvivorPort_win64','SurvivorPort_android'):
            data=archive.read(platform)
            assert data.startswith(b'UnityFS\0')
            environment=UnityPy.load(data)
            names=set();fonts={};texts={};materials={};meshes={};positions={};renderers={};text_materials={};filter_meshes={};companion_renderers={};companion_colliders=[];character_sizes={}
            for obj in environment.objects:
                if obj.type.name=='GameObject':
                    names.add(obj.read().m_Name)
                elif obj.type.name=='Mesh':
                    mesh=obj.read()
                    meshes[mesh.m_Name]={'vertices':mesh.m_VertexData.m_VertexCount,
                        'triangles':sum(part.indexCount//3 for part in mesh.m_SubMeshes)}
                elif obj.type.name=='MeshFilter':
                    filtered=obj.read();name=filtered.m_GameObject.read().m_Name
                    if name not in ('SurvivorRescue_1','SurvivorRescue_2'):continue
                    mesh=filtered.m_Mesh.read()
                    filter_meshes[name]={'name':mesh.m_Name,'vertices':mesh.m_VertexData.m_VertexCount,
                        'triangles':sum(part.indexCount//3 for part in mesh.m_SubMeshes)}
                elif obj.type.name.endswith('Collider'):
                    component=obj.read();name=component.m_GameObject.read().m_Name
                    if name in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                        companion_colliders.append(name)
                elif obj.type.name=='TextMesh':
                    label=obj.read();name=label.m_GameObject.read().m_Name
                    texts[name]=label.m_Text
                    character_sizes[name]=label.m_CharacterSize
                    font=label.m_Font
                    external=str(obj.assets_file.externals[font.m_FileID-1].path) if font.m_FileID else ''
                    fonts[name]={'pathID':font.m_PathID,'external':external}
                elif obj.type.name=='Transform':
                    transform=obj.read();name=transform.m_GameObject.read().m_Name
                    v=transform.m_LocalPosition
                    positions[name]=[v.x,v.y,v.z]
                elif obj.type.name=='MeshRenderer':
                    renderer=obj.read();name=renderer.m_GameObject.read().m_Name
                    renderers[name]=renderers.get(name,0)+1
                    if name in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                        companion_renderers[name]=bool(renderer.m_Enabled)
                    if renderer.m_Materials:
                        text_materials[name]=renderer.m_Materials[0].read().m_Name
                elif obj.type.name=='Material':
                    material=obj.read()
                    shader=material.m_Shader
                    external=str(obj.assets_file.externals[shader.m_FileID-1].path) if shader.m_FileID else ''
                    try:shader_name=shader.read().m_ParsedForm.m_Name
                    except (ValueError,FileNotFoundError,AttributeError):shader_name='external built-in'
                    materials[material.m_Name]={'shader':shader_name,'pathID':shader.m_PathID,'external':external}
                    if shader_name=='GUI/Depth Text Shader':
                        shader_state=shader.read().m_ParsedForm.m_SubShaders[0].m_Passes[0].m_State
                        materials[material.m_Name]['ztest']=shader_state.zTest.val
                        materials[material.m_Name]['zwrite']=shader_state.zWrite.val
            assert REQUIRED<=names,(platform,sorted(REQUIRED-names))
            for name in LABELS:
                assert name in texts,(platform,name)
                assert fonts[name]['pathID']!=0,(platform,name,'null font')
                assert texts[name].isascii() and all(len(line)<=36 for line in texts[name].split('\n')),(name,texts[name])
            combined='\n'.join(texts.values())
            for phrase in ('GUARD','STRIKER','RIGHT HAND','1.5 SECONDS','SOLO + BOT OR TWO PLAYERS','BOT JOINS AFTER 1.5 SECONDS','REAL PARTNER JOINS? BOT STEPS OUT'):
                assert phrase in combined,(platform,phrase)
            assert len(companion_renderers)==4 and not any(companion_renderers.values())
            assert not companion_colliders
            assert abs(character_sizes['CompanionStatus']-.42)<.001
            for phrase in ('TWO PLAYERS REQUIRED','TWO PLAYERS MUST ENTER TOGETHER'):
                assert phrase not in combined,(platform,'old mandatory-two-player instruction',phrase)
            assert 'DepthFont' in materials,(platform,'depth font material missing')
            assert materials['DepthFont']['shader']=='GUI/Depth Text Shader'
            assert materials['DepthFont']['ztest']==4 and materials['DepthFont']['zwrite']==0
            assert materials['PracticeCompanionDepthFont']['shader']=='GUI/Depth Text Shader'
            assert materials['PracticeCompanionDepthFont']['ztest']==4
            for name in LABELS:
                expected='PracticeCompanionDepthFont' if name=='CompanionStatus' else 'DepthFont'
                assert text_materials[name]==expected,(platform,name,'wrong text material')
            for name in ('SurvivorRescue_1','SurvivorRescue_2'):
                assert renderers[name]==1,(platform,name,'rescue renderer contract')
                mesh=filter_meshes[name]
                assert mesh['vertices']==1632 and mesh['triangles']==816,(platform,name,'missing perpendicular rescue mesh',mesh)
            assert any('HornedEnemy' in name for name in meshes)
            assert positions['SurvivorStatus']==[0.0,2.549999952316284,1.100000023841858] or all(abs(a-b)<.001 for a,b in zip(positions['SurvivorStatus'],[0,2.55,1.1]))
            assert all(abs(a-b)<.001 for a,b in zip(positions['HandPanel'],[0,1.4,4]))
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'companion_initial_renderers':companion_renderers,'companion_colliders':companion_colliders,'companion_character_size':character_sizes['CompanionStatus'],'objects':sorted(names),'texts':texts,'fonts':fonts,'materials':materials,'text_materials':text_materials,'meshes':meshes,'rescue_meshes':{name:filter_meshes[name] for name in ('SurvivorRescue_1','SurvivorRescue_2')},'key_positions':{
                    name:positions[name] for name in ('SurvivorStatus','HandPanel','HandPanelLabel','SurvivorRescue_1','SurvivorRescue_2')}}
    frozen=json.loads((ROOT/'Reports/Survivor/Duo/Art/source-hashes.json').read_text(encoding='utf-8-sig'))
    art_files=[]
    for record in frozen:
        name=record['path']
        if name=='Assets/Editor/SurvivorArena/SurvivorDuoArt.cs' or name.startswith('Assets/Port/SurvivorArena/DuoArt/'):
            digest=hashlib.sha256((ROOT/name).read_bytes()).hexdigest()
            assert digest==record['sha256'].lower(),('Art changed after freeze',name)
            if name.startswith('Assets/Port/'):
                copied=ROOT.parent/'SurvivorDuoVerify'/name
                assert copied.read_bytes()==(ROOT/name).read_bytes(),('Art copy differs',name)
            art_files.append({'path':name,'sha256':digest})
    assert art_files,'Missing frozen art inputs'
    result['frozen_art']=art_files
    result['art_source_sha256']=hashlib.sha256((ROOT/'Assets/Editor/SurvivorArena/SurvivorDuoArt.cs').read_bytes()).hexdigest()
    result['platform_build_reports']={}
    for name,expected in (('windows','StandaloneWindows64'),('android','Android')):
        report=json.loads((path.parent/f'build-report-{name}.json').read_text(encoding='utf-8-sig'))
        assert report['passed'] and report['result']=='Succeeded' and report['errors']==0 and report['platform']==expected
        result['platform_build_reports'][name]=report
    return result

if __name__=='__main__':
    path=Path(sys.argv[1]);result=audit(path)
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k!='platforms'},indent=2))
    print('PASS exact duo source, maxPlayers2, both platform bundles, roles, font, markers and latest HUD layout')
