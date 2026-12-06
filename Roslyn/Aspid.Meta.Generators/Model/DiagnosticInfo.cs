using Microsoft.CodeAnalysis;

namespace Aspid.Meta.Generators.Model;

internal sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, LocationInfo Location, EquatableArray<string> Arguments)
{
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, SyntaxNode node, params string[] arguments) => new(
        Descriptor: descriptor,
        Location: LocationInfo.From(node),
        Arguments: arguments.ToEquatableArray());

    public Diagnostic ToDiagnostic() => Diagnostic.Create(
        descriptor: Descriptor,
        location: Location.ToLocation(),
        messageArgs: [.. Arguments]);
}
