#!/usr/bin/env bash
# Takes .NET out of reach, so the smoke test proves the exported game carries its own runtime: moves the system .NET
# folders aside, and the folder `dotnet` resolves to, then fails unless `dotnet` can no longer be found.
# Usage: tools/release/hide_dotnet.sh
# The folders are given by HIDE_DOTNET_DIRS (colon separated; default: the runner's system .NET folders) and sudo is used
# unless HIDE_DOTNET_SUDO is empty (tests, and a laptop where the real .NET must stay). Nothing is ever deleted: each folder
# is renamed to <folder>.hidden.
set -uo pipefail

uname_s="$(uname -s)"
case "$uname_s" in
  Linux) default_dirs="/usr/share/dotnet" ;;
  *) default_dirs="/c/Program Files/dotnet:/c/Program Files (x86)/dotnet" ;;
esac
dirs="${HIDE_DOTNET_DIRS:-$default_dirs}"
if [ "${HIDE_DOTNET_SUDO+set}" = set ]; then sudo_cmd="$HIDE_DOTNET_SUDO"; elif [ "$uname_s" = Linux ]; then sudo_cmd=sudo; else sudo_cmd=""; fi

hide() { # path
  local p="$1"
  [ -e "$p" ] || return 0
  rm -rf "${p:?}.hidden" 2>/dev/null || $sudo_cmd rm -rf "${p:?}.hidden"
  $sudo_cmd mv "$p" "$p.hidden" || { echo "hide_dotnet: could not move $p aside" >&2; exit 1; }
  echo "hide_dotnet: moved $p to $p.hidden"
}

IFS=: read -r -a list <<<"$dirs"
for d in "${list[@]}"; do hide "$d"; done

# Whatever `dotnet` still resolves to (a link into the folder above, a tool shim): move that and its real folder aside.
for _ in 1 2 3 4 5; do
  found="$(command -v dotnet 2>/dev/null || true)"
  [ -n "$found" ] || break
  real="$(readlink -f "$found")"
  hide "$found"
  [ "$(dirname "$real")" = "$(dirname "$found")" ] || hide "$(dirname "$real")"
  hash -r
done

if command -v dotnet >/dev/null 2>&1; then
  echo "hide_dotnet: dotnet is still found at $(command -v dotnet)" >&2
  exit 1
fi
echo "hide_dotnet: dotnet is gone ('command -v dotnet' finds nothing)"
