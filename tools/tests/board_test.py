"""Tests for tools/board.py: the Stage rules, the writes, the token handling and setup, with a fake gh and a fake
secret-tool on PATH and a throwaway git repo for origin/main. Offline.

Usage: python3 tools/tests/board_test.py
"""
import json
import os
import pathlib
import shutil
import subprocess
import sys
import tempfile
import unittest

BOARD = pathlib.Path(__file__).resolve().parents[1] / "board.py"
TOKEN = "ghp_SECRETTOKENVALUE0123456789"
STAGES = ["Idea", "Intent", "Spec", "Plan", "Building", "PR", "Done"]

FAKE_GH = r'''#!/usr/bin/env python3
import json, os, re, sys
state_path = os.environ["FAKE_STATE"]
state = json.load(open(state_path))
args = sys.argv[1:]
kind = "board" if os.environ.get("GH_TOKEN") == os.environ["FAKE_TOKEN"] else "plain"
log = open(os.environ["FAKE_LOG"], "a")
def note(what, **more):
    log.write(json.dumps({"what": what, "token": kind, **more}) + "\n")
def save():
    json.dump(state, open(state_path, "w"))
if args[:2] == ["api", "graphql"]:
    query = args[3].split("=", 1)[1]
    if "createProjectV2Field" in query:
        names = re.findall(r'\{name: "([^"]*)", color', query)
        state["fields"].append({"id": "F_stage", "name": "Stage", "options": [{"id": "opt-" + n, "name": n} for n in names]})
        save(); note("create-field", options=names)
        print(json.dumps({"data": {}}))
    elif "updateProjectV2ItemFieldValue" in query:
        item = re.search(r'itemId: "([^"]*)"', query).group(1)
        option = re.search(r'singleSelectOptionId: "([^"]*)"', query).group(1)
        for card in state["items"]:
            if card["id"] == item:
                card["stage"] = option[4:]
        save(); note("update", item=item, stage=option[4:])
        print(json.dumps({"data": {}}))
    elif "addProjectV2ItemById" in query:
        content = re.search(r'contentId: "([^"]*)"', query).group(1)
        number = [i for i in state["issues"] if i["id"] == content][0]["number"]
        new = {"id": "item-%d" % number, "number": number, "stage": None}
        state["items"].append(new)
        save(); note("add", number=number)
        print(json.dumps({"data": {"addProjectV2ItemById": {"item": {"id": new["id"]}}}}))
    elif "items(first" in query:
        nodes = [{"id": c["id"], "content": {"number": c["number"]},
                  "fieldValueByName": {"name": c["stage"]} if c["stage"] else None} for c in state["items"]]
        print(json.dumps({"data": {"user": {"projectV2": {"items": {"pageInfo": {"hasNextPage": False, "endCursor": None}, "nodes": nodes}}}}}))
    else:
        nodes = [{"id": "F_title", "name": "Title"}] + state["fields"]
        print(json.dumps({"data": {"user": {"projectV2": {"id": "P_1", "title": "Board", "fields": {"nodes": nodes}}}}}))
elif args[:2] == ["pr", "list"]:
    note("pr-list"); print(json.dumps(state["prs"]))
elif args[:2] == ["issue", "list"]:
    note("issue-list"); print(json.dumps(state["issues"]))
elif args[:2] == ["issue", "create"]:
    number = max([i["number"] for i in state["issues"]] + [100]) + 1
    title = args[args.index("--title") + 1]
    state["issues"].append({"id": "I_%d" % number, "number": number, "title": title, "state": "OPEN"})
    save(); note("issue-create", title=title, milestone=args[args.index("--milestone") + 1] if "--milestone" in args else None)
    print("https://github.com/o/r/issues/%d" % number)
elif args[:2] == ["issue", "close"]:
    note("issue-close", number=int(args[2]))
else:
    sys.exit("fake gh: unexpected " + " ".join(args))
'''

FAKE_SECRET_TOOL = '''#!/bin/sh
[ "$1" = lookup ] && [ -n "$FAKE_TOKEN_STORED" ] && printf '%s' "$FAKE_TOKEN_STORED" && exit 0
exit 1
'''


def toml(slug, status="open"):
    return f'number = "{slug[:4]}"\nslug = "{slug}"\ntitle = "Title of {slug[:4]}"\nstatus = "{status}"\n'


class BoardTest(unittest.TestCase):
    def setUp(self):
        self.tmp = pathlib.Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, self.tmp)
        self.bin = self.tmp / "bin"
        self.bin.mkdir()
        for name, text in (("gh", FAKE_GH), ("secret-tool", FAKE_SECRET_TOOL)):
            (self.bin / name).write_text(text)
            (self.bin / name).chmod(0o755)
        self.repo = self.tmp / "repo"
        self.repo.mkdir()
        self.state_path = self.tmp / "state.json"
        self.log_path = self.tmp / "log.jsonl"
        self.log_path.write_text("")
        self.state = {"fields": [{"id": "F_stage", "name": "Stage", "options": [{"id": "opt-" + s, "name": s} for s in STAGES]}],
                      "items": [], "issues": [], "prs": []}
        self.git("init", "-q", "-b", "main")

    def git(self, *args):
        subprocess.run(["git", "-C", str(self.repo), "-c", "user.name=t", "-c", "user.email=t@example.invalid",
                        "-c", "commit.gpgsign=false", "-c", "core.hooksPath=/dev/null", *args], check=True, capture_output=True)

    def change(self, slug, files=("intent.md",), status="open"):
        folder = self.repo / "changes" / slug
        folder.mkdir(parents=True, exist_ok=True)
        (folder / "change.toml").write_text(toml(slug, status))
        for name in files:
            (folder / name).write_text("Milestone: M3\n" if name == "intent.md" else "x\n")

    def publish(self):
        """Commit what is in the repo and call it origin/main."""
        self.git("add", "-A")
        self.git("commit", "-q", "-m", "x", "--allow-empty")
        self.git("update-ref", "refs/remotes/origin/main", "HEAD")

    def card(self, slug, number, stage=None):
        self.state["issues"].append({"id": f"I_{number}", "number": number, "title": f"{slug}: t", "state": "OPEN"})
        self.state["items"].append({"id": f"item-{number}", "number": number, "stage": stage})

    def run_board(self, *args, stored=TOKEN):
        self.state_path.write_text(json.dumps(self.state))
        env = dict(os.environ, PATH=f"{self.bin}:{os.environ['PATH']}", BOARD_GH=str(self.bin / "gh"), BOARD_PLAIN_GH=str(self.bin / "gh"),
                   BOARD_ROOT=str(self.repo), BOARD_NO_FETCH="1", FAKE_STATE=str(self.state_path), FAKE_LOG=str(self.log_path),
                   FAKE_TOKEN=TOKEN, FAKE_TOKEN_STORED=stored)
        done = subprocess.run([sys.executable, "-I", str(BOARD), *args], capture_output=True, text=True, env=env)
        self.state = json.loads(self.state_path.read_text())
        return done

    def log(self, what=None):
        entries = [json.loads(line) for line in self.log_path.read_text().splitlines()]
        return [e for e in entries if what is None or e["what"] == what]

    def stages(self):
        return {c["number"]: c["stage"] for c in self.state["items"]}

    def test_each_stage_rule(self):
        cases = [  # slug, files, status, open PR branch, wanted Stage
            ("0001-a", ["intent.md"], "open", None, "Intent"),
            ("0002-a", ["intent.md", "spec.md"], "open", None, "Spec"),
            ("0003-a", ["intent.md", "spec.md", "plan.md"], "open", None, "Plan"),
            ("0004-a", ["intent.md", "spec.md", "plan.md", "build.md"], "open", None, "Building"),
            ("0005-a", ["intent.md", "plan.md"], "done", None, "Done"),
            ("0006-a", ["intent.md"], "open", "spec/0006-a", "Spec"),
            ("0007-a", ["intent.md", "spec.md"], "open", "plan/0007-a", "Plan"),
            ("0008-a", ["intent.md", "plan.md"], "open", "build/0008-a", "PR"),
            ("0009-a", ["intent.md", "plan.md", "build.md"], "open", "build/0009-a", "PR"),
            ("0010-a", ["intent.md", "spec.md", "plan.md"], "open", "intent/0010-a", "Plan"),
            ("0011-a", ["intent.md", "plan.md"], "done", "build/0011-a", "Done"),
        ]
        for n, (slug, files, status, branch, _) in enumerate(cases, start=1):
            self.change(slug, files, status)
            self.card(slug, n)
            if branch:
                self.state["prs"].append({"number": 900 + n, "headRefName": branch})
        self.publish()
        done = self.run_board("sync", "--write")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual(self.stages(), {n: c[4] for n, c in enumerate(cases, start=1)})

    def test_a_stage_it_cannot_place_is_printed_and_left_alone(self):
        self.change("0020-odd", ["notes.md"])
        self.card("0020-odd", 1, "Spec")
        self.change("0021-odd", ["intent.md"], "paused")
        self.card("0021-odd", 2, "Plan")
        self.state["prs"].append({"number": 5, "headRefName": "build/9999-nothing"})
        self.publish()
        done = self.run_board("sync", "--write")
        self.assertIn("0020-odd: cannot place", done.stdout)
        self.assertIn("0021-odd: cannot place", done.stdout)
        self.assertIn("9999-nothing", done.stdout)
        self.assertEqual(self.stages(), {1: "Spec", 2: "Plan"})
        self.assertEqual(self.log("update"), [])

    def test_one_update_per_changed_card_and_none_when_equal(self):
        self.change("0001-a", ["intent.md"])
        self.card("0001-a", 1, "Intent")
        self.change("0002-a", ["intent.md", "spec.md"])
        self.card("0002-a", 2, "Intent")
        self.change("0003-a", ["intent.md", "spec.md"])
        self.card("0003-a", 3)
        self.publish()
        self.run_board("sync", "--write")
        self.assertEqual([(e["item"], e["stage"]) for e in self.log("update")], [("item-2", "Spec"), ("item-3", "Spec")])
        before = len(self.log())
        done = self.run_board("sync", "--write")
        self.assertEqual(len(self.log("update")), 2)
        self.assertIn("0 card(s) updated", done.stdout)
        self.assertEqual(len(self.log("update")) + len(self.log("add")) + len(self.log("create-field")), 2)
        self.assertGreater(len(self.log()), before)  # it still read

    def test_without_write_nothing_changes(self):
        self.change("0001-a", ["intent.md", "spec.md"])
        self.card("0001-a", 1, "Intent")
        self.publish()
        done = self.run_board("sync")
        self.assertIn("--write", done.stdout)
        self.assertEqual(self.stages(), {1: "Intent"})
        self.assertEqual(self.log("update"), [])

    def test_a_card_missing_from_the_board_is_added(self):
        self.change("0001-a", ["intent.md"])
        self.state["issues"].append({"id": "I_7", "number": 7, "title": "0001-a: t", "state": "OPEN"})
        self.publish()
        self.run_board("sync", "--write")
        self.assertEqual(self.stages(), {7: "Intent"})

    def test_create_opens_only_the_missing_issues(self):
        self.change("0001-a", ["intent.md"])
        self.card("0001-a", 1, "Intent")
        self.change("0002-a", ["intent.md", "spec.md"])
        self.change("0003-a", ["intent.md", "plan.md"], "done")
        self.publish()
        plain = self.run_board("sync", "--write")
        self.assertIn("no issue yet", plain.stdout)
        self.assertEqual(self.log("issue-create"), [])
        done = self.run_board("sync", "--write", "--create")
        self.assertEqual(done.returncode, 0, done.stderr)
        created = self.log("issue-create")
        self.assertEqual([e["title"] for e in created], ["0002-a: Title of 0002", "0003-a: Title of 0003"])
        self.assertEqual({e["milestone"] for e in created}, {"M3"})
        self.assertTrue(all(e["token"] == "plain" for e in created))
        self.assertEqual([e["number"] for e in self.log("issue-close")], [102])
        self.assertEqual(self.stages(), {1: "Intent", 101: "Spec", 102: "Done"})
        self.run_board("sync", "--write", "--create")
        self.assertEqual(len(self.log("issue-create")), 2)

    def test_the_token_only_goes_to_board_calls_and_is_never_shown_or_written(self):
        self.change("0001-a", ["intent.md", "spec.md"])
        self.card("0001-a", 1, "Intent")
        self.publish()
        outputs = [self.run_board("sync", "--write"), self.run_board("check"), self.run_board("sync", "--write", stored="")]
        for done in outputs:
            self.assertNotIn(TOKEN, done.stdout + done.stderr)
        for entry in self.log():
            if entry["what"] in ("pr-list", "issue-list", "issue-create", "issue-close"):
                self.assertEqual(entry["token"], "plain", entry)
            else:
                self.assertEqual(entry["token"], "board", entry)
        for path in self.tmp.rglob("*"):
            if path.is_file() and ".git" not in path.parts:
                self.assertNotIn(TOKEN, path.read_text(errors="ignore"), path)

    def test_no_stored_token_stops_with_a_hint(self):
        self.change("0001-a")
        self.publish()
        done = self.run_board("sync", "--write", stored="")
        self.assertEqual(done.returncode, 1)
        self.assertIn("board_token.sh create", done.stderr)
        self.assertEqual(self.log("update"), [])

    def test_setup_creates_stage_with_seven_options_and_is_idempotent(self):
        self.state["fields"] = []
        first = self.run_board("setup")
        self.assertEqual(first.returncode, 0, first.stderr)
        self.assertEqual([e["options"] for e in self.log("create-field")], [STAGES])
        self.assertEqual(self.run_board("check").returncode, 0)
        again = self.run_board("setup")
        self.assertIn("nothing to do", again.stdout)
        self.assertEqual(len(self.log("create-field")), 1)

    def test_check_reports_a_missing_or_wrong_field(self):
        self.state["fields"] = []
        self.assertEqual(self.run_board("check").returncode, 1)
        self.state["fields"] = [{"id": "F", "name": "Stage", "options": [{"id": "opt-Idea", "name": "Idea"}]}]
        self.assertEqual(self.run_board("check").returncode, 1)
        done = self.run_board("setup")
        self.assertEqual(done.returncode, 1)
        self.assertEqual(self.log("create-field"), [])


if __name__ == "__main__":
    unittest.main()
