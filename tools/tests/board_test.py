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
if args[:2] == ["api", "graphql"] and kind == "plain" and os.environ.get("GH_TOKEN"):
    sys.exit("HTTP 401: Bad credentials")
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
elif args[:2] == ["api", "--paginate"] and "/pulls?" in args[2]:
    note("pr-list")
    pages = [[{"number": p["number"], "body": p.get("body"), "head": {"ref": p["headRefName"]}}] for p in state["prs"]]
    print("".join(json.dumps(page) for page in pages) or "[]")
elif args[:2] == ["api", "--paginate"] and "/issues?" in args[2]:
    note("issue-list")
    print(json.dumps([{"node_id": i["id"], "number": i["number"], "title": i["title"], "state": i["state"].lower(),
                       "milestone": {"title": i["milestone"]} if i.get("milestone") else None,
                       "labels": i.get("labels", [])} for i in state["issues"]]))
elif args[:2] == ["api", "--paginate"] and "/milestones?" in args[2]:
    note("milestone-list")
    print(json.dumps([{"title": t, "number": n} for n, t in enumerate(state["milestones"], start=1)]))
elif args[:3] == ["api", "-X", "PATCH"]:
    issue = [i for i in state["issues"] if i["number"] == int(args[3].rsplit("/", 1)[1])][0]
    issue["milestone"] = state["milestones"][int(args[args.index("-F") + 1].split("=")[1]) - 1]
    save(); note("set-milestone", number=issue["number"], milestone=issue["milestone"])
    print("{}")
elif "--milestone" in args:  # the real gh finds only open milestones by title
    sys.exit("could not add to milestone: not found")
elif args[:2] == ["api", "--paginate"] and "/labels?" in args[2]:
    print("".join(json.dumps([{"name": n}]) for n in state.get("labels", [])) or "[]")
elif args[:2] == ["issue", "create"]:
    number = max([i["number"] for i in state["issues"]] + [100]) + 1
    title = args[args.index("--title") + 1]
    labels = [{"name": args[args.index("--label") + 1]}] if "--label" in args else []
    state["issues"].append({"id": "I_%d" % number, "number": number, "title": title, "state": "OPEN", "labels": labels})
    save(); note("issue-create", title=title, labels=[l["name"] for l in labels])
    print("https://github.com/o/r/issues/%d" % number)
elif args[:2] == ["label", "create"]:
    state.setdefault("labels", []).append(args[2]); save(); note("label-create", name=args[2]); print("ok")
elif args[:2] == ["issue", "view"]:
    print(json.dumps([i for i in state["issues"] if i["number"] == int(args[2])][0]))
elif args[:2] == ["issue", "edit"]:
    issue = [i for i in state["issues"] if i["number"] == int(args[2])][0]
    issue["title"] = args[args.index("--title") + 1]
    if "--remove-label" in args:
        issue["labels"] = [l for l in issue.get("labels", []) if l["name"] != args[args.index("--remove-label") + 1]]
    save(); note("issue-edit", number=issue["number"], title=issue["title"])
elif args[:2] == ["issue", "close"]:
    [i for i in state["issues"] if i["number"] == int(args[2])][0]["state"] = "CLOSED"
    save()
    note("issue-close", number=int(args[2]))
else:
    sys.exit("fake gh: unexpected " + " ".join(args))
'''

FAKE_SECRET_TOOL = '''#!/bin/sh
[ "$1" = lookup ] && [ -s "$FAKE_STORED_FILE" ] && cat "$FAKE_STORED_FILE" && exit 0
[ "$1" = lookup ] && [ -n "$FAKE_TOKEN_STORED" ] && printf '%s' "$FAKE_TOKEN_STORED" && exit 0
exit 1
'''

# board_token.sh create: stores the good token, and leaves a line in the log.
FAKE_TOKEN_TOOL = '''#!/bin/sh
printf '%s' "$FAKE_TOKEN" > "$FAKE_STORED_FILE"
echo '{"what": "token-create", "token": "none"}' >> "$FAKE_LOG"
[ "$1" = create ]
'''


def toml(slug, status="open"):
    return f'number = "{slug[:4]}"\nslug = "{slug}"\ntitle = "Title of {slug[:4]}"\nstatus = "{status}"\n'


class BoardTest(unittest.TestCase):
    def setUp(self):
        self.tmp = pathlib.Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, self.tmp)
        self.bin = self.tmp / "bin"
        self.bin.mkdir()
        for name, text in (("gh", FAKE_GH), ("secret-tool", FAKE_SECRET_TOOL), ("token-tool", FAKE_TOKEN_TOOL)):
            (self.bin / name).write_text(text)
            (self.bin / name).chmod(0o755)
        self.repo = self.tmp / "repo"
        self.repo.mkdir()
        self.state_path = self.tmp / "state.json"
        self.log_path = self.tmp / "log.jsonl"
        self.log_path.write_text("")
        self.state = {"fields": [{"id": "F_stage", "name": "Stage", "options": [{"id": "opt-" + s, "name": s} for s in STAGES]}],
                      "items": [], "issues": [], "prs": [], "milestones": ["M2: Two", "M3: Three"]}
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

    def card(self, slug, number, stage=None, milestone="M3: Three", state="OPEN"):
        self.state["issues"].append({"id": f"I_{number}", "number": number, "title": f"{slug}: t", "state": state,
                                     "milestone": milestone})
        self.state["items"].append({"id": f"item-{number}", "number": number, "stage": stage})

    def run_board(self, *args, stored=TOKEN, answer=""):
        self.state_path.write_text(json.dumps(self.state))
        env = dict(os.environ, PATH=f"{self.bin}:{os.environ['PATH']}", BOARD_GH=str(self.bin / "gh"), BOARD_PLAIN_GH=str(self.bin / "gh"),
                   BOARD_ROOT=str(self.repo), BOARD_NO_FETCH="1", FAKE_STATE=str(self.state_path), FAKE_LOG=str(self.log_path),
                   FAKE_TOKEN=TOKEN, FAKE_TOKEN_STORED=stored,
                   BOARD_TOKEN_TOOL=str(self.bin / "token-tool"), FAKE_STORED_FILE=str(self.tmp / "stored"))
        done = subprocess.run([sys.executable, "-I", str(BOARD), *args], capture_output=True, text=True, env=env, input=answer)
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
        self.assertEqual([(e["number"], e["milestone"]) for e in self.log("set-milestone")],
                         [(101, "M3: Three"), (102, "M3: Three")])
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
            if entry["what"] in ("pr-list", "milestone-list", "issue-list", "issue-create", "issue-close", "issue-edit", "label-create"):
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

    def lone(self, number, title, label, state="OPEN"):
        self.state["issues"].append({"id": f"I_{number}", "number": number, "title": title, "state": state,
                                     "labels": [{"name": label}]})

    def test_chores_by_pr_state(self):
        self.lone(1, "chore with a pr", "chore")
        self.lone(2, "chore alone", "chore")
        self.lone(3, "chore finished", "chore", "CLOSED")
        self.state["prs"].append({"number": 50, "headRefName": "fix/x", "body": "Does it. Refs #1 only"})
        self.state["prs"].append({"number": 51, "headRefName": "fix/y", "body": "mentions #10 and #21 only"})
        self.publish()
        done = self.run_board("sync", "--write")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual({e["number"] for e in self.log("add")}, {1, 2, 3})
        self.assertEqual(self.stages(), {1: "PR", 2: "Building", 3: "Done"})

    def test_open_ideas_are_idea_and_never_missing_an_issue(self):
        self.lone(5, "a plain idea", "idea")
        self.lone(6, "a closed idea", "idea", "CLOSED")
        self.change("0001-a", ["intent.md"])
        self.card("0001-a", 1, "Intent")
        self.publish()
        done = self.run_board("sync", "--write", "--create")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual(self.log("issue-create"), [])
        self.assertEqual(self.stages(), {1: "Intent", 5: "Idea"})
        self.assertNotIn("a plain idea: no issue", done.stdout)

    def test_idea_opens_a_labelled_issue_and_makes_the_label_once(self):
        body = self.tmp / "body.md"
        body.write_text("A short public summary.\n")
        first = self.run_board("idea", "Faulty fan", "--body-file", str(body))
        self.assertEqual(first.returncode, 0, first.stderr)
        self.assertEqual(self.stages(), {})
        self.run_board("idea", "Second", "--body-file", str(body), "--write")
        self.assertEqual(len(self.log("label-create")), 1)
        created = self.log("issue-create")
        self.assertEqual([(e["title"], e["labels"]) for e in created], [("Faulty fan", ["idea"]), ("Second", ["idea"])])
        self.assertEqual(self.stages(), {102: "Idea"})
        self.assertTrue(all(e["token"] == "plain" for e in created))

    def test_idea_refuses_private_text(self):
        for text in ("see /home/someone/notes.md", "mail me at a.b@example.com", "path=/home/x"):
            body = self.tmp / "body.md"
            body.write_text(text)
            done = self.run_board("idea", "Fine title", "--body-file", str(body))
            self.assertEqual(done.returncode, 1, text)
            self.assertIn("public", done.stderr)
        body.write_text("Nothing private; /usr/home is a word, not a path")
        self.assertEqual(self.run_board("idea", "Email a@b.example in title", "--body-file", str(body)).returncode, 1)
        self.assertEqual(self.log("issue-create"), [])

    def test_link_retitles_and_drops_the_idea_label(self):
        self.lone(5, "A fan idea", "idea")
        done = self.run_board("link", "5", "0031-fan")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual([(e["number"], e["title"]) for e in self.log("issue-edit")], [(5, "0031-fan: A fan idea")])
        self.assertEqual(self.state["issues"][0]["labels"], [])
        self.change("0031-fan", ["intent.md"])
        self.publish()
        self.run_board("sync", "--write", "--create")
        self.assertEqual(self.log("issue-create"), [])
        self.assertEqual(self.stages(), {5: "Intent"})
        self.assertEqual(self.run_board("link", "5", "0031-fan").returncode, 1)  # no longer an idea

    def test_a_missing_or_wrong_milestone_is_set_and_a_right_one_left(self):
        for n, (slug, milestone, state) in enumerate(
                [("0001-a", None, "OPEN"), ("0002-a", "M2: Two", "CLOSED"), ("0003-a", "M3: Three", "OPEN")], start=1):
            self.change(slug)
            self.card(slug, n, "Intent", milestone, state)
        self.publish()
        done = self.run_board("sync", "--write")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual([(e["number"], e["milestone"]) for e in self.log("set-milestone")],
                         [(1, "M3: Three"), (2, "M3: Three")])
        self.run_board("sync", "--write")
        self.assertEqual(len(self.log("set-milestone")), 2)

    def test_an_unknown_milestone_is_reported_and_left(self):
        self.state["milestones"] = ["M30: Thirty"]
        self.change("0001-a")
        self.card("0001-a", 1, "Intent", "M2: Two")
        self.change("0002-a")
        self.publish()
        done = self.run_board("sync", "--write", "--create")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertIn("0001-a: no GitHub milestone for M3", done.stdout)
        self.assertEqual(self.log("set-milestone"), [])
        self.assertEqual(len(self.log("issue-create")), 1)

    def test_the_open_issue_of_a_done_change_is_closed_once(self):
        self.change("0001-a", ["intent.md"], "done")
        self.card("0001-a", 1, "Done")
        self.change("0002-a")
        self.card("0002-a", 2, "Intent")
        self.change("0003-a", ["intent.md"], "done")
        self.card("0003-a", 3, "Done", None, "CLOSED")
        self.publish()
        self.run_board("sync", "--write")
        self.run_board("sync", "--write")
        self.assertEqual([e["number"] for e in self.log("issue-close")], [1])
        self.assertEqual([e["number"] for e in self.log("set-milestone")], [3])
        self.assertEqual(self.state["issues"][2]["state"], "CLOSED")

    def test_the_dry_run_reports_milestones_and_closes_without_writing(self):
        self.change("0001-a", ["intent.md"], "done")
        self.card("0001-a", 1, "Done", None)
        self.publish()
        done = self.run_board("sync")
        self.assertIn("--write sets M3: Three", done.stdout)
        self.assertIn("--write closes it", done.stdout)
        self.assertEqual(self.log("set-milestone") + self.log("issue-close"), [])
        self.assertIn("write these 2 changes", self.run_board("doctor", answer="n\n").stdout)

    def doctor_state(self):
        self.change("0001-a", ["intent.md", "spec.md"])
        self.card("0001-a", 1, "Intent")
        self.publish()

    def test_doctor_with_nothing_to_do_says_so_and_writes_nothing(self):
        self.doctor_state()
        self.state["items"][0]["stage"] = "Spec"
        done = self.run_board("doctor")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertIn("board is up to date", done.stdout)
        self.assertEqual(self.log("update") + self.log("token-create") + self.log("create-field"), [])

    def test_doctor_asks_once_writes_on_yes_and_is_then_up_to_date(self):
        self.doctor_state()
        declined = self.run_board("doctor", answer="n\n")
        self.assertIn("write these 1 changes to the board?", declined.stdout)
        self.assertEqual(self.log("update"), [])
        done = self.run_board("doctor", answer="y\n")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual(self.stages(), {1: "Spec"})
        self.assertIn("board is up to date", self.run_board("doctor").stdout)
        self.assertEqual(len(self.log("update")), 1)
        self.assertEqual(self.run_board("doctor", "--yes").returncode, 0)  # --yes answers without a question
        no_input = self.run_board("doctor", answer="")
        self.assertEqual(no_input.returncode, 0)

    def test_doctor_stores_a_missing_token_and_creates_a_missing_field(self):
        self.doctor_state()
        self.state["fields"] = []
        done = self.run_board("doctor", "--yes", stored="")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual(len(self.log("token-create")), 1)
        self.assertEqual([e["options"] for e in self.log("create-field")], [STAGES])
        self.assertEqual(self.stages(), {1: "Spec"})
        self.assertNotIn(TOKEN, done.stdout + done.stderr)

    def test_doctor_offers_to_replace_a_token_that_fails(self):
        self.doctor_state()
        refused = self.run_board("doctor", stored="ghp_old", answer="n\n")
        self.assertEqual(refused.returncode, 1)
        self.assertIn("replace the token?", refused.stdout)
        self.assertEqual(self.log("token-create"), [])
        accepted = self.run_board("doctor", "--yes", stored="ghp_old")
        self.assertEqual(accepted.returncode, 0, accepted.stdout + accepted.stderr)
        self.assertEqual(len(self.log("token-create")), 1)

    def test_doctor_retitles_one_safe_match_and_lists_ambiguous_ones(self):
        self.change("0021-test-speed", ["intent.md"])
        self.change("0022-other", ["intent.md"])
        self.change("0023-third", ["intent.md"])
        self.state["issues"] += [
            {"id": "I_86", "number": 86, "title": "Title of 0021", "state": "OPEN"},  # same title as the change
            {"id": "I_87", "number": 87, "title": "change 0022 something", "state": "OPEN"},  # two candidates for 0022
            {"id": "I_88", "number": 88, "title": "0022 again", "state": "OPEN"},
            {"id": "I_89", "number": 89, "title": "unrelated", "state": "OPEN"}]
        self.publish()
        done = self.run_board("doctor", "--yes")
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertEqual([(e["number"], e["title"]) for e in self.log("issue-edit")], [(86, "0021-test-speed: Title of 0021")])
        self.assertIn("0022-other: could be #87, #88", done.stdout)
        # 0022 has two possible old issues, so no new one is opened for it; 0023 has none, so it is.
        self.assertEqual([e["title"] for e in self.log("issue-create")], ["0023-third: Title of 0023"])
        titles = {i["number"]: i["title"] for i in self.state["issues"]}
        self.assertEqual(titles[87], "change 0022 something")
        self.assertEqual(titles[89], "unrelated")
        # what is held back does not count as work, so the next run is up to date
        self.assertIn("board is up to date", self.run_board("doctor", "--yes").stdout)

    def test_the_board_script_is_executable(self):
        self.assertTrue(os.access(BOARD, os.X_OK))


if __name__ == "__main__":
    unittest.main()
