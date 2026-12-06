using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Aspid.Generators.Helper;
using Aspid.Meta.Generators.Model;
using Aspid.Meta.Generators.Symbols;
using Microsoft.CodeAnalysis.CSharp;
using Aspid.Meta.Common.Descriptions;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Aspid.Meta.Generators.Templates.CSharpText;

namespace Aspid.Meta.Generators.Templates;

[SuppressMessage(category: "ReSharper", checkId: "NullableWarningSuppressionIsUsed")]
internal sealed class TemplateCompiler(
    SemanticModel model,
    INamedTypeSymbol aspect,
    INamedTypeSymbol intrinsics,
    CancellationToken cancellationToken)
{
    public Result<AspectTemplate> Compile(MethodDeclarationSyntax declaration)
    {
        var key = CompiledTemplateMetadata.GetKey(aspect);

        try
        {
            var syntax = (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody?.Expression;
            if (syntax is null || model.GetOperation(syntax, cancellationToken) is not { } operation)
                throw new UnsupportedTemplate(declaration, "the template has no body");

            var body = operation is IBlockOperation
                ? Statement(operation)
                : $"{{ return {Expression(operation)}; }}";

            return new AspectTemplate(key, body);
        }
        catch (UnsupportedTemplate ex)
        {
            var error = DiagnosticInfo.Create(DiagnosticDescriptors.InvalidTemplate, ex.Syntax, aspect.Name, ex.Message);
            return new Result<AspectTemplate>(new AspectTemplate(key, Body: null), error);
        }
    }

    private string Statement(IOperation operation)
    {
        switch (operation)
        {
            case IBlockOperation block:
                return $"{{ {string.Join("\n", block.Operations.Select(Statement))} }}";
            case IReturnOperation { ReturnedValue: { } result }:
                return $"return {Expression(result)};";
            case IVariableDeclarationGroupOperation group:
                return string.Join("\n", group.Declarations.SelectMany(static d => d.Declarators).Select(DeclareLocal));
            case IExpressionStatementOperation statement:
                return $"{Expression(statement.Operation)};";
            case IConditionalOperation { Type: null } conditional:
                var branch = $"if ({Expression(conditional.Condition)}) {{ {Statement(conditional.WhenTrue)} }}";
                return conditional.WhenFalse is null
                    ? branch
                    : $"{branch} else {{ {Statement(conditional.WhenFalse)} }}";
            case ITryOperation guard:
                var handlers = string.Concat(guard.Catches.Select(Catch));
                var cleanup = guard.Finally is null ? string.Empty : $" finally {Statement(guard.Finally)}";
                return $"try {Statement(guard.Body)}{handlers}{cleanup}";
            case IThrowOperation { Exception: null }:
                return "throw;";
            default:
                throw Unsupported(operation);
        }
    }

    private string DeclareLocal(IVariableDeclaratorOperation variable)
    {
        if (variable.Initializer is null || variable.Symbol.RefKind != RefKind.None || !IsPublicType(variable.Symbol.Type))
            throw Unsupported(variable);
        var type = variable.Symbol.Type.TypeKind == TypeKind.Dynamic ? "var" : variable.Symbol.Type.ToDisplayStringGlobal();
        return $"{type} {LocalName(variable.Symbol)} = {Expression(variable.Initializer.Value)};";
    }

    // Keep template locals separate from the receiver and generated helper names.
    private static string LocalName(ILocalSymbol local) =>
        $"__aspect_{local.Name}";

    private string Catch(ICatchClauseOperation handler)
    {
        if (!handler.Locals.IsEmpty || handler.Filter is not null || handler.Syntax is not CatchClauseSyntax syntax)
            throw Unsupported(handler);
        var exception = string.Empty;
        if (syntax.Declaration is not null)
        {
            if (handler.ExceptionType is null || !IsPublicType(handler.ExceptionType))
                throw Unsupported(handler);
            exception = $" ({handler.ExceptionType.ToDisplayStringGlobal()})";
        }
        return $" catch{exception} {Statement(handler.Handler)}";
    }

    private string Expression(IOperation operation)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (operation is IConversionOperation { IsImplicit: true, Type.TypeKind: TypeKind.Dynamic } toResult)
            return Expression(toResult.Operand);
        if (operation.Type is { } type && type.TypeKind != TypeKind.Error && !IsPublicType(type))
            throw Unsupported(operation);
        if (operation.ConstantValue.HasValue && operation.Type?.TypeKind != TypeKind.Error)
            return Literal(operation.ConstantValue.Value, operation.Type);

        switch (operation)
        {
            case ILocalReferenceOperation local:
                return LocalName(local.Local);
            case IParameterReferenceOperation arg when IsAspectConstructorParameter(arg.Parameter):
                return $"{TemplateMarkers.Argument}({arg.Parameter.Ordinal})";
            case IPropertyReferenceOperation property:
                return Property(property);
            case IInvocationOperation call:
                return Invocation(call);
            case IConversionOperation { OperatorMethod: null, Type: { } targetType } conversion:
                return WithOverflowContext(Cast(targetType, Expression(conversion.Operand)), conversion.IsChecked);
            case IBinaryOperation { OperatorMethod: null, Syntax: BinaryExpressionSyntax syntax } binary:
                var expression = $"({Expression(binary.LeftOperand)} {syntax.OperatorToken.Text} {Expression(binary.RightOperand)})";
                return WithOverflowContext(expression, binary.IsChecked);
            case IUnaryOperation { OperatorMethod: null, Syntax: PrefixUnaryExpressionSyntax prefix } unary:
                return WithOverflowContext($"{prefix.OperatorToken.Text}({Expression(unary.Operand)})", unary.IsChecked);
            case IInterpolatedStringOperation { Syntax: InterpolatedStringExpressionSyntax text } interpolation:
                return InterpolatedString(interpolation, text);
            case IParenthesizedOperation parentheses:
                return $"({Expression(parentheses.Operand)})";
            case ITypeOfOperation typeOf when IsPublicType(typeOf.TypeOperand):
                return $"typeof({typeOf.TypeOperand.ToDisplayStringGlobal()})";
            default:
                throw Unsupported(operation);
        }
    }

    // The consumer may compile with a different default overflow context from the template assembly.
    private static string WithOverflowContext(string expression, bool isChecked) => isChecked
        ? $"checked({expression})"
        : $"unchecked({expression})";

    private bool IsAspectConstructorParameter(IParameterSymbol parameter) =>
        aspect.InstanceConstructors.Length == 1
        && SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, aspect.InstanceConstructors[0]);

    private string Property(IPropertyReferenceOperation property)
    {
        if (property is { Property.Name: "Name", Instance: IPropertyReferenceOperation owner })
        {
            if (IsTargetMember(owner, "Method"))
                return $"{TemplateMarkers.MethodName}()";
            if (IsTargetMember(owner, "Type"))
                return $"{TemplateMarkers.TypeName}()";
            if (owner is { Property.Name: "DeclaringType", Instance: IPropertyReferenceOperation method }
                && IsTargetMember(method, "Method"))
                return $"{TemplateMarkers.TypeName}()";
        }

        if (property.Instance is IInstanceReferenceOperation
            && SymbolEqualityComparer.Default.Equals(property.Property.ContainingType, aspect))
            return Setting(property);

        throw Unsupported(property);
    }

    private string Invocation(IInvocationOperation call)
    {
        var method = call.TargetMethod;
        if (IsIntrinsic(method, "Proceed"))
            return $"{TemplateMarkers.Proceed}()";

        if (call.Instance is not null || method is not
            {
                MethodKind: MethodKind.Ordinary, IsStatic: true, IsGenericMethod: false,
                IsAbstract: false, IsConditional: false, IsVararg: false
            } || !IsPublic(method) || !IsPublicType(method.ContainingType))
            throw Unsupported(call);

        if (call.Arguments.Any(static argument => argument.Parameter?.RefKind != RefKind.None || argument.ArgumentKind == ArgumentKind.ParamArray))
            throw Unsupported(call);

        var arguments = string.Join(", ", call.Arguments.Select(Argument));
        return $"{method.ContainingType.ToDisplayStringGlobal()}.{Identifier(method.Name)}({arguments})";
    }

    private string Argument(IArgumentOperation argument)
    {
        var value = Expression(argument.Value);
        if (argument.IsImplicit || argument.Syntax is ArgumentSyntax { NameColon: not null })
            return $"{Identifier(argument.Parameter!.Name)}: {value}";

        return value;
    }

    private string InterpolatedString(IInterpolatedStringOperation interpolation, InterpolatedStringExpressionSyntax text)
    {
        var semanticModel = model.Compilation.GetSemanticModel(text.SyntaxTree);
        return text.ReplaceNodes(text.Contents.OfType<InterpolationSyntax>(), (item, _) =>
        {
            var value = semanticModel.GetOperation(item.Expression, cancellationToken)
                ?? throw Unsupported(interpolation);

            var part = item.WithExpression(SyntaxFactory.ParseExpression(Expression(value)));
            if (item.AlignmentClause is not { } alignment)
                return part;

            var width = semanticModel.GetConstantValue(alignment.Value, cancellationToken);
            if (width.Value is not int count)
                throw Unsupported(interpolation);

            var literal = SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(count));
            return part.WithAlignmentClause(alignment.WithValue(literal));
        }).ToString();
    }

    private string Setting(IPropertyReferenceOperation property)
    {
        var symbol = property.Property;
        if (symbol.DeclaredAccessibility != Accessibility.Public || symbol.SetMethod?.DeclaredAccessibility != Accessibility.Public)
            throw Unsupported(property);

        var declaration = symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken);
        if (declaration is not PropertyDeclarationSyntax { AccessorList: { } accessors } syntax
            || accessors.Accessors.Any(static accessor => accessor.Body is not null || accessor.ExpressionBody is not null))
            throw Unsupported(property);

        var constructors = aspect.InstanceConstructors.SelectMany(static constructor => constructor.DeclaringSyntaxReferences);
        if (constructors.Any(reference => reference.GetSyntax(cancellationToken) is ConstructorDeclarationSyntax))
            throw new UnsupportedTemplate(syntax, "settings require an implicit or primary constructor");

        var fallback = $"default({symbol.Type.ToDisplayStringGlobal()})";
        if (syntax.Initializer is not null)
        {
            var initializerModel = model.Compilation.GetSemanticModel(syntax.SyntaxTree);
            var initializer = initializerModel.GetOperation(syntax.Initializer.Value, cancellationToken);
            if (initializer is null || (!initializer.ConstantValue.HasValue && initializer is not IParameterReferenceOperation))
                throw new UnsupportedTemplate(syntax.Initializer, "a setting initializer must be a constant or a primary constructor parameter");
            if (initializerModel.GetOperation(syntax.Initializer, cancellationToken) is not IPropertyInitializerOperation assignment)
                throw Unsupported(property);

            fallback = Expression(assignment.Value);
        }
        var name = SymbolDisplay.FormatLiteral(symbol.Name, quote: true);
        return $"{TemplateMarkers.Setting}({name}, {fallback})";
    }

    private bool IsTargetMember(IPropertyReferenceOperation member, string name) =>
        member.Property.Name == name && member.Instance is IPropertyReferenceOperation target && IsIntrinsic(target.Property, "Target");

    private bool IsIntrinsic(ISymbol symbol, string name) =>
        symbol.Name == name && SymbolEqualityComparer.Default.Equals(symbol.ContainingType, intrinsics);

    private static bool IsPublic(ISymbol symbol)
    {
        for (var current = symbol; current is not null && current.Kind != SymbolKind.Namespace; current = current.ContainingSymbol)
        {
            if (current.DeclaredAccessibility != Accessibility.Public) return false;
        }

        return true;
    }

    private static bool IsPublicType(ITypeSymbol type) =>
        type switch
        {
            IDynamicTypeSymbol => true,
            IArrayTypeSymbol array => IsPublicType(array.ElementType),
            INamedTypeSymbol named => !named.IsFileLocal && IsPublic(named)
                && (named.ContainingType is null || IsPublicType(named.ContainingType))
                && (named.IsUnboundGenericType || named.TypeArguments.All(IsPublicType)),
            _ => false,
        };

    private static UnsupportedTemplate Unsupported(IOperation operation) =>
        new(operation.Syntax, $"'{operation.Syntax}' is not supported in a template");

    private sealed class UnsupportedTemplate(SyntaxNode syntax, string message) : Exception(message)
    {
        public SyntaxNode Syntax { get; } = syntax;
    }
}
