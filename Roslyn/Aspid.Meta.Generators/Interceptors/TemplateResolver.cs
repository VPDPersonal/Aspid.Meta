using System.Collections.Generic;
using Aspid.Meta.Generators.Model;
using System.Collections.Immutable;
using Aspid.Meta.Common.Descriptions;
using Aspid.Meta.Generators.Templates;

namespace Aspid.Meta.Generators.Interceptors;

internal sealed class TemplateResolver
{
    private readonly Dictionary<string, string?> _localTemplates = [];

    public TemplateResolver(ImmutableArray<AspectTemplate> localTemplates)
    {
        foreach (var template in localTemplates)
            _localTemplates[template.Key] = template.Body;
    }

    public string[]? Resolve(InterceptedCall call, out DiagnosticInfo? error)
    {
        error = null;
        var templates = new string[call.Aspects.Count];

        for (var stage = 0; stage < templates.Length; stage++)
        {
            var aspect = call.Aspects[stage];

            if (aspect.IsLocal && _localTemplates.TryGetValue(aspect.TemplateKey, out var local))
            {
                if (local is null) return null;
                templates[stage] = local;
            }
            else if (aspect.CompiledTemplate is { } compiled)
            {
                templates[stage] = compiled;
            }
            else
            {
                error = new DiagnosticInfo(
                    Descriptor: DiagnosticDescriptors.MissingTemplate,
                    Location: call.Location,
                    Arguments: new[] { aspect.Name }.ToEquatableArray());

                return null;
            }
        }

        return templates;
    }
}
