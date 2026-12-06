using Microsoft.CodeAnalysis;
using Aspid.Generators.Helper;
using Aspid.Meta.Generators.Descriptions;

namespace Aspid.Meta.Generators.Symbols;

internal static class CompiledTemplateMetadata
{
    // Bump the version whenever the serialized template format changes.
    private const string KeyPrefix = "Aspid.Meta.MethodTemplate.v1:";

    public static string GetKey(INamedTypeSymbol aspect)
    {
        var name = aspect.MetadataName;
        for (var parent = aspect.ContainingType; parent is not null; parent = parent.ContainingType)
            name = $"{parent.MetadataName}+{name}";

        return aspect.ContainingNamespace.IsGlobalNamespace
            ? $"{KeyPrefix}{name}"
            : $"{KeyPrefix}{aspect.ContainingNamespace.ToDisplayString()}.{name}";
    }

    public static string? Read(INamedTypeSymbol aspect)
    {
        var key = GetKey(aspect);
        foreach (var attribute in aspect.ContainingAssembly.GetAttributesInSelf(Types.AssemblyMetadataAttribute))
        {
            var arguments = attribute.ConstructorArguments;
            if (arguments.Length is 2 && Equals(arguments[0].Value, key))
                return arguments[1].Value as string;
        }

        return null;
    }
}
