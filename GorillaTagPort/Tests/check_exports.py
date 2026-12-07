"""Check the SDK ZIP contents against the current port sources."""
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
GAMES = ("Tower", "Magnetic", "Cart", "Survivor", "Samurai", "Echo",
         "HoseCleaner", "Plunger", "Squishy", "Fighting")


def multiplayer_config():
    return json.loads((ROOT / "Assets/Port/MultiplayerSources.json").read_text(encoding="utf-8"))


def compose(game):
    sources = ROOT / "Assets/Port"
    config = multiplayer_config()
    selected = next(item for item in config["maps"] if item["game"] == game)
    fragments = [(sources / "HandHit.txt").read_text(encoding="utf-8"),
                 "build = " + json.dumps(config["version"]),
                 (sources / "MultiplayerCommon.txt").read_text(encoding="utf-8")]
    fragments.extend((sources / name).read_text(encoding="utf-8") for name in selected["scripts"])
    return "\n".join(fragments)


def verify(directory, games=GAMES):
    expected = {f"{game}Port.zip" for game in games}
    actual = {path.name for path in directory.glob("*.zip")}
    if actual != expected:
        raise ValueError(f"Missing packages {expected - actual}; unexpected packages {actual - expected}")

    checks = []
    for game in games:
        scene = f"{game}Port"
        path = directory / f"{scene}.zip"
        win, android = f"{scene}_win64", f"{scene}_android"
        rules = compose(game)
        with ZipFile(path) as archive:
            if sorted(archive.namelist()) != sorted([win, android, "package.json"]):
                raise ValueError(f"{path.name}: unexpected ZIP members")
            if damaged := archive.testzip():
                raise ValueError(f"{path.name}: invalid CRC for {damaged}")
            for name in (win, android):
                with archive.open(name) as bundle:
                    if bundle.read(8) != b"UnityFS\0" or archive.getinfo(name).file_size < 1024:
                        raise ValueError(f"{path.name}: invalid Unity bundle {name}")
            info = json.loads(archive.read("package.json"))
            expected_info = {"initialScenes": [scene], "pcFileName": win,
                             "androidFileName": android, "availableGameModes": [7],
                             "defaultGameMode": 7, "customMapSupportVersion": 5,
                             "maxPlayers": multiplayer_config()["maxPlayers"]}
            for field, value in expected_info.items():
                if info.get(field) != value:
                    raise ValueError(f"{path.name}: {field} does not match {value!r}")
            script = info["customGamemodeScript"].replace("\r\n", "\n")
            if script != rules:
                raise ValueError(f"{path.name}: packaged Luau differs from current source")
        checks.append((path.name, path.stat().st_size, hashlib.sha256(path.read_bytes()).hexdigest()))
    return checks


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--games", nargs="+", choices=GAMES, default=GAMES)
    args = parser.parse_args()
    for name, size, digest in verify(args.directory, args.games):
        print(f"{digest}  {name}  ({size:,} bytes)")
