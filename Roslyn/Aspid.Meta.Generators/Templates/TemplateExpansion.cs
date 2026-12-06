using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Diagnostics.CodeAnalysis;
using Aspid.Meta.Generators.Interceptors;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Aspid.Meta.Generators.Templates;

[SuppressMessage(category: "ReSharper", checkId: "NullableWarningSuppressionIsUsed")]
internal sealed class TemplateExpansion(
    AppliedAspect aspect,
    InterceptedMethod method,
    ExpressionSyntax proceed,
    string voidAdapter) : CSharpSyntaxRewriter
{
    public bool NeedsVoidAdapter { get; private set; }

    public BlockSyntax Apply(string template) =>
        (BlockSyntax)Visit(ParseStatement(template));

    public override SyntaxNode? VisitReturnStatement(ReturnStatementSyntax node)
    {
        if (!method.ReturnsVoid)
            return base.VisitReturnStatement(node);

        // A void interceptor cannot return a value: evaluate it for its side effects and return.
        if (node.Expression is null
            || node.Expression.IsKind(SyntaxKind.NullLiteralExpression)
            || node.Expression.IsKind(SyntaxKind.DefaultLiteralExpression))
            return ReturnStatement();

        if (IsProceed(node.Expression))
            return Block(ExpressionStatement(proceed), ReturnStatement());

        var value = (ExpressionSyntax)Visit(node.Expression);
        var discard = AssignmentExpression(SyntaxKind.SimpleAssignmentExpression, IdentifierName("_"), value);
        return Block(ExpressionStatement(discard), ReturnStatement());
    }

    public override SyntaxNode? VisitIfStatement(IfStatementSyntax node)
    {
        // Settings and arguments are constants, so branches on them are resolved at compile time.
        var condition = (ExpressionSyntax)Visit(node.Condition);
        if (condition.IsKind(SyntaxKind.TrueLiteralExpression))
            return Visit(node.Statement);

        if (condition.IsKind(SyntaxKind.FalseLiteralExpression))
            return node.Else is null ? Block() : Visit(node.Else.Statement);

        return base.VisitIfStatement(node);
    }

    public override SyntaxNode? VisitExpressionStatement(ExpressionStatementSyntax node) =>
        IsProceed(node.Expression)
            ? ExpressionStatement(proceed)
            : base.VisitExpressionStatement(node);

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        if (node.Expression is not IdentifierNameSyntax name)
            return base.VisitInvocationExpression(node);

        var arguments = node.ArgumentList.Arguments;
        switch (name.Identifier.ValueText)
        {
            case TemplateMarkers.Proceed:
                if (!method.ReturnsVoid) return proceed;

                NeedsVoidAdapter = true;
                return ParseExpression($"{voidAdapter}(target)");

            case TemplateMarkers.MethodName:
                return StringLiteral(method.Name);

            case TemplateMarkers.TypeName:
                return StringLiteral(method.TypeName);

            case TemplateMarkers.Argument:
                var ordinal = (int)((LiteralExpressionSyntax)arguments[0].Expression).Token.Value!;
                return ParseExpression(aspect.ConstructorArguments[ordinal]);

            case TemplateMarkers.Setting:
                var setting = ((LiteralExpressionSyntax)arguments[0].Expression).Token.ValueText;
                var value = aspect.Settings.FirstOrDefault(candidate => candidate.Name == setting)?.Value;
                return value is null ? Visit(arguments[1].Expression) : ParseExpression(value);

            default:
                return base.VisitInvocationExpression(node);
        }
    }

    private static bool IsProceed(ExpressionSyntax? expression) =>
        expression is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: TemplateMarkers.Proceed } };

    private static LiteralExpressionSyntax StringLiteral(string value) =>
        LiteralExpression(SyntaxKind.StringLiteralExpression, Literal(value));
}
