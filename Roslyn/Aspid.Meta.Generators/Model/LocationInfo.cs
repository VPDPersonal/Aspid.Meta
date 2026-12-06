using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Aspid.Meta.Generators.Model;

internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    public static LocationInfo From(SyntaxNode node)
    {
        var location = node.GetLocation();
        return new LocationInfo(node.SyntaxTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);
    }

    public Location ToLocation() =>
        Location.Create(FilePath, Span, LineSpan);
}
