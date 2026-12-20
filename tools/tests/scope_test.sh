#!/usr/bin/env bash
# What 0006-first-customer must not contain (AC16, AC17, AC18, AC19): greps the repo and fails, naming each hit.
#   - no counter or walk-in scene in src/Game/scenes/
#   - no literal for the data's money, pay, price, prompt, beep patterns or beep tone and gap lengths in src/Core and src/Game
#     (the values are read from src/Game/data/first_job.json, so changing the data moves this check too)
#   - no deadline, reputation, damage, order or diagnostic identifier in src/Core and src/Game
#     (an identifier is split into its words, so Borderless and OrderBy-free code pass; LINQ's OrderBy is allowed;
#     src/Analyzers is the coding-standards analyzer and names Roslyn's Diagnostic freely)
#   - no key event in tests/InEngine/FirstJob/FullLoopTest.cs (the loop is played with the mouse alone)
#   - no real BIOS vendor name in the POST text of src/Game/data/first_job.json
#   - (0008) no direct tool comparison in src/Game outside Toolbar.cs: what a tool works on is asked of ToolUse
#   - (0008) no key event in the tool bar's code: the right-click puts the tool down, Esc stays the pause menu's
#   - (0008) no second loose-card place or its old API left in src, tools and tests (the box replaced it): the patterns are written so that this
#     file does not match them itself
#   - (0008) ToolUse has no switch, if, case or conditional expression and names no ThingKind or Tool member: which tools work on a part
#     is declared by the part (ThingKind.AcceptedTools), and ToolUse only looks the tool up in that set (Kieron, 15 Dec 2026)
# SCOPE_ROOT points the checks at another tree (tools/tests/run.sh probes them on a copy with one fault each).
# Usage: tools/tests/scope_test.sh
set -uo pipefail
root="${SCOPE_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
status=0
fail() { echo "FAIL $1"; status=1; }

# The C# of the game, one file per line of the list, comments removed (line and block comments are English prose, not code).
game_files() { find "$root/src/Core" "$root/src/Game" -name '*.cs' -print 2>/dev/null | sort; }
code_of() { # file -> the file's code with comments cut away, line numbers kept
  sed -E 's://.*$::' "$1" | awk 'BEGIN{c=0} {line=$0; out=""; while (length(line)>0) { if (c) { i=index(line,"*/"); if (i==0) {line=""} else {line=substr(line,i+2); c=0} } else { i=index(line,"/*"); if (i==0) {out=out line; line=""} else {out=out substr(line,1,i-1); line=substr(line,i+2); c=1} } } print out }'
}

# 1. No counter or walk-in scene.
hits="$(find "$root/src/Game/scenes" -maxdepth 1 -type f 2>/dev/null | grep -iE 'counter|walk' || true)"
[ -z "$hits" ] || fail "a counter or walk-in scene exists: $hits"

# 2. No literal for the data's values.
data="$root/src/Game/data/first_job.json"
price="$root/src/Game/assets/parts/base/graphics-card/vga16/part.json" # the card's price is in its own part file now (0019)
values="$(python3 -I - "$data" "$price" <<'PY'
import json, sys
d = json.load(open(sys.argv[1], encoding="utf-8"))
for n in (d["money"]["start"], d["money"]["pay"], json.load(open(sys.argv[2], encoding="utf-8"))["price"]):
    print("number", n)
print("text", d["post"]["prompt"])
for n in (d["beeps"]["longMs"], d["beeps"]["shortMs"], d["beeps"]["gapMs"]):
    print("timing", n)
for p in d["beeps"]["patterns"].values():
    print("pattern", p)
PY
)" || fail "cannot read the values from $data"
while read -r kind value; do
  [ -n "${kind:-}" ] || continue
  while IFS= read -r file; do
    case "$kind" in
      number) found="$(code_of "$file" | grep -nwE -- "$value" || true)" ;;
      timing) found="$(code_of "$file" | grep -nwE -- "$value" | grep -iE 'ms|millis|second|gap|tone|beep' || true)" ;;
      text) found="$(code_of "$file" | grep -nF -- "${value%%\\*}" || true)" ;;
      pattern) found="$(code_of "$file" | grep -nF -- "\"$value\"" || true)" ;;
    esac
    [ -z "$found" ] || fail "the data's $kind '$value' is a literal in ${file#"$root"/}: $(head -1 <<<"$found")"
  done < <(game_files)
done <<<"$values"

# 3. No deadline, reputation, damage, order or diagnostic identifiers.
words='^(deadline|deadlines|reputation|damage|damaged|damages|order|orders|diagnos.*)$'
found="$(
  while IFS= read -r file; do
    code_of "$file" | sed -E 's/@?"([^"\\]|\\.)*"//g' | grep -oE '[A-Za-z_][A-Za-z0-9_]*' | sort -u | while read -r ident; do
      if [ "$ident" = OrderBy ] || [ "$ident" = OrderByDescending ]; then continue; fi
      for word in $(sed -E 's/([a-z0-9])([A-Z])/\1 \2/g; s/([A-Z]+)([A-Z][a-z])/\1 \2/g; s/_/ /g' <<<"$ident" | tr '[:upper:]' '[:lower:]'); do
        if [[ "$word" =~ $words ]]; then echo "the identifier '$ident' in ${file#"$root"/} names out-of-scope code ('$word')"; fi
      done
    done
  done < <(game_files)
)"
[ -z "$found" ] || fail "$found"

# 4. No key event in the whole-loop test.
loop="$root/tests/InEngine/FirstJob/FullLoopTest.cs"
if [ -f "$loop" ]; then
  ! grep -q 'InputEventKey' "$loop" || fail "tests/InEngine/FirstJob/FullLoopTest.cs mentions InputEventKey"
else
  fail "tests/InEngine/FirstJob/FullLoopTest.cs is missing"
fi

# 5. No real BIOS vendor name in the POST text.
post="$(python3 -I - "$data" <<'PY'
import json, sys
p = json.load(open(sys.argv[1], encoding="utf-8"))["post"]
print(p["memoryLine"]); print(*p["lines"], sep="\n"); print(p["prompt"])
PY
)"
vendors='AMI|American Megatrends|Award|Phoenix|Quadtel|MR BIOS|Compaq|IBM|Dell|Acer|Olivetti'
hit="$(grep -iwE -- "$vendors" <<<"$post" || true)"
[ -z "$hit" ] || fail "a BIOS vendor name is in the POST text: $hit"

# 6. No direct tool comparison in src/Game outside Toolbar.cs (the tool bar shows which button is pressed; every action asks ToolUse).
while IFS= read -r file; do
  case "$file" in */src/Game/Workbench/Toolbar.cs) continue ;; esac
  case "$file" in */src/Game/*) ;; *) continue ;; esac
  found="$(code_of "$file" | grep -nE '(Selected|\bTool\.[A-Za-z]+)[[:space:]]*(==|!=)|(==|!=)[[:space:]]*(Tool\.[A-Za-z]+|[A-Za-z_.]*Selected)\b|\bis[[:space:]]+(not[[:space:]]+)?Tool\.' || true)"
  [ -z "$found" ] || fail "${file#"$root"/} compares the tool itself (ask ToolUse.Acts): $(head -1 <<<"$found")"
done < <(game_files)

# 7. No key event in the tool bar's right-click code.
bar="$root/src/Game/Workbench/Toolbar.cs"
if [ -f "$bar" ]; then
  found="$(code_of "$bar" | grep -nE 'InputEventKey|\bKey\.|Keycode' || true)"
  [ -z "$found" ] || fail "src/Game/Workbench/Toolbar.cs handles a key: $(head -1 <<<"$found")"
fi

# 8. ToolUse only looks the tool up in the part's own set: no switch, if, case or conditional expression, and no ThingKind or Tool member named.
use="$root/src/Core/Chassis/ToolUse.cs"
if [ -f "$use" ]; then
  found="$(code_of "$use" | grep -nE '\b(switch|if|case)\b|ThingKind\.[A-Za-z]|\bTool\.[A-Za-z]|\?[^?:]*:' || true)"
  [ -z "$found" ] || fail "src/Core/Chassis/ToolUse.cs branches on the kind or the tool (declare it on the part): $(head -1 <<<"$found")"
fi

# 9. The second loose-card place, the old rest places and the hand's spots are gone: the parts box replaced them.
found="$(grep -rInE --include='*.cs' --include='*.py' --include='*.sh' --include='*.tscn' 'loose_card[._]2|Rest[C]ards|Hand\.Spots|LOOSE_CARD_2' "$root/src" "$root/tools" "$root/tests" 2>/dev/null | grep -v '/bin/\|/obj/' || true)"
[ -z "$found" ] || fail "the second loose-card place or its API is still named: $(head -1 <<<"$found")"

[ "$status" -eq 0 ] && echo "PASS scope"
exit "$status"
