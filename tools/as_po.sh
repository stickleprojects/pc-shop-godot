#!/usr/bin/env bash
# Run one gh command as the PO's own GitHub App (identity `po`), whatever identity the session has.
# Usage: tools/as_po.sh gh <gh arguments...>      e.g. tools/as_po.sh gh api repos/OWNER/REPO/issues/5/comments -F body=@note.md
#
# A session's `gh` is a shim that pins the session's own App (`agent`), so GH_TOKEN set in front of it
# would be overridden. This fetches the `po` token (agent-identity.sh, config ~/.config/sdlc/<repo>/po.env)
# and runs the real gh with it, for this one call. It never falls back to `agent` or to the person's login.
# The command stays written as `... gh pr review ...` so the production-gate hook can still see it.
# Env, for the tests: AS_PO_IDENTITY_SCRIPT (agent-identity.sh), AS_PO_GH (the real gh).
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
identity_script="${AS_PO_IDENTITY_SCRIPT:-$root/.sdlc/scripts/agent-identity.sh}"

die() { echo "as_po: $*" >&2; exit 1; }

[[ "${1:-}" == gh ]] || die "usage: tools/as_po.sh gh <gh arguments...> (only gh is run)"
shift
[[ $# -gt 0 ]] || die "usage: tools/as_po.sh gh <gh arguments...>"

# The real gh is the first on PATH that isn't a session's wrapper (they live under $XDG_RUNTIME_DIR/sdlc-agent-<uid>/).
real_gh="${AS_PO_GH:-}"
if [[ -z "$real_gh" ]]; then
  runtime="${XDG_RUNTIME_DIR:-${TMPDIR:-/tmp}}/sdlc-agent-$(id -u)"
  real_gh="$(type -ap gh | grep -v "^$runtime/" | head -n 1 || true)"
fi
[[ -n "$real_gh" ]] || die "gh not found on PATH"

# Unset what pins the session's identity, so the default config for `po` is used.
token="$(env -u SDLC_AGENT_CONFIG -u SDLC_AGENT_KEY_FILE SDLC_AGENT_IDENTITY_NAME=po "$identity_script" token)" \
  || die "no token for the PO App (identity po); see README, The PO agent's GitHub App. Nothing was run."
[[ -n "$token" ]] || die "empty token for the PO App. Nothing was run."

GH_TOKEN="$token" exec "$real_gh" "$@"
