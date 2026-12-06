using System;
using System.Reflection;
using Aspid.Generators.Helper;

namespace Aspid.Meta.Generators.Descriptions;

internal static class Types
{
    public static readonly AttributeText AssemblyMetadataAttribute = new(typeof(AssemblyMetadataAttribute));
    public static readonly AttributeText InterceptsLocationAttribute = new(nameof(InterceptsLocationAttribute), Namespaces.CompilerServices);
    public static readonly AttributeText UnsafeAccessorAttribute = new("UnsafeAccessorAttribute", Namespaces.CompilerServices);

    public static readonly TypeText Meta = new(nameof(Meta), Namespaces.AspidMeta);
    public static readonly TypeText AspectCalls = new(nameof(AspectCalls), Namespaces.Interceptors);

    public static readonly TypeText NullReferenceException = new(typeof(NullReferenceException));
    public static readonly TypeText UnsafeAccessorKind = new(nameof(UnsafeAccessorKind), Namespaces.CompilerServices);
}
