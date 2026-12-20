#!/usr/bin/env python3
"""Fails an in-engine test run that left orphan nodes (0009-test-orphan-nodes).

GdUnit4 counts the orphan nodes each test leaves behind (nodes alive but out of the tree, such as a
scene a scene runner loaded and never freed) and reports them only as a warning in the test's
output. This reads the TRX results file the run wrote and fails, naming each test and its count,
when any test has such a report. A missing or unreadable file fails too, so a run that wrote no
results never passes here.

Several files are checked together (one per test project). Each must hold results, unless --filtered
is given (a filtered run may match tests in only some projects): then one of them must.

Usage: tools/orphan_check.py [--filtered] <results.trx>...
Exit: 0 no test left orphan nodes; 1 at least one did; 2 a file is missing, unreadable or holds no results.
"""

import re
import sys
import xml.etree.ElementTree as ElementTree

TRX_NAMESPACE = {"trx": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}

# GdUnit4's wording, in every stage it checks: "Detected <161> orphan nodes during test execution!"
ORPHAN_REPORT = re.compile(r"Detected <(\d+)> orphan nodes during ([^!]+)!")

EXIT_CLEAN = 0
EXIT_ORPHANS = 1
EXIT_NO_RESULTS = 2


def orphan_reports(trx_path):
    """Each test that reported orphan nodes, as (test name, the largest count, the stage it was seen in)."""
    root = ElementTree.parse(trx_path).getroot()
    results = root.findall(".//trx:UnitTestResult", TRX_NAMESPACE)
    if not results:
        raise ValueError("it holds no test results")
    found = []
    for result in results:
        output = result.find("trx:Output", TRX_NAMESPACE)
        text = "".join(output.itertext()) if output is not None else ""
        reports = [(int(count), stage) for count, stage in ORPHAN_REPORT.findall(text)]
        if reports:
            count, stage = max(reports)
            found.append((result.get("testName", "?"), count, stage))
    return found


def main(argv):
    args = argv[1:]
    filtered = "--filtered" in args
    paths = [arg for arg in args if arg != "--filtered"]
    if not paths:
        print("usage: tools/orphan_check.py [--filtered] <results.trx>...", file=sys.stderr)
        return EXIT_NO_RESULTS
    found = []
    read = []
    for trx_path in paths:
        try:
            found += orphan_reports(trx_path)
            read.append(trx_path)
        except (OSError, ElementTree.ParseError, ValueError) as error:
            if not filtered:
                print(f"orphan_check: cannot read test results from {trx_path}: {error}", file=sys.stderr)
                return EXIT_NO_RESULTS
            print(f"orphan_check: skipped {trx_path} (filtered run): {error}", file=sys.stderr)
    if not read:
        print(f"orphan_check: cannot read test results from any of {', '.join(paths)}", file=sys.stderr)
        return EXIT_NO_RESULTS
    if not found:
        print(f"orphan_check: no test left orphan nodes ({', '.join(read)})")
        return EXIT_CLEAN
    print(f"orphan_check: {len(found)} test(s) left orphan nodes ({', '.join(read)}):", file=sys.stderr)
    for name, count, stage in sorted(found):
        print(f"  {name}: {count} orphan nodes during {stage}", file=sys.stderr)
    return EXIT_ORPHANS


if __name__ == "__main__":
    sys.exit(main(sys.argv))
