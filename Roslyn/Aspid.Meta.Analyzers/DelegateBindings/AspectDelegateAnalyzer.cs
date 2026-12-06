using Microsoft.CodeAnalysis;
using Aspid.Meta.Common.Symbols;
using System.Collections.Immutable;
using Aspid.Meta.Common.Descriptions;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Aspid.Meta.Analyzers.DelegateBindings;

/// <summary>
/// <see cref="DiagnosticAnalyzer"/> that reports delegate bindings that bypass method aspects.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AspectDelegateAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.DelegateBypassesInterception];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(analysisMode: GeneratedCodeAnalysisFlags.None);

        context.RegisterOperationAction(
            action: AnalyzeDelegateCreation,
            operationKinds: OperationKind.DelegateCreation);
    }

    private static void AnalyzeDelegateCreation(OperationAnalysisContext context)
    {
        var creation = (IDelegateCreationOperation)context.Operation;
        if (creation.Target is not IMethodReferenceOperation reference) return;
        if (!AspectSymbols.HasMethodAspects(reference.Method)) return;

        var diagnostic = Diagnostic.Create(
            descriptor: DiagnosticDescriptors.DelegateBypassesInterception,
            location: reference.Syntax.GetLocation(),
            messageArgs: reference.Method.Name);

        context.ReportDiagnostic(diagnostic);
    }
}
