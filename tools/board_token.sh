#!/usr/bin/env bash
# Keeps the progress board's GitHub token (a classic token with the `project` scope only) in the desktop keyring.
# Usage: tools/board_token.sh create | set | status | delete
#   create  opens GitHub's new-token page (scope project filled in), then does what set does.
#   set     asks for the token with a hidden prompt, checks it against the GitHub API, and only then stores it
#           (service `pc-shop-board`). The check: GitHub accepts it, it has the project scope, it reaches the board.
#           Run it again to rotate the token.
#   status  is the token there, is it valid, whose is it, can it reach the board.
#   delete  removes it from the keyring.
# The token is never printed, never in an argument, never on disk: it goes to secret-tool on stdin and to gh in GH_TOKEN.
# Env, for the tests: BOARD_GH (the real gh), BOARD_OPEN (the opener, default xdg-open), BOARD_OWNER and BOARD_NUMBER (the board).
set -euo pipefail

service="pc-shop-board"
owner="${BOARD_OWNER:-stickleprojects}"
number="${BOARD_NUMBER:-4}"

die() { echo "board_token: $*" >&2; exit 1; }

command -v secret-tool >/dev/null || die "secret-tool is missing (apt install libsecret-tools)"

# The real gh is the first on PATH that isn't a session's wrapper (they pin the session's App and would ignore GH_TOKEN).
real_gh="${BOARD_GH:-}"
if [[ -z "$real_gh" ]]; then
  runtime="${XDG_RUNTIME_DIR:-${TMPDIR:-/tmp}}/sdlc-agent-$(id -u)"
  real_gh="$(type -ap gh | grep -v "^$runtime/" | head -n 1 || true)"
fi
[[ -n "$real_gh" ]] || die "gh not found on PATH"

# Whose token is this? Prints the login, or fails when the token is not accepted.
login_of() { GH_TOKEN="$1" "$real_gh" api user --jq .login 2>/dev/null; }

# The title of the board when the token reaches it, else nothing.
board_title() {
  GH_TOKEN="$1" "$real_gh" api graphql -f query="query { user(login: \"$owner\") { projectV2(number: $number) { title } } }" \
    --jq '.data.user.projectV2.title // empty' 2>/dev/null || true
}

# The scopes of a classic token, from the X-OAuth-Scopes header.
scopes_of() { GH_TOKEN="$1" "$real_gh" api -i user 2>/dev/null | tr -d '\r' | sed -n 's/^[Xx]-[Oo][Aa]uth-[Ss]copes: *//p' || true; }

stored_token() { secret-tool lookup service "$service" 2>/dev/null || true; }

cmd_set() {
  local token login
  if [[ -t 0 ]]; then
    printf 'Token (classic, scope project only; typing is hidden): ' >&2
    read -rs token
    echo >&2
  else
    read -r token || true
  fi
  [[ -n "$token" ]] || die "no token given, nothing stored"
  login="$(login_of "$token")" || login=""
  [[ -n "$login" ]] || die "GitHub did not accept that token, nothing stored"
  [[ ",$(scopes_of "$token" | tr -d ' ')," == *,project,* ]] || die "that token lacks the project scope, nothing stored"
  [[ -n "$(board_title "$token")" ]] || die "that token cannot reach board $number of $owner, nothing stored"
  printf '%s' "$token" | secret-tool store --label="PC Shop progress board token" service "$service" \
    || die "the keyring refused the token"
  echo "Stored the token of $login in the keyring (service $service)."
}

cmd_create() {
  local url="https://github.com/settings/tokens/new?scopes=project&description=pc-shop-board%20progress%20board"
  echo "Opening $url"
  echo "On that page: click Generate token, then copy the token (it starts with ghp_)."
  "${BOARD_OPEN:-xdg-open}" "$url" >/dev/null 2>&1 || echo "Could not open a browser: open the address above yourself."
  cmd_set
}

cmd_status() {
  local token login title
  token="$(stored_token)"
  if [[ -z "$token" ]]; then
    echo "token: not stored (run tools/board_token.sh set)"
    return 1
  fi
  echo "token: stored"
  login="$(login_of "$token")" || login=""
  if [[ -z "$login" ]]; then
    echo "valid: no (GitHub does not accept it; run set to replace it)"
    return 1
  fi
  echo "valid: yes"
  echo "user: $login"
  title="$(board_title "$token")"
  if [[ -z "$title" ]]; then
    echo "board $number: no access (the token needs the project scope, and to be $owner's)"
    return 1
  fi
  echo "board $number: reachable ($title)"
}

cmd_delete() {
  secret-tool clear service "$service"
  echo "Removed the token from the keyring. Revoke it on GitHub too (Settings, Developer settings, Tokens)."
}

case "${1:-}" in
  create) cmd_create ;;
  set) cmd_set ;;
  status) cmd_status ;;
  delete) cmd_delete ;;
  *) die "usage: tools/board_token.sh create | set | status | delete" ;;
esac
