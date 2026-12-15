#!/usr/bin/env bash
# Tests for tools/release/publish.sh (0007 M4) with a fake gh on PATH: the arguments of `gh release create` for each
# pre-release value, and the read-back failing on a wrong flag, tag, missing asset or missing notes. Offline.
# Prints PASS/FAIL per case; exits non-zero if any fails. Usage: tools/tests/publish_test.sh
# shellcheck disable=SC2016,SC2015 # the fake gh is a single-quoted script; A && B || C is how the cases report
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
publish="$root/tools/release/publish.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() {
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}
run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

version="1.2.3"
sha="0123456789abcdef0123456789abcdef01234567"
win="pc-shop-$version-windows-x86_64.zip"
lin="pc-shop-$version-linux-x86_64.zip"
mkdir -p "$tmp/dist" "$tmp/bin"
echo w >"$tmp/dist/$win"
echo l >"$tmp/dist/$lin"
printf '# PC Shop 1.2.3\n\n## Features\n\n- feat(x): the first title\n- feat(y): another\n\n## How to run\n\nclick "More info", then "Run anyway"\n' >"$tmp/notes.md"

# The fake gh logs every call. `release view` fails until `release create` has run (so the tag is free), then prints
# what the case set: STUB_TAG, STUB_PRE, STUB_DRAFT, STUB_ASSETS (names, space separated) and STUB_BODY.
cat >"$tmp/bin/gh" <<'STUB'
#!/usr/bin/env bash
echo "$*" >>"$STUB_LOG"
case "$1 $2" in
  "release create") touch "$STUB_LOG.created" ;;
  "release view")
    if [ -n "${STUB_EXISTS:-}" ] || [ -e "$STUB_LOG.created" ]; then
      names="$(printf '%s\n' $STUB_ASSETS | jq -R '{name: .}' | jq -s .)"
      jq -n --arg tag "$STUB_TAG" --argjson pre "$STUB_PRE" --argjson draft "${STUB_DRAFT:-false}" --argjson assets "$names" --arg body "$STUB_BODY" \
        '{tagName: $tag, isPrerelease: $pre, isDraft: $draft, assets: $assets, body: $body}'
    else
      exit 1
    fi ;;
  *) echo "fake gh: unexpected $*" >&2; exit 2 ;;
esac
STUB
chmod +x "$tmp/bin/gh"

# publish <prerelease> [env VAR=value ...]: runs publish.sh with the fake gh; the log is $tmp/log.
good_body="$(cat "$tmp/notes.md")"
publish_run() {
  local pre="$1"; shift
  rm -f "$tmp/log" "$tmp/log.created"
  env PATH="$tmp/bin:$PATH" STUB_LOG="$tmp/log" STUB_TAG="v$version" STUB_PRE="$pre" STUB_ASSETS="$win $lin" STUB_BODY="$good_body" "$@" \
    "$publish" "$version" "$sha" "$pre" "$tmp/notes.md" "$tmp/dist/$win" "$tmp/dist/$lin"
}
create_line() { grep '^release create' "$tmp/log"; }

prerelease_true() {
  local out line
  out="$(publish_run true)" || { echo "failed: $out"; return 1; }
  line="$(create_line)"
  grep -qw -- '--prerelease' <<<"$line" || { echo "no --prerelease: $line"; return 1; }
  grep -q -- "--target $sha" <<<"$line" || { echo "--target is not the resolved sha: $line"; return 1; }
  grep -q -- "--notes-file $tmp/notes.md" <<<"$line" || { echo "notes file not passed: $line"; return 1; }
  grep -q "^release create v$version " <<<"$line" || { echo "wrong tag: $line"; return 1; }
  grep -qF "$tmp/dist/$win" <<<"$line" && grep -qF "$tmp/dist/$lin" <<<"$line" || { echo "a zip is not passed: $line"; return 1; }
  grep -q 'is out (pre-release: true)' <<<"$out" || { echo "no summary: $out"; return 1; }
}
prerelease_false() {
  local out line
  out="$(publish_run false)" || { echo "failed: $out"; return 1; }
  line="$(create_line)"
  ! grep -qw -- '--prerelease' <<<"$line" || { echo "--prerelease present: $line"; return 1; }
  grep -q -- "--target $sha" <<<"$line" || { echo "--target is not the resolved sha: $line"; return 1; }
}
fails_with() { # message-fragment, then publish_run arguments; the run must fail and say the fragment
  local fragment="$1" out
  shift
  out="$(publish_run "$@" 2>&1)" && { echo "passed; wanted a failure mentioning '$fragment'"; return 1; }
  grep -qF -- "$fragment" <<<"$out" || { echo "message lacks '$fragment': $out"; return 1; }
}
readback_wrong_flag() {
  fails_with 'isPrerelease=false, wanted true' true STUB_PRE=false || return 1
  fails_with 'isPrerelease=true, wanted false' false STUB_PRE=true
}
readback_wrong_tag() { fails_with "read back tag 'v9.9.9'" true STUB_TAG=v9.9.9; }
readback_missing_asset() {
  fails_with "lacks the asset $win" true STUB_ASSETS="$lin" || return 1
  fails_with "lacks the asset $lin" true STUB_ASSETS="$win"
}
readback_missing_notes() {
  fails_with 'lacks the first PR title' true STUB_BODY='an empty-ish body, Run anyway' || return 1
  fails_with "lacks the run instructions" true STUB_BODY='- feat(x): the first title'
}
readback_draft() { fails_with 'is a draft' true STUB_DRAFT=true; }
refuses_existing_release() {
  fails_with 'exists already' true STUB_EXISTS=1 || return 1
  ! grep -q '^release create' "$tmp/log" || { echo "created over an existing Release"; return 1; }
}
refuses_bad_input() {
  local out
  for bad in "1.2|$sha|true" "$version|abc|true" "$version|$sha|yes"; do
    IFS='|' read -r v s p <<<"$bad"
    rm -f "$tmp/log" "$tmp/log.created"
    out="$(env PATH="$tmp/bin:$PATH" STUB_LOG="$tmp/log" "$publish" "$v" "$s" "$p" "$tmp/notes.md" "$tmp/dist/$win" "$tmp/dist/$lin" 2>&1)" && { echo "accepted $bad"; return 1; }
    [ ! -e "$tmp/log" ] || { echo "gh was called for $bad"; return 1; }
  done
  : >"$tmp/empty.md"
  out="$(env PATH="$tmp/bin:$PATH" STUB_LOG="$tmp/log" "$publish" "$version" "$sha" true "$tmp/empty.md" "$tmp/dist/$win" "$tmp/dist/$lin" 2>&1)" && { echo "accepted empty notes"; return 1; }
  out="$(env PATH="$tmp/bin:$PATH" STUB_LOG="$tmp/log" "$publish" "$version" "$sha" true "$tmp/notes.md" "$tmp/dist/$lin" "$tmp/dist/$win" 2>&1)" && { echo "accepted swapped zips"; return 1; }
  return 0
}

for c in prerelease_true prerelease_false readback_wrong_flag readback_wrong_tag readback_missing_asset readback_missing_notes \
  readback_draft refuses_existing_release refuses_bad_input; do
  run_case "$c"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
