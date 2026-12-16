#!/usr/bin/env bash
# Which make targets a PR's `check` runs: prints them on stdout, and the reason on stderr.
#
# `make check-pr` runs what this prints; CI runs `make check-pr` on a PR while the repo variable
# SDLC_PR_CHECK_TARGET names it. (A documents-only PR never gets here: .sdlc/scripts/pr-check-target.sh runs
# `make validate` for it.)
#
# A PR that changes only workflow files, pipeline files (.sdlc/, .claude/) and documents skips the Godot, frame and
# audio tests: none of them reads those files. The core tests stay (seconds): some check the README and docs/. Any
# other path runs the full check, so a new folder is covered until someone adds it here. .github/actions/ is not light:
# it installs what the tests run on.
# When it can't tell what changed, it runs the full check.
set -uo pipefail

light_targets="lint test-tools coverage validate exec-bits"

full() { # reason
  echo "check-pr: $1: the full make check" >&2
  echo check
  exit 0
}

[ "${GITHUB_EVENT_NAME:-}" = pull_request ] || full "not a pull_request run, so what a PR changes is unknown"
# CI checks out GitHub's merge of the PR, whose first parent is the base.
git rev-parse -q --verify 'HEAD^2' >/dev/null 2>&1 || full "HEAD is not GitHub's merge of a PR"
# --no-renames lists both paths of a moved file, so game code moved into a light folder still counts.
changed="$(git diff --name-only --no-renames 'HEAD^1' HEAD)" || full "git can't list the changed files"
[ -n "$changed" ] || full "no file changed"

count=0
while IFS= read -r path; do
  count=$((count + 1))
  case "$path" in
    .github/workflows/* | .sdlc/* | .claude/* | docs/* | changes/*) ;;
    */*) full "$path may affect the tests" ;;
    *.md) ;;
    *) full "$path may affect the tests" ;;
  esac
done <<<"$changed"

echo "check-pr: only workflow files, pipeline files and documents changed ($count): no Godot, frame or audio tests" >&2
echo "$light_targets"
