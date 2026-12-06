using System.Threading;
using Microsoft.CodeAnalysis;
using Aspid.Meta.Common.Symbols;
using Aspid.Meta.Generators.Model;
using Microsoft.CodeAnalysis.CSharp;
using Aspid.Meta.Generators.Descriptions;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Aspid.Meta.Generators.Templates;

internal static class TemplateDiscovery
{
    public static bool IsCandidate(SyntaxNode node, CancellationToken _) =>
        node is MethodDeclarationSyntax { Identifier.ValueText: "OverrideMethod" } method
        && method.Modifiers.Any(SyntaxKind.OverrideKeyword);

    public static Result<AspectTemplate> Discover(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var declaration = (MethodDeclarationSyntax)context.Node;
        var model = context.SemanticModel;
        if (model.GetDeclaredSymbol(declaration, cancellationToken) is not { IsAbstract: false, OverriddenMethod: { } root } method)
            return default;

        while (root.OverriddenMethod is { } parent)
            root = parent;

        if (!AspectSymbols.IsMethodAspectBase(root.ContainingType)) return default;
        if (root.ContainingAssembly.GetTypeByMetadataName(Types.Meta.FullName) is not { } intrinsics) return default;

        var compiler = new TemplateCompiler(model, method.ContainingType, intrinsics, cancellationToken);
        return compiler.Compile(declaration);
    }
}
