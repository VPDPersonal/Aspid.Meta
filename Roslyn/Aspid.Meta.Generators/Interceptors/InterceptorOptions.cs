using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Aspid.Meta.Generators.Descriptions;

namespace Aspid.Meta.Generators.Interceptors;

internal readonly record struct InterceptorOptions(bool Enabled, bool NeedsLocationAttribute)
{
    private const string InterceptorsFeature = "InterceptorsNamespaces";

    public static bool IsEnabled(ParseOptions options)
    {
        if (!options.Features.TryGetValue(InterceptorsFeature, out var namespaces)) return false;

        var interceptors = Namespaces.Interceptors.ToString();
        return namespaces
            .Split([';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static allowed => allowed.Trim())
            .Any(allowed => interceptors == allowed || interceptors.StartsWith($"{allowed}.", StringComparison.Ordinal));
    }

    public static bool NeedsAttribute(Compilation compilation)
    {
        var attribute = compilation.GetTypeByMetadataName(Types.InterceptsLocationAttribute.FullName);
        return attribute is null || !compilation.IsSymbolAccessibleWithin(attribute, compilation.Assembly);
    }
}
