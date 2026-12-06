using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Aspid.Generators.Helper;
using Aspid.Meta.Common.Symbols;
using Aspid.Meta.Generators.Model;
using System.Collections.Immutable;
using Aspid.Meta.Generators.Symbols;
using Microsoft.CodeAnalysis.CSharp;
using Aspid.Meta.Common.Descriptions;
using Aspid.Meta.Generators.Templates;
using Microsoft.CodeAnalysis.Operations;
using Aspid.Meta.Generators.Descriptions;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Aspid.Meta.Generators.Interceptors;

internal static class InterceptionDiscovery
{
    public static bool IsCandidate(SyntaxNode node, CancellationToken _) =>
        node is InvocationExpressionSyntax;

    public static Result<InterceptedCall> Discover(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var syntax = (InvocationExpressionSyntax)context.Node;
        var model = context.SemanticModel;
        if (model.GetOperation(syntax, cancellationToken) is not IInvocationOperation { TargetMethod: var method }) return default;
        if (!AspectSymbols.HasMethodAspects(method)) return default;

        var compilation = model.Compilation;
        var methodName = method.ToDisplayString();
        if (AspectSymbols.GetInterceptionError(method, compilation) is { } error)
        {
            return DiagnosticInfo.Create(
                descriptor: DiagnosticDescriptors.UnsupportedAspectTarget,
                node: syntax,
                arguments: [methodName, error]);
        }

        var isAccessible = compilation.IsSymbolAccessibleWithin(
            symbol: method,
            within: compilation.Assembly);

        if (!isAccessible && compilation.GetTypeByMetadataName(Types.UnsafeAccessorAttribute.FullName) is null)
        {
            return DiagnosticInfo.Create(
                descriptor: DiagnosticDescriptors.UnsupportedAspectTarget,
                node: syntax,
                arguments: [methodName, "the method is inaccessible from this assembly and the target framework has no UnsafeAccessorAttribute"]);
        }

        if (model.GetInterceptableLocation(syntax, cancellationToken) is not { } interceptableLocation)
        {
            return DiagnosticInfo.Create(
                descriptor: DiagnosticDescriptors.UnsupportedAspectTarget,
                node: syntax,
                arguments: [methodName, "this call cannot be intercepted"]);
        }

        var aspects = ImmutableArray.CreateBuilder<AppliedAspect>();
        foreach (var attribute in method.GetAttributes().Where(static attribute => AspectSymbols.IsMethodAspect(attribute.AttributeClass)))
        {
            if (CreateAspect(attribute, compilation) is not { } aspect) return default;
            aspects.Add(aspect);
        }

        var target = new InterceptedMethod(
            Key: method.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            Name: method.Name,
            TypeName: method.ContainingType.Name,
            ReceiverType: method.ContainingType.ToDisplayStringGlobal(),
            ReturnType: AspectSymbols.ReturnTypeName(method),
            ReturnsVoid: method.ReturnsVoid,
            IsAccessible: isAccessible);

        return new InterceptedCall(
            target,
            aspects.ToEquatableArray(),
            interceptableLocation.GetInterceptsLocationAttributeSyntax(),
            LocationInfo.From(syntax));
    }

    private static AppliedAspect? CreateAspect(AttributeData attribute, Compilation compilation)
    {
        if (attribute is not { AttributeClass: { } type, AttributeConstructor: { } constructor }
            || attribute.ConstructorArguments.Length != constructor.Parameters.Length
            || attribute.ConstructorArguments.Any(IsInvalid)
            || attribute.NamedArguments.Any(static argument => IsInvalid(argument.Value)))
            return null;

        var arguments = attribute.ConstructorArguments
            .Select((argument, index) => CSharpText.Constant(argument, constructor.Parameters[index].Type));

        var settings = ImmutableArray.CreateBuilder<AspectSetting>();
        foreach (var argument in attribute.NamedArguments)
        {
            if (FindSettingType(type, argument.Key) is not { } settingType) return null;
            settings.Add(new AspectSetting(argument.Key, CSharpText.Constant(argument.Value, settingType)));
        }

        var isLocal = SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly);
        return new AppliedAspect(
            Name: type.Name,
            TemplateKey: CompiledTemplateMetadata.GetKey(type),
            CompiledTemplate: isLocal ? null : CompiledTemplateMetadata.Read(type),
            IsLocal: isLocal,
            ConstructorArguments: arguments.ToEquatableArray(),
            Settings: settings.ToEquatableArray());
    }

    private static ITypeSymbol? FindSettingType(INamedTypeSymbol aspect, string name)
    {
        for (var type = aspect; type is not null; type = type.BaseType)
        {
            foreach (var member in type.GetMembers(name))
            {
                switch (member)
                {
                    case IPropertySymbol property: return property.Type;
                    case IFieldSymbol field: return field.Type;
                }
            }
        }

        return null;
    }

    private static bool IsInvalid(TypedConstant value) =>
        value.Kind == TypedConstantKind.Error
        || value is { IsNull: false, Kind: TypedConstantKind.Array } && value.Values.Any(IsInvalid);
}
