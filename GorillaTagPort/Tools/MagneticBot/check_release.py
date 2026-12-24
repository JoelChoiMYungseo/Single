"""Audit the actual two-player package, embedded rules, fonts and both native bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def compose():
    assets=ROOT/'Assets/Port'
    manifest=json.loads((assets/'MagneticBot/Sources.json').read_text(encoding='utf-8-sig'))
    fragments=[]
    for name in manifest['scripts']:
        fragments.append((assets/name).read_text(encoding='utf-8-sig'))
        if name=='HandHit.txt':fragments.append('build = "'+manifest['version']+'"')
    return '\n'.join(fragments)

def digest(data):return hashlib.sha256(data).hexdigest()

def audit(path):
    code=compose().replace('\r\n','\n')
    result={'version':'2.1.0-bot-qa','zip':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':digest(path.read_bytes()),'maxPlayers':2,'source_sha256':digest(code.encode()),'platforms':{}}
    expected={'PortOrigin','MagneticPortContent','MC_Art','MC_Status','MC_Role_1','MC_Role_2',
              'MC_Ready_1','MC_Ready_2','MC_Replay_1','MC_Replay_2'}
    expected.update({'PracticeCompanion','CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'})
    dynamic={'MC_Status','MC_Role_1','MC_Role_2'}
    for index in range(1,4):
        expected.update(prefix+str(index) for prefix in ('MC_Bridge_','MC_Near_','MC_Far_','MC_Retry_','MC_Status_'))
        dynamic.add('MC_Status_'+str(index))
        dynamic.add('MC_FarStatus_'+str(index))
        for side in ('MC_Near_','MC_Far_'):
            expected.update(side+str(index)+'_'+state for state in ('Idle','Held','Latched','Paused'))
    with ZipFile(path) as archive:
        assert archive.testzip() is None,'ZIP CRC failure'
        assert set(archive.namelist())=={'package.json','MagneticPort_win64','MagneticPort_android'}
        meta=json.loads(archive.read('package.json'))
        assert meta['maxPlayers']==2 and meta['initialScenes']==['MagneticPort']
        assert meta['defaultGameMode']==7 and meta['availableGameModes']==[7]
        assert meta['pcFileName']=='MagneticPort_win64' and meta['androidFileName']=='MagneticPort_android'
        assert meta['customGamemodeScript'].replace('\r\n','\n')==code,'Packaged CUSTOM differs from exact current composition'
        assert 'SingleMagneticBot21' in code and 'SingleMagneticNet' not in code and 'Trial.name=' not in code
        for event in ('START','READY','BRIDGE','SECTION_CLEAR','CHECKPOINT_RETRY','PARTNER_WAIT','PARTNER_READY',
                      'TRACKING','PROGRESS_STALLED','RECOVERY','CLEAR','REPLAY','INPUT_REJECT','OBJECT_MISSING','RUNTIME_ERROR'):
            assert event in code,event
        for platform in ('MagneticPort_win64','MagneticPort_android'):
            data=archive.read(platform)
            assert data.startswith(b'UnityFS\0')
            environment=UnityPy.load(data)
            names=set();fonts={};colliders={};meshes={};scripts=[];texts={};renderers={};materials={};character_sizes={}
            for obj in environment.objects:
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name=='TextMesh':
                    text=obj.read();owner=text.m_GameObject.read().m_Name
                    external=''
                    if text.m_Font.m_FileID>0:external=obj.assets_file.externals[text.m_Font.m_FileID-1].path
                    fonts[owner]={'pathID':text.m_Font.m_PathID,'external':external}
                    texts[owner]=text.m_Text
                    character_sizes[owner]=text.m_CharacterSize
                elif obj.type.name=='BoxCollider':
                    box=obj.read();owner=box.m_GameObject.read().m_Name
                    colliders[owner]={'enabled':bool(box.m_Enabled),'trigger':box.m_IsTrigger,
                                      'size':[box.m_Size.x,box.m_Size.y,box.m_Size.z]}
                elif obj.type.name=='Mesh':
                    mesh=obj.read();meshes[mesh.m_Name]=sum(s.indexCount//3 for s in mesh.m_SubMeshes)
                elif obj.type.name=='MeshRenderer':
                    renderer=obj.read();owner=renderer.m_GameObject.read().m_Name
                    renderers[owner]={'enabled':renderer.m_Enabled,'materials':[p.read().m_Name for p in renderer.m_Materials if p.m_PathID]}
                elif obj.type.name=='Material':
                    material=obj.read()
                    materials[material.m_Name]={'shaderFileID':material.m_Shader.m_FileID,'shaderPathID':material.m_Shader.m_PathID}
                elif obj.type.name=='TextAsset':
                    text=obj.read();value=text.m_Script
                    if isinstance(value,bytes):value=value.decode('utf-8','replace')
                    scripts.append(value.replace('\r\n','\n'))
                elif obj.type.name=='MonoBehaviour':
                    try:
                        tree=obj.read_typetree()
                        for key in ('m_text','m_Text','m_Script'):
                            if isinstance(tree.get(key),str):scripts.append(tree[key].replace('\r\n','\n'))
                    except (ValueError,TypeError):pass
            assert expected<=names,(platform,expected-names)
            assert all(n not in colliders for n in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'))
            assert fonts['CompanionStatus']['pathID']!=0 and 'unity default resources' in fonts['CompanionStatus']['external']
            assert abs(character_sizes['CompanionStatus']-.42)<.001
            for n in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):assert not renderers[n]['enabled']
            assert 'SOLO + BOT OR TWO PLAYERS' in texts['MC_Status']
            assert 'BOT JOINS' in texts['MC_ReadyLabel_1']
            assert 'BOT EXITS' in texts['MC_Role_1']
            assert 'PracticeCompanionDepthFont' in renderers['CompanionStatus']['materials']
            assert code in scripts,(platform,'missing exact embedded script asset')
            for owner in dynamic:
                assert owner in fonts,(platform,'missing HUD',owner)
                assert fonts[owner]['pathID']!=0 and 'unity default resources' in fonts[owner]['external'],(platform,owner,fonts[owner])
                assert any('DepthText' in name for name in renderers[owner]['materials']),(platform,owner,'missing depth-tested text material')
            for index in range(1,4):
                box=colliders['MC_Bridge_'+str(index)]
                assert not box['enabled'] and not box['trigger']
                assert all(abs(a-b)<.001 for a,b in zip(box['size'],(2.6,.3,6)))
                assert meshes.get('MC_Bridge_'+str(index)+'_DuoMesh',0)>12,'Missing final bridge art'
                for prefix in ('MC_Near_','MC_Far_','MC_Retry_'):
                    assert colliders[prefix+str(index)]['trigger']
            assert 'STEP OUT' in '\n'.join(texts.values()) or 'REPLAY' in '\n'.join(texts.values())
            result['platforms'][platform]={'bytes':len(data),'sha256':digest(data),'objects':sorted(names),
                'builtin_fonts':fonts,'colliders':colliders,'meshes':meshes,'texts':texts,'materials':materials,
                'dynamic_text_renderers':{name:renderers[name] for name in dynamic},'embedded_script_exact':True}
            label='Windows' if platform.endswith('_win64') else 'Android'
            report=json.loads((path.parent/('native-build-report-'+label+'.json')).read_text(encoding='utf-8'))
            assert report['result']=='Succeeded' and report['errors']==0,(label,report)
            assert report['platform']==('StandaloneWindows64' if label=='Windows' else 'Android')
            assert report['bundleSHA256']==digest(data),(label,'BuildReport bundle hash differs from ZIP')
            result['platforms'][platform]['native_build_report']=report
    return result

if __name__=='__main__':
    path=Path(sys.argv[1])
    result=audit(path)
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k!='platforms'},indent=2))
    print('PASS exact coop source, maxPlayers2, CRC, Windows/Android native bundles, final art, fonts and dynamic bridge colliders')
