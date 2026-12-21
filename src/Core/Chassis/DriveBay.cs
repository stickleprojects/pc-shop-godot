using PcShop.Domain.Parts;

namespace PcShop.Core.Chassis;

/// <summary>A drive bay of the case as the job leaves it: the kind of drive it takes, its slot point, and what is in it (a drive, or a cage holding drives); null when it is empty.</summary>
/// <param name="Takes">The kind of part the bay takes (<c>drive-5.25</c>).</param>
/// <param name="Point">The bay's slot point in the case's model (<c>slot.bay_525_upper</c>).</param>
/// <param name="Part">What is in the bay at the start, or null.</param>
public sealed record DriveBay(string Takes, string Point, IPart? Part);
