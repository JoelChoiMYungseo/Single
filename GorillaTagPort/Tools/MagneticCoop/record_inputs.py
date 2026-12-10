"""Verify the frozen art handoff and record exact inputs before the SDK build."""
from pathlib import Path
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[2]
PROJECT=Path(sys.argv[1])
handoff=ROOT/'Reports/Magnetic/DuoArt/ART_HANDOFF.json'
manifest=json.loads(handoff.read_text(encoding='utf-8'))
files=[]
for item in manifest['files']:
    source=ROOT/item['path']
    target=PROJECT/item['path']
    expected=item['sha256'].lower()
    assert hashlib.sha256(source.read_bytes()).hexdigest()==expected,('art source changed',source)
    if item['path'].startswith('Assets/'):
        assert hashlib.sha256(target.read_bytes()).hexdigest()==expected,('art copy differs',target)
    files.append(item)
builder=ROOT/'Assets/Editor/MagneticCoop/MagneticCoopBuilder.cs'
assert hashlib.sha256(builder.read_bytes()).hexdigest()==manifest['builderSha256'].lower()
assets=ROOT/'Assets/Port'
config=json.loads((assets/'MagneticCoop/Sources.json').read_text(encoding='utf-8'))
rules={}
for name in config['scripts']:
    a,b=(assets/name).read_bytes(),(PROJECT/'Assets/Port'/name).read_bytes()
    assert a==b,('rule copy differs',name)
    rules[name]=hashlib.sha256(a).hexdigest()
result={'version':config['version'],'project':str(PROJECT.resolve()),
        'art_handoff_sha256':hashlib.sha256(handoff.read_bytes()).hexdigest(),
        'art_files':files,'source_files':rules,'builder_sha256':manifest['builderSha256']}
output=ROOT/'Exports/Magnetic-2.0.0-coop-qa'
output.mkdir(parents=True,exist_ok=True)
(output/'build-inputs.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(f'PASS exact frozen art handoff {len(files)} files, builder and shared/game source copies')
