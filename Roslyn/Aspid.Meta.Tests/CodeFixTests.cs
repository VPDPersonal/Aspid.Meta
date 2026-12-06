using Xunit;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CodeActions;
using Aspid.Meta.Analyzers.DelegateBindings;

namespace Aspid.Meta.Tests;

public sealed class CodeFixTests
{
    [Theory]
    [InlineData("Target", "HandleAct")]
    [InlineData("HandleAct", "HandleAct2")]
    public async Task WrapperFix_RebindsSubscriptionAndUnsubscription(string className, string wrapperName)
    {
        var source =
            $$"""
            using Aspid.Meta;

            public sealed class NoOpAttribute : MethodAspectAttribute
            {
                public override dynamic? OverrideMethod() => Meta.Proceed();
            }

            public sealed class {{className}}
            {
                public event System.Action? Changed;

                [NoOp]
                private void Act() { }

                public void Subscribe() => Changed += Act;

                public void Unsubscribe() => Changed -= Act;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = workspace.CurrentSolution
            .AddProject("Tests", "Tests", LanguageNames.CSharp)
            .WithMetadataReferences(TestCompilation.References)
            .WithParseOptions(TestCompilation.ParseOptions())
            .WithCompilationOptions(TestCompilation.CompilationOptions())
            .AddDocument("Target.cs", source);

        var compilation = await document.Project.GetCompilationAsync();
        Assert.NotNull(compilation);
        var diagnostic = TestCompilation.Analyze(compilation).First();

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None);
        await new AspectWrapperFix().RegisterCodeFixesAsync(context);

        var operations = await Assert.Single(actions).GetOperationsAsync(CancellationToken.None);
        var solution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var fixedDocument = solution.GetDocument(document.Id);
        Assert.NotNull(fixedDocument);
        var fixedText = (await fixedDocument.GetTextAsync()).ToString();

        Assert.Contains($"Changed += this.{wrapperName};", fixedText);
        Assert.Contains($"Changed -= this.{wrapperName};", fixedText);
        Assert.Contains($"private void {wrapperName}() => this.@Act();", fixedText);

        var fixedCompilation = await fixedDocument.Project.GetCompilationAsync();
        Assert.NotNull(fixedCompilation);
        Assert.Empty(fixedCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        Assert.Empty(TestCompilation.Analyze(fixedCompilation));
    }
}
