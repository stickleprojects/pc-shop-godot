#!/usr/bin/env python3
"""The one reader of the test time limits (0021-test-speed, R15).

tests/time_limits.json holds, for each limit (make_test, make_test_job, engine_speed), a list of entries
{date, limit_seconds, measured_seconds, reason}. The last entry is the limit in force: a change adds an entry,
and the earlier reasons stay. Limits are read from that file and written nowhere else.

Usage:
  tools/time_limits.py check [file]         fail when an entry lacks a date, a limit, a measured time or a reason
  tools/time_limits.py get <key> [file]     print the limit in force, in seconds
Exit: 0 ok; 1 the file breaks a rule; 2 it cannot be read, or the key is unknown.
"""

import json
import sys
from pathlib import Path

DEFAULT_FILE = Path(__file__).resolve().parent.parent / "tests" / "time_limits.json"
FIELDS = ("date", "limit_seconds", "measured_seconds", "reason")
NUMBER_FIELDS = ("limit_seconds", "measured_seconds")

EXIT_OK = 0
EXIT_BAD_ENTRY = 1
EXIT_UNREADABLE = 2


def load(path=DEFAULT_FILE):
    """The limits as a dict of key to entry list. Raises OSError or ValueError when unreadable."""
    with open(path, encoding="utf-8") as handle:
        data = json.load(handle)
    if not isinstance(data, dict) or not data:
        raise ValueError("it holds no limits")
    return data


def problems(data):
    """Every rule the file breaks, as readable lines."""
    found = []
    for key, entries in data.items():
        if not isinstance(entries, list) or not entries:
            found.append(f"{key}: no entries")
            continue
        for index, entry in enumerate(entries):
            where = f"{key}[{index}]"
            for field in FIELDS:
                value = entry.get(field) if isinstance(entry, dict) else None
                if value is None or (isinstance(value, str) and not value.strip()):
                    found.append(f"{where}: no {field}")
            for field in NUMBER_FIELDS:
                value = entry.get(field) if isinstance(entry, dict) else None
                if value is not None and (isinstance(value, bool) or not isinstance(value, (int, float)) or value <= 0):
                    found.append(f"{where}: {field} is not a positive number")
    return found


def in_force(data, key):
    """The last entry of a limit: the one in force."""
    if key not in data or not data[key]:
        raise KeyError(key)
    return data[key][-1]


def main(argv):
    if len(argv) < 2 or argv[1] not in ("check", "get"):
        print("usage: tools/time_limits.py check [file] | get <key> [file]", file=sys.stderr)
        return EXIT_UNREADABLE
    command = argv[1]
    rest = argv[2:]
    key = None
    if command == "get":
        if not rest:
            print("usage: tools/time_limits.py get <key> [file]", file=sys.stderr)
            return EXIT_UNREADABLE
        key, rest = rest[0], rest[1:]
    path = Path(rest[0]) if rest else DEFAULT_FILE
    try:
        data = load(path)
    except (OSError, ValueError) as error:
        print(f"time_limits: cannot read {path}: {error}", file=sys.stderr)
        return EXIT_UNREADABLE
    if command == "check":
        found = problems(data)
        if found:
            print(f"time_limits: {path} breaks its rules:", file=sys.stderr)
            for line in found:
                print(f"  {line}", file=sys.stderr)
            return EXIT_BAD_ENTRY
        print(f"time_limits: {len(data)} limit(s) ok ({path})")
        return EXIT_OK
    try:
        print(in_force(data, key)["limit_seconds"])
    except KeyError:
        print(f"time_limits: no limit named {key} in {path}", file=sys.stderr)
        return EXIT_UNREADABLE
    return EXIT_OK


if __name__ == "__main__":
    sys.exit(main(sys.argv))
