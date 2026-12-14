using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace PcShop.Analyzers;

/// <summary>
/// PCS0001: a numeric literal other than 0, 1 and -1 outside a named constant. A value gets a name that
/// says why it is that value (R1, R8).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MagicNumberAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rule's id.</summary>
    public const string Id = "PCS0001";

    /// <summary>Attributes whose arguments are test-case data, not tuning values (R8, AC1c). Any other attribute is checked.</summary>
    private static readonly ImmutableHashSet<string> TestCaseAttributes =
        ImmutableHashSet.Create("TestCase", "InlineData", "DataRow", "TestCaseSource");

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        "Magic number",
        "The number {0} has no name: only 0, 1 and -1 may appear bare; give it a const or a static readonly field whose name says why it is that value",
        "Standards",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A numeric literal other than 0, 1 and -1 must be a named constant. Test-case attribute arguments are data and are allowed.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeLiteral, SyntaxKind.NumericLiteralExpression);
    }

    private static void AnalyzeLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        if (IsAllowedValue(literal.Token.Value) || IsExemptContext(literal))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, literal.GetLocation(), literal.Token.Text));
    }

    /// <summary>0, 1 and -1 (the literal is 1) in any numeric type, so <c>1.0f</c> counts.</summary>
    private static bool IsAllowedValue(object? value) => value switch
    {
        null => false,
        double d => d == 0 || d == 1,
        float f => f == 0 || f == 1,
        decimal m => m == 0 || m == 1,
        ulong u => u <= 1,
        _ => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture) is 0 or 1,
    };

    private static bool IsExemptContext(LiteralExpressionSyntax literal)
    {
        foreach (var ancestor in literal.Ancestors())
        {
            switch (ancestor)
            {
                case AttributeSyntax attribute:
                    return IsTestCaseAttribute(attribute);
                case EnumMemberDeclarationSyntax:
                    return true;
                case FieldDeclarationSyntax field:
                    return field.Modifiers.Any(SyntaxKind.ConstKeyword)
                        || (field.Modifiers.Any(SyntaxKind.StaticKeyword) && field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword));
                case LocalDeclarationStatementSyntax local:
                    return local.Modifiers.Any(SyntaxKind.ConstKeyword);
                case StatementSyntax:
                case MemberDeclarationSyntax:
                    return false;
            }
        }

        return false;
    }

    private static bool IsTestCaseAttribute(AttributeSyntax attribute)
    {
        var name = attribute.Name switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => attribute.Name.ToString(),
        };
        const string suffix = "Attribute";
        if (name.EndsWith(suffix, StringComparison.Ordinal))
        {
            name = name.Substring(0, name.Length - suffix.Length);
        }

        return TestCaseAttributes.Contains(name);
    }
}
