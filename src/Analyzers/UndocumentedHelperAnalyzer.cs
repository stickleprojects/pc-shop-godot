using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace PcShop.Analyzers;

/// <summary>
/// PCS0004: a non-private member without an XML doc comment in <c>tests/Game/Support/</c> or <c>tests/InEngine/Support/</c>, where the shared test
/// helpers live and engineers look first for the right thing to reach for (R5, AC7).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UndocumentedHelperAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rule's id.</summary>
    public const string Id = "PCS0004";

    /// <summary>The folder of the shared test helpers.</summary>
    public const string SupportFolder = "tests/Game/Support";

    /// <summary>The same folder in the test project of change 0031, where the helpers move to.</summary>
    public const string GameTestsSupportFolder = "tests/InEngine/Support";

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        "Undocumented helper",
        "{0} is a shared test helper without an XML doc comment; say what it is for and, for a value, why it is that value",
        "Standards",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Every non-private member in tests/Game/Support/ and tests/InEngine/Support/ has an XML doc comment.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            AnalyzeMember,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.IndexerDeclaration,
            SyntaxKind.FieldDeclaration,
            SyntaxKind.EventFieldDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.EnumMemberDeclaration);
    }

    private static void AnalyzeMember(SyntaxNodeAnalysisContext context)
    {
        var path = context.Node.SyntaxTree.FilePath;
        if (!SourcePaths.IsUnder(path, SupportFolder) && !SourcePaths.IsUnder(path, GameTestsSupportFolder))
        {
            return;
        }

        if (HasDocComment(context.Node))
        {
            return;
        }

        foreach (var symbol in DeclaredSymbols(context))
        {
            if (!symbol.IsImplicitlyDeclared && !IsHidden(symbol))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, NameLocation(context.Node, symbol), symbol.Name));
            }
        }
    }

    private static ImmutableArray<ISymbol> DeclaredSymbols(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is BaseFieldDeclarationSyntax fields)
        {
            return fields.Declaration.Variables
                .Select(v => context.SemanticModel.GetDeclaredSymbol(v, context.CancellationToken))
                .OfType<ISymbol>()
                .ToImmutableArray();
        }

        var symbol = context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
        return symbol is null ? ImmutableArray<ISymbol>.Empty : ImmutableArray.Create(symbol);
    }

    /// <summary>True for a private member, and for anything inside a private type, which no other file can reach.</summary>
    private static bool IsHidden(ISymbol symbol)
    {
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility == Accessibility.Private)
            {
                return true;
            }
        }

        return false;
    }

    private static Location NameLocation(SyntaxNode node, ISymbol symbol) =>
        symbol.Locations.FirstOrDefault(l => l.IsInSource && node.Span.Contains(l.SourceSpan)) ?? node.GetLocation();

    /// <summary>True when the member's leading trivia holds a <c>///</c> or <c>/** */</c> comment (also read when the compiler runs without documentation parsing).</summary>
    private static bool HasDocComment(SyntaxNode node) =>
        node.GetLeadingTrivia().Any(t =>
            t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
            || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)
            || (t.IsKind(SyntaxKind.SingleLineCommentTrivia) && t.ToString().StartsWith("///", System.StringComparison.Ordinal))
            || (t.IsKind(SyntaxKind.MultiLineCommentTrivia) && t.ToString().StartsWith("/**", System.StringComparison.Ordinal)));
}
