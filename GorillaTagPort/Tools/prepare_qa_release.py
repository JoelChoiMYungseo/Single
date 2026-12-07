"""Update SDK package.json rules, preserving the validated art bundles byte for byte."""
import hashlib
import argparse
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "Tests"))
from check_exports import GAMES, compose, multiplayer_config, verify

VERSION = multiplayer_config()["version"]
OUTPUT = ROOT / "Exports" / VERSION


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-directory", type=Path, required=True,
                        help="SDK export directory containing current multiplayer scenes and all ten ZIPs")
    args = parser.parse_args()
    source_directory = args.source_directory.resolve()
    verify(source_directory)
    compiler = ROOT.parent / ".codex/luau-runtime-check/luau-compile.exe"
    if not compiler.exists():
        raise FileNotFoundError(compiler)
    OUTPUT.mkdir(parents=True, exist_ok=True)
    manifest = {"version": VERSION, "packages": []}
    with TemporaryDirectory(prefix="single-qa-") as temporary:
        for game in GAMES:
            source = source_directory / f"{game}Port.zip"
            script = compose(game)
            luau = Path(temporary) / f"{game}.luau"
            luau.write_text(script, encoding="utf-8")
            subprocess.run([str(compiler), str(luau)], check=True, stdout=subprocess.DEVNULL)
            destination = OUTPUT / source.name
            with ZipFile(source) as original:
                if original.testzip():
                    raise ValueError(f"Invalid source ZIP: {source}")
                metadata = json.loads(original.read("package.json"))
                metadata["customGamemodeScript"] = script
                metadata["maxPlayers"] = multiplayer_config()["maxPlayers"]
                bundles = {}
                with ZipFile(destination, "w", compression=ZIP_DEFLATED) as release:
                    for entry in original.infolist():
                        data = original.read(entry.filename)
                        if entry.filename == "package.json":
                            data = json.dumps(metadata, ensure_ascii=False).encode("utf-8")
                        else:
                            bundles[entry.filename] = hashlib.sha256(data).hexdigest()
                        release.writestr(entry, data)
            with ZipFile(destination) as release:
                for name, digest in bundles.items():
                    if hashlib.sha256(release.read(name)).hexdigest() != digest:
                        raise ValueError(f"Art bundle changed: {game}/{name}")
            manifest["packages"].append({
                "game": game, "source": str(source),
                "zip": destination.name, "bytes": destination.stat().st_size,
                "sha256": hashlib.sha256(destination.read_bytes()).hexdigest(),
                "script_sha256": hashlib.sha256(script.encode("utf-8")).hexdigest(),
                "bundles": bundles,
            })
            print(f"{game}: Luau compiled; both art bundles preserved")
    verify(OUTPUT)
    (OUTPUT / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(f"PASS: {len(GAMES)} release packages, CRC, SDK settings and current Luau")


if __name__ == "__main__":
    main()
