"""Audit exact two-person Tower source, SDK settings and both actual UnityFS bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def audit(path):
    code='\n'.join((ROOT/'Assets/Port'/name).read_bytes().removeprefix(b'\xef\xbb\xbf').decode('utf-8') for name in ('CompanionCommon.txt','MultiplayerCommon.txt','TowerBot/TowerBot.txt'))
    result={'version':'2.1.0-bot-qa','zip':str(path.resolve()),'bytes':path.stat().st_size,'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
            'source_sha256':hashlib.sha256(code.encode()).hexdigest(),'maxPlayers':2,'platforms':{}}
    with ZipFile(path) as z:
        assert z.testzip() is None,'CRC failure'
        assert set(z.namelist())=={'TowerCoopPort_win64','TowerCoopPort_android','package.json'}
        info=json.loads(z.read('package.json'))
        assert info['maxPlayers']==2
        assert info['initialScenes']==['TowerCoopPort']
        assert info['availableGameModes']==[7] and info['defaultGameMode']==7
        assert info['customGamemodeScript']==code,'packaged source differs'
        assert all(word in code for word in ('TowerCoopNet','SAFETY_LOCKED','CHECKPOINT_COMPLETE','COOP_COMPLETE','TEAM_REPLAY','ROLE_SWAP','PARTNER_WAIT'))
        assert 'SingleTowerNet' not in code and 'reportBoot(Trial.name)' not in code
        for name in ('TowerCoopPort_win64','TowerCoopPort_android'):
            data=z.read(name);assert data.startswith(b'UnityFS\0')
            env=UnityPy.load(data)
            names=set();renderers={};colliders={};meshes={};fonts={};texts={};platforms=set();text_shader=None;bot_shader=None;bot_character_size=None;embedded_source=False
            for obj in env.objects:
                platforms.add(str(obj.assets_file.target_platform))
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name in ('BoxCollider','MeshCollider','SphereCollider','CapsuleCollider'):
                    c=obj.read();owner=c.m_GameObject.read().m_Name
                    colliders[owner]={'enabled':bool(c.m_Enabled),'type':obj.type.name}
                elif obj.type.name=='MeshRenderer':
                    r=obj.read();owner=r.m_GameObject.read().m_Name
                    renderers.setdefault(owner,[]).append(bool(r.m_Enabled))
                elif obj.type.name=='MeshFilter':
                    m=obj.read();owner=m.m_GameObject.read().m_Name
                    if owner.startswith('CoopStep_'):
                        mesh=m.m_Mesh.read()
                        meshes[owner]={'name':mesh.m_Name,'vertices':mesh.m_VertexData.m_VertexCount,'submeshes':len(mesh.m_SubMeshes)}
                elif obj.type.name=='TextMesh':
                    t=obj.read();owner=t.m_GameObject.read().m_Name;texts[owner]=t.m_Text
                    if owner=='CompanionStatus':bot_character_size=t.m_CharacterSize
                    external=''
                    if t.m_Font.m_FileID>0:external=obj.assets_file.externals[t.m_Font.m_FileID-1].path
                    fonts[owner]={'pathID':t.m_Font.m_PathID,'fileID':t.m_Font.m_FileID,'external':external}
                elif obj.type.name=='Material':
                    material=obj.read()
                    if material.m_Name in ('CoopText','PracticeCompanionDepthFont'):
                        shader=material.m_Shader.read_typetree()
                        shader_name=shader.get('m_Name') or shader.get('m_ParsedForm',{}).get('m_Name')
                        if material.m_Name=='CoopText':text_shader=shader_name
                        else:bot_shader=shader_name
                elif obj.type.name=='TextAsset':
                    script=obj.read().m_Script
                    if isinstance(script,bytes):script=script.decode('utf-8')
                    if script==code:embedded_source=True
            assert {'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}<=names
            assert not {'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'} & set(colliders)
            assert bot_shader=='GUI/Depth Text Shader'
            assert abs(bot_character_size-.42)<.00001
            for marker in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                assert renderers[marker]==[False],(name,marker,'bot starts visible')
            for stage in (1,2,3):
                status=texts['CoopStatus_L'+str(stage)]
                tutorial=texts['CoopTutorialText_L'+str(stage)]
                assert status=='SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT'
                assert tutorial=='SOLO + BOT OR TWO PLAYERS\nBOT JOINS AFTER 1.5 SECONDS\nSWAP ROLES / HUMAN REPLACES BOT'
                for value in (status,tutorial):
                    assert len(value.split('\n'))<=3 and all(len(line)<=36 for line in value.split('\n'))
                    assert value.isascii()
            assert {'MapRoot','PortOrigin','TowerPortContent','TowerCoopArt','CoopTower01','CoopTower02','CoopTower03'}<=names
            assert not {'Tower01','Tower02','Tower03','TowerSoloGuidance'} & names,'legacy ungated ledges present'
            assert text_shader=='GUI/Depth Text Shader',(name,'missing depth-tested text material',text_shader)
            assert embedded_source,(name,'embedded cooperative TextAsset differs or is missing')
            for stage,count in ((1,20),(2,24),(3,28)):
                for step in range(1,count+1):
                    key=f'CoopStep_L{stage}_{step}'
                    assert key in names and colliders[key]=={'enabled':False,'type':'BoxCollider'},(name,key,'lost conditional collider')
                    assert renderers[key]==[False],(name,key,'step renderer not independently gated')
                    assert 'CooperativeGrip' in meshes[key]['name'] and meshes[key]['submeshes']>=2
                for key in ('HoldPanel_L','LockPanel_L','NextA_L','NextB_L'):
                    objname=key+str(stage)
                    assert objname in names and objname not in colliders
                    assert objname+'Label' in fonts
                for key in ('CoopStatus_L','CoopSummitStatus_L'):
                    assert key+str(stage) in fonts
            required_fonts=[n for n in fonts if n.startswith(('CoopStatus_','CoopSummitStatus_','HoldPanel_','LockPanel_','NextA_','NextB_','CoopTutorial','CompanionStatus'))]
            for label in required_fonts:
                assert fonts[label]['pathID']!=0 and 'unity default resources' in fonts[label]['external'],(name,label,'missing built-in font')
            result['platforms'][name]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),'serialized_platforms':sorted(platforms),
                'bot_character_size':bot_character_size,'bot_depth_shader':bot_shader,'bot_markers_hidden_collision_free':True,'dynamic_steps':72,'embedded_source_matches':embedded_source,'objects':sorted(names),'fonts':fonts,'texts':texts,'depth_text_shader':text_shader,'step_mesh':meshes['CoopStep_L1_1']}
    report=path.parent/'package-audit.json'
    report.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    return result

if __name__=='__main__':
    r=audit(Path(sys.argv[1]))
    print(json.dumps({k:v for k,v in r.items() if k!='platforms'},indent=2))
    print('PASS CRC, exact cooperative source, maxPlayers=2, both platform bundles, 72 gated steps, controls and built-in fonts')
