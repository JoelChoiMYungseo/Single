"""Audit Echo's two-player SDK ZIP, exact Luau and both UnityFS platform bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys
ROOT=Path(__file__).resolve().parents[2]
for folder in ('EchoArtVerify/BundleInspect','SquishyVerify/BundleInspect'):
    sys.path.insert(0,str(ROOT.parent/folder))
import UnityPy

def compose():
    p=ROOT/'Assets/Port'
    return '\n'.join([(p/'HandHit.txt').read_text(encoding='utf-8-sig'),'build = "2.1.0-bot-qa"',
        (p/'MultiplayerCommon.txt').read_text(encoding='utf-8-sig'),(p/'CompanionCommon.txt').read_text(encoding='utf-8-sig'),(p/'EchoBot/EchoBotDriver.txt').read_text(encoding='utf-8-sig'),(p/'EchoBot/EchoBotRun.txt').read_text(encoding='utf-8-sig')])

def audit(path):
    result={'version':'2.1.0-bot-qa','maxPlayers':2,'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert set(z.namelist())=={'EchoPort_win64','EchoPort_android','package.json'}
        package=json.loads(z.read('package.json'))
        assert package['maxPlayers']==2 and package['initialScenes']==['EchoPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        source=package['customGamemodeScript'].replace('\r\n','\n')
        assert source==compose().replace('\r\n','\n'),'Packaged code differs from final owned sources'
        assert 'SingleEchoBotV21' in source and '2.1.0-bot-qa' in source and 'CoopAdventure' not in source
        for log in ('SAFETY_ACTIVATED','ROLE_SWAP','TEAM_CLEAR','TEAM_RESTART','PARTNER_PAUSE','TRACKING_PAUSE','INPUT_REJECT','SWITCH_REJECT','PROGRESS_STALLED','RUNTIME_ERROR'):
            assert log in source,log
        result['source_sha256']=hashlib.sha256(source.encode()).hexdigest()
        (path.parent/'EchoBot-packaged.luau').write_text(source,encoding='utf-8')
        for platform in ('EchoPort_win64','EchoPort_android'):
            blob=z.read(platform);assert blob.startswith(b'UnityFS\0')
            env=UnityPy.load(blob);names=set();fonts={};texts={};transforms={};go_transforms={}
            colliders=[];source_assets=[];meshes=[];text_materials={};renderer_enabled={};character_sizes={}
            for obj in env.objects:
                if obj.type.name=='GameObject':
                    go=obj.read();names.add(go.m_Name)
                elif obj.type.name=='Transform':
                    t=obj.read();transforms[obj.path_id]=t
                    go_transforms[t.m_GameObject.read().m_Name]=t
                elif obj.type.name=='TextMesh':
                    t=obj.read();name=t.m_GameObject.read().m_Name;texts[name]=t.m_Text
                    external=obj.assets_file.externals[t.m_Font.m_FileID-1].path if t.m_Font.m_FileID>0 else ''
                    character_sizes[name]=t.m_CharacterSize
                    fonts[name]={'fileID':t.m_Font.m_FileID,'pathID':t.m_Font.m_PathID,'external':external}
                elif obj.type.name.endswith('Collider'):
                    t=obj.read();colliders.append(t.m_GameObject.read().m_Name)
                elif obj.type.name=='TextAsset':
                    t=obj.read();content=t.m_Script
                    if isinstance(content,bytes):content=content.decode('utf-8')
                    if 'SingleEchoBotV21' in content:
                        assert content.replace('\r\n','\n')==source;source_assets.append(t.m_Name)
                elif obj.type.name=='Mesh':meshes.append(obj.read().m_Name)
                elif obj.type.name=='MeshRenderer':
                    renderer=obj.read();name=renderer.m_GameObject.read().m_Name
                    renderer_enabled[name]=bool(renderer.m_Enabled)
                    if name in ('EchoStatus','EchoRole1','EchoRole2','EchoConsentLabel_1','EchoConsentLabel_2','CompanionStatus'):
                        material=renderer.m_Materials[0].read()
                        shader=material.m_Shader.read_typetree()
                        shader_name=shader.get('m_Name') or shader.get('m_ParsedForm',{}).get('m_Name')
                        assert shader_name=='GUI/Depth Text Shader',(platform,name,shader_name)
                        text_materials[name]={'material':material.m_Name,'shader':shader_name}
            required={'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus','EchoCrystalCavern','EchoDuoPresentation','PortOrigin','Opponent','EchoStatus','EchoRole1','EchoRole2',
                *[f'EchoCaller_{i}' for i in (1,2,3)],*[f'EchoSwitch_{i}' for i in (1,2,3)],
                *[f'EchoConsent_{i}' for i in (1,2)],*[f'EchoConsentLabel_{i}' for i in (1,2)]}
            assert required<=names,(platform,required-names)
            assert source_assets,'Missing actual composed TextAsset in bundle'
            for name in ('EchoStatus','EchoRole1','EchoRole2','EchoConsentLabel_1','EchoConsentLabel_2','CompanionStatus'):
                assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(name,fonts[name])
                assert name in text_materials,(platform,'missing depth text material',name)
            for i in (1,2,3):
                t=go_transforms[f'EchoSwitch_{i}'];p=t.m_LocalPosition
                assert abs(p.x-(-2.2 if i==2 else 2.2))<.001 and abs(p.y-1.15)<.001 and abs(p.z-(17+(i-1)*15))<.001
                assert f'EchoSwitch_{i}' not in colliders
            assert all('SoundCover_'+str(i) in colliders for i in range(5))
            assert 'EchoConsent_1' not in colliders and 'EchoConsent_2' not in colliders and all(n not in colliders for n in ('CompanionBody','CompanionLeftHand','CompanionRightHand'))
            combined='\n'.join(texts.values())
            for phrase in ('CALLER','RUNNER','SOLO + BOT OR TWO PLAYERS','ENTER THE MARKED START AREA','FOLLOW YOUR ROLE AND BOT','SOLO BOT JOINS IN ABOUT 1.5S','A SECOND PLAYER REPLACES THE BOT','CYAN','AMBER'):
                assert phrase in combined,(platform,phrase)
            assert abs(character_sizes['CompanionStatus']-.42)<.0001
            for marker in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                assert marker not in colliders,(platform,marker,'collider present')
                assert renderer_enabled[marker] is False,(platform,marker,'initially visible')
            for old in ('TWO PLAYERS ARE REQUIRED','one player cannot complete','TWO PLAYERS - ENTER TOGETHER'):
                assert old.lower() not in combined.lower(),(platform,'obsolete guidance',old)
            result['platforms'][platform]={'bytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest(),
                'objects':sorted(names),'font_references':fonts,'texts':texts,'source_assets':source_assets,
                'companion_initial_renderer_enabled':{n:renderer_enabled[n] for n in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus')},'companion_character_size':character_sizes['CompanionStatus'],'depth_text_materials':text_materials,'colliders':colliders,'meshes':meshes}
    inputs=['Assets/Port/HandHit.txt','Assets/Port/MultiplayerCommon.txt','Assets/Port/EchoBot/EchoBotRun.txt',
            'Assets/Editor/EchoBot/EchoBotRelease.cs','Assets/Editor/EchoEscapeArt.cs','Assets/Editor/EchoDuoArt.cs']
    inputs.extend(['Assets/Port/CompanionCommon.txt','Assets/Port/EchoBot/EchoBotDriver.txt','Assets/Editor/CompanionMarkers.cs'])
    result['input_sha256']={p:hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in inputs}
    copies={
        'Assets/Port/CompanionCommon.txt':'Assets/Port/CompanionCommon.txt',
        'Assets/Port/EchoBot/EchoBotDriver.txt':'Assets/Port/EchoBot/EchoBotDriver.txt',
        'Assets/Editor/CompanionMarkers.cs':'Assets/Editor/CompanionMarkers.cs',
        'Assets/Port/HandHit.txt':'Assets/Port/HandHit.txt',
        'Assets/Port/MultiplayerCommon.txt':'Assets/Port/MultiplayerCommon.txt',
        'Assets/Port/EchoBot/EchoBotRun.txt':'Assets/Port/EchoBot/EchoBotRun.txt',
        'Assets/Editor/EchoBot/EchoBotRelease.cs':'Assets/Editor/EchoBotRelease.cs',
        'Assets/Editor/EchoEscapeArt.cs':'Assets/Editor/EchoEscapeArt.cs',
        'Assets/Editor/EchoDuoArt.cs':'Assets/Editor/EchoDuoArt.cs'}
    for source,destination in copies.items():
        assert (ROOT/source).read_bytes()==(ROOT.parent/'EchoDuoVerify'/destination).read_bytes(),('validation copy differs',source)
    art_manifest=json.loads((ROOT/'Reports/Echo/ArtDuo/manifest.json').read_text(encoding='utf-8'))
    result['art_sha256']={}
    for source,expected in art_manifest['files'].items():
        if source in ('Assets/Editor/EchoDuoArt.cs','Assets/Editor/EchoEscapeArt.cs') or source.startswith('Assets/Port/EchoEscape/'):
            actual=hashlib.sha256((ROOT/source).read_bytes()).hexdigest()
            assert actual.lower()==expected.lower(),('final art input differs',source)
            result['art_sha256'][source]=actual
    result['art_verification']={'checks_passed':art_manifest['checks_passed'],'exit_code':art_manifest['exit_code']}
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k not in ('platforms','input_sha256')},indent=2))
    print('PASS two-player CUSTOM package, exact source, both platform bundles, switch poses, cover colliders, art and fonts')
    return result

if __name__=='__main__':audit(Path(sys.argv[1]))
