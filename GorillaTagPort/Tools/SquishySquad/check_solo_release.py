"""Audit the solo ZIP against its exact source and parse both platform bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy

def audit(path):
    source=(ROOT/'Assets/Port/SquishySolo/SquishySolo.txt').read_text(encoding='utf-8-sig')
    result={'version':'1.3.2-solo-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as archive:
        assert archive.testzip() is None,'ZIP CRC failure'
        assert sorted(archive.namelist())==sorted(['SquishyPort_win64','SquishyPort_android','package.json'])
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==1,package['maxPlayers']
        assert package['initialScenes']==['SquishyPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==source.replace('\r\n','\n'),'Packaged source differs'
        assert '1.3.2-solo-qa' in code
        assert all(value not in code for value in ('SingleSquishyNet','PortNet','CoopAdventure'))
        required_logs=['OBJECT_MISSING','INPUT_BLOCKED','PICKUP_APPROVED','PICKUP_REJECT','CHEEK_CONTACT',
                       'BUFF_SUCCESS','BUFF_REJECT','THROW_REJECT','THROW','LAND_OUTSIDE','ALLY_RECOVER',
                       'COMBAT_STALLED','CLEAR','NEXT_LEVEL','REPLAY','RUNTIME_ERROR','RUN_STOPPED']
        assert all(event in code for event in required_logs)
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        result['maxPlayers']=1
        for platform in ('SquishyPort_win64','SquishyPort_android'):
            data=archive.read(platform)
            assert data.startswith(b'UnityFS\0')
            environment=UnityPy.load(data)
            names=set();fonts=set();texts=[];text_fonts={};ally_mesh=None
            for obj in environment.objects:
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name=='Font':fonts.add(obj.read().m_Name)
                elif obj.type.name=='TextMesh':
                    text=obj.read()
                    texts.append(text.m_Text)
                    owner=text.m_GameObject.read().m_Name
                    external=''
                    if text.m_Font.m_FileID>0:
                        external=obj.assets_file.externals[text.m_Font.m_FileID-1].path
                    text_fonts[owner]={'fileID':text.m_Font.m_FileID,'pathID':text.m_Font.m_PathID,'external':external}
                elif obj.type.name=='Mesh':
                    mesh=obj.read()
                    if mesh.m_Name=='Ally':ally_mesh=mesh
                elif obj.type.name=='MonoBehaviour':
                    try:
                        tree=obj.read_typetree()
                        if tree.get('m_text'):texts.append(tree['m_text'])
                    except (ValueError,TypeError):
                        pass
            required={'Ally','PortOrigin','SquishyStatus','HandPanel','HandPanelLabel','GestureGuide',
                      'SoloStep1','SoloStep2','SoloStep3','SoloStep4','SquishySquadArt'}
            assert required<=names,(platform,required-names)
            assert ally_mesh is not None,'Missing ally mesh'
            vertices=ally_mesh.m_VertexData.m_VertexCount
            triangles=sum(s.indexCount//3 for s in ally_mesh.m_SubMeshes)
            assert vertices==6700 and triangles==3072,'Expected original ally plus 900-vertex body pickup cue'
            combined='\n'.join(texts)
            for phrase in ('1.3.2-solo-qa','PICK UP WITH RIGHT HAND','BRING HANDS CLOSE','THROW FORWARD','AFTER CLEAR'):
                assert phrase in combined,(platform,'missing tutorial text',phrase,texts)
            for name in ('GestureGuide','SoloStep1','SoloStep2','SoloStep3','SoloStep4','SquishyStatus','HandPanelLabel'):
                font=text_fonts[name]
                assert font['pathID']!=0 and 'unity default resources' in font['external'],(platform,name,'missing built-in font',font)
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'objects':sorted(names),'fonts':sorted(fonts),'builtin_font_references':text_fonts,'texts':texts,
                'ally_vertices':vertices,'ally_triangles':triangles}
    return result

if __name__=='__main__':
    path=Path(sys.argv[1])
    result=audit(path)
    output=path.parent/'package-audit.json'
    output.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({key:value for key,value in result.items() if key!='platforms'},indent=2))
    print('PASS both platform bundles, tutorial, pickup mesh, font, solo settings and exact CUSTOM source')
