using Xunit;
using System.Linq;
using Aspid.Meta.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Aspid.Meta.Tests;

public sealed class IncrementalityTests
{
    [Fact]
    public void UnrelatedEdit_ReusesCachedSteps()
    {
        var compilation = TestCompilation.Create(source:
            """
            using Aspid.Meta;

            public sealed class NoOpAttribute : MethodAspectAttribute
            {
                public override dynamic? OverrideMethod() => Meta.Proceed();
            }

            public sealed class Target
            {
                [NoOp]
                public int Get() => 1;

                public int Call() => Get();
            }
            """);

        var first = TestCompilation.RunGenerator(compilation);
        Assert.Empty(first.Diagnostics);

        var edit = CSharpSyntaxTree.ParseText("public static class Unrelated { }", TestCompilation.ParseOptions());
        var second = first.Driver.RunGenerators(compilation.AddSyntaxTrees(edit)).GetRunResult().Results.Single();

        foreach (var step in new[] { AspectGenerator.Steps.Templates, AspectGenerator.Steps.Calls, AspectGenerator.Steps.Options })
        {
            var reasons = second.TrackedSteps[step].SelectMany(static run => run.Outputs).Select(static output => output.Reason).ToArray();
            Assert.NotEmpty(reasons);
            Assert.All(reasons, reason => Assert.True(
                reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                $"Step '{step}' was {reason}."));
        }
    }
}
