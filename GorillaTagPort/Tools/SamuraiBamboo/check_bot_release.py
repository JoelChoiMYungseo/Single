"""Audit Samurai two-player cooperative ZIP and both actual UnityFS bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib,json,sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def audit(path):
    expected="\n".join((ROOT/'Assets/Port'/name).read_text(encoding='utf-8-sig')
        for name in ('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt','SamuraiBot/SamuraiBotMotion.txt','SamuraiBot/SamuraiBot.txt'))
    result={'version':'1.5.0-bot-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
        'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    art_files={
        'Assets/Editor/CompanionMarkers.cs':'Assets/Editor/CompanionMarkers.cs',
        'Assets/Port/CompanionCommon.txt':'Assets/Port/CompanionCommon.txt',
        'Assets/Editor/SamuraiArt/SamuraiCoopArt.cs':'Assets/Editor/SamuraiCoopArt.cs',
        'Assets/Port/SamuraiArt/CoopShield.fbx':'Assets/Port/SamuraiArt/CoopShield.fbx',
        'Assets/Port/SamuraiArt/CoopCore.fbx':'Assets/Port/SamuraiArt/CoopCore.fbx',
    }
    result['art_sources']={}
    for source_file,verified_file in art_files.items():
        original=ROOT/source_file
        verified=ROOT.parent/'SamuraiCoopVerify'/verified_file
        digest=hashlib.sha256(original.read_bytes()).hexdigest()
        assert hashlib.sha256(verified.read_bytes()).hexdigest()==digest,source_file+' differs from export project'
        result['art_sources'][source_file]=digest
    with ZipFile(path) as archive:
        assert archive.testzip() is None
        assert sorted(archive.namelist())==sorted(['SamuraiPort_win64','SamuraiPort_android','package.json'])
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==2
        assert package['initialScenes']==['SamuraiPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==expected.replace('\r\n','\n'),'Exact cooperative source differs'
        assert 'SingleSamuraiTwoRoles' in code and '1.5.0-bot-qa' in code
        assert 'SingleSamuraiNet' not in code and 'CoopAdventure' not in code
        for event in ('ROLE_REJECT','SHIELD_HIT','CORE_EXPOSED','COOP_KILL','ROLE_SWAP_READY',
            'CHECKPOINT_RECOVER','PARTNER_WAIT','SWING_REJECT','OBJECT_MISSING','FAIL','CLEAR'):
            assert event in code,event
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        result['maxPlayers']=2
        extracted=path.parent/'SamuraiBot-packaged.luau'
        extracted.write_text(code,encoding='utf-8')
        for platform in ('SamuraiPort_win64','SamuraiPort_android'):
            raw=archive.read(platform)
            assert raw.startswith(b'UnityFS\0')
            env=UnityPy.load(raw)
            names=set();fonts={};texts=[];meshes={};renderers={};colliders=set();scales={}
            for obj in env.objects:
                if obj.type.name.endswith('Collider'):
                    colliders.add(obj.read().m_GameObject.read().m_Name)
                elif obj.type.name=='Transform':
                    t=obj.read();v=t.m_LocalScale;scales[t.m_GameObject.read().m_Name]=(v.x,v.y,v.z)
                elif obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name=='Mesh':
                    mesh=obj.read()
                    meshes[mesh.m_Name]={'vertices':mesh.m_VertexData.m_VertexCount,
                        'triangles':sum(part.indexCount//3 for part in mesh.m_SubMeshes)}
                elif obj.type.name=='TextMesh':
                    t=obj.read();owner=t.m_GameObject.read().m_Name
                    external=''
                    if t.m_Font.m_FileID>0:external=obj.assets_file.externals[t.m_Font.m_FileID-1].path
                    fonts[owner]={'fileID':t.m_Font.m_FileID,'pathID':t.m_Font.m_PathID,'external':external,'character_size':t.m_CharacterSize}
                    texts.append(t.m_Text)
                elif obj.type.name=='MeshRenderer':
                    value=obj.read()
                    materials=[]
                    for material in value.m_Materials:
                        if material.m_PathID:
                            data=material.read()
                            shader=data.m_Shader.read().m_ParsedForm.m_Name
                            materials.append({'material':data.m_Name,'shader':shader})
                    renderers[value.m_GameObject.read().m_Name]={'enabled':bool(value.m_Enabled),'materials':materials}
            required={'PracticeCompanion','CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus','PortOrigin','SamuraiCoopArt','SamuraiHelp','SamuraiCoopBlade_1','SamuraiCoopBlade_2',
                'SamuraiCoopReadyLabel_1','SamuraiCoopReadyLabel_2'}
            required|={f'SamuraiStatus_{i}' for i in range(1,6)}
            required|={f'SamuraiCoopShield_{i}' for i in range(1,4)}
            required|={f'SamuraiCoopCore_{i}' for i in range(1,4)}
            assert required<=names,(platform,required-names)
            bot_names={'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}
            assert not bot_names.intersection(colliders),colliders
            assert all(all(v>0 for v in scales[n]) for n in bot_names)
            assert abs(fonts['CompanionStatus']['character_size']-.42)<.001
            assert all(not renderers[n]['enabled'] for n in bot_names)
            assert not any('TWO PLAYERS - ONE TEAM' in t or 'TWO PLAYERS NEED TO BE READY' in t for t in texts)
            assert 'Blade_3' not in names and 'Blade_4' not in names
            for name in ('CompanionStatus','SamuraiHelp','SamuraiStatus_1','SamuraiStatus_2','SamuraiCoopReadyLabel_1','SamuraiCoopReadyLabel_2'):
                f=fonts[name]
                assert f['pathID']!=0 and 'unity default resources' in f['external'],(platform,name,f)
            for name in ('CompanionStatus','SamuraiHelp','SamuraiStatus_1','SamuraiStatus_2','SamuraiCoopReadyLabel_1','SamuraiCoopReadyLabel_2'):
                assert all(m['shader']=='GUI/Depth Text Shader' for m in renderers[name]['materials']),(name,renderers[name])
            for name in ('SamuraiHelp','SamuraiStatus_1','SamuraiStatus_2'):
                assert fonts[name]['character_size']>=.8,(platform,name,'pre-fix small text remains',fonts[name])
            for name in ('CoopShield','CoopCore'):
                assert any(name in key and value['triangles']>20 for key,value in meshes.items()),(name,meshes.keys())
            combined='\n'.join(texts)
            for phrase in ('SOLO + BOT OR TWO PLAYERS','BOT JOINS AFTER 1.5 SECONDS','ENTER YOUR READY CIRCLE','BREAK THE SHIELD','CUT THE EXPOSED CORE','REAL PLAYER REPLACES THE BOT'):
                assert phrase in combined,(platform,phrase,texts)
            result['platforms'][platform]={'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest(),
                'names':sorted(names),'renderers':renderers,'text_fonts':fonts,'texts':texts,'meshes':meshes}
    (path.parent/'package-audit.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf-8')
    return {k:v for k,v in result.items() if k!='platforms'}

if __name__=='__main__':
    path=Path(sys.argv[1])
    print(json.dumps(audit(path),indent=2))
    print('PASS two-player CUSTOM, exact role logic, both platform meshes/fonts/state markers')
