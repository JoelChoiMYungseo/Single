"""Regression entry point for the eight trial maps now using PortNet."""
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
SUITES = (
    "Tests/test_cart_multiplayer.py",
    "Tests/Magnetic/run_multiplayer.py",
    "Tests/test_survivor_multiplayer.py",
    "Tests/Echo/test_multiplayer.py",
    "Tests/test_hose_multiplayer.py",
    "Tests/test_plunger_multiplayer.py",
    "Tests/test_squishy_multiplayer.py",
    "Tools/FightingTraining/test_multiplayer.py",
)


def main():
    for suite in SUITES:
        subprocess.run([sys.executable, str(ROOT / suite)], check=True)
    print("PASS: eight multiplayer trial maps through their actual PortNet regression suites")


if __name__ == "__main__":
    main()
