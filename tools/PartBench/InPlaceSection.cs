using System.Collections.Immutable;

using PcShop.Core;

namespace PcShop.Tools;

/// <summary>What the report says of the part in place: the picture files it links, or the reason there are none.</summary>
/// <param name="Files">The picture files in the in-place folder, linked in this order; empty for none.</param>
/// <param name="Reason">The line written when there are no files.</param>
public sealed record InPlaceSection(ImmutableSortedSet<string> Files, string Reason);
