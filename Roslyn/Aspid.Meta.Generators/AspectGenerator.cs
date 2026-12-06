using Microsoft.CodeAnalysis;
using System.Diagnostics.CodeAnalysis;
using Aspid.Meta.Generators.Templates;
using Aspid.Meta.Generators.Interceptors;

namespace Aspid.Meta.Generators;

/// <summary>
/// Compiles the templates of aspects declared in the current assembly and intercepts direct calls to methods with aspects.
/// </summary>
[Generator(LanguageNames.CSharp)]
[SuppressMessage(category: "ReSharper", checkId: "NullableWarningSuppressionIsUsed")]
public sealed class AspectGenerator : IIncrementalGenerator
{

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var templateResults = context.SyntaxProvider
            .CreateSyntaxProvider(TemplateDiscovery.IsCandidate, TemplateDiscovery.Discover)
            .Where(static result => !result.IsEmpty)
            .WithTrackingName(Steps.Templates);

        var callResults = context.SyntaxProvider
            .CreateSyntaxProvider(InterceptionDiscovery.IsCandidate, InterceptionDiscovery.Discover)
            .Where(static result => !result.IsEmpty)
            .WithTrackingName(Steps.Calls);

        context.RegisterSourceOutput(
            templateResults.Where(static result => result.Error is not null),
            static (output, result) => output.ReportDiagnostic(result.Error!.ToDiagnostic()));

        context.RegisterSourceOutput(
            callResults.Where(static result => result.Error is not null),
            static (output, result) => output.ReportDiagnostic(result.Error!.ToDiagnostic()));

        var templates = templateResults
            .Where(static result => result.Value is not null)
            .Select(static (result, _) => result.Value!)
            .Collect();

        var calls = callResults
            .Where(static result => result.Value is not null)
            .Select(static (result, _) => result.Value!)
            .Collect();

        var options = context.ParseOptionsProvider
            .Select(static (parseOptions, _) => InterceptorOptions.IsEnabled(parseOptions))
            .Combine(context.CompilationProvider.Select(static (compilation, _) => InterceptorOptions.NeedsAttribute(compilation)))
            .Select(static (pair, _) => new InterceptorOptions(Enabled: pair.Left, NeedsLocationAttribute: pair.Right))
            .WithTrackingName(Steps.Options);

        context.RegisterSourceOutput(templates, TemplateMetadataWriter.Write);
        context.RegisterSourceOutput(
            calls.Combine(templates).Combine(options),
            static (output, input) => InterceptorWriter.Write(output, input.Left.Left, input.Left.Right, input.Right));
    }

    /// <summary>
    /// Tracking names for the incremental generator steps.
    /// </summary>
    public static class Steps
    {
        /// <summary>
        /// Tracks the discovery and compilation of local aspect templates.
        /// </summary>
        public const string Templates = nameof(Templates);

        /// <summary>
        /// Tracks the discovery of intercepted call sites.
        /// </summary>
        public const string Calls = nameof(Calls);

        /// <summary>
        /// Tracks compiler features and availability of the location attribute.
        /// </summary>
        public const string Options = nameof(Options);
    }
}
