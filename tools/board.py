#!/usr/bin/env python3
"""The progress board (GitHub Project 4 of stickleprojects): a mirror of the repo, never its source of truth.

Usage: tools/board.py check | setup | sync [--write] [--create]
  check   is the token stored, does it reach the board, is the Stage field there with its seven options.
  setup   creates the Stage field (Idea, Intent, Spec, Plan, Building, PR, Done) if it is missing; nothing else.
  sync    works out each change's Stage and prints it. --write updates the board (one update per changed card,
          adds cards that are missing). --create also opens the issue of a change that has none.

How a Stage is worked out (changes/0029-progress-board/plan.md):
  1. A change's folder on origin/main: intent, spec, plan, or build (build.md and plan.md) is its stage;
     `status = "done"` in change.toml is Done.
  2. An open PR from intent/<slug>, spec/<slug>, plan/<slug> moves it to that stage; build/<slug> is the code PR: PR.
     The highest wins, and it never goes back from what main says.
  3. A Stage it cannot place is printed and left alone.

The board token (tools/board_token.sh) is read from the keyring and put in GH_TOKEN for the calls that touch the board
only, and never printed. Issue work (list, create) uses the plain `gh` of the session.
Env, for the tests: BOARD_GH (the real gh for the board), BOARD_PLAIN_GH, BOARD_SECRET_TOOL, BOARD_ROOT, BOARD_REF,
BOARD_NO_FETCH, BOARD_OWNER, BOARD_NUMBER, BOARD_REPO.
"""
import argparse
import json
import os
import pathlib
import re
import subprocess
import sys

OWNER = os.environ.get("BOARD_OWNER", "stickleprojects")
NUMBER = int(os.environ.get("BOARD_NUMBER", "4"))
REPO = os.environ.get("BOARD_REPO", "stickleprojects/pc-shop-godot")
SERVICE = "pc-shop-board"
FIELD = "Stage"
STAGES = ["Idea", "Intent", "Spec", "Plan", "Building", "PR", "Done"]
COLORS = ["GRAY", "BLUE", "PURPLE", "YELLOW", "ORANGE", "GREEN", "GREEN"]
# What a PR's head branch prefix means: the code PR (build/) is the PR stage.
PR_PREFIX_STAGE = {"intent": "Intent", "spec": "Spec", "plan": "Plan", "build": "PR"}
ARTIFACT_STAGE = {"intent.md": "Intent", "bug.md": "Intent", "spec.md": "Spec", "plan.md": "Plan"}
OPEN_STATUSES = ("open", "building", "in-progress")
ROOT = pathlib.Path(os.environ.get("BOARD_ROOT") or pathlib.Path(__file__).resolve().parents[1])
REF = os.environ.get("BOARD_REF", "origin/main")


class Problem(Exception):
    """Something the person has to fix; printed without a traceback."""


def _run(cmd, env_extra=None):
    env = dict(os.environ)
    env.update(env_extra or {})
    return subprocess.run(cmd, capture_output=True, text=True, env=env, cwd=ROOT)


def real_gh():
    """The gh that honours GH_TOKEN: the first on PATH that is not a session's wrapper."""
    if os.environ.get("BOARD_GH"):
        return os.environ["BOARD_GH"]
    base = os.environ.get("XDG_RUNTIME_DIR") or os.environ.get("TMPDIR") or "/tmp"
    wrappers = os.path.join(base, f"sdlc-agent-{os.getuid()}") + "/"
    for folder in os.environ.get("PATH", "").split(os.pathsep):
        candidate = os.path.join(folder, "gh")
        if folder and not (os.path.join(folder, "")).startswith(wrappers) and os.access(candidate, os.X_OK):
            return candidate
    raise Problem("gh not found on PATH")


def plain_gh():
    return os.environ.get("BOARD_PLAIN_GH", "gh")


def token():
    cmd = [os.environ.get("BOARD_SECRET_TOOL", "secret-tool"), "lookup", "service", SERVICE]
    try:
        done = _run(cmd)
    except FileNotFoundError:
        raise Problem("secret-tool is missing (apt install libsecret-tools)")
    if done.returncode != 0 or not done.stdout.strip():
        raise Problem("no board token stored: run tools/board_token.sh create")
    return done.stdout.strip()


def graphql(query):
    """One GraphQL call on the board, with the board token in GH_TOKEN for this call only."""
    done = _run([real_gh(), "api", "graphql", "-f", f"query={query}"], {"GH_TOKEN": token()})
    if done.returncode != 0:
        raise Problem(f"GraphQL call failed: {done.stderr.strip() or done.stdout.strip()}")
    data = json.loads(done.stdout or "{}")
    if data.get("errors"):
        raise Problem(f"GraphQL errors: {json.dumps(data['errors'])}")
    return data["data"]


def q(text):
    return json.dumps(text)


FIELDS_QUERY = """query { user(login: %s) { projectV2(number: %d) { id title fields(first: 50) { nodes {
  ... on ProjectV2Field { id name }
  ... on ProjectV2SingleSelectField { id name options { id name } } } } } } }"""


def load_project():
    project = graphql(FIELDS_QUERY % (q(OWNER), NUMBER))["user"]["projectV2"]
    if not project:
        raise Problem(f"board {NUMBER} of {OWNER} not found: does the token have the project scope, and is it {OWNER}'s?")
    field = next((f for f in project["fields"]["nodes"] if f.get("name") == FIELD), None)
    return project, field


def stage_options(field):
    return {o["name"]: o["id"] for o in field.get("options", [])}


def cmd_check():
    project, field = load_project()
    print(f"board: {project['title']} (project {NUMBER} of {OWNER}) reachable")
    if field is None:
        print(f"field {FIELD}: missing (run: tools/board.py setup)")
        return 1
    names = list(stage_options(field))
    if names != STAGES:
        print(f"field {FIELD}: options are {names}, wanted {STAGES}; fix it on the board by hand")
        return 1
    print(f"field {FIELD}: ok ({', '.join(STAGES)})")
    return 0


def cmd_setup():
    project, field = load_project()
    if field is not None:
        names = list(stage_options(field))
        if names != STAGES:
            print(f"field {FIELD} exists with options {names}, wanted {STAGES}; left alone, fix it on the board by hand")
            return 1
        print(f"field {FIELD} already there, nothing to do")
        return 0
    options = ", ".join(
        "{name: %s, color: %s, description: %s}" % (q(n), c, q(f"{n} stage")) for n, c in zip(STAGES, COLORS))
    graphql(
        "mutation { createProjectV2Field(input: {projectId: %s, dataType: SINGLE_SELECT, name: %s, singleSelectOptions: [%s]})"
        " { projectV2Field { ... on ProjectV2SingleSelectField { id } } } }" % (q(project["id"]), q(FIELD), options))
    print(f"created field {FIELD}: {', '.join(STAGES)}")
    return 0


def git(*args):
    return _run(["git", *args])


def read_changes():
    """{slug: {"stage": str or None, "title": str, "milestone": str or None}} for each folder of changes/ on origin/main."""
    listing = git("ls-tree", "-r", "--name-only", REF, "changes/")
    if listing.returncode != 0:
        raise Problem(f"cannot read {REF}: {listing.stderr.strip()}")
    files = {}
    for path in listing.stdout.split():
        parts = path.split("/")
        if len(parts) == 3:
            files.setdefault(parts[1], set()).add(parts[2])
    changes = {}
    for slug, names in sorted(files.items()):
        toml = git("show", f"{REF}:changes/{slug}/change.toml").stdout if "change.toml" in names else ""
        status = re.search(r'^status\s*=\s*"([^"]*)"', toml, re.M)
        title = re.search(r'^title\s*=\s*"([^"]*)"', toml, re.M)
        milestone = None
        if "intent.md" in names:
            m = re.search(r"^Milestone:\s*(\S+)", git("show", f"{REF}:changes/{slug}/intent.md").stdout, re.M)
            milestone = m.group(1) if m else None
        state = status.group(1) if status else "open"
        stage = None
        if state == "done":
            stage = "Done"
        elif state in OPEN_STATUSES:
            if "build.md" in names and "plan.md" in names:
                stage = "Building"
            else:
                present = [ARTIFACT_STAGE[n] for n in names if n in ARTIFACT_STAGE]
                stage = max(present, key=STAGES.index) if present else None
        changes[slug] = {"stage": stage, "title": title.group(1) if title else slug, "milestone": milestone}
    return changes


def open_prs():
    done = _run([plain_gh(), "pr", "list", "--repo", REPO, "--state", "open", "--limit", "200", "--json", "number,headRefName"])
    if done.returncode != 0:
        raise Problem(f"gh pr list failed: {done.stderr.strip()}")
    return json.loads(done.stdout or "[]")


def issues():
    done = _run([plain_gh(), "issue", "list", "--repo", REPO, "--state", "all", "--limit", "500",
                 "--json", "id,number,title,state"])
    if done.returncode != 0:
        raise Problem(f"gh issue list failed: {done.stderr.strip()}")
    return json.loads(done.stdout or "[]")


def work_out_stages(changes, prs):
    """Stage per slug: main's stage, raised by open PRs. Returns ({slug: stage}, [lines about what it cannot place])."""
    result, notes = {}, []
    for slug, info in changes.items():
        if info["stage"] is None:
            notes.append(f"{slug}: cannot place it (no artifact, or an unknown status), left alone")
        else:
            result[slug] = info["stage"]
    for pr in prs:
        prefix, _, slug = pr["headRefName"].partition("/")
        if prefix not in PR_PREFIX_STAGE:
            continue
        if slug not in changes:
            notes.append(f"PR #{pr['number']} ({pr['headRefName']}): no change folder of that name on {REF}, left alone")
            continue
        if slug in result and result[slug] != "Done":
            result[slug] = max(result[slug], PR_PREFIX_STAGE[prefix], key=STAGES.index)
    return result, notes


def issue_for(slug, all_issues):
    return next((i for i in all_issues if re.match(rf"^{re.escape(slug)}\b", i["title"])), None)


ITEMS_QUERY = """query { user(login: %s) { projectV2(number: %d) { items(first: 100%s) {
  pageInfo { hasNextPage endCursor } nodes { id content { ... on Issue { id number } ... on PullRequest { id number } }
  fieldValueByName(name: %s) { ... on ProjectV2ItemFieldSingleSelectValue { name } } } } } } }"""


def board_items():
    """{issue number: (item id, current Stage or None)}"""
    found, after = {}, ""
    while True:
        items = graphql(ITEMS_QUERY % (q(OWNER), NUMBER, after, q(FIELD)))["user"]["projectV2"]["items"]
        for node in items["nodes"]:
            content = node.get("content") or {}
            if "number" in content:
                value = node.get("fieldValueByName") or {}
                found[content["number"]] = (node["id"], value.get("name"))
        if not items["pageInfo"]["hasNextPage"]:
            return found
        after = ", after: " + q(items["pageInfo"]["endCursor"])


def create_issue(slug, info):
    body = f"The change `{slug}`: https://github.com/{REPO}/tree/main/changes/{slug}\n\nThis issue mirrors it on the progress board."
    cmd = [plain_gh(), "issue", "create", "--repo", REPO, "--title", f"{slug}: {info['title']}", "--body", body]
    done = _run(cmd + (["--milestone", info["milestone"]] if info["milestone"] else []))
    if done.returncode != 0 and info["milestone"]:
        print(f"{slug}: milestone {info['milestone']} not accepted, opening the issue without one")
        done = _run(cmd)
    if done.returncode != 0:
        raise Problem(f"could not open the issue of {slug}: {done.stderr.strip()}")
    number = int(done.stdout.strip().splitlines()[-1].rsplit("/", 1)[1])
    if info["stage"] == "Done":
        _run([plain_gh(), "issue", "close", str(number), "--repo", REPO])
    return number


def cmd_sync(write, create):
    changes = read_changes()
    stages, notes = work_out_stages(changes, open_prs())
    all_issues = issues()
    project, field = load_project()
    if field is None:
        raise Problem("the Stage field is missing: run tools/board.py setup first")
    options = stage_options(field)
    items = board_items()
    updates = 0
    for slug, stage in stages.items():
        issue = issue_for(slug, all_issues)
        if issue is None:
            if not create:
                print(f"{slug}: {stage} (no issue yet; --create opens it)")
                continue
            number = create_issue(slug, changes[slug])
            print(f"{slug}: opened issue #{number}")
            issue = next((i for i in issues() if i["number"] == number), {"id": None, "number": number})
        number = issue["number"]
        item, current = items.get(number, (None, None))
        if item is not None and current == stage:
            print(f"{slug}: {stage} (#{number}, up to date)")
            continue
        if not write:
            print(f"{slug}: {stage} (#{number}, board has {current or 'no card'}; --write updates it)")
            continue
        if item is None:
            if not issue.get("id"):
                print(f"{slug}: #{number} has no node id yet, run sync again")
                continue
            item = graphql("mutation { addProjectV2ItemById(input: {projectId: %s, contentId: %s}) { item { id } } }"
                           % (q(project["id"]), q(issue["id"])))["addProjectV2ItemById"]["item"]["id"]
        graphql("mutation { updateProjectV2ItemFieldValue(input: {projectId: %s, itemId: %s, fieldId: %s,"
                " value: {singleSelectOptionId: %s}}) { projectV2Item { id } } }"
                % (q(project["id"]), q(item), q(field["id"]), q(options[stage])))
        updates += 1
        print(f"{slug}: {stage} (#{number}, was {current or 'no card'}, updated)")
    for note in notes:
        print(note)
    print(f"{updates} card(s) updated" if write else "report only: --write updates the board")
    return 0


def main(argv):
    parser = argparse.ArgumentParser(description="The progress board")
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("check")
    sub.add_parser("setup")
    sync = sub.add_parser("sync")
    sync.add_argument("--write", action="store_true", help="update the board")
    sync.add_argument("--create", action="store_true", help="open the issue of a change that has none")
    args = parser.parse_args(argv)
    try:
        if args.command == "check":
            return cmd_check()
        if args.command == "setup":
            return cmd_setup()
        if not os.environ.get("BOARD_NO_FETCH"):
            fetched = git("fetch", "-q", "origin", "main")
            if fetched.returncode != 0:
                print(f"warning: could not fetch origin/main, using what is here ({fetched.stderr.strip()})", file=sys.stderr)
        return cmd_sync(args.write, args.create)
    except Problem as error:
        print(f"board: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
