"""Verify exact solo rules, live markers, fonts and both native Unity bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def audit(path):
    source=(ROOT/'Assets/Port/HoseCleanerSolo/HoseCleanerSolo.txt').read_text(encoding='utf-8-sig')
    result={'version':'1.3.2-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'maxPlayers':1,'platforms':{}}
    with ZipFile(path) as archive:
        assert archive.testzip() is None
        assert set(archive.namelist())=={'HoseCleanerPort_win64','HoseCleanerPort_android','package.json'}
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==1 and package['initialScenes']==['HoseCleanerPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==source.replace('\r\n','\n')
        assert '1.3.2-qa' in code and all(x not in code for x in ('PortNet','SingleHoseCleanerNet','CoopAdventure'))
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        for platform in ('HoseCleanerPort_win64','HoseCleanerPort_android'):
            data=archive.read(platform)
            assert data.startswith(b'UnityFS\0')
            env=UnityPy.load(data)
            names=set(); texts={}; fonts={}; triangles=0
            for obj in env.objects:
                if obj.type.name=='GameObject': names.add(obj.read().m_Name)
                elif obj.type.name=='TextMesh':
                    text=obj.read(); owner=text.m_GameObject.read().m_Name
                    texts[owner]=text.m_Text
                    external=obj.assets_file.externals[text.m_Font.m_FileID-1].path if text.m_Font.m_FileID>0 else ''
                    fonts[owner]={'fileID':text.m_Font.m_FileID,'pathID':text.m_Font.m_PathID,'external':external}
                elif obj.type.name=='Mesh': triangles+=sum(s.indexCount//3 for s in obj.read().m_SubMeshes)
            required={'PortOrigin','HoseCleanerStatus','HandPanel','HandPanelLabel','AimMarker'}|{f'DirtTarget_{i}' for i in range(5)}
            assert required<=names,(platform,required-names)
            for name in ('HoseCleanerStatus','HandPanelLabel'):
                assert fonts[name]['pathID']!=0 and 'unity default resources' in fonts[name]['external'],(name,fonts[name])
            assert 'SWEEP RIGHT HAND' in texts['HoseCleanerStatus']
            assert texts['HandPanelLabel']=='SWIPE FOR\nNEXT LEVEL'
            assert triangles>19000,'Expected Blender wash bay geometry'
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'objects':sorted(names),'texts':texts,'fonts':fonts,'triangles':triangles}
        (path.parent/'packaged-source.luau').write_text(code,encoding='utf-8')
    (path.parent/'package-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    return result

if __name__=='__main__':
    result=audit(Path(sys.argv[1]))
    print(json.dumps({k:v for k,v in result.items() if k!='platforms'},indent=2))
    print('PASS exact solo script, one player, markers, fonts, Blender meshes and both UnityFS platforms')
