"""Audit the two-player cooperative ZIP against its exact source and parse both platform bundles."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import sys
import re
import struct

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'SquishyVerify/BundleInspect'))
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

def verify_friend_mesh(mesh):
    """Compare visible geometry/color/index data to the frozen mesh, then locate yellow cheek cues."""
    source=(ROOT/'Assets/Port/SquishySquad/AllyMesh.asset').read_text()
    count=int(re.search(r'm_VertexCount:\s*(\d+)',source).group(1))
    raw=bytes.fromhex(re.search(r'_typelessdata:\s*([0-9a-fA-F]+)',source).group(1))
    indices=bytes.fromhex(re.search(r'm_IndexBuffer:\s*([0-9a-fA-F]+)',source).group(1))
    channels=[tuple(map(int,g)) for g in re.findall(r'stream:\s*(\d+)\s+offset:\s*(\d+)\s+format:\s*(\d+)\s+dimension:\s*(\d+)',source)]
    assert channels[0]==(0,0,0,3) and channels[3]==(0,40,2,4),'Frozen vertex layout changed'
    stride=len(raw)//count
    source_positions=[struct.unpack_from('<3f',raw,i*stride+channels[0][1]) for i in range(count)]
    source_colors=[struct.unpack_from('<4B',raw,i*stride+channels[3][1]) for i in range(count)]
    decoded=MeshHandler(mesh);decoded.process()
    assert mesh.m_VertexData.m_VertexCount==count
    assert decoded.m_Vertices==source_positions,'Packaged friend geometry differs from frozen art'
    assert decoded.m_Colors==source_colors,'Packaged friend colors differ from frozen art'
    assert bytes(mesh.m_IndexBuffer)==indices,'Packaged friend triangles differ from frozen art'
    cheeks=[]
    for side in (-1,1):
        anchor=(side*.155,.0075,-.245)
        yellow=[v for v,c in zip(decoded.m_Vertices,decoded.m_Colors)
                if sum((v[i]*.5-anchor[i])**2 for i in range(3))<.055**2
                and c[0]>c[1]*1.25 and c[1]>c[2]*2.5]
        assert len(yellow)>=200,('Missing yellow partner-cheek cue',side,len(yellow))
        nearest=min(sum((v[i]*.5-anchor[i])**2 for i in range(3))**.5 for v in yellow)
        assert nearest<.025,('Cheek cue misses interaction anchor',side,nearest)
        cheeks.append({'side':side,'yellow_vertices_near_anchor':len(yellow),'nearest_metres':nearest})
    return {'frozen_geometry_color_indices':'exact match','cheeks':cheeks}

def audit(path):
    manifest=json.loads((ROOT/'Assets/Port/SquishyBot/Sources.json').read_text())
    fragments=[]
    for index,name in enumerate(manifest['scripts']):
        fragments.append((ROOT/'Assets/Port'/name).read_text(encoding='utf-8-sig'))
        if index==0:fragments.append('build = "'+manifest['version']+'"')
    source='\n'.join(fragments)
    result={'version':'2.1.0-bot-qa','path':str(path.resolve()),'bytes':path.stat().st_size,
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'platforms':{}}
    with ZipFile(path) as archive:
        assert archive.testzip() is None,'ZIP CRC failure'
        assert sorted(archive.namelist())==sorted(['SquishyPort_win64','SquishyPort_android','package.json'])
        package=json.loads(archive.read('package.json'))
        assert package['maxPlayers']==2,package['maxPlayers']
        assert package['initialScenes']==['SquishyPort']
        assert package['defaultGameMode']==7 and package['availableGameModes']==[7]
        code=package['customGamemodeScript'].replace('\r\n','\n')
        assert code==source.replace('\r\n','\n'),'Packaged source differs'
        assert '2.1.0-bot-qa' in code
        assert 'SquishyTwoPlayerCoop' in code and 'canCarry' in code and 'canThrow' in code
        assert 'CoopAdventure' not in code
        assert 'SoloCompanion.new' in code and 'SquishyBot.new' in code
        required_logs=['PARTNER_MISSING','PARTNER_RETURNED','ROLE_REJECT','SELF_BUFF_REJECT','COOP_DEPLOYED',
            'CHECKPOINT_RETRY','READY_APPROVED','TEAM_CLEAR','SNAPSHOT_REJECT','AUTHORITY_CHANGED','DEPLOY_REJECT']
        assert all(event in code for event in required_logs)
        result['source_sha256']=hashlib.sha256(code.encode()).hexdigest()
        result['maxPlayers']=2
        for platform in ('SquishyPort_win64','SquishyPort_android'):
            data=archive.read(platform)
            assert data.startswith(b'UnityFS\0')
            environment=UnityPy.load(data)
            names=set();fonts=set();texts=[];text_fonts={};ally_mesh=None
            meshes=set();renderers={};text_components={};colliders=[];companion_children=set();companion_scales={}
            for obj in environment.objects:
                if obj.type.name=='GameObject':names.add(obj.read().m_Name)
                elif obj.type.name.endswith('Collider'):
                    colliders.append(obj.read().m_GameObject.read().m_Name)
                elif obj.type.name=='Transform':
                    transform=obj.read()
                    if transform.m_Father.m_PathID and transform.m_Father.read().m_GameObject.read().m_Name=='PracticeCompanion':
                        child=transform.m_GameObject.read().m_Name
                        companion_children.add(child)
                        scale=transform.m_LocalScale
                        assert scale.x>0 and scale.y>0 and scale.z>0,(platform,child,'nonpositive scale')
                        companion_scales[child]=[scale.x,scale.y,scale.z]
                elif obj.type.name=='Font':fonts.add(obj.read().m_Name)
                elif obj.type.name=='TextMesh':
                    text=obj.read()
                    texts.append(text.m_Text)
                    owner=text.m_GameObject.read().m_Name
                    text_components[owner]=text
                    external=''
                    if text.m_Font.m_FileID>0:
                        external=obj.assets_file.externals[text.m_Font.m_FileID-1].path
                    text_fonts[owner]={'fileID':text.m_Font.m_FileID,'pathID':text.m_Font.m_PathID,'external':external}
                elif obj.type.name=='Mesh':
                    mesh=obj.read()
                    meshes.add(mesh.m_Name)
                    if mesh.m_Name=='Ally':ally_mesh=mesh
                elif obj.type.name=='MeshRenderer':
                    renderer=obj.read()
                    renderers[renderer.m_GameObject.read().m_Name]=renderer
                elif obj.type.name=='MonoBehaviour':
                    try:
                        tree=obj.read_typetree()
                        if tree.get('m_text'):texts.append(tree['m_text'])
                    except (ValueError,TypeError):
                        pass
            required={'Ally','PortOrigin','SquishyStatus','GestureGuide',
                      'CoopStep1','CoopStep2','CoopStep3','CoopStep4','SquishySquadArt','SquishyReady_1','SquishyReady_2',
                      'SquishyPanel_1','SquishyPanel_2','SquishyRole_1','SquishyRole_2','SquishyShield',
                      'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}
            assert required<=names,(platform,required-names)
            assert ally_mesh is not None,'Missing ally mesh'
            vertices=ally_mesh.m_VertexData.m_VertexCount
            triangles=sum(s.indexCount//3 for s in ally_mesh.m_SubMeshes)
            friend_geometry=verify_friend_mesh(ally_mesh)
            assert 'CoopTouchPanel' in meshes and 'CoopShield' in meshes,(platform,'missing final interaction meshes',meshes)
            combined='\n'.join(texts)
            for phrase in ('2.1.0-bot-qa','SOLO + BOT OR TWO PLAYERS','ENTER THE MARKED START AREA',
                           'Bot joins after 1.5 seconds','CARRIER PICKS UP','PARTNER CHARGE LASTS 12s',
                           'CONFIRM NEXT - SWAP ROLES','A second player replaces the bot','FOLLOW YOUR ROLE AND BOT'):
                assert phrase in combined,(platform,'missing tutorial text',phrase,texts)
            for phrase in ('TWO PLAYERS - JOIN','TWO PLAYERS MUST JOIN','2 PLAYERS REQUIRED','one player cannot complete'):
                assert phrase.lower() not in combined.lower(),(platform,'obsolete mandatory two-player text',phrase)
            companion_names={'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}
            assert companion_children==companion_names,(platform,'companion marker hierarchy',companion_children)
            assert not (companion_names|{'PracticeCompanion'}).intersection(colliders),(platform,'companion collider',colliders)
            for name in companion_names:
                assert not renderers[name].m_Enabled,(platform,'companion initially visible',name)
            assert abs(text_components['CompanionStatus'].m_CharacterSize-.42)<1e-5
            labels=('EntryInstruction','GestureGuide','CoopStep1','CoopStep2','CoopStep3','CoopStep4',
                    'SquishyStatus','SquishyRole_1','SquishyRole_2','CompanionStatus')
            for name in labels:
                value=text_components[name].m_Text
                assert len(value.split('\n'))<=3 and all(len(line)<=36 for line in value.split('\n')),(name,value)
                assert all(32<=ord(ch)<=126 or ch=='\n' for ch in value),(name,'non-ASCII')
                font=text_fonts[name]
                assert font['pathID']!=0 and 'unity default resources' in font['external'],(platform,name,'missing built-in font',font)
            depth={}
            for name in labels:
                material=renderers[name].m_Materials[0].read()
                shader=material.m_Shader.read()
                shader_name=shader.m_ParsedForm.m_Name
                states=[p.m_State for sub in shader.m_ParsedForm.m_SubShaders for p in sub.m_Passes]
                assert shader_name=='GUI/Depth Text Shader',shader_name
                # -1 is Unity's "use shader queue", not a nontransparent queue.
                # The root-owned companion material intentionally inherits this.
                queue=material.m_CustomRenderQueue
                inherited_transparent=all(dict(sub.m_Tags.tags).get('QUEUE')=='Transparent'
                                          for sub in shader.m_ParsedForm.m_SubShaders)
                assert queue==3000 or (queue==-1 and inherited_transparent),(name,queue)
                assert states and all(s.zTest.val==4 and s.zWrite.val==0 for s in states)
                atlas=next(value for key,value in material.m_SavedProperties.m_TexEnvs if key=='_MainTex')
                assert atlas.m_Texture.m_PathID!=0,'Missing glyph atlas'
                depth[name]={'material':material.m_Name,'shader':shader_name,'queue':3000,
                             'serialized_queue':queue,'zTest':'LEqual','zWrite':'Off'}
            result['platforms'][platform]={'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),
                'objects':sorted(names),'fonts':sorted(fonts),'builtin_font_references':text_fonts,'texts':texts,
                'ally_vertices':vertices,'ally_triangles':triangles,'meshes':sorted(meshes),'depth_text':depth,
                'friend_geometry':friend_geometry}
            result['platforms'][platform]['companion']={'markers':sorted(companion_children),'colliders':0,
                'initial_renderers_enabled':False,'status_character_size':text_components['CompanionStatus'].m_CharacterSize,
                'positive_local_scales':companion_scales}
        reports=json.loads((path.parent/'native-build-reports.json').read_text())['platforms']
        assert {r['platform'] for r in reports}=={'StandaloneWindows64','Android'}
        for report in reports:
            assert report['result']=='Succeeded' and report['errors']==0
            platform='SquishyPort_android' if report['platform']=='Android' else 'SquishyPort_win64'
            assert result['platforms'][platform]['sha256']==report['bundleSha256'],'Native reported bundle differs from packaged bytes'
        result['native_build_reports']=reports
    source_files=[ROOT/'Assets/Editor/SquishySquadArt.cs',ROOT/'Assets/Editor/SquishyCoop/SquishyCoopMarkers.cs',
                  ROOT/'Assets/Shaders/3DText_WithCulling.shader']
    source_files+=sorted((ROOT/'Assets/Port/SquishySquad/Models').glob('*'))
    art_hashes={}
    for file in source_files:
        if file.is_file() and file.suffix!='.meta':
            relative=file.relative_to(ROOT).as_posix()
            copy_relative='Assets/Editor/SquishyCoopMarkers.cs' if file.name=='SquishyCoopMarkers.cs' else relative
            copy=ROOT.parent/'SquishyVerify'/copy_relative
            assert copy.read_bytes()==file.read_bytes(),('Art source/copy mismatch',relative)
            art_hashes[relative]=hashlib.sha256(file.read_bytes()).hexdigest()
    result['art_source_hashes']=art_hashes
    frozen_path=ROOT/'Reports/Squishy/ArtCoop/frozen-art-hashes.json'
    frozen=json.loads(frozen_path.read_text())
    for entry in frozen['files']:
        original=ROOT/entry['path']
        assert hashlib.sha256(original.read_bytes()).hexdigest()==entry['sha256'],('Frozen source changed',entry['path'])
        if entry['path'].startswith('Assets/'):
            relative='Assets/Editor/SquishyCoopMarkers.cs' if original.name=='SquishyCoopMarkers.cs' else entry['path']
            copy=ROOT.parent/'SquishyVerify'/relative
            assert hashlib.sha256(copy.read_bytes()).hexdigest()==entry['sha256'],('Frozen build copy mismatch',entry['path'])
    result['frozen_art']={'manifest_sha256':hashlib.sha256(frozen_path.read_bytes()).hexdigest(),
                          'files_verified':len(frozen['files']),'source_and_build_copy':'exact match'}
    return result

if __name__=='__main__':
    path=Path(sys.argv[1])
    result=audit(path)
    output=path.parent/'package-audit.json'
    output.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({key:value for key,value in result.items() if key!='platforms'},indent=2))
    print('PASS both platform bundles, tutorial, pickup mesh, font, two-player settings and exact CUSTOM source')
