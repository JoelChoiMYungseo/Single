"""Recheck shipped ZIP code in the existing two-VM tests, without editing game sources."""
from pathlib import Path
import argparse
import contextlib
import hashlib
import importlib.util
import io
import json
import os
import re
import subprocess
import sys
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
CASES = {
    'Samurai': ('Tests/test_samurai_coop.py', 'SAMURAI_COOP_SOURCE'),
    'Tower': ('Tests/test_tower_coop.py', 'TOWER_COOP_ZIP'),
    'Cart': ('Tests/test_cart_coop.py', 'CART_COOP_PACKAGE'),
    'Magnetic': ('Tests/Magnetic/test_coop.py', 'MAGNETIC_COOP_SOURCE'),
    'Survivor': ('Tests/test_survivor_duo.py', None),
    'Echo': ('Tests/Echo/test_duo.py', 'ECHO_DUO_SOURCE'),
    'HoseCleaner': ('Tests/test_hose_coop.py', 'HOSE_COOP_TEST_SOURCE'),
    'Plunger': ('Tests/test_plunger_coop.py', 'PLUNGER_COOP_SOURCE'),
    'Squishy': ('Tests/test_squishy_coop.py', None),
    'Fighting': ('Tests/test_fighting_coop.py', 'FIGHTING_COOP_TEST_SOURCE'),
}
BOT_CASES = {
    'Samurai': ('Tests/test_samurai_bot.py', 'SAMURAI_BOT_SOURCE'),
    'Tower': ('Tests/test_tower_bot.py', None),
    'Cart': ('Tests/test_cart_bot.py', None),
    'Magnetic': ('Tests/Magnetic/test_bot.py', None),
    'Survivor': ('Tests/test_survivor_bot.py', None),
    'Echo': ('Tests/Echo/test_bot.py', None),
    'HoseCleaner': ('Tests/test_hose_bot.py', 'HOSE_BOT_TEST_SOURCE'),
    'Plunger': ('Tests/test_plunger_bot.py', None),
    'Squishy': ('Tests/test_squishy_bot.py', None),
    'Fighting': ('Tests/test_fighting_bot.py', 'FIGHTING_BOT_TEST_SOURCE'),
}


def run_case(game, source, archive, bots=False):
    sys.path[:0] = [str(ROOT / 'Tests'), str(ROOT.parent / '.codex/test-deps')]
    filename, variable = (BOT_CASES if bots else CASES)[game]
    if variable:
        os.environ[variable] = str(archive if game in ('Tower', 'Cart') else source)
    spec = importlib.util.spec_from_file_location('packaged_case', ROOT / filename)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    # These two older fixtures have no environment override. Replace only their
    # production source before constructing VMs; keep SDK mocks and assertions.
    text = source.read_text(encoding='utf-8')
    if bots:
        if game == 'Tower':
            module.original.SOURCE = text
        elif game == 'Cart':
            module.base.fixture.SOURCE = text + '\nlocal Cart=Coop'
        elif game == 'Magnetic':
            module.coop.CODE = module.coop.PREFIX + text
        elif game == 'Survivor':
            module.base.CODE = text
        elif game == 'Echo':
            module.f.SOURCE = text
        elif game == 'Plunger':
            module.fixture.source = lambda: text
        elif game == 'Squishy':
            module.base.sdk.SOURCE = text
    elif game == 'Survivor':
        module.CODE = text
    elif game == 'Squishy':
        module.sdk.SOURCE = text
    if game == 'Samurai':
        # Samurai uses one assertion-based run() with reported journeys,
        # rather than unittest classes. Execute it instead of accepting 0 tests.
        captured = io.StringIO()
        with contextlib.redirect_stdout(captured):
            module.run()
            if bots:
                import test_samurai_coop as regression
                regression.CODE = text
                regression.run(skip_single=True)
        report = captured.getvalue()
        print(report, end='')
        count = sum(line.startswith('PASS ') for line in report.splitlines())
        if count == 0:
            raise AssertionError('Samurai produced no tested journeys')
        print('PACKAGED_TEST_COUNT=' + str(count))
        return 0
    suite = unittest.defaultTestLoader.loadTestsFromModule(module)
    if bots and game == 'Survivor':
        for name in ('test_actual_two_role_three_waves_and_joint_replay', 'test_down_rescue_with_two_hands',
                     'test_two_down_joint_retry_and_tracking_checkpoint', 'test_lobby_return_and_required_objects',
                     'test_leave_rejoin_authority_duplicate_delayed_events'):
            suite.addTest(module.base.DuoTests(name))
    elif bots and game == 'Echo':
        for name in unittest.defaultTestLoader.getTestCaseNames(module.f.EchoDuoTests):
            if name != 'test_solo_cannot_start_or_clear':
                suite.addTest(module.f.EchoDuoTests(name))
    elif bots and game == 'Plunger':
        for name in ('test_three_joint_checkpoints_role_swap_and_joint_restart',
                     'test_holder_release_failure_and_both_swipe_recovery',
                     'test_duplicate_reverse_signal_loss_and_old_round_packets',
                     'test_late_launch_and_tracking_interruption'):
            suite.addTest(module.fixture.CoopTests(name))
    result = unittest.TextTestRunner(verbosity=2).run(suite)
    print('PACKAGED_TEST_COUNT=' + str(result.testsRun))
    return 0 if result.wasSuccessful() and result.testsRun else 1


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--case', choices=CASES)
    parser.add_argument('--source', type=Path)
    parser.add_argument('--archive', type=Path)
    parser.add_argument('--bots', action='store_true')
    parser.add_argument('--output', type=Path, default=ROOT / 'Reports/PreUploadQA-20261222')
    parser.add_argument('--collection', type=Path, default=ROOT / 'Exports/Coop-QA-20261210')
    args = parser.parse_args()
    if args.case:
        return run_case(args.case, args.source, args.archive, args.bots)
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    collection = args.collection.resolve()
    manifest = json.loads((collection / 'manifest.json').read_text(encoding='utf-8'))
    rows = []
    for entry in manifest['games']:
        game = entry['game']
        archive = collection / entry['zip']
        before = hashlib.sha256(archive.read_bytes()).hexdigest()
        assert before == entry['sha256'], f'{game}: ZIP changed since final QA'
        with zipfile.ZipFile(archive) as zipped:
            assert zipped.testzip() is None, f'{game}: damaged ZIP'
            package = json.loads(zipped.read('package.json'))
        assert package['maxPlayers'] == 2, f'{game}: incorrect player count'
        source = output / (game + '-packaged.luau')
        source.write_text(package['customGamemodeScript'], encoding='utf-8', newline='')
        command = [sys.executable, str(Path(__file__).resolve()),
                   '--case', game, '--source', str(source), '--archive', str(archive)]
        if args.bots:
            command.append('--bots')
        result = subprocess.run(command,
                                capture_output=True, text=True, timeout=120, encoding='utf-8', errors='replace')
        (output / (game + '-input-tests.log')).write_text(result.stdout + result.stderr, encoding='utf-8')
        compiler = ROOT.parent / '.codex/luau-runtime-check/luau-compile.exe'
        compiled = subprocess.run([str(compiler), str(source)], capture_output=True, timeout=30)
        (output / (game + '-compile.log')).write_bytes(compiled.stdout + compiled.stderr)
        after = hashlib.sha256(archive.read_bytes()).hexdigest()
        row = {'game': game, 'zip': str(archive), 'sha256': before,
               'input_tests_exit': result.returncode, 'compile_exit': compiled.returncode,
               'zip_unchanged': before == after, 'crc_pass': True}
        counts = re.findall(r'PACKAGED_TEST_COUNT=(\d+)', result.stdout)
        row['input_tests'] = int(counts[-1]) if counts else 0
        rows.append(row)
        print(game, 'PASS' if result.returncode == compiled.returncode == 0 and before == after else 'FAIL', flush=True)
    passed = all(r['input_tests_exit'] == r['compile_exit'] == 0 and r['zip_unchanged'] for r in rows)
    (output / 'packaged-results.json').write_text(json.dumps(
        {'games': rows, 'all_passed': passed, 'total_input_tests': sum(r['input_tests'] for r in rows),
         'scope': 'ZIP code in SDK mocks, not physical Quest play'}, indent=2), encoding='utf-8')
    return 0 if passed else 1


if __name__ == '__main__':
    sys.exit(main())
