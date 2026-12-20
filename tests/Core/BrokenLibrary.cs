using System;
using System.IO;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>
/// A library folder built for a test, named <c>broken</c>, with sound parts and parts that are wrong in one way each: no <c>build.py</c>, no <c>part.json</c>, data that does not
/// load, a part too deep in the folders, and slots whose point faces the wrong way, is missing from the model or is missing from the data. It lives in a temporary folder.
/// </summary>
internal sealed class BrokenLibrary : IDisposable
{
    private readonly string _root;

    private BrokenLibrary(string root) => _root = root;

    /// <summary>The library's folder, <c>.../broken</c>.</summary>
    public string Folder => Path.Combine(_root, "broken");

    /// <summary>Builds the library in a new temporary folder; the caller disposes it.</summary>
    public static BrokenLibrary Make()
    {
        var library = new BrokenLibrary(Path.Combine(Path.GetTempPath(), "pcshop-broken-" + Guid.NewGuid().ToString("N")));
        const string Fan = "{ \"name\": \"Fan\", \"fits\": \"fan\", \"volumeDb\": 1 }";
        library.Part("fan/sound", Fan, build: true, model: Model("fan"));
        library.Part("fan/no-build", Fan, build: false, model: Model("fan"));
        library.Part("fan/no-data", null, build: true, model: Model("fan"));
        library.Part("fan/bad-data", "{ \"name\": \"Fan\", \"fits\": \"fan\" }", build: true, model: Model("fan"));
        library.Part("fan/too-deep/extra", Fan, build: true, model: Model("fan"));

        const string Bay = "{ \"point\": \"slot.bay_525_upper\", \"takes\": \"drive-5.25\" }";
        string CaseWith(string slots) => $"{{ \"name\": \"Case\", \"noiseReductionDb\": 1, \"slots\": [{slots}] }}";
        library.Part("case/right-way", CaseWith(Bay), build: true, model: Model("case", ("slot.bay_525_upper", TinyGlb.QuarterTurnAboutX)));
        library.Part("case/turned-wrong", CaseWith(Bay), build: true, model: Model("case", ("slot.bay_525_upper", null)));
        library.Part("case/point-missing", CaseWith(Bay), build: true, model: Model("case"));
        library.Part("case/slot-undeclared", CaseWith("{ \"point\": \"slot.bay_35\", \"takes\": \"drive-3.5\" }"), build: true, model: Model("case", ("slot.bay_35", TinyGlb.QuarterTurnAboutX), ("slot.bay_525_upper", TinyGlb.QuarterTurnAboutX)));
        library.Part("case/odd-slot", CaseWith("{ \"point\": \"slot.cpu\", \"takes\": \"cpu\" }"), build: true, model: Model("case", ("slot.cpu", null)));
        return library;
    }

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static Action<string> Model(string label, params (string Name, double[]? Rotation)[] points) =>
        path => TinyGlb.Write(path, label, [(label, null), .. points]);

    private void Part(string path, string? data, bool build, Action<string> model)
    {
        var folder = Path.Combine(Folder, path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(folder);
        if (data is not null)
        {
            File.WriteAllText(Path.Combine(folder, "part.json"), data);
        }

        if (build)
        {
            File.WriteAllText(Path.Combine(folder, "build.py"), "# a fixture\n");
        }

        model(Path.Combine(folder, "model.glb"));
    }
}
