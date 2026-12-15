#!/usr/bin/env python3
"""Watches one PR until something needs attention, then prints what and exits. Run it in the background.

Usage: tools/watch_pr.py <number> <deadline HH:MM> [--known] [--repo owner/name]

It stops on: merged or closed; a new head commit; a check failing (or cancelled), also a rerun that fails again; every
check passing; the branch falling behind main or conflicting; a Claude review summary posted or edited (with its
counts); a new or reopened review thread; the review decision changing; any review or comment by the person; GitHub
not answering several times running; the deadline.

Whatever already needs attention when it starts counts too: it says so and exits at once, so nothing that happened
before the watch is missed. Once you have dealt with that or are waiting on it, start it with --known to watch for
changes only.

Copied from spellbound's po/bin/watch-pr (7 Dec 2026) and extended (15 Dec 2026), after a watch missed a finding on #59.
Uses the `gh` on PATH, read-only. Exit codes: 0 something happened, 2 bad usage, 3 deadline, 4 GitHub not answering.
"""
import argparse
import datetime
import json
import os
import re
import subprocess
import sys
import time

PERSON = "stickleprojects"
# A commit's checks appear one by one, so "every check passing" counts only once these are among them.
EXPECTED_CHECKS = {"check", "review"}
POLL_SECONDS = float(os.environ.get("WATCH_PR_POLL_SECONDS", "45"))
MAX_SILENT_POLLS = 5
# A deadline earlier than now means tomorrow only if that is near: 00:30 typed at 23:50, not 14:50 typed at 14:51.
MAX_WATCH = datetime.timedelta(hours=12)
PASSED = {"SUCCESS", "NEUTRAL"}
PENDING = {"PENDING", "EXPECTED"}

QUERY = """
query($owner:String!,$repo:String!,$n:Int!){repository(owner:$owner,name:$repo){pullRequest(number:$n){
  state headRefOid reviewDecision mergeStateStatus
  comments(last:50){nodes{author{login} updatedAt body}}
  reviews(last:50){nodes{author{login} updatedAt}}
  reviewThreads(last:100){nodes{id isResolved path comments(last:50){nodes{author{login} updatedAt}}}}
  commits(last:1){nodes{commit{statusCheckRollup{contexts(last:100){nodes{__typename
    ... on CheckRun{name status conclusion startedAt}
    ... on StatusContext{context state createdAt}}}}}}}
}}}"""


def fetch(repo, number):
    """The PR as GitHub gives it, or None when GitHub doesn't answer."""
    owner, name = repo.split("/")
    command = ["gh", "api", "graphql", "-F", f"owner={owner}", "-F", f"repo={name}", "-F", f"n={number}", "-f", f"query={QUERY}"]
    try:
        done = subprocess.run(command, capture_output=True, text=True, timeout=60, check=True)
        return json.loads(done.stdout)["data"]["repository"]["pullRequest"]
    except (subprocess.SubprocessError, OSError, ValueError, KeyError, TypeError):
        return None


def latest_checks(pr):
    """Each check's latest result by name. A skipped run never hides a real one of the same name."""
    newest = {}
    for commit in pr["commits"]["nodes"]:
        rollup = commit["commit"]["statusCheckRollup"] or {"contexts": {"nodes": []}}
        for node in rollup["contexts"]["nodes"]:
            if node["__typename"] == "StatusContext":
                name, result, when = node["context"], node["state"], node["createdAt"]
            else:
                name, when = node["name"], node["startedAt"] or ""
                result = node["conclusion"] if node["status"] == "COMPLETED" else "PENDING"
            if result != "SKIPPED" and (name not in newest or when >= newest[name][0]):
                newest[name] = (when, result)
    return {name: result for name, (_, result) in newest.items()}


def summarise(pr):
    """What the watch compares from one poll to the next."""
    def by_person(nodes):
        return [node["updatedAt"] for node in nodes if (node["author"] or {}).get("login") == PERSON]

    threads = pr["reviewThreads"]["nodes"]
    said = by_person(pr["comments"]["nodes"]) + by_person(pr["reviews"]["nodes"])
    for thread in threads:
        said += by_person(thread["comments"]["nodes"])
    summaries = [(c["updatedAt"], c["body"]) for c in pr["comments"]["nodes"] if "<!-- review-findings:" in c["body"]]
    review_at, review_body = max(summaries, default=("", ""))
    counts = re.search(r"important=\d+ nit=\d+", review_body)
    checks = latest_checks(pr)
    failing = {name for name, result in checks.items() if result not in PASSED | PENDING}
    return {
        "state": pr["state"],
        "head": pr["headRefOid"][:8],
        "decision": pr["reviewDecision"] or "NONE",
        "merge": pr["mergeStateStatus"],
        "failing": failing,
        "green": checks.keys() >= EXPECTED_CHECKS and all(result in PASSED for result in checks.values()),
        "threads": {thread["id"]: thread["path"] for thread in threads if not thread["isResolved"]},
        "said": max(said, default=""),
        "review_at": review_at,
        "review": counts.group(0) if counts else "no counts",
    }


def needs_attention(now):
    """What already needs someone, whenever it happened."""
    found = []
    if now["state"] != "OPEN":
        return [now["state"]]
    if now["failing"]:
        found.append("failing: " + ", ".join(sorted(now["failing"])))
    if now["merge"] in ("BEHIND", "DIRTY"):
        found.append({"BEHIND": "behind main", "DIRTY": "conflicts with main"}[now["merge"]])
    if now["threads"]:
        found.append(f"{len(now['threads'])} open thread(s): " + ", ".join(sorted(set(now["threads"].values()))))
    if now["decision"] == "CHANGES_REQUESTED":
        found.append("changes requested")
    if now["green"]:
        found.append(f"every check passes, decision {now['decision']}")
    return found


def changes(before, now):
    """What happened between two polls."""
    if now["state"] != before["state"]:
        return [now["state"]]
    found = []
    if now["said"] > before["said"]:
        found.append(f"{PERSON} posted: read it now")
    if now["decision"] != before["decision"]:
        found.append(f"review decision {before['decision']} -> {now['decision']}")
    if now["head"] != before["head"]:
        found.append(f"new head {now['head']} (was {before['head']})")
    if now["review_at"] > before["review_at"]:
        found.append(f"Claude review: {now['review']}")
    opened = now["threads"].keys() - before["threads"].keys()
    if opened:
        found.append("new open thread: " + ", ".join(sorted({now["threads"][thread] for thread in opened})))
    if now["failing"] - before["failing"]:
        found.append("newly failing: " + ", ".join(sorted(now["failing"] - before["failing"])))
    if now["merge"] != before["merge"] and now["merge"] in ("BEHIND", "DIRTY"):
        found.append({"BEHIND": "now behind main", "DIRTY": "now conflicts with main"}[now["merge"]])
    if now["green"] and not before["green"]:
        found.append(f"every check passes, decision {now['decision']}")
    return found


def deadline_at(text, now):
    """The next time the clock shows HH:MM. Raises ValueError when that has just passed, or isn't a time."""
    at = datetime.datetime.combine(now.date(), datetime.datetime.strptime(text, "%H:%M").time())
    if at <= now:
        at += datetime.timedelta(days=1)
    if at - now > MAX_WATCH:
        raise ValueError(f"deadline {text} has passed, or is more than 12 hours away")
    return at


def say(number, text):
    print(f"{datetime.datetime.now():%H:%M} #{number} {text}", flush=True)


def watch(repo, number, deadline, known):
    before, silent = None, 0
    while True:
        pr = fetch(repo, number)
        if pr is None:
            silent += 1
            if silent == MAX_SILENT_POLLS:
                say(number, f"GitHub did not answer {silent} times running: the watch has stopped, check by hand")
                return 4
        else:
            silent, now = 0, summarise(pr)
            if before is None:
                found = [] if known and now["state"] == "OPEN" else needs_attention(now)
                if found:
                    say(number, "already: " + "; ".join(found))
                    return 0
                say(number, f"watching until {deadline:%H:%M}: head {now['head']}, decision {now['decision']}, known: {'; '.join(needs_attention(now)) or 'nothing'}")
            else:
                found = changes(before, now)
                if found:
                    say(number, "; ".join(found))
                    return 0
            # GitHub reports UNKNOWN while it works out whether the branch merges: keep the last real answer.
            if now["merge"] == "UNKNOWN" and before is not None:
                now["merge"] = before["merge"]
            before = now
        if datetime.datetime.now() >= deadline:
            say(number, f"deadline {deadline:%H:%M} reached: report it")
            return 3
        time.sleep(POLL_SECONDS)


def main():
    parser = argparse.ArgumentParser(description="Watch one PR until something needs attention.")
    parser.add_argument("number", type=int)
    parser.add_argument("deadline", help="HH:MM")
    parser.add_argument("--known", action="store_true", help="watch for changes only, not what already needs attention")
    parser.add_argument("--repo", default="stickleprojects/pc-shop-godot", help="owner/name")
    args = parser.parse_args()
    try:
        deadline = deadline_at(args.deadline, datetime.datetime.now())
    except ValueError as error:
        parser.error(str(error))
    return watch(args.repo, args.number, deadline, args.known)


if __name__ == "__main__":
    sys.exit(main())
