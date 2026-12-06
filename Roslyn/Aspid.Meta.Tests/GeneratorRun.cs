using System.Linq;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;

namespace Aspid.Meta.Tests;

internal sealed record GeneratorRun(GeneratorDriver Driver, CSharpCompilation Output, ImmutableArray<Diagnostic> Diagnostics)
{
    public IEnumerable<string> DiagnosticIds =>
        Diagnostics.Select(static diagnostic => diagnostic.Id);

    public static GeneratorRun Create(GeneratorDriver driver, CSharpCompilation compilation)
    {
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);
        var diagnostics = generatorDiagnostics
            .Concat(output.GetDiagnostics())
            .Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error)
            .ToImmutableArray();

        return new GeneratorRun(driver, (CSharpCompilation)output, diagnostics);
    }

    public string? Source(string hintName) =>
        Driver.GetRunResult().Results.Single().GeneratedSources
            .Where(source => source.HintName == hintName)
            .Select(static source => source.SourceText.ToString())
            .SingleOrDefault();
}
