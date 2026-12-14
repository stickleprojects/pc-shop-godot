using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace PcShop.Analyzers;

/// <summary>
/// PCS0003: a scene lookup called directly in a test. A lookup that returns null leads to a <c>!</c> or a vague
/// failure; <c>Nodes</c> throws, naming the node, its type and where it looked (R17, AC23). Covers the lookups in the
/// <c>Godot</c> namespace and GdUnit4's scene-runner lookup, <c>ISceneRunner.FindChild</c> (the only node lookup on that
/// interface in GdUnit4 api 5.1.0-rc7).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DirectLookupAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rule's id.</summary>
    public const string Id = "PCS0003";

    /// <summary>The one file allowed to call the lookups.</summary>
    public const string HelperFile = "tests/Game/Support/Nodes.cs";

    private const string TestsFolder = "tests";

    private static readonly ImmutableHashSet<string> Lookups = ImmutableHashSet.Create(
        "FindChild", "FindChildren", "GetNode", "GetNodeOrNull", "GetNodesInGroup");

    private const string SceneRunnerType = "GdUnit4.ISceneRunner";

    private const string SceneRunnerLookup = "FindChild";

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        "Direct scene lookup",
        "{0} returns null or a wrong type without saying where it looked; find nodes in tests through Nodes.Find or Nodes.FindAll, which throw naming the node, its type and the root searched",
        "Standards",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Tests find nodes through tests/Game/Support/Nodes.cs, which fails loudly.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        var isGodotLookup = Lookups.Contains(method.Name) && method.ContainingNamespace?.ToDisplayString() == "Godot";
        var isRunnerLookup = method.Name == SceneRunnerLookup && method.ContainingType?.ToDisplayString() == SceneRunnerType;
        if (!isGodotLookup && !isRunnerLookup)
        {
            return;
        }

        var path = context.Operation.Syntax.SyntaxTree.FilePath;
        if (!SourcePaths.IsUnder(path, TestsFolder) || SourcePaths.IsFile(path, HelperFile))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, context.Operation.Syntax.GetLocation(), method.Name));
    }
}
