using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PcShop.Core.Parts;

/// <summary>
/// Loads parts and their models by id (change 0034): the one loader of the tools and the tests. A part is <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> with its
/// <see cref="PartFile"/> and <see cref="ModelFile"/>. It is given how to read a part's files, or the folders to read them from (<see cref="FromFolders"/>).
/// </summary>
public sealed class PartLibrary
{
    /// <summary>The file a part's data is read from.</summary>
    public const string PartFile = "part.json";

    /// <summary>The file a part's model is read from.</summary>
    public const string ModelFile = "model.glb";

    private const int NamesInAnId = 3;

    private readonly Func<string, string, string?> _text;
    private readonly Func<string, string, byte[]?> _bytes;
    private readonly IReadOnlyList<string>? _roots;

    /// <summary>A library that reads a part's files through the functions it is given, each asked with the part's id and the file's name, and giving null when there is no such file.</summary>
    public PartLibrary(Func<string, string, string?> text, Func<string, string, byte[]?> bytes)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(bytes);
        _text = text;
        _bytes = bytes;
    }

    private PartLibrary(IReadOnlyList<string> roots)
        : this((id, file) => Read(roots, id, file, File.ReadAllText), (id, file) => Read(roots, id, file, File.ReadAllBytes)) => _roots = roots;

    /// <summary>A catalogue of the library's parts, which checks each piece against its part's model.</summary>
    public PartCatalogue Catalogue => new(Data, Model);

    /// <summary>The ids of the parts in the folders, in order; only a library made by <see cref="FromFolders"/> can list them.</summary>
    public IReadOnlyList<string> Ids
    {
        get
        {
            var roots = _roots ?? throw new InvalidOperationException("only a library made from folders can list its parts");
            return roots.Where(Directory.Exists)
                .SelectMany(root => Directory.EnumerateFiles(root, PartFile, SearchOption.AllDirectories)
                    .Select(file => Path.GetRelativePath(root, Path.GetDirectoryName(file)!).Split(Path.DirectorySeparatorChar)))
                .Where(names => names.Length == NamesInAnId)
                .Select(names => string.Join(PartId.Separator, names))
                .Distinct()
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();
        }
    }

    /// <summary>
    /// The library in the folders <paramref name="roots"/>. A part's folder is found as the game finds it (<see cref="PartFolders"/>): a part in two folders is an
    /// <see cref="InvalidDataException"/> that names both, when it is read.
    /// </summary>
    public static PartLibrary FromFolders(IEnumerable<string> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        return new PartLibrary(roots.Select(Path.GetFullPath).ToList());
    }

    /// <summary>The text of the part's <see cref="PartFile"/>, or null when there is no such part.</summary>
    public string? Data(string id) => _text(id, PartFile);

    /// <summary>The bounds of the part's model, or null when it has none; a model that cannot be read is an <see cref="InvalidDataException"/>.</summary>
    public GlbBounds? Model(string id)
    {
        if (_bytes(id, ModelFile) is not { } bytes)
        {
            return null;
        }

        var bounds = GlbBounds.Read(bytes, id);
        return bounds.IsValid ? bounds.Value : throw new InvalidDataException(bounds.Error);
    }

    // The part's file, from the one folder that has the part; null when no folder has it, or it has not this file.
    private static T? Read<T>(IReadOnlyList<string> roots, string id, string file, Func<string, T> read)
        where T : class
    {
        var found = PartFolders.Find(id, roots, folder => File.Exists(Path.Combine(folder, PartFile)));
        if (!found.IsValid)
        {
            throw new InvalidDataException(found.Error);
        }

        var path = found.Value is null ? null : Path.Combine(found.Value, file);
        return path is not null && File.Exists(path) ? read(path) : null;
    }
}
