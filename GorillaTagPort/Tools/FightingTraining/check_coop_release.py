"""Audit the real two-platform cooperative ZIP and exact rule source."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'.codex/SurvivorArenaVerify/BundleInspect'))
import UnityPy

def expected_code():
    port=ROOT/'Assets/Port'
    return '\n'.join([(port/'HandHit.txt').read_text(encoding='utf-8-sig'),'build = "1.5.0-coop-qa"',
       (port/'MultiplayerCommon.txt').read_text(encoding='utf-8-sig'),(port/'FightingCoop/FightingCoop.txt').read_text(encoding='utf-8-sig')])

def audit(path):
    result={'version':'1.5.0-coop-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert set(z.namelist())=={'FightingPort_win64','FightingPort_android','package.json'},z.namelist()
        package=json.loads(z.read('package.json'))
        assert package['maxPlayers']==2 and package['initialScenes']==['FightingPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==expected_code().replace('\r\n','\n'),'Packaged code differs from source'
        for event in ('PARTNER_COUNTER','CHECKPOINT','COOP_CLEAR','PARTNER_PAUSE','COUNTER_REJECT','TRACKING_LOST','TEAM_RESTART','ROLE_SWAP'):
            assert event in code,event
        for forbidden in ('FightingMP','SOLO TRAINING','Trial.name','CoopAdventure'):
            assert forbidden not in code,forbidden
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest();result['maxPlayers']=2
        (path.parent/'FightingCoop-packaged.luau').write_text(code,encoding='utf-8')
        for platform in ('FightingPort_win64','FightingPort_android'):
            data=z.read(platform);assert data.startswith(b'UnityFS\0')
            env=UnityPy.load(data);names=set();texts={};fonts={};meshes=set();scripts=[];text_materials={}
            for obj in env.objects:
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name=='Mesh':meshes.add(obj.read().m_Name)
                elif obj.type.name=='TextAsset':
                    text=obj.read();scripts.append(str(getattr(text,'m_Script','')))
                elif obj.type.name=='TextMesh':
                    text=obj.read();name=text.m_GameObject.read().m_Name;texts[name]=text.m_Text
                    external=''
                    if text.m_Font.m_FileID>0:external=obj.assets_file.externals[text.m_Font.m_FileID-1].path
                    fonts[name]={'fileID':text.m_Font.m_FileID,'pathID':text.m_Font.m_PathID,'external':external}
                elif obj.type.name=='MeshRenderer':
                    renderer=obj.read();owner=renderer.m_GameObject.read().m_Name
                    materials=[]
                    for pointer in renderer.m_Materials:
                        material=pointer.read()
                        if material.m_Name=='CoopDepthFont':
                            shader=material.m_Shader.read()
                            parsed=shader.m_ParsedForm
                            ztests=[entry['m_State']['zTest']['val'] for sub in material.m_Shader.read_typetree()['m_ParsedForm']['m_SubShaders'] for entry in sub['m_Passes']]
                            assert ztests and all(value==4 for value in ztests),(platform,owner,'expected LEqual depth test',ztests)
                            materials.append({'name':material.m_Name,'shader':shader.m_Name or parsed.m_Name,'zTest':ztests})
                    if materials:text_materials[owner]=materials
            required={'Opponent','PortOrigin','FightingStatus','HandPanel','HandPanelLabel','EntryInstruction',
                      'FightingTrainingArt','FightingCoopGuide','PlayerAStartMark','PlayerBStartMark','GuardInstructions','CounterInstructions'}
            assert required<=names,(platform,required-names)
            assert 'FightingSoloGuide' not in names
            for name in ('FightingStatus','EntryInstruction','HandPanelLabel','PlayerAStartLabel','PlayerBStartLabel'):
                assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(platform,name,fonts[name])
            assert 'CoopStartRing' in meshes
            assert 'TWO PLAYERS' in texts['EntryInstruction']
            assert texts['HandPanelLabel']=='SWIPE TO\nREADY',texts['HandPanelLabel']
            for name in ('FightingStatus','EntryInstruction','HandPanelLabel','PlayerAStartLabel','PlayerBStartLabel'):
                assert name in text_materials,(platform,name,'missing depth material')
                assert all(item['shader']=='GUI/Depth Text Shader' for item in text_materials[name]),text_materials[name]
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
               'objects':sorted(names),'meshes':sorted(meshes),'texts':texts,'font_references':fonts,'depth_materials':text_materials}
    for platform in ('StandaloneWindows64','Android'):
        report_path=path.parent/('native-build-report-'+platform+'-reloaded.json')
        report=json.loads(report_path.read_text(encoding='utf-8-sig'))
        assert report['platform']==platform and report['result']=='Succeeded' and report['errors']==0,report
    result['art_sha256']=hashlib.sha256((ROOT/'Assets/Editor/FightingTraining/FightingTrainingCoopArt.cs').read_bytes()).hexdigest()
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    return result

if __name__=='__main__':
    report=audit(Path(sys.argv[1]));print(json.dumps({k:v for k,v in report.items() if k!='platforms'},indent=2))
    print('PASS exact coop source, two players, both parsed UnityFS bundles, cooperative art and fonts')
