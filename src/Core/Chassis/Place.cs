namespace PcShop.Core.Chassis;

/// <summary>
/// A place a part goes in: the kind of slot it is and the named point of the owner's model it stands at (change 0036, R3). It is read from the chassis and the
/// motherboard, which own the slots, and records nothing of its own: whether the place is filled, and whether what is in it is held, is asked of them.
/// </summary>
/// <param name="Takes">The kind of part the slot takes (<c>isa</c>, <c>drive-5.25</c>).</param>
/// <param name="Point">The slot's name, a point in the model (<c>slot.isa.1</c>).</param>
public readonly record struct Place(string Takes, string Point);
