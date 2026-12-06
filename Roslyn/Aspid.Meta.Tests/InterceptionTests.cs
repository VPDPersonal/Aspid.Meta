using Xunit;
using Aspid.Meta.Generators.Templates;
using Aspid.Meta.Generators.Interceptors;

namespace Aspid.Meta.Tests;

public sealed class InterceptionTests
{
    private const string TraceAspect =
        """
        using Aspid.Meta;

        public sealed class TraceAttribute : MethodAspectAttribute
        {
            public override dynamic? OverrideMethod()
            {
                Log.Write($"Trace: {Meta.Target.Type.Name}.{Meta.Target.Method.Name}");
                return Meta.Proceed();
            }
        }
        """;

    [Theory]
    [InlineData("checked((byte)result)", 256, "42")]
    [InlineData("unchecked((byte)result)", 256, "0")]
    [InlineData("checked(-result)", int.MinValue, "42")]
    [InlineData("unchecked(-result)", int.MinValue, "-2147483648")]
    [InlineData("checked(result + 1)", int.MaxValue, "42")]
    [InlineData("unchecked(result + 1)", int.MaxValue, "-2147483648")]
    public void Template_PreservesOverflowContext(string expression, int value, string expected)
    {
        var compilation = TestCompilation.Create(
            $$"""
            using Aspid.Meta;

            public sealed class ConvertAttribute : MethodAspectAttribute
            {
                public override dynamic? OverrideMethod()
                {
                    try
                    {
                        var result = (int)Meta.Proceed();
                        return {{expression}};
                    }
                    catch (System.OverflowException)
                    {
                        return 42;
                    }
                }
            }

            public sealed class Target
            {
                [Convert]
                public int Get() => {{value}};
            }

            public static class Program
            {
                public static void Run() => Log.Write(new Target().Get().ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            """);

        foreach (var checkOverflow in new[] { false, true })
        {
            var run = TestCompilation.RunGenerator(compilation.WithOptions(compilation.Options.WithOverflowChecks(checkOverflow)));

            Assert.Empty(run.Diagnostics);
            Assert.Equal([expected], TestCompilation.Run(TestCompilation.Emit(run.Output)));
        }
    }

    [Theory]
    [InlineData("1", "[Numeric(3)]", "long:1")]
    [InlineData("initial", "[Numeric(3)]", "long:3")]
    [InlineData("initial", "[Numeric(3, Value = 5)]", "long:5")]
    public void Setting_PreservesDeclaredTypeInHelperOverload(string initializer, string attribute, string expected)
    {
        var compilation = TestCompilation.Create(
            $$"""
            using Aspid.Meta;

            public static class Helper
            {
                public static void Write(int value) => Log.Write($"int:{value}");

                public static void Write(long value) => Log.Write($"long:{value}");
            }

            public sealed class NumericAttribute(int initial) : MethodAspectAttribute
            {
                public long Value { get; set; } = {{initializer}};

                public override dynamic? OverrideMethod()
                {
                    Helper.Write(Value);
                    return Meta.Proceed();
                }

                public int Initial => initial;
            }

            public sealed class Target
            {
                {{attribute}}
                public void Act() { }
            }

            public static class Program
            {
                public static void Run() => new Target().Act();
            }
            """);

        var run = TestCompilation.RunGenerator(compilation);
        Assert.Empty(run.Diagnostics);
        Assert.Equal([expected], TestCompilation.Run(TestCompilation.Emit(run.Output)));
    }

    [Fact]
    public void Template_RunsBeforePrivateMethod_AndPreservesResult()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            $$"""
            {{TraceAspect}}
            public sealed class Counter
            {
                private int _count;

                [Trace]
                private int Increment() => ++_count;

                public void CountTwice()
                {
                    Increment();
                    Log.Write($"Count: {Increment()}");
                }
            }

            public static class Program
            {
                public static void Run() => new Counter().CountTwice();
            }
            """));

        Assert.Empty(run.Diagnostics);
        Assert.Contains("UnsafeAccessor", run.Source(InterceptorWriter.HintName));
        Assert.Equal(
            ["Trace: Counter.Increment", "Trace: Counter.Increment", "Count: 2"],
            TestCompilation.Run(TestCompilation.Emit(run.Output)));
    }

    [Fact]
    public void Aspects_RunInDeclarationOrder_WithArgumentsAndSettings()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            using Aspid.Meta;

            public sealed class OuterAttribute(string name) : MethodAspectAttribute
            {
                public int Priority { get; set; } = 1;

                public override dynamic? OverrideMethod()
                {
                    Log.Write($"{name}:{Priority}:before");
                    var result = Meta.Proceed();
                    Log.Write($"{name}:after");
                    return result;
                }
            }

            public sealed class InnerAttribute : MethodAspectAttribute
            {
                public bool Enabled { get; set; } = true;

                public override dynamic? OverrideMethod()
                {
                    if (Enabled)
                        Log.Write("inner");
                    return Meta.Proceed();
                }
            }

            public sealed class Target
            {
                [Outer("outer", Priority = 5)]
                [Inner(Enabled = false)]
                public void Act() => Log.Write("act");
            }

            public static class Program
            {
                public static void Run() => new Target().Act();
            }
            """));

        Assert.Empty(run.Diagnostics);
        Assert.DoesNotContain("\"inner\"", run.Source(InterceptorWriter.HintName));
        Assert.Equal(["outer:5:before", "act", "outer:after"], TestCompilation.Run(TestCompilation.Emit(run.Output)));
    }

    [Fact]
    public void Template_CanReplaceResult()
    {
        var run = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            using Aspid.Meta;

            public sealed class DoubleAttribute : MethodAspectAttribute
            {
                public override dynamic? OverrideMethod() => Meta.Proceed() * 2;
            }

            public sealed class Target
            {
                [Double]
                public int Get() => 21;
            }

            public static class Program
            {
                public static void Run() => Log.Write(new Target().Get().ToString());
            }
            """));

        Assert.Empty(run.Diagnostics);
        Assert.Equal(["42"], TestCompilation.Run(TestCompilation.Emit(run.Output)));
    }

    [Fact]
    public void Template_FromReferencedAssembly_IsExpanded()
    {
        var library = TestCompilation.RunGenerator(TestCompilation.Create(TraceAspect, assemblyName: "Aspects"));
        Assert.Empty(library.Diagnostics);
        Assert.NotNull(library.Source(TemplateMetadataWriter.HintName));

        var libraryAssembly = TestCompilation.Emit(library.Output);
        var app = TestCompilation.RunGenerator(TestCompilation.Create(
            """
            public sealed class Target
            {
                [Trace]
                public void Act() => Log.Write("act");
            }

            public static class Program
            {
                public static void Run() => new Target().Act();
            }
            """,
            references: libraryAssembly.Reference));

        Assert.Empty(app.Diagnostics);
        Assert.Equal(["Trace: Target.Act", "act"], TestCompilation.Run(TestCompilation.Emit(app.Output), libraryAssembly));
    }
}
