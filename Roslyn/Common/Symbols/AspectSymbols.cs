using System.Linq;
using Microsoft.CodeAnalysis;

namespace Aspid.Meta.Common.Symbols;

internal static class AspectSymbols
{
    public const string FrameworkNamespace = "Aspid.Meta";

    private static readonly SymbolDisplayFormat _returnTypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static bool IsMethodAspectBase(INamedTypeSymbol? type) =>
        type is { Name: "MethodAspectAttribute", ContainingType: null }
        && type.ContainingNamespace.ToDisplayString() == FrameworkNamespace;

    public static bool IsMethodAspect(INamedTypeSymbol? type)
    {
        for (var current = type?.BaseType; current is not null; current = current.BaseType)
            if (IsMethodAspectBase(current)) return true;

        return false;
    }

    public static bool HasMethodAspects(IMethodSymbol method) => Enumerable.Any(
        source: method.GetAttributes(),
        predicate: static attribute => IsMethodAspect(attribute.AttributeClass));

    public static string? GetInterceptionError(IMethodSymbol method, Compilation compilation)
    {
        if (method is not
            {
                MethodKind: MethodKind.Ordinary,
                IsStatic: false,
                IsGenericMethod: false,
                IsAbstract: false,
                IsVirtual: false,
                IsOverride: false,
                Parameters.Length: 0,
                ContainingType:
                {
                    TypeKind: TypeKind.Class,
                    IsGenericType: false,
                },
            })
        {
            return "method aspects require a parameterless, nongeneric, nonvirtual instance method of a nongeneric class";
        }

        for (var type = method.ContainingType; type is not null; type = type.ContainingType)
            if (type.IsFileLocal)
                return "the declaring type is local to a source file";

        if (!compilation.IsSymbolAccessibleWithin(method.ContainingType, compilation.Assembly))
            return "the declaring type is inaccessible from this assembly";

        if (method.RefKind is not RefKind.None
            || method.ReturnType is { IsRefLikeType: true } or { TypeKind: TypeKind.Pointer or TypeKind.FunctionPointer }
            || !compilation.IsSymbolAccessibleWithin(method.ReturnType, compilation.Assembly))
            return "the method must return void or an accessible type by value; by-ref, ref-like and pointer returns are unsupported";

        return null;
    }

    public static string ReturnTypeName(IMethodSymbol method) =>
        method.ReturnType.ToDisplayString(_returnTypeFormat);
}
