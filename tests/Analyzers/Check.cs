using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace PcShop.Analyzers.Tests;

/// <summary>Runs one analyzer over a source file with a given path, inside the real compiler (Microsoft.CodeAnalysis.Testing).</summary>
internal static class Check
{
    /// <summary>
    /// Compiles <paramref name="source"/> as the file <paramref name="path"/> and checks the analyzer reports exactly the
    /// diagnostics marked in it with <c>{|PCS0001:text|}</c>, plus any in <paramref name="extra"/>.
    /// </summary>
    public static Task Run<TAnalyzer>(string path, string source, params DiagnosticResult[] extra)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
            TestBehaviors = TestBehaviors.SkipGeneratedCodeCheck,
        };
        test.TestState.Sources.Add((path, source));
        test.ExpectedDiagnostics.AddRange(extra);
        return test.RunAsync();
    }

    /// <summary>An expected error with the given id, for tests that check the message or the severity.</summary>
    public static DiagnosticResult Error(string id) => new(id, DiagnosticSeverity.Error);
}
