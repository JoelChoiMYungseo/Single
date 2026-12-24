"""Collect already-finalized per-map artifacts without replacing historical ZIPs."""
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import shutil

ROOT = Path(__file__).resolve().parents[2]
GAMES = {
    'Samurai': ('1.5.0-bot-qa', 'SamuraiPort.zip'),
    'Tower': ('2.1.0-bot-qa', 'TowerCoopPort.zip'),
    'Cart': ('2.1.0-bot-qa', 'CartPort.zip'),
    'Magnetic': ('2.1.0-bot-qa', 'MagneticPort.zip'),
    'Survivor': ('2.1.0-bot-qa', 'SurvivorPort.zip'),
    'Echo': ('2.1.0-bot-qa', 'EchoPort.zip'),
    'HoseCleaner': ('1.6.0-bot-qa', 'HoseCleanerPort.zip'),
    'Plunger': ('2.1.0-bot-qa', 'PlungerPort.zip'),
    'Squishy': ('2.1.0-bot-qa', 'SquishyPort.zip'),
    'Fighting': ('1.6.0-bot-qa', 'FightingPort.zip'),
}


def collect():
    rows = []
    for game, (version, filename) in GAMES.items():
        folder = ROOT / 'Exports' / (game + '-' + version)
        path = folder / filename
        assert path.is_file(), f'{game}: ZIP not ready'
        released = json.loads((folder / 'release-manifest.json').read_text(encoding='utf-8-sig'))
        audit = json.loads((folder / 'package-audit.json').read_text(encoding='utf-8-sig'))
        identity = released.get('package', released)
        if identity is released and isinstance(released.get('zip'), dict):
            identity = released['zip']
        sha = hashlib.sha256(path.read_bytes()).hexdigest()
        assert identity['sha256'] == audit['sha256'] == sha, f'{game}: stale release/audit'
        assert identity['bytes'] == audit['bytes'] == path.stat().st_size
        with ZipFile(path) as archive:
            assert archive.testzip() is None
            package = json.loads(archive.read('package.json'))
            assert package['maxPlayers'] == 2 and package['defaultGameMode'] == 7
            code = package['customGamemodeScript']
            assert version in code and 'SoloCompanion' in code
        rows.append({'game': game, 'version': version, 'zip': filename,
                     'bytes': path.stat().st_size, 'sha256': sha,
                     'source_sha256': hashlib.sha256(code.encode('utf-8')).hexdigest(),
                     'source_export_directory': str(folder), 'maxPlayers': 2, 'mode': 7,
                     'companion_bot': True, 'uploaded': False, 'quest_verified': False})
    # Only create a ten-map delivery once every canonical release matches its audit.
    output = ROOT / 'Exports/Solo-Bot-QA-20261224'
    output.mkdir(parents=True, exist_ok=True)
    for row in rows:
        source = Path(row['source_export_directory'])
        shutil.copy2(source / row['zip'], output / row['zip'])
        evidence = output / 'Evidence' / row['game']
        evidence.mkdir(parents=True, exist_ok=True)
        for path in source.iterdir():
            if path.is_file() and (path.suffix == '.json' or path.name == 'README.md'):
                shutil.copy2(path, evidence / path.name)
    manifest = {'date': '2026-12-24', 'status': 'collected; root packaged QA pending', 'games': rows}
    (output / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    print(output)
    print('10 companion ZIPs collected:', sum(row['bytes'] for row in rows), 'bytes')
    return output


if __name__ == '__main__':
    collect()
