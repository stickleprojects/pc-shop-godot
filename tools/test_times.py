#!/usr/bin/env python3
"""Reads a GdUnit4Net TRX results file: the total of the test times, the slowest tests, and a limit (0021-test-speed, R8).

Prints the total and the 15 slowest tests. With a limit key it also fails when the total is over the limit in force
in tests/time_limits.json (read through tools/time_limits.py), showing the time and the limit. A missing or unreadable
file, an empty one, or an unknown key fails too, so a run that wrote no results never passes here.

The total is the sum of the tests' own durations, the same on every machine; the run's wall time is shown beside it.

Several results files (one per test project) are added together, and the limit covers their total. Each
must hold results, unless --filtered is given (a filtered run may match tests in only some projects).

Usage: tools/test_times.py [--filtered] <results.trx>... [<limit-key>] [--file <limits.json>]
Exit: 0 inside the limit (or no limit asked); 1 over it; 2 cannot read the results or the limit.
"""

import re
import sys
import xml.etree.ElementTree as ElementTree
from datetime import datetime
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import time_limits  # noqa: E402  (the one reader of the limits)

TRX_NAMESPACE = {"trx": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
SLOWEST_SHOWN = 15
EXIT_OK = 0
EXIT_OVER = 1
EXIT_UNREADABLE = 2
USAGE = "usage: tools/test_times.py [--filtered] <results.trx>... [<limit-key>] [--file <limits.json>]"

DURATION = re.compile(r"^(\d+):(\d+):(\d+(?:\.\d+)?)$")


def seconds_of(duration):
    """'00:01:02.5000000' as seconds."""
    match = DURATION.match(duration or "")
    if not match:
        return 0.0
    hours, minutes, seconds = match.groups()
    return int(hours) * 3600 + int(minutes) * 60 + float(seconds)


def parse_stamp(text):
    """A TRX timestamp as a datetime, with the fraction cut to microseconds."""
    return datetime.fromisoformat(re.sub(r"(\.\d{6})\d+", r"\1", text))


def read_results(trx_path):
    """(tests, wall): the (name, seconds) of each result, and the run's wall seconds or None."""
    root = ElementTree.parse(trx_path).getroot()
    results = root.findall(".//trx:UnitTestResult", TRX_NAMESPACE)
    if not results:
        raise ValueError("it holds no test results")
    tests = [(r.get("testName", "?"), seconds_of(r.get("duration"))) for r in results]
    wall = None
    times = root.find("trx:Times", TRX_NAMESPACE)
    if times is not None and times.get("start") and times.get("finish"):
        try:
            wall = (parse_stamp(times.get("finish")) - parse_stamp(times.get("start"))).total_seconds()
        except ValueError:
            wall = None
    return tests, wall


def main(argv):
    args = argv[1:]
    filtered = "--filtered" in args
    args = [arg for arg in args if arg != "--filtered"]
    limits_file = time_limits.DEFAULT_FILE
    if "--file" in args:
        at = args.index("--file")
        if at + 1 >= len(args):
            print(USAGE, file=sys.stderr)
            return EXIT_UNREADABLE
        limits_file = Path(args[at + 1])
        del args[at:at + 2]
    paths = [arg for arg in args if arg.endswith(".trx")]
    keys = [arg for arg in args if not arg.endswith(".trx")]
    if not paths or len(keys) > 1:
        print(USAGE, file=sys.stderr)
        return EXIT_UNREADABLE
    key = keys[0] if keys else None
    tests, walls, read = [], [], []
    for trx_path in paths:
        try:
            found, wall = read_results(trx_path)
        except (OSError, ElementTree.ParseError, ValueError) as error:
            if filtered:
                print(f"test_times: skipped {trx_path} (filtered run): {error}", file=sys.stderr)
                continue
            print(f"test_times: cannot read test results from {trx_path}: {error}", file=sys.stderr)
            return EXIT_UNREADABLE
        tests += found
        walls.append(wall)
        read.append(trx_path)
    if not read:
        print(f"test_times: cannot read test results from any of {', '.join(paths)}", file=sys.stderr)
        return EXIT_UNREADABLE
    wall = None if None in walls else sum(walls)
    limit = None
    if key is not None:
        try:
            entry = time_limits.in_force(time_limits.load(limits_file), key)
            limit = float(entry["limit_seconds"])
        except (OSError, ValueError, KeyError, TypeError) as error:
            print(f"test_times: no usable limit {key} in {limits_file}: {error!r}", file=sys.stderr)
            return EXIT_UNREADABLE
    total = sum(seconds for _, seconds in tests)
    wall_text = f", run wall time {wall:.1f} s" if wall is not None else ""
    print(f"test_times: {len(tests)} tests, total {total:.1f} s{wall_text} ({', '.join(read)})")
    print(f"test_times: the {min(SLOWEST_SHOWN, len(tests))} slowest tests:")
    for name, seconds in sorted(tests, key=lambda test: -test[1])[:SLOWEST_SHOWN]:
        print(f"  {seconds:8.2f} s  {name}")
    if limit is None:
        return EXIT_OK
    if total > limit:
        print(f"test_times: FAILED: total {total:.1f} s is over the limit {limit:g} s ({key}, from {limits_file})", file=sys.stderr)
        return EXIT_OVER
    print(f"test_times: total {total:.1f} s is inside the limit {limit:g} s ({key})")
    return EXIT_OK


if __name__ == "__main__":
    sys.exit(main(sys.argv))
