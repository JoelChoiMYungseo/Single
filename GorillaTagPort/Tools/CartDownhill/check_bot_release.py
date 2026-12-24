"""Audit exact cooperative source, both real bundles, fonts and gameplay geometry."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
for dependency in (ROOT.parent/'SquishyVerify/BundleInspect', ROOT.parent/'.codex/test-deps'):
    sys.path.insert(0,str(dependency))
import UnityPy


def source():
    return '\n'.join((ROOT/'Assets/Port'/name).read_text(encoding='utf-8-sig')
                     for name in ('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt','CartBot/CartBot.txt'))


def audit(path):
    result={'version':'2.1.0-bot-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as archive:
        assert archive.testzip() is None,'CRC failed'
        assert set(archive.namelist())=={'CartPort_win64','CartPort_android','package.json'}
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==2
        assert package['initialScenes']==['CartPort']
        assert package['availableGameModes']==[7] and package['defaultGameMode']==7
        assert not package['luauDevMode']
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==source().replace('\r\n','\n'),'ZIP source differs from current source'
        assert 'CartCoopNet' in code and '2.1.0-bot-qa' in code
        assert 'SingleCartNet' not in code and 'CoopAdventure' not in code
        for event in ('COOP_CLEAR','JOINT_CHECKPOINT','ROLE_SWAP','PARTNER_LEFT','CHECKPOINT_RECOVER',
                      'TEAM_FAIL','INPUT_REJECT','TRACKING_PAUSE','RESTART','PROGRESS_STALLED','RUN_STOPPED'):
            assert event in code,('missing diagnostic',event)
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        result['maxPlayers']=2
        (path.parent/'packaged-cart-coop.luau').write_text(code,encoding='utf-8')
        expected={'PracticeCompanion','CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus','CartPortContent','PortOrigin','CartCoopStatus','CartCoopRole_1','CartCoopRole_2',
                  'CartCoopCargo','CartCoopWalkway','CartCoopFinishDock','CartCoopGuidance',
                  'CartDownhillScenery','RaceGate01','RaceGate02','RaceGate03'}
        for i in range(1,4):
            expected.update({f'CartCoopBoard_{i}',f'CartCoopSwitch_{i}',f'CartCoopBarrier_{i}',f'CartCoopSwitchLabel_{i}'})
        for i in (1,2):
            expected.update({f'CartCoopReady_{i}',f'CartCoopReplay_{i}',f'CartCoopReadyLabel_{i}',f'CartCoopReplayLabel_{i}'})
        for bundle in ('CartPort_win64','CartPort_android'):
            data=archive.read(bundle)
            assert data.startswith(b'UnityFS\0')
            environment=UnityPy.load(data)
            names=set();texts={};fonts={};colliders=set();meshes=set();depth_materials={};bot_renderers={}
            for obj in environment.objects:
                kind=obj.type.name
                if kind=='GameObject': names.add(obj.read().m_Name)
                elif kind=='Mesh': meshes.add(obj.read().m_Name)
                elif kind.endswith('Collider'):
                    col=obj.read()
                    colliders.add(col.m_GameObject.read().m_Name)
                elif kind=='MeshRenderer':
                    renderer=obj.read();name=renderer.m_GameObject.read().m_Name
                    if name in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                        assert not renderer.m_Enabled,(bundle,name,'bot marker initially visible')
                        bot_renderers[name]=False
                        if name=='CompanionStatus':
                            material=renderer.m_Materials[0].read()
                            shader=material.m_Shader.read().m_ParsedForm.m_Name
                            assert shader=='GUI/Depth Text Shader',(bundle,'wrong bot depth shader',shader)
                elif kind=='TextMesh':
                    text=obj.read();name=text.m_GameObject.read().m_Name
                    texts[name]=text.m_Text
                    if name=='CompanionStatus': assert abs(text.m_CharacterSize-.42)<.0001
                    external=''
                    if text.m_Font.m_FileID>0: external=obj.assets_file.externals[text.m_Font.m_FileID-1].path
                    fonts[name]={'fileID':text.m_Font.m_FileID,'pathID':text.m_Font.m_PathID,'external':external}
                    for pair in text.m_GameObject.read().m_Component:
                        component=pair.component.read()
                        if not hasattr(component,'m_Materials'):
                            continue
                        if not (name.startswith('CartCoop') or name.startswith(('Coop','RouteStation','RunnerStation'))):
                            continue
                        for pointer in component.m_Materials:
                            material=pointer.read()
                            shader=material.m_Shader.read().m_ParsedForm.m_Name
                            properties=dict(material.m_SavedProperties.m_Floats)
                            assert shader=='CartCoop/DepthText',(bundle,name,'wrong text depth shader',shader)
                            assert properties.get('_ZTest')==4 and properties.get('_ZWrite')==0,(bundle,name,properties)
                            atlas=dict(material.m_SavedProperties.m_TexEnvs)['_MainTex'].m_Texture
                            assert atlas.m_PathID!=0,(bundle,name,'font atlas missing')
                            depth_materials[name]={'material':material.m_Name,'shader':shader,'ZTest':4,'ZWrite':0,
                                                   'atlasPathID':atlas.m_PathID}
            assert expected<=names,(bundle,'missing objects',expected-names)
            assert not any(name.startswith(('CartStart_','CartReady_','CartSlot_','CartSolo')) for name in names)
            for required in ('CartCoopWalkway','CartCoopFinishDock','CartCoopBarrier_1','CartCoopBarrier_2','CartCoopBarrier_3'):
                assert required in colliders,(bundle,'missing gameplay collider',required)
            for name in expected:
                if name.startswith(('CartCoopReadyLabel_','CartCoopReplayLabel_','CartCoopSwitchLabel_')) or name in ('CartCoopStatus','CartCoopRole_1','CartCoopRole_2'):
                    assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(bundle,name,'font missing',fonts.get(name))
            assert set(bot_renderers)=={'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}
            assert not set(bot_renderers) & colliders
            assert fonts['CompanionStatus']['pathID']!=0
            assert 'SOLO + BOT' in texts['CompanionStatus']
            combined='\n'.join(texts.values())
            for phrase in ('SOLO + BOT OR TWO PLAYERS','ENTER THE MARKED START AREA','BOT JOINS AFTER 1.5 SECONDS','REAL PARTNER REPLACES THE BOT','SWAP','SWIPE','FRONT SWITCH'):
                assert phrase in combined,(bundle,'missing tutorial',phrase)
            assert 'CoopSharedCargo' in meshes and 'CoopBarrier' in meshes,(bundle,'missing final coop meshes')
            result['platforms'][bundle]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'objects':sorted(names),'gameplay_colliders':sorted(colliders),'fonts':fonts,'texts':texts,
                'bot_initial_renderers':bot_renderers,'depth_text_materials':depth_materials,'meshes':sorted(meshes)}
    art_files=('Assets/Port/CartDownhill/Editor/CartCoopArt.cs',
               'Assets/Port/CartDownhill/Shaders/CartCoopDepthText.shader',
               'Assets/Port/CartDownhill/Models/CartDownhill.fbx')
    result['art_source_hashes']={name:hashlib.sha256((ROOT/name).read_bytes()).hexdigest() for name in art_files}
    return result


if __name__=='__main__':
    path=Path(sys.argv[1])
    result=audit(path)
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k!='platforms'},indent=2))
    print('PASS exact cooperative script, maxPlayers=2, both real bundles, fonts, art and collision objects')
