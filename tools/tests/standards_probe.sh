#!/usr/bin/env bash
# Proves the coding-standards rules (src/Analyzers, PCS0001 to PCS0005) in the real projects, as a developer meets
# them: it writes probe files into a ProbeScratch folder in each of src/Core, src/Game, tests/Core and tests/InEngine
# (and tests/InEngine/Support), runs `dotnet build` and `make lint`, checks the exit code and the rule id on exactly the
# lines that must fail, and removes the folders again (also when it is interrupted).
#
# Each ProbeScratch folder has its own .editorconfig that sets the PCS rules to error. The repository's .editorconfig
# lowers none of them, so the scratch file only repeats what the repository says; it keeps the probe proving the rules
# themselves should a folder ever get a lowered severity again.
#
# In a probe file, a line ending in "// FAIL" must be reported by the rule the case names, and a line ending in
# "// ok" must not be reported at all. Covers AC1, AC1a, AC1b, AC1c, AC3, AC7, AC23, AC26 and AC26a (plan.md, Verification).
# Usage: tools/tests/standards_probe.sh        (several minutes: it builds each project more than once)
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root" || exit 1
export MSBUILDDISABLENODEREUSE=1
failures=0
scratch_dirs=(src/Core/ProbeScratch src/Game/ProbeScratch tests/Core/ProbeScratch tests/InEngine/ProbeScratch tests/InEngine/Support/ProbeScratch)

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

clean() { rm -rf "${scratch_dirs[@]}"; }
trap clean EXIT
clean

# --- probe files -------------------------------------------------------------------------------------------------

rules_config() { # DIR: the scratch .editorconfig, rules at error
  mkdir -p "$1"
  cat >"$1/.editorconfig" <<'EOF'
[*.cs]
dotnet_diagnostic.PCS0001.severity = error
dotnet_diagnostic.PCS0002.severity = error
dotnet_diagnostic.PCS0003.severity = error
EOF
}

literals_file() { # DIR NAMESPACE: unnamed numbers that must fail, and the ones that may stay
  cat >"$1/Literals.cs" <<EOF
namespace $2;

internal static class ProbeLiterals
{
    private const int Named = 42;

    internal static double Fails()
    {
        var a = 42; // FAIL
        var b = 2; // FAIL
        var c = 0.5; // FAIL
        return a + b + c;
    }

    internal static double Passes()
    {
        var a = 0; // ok
        var b = 1; // ok
        var c = -1; // ok
        var d = 1.0f; // ok
        return a + b + c + d + Named;
    }
}
EOF
}

timeout_attribute_file() { # DIR NAMESPACE: [Timeout(30000)] is not a test-case attribute, so its number is flagged
  cat >"$1/Timeout.cs" <<EOF
using System;

namespace $2;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class TimeoutAttribute : Attribute
{
    internal TimeoutAttribute(int millis) => Millis = millis;

    internal int Millis { get; }
}

internal static class ProbeTimeout
{
    [Timeout(30000)] // FAIL
    internal static void Slow()
    {
    }
}
EOF
}

core_godot_file() { # Godot types in src/Core: two outside the allowlist, one inside
  cat >"$1/Godot.cs" <<'EOF'
using Godot;

namespace PcShop.Probe;

internal static class ProbeGodot
{
    internal static System.Type Kind => typeof(Node); // FAIL

    internal static float Roll() => GD.Randf(); // FAIL

    internal static Vector3 Fine() => new(1, 1, 1); // ok
}
EOF
}

core_allowed_file() { # all 16 allowed types (the fixture project's file), in src/Core
  cp tests/Core/Fixtures/AllowedTypes/UsesEveryAllowedType.cs "$1/UsesEveryAllowedType.cs"
}

xunit_attribute_file() { # tests/Core: InlineData arguments are data, the same numbers in a body are not
  cat >"$1/Data.cs" <<'EOF'
using Xunit;

namespace PcShop.Probe;

public class ProbeData
{
    [Theory]
    [InlineData(3, 4)] // ok
    public void Adds(int a, int b) => Assert.Equal(b + 1, a + 2 - 1); // FAIL

    [Fact]
    public void Body()
    {
        var a = 3; // FAIL
        var b = 4; // FAIL
        Assert.Equal(a + 1, b);
    }
}
EOF
}

gdunit_attribute_file() { # tests/InEngine: TestCase arguments are data
  cat >"$1/Data.cs" <<'EOF'
using GdUnit4;

namespace PcShop.Probe;

public class ProbeData
{
    [TestCase(3, 4)] // ok
    public int Adds(int a, int b) => a + b + 5; // FAIL

    internal static int Body()
    {
        var a = 3; // FAIL
        return a + 4; // FAIL
    }
}
EOF
}

game_calls_file() { # tests/InEngine: a raw wait and direct lookups (Godot's and the scene runner's)
  cat >"$1/Calls.cs" <<'EOF'
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace PcShop.Probe;

internal static class ProbeCalls
{
    internal static async Task Raw(ISceneRunner runner)
    {
        await runner.AwaitMillis(1); // FAIL
    }

    internal static Node Direct(Node root)
    {
        _ = root.GetNode<Node>("x"); // FAIL
        return root.FindChild("x", true, false)!; // FAIL
    }

    internal static Node Runner(ISceneRunner runner)
    {
        return runner.FindChild("x"); // FAIL
    }

    internal static Node3D? NullableLookup(Node root) => root as Node3D;

    internal static Node3D Bang(Node root)
    {
        return NullableLookup(root)!; // FAIL
    }

    internal static Node Name(Node root) => root; // ok
}
EOF
}

undocumented_file() { # tests/InEngine/Support: a public member with no doc comment
  mkdir -p "$1"
  cat >"$1/Undocumented.cs" <<'EOF'
namespace PcShop.Tests;

/// <summary>A probe class, documented.</summary>
internal static class ProbeUndocumented
{
    public static int Value() => 1; // FAIL

    /// <summary>A documented member.</summary>
    /// <returns>One.</returns>
    public static int Documented() => 1; // ok
}
EOF
}

simple_literal_file() { # DIR NAMESPACE: AC1's `var x = 42;`
  cat >"$1/Simple.cs" <<EOF
namespace $2;

internal static class ProbeSimple
{
    internal static int Value()
    {
        var x = 42; // FAIL
        return x;
    }
}
EOF
}

# --- running and checking ----------------------------------------------------------------------------------------

errors_at() { # OUTPUT FILE RULE: the line numbers where RULE is reported in ProbeScratch/FILE, sorted, on one line
  grep -E "ProbeScratch/$2\([0-9]+,[0-9]+\): error $3" <<<"$1" | sed -E 's/.*\(([0-9]+),[0-9]+\).*/\1/' | sort -un | tr '\n' ' ' | sed 's/ $//'
}

marked() { # FILE MARK: the line numbers carrying "// MARK", on one line
  grep -n "// $2\$" "$1" | cut -d: -f1 | tr '\n' ' ' | sed 's/ $//'
}

other_errors() { # OUTPUT: error lines that are not a PCS rule (the probe file would be wrong, or the build is broken)
  grep -E ': error ' <<<"$1" | grep -vE ': error PCS000[0-9]' | sort -u | head -5
}

# check_file OUTPUT DIR FILE RULE: RULE is reported on exactly the // FAIL lines of DIR/FILE and on no // ok line.
check_file() {
  local want got
  want="$(marked "$2/$3" FAIL)"
  got="$(errors_at "$1" "$3" "$4")"
  [ "$want" = "$got" ] || { echo "$2/$3: $4 on lines '$got', wanted '$want'"; return 1; }
}

# build_case PROJECT FILES...: builds PROJECT, which must fail; every FILE is DIR/NAME:RULE.
build_case() {
  local project="$1" out rc spec other
  shift
  out="$(dotnet build "$project" --no-restore -nodeReuse:false -m:2 -v:minimal 2>&1)"
  rc=$?
  [ "$rc" -ne 0 ] || { echo "dotnet build $project exited 0"; return 1; }
  other="$(other_errors "$out")"
  [ -z "$other" ] || { echo "errors that are not PCS rules: $other"; return 1; }
  for spec in "$@"; do
    check_file "$out" "$(dirname "${spec%%:*}")" "$(basename "${spec%%:*}")" "${spec##*:}" || return 1
  done
}

# lint_case RULE...: `make lint` must fail and name each RULE.
lint_case() {
  local out rc rule
  out="$(make lint 2>&1)"
  rc=$?
  [ "$rc" -ne 0 ] || { echo "make lint exited 0"; return 1; }
  for rule in "$@"; do
    grep -qE "error $rule" <<<"$out" || { echo "make lint did not name $rule"; return 1; }
  done
}

new_scratch() { # DIR...: empty scratch folders with the rules at error
  local d
  clean
  for d in "$@"; do rules_config "$d"; done
}

# --- the cases ---------------------------------------------------------------------------------------------------

core_build() {
  new_scratch src/Core/ProbeScratch
  literals_file src/Core/ProbeScratch PcShop.Probe
  simple_literal_file src/Core/ProbeScratch PcShop.Probe
  timeout_attribute_file src/Core/ProbeScratch PcShop.Probe
  core_godot_file src/Core/ProbeScratch
  # The Timeout attribute is declared in this file: its own use is a FAIL line, nothing else.
  build_case src/Core/PcShop.Core.csproj \
    src/Core/ProbeScratch/Literals.cs:PCS0001 src/Core/ProbeScratch/Simple.cs:PCS0001 \
    src/Core/ProbeScratch/Timeout.cs:PCS0001 src/Core/ProbeScratch/Godot.cs:PCS0005
}

core_lint() {
  new_scratch src/Core/ProbeScratch
  simple_literal_file src/Core/ProbeScratch PcShop.Probe
  core_godot_file src/Core/ProbeScratch
  lint_case PCS0001 PCS0005
}

tests_core_build() {
  new_scratch tests/Core/ProbeScratch
  literals_file tests/Core/ProbeScratch PcShop.Probe
  timeout_attribute_file tests/Core/ProbeScratch PcShop.Probe
  xunit_attribute_file tests/Core/ProbeScratch
  build_case tests/Core/PcShop.Core.Tests.csproj \
    tests/Core/ProbeScratch/Literals.cs:PCS0001 tests/Core/ProbeScratch/Timeout.cs:PCS0001 tests/Core/ProbeScratch/Data.cs:PCS0001
}

tests_core_lint() {
  new_scratch tests/Core/ProbeScratch
  simple_literal_file tests/Core/ProbeScratch PcShop.Probe
  lint_case PCS0001
}

game_build() {
  new_scratch src/Game/ProbeScratch tests/InEngine/ProbeScratch
  undocumented_file tests/InEngine/Support/ProbeScratch
  literals_file src/Game/ProbeScratch PcShop.Probe
  literals_file tests/InEngine/ProbeScratch PcShop.ProbeTests
  timeout_attribute_file tests/InEngine/ProbeScratch PcShop.ProbeTests
  gdunit_attribute_file tests/InEngine/ProbeScratch
  game_calls_file tests/InEngine/ProbeScratch
  # The Calls.cs lines are checked per rule below: PCS0002 on the raw wait, PCS0003 on the four lookups and the ! after a call that returns a nullable node.
  local out other
  # The game and its tests are two projects: the tests' build is run on its own, or the game's errors would stop it before it compiled.
  local tests
  if out="$(dotnet build src/Game/PcShop.csproj --no-restore -nodeReuse:false -m:2 -v:minimal 2>&1)"; then
    echo "dotnet build src/Game/PcShop.csproj exited 0"
    return 1
  fi
  if tests="$(dotnet build tests/InEngine/PcShop.Game.Tests.csproj --no-restore -p:BuildProjectReferences=false -nodeReuse:false -m:2 -v:minimal 2>&1)"; then
    echo "dotnet build of the in-engine tests exited 0"
    return 1
  fi
  out="$out
$tests"
  other="$(other_errors "$out")"
  [ -z "$other" ] || { echo "errors that are not PCS rules: $other"; return 1; }
  check_file "$out" src/Game/ProbeScratch Literals.cs PCS0001 || return 1
  check_file "$out" tests/InEngine/ProbeScratch Literals.cs PCS0001 || return 1
  check_file "$out" tests/InEngine/ProbeScratch Timeout.cs PCS0001 || return 1
  check_file "$out" tests/InEngine/ProbeScratch Data.cs PCS0001 || return 1
  check_file "$out" tests/InEngine/Support/ProbeScratch Undocumented.cs PCS0004 || return 1
  local raw lookups
  raw="$(errors_at "$out" Calls.cs PCS0002)"
  lookups="$(errors_at "$out" Calls.cs PCS0003)"
  [ "$raw" = "$(sed -n '/AwaitMillis/=' tests/InEngine/ProbeScratch/Calls.cs)" ] || { echo "PCS0002 on lines '$raw'"; return 1; }
  [ "$lookups" = "$(grep -n 'FindChild\|GetNode\|NullableLookup(root)!' tests/InEngine/ProbeScratch/Calls.cs | cut -d: -f1 | tr '\n' ' ' | sed 's/ $//')" ] || { echo "PCS0003 on lines '$lookups'"; return 1; }
  grep -q 'Wait.Until' <<<"$(grep 'PCS0002' <<<"$out" | head -1)" || { echo "the PCS0002 message does not name Wait.Until"; return 1; }
  grep -q 'Nodes' <<<"$(grep 'PCS0003' <<<"$out" | head -1)" || { echo "the PCS0003 message does not name Nodes"; return 1; }
}

src_game_lint() {
  new_scratch src/Game/ProbeScratch
  simple_literal_file src/Game/ProbeScratch PcShop.Probe
  lint_case PCS0001
}

tests_in_engine_lint() {
  new_scratch tests/InEngine/ProbeScratch
  simple_literal_file tests/InEngine/ProbeScratch PcShop.ProbeTests
  lint_case PCS0001
}

allowed_types() { # AC26a: all 16 allowed types build in src/Core, and the allowlist test passes on the result
  new_scratch src/Core/ProbeScratch
  core_allowed_file src/Core/ProbeScratch
  local out
  out="$(dotnet build src/Core/PcShop.Core.csproj --no-restore -nodeReuse:false -m:2 -v:minimal 2>&1)" || { echo "dotnet build of PcShop.Core failed: $out"; return 1; }
  out="$(dotnet test tests/Core/PcShop.Core.Tests.csproj --no-restore -nodeReuse:false -m:2 --filter FullyQualifiedName~GodotAllowlistTests 2>&1)" || { echo "GodotAllowlistTests failed: $(tail -5 <<<"$out")"; return 1; }
}

passing_lint() { # the // ok lines, in all four projects: make lint exits 0
  new_scratch src/Core/ProbeScratch src/Game/ProbeScratch tests/Core/ProbeScratch tests/InEngine/ProbeScratch
  local d
  for d in src/Core src/Game tests/Core tests/InEngine; do
    # each folder's class has its own name, as the test project sees the game's
    n="$(tr -d '/' <<<"$d")"
    printf 'namespace PcShop.Probe;\n\ninternal static class ProbePasses%s\n{\n    private const int Named = 42;\n\n    internal static int Value() => Named + 0 + 1 + -1;\n}\n' "$n" >"$d/ProbeScratch/Passes.cs"
  done
  cat >tests/Core/ProbeScratch/Data.cs <<'EOF'
using Xunit;

namespace PcShop.Probe;

public class ProbeData
{
    [Theory]
    [InlineData(3, 4)]
    public void Adds(int a, int b) => Assert.True(a < b);
}
EOF
  cat >tests/InEngine/ProbeScratch/Data.cs <<'EOF'
using GdUnit4;

namespace PcShop.Probe;

public class ProbeDataPasses
{
    [TestCase(3, 4)]
    public bool Adds(int a, int b) => a < b;
}
EOF
  local out
  out="$(make lint 2>&1)" || { echo "make lint failed: $(grep -E 'error|would' <<<"$out" | head -5)"; return 1; }
}

run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

for c in core_build core_lint tests_core_build tests_core_lint game_build src_game_lint tests_in_engine_lint allowed_types passing_lint; do
  run_case "$c"
done

clean
left="$(git status --porcelain -- '*ProbeScratch*')"
report no_probe_files_left "$([ -z "$left" ]; echo $?)" "$left"

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
