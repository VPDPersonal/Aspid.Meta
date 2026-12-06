using System.Linq;
using System.Threading;
using System.Composition;
using Microsoft.CodeAnalysis;
using System.Threading.Tasks;
using Aspid.Meta.Common.Symbols;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Aspid.Meta.Common.Descriptions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Aspid.Meta.Analyzers.DelegateBindings;

/// <summary>
/// <see cref="CodeFixProvider"/> that routes delegate bindings through a shared wrapper containing a direct aspect call.
/// </summary>
/// <remarks>
/// A shared wrapper preserves delegate equality for subscription and unsubscription.
/// </remarks>
[Shared]
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AspectWrapperFix))]
public sealed class AspectWrapperFix : CodeFixProvider
{
    private const string Title = "Create named aspect wrapper";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DiagnosticDescriptors.DelegateBypassesInterception.Id];

    /// <summary>
    /// Disables Fix All because each fix updates all matching bindings in the class.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <summary>
    /// Called when a delegate bypasses an aspect to offer a shared wrapper for supported bindings.
    /// </summary>
    /// <param name="context">The document and delegate binding diagnostic.</param>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var document = context.Document;
        var cancellationToken = context.CancellationToken;

        var root = await document
            .GetSyntaxRootAsync(cancellationToken)
            .ConfigureAwait(false);

        var model = await document
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);

        if (root is null || model is null) return;
        var site = root.FindNode(
            span: context.Span,
            getInnermostNodeForTie: true);

        if (model.GetOperation(site, cancellationToken) is not IMethodReferenceOperation reference) return;
        if (!IsCurrentInstance(reference)) return;
        if (AspectSymbols.GetInterceptionError(reference.Method, model.Compilation) is not null) return;
        if (site.FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } type) return;
        if (model.GetDeclaredSymbol(type, cancellationToken) is not { DeclaringSyntaxReferences.Length: 1 } owner) return;

        var action = CodeAction.Create(
            title: Title,
            createChangedDocument: token => Task.FromResult(AddWrapper(context.Document, root, type, owner, reference.Method, model, token)),
            equivalenceKey: nameof(AspectWrapperFix));

        context.RegisterCodeFix(
            action: action,
            diagnostics: context.Diagnostics);
    }

    private static bool IsCurrentInstance(IMethodReferenceOperation reference) => reference is
    {
        Syntax: IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax },
        Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance },
    };

    private static Document AddWrapper(
        Document document,
        SyntaxNode root,
        ClassDeclarationSyntax type,
        INamedTypeSymbol owner,
        IMethodSymbol method,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        var name = GetUniqueName(
            type: type,
            owner: owner,
            prefix: $"Handle{method.Name}",
            model: model);

        // Nested types are skipped: `this` refers to a different instance there.
        var sites = type
            .DescendantNodes(node => node == type || node is not TypeDeclarationSyntax)
            .OfType<ExpressionSyntax>()
            .Where(static node => node is IdentifierNameSyntax or MemberAccessExpressionSyntax)
            .Where(node => IsDelegateBinding(node, method, model, cancellationToken));

        var returnType = method.ReturnsVoid
            ? PredefinedType(Token(SyntaxKind.VoidKeyword))
            : ParseTypeName(AspectSymbols.ReturnTypeName(method));

        var wrapper = MethodDeclaration(returnType, name)
            .AddModifiers(Token(SyntaxKind.PrivateKeyword))
            .WithExpressionBody(ArrowExpressionClause(InvocationExpression(ParseExpression($"this.@{method.Name}"))))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken))
            .WithAdditionalAnnotations(Formatter.Annotation);

        var updated = type
            .ReplaceNodes(
                nodes: sites,
                computeReplacementNode: (node, _) => ParseExpression($"this.{name}").WithTriviaFrom(node))
            .AddMembers(wrapper);

        return document.WithSyntaxRoot(root.ReplaceNode(type, updated));
    }

    private static bool IsDelegateBinding(SyntaxNode node, IMethodSymbol method, SemanticModel model, CancellationToken cancellationToken) =>
        model.GetOperation(node, cancellationToken) is IMethodReferenceOperation { Parent: IDelegateCreationOperation } reference
        && IsCurrentInstance(reference)
        && SymbolEqualityComparer.Default.Equals(reference.Method, method);

    private static string GetUniqueName(ClassDeclarationSyntax type, INamedTypeSymbol owner, string prefix, SemanticModel model)
    {
        var name = prefix;
        var position = type.OpenBraceToken.Span.End;

        for (var suffix = 2; name == owner.Name || !model.LookupSymbols(position, owner, name).IsEmpty; suffix++)
            name = $"{prefix}{suffix}";

        return name;
    }
}
