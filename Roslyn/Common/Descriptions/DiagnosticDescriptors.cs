using Microsoft.CodeAnalysis;

namespace Aspid.Meta.Common.Descriptions;

internal static class DiagnosticDescriptors
{
    private const string Category = "Aspid.Meta";

    public static readonly DiagnosticDescriptor DelegateBypassesInterception = new(
        id: "ASPMETA001",
        title: "Delegate bypasses aspect interception",
        messageFormat: "Binding '{0}' directly to a delegate bypasses its method aspects. Call it from a wrapper instead.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnsupportedAspectTarget = new(
        id: "ASPMETA002",
        title: "Unsupported aspect target",
        messageFormat: "Cannot intercept '{0}': {1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidTemplate = new(
        id: "ASPMETA003",
        title: "Invalid method aspect template",
        messageFormat: "Cannot compile the template of '{0}': {1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InterceptorsDisabled = new(
        id: "ASPMETA004",
        title: "Aspid.Meta interceptors are disabled",
        messageFormat: "Method aspects are disabled in this assembly. Add Aspid.Meta.Interceptors to the InterceptorsNamespaces C# compiler feature.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MissingTemplate = new(
        id: "ASPMETA005",
        title: "Method aspect template not found",
        messageFormat: "No compiled template was found for '{0}'. Override OverrideMethod in this attribute and compile its assembly with Aspid.Meta.Generators.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
