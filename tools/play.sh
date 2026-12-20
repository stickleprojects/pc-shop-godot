#!/usr/bin/env bash
# make play: the game in a real window for a playtest. The job is src/Game/data/first_job.json with no faults, so it can be handed
# back at once; JOB=<file> plays that job file as it is, for example JOB=src/Game/data/first_job.json. The fault-free copy is made from the real job on every run, so it can't go stale.
# The game reads its job's path from a project setting, which override.cfg (git-ignored, removed afterwards) changes.
# A live window is exclusive on the shared laptop, so, like tools/fps.sh, it takes the CPU lock and the quiet marker.
set -euo pipefail
cd "$(dirname "$0")/.."
godot="${GODOT_BIN:-godot}"
run="${XDG_RUNTIME_DIR:-/tmp}"
marker="$run/cpu-quiet"
override="src/Game/override.cfg"
job="build/playtest_job.json"
if [ -e "$marker" ]; then
  echo "play: refusing, a quiet marker is up: $(cat "$marker")" >&2
  exit 75
fi
if [ -e "$override" ]; then
  echo "play: refusing, $override exists already; remove it if it is left over from an earlier run" >&2
  exit 1
fi
exec 9>"$run/heavy-cpu.lock"
if ! flock -w 540 9; then
  echo "play: gave up after 9 minutes waiting for $run/heavy-cpu.lock" >&2
  exit 75
fi
trap 'rm -f "$marker" "$override"' EXIT
echo "$(date -Is) pc-shop make play: a playtest" > "$marker"
if [ -n "${JOB:-}" ]; then
  if [ ! -f "$JOB" ]; then
    echo "play: there is no job file '$JOB'" >&2
    exit 1
  fi
  path="$(realpath "$JOB")"
  echo "play: $JOB"
else
  mkdir -p build
  python3 -I - src/Game/data/first_job.json "$job" <<'PY'
import json
import sys

source, target = sys.argv[1:]
with open(source, encoding="utf-8") as file:
    job = json.load(file)


def clear(value):
    """Empties every list of faults, wherever the job keeps it, and returns how many there were."""
    if isinstance(value, dict):
        count = sum(clear(child) for key, child in value.items() if key != "faults")
        if "faults" in value:
            value["faults"] = []
            count += 1
        return count
    return sum(clear(child) for child in value) if isinstance(value, list) else 0


if not clear(job):
    sys.exit(f"play: {source} has no faults to clear")
with open(target, "w", encoding="utf-8") as file:
    json.dump(job, file, indent=2)
PY
  path="$(realpath "$job")"
  echo "play: the first job with no faults (make play JOB=src/Game/data/first_job.json for the real one)"
fi
printf '[pc_shop]\n\nshop/data_path="%s"\n' "$path" > "$override"
"$godot" --path src/Game "$@"
