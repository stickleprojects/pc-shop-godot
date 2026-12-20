#!/usr/bin/env python3
"""Checks the tables of removed, merged and moved in-engine tests (0021-test-speed, AC2 and AC9).

  coverage_table.py coverage <root>   changes/0021-test-speed/coverage-table.md: every in-engine test (tests/InEngine, not Frames; tests/Game before change 0031) that is
                                      on the base and gone now has a row, and every covering test a row names exists
  coverage_table.py repeats <root>    changes/0021-test-speed/repeats.md (issue #86): each row's in-engine test is gone and its core test exists

A row is `| `Suite.Method` | `Suite.Method`; `Suite.Method` | why |`: the test that was removed, the tests that cover it (any suite under
tests/Core or tests/InEngine), the reason. The base is the merge base with origin/main, or the tree in the environment variable BASE_TREE
(used by the tests of this script). Exit 1 and a message per problem when a table is wrong.
"""
import os
import pathlib
import re
import subprocess
import sys

METHOD = re.compile(r"public (?:async )?(?:Task|void) (\w+)\(")
ROW = re.compile(r"^\|\s*`(\w+\.\w+)`\s*\|\s*([^|]+?)\s*\|", re.M)


def methods(text):
    return set(METHOD.findall(text))


def in_engine_now(root):
    found = set()
    for src in (root / "tests/InEngine").rglob("*.cs"):
        rel = src.relative_to(root / "tests/InEngine")
        if rel.parts[0] in ("Frames", "Support", ".godot", "gdunit4_testadapter_v5"):
            continue
        found |= {f"{src.stem}.{m}" for m in methods(src.read_text())}
    return found


def in_engine_base(root):
    tree = os.environ.get("BASE_TREE")
    found = set()
    if tree:
        for src in pathlib.Path(tree).rglob("*.cs"):
            found |= {f"{src.stem}.{m}" for m in methods(src.read_text())}
        return found
    base = subprocess.run(["git", "-C", str(root), "merge-base", "HEAD", "origin/main"], capture_output=True, text=True, check=True).stdout.strip()
    names = subprocess.run(["git", "-C", str(root), "ls-tree", "-r", "--name-only", base, "tests/Game", "tests/InEngine"], capture_output=True, text=True, check=True).stdout.split()
    for name in names:
        parts = pathlib.PurePosixPath(name).parts
        if not name.endswith(".cs") or parts[2] in ("Frames", "Support"):
            continue
        text = subprocess.run(["git", "-C", str(root), "show", f"{base}:{name}"], capture_output=True, text=True, check=True).stdout
        found |= {f"{pathlib.PurePosixPath(name).stem}.{m}" for m in methods(text)}
    return found


def every_test(root):
    found = set()
    for top in ("tests/Core", "tests/InEngine"):
        for src in (root / top).rglob("*.cs"):
            found |= {f"{src.stem}.{m}" for m in methods(src.read_text())}
    return found


def rows(path):
    text = path.read_text()
    result = {}
    for gone, covering in ROW.findall(text):
        if gone in ("Test", "Removed test"):
            continue
        result[gone] = re.findall(r"`(\w+\.\w+)`", covering)
    return result


def main(mode, root):
    root = pathlib.Path(root)
    name = "coverage-table.md" if mode == "coverage" else "repeats.md"
    table = rows(root / "changes/0021-test-speed" / name)
    existing = every_test(root)
    bad = []
    if mode == "coverage":
        gone = in_engine_base(root) - in_engine_now(root)
        for test in sorted(gone - set(table)):
            bad.append(f"{test} is gone from the in-engine tests and {name} does not list it")
    for test, covering in sorted(table.items()):
        if mode == "repeats" or test not in existing:
            if test in existing:
                bad.append(f"{test} is listed in {name} but still exists")
        if not covering:
            bad.append(f"{test}: no covering test named")
        for cover in covering:
            if cover not in existing:
                bad.append(f"{test}: the covering test {cover} does not exist")
    if bad:
        print(f"{mode} table failed:\n  " + "\n  ".join(bad))
        return 1
    print(f"{mode} table: {len(table)} rows, every removed test is listed and every covering test exists")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in ("coverage", "repeats"):
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1], sys.argv[2]))
