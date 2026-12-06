using System.Linq;
using Microsoft.CodeAnalysis;
using Aspid.Generators.Helper;
using Microsoft.CodeAnalysis.CSharp;
using System.Diagnostics.CodeAnalysis;

namespace Aspid.Meta.Generators.Templates;

[SuppressMessage(category: "ReSharper", checkId: "NullableWarningSuppressionIsUsed")]
internal static class CSharpText
{
    public static string Identifier(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None
        ? name
        : $"@{name}";

    public static string Cast(ITypeSymbol type, string value) =>
        $"({type.ToDisplayStringGlobal()})({value})";

    public static string Literal(object? value, ITypeSymbol? type)
    {
        if (value is null)
            return type is null ? "null" : $"default({type.ToDisplayStringGlobal()})";
        var literal = value switch
        {
            double.NaN => "double.NaN",
            double n when double.IsPositiveInfinity(n) => "double.PositiveInfinity",
            double n when double.IsNegativeInfinity(n) => "double.NegativeInfinity",
            float.NaN => "float.NaN",
            float n when float.IsPositiveInfinity(n) => "float.PositiveInfinity",
            float n when float.IsNegativeInfinity(n) => "float.NegativeInfinity",
            double n => SyntaxFactory.Literal(n).Text,
            float n => SyntaxFactory.Literal(n).Text,
            decimal n => SyntaxFactory.Literal(n).Text,
            long n => SyntaxFactory.Literal(n).Text,
            ulong n => SyntaxFactory.Literal(n).Text,
            uint n => SyntaxFactory.Literal(n).Text,
            _ => SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false),
        };

        return type is not null && (type.TypeKind == TypeKind.Enum || value is byte or sbyte or short or ushort)
            ? Cast(type, literal)
            : literal;
    }

    public static string Constant(TypedConstant value, ITypeSymbol expectedType)
    {
        if (value.IsNull)
            return $"default({expectedType.ToDisplayStringGlobal()})";

        var expression = value.Kind switch
        {
            TypedConstantKind.Type => $"typeof({((ITypeSymbol)value.Value!).ToDisplayStringGlobal()})",
            TypedConstantKind.Array when value.Type is IArrayTypeSymbol array =>
                $"new {array.ToDisplayStringGlobal()} {{ {string.Join(", ", value.Values.Select(item => Constant(item, array.ElementType)))} }}",
            _ => Literal(value.Value, value.Type),
        };

        return SymbolEqualityComparer.Default.Equals(expectedType, value.Type)
            ? expression
            : Cast(expectedType, expression);
    }
}
