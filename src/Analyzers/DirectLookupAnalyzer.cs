using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace PcShop.Analyzers;

/// <summary>
/// PCS0003: a scene lookup called directly in a test. A lookup that returns null leads to a <c>!</c> or a vague
/// failure; <c>Nodes</c> throws, naming the node, its type and where it looked (R17, AC23). Covers the lookups in the
/// <c>Godot</c> namespace and GdUnit4's scene-runner lookup, <c>ISceneRunner.FindChild</c> (the only node lookup on that
/// interface in GdUnit4 api 5.1.0-rc7). It also reports the null-forgiving <c>!</c> applied to a call whose declared
/// return type is a nullable reference type deriving from <c>Godot.Node</c> (<c>ScrewView.Of(x)!</c>,
/// <c>GetNodeOrNull&lt;T&gt;(...)!</c>): a lookup that may find nothing, silenced instead of made to fail loudly.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DirectLookupAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rule's id.</summary>
    public const string Id = "PCS0003";

    /// <summary>The one file allowed to call the lookups.</summary>
    public const string HelperFile = "tests/Game/Support/Nodes.cs";

    private const string TestsFolder = "tests";

    private const string GameTestsFolder = "game.tests";

    private static readonly ImmutableHashSet<string> Lookups = ImmutableHashSet.Create(
        "FindChild", "FindChildren", "GetNode", "GetNodeOrNull", "GetNodesInGroup");

    private const string SceneRunnerType = "GdUnit4.ISceneRunner";

    private const string SceneRunnerLookup = "FindChild";

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        "Direct scene lookup",
        "{0}; find nodes in tests through Nodes.Find, Nodes.FindAll or Nodes.InGroup (or a Nodes helper such as Nodes.ScrewViewOf), which throw naming the node, its type and the root searched",
        "Standards",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Tests, in tests/Game and game.tests alike, find nodes through tests/Game/Support/Nodes.cs, which fails loudly.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        context.RegisterSyntaxNodeAction(AnalyzeBang, SyntaxKind.SuppressNullableWarningExpression);
    }

    private static bool IsFlaggedLookup(IMethodSymbol method)
    {
        var isGodotLookup = Lookups.Contains(method.Name) && method.ContainingNamespace?.ToDisplayString() == "Godot";
        var isRunnerLookup = method.Name == SceneRunnerLookup && method.ContainingType?.ToDisplayString() == SceneRunnerType;
        return isGodotLookup || isRunnerLookup;
    }

    private static bool IsInScope(string path) =>
        (SourcePaths.IsUnder(path, TestsFolder) || SourcePaths.IsUnder(path, GameTestsFolder)) && !SourcePaths.IsFile(path, HelperFile);

    private static bool IsNode(ITypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
        {
            if (at.Name == "Node" && at.ContainingNamespace?.ToDisplayString() == "Godot")
            {
                return true;
            }
        }

        return false;
    }

    private static void AnalyzeBang(SyntaxNodeAnalysisContext context)
    {
        var bang = (PostfixUnaryExpressionSyntax)context.Node;
        if (!IsInScope(bang.SyntaxTree.FilePath))
        {
            return;
        }

        var operand = bang.Operand;
        while (operand is ParenthesizedExpressionSyntax parenthesized)
        {
            operand = parenthesized.Expression;
        }

        if (operand is not InvocationExpressionSyntax call
            || context.SemanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol is not IMethodSymbol method
            || IsFlaggedLookup(method)
            || method.ReturnType.NullableAnnotation != NullableAnnotation.Annotated
            || !IsNode(method.ReturnType))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, bang.GetLocation(), $"{method.Name} may return no node, and ! hides which lookup failed"));
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (!IsFlaggedLookup(method) || !IsInScope(context.Operation.Syntax.SyntaxTree.FilePath))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, context.Operation.Syntax.GetLocation(), $"{method.Name} returns null or a wrong type without saying where it looked"));
    }
}
