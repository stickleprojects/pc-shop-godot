using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace PcShop.Analyzers;

/// <summary>
/// PCS0005: a Godot symbol in <c>src/Domain</c> or <c>src/Core</c> that is not one of the allowlisted value types. The plain
/// core runs without the engine; it may use Godot's vectors, boxes, colours and maths from the <c>GodotSharp</c> package and nothing else
/// (ADR 0001, Amendment 1; R20, AC26).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotAllowlistAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rule's id.</summary>
    public const string Id = "PCS0005";

    /// <summary>The core's folder, which the rule covers.</summary>
    public const string CoreFolder = "src/Core";

    /// <summary>The domain's folder (change 0031), part of the plain core, which the rule covers too.</summary>
    public const string DomainFolder = "src/Domain";

    /// <summary>The Godot value types the core may use (R20); <c>GodotAllowlistTests</c> in tests/Core holds a copy, and a test here pins this one's length.</summary>
    public static readonly ImmutableArray<string> Allowed = ImmutableArray.Create(
        "Vector2", "Vector2I", "Vector3", "Vector3I", "Vector4", "Basis", "Quaternion", "Transform2D", "Transform3D",
        "Aabb", "Rect2", "Rect2I", "Plane", "Color", "Colors", "Mathf");

    private const string GodotNamespace = "Godot";

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        "Godot type outside the allowlist",
        "{0} is a Godot type the plain core may not use; src/Domain and src/Core run without the engine and may use only Godot's value types (Vector2, Vector3, Aabb, Basis, Color, Mathf and the others on the allowlist)",
        "Standards",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "src/Domain and src/Core may use only the 16 allowlisted Godot value types (ADR 0001, Amendment 1).");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeName, SyntaxKind.IdentifierName, SyntaxKind.GenericName);
    }

    private static void AnalyzeName(SyntaxNodeAnalysisContext context)
    {
        var path = context.Node.SyntaxTree.FilePath;
        if (!SourcePaths.IsUnder(path, CoreFolder) && !SourcePaths.IsUnder(path, DomainFolder))
        {
            return;
        }

        var name = (SimpleNameSyntax)context.Node;
        if (name is IdentifierNameSyntax { IsVar: true })
        {
            return;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;
        var type = symbol switch
        {
            null => null,
            INamespaceSymbol => null,
            ITypeParameterSymbol => null,
            INamedTypeSymbol named => named,
            _ => symbol.ContainingType,
        };
        if (type is null || !IsGodot(type.ContainingNamespace) || Allowed.Contains(type.Name))
        {
            return;
        }

        if (symbol is not INamedTypeSymbol && IsMemberOfTypeNamedBeforeIt(context, name, type))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, name.Identifier.GetLocation(), type.Name));
    }

    /// <summary>True for <c>Type.Member</c>: the type's own name is reported, so the member is not reported again.</summary>
    private static bool IsMemberOfTypeNamedBeforeIt(SyntaxNodeAnalysisContext context, SimpleNameSyntax name, INamedTypeSymbol type) =>
        name.Parent is MemberAccessExpressionSyntax access
        && access.Name == name
        && context.SemanticModel.GetSymbolInfo(access.Expression, context.CancellationToken).Symbol is INamedTypeSymbol left
        && SymbolEqualityComparer.Default.Equals(left, type);

    private static bool IsGodot(INamespaceSymbol? ns)
    {
        while (ns is { IsGlobalNamespace: false })
        {
            if (ns.ContainingNamespace is { IsGlobalNamespace: true })
            {
                return string.Equals(ns.Name, GodotNamespace, StringComparison.Ordinal);
            }

            ns = ns.ContainingNamespace;
        }

        return false;
    }
}
