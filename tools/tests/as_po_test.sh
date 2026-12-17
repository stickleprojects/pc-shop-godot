#!/usr/bin/env bash
# Tests for tools/as_po.sh: the PO's own GitHub App identity, with a fake agent-identity.sh and a fake gh. No network.
# Also runs the production-gate hook on commands written the PO's way: approving and merging stay blocked.
# Prints PASS/FAIL per case and exits non-zero if any case fails. Usage: tools/tests/as_po_test.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
script="$root/tools/as_po.sh"
hook="$root/.sdlc/hooks/production-gate.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

# A fake agent-identity.sh: records the identity name and whether the session's config pins reached it, then gives a token.
cat >"$tmp/identity.sh" <<FAKE
#!/usr/bin/env bash
echo "\$1 name=\${SDLC_AGENT_IDENTITY_NAME:-} config=\${SDLC_AGENT_CONFIG-unset} keyfile=\${SDLC_AGENT_KEY_FILE-unset}" >"$tmp/identity.seen"
echo ghs_po_token
FAKE
# A fake gh: records the token it was given and its arguments.
cat >"$tmp/gh" <<FAKE
#!/usr/bin/env bash
echo "token=\$GH_TOKEN args=\$*" >"$tmp/gh.seen"
FAKE
chmod +x "$tmp/identity.sh" "$tmp/gh"

# Run the script as a session would: with the agent identity's pins in the environment.
run_po() {
  env SDLC_AGENT_CONFIG=/session/agent.env SDLC_AGENT_KEY_FILE=/session/agent.pem GH_TOKEN=ghs_agent_token \
    AS_PO_IDENTITY_SCRIPT="$tmp/identity.sh" AS_PO_GH="$tmp/gh" "$script" "$@"
}

runs_gh_with_po_token() {
  rm -f "$tmp/gh.seen"
  run_po gh pr review 5 --request-changes -b "needs a fix" >/dev/null 2>&1 || { echo "exit non-zero"; return 1; }
  grep -qx 'token=ghs_po_token args=pr review 5 --request-changes -b needs a fix' "$tmp/gh.seen" \
    || { echo "gh saw: $(cat "$tmp/gh.seen" 2>&1)"; return 1; }
}

uses_po_config_not_session_config() {
  run_po gh api rate_limit >/dev/null 2>&1
  grep -qx 'token name=po config=unset keyfile=unset' "$tmp/identity.seen" || { echo "identity script saw: $(cat "$tmp/identity.seen" 2>&1)"; return 1; }
}

refuses_other_commands() {
  local c
  for c in "git push" "rm -rf x" "" "gh"; do
    rm -f "$tmp/gh.seen"
    # shellcheck disable=SC2086
    if run_po $c >/dev/null 2>&1; then echo "'$c' was accepted"; return 1; fi
    [ ! -e "$tmp/gh.seen" ] || { echo "'$c' ran gh"; return 1; }
  done
}

# The real agent-identity.sh with no `po` config: it must fail, run nothing, and not fall back to another identity.
no_po_config_fails() {
  rm -f "$tmp/gh.seen"
  local out
  out="$(env -u SDLC_AGENT_CONFIG XDG_CONFIG_HOME="$tmp/empty-config" SDLC_AGENT_REPO=example/none AS_PO_GH="$tmp/gh" GH_TOKEN=ghs_agent_token "$script" gh api rate_limit 2>&1)" \
    && { echo "succeeded with no po config"; return 1; }
  grep -q 'Nothing was run' <<<"$out" || { echo "no explanation: $out"; return 1; }
  [ ! -e "$tmp/gh.seen" ] || { echo "gh was run: $(cat "$tmp/gh.seen")"; return 1; }
}

# The production-gate hook's verdict (its exit code) on a command line.
gate() { jq -n --arg c "$1" '{tool_input: {command: $c}}' | "$hook" >/dev/null 2>&1; echo $?; }
expect_gate() { # expected exit code, command
  local got
  got="$(gate "$2")"
  [ "$got" = "$1" ] || { echo "gate gave $got (want $1) for: $2"; return 1; }
}

approve_is_blocked() {
  expect_gate 2 'tools/as_po.sh gh pr review 5 --approve' || return 1
  expect_gate 2 'tools/as_po.sh gh pr review 5 -a -b ok' || return 1
  expect_gate 2 'tools/as_po.sh gh api repos/o/r/pulls/5/reviews -f event=APPROVE' || return 1
}

merge_is_blocked() {
  expect_gate 2 'tools/as_po.sh gh pr merge 5' || return 1
  expect_gate 2 'tools/as_po.sh gh api -X PUT repos/o/r/pulls/5/merge' || return 1
}

request_changes_is_allowed() {
  expect_gate 0 'tools/as_po.sh gh pr review 5 --request-changes -b "fix the ADR conflict"' || return 1
  expect_gate 0 'tools/as_po.sh gh api repos/o/r/pulls/5/reviews -f event=REQUEST_CHANGES -f body=fix' || return 1
  expect_gate 0 'tools/as_po.sh gh api -X PUT repos/o/r/pulls/5/reviews/9/dismissals -f message=fixed' || return 1
}

comment_is_allowed() {
  expect_gate 0 'tools/as_po.sh gh api repos/o/r/issues/5/comments -F body=@note.md' || return 1
}

for c in runs_gh_with_po_token uses_po_config_not_session_config refuses_other_commands no_po_config_fails \
  approve_is_blocked merge_is_blocked request_changes_is_allowed comment_is_allowed; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
