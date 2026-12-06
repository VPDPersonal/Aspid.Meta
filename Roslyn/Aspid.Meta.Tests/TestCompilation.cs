using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Aspid.Meta.Generators;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Aspid.Meta.Analyzers.DelegateBindings;

namespace Aspid.Meta.Tests;

internal static class TestCompilation
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> _framework = new(static () =>
    {
        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is not string assemblies)
            throw new InvalidOperationException("The test host did not provide trusted platform assemblies.");

        return [.. assemblies
            .Split(Path.PathSeparator)
            .Select<string, MetadataReference>(static path => MetadataReference.CreateFromFile(path))];
    });

    // The runtime API of the Unity package, compiled from its sources.
    private static readonly Lazy<EmittedAssembly> _runtime = new(static () =>
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Runtime");
        var trees = Directory
            .EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Select(static path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), ParseOptions(), path));

        return Emit(CSharpCompilation.Create("Aspid.Meta", trees, _framework.Value, CompilationOptions()));
    });

    // A log that templates write to, so tests can observe what intercepted code does.
    private static readonly Lazy<EmittedAssembly> _log = new(static () =>
    {
        const string source =
            """
            public static class Log
            {
                public static readonly System.Collections.Generic.List<string> Lines = new();
                public static void Write(string line) => Lines.Add(line);
            }
            """;

        var tree = CSharpSyntaxTree.ParseText(source, ParseOptions());
        return Emit(CSharpCompilation.Create("Log", [tree], _framework.Value, CompilationOptions()));
    });

    public static ImmutableArray<MetadataReference> References =>
        [.. _framework.Value, _runtime.Value.Reference, _log.Value.Reference];

    public static CSharpParseOptions ParseOptions(bool interceptors = true)
    {
        var options = new CSharpParseOptions(LanguageVersion.Latest);
        return interceptors
            ? options.WithFeatures([KeyValuePair.Create("InterceptorsNamespaces", "Aspid.Meta.Interceptors")])
            : options;
    }

    public static CSharpCompilationOptions CompilationOptions() =>
        new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);

    public static CSharpCompilation Create(
        string source,
        string assemblyName = "Tests",
        bool interceptors = true,
        params MetadataReference[] references)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseOptions(interceptors), $"{assemblyName}.cs");
        return CSharpCompilation.Create(
            assemblyName,
            [tree],
            [.. References, .. references],
            CompilationOptions());
    }

    public static GeneratorRun RunGenerator(CSharpCompilation compilation)
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new AspectGenerator().AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)compilation.SyntaxTrees.First().Options,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        return GeneratorRun.Create(driver, compilation);
    }

    public static ImmutableArray<Diagnostic> Analyze(Compilation compilation) =>
        compilation
            .WithAnalyzers([new AspectDelegateAnalyzer()])
            .GetAnalyzerDiagnosticsAsync()
            .GetAwaiter()
            .GetResult();

    public static EmittedAssembly Emit(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        if (!result.Success)
        {
            var errors = string.Join(Environment.NewLine, result.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error));
            throw new InvalidOperationException($"Compilation of {compilation.AssemblyName} failed:{Environment.NewLine}{errors}");
        }

        var name = compilation.AssemblyName
            ?? throw new InvalidOperationException("A test assembly must have a name.");
        var image = stream.ToArray();
        return new EmittedAssembly(name, image, MetadataReference.CreateFromImage(image));
    }

    public static IReadOnlyList<string> Run(EmittedAssembly program, params EmittedAssembly[] dependencies)
    {
        var context = new IsolatedContext([_runtime.Value, _log.Value, .. dependencies, program]);
        try
        {
            var entry = context.LoadFromAssemblyName(new AssemblyName(program.Name));
            var run = entry.GetType("Program")?.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
                ?? throw new InvalidOperationException($"Test assembly '{program.Name}' has no public static Program.Run method.");
            run.Invoke(null, null);

            var log = context.LoadFromAssemblyName(new AssemblyName("Log"));
            return log.GetType("Log")?.GetField("Lines")?.GetValue(null) is IEnumerable<string> lines
                ? [.. lines]
                : throw new InvalidOperationException("The test log assembly has no Log.Lines collection.");
        }
        finally
        {
            context.Unload();
        }
    }

    private sealed class IsolatedContext(IEnumerable<EmittedAssembly> assemblies) : AssemblyLoadContext(isCollectible: true)
    {
        private readonly Dictionary<string, EmittedAssembly> _assemblies = assemblies.ToDictionary(static assembly => assembly.Name);

        protected override Assembly? Load(AssemblyName name)
        {
            if (name.Name is not { } key || !_assemblies.TryGetValue(key, out var assembly)) return null;

            using var stream = new MemoryStream(assembly.Image);
            return LoadFromStream(stream);
        }
    }
}
