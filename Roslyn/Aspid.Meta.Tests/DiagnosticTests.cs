using Xunit;
using System.Linq;

namespace Aspid.Meta.Tests;

public sealed class DiagnosticTests
{
    private const string NoOpAspect =
        """
        using Aspid.Meta;

        public sealed class NoOpAttribute : MethodAspectAttribute
        {
            public override dynamic? OverrideMethod() => Meta.Proceed();
        }
        """;

    [Fact]
    public void DelegateBinding_IsReported()
    {
        var compilation = TestCompilation.Create(
            $$"""
            {{NoOpAspect}}
            public sealed class Target
            {
                [NoOp]
                public void Act() { }

                public System.Action Bind() => Act;
            }
            """);

        Assert.Equal(["ASPMETA001"], TestCompilation.Analyze(compilation).Select(static d => d.Id));
    }

    [Fact]
    public void StaticTarget_IsUnsupported()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            $$"""
            {{NoOpAspect}}
            public static class Target
            {
                [NoOp]
                public static void Act() { }

                public static void Call() => Act();
            }
            """));

        Assert.Equal(["ASPMETA002"], run.DiagnosticIds);
    }

    [Fact]
    public void NestedTargetInFileLocalType_IsReportedAtCall()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            $$"""
            {{NoOpAspect}}
            file class Container
            {
                public sealed class Target
                {
                    [NoOp]
                    public void Act() { }

                    public void Call() => Act();
                }
            }
            """));

        Assert.Equal(["ASPMETA002"], run.DiagnosticIds);
    }

    [Fact]
    public void UnsupportedTemplateCode_IsReported()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            using Aspid.Meta;

            public sealed class BrokenAttribute : MethodAspectAttribute
            {
                public override dynamic? OverrideMethod()
                {
                    var value = new object();
                    return Meta.Proceed();
                }
            }

            public sealed class Target
            {
                [Broken]
                public void Act() { }

                public void Call() => Act();
            }
            """));

        Assert.Equal(["ASPMETA003"], run.DiagnosticIds);
    }

    [Fact]
    public void TemplateUsingPrivateType_IsReportedAtTemplate()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            using Aspid.Meta;

            public sealed class BrokenAttribute : MethodAspectAttribute
            {
                private sealed class Hidden { }

                public override dynamic? OverrideMethod()
                {
                    System.Collections.Generic.List<Hidden>? hidden = null;
                    return hidden;
                }
            }

            public sealed class Target
            {
                [Broken]
                public void Act() { }

                public void Call() => Act();
            }
            """));

        Assert.Equal(["ASPMETA003"], run.DiagnosticIds);
    }

    [Fact]
    public void TemplateCallingHelperWithPrivateTypeArgument_IsReportedAtTemplate()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            using Aspid.Meta;

            public static class Helper<T>
            {
                public static void Write() { }
            }

            public sealed class BrokenAttribute : MethodAspectAttribute
            {
                private sealed class Hidden { }

                public override dynamic? OverrideMethod()
                {
                    Helper<Hidden>.Write();
                    return Meta.Proceed();
                }
            }

            public sealed class Target
            {
                [Broken]
                public void Act() { }

                public void Call() => Act();
            }
            """));

        Assert.Equal(["ASPMETA003"], run.DiagnosticIds);
    }

    [Fact]
    public void DisabledInterceptors_AreReported()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            $$"""
            {{NoOpAspect}}
            public sealed class Target
            {
                [NoOp]
                public void Act() { }

                public void Call() => Act();
            }
            """,
            interceptors: false));

        Assert.Equal(["ASPMETA004"], run.DiagnosticIds);
    }

    [Fact]
    public void AspectWithoutCompiledTemplate_IsReported()
    {
        // The aspect assembly is compiled without the generator, so it exports no template.
        var library = TestCompilation.Emit(TestCompilation.Create(NoOpAspect, assemblyName: "Aspects"));
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            public sealed class Target
            {
                [NoOp]
                public void Act() { }

                public void Call() => Act();
            }
            """,
            references: library.Reference));

        Assert.Equal(["ASPMETA005"], run.DiagnosticIds);
    }
}
