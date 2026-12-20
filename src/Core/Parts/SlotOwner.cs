using System.Collections.Generic;

namespace PcShop.Core.Parts;

/// <summary>The slots a part (or the case) offers, by name with the kind each takes, and which of them are filled so far in the job: what the job's entries are placed against.</summary>
/// <param name="Label">What the owner is called in an error (<c>the case 'at-desktop'</c>).</param>
/// <param name="Takes">The owner's slots by name, each with the kind of part it takes.</param>
/// <param name="Catalogue">Where the parts the job puts in them are read from.</param>
internal sealed record SlotOwner(string Label, IReadOnlyDictionary<string, string> Takes, PartCatalogue Catalogue)
{
    /// <summary>The slots already filled.</summary>
    public HashSet<string> Filled { get; } = [];
}
