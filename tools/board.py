#!/usr/bin/env python3
"""The progress board (GitHub Project 4 of stickleprojects): a mirror of the repo, never its source of truth.

Usage: tools/board.py doctor [--yes] | check | setup | sync [--write] [--create] | idea "title" --body-file F [--write] | link ISSUE SLUG
  doctor  the one command (make board-doctor): checks each step, fixes what it can and says in one line what it did.
          Token (stores one if there is none; offers to replace one that fails), the Stage field (creates it), old
          change issues not titled `<slug>: <title>` (retitled when exactly one issue matches a change, by its title or
          its change number; ambiguous ones are listed, not guessed), then the sync report and one question
          ("write these N changes to the board? [y/N]"); --yes answers it. Run again with nothing to do it says
          "board is up to date".
  check   is the token stored, does it reach the board, is the Stage field there with its seven options.
  setup   creates the Stage field (Idea, Intent, Spec, Plan, Building, PR, Done) if it is missing; nothing else.
  sync    works out each change's Stage and prints it. --write updates the board (one update per changed card,
          adds cards that are missing). --create also opens the issue of a change that has none. It also gives each
          change's issue the GitHub milestone of its intent's `Milestone:` line ("M3" is the one titled "M3: ...") and
          closes the issue of a Done change.

How a Stage is worked out (changes/0029-progress-board/plan.md):
  1. A change's folder on origin/main: intent, spec, plan, or build (build.md and plan.md) is its stage;
     `status = "done"` in change.toml is Done.
  2. An open PR from intent/<slug>, spec/<slug>, plan/<slug> moves it to that stage; build/<slug> is the code PR: PR.
     The highest wins, and it never goes back from what main says.
  3. A Stage it cannot place is printed and left alone.
  4. An open issue labelled `idea` is Idea (a closed one is ignored).
  5. An issue labelled `chore` that is no change: closed is Done; open with an open PR whose body mentions #N is PR;
     open with no PR is Building.
  idea    opens an issue labelled `idea` (the label is made if missing); --write also puts it on the board at Idea.
          Ideas are public: a body or title with a path under /home or an email address is refused.
  link    turns an idea into a change: the issue is retitled `<slug>: <title>` and loses the `idea` label.

The board token (tools/board_token.sh) is read from the keyring and put in GH_TOKEN for the calls that touch the board
only, and never printed. Issue work (list, create) uses the plain `gh` of the session.
Env, for the tests: BOARD_GH (the real gh for the board), BOARD_PLAIN_GH, BOARD_SECRET_TOOL, BOARD_ROOT, BOARD_REF,
BOARD_NO_FETCH, BOARD_OWNER, BOARD_NUMBER, BOARD_REPO, BOARD_TOKEN_TOOL (the token script).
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


def rest_list(path, what):
    """Every item of a REST list (all pages), through gh api."""
    done = _run([plain_gh(), "api", "--paginate", path])
    if done.returncode != 0:
        raise Problem(f"gh api {what} failed: {done.stderr.strip()}")
    decoder, text, at, found = json.JSONDecoder(), done.stdout, 0, []
    while True:  # gh api --paginate prints one JSON array per page, back to back
        while at < len(text) and text[at].isspace():
            at += 1
        if at >= len(text):
            return found
        page, at = decoder.raw_decode(text, at)
        found.extend(page)


def open_prs():
    found = rest_list(f"repos/{REPO}/pulls?state=open&per_page=100", "pulls")
    return [{"number": p["number"], "headRefName": p["head"]["ref"], "body": p.get("body") or ""} for p in found]


def issues():
    found = rest_list(f"repos/{REPO}/issues?state=all&per_page=100", "issues")
    return [{"id": i["node_id"], "number": i["number"], "title": i["title"], "state": i["state"],
             "milestone": (i.get("milestone") or {}).get("title"),
             "labels": [{"name": label["name"]} for label in i.get("labels") or []]}
            for i in found if "pull_request" not in i]


def resolve_milestones(changes):
    """Turns each change's short milestone ("M3") into the GitHub title that starts "M3:". Returns lines about unknown ones."""
    found = rest_list(f"repos/{REPO}/milestones?state=all&per_page=100", "milestones")
    numbers = {m["title"]: m["number"] for m in found}
    notes = []
    for slug, info in changes.items():
        short = info["milestone"]
        if not short:
            continue
        info["milestone"] = next((t for t in numbers if t == short or t.startswith(f"{short}:")), None)
        info["milestone_number"] = numbers.get(info["milestone"])
        if info["milestone"] is None:
            notes.append(f"{slug}: no GitHub milestone for {short}, left alone")
    return notes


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


def has_label(issue, name):
    return any(label.get("name") == name for label in issue.get("labels") or [])


def issue_for(slug, all_issues):
    return next((i for i in all_issues
                 if not has_label(i, "idea") and re.match(rf"^{re.escape(slug)}\b", i["title"])), None)


def other_stages(all_issues, prs, slugs):
    """{issue number: (label, Stage)} for the open ideas and the chores (rules 4 and 5); issues of a change are skipped."""
    found = {}
    for issue in all_issues:
        if any(re.match(rf"^{re.escape(s)}\b", issue["title"]) for s in slugs):
            continue
        is_open = issue.get("state", "").upper() == "OPEN"
        if has_label(issue, "idea"):
            if is_open:
                found[issue["number"]] = (issue["title"], "Idea")
        elif has_label(issue, "chore"):
            mentioned = any(re.search(rf"#{issue['number']}\b", pr.get("body") or "") for pr in prs)
            found[issue["number"]] = (issue["title"], "PR" if is_open and mentioned else "Building" if is_open else "Done")
    return found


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
    done = _run(cmd)
    if done.returncode != 0:
        raise Problem(f"could not open the issue of {slug}: {done.stderr.strip()}")
    number = int(done.stdout.strip().splitlines()[-1].rsplit("/", 1)[1])
    if info["milestone"]:
        set_milestone(number, info["milestone_number"])
    if info["stage"] == "Done":
        close_issue(number)
    return number


def close_issue(number):
    done = _run([plain_gh(), "issue", "close", str(number), "--repo", REPO])
    if done.returncode != 0:
        raise Problem(f"could not close #{number}: {done.stderr.strip()}")


def set_milestone(number, milestone):
    """By number through REST: `gh issue --milestone <title>` does not find a closed milestone."""
    done = _run([plain_gh(), "api", "-X", "PATCH", f"repos/{REPO}/issues/{number}", "-F", f"milestone={milestone}"])
    if done.returncode != 0:
        raise Problem(f"could not set the milestone of #{number}: {done.stderr.strip()}")


def tidy_issue(slug, info, issue, write):
    """The issue of a change gets the change's milestone, and is closed once the change is Done.
    Returns how many of the two are still to do."""
    number, pending = issue["number"], 0
    if info["milestone"] and issue.get("milestone") != info["milestone"]:
        if write:
            set_milestone(number, info["milestone_number"])
            print(f"{slug}: #{number} milestone set to {info['milestone']} (was {issue.get('milestone') or 'none'})")
        else:
            pending += 1
            print(f"{slug}: #{number} has milestone {issue.get('milestone') or 'none'}; --write sets {info['milestone']}")
    if info["stage"] == "Done" and issue.get("state", "").upper() == "OPEN":
        if write:
            close_issue(number)
            print(f"{slug}: #{number} closed (Done)")
        else:
            pending += 1
            print(f"{slug}: #{number} is open but the change is Done; --write closes it")
    return pending


def add_card(project, content_id):
    return graphql("mutation { addProjectV2ItemById(input: {projectId: %s, contentId: %s}) { item { id } } }"
                   % (q(project["id"]), q(content_id)))["addProjectV2ItemById"]["item"]["id"]


def set_stage(project, field, options, item, stage):
    graphql("mutation { updateProjectV2ItemFieldValue(input: {projectId: %s, itemId: %s, fieldId: %s,"
            " value: {singleSelectOptionId: %s}}) { projectV2Item { id } } }"
            % (q(project["id"]), q(item), q(field["id"]), q(options[stage])))


def cmd_sync(write, create):
    run_sync(write, create)
    return 0


def run_sync(write, create, no_issue_for=()):
    """Prints the report (and writes with `write`). Returns how many cards or issues differ from the board (0 once written)."""
    changes = read_changes()
    milestone_notes = resolve_milestones(changes)
    prs = open_prs()
    stages, notes = work_out_stages(changes, prs)
    all_issues = issues()
    project, field = load_project()
    if field is None:
        raise Problem("the Stage field is missing: run tools/board.py setup first")
    options = stage_options(field)
    items = board_items()
    updates = 0
    pending = 0

    def apply(name, issue, stage):
        nonlocal updates, pending
        number = issue["number"]
        item, current = items.get(number, (None, None))
        if item is not None and current == stage:
            print(f"{name}: {stage} (#{number}, up to date)")
            return
        if not write:
            pending += 1
            print(f"{name}: {stage} (#{number}, board has {current or 'no card'}; --write updates it)")
            return
        if item is None:
            if not issue.get("id"):
                print(f"{name}: #{number} has no node id yet, run sync again")
                return
            item = add_card(project, issue["id"])
        set_stage(project, field, options, item, stage)
        updates += 1
        print(f"{name}: {stage} (#{number}, was {current or 'no card'}, updated)")

    notes += milestone_notes
    for slug, info in changes.items():
        issue = issue_for(slug, all_issues)
        if issue is not None:
            pending += tidy_issue(slug, info, issue, write)

    for slug, stage in stages.items():
        issue = issue_for(slug, all_issues)
        if issue is None:
            if slug in no_issue_for:
                print(f"{slug}: {stage} (no issue opened: an old issue may be its own, see above)")
                continue
            if not create:
                pending += 1
                print(f"{slug}: {stage} (no issue yet; --create opens it)")
                continue
            number = create_issue(slug, changes[slug])
            print(f"{slug}: opened issue #{number}")
            issue = next((i for i in issues() if i["number"] == number), {"id": None, "number": number})
        apply(slug, issue, stage)
    for number, (title, stage) in sorted(other_stages(all_issues, prs, list(changes)).items()):
        apply(title, next(i for i in all_issues if i["number"] == number), stage)
    for note in notes:
        print(note)
    print(f"{updates} card(s) updated" if write else "report only: --write updates the board")
    return pending


def number_word(slug):
    return slug.split("-", 1)[0]


def old_issue_matches(changes, all_issues):
    """([(issue, slug)] to retitle, [lines about ambiguous ones]). Only changes with no `<slug>: ...` issue yet.
    An issue matches a change by its title equal to the change's title, or by the change number as a whole word
    ("0021"); it is retitled only when it matches exactly one change and the change has exactly one such issue."""
    def norm(text):
        return re.sub(r"\W+", " ", text).strip().lower()

    claimed = {}
    for slug, info in changes.items():
        if issue_for(slug, all_issues):
            continue
        for issue in all_issues:
            if has_label(issue, "idea") or has_label(issue, "chore"):
                continue
            if any(re.match(rf"^{re.escape(s)}\b", issue["title"]) for s in changes):
                continue
            by_title = norm(issue["title"]) in (norm(info["title"]), norm(slug))
            by_number = re.search(rf"\b{re.escape(number_word(slug))}\b", issue["title"]) is not None
            if by_title or by_number:
                claimed.setdefault(slug, []).append(issue)
    found, ambiguous = [], []
    for slug, issues_of in sorted(claimed.items()):
        others = [s for s, lst in claimed.items() if s != slug and any(i in lst for i in issues_of)]
        if len(issues_of) == 1 and not others:
            found.append((issues_of[0], slug))
        else:
            numbers = ", ".join(f"#{i['number']}" for i in issues_of)
            ambiguous.append(f"{slug}: could be {numbers}; retitle one by hand to `{slug}: <title>`")
    return found, ambiguous, sorted(claimed)


def retitle(issue, slug, title):
    new_title = f"{slug}: {title}"
    done = _run([plain_gh(), "issue", "edit", str(issue["number"]), "--repo", REPO, "--title", new_title])
    if done.returncode != 0:
        raise Problem(f"could not retitle #{issue['number']}: {done.stderr.strip()}")
    return new_title


def ask(question, yes):
    if yes:
        print(f"{question} yes (--yes)")
        return True
    try:
        answer = input(f"{question} [y/N] ")
    except EOFError:
        return False
    return answer.strip().lower() in ("y", "yes")


def token_script():
    return os.environ.get("BOARD_TOKEN_TOOL") or str(ROOT / "tools" / "board_token.sh")


def store_token():
    if subprocess.run([token_script(), "create"], cwd=ROOT).returncode != 0:
        raise Problem("the token was not stored; run `make board-doctor` again when you have one")
    token()


def cmd_doctor(yes):
    """Every step: check, fix what can be fixed, say in one line what happened."""
    try:
        token()
        print("token: stored")
    except Problem:
        print("token: none stored, starting the token steps")
        store_token()
        print("token: stored")
    try:
        project, field = load_project()
    except Problem as error:
        print(f"token: stored but not working ({error})")
        if not ask("replace the token?", yes):
            return 1
        store_token()
        project, field = load_project()
        print("token: replaced")
    print(f"board: {project['title']} reachable")
    if field is None:
        cmd_setup()
    elif list(stage_options(field)) != STAGES:
        print(f"field {FIELD}: options are {list(stage_options(field))}, wanted {STAGES}; fix it on the board by hand")
        return 1
    else:
        print(f"field {FIELD}: ok")
    changes = read_changes()
    found, ambiguous, held = old_issue_matches(changes, issues())
    held = [slug for slug in held if slug not in {s for _, s in found}]
    for issue, slug in found:
        print(f"issue #{issue['number']}: retitled {issue['title']!r} -> {retitle(issue, slug, changes[slug]['title'])!r}")
    for line in ambiguous:
        print(f"issue: {line}")
    if not found and not ambiguous:
        print("issues: titles ok")
    pending = run_sync(False, False, held)
    if pending == 0:
        print("board is up to date")
        return 0
    if not ask(f"write these {pending} changes to the board?", yes):
        print("nothing written")
        return 0
    run_sync(True, True, held)
    print("board written; run `make board-doctor` again to see it is up to date")
    return 0


PRIVATE = re.compile(r"(^|[\s\"'(=:])/home/|[\w.+-]+@[\w-]+\.[\w.-]+")


def check_public(*texts):
    for text in texts:
        found = PRIVATE.search(text)
        if found:
            raise Problem("ideas are public: remove the path under /home or the email address from the text "
                          f"(found near {found.group(0).strip()[:12]!r}...)")


def ensure_label(name):
    labels = rest_list(f"repos/{REPO}/labels?per_page=100", "labels")
    if name not in [label["name"] for label in labels]:
        made = _run([plain_gh(), "label", "create", name, "--repo", REPO, "--description", "An idea, not yet a change"])
        if made.returncode != 0:
            raise Problem(f"could not create the label {name}: {made.stderr.strip()}")


def cmd_idea(title, body_file, write):
    body = pathlib.Path(body_file).read_text()
    check_public(title, body)
    ensure_label("idea")
    done = _run([plain_gh(), "issue", "create", "--repo", REPO, "--title", title, "--body", body, "--label", "idea"])
    if done.returncode != 0:
        raise Problem(f"could not open the idea: {done.stderr.strip()}")
    number = int(done.stdout.strip().splitlines()[-1].rsplit("/", 1)[1])
    print(f"opened idea #{number}: {title}")
    if not write:
        print("report only: --write puts it on the board at Idea (or run sync --write)")
        return 0
    project, field = load_project()
    if field is None:
        raise Problem("the Stage field is missing: run tools/board.py setup first")
    issue = next((i for i in issues() if i["number"] == number), None)
    if issue is None:
        raise Problem(f"issue #{number} not found yet, run sync --write")
    set_stage(project, field, stage_options(field), add_card(project, issue["id"]), "Idea")
    print(f"#{number}: Idea (added to the board)")
    return 0


def cmd_link(number, slug):
    done = _run([plain_gh(), "issue", "view", str(number), "--repo", REPO, "--json", "title,labels"])
    if done.returncode != 0:
        raise Problem(f"gh issue view failed: {done.stderr.strip()}")
    issue = json.loads(done.stdout)
    if not has_label(issue, "idea"):
        raise Problem(f"#{number} is not labelled idea; nothing to link")
    title = issue["title"]
    new_title = title if re.match(rf"^{re.escape(slug)}\b", title) else f"{slug}: {title}"
    edited = _run([plain_gh(), "issue", "edit", str(number), "--repo", REPO, "--title", new_title, "--remove-label", "idea"])
    if edited.returncode != 0:
        raise Problem(f"could not retitle #{number}: {edited.stderr.strip()}")
    print(f"#{number}: now {new_title!r}, idea label removed; sync --write moves it to its Stage")
    return 0


def main(argv):
    parser = argparse.ArgumentParser(description="The progress board")
    sub = parser.add_subparsers(dest="command", required=True)
    doctor = sub.add_parser("doctor")
    doctor.add_argument("--yes", action="store_true", help="answer the write question with yes")
    sub.add_parser("check")
    sub.add_parser("setup")
    sync = sub.add_parser("sync")
    sync.add_argument("--write", action="store_true", help="update the board")
    sync.add_argument("--create", action="store_true", help="open the issue of a change that has none")
    idea = sub.add_parser("idea")
    idea.add_argument("title")
    idea.add_argument("--body-file", required=True)
    idea.add_argument("--write", action="store_true", help="also put it on the board at Idea")
    link = sub.add_parser("link")
    link.add_argument("issue", type=int)
    link.add_argument("slug")
    args = parser.parse_args(argv)
    try:
        if args.command == "check":
            return cmd_check()
        if args.command == "setup":
            return cmd_setup()
        if args.command == "idea":
            return cmd_idea(args.title, args.body_file, args.write)
        if args.command == "link":
            return cmd_link(args.issue, args.slug)
        if not os.environ.get("BOARD_NO_FETCH"):
            fetched = git("fetch", "-q", "origin", "main")
            if fetched.returncode != 0:
                print(f"warning: could not fetch origin/main, using what is here ({fetched.stderr.strip()})", file=sys.stderr)
        if args.command == "doctor":
            return cmd_doctor(args.yes)
        return cmd_sync(args.write, args.create)
    except Problem as error:
        print(f"board: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
