using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace PcShop.Analyzers;

/// <summary>
/// PCS0002: <c>ISceneRunner.AwaitMillis</c> called outside the shared wait helper. A raw polling loop is silent when
/// it times out (the PR #15 wait-loop fault); <c>Wait.Until</c> throws, naming what it waited for (R2, AC3).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RawWaitAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rule's id.</summary>
    public const string Id = "PCS0002";

    /// <summary>The one file allowed to call <c>AwaitMillis</c>.</summary>
    public const string HelperFile = "tests/Game/Support/Wait.cs";

    private const string MethodName = "AwaitMillis";
    private const string RunnerType = "ISceneRunner";

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        "Raw wait",
        "A loop around AwaitMillis times out silently; call Wait.Until(runner, condition, timeout, what), which throws a TimeoutException naming what it waited for",
        "Standards",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Waits, in tests/Game and tests/InEngine alike, go through tests/Game/Support/Wait.cs, the only caller of ISceneRunner.AwaitMillis.");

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
        if (method.Name != MethodName || !IsRunner(method.ContainingType))
        {
            return;
        }

        if (SourcePaths.IsFile(context.Operation.Syntax.SyntaxTree.FilePath, HelperFile))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, context.Operation.Syntax.GetLocation()));
    }

    private static bool IsRunner(INamedTypeSymbol type) =>
        type.Name == RunnerType || type.AllInterfaces.Any(i => i.Name == RunnerType);
}
