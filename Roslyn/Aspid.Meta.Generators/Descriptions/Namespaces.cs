using Aspid.Generators.Helper;
using Aspid.Meta.Common.Symbols;

namespace Aspid.Meta.Generators.Descriptions;

internal static class Namespaces
{
    public static readonly NamespaceText AspidMeta = new(AspectSymbols.FrameworkNamespace);
    public static readonly NamespaceText Interceptors = new(nameof(Interceptors), AspidMeta);
    public static readonly NamespaceText CompilerServices = new("System.Runtime.CompilerServices");
}
