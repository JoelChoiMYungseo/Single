"""Read the actual shipped bundles; marker presence alone is not sufficient."""
from pathlib import Path
from zipfile import ZipFile
import argparse
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT.parent / 'SquishyVerify/BundleInspect'))
import UnityPy

MARKERS = {'CompanionBody', 'CompanionLeftHand', 'CompanionRightHand', 'CompanionStatus'}


def audit(path):
    result = {'zip': str(path.resolve()), 'bytes': path.stat().st_size,
              'sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'platforms': {}}
    helper = (ROOT / 'Assets/Port/CompanionCommon.txt').read_text(encoding='utf-8-sig').replace('\r\n', '\n')
    with ZipFile(path) as archive:
        assert archive.testzip() is None, 'ZIP CRC failed'
        package = json.loads(archive.read('package.json'))
        assert package['maxPlayers'] == 2 and package['defaultGameMode'] == 7
        code = package['customGamemodeScript'].replace('\r\n', '\n')
        assert helper in code, 'Shipped common practice actor differs from the checked source'
        bundles = [name for name in archive.namelist() if name.endswith(('_win64', '_android'))]
        assert len(bundles) == 2, bundles
        for name in bundles:
            raw = archive.read(name)
            assert raw.startswith(b'UnityFS\0')
            environment = UnityPy.load(raw)
            transforms, renderers, texts, names, scripts = {}, {}, {}, set(), []
            for obj in environment.objects:
                kind = obj.type.name
                if kind == 'GameObject':
                    names.add(obj.read().m_Name)
                elif kind == 'Transform':
                    data = obj.read()
                    owner = data.m_GameObject.read().m_Name
                    if owner in MARKERS:
                        transforms[owner] = data
                elif kind in ('BoxCollider', 'SphereCollider', 'CapsuleCollider', 'MeshCollider'):
                    owner = obj.read().m_GameObject.read().m_Name
                    assert owner not in MARKERS, (name, owner, 'practice actor must not collide')
                elif kind == 'MeshRenderer':
                    data = obj.read()
                    owner = data.m_GameObject.read().m_Name
                    if owner in MARKERS:
                        renderers[owner] = data
                elif kind == 'TextMesh':
                    data = obj.read()
                    if data.m_GameObject.read().m_Name == 'CompanionStatus':
                        texts['status'] = data
                elif kind == 'TextAsset':
                    value = obj.read().m_Script
                    if isinstance(value, bytes):
                        value = value.decode('utf-8-sig')
                    scripts.append(value.replace('\r\n', '\n'))
            assert MARKERS <= names and set(transforms) == MARKERS and set(renderers) == MARKERS
            assert code in scripts, (name, 'bundle gameplay TextAsset differs from package.json')
            for owner in MARKERS:
                scale = transforms[owner].m_LocalScale
                assert min(scale.x, scale.y, scale.z) > 0, (name, owner, 'non-positive scale')
                assert not renderers[owner].m_Enabled, (name, owner, 'must start hidden')
            text = texts['status']
            assert abs(text.m_CharacterSize - .42) < .00001, (name, text.m_CharacterSize)
            assert text.m_Font.m_PathID != 0, (name, 'missing font')
            assert text.m_Text.startswith('SOLO + BOT\n'), (name, text.m_Text)
            assert len(text.m_Text.split('\n')) <= 3
            assert all(len(line) <= 36 and line.isascii() for line in text.m_Text.split('\n'))
            material = renderers['CompanionStatus'].m_Materials[0].read()
            shader = material.m_Shader.read_typetree()['m_ParsedForm']
            assert shader['m_Name'] == 'GUI/Depth Text Shader', shader['m_Name']
            states = [p['m_State'] for sub in shader['m_SubShaders'] for p in sub['m_Passes']]
            assert states and all(s['zTest']['val'] == 4 and s['zWrite']['val'] == 0 for s in states)
            atlases = [env.m_Texture.m_PathID for key, env in material.m_SavedProperties.m_TexEnvs if key == '_MainTex']
            assert atlases and all(atlas != 0 for atlas in atlases), (name, 'missing glyph atlas')
            result['platforms'][name] = {'bundle_sha256': hashlib.sha256(raw).hexdigest(),
                'markers': sorted(MARKERS), 'initial_renderers_hidden': True, 'marker_colliders': 0,
                'positive_scales': True, 'font_path_id': text.m_Font.m_PathID,
                'character_size': text.m_CharacterSize, 'shader': shader['m_Name'],
                'ztest': 'LEqual', 'zwrite': False, 'glyph_atlas_path_ids': atlases,
                'package_script_matches_bundle': True}
    result['all_passed'] = True
    return result


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('zip', type=Path)
    parser.add_argument('--report', type=Path)
    args = parser.parse_args()
    report = audit(args.zip)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(report, indent=2), encoding='utf-8')
    print('PASS', args.zip.name, 'both platform markers, real fonts/depth/atlas, hidden renderers, no collision, exact source')
