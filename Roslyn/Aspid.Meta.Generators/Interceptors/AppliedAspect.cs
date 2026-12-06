using Aspid.Meta.Generators.Model;

namespace Aspid.Meta.Generators.Interceptors;

internal sealed record AppliedAspect(
    string Name,
    string TemplateKey,
    string? CompiledTemplate,
    bool IsLocal,
    EquatableArray<string> ConstructorArguments,
    EquatableArray<AspectSetting> Settings);
