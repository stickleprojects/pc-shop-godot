using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Xunit;

namespace PcShop.Analyzers.Tests;

/// <summary>PCS0001 (AC1, AC1b, AC1c, AC2).</summary>
public class MagicNumberTests
{
    private const string Path = "src/Core/Probe.cs";

    private static Task Run(string body, string path = Path) =>
        Check.Run<MagicNumberAnalyzer>(path, "using System;\nclass C\n{\n" + body + "\n}\n");

    [Fact]
    public void Severity_is_error_by_default()
    {
        var descriptor = Assert.Single(new MagicNumberAnalyzer().SupportedDiagnostics);
        Assert.Equal("PCS0001", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Error, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
    }

    [Fact]
    public Task A_plain_local_is_flagged() =>
        Run("void M() { var x = {|PCS0001:42|}; }");

    [Fact]
    public Task A_two_and_a_half_are_flagged() =>
        Run("void M() { var a = {|PCS0001:2|}; var b = {|PCS0001:0.5|}; var c = {|PCS0001:2.5f|}; }");

    [Fact]
    public Task Zero_one_and_minus_one_are_allowed_in_every_numeric_type() =>
        Run("void M() { var a = 0; var b = 1; var c = -1; var d = 1.0f; var e = 0.0; var f = 1m; var g = 0UL; var h = 1L; var i = -1.0; }");

    [Fact]
    public Task A_negative_number_is_flagged_by_its_magnitude() =>
        Run("void M() { var a = -{|PCS0001:3|}; }");

    [Fact]
    public Task Const_fields_and_const_locals_are_exempt() =>
        Run("const int Limit = 42;\nconst double Ratio = 2 * 0.5 + 3.14;\nvoid M() { const int Local = 7; }");

    [Fact]
    public Task Static_readonly_fields_are_exempt_but_plain_and_instance_fields_are_not() =>
        Run("static readonly int[] Table = { 4, 5 };\nstatic readonly TimeSpan Wait = TimeSpan.FromSeconds(5);\nstatic int plain = {|PCS0001:8|};\nreadonly int instance = {|PCS0001:9|};");

    [Fact]
    public Task Enum_members_are_exempt() =>
        Run("enum E { A = 5, B = 6 }");

    [Fact]
    public Task Expression_bodies_and_arguments_are_flagged() =>
        Run("int P => {|PCS0001:12|};\nvoid M() { Console.WriteLine({|PCS0001:13|}); }");

    [Fact]
    public Task A_lambda_in_a_static_readonly_field_is_checked() =>
        Run("static readonly Func<int> F = () => { return {|PCS0001:14|}; };");

    [Fact]
    public Task Property_initialisers_and_default_arguments_are_flagged() =>
        Run("int P { get; } = {|PCS0001:15|};\nvoid M(int a = {|PCS0001:16|}) { }");

    private const string AttributeClasses =
        "namespace Attrs { using System; "
        + "public class TestCaseAttribute : Attribute { public TestCaseAttribute(params object[] a) { } } "
        + "public class InlineDataAttribute : Attribute { public InlineDataAttribute(params object[] a) { } } "
        + "public class DataRowAttribute : Attribute { public DataRowAttribute(params object[] a) { } } "
        + "public class TestCaseSourceAttribute : Attribute { public TestCaseSourceAttribute(params object[] a) { } } }\n";

    [Theory]
    [InlineData("TestCase")]
    [InlineData("TestCaseAttribute")]
    [InlineData("InlineData")]
    [InlineData("DataRow")]
    [InlineData("TestCaseSource")]
    [InlineData("Attrs.TestCase")]
    public Task Test_case_attribute_arguments_are_data(string attribute) =>
        Check.Run<MagicNumberAnalyzer>(
            "tests/Core/ProbeTests.cs",
            "using Attrs;\nclass T { [" + attribute + "(3, 4)] public void Case(int a, int b) { } }\n" + AttributeClasses);

    [Fact]
    public Task The_same_literals_in_a_test_body_are_flagged() =>
        Check.Run<MagicNumberAnalyzer>(
            "tests/Core/ProbeTests.cs",
            "class T { void Body() { var a = {|PCS0001:3|}; var b = {|PCS0001:4|}; } }\n");

    [Fact]
    public Task Other_attributes_are_checked() =>
        Run("[Obsolete(\"x\", false)] [Timeout({|PCS0001:30000|})] void M() { }\n[AttributeUsage(AttributeTargets.All)] class TimeoutAttribute : Attribute { public TimeoutAttribute(int ms) { } }");

    [Fact]
    public Task An_attribute_with_an_unusual_name_node_is_still_read() =>
        Run("[global::System.Obsolete] void M() { }");
}
