namespace PcShop.Domain.Parts;

/// <summary>
/// The hidden id of one physical part (change 0036, R1, R2): two parts of the same model have different ids, and a part keeps its id, and its faults, wherever it goes.
/// The player never sees it; they see a part by its place and kind.
/// </summary>
/// <param name="Value">The number, unique among the parts of one shop.</param>
public readonly record struct UnitId(int Value);
