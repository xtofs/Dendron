#!/usr/bin/env python3
"""Puts one realistic mistake at a time into a copy of the demos and records who notices.

Usage, from the repository root: python3 experiments/typed-api/mistakes.py
Needs the .NET SDK. Each self-test opens a window.
"""
import pathlib, re, shutil, subprocess, tempfile

ROOT = pathlib.Path(__file__).resolve().parents[2]
COUNTER, CHESS, DIAGRAM = 'CounterDemo', 'SvgChessDemo', 'DiagramDemo'

# name, demo, file, text to find (first occurrence), replacement
MISTAKES = [
    ('misspelled id in a command', COUNTER, 'Program.cs', 'ui["#count"].Text', 'ui["#cuont"].Text'),
    ('misspelled id in a handler', COUNTER, 'Program.cs', 'ui["#theme"].OnClick', 'ui["#teme"].OnClick'),
    ('id renamed in index.html only', CHESS, 'ui/index.html', 'id="status"', 'id="turn"'),
    ('misspelled class in AddClass', DIAGRAM, 'Editor.cs', 'AddClass("active")', 'AddClass("actve")'),
    ('misspelled class selector in a handler', CHESS, 'ChessApp.cs', 'ui[".square"]', 'ui[".sqare"]'),
    ('misspelled id of a rendered element', DIAGRAM, 'Editor.cs', 'ui[$"#link{link.Id}"]', 'ui[$"#lnik{link.Id}"]'),
    ('misspelled data key', DIAGRAM, 'Editor.cs', 'e.Data["shape"]', 'e.Data["shpe"]'),
    ('data attribute renamed in the markup only', CHESS, 'Render.cs', 'data-square=', 'data-index='),
    ('misspelled attribute name', CHESS, 'ChessApp.cs', 'SetAttribute("transform"', 'SetAttribute("transfrom"'),
    ('invalid selector', COUNTER, 'Program.cs', 'ui["#count"].Text', 'ui["#"].Text'),
]

def run(args, cwd, timeout):
    return subprocess.run(args, cwd=cwd, capture_output=True, text=True, timeout=timeout)

with tempfile.TemporaryDirectory() as temp:
    # Resolved: on macOS the temp folder is behind a symlink, which confuses project references.
    copy = pathlib.Path(temp).resolve() / 'repo'
    shutil.copytree(ROOT, copy, ignore=shutil.ignore_patterns('.git', 'bin', 'obj', 'experiments'))
    baseline = {}  # what each self-test reports on purpose
    for name, demo, file, old, new in [('', d, 'Program.cs', '', '') for d in (COUNTER, CHESS, DIAGRAM)] + MISTAKES:
        folder = copy / 'samples' / f'Dendron.{demo}'
        target, selftest = folder / file, folder / 'SelfTest.cs'
        original, originaltest = target.read_bytes(), selftest.read_bytes()
        assert old.encode() in original, (name, old)
        if old:
            target.write_bytes(original.replace(old.encode(), new.encode(), 1))
        # Also print what Dom.Error reports, as the default handler would.
        selftest.write_bytes(originaltest.replace(
            b'app.Ui.Error += message => {', b'app.Ui.Error += message => { Console.WriteLine($"REPORTED {message}");', 1))

        build = run(['dotnet', 'build', str(folder)], copy, 300)
        if name:
            print(f'## {name} ({demo})')
        if build.returncode:
            print('  build fails')
        else:
            dll = folder / 'bin/Debug/net10.0' / f'Dendron.{demo}.dll'
            test = run(['dotnet', str(dll), '--selftest'], copy, 90)
            every = [l for l in test.stdout.splitlines() if l.startswith('REPORTED')]
            reported = [l for l in every if l not in baseline.get(demo, [])]
            if not name:
                baseline[demo] = every
                assert test.returncode == 0, (demo, test.stdout)
            failed = [l for l in test.stdout.splitlines() if l.startswith('FAIL')]
            kinds = sorted({l.split()[1] for l in reported})
            if name:
                print(f'  build: ok; Dom.Error: {", ".join(kinds) if kinds else "nothing"}; self-test exit {test.returncode}')
            for line in (reported[:1] + failed[:1] if name else []):
                print('  ' + re.sub(r'\s+', ' ', line)[:150])

        target.write_bytes(original)
        selftest.write_bytes(originaltest)
