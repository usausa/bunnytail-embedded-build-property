namespace BunnyTail.EmbeddedBuildProperty.Tests;

using System.Collections.Generic;
using System.Text;

using BunnyTail.EmbeddedBuildProperty.Generator;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using SourceGenerateHelper.Testing;

internal static class GeneratorTestHelper
{
    private const string EmptySource = "// no user code";

    private static GeneratorTestRunner CreateRunner(string? values, string? className = null, string? rootNamespace = null)
    {
        var runner = GeneratorTestRunner
            .For<BuildPropertyGenerator>()
            .WithDiagnosticPrefix("BTBP");

        if (rootNamespace is not null)
        {
            runner.WithGlobalOption("build_property.RootNamespace", rootNamespace);
        }

        if (className is not null)
        {
            runner.WithGlobalOption("build_property.EmbeddedPropertyClass", className);
        }

        if (values is not null)
        {
            runner.WithGlobalOption("build_property._EmbeddedPropertyValues", Convert.ToBase64String(Encoding.UTF8.GetBytes(values)));
        }

        return runner;
    }

    public static IReadOnlyList<Diagnostic> GetDiagnostics(string? values, string? className = null, string? rootNamespace = null) =>
        CreateRunner(values, className, rootNamespace).GetDiagnostics(EmptySource);

    public static IReadOnlyList<Diagnostic> GetDiagnosticsAll(string? values, string? className = null, string? rootNamespace = null) =>
        CreateRunner(values, className, rootNamespace).GetDiagnosticsAll(EmptySource);

    public static string GetGeneratedSource(string? values, string? className = null, string? rootNamespace = null) =>
        CreateRunner(values, className, rootNamespace).GetGeneratedSource(EmptySource);

    public static IReadOnlyList<string> GetProblemIds(string? values) =>
        [.. CreateRunner(values).GetProblems(EmptySource).Select(static x => x.Id)];

    public static GeneratorTestResult Run(string? values, string source, string? className = null, string? rootNamespace = null) =>
        CreateRunner(values, className, rootNamespace).Run(source);

    public static GeneratorTestResult RunWithCSharp7(string? values, string? rootNamespace) =>
        CreateRunner(values, rootNamespace: rootNamespace)
            .WithLanguageVersion(LanguageVersion.CSharp7_3)
            .WithNullableContext(NullableContextOptions.Disable)
            .Run(EmptySource);

    public static GeneratorTestResult RunWithTracking(string? values) =>
        CreateRunner(values).WithTracking().Run(EmptySource);

    public static object? GetConstValue(GeneratorTestResult result, string name) =>
        result.OutputCompilation.GetTypeByMetadataName("EmbeddedProperty")!.GetMembers(name).OfType<IFieldSymbol>().Single().ConstantValue;
}
