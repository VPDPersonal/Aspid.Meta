using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Aspid.Meta.Generators.DependencyLoading;

internal static class EmbeddedDependencies
{
    private const string HelperName = "Aspid.Generators.Helper";

    private static readonly Assembly _owner = typeof(EmbeddedDependencies).Assembly;
    private static readonly Lazy<Assembly?> _helper = new(static () => Load(HelperName));

    [ModuleInitializer]
    internal static void Register() =>
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;

    private static Assembly? Resolve(object sender, ResolveEventArgs args)
    {
        if (args.RequestingAssembly != _owner) return null;

        return new AssemblyName(args.Name).Name == HelperName
            ? _helper.Value
            : null;
    }

    private static Assembly? Load(string name)
    {
        using var stream = _owner.GetManifestResourceStream(name: $"{name}.dll");
        if (stream is null) return null;

        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);

#pragma warning disable RS1035 // The dependency is embedded, so it cannot be resolved from disk.
        return Assembly.Load(bytes.ToArray());
#pragma warning restore RS1035
    }
}
