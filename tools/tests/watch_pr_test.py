"""Tests for tools/watch_pr.py: each thing the watch stops on, with a fake gh on PATH. Offline.

Usage: python3 tools/tests/watch_pr_test.py
"""
import copy
import datetime
import importlib.util
import json
import os
import pathlib
import subprocess
import sys
import tempfile
import unittest

SCRIPT = pathlib.Path(__file__).resolve().parents[1] / "watch_pr.py"
sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("watch_pr", SCRIPT)
watch_pr = importlib.util.module_from_spec(spec)
spec.loader.exec_module(watch_pr)

EARLY, LATE = "2026-12-15T01:00:00Z", "2026-12-15T02:00:00Z"


def run(name, conclusion, when=EARLY):
    status = "COMPLETED" if conclusion else "IN_PROGRESS"
    return {"__typename": "CheckRun", "name": name, "status": status, "conclusion": conclusion, "startedAt": when}


def said(login, when=LATE, body="text"):
    return {"author": {"login": login}, "updatedAt": when, "body": body}


def thread(login="github-actions", resolved=False, when=EARLY):
    return {"id": "T1", "isResolved": resolved, "path": "a.cs", "comments": {"nodes": [said(login, when)]}}


def pull(checks=None, comments=(), reviews=(), threads=(), **fields):
    """A PR whose checks are still running, with nothing needing attention."""
    nodes = [run("check", None), run("review", None)] if checks is None else checks
    pr = {
        "state": "OPEN", "headRefOid": "aaaaaaaa11", "reviewDecision": "REVIEW_REQUIRED", "mergeStateStatus": "BLOCKED",
        "comments": {"nodes": list(comments)}, "reviews": {"nodes": list(reviews)}, "reviewThreads": {"nodes": list(threads)},
        "commits": {"nodes": [{"commit": {"statusCheckRollup": {"contexts": {"nodes": nodes}}}}]},
    }
    pr.update(fields)
    return pr


GREEN = [run("check", "SUCCESS"), run("review", "SUCCESS")]


class WatchTest(unittest.TestCase):
    def watch(self, *answers, args=()):
        """Runs the script against a fake gh that gives each answer in turn, then repeats the last one."""
        with tempfile.TemporaryDirectory() as folder:
            home = pathlib.Path(folder)
            for index, answer in enumerate(answers):
                text = "not json" if answer is None else json.dumps({"data": {"repository": {"pullRequest": answer}}})
                (home / f"{index}.json").write_text(text)
            gh = home / "gh"
            gh.write_text(
                f'#!/bin/sh\nn=$(cat "{home}/n" 2>/dev/null || echo 0)\ncat "{home}/$n.json"\n'
                f'[ "$n" -ge {len(answers) - 1} ] || echo $((n + 1)) >"{home}/n"\n')
            gh.chmod(0o755)
            env = {**os.environ, "PATH": f"{folder}:{os.environ['PATH']}", "WATCH_PR_POLL_SECONDS": "0.01"}
            deadline = (datetime.datetime.now() + datetime.timedelta(minutes=5)).strftime("%H:%M")
            done = subprocess.run([sys.executable, str(SCRIPT), "7", deadline, *args], env=env, capture_output=True, text=True, timeout=30)
            return done.returncode, done.stdout

    def assert_stops(self, expected, *answers, args=()):
        code, out = self.watch(*answers, args=args)
        self.assertEqual(code, 0, out)
        self.assertIn(expected, out.splitlines()[-1])

    def test_stops_on_each_change(self):
        summary = "## Review\n<!-- review-findings: important=1 nit=2 -->"
        cases = {
            "MERGED": pull(state="MERGED"),
            "new head bbbbbbbb (was aaaaaaaa)": pull(headRefOid="bbbbbbbb22"),
            "newly failing: audio": pull([run("check", None), run("audio", "FAILURE")]),
            "newly failing: check": pull([run("check", "CANCELLED")]),
            "every check passes": pull(GREEN),
            "now behind main": pull(mergeStateStatus="BEHIND"),
            "now conflicts with main": pull(mergeStateStatus="DIRTY"),
            "Claude review: important=1 nit=2": pull(comments=[said("github-actions", body=summary)]),
            "new open thread: a.cs": pull(threads=[thread()]),
            "REVIEW_REQUIRED -> APPROVED": pull(reviewDecision="APPROVED"),
            "stickleprojects posted": pull(comments=[said("stickleprojects")]),
        }
        for expected, after in cases.items():
            with self.subTest(expected):
                self.assert_stops(expected, pull(), pull(), after)

    def test_stops_on_the_persons_review_and_thread_reply(self):
        self.assert_stops("stickleprojects posted", pull(), pull(reviews=[said("stickleprojects")]))
        answered = [thread("stickleprojects", when=LATE)]
        self.assert_stops("stickleprojects posted", pull(threads=[thread()]), pull(threads=answered), args=["--known"])

    def test_stops_on_an_edited_review_summary(self):
        before = said("github-actions", EARLY, "<!-- review-findings: important=1 nit=0 -->")
        after = said("github-actions", LATE, "<!-- review-findings: important=0 nit=0 -->")
        self.assert_stops("important=0 nit=0", pull(comments=[before]), pull(comments=[after]))

    def test_stops_on_a_reopened_thread(self):
        self.assert_stops("new open thread", pull(threads=[thread(resolved=True)]), pull(threads=[thread()]))

    def test_stops_when_a_rerun_fails_again(self):
        failed, rerun = pull([run("audio", "FAILURE")]), pull([run("audio", "FAILURE"), run("audio", None, LATE)])
        again = pull([run("audio", "FAILURE"), run("audio", "FAILURE", LATE)])
        self.assert_stops("newly failing: audio", failed, rerun, again, args=["--known"])

    def test_says_at_once_what_already_needs_attention(self):
        cases = {
            "already: failing: audio": pull([run("audio", "FAILURE")]),
            "already: behind main": pull(mergeStateStatus="BEHIND"),
            "already: 1 open thread(s): a.cs": pull(threads=[thread()]),
            "already: changes requested": pull(reviewDecision="CHANGES_REQUESTED"),
            "already: every check passes": pull(GREEN),
            "already: MERGED": pull(state="MERGED"),
        }
        for expected, pr in cases.items():
            with self.subTest(expected):
                self.assert_stops(expected, pr)

    def test_known_ignores_the_start_but_not_a_merged_pr(self):
        behind = pull(GREEN, threads=[thread()], mergeStateStatus="BEHIND")
        merged = copy.deepcopy(behind)
        merged["state"] = "MERGED"
        self.assert_stops("#7 MERGED", behind, behind, merged, args=["--known"])
        self.assert_stops("already: MERGED", merged, args=["--known"])

    def test_not_green_while_expected_checks_are_missing_or_running(self):
        for checks in ([run("pr-title", "SUCCESS")], [run("check", "SUCCESS"), run("review", None)], []):
            with self.subTest(checks):
                self.assertFalse(watch_pr.summarise(pull(checks))["green"])

    def test_a_skipped_run_does_not_hide_a_failure(self):
        now = watch_pr.summarise(pull([run("check", "FAILURE"), run("check", "SKIPPED", LATE)]))
        self.assertEqual(now["failing"], {"check"})

    def test_a_failing_commit_status_counts(self):
        status = {"__typename": "StatusContext", "context": "claude-review", "state": "FAILURE", "createdAt": EARLY}
        self.assertEqual(watch_pr.summarise(pull([status]))["failing"], {"claude-review"})

    def test_unknown_merge_state_is_not_a_change(self):
        behind = pull(mergeStateStatus="BEHIND")
        self.assert_stops("#7 MERGED", behind, pull(mergeStateStatus="UNKNOWN"), behind, pull(state="MERGED"), args=["--known"])

    def test_survives_a_gap_but_says_when_github_stops_answering(self):
        self.assert_stops("#7 MERGED", pull(), None, None, pull(state="MERGED"))
        code, out = self.watch(pull(), None)
        self.assertEqual(code, 4)
        self.assertIn("did not answer", out)

    def test_deadline(self):
        now = datetime.datetime(2026, 12, 15, 23, 50)
        self.assertEqual(watch_pr.deadline_at("00:30", now), datetime.datetime(2026, 12, 16, 0, 30))
        for bad in ("23:49", "later"):
            with self.subTest(bad), self.assertRaises(ValueError):
                watch_pr.deadline_at(bad, now)


if __name__ == "__main__":
    unittest.main()
