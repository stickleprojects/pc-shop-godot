#!/usr/bin/env bash
# Tests for tools/board_token.sh with a fake gh, a fake secret-tool (a file for a keyring) and a fake xdg-open. No network.
# Prints PASS/FAIL per case and exits non-zero if any case fails. Usage: tools/tests/board_token_test.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
script="$root/tools/board_token.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0
token="ghp_SECRETTOKENVALUE0123456789"

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

mkdir -p "$tmp/bin"
# gh: accepts only the token in FAKE_GOOD; its scopes are FAKE_SCOPES; the board is reachable when FAKE_BOARD=1.
cat >"$tmp/bin/gh" <<'FAKE'
#!/usr/bin/env bash
[ "${GH_TOKEN:-}" = "$FAKE_GOOD" ] || { echo "HTTP 401" >&2; exit 1; }
case "$*" in
  "api user --jq .login") echo kieron ;;
  "api -i user") printf 'HTTP/2.0 200 OK\r\nX-Oauth-Scopes: %s\r\n\r\n{"login":"kieron"}\n' "$FAKE_SCOPES" ;;
  api\ graphql*) [ "${FAKE_BOARD:-1}" = 1 ] && echo "Progress" || true ;;
  *) echo "fake gh: unexpected $*" >&2; exit 1 ;;
esac
FAKE
# secret-tool: the keyring is the file $FAKE_KEYRING.
cat >"$tmp/bin/secret-tool" <<'FAKE'
#!/usr/bin/env bash
case "$1" in
  store) cat >"$FAKE_KEYRING" ;;
  lookup) [ -s "$FAKE_KEYRING" ] && cat "$FAKE_KEYRING" || exit 1 ;;
  clear) rm -f "$FAKE_KEYRING" ;;
esac
FAKE
cat >"$tmp/bin/xdg-open" <<'FAKE'
#!/usr/bin/env bash
echo "$1" >>"$FAKE_OPENED"
exit "${FAKE_OPEN_RC:-0}"
FAKE
chmod +x "$tmp/bin/"*

export FAKE_KEYRING="$tmp/keyring" FAKE_OPENED="$tmp/opened" FAKE_GOOD="$token" FAKE_SCOPES="project" FAKE_BOARD=1
export BOARD_GH="$tmp/bin/gh" BOARD_OPEN="$tmp/bin/xdg-open"

board() { PATH="$tmp/bin:$PATH" "$script" "$@"; }
export FAKE_OPEN_RC=0
reset() { rm -f "$FAKE_KEYRING" "$FAKE_OPENED"; FAKE_GOOD="$token"; FAKE_SCOPES="project"; FAKE_BOARD=1; FAKE_OPEN_RC=0; }

set_stores_a_good_token() {
  reset
  local out
  out="$(printf '%s\n' "$token" | board set 2>&1)" || { echo "failed: $out"; return 1; }
  [ "$(cat "$FAKE_KEYRING")" = "$token" ] || { echo "not stored"; return 1; }
  grep -q "$token" <<<"$out" && { echo "the token was printed"; return 1; }
  return 0
}

set_stores_nothing_when_invalid() {
  reset
  FAKE_GOOD="another"
  local out
  out="$(printf '%s\n' "$token" | board set 2>&1)" && { echo "succeeded with an invalid token"; return 1; }
  [ ! -e "$FAKE_KEYRING" ] || { echo "something was stored"; return 1; }
  grep -q "$token" <<<"$out" && { echo "the token was printed"; return 1; }
  return 0
}

set_stores_nothing_without_the_project_scope() {
  reset
  FAKE_SCOPES="repo, read:org"
  printf '%s\n' "$token" | board set >/dev/null 2>&1 && { echo "succeeded without the project scope"; return 1; }
  [ ! -e "$FAKE_KEYRING" ] || { echo "something was stored"; return 1; }
}

set_stores_nothing_when_the_board_is_out_of_reach() {
  reset
  FAKE_BOARD=0
  printf '%s\n' "$token" | board set >/dev/null 2>&1 && { echo "succeeded with no board access"; return 1; }
  [ ! -e "$FAKE_KEYRING" ] || { echo "something was stored"; return 1; }
}

set_stores_nothing_when_empty() {
  reset
  printf '\n' | board set >/dev/null 2>&1 && { echo "succeeded with no token"; return 1; }
  [ ! -e "$FAKE_KEYRING" ] || { echo "something was stored"; return 1; }
}

create_opens_the_page_then_stores() {
  reset
  local out
  out="$(printf '%s\n' "$token" | board create 2>&1)" || { echo "failed: $out"; return 1; }
  grep -q 'settings/tokens/new?scopes=project&description=pc-shop-board%20progress%20board' "$FAKE_OPENED" || { echo "wrong page: $(cat "$FAKE_OPENED" 2>/dev/null)"; return 1; }
  [ "$(cat "$FAKE_KEYRING")" = "$token" ] || { echo "not stored"; return 1; }
  grep -q "$token" <<<"$out" && { echo "the token was printed"; return 1; }
  return 0
}

create_prints_the_address_when_it_cannot_open() {
  reset
  FAKE_OPEN_RC=1
  local out
  out="$(printf '%s\n' "$token" | board create 2>&1)" || { echo "failed: $out"; return 1; }
  grep -q 'https://github.com/settings/tokens/new?scopes=project' <<<"$out" || { echo "no address printed: $out"; return 1; }
  [ "$(cat "$FAKE_KEYRING")" = "$token" ] || { echo "not stored"; return 1; }
}

create_stores_nothing_when_invalid() {
  reset
  FAKE_GOOD="another"
  printf '%s\n' "$token" | board create >/dev/null 2>&1 && { echo "succeeded with an invalid token"; return 1; }
  [ ! -e "$FAKE_KEYRING" ] || { echo "something was stored"; return 1; }
}

status_never_prints_the_token() {
  reset
  local out
  out="$(board status 2>&1)" && { echo "status succeeded with no token"; return 1; }
  grep -q 'not stored' <<<"$out" || { echo "no 'not stored': $out"; return 1; }
  printf '%s' "$token" >"$FAKE_KEYRING"
  out="$(board status 2>&1)" || { echo "status failed: $out"; return 1; }
  grep -q 'board 4: reachable' <<<"$out" || { echo "no board line: $out"; return 1; }
  grep -q "$token" <<<"$out" && { echo "the token was printed"; return 1; }
  return 0
}

delete_removes_it() {
  reset
  printf '%s' "$token" >"$FAKE_KEYRING"
  board delete >/dev/null 2>&1 || { echo "failed"; return 1; }
  [ ! -e "$FAKE_KEYRING" ] || { echo "still stored"; return 1; }
}

the_token_is_never_written_to_a_file() {
  reset
  printf '%s\n' "$token" | board set >/dev/null 2>&1
  local f
  while IFS= read -r f; do
    [ "$f" = "$FAKE_KEYRING" ] && continue
    ! grep -q "$token" "$f" || { echo "the token is in $f"; return 1; }
  done < <(find "$tmp" -type f)
}

for c in set_stores_a_good_token set_stores_nothing_when_invalid set_stores_nothing_without_the_project_scope \
  set_stores_nothing_when_the_board_is_out_of_reach set_stores_nothing_when_empty create_opens_the_page_then_stores \
  create_prints_the_address_when_it_cannot_open create_stores_nothing_when_invalid status_never_prints_the_token \
  delete_removes_it the_token_is_never_written_to_a_file; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
