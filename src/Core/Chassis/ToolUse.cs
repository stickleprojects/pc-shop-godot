namespace PcShop.Core.Chassis;

/// <summary>
/// What a tool works on (R2): the one question every hover and every action asks. The answer is the kind's own declared set of tools
/// (<see cref="ThingKind.AcceptedTools"/>); this class only looks the tool up, and never branches on the kind or the tool (a probe in
/// tools/tests/scope_test.sh keeps it that way).
/// </summary>
public static class ToolUse
{
    /// <summary>True when <paramref name="tool"/> works on <paramref name="kind"/>: what an action asks before its own guards.</summary>
    public static bool Acts(Tool tool, ThingKind kind) => kind.AcceptedTools.Contains(tool);

    /// <summary>
    /// True when hovering <paramref name="kind"/> with <paramref name="tool"/> outlines and names it. <paramref name="ready"/> is the thing's
    /// own state (an empty hole is ready only when a screw can go back into it); a null kind is nothing under the pointer.
    /// </summary>
    public static bool Hovers(Tool tool, ThingKind? kind, bool ready) => ready && kind is not null && Acts(tool, kind);
}
