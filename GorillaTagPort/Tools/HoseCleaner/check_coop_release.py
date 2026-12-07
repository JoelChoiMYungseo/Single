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
        ('HandHit.txt','MultiplayerCommon.txt','HoseCleanerCoop/HoseCleanerCoop.txt'))

def audit(path):
    result={'version':'1.5.0-coop-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
        'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'maxPlayers':2,'platforms':{}}
    source=compose().replace('\r\n','\n')
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert set(z.namelist())=={'HoseCleanerPort_win64','HoseCleanerPort_android','package.json'}
        p=json.loads(z.read('package.json'))
        assert p['maxPlayers']==2 and p['initialScenes']==['HoseCleanerPort']
        assert p['defaultGameMode']==7 and p['availableGameModes']==[7]
        code=p['customGamemodeScript'].replace('\r\n','\n')
        assert code==source,'Packaged script differs from current cooperative composition'
        assert 'HoseCleanerDuo' in code and '1.5.0-coop-qa' in code
        assert 'CoopAdventure' not in code and 'TEAM_REPLAY' in code
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        for platform in ('HoseCleanerPort_win64','HoseCleanerPort_android'):
            data=z.read(platform);assert data.startswith(b'UnityFS\0')
            env=UnityPy.load(data)
            names=set();texts={};fonts={};transforms={};triangles=0;meshes=set()
            for obj in env.objects:
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name=='Transform':
                    t=obj.read();name=t.m_GameObject.read().m_Name
                    transforms[name]=[t.m_LocalPosition.x,t.m_LocalPosition.y,t.m_LocalPosition.z]
                elif obj.type.name=='TextMesh':
                    t=obj.read();name=t.m_GameObject.read().m_Name;texts[name]=t.m_Text
                    external=obj.assets_file.externals[t.m_Font.m_FileID-1].path if t.m_Font.m_FileID>0 else ''
                    fonts[name]={'pathID':t.m_Font.m_PathID,'external':external,'characterSize':t.m_CharacterSize}
                elif obj.type.name=='Mesh':
                    m=obj.read();meshes.add(m.m_Name);triangles+=sum(s.indexCount//3 for s in m.m_SubMeshes)
            required={'PortOrigin','HoseCleanerStatus','AimMarker'}
            for i in range(5):required|={f'DirtTarget_{i}',f'HosePump_{i}',f'HoseStationStatus_{i}'}
            for i in (1,2):required|={f'HoseReady_{i}',f'HoseNext_{i}',f'HoseNextLabel_{i}'}
            assert required<=names,(platform,required-names)
            for name in ['HoseCleanerStatus']+[f'HoseStationStatus_{i}' for i in range(5)]+[f'HoseNextLabel_{i}' for i in (1,2)]:
                assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(name,fonts[name])
            for i in range(5):
                expected=[1.8 if i%2==0 else -1.8,1.1,10+8*i]
                assert all(abs(a-b)<.001 for a,b in zip(transforms[f'HosePump_{i}'],expected))
                assert f'HosePump_{i}Art' in meshes
            assert texts['HoseNextLabel_1']=='SWIPE FOR\nNEXT AREA'
            all_text='\n'.join(texts.values())
            for phrase in ('PUMP','PARTNER','SWAP','BOTH'):
                assert phrase in all_text,(platform,phrase)
            assert triangles>19000
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'objects':sorted(names),'texts':texts,'fonts':fonts,'transforms':transforms,'triangles':triangles}
        (path.parent/'packaged-source.luau').write_text(code,encoding='utf-8')
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    return result

if __name__=='__main__':
    result=audit(Path(sys.argv[1]))
    print(json.dumps({k:v for k,v in result.items() if k!='platforms'},indent=2))
    print('PASS two-player CUSTOM source, cooperative art, pump pivots, real fonts and both UnityFS bundles')
