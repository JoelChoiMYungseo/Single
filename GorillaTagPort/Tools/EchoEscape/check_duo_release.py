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
    return '\n'.join([(p/'HandHit.txt').read_text(encoding='utf-8-sig'),'build = "2.0.0-duo-qa"',
        (p/'MultiplayerCommon.txt').read_text(encoding='utf-8-sig'),(p/'EchoDuo/EchoDuo.txt').read_text(encoding='utf-8-sig')])

def audit(path):
    result={'version':'2.0.0-duo-qa','maxPlayers':2,'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert set(z.namelist())=={'EchoPort_win64','EchoPort_android','package.json'}
        package=json.loads(z.read('package.json'))
        assert package['maxPlayers']==2 and package['initialScenes']==['EchoPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        source=package['customGamemodeScript'].replace('\r\n','\n')
        assert source==compose().replace('\r\n','\n'),'Packaged code differs from final owned sources'
        assert 'SingleEchoDuoV2' in source and '2.0.0-duo-qa' in source and 'CoopAdventure' not in source
        for log in ('SAFETY_ACTIVATED','ROLE_SWAP','TEAM_CLEAR','TEAM_RESTART','PARTNER_PAUSE','TRACKING_PAUSE','INPUT_REJECT','SWITCH_REJECT','PROGRESS_STALLED','RUNTIME_ERROR'):
            assert log in source,log
        result['source_sha256']=hashlib.sha256(source.encode()).hexdigest()
        (path.parent/'EchoDuo-packaged.luau').write_text(source,encoding='utf-8')
        for platform in ('EchoPort_win64','EchoPort_android'):
            blob=z.read(platform);assert blob.startswith(b'UnityFS\0')
            env=UnityPy.load(blob);names=set();fonts={};texts={};transforms={};go_transforms={}
            colliders=[];source_assets=[];meshes=[]
            for obj in env.objects:
                if obj.type.name=='GameObject':
                    go=obj.read();names.add(go.m_Name)
                elif obj.type.name=='Transform':
                    t=obj.read();transforms[obj.path_id]=t
                    go_transforms[t.m_GameObject.read().m_Name]=t
                elif obj.type.name=='TextMesh':
                    t=obj.read();name=t.m_GameObject.read().m_Name;texts[name]=t.m_Text
                    external=obj.assets_file.externals[t.m_Font.m_FileID-1].path if t.m_Font.m_FileID>0 else ''
                    fonts[name]={'fileID':t.m_Font.m_FileID,'pathID':t.m_Font.m_PathID,'external':external}
                elif obj.type.name=='BoxCollider':
                    t=obj.read();colliders.append(t.m_GameObject.read().m_Name)
                elif obj.type.name=='TextAsset':
                    t=obj.read();content=t.m_Script
                    if isinstance(content,bytes):content=content.decode('utf-8')
                    if 'SingleEchoDuoV2' in content:
                        assert content.replace('\r\n','\n')==source;source_assets.append(t.m_Name)
                elif obj.type.name=='Mesh':meshes.append(obj.read().m_Name)
            required={'EchoCrystalCavern','EchoDuoPresentation','PortOrigin','Opponent','EchoStatus','EchoRole1','EchoRole2',
                *[f'EchoCaller_{i}' for i in (1,2,3)],*[f'EchoSwitch_{i}' for i in (1,2,3)],
                *[f'EchoConsent_{i}' for i in (1,2)],*[f'EchoConsentLabel_{i}' for i in (1,2)]}
            assert required<=names,(platform,required-names)
            assert source_assets,'Missing actual composed TextAsset in bundle'
            for name in ('EchoStatus','EchoRole1','EchoRole2','EchoConsentLabel_1','EchoConsentLabel_2'):
                assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(name,fonts[name])
            for i in (1,2,3):
                t=go_transforms[f'EchoSwitch_{i}'];p=t.m_LocalPosition
                assert abs(p.x-(-2.2 if i==2 else 2.2))<.001 and abs(p.y-1.15)<.001 and abs(p.z-(17+(i-1)*15))<.001
                assert f'EchoSwitch_{i}' not in colliders
            assert all('SoundCover_'+str(i) in colliders for i in range(5))
            assert 'EchoConsent_1' not in colliders and 'EchoConsent_2' not in colliders
            combined='\n'.join(texts.values())
            for phrase in ('CALLER','RUNNER','TOGETHER','CYAN','AMBER'):assert phrase in combined,(platform,phrase)
            result['platforms'][platform]={'bytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest(),
                'objects':sorted(names),'font_references':fonts,'texts':texts,'source_assets':source_assets,
                'colliders':colliders,'meshes':meshes}
    inputs=['Assets/Port/HandHit.txt','Assets/Port/MultiplayerCommon.txt','Assets/Port/EchoDuo/EchoDuo.txt',
            'Assets/Editor/EchoDuo/EchoDuoRelease.cs','Assets/Editor/EchoEscapeArt.cs','Assets/Editor/EchoDuoArt.cs']
    result['input_sha256']={p:hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in inputs}
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k not in ('platforms','input_sha256')},indent=2))
    print('PASS two-player CUSTOM package, exact source, both platform bundles, switch poses, cover colliders, art and fonts')
    return result

if __name__=='__main__':audit(Path(sys.argv[1]))
